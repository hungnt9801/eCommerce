using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.Settings;

namespace eCommerce.ShippingHub.Carriers.Ghn;

/// <summary>
/// Adapter <b>GHN</b> (<c>SHP-001-arch</c> §3.4, SRS §6.1/§7.3). Chọn qua <see cref="IShippingCarrierProviderFactory"/>; <b>KHÔNG</b> cài <see cref="IShippingCarrierLookup"/> (API tra chưa xác minh — R3-2).
/// <list type="bullet">
/// <item>Thiếu cấu hình (mục <c>ghn</c>, hoặc — ở đường thật — <c>BaseUrl</c>/<c>ApiToken</c>/<c>ShopId</c>/path/<c>FromAddress</c> gồm <c>SchemaVersion</c>) ⇒ kết quả MỀM <c>Configuration</c> + <c>0101</c> (KHÔNG ném — D-129).</item>
/// <item><c>EnableLiveCalls = false</c> VÀ <c>AllowSimulation = true</c> (D-532 #4; chỉ Development) ⇒ MÔ PHỎNG tất định (A3); cả hai tắt (mặc định) ⇒ <c>Configuration</c> + <c>0101</c>, 0 HTTP. Mô phỏng:: mã <c>"poc-" + ClientOrderCode</c>, phí <c>0</c>, <c>VND</c>; có log cờ mô phỏng; không cần credential (khuôn <c>ShopeeConnector</c>).</item>
/// <item><c>ClientOrderCode.Length &gt; 50</c> ⇒ NÉM <see cref="ArgumentException"/> (D-109 (1): giới hạn GHN; CẤM cắt/băm) — kiểm TRƯỚC mọi nhánh.</item>
/// <item>Đường thật: <see cref="HttpClient"/> typed client tên <c>ghn</c> (Host đăng ký); timeout <c>CallTimeoutSeconds</c> + retry <c>MaxRetries</c> (backoff 1s→5s→25s, vòng tay, 0 gói mới) CHỈ cho <c>Transient</c>;
///   5xx/408/429/timeout/lỗi mạng/không đọc được ⇒ <c>Transient</c> + <c>0113</c> (D-512); 401/403 ⇒ <c>Configuration</c> + <c>0101</c>; 4xx khác ⇒ <c>Business</c> + <c>0103</c>.</item>
/// <item>D-518: <c>Business</c>/<c>Configuration</c> KHÔNG kèm mã vận đơn; <c>FailureMessage</c> luôn qua <see cref="CarrierFailureMessageMasker"/>; token/PII/payload KHÔNG vào log.</item>
/// </list>
/// 🚨 Mọi tên trường/header GHN ở <see cref="GhnPayloadMapper"/> — giả định cần kiểm (R3-2). 0 URL thật, 0 lời gọi mạng thật trong repo (BR-011/BR-015).
/// </summary>
public sealed class GhnCarrierProvider : IShippingCarrierProvider
{
    public const string Code = ShippingHubConsts.GhnProviderCode;

    /// <summary>
    /// Tên client HTTP — Host đăng ký <c>AddHttpClient&lt;GhnCarrierProvider&gt;(HttpClientName)</c> (typed client tên <c>ghn</c>). Project module KHÔNG có gói
    /// <c>Microsoft.Extensions.Http</c> (⇒ không có <c>IHttpClientFactory</c>; 0 gói mới) — cùng khuôn <c>VnPayPaymentProvider</c>/<c>ProvincesOpenApiSource</c>.
    /// </summary>
    public const string HttpClientName = "ghn";

    /// <summary>Giới hạn độ dài <c>client_order_code</c> của GHN (D-109 (1)).</summary>
    public const int MaxClientOrderCodeLength = 50;

    /// <summary>Tiền tố mã vận đơn mô phỏng.</summary>
    public const string SimulatedTrackingPrefix = "poc-";

    /// <summary>Tên khoá nêu trong <c>ConfigMessage</c> khi cả <c>EnableLiveCalls</c> lẫn <c>AllowSimulation</c> đều tắt (D-532 #4).</summary>
    private const string SimulationFlags = "EnableLiveCalls/AllowSimulation";

    private static readonly int[] BackoffSeconds = { 1, 5, 25 };

    private readonly IOptionsMonitor<ShippingHubOptions> _options;
    private readonly HttpClient _http;
    private readonly ISettingProvider _settings;
    private readonly ILogger<GhnCarrierProvider> _logger;
    private readonly TimeProvider _time;

