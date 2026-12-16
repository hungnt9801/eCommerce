using System.Text.RegularExpressions;

namespace eCommerce.Tests.AddressNormalization;

/// <summary>
/// `ADDR-003` **BR-08** (sổ cái append-only) — quét mã nguồn `modules/**` + `src/**`: **0** lời gọi
/// `UpdateAsync`/`DeleteAsync`/`HardDeleteAsync` (và biến thể `*ManyAsync`) trên repository của `AddressNormalizationLedgerEntry`,
/// kể cả khi repository được giữ trong biến/field/tham số **tên khác** hay gọi thẳng qua `GetRequiredService`.
/// Lý do (`ADDR-003-review.md` P2 #2, `D-555` ④): entity kế thừa `CreationAuditedAggregateRoot` nên `IRepository` vẫn có
/// `UpdateAsync`/`DeleteAsync` (xoá cứng); `TC10_TC32` chỉ xét setter/method công khai nên không bắt được đường này.
/// </summary>
public class AddressNormalizationLedgerAppendOnlyScanTests
{
    private const string Entity = "AddressNormalizationLedgerEntry";

    private static readonly string DongTu =
        @"(?:Update|Delete|HardDelete)(?:Many)?Async";

    // Khai báo kiểu repository của ledger: `IRepository<AddressNormalizationLedgerEntry[, Guid]> ten` (field/tham số/biến).
    private static readonly Regex KhaiBaoKieu = new(
        @"I(?:Basic|ReadOnly)?Repository\s*<\s*" + Entity + @"\b[^<>]*>\s+(?<ten>@?\w+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // Gán từ một biểu thức có nhắc repository của ledger: `var x = ...IRepository<AddressNormalizationLedgerEntry...`.
    private static readonly Regex GanBien = new(
        @"(?<ten>@?\w+)\s*=\s*[^;{}]*I(?:Basic|ReadOnly)?Repository\s*<\s*" + Entity + @"\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // `DbSet<AddressNormalizationLedgerEntry> ten` (đường EF thẳng, vòng qua repository).
    private static readonly Regex KhaiBaoDbSet = new(
        @"DbSet\s*<\s*" + Entity + @"\s*>\s+(?<ten>@?\w+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // Gọi thẳng, không qua biến: `GetRequiredService<IRepository<AddressNormalizationLedgerEntry, Guid>>().DeleteAsync(`.
    private static readonly Regex GoiThang = new(
        @"I(?:Basic|ReadOnly)?Repository\s*<\s*" + Entity + @"\b[^;]*?>\s*>?\s*\(\s*\)\s*\.\s*" + DongTu + @"\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static string ThuMucGoc()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            if (File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
            {
                return d.FullName;
            }
        }

        throw new DirectoryNotFoundException("Không tìm thấy `eCommerce.slnx` — phép quét vô nghĩa.");
    }

    private static List<string> TepMaNguon()
    {
        var goc = ThuMucGoc();
        var sep = Path.DirectorySeparatorChar;

        return new[] { "modules", "src" }
            .SelectMany(g => Directory.EnumerateFiles(Path.Combine(goc, g), "*.cs", SearchOption.AllDirectories))
            .Where(p => !p.Contains($"{sep}bin{sep}") && !p.Contains($"{sep}obj{sep}"))
            .ToList();
    }

    /// <summary>Tên biến/field/tham số giữ repository (hay `DbSet`) của ledger trong một tệp.</summary>
    internal static IReadOnlySet<string> TenGiuRepoLedger(string noiDung)
    {
        var ten = new HashSet<string>(StringComparer.Ordinal);

        foreach (var re in new[] { KhaiBaoKieu, GanBien, KhaiBaoDbSet })
        {
            foreach (Match m in re.Matches(noiDung))
            {
                ten.Add(m.Groups["ten"].Value.TrimStart('@'));
            }
        }

        // Không phải tên biến thật (từ khoá đứng sau kiểu trong chữ ký/generic).
        ten.ExceptWith(["where", "is", "as", "and", "or", "new"]);
        return ten;
    }

    /// <summary>Các lời gọi sửa/xoá trên repo/`DbSet` ledger trong một tệp (rỗng = sạch).</summary>
    internal static IReadOnlyList<string> TimViPham(string noiDung)
    {
        if (!noiDung.Contains(Entity, StringComparison.Ordinal))
        {
            return [];
        }

        var vp = new List<string>();

        foreach (var ten in TenGiuRepoLedger(noiDung))
        {
            var t = Regex.Escape(ten);
            var goi = new Regex(
                @"(?<![\w.])" + t + @"\s*\.\s*(?:" + DongTu + @"|Remove(?:Range)?|Update(?:Range)?|ExecuteDelete(?:Async)?|ExecuteUpdate(?:Async)?)\b",
                RegexOptions.CultureInvariant);
            vp.AddRange(goi.Matches(noiDung).Select(m => Gon(m.Value)));
        }

        vp.AddRange(GoiThang.Matches(noiDung).Select(m => Gon(m.Value)));
        return vp;
    }

    private static string Gon(string s) => Regex.Replace(s, @"\s+", " ");

    // ── Phép quét thật ─────────────────────────────────────────────────────

    [Fact]
    public void BR008_so_cai_chuan_hoa_dia_chi_khong_co_UpdateAsync_DeleteAsync_HardDeleteAsync_trong_modules_va_src()
    {
        var tep = TepMaNguon();
        Assert.NotEmpty(tep);

        var chamLedger = tep.Where(p => File.ReadAllText(p).Contains(Entity, StringComparison.Ordinal)).ToList();

        // Đối chứng (phép quét thấy đúng các nơi đang dùng repo ledger — không thì mọi khẳng định dưới là rỗng).
        var giuRepo = chamLedger
            .Select(p => (Tep: p, Ten: TenGiuRepoLedger(File.ReadAllText(p))))
            .Where(x => x.Ten.Count > 0)
            .ToList();
        Assert.True(giuRepo.Count >= 4, $"Phép quét chỉ thấy {giuRepo.Count} tệp giữ repo ledger (kỳ vọng ≥ 4).");
        Assert.Contains(giuRepo, x => x.Tep.EndsWith("AddressNormalizer.cs", StringComparison.Ordinal)
            && x.Ten.Contains("_soCai"));

        var viPham = chamLedger
            .SelectMany(p => TimViPham(File.ReadAllText(p)).Select(v => $"{Path.GetFileName(p)}: {v}"))
            .ToList();

        Assert.True(viPham.Count == 0, "BR-08: sổ cái chỉ-ghi-thêm, cấm sửa/xoá: " + string.Join("; ", viPham));
    }

    // ── Đối chứng: bộ dò thật sự đỏ khi có vi phạm (không chỉ xanh vì quét rỗng) ───────────────────

    [Theory]
    [InlineData("private readonly IRepository<AddressNormalizationLedgerEntry, Guid> _soCai; void F() => _soCai.DeleteAsync(x);")]
    [InlineData("IRepository<AddressNormalizationLedgerEntry, Guid> r; r.UpdateAsync(x);")]
    [InlineData("IRepository<AddressNormalizationLedgerEntry> kho; await kho.HardDeleteAsync(x, true);")]
    [InlineData("ctor(IRepository<AddressNormalizationLedgerEntry, Guid> abc) { } void F() { abc\n  .UpdateManyAsync(l); }")]
    [InlineData("var r = sp.GetRequiredService<IRepository<AddressNormalizationLedgerEntry, Guid>>(); await r.DeleteAsync(e);")]
    [InlineData("await sp.GetRequiredService<IRepository<AddressNormalizationLedgerEntry, Guid>>().DeleteAsync(e);")]
    [InlineData("public DbSet<AddressNormalizationLedgerEntry> Ledger { get; } void F() => Ledger.Remove(e);")]
    public void BR008_bo_do_bat_duoc_sua_xoa_qua_ten_bien_khac_va_goi_thang(string ma)
        => Assert.NotEmpty(TimViPham(ma));

    [Theory]
    [InlineData("IRepository<AddressNormalizationLedgerEntry, Guid> _soCai; Task F() => _soCai.InsertAsync(x);")]
    [InlineData("IRepository<AddressNormalizationLedgerEntry, Guid> _soCai; var q = await _soCai.GetQueryableAsync();")]
    [InlineData("IRepository<AddressNormalizationLedgerEntry, Guid> _soCai; IRepository<Address, Guid> _dc; Task F() => _dc.UpdateAsync(x);")]
    [InlineData("IRepository<Address, Guid> _dc; Task F() => _dc.DeleteAsync(x);")]
    public void BR008_bo_do_khong_bao_dong_nham_khi_chi_Insert_Get_hoac_repo_khac(string ma)
        => Assert.Empty(TimViPham(ma));
}
