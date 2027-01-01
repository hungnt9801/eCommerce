using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using eCommerce.Inventory;
using eCommerce.Inventory.Reporting;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003` lát `11` (`D-766` (3), `D-767` ⑥ (ii)(iii), ca (v)–(vii) của `REP-003-arch` §9.1) trên Host thật và PostgreSQL 17:
/// route danh sách kho, mã và tên kho trong tệp, cổng `IWarehouseNameLookup`, hai câu "không có dòng" khi có bộ lọc.
/// </summary>
public partial class Rep003XuatTepHttpTests
{
    private const string DanhSachKho = "/api/v1/reports/inventory-turnover/warehouses";
    private const string KhoCuaInventory = "/api/app/warehouse";
    private const string ChuaTongHop = "Kỳ này chưa được tổng hợp — xem Vận hành tổng hợp";
    private const string KhongKhop = "Không có dòng nào khớp bộ lọc";

    private sealed record Kho(Guid Id, string Ma, string Ten);

    /// <summary>Entity lấy `TenantId` lúc khởi tạo nên phải dựng bên trong phạm vi tenant.</summary>
    private async Task<Kho> TaoKhoAsync(string dauMa, Guid? tenant = null, bool ngung = false, bool xoa = false)
    {
        var duoi = Guid.NewGuid().ToString("N")[..8];
        Kho kho = null!;

        await TrongUowAsync(
            async sp =>
            {
                var repo = sp.GetRequiredService<IRepository<Warehouse, Guid>>();
                var moi = new Warehouse(Guid.NewGuid(), $"{dauMa}-{duoi}", $"Kho {dauMa} {duoi}", "Địa chỉ không được trả về");

                if (ngung)
                {
                    moi.NgungSuDung();
                }

                await repo.InsertAsync(moi, autoSave: true);
                kho = new Kho(moi.Id, moi.Code, moi.Name);
            },
            tenant);

        if (xoa)
        {
            await TrongUowAsync(sp => sp.GetRequiredService<IRepository<Warehouse, Guid>>().DeleteAsync(kho.Id), tenant);
            Assert.Equal(1L, await DemAsync("""select count(*) from "InvWarehouses" where "Id" = $1 and "IsDeleted" """, kho.Id));
        }

        return kho;
    }

    private async Task<long> DemAsync(string sql, Guid id)
    {
        await using var cmd = _fx.Ha.Nguon.CreateCommand(sql);
        cmd.Parameters.AddWithValue(id);

        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task<List<string>> MaKhoCuaHostTrongDbAsync()
    {
        await using var cmd = _fx.Ha.Nguon.CreateCommand(
            """select "Code" from "InvWarehouses" where "TenantId" is null and not "IsDeleted" """);
        await using var doc = await cmd.ExecuteReaderAsync();
        var ma = new List<string>();

        while (await doc.ReadAsync())
        {
            ma.Add(doc.GetString(0));
        }

        return ma.Order(StringComparer.Ordinal).ToList();
    }

    private Task GieoVongAsync(KyVongQuay ky, params (Guid Kho, string Sku)[] dong)
        => TrongUowAsync(sp => sp.GetRequiredService<ICongGhiVongQuay>().ChenAsync(dong
            .Select(x => new RptInventoryTurnover(
                Guid.NewGuid(), null, ky,
                new DongVongQuay(x.Kho, x.Sku, 7m, 5m, 6m, 7m, 13m, 10m, 0.5m, 62, MovementClass.Unclassified, 31),
                Guid.NewGuid()))
            .ToList()));

    private static object KyThang(int nam, int thang, Guid? kho = null, string? sku = null)
        => new { loaiKy = (int)LoaiKyVongQuay.Thang, ngay = $"{nam}-{thang:00}-10", warehouseId = kho, sku };

    // ═════════════════════════ (ii)(iii) route danh sách kho ═════════════════════════

    [Fact]
    public async Task D767_ii_danh_sach_kho_qua_HTTP__401__thieu_mot_quyen_403__du_hai_200_ma_khong_can_quyen_kho()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _fx.AnDanh().GetAsync(DanhSachKho)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await _fx.NguoiDungAsync(Xem)).GetAsync(DanhSachKho)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await _fx.NguoiDungAsync(XemTon)).GetAsync(DanhSachKho)).StatusCode);

        var du = await _fx.NguoiDungAsync(Xem, XemTon);
        Assert.Equal(HttpStatusCode.OK, (await du.GetAsync(DanhSachKho)).StatusCode);

        // Route của Inventory có thật (admin `200`), và người chỉ có quyền báo cáo bị chặn ở đó.
        Assert.Equal(HttpStatusCode.OK, (await (await _fx.AdminAsync()).GetAsync(KhoCuaInventory)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await du.GetAsync(KhoCuaInventory)).StatusCode);
    }

    [Fact]
    public async Task D767_iii_danh_sach_kho__co_kho_da_ngung__vang_kho_xoa_va_tenant_khac__xep_Ordinal__dung_ba_truong()
    {
        var dang = await TaoKhoAsync("L11-a");
        var ngung = await TaoKhoAsync("L11-Z", ngung: true);
        var daXoa = await TaoKhoAsync("L11-X", xoa: true);
        var tenantKhac = await TaoKhoAsync("L11-T", tenant: Guid.NewGuid());

        var phanHoi = await (await _fx.NguoiDungAsync(Xem, XemTon)).GetAsync(DanhSachKho);
        var chuoi = await phanHoi.Content.ReadAsStringAsync();
        Assert.True(phanHoi.StatusCode == HttpStatusCode.OK, $"HTTP {(int)phanHoi.StatusCode} {chuoi}");
        var ds = JsonDocument.Parse(chuoi).RootElement.EnumerateArray().ToList();

        Assert.All(ds, x => Assert.Equal(["code", "id", "name"], x.EnumerateObject().Select(t => t.Name).Order(StringComparer.Ordinal)));

        var theoId = ds.ToDictionary(x => x.GetProperty("id").GetGuid(), x => (x.GetProperty("code").GetString(), x.GetProperty("name").GetString()));
        Assert.Equal((dang.Ma, dang.Ten), theoId[dang.Id]);
        Assert.Equal((ngung.Ma, ngung.Ten), theoId[ngung.Id]);
        Assert.DoesNotContain(daXoa.Id, theoId.Keys);
        Assert.DoesNotContain(tenantKhac.Id, theoId.Keys);

        // Không thiếu, không thừa, và theo Ordinal (`Z` đứng trước `a`, khác collation của DB).
        Assert.Equal(await MaKhoCuaHostTrongDbAsync(), ds.Select(x => x.GetProperty("code").GetString()!));
    }

    // ═════════════════════════ (vii) cổng tên kho resolve từ Host ═════════════════════════

    [Fact]
    public async Task D767_vii_cong_ten_kho_tu_Host__dung_lop_cai__tenant_nao_thay_kho_tenant_do__kho_xoa_vang()
    {
        var tenant = Guid.NewGuid();
        var dang = await TaoKhoAsync("L11-host");
        var ngung = await TaoKhoAsync("L11-host-ngung", ngung: true);
        var daXoa = await TaoKhoAsync("L11-host-xoa", xoa: true);
        var cuaTenant = await TaoKhoAsync("L11-host-khac", tenant);
        Guid[] hoi = [dang.Id, ngung.Id, daXoa.Id, cuaTenant.Id, Guid.NewGuid(), dang.Id];

        await TrongUowAsync(async sp =>
        {
            var cong = sp.GetRequiredService<IWarehouseNameLookup>();
            Assert.IsType<WarehouseNameLookup>(cong);
            Assert.Equal(
                new[] { dang.Id, ngung.Id }.Order(),
                (await cong.GetByIdsAsync(hoi)).Select(x => x.Id).Order());
            Assert.DoesNotContain((await cong.GetAllAsync()).Select(x => x.Id), x => x == cuaTenant.Id || x == daXoa.Id);
        });

        await TrongUowAsync(
            async sp =>
            {
                var cong = sp.GetRequiredService<IWarehouseNameLookup>();
                Assert.Equal([cuaTenant.Id], (await cong.GetByIdsAsync(hoi)).Select(x => x.Id));
                Assert.Equal([cuaTenant.Id], (await cong.GetAllAsync()).Select(x => x.Id));
            },
            tenant);
    }

    // ═════════════════════════ (v) tệp ═════════════════════════

    [Fact]
    public async Task D767_v_tep_ton_kho__ma_ten_kho_dang_dung_va_da_ngung__id_khong_co_trong_danh_muc_ghi_id()
    {
        var dang = await TaoKhoAsync("L11-tep");
        var ngung = await TaoKhoAsync("L11-tep-ngung", ngung: true);
        var tenantKhac = await TaoKhoAsync("L11-tep-khac", tenant: Guid.NewGuid());
        var la = Guid.NewGuid();
        await GieoVongAsync(
            new KyVongQuay(LoaiKyVongQuay.Thang, new(2025, 1, 1), new(2025, 1, 31)),
            (dang.Id, "L11-1"), (ngung.Id, "L11-2"), (la, "L11-3"), (tenantKhac.Id, "L11-4"));

        // Người xuất không có quyền kho nào.
        var client = await _fx.NguoiDungAsync(Xem, XemTon, Xuat);
        var tep = await DocTepAsync(await client.PostAsJsonAsync(TonKho, KyThang(2025, 1)));

        Assert.Equal(5, tep.Bang.Count);
        Assert.Equal(
            [(dang.Ma, dang.Ten), (ngung.Ma, ngung.Ten), (la.ToString(), "—"), (tenantKhac.Id.ToString(), "—")],
            tep.Bang.Take(4).Select(x => (x["Mã kho"].GiaTri, x["Tên kho"].GiaTri)));
        Assert.Equal("Tổng", tep.Bang[4]["Mã kho"].GiaTri);
        Assert.DoesNotContain(tep.MoiO, x => x == tenantKhac.Ma || x == tenantKhac.Ten);
    }

    /// <summary>Cổng nhận tối đa 1000 id một lần, nên tệp của shop nhiều kho hơn thế phải tra theo lô.</summary>
    [Fact]
    public async Task D767_v_tep_ton_kho_hon_1000_kho_van_xuat_duoc()
    {
        var that = await TaoKhoAsync("L11-lo");
        await GieoVongAsync(
            new KyVongQuay(LoaiKyVongQuay.Thang, new(2024, 12, 1), new(2024, 12, 31)),
            Enumerable.Range(0, 1001)
                .Select(i => (Guid.NewGuid(), $"L11-lo-{i:0000}"))
                .Append((that.Id, "L11-lo-9999"))
                .ToArray());

        var tep = await DocTepAsync(await (await _fx.AdminAsync()).PostAsJsonAsync(TonKho, KyThang(2024, 12)));

        Assert.Equal(1003, tep.Bang.Count);
        Assert.Equal((that.Ma, that.Ten), (tep.Bang[1001]["Mã kho"].GiaTri, tep.Bang[1001]["Tên kho"].GiaTri));
    }

    // ═════════════════════════ (vi) dòng bộ lọc và câu "không có dòng" ═════════════════════════

    [Fact]
    public async Task D767_vi_loc_theo_kho__ky_chua_ket_thuc_va_ky_khong_co_dong_khop__dong_bo_loc_van_co_ma_ten()
    {
        var kho = await TaoKhoAsync("L11-loc", ngung: true);
        await GieoVongAsync(
            new KyVongQuay(LoaiKyVongQuay.Thang, new(2024, 11, 1), new(2024, 11, 30)), (Guid.NewGuid(), "L11-kho-khac"));
        var client = await _fx.AdminAsync();
        var boLoc = $"Bộ lọc: kho = {kho.Ma} – {kho.Ten}";

        // Kỳ đã kết thúc, có số nhưng không dòng nào của kho này.
        var khongKhop = await DocTepAsync(await client.PostAsJsonAsync(TonKho, KyThang(2024, 11, kho.Id)));
        Assert.Empty(khongKhop.Bang);
        Assert.Contains(boLoc, khongKhop.MoiO);
        Assert.Contains(KhongKhop, khongKhop.MoiO);
        Assert.DoesNotContain(ChuaTongHop, khongKhop.MoiO);

        // Kỳ đang chạy: hôm nay theo giờ Việt Nam.
        var homNay = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var chuaKetThuc = await DocTepAsync(await client.PostAsJsonAsync(
            TonKho, new { loaiKy = (int)LoaiKyVongQuay.Thang, ngay = homNay.ToString("yyyy-MM-dd"), warehouseId = kho.Id }));
        Assert.Contains(chuaKetThuc.MoiO, x => x.StartsWith("Kỳ chưa kết thúc", StringComparison.Ordinal));
        Assert.Contains(boLoc, chuaKetThuc.MoiO);
    }

    [Fact]
    public async Task Tep_ton_kho__co_bo_loc_ma_ky_chua_tong_hop_thi_noi_chua_tong_hop__ky_co_so_thi_noi_khong_khop()
    {
        await GieoVongAsync(
            new KyVongQuay(LoaiKyVongQuay.Thang, new(2024, 10, 1), new(2024, 10, 31)), (Guid.NewGuid(), "L11-co-so"));
        var client = await _fx.AdminAsync();

        var chua = await DocTepAsync(await client.PostAsJsonAsync(TonKho, KyThang(2024, 9, sku: "L11-co-so")));
        var co = await DocTepAsync(await client.PostAsJsonAsync(TonKho, KyThang(2024, 10, sku: "L11-khong-co")));

        Assert.Contains(ChuaTongHop, chua.MoiO);
        Assert.DoesNotContain(KhongKhop, chua.MoiO);
        Assert.Contains(KhongKhop, co.MoiO);
        Assert.DoesNotContain(ChuaTongHop, co.MoiO);
    }

    [Fact]
    public async Task Tep_kenh__co_bo_loc_ma_khoang_chua_tong_hop_thi_noi_chua_tong_hop__khoang_co_so_thi_noi_khong_khop()
    {
        await GieoOAsync(null, O(null, new(2024, 10, 1), "web", 1000m, 0m, 1m, Guid.NewGuid()));
        var client = await _fx.AdminAsync();

        var chua = await DocTepAsync(await client.PostAsJsonAsync(
            Kenh, new { tuNgay = "2024-09-01", denNgay = "2024-09-30", channelCode = "web" }));
        var co = await DocTepAsync(await client.PostAsJsonAsync(
            Kenh, new { tuNgay = "2024-10-01", denNgay = "2024-10-31", channelCode = "kenh-khong-co" }));

        Assert.Contains(ChuaTongHop, chua.MoiO);
        Assert.DoesNotContain(KhongKhop, chua.MoiO);
        Assert.Empty(co.Bang);
        Assert.Contains(KhongKhop, co.MoiO);
        Assert.DoesNotContain(ChuaTongHop, co.MoiO);
    }
}
