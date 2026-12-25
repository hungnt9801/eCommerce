using System.Reflection;
using eCommerce.PaymentHub;
using eCommerce.PaymentHub.Events;
using eCommerce.PaymentHub.Payments;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using eCommerce.Tests.Sales;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.Threading;

namespace eCommerce.Tests.PaymentHub;

/// <summary>`SAL-006-arch` §3.1 — hai method đầu của `IPaymentRefundPort`; ba method qua cổng ở `PaymentRefundPortQuaCongTests`. Đồng thời/rollback thật ở `eCommerce.IntegrationTests`.</summary>
public class PaymentRefundPortTests
{
    private static readonly Guid Don = Guid.NewGuid();

    private sealed class Bo
    {
        public RepoGia<PaymentTransaction> GiaoDich { get; } = new();
        public RepoGia<PaymentRefund> DongHoan { get; } = new();
        public EventBusGia Bus { get; } = new();
        public KhoaPhanTanGia Khoa { get; } = new();
        public UowManagerTra Uow { get; } = new();
        public PaymentRefundPort Sut { get; }

        public Bo()
        {
            var thucThi = new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());
            var ghi = new PaymentRefundRecorder(GiaoDich, DongHoan, SimpleGuidGenerator.Instance, thucThi, new PaymentEventPublisher(Bus));
            var cong = DispatchProxy.Create<IPaymentProvider, CongGia>();      // hoàn tay: 0 lời gọi cổng
            Sut = new PaymentRefundPort(
                GiaoDich, DongHoan, ghi, cong, thucThi, Khoa, Uow, NullCancellationTokenProvider.Instance, NullLogger<PaymentRefundPort>.Instance);
        }

        public PaymentTransaction Them(decimal soTien = 200_000m, PaymentTransactionStatus? trangThai = PaymentTransactionStatus.Succeeded)
        {
            var gd = new PaymentTransaction(Guid.NewGuid(), "vnpay", "MR-" + Guid.NewGuid().ToString("N")[..8], soTien) { OrderId = Don };
            typeof(PaymentTransaction).GetProperty(nameof(PaymentTransaction.Status))!.SetValue(gd, trangThai);
            GiaoDich.Them(gd);
            return gd;
        }

