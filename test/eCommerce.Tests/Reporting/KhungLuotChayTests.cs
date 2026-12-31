using System.Runtime.CompilerServices;
using eCommerce.Kernel.Observability;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Uow;

namespace eCommerce.Tests.Reporting;

/// <summary>`REP-003-arch` §3.2, §4.2, §4.4 — khung ba pha của một lượt chạy, chủ cũ và không gian khoá của `REP-003`.</summary>
public class KhungLuotChayTests
{
    private static readonly DateTime Luc = new(2026, 12, 29, 3, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Ngay1 = new(2026, 12, 1);

    private sealed class BoGhiGia(Func<DateOnly, long> ghi, RepProjection projection = RepProjection.BanHang) : IBoGhiO
    {
        public List<DateOnly> DaGoi { get; } = [];

        public List<IReadOnlyList<KyDaChot>> KyNhan { get; } = [];

        public RepProjection Projection => projection;

        public Task<long> GhiNgayAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid runId, CancellationToken ct)
        {
            DaGoi.Add(ngay);
            KyNhan.Add(kyChot);
            return Task.FromResult(ghi(ngay));
        }
    }

    /// <summary>Khoá dòng lượt giả: ghi UoW đang mở ở từng lời xin; móc theo thứ tự lời xin (1 = pha 1).</summary>
    private sealed class KhoaDongGia(UowManagerLoy uow) : IKhoaBaoCao
    {
        public List<(Guid RunId, int HanGiay, IUnitOfWork? Uow)> DaXin { get; } = [];

        public Action<int>? KhiXin { get; set; }

        public Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default) => Task.CompletedTask;

