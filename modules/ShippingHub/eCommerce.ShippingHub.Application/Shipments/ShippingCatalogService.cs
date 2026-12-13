using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using eCommerce.Kernel.Locking;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub.Carriers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Auditing;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Hãng + bảng giá ước tính</b> (<c>SHP-001</c> §6.1, lát <c>W20-2g</c>): <c>GetCarriers</c>/<c>UpsertCarrier</c> (đổi <c>IsEnabled</c>/<c>AddressModel</c> ⇒ audit + tương thích options, <c>D-521</c> (6))
/// và <c>GetRates</c>/<c>ImportRates</c> (idempotent theo <c>Import:{tenant}:{sha256(nội dung)}</c> — <c>XC-002</c> §7.3, arch §6). Quyền kiểm ở <c>ShipmentAppService</c> (class <c>[Authorize]</c> + từng method).
/// 🔒 Bảng giá CHỈ để ước tính (ADR-04); khung hiệu lực cấm sửa đè ⇒ dòng trùng khoá bị BỎ QUA, không ghi đè.
/// </summary>
public class ShippingCatalogService : ITransientDependency
{
    /// <summary>Phạm vi khoá idempotency nhập bảng giá: khoá = <c>shipping:rates-import</c> + <c>Import:{tenantId|host}:{sha256}</c>.</summary>
    public const string IdempotencyScopeImport = "shipping:rates-import";

    private readonly IRepository<ShpCarrier, Guid> _carriers;
    private readonly IRepository<ShpShippingService, Guid> _services;
    private readonly IRepository<ShpShippingRate, Guid> _rates;
    private readonly IShippingCarrierProviderFactory _factory;
    private readonly IOptionsMonitor<ShippingHubOptions> _options;
    private readonly IIdempotencyGuard _guard;
    private readonly ICurrentTenant _tenant;
    private readonly ICurrentUser _user;
    private readonly IGuidGenerator _guid;
    private readonly IAsyncQueryableExecuter _executer;
    private readonly IAuditingManager? _auditing;
    private readonly ILogger<ShippingCatalogService> _logger;

    public ShippingCatalogService(
        IRepository<ShpCarrier, Guid> carriers,
        IRepository<ShpShippingService, Guid> services,
        IRepository<ShpShippingRate, Guid> rates,
        IShippingCarrierProviderFactory factory,
        IOptionsMonitor<ShippingHubOptions> options,
        IIdempotencyGuard guard,
        ICurrentTenant tenant,
        ICurrentUser user,
        IGuidGenerator guid,
        IAsyncQueryableExecuter executer,
        ILogger<ShippingCatalogService> logger,
        IAuditingManager? auditing = null)
    {
        _carriers = carriers;
        _services = services;
        _rates = rates;
        _factory = factory;
        _options = options;
        _guard = guard;
        _tenant = tenant;
        _user = user;
        _guid = guid;
        _executer = executer;
        _logger = logger;
        _auditing = auditing;
    }

    // ═══════════════════════════════════════════ HÃNG ═══════════════════════════════════════════

    public async Task<ListResultDto<CarrierDto>> GetCarriersAsync()
    {
        var list = (await _carriers.GetListAsync()).OrderBy(c => c.ProviderCode, StringComparer.Ordinal).Select(ToDto).ToList();
        return new ListResultDto<CarrierDto>(list);
    }

    public async Task<CarrierDto> UpsertCarrierAsync(UpsertCarrierDto input)
    {
        Check.NotNull(input, nameof(input));
        var providerCode = input.ProviderCode?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(providerCode))
            throw new Volo.Abp.Validation.AbpValidationException(new List<System.ComponentModel.DataAnnotations.ValidationResult> { new("providerCode bắt buộc.", new[] { nameof(input.ProviderCode) }) });

        // Hãng phải được đăng ký ở Host + có khối options ⇒ không tạo/đổi dòng mồ côi (fail-closed 0101, D-521 (6)).
        var opts = _options.CurrentValue.GetProvider(providerCode);
        if (opts is null || !_factory.IsSupported(providerCode))
            throw new BusinessException(ShippingHubErrorCodes.CarrierNotConfigured).WithData("provider", providerCode).WithData("missing", "ProviderOptions");

