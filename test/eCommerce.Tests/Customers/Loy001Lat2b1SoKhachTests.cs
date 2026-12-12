using System.Reflection;
using eCommerce.Customers;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp;

namespace eCommerce.Tests.Customers;

/// <summary>
/// `LOY-001` lát `2b-1` (`N224`) — phía `Customers` của `LOY-001-arch` §3.3 (additive, `D-490` (3)).
///
/// 🎯 Hai thay đổi được khoá ở đây:
/// <list type="number">
///   <item>**A.** `ICustomerLedger.DaoBanHangCoKetQuaAsync` / `GhiNhanTraHangCoKetQuaAsync` trả
///     <see cref="KetQuaDaoSoKhach"/> = số **THỰC SỰ** đã đảo (kẹp ở `0` ⇒ nhỏ hơn yêu cầu), `null` ⇔ khách vãng lai;
///     hai method `bool` cũ **giữ nguyên hành vi** (gọi method mới rồi `!= null`) — `BR-003`/`BR-009`/`BR-010`/`BR-017`.</item>
///   <item>**B.** `ICustomerDirectory` (qua `CustomerDtoTuEntity.Tu` → `Chep`) trả đúng `Points` + các trường WP-07
///     (trước đây luôn `0`/mặc định ⇒ `GET balance` và đối soát sai) — `BR-003`/`BR-005` (số dư một nguồn).</item>
/// </list>
/// 📌 Dựng bằng `new` + `RepoGia` in-memory (khuôn `D-229`), **không** host ABP, **không** DB. Khách dựng qua **đường ghi thật**
/// của domain (`GhiNhanMuaHang`, `DatPhanKhach`) — không `set` ngầm.
/// </summary>
public class Loy001Lat2b1SoKhachTests
{
    private static readonly Guid NhanVien = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid NguoiGioiThieu = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid CapId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly DateTime SinhNhat = new(1990, 5, 20, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>Khách đã có số dư: `diem` điểm, `tichLuy` tiền tích luỹ, `no` dư nợ (hạn mức `0` = không đặt).</summary>
    private static Customer KhachCoSoDu(decimal diem, decimal tichLuy, decimal no = 0m)
    {
        var k = new Customer(Guid.NewGuid(), "Nguyễn Văn A", "a@example.com", "0912345678");

        k.KichHoat();
        k.GhiNhanMuaHang(tichLuy, diemTich: diem, diemSuDung: 0m, noTang: no);

        return k;
    }

    private static (CustomerLedger Ledger, RepoGia<Customer> Khach, RepoGia<CustomerLevel> Cap) DungSo(params Customer[] khach)
    {
        var repoKhach = new RepoGia<Customer>();
        var repoCap = new RepoGia<CustomerLevel>();

        foreach (var k in khach)
        {
            repoKhach.Them(k);
        }

        return (new CustomerLedger(repoKhach, repoCap, NullLogger<CustomerLedger>.Instance), repoKhach, repoCap);
    }

    private static CustomerDirectory DungDirectory(params Customer[] khach)
    {
        var repo = new RepoGia<Customer>();

        foreach (var k in khach)
        {
            repo.Them(k);
        }

        return new CustomerDirectory(repo, NullLogger<CustomerDirectory>.Instance);
    }

    // ═══ 1. DIRECTORY (§3.3 B) ═══════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR003_Directory_TimTheoId_tra_DUNG_Points_AccumulatedAmount_DebtBalance()
    {
        // Điểm 25,50 · tích luỹ 1.234.500 · nợ 300.000 — số lẻ để bắt lỗi làm tròn/đổi trường.
        var khach = KhachCoSoDu(diem: 25.5m, tichLuy: 1_234_500m, no: 300_000m);
        var directory = DungDirectory(khach);

        var dto = await directory.TimTheoIdAsync(khach.Id);

        Assert.NotNull(dto);
        Assert.Equal(25.5m, dto!.Points);
        Assert.Equal(1_234_500m, dto.AccumulatedAmount);
        Assert.Equal(300_000m, dto.DebtBalance);
    }

    [Fact]
    public async Task BR003_Directory_TimTheoTaiKhoan_cung_tra_so_du_nhu_TimTheoId()
    {
        // Hai đường đọc của cổng phải dùng cùng một hàm chép (một chỗ chuyển entity → DTO).
        var khach = KhachCoSoDu(diem: 7m, tichLuy: 50_000m);
        var taiKhoan = Guid.NewGuid();
        typeof(Customer).GetProperty(nameof(Customer.IdentityUserId))!.SetValue(khach, taiKhoan);
        var directory = DungDirectory(khach);

        var dto = await directory.TimTheoTaiKhoanAsync(taiKhoan);

        Assert.NotNull(dto);
        Assert.Equal(khach.Id, dto!.Id);
        Assert.Equal(7m, dto.Points);
        Assert.Equal(50_000m, dto.AccumulatedAmount);
        Assert.False(dto.LaKhachVangLai);
    }

    [Fact]
    public async Task BR003_Directory_tra_cac_truong_WP07_khac_va_LevelName_la_null()
    {
        var khach = KhachCoSoDu(diem: 10m, tichLuy: 200_000m, no: 80_000m);
        // Hạn mức 50.000 < nợ 80.000 ⇒ VuotHanMucNo. 📌 DatPhanKhach đặt LevelId = CapId.
        khach.DatPhanKhach(CustomerType.Wholesale, CapId, hanMucNo: 50_000m, nhanVienBan: NhanVien,
            nguoiGioiThieu: NguoiGioiThieu, maSoThue: "0123456789", sinhNhat: SinhNhat);
        var directory = DungDirectory(khach);

        var dto = await directory.TimTheoIdAsync(khach.Id);

        Assert.NotNull(dto);
        Assert.Equal("Wholesale", dto!.Type);
        Assert.Equal(CapId, dto.LevelId);
        Assert.Null(dto.LevelName); // đường directory không tra bảng cấp (arch §3.3 B)
        Assert.Equal(50_000m, dto.DebtLimit);
        Assert.True(dto.VuotHanMucNo);
        Assert.Equal(NhanVien, dto.SaleStaffId);
        Assert.Equal(NguoiGioiThieu, dto.ReferrerId);
        Assert.Equal("0123456789", dto.TaxCode);
        Assert.Equal(SinhNhat, dto.Birthday);
    }

    [Fact]
    public async Task BR003_Directory_khach_khong_ton_tai_tra_null()
    {
        var directory = DungDirectory();

        Assert.Null(await directory.TimTheoIdAsync(Guid.NewGuid()));
    }

    // ═══ 2. HỒI QUY: một chỗ chép entity → DTO (Chep) — cùng kết quả cho directory và app service ══

    private static MethodInfo Chep() =>
        typeof(CustomerDirectory).Assembly.GetType("eCommerce.Customers.CustomerDtoTuEntity", throwOnError: true)!
            .GetMethod("Chep", BindingFlags.Static | BindingFlags.NonPublic)!;

    [Fact]
    public async Task BR003_Chep_voi_caps_gan_LevelName__va_moi_truong_con_lai_GIONG_duong_directory()
    {
        // 📌 `CustomerAppService.GetChiTietAsync`/`ToDto` gọi `Chep(khach, dto[, caps])` — đây là chỗ chép DUY NHẤT;
        // dựng cả app service cần host (Clock/AsyncExecuter) nên khoá hợp đồng ở hàm chép (reflection, internal).
        var khach = KhachCoSoDu(diem: 12.25m, tichLuy: 640_000m, no: 20_000m);
        khach.DatPhanKhach(CustomerType.Retail, CapId, 0m, NhanVien, NguoiGioiThieu, "0123456789-001", SinhNhat);
        var cap = new CustomerLevel(CapId, "VIP", "Khách VIP", 500_000m, 5m);
        var caps = new Dictionary<Guid, CustomerLevel> { [CapId] = cap };

        var dtoApp = new CustomerDto();
        Chep().Invoke(null, [khach, dtoApp, caps]);

        var dtoDir = await DungDirectory(khach).TimTheoIdAsync(khach.Id);

        Assert.Equal("Khách VIP", dtoApp.LevelName);
        Assert.NotNull(dtoDir);
        Assert.Null(dtoDir!.LevelName);

        // Mọi trường còn lại phải TRÙNG nhau giữa hai đường.
        Assert.Equal(dtoApp.Id, dtoDir.Id);
        Assert.Equal(dtoApp.Points, dtoDir.Points);
        Assert.Equal(dtoApp.AccumulatedAmount, dtoDir.AccumulatedAmount);
        Assert.Equal(dtoApp.DebtLimit, dtoDir.DebtLimit);
        Assert.Equal(dtoApp.DebtBalance, dtoDir.DebtBalance);
        Assert.Equal(dtoApp.VuotHanMucNo, dtoDir.VuotHanMucNo);
        Assert.Equal(dtoApp.Type, dtoDir.Type);
        Assert.Equal(dtoApp.LevelId, dtoDir.LevelId);
        Assert.Equal(dtoApp.SaleStaffId, dtoDir.SaleStaffId);
        Assert.Equal(dtoApp.ReferrerId, dtoDir.ReferrerId);
        Assert.Equal(dtoApp.TaxCode, dtoDir.TaxCode);
        Assert.Equal(dtoApp.Birthday, dtoDir.Birthday);
        Assert.Equal(dtoApp.Status, dtoDir.Status);
        Assert.Equal(dtoApp.DungDuoc, dtoDir.DungDuoc);
        Assert.Equal(dtoApp.LaKhachVangLai, dtoDir.LaKhachVangLai);
    }

    [Fact]
    public void BR003_Chep_voi_caps_khong_chua_cap__LevelName_null_khong_nem()
    {
        var khach = KhachCoSoDu(diem: 1m, tichLuy: 10_000m);
        khach.XepCap(CapId);

        var dto = new CustomerDto();
        Chep().Invoke(null, [khach, dto, new Dictionary<Guid, CustomerLevel>()]);

        Assert.Equal(CapId, dto.LevelId);
        Assert.Null(dto.LevelName);
    }

    // ═══ 3. LEDGER CoKetQua — đảo bán ═══════════════════════════════════════════════════════════

    [Fact]
    public async Task BR003_DaoBanHangCoKetQua_vang_lai_tra_null_va_khong_ghi_gi()
    {
        var (ledger, repo, _) = DungSo();

        var kq = await ledger.DaoBanHangCoKetQuaAsync(null, 100_000m, 10m, 0m, 0m, "TEST");

        Assert.Null(kq);
        Assert.Equal(0, repo.SoLanSua);
    }

    [Fact]
    public async Task BR010_DaoBanHangCoKetQua_dao_du__DiemDaDao_bang_diemTich_yeu_cau()
    {
        var khach = KhachCoSoDu(diem: 50m, tichLuy: 500_000m, no: 40_000m);
        var (ledger, repo, _) = DungSo(khach);

        var kq = await ledger.DaoBanHangCoKetQuaAsync(khach.Id, tienHang: 200_000m, diemTich: 20m,
            diemSuDung: 0m, noGiam: 15_000m, nguon: "TEST");

        Assert.NotNull(kq);
        Assert.Equal(20m, kq!.DiemDaDao);
        Assert.Equal(200_000m, kq.TienDaDao);
        Assert.Equal(15_000m, kq.NoDaGiam);
        // Số dư khách khớp với số đã đảo.
        Assert.Equal(30m, khach.Points);
        Assert.Equal(300_000m, khach.AccumulatedAmount);
        Assert.Equal(25_000m, khach.DebtBalance);
        Assert.Equal(1, repo.SoLanSua);
    }

    [Fact]
    public async Task BR010_BR017_DaoBanHangCoKetQua_KEP_VE_0__DiemDaDao_la_so_THUC_khong_phai_danh_nghia()
    {
        // Khách chỉ còn 8 điểm nhưng yêu cầu đảo 25 ⇒ kẹp ở 0 ⇒ số thực đã đảo = 8 (không phải 25).
        var khach = KhachCoSoDu(diem: 8m, tichLuy: 100_000m, no: 5_000m);
        var (ledger, _, _) = DungSo(khach);

        var kq = await ledger.DaoBanHangCoKetQuaAsync(khach.Id, tienHang: 300_000m, diemTich: 25m,
            diemSuDung: 0m, noGiam: 9_000m, nguon: "TEST");

        Assert.NotNull(kq);
        Assert.Equal(8m, kq!.DiemDaDao);        // thực, < 25 danh nghĩa
        Assert.Equal(100_000m, kq.TienDaDao);   // thực, < 300.000 danh nghĩa
        Assert.Equal(5_000m, kq.NoDaGiam);      // thực, < 9.000 danh nghĩa
        Assert.Equal(0m, khach.Points);         // không âm, không nợ điểm
        Assert.Equal(0m, khach.AccumulatedAmount);
        Assert.Equal(0m, khach.DebtBalance);
    }

    [Fact]
    public async Task BR010_DaoBanHangCoKetQua_khach_khong_ton_tai__NEM_KhongTimThayKhach()
    {
        var (ledger, _, _) = DungSo();

        var loi = await Assert.ThrowsAsync<BusinessException>(() =>
            ledger.DaoBanHangCoKetQuaAsync(Guid.NewGuid(), 1m, 1m, 0m, 0m, "TEST"));

        Assert.Equal(CustomerErrorCodes.KhongTimThayKhach, loi.Code);
    }

    // ═══ 4. LEDGER CoKetQua — trả hàng ══════════════════════════════════════════════════════════

    [Fact]
    public async Task BR003_GhiNhanTraHangCoKetQua_vang_lai_tra_null_va_khong_ghi_gi()
    {
        var (ledger, repo, _) = DungSo();

        var kq = await ledger.GhiNhanTraHangCoKetQuaAsync(null, 100_000m, 10m, 0m, "TEST");

        Assert.Null(kq);
        Assert.Equal(0, repo.SoLanSua);
    }

    [Fact]
    public async Task BR009_GhiNhanTraHangCoKetQua_tra_du__TienDaDao_DiemDaDao_NoDaGiam_bang_yeu_cau()
    {
        var khach = KhachCoSoDu(diem: 40m, tichLuy: 400_000m, no: 60_000m);
        var (ledger, _, _) = DungSo(khach);

        var kq = await ledger.GhiNhanTraHangCoKetQuaAsync(khach.Id, tienHangTra: 100_000m, diemThuHoi: 10m,
            noGiam: 20_000m, nguon: "TEST");

        Assert.NotNull(kq);
        Assert.Equal(10m, kq!.DiemDaDao);
        Assert.Equal(100_000m, kq.TienDaDao);
        Assert.Equal(20_000m, kq.NoDaGiam);
        Assert.Equal(30m, khach.Points);
        Assert.Equal(300_000m, khach.AccumulatedAmount);
        Assert.Equal(40_000m, khach.DebtBalance);
    }

    [Fact]
    public async Task BR010_BR017_GhiNhanTraHangCoKetQua_KEP_VE_0__DiemDaDao_TienDaDao_NoDaGiam_la_so_THUC()
    {
        // Điểm khách 6 < điểm thu hồi 25; tích luỹ 30.000 < tiền trả 100.000; nợ 2.000 < nợ giảm 3.000.
        var khach = KhachCoSoDu(diem: 6m, tichLuy: 30_000m, no: 2_000m);
        var (ledger, _, _) = DungSo(khach);

        var kq = await ledger.GhiNhanTraHangCoKetQuaAsync(khach.Id, tienHangTra: 100_000m, diemThuHoi: 25m,
            noGiam: 3_000m, nguon: "TEST");

        Assert.NotNull(kq);
        Assert.Equal(6m, kq!.DiemDaDao);        // thực, không phải 25
        Assert.Equal(30_000m, kq.TienDaDao);    // thực, không phải 100.000
        Assert.Equal(2_000m, kq.NoDaGiam);      // thực, không phải 3.000
        Assert.Equal(0m, khach.Points);
    }

    [Fact]
    public async Task BR010_GhiNhanTraHangCoKetQua_diem_da_het__DiemDaDao_bang_0_khong_nem()
    {
        // TC-13 phía Customers: số dư điểm 0, thu hồi 25 ⇒ DiemDaDao = 0 (Loyalty ghi Reversal 0 + Warning), KHÔNG ném.
        var khach = KhachCoSoDu(diem: 0m, tichLuy: 90_000m, no: 3_000m);
        var (ledger, _, _) = DungSo(khach);

        var kq = await ledger.GhiNhanTraHangCoKetQuaAsync(khach.Id, 90_000m, 25m, 3_000m, "TEST");

        Assert.NotNull(kq);
        Assert.Equal(0m, kq!.DiemDaDao);
        Assert.Equal(90_000m, kq.TienDaDao);
        Assert.Equal(3_000m, kq.NoDaGiam);
    }

    // ═══ 5. HAI METHOD `bool` CŨ — hành vi KHÔNG ĐỔI ════════════════════════════════════════════

    [Fact]
    public async Task BR003_DaoBanHangAsync_cu_vang_lai__false__khach_that__true_va_ghi_so_giong_method_moi()
    {
        var (ledgerVL, repoVL, _) = DungSo();
        Assert.False(await ledgerVL.DaoBanHangAsync(null, 100_000m, 10m, 0m, 0m, "TEST"));
        Assert.Equal(0, repoVL.SoLanSua);

        var khachCu = KhachCoSoDu(diem: 50m, tichLuy: 500_000m, no: 40_000m);
        var khachMoi = KhachCoSoDu(diem: 50m, tichLuy: 500_000m, no: 40_000m);
        var (ledger, _, _) = DungSo(khachCu, khachMoi);

        Assert.True(await ledger.DaoBanHangAsync(khachCu.Id, 200_000m, 20m, 3m, 15_000m, "TEST"));
        var kq = await ledger.DaoBanHangCoKetQuaAsync(khachMoi.Id, 200_000m, 20m, 3m, 15_000m, "TEST");

        Assert.NotNull(kq);
        // Hai đường cho CÙNG số dư sau cùng (method bool cũ chỉ là vỏ của method mới).
        Assert.Equal(khachMoi.Points, khachCu.Points);
        Assert.Equal(khachMoi.AccumulatedAmount, khachCu.AccumulatedAmount);
        Assert.Equal(khachMoi.DebtBalance, khachCu.DebtBalance);
        Assert.Equal(33m, khachCu.Points); // 50 − 20 + 3
    }

    [Fact]
    public async Task BR003_GhiNhanTraHangAsync_cu_vang_lai__false__khach_that__true_va_ghi_so_giong_method_moi()
    {
        var (ledgerVL, repoVL, _) = DungSo();
        Assert.False(await ledgerVL.GhiNhanTraHangAsync(null, 100_000m, 10m, 0m, "TEST"));
        Assert.Equal(0, repoVL.SoLanSua);

        var khachCu = KhachCoSoDu(diem: 40m, tichLuy: 400_000m, no: 60_000m);
        var khachMoi = KhachCoSoDu(diem: 40m, tichLuy: 400_000m, no: 60_000m);
        var (ledger, _, _) = DungSo(khachCu, khachMoi);

        Assert.True(await ledger.GhiNhanTraHangAsync(khachCu.Id, 100_000m, 10m, 20_000m, "TEST"));
        var kq = await ledger.GhiNhanTraHangCoKetQuaAsync(khachMoi.Id, 100_000m, 10m, 20_000m, "TEST");

        Assert.NotNull(kq);
        Assert.Equal(khachMoi.Points, khachCu.Points);
        Assert.Equal(khachMoi.AccumulatedAmount, khachCu.AccumulatedAmount);
        Assert.Equal(khachMoi.DebtBalance, khachCu.DebtBalance);
        Assert.Equal(30m, khachCu.Points);
    }

    [Fact]
    public async Task BR003_Hai_method_bool_cu_van_tra_true_khi_KEP_ve_0()
    {
        // `true` nghĩa là "đã ghi sổ", KHÔNG phải "đảo đủ": kẹp ở 0 vẫn `true` (hành vi cũ).
        var k1 = KhachCoSoDu(diem: 1m, tichLuy: 1_000m);
        var k2 = KhachCoSoDu(diem: 1m, tichLuy: 1_000m);
        var (ledger, _, _) = DungSo(k1, k2);

        Assert.True(await ledger.DaoBanHangAsync(k1.Id, 999_999m, 999m, 0m, 0m, "TEST"));
        Assert.True(await ledger.GhiNhanTraHangAsync(k2.Id, 999_999m, 999m, 0m, "TEST"));
        Assert.Equal(0m, k1.Points);
        Assert.Equal(0m, k2.Points);
    }

    [Fact]
    public async Task BR003_Hai_method_bool_cu_khach_khong_ton_tai__van_NEM()
    {
        var (ledger, _, _) = DungSo();

        await Assert.ThrowsAsync<BusinessException>(() => ledger.DaoBanHangAsync(Guid.NewGuid(), 1m, 1m, 0m, 0m, "T"));
        await Assert.ThrowsAsync<BusinessException>(() => ledger.GhiNhanTraHangAsync(Guid.NewGuid(), 1m, 1m, 0m, "T"));
    }
}
