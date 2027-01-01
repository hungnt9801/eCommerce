using eCommerce.Inventory;
using eCommerce.Inventory.Reporting;
using eCommerce.Reporting;
using eCommerce.Reporting.Channels;
using eCommerce.Reporting.Inventory;
using eCommerce.Tests.Reporting.HaTang;
using Volo.Abp.Linq;
using Xunit;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003` lát `11` (`D-766` (3), `D-767`), phần không cần CSDL: ca (v), (vii) của `REP-003-arch` §9.1 và hai câu "không có
/// dòng" khi có bộ lọc (`REP-003` §6.1). Bộ lọc tenant, xoá mềm, HTTP và đường đi qua app service:
/// `Rep003XuatTepHttpTests.Kho.cs`.
/// </summary>
public class Rep003Lat11Tests
{
    private const string ChuaTongHop = "Kỳ này chưa được tổng hợp — xem Vận hành tổng hợp";
    private const string KhongKhop = "Không có dòng nào khớp bộ lọc";

    private static readonly Guid KhoDang = Guid.Parse("11111111-0000-0000-0000-000000000001");
    private static readonly Guid KhoNgung = Guid.Parse("22222222-0000-0000-0000-000000000002");
    private static readonly Guid KhoLa = Guid.Parse("33333333-0000-0000-0000-000000000003");

    private static Dictionary<Guid, WarehouseNameDto> TenKho()
        => new()
        {
            [KhoDang] = new WarehouseNameDto { Id = KhoDang, Code = "HN-01", Name = "Kho Hà Nội" },
            [KhoNgung] = new WarehouseNameDto { Id = KhoNgung, Code = "CU-09", Name = "Kho cũ" }
        };

    private static InventoryTurnoverCostDto Dong(Guid kho, string sku)
        => new()
        {
            WarehouseId = kho,
            Sku = sku,
            OpeningQty = 7m,
            ClosingQty = 5m,
            AverageQty = 6m,
            CoveredDays = 31,
            MovementClass = MovementClass.Unclassified,
            CogsAmount = 13m,
            OpeningValueAmount = 13m,
            ClosingValueAmount = 13m
        };

    private static List<IReadOnlyList<object?>> TepTon(
        bool coGiaVon, ExportInventoryTurnoverInput? loc = null, bool kyCoSo = true, params InventoryTurnoverCostDto[] dong)
        => TepTonKho.Dung(
                new InventoryTurnoverPageDto { TuNgay = new(2025, 3, 1), DenNgay = new(2025, 3, 31) },
                loc ?? new ExportInventoryTurnoverInput(),
                dong.Select(x => ((InventoryTurnoverDto)x, Guid.NewGuid())).ToList(),
                coGiaVon,
                TenKho(),
                kyCoSo)
            .ToList();

    // ═════════════════════════ (v) tệp tồn kho ═════════════════════════

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void D767_v_ma_ten_kho_trong_tep__moi_dong_va_dong_Tong_dung_bang_so_o_tieu_de(bool coGiaVon)
    {
        var tep = TepTon(coGiaVon, dong: [Dong(KhoDang, "A"), Dong(KhoNgung, "B"), Dong(KhoLa, "C")]);
        var tieuDe = tep.Single(x => x.Contains("Ghi chú")).ToList();
        var bang = tep.Skip(tep.FindIndex(x => x.Contains("Ghi chú")) + 1).ToList();

        Assert.Equal(coGiaVon ? 15 : 12, tieuDe.Count);
        Assert.Equal(["Mã kho", "Tên kho", "SKU"], tieuDe.Take(3).Cast<string>());
        Assert.Equal(4, bang.Count);
        Assert.All(bang, x => Assert.Equal(tieuDe.Count, x.Count));

        Assert.Equal(["HN-01", "Kho Hà Nội", "A"], bang[0].Take(3).Cast<string>());
        Assert.Equal(["CU-09", "Kho cũ", "B"], bang[1].Take(3).Cast<string>());
        Assert.Equal([KhoLa.ToString(), "—", "C"], bang[2].Take(3).Cast<string>());

        Assert.Equal(["Tổng", null, null], bang[3].Take(3));
        Assert.Equal(21m, bang[3][tieuDe.IndexOf("Tồn đầu kỳ")]);
        Assert.StartsWith("Không cộng vòng quay", (string)bang[3][tieuDe.IndexOf("Ghi chú")]!, StringComparison.Ordinal);
        Assert.Null(bang[3][^1]);
    }

    [Fact]
    public void D767_vi_dong_bo_loc_ghi_ma_va_ten_kho__id_khong_tra_duoc_thi_ghi_id()
    {
        var biet = TepTon(false, new ExportInventoryTurnoverInput { WarehouseId = KhoNgung, Sku = " A " });
        var la = TepTon(false, new ExportInventoryTurnoverInput { WarehouseId = KhoLa });

        Assert.Contains(biet, x => x.Count > 0 && Equals(x[0], "Bộ lọc: kho = CU-09 – Kho cũ; SKU = A"));
        Assert.DoesNotContain(biet.SelectMany(x => x).OfType<string>(), x => x.Contains(KhoNgung.ToString(), StringComparison.Ordinal));
        Assert.Contains(la, x => x.Count > 0 && Equals(x[0], $"Bộ lọc: kho = {KhoLa}"));
    }

    // ═════════════════════════ hai câu "không có dòng" ═════════════════════════

    [Theory]
    [InlineData(false, false, ChuaTongHop)]
    [InlineData(false, true, ChuaTongHop)]
    [InlineData(true, false, KhongKhop)]
    [InlineData(true, true, KhongKhop)]
    public void Tep_ton_kho_khong_co_dong__cau_theo_ky_co_so_chu_khong_theo_bo_loc(bool kyCoSo, bool coLoc, string mongDoi)
    {
        var tep = TepTon(false, coLoc ? new ExportInventoryTurnoverInput { Sku = "A" } : null, kyCoSo);

        Assert.Equal([mongDoi], tep.SelectMany(x => x).OfType<string>().Where(x => x is ChuaTongHop or KhongKhop));
    }

    [Theory]
    [InlineData(false, false, ChuaTongHop)]
    [InlineData(false, true, ChuaTongHop)]
    [InlineData(true, false, KhongKhop)]
    [InlineData(true, true, KhongKhop)]
    public void Tep_kenh_khong_co_o__cau_theo_khoang_co_so_chu_khong_theo_bo_loc(bool kyCoSo, bool coLoc, string mongDoi)
    {
        var tep = TepHieuSuatKenh.Dung(
            new ChannelPerformanceSummaryDto { TuNgay = new(2025, 3, 1), DenNgay = new(2025, 3, 31) },
            new ExportChannelPerformanceInput { ChannelCode = coLoc ? "web" : null },
            [], tong: null, coLaiGop: false, gioLechUtc: 7, kyCoSo);

        Assert.Equal([mongDoi], tep.SelectMany(x => x).OfType<string>().Where(x => x is ChuaTongHop or KhongKhop));
    }

    // ═════════════════════════ (vii) cổng tên kho ═════════════════════════

    /// <summary>Không repo, không bộ thực thi: lời gọi nào chạm tới dữ liệu sẽ ném `NullReferenceException`.</summary>
    private static WarehouseNameLookup CongKhongCoDuLieu() => new(null!, null!);

    [Fact]
    public async Task D767_vii_null_hoac_qua_1000_id__ArgumentException_truoc_moi_truy_van__rong_thi_khong_truy_van()
    {
        var quaTran = Enumerable.Range(0, 1001).Select(_ => Guid.NewGuid()).ToList();

        await Assert.ThrowsAsync<ArgumentNullException>(() => CongKhongCoDuLieu().GetByIdsAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => CongKhongCoDuLieu().GetByIdsAsync(quaTran));
        Assert.Empty(await CongKhongCoDuLieu().GetByIdsAsync([]));
    }

    [Fact]
    public async Task D767_iii_cong_ten_kho_gom_kho_da_ngung__xep_Ordinal__dung_1000_id_van_nhan()
    {
        var repo = new RepoBaoCaoGia<Warehouse>();
        var dang = new Warehouse(Guid.NewGuid(), "a-01", "Kho đang dùng", "1 Phố Huế");
        var ngung = new Warehouse(Guid.NewGuid(), "Z-01", "Kho đã ngừng");
        ngung.NgungSuDung();
        repo.Them(dang);
        repo.Them(ngung);
        var cong = new WarehouseNameLookup(repo, new AsyncQueryableExecuter([]));

        var tatCa = await cong.GetAllAsync();
        var theoId = await cong.GetByIdsAsync([dang.Id, ngung.Id, .. Enumerable.Range(0, 998).Select(_ => Guid.NewGuid())]);

        foreach (var ds in new[] { tatCa, theoId })
        {
            Assert.Equal(
                [(ngung.Id, "Z-01", "Kho đã ngừng"), (dang.Id, "a-01", "Kho đang dùng")],
                ds.Select(x => (x.Id, x.Code, x.Name)));
        }
    }
}
