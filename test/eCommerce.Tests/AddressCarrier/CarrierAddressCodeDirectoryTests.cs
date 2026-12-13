using System.Reflection;
using eCommerce.Address;
using eCommerce.Address.Carrier;
using eCommerce.Tests.AddressSync.HaTang;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.DependencyInjection;

namespace eCommerce.Tests.AddressCarrier;

/// <summary>
/// Test **cửa mã `D-110`** `ICarrierAddressCodeDirectory.ResolveCarrierAddressCodeByCodeAsync`
/// (`SHP-001-arch.md` §3.2/§7, lát `W20-2a`; `ADDR-002` v0.8 **TC-30** (a)–(f) và **TC-31**; **BR-009**, **BR-015**).
///
/// 🎯 Lỗi im lặng nguy hiểm nhất: **tra chéo phiên bản** (cùng mã xã `00001` là HAI đơn vị khác nhau ở V1/V2)
/// hoặc **không chuẩn hoá mã hãng** (`ghn` ≠ `GHN` ở truy vấn) hoặc **đọc danh mục host trong ngữ cảnh tenant**
/// (rỗng ⇒ lỗi giả `0001`). Dựng `CarrierAddressCodeDirectory` THẬT bằng `new` + repo in-memory (khuôn `D-229`),
/// KHÔNG host ABP, KHÔNG PostgreSQL — phần PG của TC-31 do tầng Integration (không thuộc lát này).
/// </summary>
public class CarrierAddressCodeDirectoryTests
{
    private const int V1 = 1;
    private const int V2 = 2;
    private const int Tinh = (int)AdministrativeLevel.Tinh;
    private const int Xa = (int)AdministrativeLevel.Xa;
    private const int QuanHuyen = (int)AdministrativeLevel.QuanHuyen;

    private static readonly DateTime TaiLuc = new(2026, 12, 13, 8, 0, 0, DateTimeKind.Utc);

    private static readonly Guid IdXaV1 = Guid.Parse("a1000000-0000-0000-0000-000000000001");
    private static readonly Guid IdXaV2 = Guid.Parse("a2000000-0000-0000-0000-000000000002");
    private static readonly Guid IdXaChiV2 = Guid.Parse("a2000000-0000-0000-0000-000000000003");
    private static readonly Guid TenantX = Guid.Parse("ccccccc0-0000-0000-0000-00000000000f");

    // ───────────────────────────── hạ tầng dựng ─────────────────────────────

    private static AdministrativeUnit Xa5(int phienBan, string ma, string ten, Guid id, bool hoatDong = true)
    {
        var pb = AdministrativeSchemaVersion.TheoSo(phienBan);
        var dv = AdministrativeUnit.TaoMoi(pb, AdministrativeLevel.Xa, ma, ten, parentCode: "01", tenantId: null, id: id);

        if (!hoatDong)
        {
            dv.Dong("Sáp nhập để test");
        }

        return dv;
    }

    private static CarrierAddressMapping AnhXa(
        Guid dich,
        string hang = "GHN",
        string ma = "GHN-W-001",
        CarrierMatchMethod cach = CarrierMatchMethod.ThuCong)
    {
        var m = CarrierAddressMapping.TaoMoi(hang, "WARD", ma, $"Tên {ma}", dich, cach, "api/test", TaiLuc);
        return m;
    }

    private sealed class Bo
    {
        public required RepoDiaChiGia<AdministrativeUnit> DonVi { get; init; }
        public required RepoDiaChiGia<CarrierAddressMapping> AnhXa { get; init; }
        public required TenantDiaChiCoChange Tenant { get; init; }
        public required CarrierAddressCodeDirectory Sut { get; init; }
        public required CarrierAddressResolver CuaGuid { get; init; }
    }

