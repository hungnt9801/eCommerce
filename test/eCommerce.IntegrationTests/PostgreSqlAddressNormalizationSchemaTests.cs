using Npgsql;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `ADDR-003` lát **S2** — hàng rào của 4 bảng chuẩn hoá địa chỉ trên PostgreSQL thật:
/// **TC-11** (căn cứ pháp lý bắt buộc, BR-05/NFR-05), **TC-16** (unique vẫn chặn khi `TenantId = NULL`, BR-09),
/// **TC-17** (đích danh 5 unique + CHECK, BR-09/BR-02).
/// 📌 Container dùng chung cả collection ⇒ mỗi ca tự sinh khoá/mã riêng, không giả định bảng rỗng.
/// </summary>
[Collection("postgres")]
public class PostgreSqlAddressNormalizationSchemaTests
{
    private const string BangLo = "AddrUnitMappingImports";
    private const string BangAnhXa = "AddrUnitMappings";
    private const string BangSo = "AddrNormalizationLedger";
    private const string BangChuoi = "AddrNormalizationInputTexts";

    private readonly PostgreSqlSchemaFixture _fixture;

    public PostgreSqlAddressNormalizationSchemaTests(PostgreSqlSchemaFixture fixture)
    {
        _fixture = fixture;
    }

    // ── tiện ích: mỗi dòng = giá trị SQL HỢP LỆ, ca thử chỉ ghi đè đúng cột đang đo ──

    private static string Chuoi(object x) => $"'{x}'";

