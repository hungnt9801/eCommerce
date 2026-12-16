using eCommerce.ShippingHub.Shipments;
using Volo.Abp;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-002` lát `W21-2a` lượt 2 (phiên `N248`, vai `qa`) — <b>máy trạng thái GIAO VẬN</b> (<see cref="ShipmentDeliveryStateMachine"/>), SRS `shp-002` v0.4.8 §3.1/§3.2, <c>D-119</c>, <c>D-541</c> #3.
/// BẢNG KỲ VỌNG TỰ VIẾT TỪ SRS §3.2 (cạnh #1–#10, bảng đến-được #16, hấp thụ #11–#13) — KHÔNG sinh từ chính code đang kiểm (TC-36: "sửa một cạnh mà không sửa bảng ⇒ đỏ").
/// BR phủ: <c>BR-SHP-002-003</c> (máy trạng thái NÉM <c>0205</c>), <c>BR-SHP-002-004</c> (cạnh #6/#10 chỉ đối soát — guard ở <see cref="Shipment"/>, ở đây chỉ đồ thị).
/// </summary>
public class ShippingHubDeliveryStateMachineTests
{
    private const string Err0205 = "eCommerce:Shipping:0205";

    private static readonly ShipmentStatus[] TatCa = Enum.GetValues<ShipmentStatus>();

    private static readonly ShipmentStatus[] HapThu = [ShipmentStatus.Delivered, ShipmentStatus.Returned, ShipmentStatus.Cancelled];

    private static readonly ShipmentStatus[] HoatDong =
    [
        ShipmentStatus.Created, ShipmentStatus.PickedUp, ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery,
        ShipmentStatus.DeliveryFailed, ShipmentStatus.Redelivery, ShipmentStatus.Returning,
    ];

    private static readonly ShipmentStatus[] NgoaiMay = [ShipmentStatus.Draft, ShipmentStatus.Submitting, ShipmentStatus.SubmitFailed];

    // ── Bảng SRS §3.2 viết tay: cạnh trực tiếp #1–#10 (13 cặp) ──
    private static readonly (ShipmentStatus From, ShipmentStatus To)[] CanhTrucTiep =
    [
        (ShipmentStatus.Created, ShipmentStatus.PickedUp),               // #1
        (ShipmentStatus.Created, ShipmentStatus.Cancelled),              // #2
        (ShipmentStatus.PickedUp, ShipmentStatus.InTransit),             // #3
        (ShipmentStatus.PickedUp, ShipmentStatus.DeliveryFailed),        // #4
        (ShipmentStatus.InTransit, ShipmentStatus.DeliveryFailed),       // #4
        (ShipmentStatus.OutForDelivery, ShipmentStatus.DeliveryFailed),  // #4
        (ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery),       // #5
        (ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered),       // #6
        (ShipmentStatus.DeliveryFailed, ShipmentStatus.Redelivery),      // #7
        (ShipmentStatus.Redelivery, ShipmentStatus.OutForDelivery),      // #8
        (ShipmentStatus.Redelivery, ShipmentStatus.Returning),           // #9
        (ShipmentStatus.DeliveryFailed, ShipmentStatus.Returning),       // #9
        (ShipmentStatus.Returning, ShipmentStatus.Returned),             // #10
    ];

    // ── Bảng đến-được #16 của SRS §3.2 (cột phải) viết tay ──
    private static readonly Dictionary<ShipmentStatus, ShipmentStatus[]> DenDuoc = new()
    {
        [ShipmentStatus.Created] = [ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery, ShipmentStatus.DeliveryFailed, ShipmentStatus.Redelivery, ShipmentStatus.Returning, ShipmentStatus.Delivered, ShipmentStatus.Returned],
        [ShipmentStatus.PickedUp] = [ShipmentStatus.OutForDelivery, ShipmentStatus.Redelivery, ShipmentStatus.Returning, ShipmentStatus.Delivered, ShipmentStatus.Returned],
        [ShipmentStatus.InTransit] = [ShipmentStatus.Redelivery, ShipmentStatus.Returning, ShipmentStatus.Delivered, ShipmentStatus.Returned],
        [ShipmentStatus.OutForDelivery] = [ShipmentStatus.Redelivery, ShipmentStatus.Returning, ShipmentStatus.Returned],
        [ShipmentStatus.DeliveryFailed] = [ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered, ShipmentStatus.Returned],
        [ShipmentStatus.Redelivery] = [ShipmentStatus.DeliveryFailed, ShipmentStatus.Delivered, ShipmentStatus.Returned],
        [ShipmentStatus.Returning] = [],
    };

    /// <summary>Sửa tay (A5): chỉ cạnh #1, #3, #4, #5, #7, #8, #9 — KHÔNG #2/#6/#10 (đích Cancelled/Delivered/Returned bị 0206 trước đó).</summary>
    private static readonly (ShipmentStatus From, ShipmentStatus To)[] SuaTayDuoc =
    [
        (ShipmentStatus.Created, ShipmentStatus.PickedUp),
        (ShipmentStatus.PickedUp, ShipmentStatus.InTransit),
        (ShipmentStatus.PickedUp, ShipmentStatus.DeliveryFailed),
        (ShipmentStatus.InTransit, ShipmentStatus.DeliveryFailed),
        (ShipmentStatus.OutForDelivery, ShipmentStatus.DeliveryFailed),
        (ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery),
        (ShipmentStatus.DeliveryFailed, ShipmentStatus.Redelivery),
        (ShipmentStatus.Redelivery, ShipmentStatus.OutForDelivery),
        (ShipmentStatus.Redelivery, ShipmentStatus.Returning),
        (ShipmentStatus.DeliveryFailed, ShipmentStatus.Returning),
    ];

    private static bool KyVongNguonHang(ShipmentStatus from, ShipmentStatus to)
        => CanhTrucTiep.Contains((from, to)) || (DenDuoc.TryGetValue(from, out var ds) && ds.Contains(to));

    // ═════════════════════════ TC-36 — bảng mọi cặp (S × T × nguồn) ═════════════════════════

    [Theory]
    [InlineData(ShipmentStatusSource.Webhook)]
    [InlineData(ShipmentStatusSource.Reconciliation)]
    [InlineData(ShipmentStatusSource.Pull)]
    public void TC36_BR003_bang_moi_cap_nguon_hang_IsAllowed_va_EnsureAllowed_khop_bang_SRS_viet_tay(ShipmentStatusSource nguon)
    {
        var sai = new List<string>();
        foreach (var from in TatCa)
        {
            foreach (var to in TatCa)
            {
                var kyVong = KyVongNguonHang(from, to);
                var thuc = ShipmentDeliveryStateMachine.IsAllowed(from, to, nguon);
                if (thuc != kyVong)
                    sai.Add($"IsAllowed({from}->{to},{nguon}) = {thuc}, SRS = {kyVong}");

                if (kyVong)
                {
                    var boBuoc = ShipmentDeliveryStateMachine.EnsureAllowed(from, to, nguon);
                    var kyVongBoBuoc = !CanhTrucTiep.Contains((from, to));
                    if (boBuoc != kyVongBoBuoc)
                        sai.Add($"EnsureAllowed({from}->{to},{nguon}) boBuoc = {boBuoc}, SRS #16 = {kyVongBoBuoc}");
                }
                else
                {
                    var ex = Assert.Throws<BusinessException>(() => ShipmentDeliveryStateMachine.EnsureAllowed(from, to, nguon));
                    if (ex.Code != Err0205)
                        sai.Add($"EnsureAllowed({from}->{to},{nguon}) ném mã {ex.Code}, SRS = {Err0205}");
                }
            }
        }

        Assert.True(sai.Count == 0, string.Join(Environment.NewLine, sai));
    }

    [Fact]
    public void TC36_BR003_bang_moi_cap_nguon_Manual_chi_10_canh_truc_tiep_khong_nhay_cap_khong_Cancelled()
    {
        var sai = new List<string>();
        foreach (var from in TatCa)
        {
            foreach (var to in TatCa)
            {
                var kyVong = SuaTayDuoc.Contains((from, to));
                var thuc = ShipmentDeliveryStateMachine.IsAllowed(from, to, ShipmentStatusSource.Manual);
                if (thuc != kyVong)
                    sai.Add($"IsAllowed({from}->{to},Manual) = {thuc}, SRS = {kyVong}");

                if (kyVong)
                {
                    Assert.False(ShipmentDeliveryStateMachine.EnsureAllowed(from, to, ShipmentStatusSource.Manual));
                }
                else
                {
                    var ex = Assert.Throws<BusinessException>(() => ShipmentDeliveryStateMachine.EnsureAllowed(from, to, ShipmentStatusSource.Manual));
                    if (ex.Code != Err0205)
                        sai.Add($"EnsureAllowed({from}->{to},Manual) ném mã {ex.Code}, SRS = {Err0205}");
                }
            }
        }

        Assert.True(sai.Count == 0, string.Join(Environment.NewLine, sai));
        Assert.Equal(10, SuaTayDuoc.Length);
    }

    [Fact]
    public void TC36_BR003_DirectEdges_trung_dung_13_canh_SRS_3_1_khong_hon_khong_kem()
    {
        var thuc = ShipmentDeliveryStateMachine.DirectEdges.ToList();

        Assert.Equal(13, thuc.Count);
        Assert.Equal(CanhTrucTiep.OrderBy(x => x.From).ThenBy(x => x.To), thuc.OrderBy(x => x.From).ThenBy(x => x.To));
        foreach (var (from, to) in CanhTrucTiep)
            Assert.True(ShipmentDeliveryStateMachine.IsDirectEdge(from, to), $"{from}->{to} phải là cạnh trực tiếp");
        Assert.False(ShipmentDeliveryStateMachine.IsDirectEdge(ShipmentStatus.InTransit, ShipmentStatus.PickedUp));
        Assert.False(ShipmentDeliveryStateMachine.IsDirectEdge(ShipmentStatus.Created, ShipmentStatus.Delivered));
    }

    [Theory]
    [InlineData(ShipmentStatus.Created)]
    [InlineData(ShipmentStatus.PickedUp)]
    [InlineData(ShipmentStatus.InTransit)]
    [InlineData(ShipmentStatus.OutForDelivery)]
    [InlineData(ShipmentStatus.DeliveryFailed)]
    [InlineData(ShipmentStatus.Redelivery)]
    [InlineData(ShipmentStatus.Returning)]
    public void TC36_D119_MultiStepTargets_khop_bang_den_duoc_SRS_viet_tay(ShipmentStatus tu)
    {
        var thuc = ShipmentDeliveryStateMachine.MultiStepTargets(tu);

        Assert.Equal(DenDuoc[tu].OrderBy(x => (int)x), thuc.OrderBy(x => (int)x));
        Assert.DoesNotContain(ShipmentStatus.Cancelled, thuc);
        Assert.DoesNotContain(tu, thuc);
        Assert.All(thuc, t => Assert.False(ShipmentDeliveryStateMachine.IsDirectEdge(tu, t), $"{tu}->{t} đã có cạnh trực tiếp, không thuộc #16"));
    }

    [Theory]
    [InlineData(ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returned)]
    [InlineData(ShipmentStatus.Cancelled)]
    [InlineData(ShipmentStatus.Draft)]
    [InlineData(ShipmentStatus.Submitting)]
    [InlineData(ShipmentStatus.SubmitFailed)]
    public void TC36_D119_MultiStepTargets_rong_cho_hap_thu_va_ngoai_may(ShipmentStatus tu)
        => Assert.Empty(ShipmentDeliveryStateMachine.MultiStepTargets(tu));

    // ═════════════════════════ 4 ca TC-36 đích danh: đích không đến được vẫn NÉM 0205 ═════════════════════════

    [Theory]
    [InlineData(ShipmentStatus.InTransit, ShipmentStatus.Cancelled)]
    [InlineData(ShipmentStatus.Returning, ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.InTransit, ShipmentStatus.PickedUp)]
    [InlineData(ShipmentStatus.DeliveryFailed, ShipmentStatus.InTransit)]
    public void TC36_BR003_dich_khong_den_duoc_NEM_0205_cho_moi_nguon_hang(ShipmentStatus from, ShipmentStatus to)
    {
        foreach (var nguon in new[] { ShipmentStatusSource.Webhook, ShipmentStatusSource.Reconciliation, ShipmentStatusSource.Pull, ShipmentStatusSource.Manual })
        {
            var ex = Assert.Throws<BusinessException>(() => ShipmentDeliveryStateMachine.EnsureAllowed(from, to, nguon));
            Assert.Equal(Err0205, ex.Code);
            Assert.Equal(from.ToString(), ex.Data["from"]);
            Assert.Equal(to.ToString(), ex.Data["to"]);
            Assert.Equal("Unreachable", ex.Data["reason"]);
        }
    }

    // ═════════════════════════ Cạnh #2 Created → Cancelled (D-541 #3, S15) ═════════════════════════

    [Theory]
    [InlineData(ShipmentStatusSource.Webhook)]
    [InlineData(ShipmentStatusSource.Reconciliation)]
    [InlineData(ShipmentStatusSource.Pull)]
    public void D541_canh2_Created_Cancelled_ap_duoc_cho_nguon_hang_la_canh_truc_tiep_khong_bo_buoc(ShipmentStatusSource nguon)
    {
        Assert.True(ShipmentDeliveryStateMachine.IsAllowed(ShipmentStatus.Created, ShipmentStatus.Cancelled, nguon));
        Assert.False(ShipmentDeliveryStateMachine.EnsureAllowed(ShipmentStatus.Created, ShipmentStatus.Cancelled, nguon));
    }

    [Fact]
    public void D541_canh2_Created_Cancelled_KHONG_ap_duoc_cho_Manual_NEM_0205()
    {
        Assert.False(ShipmentDeliveryStateMachine.IsAllowed(ShipmentStatus.Created, ShipmentStatus.Cancelled, ShipmentStatusSource.Manual));
        var ex = Assert.Throws<BusinessException>(() => ShipmentDeliveryStateMachine.EnsureAllowed(ShipmentStatus.Created, ShipmentStatus.Cancelled, ShipmentStatusSource.Manual));
        Assert.Equal(Err0205, ex.Code);
    }

    [Fact]
    public void D119_Cancelled_chi_den_duoc_tu_Created_khong_tu_trang_thai_nao_khac_ke_ca_nhay_cap()
    {
        foreach (var from in HoatDong.Where(s => s != ShipmentStatus.Created))
        {
            foreach (var nguon in new[] { ShipmentStatusSource.Webhook, ShipmentStatusSource.Reconciliation, ShipmentStatusSource.Pull, ShipmentStatusSource.Manual })
                Assert.False(ShipmentDeliveryStateMachine.IsAllowed(from, ShipmentStatus.Cancelled, nguon), $"{from}->Cancelled ({nguon}) không được phép");
        }
    }

    // ═════════════════════════ Hấp thụ #11–#13 + ngoài máy + from == to ═════════════════════════

    [Fact]
    public void BR003_hap_thu_Delivered_Returned_Cancelled_la_dung_3_trang_thai_IsActive_la_dung_7()
    {
        Assert.Equal(HapThu.OrderBy(x => (int)x), TatCa.Where(ShipmentDeliveryStateMachine.IsAbsorbing).OrderBy(x => (int)x));
        Assert.Equal(HoatDong.OrderBy(x => (int)x), TatCa.Where(ShipmentDeliveryStateMachine.IsActive).OrderBy(x => (int)x));
        Assert.All(NgoaiMay, s =>
        {
            Assert.False(ShipmentDeliveryStateMachine.IsAbsorbing(s));
            Assert.False(ShipmentDeliveryStateMachine.IsActive(s));
        });
        Assert.All(HapThu, s => Assert.False(ShipmentDeliveryStateMachine.IsActive(s)));
    }

    [Theory]
    [InlineData(ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returned)]
    [InlineData(ShipmentStatus.Cancelled)]
    public void TC11_BR003_hap_thu_ra_moi_dich_moi_nguon_NEM_0205_ly_do_Absorbing(ShipmentStatus hapThu)
    {
        foreach (var to in TatCa)
        {
            foreach (var nguon in new[] { ShipmentStatusSource.Webhook, ShipmentStatusSource.Reconciliation, ShipmentStatusSource.Pull, ShipmentStatusSource.Manual })
            {
                Assert.False(ShipmentDeliveryStateMachine.IsAllowed(hapThu, to, nguon), $"{hapThu}->{to} ({nguon}) phải bị chặn");
                var ex = Assert.Throws<BusinessException>(() => ShipmentDeliveryStateMachine.EnsureAllowed(hapThu, to, nguon));
                Assert.Equal(Err0205, ex.Code);
                Assert.Equal("Absorbing", ex.Data["reason"]);
            }
        }
    }

    [Theory]
    [InlineData(ShipmentStatus.Draft)]
    [InlineData(ShipmentStatus.Submitting)]
    [InlineData(ShipmentStatus.SubmitFailed)]
    public void BR003_trang_thai_SHP001_Draft_Submitting_SubmitFailed_khong_roi_duoc_NEM_0205_NotDeliveryStatus(ShipmentStatus from)
    {
        foreach (var to in HoatDong)
        {
            var ex = Assert.Throws<BusinessException>(() => ShipmentDeliveryStateMachine.EnsureAllowed(from, to, ShipmentStatusSource.Webhook));
            Assert.Equal(Err0205, ex.Code);
            Assert.Equal("NotDeliveryStatus", ex.Data["reason"]);
        }
    }

    [Fact]
    public void D543_do_thi_thuan_from_bang_to_khong_hop_le_ke_ca_trang_thai_hoat_dong_do_thi_khong_co_Unchanged()
    {
        foreach (var s in HoatDong)
        {
            foreach (var nguon in new[] { ShipmentStatusSource.Webhook, ShipmentStatusSource.Reconciliation, ShipmentStatusSource.Pull, ShipmentStatusSource.Manual })
            {
                Assert.False(ShipmentDeliveryStateMachine.IsAllowed(s, s, nguon), $"{s}->{s} ({nguon})");
                var ex = Assert.Throws<BusinessException>(() => ShipmentDeliveryStateMachine.EnsureAllowed(s, s, nguon));
                Assert.Equal(Err0205, ex.Code);
            }
        }
    }

    // ═════════════════════════ Nguồn không thuộc máy ═════════════════════════

    [Fact]
    public void BR003_nguon_Command_khong_thuoc_may_giao_van_NEM_ArgumentException_ca_IsAllowed_lan_EnsureAllowed()
    {
        Assert.Throws<ArgumentException>(() => ShipmentDeliveryStateMachine.IsAllowed(ShipmentStatus.Created, ShipmentStatus.PickedUp, ShipmentStatusSource.Command));
        Assert.Throws<ArgumentException>(() => ShipmentDeliveryStateMachine.EnsureAllowed(ShipmentStatus.Created, ShipmentStatus.PickedUp, ShipmentStatusSource.Command));
        // Command bị chặn kể cả khi cặp (from,to) vốn sẽ bị từ chối vì lý do khác (hấp thụ) — nguồn kiểm TRƯỚC.
        Assert.Throws<ArgumentException>(() => ShipmentDeliveryStateMachine.EnsureAllowed(ShipmentStatus.Delivered, ShipmentStatus.InTransit, ShipmentStatusSource.Command));
    }

    [Fact]
    public void BR003_nguon_enum_la_NEM_ArgumentException()
    {
        Assert.ThrowsAny<ArgumentException>(() => ShipmentDeliveryStateMachine.IsAllowed(ShipmentStatus.Created, ShipmentStatus.PickedUp, (ShipmentStatusSource)99));
        Assert.ThrowsAny<ArgumentException>(() => ShipmentDeliveryStateMachine.EnsureAllowed(ShipmentStatus.Created, ShipmentStatus.PickedUp, (ShipmentStatusSource)(-1)));
    }

    // ═════════════════════════ BR-004 ở mức đồ thị: #6/#10 là cạnh trực tiếp của nguồn hãng nhưng KHÔNG của sửa tay ═════════════════════════

    [Theory]
    [InlineData(ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returning, ShipmentStatus.Returned)]
    public void BR004_canh_6_va_10_do_thi_cho_nguon_hang_nhung_chan_Manual(ShipmentStatus from, ShipmentStatus to)
    {
        Assert.True(ShipmentDeliveryStateMachine.IsAllowed(from, to, ShipmentStatusSource.Webhook));
        Assert.True(ShipmentDeliveryStateMachine.IsAllowed(from, to, ShipmentStatusSource.Reconciliation));
        Assert.False(ShipmentDeliveryStateMachine.IsAllowed(from, to, ShipmentStatusSource.Manual));
    }
}
