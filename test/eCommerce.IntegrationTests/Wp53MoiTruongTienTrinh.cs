using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Npgsql;
using Testcontainers.PostgreSql;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `WP-53` — hạ tầng cho `TC-21`/`TC-22`: PostgreSQL + Redis riêng (container), chạy **binary thật** của
/// `eCommerce.DbMigrator` và `eCommerce.HttpApi.Host` thành tiến trình con.
///
/// 🚨 **AN TOÀN (fail-closed):** `appsettings.json` của hai project trỏ DB dev `ecommerce`, và shell của máy dev
/// có thể đặt sẵn `ConnectionStrings__Default` trỏ cùng chỗ. Vì vậy tiến trình con:
/// (1) bị gỡ mọi biến chuỗi kết nối / Redis / môi trường kế thừa; (2) được đặt lại tường minh;
/// (3) chạy trong thư mục tạm có `appsettings.json` đã trỏ container; (4) bị từ chối khởi chạy nếu chuỗi
/// kết nối không trỏ đúng cổng ánh xạ của container và DB tiền tố `wp53_`.
/// </summary>
public sealed class Wp53MoiTruongFixture : IAsyncLifetime
{
    private const string TienToDb = "wp53_";

    private PostgreSqlContainer _pg = null!;
    private IContainer _redis = null!;
    private readonly List<string> _thuMucTam = [];

    public async Task InitializeAsync()
    {
        _pg = new PostgreSqlBuilder("postgres:17-alpine").Build();
        _redis = new ContainerBuilder("redis:7-alpine")
            .WithPortBinding(6379, assignRandomHostPort: true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted("redis-cli", "ping"))
            .Build();

        await Task.WhenAll(_pg.StartAsync(), _redis.StartAsync());
    }

    public async Task DisposeAsync()
    {
        if (_pg is not null)
        {
            await _pg.DisposeAsync();
        }

        if (_redis is not null)
        {
            await _redis.DisposeAsync();
        }

        foreach (var thuMuc in _thuMucTam)
        {
            try
            {
                Directory.Delete(thuMuc, recursive: true);
            }
            catch (IOException)
            {
                // Dọn thư mục tạm là việc phụ — không làm đỏ test.
            }
        }
    }

    // ── DB ─────────────────────────────────────────────────────────────────────────────────────

    public async Task<string> TaoDbMoiAsync()
    {
        var ten = TienToDb + Guid.NewGuid().ToString("N")[..16];

        await using var ketNoi = new NpgsqlConnection(_pg.GetConnectionString());
        await ketNoi.OpenAsync();
        await using var lenh = new NpgsqlCommand($"CREATE DATABASE {ten}", ketNoi);
        await lenh.ExecuteNonQueryAsync();

        return ten;
    }

    public string ChuoiKetNoi(string db) =>
        new NpgsqlConnectionStringBuilder(_pg.GetConnectionString()) { Database = db }.ConnectionString;

    /// <summary>Chuỗi kết nối Redis container — cho ca dựng DI của Host ngay trong tiến trình test.</summary>
    public string ChuoiRedis => $"{_redis.Hostname}:{_redis.GetMappedPublicPort(6379)}";

    /// <summary>`redis-cli` trong container Redis mà Host đang dùng (giữ/nhả khoá phân tán từ ngoài tiến trình).</summary>
    public async Task<string> RedisCliAsync(params string[] thamSo)
    {
        var ketQua = await _redis.ExecAsync(["redis-cli", .. thamSo]);

        return ketQua.ExitCode == 0
            ? ketQua.Stdout.Trim()
            : throw new InvalidOperationException($"redis-cli exit {ketQua.ExitCode}: {ketQua.Stderr}");
    }

    // ── DbMigrator ─────────────────────────────────────────────────────────────────────────────

    public sealed record KetQuaChay(int MaThoat, string Stdout, string Stderr);

