using System.Reflection;
using eCommerce.Address;
using eCommerce.Tests.AddressSync.HaTang;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp;

namespace eCommerce.Tests.AddressNormalization;

/// <summary>
/// `ADDR-003` lát **S5** (unit) — TC-15 trên `AddressReviewService` với repo/UoW/bus giả, guard số nhà (`D-469`) và
/// các hàng rào reflection `D-468`/`D-470`/`D-471`/`D-475`. Đường tạo `Address` mới cần PostgreSQL ⇒ nguồn ở đây
/// luôn là địa chỉ thô.
/// </summary>
public partial class AddressNormalizerTests
{
    private static AddressReviewService DungReview(
        BoChuanHoa bo, RepoDiaChiGia<eCommerce.Address.Address>? diaChi = null)
        => new(
            bo.SoCai, bo.Chuoi, bo.AnhXa, bo.DonVi, diaChi ?? bo.DiaChi, bo.Directory, bo.Uow, bo.Bus, new TenantDiaChiGia(),
            bo.NguoiDung, new DongHoDiaChiGia(new DateTime(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc)), new GuidGia(),
            NullLogger<AddressReviewService>.Instance);

    private static async Task<(BoChuanHoa Bo, AddressReviewService Review, Guid ReviewId)> MoReviewAsync()
    {
        var bo = new BoChuanHoa();
        var lo = Guid.NewGuid();
        bo.Map(DuLieu.Xa("00001", "20001", lo: lo), DuLieu.Xa("00001", "20002", lo: lo));
        await bo.Sut.NormalizeAsync(
            DauVao(bo.GieoDiaChiTho().Id, street: "5 Phố QA"), AddressNormalizationMode.CreateReview);

        return (bo, DungReview(bo), Assert.Single(bo.Dong).Id);
    }

    // ══ TC-15 — quyết lại review đã kết thúc ⇒ `0103` (BR-11; `D-96` (2), `D-474`) ══

    [Theory]
    [InlineData(true, "Confirmed")]
    [InlineData(false, "Rejected")]
    public async Task TC15_BR011_quyet_lai_review_da_ket_thuc_thi_0103_va_khong_them_dong(bool xacNhan, string tu)
    {
        var (bo, review, id) = await MoReviewAsync();
        var chon = new ConfirmAddressReviewDto(id, "20001", null);
        var tuChoi = new RejectAddressReviewDto { ReviewLedgerId = id, Reason = "không xác định được" };

        var lan1 = xacNhan ? await review.ConfirmAsync(chon) : await review.RejectAsync(tuChoi);

        Assert.Equal(tu, lan1.Status);
        var (soDong, soGhi, soEto) = (bo.Dong.Count, bo.SoLanGhi, bo.Bus.DaPhat.Count);
        Assert.Equal(2, soDong);

        var loi = new[]
        {
            await Assert.ThrowsAsync<BusinessException>(() => review.ConfirmAsync(chon)),
            await Assert.ThrowsAsync<BusinessException>(() => review.RejectAsync(tuChoi))
        };

        Assert.All(loi, ex =>
        {
            Assert.Equal(AddressErrorCodes.ChuyenTrangThaiKhongHopLe, ex.Code);
            Assert.Equal(tu, ex.Data["tu"]);
        });
        Assert.Equal((soDong, soGhi, soEto), (bo.Dong.Count, bo.SoLanGhi, bo.Bus.DaPhat.Count));
    }

    // ══ `D-469` — chuẩn hoá tại chỗ địa chỉ thô bắt buộc có số nhà ══

    [Fact]
    public async Task BR001_D469_nguon_tho_khong_streetLine_thi_0105_truoc_moi_ghi()
    {
        var bo = new BoChuanHoa();
        bo.Map(DuLieu.Xa("00001", "20001"));
        var nguon = bo.GieoDiaChiTho();
        var chuCu = nguon.DiaChiDayDu;

        var ex = await NemAsync(bo, DauVao(nguon.Id));

        Assert.Equal(AddressErrorCodes.ThieuNoiDung, ex.Code);
        Assert.Equal((TrangThaiDiaChi.ChuaChuanHoa, chuCu), (nguon.TrangThai, nguon.DiaChiDayDu));
        Assert.Equal(0, bo.SoLanGhi);
        Assert.Empty(bo.Bus.DaPhat);
    }

    // ══ `D-483` — hai trường chỉ-đọc trên DTO hàng đợi ══