    private static Bo Dung(
        IEnumerable<AdministrativeUnit> donVi,
        IEnumerable<CarrierAddressMapping> anhXa,
        Guid? tenantHienTai = null,
        bool locTenant = false)
    {
        var repoDonVi = new RepoDiaChiGia<AdministrativeUnit>();
        var repoAnhXa = new RepoDiaChiGia<CarrierAddressMapping>();
        var tenant = new TenantDiaChiCoChange { Id = tenantHienTai };

        foreach (var u in donVi)
        {
            repoDonVi.Them(u);
        }

        foreach (var m in anhXa)
        {
            repoAnhXa.Them(m);
        }

        if (locTenant)
        {
            // Mô phỏng bộ lọc `IMultiTenant` của ABP: chỉ thấy dòng cùng `TenantId` với tenant HIỆN HÀNH.
            repoDonVi.BoLocNgamDinh = u => u.TenantId == tenant.Id;
            repoAnhXa.BoLocNgamDinh = m => m.TenantId == tenant.Id;
        }

        return new Bo
        {
            DonVi = repoDonVi,
            AnhXa = repoAnhXa,
            Tenant = tenant,
            Sut = new CarrierAddressCodeDirectory(repoDonVi, repoAnhXa, tenant),
            CuaGuid = new CarrierAddressResolver(repoAnhXa, repoDonVi)
        };
    }

    private static ResolveCarrierAddressCodeByCodeRequest Yc(
        string hang, int phienBan, int cap, string? ma)
        => new(hang, phienBan, cap, ma!);

    private static async Task<BusinessException> NemAsync(CarrierAddressCodeDirectory sut, ResolveCarrierAddressCodeByCodeRequest yc)
        => await Assert.ThrowsAsync<BusinessException>(() => sut.ResolveCarrierAddressCodeByCodeAsync(yc));

    /// <summary>Cùng mã xã `00001` ở V1 (đơn vị KHÁC) và V2; ánh xạ GHN chỉ trỏ đơn vị V2.</summary>
    private static Bo DungHaiPhienBan()
        => Dung(
            [
                Xa5(V1, "00001", "Phường Trúc Bạch (v1)", IdXaV1),
                Xa5(V2, "00001", "Phường Ba Đình (v2)", IdXaV2),
                Xa5(V2, "00002", "Phường Chỉ-V2", IdXaChiV2)
            ],
            [
                AnhXa(IdXaV2, ma: "GHN-W-V2"),
                AnhXa(IdXaChiV2, ma: "GHN-W-V2-B")
            ]);

    // ───────────────────────────── TC-30 (a): tra chéo phiên bản ─────────────────────────────

    [Fact]
    public async Task TC30a_BR009_cung_ma_xa_V1_va_V2_la_hai_don_vi_chi_V2_co_anh_xa_thi_V1_NEM_0501()
    {
        var bo = DungHaiPhienBan();

        var ex = await NemAsync(bo.Sut, Yc("GHN", V1, Xa, "00001"));

        // Tìm thấy đơn vị V1 (mã có ở V1) nhưng V1 KHÔNG có ánh xạ ⇒ 0501 của TraNguoc,
        // KHÔNG được "thử phiên bản kia" rồi trả mã của đơn vị V2.
        Assert.Equal(CarrierAddressErrorCodes.KhongTimThayMaHang, ex.Code);
        Assert.Equal(0, ex.Data["soAnhXa"]);
        Assert.Equal(IdXaV1, ex.Data["ourAdministrativeUnitId"]);
    }

    [Fact]
    public async Task TC30a_BR009_cung_ma_xa_goi_V2_thi_tra_dung_ma_hang_va_Id_don_vi_V2()
    {
        var bo = DungHaiPhienBan();

        var kq = await bo.Sut.ResolveCarrierAddressCodeByCodeAsync(Yc("GHN", V2, Xa, "00001"));

        Assert.Equal("GHN-W-V2", kq.Mapping.CarrierAddressCode);
        Assert.Equal(IdXaV2, kq.Unit.Id);
        Assert.Equal(IdXaV2, kq.Mapping.OurAdministrativeUnitId);
        Assert.Equal(V2, kq.Unit.SchemaVersion);
        Assert.Equal(Xa, kq.Unit.Level);
        Assert.Equal("00001", kq.Unit.Code);
        Assert.Equal("Phường Ba Đình (v2)", kq.Unit.Name);
    }

    [Fact]
    public async Task TC30a_BR009_ma_chi_co_o_V2_ma_goi_V1_thi_Address_0001_khong_thu_phien_ban_kia()
    {
        var bo = DungHaiPhienBan();

        // `00002` chỉ tồn tại ở V2 và CÓ ánh xạ V2 ⇒ gọi V1 phải là "không thấy đơn vị" (Address:0001),
        // KHÔNG được rơi sang V2 để trả mã.
        var ex = await NemAsync(bo.Sut, Yc("GHN", V1, Xa, "00002"));

        Assert.Equal(AddressErrorCodes.KhongTimThayDonVi, ex.Code);
        Assert.Equal(V1, ex.Data["schemaVersion"]);
    }

