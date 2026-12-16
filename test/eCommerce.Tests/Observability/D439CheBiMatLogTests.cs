using System.Collections;
using System.Diagnostics.Metrics;
using eCommerce.Kernel.Observability;
using eCommerce.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace eCommerce.Tests.Observability;

/// <summary>
/// `D-439` (`WEB-001` BR-020) — che giá trị bí mật theo TÊN THAM SỐ trong lớp bọc logger provider.
/// Các ca (a)–(f) đúng thứ tự của `D-439` ①(2). Mọi "bí mật" ở đây là chuỗi giả đánh dấu được.
///
/// Đối chứng âm: vô hiệu `CheBiMatLog.Che` ⇒ (a)–(d) phải ĐỎ.
/// </summary>
public class D439CheBiMatLogTests
{
    private const string DauA = "GIA-TOKEN-A-7f3c19";
    private const string DauB = "GIA-MATKHAUMOI-B-91ad";
    private const string DauC = "GIA-MATKHAUCU-C-55e0";

    private const string Category = "OpenIddict.Server.OpenIddictServerDispatcher";

    private static readonly EventId MaSuKien = new(6075, "RequestExtracted");

    // Hình dạng giống OpenIddictMessage.ToString(): JSON thụt dòng.
    private static readonly string JsonCoBiMat =
        $$"""
        {
          "grant_type": "password",
          "username": "nguoi-dung-thu",
          "password": "{{DauC}}",
          "ChangePasswordToken": "{{DauA}}",
          "changePasswordToken": "{{DauA}}",
          "NewPassword": "{{DauB}}",
          "client_id": "eCommerce_App"
        }
        """;

    // ── Hạ tầng ─────────────────────────────────────────────────────────────────────────────────

    private sealed record BanGhi(
        string Category,
        LogLevel Muc,
        EventId EventId,
        object? State,
        string ThongDiep,
        IReadOnlyList<string> GiaTriState,
        Exception? Loi,
        object Formatter)
    {
        /// <summary>Mọi thứ một sink có thể đọc từ state: thông điệp, state.ToString() và từng giá trị.</summary>
        public string ToanBo =>
            string.Join("\n", new[] { ThongDiep, State?.ToString() ?? string.Empty }.Concat(GiaTriState));
    }

    private sealed class SinkBat : ILoggerProvider
    {
        public bool Bat { get; init; } = true;

        public bool Nem { get; init; }

        public List<BanGhi> Ghi { get; } = [];

        public ILogger CreateLogger(string categoryName) => new LoggerBat(this, categoryName);

        public void Dispose()
        {
        }

        private sealed class LoggerBat(SinkBat sink, string categoryName) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => sink.Bat;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                var thongDiep = formatter(state, exception);
                var giaTri = state is IReadOnlyList<KeyValuePair<string, object?>> ds
                    ? ds.Select(x => $"{x.Key}={x.Value}").ToList()
                    : [];

                sink.Ghi.Add(new BanGhi(
                    categoryName, logLevel, eventId, state, thongDiep, giaTri, exception, formatter));