        public Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default)
        {
            DaXin.Add((runId, hanGiay, uow.Current));
            KhiXin?.Invoke(DaXin.Count);
            return Task.CompletedTask;
        }
    }

    private static BusinessException KhoaBan() => new(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa);

    private sealed class Bo
    {
        public Bo()
        {
            Cong = new CongKyChotGia(KyChot);
            Khoa = new KhoaDongGia(Uow);
        }

        public KhoaDongGia Khoa { get; }

        public RepoBaoCaoGia<RepRunLog> Luot { get; } = new();

        public RepoBaoCaoGia<RepPeriodClose> KyChot { get; } = new();

        public CongKyChotGia Cong { get; }

        public UowManagerLoy Uow { get; } = new();

        public RepRunLog Run { get; } = new(
            Guid.NewGuid(), RepRunLog.TenJob.Rebuild, RepProjection.BanHang, Ngay1, Ngay1.AddDays(2), 3,
            "Tính lại để kiểm khung", null, "khoa-khung");

        public Task<DateTime?> ChayAsync(params IBoGhiO[] boGhi)
        {
            Luot.Them(Run);

            var khung = new KhungLuotChay(
                Luot, Uow, new DongHoBaoCaoGia(Luc), new eCommerceMetrics(), Cong, boGhi, Khoa,
                Options.Create(new ReportingOptions { ChoKhoaGhiGiay = 7 }));

            return khung.ChayAsync(Run, [Ngay1, Ngay1.AddDays(1), Ngay1.AddDays(2)], "test", NullLogger.Instance);
        }
    }

    [Fact]
    public async Task Du_ba_ngay_thi_Succeeded__moi_ngay_mot_UoW__khoa_ky_truoc_khi_ghi__cua_so_cung_commit()
    {
        var bo = new Bo();
        var ky = new RepPeriodClose(Guid.NewGuid(), new(2025, 1, 1), new(2025, 1, 31), "Chốt kỳ kiểm khung", "khoa-ky");
        ky.BatDauChot(null, "Chốt kỳ kiểm khung");
        ky.Chot(new string('a', 64), null, Luc);
        bo.KyChot.Them(ky);

        var lanGhi = new List<(IUnitOfWork Uow, int SoLanKhoaKy)>();
        var cuaSoLucCommit = new List<int>();
        var boGhi = new BoGhiGia(_ =>
        {
            var uow = bo.Uow.Current!;
            lanGhi.Add((uow, bo.Cong.LoiGoi.Count(x => x == "ghi")));
            uow.OnCompleted(() =>
            {
                cuaSoLucCommit.Add(bo.Run.WindowsDone);
                return Task.CompletedTask;
            });
            return 2;
        });

        var ketThuc = await bo.ChayAsync(boGhi);

        Assert.Equal(
            (RepRunStatus.Succeeded, 3, 6L, (DateOnly?)Ngay1.AddDays(2), (string?)null),
            (bo.Run.Status, bo.Run.WindowsDone, bo.Run.RowsWritten, bo.Run.CheckpointDate, bo.Run.LastErrorCode));
        Assert.Equal(((DateTime?)Luc, (DateTime?)Luc, (DateTime?)Luc), (bo.Run.StartedAtUtc, bo.Run.FinishedAtUtc, ketThuc));

        // Khoá dòng lượt xin ở cả năm UoW, hạn `ChoKhoaGhiGiay`, là việc đầu tiên của mỗi UoW.
        Assert.Equal(bo.Uow.Uows, bo.Khoa.DaXin.Select(x => x.Uow));
        Assert.All(bo.Khoa.DaXin, x => Assert.Equal((bo.Run.Id, 7), (x.RunId, x.HanGiay)));
        Assert.Equal(1, bo.Run.AttemptNo);

        // Pha 1, ba ngày, pha 3: năm UoW riêng, transactional, đều đã commit.
        Assert.Equal(Enumerable.Repeat((true, true), 5), bo.Uow.LanBegin);
        Assert.All(bo.Uow.Uows, x => Assert.True(x.IsCompleted));

        // Ghi của ngày i nằm trong UoW thứ i+1, sau lần khoá kỳ thứ i, và `GhiCuaSo` đã xong trước commit của UoW đó.
        Assert.Equal(bo.Uow.Uows.Skip(1).Take(3), lanGhi.Select(x => x.Uow));
        Assert.Equal([1, 2, 3], lanGhi.Select(x => x.SoLanKhoaKy));
        Assert.Equal([1, 2, 3], cuaSoLucCommit);
        Assert.All(boGhi.KyNhan, x => Assert.Equal(ky.Id, Assert.Single(x).Id));
    }

    [Fact]
    public async Task Ngay_thu_hai_loi_thi_MotPhan__UoW_ngay_loi_khong_commit__khong_chay_ngay_sau()
    {
        var bo = new Bo();
        var boGhi = new BoGhiGia(ngay => ngay == Ngay1 ? 1 : throw new InvalidOperationException("hỏng"));

        await bo.ChayAsync(boGhi);

        Assert.Equal(
            (RepRunStatus.PartiallySucceeded, 1, (DateOnly?)Ngay1, (string?)nameof(InvalidOperationException)),
            (bo.Run.Status, bo.Run.WindowsDone, bo.Run.CheckpointDate, bo.Run.LastErrorCode));
        Assert.Equal([Ngay1, Ngay1.AddDays(1)], boGhi.DaGoi);
        Assert.Equal([true, true, false, true], bo.Uow.Uows.Select(x => x.IsCompleted));
    }

    [Fact]
    public async Task Ngay_dau_loi_thi_Failed_voi_ma_nghiep_vu()
    {
        var bo = new Bo();

        await bo.ChayAsync(new BoGhiGia(_ => throw new BusinessException(ReportingErrorCodes.KyDaChot)));

        Assert.Equal(
            (RepRunStatus.Failed, 0, (string?)ReportingErrorCodes.KyDaChot),
            (bo.Run.Status, bo.Run.WindowsDone, bo.Run.LastErrorCode));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Thieu_bo_ghi_cua_phep_chieu_thi_NEM_va_luot_con_Queued(bool coBoGhiPhepChieuKhac)
    {
        var bo = new Bo();
        IBoGhiO[] boGhi = coBoGhiPhepChieuKhac ? [new BoGhiGia(_ => 1, RepProjection.TonKho)] : [];

        await Assert.ThrowsAsync<InvalidOperationException>(() => bo.ChayAsync(boGhi));

        Assert.Equal(RepRunStatus.Queued, bo.Run.Status);
        Assert.Empty(bo.Uow.LanBegin);
    }

    [Fact]
    public async Task Hai_bo_ghi_thi_chi_bo_dung_phep_chieu_cua_luot_duoc_goi()
    {
        var bo = new Bo();
        var tonKho = new BoGhiGia(_ => 100, RepProjection.TonKho);
        var banHang = new BoGhiGia(_ => 1);

        await bo.ChayAsync(tonKho, banHang);

        Assert.Empty(tonKho.DaGoi);
        Assert.Equal((3, 3L), (banHang.DaGoi.Count, bo.Run.RowsWritten));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Pha_1_khong_gianh_duoc_khoa_hoac_dong_khong_con_Queued_thi_bo_qua_khong_ghi(bool dongKhongConQueued)
    {
        var bo = new Bo();

        if (dongKhongConQueued)
        {
            bo.Run.BatDau(Luc, "may-khac");
        }
        else
        {
            bo.Khoa.KhiXin = _ => throw KhoaBan();
        }

        var boGhi = new BoGhiGia(_ => 1);

        Assert.Null(await bo.ChayAsync(boGhi));
        Assert.Empty(boGhi.DaGoi);
        Assert.Equal(
            (dongKhongConQueued ? RepRunStatus.Running : RepRunStatus.Queued, dongKhongConQueued ? 1 : 0),
            (bo.Run.Status, bo.Run.AttemptNo));
        Assert.Single(bo.Uow.LanBegin);
    }

    /// <summary>TC-48 (vii), (vii-b): lượt bị kết thúc (và có thể đã `resume` cho chủ mới) giữa hai ngày.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Chu_cu_khong_ghi_tiep__khi_luot_da_bi_ket_thuc_hoac_da_giao_cho_chu_moi(bool daResume)
    {
        var bo = new Bo();
        bo.Khoa.KhiXin = lan =>
        {
            if (lan != 3)   // ngay trước khi khoá dòng của ngày thứ hai
            {
                return;
            }

            bo.Run.KetThucVangChu(Luc);

            if (daResume)
            {
                bo.Run.YeuCauChayLai();
                bo.Run.BatDau(Luc, "may-moi");
            }
        };
        var boGhi = new BoGhiGia(_ => 1);

        Assert.Null(await bo.ChayAsync(boGhi));

        Assert.Equal([Ngay1], boGhi.DaGoi);
        Assert.Equal(
            (daResume ? RepRunStatus.Running : RepRunStatus.PartiallySucceeded, 1, (DateOnly?)Ngay1, (string?)"LuotMatChu"),
            (bo.Run.Status, bo.Run.WindowsDone, bo.Run.CheckpointDate, bo.Run.LastErrorCode));
    }

    [Fact]
    public async Task Pha_3_het_han_cho_khoa_dong_thi_de_dong_Running()
    {
        var bo = new Bo();
        bo.Khoa.KhiXin = lan =>
        {
            if (lan == 5)
            {
                throw KhoaBan();
            }
        };

        Assert.Null(await bo.ChayAsync(new BoGhiGia(_ => 1)));
        Assert.Equal((RepRunStatus.Running, 3), (bo.Run.Status, bo.Run.WindowsDone));
    }

    [Fact]
    public void Moi_phep_chieu_co_dung_mot_bo_ghi()
    {
        static RepProjection PhepChieu(Type t) => ((IBoGhiO)RuntimeHelpers.GetUninitializedObject(t)).Projection;

        var phepChieu = typeof(KhungLuotChay).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IBoGhiO).IsAssignableFrom(t))
            .Select(PhepChieu)
            .Order()
            .ToList();

        // Lát 4a, 7a, 8 thêm bộ ghi của `REP-003`; phép chiếu chưa có bộ ghi bị `StartRebuild` từ chối `0013`.
        Assert.Equal(
            [RepProjection.BanHang, RepProjection.TonKho, RepProjection.TonKhoNgay, RepProjection.VongQuay,
                RepProjection.HieuSuatKenh],
            phepChieu);
        Assert.Equal(
            (RepProjection.BanHang, RepProjection.TonKho, RepProjection.TonKhoNgay, RepProjection.VongQuay,
                RepProjection.HieuSuatKenh),
            (PhepChieu(typeof(BoGhiBanHang)), PhepChieu(typeof(BoGhiTonKho)), PhepChieu(typeof(BoGhiTonKhoNgay)),
                PhepChieu(typeof(BoGhiVongQuay)), PhepChieu(typeof(BoGhiHieuSuatKenh))));
    }

    [Fact]
    public void Nam_khong_gian_khoa_khac_nhau_va_co_ten()
    {
        int[] khongGian =
        [
            ReportingLockKeys.KhongGianKyChot, ReportingLockKeys.KhongGianGhiDonHang, ReportingLockKeys.KhongGianDoiChieu,
            ReportingLockKeys.KhongGianGiuO, ReportingLockKeys.KhongGianDongLuot
        ];

        Assert.Equal([3201, 3202, 3203, 3204, 3205], khongGian);
        Assert.Equal("report:pg:o", ReportingLockKeys.TenKhongGian(ReportingLockKeys.KhongGianGiuO));
        Assert.Equal("report:pg:dong-luot", ReportingLockKeys.TenKhongGian(ReportingLockKeys.KhongGianDongLuot));
    }

    [Fact]
    public void Khoa_o_khong_trung_giua_cac_phep_chieu_va_ngay_va_khac_theo_tenant()
    {
        var tenant = Guid.Parse("00000001-0000-0000-0000-000000000000");
        var tenantKhac = Guid.Parse("00000002-0000-0000-0000-000000000000");
        var khoa = Enum.GetValues<RepProjection>()
            .SelectMany(p => Enumerable.Range(0, 1000).Select(i => ReportingLockKeys.KhoaO(tenant, p, Ngay1.AddDays(i))))
            .ToList();

        Assert.Equal(khoa.Count, khoa.Distinct().Count());
        Assert.NotEqual(
            ReportingLockKeys.KhoaO(tenant, RepProjection.BanHang, Ngay1),
            ReportingLockKeys.KhoaO(tenantKhac, RepProjection.BanHang, Ngay1));
    }
}