    // ───────────────────────────── TC-30 (b): mã không có trong danh mục ─────────────────────────────

    [Fact]
    public async Task TC30b_BR009_ma_khong_co_trong_danh_muc_thi_Address_0001()
    {
        var bo = DungHaiPhienBan();

        var ex = await NemAsync(bo.Sut, Yc("GHN", V2, Xa, "99999"));

        Assert.Equal(AddressErrorCodes.KhongTimThayDonVi, ex.Code);
    }

    [Fact]
    public async Task TC30b_BR009_cap_QuanHuyen_o_V2_cung_Address_0001_vi_V2_khong_co_cap_huyen()
    {
        var bo = DungHaiPhienBan();

        var ex = await NemAsync(bo.Sut, Yc("GHN", V2, QuanHuyen, "001"));

        Assert.Equal(AddressErrorCodes.KhongTimThayDonVi, ex.Code);
    }

    [Fact]
    public async Task TC30b_BR009_cung_ma_dung_nhung_SAI_cap_thi_Address_0001()
    {
        var bo = DungHaiPhienBan();

        // `01` là mã tỉnh hợp lệ định dạng nhưng không có đơn vị cấp tỉnh nào trong danh mục.
        var ex = await NemAsync(bo.Sut, Yc("GHN", V2, Tinh, "01"));

        Assert.Equal(AddressErrorCodes.KhongTimThayDonVi, ex.Code);
    }

    // ───────────────────────────── TC-30 (c): đơn vị đích đã đóng ─────────────────────────────

    [Fact]
    public async Task TC30c_BR009_don_vi_dich_da_dong_thi_NEM_0504()
    {
        var dong = Xa5(V2, "00009", "Xã đã sáp nhập", IdXaChiV2, hoatDong: false);
        var bo = Dung([dong], [AnhXa(IdXaChiV2, ma: "GHN-W-9")]);

        var ex = await NemAsync(bo.Sut, Yc("GHN", V2, Xa, "00009"));

        Assert.Equal(CarrierAddressErrorCodes.DonViDichDaDong, ex.Code);
        Assert.Equal("00009", ex.Data["ourCode"]);
    }

    // ───────────────────────────── TC-30 (d): đối xứng cửa mã ↔ cửa Guid ─────────────────────────────

    [Fact]
    public async Task TC30d_BR009_thanh_cong_cua_ma_va_cua_Guid_tra_record_BANG_NHAU()
    {
        var bo = DungHaiPhienBan();

        var quaMa = await bo.Sut.ResolveCarrierAddressCodeByCodeAsync(Yc("GHN", V2, Xa, "00001"));
        var quaGuid = await bo.CuaGuid.ResolveCarrierAddressCodeAsync(
            new ResolveCarrierAddressCodeRequest("GHN", IdXaV2));

        Assert.Equal(quaGuid, quaMa);
        Assert.Equal(quaGuid.Mapping, quaMa.Mapping);
        Assert.Equal(quaGuid.Unit, quaMa.Unit);
    }

    [Fact]
    public async Task TC30d_BR009_loi_0510_hai_DaXacMinh_cung_dich_cua_ma_va_cua_Guid_cung_Code_va_soAnhXa()
    {
        var bo = Dung(
            [Xa5(V2, "00001", "Phường A", IdXaV2)],
            [AnhXa(IdXaV2, ma: "GHN-1"), AnhXa(IdXaV2, ma: "GHN-2")]);

        var exMa = await NemAsync(bo.Sut, Yc("GHN", V2, Xa, "00001"));
        var exGuid = await Assert.ThrowsAsync<BusinessException>(
            () => bo.CuaGuid.ResolveCarrierAddressCodeAsync(new ResolveCarrierAddressCodeRequest("GHN", IdXaV2)));

        Assert.Equal(CarrierAddressErrorCodes.AnhXaNguocKhongDuyNhat, exMa.Code);
        DoiXung(exGuid, exMa);
        Assert.Equal(2, exMa.Data["soAnhXa"]);
    }

