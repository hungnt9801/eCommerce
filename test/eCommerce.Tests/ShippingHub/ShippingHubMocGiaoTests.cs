using System.Reflection;
using eCommerce.ShippingHub.Deliveries;
using eCommerce.ShippingHub.Events;
using eCommerce.ShippingHub.Shipments;
using eCommerce.Tests.Pricing.HaTang;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Linq;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-002` `TC-58` (ghi mốc giao, phần domain — gồm `REP-002` `TC-42` ①②③④⑧) và phần không cần DB của `TC-59` (<see cref="IDeliveredShipmentReader"/>), `D-567`.
/// Cột/log qua reconciler ⇒ <c>ShippingHubW212dHostTests</c>; CHECK, tenant, thứ tự `uuid` ⇒ <c>ShippingHubMocGiaoHostTests</c>.
/// </summary>
public class ShippingHubMocGiaoTests
{
    private static readonly DateTime Tao = new(2026, 11, 28, 3, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = new(2026, 12, 1, 2, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime MocHang = new(2026, 11, 30, 16, 30, 0, DateTimeKind.Utc); // 23:30 30/11 giờ VN

    private static void Dat(Shipment s, string ten, object? v) => typeof(Shipment).GetProperty(ten, BindingFlags.Public | BindingFlags.Instance)!.SetValue(s, v);

    private static Shipment VanDon(ShipmentStatus status = ShipmentStatus.OutForDelivery, Guid? orderId = null)
    {
        var don = orderId ?? Guid.NewGuid();
        var s = new Shipment(Guid.NewGuid(), null, don, "DH", 1, "pos", "ghn", ShipmentCodes.TaoClientOrderCode(don, 1), 250_000m, "VND", Tao);
        Dat(s, nameof(Shipment.Status), status);
        Dat(s, nameof(Shipment.ProviderTrackingCode), "TRK");
        return s;
    }

    private static IReadOnlyList<ShipmentDeliveredEto> EtoDaGiao(Shipment s, ProviderEventDecision d, DateTime? mocHang)
    {
        var ev = new ShipmentEvent(Guid.NewGuid(), null, s.ProviderCode, "E1", "TRK", "delivered", mocHang, Now, new string('a', 64), 1, "{}", null, null);
        return ShipmentEtoFactory.ForProviderEvent(s, d, ev).OfType<ShipmentDeliveredEto>().ToList();
    }

    /// <summary>TC-58 (a)–(d): mốc giao = mốc hãng đã kẹp; ETO vẫn mang thời điểm xác nhận.</summary>
    [Theory]
    [InlineData("a: mốc hãng hợp lệ", "2026-11-30T16:30:00Z", "2026-11-30T16:30:00Z")]
    [InlineData("b: không có mốc hãng", null, "2026-12-01T02:00:00Z")]
    [InlineData("c: mốc hãng ở tương lai", "2026-12-01T09:00:00Z", "2026-12-01T02:00:00Z")]
    [InlineData("d: mốc hãng trước lúc tạo", "2026-11-28T02:59:59Z", null)]
    [InlineData("d biên: mốc hãng đúng lúc tạo", "2026-11-28T03:00:00Z", "2026-11-28T03:00:00Z")]
    public void TC58_TC42_doi_soat_Delivered_ghi_moc_giao_da_kep(string ca, string? hang, string? mong)
    {
        static DateTime? Utc(string? x) => x is null ? null : DateTimeOffset.Parse(x, System.Globalization.CultureInfo.InvariantCulture).UtcDateTime;
        var s = VanDon();

        var d = s.ApplyProviderEvent(ShipmentStatus.Delivered, ShipmentStatusSource.Reconciliation, "delivered", Utc(hang), Now, false, Now);

        Assert.True(Utc(mong) == s.ProviderDeliveredAtUtc, $"{ca}: {s.ProviderDeliveredAtUtc:O}");
        Assert.Equal(Now, s.ConfirmedAtUtc);
        Assert.Equal(Now, Assert.Single(EtoDaGiao(s, d, Utc(hang))).DeliveredAtUtc);
    }

    /// <summary>
    /// TC-42 ③ (<c>REP-002-arch</c> §3.1): mốc giao kẹp theo <c>receivedAtUtc</c> TRƯỚC, rồi mới theo <c>nowUtc</c>. Nhận trước <c>nowUtc</c> 1 phút để hai lần kẹp cho kết quả
    /// khác nhau — dùng mốc thô của hãng (hoặc <c>nowUtc</c> khi hãng trống) thay cho mốc đã kẹp ⇒ đỏ.
    /// </summary>
    [Theory]
    [InlineData(null)]      // hãng không gửi mốc
    [InlineData(-30)]       // mốc hãng sau lúc nhận, trước nowUtc
    [InlineData(3600)]      // mốc hãng ở tương lai
    public void TC42_3_moc_giao_kep_theo_receivedAtUtc_khong_dung_moc_tho(int? giayLechHang)
    {
        var s = VanDon();
        var nhan = Now.AddMinutes(-1);
        DateTime? hang = giayLechHang is { } giay ? Now.AddSeconds(giay) : null;

        s.ApplyProviderEvent(ShipmentStatus.Delivered, ShipmentStatusSource.Reconciliation, "delivered", hang, nhan, false, Now);

        Assert.Equal((nhan, Now), (s.ProviderDeliveredAtUtc, s.ConfirmedAtUtc));
    }

    /// <summary>TC-58 (e)(f) / TC-42 ⑧: <c>Returned</c>, webhook và <c>Pull</c> không đặt mốc giao, 0 <c>ShipmentDeliveredEto</c>.</summary>
    [Theory]
    [InlineData(ShipmentStatus.Returning, ShipmentStatus.Returned, ShipmentStatusSource.Reconciliation)]
    [InlineData(ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered, ShipmentStatusSource.Webhook)]
    [InlineData(ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered, ShipmentStatusSource.Pull)]
    public void TC58_e_f_dich_hoac_nguon_khac_khong_dat_moc_giao(ShipmentStatus tu, ShipmentStatus dich, ShipmentStatusSource nguon)
    {
        var s = VanDon(tu);

        var d = s.ApplyProviderEvent(dich, nguon, "x", MocHang, Now, false, Now);

        Assert.Null(s.ProviderDeliveredAtUtc);
        Assert.Empty(EtoDaGiao(s, d, MocHang));
    }

    [Fact]
    public void TC58_g_ConfirmFromReconciliation_Delivered_ghi_bang_ConfirmedAtUtc__Returned_khong_ghi()
    {
        var giao = VanDon();
        Dat(giao, nameof(Shipment.LastProviderEventAtUtc), MocHang); // đã có mốc của sự kiện trước: KHÔNG được lấy làm mốc giao
        var d = giao.ConfirmFromReconciliation(ShipmentStatus.Delivered, Now);
        Assert.Equal((Now, Now), (giao.ProviderDeliveredAtUtc, giao.ConfirmedAtUtc));
        Assert.Equal(Now, Assert.Single(EtoDaGiao(giao, d, null)).DeliveredAtUtc);

        var hoan = VanDon(ShipmentStatus.Returning);
        hoan.ConfirmFromReconciliation(ShipmentStatus.Returned, Now);
        Assert.Null(hoan.ProviderDeliveredAtUtc);
    }

    /// <summary>TC-58 (h): webhook mốc 10:05 đã áp, đối soát <c>Delivered</c> mốc 10:00 ⇒ mốc giao 10:00. Đỏ nếu lấy <c>LastProviderEventAtUtc</c>.</summary>
    [Fact]
    public void TC58_h_moc_giao_la_moc_cua_lan_xac_nhan_khong_phai_LastProviderEventAtUtc()
    {
        var s = VanDon(ShipmentStatus.InTransit);
        var m1005 = MocHang.AddMinutes(5);
        s.ApplyProviderEvent(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, "out", m1005, m1005, false, m1005);

        var d = s.ApplyProviderEvent(ShipmentStatus.Delivered, ShipmentStatusSource.Reconciliation, "delivered", MocHang, Now, false, Now);

        Assert.Equal(MocHang, s.ProviderDeliveredAtUtc);
        Assert.Equal(m1005, s.LastProviderEventAtUtc);
        Assert.Equal(Now, Assert.Single(EtoDaGiao(s, d, MocHang)).DeliveredAtUtc);
    }

    /// <summary>TC-58 (i): <c>receivedAtUtc</c> sau <c>nowUtc</c> 1 phút, không mốc hãng ⇒ kẹp về <c>nowUtc</c>. Đỏ nếu bỏ kẹp.</summary>
    [Fact]
    public void TC58_i_nhan_sau_now_thi_kep_ve_ConfirmedAtUtc()
    {
        var s = VanDon();

        var d = s.ApplyProviderEvent(ShipmentStatus.Delivered, ShipmentStatusSource.Reconciliation, "delivered", null, Now.AddMinutes(1), false, Now);

        Assert.Equal((Now, Now), (s.ProviderDeliveredAtUtc, s.ConfirmedAtUtc));
        Assert.Equal(Now, Assert.Single(EtoDaGiao(s, d, null)).DeliveredAtUtc);
    }

    [Fact]
    public void BB13_ProviderDeliveredAtUtc_setter_private()
        => Assert.True(typeof(Shipment).GetProperty(nameof(Shipment.ProviderDeliveredAtUtc))!.SetMethod!.IsPrivate);

    // ═════════════════════════ TC-59 — cổng đọc, phần không cần DB ═════════════════════════

    private static readonly DateTime Tu = new(2026, 11, 29, 17, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Den = Tu.AddDays(1);

    /// <summary>Repo <c>null</c>: chạm truy vấn là <see cref="NullReferenceException"/> ⇒ ném <see cref="ArgumentException"/> chứng minh 0 truy vấn.</summary>
    private static DeliveredShipmentReader KhongCoDb() => new(null!, null!);

    [Fact]
    public void TC59_cong_doc_khong_phai_app_service_o_Application_Contracts()
    {
        var t = typeof(IDeliveredShipmentReader);
        Assert.Equal(("eCommerce.ShippingHub.Application.Contracts", "eCommerce.ShippingHub.Deliveries"), (t.Assembly.GetName().Name, t.Namespace));
        Assert.Empty(t.GetInterfaces());
        Assert.False(typeof(IApplicationService).IsAssignableFrom(typeof(DeliveredShipmentReader)));
        Assert.False(typeof(IRemoteService).IsAssignableFrom(typeof(DeliveredShipmentReader)));
    }

    public static TheoryData<string, GetDeliveredShipmentPageInput> TrangSai()
    {
        GetDeliveredShipmentPageInput G(DateTime? tu = null, DateTime? den = null, int size = 1000, DateTime? sau = null, Guid? sauId = null)
            => new() { FromUtc = tu ?? Tu, ToUtc = den ?? Den, PageSize = size, AfterConfirmedAtUtc = sau, AfterShipmentId = sauId };
        return new()
        {
            { "From Local", G(tu: DateTime.SpecifyKind(Tu, DateTimeKind.Local)) },
            { "To Unspecified", G(den: DateTime.SpecifyKind(Den, DateTimeKind.Unspecified)) },
            { "After Local", G(sau: DateTime.SpecifyKind(Tu, DateTimeKind.Local), sauId: Guid.NewGuid()) },
            { "From = To", G(den: Tu) },
            { "From > To", G(tu: Den, den: Tu) },
            { "chỉ AfterConfirmedAtUtc", G(sau: Tu) },
            { "chỉ AfterShipmentId", G(sauId: Guid.NewGuid()) },
            { "PageSize 0", G(size: 0) },
            { "PageSize 1001", G(size: 1001) },
        };
    }

    [Theory]
    [MemberData(nameof(TrangSai))]
    public async Task TC59_trang_dau_vao_sai_NEM_ArgumentException_0_truy_van(string ca, GetDeliveredShipmentPageInput input)
    {
        var ex = await Record.ExceptionAsync(() => KhongCoDb().GetPageAsync(input));
        Assert.True(ex is ArgumentException, $"{ca}: {ex?.GetType().Name ?? "không ném"}");
    }

    [Fact]
    public async Task TC59_theo_don_dau_vao_sai_NEM_ArgumentException_0_truy_van()
    {
        var trung = Guid.NewGuid();
        foreach (var (ca, ds) in new (string, Guid[]?)[]
                 {
                     ("null", null), ("rỗng", []), ("1001 đơn", [.. Enumerable.Range(0, 1001).Select(_ => Guid.NewGuid())]), ("trùng", [trung, Guid.NewGuid(), trung]),
                 })
        {
            var ex = await Record.ExceptionAsync(() => KhongCoDb().GetByOrderIdsAsync(ds!));
            Assert.True(ex is ArgumentException, $"{ca}: {ex?.GetType().Name ?? "không ném"}");
        }
    }

    [Fact]
    public async Task TC59_loc_Delivered_Reconciliation_nua_khoang_va_bien_hop_le()
    {
        var repo = new RepoGia<Shipment>();
        Shipment Them(DateTime xacNhan, DateTime? moc, ShipmentStatus st = ShipmentStatus.Delivered, ShipmentStatusSource nguon = ShipmentStatusSource.Reconciliation)
        {
            var s = VanDon(st);
            Dat(s, nameof(Shipment.StatusSource), nguon);
            Dat(s, nameof(Shipment.ConfirmedAtUtc), xacNhan);
            Dat(s, nameof(Shipment.ProviderDeliveredAtUtc), moc);
            repo.Them(s);
            return s;
        }

        var dauKy = Them(Tu, null);
        var caHai = Them(Tu.AddHours(2), Tu.AddHours(1));
        var theoMoc = Them(Den.AddHours(5), Den.AddTicks(-10));
        var bienTraiTheoMoc = Them(Den.AddHours(6), Tu);           // biên trái của vế mốc giao GỒM
        var bienPhai = Them(Den, Den);                             // biên phải KHÔNG gồm
        var truocKy = Them(Tu.AddTicks(-10), Tu.AddDays(-1));
        Them(Tu.AddHours(1), null, ShipmentStatus.Returned);
        Them(Tu.AddHours(1), null, nguon: ShipmentStatusSource.Webhook); // CHECK BR-004 chặn ở DB; bộ lọc vẫn phải tự đúng
        var reader = new DeliveredShipmentReader(repo, new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()));

        var trang = await reader.GetPageAsync(new GetDeliveredShipmentPageInput { FromUtc = Tu, ToUtc = Den });

        Assert.False(trang.HasMore);
        Assert.Equal([dauKy.Id, caHai.Id, theoMoc.Id, bienTraiTheoMoc.Id], trang.Items.Select(i => i.ShipmentId));
        Assert.Equal([Tu, Tu.AddHours(1), Den.AddTicks(-10), Tu], trang.Items.Select(i => i.DeliveryEventAtUtc)); // mốc NULL ⇒ ConfirmedAtUtc

        // Theo đơn: cùng bộ lọc Delivered + Reconciliation, KHÔNG có cửa sổ thời gian.
        var theoDon = await reader.GetByOrderIdsAsync([.. repo.TatCa.Select(s => s.OrderId)]);
        Assert.Equal([truocKy.Id, dauKy.Id, caHai.Id, bienPhai.Id, theoMoc.Id, bienTraiTheoMoc.Id], theoDon.Select(i => i.ShipmentId));

        Assert.Empty(await reader.GetByOrderIdsAsync([.. Enumerable.Range(0, 1000).Select(_ => Guid.NewGuid())]));
    }
}