        CarrierAddressModels.EnsureTuongThich(providerCode, input.AddressModel, opts.AddressModel);

        var carrier = await _carriers.FindAsync(c => c.ProviderCode == providerCode)
                      ?? throw new EntityNotFoundException(typeof(ShpCarrier), providerCode);

        var truocEnabled = carrier.IsEnabled;
        var truocModel = carrier.AddressModel;
        var displayName = string.IsNullOrWhiteSpace(input.DisplayName) ? null : input.DisplayName.Trim();
        var doi = carrier.Reconfigure(displayName, input.IsEnabled, input.AddressModel);
        await _carriers.UpdateAsync(carrier, autoSave: true);

        if (doi)
        {
            // Audit (SRS §6.1): ai · hãng · trước → sau. Không PII, không secret.
            var ghiChu = $"ShippingCarrier {providerCode}: IsEnabled {truocEnabled}->{carrier.IsEnabled}; AddressModel {truocModel}->{carrier.AddressModel}; by {(_user.Id?.ToString("N") ?? "system")}.";
            _auditing?.Current?.Log.Comments.Add(ghiChu);
            _logger.LogWarning("[SHP-AUDIT] {Audit}", ghiChu);
        }

        return ToDto(carrier);
    }

    private static CarrierDto ToDto(ShpCarrier c) => new()
    {
        Id = c.Id,
        ProviderCode = c.ProviderCode,
        DisplayName = c.DisplayName,
        IsEnabled = c.IsEnabled,
        AddressModel = c.AddressModel,
    };

    // ═══════════════════════════════════════════ BẢNG GIÁ ═══════════════════════════════════════════

    public async Task<PagedResultDto<ShippingRateDto>> GetRatesAsync(GetShippingRatesInput input)
    {
        Check.NotNull(input, nameof(input));

        var carriers = await _carriers.GetListAsync();
        var services = await _services.GetListAsync();
        var providerOf = services
            .Join(carriers, s => s.CarrierId, c => c.Id, (s, c) => new { s.Id, s.ProviderServiceId, c.ProviderCode })
            .ToDictionary(x => x.Id);

        var provider = string.IsNullOrWhiteSpace(input.ProviderCode) ? null : input.ProviderCode.Trim().ToLowerInvariant();
        var serviceIds = provider is null ? null : providerOf.Values.Where(x => x.ProviderCode == provider).Select(x => x.Id).ToList();

        var q = (await _rates.GetQueryableAsync())
            .WhereIf(serviceIds is not null, r => serviceIds!.Contains(r.ShippingServiceId))
            .WhereIf(!string.IsNullOrWhiteSpace(input.FromProvinceCode), r => r.FromProvinceCode == input.FromProvinceCode)
            .WhereIf(!string.IsNullOrWhiteSpace(input.ToProvinceCode), r => r.ToProvinceCode == input.ToProvinceCode)
            .WhereIf(input.EffectiveOn.HasValue, r => r.EffectiveFrom <= input.EffectiveOn!.Value && (r.EffectiveTo == null || r.EffectiveTo >= input.EffectiveOn!.Value));

        var total = await _executer.CountAsync(q);
        var page = q.OrderBy(r => r.ShippingServiceId).ThenBy(r => r.FromProvinceCode).ThenBy(r => r.ToProvinceCode)
            .ThenBy(r => r.WeightFromGrams).ThenByDescending(r => r.EffectiveFrom).ThenBy(r => r.Id)
            .Skip(input.SkipCount).Take(input.MaxResultCount);
        var items = await _executer.ToListAsync(page);

        var dtos = items.Select(r =>
        {
            providerOf.TryGetValue(r.ShippingServiceId, out var s);
            return new ShippingRateDto
            {
                Id = r.Id,
                ShippingServiceId = r.ShippingServiceId,
                ProviderCode = s?.ProviderCode ?? string.Empty,
                ProviderServiceId = s?.ProviderServiceId ?? string.Empty,
                FromProvinceCode = r.FromProvinceCode,
                ToProvinceCode = r.ToProvinceCode,
                WeightFromGrams = r.WeightFromGrams,
                WeightToGrams = r.WeightToGrams,
                BaseFee = r.BaseFee,
                BaseFeeCurrency = r.BaseFeeCurrency,
                ExtraFeePerKg = r.ExtraFeePerKg,
                EffectiveFrom = r.EffectiveFrom,
                EffectiveTo = r.EffectiveTo,
                Source = r.Source,
                SyncedAtUtc = r.SyncedAtUtc,
            };
        }).ToList();

        return new PagedResultDto<ShippingRateDto>(total, dtos);
    }

    /// <summary>
    /// Nhập bảng giá — idempotent: <c>Import:{tenant}:{sha256(nội dung chuẩn hoá)}</c> qua <see cref="IIdempotencyGuard"/>; cùng nội dung ⇒ trả kết quả lần đầu + <c>AlreadyImported = true</c>, 0 dòng ghi thêm.
    /// Dòng sai (dịch vụ không có, khung vô lý) ⇒ <c>ArgumentException</c>/validation, KHÔNG ghi gì (all-or-nothing trong UoW của lời gọi).
    /// </summary>
    public async Task<ImportShippingRatesResultDto> ImportRatesAsync(ImportShippingRatesDto input)
    {
        Check.NotNull(input, nameof(input));
        var providerCode = input.ProviderCode?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(providerCode) || input.Rows is null || input.Rows.Count == 0 || input.Rows.Count > ImportShippingRatesDto.ImportMaxRows)
        {
            throw new Volo.Abp.Validation.AbpValidationException(new List<System.ComponentModel.DataAnnotations.ValidationResult>
            {
                new($"providerCode bắt buộc; rows từ 1 đến {ImportShippingRatesDto.ImportMaxRows} dòng.", new[] { nameof(input.ProviderCode), nameof(input.Rows) }),
            });
        }

        var hash = ContentHash(providerCode, input.Rows);
        var key = IdempotencyKey.Cua(IdempotencyScopeImport, $"Import:{_tenant.Id?.ToString("N") ?? "host"}:{hash}");

        var outcome = await _guard.ThucThiAsync(
            key,
            hash,
            async ct =>
            {
                var kq = await InsertRowsAsync(providerCode, input.Rows, hash);
                return JsonSerializer.Serialize(kq);
            });

        switch (outcome.Kind)
        {
            case IdempotencyOutcomeKind.DaThucThi:
                return JsonSerializer.Deserialize<ImportShippingRatesResultDto>(outcome.Result!)!;

            case IdempotencyOutcomeKind.TraVeKetQuaCu:
                var cu = JsonSerializer.Deserialize<ImportShippingRatesResultDto>(outcome.Result!)!;
                cu.AlreadyImported = true;
                return cu;

            default:
                // Đang xử lý ở nơi khác / xung đột payload (cùng hash ⇒ không thể xung đột) ⇒ fail-closed, không ghi, để client thử lại.
                throw new BusinessException(LockErrorCodes.KhongGianhDuocKhoa).WithData("khoa", $"{key.Scope}:{key.Value}");
        }
    }

    private async Task<ImportShippingRatesResultDto> InsertRowsAsync(string providerCode, IReadOnlyList<ImportShippingRateRowDto> rows, string hash)
    {
        var carrier = await _carriers.FindAsync(c => c.ProviderCode == providerCode)
                      ?? throw new EntityNotFoundException(typeof(ShpCarrier), providerCode);
        var services = (await _services.GetListAsync(s => s.CarrierId == carrier.Id)).ToList();

        var svcIds = services.Select(x => x.Id).ToList();
        var existing = (await _rates.GetListAsync(r => svcIds.Contains(r.ShippingServiceId)))
            .Select(r => Key(r.ShippingServiceId, r.FromProvinceCode, r.ToProvinceCode, r.WeightFromGrams, r.EffectiveFrom))
            .ToHashSet();

        var inserted = 0;
        var skipped = 0;
        var now = DateTime.UtcNow;
        foreach (var row in rows)
        {
            var svc = services.FirstOrDefault(s => string.Equals(s.ProviderServiceId, row.ProviderServiceId?.Trim(), StringComparison.Ordinal))
                      ?? throw new Volo.Abp.Validation.AbpValidationException(new List<System.ComponentModel.DataAnnotations.ValidationResult>
                      {
                          new($"Dịch vụ '{row.ProviderServiceId}' chưa có ở hãng '{providerCode}'.", new[] { nameof(row.ProviderServiceId) }),
                      });

            var from = row.FromProvinceCode.Trim();
            var to = string.IsNullOrWhiteSpace(row.ToProvinceCode) ? null : row.ToProvinceCode.Trim();
            var k = Key(svc.Id, from, to, row.WeightFromGrams, row.EffectiveFrom);
            if (!existing.Add(k))
            {
                skipped++; // trùng khoá (đã có HOẶC lặp trong tệp): cấm ghi đè khung hiệu lực.
                continue;
            }

            // Ctor entity kiểm bất biến (cân, phí ≥ 0, hiệu lực, tiền tệ) — dòng hỏng NÉM ⇒ cả lần nhập rollback.
            var rate = new ShpShippingRate(
                _guid.Create(), _tenant.Id, svc.Id, from, to,
                row.WeightFromGrams, row.WeightToGrams, row.BaseFee, row.BaseFeeCurrency.Trim().ToUpperInvariant(),
                row.ExtraFeePerKg, row.EffectiveFrom, row.EffectiveTo, ShippingRateSource.Manual, syncedAtUtc: null);
            await _rates.InsertAsync(rate);
            inserted++;
        }

        _logger.LogInformation("Nhập bảng giá hãng {Provider}: {Inserted} dòng mới, {Skipped} dòng trùng khoá bỏ qua (hash {Hash}).", providerCode, inserted, skipped, hash);
        return new ImportShippingRatesResultDto { AlreadyImported = false, ContentHash = hash, TotalRows = rows.Count, Inserted = inserted, SkippedExisting = skipped };
    }

    private static string Key(Guid serviceId, string from, string? to, int weightFrom, DateOnly effectiveFrom)
        => $"{serviceId:N}|{from}|{to ?? "\u0001"}|{weightFrom}|{effectiveFrom:yyyy-MM-dd}";

    /// <summary>SHA-256 hex thường của nội dung CHUẨN HOÁ (hãng + từng dòng, số/ngày theo invariant) — cùng nội dung ⇒ cùng băm bất kể khoảng trắng/hoa-thường của tiền tệ.</summary>
    public static string ContentHash(string providerCode, IReadOnlyList<ImportShippingRateRowDto> rows)
    {
        var sb = new StringBuilder(rows.Count * 96 + 32);
        sb.Append("v1|").Append(providerCode.Trim().ToLowerInvariant());
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var r in rows)
        {
            sb.Append('\n')
              .Append(r.ProviderServiceId?.Trim()).Append('|')
              .Append(r.FromProvinceCode?.Trim()).Append('|')
              .Append(string.IsNullOrWhiteSpace(r.ToProvinceCode) ? "-" : r.ToProvinceCode.Trim()).Append('|')
              .Append(r.WeightFromGrams.ToString(inv)).Append('|')
              .Append(r.WeightToGrams?.ToString(inv) ?? "-").Append('|')
              .Append(r.BaseFee.ToString("0.####", inv)).Append('|')
              .Append(r.BaseFeeCurrency?.Trim().ToUpperInvariant()).Append('|')
              .Append(r.ExtraFeePerKg?.ToString("0.####", inv) ?? "-").Append('|')
              .Append(r.EffectiveFrom.ToString("yyyy-MM-dd", inv)).Append('|')
              .Append(r.EffectiveTo?.ToString("yyyy-MM-dd", inv) ?? "-");
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()))).ToLowerInvariant();
    }
}