    [Theory]
    [InlineData(CarrierMatchMethod.TheoTen, false)]   // ChuaXacMinh
    [InlineData(CarrierMatchMethod.ThuCong, true)]    // NghiNgo (hạ sau khi xác minh)
    public async Task TC30d_BR009_loi_0502_ChuaXacMinh_va_NghiNgo_cua_ma_va_cua_Guid_cung_Code_va_soAnhXa(
        CarrierMatchMethod cach, bool nghiNgo)
    {
        var m = AnhXa(IdXaV2, ma: "GHN-X", cach: cach);

        if (nghiNgo)
        {
            m.DanhDauNghiNgo();
        }

        var bo = Dung([Xa5(V2, "00001", "Phường A", IdXaV2)], [m]);

        var exMa = await NemAsync(bo.Sut, Yc("GHN", V2, Xa, "00001"));
        var exGuid = await Assert.ThrowsAsync<BusinessException>(
            () => bo.CuaGuid.ResolveCarrierAddressCodeAsync(new ResolveCarrierAddressCodeRequest("GHN", IdXaV2)));

        Assert.Equal(CarrierAddressErrorCodes.MaChuaXacMinh, exMa.Code);
        DoiXung(exGuid, exMa);
        Assert.Equal(1, exMa.Data["soAnhXa"]);
    }

    [Fact]
    public async Task TC30d_BR009_loi_0504_don_vi_dong_cua_ma_va_cua_Guid_cung_Code_va_du_lieu()
    {
        var bo = Dung(
            [Xa5(V2, "00009", "Xã đã sáp nhập", IdXaV2, hoatDong: false)],
            [AnhXa(IdXaV2, ma: "GHN-W-9")]);

        var exMa = await NemAsync(bo.Sut, Yc("GHN", V2, Xa, "00009"));
        var exGuid = await Assert.ThrowsAsync<BusinessException>(
            () => bo.CuaGuid.ResolveCarrierAddressCodeAsync(new ResolveCarrierAddressCodeRequest("GHN", IdXaV2)));

        Assert.Equal(CarrierAddressErrorCodes.DonViDichDaDong, exMa.Code);
        DoiXung(exGuid, exMa);
        Assert.Equal(exGuid.Data["ourCode"], exMa.Data["ourCode"]);
    }

    [Fact]
    public async Task TC30d_BR009_loi_0501_khong_co_anh_xa_cho_don_vi_cua_ma_va_cua_Guid_cung_Code_va_soAnhXa()
    {
        // Đơn vị có thật, ánh xạ chỉ của hãng KHÁC ⇒ cùng hãng + cùng đích không có ứng viên.
        var bo = Dung(
            [Xa5(V2, "00001", "Phường A", IdXaV2)],
            [AnhXa(IdXaV2, hang: "GHTK", ma: "GHTK-1")]);

        var exMa = await NemAsync(bo.Sut, Yc("GHN", V2, Xa, "00001"));
        var exGuid = await Assert.ThrowsAsync<BusinessException>(
            () => bo.CuaGuid.ResolveCarrierAddressCodeAsync(new ResolveCarrierAddressCodeRequest("GHN", IdXaV2)));

        Assert.Equal(CarrierAddressErrorCodes.KhongTimThayMaHang, exMa.Code);
        DoiXung(exGuid, exMa);
        Assert.Equal(0, exMa.Data["soAnhXa"]);
    }

    /// <summary>Hai cửa phải cùng `Code` và cùng `Data["soAnhXa"]` (có/không có cùng nhau).</summary>
    private static void DoiXung(BusinessException cuaGuid, BusinessException cuaMa)
    {
        Assert.Equal(cuaGuid.Code, cuaMa.Code);
        Assert.Equal(cuaGuid.Data.Contains("soAnhXa"), cuaMa.Data.Contains("soAnhXa"));

        if (cuaGuid.Data.Contains("soAnhXa"))
        {
            Assert.Equal(cuaGuid.Data["soAnhXa"], cuaMa.Data["soAnhXa"]);
        }
    }

    // ───────────────────────────── TC-30 (e): ngữ cảnh tenant ─────────────────────────────

    [Fact]
    public async Task TC30e_BR009_tenant_X_doc_danh_muc_host_ngoai_Change_repo_rong_cua_ma_van_tra_duoc()
    {
        var bo = Dung(
            [Xa5(V2, "00001", "Phường Ba Đình (v2)", IdXaV2)],
            [AnhXa(IdXaV2, ma: "GHN-W-V2")],
            tenantHienTai: TenantX,
            locTenant: true);

        // Điều kiện tiên quyết của ca: dưới tenant X, repo thấy RỖNG (dữ liệu host TenantId = null).
        Assert.Empty(await bo.DonVi.GetListAsync(u => u.Code == "00001"));
        Assert.Empty(await bo.DonVi.GetListAsync());
        Assert.Empty(await bo.AnhXa.GetListAsync());

        var kq = await bo.Sut.ResolveCarrierAddressCodeByCodeAsync(Yc("GHN", V2, Xa, "00001"));

        Assert.Equal("GHN-W-V2", kq.Mapping.CarrierAddressCode);
        Assert.Equal(IdXaV2, kq.Unit.Id);
    }

