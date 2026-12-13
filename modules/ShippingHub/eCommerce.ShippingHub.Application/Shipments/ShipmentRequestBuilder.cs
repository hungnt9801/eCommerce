using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using eCommerce.Address.Carrier;
using eCommerce.ShippingHub.Carriers;
using eCommerce.Sales;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>MỘT hàm dựng <see cref="CarrierCreateShipmentRequest"/></b> (<c>D-131</c>, BR-027, <c>SHP-001-arch</c> §3.5/§3.8) — dùng chung HTTP, A5 gặp <c>Draft</c> và job thử lại (<c>2h</c>).
/// Dựng TỪ DỮ LIỆU ĐÃ LƯU trên <see cref="Shipment"/> (snapshot giao, <c>CodAmount</c>, <c>TotalWeightGrams</c>) + <c>FromAddress</c> cấu hình + dòng hàng (đơn không lưu dòng trên <c>ShpShipments</c>
/// ⇒ bên gọi truyền dòng đọc từ <c>IOrderShippingDirectory</c>). Cửa mã <c>D-110</c> cho CẢ <c>ToAddress</c> và <c>FromAddress</c> — <b>mọi</b> <see cref="BusinessException"/> của cửa mã
/// (<c>Address:0001</c>/<c>0002</c>/<c>0005</c>, <c>0501</c>/<c>0502</c>/<c>0504</c>/<c>0505</c>/<c>0510</c>…) bọc thành <c>eCommerce:Shipping:0102</c> + <c>InnerErrorCode</c>.
/// 🔒 Không UoW, không ghi. Dựng ĐÚNG MỘT LẦN dưới khoá, TRƯỚC khi commit <c>Submitting</c> (provider nhận nguyên instance — cấm tra cửa mã lần hai).
/// </summary>
public class ShipmentRequestBuilder : ITransientDependency
{
    // Số `AdministrativeLevel` của Address (Application.Contracts không tham chiếu Address.Domain ⇒ `Level` là int ở biên — `ICarrierAddressCodeDirectory`).
    private const int LevelTinh = 1;
    private const int LevelXa = 2;
    private const int LevelQuanHuyen = 3;

    public const string InnerErrorCodeKey = "InnerErrorCode";

    private readonly ICarrierAddressCodeDirectory _codes;

    public ShipmentRequestBuilder(ICarrierAddressCodeDirectory codes)
    {
        _codes = codes;
    }

    /// <summary>
    /// Kiểm cấu hình <c>FromAddress</c> (Pha 0, §3.8): thiếu Name/Phone/AddressLine/<c>SchemaVersion</c> hoặc thiếu mã cấp mà mô hình cần ⇒ <c>0101</c> (fail-closed).
    /// </summary>
    public static void EnsureFromAddressConfigured(string providerCode, ShippingHubProviderOptions options, CarrierAddressModel addressModel)
    {
        ArgumentNullException.ThrowIfNull(options);
        var f = options.FromAddress;
        var thieu = f is null
                    || string.IsNullOrWhiteSpace(f.Name) || string.IsNullOrWhiteSpace(f.Phone) || string.IsNullOrWhiteSpace(f.AddressLine)
                    || f.SchemaVersion is not > 0
                    || string.IsNullOrWhiteSpace(f.ProvinceCode) || string.IsNullOrWhiteSpace(f.WardCode)
                    || (addressModel == CarrierAddressModel.ThreeLevel && string.IsNullOrWhiteSpace(f.DistrictCode));
        if (thieu)
            throw new BusinessException(ShippingHubErrorCodes.CarrierNotConfigured).WithData("provider", providerCode).WithData("missing", "FromAddress");
    }