    private static string HashMoi() => Chuoi(Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));

    private static Dictionary<string, string> DongLo() => new()
    {
        ["Id"] = Chuoi(Guid.NewGuid()),
        ["TenantId"] = "null",
        ["SourceName"] = "'fixture'",
        ["SourceHash"] = HashMoi(),
        ["LegalBasis"] = "'fixture-legal-basis'",
        ["EffectiveFrom"] = "'2025-07-01'",
        ["ImportedAtUtc"] = "now()",
        ["ImportedBy"] = "'qa'",
        ["Outcome"] = "0",
        ["SoNhomMoi"] = "0",
        ["SoNhomThayThe"] = "0",
        ["SoNhomGiuNguyen"] = "0",
        ["SoDongThem"] = "0",
        ["SoDongNgungHieuLuc"] = "0",
        ["ExtraProperties"] = "'{}'",
        ["ConcurrencyStamp"] = "'x'",
        ["CreationTime"] = "now()"
    };

    private static int _maNguonCuoi = 10000;

    /// <summary>Mã nguồn 5 chữ số tăng dần để các ca không đụng nhau ở unique dòng hiệu lực.</summary>
    private static string MaNguon() => Chuoi(Interlocked.Increment(ref _maNguonCuoi));

    private static Dictionary<string, string> DongAnhXa(string importId, string maNguon) => new()
    {
        ["Id"] = Chuoi(Guid.NewGuid()),
        ["TenantId"] = "null",
        ["ImportId"] = importId,
        ["FromSchemaVersion"] = "1",
        ["ToSchemaVersion"] = "2",
        ["FromLevel"] = "2",
        ["ToLevel"] = "2",
        ["FromCode"] = maNguon,
        ["ToCode"] = "'00004'",
        ["MappingKind"] = "0",
        ["CoverageNote"] = "null",
        ["LegalBasis"] = "'fixture-legal-basis'",
        ["IsActive"] = "true",
        ["SupersededByImportId"] = "null"
    };

    private static Dictionary<string, string> DongSo(string khoa) => new()
    {
        ["Id"] = Chuoi(Guid.NewGuid()),
        ["TenantId"] = "null",
        ["IdempotencyKey"] = Chuoi(khoa),
        ["SourceEntityType"] = "'Order'",
        ["SourceEntityId"] = Chuoi(Guid.NewGuid()),
        ["InputSnapshot"] = "'{}'",
        ["InputHash"] = "null",
        ["Outcome"] = "0",
        ["Method"] = "0",
        ["FromSchemaVersion"] = "1",
        ["ToSchemaVersion"] = "2",
        ["ReasonCode"] = "null",
        ["ReviewLedgerId"] = "null",
        ["SourceLedgerId"] = "null",
        ["HasFreeText"] = "false",
        ["OccurredAtUtc"] = "now()",
        ["CorrelationId"] = "'qa'",
        ["Note"] = "null",
        ["ExtraProperties"] = "'{}'",
        ["ConcurrencyStamp"] = "'x'",
        ["CreationTime"] = "now()"
    };

    private static Dictionary<string, string> DongChuoi(string ledgerId) => new()
    {
        ["Id"] = Chuoi(Guid.NewGuid()),
        ["TenantId"] = "null",
        ["LedgerId"] = ledgerId,
        ["RawText"] = "'12 duong thu'",
        ["StreetLine"] = "null",
        ["CreatedAtUtc"] = "now()"
    };

    private static string KhoaMoi() => "Address:Normalize:qa:" + Guid.NewGuid().ToString("N");

    private async Task ChayAsync(string sql)
    {
        await using var command = _fixture.DataSource.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }

    private Task ChenAsync(string bang, Dictionary<string, string> dong)
        => ChayAsync(
            $"insert into \"{bang}\" ({string.Join(",", dong.Keys.Select(k => $"\"{k}\""))}) " +
            $"values ({string.Join(",", dong.Values)})");

    /// <summary>Chèn lô hợp lệ rồi trả `Id` dạng chuỗi SQL.</summary>
    private async Task<string> LoMoiAsync()
    {
        var lo = DongLo();
        await ChenAsync(BangLo, lo);

        return lo["Id"];
    }

    private static async Task BiChanAsync(string sqlState, string rangBuoc, Func<Task> hanhDong)
    {
        var ex = await Assert.ThrowsAsync<PostgresException>(hanhDong);

        Assert.Equal(sqlState, ex.SqlState);
        Assert.Equal(rangBuoc, ex.ConstraintName);
    }

    private async Task<List<string>> CotAsync(string sql)
    {
        await using var command = _fixture.DataSource.CreateCommand(sql);
        await using var reader = await command.ExecuteReaderAsync();

        var ket = new List<string>();
        while (await reader.ReadAsync())
        {
            ket.Add(reader.GetString(0));
        }

        return ket;
    }

    // ── TC-11 — căn cứ pháp lý là BẮT BUỘC (BR-05, NFR-05) ───────────────────

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task TC11_dong_anh_xa_LegalBasis_rong_bi_DB_tu_choi(string canCu)
    {
        var dong = DongAnhXa(await LoMoiAsync(), MaNguon());
        dong["LegalBasis"] = Chuoi(canCu);

        await BiChanAsync(
            PostgresErrorCodes.CheckViolation,
            "CK_AddrUnitMappings_LegalBasis",
            () => ChenAsync(BangAnhXa, dong));

        // Đối chứng: đúng dòng đó, có căn cứ ⇒ ghi được (chứng minh bị chặn VÌ căn cứ, không vì cột khác).
        dong["LegalBasis"] = "'fixture-legal-basis'";
        await ChenAsync(BangAnhXa, dong);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task TC11_lo_nap_LegalBasis_rong_bi_DB_tu_choi(string canCu)
    {
        var lo = DongLo();
        lo["LegalBasis"] = Chuoi(canCu);

        await BiChanAsync(
            PostgresErrorCodes.CheckViolation,
            "CK_AddrUnitMappingImports_LegalBasis",
            () => ChenAsync(BangLo, lo));

        lo["LegalBasis"] = "'fixture-legal-basis'";
        await ChenAsync(BangLo, lo);
    }

    // ── TC-16 — unique có `TenantId` VẪN chặn khi `TenantId = NULL` (BR-09) ──

    [Fact]
    public async Task TC16_so_cai_chan_trung_khoa_khi_TenantId_NULL_va_khi_co_tenant()
    {
        var khoa = KhoaMoi();
        await ChenAsync(BangSo, DongSo(khoa));

        await BiChanAsync(
            PostgresErrorCodes.UniqueViolation,
            "UX_AddrNormLedger_Tenant_IdempotencyKey",
            () => ChenAsync(BangSo, DongSo(khoa)));

        // Đối chứng: cùng khoá, tenant khác ⇒ được; trong tenant đó ⇒ vẫn chặn.
        var cuaTenant = DongSo(khoa);
        cuaTenant["TenantId"] = Chuoi(Guid.NewGuid());
        await ChenAsync(BangSo, cuaTenant);

        var lapLai = DongSo(khoa);
        lapLai["TenantId"] = cuaTenant["TenantId"];
        await BiChanAsync(
            PostgresErrorCodes.UniqueViolation,
            "UX_AddrNormLedger_Tenant_IdempotencyKey",
            () => ChenAsync(BangSo, lapLai));
    }

    [Fact]
    public async Task TC16_lo_Applied_trung_hash_bi_chan__lo_tu_choi_cung_hash_van_ghi_duoc()
    {
        var hash = HashMoi();
        var daAp = DongLo();
        daAp["SourceHash"] = hash;
        await ChenAsync(BangLo, daAp);

        var apLai = DongLo();
        apLai["SourceHash"] = hash;
        await BiChanAsync(
            PostgresErrorCodes.UniqueViolation,
            "UX_AddrUnitMappingImports_Tenant_SourceHash_Applied",
            () => ChenAsync(BangLo, apLai));

        // Index là PARTIAL `Outcome = 0`: hai lô từ chối cùng hash phải ghi được (TC-13).
        foreach (var _ in new[] { 1, 2 })
        {
            var tuChoi = DongLo();
            tuChoi["SourceHash"] = hash;
            tuChoi["Outcome"] = "2";
            await ChenAsync(BangLo, tuChoi);
        }
    }

    [Fact]
    public async Task TC16_cung_cap_anh_xa_trong_MOT_lo_bi_chan_khi_TenantId_NULL()
    {
        var lo = await LoMoiAsync();
        var maNguon = MaNguon();
        await ChenAsync(BangAnhXa, DongAnhXa(lo, maNguon));

        // Dòng lặp để ở trạng thái đã tắt ⇒ chỉ index "trong một lô" có thể chặn nó.
        var lap = DongAnhXa(lo, maNguon);
        lap["IsActive"] = "false";
        lap["SupersededByImportId"] = lo;

        await BiChanAsync(
            PostgresErrorCodes.UniqueViolation,
            "UX_AddrUnitMappings_Tenant_Import_FromTo",
            () => ChenAsync(BangAnhXa, lap));
    }

    [Fact]
    public async Task TC16_hai_dong_HIEU_LUC_cung_cap_o_HAI_lo_bi_chan__tat_dong_cu_roi_thi_duoc()
    {
        var lo1 = await LoMoiAsync();
        var lo2 = await LoMoiAsync();
        var maNguon = MaNguon();
        var cu = DongAnhXa(lo1, maNguon);
        await ChenAsync(BangAnhXa, cu);

        await BiChanAsync(
            PostgresErrorCodes.UniqueViolation,
            "UX_AddrUnitMappings_Tenant_FromTo_Active",
            () => ChenAsync(BangAnhXa, DongAnhXa(lo2, maNguon)));

        await ChayAsync(
            $"update \"{BangAnhXa}\" set \"IsActive\" = false, \"SupersededByImportId\" = {lo2} where \"Id\" = {cu["Id"]}");
        await ChenAsync(BangAnhXa, DongAnhXa(lo2, maNguon));
    }

    [Fact]
    public async Task TC16_hai_ban_ghi_chuoi_cho_MOT_dong_so_bi_chan_khi_TenantId_NULL()
    {
        var ledgerId = Chuoi(Guid.NewGuid());
        await ChenAsync(BangChuoi, DongChuoi(ledgerId));

        await BiChanAsync(
            PostgresErrorCodes.UniqueViolation,
            "UX_AddrNormInputTexts_Tenant_Ledger",
            () => ChenAsync(BangChuoi, DongChuoi(ledgerId)));
    }

    // ── TC-17 — đích danh 5 unique + CHECK (BR-09, BR-02) ────────────────────

    [Theory]
    [InlineData(BangSo, "UX_AddrNormLedger_Tenant_IdempotencyKey",
        "(\"TenantId\", \"IdempotencyKey\")", null)]
    [InlineData(BangLo, "UX_AddrUnitMappingImports_Tenant_SourceHash_Applied",
        "(\"TenantId\", \"SourceHash\")", "WHERE (\"Outcome\" = 0)")]
    [InlineData(BangAnhXa, "UX_AddrUnitMappings_Tenant_Import_FromTo",
        "(\"TenantId\", \"ImportId\", \"FromSchemaVersion\", \"ToSchemaVersion\", \"FromLevel\", \"FromCode\", \"ToLevel\", \"ToCode\")",
        null)]
    [InlineData(BangAnhXa, "UX_AddrUnitMappings_Tenant_FromTo_Active",
        "(\"TenantId\", \"FromSchemaVersion\", \"ToSchemaVersion\", \"FromLevel\", \"FromCode\", \"ToLevel\", \"ToCode\")",
        "WHERE \"IsActive\"")]
    [InlineData(BangChuoi, "UX_AddrNormInputTexts_Tenant_Ledger",
        "(\"TenantId\", \"LedgerId\")", null)]
    public async Task TC17_unique_dung_bang_cot_bo_loc_va_NULLS_NOT_DISTINCT(
        string bang, string ten, string cot, string? boLoc)
    {
        var dinhNghia = Assert.Single(await CotAsync(
            $"select indexdef from pg_indexes where schemaname = 'public' and tablename = '{bang}' and indexname = '{ten}'"));

        Assert.StartsWith("CREATE UNIQUE INDEX", dinhNghia);
        Assert.Contains(cot, dinhNghia);
        Assert.Contains("NULLS NOT DISTINCT", dinhNghia);

        if (boLoc is null)
        {
            Assert.DoesNotContain(" WHERE ", dinhNghia);
        }
        else
        {
            Assert.EndsWith(boLoc, dinhNghia);
        }
    }

    [Fact]
    public async Task TC17_bon_bang_co_DUNG_5_unique_ngoai_khoa_chinh_va_FK_duy_nhat_la_RESTRICT()
    {
        var bang = $"'{BangLo}','{BangAnhXa}','{BangSo}','{BangChuoi}'";

        var unique = await CotAsync(
            $"select indexname::text from pg_indexes where schemaname = 'public' and tablename in ({bang}) " +
            "and indexdef like 'CREATE UNIQUE INDEX%' and indexname not like 'PK\\_%'");
        Assert.Equal(5, unique.Count);

        var khoaNgoai = await CotAsync(
            "select c.conname || ':' || c.confdeltype::text from pg_constraint c join pg_class t on t.oid = c.conrelid " +
            $"where c.contype = 'f' and t.relname in ({bang})");
        Assert.Equal(["FK_AddrUnitMappings_AddrUnitMappingImports_ImportId:r"], khoaNgoai);
    }

    [Theory]
    [InlineData(BangLo,
        "CK_AddrUnitMappingImports_LegalBasis,CK_AddrUnitMappingImports_Outcome," +
        "CK_AddrUnitMappingImports_SoDem,CK_AddrUnitMappingImports_SourceHashHex")]
    [InlineData(BangAnhXa,
        "CK_AddrUnitMappings_CoverageNote,CK_AddrUnitMappings_FromCode,CK_AddrUnitMappings_IsActiveSupersededBy," +
        "CK_AddrUnitMappings_LegalBasis,CK_AddrUnitMappings_Level,CK_AddrUnitMappings_MappingKind," +
        "CK_AddrUnitMappings_SchemaVersion,CK_AddrUnitMappings_ToCode")]
    [InlineData(BangSo,
        "CK_AddrNormalizationLedger_FromCodeHasSchemaVersion,CK_AddrNormalizationLedger_InputHashHex," +
        "CK_AddrNormalizationLedger_Method,CK_AddrNormalizationLedger_Outcome,CK_AddrNormalizationLedger_ReasonCode," +
        "CK_AddrNormalizationLedger_RejectNote,CK_AddrNormalizationLedger_SchemaVersion," +
        "CK_AddrNormalizationLedger_SourceLedgerId,CK_AddrNormalizationLedger_ToCodeHasSchemaVersion")]
    [InlineData(BangChuoi, "CK_AddrNormInputTexts_KhongRong")]
    public async Task TC17_moi_bang_co_dung_tap_CHECK(string bang, string tapTen)
    {
        var co = await CotAsync(
            "select c.conname::text from pg_constraint c join pg_class t on t.oid = c.conrelid " +
            $"where c.contype = 'c' and t.relname = '{bang}'");

        Assert.Equal(tapTen.Split(',').Order(StringComparer.Ordinal), co.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task TC17_bat_lai_dong_da_tat_bi_CHECK_chan()
    {
        var lo = await LoMoiAsync();
        var dong = DongAnhXa(lo, MaNguon());
        dong["IsActive"] = "false";
        dong["SupersededByImportId"] = lo;
        await ChenAsync(BangAnhXa, dong);

        await BiChanAsync(
            PostgresErrorCodes.CheckViolation,
            "CK_AddrUnitMappings_IsActiveSupersededBy",
            () => ChayAsync($"update \"{BangAnhXa}\" set \"IsActive\" = true where \"Id\" = {dong["Id"]}"));
    }

    [Theory]
    [InlineData("FromSchemaVersion", "3")]
    [InlineData("ToSchemaVersion", "0")]
    public async Task TC17_SchemaVersion_ngoai_1_2_bi_CHECK_chan(string cot, string giaTri)
    {
        var dong = DongAnhXa(await LoMoiAsync(), MaNguon());
        dong[cot] = giaTri;

        await BiChanAsync(
            PostgresErrorCodes.CheckViolation,
            "CK_AddrUnitMappings_SchemaVersion",
            () => ChenAsync(BangAnhXa, dong));
    }

    // Mỗi hàng: một dòng hợp lệ bị sửa ĐÚNG phần vi phạm ⇒ đúng CHECK đó nổ (định nghĩa, không chỉ tên).

    [Theory]
    [InlineData("CK_AddrUnitMappingImports_SourceHashHex", "SourceHash", "'ABC'")]
    [InlineData("CK_AddrUnitMappingImports_Outcome", "Outcome", "3")]
    [InlineData("CK_AddrUnitMappingImports_SoDem", "SoDongThem", "-1")]
    public async Task TC17_CHECK_lo_nap_chan_gia_tri_sai(string rangBuoc, string cot, string giaTri)
    {
        var lo = DongLo();
        lo[cot] = giaTri;

        await BiChanAsync(PostgresErrorCodes.CheckViolation, rangBuoc, () => ChenAsync(BangLo, lo));
    }

    [Theory]
    [InlineData("CK_AddrUnitMappings_Level", "ToLevel=3")]
    [InlineData("CK_AddrUnitMappings_FromCode", "FromCode='123'")]
    [InlineData("CK_AddrUnitMappings_ToCode", "ToCode='12'")]
    [InlineData("CK_AddrUnitMappings_MappingKind", "MappingKind=3")]
    [InlineData("CK_AddrUnitMappings_CoverageNote", "MappingKind=1")]
    [InlineData("CK_AddrUnitMappings_IsActiveSupersededBy", "IsActive=false")]
    public async Task TC17_CHECK_dong_anh_xa_chan_gia_tri_sai(string rangBuoc, string ghiDe)
    {
        var dong = DongAnhXa(await LoMoiAsync(), MaNguon());
        var phan = ghiDe.Split('=', 2);
        dong[phan[0]] = phan[1];

        // `ToLevel = 3` làm `ToCode` cũng sai ⇒ PostgreSQL xét CHECK theo thứ tự tên: `Level` đứng trước `ToCode`.
        await BiChanAsync(PostgresErrorCodes.CheckViolation, rangBuoc, () => ChenAsync(BangAnhXa, dong));
    }

    [Theory]
    [InlineData("CK_AddrNormalizationLedger_Outcome", "Outcome=4")]
    [InlineData("CK_AddrNormalizationLedger_Method", "Method=6")]
    [InlineData("CK_AddrNormalizationLedger_ReasonCode", "ReasonCode=0")]
    [InlineData("CK_AddrNormalizationLedger_SchemaVersion", "ToSchemaVersion=3")]
    [InlineData("CK_AddrNormalizationLedger_SourceLedgerId", "ReviewLedgerId='11111111-1111-1111-1111-111111111111'")]
    [InlineData("CK_AddrNormalizationLedger_SourceLedgerId", "SourceLedgerId='11111111-1111-1111-1111-111111111111'")]
    [InlineData("CK_AddrNormalizationLedger_InputHashHex", "InputHash='XYZ'")]
    [InlineData("CK_AddrNormalizationLedger_RejectNote", "Method=4")]
    // `D-556`/TC-02: có mã mà phiên bản cùng vế NULL ⇒ đúng CHECK đó nổ (nhiều cột ghi đè, ngăn bằng `;`).
    // Vế To* chỉ có ToProvinceCode + ToWardCode (bảng không có ToDistrictCode).
    [InlineData("CK_AddrNormalizationLedger_FromCodeHasSchemaVersion", "FromWardCode='00004';FromSchemaVersion=null")]
    [InlineData("CK_AddrNormalizationLedger_FromCodeHasSchemaVersion", "FromProvinceCode='01';FromSchemaVersion=null")]
    [InlineData("CK_AddrNormalizationLedger_FromCodeHasSchemaVersion", "FromDistrictCode='001';FromSchemaVersion=null")]
    [InlineData("CK_AddrNormalizationLedger_FromCodeHasSchemaVersion",
        "Outcome=1;ReasonCode=5;SourceLedgerId='11111111-1111-1111-1111-111111111111';FromWardCode='00004';FromSchemaVersion=null")]
    [InlineData("CK_AddrNormalizationLedger_ToCodeHasSchemaVersion", "ToProvinceCode='01';ToSchemaVersion=null")]
    [InlineData("CK_AddrNormalizationLedger_ToCodeHasSchemaVersion", "ToWardCode='00004';ToSchemaVersion=null")]
    public async Task TC17_CHECK_so_cai_chan_gia_tri_sai(string rangBuoc, string ghiDe)
    {
        var dong = DongSo(KhoaMoi());

        foreach (var cap in ghiDe.Split(';'))
        {
            var phan = cap.Split('=', 2);
            dong[phan[0]] = phan[1];
        }

        await BiChanAsync(PostgresErrorCodes.CheckViolation, rangBuoc, () => ChenAsync(BangSo, dong));
    }

    [Theory]
    [InlineData("''", "null")]
    [InlineData("null", "'   '")]
    [InlineData("null", "null")]
    public async Task TC17_CHECK_chuoi_tu_do_khong_nhan_dong_rong(string rawText, string streetLine)
    {
        var dong = DongChuoi(Chuoi(Guid.NewGuid()));
        dong["RawText"] = rawText;
        dong["StreetLine"] = streetLine;

        await BiChanAsync(
            PostgresErrorCodes.CheckViolation,
            "CK_AddrNormInputTexts_KhongRong",
            () => ChenAsync(BangChuoi, dong));
    }
}