        public async Task<PaymentRefundOutcomeDto> GhiAsync(PaymentTransaction gd, decimal soTien, string tien = "VND")
        {
            using var u = Uow.MoUowNgoai();
            var kq = await Sut.RecordManualAsync(new ManualRefundRequest
            {
                PaymentTransactionId = gd.Id, Amount = soTien, Currency = tien, Reason = "MANUAL:RT-1:UNC-1", PerformedBy = "ketoan"
            });
            await u.CompleteAsync();
            return kq;
        }
    }

    public class CongGia : DispatchProxy
    {
        internal RefundResult KetQua { get; set; } = null!;

        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => method!.Name == nameof(IPaymentProvider.RefundAsync)
                ? Task.FromResult(KetQua)
                : throw new NotSupportedException(method.Name);
    }

    /// <summary>
    /// `HoanTienAsync` đi chung lõi ghi với hoàn tay: mọi kết quả đều có một dòng `PayRefunds`, chỉ tiền đã ra mới ghi sổ. TC-56:
    /// lời gọi thẳng để lại dòng chưa rõ thì hoàn tay bị `Payment:0011`.
    /// </summary>
    [Theory]
    [InlineData(true, false, null, TrangThaiDongHoanTien.DaHoan, 60_000, 1)]
    [InlineData(false, true, null, TrangThaiDongHoanTien.ChoXacNhan, 0, 0)]
    [InlineData(false, false, null, TrangThaiDongHoanTien.TuChoi, 0, 0)]
    [InlineData(false, false, "timeout", TrangThaiDongHoanTien.KhongXacDinh, 0, 0)]
    public async Task HoanTienAsync_qua_loi_chung__dong_hoan_va_so_dung_theo_ket_qua_cong(
        bool daHoanThat, bool daNhan, string? loiHaTang, TrangThaiDongHoanTien trangThai, int soGhiSo, int soSuKien)
    {
        var bo = new Bo();
        var gd = bo.Them();
        var cong = DispatchProxy.Create<IPaymentProvider, CongGia>();
        ((CongGia)(object)cong).KetQua = new RefundResult
        {
            DaHoanThat = daHoanThat, DaNhanYeuCau = daNhan, LoiHaTang = loiHaTang, MaPhanHoi = "00", MaGiaoDichHoan = "VNP-R1"
        };
        var services = new ServiceCollection();
        services.AddLogging();
        var ghi = new PaymentRefundRecorder(
            bo.GiaoDich, bo.DongHoan, SimpleGuidGenerator.Instance,
            new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()), new PaymentEventPublisher(bo.Bus));
        var sut = new PaymentAppService(bo.GiaoDich, ghi, cong, bo.Khoa, bo.Uow, new PaymentEventPublisher(bo.Bus))
        {
            LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
        };

        var dto = await sut.HoanTienAsync(gd.Id, new HoanTienInput { SoTien = 60_000m, LyDo = "Khách trả", NguoiThucHien = "ketoan" });

        var dong = Assert.Single(bo.DongHoan.TatCa);
        Assert.Equal((trangThai, 60_000m, "RF001", "00", "VNP-R1"),
            (dong.Status, dong.Amount, dong.RefundRequestId, dong.ProviderResponseCode, dong.ProviderRefundTransactionId));
        Assert.Equal(((Guid?)dong.Id, daHoanThat), (dto.PaymentRefundId, dto.DaHoanThat));
        Assert.Equal(((decimal)soGhiSo, soSuKien), (gd.RefundedAmount, bo.Bus.DaPhat.Count));

        if (trangThai is TrangThaiDongHoanTien.ChoXacNhan or TrangThaiDongHoanTien.KhongXacDinh)
        {
            Assert.Equal("eCommerce:Payment:0011", (await Assert.ThrowsAsync<BusinessException>(() => bo.GhiAsync(gd, 1_000m))).Code);
            Assert.Single(bo.DongHoan.TatCa);
        }
    }

    [Theory]
    [InlineData(PaymentTransactionStatus.Initiated)]
    [InlineData(PaymentTransactionStatus.Pending)]
    [InlineData(PaymentTransactionStatus.Failed)]
    [InlineData(PaymentTransactionStatus.Cancelled)]
    public async Task Chua_thu_tien__null(PaymentTransactionStatus trangThai)
    {
        var bo = new Bo();
        bo.Them(trangThai: trangThai);

        Assert.Null(await bo.Sut.GetRefundableAsync(Don));
    }

    [Theory]
    [InlineData(PaymentTransactionStatus.Succeeded, 0, 200_000)]
    [InlineData(PaymentTransactionStatus.PartiallyRefunded, 50_000, 150_000)]
    [InlineData(PaymentTransactionStatus.Refunded, 200_000, 0)]
    public async Task Da_thu__tra_so_con_hoan_duoc(PaymentTransactionStatus trangThai, int daHoan, int con)
    {
        var bo = new Bo();
        bo.Them(trangThai: PaymentTransactionStatus.Failed);            // lần thử hỏng của cùng đơn không tính
        var gd = bo.Them(trangThai: trangThai);
        gd.RefundedAmount = daHoan;

        var kq = (await bo.Sut.GetRefundableAsync(Don))!;

        Assert.Equal((gd.Id, "vnpay", "VND", 200_000m, (decimal)daHoan, (decimal)con),
            (kq.PaymentTransactionId, kq.ProviderCode, kq.Currency, kq.CollectedAmount, kq.RefundedAmount, kq.RefundableAmount));
    }

    [Fact]
    public async Task Hai_giao_dich_da_thu__NEM__khong_doan()
    {
        var bo = new Bo();
        bo.Them();
        bo.Them();

        // `D-665`: mã riêng, không mượn `Payment:0010`.
        Assert.Equal("eCommerce:Payment:0012",
            (await Assert.ThrowsAsync<BusinessException>(() => bo.Sut.GetRefundableAsync(Don))).Code);
    }

    [Fact]
    public async Task Hoan_tay__dong_DaHoan__tang_so_da_hoan__mot_su_kien()
    {
        var bo = new Bo();
        var gd = bo.Them();

        var kq = await bo.GhiAsync(gd, 60_000m);
        await bo.GhiAsync(gd, 140_000m);

        Assert.Equal(PaymentRefundOutcomeStatus.Succeeded, kq.Status);
        Assert.Equal((200_000m, PaymentTransactionStatus.Refunded), (gd.RefundedAmount, gd.Status));
        Assert.Equal(["RF001", "RF002"], bo.DongHoan.TatCa.Select(x => x.RefundRequestId));
        Assert.All(bo.DongHoan.TatCa, x => Assert.Equal(
            (TrangThaiDongHoanTien.DaHoan, "MANUAL:RT-1:UNC-1", "ketoan"), (x.Status, x.Reason, x.PerformedBy)));
        Assert.Equal([60_000m, 200_000m], bo.Bus.DaPhat.Select(x => ((PaymentRefundedEto)x.DuLieu).RefundedAmount));
    }

    /// <summary>TC-56 (i) ở tầng cổng: dòng chưa rõ không cần thuộc phiếu trả nào.</summary>
    [Theory]
    [InlineData(TrangThaiDongHoanTien.ChoXacNhan)]
    [InlineData(TrangThaiDongHoanTien.KhongXacDinh)]
    public async Task TC56_i_con_lan_hoan_chua_ro__NEM_Payment_0011__0_ghi(TrangThaiDongHoanTien trangThai)
    {
        var bo = new Bo();
        var gd = bo.Them();
        var dong = new PaymentRefund(Guid.NewGuid(), gd.Id, "RF001", 10_000m, "gọi thẳng", "ai đó");
        dong.GhiKetQua(trangThai);
        bo.DongHoan.Them(dong);

        Assert.Equal("eCommerce:Payment:0011", (await Assert.ThrowsAsync<BusinessException>(() => bo.GhiAsync(gd, 1_000m))).Code);

        Assert.Equal((0m, 0, 0), (gd.RefundedAmount, bo.DongHoan.SoLanChen, bo.Bus.DaPhat.Count));
    }

    /// <summary>Lần trước đã bị cổng từ chối là kết quả rõ ⇒ không chặn.</summary>
    [Fact]
    public async Task Lan_truoc_TuChoi__hoan_duoc()
    {
        var bo = new Bo();
        var gd = bo.Them();
        var dong = new PaymentRefund(Guid.NewGuid(), gd.Id, "RF001", 10_000m, "x", "y");
        dong.GhiKetQua(TrangThaiDongHoanTien.TuChoi);
        bo.DongHoan.Them(dong);

        await bo.GhiAsync(gd, 1_000m);

        Assert.Equal(1_000m, gd.RefundedAmount);
    }

    [Theory]
    [InlineData(200_001, "VND", "eCommerce:Payment:0002")]
    [InlineData(1, "USD", "eCommerce:Money:0001")]
    public async Task Vuot_so_da_thu_hoac_khac_tien_te__NEM(int soTien, string tien, string ma)
    {
        var bo = new Bo();
        var gd = bo.Them();

        Assert.Equal(ma, (await Assert.ThrowsAsync<BusinessException>(() => bo.GhiAsync(gd, soTien, tien))).Code);
        Assert.Equal(0m, gd.RefundedAmount);
        Assert.Empty(bo.Bus.DaPhat);
    }

    [Fact]
    public async Task Khoa_cung_ten_voi_HoanTienAsync__giu_toi_het_UoW__ban_thi_NEM_Lock_0001()
    {
        var bo = new Bo();
        var gd = bo.Them();
        var yeuCau = new ManualRefundRequest
        {
            PaymentTransactionId = gd.Id, Amount = 1_000m, Currency = "VND", Reason = "MANUAL:RT-1:UNC-1", PerformedBy = "ketoan"
        };

        using (bo.Uow.MoUowNgoai())
        {
            await bo.Sut.RecordManualAsync(yeuCau);
            Assert.Null(await bo.Khoa.TryAcquireAsync($"payments:refund:{gd.Id}", TimeSpan.Zero));      // còn giữ sau khi method trả về
        }

        Assert.NotNull(await bo.Khoa.TryAcquireAsync($"payments:refund:{gd.Id}", TimeSpan.Zero));

        Assert.Equal("eCommerce:Lock:0001", (await Assert.ThrowsAsync<BusinessException>(() => bo.GhiAsync(gd, 1_000m))).Code);
        await Assert.ThrowsAsync<InvalidOperationException>(() => bo.Sut.RecordManualAsync(yeuCau));       // không có UoW
    }
}
