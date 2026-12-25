using System.Reflection;
using eCommerce.PaymentHub;
using eCommerce.PaymentHub.Events;
using eCommerce.PaymentHub.Payments;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using eCommerce.Tests.Sales;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.Threading;

namespace eCommerce.Tests.PaymentHub;

/// <summary>
/// `SAL-006-arch` §3.1, `D-670` — ba method qua cổng của `IPaymentRefundPort` (`PrepareAsync`, `ExecuteAsync`, `QueryAsync`).
/// Đồng thời và commit thật ở `eCommerce.IntegrationTests`.
/// </summary>
public class PaymentRefundPortQuaCongTests
{
    public class CongQuaMang : DispatchProxy
    {
        internal Func<RefundResult?> KhiHoan { get; set; } = () => new RefundResult { DaHoanThat = true, MaPhanHoi = "00", MaGiaoDichHoan = "VNP-R1" };
        internal Func<PaymentStatusQueryResult> KhiHoi { get; set; } = () => new(PaymentTransactionStatus.Refunded, "00", "00", TransactionType: "02");
        internal List<(string Ma, decimal SoTien, string LyDo, string? MaGiaoDich)> DaHoan { get; } = [];
        internal List<string> DaHoi { get; } = [];

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method!.Name)
            {
                case nameof(IPaymentProvider.RefundAsync):
                    DaHoan.Add(((string)args![0]!, (decimal)args[1]!, (string)args[2]!, (string?)args[3]));
                    return Task.FromResult(KhiHoan()!);
                case nameof(IPaymentProvider.QueryStatusDetailAsync):
                    DaHoi.Add((string)args![0]!);
                    return Task.FromResult(KhiHoi());
                default:
                    throw new NotSupportedException(method.Name);
            }
        }
    }

    /// <summary>Token của request đã bị huỷ; `Use` thay nó trong một phạm vi, như bản thật của ABP.</summary>
    private sealed class HuyGia : ICancellationTokenProvider
    {
        private CancellationToken? _thay;
        public CancellationToken Token => _thay ?? new CancellationToken(canceled: true);

        public IDisposable Use(CancellationToken cancellationToken)
        {
            var cu = _thay;
            _thay = cancellationToken;
            return new DisposeAction(() => _thay = cu);
        }
    }

    private sealed class Bo
    {
        public RepoGia<PaymentTransaction> GiaoDich { get; } = new();
        public RepoGia<PaymentRefund> DongHoan { get; } = new();
        public EventBusGia Bus { get; } = new();
        public KhoaPhanTanGia Khoa { get; } = new();
        public UowManagerTra Uow { get; } = new();
        public HuyGia Huy { get; } = new();
        public IPaymentProvider Cong { get; } = DispatchProxy.Create<IPaymentProvider, CongQuaMang>();
        public CongQuaMang CongGia => (CongQuaMang)(object)Cong;
        public PaymentRefundPort Sut { get; }
        public PaymentTransaction Gd { get; }

        public Bo(PaymentTransactionStatus? trangThai = PaymentTransactionStatus.Succeeded)
        {
            var ghi = new PaymentRefundRecorder(
                GiaoDich, DongHoan, SimpleGuidGenerator.Instance,
                new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()), new PaymentEventPublisher(Bus));
            Sut = new PaymentRefundPort(
                GiaoDich, DongHoan, ghi, Cong, new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()), Khoa, Uow, Huy,
                NullLogger<PaymentRefundPort>.Instance);

            Gd = new PaymentTransaction(Guid.NewGuid(), "vnpay", "MR-QC", 200_000m) { OrderId = Guid.NewGuid() };
            typeof(PaymentTransaction).GetProperty(nameof(PaymentTransaction.Status))!.SetValue(Gd, trangThai);
            typeof(PaymentTransaction).GetProperty(nameof(PaymentTransaction.ProviderTransactionId))!.SetValue(Gd, "VNP-GOC");
            GiaoDich.Them(Gd);
        }

        public async Task<Guid> ChuanBiAsync(decimal soTien = 60_000m, string tien = "VND")
        {
            using var u = Uow.MoUowNgoai();
            var id = await Sut.PrepareAsync(new GatewayRefundRequest
            {
                PaymentTransactionId = Gd.Id, Amount = soTien, Currency = tien, Reason = "RMA:RT-1", PerformedBy = "ketoan"
            });
            await u.CompleteAsync();
            return id;
        }

        public PaymentRefund Dong => Assert.Single(DongHoan.TatCa);
    }

    // ── PrepareAsync ──────────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Prepare__dong_ChoXacNhan__khong_ghi_so__khong_su_kien__khong_goi_cong()
    {
        var bo = new Bo();

        var id = await bo.ChuanBiAsync();

        Assert.Equal((id, TrangThaiDongHoanTien.ChoXacNhan, 60_000m, "RMA:RT-1", "ketoan", "RF001"),
            (bo.Dong.Id, bo.Dong.Status, bo.Dong.Amount, bo.Dong.Reason, bo.Dong.PerformedBy, bo.Dong.RefundRequestId));
        Assert.Equal((0m, 0), (bo.Gd.RefundedAmount, bo.Bus.DaPhat.Count));
        Assert.Empty(bo.CongGia.DaHoan);
    }

    [Theory]
    [InlineData(200_001, "VND", "eCommerce:Payment:0002")]
    [InlineData(1, "USD", "eCommerce:Money:0001")]
    public async Task Prepare__vuot_so_da_thu_hoac_khac_tien_te__NEM__0_ghi(int soTien, string tien, string ma)
    {
        var bo = new Bo();

        Assert.Equal(ma, (await Assert.ThrowsAsync<BusinessException>(() => bo.ChuanBiAsync(soTien, tien))).Code);

        Assert.Empty(bo.DongHoan.TatCa);
    }

    [Theory]
    [InlineData(PaymentTransactionStatus.Pending)]
    [InlineData(PaymentTransactionStatus.Failed)]
    public async Task Prepare__giao_dich_chua_thu__NEM__0_ghi(PaymentTransactionStatus trangThai)
    {
        var bo = new Bo(trangThai);

        await Assert.ThrowsAsync<BusinessException>(() => bo.ChuanBiAsync());

        Assert.Empty(bo.DongHoan.TatCa);
    }

    [Fact]
    public async Task Prepare__con_lan_chua_ro__NEM_Payment_0011()
    {
        var bo = new Bo();
        await bo.ChuanBiAsync();

        Assert.Equal("eCommerce:Payment:0011", (await Assert.ThrowsAsync<BusinessException>(() => bo.ChuanBiAsync(1_000m))).Code);
        Assert.Single(bo.DongHoan.TatCa);
    }

    // ── ExecuteAsync ──────────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Execute__cong_da_tra__DaHoan__tang_so_mot_su_kien__gui_dung_1_lan()
    {
        var bo = new Bo();
        var id = await bo.ChuanBiAsync();

        var kq = await bo.Sut.ExecuteAsync(id);

        Assert.Equal((id, PaymentRefundOutcomeStatus.Succeeded, "VNP-R1", (string?)null),
            (kq.PaymentRefundId, kq.Status, kq.ProviderRefundId, kq.FailureCode));
        Assert.Equal((TrangThaiDongHoanTien.DaHoan, 60_000m), (bo.Dong.Status, bo.Gd.RefundedAmount));
        Assert.Single(bo.Bus.DaPhat);
        Assert.IsType<PaymentRefundedEto>(bo.Bus.DaPhat[0].DuLieu);
        Assert.Equal([("MR-QC", 60_000m, "RMA:RT-1", "VNP-GOC")], bo.CongGia.DaHoan);
        // Đọc: không transaction; ghi: transaction; cả hai UoW riêng.
        Assert.Equal([(true, false), (true, true)], bo.Uow.LanBegin);
    }

    [Theory]
    [InlineData(true, null, "00", TrangThaiDongHoanTien.ChoXacNhan)]          // cổng mới nhận lệnh
    [InlineData(false, "timeout", null, TrangThaiDongHoanTien.KhongXacDinh)]
    [InlineData(false, "timeout", "99", TrangThaiDongHoanTien.KhongXacDinh)]
    [InlineData(false, null, null, TrangThaiDongHoanTien.KhongXacDinh)]       // phản hồi rỗng (`D-670` (4))
    [InlineData(false, null, "", TrangThaiDongHoanTien.KhongXacDinh)]
    [InlineData(false, null, "   ", TrangThaiDongHoanTien.KhongXacDinh)]
    public async Task Execute__khong_co_can_cu_noi_tu_choi__Unknown__khong_ghi_so(
        bool daNhan, string? loiHaTang, string? ma, TrangThaiDongHoanTien trangThai)
    {
        var bo = new Bo();
        var id = await bo.ChuanBiAsync();
        bo.CongGia.KhiHoan = () => new RefundResult { DaNhanYeuCau = daNhan, LoiHaTang = loiHaTang, MaPhanHoi = ma };

        var kq = await bo.Sut.ExecuteAsync(id);

        Assert.Equal((PaymentRefundOutcomeStatus.Unknown, (string?)null), (kq.Status, kq.FailureCode));
        Assert.Equal((trangThai, 0m, 0), (bo.Dong.Status, bo.Gd.RefundedAmount, bo.Bus.DaPhat.Count));
    }

    [Fact]
    public async Task Execute__tu_choi_co_ma__TuChoi__Failed_kem_ma()
    {
        var bo = new Bo();
        var id = await bo.ChuanBiAsync();
        bo.CongGia.KhiHoan = () => new RefundResult { MaPhanHoi = "94", LyDoThatBai = "trung" };

        var kq = await bo.Sut.ExecuteAsync(id);

        Assert.Equal((PaymentRefundOutcomeStatus.Failed, "94"), (kq.Status, kq.FailureCode));
        Assert.Equal((TrangThaiDongHoanTien.TuChoi, 0m, 0), (bo.Dong.Status, bo.Gd.RefundedAmount, bo.Bus.DaPhat.Count));
    }

    [Theory]
    [InlineData(typeof(TimeoutException))]
    [InlineData(typeof(OperationCanceledException))]
    [InlineData(typeof(HttpRequestException))]
    public async Task Execute__cong_NEM__Unknown__khong_Failed__khong_NEM_ra_ngoai(Type kieu)
    {
        var bo = new Bo();
        var id = await bo.ChuanBiAsync();
        bo.CongGia.KhiHoan = () => throw (Exception)Activator.CreateInstance(kieu)!;

        var kq = await bo.Sut.ExecuteAsync(id);

        Assert.Equal(PaymentRefundOutcomeStatus.Unknown, kq.Status);
        Assert.Equal((TrangThaiDongHoanTien.KhongXacDinh, 0m), (bo.Dong.Status, bo.Gd.RefundedAmount));
        Assert.Single(bo.CongGia.DaHoan);
    }

    [Fact]
    public async Task Execute__cong_tra_null__Unknown()
    {
        var bo = new Bo();
        var id = await bo.ChuanBiAsync();
        bo.CongGia.KhiHoan = () => null;

        Assert.Equal(PaymentRefundOutcomeStatus.Unknown, (await bo.Sut.ExecuteAsync(id)).Status);
    }

    [Theory]
    [InlineData(true, null)]
    [InlineData(false, "94")]
    public async Task Execute__ghi_DB_hong_sau_khi_cong_tra_loi__Unknown__khong_bao_gio_Failed(bool daTra, string? ma)
    {
        var bo = new Bo();
        var id = await bo.ChuanBiAsync();
        bo.CongGia.KhiHoan = () => new RefundResult { DaHoanThat = daTra, MaPhanHoi = ma ?? "00" };
        var soCommit = 0;
        bo.Uow.KhiCommit = () =>
        {
            if (++soCommit == 2)          // 1 = UoW đọc, 2 = UoW ghi kết quả
            {
                throw new InvalidOperationException("DB hỏng");
            }
        };

        var kq = await bo.Sut.ExecuteAsync(id);

        Assert.Equal((PaymentRefundOutcomeStatus.Unknown, (string?)null, id), (kq.Status, kq.FailureCode, kq.PaymentRefundId));
        Assert.Single(bo.CongGia.DaHoan);
    }

    [Fact]
    public async Task Execute__khoa_giao_dich_ban_luc_ghi__Unknown__khong_NEM()
    {
        var bo = new Bo();
        var id = await bo.ChuanBiAsync();
        bo.Khoa.LuonBan = true;

        Assert.Equal(PaymentRefundOutcomeStatus.Unknown, (await bo.Sut.ExecuteAsync(id)).Status);
    }

    [Theory]
    [InlineData(true, null, "00")]          // đã có kết luận
    [InlineData(false, null, "94")]         // đã bị từ chối
    [InlineData(false, null, "00")]         // còn `ChoXacNhan` nhưng đã mang dấu trả lời của cổng
    [InlineData(false, "timeout", null)]    // đã `KhongXacDinh`
    public async Task Execute__goi_lan_hai__khong_gui_lenh_hoan_lan_nua(bool daTra, string? loiHaTang, string? ma)
    {
        var bo = new Bo();
        var id = await bo.ChuanBiAsync();
        bo.CongGia.KhiHoan = () => new RefundResult
        {
            DaHoanThat = daTra, LoiHaTang = loiHaTang, MaPhanHoi = ma, DaNhanYeuCau = ma == "00"
        };
        var lan1 = await bo.Sut.ExecuteAsync(id);

        var lan2 = await bo.Sut.ExecuteAsync(id);

        Assert.Single(bo.CongGia.DaHoan);
        Assert.Equal(lan1.Status, lan2.Status);
        Assert.Equal(daTra ? 60_000m : 0m, bo.Gd.RefundedAmount);
    }

    /// <summary>Lệnh đã gửi thì việc ghi kết quả không được huỷ theo request của người dùng.</summary>
    [Fact]
    public async Task Execute__request_da_bi_huy__luc_gui_va_luc_commit_dung_token_khong_huy()
    {
        var bo = new Bo();
        var id = await bo.ChuanBiAsync();
        var daHuy = new List<bool>();
        bo.CongGia.KhiHoan = () =>
        {
            daHuy.Add(bo.Huy.Token.IsCancellationRequested);
            return new RefundResult { DaHoanThat = true, MaPhanHoi = "00" };
        };
        bo.Uow.KhiCommit = () => daHuy.Add(bo.Huy.Token.IsCancellationRequested);

        await bo.Sut.ExecuteAsync(id);

        Assert.Equal([false, false, false], daHuy);
        Assert.True(bo.Huy.Token.IsCancellationRequested);      // ra khỏi method thì trả lại token của request
    }

    // ── QueryAsync ────────────────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(TrangThaiDongHoanTien.DaHoan, PaymentRefundOutcomeStatus.Succeeded, null)]
    [InlineData(TrangThaiDongHoanTien.TuChoi, PaymentRefundOutcomeStatus.Failed, "94")]
    public async Task Query__dong_da_ket_luan__tra_tu_PayRefunds__0_loi_goi_cong(
        TrangThaiDongHoanTien trangThai, PaymentRefundOutcomeStatus ketQua, string? ma)
    {
        var bo = new Bo();
        var id = await bo.ChuanBiAsync();
        bo.Dong.GhiKetQua(trangThai, ma ?? "00");

        var kq = await bo.Sut.QueryAsync(id);

        Assert.Equal((ketQua, ma), (kq.Status, kq.FailureCode));
        Assert.Empty(bo.CongGia.DaHoi);
        Assert.Empty(bo.CongGia.DaHoan);
    }

    [Theory]
    [InlineData(TrangThaiDongHoanTien.ChoXacNhan, false)]
    [InlineData(TrangThaiDongHoanTien.KhongXacDinh, false)]
    [InlineData(TrangThaiDongHoanTien.KhongXacDinh, true)]      // hỏi cổng NÉM
    public async Task Query__dong_chua_ro__hoi_cong_1_lan__van_Unknown__khong_ghi__khong_gui_lenh(TrangThaiDongHoanTien trangThai, bool nem)
    {
        var bo = new Bo();
        var id = await bo.ChuanBiAsync();
        bo.Dong.GhiKetQua(trangThai);
        if (nem)
        {
            bo.CongGia.KhiHoi = () => throw new TimeoutException();
        }

        var kq = await bo.Sut.QueryAsync(id);

        // Cổng trả "đã hoàn" cho giao dịch gốc cũng **không** được suy thành kết quả của lần hoàn này.
        Assert.Equal(PaymentRefundOutcomeStatus.Unknown, kq.Status);
        Assert.Equal(["MR-QC"], bo.CongGia.DaHoi);
        Assert.Empty(bo.CongGia.DaHoan);
        Assert.Equal((trangThai, 0m, 0, 0), (bo.Dong.Status, bo.Gd.RefundedAmount, bo.Bus.DaPhat.Count, bo.DongHoan.SoLanSua));
    }
}