    public GhnCarrierProvider(
        IOptionsMonitor<ShippingHubOptions> options,
        HttpClient http,
        ISettingProvider settings,
        ILogger<GhnCarrierProvider> logger,
        TimeProvider time)
    {
        _options = options;
        _http = http;
        _settings = settings;
        _logger = logger;
        _time = time;
    }

    public string ProviderCode => Code;

    public CarrierAddressModel SupportedAddressModel
        => _options.CurrentValue.GetProvider(Code)?.AddressModel ?? CarrierAddressModel.TwoLevel;

    // ───────────────────────── Tính phí ─────────────────────────

    public async Task<CarrierFeeResult> GetFeeAsync(CarrierFeeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var o = _options.CurrentValue.GetProvider(Code);
        if (o is null)
            return FeeConfigFailure(Operation.Fee, request.CorrelationId, "Providers:ghn");
        if (!o.EnableLiveCalls)
        {
            if (!o.AllowSimulation)
                return FeeConfigFailure(Operation.Fee, request.CorrelationId, SimulationFlags); // D-532 #4: 0101, 0 HTTP.
            LogSimulated(Operation.Fee, request.CorrelationId);
            return CarrierFeeResult.Ok(0m, GhnPayloadMapper.Currency);
        }

        var missing = MissingLiveConfig(o, o.FeePath, nameof(o.FeePath), requireFromAddress: false);
        if (missing is not null)
            return FeeConfigFailure(Operation.Fee, request.CorrelationId, missing);

        var call = await CallAsync(Operation.Fee, o, o.FeePath, GhnPayloadMapper.BuildFeeBody(request, o), request.CorrelationId, ct);
        if (call.Kind != CarrierFailureKind.None)
            return CarrierFeeResult.Failure(call.Kind, call.FailureCode!, call.Message);

        var fee = GhnPayloadMapper.ReadFee(call.Envelope!);
        if (fee is null or < 0m)
        {
            // Đọc được nhưng thiếu/sai phí ⇒ KHÔNG có "phí một nửa" (D-129) ⇒ coi là không đọc được.
            return TransientFee(Operation.Fee, request.CorrelationId, call.HttpStatus, "phản hồi không có phí hợp lệ");
        }

        return CarrierFeeResult.Ok(fee.Value, GhnPayloadMapper.Currency);
    }

    // ───────────────────────── Tạo vận đơn ─────────────────────────