    /// <param name="db">DB trong container.</param>
    /// <param name="moiTruong"><c>null</c> = KHÔNG đặt biến `ASPNETCORE_ENVIRONMENT` cho tiến trình con.</param>
    /// <param name="tepThem">
    /// (tuỳ chọn) tệp cấu hình ghi thêm vào thư mục làm việc của DbMigrator: <c>tên tệp → nội dung</c>. Dùng để chép
    /// đúng <c>appsettings.Development.json</c> thật của DbMigrator (`D-492` (2), `LOY-001` lát 2c) mà không đụng DB dev.
    /// </param>
    public async Task<KetQuaChay> ChayDbMigratorAsync(string db, string? moiTruong, IReadOnlyDictionary<string, string>? tepThem = null, IReadOnlyDictionary<string, string>? bienMoiTruong = null)
    {
        var chuoi = ChuoiKetNoi(db);
        var thuMuc = TaoThuMucTam();
        await File.WriteAllTextAsync(
            Path.Combine(thuMuc, "appsettings.json"),
            JsonSerializer.Serialize(new { ConnectionStrings = new { Default = chuoi } }));

        foreach (var (ten, noiDung) in tepThem ?? new Dictionary<string, string>())
        {
            await File.WriteAllTextAsync(Path.Combine(thuMuc, ten), noiDung);
        }

        var psi = TaoTienTrinh("eCommerce.DbMigrator", thuMuc);
        psi.Environment["ConnectionStrings__Default"] = chuoi;

        if (moiTruong is not null)
        {
            psi.Environment["ASPNETCORE_ENVIRONMENT"] = moiTruong;
        }

        foreach (var (khoa, giaTri) in bienMoiTruong ?? new Dictionary<string, string>())
        {
            psi.Environment[khoa] = giaTri;
        }

        ChiDuocTroContainer(psi);

        using var tienTrinh = Process.Start(psi)!;
        var stdout = tienTrinh.StandardOutput.ReadToEndAsync();
        var stderr = tienTrinh.StandardError.ReadToEndAsync();

        using var hetGio = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        try
        {
            await tienTrinh.WaitForExitAsync(hetGio.Token);
        }
        catch (OperationCanceledException)
        {
            tienTrinh.Kill(entireProcessTree: true);
            throw new TimeoutException("DbMigrator không kết thúc trong 5 phút.");
        }

        return new KetQuaChay(tienTrinh.ExitCode, await stdout, await stderr);
    }

    // ── Host ───────────────────────────────────────────────────────────────────────────────────

    /// <summary>Khởi động Host thật trỏ DB đã seed và chờ `/health-status` = 200.</summary>
    public async Task<HostThu> MoHostAsync(string db)
    {
        // Mỗi Host một DB khác nhau ⇒ không để cache Redis của DB trước lọt sang.
        await _redis.ExecAsync(["redis-cli", "flushall"]);

        var chuoi = ChuoiKetNoi(db);
        var redis = $"{_redis.Hostname}:{_redis.GetMappedPublicPort(6379)}";
        var thuMuc = TaoThuMucTam();
        ChepCauHinhHost(thuMuc, chuoi, redis);

        var diaChi = $"http://127.0.0.1:{CongTrong()}";
        var psi = TaoTienTrinh("eCommerce.HttpApi.Host", thuMuc);
        psi.Environment["ConnectionStrings__Default"] = chuoi;
        psi.Environment["Redis__Configuration"] = redis;
        psi.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        psi.Environment["ASPNETCORE_URLS"] = diaChi;
        psi.Environment["AuthServer__Authority"] = diaChi;

        ChiDuocTroContainer(psi);

        var host = new HostThu(Process.Start(psi)!, diaChi);
        try
        {
            await host.ChoSanSangAsync(TimeSpan.FromMinutes(3));
        }
        catch
        {
            await host.DisposeAsync();
            throw;
        }

        return host;
    }

