using System.Reflection;
using eCommerce.Kernel.Events;
using eCommerce.ShippingHub.Events;
using eCommerce.ShippingHub.Shipments;
using eCommerce.ShippingHub.Webhooks;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.DependencyInjection;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-002` lát `W21-2c2` (phiên `N251`, vai `qa`, lượt 1) — tầng UNIT của B2: <b>TC-48 (a)</b> (phân loại 4 ETO bằng reflection, ngoại lệ đúng {FromStatus}),
/// <b>TC-36</b> (đích không đến được vẫn NÉM; ca <c>(Created, Cancelled, Reconciliation)</c> ⇒ Applied và ETO chỉ <c>ShipmentStatusChanged</c>),
/// <c>ShipmentEtoFactory</c> (IgnoredStale/PendingConfirmation/Unchanged ⇒ 0 ETO; Delivered/Returned CHỈ khi Reconciliation; webhook KHÔNG BAO GIỜ phát Delivered/Returned — BR-004),
/// <c>CarrierStatusMapper</c> (đối số, UTC), kiến trúc <c>ShipmentEventProcessor</c> (P10). Phần chạy trên PostgreSQL thật nằm ở <c>ShippingHubWebhookB2HostTests</c> (integration).
/// </summary>
public class ShippingHubWebhookB2Tests
{
    private static readonly DateTime T0 = new(2026, 12, 14, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = new(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);
    private const string Err0205 = "eCommerce:Shipping:0205";

    private static void Dat(Shipment s, string thuocTinh, object? giaTri)
        => typeof(Shipment).GetProperty(thuocTinh, BindingFlags.Public | BindingFlags.Instance)!.SetValue(s, giaTri);

    private static Shipment VanDon(ShipmentStatus status, ShipmentStatusSource? nguon = null, DateTime? mocCuoi = null, string tracking = "TRK-B2-1", DateTime? daXacNhan = null)
    {
        var orderId = Guid.NewGuid();
        var s = new Shipment(Guid.NewGuid(), Guid.NewGuid(), orderId, "DH-B2", 1, "pos", "ghn",
            ShipmentCodes.TaoClientOrderCode(orderId, 1), codAmount: 250000m, codCurrency: "VND", T0);
        var laCuoi = status is ShipmentStatus.Delivered or ShipmentStatus.Returned;
        Dat(s, nameof(Shipment.Status), status);
        Dat(s, nameof(Shipment.StatusSource), nguon ?? (laCuoi ? ShipmentStatusSource.Reconciliation : ShipmentStatusSource.Webhook));
        Dat(s, nameof(Shipment.ProviderTrackingCode), tracking);
        Dat(s, nameof(Shipment.LastProviderEventAtUtc), mocCuoi);
        Dat(s, nameof(Shipment.ConfirmedAtUtc), daXacNhan ?? (laCuoi ? T0 : null));
        return s;
    }

    private static ShipmentEvent Su(DateTime? xayRa = null, string correlation = "corr-b2")
        => new(Guid.NewGuid(), null, "ghn", "EVT-" + Guid.NewGuid().ToString("N"), "TRK-B2-1", "picked", xayRa, Now.AddMinutes(-1), new string('a', 64), 1, "{}", "198.51.100.7", correlation);

    private static ProviderEventDecision Ap(Shipment s, ShipmentStatus dich, ShipmentStatusSource nguon, DateTime? xayRa = null, bool coLyDo = false)
        => s.ApplyProviderEvent(dich, nguon, "RAW", xayRa, xayRa ?? T0.AddMinutes(30), coLyDo, Now);

    // ═════════════════════════ TC-48 (a) — 4 ETO là THÔNG BÁO + mỗi thuộc tính có cột nguồn ═════════════════════════

    /// <summary>Bảng ánh xạ thuộc tính ETO → (entity, cột nguồn) — SRS §7.1 / arch §3.3. <c>FromStatus</c> KHÔNG có cột (ngoại lệ có tên duy nhất, D-536 AQ2).</summary>
    private static readonly Dictionary<Type, Dictionary<string, (Type Entity, string? Cot)>> BangCotNguon = new()
    {
        [typeof(ShipmentStatusChangedEto)] = BoTrangThai(),
        [typeof(ShipmentDeliveredEto)] = BoTrangThai(
            ("CodAmount", (typeof(Shipment), nameof(Shipment.CodAmount))),
            ("CodCurrency", (typeof(Shipment), nameof(Shipment.CodCurrency))),
            ("DeliveredAtUtc", (typeof(Shipment), nameof(Shipment.ConfirmedAtUtc)))),
        [typeof(ShipmentReturnedEto)] = BoTrangThai(
            ("ReturnedAtUtc", (typeof(Shipment), nameof(Shipment.ConfirmedAtUtc)))),
        [typeof(ShipmentDiscrepancyFoundEto)] = new()
        {
            ["TenantId"] = (typeof(ShipmentDiscrepancy), nameof(ShipmentDiscrepancy.TenantId)),
            ["ShipmentId"] = (typeof(ShipmentDiscrepancy), nameof(ShipmentDiscrepancy.ShipmentId)),
            ["Kind"] = (typeof(ShipmentDiscrepancy), nameof(ShipmentDiscrepancy.Kind)),
            ["ExpectedStatus"] = (typeof(ShipmentDiscrepancy), nameof(ShipmentDiscrepancy.ExpectedStatus)),
            ["ActualStatus"] = (typeof(ShipmentDiscrepancy), nameof(ShipmentDiscrepancy.ActualStatus)),
            ["ExpectedAmount"] = (typeof(ShipmentDiscrepancy), nameof(ShipmentDiscrepancy.ExpectedAmount)),
            ["ActualAmount"] = (typeof(ShipmentDiscrepancy), nameof(ShipmentDiscrepancy.ActualAmount)),
            ["Currency"] = (typeof(ShipmentDiscrepancy), nameof(ShipmentDiscrepancy.Currency)),
            ["DetectedAtUtc"] = (typeof(ShipmentDiscrepancy), nameof(ShipmentDiscrepancy.DetectedAtUtc)),
            ["ActualCurrency"] = (typeof(ShipmentDiscrepancy), nameof(ShipmentDiscrepancy.ActualCurrency)),   // W21-2d0, D-544 Q5: loại tiền RIÊNG của ActualAmount
        },
    };

    private static Dictionary<string, (Type Entity, string? Cot)> BoTrangThai(params (string Ten, (Type, string) Nguon)[] them)
    {
        var d = new Dictionary<string, (Type Entity, string? Cot)>
        {
            ["TenantId"] = (typeof(Shipment), nameof(Shipment.TenantId)),
            ["ShipmentId"] = (typeof(Shipment), nameof(Shipment.Id)),
            ["OrderId"] = (typeof(Shipment), nameof(Shipment.OrderId)),
            ["ChannelCode"] = (typeof(Shipment), nameof(Shipment.ChannelCode)),
            ["ProviderCode"] = (typeof(Shipment), nameof(Shipment.ProviderCode)),
            ["TrackingCode"] = (typeof(Shipment), nameof(Shipment.ProviderTrackingCode)),
            ["FromStatus"] = (typeof(Shipment), null),                                              // 📌 NGOẠI LỆ DUY NHẤT: phái sinh, không có cột
            ["ToStatus"] = (typeof(Shipment), nameof(Shipment.Status)),
            ["StatusSource"] = (typeof(Shipment), nameof(Shipment.StatusSource)),
            ["ConfirmedAtUtc"] = (typeof(Shipment), nameof(Shipment.ConfirmedAtUtc)),
            ["OccurredAtUtc"] = (typeof(ShipmentEvent), nameof(ShipmentEvent.ProviderOccurredAtUtc)),   // ?? ReceivedAtUtc (cũng là cột của ShpShipmentEvents)
            ["CorrelationId"] = (typeof(ShipmentEvent), nameof(ShipmentEvent.CorrelationId)),
        };
        foreach (var (ten, (entity, cot)) in them)
            d[ten] = (entity, cot);
        return d;
    }

    private static readonly Type[] BonEto =
        [typeof(ShipmentStatusChangedEto), typeof(ShipmentDeliveredEto), typeof(ShipmentReturnedEto), typeof(ShipmentDiscrepancyFoundEto)];

    /// <summary>Kiểm một kiểu ETO theo bảng: trả danh sách vi phạm (rỗng = đạt). Dùng cho cả ca đỏ-có-chủ-đích với kiểu giả.</summary>
    private static List<string> KiemCotNguon(Type eto, IReadOnlyDictionary<string, (Type Entity, string? Cot)> bang, ISet<string> ngoaiLe)
    {
        var loi = new List<string>();
        var thuocTinh = eto.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name).ToList();

        foreach (var ten in thuocTinh)
        {
            if (!bang.TryGetValue(ten, out var nguon))
            {
                loi.Add($"{eto.Name}.{ten}: KHÔNG có dòng nguồn trong bảng ánh xạ (thuộc tính không cột — D-536 AQ2).");
                continue;
            }

            if (nguon.Cot is null)
            {
                if (!ngoaiLe.Contains(ten))
                    loi.Add($"{eto.Name}.{ten}: không có cột nguồn mà không nằm trong danh sách ngoại lệ.");
                continue;
            }

            if (nguon.Entity.GetProperty(nguon.Cot, BindingFlags.Public | BindingFlags.Instance) is null)
                loi.Add($"{eto.Name}.{ten}: cột nguồn {nguon.Entity.Name}.{nguon.Cot} không tồn tại trên entity.");
        }

        foreach (var ten in bang.Keys.Except(thuocTinh))
            loi.Add($"{eto.Name}: bảng ánh xạ có '{ten}' nhưng ETO không có thuộc tính này (bảng lạc hậu).");
        return loi;
    }

    [Fact]
    public void TC48a_BR006_BR004_ca_4_ETO_gan_INotificationEvent_va_cung_namespace_Events()
    {
        foreach (var t in BonEto)
        {
            Assert.True(typeof(INotificationEvent).IsAssignableFrom(t), $"{t.Name} phải là INotificationEvent (D-536 AQ2).");
            Assert.Equal("eCommerce.ShippingHub.Events", t.Namespace);
        }
    }

    [Fact]
    public void TC48a_BR006_moi_thuoc_tinh_ETO_co_cot_nguon__ngoai_le_DUNG_la_FromStatus_tren_3_ETO_trang_thai()
    {
        var ngoaiLe = new HashSet<string>(StringComparer.Ordinal) { "FromStatus" };
        foreach (var t in BonEto)
            Assert.Empty(KiemCotNguon(t, BangCotNguon[t], ngoaiLe));

        // danh sách ngoại lệ THỰC TẾ trong bảng = đúng {FromStatus}, và chỉ ở 3 ETO trạng thái
        var cacCoNgoaiLe = BangCotNguon
            .SelectMany(kv => kv.Value.Where(p => p.Value.Cot is null).Select(p => (Eto: kv.Key, Ten: p.Key)))
            .ToList();
        Assert.Equal(3, cacCoNgoaiLe.Count);
        Assert.All(cacCoNgoaiLe, x => Assert.Equal("FromStatus", x.Ten));
        Assert.Equivalent(new[] { typeof(ShipmentStatusChangedEto), typeof(ShipmentDeliveredEto), typeof(ShipmentReturnedEto) }, cacCoNgoaiLe.Select(x => x.Eto).ToArray());
        Assert.DoesNotContain(typeof(ShipmentDiscrepancyFoundEto), cacCoNgoaiLe.Select(x => x.Eto));
    }

    /// <summary>Test phải ĐỎ ĐƯỢC (Q5): thêm một thuộc tính GIẢ không cột vào ETO ⇒ bộ kiểm báo vi phạm; ngoại lệ thứ hai ⇒ cũng báo.</summary>
    [Fact]
    public void TC48a_BR006_them_thuoc_tinh_gia_khong_cot_VAO_ETO__bo_kiem_bao_do()
    {
        var ngoaiLe = new HashSet<string>(StringComparer.Ordinal) { "FromStatus" };
        var bang = BangCotNguon[typeof(ShipmentStatusChangedEto)];

        var vi = KiemCotNguon(typeof(EtoGiaThemThuocTinh), bang, ngoaiLe);
        Assert.Contains(vi, x => x.Contains("TruongGia", StringComparison.Ordinal) && x.Contains("KHÔNG có dòng nguồn", StringComparison.Ordinal));

        // một ngoại lệ trái phép (cột nguồn null cho thuộc tính khác FromStatus) ⇒ đỏ
        var bangXau = new Dictionary<string, (Type Entity, string? Cot)>(bang) { ["OccurredAtUtc"] = (typeof(ShipmentEvent), null) };
        Assert.Contains(KiemCotNguon(typeof(ShipmentStatusChangedEto), bangXau, ngoaiLe), x => x.Contains("OccurredAtUtc", StringComparison.Ordinal) && x.Contains("ngoại lệ", StringComparison.Ordinal));

        // cột nguồn trỏ vào cột không tồn tại ⇒ đỏ
        var bangSai = new Dictionary<string, (Type Entity, string? Cot)>(bang) { ["OrderId"] = (typeof(Shipment), "CotKhongCo") };
        Assert.Contains(KiemCotNguon(typeof(ShipmentStatusChangedEto), bangSai, ngoaiLe), x => x.Contains("CotKhongCo", StringComparison.Ordinal));
    }

    private sealed class EtoGiaThemThuocTinh : INotificationEvent
    {
        public Guid? TenantId { get; set; }
        public Guid ShipmentId { get; set; }
        public Guid OrderId { get; set; }
        public string? ChannelCode { get; set; }
        public string ProviderCode { get; set; } = default!;
        public string TrackingCode { get; set; } = default!;
        public ShipmentStatus FromStatus { get; set; }
        public ShipmentStatus ToStatus { get; set; }
        public ShipmentStatusSource StatusSource { get; set; }
        public DateTime? ConfirmedAtUtc { get; set; }
        public DateTime OccurredAtUtc { get; set; }
        public string? CorrelationId { get; set; }
        public string TruongGia { get; set; } = default!;
    }

    [Fact]
    public void TC48a_BR004_ShipmentReturnedEto_KHONG_co_CodAmount_va_Delivered_co_COD()
    {
        Assert.Null(typeof(ShipmentReturnedEto).GetProperty("CodAmount"));
        Assert.Null(typeof(ShipmentReturnedEto).GetProperty("CodCurrency"));
        Assert.NotNull(typeof(ShipmentDeliveredEto).GetProperty("CodAmount"));
        Assert.NotNull(typeof(ShipmentDeliveredEto).GetProperty("CodCurrency"));
        Assert.Null(typeof(ShipmentStatusChangedEto).GetProperty("CodAmount"));
    }

    // ═════════════════════════ ShipmentEtoFactory.ForProviderEvent ═════════════════════════

    [Fact]
    public void Factory_IgnoredStale_0_ETO()
    {
        var s = VanDon(ShipmentStatus.InTransit, mocCuoi: T0.AddMinutes(20));
        var d = Ap(s, ShipmentStatus.PickedUp, ShipmentStatusSource.Webhook, xayRa: T0.AddMinutes(5));

        Assert.Equal(ProviderEventDecisionKind.IgnoredStale, d.Kind);
        Assert.Empty(ShipmentEtoFactory.ForProviderEvent(s, d, Su()));
        Assert.Equal(ShipmentStatus.InTransit, s.Status);
    }

    [Fact]
    public void Factory_PendingConfirmation_0_ETO__BR004_webhook_Delivered_khong_dong_don()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, mocCuoi: T0);
        var d = Ap(s, ShipmentStatus.Delivered, ShipmentStatusSource.Webhook, xayRa: T0.AddMinutes(5));

        Assert.Equal(ProviderEventDecisionKind.PendingConfirmation, d.Kind);
        Assert.Empty(ShipmentEtoFactory.ForProviderEvent(s, d, Su()));
        Assert.Equal(ShipmentStatus.OutForDelivery, s.Status);
        Assert.Equal(ShipmentStatus.Delivered, s.PendingConfirmStatus);
        Assert.Null(s.ConfirmedAtUtc);
    }

    [Fact]
    public void Factory_Unchanged_0_ETO()
    {
        var s = VanDon(ShipmentStatus.InTransit, mocCuoi: T0);
        var d = Ap(s, ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, xayRa: T0.AddMinutes(5));

        Assert.Equal(ProviderEventDecisionKind.Unchanged, d.Kind);
        Assert.Empty(ShipmentEtoFactory.ForProviderEvent(s, d, Su()));
    }

    [Fact]
    public void Factory_Applied_webhook_Created_PickedUp__dung_1_ETO_StatusChanged_FromStatus_Created_tu_cot()
    {
        var s = VanDon(ShipmentStatus.Created, ShipmentStatusSource.Command);
        var ev = Su(xayRa: T0.AddMinutes(7), correlation: "corr-xyz");
        var d = Ap(s, ShipmentStatus.PickedUp, ShipmentStatusSource.Webhook, xayRa: T0.AddMinutes(7));

        var etos = ShipmentEtoFactory.ForProviderEvent(s, d, ev);

        var eto = Assert.IsType<ShipmentStatusChangedEto>(Assert.Single(etos));
        Assert.Equal(ShipmentStatus.Created, eto.FromStatus);
        Assert.Equal(ShipmentStatus.PickedUp, eto.ToStatus);
        Assert.Equal(ShipmentStatusSource.Webhook, eto.StatusSource);
        Assert.Equal(s.Id, eto.ShipmentId);
        Assert.Equal(s.OrderId, eto.OrderId);
        Assert.Equal(s.TenantId, eto.TenantId);
        Assert.Equal("TRK-B2-1", eto.TrackingCode);
        Assert.Equal("ghn", eto.ProviderCode);
        Assert.Equal(T0.AddMinutes(7), eto.OccurredAtUtc);          // ProviderOccurredAtUtc
        Assert.Equal("corr-xyz", eto.CorrelationId);
        Assert.Null(eto.ConfirmedAtUtc);
    }

    [Fact]
    public void Factory_OccurredAtUtc_khi_hang_khong_gui_gio_la_ReceivedAtUtc()
    {
        var s = VanDon(ShipmentStatus.Created, ShipmentStatusSource.Command);
        var ev = Su(xayRa: null);
        var d = s.ApplyProviderEvent(ShipmentStatus.PickedUp, ShipmentStatusSource.Webhook, "picked", null, Now.AddMinutes(-1), false, Now);

        var eto = Assert.IsType<ShipmentStatusChangedEto>(Assert.Single(ShipmentEtoFactory.ForProviderEvent(s, d, ev)));
        Assert.Equal(Now.AddMinutes(-1), eto.OccurredAtUtc);
    }

    /// <summary>Delivered CHỈ khi Reconciliation (BR-004): 2 ETO, StatusChanged TRƯỚC Delivered; Delivered mang COD + DeliveredAtUtc = ConfirmedAtUtc.</summary>
    [Fact]
    public void Factory_Reconciliation_Delivered__2_ETO_StatusChanged_roi_Delivered_COD_va_DeliveredAtUtc_bang_ConfirmedAtUtc()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, mocCuoi: T0);
        var d = Ap(s, ShipmentStatus.Delivered, ShipmentStatusSource.Reconciliation, xayRa: T0.AddMinutes(9));

        var etos = ShipmentEtoFactory.ForProviderEvent(s, d, Su(xayRa: T0.AddMinutes(9)));

        Assert.Equal(2, etos.Count);
        var chg = Assert.IsType<ShipmentStatusChangedEto>(etos[0]);
        var del = Assert.IsType<ShipmentDeliveredEto>(etos[1]);
        Assert.Equal(ShipmentStatus.OutForDelivery, chg.FromStatus);
        Assert.Equal(ShipmentStatus.Delivered, chg.ToStatus);
        Assert.Equal(ShipmentStatusSource.Reconciliation, chg.StatusSource);
        Assert.Equal(Now, chg.ConfirmedAtUtc);
        Assert.Equal(Now, del.DeliveredAtUtc);
        Assert.Equal(250000m, del.CodAmount);
        Assert.Equal("VND", del.CodCurrency);
        Assert.Equal(ShipmentStatus.OutForDelivery, del.FromStatus);
    }

    [Fact]
    public void Factory_Reconciliation_Returned__2_ETO_StatusChanged_roi_Returned_ReturnedAtUtc_bang_ConfirmedAtUtc()
    {
        var s = VanDon(ShipmentStatus.Returning, ShipmentStatusSource.Webhook, mocCuoi: T0);
        var d = Ap(s, ShipmentStatus.Returned, ShipmentStatusSource.Reconciliation, xayRa: T0.AddMinutes(9));

        var etos = ShipmentEtoFactory.ForProviderEvent(s, d, Su(xayRa: T0.AddMinutes(9)));

        Assert.Equal(2, etos.Count);
        Assert.IsType<ShipmentStatusChangedEto>(etos[0]);
        var ret = Assert.IsType<ShipmentReturnedEto>(etos[1]);
        Assert.Equal(Now, ret.ReturnedAtUtc);
        Assert.Equal(ShipmentStatus.Returning, ret.FromStatus);
    }

    /// <summary>
    /// TC-36 ca đặc biệt: <c>(Created, Cancelled, Reconciliation)</c> ⇒ Applied (cạnh #2 áp được cho nguồn hãng) và ETO CHỈ <c>ShipmentStatusChangedEto</c>
    /// (Cancelled không phải Delivered/Returned ⇒ 0 Delivered/Returned dù nguồn là Reconciliation).
    /// </summary>
    [Fact]
    public void TC36_BR003_Created_Cancelled_Reconciliation__Applied_va_ETO_chi_StatusChanged()
    {
        var s = VanDon(ShipmentStatus.Created, ShipmentStatusSource.Command);
        var d = Ap(s, ShipmentStatus.Cancelled, ShipmentStatusSource.Reconciliation, xayRa: T0.AddMinutes(3));

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.Equal(ShipmentStatus.Cancelled, s.Status);
        var eto = Assert.IsType<ShipmentStatusChangedEto>(Assert.Single(ShipmentEtoFactory.ForProviderEvent(s, d, Su())));
        Assert.Equal(ShipmentStatus.Created, eto.FromStatus);
        Assert.Equal(ShipmentStatus.Cancelled, eto.ToStatus);
    }

    /// <summary>
    /// BR-004 trên MỌI cặp (từ, đích) với nguồn Webhook (và Pull): ApplyProviderEvent không bao giờ cho <c>Status</c> thành Delivered/Returned, và
    /// <c>ForProviderEvent</c> không bao giờ trả <c>ShipmentDeliveredEto</c>/<c>ShipmentReturnedEto</c>. Có ít nhất vài cặp Applied/Pending/NÉM (đo có tồn tại).
    /// </summary>
    [Theory]
    [InlineData(ShipmentStatusSource.Webhook)]
    [InlineData(ShipmentStatusSource.Pull)]
    public void BR004_webhook_va_pull_KHONG_BAO_GIO_phat_Delivered_Returned_ETO_tren_moi_cap_tu_dich(ShipmentStatusSource nguon)
    {
        var daThayApplied = 0;
        var daThayPending = 0;
        var daThayNem = 0;
        foreach (var tu in Enum.GetValues<ShipmentStatus>())
        {
            foreach (var dich in Enum.GetValues<ShipmentStatus>())
            {
                var s = VanDon(tu, mocCuoi: T0);
                ProviderEventDecision d;
                try
                {
                    d = Ap(s, dich, nguon, xayRa: T0.AddMinutes(5), coLyDo: true);
                }
                catch (BusinessException ex)
                {
                    Assert.Equal(Err0205, ex.Code);
                    daThayNem++;
                    Assert.Equal(tu, s.Status);                       // NÉM ⇒ 0 trường đổi
                    continue;
                }

                var etos = ShipmentEtoFactory.ForProviderEvent(s, d, Su(xayRa: T0.AddMinutes(5)));
                Assert.DoesNotContain(etos, e => e is ShipmentDeliveredEto or ShipmentReturnedEto);
                if (d.Kind == ProviderEventDecisionKind.Applied)
                {
                    daThayApplied++;
                    Assert.NotEqual(ShipmentStatus.Delivered, s.Status);   // chỉ đối soát mới đóng — trừ khi đã Delivered sẵn (Unchanged, không Applied)
                    Assert.NotEqual(ShipmentStatus.Returned, s.Status);
                }

                if (d.Kind == ProviderEventDecisionKind.PendingConfirmation)
                    daThayPending++;
            }
        }

        Assert.True(daThayApplied >= 10 && daThayPending >= 3 && daThayNem >= 20, $"đo có tồn tại: applied={daThayApplied} pending={daThayPending} nem={daThayNem}");
    }

    /// <summary>Thấy lại: Reconciliation + Delivered mà `Status` chưa Delivered (dựng sai) ⇒ hàm dựng Delivered NÉM (lỗi lập trình), không phát ETO sai.</summary>
    [Fact]
    public void Factory_Delivered_Returned_tu_Shipment_khong_phai_Reconciliation_NEM_InvalidOperation()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, mocCuoi: T0);
        var d = new ProviderEventDecision(ProviderEventDecisionKind.Applied, ShipmentStatus.OutForDelivery, ShipmentStatus.OutForDelivery, false);
        Assert.Throws<InvalidOperationException>(() => ShipmentEtoFactory.Delivered(s, d, Su()));

        var s2 = VanDon(ShipmentStatus.Delivered, ShipmentStatusSource.Webhook, daXacNhan: T0);   // Delivered nhưng KHÔNG từ Reconciliation
        var d2 = new ProviderEventDecision(ProviderEventDecisionKind.Applied, ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered, false);
        Assert.Throws<InvalidOperationException>(() => ShipmentEtoFactory.Delivered(s2, d2, Su()));

        var s3 = VanDon(ShipmentStatus.Returned, ShipmentStatusSource.Webhook, daXacNhan: T0);
        var d3 = new ProviderEventDecision(ProviderEventDecisionKind.Applied, ShipmentStatus.Returning, ShipmentStatus.Returned, false);
        Assert.Throws<InvalidOperationException>(() => ShipmentEtoFactory.Returned(s3, d3, Su()));
    }

    [Fact]
    public void Factory_StatusChanged_NEM_khi_quyet_dinh_khong_phai_Applied_hoac_Status_khac_ToStatus()
    {
        var s = VanDon(ShipmentStatus.InTransit, mocCuoi: T0);
        var stale = new ProviderEventDecision(ProviderEventDecisionKind.IgnoredStale, ShipmentStatus.InTransit, ShipmentStatus.PickedUp, false);
        Assert.Throws<InvalidOperationException>(() => ShipmentEtoFactory.StatusChanged(s, stale, Su()));

        var lech = new ProviderEventDecision(ProviderEventDecisionKind.Applied, ShipmentStatus.Created, ShipmentStatus.PickedUp, false);   // Status vẫn InTransit
        Assert.Throws<InvalidOperationException>(() => ShipmentEtoFactory.StatusChanged(s, lech, Su()));
    }

    [Fact]
    public void Factory_DiscrepancyFound_sao_chep_dung_cot_cua_dong_lech()
    {
        var shipmentId = Guid.NewGuid();
        var tenant = Guid.NewGuid();
        var d = new ShipmentDiscrepancy(Guid.NewGuid(), tenant, shipmentId, "evt:" + Guid.NewGuid(), ShipmentDiscrepancyKind.StatusMismatch,
            ShipmentStatus.Returned, ShipmentStatus.InTransit, null, null, null, null, T0);

        var eto = ShipmentEtoFactory.DiscrepancyFound(d);

        Assert.Equal(tenant, eto.TenantId);
        Assert.Equal(shipmentId, eto.ShipmentId);
        Assert.Equal(ShipmentDiscrepancyKind.StatusMismatch, eto.Kind);
        Assert.Equal(ShipmentStatus.Returned, eto.ExpectedStatus);
        Assert.Equal(ShipmentStatus.InTransit, eto.ActualStatus);
        Assert.Equal(T0, eto.DetectedAtUtc);
        Assert.Null(eto.ExpectedAmount);
        Assert.Null(eto.ActualAmount);
        Assert.Null(eto.Currency);
        Assert.Null(eto.ActualCurrency);   // W21-2d0: không có ActualAmount ⇒ ActualCurrency null (không điền giả)
    }

    /// <summary>
    /// W21-2d0 (D-544 Q5, D-545): lệch tiền hãng báo bằng loại tiền KHÁC ta — ETO mang <c>ActualCurrency</c> = đúng cột của dòng lệch (không mượn <c>Currency</c>,
    /// không quy đổi). Khác nhau cố ý (VND ≠ USD) để một phép gán nhầm <c>ActualCurrency = d.Currency</c> làm đỏ.
    /// </summary>
    [Fact]
    public void Factory_DiscrepancyFound_sao_chep_ActualCurrency_rieng_khac_Currency_cua_ta__D544_Q5()
    {
        var d = new ShipmentDiscrepancy(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "evt:" + Guid.NewGuid(), ShipmentDiscrepancyKind.AmountMismatch,
            ShipmentStatus.PickedUp, null, expectedAmount: 250000m, actualAmount: 10.5m, currency: "VND", actualCurrency: "USD", T0);

        var eto = ShipmentEtoFactory.DiscrepancyFound(d);

        Assert.Equal("USD", eto.ActualCurrency);
        Assert.Equal("VND", eto.Currency);
        Assert.Equal(250000m, eto.ExpectedAmount);
        Assert.Equal(10.5m, eto.ActualAmount);
        Assert.Null(eto.ActualStatus);
        Assert.Equal(d.ActualCurrency, eto.ActualCurrency);
        Assert.Equal(d.Currency, eto.Currency);
    }

    /// <summary>W21-2d0: ETO có thuộc tính <c>ActualCurrency</c> kiểu <c>string?</c>, THÊM CUỐI (additive — consumer cũ không vỡ) và là chuỗi nullable; ánh xạ cột có thật trên entity.</summary>
    [Fact]
    public void TC48a_D545_ShipmentDiscrepancyFoundEto_ActualCurrency_la_string_nullable_them_cuoi_va_co_cot_nguon()
    {
        var thuocTinh = typeof(ShipmentDiscrepancyFoundEto).GetProperty("ActualCurrency");
        Assert.NotNull(thuocTinh);
        Assert.Equal(typeof(string), thuocTinh!.PropertyType);

        var cotDon = typeof(ShipmentDiscrepancy).GetProperty(nameof(ShipmentDiscrepancy.ActualCurrency));
        Assert.NotNull(cotDon);
        Assert.Equal(typeof(string), cotDon!.PropertyType);

        // thuộc tính khai báo CUỐI CÙNG của ETO (thứ tự khai báo = thứ tự MetadataToken trong cùng kiểu)
        var cuoi = typeof(ShipmentDiscrepancyFoundEto).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .OrderBy(p => p.GetMethod!.MetadataToken).Last();
        Assert.Equal("ActualCurrency", cuoi.Name);

        Assert.Contains("ActualCurrency", BangCotNguon[typeof(ShipmentDiscrepancyFoundEto)].Keys);
    }

    // ═════════════════════════ TC-36 — đích không đến được vẫn NÉM (4 cặp SRS) ═════════════════════════

    [Theory]
    [InlineData(ShipmentStatus.InTransit, ShipmentStatus.Cancelled)]
    [InlineData(ShipmentStatus.Returning, ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.InTransit, ShipmentStatus.PickedUp)]
    [InlineData(ShipmentStatus.DeliveryFailed, ShipmentStatus.InTransit)]
    public void TC36_BR003_dich_khong_den_duoc_NEM_0205_khong_doi_truong_nao_0_ETO(ShipmentStatus tu, ShipmentStatus dich)
    {
        var s = VanDon(tu, mocCuoi: T0);
        var truocStatus = s.Status;
        var truocMoc = s.LastProviderEventAtUtc;
        var truocCho = s.PendingConfirmStatus;

        var ex = Assert.Throws<BusinessException>(() => Ap(s, dich, ShipmentStatusSource.Webhook, xayRa: T0.AddMinutes(5), coLyDo: true));

        Assert.Equal(Err0205, ex.Code);
        Assert.Equal(truocStatus, s.Status);
        Assert.Equal(truocMoc, s.LastProviderEventAtUtc);
        Assert.Equal(truocCho, s.PendingConfirmStatus);
    }

    // ═════════════════════════ CarrierStatusMapper — đối số (UTC) ═════════════════════════

    [Fact]
    public async Task TC52_BR009_Mapper_tu_choi_thoi_diem_Local_va_ma_rong_truoc_khi_cham_DB()
    {
        var mapper = new CarrierStatusMapper(null!, null!, null!);   // ném TRƯỚC khi dùng repo/tenant ⇒ 0 truy cập dữ liệu

        await Assert.ThrowsAsync<ArgumentException>(() => mapper.ResolveAsync("ghn", "delivered", new DateTime(2026, 12, 14, 23, 30, 0, DateTimeKind.Local)));
        await Assert.ThrowsAsync<ArgumentException>(() => mapper.ResolveAsync("", "delivered", T0));
        await Assert.ThrowsAsync<ArgumentException>(() => mapper.ResolveAsync("ghn", "  ", T0));
        await Assert.ThrowsAsync<ArgumentNullException>(() => mapper.ResolveAsync(null!, "delivered", T0));
    }

    /// <summary>Luật hiệu lực dùng chung <c>CarrierStatusMapping.IsEffectiveOn</c> (cùng luật mapper): biên [EffectiveFrom, EffectiveTo) theo NGÀY UTC (TC-52).</summary>
    [Theory]
    [InlineData("2026-12-14T23:30:00Z", false)]   // ngày 14 < EffectiveFrom 15
    [InlineData("2026-12-15T00:10:00Z", true)]    // ngày 15 = EffectiveFrom
    [InlineData("2026-12-15T23:59:59Z", true)]
    [InlineData("2026-12-20T00:00:00Z", false)]   // ngày 20 = EffectiveTo (loại trừ)
    [InlineData("2026-12-19T23:59:59Z", true)]    // ngày 19 < EffectiveTo
    public void TC52_BR009_IsEffectiveOn_bien_theo_ngay_UTC(string at, bool ky)
    {
        var m = new CarrierStatusMapping(Guid.NewGuid(), null, "ghn", "delivered", ShipmentStatus.Delivered, new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 20));
        Assert.Equal(ky, m.IsEffectiveOn(DateTime.Parse(at, null, System.Globalization.DateTimeStyles.AdjustToUniversal)));
    }

    // ═════════════════════════ Kiến trúc — ShipmentEventProcessor (P10, §2.3) ═════════════════════════

    private static bool CoAllowAnonymous(MemberInfo m) => m.GetCustomAttributes(inherit: true).Any(x => x.GetType().Name == "AllowAnonymousAttribute");

    [Fact]
    public void BR012_P10_ShipmentEventProcessor_ton_tai_public_transient_khong_IApplicationService_RemoteService_AllowAnonymous()
    {
        var t = typeof(ShipmentEventProcessor);   // điểm đo có tồn tại: kiểu phải có thật (ca c1 chỉ kiểm "nếu có")

        Assert.Equal("eCommerce.ShippingHub.Webhooks", t.Namespace);
        Assert.True(t.IsPublic && t.IsClass && !t.IsAbstract);
        Assert.True(typeof(ITransientDependency).IsAssignableFrom(t));
        Assert.False(typeof(IApplicationService).IsAssignableFrom(t), "IApplicationService ⇒ ConventionalControllers sinh route (P10).");
        Assert.False(typeof(IRemoteService).IsAssignableFrom(t));
        Assert.Null(t.GetCustomAttribute<RemoteServiceAttribute>(inherit: true));
        Assert.False(CoAllowAnonymous(t));
        Assert.DoesNotContain(t.GetCustomAttributes(inherit: true), a => a.GetType().Name is "AuthorizeAttribute" or "ApiControllerAttribute" or "RouteAttribute");
        Assert.All(t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly),
            m => Assert.DoesNotContain(m.GetCustomAttributes(inherit: true), a => a.GetType().Name.StartsWith("Http", StringComparison.Ordinal)));

        // 3 lớp mới của lát cũng không thành endpoint
        foreach (var kieu in new[] { typeof(CarrierStatusMapper), typeof(ShipmentDiscrepancyWriter) })
        {
            Assert.True(typeof(ITransientDependency).IsAssignableFrom(kieu), kieu.Name);
            Assert.False(typeof(IApplicationService).IsAssignableFrom(kieu), kieu.Name);
            Assert.Null(kieu.GetCustomAttribute<RemoteServiceAttribute>(inherit: true));
            Assert.False(CoAllowAnonymous(kieu), kieu.Name);
        }

        // đường vào công khai duy nhất của processor là ProcessAsync(Guid, ct)
        var ham = Assert.Single(t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
        Assert.Equal("ProcessAsync", ham.Name);
        Assert.Equal(typeof(Task<ShipmentEventProcessOutcome>), ham.ReturnType);
    }

    /// <summary>`ShipmentEventProcessOutcome` có đúng 11 giá trị (thêm/xoá có chủ ý — job nhặt lại ở W21-2d phụ thuộc); giá trị số ổn định.</summary>
    [Fact]
    public void ShipmentEventProcessOutcome_11_gia_tri_on_dinh()
    {
        Assert.Equal(
            ["AlreadyProcessed", "DeferredNoShipment", "DeferredLockBusy", "DeferredInProgress", "Duplicate", "Applied", "Unchanged", "IgnoredStale", "PendingConfirmation", "Rejected", "RejectedExhausted"],
            Enum.GetNames<ShipmentEventProcessOutcome>());
        Assert.Equal(Enumerable.Range(0, 11).ToArray(), Enum.GetValues<ShipmentEventProcessOutcome>().Select(v => (int)v).ToArray());
    }
}