    public async Task<CarrierCreateShipmentResult> CreateShipmentAsync(CarrierCreateShipmentRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // D-109 (1): vượt giới hạn hãng ⇒ NÉM (fail-closed), KHÔNG cắt/băm — kiểm TRƯỚC mọi nhánh (cả mô phỏng).
        if (request.ClientOrderCode.Length > MaxClientOrderCodeLength)
        {
            throw new ArgumentException(
                $"ClientOrderCode dài {request.ClientOrderCode.Length} ký tự, vượt giới hạn {MaxClientOrderCodeLength} của GHN (D-109 (1)); cấm cắt/băm.",
                nameof(request));
        }

        var o = _options.CurrentValue.GetProvider(Code);
        if (o is null)
            return CreateFailure(CarrierFailureKind.Configuration, ShippingHubErrorCodes.CarrierNotConfigured, ConfigMessage("Providers:ghn"));
        if (!o.EnableLiveCalls)
        {
            if (!o.AllowSimulation)
            {
                _logger.LogWarning("GHN {Operation}: thiếu cấu hình ({Missing}) correlation={CorrelationId}", Operation.Create, SimulationFlags, request.CorrelationId);
                return CreateFailure(CarrierFailureKind.Configuration, ShippingHubErrorCodes.CarrierNotConfigured, ConfigMessage(SimulationFlags)); // D-532 #4: 0101, 0 HTTP.
            }

            LogSimulated(Operation.Create, request.CorrelationId);
            return new CarrierCreateShipmentResult(
                Success: true,
                AlreadyExisted: false,
                ProviderTrackingCode: SimulatedTrackingPrefix + request.ClientOrderCode,
                ActualShippingFee: 0m,
                CurrencyCode: GhnPayloadMapper.Currency,
                SlaDueAtUtc: null,
                ProviderServiceId: request.ProviderServiceId,
                FailureCode: null,
                FailureKind: CarrierFailureKind.None,
                FailureMessage: null);
        }

        var missing = MissingLiveConfig(o, o.CreatePath, nameof(o.CreatePath), requireFromAddress: true);
        if (missing is not null)
        {
            _logger.LogWarning("GHN {Operation}: thiếu cấu hình ({Missing}) correlation={CorrelationId}", Operation.Create, missing, request.CorrelationId);
            return CreateFailure(CarrierFailureKind.Configuration, ShippingHubErrorCodes.CarrierNotConfigured, ConfigMessage(missing));
        }

        var call = await CallAsync(Operation.Create, o, o.CreatePath, GhnPayloadMapper.BuildCreateBody(request, o), request.CorrelationId, ct);
        if (call.Kind != CarrierFailureKind.None)
        {
            // D-518: lỗi KHÔNG kèm mã vận đơn. AlreadyExisted chỉ ở nhánh Business (hãng báo trùng) — mapper xét trước Success (S17).
            var already = call.Kind == CarrierFailureKind.Business && GhnPayloadMapper.IsAlreadyExisted(call.Envelope);
            return new CarrierCreateShipmentResult(false, already, null, null, null, null, null, call.FailureCode, call.Kind, call.Message);
        }

        var e = call.Envelope!;
        // Thành công theo HTTP/phong bì; thiếu mã/phí ⇒ để ShipmentFailureMapper phân loại (S11) — adapter KHÔNG bịa giá trị.
        return new CarrierCreateShipmentResult(
            Success: true,
            AlreadyExisted: false,
            ProviderTrackingCode: GhnPayloadMapper.ReadOrderCode(e),
            ActualShippingFee: GhnPayloadMapper.ReadTotalFee(e),
            CurrencyCode: GhnPayloadMapper.Currency,
            SlaDueAtUtc: GhnPayloadMapper.ReadSlaUtc(e),
            ProviderServiceId: request.ProviderServiceId,
            FailureCode: null,
            FailureKind: CarrierFailureKind.None,
            FailureMessage: null);
    }

    // ───────────────────────── Huỷ ─────────────────────────

    public async Task<CarrierCancelResult> CancelShipmentAsync(CarrierCancelRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var o = _options.CurrentValue.GetProvider(Code);
        if (o is null)
            return CarrierCancelResult.Failure(CarrierFailureKind.Configuration, ShippingHubErrorCodes.CarrierNotConfigured, ConfigMessage("Providers:ghn"));
        if (!o.EnableLiveCalls)
        {
            if (!o.AllowSimulation)
            {
                _logger.LogWarning("GHN {Operation}: thiếu cấu hình ({Missing}) correlation={CorrelationId}", Operation.Cancel, SimulationFlags, request.CorrelationId);
                return CarrierCancelResult.Failure(CarrierFailureKind.Configuration, ShippingHubErrorCodes.CarrierNotConfigured, ConfigMessage(SimulationFlags)); // D-532 #4: 0101, 0 HTTP.
            }

            LogSimulated(Operation.Cancel, request.CorrelationId);
            return CarrierCancelResult.Ok();
        }

        var missing = MissingLiveConfig(o, o.CancelPath, nameof(o.CancelPath), requireFromAddress: false);
        if (missing is not null)
        {
            _logger.LogWarning("GHN {Operation}: thiếu cấu hình ({Missing}) correlation={CorrelationId}", Operation.Cancel, missing, request.CorrelationId);
            return CarrierCancelResult.Failure(CarrierFailureKind.Configuration, ShippingHubErrorCodes.CarrierNotConfigured, ConfigMessage(missing));
        }

        var call = await CallAsync(Operation.Cancel, o, o.CancelPath, GhnPayloadMapper.BuildCancelBody(request), request.CorrelationId, ct);
        return call.Kind == CarrierFailureKind.None
            ? CarrierCancelResult.Ok()
            : CarrierCancelResult.Failure(call.Kind, call.FailureCode!, call.Message);
    }

    // ───────────────────────── Gọi HTTP (đường thật) ─────────────────────────

    private enum Operation { Fee, Create, Cancel }

    /// <summary>Kết cục MỘT lời gọi (sau retry): <c>Kind = None</c> ⇒ thành công + <see cref="Envelope"/> đọc được; ngược lại có <c>FailureCode</c> + <c>Message</c> đã che.</summary>
    private sealed record CallOutcome(CarrierFailureKind Kind, string? FailureCode, string? Message, int? HttpStatus, GhnEnvelope? Envelope);

