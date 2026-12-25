using System.Diagnostics.Metrics;
using System.Reflection;
using eCommerce.Application.Sales;
using eCommerce.Kernel.Events;
using eCommerce.Kernel.Observability;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.PaymentHub;
using eCommerce.Sales;
using eCommerce.Sales.Dtos;
using eCommerce.Sales.Events;
using eCommerce.Settings;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using eCommerce.Web.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace eCommerce.Tests.Sales;

/// <summary>
/// `SAL-006` lát `W30-2e` — hoàn tay có chứng từ, chốt tiền hoàn, 6 sự kiện và metric, qua app service thật với cổng thanh toán giả.
/// CHECK/unique/outbox/rollback thật ở `eCommerce.IntegrationTests`.
/// </summary>
public class OrderReturnHoanTayTests
{
    private static readonly Guid Ai = Guid.NewGuid();

    private sealed class Bo
    {
        public RepoGia<OrderReturn> Phieu { get; } = new();
        public RepoGia<OrderReturnLine> Dong { get; } = new();
        public RepoGia<OrderReturnHistory> LichSu { get; } = new();
        public RepoGia<OrderRefund> LanHoan { get; } = new();
        public CongHoanTienGia Cong { get; } = new();
        public SuKienPhieuTraGia SuKien { get; } = new();
        public UowManagerTra Uow { get; } = new();
        public List<string> Metric { get; } = [];
        public OrderReturn P { get; }
        public OrderReturnAppService Sut { get; }
        private readonly MeterListener _listener = new();

        /// <summary>Phiếu 2 × 100.000, mặc định đã duyệt và nhận đủ; đơn chưa thu tiền (COD).</summary>
        public Bo(ReturnGoodsStatus hang = ReturnGoodsStatus.Received, string? doiNhanHang = "true")
        {
            var don = new Order(Guid.NewGuid(), "WEB-W302E", "web");
            P = new OrderReturn(Guid.NewGuid(), don.Id, "RT-1", "web", Guid.NewGuid(), "HANG_LOI", null, "K", new string('a', 64), "Staff", Ai);
            var dong = new OrderReturnLine(Guid.NewGuid(), P.Id, Guid.NewGuid(), "SKU-1", 2, 100_000m, 0m, 0m, 2, 0);
            P.KhoiTaoTienHoan(200_000m);
            P.Duyet("Staff", Ai);
            if (hang is ReturnGoodsStatus.Received or ReturnGoodsStatus.PartiallyReceived)
            {
                var du = hang == ReturnGoodsStatus.Received;
                P.NhanHang("Staff", Ai, 1, [(dong, du ? 2 : 1, ReturnDisposition.Restock)], du, DateTime.UtcNow);
            }
            else
            {
                Dat(P, nameof(OrderReturn.GoodsStatus), hang);
            }

            Phieu.Them(P);
            Dong.Them(dong);
            var rDon = new RepoGia<Order>();
            rDon.Them(don);

            var meter = new Meter("w302e-" + Guid.NewGuid());
            _listener.InstrumentPublished = (ins, l) =>
            {
                if (ReferenceEquals(ins.Meter, meter))
                {
                    l.EnableMeasurementEvents(ins);
                }
            };
            _listener.SetMeasurementEventCallback<long>((ins, so, nhan, _) =>
                Metric.Add($"{ins.Name}|{string.Join(',', nhan.ToArray().Select(x => $"{x.Key}={x.Value}"))}|{so}"));
            _listener.Start();

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(new eCommerceMetrics(meter));
            services.AddSingleton<IUnitOfWorkManager>(Uow);
            services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
            services.AddSingleton<IOrderReturnEventPublisher>(SuKien);
            services.AddSingleton<IRepository<OrderRefund, Guid>>(LanHoan);
            services.AddSingleton<ISettingProvider>(new SettingGia(new() { [TenChinhSach.TraHang_DoiNhanHangMoiHoan] = doiNhanHang }));
            services.AddSingleton<ICurrentUser>(new NguoiDungDiaChiGia { Id = Ai });
            services.AddSingleton<ICorrelationIdProvider>(new CorrelationGia("corr-1"));
            var lazy = new AbpLazyServiceProvider(services.BuildServiceProvider());
            var xuLy = new OrderReturnService(
                Phieu, Dong, LichSu, rDon, new RepoGia<OrderLine>(), new KhoaPhanTanGia(),
                new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance)) { LazyServiceProvider = lazy };
            Sut = new OrderReturnAppService(Phieu, Dong, xuLy, null!, new CongDiemGia(), LanHoan, Cong, new CorrelationGia("corr-1"))
            {
                LazyServiceProvider = lazy
            };
        }