    /// <summary>
    /// Dựng request. <paramref name="addressModel"/> = mô hình địa chỉ của hãng (<c>ShpCarriers.AddressModel</c>): hai cấp ⇒ tỉnh + xã; ba cấp ⇒ tỉnh + huyện + xã;
    /// <c>Both</c> ⇒ ba cấp khi snapshot có mã huyện, ngược lại hai cấp.
    /// </summary>
    /// <exception cref="BusinessException"><c>0101</c> (cấu hình kho gửi), <c>0102</c> (cửa mã/thiếu cấp), <c>0107</c> (snapshot giao thiếu), <c>0110</c> (thiếu cân — chỉ khi dữ liệu hỏng sau Pha 0).</exception>
    public virtual async Task<CarrierCreateShipmentRequest> BuildAsync(
        Shipment shipment,
        ShippingHubProviderOptions options,
        CarrierAddressModel addressModel,
        IReadOnlyList<OrderShippingLineDto> lines,
        string? note,
        string correlationId,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(shipment);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(lines);

        EnsureFromAddressConfigured(shipment.ProviderCode, options, addressModel);

        var coSnapshot = !string.IsNullOrWhiteSpace(shipment.RecipientName) && !string.IsNullOrWhiteSpace(shipment.RecipientPhone)
                         && !string.IsNullOrWhiteSpace(shipment.DeliveryXaCode) && !string.IsNullOrWhiteSpace(shipment.DeliveryDiaChiDayDu)
                         && shipment.DeliverySchemaVersion is > 0;
        if (!coSnapshot)
            throw new BusinessException(ShippingHubErrorCodes.DonChuaCoDiaChiGiao).WithData("shipmentId", shipment.Id);

        if (shipment.TotalWeightGrams is not > 0)
            throw new BusinessException(ShippingHubErrorCodes.DonThieuCanNang).WithData("shipmentId", shipment.Id);

        var codMinor = ShippingMoney.ToVndMinorUnits(shipment.CodAmount);

        // To: mã của TA trong snapshot + SchemaVersion CỦA snapshot (cấm tra chéo phiên bản).
        var denBaCap = NeedDistrict(addressModel, !string.IsNullOrWhiteSpace(shipment.DeliveryHuyenCode));
        var to = await ResolveAddressAsync(
            shipment.ProviderCode, shipment.DeliverySchemaVersion!.Value,
            shipment.DeliveryTinhCode, denBaCap ? shipment.DeliveryHuyenCode : null, shipment.DeliveryXaCode,
            denBaCap, ct);

        var f = options.FromAddress;
        var fromBaCap = NeedDistrict(addressModel, !string.IsNullOrWhiteSpace(f.DistrictCode));
        var from = await ResolveAddressAsync(
            shipment.ProviderCode, f.SchemaVersion!.Value, f.ProvinceCode, fromBaCap ? f.DistrictCode : null, f.WardCode, fromBaCap, ct);

        var toAddress = new CarrierAddress(
            shipment.RecipientName!, shipment.RecipientPhone!, shipment.DeliveryDiaChiDayDu!,
            to.ProvinceCode, to.ProvinceName, to.DistrictCode, to.DistrictName, to.WardCode, to.WardName);
        var fromAddress = new CarrierAddress(
            f.Name, f.Phone, f.AddressLine,
            from.ProvinceCode, from.ProvinceName, from.DistrictCode, from.DistrictName, from.WardCode, from.WardName);

        var items = lines.Select(l => new CarrierShipmentItem(l.Sku, l.Quantity, l.UnitWeightGram ?? 0)).ToList();

        return new CarrierCreateShipmentRequest(
            shipment.ClientOrderCode,
            toAddress,
            fromAddress,
            shipment.TotalWeightGrams.Value,
            codMinor,
            shipment.CodCurrency,
            string.IsNullOrWhiteSpace(options.DefaultServiceId) ? null : options.DefaultServiceId,
            string.IsNullOrWhiteSpace(note) ? null : note,
            items,
            correlationId);
    }

    /// <summary>
    /// Dựng <see cref="CarrierFeeRequest"/> cho ƯỚC TÍNH phí (lát <c>W20-2g</c>) — cùng cửa mã <c>D-110</c> và cùng <c>FromAddress</c> cấu hình như <see cref="BuildAsync"/>, nhưng đích là mã đơn vị của TA
    /// (snapshot đơn hoặc <c>AddressId</c> giỏ) + cân + COD đã quy số nguyên (<c>null</c> khi giỏ). Không UoW, không ghi. Mọi lỗi cửa mã ⇒ <c>0102</c> + <c>InnerErrorCode</c>; thiếu <c>FromAddress</c> ⇒ <c>0101</c>.
    /// </summary>
    public virtual async Task<CarrierFeeRequest> BuildFeeRequestAsync(
        string providerCode,
        ShippingHubProviderOptions options,
        CarrierAddressModel addressModel,
        int toSchemaVersion,
        string? toTinhCode,
        string? toHuyenCode,
        string? toXaCode,
        int totalWeightGrams,
        long? codAmountMinorUnits,
        string currencyCode,
        string correlationId,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        EnsureFromAddressConfigured(providerCode, options, addressModel);

        var denBaCap = NeedDistrict(addressModel, !string.IsNullOrWhiteSpace(toHuyenCode));
        var to = await ResolveAddressAsync(providerCode, toSchemaVersion, toTinhCode, denBaCap ? toHuyenCode : null, toXaCode, denBaCap, ct);

        var f = options.FromAddress;
        var fromBaCap = NeedDistrict(addressModel, !string.IsNullOrWhiteSpace(f.DistrictCode));
        var from = await ResolveAddressAsync(providerCode, f.SchemaVersion!.Value, f.ProvinceCode, fromBaCap ? f.DistrictCode : null, f.WardCode, fromBaCap, ct);

        return new CarrierFeeRequest(
            from.ProvinceCode, from.DistrictCode, from.WardCode,
            to.ProvinceCode, to.DistrictCode, to.WardCode,
            string.IsNullOrWhiteSpace(options.DefaultServiceId) ? null : options.DefaultServiceId,
            totalWeightGrams,
            codAmountMinorUnits,
            currencyCode,
            correlationId);
    }

