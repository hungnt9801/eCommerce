using System.Collections.Concurrent;
using System.Reflection;
using eCommerce.Inventory;
using eCommerce.Inventory.Reporting;
using eCommerce.Kernel.Observability;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003-arch` §5.6 bậc B2, `D-744` ⑥ (ix): bộ so tồn ngày đọc trước đúng một ngày kế trong phạm vi DI và UoW riêng. Ca
/// không lỗi ra đúng danh sách lệch của bản tuần tự; mọi đường thoát chờ tác vụ dừng hẳn.
/// </summary>
public class BoSoTonKhoNgayDocTruocTests
{
    private static readonly DateOnly D1 = new(2026, 12, 1);
    private static readonly Guid Kho = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly TimeSpan Han = TimeSpan.FromSeconds(10);

    private static DateOnly Ngay(int thu) => D1.AddDays(thu - 1);

    private static DateOnly NgayCua(DateTime dauNgayUtc)
        => DateOnly.FromDateTime(dauNgayUtc.AddHours(new ReportingOptions().GioLechUtc));

    /// <summary>Số dư đầu 5; ngày thứ n nhập n.</summary>
    private sealed class SoCai : IStockLedgerReportReader
    {
        public ConcurrentQueue<DateOnly> DaDoc { get; } = new();

        /// <summary>Tenant của phạm vi DI đang đọc, tại lúc đọc.</summary>
        public ICurrentTenant? Tenant { get; set; }

        public ConcurrentQueue<Guid?> TenantLucDoc { get; } = new();

        public Func<DateOnly, CancellationToken, Task> KhiDoc { get; set; } = (_, _) => Task.CompletedTask;

        public Task<IReadOnlyList<StockBalanceDto>> GetBalancesAsync(DateTime beforeUtc, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<StockBalanceDto>>(
                [new StockBalanceDto { WarehouseId = Kho, Sku = "A", OnHand = 5m, Reserved = 0m, Holding = 0m, Damaged = 0m }]);

        public async Task<IReadOnlyList<StockMovementTotalDto>> GetMovementTotalsAsync(
            DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
        {
            var ngay = NgayCua(fromUtc);
            DaDoc.Enqueue(ngay);
            TenantLucDoc.Enqueue(Tenant?.Id);
            await KhiDoc(ngay, ct);
            var so = ngay.DayNumber - D1.DayNumber + 1m;
            return
            [
                new StockMovementTotalDto
                {
                    WarehouseId = Kho, Sku = "A", MovementType = StockMovementType.Receipt, Quantity = so, OnHandDelta = so,
                    ReservedDelta = 0m, HoldingDelta = 0m, DamagedDelta = 0m
                }
            ];
        }

        public Task<DateTime?> GetEarliestOccurredAsync(DateTime f, DateTime? t = null, CancellationToken ct = default)
            => Task.FromResult<DateTime?>(null);
    }

    /// <summary>Read-model lệch mỗi ngày một số khác nhau.</summary>
    private sealed class Anh : ICongDocAnhTon
    {
        public ConcurrentQueue<DateOnly> DaDoc { get; } = new();

        public Func<DateOnly, Task> KhiDoc { get; set; } = _ => Task.CompletedTask;

        public async Task<IReadOnlyList<DongAnhTon>> DocNgayAsync(DateOnly ngay, CancellationToken ct = default)
        {
            DaDoc.Enqueue(ngay);
            await KhiDoc(ngay);
            var ton = 100m + ngay.DayNumber - D1.DayNumber;
            return [new DongAnhTon(Kho, "A", ton, 0m, ton, ton * 100m)];
        }
    }

    /// <summary>`IUnitOfWorkManager` của phạm vi đọc trước: ghi lại tham số mở và lúc đóng.</summary>
    private sealed class UowDocTruoc : IUnitOfWorkManager
    {
        private int _dangMo;

        public ConcurrentQueue<(bool RequiresNew, bool Transactional)> DaMo { get; } = new();

        public int DangMo => Volatile.Read(ref _dangMo);

        public int NhieuNhat { get; private set; }

        public IUnitOfWork? Current => null;

        public IUnitOfWork Begin(AbpUnitOfWorkOptions options, bool requiresNew = false)
        {
            DaMo.Enqueue((requiresNew, options.IsTransactional));
            NhieuNhat = Math.Max(NhieuNhat, Interlocked.Increment(ref _dangMo));
            var uow = DispatchProxy.Create<IUnitOfWork, Gia>();
            ((Gia)(object)uow).KhiDong = () => Interlocked.Decrement(ref _dangMo);
            return uow;
        }

        public IUnitOfWork Reserve(string reservationName, bool requiresNew = false) => throw new NotSupportedException();

        public void BeginReserved(string reservationName, AbpUnitOfWorkOptions options) => throw new NotSupportedException();

        public bool TryBeginReserved(string reservationName, AbpUnitOfWorkOptions options) => throw new NotSupportedException();

        public class Gia : DispatchProxy
        {
            internal Action KhiDong { get; set; } = null!;

            protected override object? Invoke(MethodInfo? method, object?[]? args)
            {
                switch (method!.Name)
                {
                    case nameof(IUnitOfWork.CompleteAsync):
                        return Task.CompletedTask;
                    case nameof(IDisposable.Dispose):
                        KhiDong();
                        return null;
                    default:
                        throw new NotSupportedException(method.Name);
                }
            }
        }
    }

    private static readonly Guid Tenant = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");

    private sealed class Bo
    {
        public SoCai Chinh { get; } = new();
        public Anh AnhChinh { get; } = new();
        public SoCai Rieng { get; } = new();
        public Anh AnhRieng { get; } = new();
        public UowDocTruoc Uow { get; } = new();
        public BoSoTonKhoNgay BoSo { get; }

        public Bo(bool docTruoc)
        {
            // Phạm vi đọc trước khởi đầu ở host: chỉ `Change(tenant)` mới đưa nó về tenant của lượt chốt.
            var tenantRieng = new TenantBaoCaoGia();
            var tenantChinh = new TenantBaoCaoGia { Id = Tenant };
            Rieng.Tenant = tenantRieng;

            var dichVu = new ServiceCollection()
                .AddSingleton<IStockLedgerReportReader>(Rieng)
                .AddSingleton<ICongDocAnhTon>(AnhRieng)
                .AddSingleton<IUnitOfWorkManager>(Uow)
                .AddSingleton<ICurrentTenant>(tenantRieng)
                .BuildServiceProvider();

            var giaVon = new GiaVonGia { TraTheoNgay = (_, _) => (100m, "VND") };
            var dongHo = new DongHoBaoCaoGia(new DateTime(2026, 12, 29, 0, 0, 0, DateTimeKind.Utc));
            var tuyChon = Options.Create(new ReportingOptions());

            BoSo = docTruoc
                ? new BoSoTonKhoNgay(Chinh, giaVon, AnhChinh, dongHo, tuyChon,
                    dichVu.GetRequiredService<IServiceScopeFactory>(), tenantChinh)
                : new BoSoTonKhoNgay(Chinh, giaVon, AnhChinh, dongHo, tuyChon);
        }

        public async Task<List<LechSo>> SoAsync(int thu, int den)
            => (await BoSo.SoNgayAsync(Ngay(thu), Ngay(den), [])).DongLech.ToList();
    }

    [Fact]
    public async Task D744_ix_khong_loi__lech_bang_ban_tuan_tu__moi_ngay_doc_mot_lan__moi_luc_mot_tac_vu()
    {
        var (tuanTu, docTruoc) = (new Bo(false), new Bo(true));
        tuanTu.BoSo.BatDocTruoc(Ngay(4));       // thiếu phạm vi DI ⇒ không tác dụng
        docTruoc.BoSo.BatDocTruoc(Ngay(4));

        for (var i = 1; i <= 4; i++)
        {
            var mongDoi = await tuanTu.SoAsync(i, 4);
            Assert.NotEmpty(mongDoi);
            Assert.Equal(mongDoi, await docTruoc.SoAsync(i, 4));
        }

        await docTruoc.BoSo.DungDocTruocAsync();

        Assert.Equal([Ngay(1)], docTruoc.Chinh.DaDoc);
        Assert.Equal([Ngay(1)], docTruoc.AnhChinh.DaDoc);
        Assert.Equal([Ngay(2), Ngay(3), Ngay(4)], docTruoc.Rieng.DaDoc);
        Assert.Equal([Ngay(2), Ngay(3), Ngay(4)], docTruoc.AnhRieng.DaDoc);
        Assert.Equal([(true, false), (true, false), (true, false)], docTruoc.Uow.DaMo);
        Assert.Equal((0, 1), (docTruoc.Uow.DangMo, docTruoc.Uow.NhieuNhat));
        Assert.Equal([Tenant, Tenant, Tenant], docTruoc.Rieng.TenantLucDoc);
        Assert.Equal([Ngay(1), Ngay(2), Ngay(3), Ngay(4)], tuanTu.Chinh.DaDoc);
    }

    /// <summary>
    /// Hai chặn độc lập: `denNgay` của `BatDocTruoc` và `denNgay` của lượt so. Hai giá trị khác nhau để bỏ một chặn thì đỏ.
    /// </summary>
    [Theory]
    [InlineData(2, 4)]
    [InlineData(4, 2)]
    public async Task D744_ix_khong_doc_truoc_qua_denNgay(int denDocTruoc, int denSo)
    {
        var bo = new Bo(true);
        bo.BoSo.BatDocTruoc(Ngay(denDocTruoc));

        await bo.SoAsync(1, denSo);
        await bo.SoAsync(2, denSo);
        await bo.BoSo.DungDocTruocAsync();

        Assert.Equal([Ngay(2)], bo.Rieng.DaDoc);
    }

    /// <summary>Đồng hồ 29/12 giờ VN: hôm nay chưa hết nên không đọc trước, dù khoảng còn tới 31/12.</summary>
    [Fact]
    public async Task D744_ix_khong_doc_truoc_hom_nay()
    {
        var bo = new Bo(true);
        bo.BoSo.BatDocTruoc(Ngay(31));

        await bo.SoAsync(27, 31);
        await bo.SoAsync(28, 31);
        await bo.BoSo.DungDocTruocAsync();

        Assert.Equal([Ngay(28)], bo.Rieng.DaDoc);
    }

    /// <summary>Tác vụ ngày 2 còn đọc ảnh tồn thì tác vụ ngày 3 chưa được bắt đầu.</summary>
    [Fact]
    public async Task D744_ix_khong_bao_gio_hai_tac_vu__ngay_ke_chi_bat_dau_khi_tac_vu_truoc_xong()
    {
        var bo = new Bo(true);
        var dangDocAnh = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cho = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bo.AnhRieng.KhiDoc = ngay =>
        {
            if (ngay != Ngay(2))
            {
                return Task.CompletedTask;
            }

            dangDocAnh.SetResult();
            return cho.Task;
        };
        bo.BoSo.BatDocTruoc(Ngay(4));
        await bo.SoAsync(1, 4);
        await dangDocAnh.Task.WaitAsync(Han);

        var luot = bo.SoAsync(2, 4);
        await Task.Delay(200);

        Assert.False(luot.IsCompleted);
        Assert.Equal([Ngay(2)], bo.Rieng.DaDoc);
        Assert.Equal(1, bo.Uow.DangMo);

        cho.SetResult();
        await luot.WaitAsync(Han);
        await bo.BoSo.DungDocTruocAsync();
        Assert.Equal([Ngay(2), Ngay(3)], bo.Rieng.DaDoc);
        Assert.Equal(1, bo.Uow.NhieuNhat);
    }

    [Fact]
    public async Task D744_ix_tac_vu_loi__loi_goc_ra_dung_luot_cua_ngay_do__khong_con_tac_vu()
    {
        var bo = new Bo(true);
        var loi = new InvalidOperationException("đọc trước hỏng");
        bo.Rieng.KhiDoc = (ngay, _) => ngay == Ngay(3) ? throw loi : Task.CompletedTask;
        bo.BoSo.BatDocTruoc(Ngay(5));

        await bo.SoAsync(1, 5);
        await bo.SoAsync(2, 5);                    // tác vụ ngày 3 đã hỏng, ngày 2 vẫn so bình thường

        Assert.Same(loi, await Assert.ThrowsAsync<InvalidOperationException>(() => bo.SoAsync(3, 5)));
        await bo.BoSo.DungDocTruocAsync();         // không ném lại

        Assert.Equal([Ngay(2), Ngay(3)], bo.Rieng.DaDoc);
        Assert.Equal(0, bo.Uow.DangMo);
    }

    /// <summary>Đối chứng âm: bỏ câu chờ `t.Anh` trong `BoDocTruocAsync` ⇒ `IsCompleted` đúng ngay ⇒ đỏ.</summary>
    [Fact]
    public async Task D744_ix_DungDocTruoc_huy_tac_vu_roi_CHO_no_dung_han()
    {
        var bo = new Bo(true);
        var daBatDau = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var daThayHuy = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var choDung = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bo.Rieng.KhiDoc = async (_, ct) =>
        {
            daBatDau.SetResult();

            try
            {
                await Task.Delay(Timeout.Infinite, ct);
            }
            catch (OperationCanceledException)
            {
                daThayHuy.SetResult();
                await choDung.Task;        // câu lệnh còn chạy một lúc sau khi bị huỷ
                throw;
            }
        };
        bo.BoSo.BatDocTruoc(Ngay(2));
        await bo.SoAsync(1, 2);
        await daBatDau.Task.WaitAsync(Han);

        var dung = bo.BoSo.DungDocTruocAsync().AsTask();
        await daThayHuy.Task.WaitAsync(Han);
        await Task.Delay(100);

        Assert.False(dung.IsCompleted);
        Assert.Equal(1, bo.Uow.DangMo);

        choDung.SetResult();
        await dung.WaitAsync(Han);
        Assert.Equal(0, bo.Uow.DangMo);
    }

    /// <summary>Bộ so giả: lỗi ở ngày đầu, `DungDocTruocAsync` chỉ xong khi ca cho phép.</summary>
    private sealed class BoSoHong(Exception loi, Task choDung) : IBoSoO
    {
        public int SoLanDung { get; private set; }

        public RepProjection Projection => RepProjection.TonKhoNgay;

        public Task<KetQuaSoNgay> SoNgayAsync(
            DateOnly ngay, DateOnly denNgay, IReadOnlyList<KyDaChot> kyChot, CancellationToken ct = default)
            => Task.FromException<KetQuaSoNgay>(loi);

        public async ValueTask DungDocTruocAsync()
        {
            SoLanDung++;
            await choDung;
        }
    }

    /// <summary>Đối chứng âm: bỏ `finally` ở `DoiChieuKhoangAsync` ⇒ lượt xong ngay, `SoLanDung == 0` ⇒ đỏ.</summary>
    [Fact]
    public async Task D744_ix_luot_doi_chieu_loi__cho_bo_so_dung_doc_truoc_roi_loi_goc_moi_ra()
    {
        var loi = new InvalidOperationException("so hỏng");
        var choDung = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var boSo = new BoSoHong(loi, choDung.Task);
        var doiChieu = DoiChieu(boSo);

        var luot = doiChieu.DoiChieuKhoangAsync(D1, D1, RepProjection.TonKhoNgay, ghiRunLog: false, requestedBy: null);

        Assert.False(luot.IsCompleted);
        Assert.Equal(1, boSo.SoLanDung);
        choDung.SetResult();
        Assert.Same(loi, await Assert.ThrowsAsync<InvalidOperationException>(() => luot));
    }

    private static DoiChieuBaoCaoService DoiChieu(IBoSoO boSo)
        => new(
            new RepoBaoCaoGia<RepRunLog>(), new RepoBaoCaoGia<RepConsistencyCheck>(),
            new CongKyChotGia(new RepoBaoCaoGia<RepPeriodClose>()), new UowManagerLoy(), new TenantBaoCaoGia(),
            new DongHoBaoCaoGia(new DateTime(2026, 12, 29, 0, 0, 0, DateTimeKind.Utc)), new GuidBaoCaoGia(),
            Options.Create(new ReportingOptions()), new eCommerceMetrics(),
            new ServiceCollection().AddTransient<IBoSoO>(_ => boSo).BuildServiceProvider(),
            NullLogger<DoiChieuBaoCaoService>.Instance);

    private sealed class BoSoGhiNhan : IBoSoO
    {
        public List<DateOnly> DaBat { get; } = [];

        public RepProjection Projection => RepProjection.TonKhoNgay;

        public Task<KetQuaSoNgay> SoNgayAsync(
            DateOnly ngay, DateOnly denNgay, IReadOnlyList<KyDaChot> kyChot, CancellationToken ct = default)
            => Task.FromResult(KetQuaSoNgay.KhongSoDuoc);

        public void BatDocTruoc(DateOnly denNgay) => DaBat.Add(denNgay);
    }

    /// <summary>
    /// Đọc ngoài giao dịch chỉ đúng khi giữ khoá kỳ chốt: chỉ đường chốt kỳ bật đọc trước (kể cả khi không quét trước), đối
    /// chiếu tay thì không.
    /// </summary>
    [Fact]
    public async Task D744_ix_chi_chot_ky_bat_doc_truoc__doi_chieu_tay_khong()
    {
        var boSo = new BoSoGhiNhan();
        var doiChieu = DoiChieu(boSo);

        await doiChieu.DoiChieuKhoangAsync(D1, Ngay(3), RepProjection.TonKhoNgay, ghiRunLog: false, requestedBy: null);
        Assert.Empty(boSo.DaBat);

        await doiChieu.ChuanBiChotKyAsync(D1, Ngay(3), quetTruoc: false);
        await doiChieu.ChuanBiChotKyAsync(D1, Ngay(4), quetTruoc: true);
        Assert.Equal([Ngay(3), Ngay(4)], boSo.DaBat);
    }
}
