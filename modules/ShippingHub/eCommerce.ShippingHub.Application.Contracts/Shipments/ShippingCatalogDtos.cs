using System.ComponentModel.DataAnnotations;
using eCommerce.ShippingHub.Carriers;
using Volo.Abp.Application.Dtos;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>Cấu hình hãng (<c>ShpCarriers</c>) — KHÔNG có secret (BR-015: token/key ở cấu hình/credential mã hoá, không ở DTO).</summary>
public class CarrierDto : EntityDto<Guid>
{
    public string ProviderCode { get; set; } = default!;
    public string DisplayName { get; set; } = default!;
    public bool IsEnabled { get; set; }
    public CarrierAddressModel AddressModel { get; set; }
}

/// <summary>
/// Đổi cấu hình hãng đã có. <c>IsEnabled</c>/<c>AddressModel</c> đổi ⇒ audit; <c>AddressModel</c> PHẢI tương thích mô hình hãng hỗ trợ (options — <c>D-521</c> (6)), lệch ⇒ <c>0101</c>.
/// Hãng chưa được cấu hình/đăng ký ở Host ⇒ <c>0101</c> (không tạo dòng mồ côi).
/// </summary>
public class UpsertCarrierDto
{
    [Required]
    [StringLength(32)]
    public string ProviderCode { get; set; } = default!;

    [StringLength(256)]
    public string? DisplayName { get; set; }

    public bool IsEnabled { get; set; }

    public CarrierAddressModel AddressModel { get; set; }
}

/// <summary>Lọc bảng giá ước tính. Thứ tự CỐ ĐỊNH: dịch vụ, <c>FromProvinceCode</c>, <c>ToProvinceCode</c>, <c>WeightFromGrams</c>, <c>EffectiveFrom</c> ↓, <c>Id</c> (không có <c>Sorting</c> — khuôn <c>D-523</c> (12)).</summary>
public class GetShippingRatesInput : PagedResultRequestDto
{
    [StringLength(32)]
    public string? ProviderCode { get; set; }

    [StringLength(32)]
    public string? FromProvinceCode { get; set; }

    [StringLength(32)]
    public string? ToProvinceCode { get; set; }

    /// <summary>Chỉ lấy khung giá có hiệu lực tại ngày này (<c>EffectiveFrom ≤ ngày ≤ EffectiveTo</c>).</summary>
    public DateOnly? EffectiveOn { get; set; }
}

/// <summary>Một khung giá ước tính (<c>ShpShippingRates</c>) — ⚠️ chỉ để TẠM TÍNH, KHÔNG là nguồn sự thật (ADR-04).</summary>
public class ShippingRateDto : EntityDto<Guid>
{
    public Guid ShippingServiceId { get; set; }
    public string ProviderCode { get; set; } = default!;
    public string ProviderServiceId { get; set; } = default!;
    public string FromProvinceCode { get; set; } = default!;
    public string? ToProvinceCode { get; set; }
    public int WeightFromGrams { get; set; }
    public int? WeightToGrams { get; set; }
    public decimal BaseFee { get; set; }
    public string BaseFeeCurrency { get; set; } = default!;
    public decimal? ExtraFeePerKg { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public ShippingRateSource Source { get; set; }
    public DateTime? SyncedAtUtc { get; set; }
}

/// <summary>Một dòng của tệp nhập bảng giá. <c>ProviderServiceId</c> phải là dịch vụ ĐÃ có của hãng (<c>ShpShippingServices</c>).</summary>
public class ImportShippingRateRowDto
{
    [Required]
    [StringLength(64)]
    public string ProviderServiceId { get; set; } = default!;

    [Required]
    [StringLength(32)]
    public string FromProvinceCode { get; set; } = default!;

    /// <summary><c>null</c> = mọi tỉnh.</summary>
    [StringLength(32)]
    public string? ToProvinceCode { get; set; }

    [Range(0, int.MaxValue)]
    public int WeightFromGrams { get; set; }

    /// <summary><c>null</c> = không giới hạn trên.</summary>
    public int? WeightToGrams { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal BaseFee { get; set; }

    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string BaseFeeCurrency { get; set; } = default!;

    public decimal? ExtraFeePerKg { get; set; }

    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
}

/// <summary>Nhập bảng giá (idempotent theo <c>Import:{tenant}:{sha256(nội dung)}</c> — <c>XC-002</c> §7.3). Nguồn luôn <c>Manual</c>.</summary>
public class ImportShippingRatesDto
{
    [Required]
    [StringLength(32)]
    public string ProviderCode { get; set; } = default!;

    [Required]
    [MinLength(1)]
    [MaxLength(ImportMaxRows)]
    public List<ImportShippingRateRowDto> Rows { get; set; } = new();

    /// <summary>Trần số dòng một lần nhập (chống payload khổng lồ).</summary>
    public const int ImportMaxRows = 5000;
}

/// <summary>
/// Kết quả nhập. <c>AlreadyImported = true</c> ⇒ cùng nội dung đã nhập trước đó: <c>Inserted</c>/<c>SkippedExisting</c> là của LẦN ĐẦU (không ghi lại).
/// Khung giá trùng khoá <c>(dịch vụ, từ-tỉnh, đến-tỉnh, cân từ, hiệu lực từ)</c> với dòng đã có bị BỎ QUA, KHÔNG ghi đè (khung hiệu lực cấm sửa đè).
/// </summary>
public class ImportShippingRatesResultDto
{
    public bool AlreadyImported { get; set; }
    public string ContentHash { get; set; } = default!;
    public int TotalRows { get; set; }
    public int Inserted { get; set; }
    public int SkippedExisting { get; set; }
}