    /// <summary>
    /// Chép hai tệp `appsettings` của Host vào <paramref name="thuMuc"/> và **đè** chuỗi kết nối + Redis
    /// (giá trị dev trong tệp gốc không bao giờ tới được tiến trình dùng thư mục này).
    /// </summary>
    internal static void ChepCauHinhHost(string thuMuc, string chuoiKetNoi, string redis)
    {
        var nguon = Path.Combine(GocRepo(), "src", "eCommerce.HttpApi.Host");

        var goc = JsonNode.Parse(File.ReadAllText(Path.Combine(nguon, "appsettings.json")))!.AsObject();
        goc["ConnectionStrings"]!["Default"] = chuoiKetNoi;
        goc["Redis"]!["Configuration"] = redis;
        File.WriteAllText(Path.Combine(thuMuc, "appsettings.json"), goc.ToJsonString());

        File.Copy(
            Path.Combine(nguon, "appsettings.Development.json"),
            Path.Combine(thuMuc, "appsettings.Development.json"));
    }

    // ── Chung ──────────────────────────────────────────────────────────────────────────────────

    private void ChiDuocTroContainer(ProcessStartInfo psi)
    {
        var khoaKetNoi = psi.Environment.Keys.Where(LaKhoaKetNoi).ToList();

        if (khoaKetNoi is not ["ConnectionStrings__Default"])
        {
            throw new InvalidOperationException(
                "TỪ CHỐI chạy: biến chuỗi kết nối ngoài dự kiến: " + string.Join(", ", khoaKetNoi));
        }

        var chuoi = new NpgsqlConnectionStringBuilder(psi.Environment["ConnectionStrings__Default"]);
        var cong = _pg.GetMappedPublicPort(5432);

        if (chuoi.Host != _pg.Hostname || chuoi.Port != cong || chuoi.Port == 5432
            || chuoi.Database?.StartsWith(TienToDb, StringComparison.Ordinal) != true)
        {
            throw new InvalidOperationException(
                $"TỪ CHỐI chạy: chuỗi kết nối không trỏ container (host={chuoi.Host} port={chuoi.Port} db={chuoi.Database}).");
        }
    }

    private static bool LaKhoaKetNoi(string khoa) =>
        khoa.StartsWith("ConnectionStrings", StringComparison.OrdinalIgnoreCase)
        || khoa.Contains("CONNSTR_", StringComparison.OrdinalIgnoreCase);

    private static ProcessStartInfo TaoTienTrinh(string duAn, string thuMucLamViec)
    {
        var dll = Path.Combine(ThuMucBin(duAn), duAn + ".dll");

        if (!File.Exists(dll))
        {
            throw new FileNotFoundException($"Chưa build {duAn} (cần `dotnet build` trước).", dll);
        }

        var psi = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = thuMucLamViec,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add(dll);

        var gonBo = psi.Environment.Keys
            .Where(k => LaKhoaKetNoi(k)
                || k.StartsWith("ASPNETCORE_", StringComparison.OrdinalIgnoreCase)
                || k.Equals("DOTNET_ENVIRONMENT", StringComparison.OrdinalIgnoreCase)
                || k.StartsWith("Redis", StringComparison.OrdinalIgnoreCase)
                || k.StartsWith("AuthServer", StringComparison.OrdinalIgnoreCase)
                || k.StartsWith("Logging__", StringComparison.OrdinalIgnoreCase))
            .ToList();

        foreach (var khoa in gonBo)
        {
            psi.Environment.Remove(khoa);
        }

        return psi;
    }

    private string TaoThuMucTam()
    {
        var thuMuc = Directory.CreateTempSubdirectory("wp53-").FullName;
        _thuMucTam.Add(thuMuc);
        return thuMuc;
    }

    internal static string GocRepo()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            if (File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
            {
                return d.FullName;
            }
        }

        throw new DirectoryNotFoundException("Không tìm thấy gốc repo (eCommerce.slnx).");
    }

    private static string ThuMucBin(string duAn)
    {
        // …/test/eCommerce.IntegrationTests/bin/<Cấu hình>/net10.0/
        var tfm = new DirectoryInfo(AppContext.BaseDirectory);
        return Path.Combine(GocRepo(), "src", duAn, "bin", tfm.Parent!.Name, tfm.Name);
    }

    private static int CongTrong()
    {
        using var nghe = new TcpListener(IPAddress.Loopback, 0);
        nghe.Start();
        return ((IPEndPoint)nghe.LocalEndpoint).Port;
    }
}