    [Fact]
    public async Task TC30e_BR009_Change_dung_MOT_lan_voi_null_va_Id_tenant_duoc_khoi_phuc()
    {
        var bo = Dung(
            [Xa5(V2, "00001", "Phường Ba Đình (v2)", IdXaV2)],
            [AnhXa(IdXaV2, ma: "GHN-W-V2")],
            tenantHienTai: TenantX,
            locTenant: true);

        await bo.Sut.ResolveCarrierAddressCodeByCodeAsync(Yc("GHN", V2, Xa, "00001"));

        Assert.Equal([(Guid?)null], bo.Tenant.LichSuChange);
        Assert.Equal(TenantX, bo.Tenant.Id);
    }

    [Fact]
    public async Task TC30e_BR009_Id_tenant_duoc_khoi_phuc_ca_khi_NEM_loi_trong_Change()
    {
        var bo = Dung(
            [Xa5(V2, "00001", "Phường Ba Đình (v2)", IdXaV2)],
            [AnhXa(IdXaV2, ma: "GHN-W-V2")],
            tenantHienTai: TenantX,
            locTenant: true);

        // Mã không có trong danh mục ⇒ `TraTheoMa` NÉM 0001 BÊN TRONG khối Change(null).
        var ex = await NemAsync(bo.Sut, Yc("GHN", V2, Xa, "99999"));

        Assert.Equal(AddressErrorCodes.KhongTimThayDonVi, ex.Code);
        Assert.Equal([(Guid?)null], bo.Tenant.LichSuChange);
        Assert.Equal(TenantX, bo.Tenant.Id);
    }

    [Fact]
    public async Task TC30e_BR009_loi_truoc_khi_doc_repo_khong_goi_Change()
    {
        var bo = Dung([], [], tenantHienTai: TenantX, locTenant: true);

        // Sai SchemaVersion/Level/mã ⇒ NÉM trước khi đụng repo ⇒ không đổi ngữ cảnh tenant.
        await NemAsync(bo.Sut, Yc("GHN", 3, Xa, "00001"));
        await NemAsync(bo.Sut, Yc("GHN", V2, 99, "00001"));
        await NemAsync(bo.Sut, Yc("GHN", V2, Xa, "abc"));

        Assert.Empty(bo.Tenant.LichSuChange);
        Assert.Equal(TenantX, bo.Tenant.Id);
    }

    // ───────────────────────────── TC-30 (f): quét hình dạng hợp đồng ─────────────────────────────

    [Fact]
    public void TC30f_DiaChiSnapshotDto_chi_co_dung_mot_thuoc_tinh_Guid_la_AddressId()
    {
        var guid = typeof(DiaChiSnapshotDto)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(Guid) || p.PropertyType == typeof(Guid?))
            .Select(p => p.Name)
            .ToList();