    private async Task<CallOutcome> CallAsync(Operation op, ShippingHubProviderOptions o, string path, string jsonBody, string correlationId, CancellationToken ct)
    {
        var timeoutSeconds = await ReadIntSettingAsync(ShippingHubSettingNames.CallTimeoutSeconds, ShippingHubSettingNames.Defaults.CallTimeoutSeconds, min: 1);
        var maxRetries = await ReadIntSettingAsync(ShippingHubSettingNames.MaxRetries, ShippingHubSettingNames.Defaults.MaxRetries, min: 0);
        var uri = BuildUri(o.BaseUrl, path);

        var attempt = 0;
        while (true)
        {
            var outcome = await SendOnceAsync(op, o, uri, jsonBody, timeoutSeconds, ct);
            if (outcome.Kind == CarrierFailureKind.None)
                return outcome;

            _logger.LogWarning(
                "GHN {Operation} thất bại: kind={Kind} code={FailureCode} http={HttpStatus} lần={Attempt}/{Total} correlation={CorrelationId}",
                op, outcome.Kind, outcome.FailureCode, outcome.HttpStatus, attempt + 1, maxRetries + 1, correlationId);

            // Retry CHỈ cho Transient, có trần (BR-013); Business/Configuration không bao giờ thử lại.
            if (outcome.Kind != CarrierFailureKind.Transient || attempt >= maxRetries)
                return outcome;

            await Task.Delay(TimeSpan.FromSeconds(BackoffSeconds[Math.Min(attempt, BackoffSeconds.Length - 1)]), _time, ct);
            attempt++;
        }
    }

