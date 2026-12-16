namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Kết quả adapter hãng khi TẠO vận đơn — <b>nguyên văn</b> <c>SHP-001</c> §6.1 (<c>D-129</c>/<c>D-130</c>). Record trơn, <b>không</b> kiểm bất biến ở ctor:
/// <see cref="Shipments.ShipmentFailureMapper"/> phải toàn phần với MỌI tổ hợp adapter trả (kể cả <c>AlreadyExisted = true</c> + <c>Success = false</c>, S17).
/// 📌 Dựng ở lát <c>W20-2d</c> vì mapper cần kiểu này; lát <c>W20-2e</c> (cổng adapter) dùng lại, KHÔNG dựng lại.
/// </summary>
/// <param name="Success">Hãng báo thành công.</param>
/// <param name="AlreadyExisted">Hãng báo "mã đơn đã tồn tại" (A1) — mapper xét TRƯỚC <paramref name="Success"/> (S17).</param>
/// <param name="ProviderTrackingCode">Mã vận đơn hãng; hợp lệ khi khác rỗng/khoảng trắng và ≤ 64 ký tự (§3.2 #3, S16).</param>
/// <param name="ActualShippingFee">Phí HÃNG báo (nguồn sự thật, ADR-04); hợp lệ khi ≥ 0 (S11).</param>
/// <param name="CurrencyCode">Hợp lệ khi khớp <c>^[A-Z]{3}$</c> (S11).</param>
/// <param name="SlaDueAtUtc">Hạn SLA hãng báo (nếu có).</param>
/// <param name="ProviderServiceId">Mã dịch vụ hãng dùng.</param>
/// <param name="FailureCode">Mã lỗi nghiệp vụ của TA (<c>eCommerce:Shipping:…</c>).</param>
/// <param name="FailureKind">Loại lỗi (<see cref="CarrierFailureKind"/>).</param>
/// <param name="FailureMessage">Thông điệp lỗi — ĐÃ CHE trước khi trả ra.</param>
public sealed record CarrierCreateShipmentResult(
    bool Success,
    bool AlreadyExisted,
    string? ProviderTrackingCode,
    decimal? ActualShippingFee,
    string? CurrencyCode,
    DateTime? SlaDueAtUtc,
    string? ProviderServiceId,
    string? FailureCode,
    CarrierFailureKind FailureKind,
    string? FailureMessage);