    /// <summary>
    /// SHA-256 hex thường của payload CANONICAL (mọi trường trừ <c>CorrelationId</c> — đổi mỗi request, không được làm đổi băm) — cột <c>RequestPayloadHash</c> của attempt
    /// và <c>payloadJson</c> cho <c>IIdempotencyGuard</c> (cùng attempt phát lại ⇒ cùng băm; khác ⇒ <c>XungDotPayload</c>). 🔒 Không PII ra log: chỉ băm đi vào DB.
    /// </summary>
    public static string CanonicalPayloadJson(CarrierCreateShipmentRequest r)
    {
        ArgumentNullException.ThrowIfNull(r);
        return JsonSerializer.Serialize(new
        {
            r.ClientOrderCode,
            r.ToAddress,
            r.FromAddress,
            r.TotalWeightGrams,
            r.CodAmountMinorUnits,
            r.CurrencyCode,
            r.ProviderServiceId,
            r.Note,
            r.Items,
        });
    }

    public static string PayloadHash(string canonicalPayloadJson)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalPayloadJson))).ToLowerInvariant();

    private static bool NeedDistrict(CarrierAddressModel model, bool coMaHuyen)
        => model == CarrierAddressModel.ThreeLevel || (model == CarrierAddressModel.Both && coMaHuyen);

    private sealed record ResolvedAddress(
        string? ProvinceCode, string? ProvinceName, string? DistrictCode, string? DistrictName, string? WardCode, string? WardName);

    private async Task<ResolvedAddress> ResolveAddressAsync(
        string providerCode, int schemaVersion, string? tinhCode, string? huyenCode, string? xaCode, bool canHuyen, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(tinhCode) || string.IsNullOrWhiteSpace(xaCode) || (canHuyen && string.IsNullOrWhiteSpace(huyenCode)))
        {
            // Thiếu cấp bắt buộc của mô hình địa chỉ hãng (E2) — không gọi cửa mã.
            throw new BusinessException(ShippingHubErrorCodes.InvalidAddressForCarrier)
                .WithData("provider", providerCode).WithData("reason", "ThieuCapBatBuoc");
        }

        var tinh = await ResolveAsync(providerCode, schemaVersion, LevelTinh, tinhCode, ct);
        var xa = await ResolveAsync(providerCode, schemaVersion, LevelXa, xaCode, ct);
        (string Code, string Name)? huyen = canHuyen ? await ResolveAsync(providerCode, schemaVersion, LevelQuanHuyen, huyenCode!, ct) : null;

        return new ResolvedAddress(tinh.Code, tinh.Name, huyen?.Code, huyen?.Name, xa.Code, xa.Name);
    }

    private async Task<(string Code, string Name)> ResolveAsync(string providerCode, int schemaVersion, int level, string code, CancellationToken ct)
    {
        try
        {
            var kq = await _codes.ResolveCarrierAddressCodeByCodeAsync(
                new ResolveCarrierAddressCodeByCodeRequest(providerCode, schemaVersion, level, code), ct);
            return (kq.Mapping.CarrierAddressCode, kq.Mapping.CarrierAddressName);
        }
        catch (BusinessException ex)
        {
            // Bọc MỌI lỗi nghiệp vụ của cửa mã thành 0102 + mã gốc (D-110, D-131).
            throw new BusinessException(ShippingHubErrorCodes.InvalidAddressForCarrier, innerException: ex)
                .WithData("provider", providerCode)
                .WithData("level", level)
                .WithData(InnerErrorCodeKey, ex.Code ?? string.Empty);
        }
    }
}