    private async Task<CallOutcome> SendOnceAsync(Operation op, ShippingHubProviderOptions o, Uri uri, string jsonBody, int timeoutSeconds, CancellationToken ct)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, uri)
            {
                Content = new StringContent(jsonBody, Encoding.UTF8, "application/json"),
            };
            message.Headers.TryAddWithoutValidation(GhnPayloadMapper.TokenHeader, o.ApiToken);
            message.Headers.TryAddWithoutValidation(GhnPayloadMapper.ShopIdHeader, o.ShopId);

            using var response = await _http.SendAsync(message, HttpCompletionOption.ResponseContentRead, cts.Token);
            var body = await response.Content.ReadAsStringAsync(cts.Token);
            return Classify(op, o, (int)response.StatusCode, body);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw; // người gọi huỷ — không phải lỗi hãng.
        }
        catch (OperationCanceledException)
        {
            return Transient(o, null, $"quá thời hạn chờ {timeoutSeconds}s");
        }
        catch (HttpRequestException)
        {
            return Transient(o, null, "lỗi mạng");
        }
    }

    /// <summary>
    /// Phân loại phản hồi (giả định cần kiểm — R3-2): HTTP 2xx + phong bì đọc được (+ <c>code</c> phong bì nếu có ≠ 200 thì xét theo <c>code</c> đó) ⇒ thành công.
    /// 5xx/408/429/ngoài dải ⇒ <c>Transient</c> (0113); 401/403 ⇒ <c>Configuration</c> (0101); 4xx khác ⇒ <c>Business</c> (0103).
    /// </summary>
    private static CallOutcome Classify(Operation op, ShippingHubProviderOptions o, int httpStatus, string body)
    {
        var envelope = GhnPayloadMapper.ParseEnvelope(body);
        var status = httpStatus;

        if (httpStatus is >= 200 and < 300)
        {
            if (envelope is null)
                return Transient(o, httpStatus, "không đọc được phản hồi");
            if (envelope.Code is { } c && c != 200)
                status = c;
            else
                return new CallOutcome(CarrierFailureKind.None, null, null, httpStatus, envelope);
        }

        if (status == 408 || status == 429 || status >= 500 || status < 400)
            return Transient(o, httpStatus, $"HTTP {status}");

        if (status is 401 or 403)
        {
            return new CallOutcome(
                CarrierFailureKind.Configuration, ShippingHubErrorCodes.CarrierNotConfigured,
                Mask(o, $"Hãng GHN từ chối thông tin xác thực (HTTP {status})."), httpStatus, envelope);
        }

        var detail = envelope?.Message ?? body;
        return new CallOutcome(
            CarrierFailureKind.Business, ShippingHubErrorCodes.CarrierRejected,
            Mask(o, $"Hãng GHN từ chối (HTTP {status}): {detail}"), httpStatus, envelope);
    }

    // ───────────────────────── helper ─────────────────────────

    private static CallOutcome Transient(ShippingHubProviderOptions o, int? httpStatus, string reason)
        => new(CarrierFailureKind.Transient, ShippingHubErrorCodes.HangKhongPhanHoi, Mask(o, $"Hãng GHN tạm thời không phản hồi ({reason})."), httpStatus, null);

    private static string? Mask(ShippingHubProviderOptions o, string message)
        => CarrierFailureMessageMasker.Apply(message, o.ApiToken);

    private CarrierFeeResult TransientFee(Operation op, string correlationId, int? httpStatus, string reason)
    {
        var o = _options.CurrentValue.GetProvider(Code);
        _logger.LogWarning("GHN {Operation}: {Reason} http={HttpStatus} correlation={CorrelationId}", op, reason, httpStatus, correlationId);
        return CarrierFeeResult.Failure(
            CarrierFailureKind.Transient, ShippingHubErrorCodes.HangKhongPhanHoi,
            CarrierFailureMessageMasker.Apply($"Hãng GHN tạm thời không phản hồi ({reason}).", o?.ApiToken));
    }

    private CarrierFeeResult FeeConfigFailure(Operation op, string correlationId, string missing)
    {
        _logger.LogWarning("GHN {Operation}: thiếu cấu hình ({Missing}) correlation={CorrelationId}", op, missing, correlationId);
        return CarrierFeeResult.Failure(CarrierFailureKind.Configuration, ShippingHubErrorCodes.CarrierNotConfigured, ConfigMessage(missing));
    }

    private static CarrierCreateShipmentResult CreateFailure(CarrierFailureKind kind, string code, string message)
        => new(false, false, null, null, null, null, null, code, kind, message);

    /// <summary>Thông điệp cấu hình CHỈ nêu TÊN khoá thiếu, không bao giờ giá trị.</summary>
    private static string ConfigMessage(string missing) => $"Hãng vận chuyển ghn chưa được cấu hình (thiếu: {missing}).";

    private void LogSimulated(Operation op, string correlationId)
        => _logger.LogInformation("GHN MÔ PHỎNG (EnableLiveCalls=false): {Operation} correlation={CorrelationId}", op, correlationId);

    /// <summary>Danh sách TÊN khoá thiếu của đường thật (<c>null</c> ⇒ đủ). <c>FromAddress</c> chỉ bắt buộc khi tạo vận đơn (gồm <c>SchemaVersion</c> — §3.8).</summary>
    private static string? MissingLiveConfig(ShippingHubProviderOptions o, string path, string pathName, bool requireFromAddress)
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(o.BaseUrl) || !Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out var u) || (u.Scheme != Uri.UriSchemeHttps && u.Scheme != Uri.UriSchemeHttp))
            missing.Add(nameof(o.BaseUrl));
        if (string.IsNullOrWhiteSpace(o.ApiToken))
            missing.Add(nameof(o.ApiToken));
        if (string.IsNullOrWhiteSpace(o.ShopId))
            missing.Add(nameof(o.ShopId));
        if (string.IsNullOrWhiteSpace(path))
            missing.Add(pathName);
        if (requireFromAddress)
        {
            var f = o.FromAddress;
            if (f is null || string.IsNullOrWhiteSpace(f.Name) || string.IsNullOrWhiteSpace(f.Phone) || string.IsNullOrWhiteSpace(f.AddressLine))
                missing.Add(nameof(o.FromAddress));
            if (f?.SchemaVersion is null or <= 0)
                missing.Add($"{nameof(o.FromAddress)}.{nameof(f.SchemaVersion)}");
        }

        return missing.Count == 0 ? null : string.Join(", ", missing);
    }

    private static Uri BuildUri(string baseUrl, string path)
        => new(new Uri(baseUrl.TrimEnd('/') + "/"), path.TrimStart('/'));

    /// <summary>Đọc Setting số nguyên; thiếu/không phải số/dưới <paramref name="min"/> ⇒ dùng mặc định (fail-safe: không bao giờ timeout 0 hay retry âm).</summary>
    private async Task<int> ReadIntSettingAsync(string name, int @default, int min)
    {
        var raw = await _settings.GetOrNullAsync(name);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v >= min ? v : @default;
    }
}