        // 🔒 Snapshot KHÔNG được mang Guid đơn vị hành chính (D-110 (5)) — đó là lý do tồn tại cửa mã.
        Assert.Equal(["AddressId"], guid);
    }

    [Fact]
    public void TC30f_ICarrierAddressCodeDirectory_dung_1_method_Level_la_int()
    {
        var methods = typeof(ICarrierAddressCodeDirectory).GetMethods();

        var m = Assert.Single(methods);
        Assert.Equal(nameof(ICarrierAddressCodeDirectory.ResolveCarrierAddressCodeByCodeAsync), m.Name);

        var level = typeof(ResolveCarrierAddressCodeByCodeRequest).GetProperty(
            nameof(ResolveCarrierAddressCodeByCodeRequest.Level));
        Assert.NotNull(level);
        Assert.Equal(typeof(int), level!.PropertyType);

        Assert.Equal(typeof(int), typeof(ResolveCarrierAddressCodeByCodeRequest)
            .GetProperty(nameof(ResolveCarrierAddressCodeByCodeRequest.SchemaVersion))!.PropertyType);
    }

    [Fact]
    public void TC30f_cua_ma_la_noi_bo_khong_IApplicationService_khong_IRemoteService_va_hien_thuc_Transient()
    {
        // 0 endpoint HTTP: ABP chỉ sinh route cho IApplicationService/IRemoteService.
        Assert.False(typeof(IApplicationService).IsAssignableFrom(typeof(ICarrierAddressCodeDirectory)));
        Assert.False(typeof(IRemoteService).IsAssignableFrom(typeof(ICarrierAddressCodeDirectory)));
        Assert.False(typeof(IApplicationService).IsAssignableFrom(typeof(CarrierAddressCodeDirectory)));
        Assert.False(typeof(IRemoteService).IsAssignableFrom(typeof(CarrierAddressCodeDirectory)));

        Assert.True(typeof(ITransientDependency).IsAssignableFrom(typeof(CarrierAddressCodeDirectory)));
        Assert.True(typeof(ICarrierAddressCodeDirectory).IsAssignableFrom(typeof(CarrierAddressCodeDirectory)));
    }

    [Fact]
    public void TC30f_Contracts_KHONG_tham_chieu_assembly_Address_Domain()
    {
        var tenThamChieu = typeof(ICarrierAddressCodeDirectory).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToList();

        Assert.DoesNotContain("eCommerce.Address.Domain", tenThamChieu);

        // Và không có kiểu nào của hợp đồng mang enum/kiểu của Domain ở chữ ký công khai của cửa mã.
        var kieuDomain = typeof(AdministrativeUnit).Assembly;
        var kieuChuKy = typeof(ICarrierAddressCodeDirectory).GetMethods().Single()
            .GetParameters().Select(p => p.ParameterType)
            .Append(typeof(ResolveCarrierAddressCodeByCodeRequest))
            .SelectMany(t => t.GetProperties().Select(p => p.PropertyType))
            .Where(t => t.Assembly == kieuDomain);

        Assert.Empty(kieuChuKy);
    }

    [Fact]
    public void TC31_ICarrierAddressResolver_van_dung_1_method_D232()
    {
        Assert.Single(typeof(ICarrierAddressResolver).GetMethods());
    }

    // ───────────────────────────── TC-31: chuẩn hoá mã hãng ─────────────────────────────

    [Theory]
    [InlineData("ghn")]
    [InlineData("Ghn")]
    [InlineData("  ghn  ")]
    [InlineData("GHN")]
    public async Task TC31_BR009_ma_hang_moi_dang_chu_hoa_thuong_va_khoang_trang_deu_tra_duoc(string hang)
    {
        var bo = DungHaiPhienBan();   // ánh xạ lưu "GHN" (TaoMoi ToUpperInvariant)

        var kq = await bo.Sut.ResolveCarrierAddressCodeByCodeAsync(Yc(hang, V2, Xa, "00001"));

        Assert.Equal("GHN", kq.Mapping.CarrierCode);
        Assert.Equal("GHN-W-V2", kq.Mapping.CarrierAddressCode);
        Assert.Equal(IdXaV2, kq.Unit.Id);
    }

    [Fact]
    public async Task TC31_BR009_ma_hang_ghn_nhung_anh_xa_cua_GHTK_thi_0501()
    {
        var bo = Dung(
            [Xa5(V2, "00001", "Phường A", IdXaV2)],
            [AnhXa(IdXaV2, hang: "GHTK", ma: "GHTK-1")]);

        var ex = await NemAsync(bo.Sut, Yc("ghn", V2, Xa, "00001"));

        Assert.Equal(CarrierAddressErrorCodes.KhongTimThayMaHang, ex.Code);
        Assert.Equal(0, ex.Data["soAnhXa"]);
    }

    [Fact]
    public async Task TC31_BR009_ma_don_vi_co_khoang_trang_hai_dau_van_tra_duoc()
    {
        var bo = DungHaiPhienBan();

        var kq = await bo.Sut.ResolveCarrierAddressCodeByCodeAsync(Yc("GHN", V2, Xa, "  00001  "));

        Assert.Equal(IdXaV2, kq.Unit.Id);
    }

    // ───────────────────────────── biên đầu vào ─────────────────────────────

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(-1)]
    [InlineData(99)]
    public async Task BIEN_BR015_Level_ngoai_mien_thi_Address_0002(int level)
    {
        var bo = DungHaiPhienBan();

        var ex = await NemAsync(bo.Sut, Yc("GHN", V2, level, "00001"));

        Assert.Equal(AddressErrorCodes.MaKhongHopLe, ex.Code);
        Assert.Equal(level, ex.Data["level"]);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("abcde")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("0000a")]
    [InlineData("000001")]
    public async Task BIEN_BR015_ma_sai_dinh_dang_thi_Address_0002(string? ma)
    {
        var bo = DungHaiPhienBan();

        var ex = await NemAsync(bo.Sut, Yc("GHN", V2, Xa, ma));

        Assert.Equal(AddressErrorCodes.MaKhongHopLe, ex.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(-1)]
    public async Task BIEN_BR015_SchemaVersion_sai_thi_Address_0005(int phienBan)
    {
        var bo = DungHaiPhienBan();

        var ex = await NemAsync(bo.Sut, Yc("GHN", phienBan, Xa, "00001"));

        Assert.Equal(AddressErrorCodes.PhienBanKhongHopLe, ex.Code);
    }

    [Fact]
    public async Task BIEN_BR015_thu_tu_loi_phien_ban_truoc_cap_truoc_ma()
    {
        var bo = DungHaiPhienBan();

        // Cả ba đều sai ⇒ lỗi ĐẦU TIÊN theo thứ tự D-110: SchemaVersion (0005).
        var e1 = await NemAsync(bo.Sut, Yc("GHN", 3, 99, "abc"));
        Assert.Equal(AddressErrorCodes.PhienBanKhongHopLe, e1.Code);

        // Phiên bản đúng, cấp + mã đều sai ⇒ cấp (0002), cùng mã nhưng phân biệt bằng Data["level"].
        var e2 = await NemAsync(bo.Sut, Yc("GHN", V2, 99, "abc"));
        Assert.Equal(AddressErrorCodes.MaKhongHopLe, e2.Code);
        Assert.True(e2.Data.Contains("level"));
        Assert.True(e2.Data.Contains("lyDo"));

        // Mã hãng rỗng đứng TRƯỚC mọi kiểm khác (0505) — kể cả khi phiên bản sai.
        var e3 = await NemAsync(bo.Sut, Yc("", 3, 99, "abc"));
        Assert.Equal(CarrierAddressErrorCodes.ThieuThongTinBatBuoc, e3.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BIEN_BR009_ma_hang_null_hoac_rong_thi_0505(string? hang)
    {
        var bo = DungHaiPhienBan();

        var ex = await NemAsync(bo.Sut, Yc(hang!, V2, Xa, "00001"));

        Assert.Equal(CarrierAddressErrorCodes.ThieuThongTinBatBuoc, ex.Code);
    }

    [Fact]
    public async Task BIEN_request_null_thi_ArgumentNullException()
    {
        var bo = DungHaiPhienBan();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => bo.Sut.ResolveCarrierAddressCodeByCodeAsync(null!));
    }

    [Fact]
    public async Task BIEN_tra_cap_Tinh_V1_va_QuanHuyen_V1_thanh_cong_khi_co_anh_xa()
    {
        var tinh = AdministrativeUnit.TaoMoi(AdministrativeSchemaVersion.V1, AdministrativeLevel.Tinh, "01", "Hà Nội",
            id: Guid.Parse("a1000000-0000-0000-0000-0000000000aa"));
        var huyen = AdministrativeUnit.TaoMoi(AdministrativeSchemaVersion.V1, AdministrativeLevel.QuanHuyen, "001",
            "Quận Ba Đình", parentCode: "01", id: Guid.Parse("a1000000-0000-0000-0000-0000000000bb"));
        var bo = Dung(
            [tinh, huyen],
            [AnhXa(tinh.Id, ma: "GHN-P-01"), AnhXa(huyen.Id, ma: "GHN-D-001")]);

        var kqTinh = await bo.Sut.ResolveCarrierAddressCodeByCodeAsync(Yc("GHN", V1, Tinh, "01"));
        var kqHuyen = await bo.Sut.ResolveCarrierAddressCodeByCodeAsync(Yc("GHN", V1, QuanHuyen, "001"));

        Assert.Equal("GHN-P-01", kqTinh.Mapping.CarrierAddressCode);
        Assert.Equal(Tinh, kqTinh.Unit.Level);
        Assert.Equal("GHN-D-001", kqHuyen.Mapping.CarrierAddressCode);
        Assert.Equal(QuanHuyen, kqHuyen.Unit.Level);
    }
}