                if (sink.Nem)
                {
                    // Sink thật hay kèm nội dung đang ghi vào message lỗi ⇒ mô phỏng đúng điều đó.
                    throw new InvalidOperationException($"sink hong khi ghi: {thongDiep}");
                }
            }
        }
    }

    private sealed class YeuCauGia(string noiDung)
    {
        public override string ToString() => noiDung;
    }

    private sealed class GiaTriNem
    {
        public override string ToString() => throw new InvalidOperationException($"ToString hong {DauB}");
    }

    /// <summary>State tự viết: giá trị nằm trong cặp khoá/giá trị nhưng formatter KHÔNG in ra.</summary>
    private sealed class StateTuViet(params KeyValuePair<string, object?>[] cap)
        : IReadOnlyList<KeyValuePair<string, object?>>
    {
        public KeyValuePair<string, object?> this[int index] => cap[index];

        public int Count => cap.Length;

        public IEnumerator<KeyValuePair<string, object?>> GetEnumerator() =>
            ((IEnumerable<KeyValuePair<string, object?>>)cap).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public override string ToString() => "StateTuViet";
    }

    private sealed class MoiTruongThu : IDisposable
    {
        private readonly Meter _meter = new("eCommerce-D439-" + Guid.NewGuid());
        private readonly MeterListener _listener = new();

        public MoiTruongThu(SinkBat sink)
        {
            Sink = sink;

            _listener.InstrumentPublished = (instrument, l) =>
            {
                if (ReferenceEquals(instrument.Meter, _meter))
                {
                    l.EnableMeasurementEvents(instrument);
                }
            };
            _listener.SetMeasurementEventCallback<long>((instrument, value, _, _) =>
            {
                if (instrument.Name == eCommerceMetricNames.LoggingFailuresTotal)
                {
                    SoLoiGhiLog += value;
                }
            });
            _listener.Start();

            var provider = new DemLoiGhiLogProvider(
                sink,
                new eCommerceMetrics(_meter),
                (thongDiep, loi) => DuPhong.Add((thongDiep, loi)));

            Logger = provider.CreateLogger(Category);
        }

        public SinkBat Sink { get; }

        public ILogger Logger { get; }

        public List<(string ThongDiep, Exception? Loi)> DuPhong { get; } = [];

        public long SoLoiGhiLog { get; private set; }

        public void Dispose()
        {
            _listener.Dispose();
            _meter.Dispose();
        }
    }

    private static void KhongCoBiMat(string vanBan)
    {
        Assert.DoesNotContain(DauA, vanBan, StringComparison.Ordinal);
        Assert.DoesNotContain(DauB, vanBan, StringComparison.Ordinal);
        Assert.DoesNotContain(DauC, vanBan, StringComparison.Ordinal);
    }

    private static int SoLan(string vanBan, string con) =>
        (vanBan.Length - vanBan.Replace(con, string.Empty, StringComparison.Ordinal).Length) / con.Length;

    // ── (a) mọi mức: 0 lần dấu bí mật, phần còn lại giữ ─────────────────────────────────────────

    [Theory]
    [InlineData(LogLevel.Trace)]
    [InlineData(LogLevel.Debug)]
    [InlineData(LogLevel.Information)]
    [InlineData(LogLevel.Warning)]
    [InlineData(LogLevel.Error)]
    [InlineData(LogLevel.Critical)]
    public void D439_a_BR020_che_gia_tri_o_moi_muc__giu_category_muc_eventid_va_tham_so_khac(LogLevel muc)
    {
        using var thu = new MoiTruongThu(new SinkBat());
        var loiKem = new InvalidOperationException("loi nghiep vu khong chua bi mat");

        thu.Logger.Log(
            muc,
            MaSuKien,
            loiKem,
            "The token request was successfully extracted: {Request}.",
            new YeuCauGia(JsonCoBiMat));

        var banGhi = Assert.Single(thu.Sink.Ghi);
        KhongCoBiMat(banGhi.ToanBo);

        Assert.Equal(Category, banGhi.Category);
        Assert.Equal(muc, banGhi.Muc);
        Assert.Equal(MaSuKien.Id, banGhi.EventId.Id);
        Assert.Same(loiKem, banGhi.Loi);

        // Che đúng GIÁ TRỊ (tầng 1), không phải bỏ cả dòng.
        Assert.DoesNotContain(CheBiMatLog.TienToCheToanBo, banGhi.ThongDiep, StringComparison.Ordinal);
        Assert.Equal(4, SoLan(banGhi.ThongDiep, CheBiMatLog.DauChe));
        Assert.Contains("\"grant_type\": \"password\"", banGhi.ThongDiep, StringComparison.Ordinal);
        Assert.Contains("\"username\": \"nguoi-dung-thu\"", banGhi.ThongDiep, StringComparison.Ordinal);
        Assert.Contains("\"client_id\": \"eCommerce_App\"", banGhi.ThongDiep, StringComparison.Ordinal);
        Assert.Contains("The token request was successfully extracted", banGhi.ThongDiep, StringComparison.Ordinal);

        Assert.Empty(thu.DuPhong);
        Assert.Equal(0, thu.SoLoiGhiLog);
    }

    [Fact]
    public void D439_a_BR020_gia_tri_co_ky_tu_thoat_cung_bi_che_het()
    {
        using var thu = new MoiTruongThu(new SinkBat());
        var json = $$"""{"NewPassword":"dau\"{{DauB}}\\","ChangePasswordToken" : "{{DauA}}"}""";

        thu.Logger.LogInformation("Phan hoi: {Response}", new YeuCauGia(json));

        var banGhi = Assert.Single(thu.Sink.Ghi);
        KhongCoBiMat(banGhi.ToanBo);
        Assert.Equal(2, SoLan(banGhi.ThongDiep, CheBiMatLog.DauChe));
        Assert.DoesNotContain(CheBiMatLog.TienToCheToanBo, banGhi.ThongDiep, StringComparison.Ordinal);
    }

    // ── (b) bí mật chỉ nằm trong giá trị state ─────────────────────────────────────────────────

    [Fact]
    public void D439_b_BR020_bi_mat_chi_nam_trong_gia_tri_state__khong_toi_sink()
    {
        using var thu = new MoiTruongThu(new SinkBat());
        var state = new StateTuViet(
            new KeyValuePair<string, object?>("Request", new YeuCauGia(JsonCoBiMat)));

        thu.Logger.Log(
            LogLevel.Information, MaSuKien, state, null, static (_, _) => "Da nhan yeu cau token.");

        var banGhi = Assert.Single(thu.Sink.Ghi);
        KhongCoBiMat(banGhi.ToanBo);
        Assert.NotSame(state, banGhi.State);
        Assert.Equal("Da nhan yeu cau token.", banGhi.ThongDiep);
    }

    [Fact]
    public void D439_b_BR020_state_khong_phai_danh_sach_co_bi_mat__khong_toi_sink()
    {
        using var thu = new MoiTruongThu(new SinkBat());
        var state = new YeuCauGia(JsonCoBiMat);

        thu.Logger.Log(
            LogLevel.Information, MaSuKien, state, null, static (_, _) => "Da nhan yeu cau token.");

        var banGhi = Assert.Single(thu.Sink.Ghi);
        KhongCoBiMat(banGhi.ToanBo);
        Assert.NotSame(state, banGhi.State);
    }

    // ── (c) sink ném ⇒ dòng dự phòng không mang bí mật ─────────────────────────────────────────

    [Fact]
    public void D439_c_BR020_sink_nem__dong_du_phong_chi_chua_ban_da_che()
    {
        using var thu = new MoiTruongThu(new SinkBat { Nem = true });

        thu.Logger.LogInformation(MaSuKien, "Yeu cau: {Request}", new YeuCauGia(JsonCoBiMat));

        var dong = Assert.Single(thu.DuPhong);
        KhongCoBiMat(dong.ThongDiep);
        KhongCoBiMat(dong.Loi?.ToString() ?? string.Empty);
        Assert.Contains(CheBiMatLog.DauChe, dong.ThongDiep, StringComparison.Ordinal);
        Assert.Contains("eventId=6075", dong.ThongDiep, StringComparison.Ordinal);
        Assert.Equal(1, thu.SoLoiGhiLog);
    }

    // ── (d) tên ở dạng lạ ⇒ tầng 2 thay cả thông điệp (fail-closed) ───────────────────────────

    public static TheoryData<string> DangLa() => new()
    {
        $"NewPassword={DauB}",
        $"ChangePasswordToken: {DauA}",
        $"username=x&NewPassword={DauB}&grant_type=password",
        $$"""{"NewPassword": "{{DauB}}""",
        $$"""{"NewPassword": ["{{DauB}}"]}""",
        $$"""{"NewPassword": "x" {{DauB}} }""",
        $"newpassword la {DauB}",
    };

    [Theory]
    [MemberData(nameof(DangLa))]
    public void D439_d_BR020_dang_la__thay_ca_thong_diep(string noiDung)
    {
        using var thu = new MoiTruongThu(new SinkBat());

        thu.Logger.LogWarning(MaSuKien, "Noi dung: {NoiDung}", noiDung);

        var banGhi = Assert.Single(thu.Sink.Ghi);
        KhongCoBiMat(banGhi.ToanBo);
        Assert.StartsWith(CheBiMatLog.TienToCheToanBo, banGhi.ThongDiep, StringComparison.Ordinal);
        Assert.Contains($"category={Category}", banGhi.ThongDiep, StringComparison.Ordinal);
        Assert.Contains("eventId=6075", banGhi.ThongDiep, StringComparison.Ordinal);
        Assert.Equal(LogLevel.Warning, banGhi.Muc);
    }

    [Theory]
    [InlineData("Mat khau moi {NewPassword}")]
    [InlineData("Gia tri {@NewPassword}")]
    [InlineData("Ma {ChangePasswordToken}")]
    [InlineData("Ma {changepasswordtoken}")]
    public void D439_d_BR020_template_mang_ten_nhay_cam_voi_gia_tri_tran__thay_ca_thong_diep(string template)
    {
        using var thu = new MoiTruongThu(new SinkBat());

#pragma warning disable CA2254 // template thay đổi theo ca thử là có chủ đích
        thu.Logger.LogInformation(MaSuKien, template, DauB);
#pragma warning restore CA2254

        var banGhi = Assert.Single(thu.Sink.Ghi);
        KhongCoBiMat(banGhi.ToanBo);
        Assert.StartsWith(CheBiMatLog.TienToCheToanBo, banGhi.ThongDiep, StringComparison.Ordinal);
    }

    // ── (e) không có tên nhạy cảm ⇒ KHÔNG đụng ─────────────────────────────────────────────────

    [Theory]
    [InlineData("Da tao don SO-000123 cho khach le.")]
    [InlineData("""{"grant_type": "password", "username": "nguoi-dung-thu"}""")]
    [InlineData("Executing endpoint ChangePasswordPage")]
    public void D439_e_BR020_khong_co_ten_nhay_cam__state_va_formatter_chuyen_nguyen_tham_chieu(string thongDiep)
    {
        using var thu = new MoiTruongThu(new SinkBat());
        var state = new StateTuViet(new KeyValuePair<string, object?>("Noi", thongDiep));
        Func<StateTuViet, Exception?, string> formatter = (_, _) => thongDiep;

        thu.Logger.Log(LogLevel.Information, MaSuKien, state, null, formatter);

        var banGhi = Assert.Single(thu.Sink.Ghi);
        Assert.Same(state, banGhi.State);
        Assert.Same(formatter, banGhi.Formatter);
        Assert.Equal(thongDiep, banGhi.ThongDiep);
        Assert.Same(thongDiep, CheBiMatLog.Che(thongDiep, Category, MaSuKien));
    }

    // ── (f) lớp che ném ⇒ BỎ bản ghi + đếm + dòng dự phòng không kèm thông điệp ────────────────
    // `CheBiMatLog` là hàm tĩnh nên không thay giả được; đi cùng khối `catch` bằng formatter / ToString ném.

    [Fact]
    public void D439_f_BR020_formatter_nem__bo_ban_ghi_dem_loi_va_khong_in_thong_diep()
    {
        using var thu = new MoiTruongThu(new SinkBat());

        thu.Logger.Log<string>(
            LogLevel.Information,
            MaSuKien,
            JsonCoBiMat,
            null,
            static (_, _) => throw new InvalidOperationException($"formatter hong {DauB}"));

        KiemTraBoBanGhi(thu);
    }

    [Fact]
    public void D439_f_BR020_gia_tri_state_nem_khi_ToString__bo_ban_ghi()
    {
        using var thu = new MoiTruongThu(new SinkBat());
        var state = new StateTuViet(new KeyValuePair<string, object?>("Request", new GiaTriNem()));

        // Thông điệp KHÔNG chứa tên nhạy cảm: lớp che phải đọc giá trị state, và chính ToString của nó ném.
        thu.Logger.Log(
            LogLevel.Information, MaSuKien, state, null, static (_, _) => $"Da nhan yeu cau {DauB}");

        KiemTraBoBanGhi(thu);
    }

    private static void KiemTraBoBanGhi(MoiTruongThu thu)
    {
        Assert.Empty(thu.Sink.Ghi);
        Assert.Equal(1, thu.SoLoiGhiLog);

        var dong = Assert.Single(thu.DuPhong);
        KhongCoBiMat(dong.ThongDiep);
        Assert.Null(dong.Loi);
        Assert.Contains(nameof(InvalidOperationException), dong.ThongDiep, StringComparison.Ordinal);
        Assert.Contains("eventId=6075", dong.ThongDiep, StringComparison.Ordinal);
    }

    // ── Sink tắt mức ⇒ không gọi gì ───────────────────────────────────────────────────────────

    [Fact]
    public void D439_sink_IsEnabled_false__khong_goi_sink_khong_goi_formatter()
    {
        using var thu = new MoiTruongThu(new SinkBat { Bat = false });
        var soLanFormat = 0;

        thu.Logger.Log<string>(
            LogLevel.Trace,
            MaSuKien,
            JsonCoBiMat,
            null,
            (s, _) =>
            {
                soLanFormat++;
                return s;
            });

        Assert.Empty(thu.Sink.Ghi);
        Assert.Empty(thu.DuPhong);
        Assert.Equal(0, soLanFormat);
        Assert.Equal(0, thu.SoLoiGhiLog);
    }

    // ── Đăng ký DI: mọi ILoggerProvider sau ThemDemLoiGhiLog đều được bọc ──────────────────────

    private sealed class SinkTheoKieu : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) =>
            Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        public void Dispose()
        {
        }
    }

    [Fact]
    public void D439_sau_ThemDemLoiGhiLog_moi_ILoggerProvider_la_DemLoiGhiLogProvider__va_che_qua_LoggerFactory()
    {
        using var meter = new Meter("eCommerce-D439-DI-" + Guid.NewGuid());
        var theoInstance = new SinkBat();
        var theoFactory = new SinkBat();

        var services = new ServiceCollection();
        services.AddSingleton(new eCommerceMetrics(meter));
        services.AddLogging(b =>
        {
            b.SetMinimumLevel(LogLevel.Trace);
            b.AddProvider(theoInstance);
        });
        services.AddSingleton<ILoggerProvider>(_ => theoFactory);
        services.AddSingleton<ILoggerProvider, SinkTheoKieu>();

        services.ThemDemLoiGhiLog();

        using var sp = services.BuildServiceProvider();
        var cacProvider = sp.GetServices<ILoggerProvider>().ToList();

        Assert.Equal(3, cacProvider.Count);
        Assert.All(cacProvider, p => Assert.IsType<DemLoiGhiLogProvider>(p));

        sp.GetRequiredService<ILoggerFactory>()
            .CreateLogger(Category)
            .LogTrace(MaSuKien, "Yeu cau: {Request}", new YeuCauGia(JsonCoBiMat));

        KhongCoBiMat(Assert.Single(theoInstance.Ghi).ToanBo);
        KhongCoBiMat(Assert.Single(theoFactory.Ghi).ToanBo);
    }
}