        public Bo CoGiaoDich(decimal daThu, decimal daHoan = 0m, string tien = "VND")
        {
            Cong.SoDu = new RefundableBalanceDto
            {
                PaymentTransactionId = Guid.NewGuid(), ProviderCode = "vnpay", Currency = tien, CollectedAmount = daThu, RefundedAmount = daHoan
            };
            return this;
        }

        public async Task<OrderReturnDto> TrongUowAsync(Func<Task<OrderReturnDto>> viec)
        {
            using var u = Uow.MoUowNgoai();
            var kq = await viec();
            await u.CompleteAsync();
            return kq;
        }

        public Task<OrderReturnDto> HoanAsync(int lan, decimal soTien, string? chungTu = "UNC-1")
            => TrongUowAsync(() => Sut.GhiNhanHoanTienAsync(
                P.Id, new GhiNhanHoanTienInput { AttemptNo = lan, SoTien = soTien, EvidenceReference = chungTu }));

        public Task<OrderReturnDto> ChotAsync(string? lyDo = "Khách bỏ phần còn lại")
            => TrongUowAsync(() => Sut.ChotTienHoanAsync(P.Id, new ChotTienHoanInput { LyDo = lyDo }));

        /// <summary>Thao tác NÉM đúng mã và không để lại gì.</summary>
        public async Task NemAsync(string ma, Func<Bo, Task> viec)
        {
            var truoc = (P.RefundStatus, P.RefundedAmount, P.Version, LanHoan.SoLanChen, LichSu.SoLanChen, SuKien.DaPhat.Count, Metric.Count);

            Assert.Equal(ma, (await Assert.ThrowsAsync<BusinessException>(() => viec(this))).Code);

            Assert.Equal(truoc, (P.RefundStatus, P.RefundedAmount, P.Version, LanHoan.SoLanChen, LichSu.SoLanChen, SuKien.DaPhat.Count, Metric.Count));
        }
    }

    private static void Dat(object entity, string ten, object? giaTri) => entity.GetType().GetProperty(ten)!.SetValue(entity, giaTri);

    // ── Hoàn tay ─────────────────────────────────────────────────────────────────────────────────

    /// <summary>TC-16, TC-50 (i): 60 % rồi 40 %.</summary>
    [Fact]
    public async Task TC16_TC50_i_hoan_60_roi_40__moi_lan_mot_dong_hai_lich_su_mot_su_kien()
    {
        var bo = new Bo().CoGiaoDich(200_000m);

        var lan1 = await bo.HoanAsync(1, 120_000m, " UNC-1\t");
        Assert.Equal(("Pending", 120_000m, 200_000m, 1), (lan1.RefundStatus, lan1.RefundedAmount, lan1.RefundProposedAmount, lan1.LastRefundAttemptNo));

        bo.Cong.SoDu!.RefundedAmount = 120_000m;
        var lan2 = await bo.HoanAsync(2, 80_000m, "UNC-2");
        Assert.Equal(("Succeeded", 200_000m, 2), (lan2.RefundStatus, lan2.RefundedAmount, lan2.LastRefundAttemptNo));

        var dong = bo.LanHoan.TatCa.OrderBy(x => x.AttemptNo).ToList();
        Assert.Equal([(1, 120_000m, "UNC-1", "RT-1-R1"), (2, 80_000m, "UNC-2", "RT-1-R2")],
            dong.Select(x => (x.AttemptNo, x.Amount, x.EvidenceReference!, x.MerchantReference)));
        Assert.All(dong, x => Assert.Equal(
            (OrderRefundStatus.Succeeded, ReturnRefundMethod.Manual, "vnpay", (Guid?)bo.Cong.SoDu.PaymentTransactionId, (Guid?)bo.Cong.IdDongHoan, "corr-1"),
            (x.Status, x.Method, x.ProviderCode, x.PaymentTransactionId, x.PaymentRefundId, x.CorrelationId)));
        Assert.Equal($"Refund:host:{bo.P.Id}:1", dong[0].IdempotencyKey);

        Assert.Equal([("MANUAL:RT-1:UNC-1", "qa", 120_000m, "corr-1"), ("MANUAL:RT-1:UNC-2", "qa", 80_000m, "corr-1")],
            bo.Cong.DaGhi.Select(x => (x.Reason, x.PerformedBy, x.Amount, x.CorrelationId)));

        var lichSu = bo.LichSu.TatCa.Where(x => x.Axis == "Refund").OrderBy(x => x.VersionAfter).ToList();
        Assert.Equal([(1, 2), (2, 1), (1, 2), (2, 3)], lichSu.Select(x => (x.FromStatus, x.ToStatus)));
        Assert.Equal([("HoanTien", lichSu[1].EventId), ("HoanTien", lichSu[3].EventId)], bo.SuKien.DaPhat.Select(x => (x.Ten, x.Moc.EventId)));
        Assert.Equal(dong, bo.SuKien.LanHoan);
        Assert.Equal(
            ["sales_refunded_minor_units_total|channel=web,result=succeeded|120000", "sales_refunded_minor_units_total|channel=web,result=succeeded|80000"],
            bo.Metric);
    }

    /// <summary>TC-25 (iii), `D-668`: hai lần hoàn tay ⇒ `AggregateVersion` tăng nghiêm ngặt, được phép nhảy số (BR-SAL-006-014).</summary>
    [Fact]
    public async Task TC25_iii_hai_lan_hoan__AggregateVersion_tang_nghiem_ngat_co_nhay_so()
    {
        var bo = new Bo();

        await bo.HoanAsync(1, 120_000m, "UNC-1");
        await bo.HoanAsync(2, 80_000m, "UNC-2");

        var phienBan = bo.SuKien.DaPhat.Select(x => x.Moc.Version).ToList();
        Assert.Equal(2, phienBan.Count);
        Assert.True(phienBan[1] - phienBan[0] > 1, $"phiên bản sự kiện: {string.Join(",", phienBan)}");
        Assert.Equal(bo.P.Version, phienBan[1]);
    }

    /// <summary>TC-52 (i): `Method` theo thao tác, không copy từ phiếu.</summary>
    [Fact]
    public async Task TC52_i_Method_Manual_du_phieu_ghi_Original()
    {
        var bo = new Bo();
        Dat(bo.P, nameof(OrderReturn.RefundMethod), ReturnRefundMethod.Original);

        await bo.HoanAsync(1, 1_000m);

        Assert.Equal(ReturnRefundMethod.Manual, Assert.Single(bo.LanHoan.TatCa).Method);
    }

    [Fact]
    public async Task TC52_ii_gui_lai_cung_lan_cung_noi_dung__tra_ket_qua_cu__0_ghi()
    {
        var bo = new Bo().CoGiaoDich(200_000m);
        await bo.HoanAsync(1, 200_000m);
        var truoc = (bo.P.Version, bo.LichSu.SoLanChen, bo.SuKien.DaPhat.Count, bo.Metric.Count);

        // Phiếu đã `Succeeded`; số tiền chênh dưới một đồng và khoảng trắng quanh chứng từ vẫn là cùng nội dung.
        var dto = await bo.HoanAsync(1, 200_000.4m, "UNC-1\n");

        Assert.Equal(("Succeeded", 200_000m, 1), (dto.RefundStatus, dto.RefundedAmount, dto.LastRefundAttemptNo));
        Assert.Equal(truoc, (bo.P.Version, bo.LichSu.SoLanChen, bo.SuKien.DaPhat.Count, bo.Metric.Count));
        Assert.Single(bo.LanHoan.TatCa);
        Assert.Single(bo.Cong.DaGhi);
    }

    [Theory]
    [InlineData(1, 60_000, "UNC-1")]            // (iii) cùng số, khác tiền
    [InlineData(1, 50_000, "UNC-KHAC")]         // (iii) cùng số, khác chứng từ
    [InlineData(1, 50_000, null)]
    [InlineData(3, 50_000, "UNC-1")]            // (iv) nhảy số
    [InlineData(0, 50_000, "UNC-1")]            // form thiếu ô
    [InlineData(-1, 50_000, "UNC-1")]
    public async Task TC52_iii_iv_sai_so_lan__NEM_Sales_0010__0_ghi(int lan, int soTien, string? chungTu)
    {
        var bo = new Bo().CoGiaoDich(200_000m);
        await bo.HoanAsync(1, 50_000m);

        await bo.NemAsync("eCommerce:Sales:0010", b => b.HoanAsync(lan, soTien, chungTu));

        Assert.Single(bo.Cong.DaGhi);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData("\r\n")]
    public async Task TC33_TC43_thieu_chung_tu__NEM_Return_0013__0_ghi(string? chungTu)
    {
        var bo = new Bo().CoGiaoDich(200_000m);

        await bo.NemAsync("eCommerce:Return:0013", b => b.HoanAsync(1, 1_000m, chungTu));

        Assert.Empty(bo.Cong.DaGhi);
    }

    [Fact]
    public async Task Chung_tu_dai_hon_cot__NEM__khong_cat_bot()
        => await new Bo().NemAsync("eCommerce:Sales:0010", b => b.HoanAsync(1, 1_000m, new string('U', 129)));

    /// <summary>TC-13: số còn hoàn được của giao dịch thấp hơn trần phiếu.</summary>
    [Fact]
    public async Task TC13_vuot_so_da_thu__NEM_Return_0007__0_ghi()
    {
        var bo = new Bo().CoGiaoDich(daThu: 150_000m, daHoan: 50_000m);

        await bo.NemAsync("eCommerce:Return:0007", b => b.HoanAsync(1, 150_000m));
        Assert.Empty(bo.Cong.DaGhi);

        await bo.HoanAsync(1, 100_000m);
        Assert.Equal(100_000m, bo.P.RefundedAmount);
    }

    [Fact]
    public async Task TC43_hai_lan_cong_don_vuot_tran_phieu__NEM_Return_0007()
    {
        var bo = new Bo();
        await bo.HoanAsync(1, 150_000m);

        await bo.NemAsync("eCommerce:Return:0007", b => b.HoanAsync(2, 50_001m));
    }

    [Fact]
    public async Task Phieu_va_giao_dich_khac_tien_te__NEM_Money_0001()
        => await new Bo().CoGiaoDich(200_000m, tien: "USD").NemAsync("eCommerce:Money:0001", b => b.HoanAsync(1, 1_000m));

    /// <summary>TC-56 (i): cổng NÉM thì phiếu không đổi gì.</summary>
    [Fact]
    public async Task TC56_i_cong_NEM_Payment_0011__0_ghi_o_phieu()
    {
        var bo = new Bo().CoGiaoDich(200_000m);
        bo.Cong.NemKhiGhi = new BusinessException("eCommerce:Payment:0011");

        await bo.NemAsync("eCommerce:Payment:0011", b => b.HoanAsync(1, 1_000m));
    }

    /// <summary>TC-50 (iv): đơn không có giao dịch đã thu ⇒ chỉ trần phiếu, dòng hoàn không trỏ giao dịch nào.</summary>
    [Fact]
    public async Task TC50_iv_don_COD__hoan_toi_tran_phieu__khong_ghi_giao_dich()
    {
        var bo = new Bo();

        Assert.Equal("Succeeded", (await bo.HoanAsync(1, 200_000m)).RefundStatus);

        var dong = Assert.Single(bo.LanHoan.TatCa);
        Assert.Equal((null, null, null), (dong.ProviderCode, dong.PaymentTransactionId, dong.PaymentRefundId));
        Assert.Empty(bo.Cong.DaGhi);
    }

    /// <summary>TC-50 (vii), TC-55 (iii)(vi).</summary>
    [Theory]
    [InlineData(ReturnGoodsStatus.Awaiting, "true")]
    [InlineData(ReturnGoodsStatus.PartiallyReceived, "true")]
    [InlineData(ReturnGoodsStatus.NotReturned, "true")]
    [InlineData(ReturnGoodsStatus.NotReturned, "false")]
    [InlineData(ReturnGoodsStatus.Awaiting, "khong-doc-duoc")]
    [InlineData(ReturnGoodsStatus.Awaiting, null)]
    public async Task TC50_vii_TC55_hang_chua_ve_du__NEM_Sales_0010__0_ghi(ReturnGoodsStatus hang, string? thietLap)
    {
        var bo = new Bo(hang, thietLap).CoGiaoDich(200_000m);

        await bo.NemAsync("eCommerce:Sales:0010", b => b.HoanAsync(1, 1_000m));

        Assert.Empty(bo.Cong.DaGhi);
    }

    [Theory]
    [InlineData(ReturnGoodsStatus.Awaiting)]
    [InlineData(ReturnGoodsStatus.PartiallyReceived)]
    public async Task Khong_doi_nhan_hang__hoan_som_duoc(ReturnGoodsStatus hang)
        => Assert.Equal("Pending", (await new Bo(hang, "false").HoanAsync(1, 1_000m)).RefundStatus);

    /// <summary>TC-54 (i)(iii): chỉ cần một cột phân bổ `NULL`.</summary>
    [Theory]
    [InlineData(nameof(OrderReturnLine.OrderDiscountAllocatedSnapshot), true)]
    [InlineData(nameof(OrderReturnLine.OrderTaxAllocatedSnapshot), true)]
    [InlineData(nameof(OrderReturnLine.OrderDiscountAllocatedSnapshot), false)]
    [InlineData(nameof(OrderReturnLine.OrderTaxAllocatedSnapshot), false)]
    public async Task TC54_phieu_cu_sai_tien__NEM_Sales_0010__0_ghi(string cotNull, bool hoan)
    {
        var bo = new Bo().CoGiaoDich(200_000m);
        Dat(bo.Dong.TatCa.Single(), cotNull, null);

        await bo.NemAsync("eCommerce:Sales:0010", b => hoan ? b.HoanAsync(1, 1_000m) : b.ChotAsync());

        Assert.Empty(bo.Cong.DaGhi);
    }

    /// <summary>TC-18 và `D-657`: hấp thụ, hoặc lần trước chưa rõ ⇒ cấm cả hoàn lẫn chốt.</summary>
    [Theory]
    [InlineData(ReturnRefundStatus.Succeeded)]
    [InlineData(ReturnRefundStatus.NotRequired)]
    [InlineData(ReturnRefundStatus.Processing)]
    [InlineData(ReturnRefundStatus.Unknown)]
    public async Task TC18_TC50_f_truc_tien_khong_mo__NEM_Sales_0010(ReturnRefundStatus trangThai)
    {
        var bo = new Bo().CoGiaoDich(200_000m);
        Dat(bo.P, nameof(OrderReturn.RefundStatus), trangThai);

        await bo.NemAsync("eCommerce:Sales:0010", b => b.HoanAsync(1, 1_000m));
        await bo.NemAsync("eCommerce:Sales:0010", b => b.ChotAsync());
    }

    /// <summary>Dòng `OrdRefunds` còn chạy/chưa rõ thì cấm, kể cả khi trục tiền của phiếu nói khác.</summary>
    [Theory]
    [InlineData(OrderRefundStatus.Processing)]
    [InlineData(OrderRefundStatus.Unknown)]
    public async Task Con_dong_hoan_chua_ro__NEM_Sales_0010(OrderRefundStatus trangThai)
    {
        var bo = new Bo();
        await bo.HoanAsync(1, 50_000m);
        Dat(bo.LanHoan.TatCa.Single(), nameof(OrderRefund.Status), trangThai);

        await bo.NemAsync("eCommerce:Sales:0010", b => b.HoanAsync(2, 1_000m));
        await bo.NemAsync("eCommerce:Sales:0010", b => b.ChotAsync());
    }

    /// <summary>Thứ tự kiểm `SAL-006-arch` §5.5: sai nhiều điều cùng lúc thì ra mã của bước **đầu tiên**.</summary>
    [Fact]
    public async Task Thu_tu_kiem__chung_tu_truoc_tran__hang_truoc_chung_tu()
    {
        await new Bo().NemAsync("eCommerce:Return:0013", b => b.HoanAsync(1, 999_000m, " "));
        await new Bo(ReturnGoodsStatus.Awaiting).NemAsync("eCommerce:Sales:0010", b => b.HoanAsync(1, 999_000m, " "));
    }

    // ── Chốt tiền hoàn (TC-50 (iii)) ─────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(ReturnRefundStatus.Pending, 0, "NotRequired")]
    [InlineData(ReturnRefundStatus.Failed, 0, "NotRequired")]
    [InlineData(ReturnRefundStatus.Pending, 50_000, "Succeeded")]
    [InlineData(ReturnRefundStatus.Failed, 50_000, "Succeeded")]
    public async Task TC50_iii_abcd_chot_tien__mot_dong_lich_su__khong_su_kien(ReturnRefundStatus tu, int daHoan, string den)
    {
        var bo = new Bo();
        if (daHoan > 0)
        {
            await bo.HoanAsync(1, daHoan);
        }

        Dat(bo.P, nameof(OrderReturn.RefundStatus), tu);
        var (version, soLichSu, soSuKien) = (bo.P.Version, bo.LichSu.SoLanChen, bo.SuKien.DaPhat.Count);

        Assert.Equal((den, (decimal)daHoan), ((await bo.ChotAsync(" Khách bỏ ")).RefundStatus, bo.P.RefundedAmount));

        Assert.Equal((version + 1, soLichSu + 1, soSuKien), (bo.P.Version, bo.LichSu.SoLanChen, bo.SuKien.DaPhat.Count));
        var ls = bo.LichSu.TatCa.Single(x => x.VersionAfter == bo.P.Version);
        Assert.Equal(("Refund", "CHOT_TIEN_HOAN", "Khách bỏ"), (ls.Axis, ls.ReasonCode, ls.ReasonText));
        bo.P.Dong("Staff", Ai, DateTime.UtcNow);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  \t")]
    public async Task TC50_iii_e_chot_thieu_ly_do__NEM_Sales_0010(string? lyDo)
        => await new Bo().NemAsync("eCommerce:Sales:0010", b => b.ChotAsync(lyDo));

    /// <summary>Chốt tiền không chi tiền ⇒ không đòi hàng đã về (`SAL-006-arch` §5.5); phiếu vẫn không đóng được.</summary>
    [Fact]
    public async Task Chot_khi_hang_chua_ve__duoc__nhung_khong_dong_duoc()
    {
        var bo = new Bo(ReturnGoodsStatus.Awaiting);

        Assert.Equal("NotRequired", (await bo.ChotAsync()).RefundStatus);
        Assert.Equal("eCommerce:Sales:0010", Assert.Throws<BusinessException>(() => bo.P.Dong("Staff", Ai, DateTime.UtcNow)).Code);
    }

    // ── Đóng phiếu: metric + sự kiện ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task Dong_phieu__metric_blocked_refund_roi_closed__mot_su_kien()
    {
        var bo = new Bo();
        await Assert.ThrowsAsync<BusinessException>(() => bo.TrongUowAsync(() => bo.Sut.DongAsync(bo.P.Id)));
        await bo.ChotAsync();
        await bo.TrongUowAsync(() => bo.Sut.DongAsync(bo.P.Id));
        await Assert.ThrowsAsync<BusinessException>(() => bo.TrongUowAsync(() => bo.Sut.DongAsync(bo.P.Id)));      // đã đóng ⇒ không đếm

        Assert.Equal(
            ["sales_return_closed_total|channel=web,result=blocked_refund|1", "sales_return_closed_total|channel=web,result=closed|1"], bo.Metric);
        Assert.Equal("Dong", Assert.Single(bo.SuKien.DaPhat).Ten);
    }

    [Fact]
    public async Task Dong_phieu_hang_chua_ve__metric_blocked_goods()
    {
        var bo = new Bo(ReturnGoodsStatus.PartiallyReceived);

        await Assert.ThrowsAsync<BusinessException>(() => bo.TrongUowAsync(() => bo.Sut.DongAsync(bo.P.Id)));

        Assert.Equal(["sales_return_closed_total|channel=web,result=blocked_goods|1"], bo.Metric);
    }

    /// <summary>UoW không commit ⇒ không đếm tiền đã hoàn.</summary>
    [Fact]
    public async Task UoW_khong_commit__khong_dem_metric()
    {
        var bo = new Bo();
        using (bo.Uow.MoUowNgoai())
        {
            await bo.Sut.GhiNhanHoanTienAsync(bo.P.Id, new GhiNhanHoanTienInput { AttemptNo = 1, SoTien = 1_000m, EvidenceReference = "U" });
        }

        Assert.Empty(bo.Metric);
    }

    // ── 6 sự kiện ────────────────────────────────────────────────────────────────────────────────

    /// <summary>Danh sách trường **đóng** (`SAL-006` §7.1 + khuôn `XC-002` BR-020): thêm trường phải sửa tài liệu trước.</summary>
    [Fact]
    public void ETO_danh_sach_truong_dong__deu_la_thong_bao()
    {
        string[] chung = ["AggregateVersion", "ChannelCode", "CorrelationId", "EventId", "OccurredOn", "OrderId", "ReturnId", "TenantId"];
        var rieng = new Dictionary<Type, string[]>
        {
            [typeof(OrderReturnRequestedEto)] = ["Lines", "ReasonCode"],
            [typeof(OrderReturnApprovedEto)] = ["ApprovedBy", "Lines", "ReasonCode", "RefundExpectedAmount"],
            [typeof(OrderReturnRejectedEto)] = ["Lines", "ReasonCode"],
            [typeof(OrderReturnReceivedEto)] = ["Lines", "ReceiptRevision", "WarehouseId"],
            [typeof(OrderReturnedEto)] = ["ClosureKind", "Lines", "RefundCurrency", "RefundedAmount", "TaxRefundedAmount"],
            [typeof(RefundIssuedEto)] = ["Amount", "Currency", "Method", "ProviderRefundId", "RefundId"]
        };

        Assert.Equal(rieng.Keys.OrderBy(x => x.Name), typeof(OrderReturnEtoBase).Assembly.GetTypes()
            .Where(t => t is { IsAbstract: false } && typeof(OrderReturnEtoBase).IsAssignableFrom(t)).OrderBy(x => x.Name));
        foreach (var (eto, truong) in rieng)
        {
            Assert.True(typeof(INotificationEvent).IsAssignableFrom(eto), eto.Name);
            Assert.Equal(chung.Concat(truong).Order(StringComparer.Ordinal), eto.GetProperties().Select(p => p.Name).Order(StringComparer.Ordinal));
        }

        Assert.Equal(["Disposition", "OrderLineId", "ReceivedQuantity", "Sku"],
            typeof(OrderReturnReceivedLineEto).GetProperties().Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Publisher__du_truong_chung__qua_outbox()
    {
        var bo = new Bo();
        await bo.HoanAsync(1, 60_000m);
        var bus = new EventBusGia();
        var sut = new OrderReturnEventPublisher(bus, new CorrelationGia("corr-9"));
        var moc = new MocSuKienPhieuTra(Guid.NewGuid(), 7, new DateTime(2026, 12, 25, 0, 0, 0, DateTimeKind.Utc));
        var dong = bo.Dong.TatCa.ToList();

        await sut.DaYeuCauAsync(bo.P, dong, moc);
        await sut.DaDuyetAsync(bo.P, dong, moc, Ai);
        await sut.DaTuChoiAsync(bo.P, dong, moc, "TU_CHOI_TRA");
        await sut.DaNhanHangAsync(bo.P, dong, moc);
        await sut.DaDongAsync(bo.P, dong, moc);
        await sut.DaHoanTienAsync(bo.P, bo.LanHoan.TatCa.Single(), moc);

        Assert.Equal(6, bus.DaPhat.Count);
        Assert.All(bus.DaPhat, x =>
        {
            var e = Assert.IsAssignableFrom<OrderReturnEtoBase>(x.DuLieu);
            Assert.True(x.UseOutbox);
            Assert.Equal((moc.EventId, 7L, moc.AtUtc, bo.P.Id, bo.P.OrderId, "web", "corr-9"),
                (e.EventId, e.AggregateVersion, e.OccurredOn, e.ReturnId, e.OrderId, e.ChannelCode, e.CorrelationId));
        });
        Assert.Equal((200_000m, (Guid?)Ai), (((OrderReturnApprovedEto)bus.DaPhat[1].DuLieu).RefundExpectedAmount, ((OrderReturnApprovedEto)bus.DaPhat[1].DuLieu).ApprovedBy));
        Assert.Equal("TU_CHOI_TRA", ((OrderReturnRejectedEto)bus.DaPhat[2].DuLieu).ReasonCode);
        Assert.Equal((1, 2, "Restock"), (((OrderReturnReceivedEto)bus.DaPhat[3].DuLieu).ReceiptRevision,
            ((OrderReturnReceivedEto)bus.DaPhat[3].DuLieu).Lines[0].ReceivedQuantity, ((OrderReturnReceivedEto)bus.DaPhat[3].DuLieu).Lines[0].Disposition));
        Assert.Equal((60_000m, "VND", "Manual"), (((RefundIssuedEto)bus.DaPhat[5].DuLieu).Amount,
            ((RefundIssuedEto)bus.DaPhat[5].DuLieu).Currency, ((RefundIssuedEto)bus.DaPhat[5].DuLieu).Method));
    }

    // ── Xung đột khi khoá không che được ─────────────────────────────────────────────────────────

    private sealed class LoiTrung(string tenIndex) : System.Data.Common.DbException("trung khoa")
    {
        public override string SqlState => "23505";
        public string ConstraintName => tenIndex;
    }

    [Theory]
    [InlineData("IX_OrdRefunds_TenantId_ReturnId_AttemptNo", true)]
    [InlineData("IX_OrdRefunds_TenantId_IdempotencyKey", true)]
    [InlineData("IX_OrdRefunds_TenantId_ReturnId_Open", true)]
    [InlineData("IX_PayRefunds_KhongLienQuan", false)]
    public void Trung_unique_lan_hoan__la_xung_dot_phien_ban(string tenIndex, bool xungDot)
        => Assert.Equal(xungDot, OrderReturnService.LaXungDotPhienBan(new InvalidOperationException("boc", new LoiTrung(tenIndex))));

    [Fact]
    public async Task Man_MVC__chung_tu_hoac_ly_do_qua_dai__khong_goi_app_service()
    {
        var uow = new UowDem();
        var man = WebTraHangRollbackTests.GanTempData(
            new TraHangController(MvcGia.Nem<IOrderReturnAppService>(), null!, null!, uow, null!));

        await man.GhiNhanHoanTien(Guid.NewGuid(), "1000", new string('U', 129), 1, null);
        await man.ChotTienHoan(Guid.NewGuid(), new string('a', 513), null);

        Assert.Equal(0, uow.SoLanRollback);
        Assert.DoesNotContain(MvcGia.Ma, (string)man.TempData["LoiTraHang"]!, StringComparison.Ordinal);

        // Đúng ngưỡng thì đi tiếp xuống app service.
        await man.GhiNhanHoanTien(Guid.NewGuid(), "1000", new string('U', 128), 1, null);
        await man.ChotTienHoan(Guid.NewGuid(), new string('a', 512), null);
        Assert.Equal(2, uow.SoLanRollback);
    }

    // ── Màn MVC ──────────────────────────────────────────────────────────────────────────────────

    public class BatHoan : DispatchProxy
    {
        internal GhiNhanHoanTienInput? Nhan { get; private set; }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            Nhan = (GhiNhanHoanTienInput)args![1]!;
            return Task.FromResult(new OrderReturnDto { ReturnNumber = "RT-1", RefundCurrency = "VND" });
        }
    }

    [Theory]
    [InlineData("1000.50", " UNC-1 ", 3, true)]
    [InlineData("0", "UNC-1", 3, false)]
    [InlineData("1000", null, 3, true)]         // thiếu chứng từ ⇒ để app service ra `Return:0013`
    public async Task Man_MVC__gui_chung_tu_va_attemptNo(string soTien, string? chungTu, int lan, bool goi)
    {
        var app = DispatchProxy.Create<IOrderReturnAppService, BatHoan>();
        var man = WebTraHangRollbackTests.GanTempData(new TraHangController(app, null!, null!, new UowDem(), null!));

        await man.GhiNhanHoanTien(Guid.NewGuid(), soTien, chungTu, lan, null);

        var nhan = ((BatHoan)(object)app).Nhan;
        Assert.Equal(goi, nhan is not null);
        if (nhan is not null)
        {
            Assert.Equal((lan, decimal.Parse(soTien, System.Globalization.CultureInfo.InvariantCulture), chungTu?.Trim()),
                (nhan.AttemptNo, nhan.SoTien, nhan.EvidenceReference));
        }
    }

    [Theory]
    [InlineData("Requested", "Awaiting", "Pending", true, false, false)]
    [InlineData("Approved", "PartiallyReceived", "Pending", true, false, false)]
    [InlineData("Approved", "PartiallyReceived", "Pending", false, true, false)]
    [InlineData("Approved", "NotReturned", "Pending", false, false, false)]
    [InlineData("Received", "Received", "Pending", true, true, true)]
    [InlineData("Received", "Received", "Failed", true, true, true)]
    [InlineData("Received", "Received", "Unknown", true, false, false)]
    [InlineData("Received", "Received", "Succeeded", true, false, false)]
    public async Task Man_MVC_HTML__form_hoan_va_chot_chi_hien_khi_lam_duoc(
        string trangThai, string hang, string tien, bool doiNhanHang, bool coHoan, bool coChot)
    {
        var phieu = new OrderReturnDto
        {
            Id = Guid.NewGuid(), OrderId = Guid.NewGuid(), ReturnNumber = "RT-1", ChannelCode = "web", Status = trangThai, GoodsStatus = hang,
            RefundStatus = tien, ReasonCode = "HANG_LOI", RefundCurrency = "VND", RefundProposedAmount = 200_000m, LastRefundAttemptNo = 2
        };

        Task<string> Ve(bool quyen) => DonHangControllerTraHangTests.RenderViewAsync(
            "/Views/TraHang/Index.cshtml", new List<OrderReturnDto> { phieu }, ("CoQuyenHoanTien", quyen), ("DoiNhanDuHang", doiNhanHang),
            ("CoQuyenDuyet", true), ("CoQuyenDong", true));
        var html = await Ve(true);

        Assert.Equal(coHoan, html.Contains("name=\"soTien\"", StringComparison.Ordinal));
        Assert.Equal(coHoan, html.Contains("name=\"chungTu\"", StringComparison.Ordinal));
        Assert.Equal(coHoan, html.Contains("name=\"attemptNo\" value=\"3\"", StringComparison.Ordinal));
        Assert.Equal(coChot, html.Contains($"nut-chot-tien-{phieu.Id}", StringComparison.Ordinal));

        var khongQuyen = await Ve(false);
        Assert.DoesNotContain("name=\"soTien\"", khongQuyen, StringComparison.Ordinal);
        Assert.DoesNotContain("nut-chot-tien-", khongQuyen, StringComparison.Ordinal);
    }
}