    [Theory]
    [InlineData("tho", null, "ChuaChuanHoa", true)]
    [InlineData("tho", "5 Phố QA", "ChuaChuanHoa", false)]
    [InlineData("da-chuan-hoa", null, "DaChuanHoa", false)]
    [InlineData("khong-co", null, null, false)]
    public async Task D483_BR001_DTO_tra_trang_thai_nguon_va_co_bat_buoc_so_nha(
        string loaiNguon, string? street, string? trangThai, bool canNhap)
    {
        var bo = new BoChuanHoa();
        var lo = Guid.NewGuid();
        bo.Map(DuLieu.Xa("00001", "20001", lo: lo), DuLieu.Xa("00001", "20002", lo: lo));
        var source = Guid.NewGuid();

        var nguon = bo.GieoDiaChiTho(source);

        await bo.Sut.NormalizeAsync(DauVao(source, street: street), AddressNormalizationMode.CreateReview);

        if (loaiNguon == "da-chuan-hoa")
        {
            // Chuẩn hoá sau khi mở review, không số nhà: chỉ còn vế trạng thái giữ cờ `false`.
            nguon.ChuanHoa(
                AdministrativeSchemaVersion.HienHanh, "01", null, "20001", null, "P, T",
                new DateTime(2026, 12, 11, 8, 30, 0, DateTimeKind.Utc));
        }

        // `khong-co`: dịch vụ hàng đợi không đọc được địa chỉ nguồn (đã xoá / ngoài tenant).
        var review = DungReview(bo, loaiNguon == "khong-co" ? new() { UowManager = bo.Uow } : null);
        var id = Assert.Single(bo.Dong).Id;

        if (canNhap)
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(
                () => review.ConfirmAsync(new ConfirmAddressReviewDto(id, "20001", null)));
            Assert.Equal(AddressErrorCodes.ThieuNoiDung, loi.Code);
        }

        // `Reject` không đụng địa chỉ nguồn ⇒ DTO của nó là cách đọc ngắn nhất.
        var dto = await review.RejectAsync(new RejectAddressReviewDto { ReviewLedgerId = id, Reason = "qa" });

        Assert.Equal((trangThai, canNhap), (dto.TrangThaiDiaChiNguon, dto.CanNhapSoNhaDuong));
    }

    // ══ Hàng rào hợp đồng (`D-468`, `D-470`, `D-471`, `D-475`) ══

    [Fact]
    public void D471_D475_BR013_moi_method_public_co_quyen_rieng_va_method_ghi_la_virtual()
    {
        var quyen = new Dictionary<string, string>
        {
            ["NormalizeAsync"] = eCommerceConsts.Permissions.Addresses.NormalizationExecute,
            ["GetReviewQueueAsync"] = eCommerceConsts.Permissions.Addresses.NormalizationReview,
            ["GetCandidatesAsync"] = eCommerceConsts.Permissions.Addresses.NormalizationReview,
            ["GetReviewWardsAsync"] = eCommerceConsts.Permissions.Addresses.NormalizationReview,
            ["ConfirmAsync"] = eCommerceConsts.Permissions.Addresses.NormalizationReview,
            ["RejectAsync"] = eCommerceConsts.Permissions.Addresses.NormalizationReview,
            ["ImportUnitMappingsAsync"] = eCommerceConsts.Permissions.Addresses.UnitMappingImport,
            ["GetMappingsAsync"] = eCommerceConsts.Permissions.Addresses.MappingView,
            ["GetUnitMappingImportsAsync"] = eCommerceConsts.Permissions.Addresses.MappingView
        };
        var method = typeof(AddressNormalizationAppService)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName)
            .ToList();

        // Method public mới mà không khai ở đây ⇒ đỏ (không để lọt vào `[Authorize]` trần).
        Assert.Equal(quyen.Keys.Order(StringComparer.Ordinal), method.Select(m => m.Name).Order(StringComparer.Ordinal));
        Assert.All(
            typeof(IAddressNormalizationAppService).GetMethods(),
            m => Assert.Contains(m.Name, quyen.Keys));
        Assert.All(method, m =>
        {
            Assert.Equal(quyen[m.Name], Assert.Single(m.GetCustomAttributes<AuthorizeAttribute>()).Policy);

            if (!m.Name.StartsWith("Get", StringComparison.Ordinal))
            {
                Assert.True(m is { IsVirtual: true, IsFinal: false }, $"{m.Name} không virtual ⇒ không có audit log.");
            }
        });
        Assert.Null(Assert.Single(typeof(AddressNormalizationAppService).GetCustomAttributes<AuthorizeAttribute>())
            .Policy);
    }

    [Fact]
    public void D468_D470_DTO_ket_qua_khong_mang_rawText_va_dau_vao_khong_co_SchemaVersion()
    {
        Assert.DoesNotContain(
            typeof(AddressNormalizationResultDto).GetProperties(),
            p => p.Name.Contains("RawText", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(
            typeof(NormalizeAddressDto).GetProperties(),
            p => p.Name.EndsWith("SchemaVersion", StringComparison.OrdinalIgnoreCase));
    }
}
