using System.Reflection;
using eCommerce.Address.Carrier;
using eCommerce.HttpApi.Controllers;
using eCommerce.Sales;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Shipments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Volo.Abp;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2f-2` (phiên `N240`, vai `qa`) — phần ĐƠN VỊ (không DB/Host): đồng bộ UoW/quyền controller ↔ app service (reflection, `D-503` Q3, `D-515` (1)),
/// controller chỉ ủy quyền, và TC-72 (hàm dựng `ShipmentRequestBuilder`: cân/COD/`ToAddress` chỉ từ `Shipment`, `D-521` (1)(i)).
/// Phần cần Host + PostgreSQL + Redis thật (TC-70/74b,c/75/77, map HTTP của Host, probe DI) ở `test/eCommerce.IntegrationTests/ShippingHubLat2f2HostTests.cs`.
/// </summary>
public class ShippingHubLat2f2Tests
{
    private static readonly DateTime Moc = new(2026, 12, 13, 8, 0, 0, DateTimeKind.Utc);

    // ═════════════════════════ Controller ↔ app service (reflection) ═════════════════════════

    /// <summary>action controller → method app service cùng nghĩa (SRS §6.2 ↔ §6.1).</summary>
    public static TheoryData<string, string> BangAction => new()
    {
        { nameof(ShipmentController.CreateAsync), nameof(IShipmentAppService.CreateShipmentAsync) },
        { nameof(ShipmentController.CancelAsync), nameof(IShipmentAppService.CancelShipmentAsync) },
        { nameof(ShipmentController.GetAsync), nameof(IShipmentAppService.GetAsync) },
        { nameof(ShipmentController.GetListAsync), nameof(IShipmentAppService.GetListAsync) },
        { nameof(ShipmentController.GetCreateAttemptsAsync), nameof(IShipmentAppService.GetCreateAttemptsAsync) },
        // W20-2g (D-526…D-530): +6 action ước tính phí / hãng / bảng giá.
        { nameof(ShipmentController.EstimateOrderFeeAsync), nameof(IShipmentAppService.EstimateOrderFeeAsync) },
        { nameof(ShipmentController.EstimateCartFeeAsync), nameof(IShipmentAppService.EstimateCartFeeAsync) },
        { nameof(ShipmentController.GetCarriersAsync), nameof(IShipmentAppService.GetCarriersAsync) },
        { nameof(ShipmentController.UpsertCarrierAsync), nameof(IShipmentAppService.UpsertCarrierAsync) },
        { nameof(ShipmentController.GetRatesAsync), nameof(IShipmentAppService.GetRatesAsync) },
        { nameof(ShipmentController.ImportRatesAsync), nameof(IShipmentAppService.ImportRatesAsync) },
        // W21-2e (SHP-002, D-525/D-548): +8 action sự kiện / đối soát tay / sửa tay / lệch / ánh xạ.
        { nameof(ShipmentController.GetEventsAsync), nameof(IShipmentAppService.GetEventsAsync) },
        { nameof(ShipmentController.ReconcileAsync), nameof(IShipmentAppService.TriggerReconcileAsync) },
        { nameof(ShipmentController.OverrideStatusAsync), nameof(IShipmentAppService.OverrideStatusAsync) },
        { nameof(ShipmentController.GetDiscrepanciesAsync), nameof(IShipmentAppService.GetDiscrepanciesAsync) },
        { nameof(ShipmentController.ResolveDiscrepancyAsync), nameof(IShipmentAppService.ResolveDiscrepancyAsync) },
        { nameof(ShipmentController.GetStatusMappingsAsync), nameof(IShipmentAppService.GetStatusMappingsAsync) },
        { nameof(ShipmentController.UpsertStatusMappingAsync), nameof(IShipmentAppService.UpsertStatusMappingAsync) },
        { nameof(ShipmentController.ApproveStatusMappingAsync), nameof(IShipmentAppService.ApproveStatusMappingAsync) },
    };

    private static MethodInfo Action(string ten) => typeof(ShipmentController).GetMethod(ten, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;

    private static MethodInfo AppMethod(string ten) => typeof(ShipmentAppService).GetMethod(ten, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;

    [Fact]
    public void TC08_f_Controller_co_DUNG_24_action__19_khop_method_cua_IShipmentAppService_5_khop_IShipmentCodAppService()
    {
        var actions = typeof(ShipmentController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => m.Name).OrderBy(x => x).ToArray();
        Assert.Equal(24, actions.Length); // 11 (SHP-001) + 8 (SHP-002 W21-2e) + 5 (SHP-003 W28-2b2; đủ 27 khi có verify/close-unknown/cod-reconcile)
        Assert.Equal(BangAction.Select(r => (string)r[0]).Concat(ShippingHubCodAdjusterTests.BangCod.Select(r => (string)r[0])).OrderBy(x => x).ToArray(), actions);
        Assert.Equal(19, typeof(IShipmentAppService).GetMethods().Length); // bảng trên phủ đủ mọi method hợp đồng
        // đối chiếu HAI CHIỀU với method app service: mỗi method hợp đồng có đúng MỘT action đại diện (không bỏ sót, không trùng)
        Assert.Equal(
            typeof(IShipmentAppService).GetMethods().Select(m => m.Name).OrderBy(x => x).ToArray(),
            BangAction.Select(r => (string)r[1]).OrderBy(x => x).ToArray());
    }

    [Fact]
    public void TC08_g_Controller_Authorize_tran_cap_class_0_AllowAnonymous_va_ApiController_Route_dung_BR016()
    {
        var t = typeof(ShipmentController);
        var a = Assert.Single(t.GetCustomAttributes<AuthorizeAttribute>(inherit: false));
        Assert.True(string.IsNullOrEmpty(a.Policy), "[Authorize] cấp class phải trần (không policy) — quyền ở từng action.");
        Assert.Empty(t.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
        Assert.NotNull(t.GetCustomAttribute<ApiControllerAttribute>());
        Assert.Equal("api/v1/shipping", Assert.Single(t.GetCustomAttributes<RouteAttribute>(inherit: false)).Template);

        foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            Assert.Empty(m.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
    }

    [Theory]
    [MemberData(nameof(BangAction))]
    public void TC08_h_Moi_action_co_Authorize_dung_hang_Shipping_va_KHOP_quyen_cua_method_app_service_cung_ten(string action, string appMethod)
    {
        var qCtrl = Assert.Single(Action(action).GetCustomAttributes<AuthorizeAttribute>(inherit: false)).Policy;
        var qApp = Assert.Single(AppMethod(appMethod).GetCustomAttributes<AuthorizeAttribute>(inherit: false)).Policy;

        Assert.False(string.IsNullOrWhiteSpace(qCtrl));
        Assert.Equal(qApp, qCtrl); // đồng bộ quyền controller ↔ app service (không lệch ⇒ không thủng/khoá nhầm)
        Assert.StartsWith("eCommerce.Shipping.", qCtrl, StringComparison.Ordinal);
    }

    [Fact]
    public void TC08_i_Quyen_tung_action_dung_theo_SRS_6_2_Create_Cancel_View()
    {
        string P(string a) => Action(a).GetCustomAttributes<AuthorizeAttribute>(inherit: false).Single().Policy!;
        Assert.Equal(eCommerceConsts.Permissions.Shipping.ShipmentsCreate, P(nameof(ShipmentController.CreateAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.ShipmentsCancel, P(nameof(ShipmentController.CancelAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.ShipmentsView, P(nameof(ShipmentController.GetAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.ShipmentsView, P(nameof(ShipmentController.GetListAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.ShipmentsView, P(nameof(ShipmentController.GetCreateAttemptsAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.ShipmentsEstimate, P(nameof(ShipmentController.EstimateOrderFeeAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.ShipmentsEstimate, P(nameof(ShipmentController.EstimateCartFeeAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.CarriersView, P(nameof(ShipmentController.GetCarriersAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.CarriersManage, P(nameof(ShipmentController.UpsertCarrierAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.RatesView, P(nameof(ShipmentController.GetRatesAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.RatesManage, P(nameof(ShipmentController.ImportRatesAsync)));
        // W21-2e (SRS §9): đọc sự kiện dùng CHUNG Shipments.View (không thêm quyền); 7 quyền còn lại mỗi quyền đúng một action.
        Assert.Equal(eCommerceConsts.Permissions.Shipping.ShipmentsView, P(nameof(ShipmentController.GetEventsAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.ShipmentsReconcile, P(nameof(ShipmentController.ReconcileAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.ShipmentsOverride, P(nameof(ShipmentController.OverrideStatusAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.DiscrepanciesView, P(nameof(ShipmentController.GetDiscrepanciesAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.DiscrepanciesResolve, P(nameof(ShipmentController.ResolveDiscrepancyAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.StatusMappingsView, P(nameof(ShipmentController.GetStatusMappingsAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.StatusMappingsManage, P(nameof(ShipmentController.UpsertStatusMappingAsync)));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.StatusMappingsApprove, P(nameof(ShipmentController.ApproveStatusMappingAsync)));

        // Create ≠ Cancel ≠ View (không dùng chung một quyền cho ghi và đọc).
        Assert.Equal(3, new[] { P(nameof(ShipmentController.CreateAsync)), P(nameof(ShipmentController.CancelAsync)), P(nameof(ShipmentController.GetAsync)) }.Distinct().Count());
    }

    [Theory]
    [InlineData(nameof(ShipmentController.CreateAsync), nameof(IShipmentAppService.CreateShipmentAsync), true)]
    [InlineData(nameof(ShipmentController.CancelAsync), nameof(IShipmentAppService.CancelShipmentAsync), true)]
    [InlineData(nameof(ShipmentController.GetAsync), nameof(IShipmentAppService.GetAsync), false)]
    [InlineData(nameof(ShipmentController.GetListAsync), nameof(IShipmentAppService.GetListAsync), false)]
    [InlineData(nameof(ShipmentController.GetCreateAttemptsAsync), nameof(IShipmentAppService.GetCreateAttemptsAsync), false)]
    [InlineData(nameof(ShipmentController.EstimateOrderFeeAsync), nameof(IShipmentAppService.EstimateOrderFeeAsync), false)]
    [InlineData(nameof(ShipmentController.EstimateCartFeeAsync), nameof(IShipmentAppService.EstimateCartFeeAsync), false)]
    [InlineData(nameof(ShipmentController.GetCarriersAsync), nameof(IShipmentAppService.GetCarriersAsync), false)]
    [InlineData(nameof(ShipmentController.UpsertCarrierAsync), nameof(IShipmentAppService.UpsertCarrierAsync), false)]
    [InlineData(nameof(ShipmentController.GetRatesAsync), nameof(IShipmentAppService.GetRatesAsync), false)]
    [InlineData(nameof(ShipmentController.ImportRatesAsync), nameof(IShipmentAppService.ImportRatesAsync), false)]
    // W21-2e: CHỈ đối soát tay gọi hãng ngoài transaction ⇒ isTransactional:false ở CẢ action lẫn method; 7 action còn lại không gắn.
    [InlineData(nameof(ShipmentController.GetEventsAsync), nameof(IShipmentAppService.GetEventsAsync), false)]
    [InlineData(nameof(ShipmentController.ReconcileAsync), nameof(IShipmentAppService.TriggerReconcileAsync), true)]
    [InlineData(nameof(ShipmentController.OverrideStatusAsync), nameof(IShipmentAppService.OverrideStatusAsync), false)]
    [InlineData(nameof(ShipmentController.GetDiscrepanciesAsync), nameof(IShipmentAppService.GetDiscrepanciesAsync), false)]
    [InlineData(nameof(ShipmentController.ResolveDiscrepancyAsync), nameof(IShipmentAppService.ResolveDiscrepancyAsync), false)]
    [InlineData(nameof(ShipmentController.GetStatusMappingsAsync), nameof(IShipmentAppService.GetStatusMappingsAsync), false)]
    [InlineData(nameof(ShipmentController.UpsertStatusMappingAsync), nameof(IShipmentAppService.UpsertStatusMappingAsync), false)]
    [InlineData(nameof(ShipmentController.ApproveStatusMappingAsync), nameof(IShipmentAppService.ApproveStatusMappingAsync), false)]
    public void BR002_D503Q3_UnitOfWork_controller_DONG_BO_voi_app_service__Create_Cancel_isTransactional_false__3_action_doc_khong_gan(string action, string appMethod, bool coUow)
    {
        var uCtrl = Action(action).GetCustomAttributes<UnitOfWorkAttribute>(inherit: false).SingleOrDefault();
        var uApp = AppMethod(appMethod).GetCustomAttributes<UnitOfWorkAttribute>(inherit: false).SingleOrDefault();

        if (!coUow)
        {
            Assert.Null(uCtrl);
            Assert.Null(uApp);
            return;
        }

        Assert.NotNull(uCtrl);
        Assert.NotNull(uApp);
        Assert.Equal(false, uCtrl!.IsTransactional);              // POST mặc định transactional nếu thiếu ⇒ lời gọi hãng nằm trong transaction (BR-002)
        Assert.Equal(uApp!.IsTransactional, uCtrl.IsTransactional); // PHẢI cùng thuộc tính với app service
        Assert.False(uCtrl.IsDisabled);
        Assert.Empty(typeof(ShipmentController).GetCustomAttributes<UnitOfWorkAttribute>(inherit: false)); // không đặt cấp class (3 action đọc không bị ảnh hưởng)
    }

    [Theory]
    [InlineData(nameof(ShipmentController.CreateAsync), typeof(HttpPostAttribute), "orders/{orderId:guid}/shipments")]
    [InlineData(nameof(ShipmentController.CancelAsync), typeof(HttpPostAttribute), "shipments/{id:guid}/cancel")]
    [InlineData(nameof(ShipmentController.GetAsync), typeof(HttpGetAttribute), "shipments/{id:guid}")]
    [InlineData(nameof(ShipmentController.GetListAsync), typeof(HttpGetAttribute), "shipments")]
    [InlineData(nameof(ShipmentController.GetCreateAttemptsAsync), typeof(HttpGetAttribute), "shipments/{id:guid}/create-attempts")]
    [InlineData(nameof(ShipmentController.EstimateOrderFeeAsync), typeof(HttpPostAttribute), "shipments/estimate-order-fee")]
    [InlineData(nameof(ShipmentController.EstimateCartFeeAsync), typeof(HttpPostAttribute), "shipments/estimate-cart-fee")]
    [InlineData(nameof(ShipmentController.GetCarriersAsync), typeof(HttpGetAttribute), "carriers")]
    [InlineData(nameof(ShipmentController.UpsertCarrierAsync), typeof(HttpPutAttribute), "carriers")]
    [InlineData(nameof(ShipmentController.GetRatesAsync), typeof(HttpGetAttribute), "rates")]
    [InlineData(nameof(ShipmentController.ImportRatesAsync), typeof(HttpPostAttribute), "rates/import")]
    [InlineData(nameof(ShipmentController.GetEventsAsync), typeof(HttpGetAttribute), "shipments/{id:guid}/events")]
    [InlineData(nameof(ShipmentController.ReconcileAsync), typeof(HttpPostAttribute), "shipments/{id:guid}/reconcile")]
    [InlineData(nameof(ShipmentController.OverrideStatusAsync), typeof(HttpPostAttribute), "shipments/{id:guid}/override-status")]
    [InlineData(nameof(ShipmentController.GetDiscrepanciesAsync), typeof(HttpGetAttribute), "discrepancies")]
    [InlineData(nameof(ShipmentController.ResolveDiscrepancyAsync), typeof(HttpPostAttribute), "discrepancies/{id:guid}/resolve")]
    [InlineData(nameof(ShipmentController.GetStatusMappingsAsync), typeof(HttpGetAttribute), "status-mappings")]
    [InlineData(nameof(ShipmentController.UpsertStatusMappingAsync), typeof(HttpPutAttribute), "status-mappings")]
    [InlineData(nameof(ShipmentController.ApproveStatusMappingAsync), typeof(HttpPostAttribute), "status-mappings/{id:guid}/approve")]
    public void SRS_6_2_Route_va_verb_19_endpoint_dung(string action, Type verb, string template)
    {
        var a = (HttpMethodAttribute)Assert.Single(Action(action).GetCustomAttributes(verb, inherit: false));
        Assert.Equal(template, a.Template);
    }

    [Fact]
    public void BR016_Controller_chi_UY_QUYEN__chi_phu_thuoc_2_interface_app_service_0_repository_0_DbContext_0_try_catch_map_loi()
    {
        var t = typeof(ShipmentController);

        var ctor = Assert.Single(t.GetConstructors());
        Assert.Equal(new[] { typeof(IShipmentAppService), typeof(IShipmentCodAppService) }, ctor.GetParameters().Select(p => p.ParameterType).ToArray()); // danh sách đóng D-118

        var truong = t.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(f => !f.Name.Contains("k__BackingField", StringComparison.Ordinal)).Select(f => f.FieldType).ToArray();
        Assert.Equal(new[] { typeof(IShipmentAppService), typeof(IShipmentCodAppService) }, truong);

        // App service là hợp đồng, không phải lớp cụ thể ⇒ không kéo Application vào HttpApi.
        Assert.DoesNotContain(t.Assembly.GetReferencedAssemblies(), a => a.Name == "eCommerce.ShippingHub.Application");

        // Mọi action trả Task (không trả IActionResult tự dựng ⇒ không tự map lỗi).
        foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            Assert.True(typeof(Task).IsAssignableFrom(m.ReturnType) && m.ReturnType.IsGenericType, $"{m.Name} phải trả Task<DTO> của hợp đồng.");
    }

    [Fact]
    public void Controller_Cancel_body_chi_co_reason_bat_buoc_toi_da_500_bang_hang_cua_app_service()
    {
        var p = typeof(CancelShipmentRequest).GetProperties().Single();
        Assert.Equal("Reason", p.Name);
        Assert.NotNull(p.GetCustomAttribute<System.ComponentModel.DataAnnotations.RequiredAttribute>());
        Assert.Equal(ShipmentAppService.CancelReasonMaxLength, p.GetCustomAttribute<System.ComponentModel.DataAnnotations.StringLengthAttribute>()!.MaximumLength);
    }

    // ═════════════════════════ TC-72 — hàm dựng chỉ từ Shipment ═════════════════════════

    private sealed class CuaMaGia : ICarrierAddressCodeDirectory
    {
        public List<ResolveCarrierAddressCodeByCodeRequest> DaGoi { get; } = new();

        public Task<CarrierAddressCodeResultDto> ResolveCarrierAddressCodeByCodeAsync(ResolveCarrierAddressCodeByCodeRequest request, CancellationToken ct = default)
        {
            DaGoi.Add(request);
            var mapping = new CarrierAddressMappingContractDto(
                Guid.NewGuid(), request.CarrierCode, request.Level.ToString(), $"H{request.Level}-{request.Code}", $"Ten-{request.Code}", Guid.NewGuid(), 1, 1, Moc);
            var unit = new AdministrativeUnitContractDto(mapping.OurAdministrativeUnitId, request.SchemaVersion, request.Level, request.Code, $"Ten-{request.Code}", null, true);
            return Task.FromResult(new CarrierAddressCodeResultDto(mapping, unit));
        }
    }

    private static ShippingHubProviderOptions OptsDu() => new()
    {
        Enabled = true,
        FromAddress = new ShippingHubFromAddressOptions { Name = "Kho", Phone = "0900000000", AddressLine = "1 Kho", SchemaVersion = 1, ProvinceCode = "KP", WardCode = "KX" },
    };

    private static Shipment ShipmentCoSnapshot(int canNang, decimal cod)
    {
        var orderId = Guid.NewGuid();
        var snap = new ShipmentDeliverySnapshot("Nguyen Van A", "0911111111", 1, "T01", null, "X01", "Tinh", null, "Xa", "5 Duong", "5 Duong, Xa, Tinh");
        return new Shipment(Guid.NewGuid(), null, orderId, "DH-72", 1, "pos", "ghn", ShipmentCodes.TaoClientOrderCode(orderId, 1), cod, "VND", Moc, canNang, null, snap);
    }

    [Fact]
    public async Task TC72_BR027_BR021_BR014_Hamdung_lay_can_COD_ToAddress_TU_Shipment__KHONG_tinh_lai_tu_lines()
    {
        var s = ShipmentCoSnapshot(canNang: 1000, cod: 250000m);
        // `lines` đọc lại: tổng cân 3 × 900 = 2700 g (khác 1000) — đơn đã đổi cân/COD sau khi Shipment được lưu.
        var lines = new List<OrderShippingLineDto> { new("SKU-A", 3m, 900) };
        var cua = new CuaMaGia();

        var r = await new ShipmentRequestBuilder(cua).BuildAsync(s, OptsDu(), CarrierAddressModel.TwoLevel, lines, note: null, "corr-72");

        Assert.Equal(1000, r.TotalWeightGrams);                                      // KHÔNG phải 2700
        Assert.Equal(ShippingMoney.ToVndMinorUnits(250000m), r.CodAmountMinorUnits);
        Assert.Equal(250000L, r.CodAmountMinorUnits);
        Assert.Equal("VND", r.CurrencyCode);
        Assert.Equal(s.ClientOrderCode, r.ClientOrderCode);

        // ToAddress = snapshot trên Shipment (tên/điện thoại/địa chỉ đầy đủ) + mã hãng dịch từ mã của TA trong snapshot
        Assert.Equal("Nguyen Van A", r.ToAddress.RecipientName);
        Assert.Equal("0911111111", r.ToAddress.RecipientPhone);
        Assert.Equal("5 Duong, Xa, Tinh", r.ToAddress.AddressLine);
        Assert.Equal("H1-T01", r.ToAddress.ProvinceCode);
        Assert.Equal("H2-X01", r.ToAddress.WardCode);
        Assert.Null(r.ToAddress.DistrictCode); // 2 cấp
        Assert.Equal("Kho", r.FromAddress.RecipientName);
        Assert.Equal("H1-KP", r.FromAddress.ProvinceCode);

        // Items khớp lines (chỉ dựng Items từ lines)
        var item = Assert.Single(r.Items);
        Assert.Equal(("SKU-A", 3m, 900), (item.Sku, item.Quantity, item.WeightGrams));

        Assert.Equal("corr-72", r.CorrelationId);
        Assert.Equal(4, cua.DaGoi.Count); // to: tỉnh + xã, from: tỉnh + xã — cửa mã đúng 4 lần
        Assert.All(cua.DaGoi.Take(2), c => Assert.Equal(1, c.SchemaVersion));
    }

    [Theory]
    [InlineData(500, 99000)]
    [InlineData(1, 1)]
    [InlineData(31000, 1000000)]
    public async Task TC72_Hamdung_theo_gia_tri_Shipment_moi_to_hop_can_COD__lines_khac_han(int canNang, int cod)
    {
        var s = ShipmentCoSnapshot(canNang, cod);
        var lines = new List<OrderShippingLineDto> { new("S1", 2m, 7777), new("S2", 1m, null) };

        var r = await new ShipmentRequestBuilder(new CuaMaGia()).BuildAsync(s, OptsDu(), CarrierAddressModel.TwoLevel, lines, "ghi chu", "c");

        Assert.Equal(canNang, r.TotalWeightGrams);
        Assert.Equal((long)cod, r.CodAmountMinorUnits);
        Assert.Equal(2, r.Items.Count);
        Assert.Equal(0, r.Items[1].WeightGrams); // UnitWeightGram null ⇒ 0 ở Items (không đổi tổng cân của Shipment)
        Assert.Equal("ghi chu", r.Note);
    }

    [Fact]
    public async Task TC72_Shipment_khong_co_can_NEM_0110_khong_tu_tinh_tu_lines__va_thieu_snapshot_NEM_0107()
    {
        var lines = new List<OrderShippingLineDto> { new("S1", 1m, 500) };
        var b = new ShipmentRequestBuilder(new CuaMaGia());

        var orderId = Guid.NewGuid();
        var snap = new ShipmentDeliverySnapshot("A", "0911111111", 1, "T01", null, "X01", null, null, null, null, "dc");
        var khongCan = new Shipment(Guid.NewGuid(), null, orderId, "DH", 1, null, "ghn", ShipmentCodes.TaoClientOrderCode(orderId, 1), 0m, "VND", Moc, totalWeightGrams: null, null, snap);
        var ex110 = await Assert.ThrowsAsync<BusinessException>(() => b.BuildAsync(khongCan, OptsDu(), CarrierAddressModel.TwoLevel, lines, null, "c"));
        Assert.Equal(ShippingHubErrorCodes.DonThieuCanNang, ex110.Code);

        var khongSnap = new Shipment(Guid.NewGuid(), null, orderId, "DH", 2, null, "ghn", ShipmentCodes.TaoClientOrderCode(orderId, 2), 0m, "VND", Moc, 100, null, null);
        var ex107 = await Assert.ThrowsAsync<BusinessException>(() => b.BuildAsync(khongSnap, OptsDu(), CarrierAddressModel.TwoLevel, lines, null, "c"));
        Assert.Equal(ShippingHubErrorCodes.DonChuaCoDiaChiGiao, ex107.Code);
    }
}