/// <summary>Một tiến trình Host đang chạy.</summary>
public sealed class HostThu : IAsyncDisposable
{
    private readonly Process _tienTrinh;
    private readonly HttpClient _http;
    private readonly StringBuilder _dauRa = new();

    public HostThu(Process tienTrinh, string diaChi)
    {
        _tienTrinh = tienTrinh;
        _http = new HttpClient { BaseAddress = new Uri(diaChi), Timeout = TimeSpan.FromSeconds(60) };

        // Phải hút hết hai ống, nếu không Host treo khi đầy bộ đệm.
        _tienTrinh.OutputDataReceived += (_, e) => Ghi(e.Data);
        _tienTrinh.ErrorDataReceived += (_, e) => Ghi(e.Data);
        _tienTrinh.BeginOutputReadLine();
        _tienTrinh.BeginErrorReadLine();
    }

    private void Ghi(string? dong)
    {
        if (dong is null)
        {
            return;
        }

        lock (_dauRa)
        {
            _dauRa.AppendLine(dong);
        }
    }

    /// <summary>Địa chỉ gốc Host đang nghe.</summary>
    public Uri DiaChi => _http.BaseAddress!;

    /// <summary>Phần cuối log của Host (để thông điệp lỗi test đọc được).</summary>
    public string Duoi()
    {
        lock (_dauRa)
        {
            var s = _dauRa.ToString();
            return s.Length <= 4000 ? s : s[^4000..];
        }
    }

    /// <summary>Toàn bộ log đã ghi của Host (cho ca khẳng định "không lọt chuỗi nào ra log").</summary>
    public string ToanBo()
    {
        lock (_dauRa)
        {
            return _dauRa.ToString();
        }
    }

    public async Task ChoSanSangAsync(TimeSpan han)
    {
        var dongHo = Stopwatch.StartNew();

        while (dongHo.Elapsed < han)
        {
            if (_tienTrinh.HasExited)
            {
                throw new InvalidOperationException($"Host thoát sớm (exit {_tienTrinh.ExitCode}):\n{Duoi()}");
            }

            try
            {
                using var phanHoi = await _http.GetAsync("/health-status");
                if (phanHoi.StatusCode == HttpStatusCode.OK)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
                // Chưa nghe cổng.
            }

            await Task.Delay(500);
        }

        throw new TimeoutException($"Host không sẵn sàng sau {han}:\n{Duoi()}");
    }

    /// <summary>`POST /connect/token` grant `password` bằng client seed của DbMigrator.</summary>
    public async Task<(HttpStatusCode Status, JsonElement Body)> DangNhapAsync(string tenDangNhap, string matKhau)
    {
        using var noiDung = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["username"] = tenDangNhap,
            ["password"] = matKhau,
            ["client_id"] = "eCommerce_App",
            ["client_secret"] = "1q2w3e*",
            ["scope"] = "eCommerce offline_access",
        });

        using var phanHoi = await _http.PostAsync("/connect/token", noiDung);
        var chuoi = await phanHoi.Content.ReadAsStringAsync();

        return (phanHoi.StatusCode, JsonDocument.Parse(chuoi).RootElement.Clone());
    }

    public async ValueTask DisposeAsync()
    {
        _http.Dispose();

        if (!_tienTrinh.HasExited)
        {
            _tienTrinh.Kill(entireProcessTree: true);
            await _tienTrinh.WaitForExitAsync();
        }

        _tienTrinh.Dispose();
    }
}

/// <summary>Chạy RIÊNG (không song song) để tiến trình con không làm nhiễu ca đo độ trễ của nhóm `postgres`.</summary>
[CollectionDefinition("wp53", DisableParallelization = true)]
public sealed class Wp53Collection : ICollectionFixture<Wp53MoiTruongFixture>
{
}
