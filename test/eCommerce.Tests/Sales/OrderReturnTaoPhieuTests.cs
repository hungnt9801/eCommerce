using System.Data.Common;
using System.Diagnostics.Metrics;
using System.Reflection;
using System.Text.RegularExpressions;
using eCommerce.Application.Contracts.Sales;
using eCommerce.Application.Sales;
using eCommerce.Kernel.Data;
using eCommerce.Kernel.Money;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging;
using eCommerce.Orders;
using eCommerce.Settings;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.Tests.Sales;

/// <summary>
/// `SAL-006` lát `W30-2b` — tạo phiếu trả đúng: công thức tiền (F18), guard đã giao/cửa sổ (F19), so nội dung khoá chống
/// trùng (F7), khoá giữ tới hết UoW (N3), thử lại khi trùng số (N7), người yêu cầu (N8), hai API cũ (N1).
/// Hàng rào DB thật nằm ở `eCommerce.IntegrationTests`.
/// </summary>
public class OrderReturnTaoPhieuTests
{
    private const string NgoaiCuaSo = "eCommerce:Return:0005";
    private static readonly Guid Ai = Guid.NewGuid();
    private static readonly Guid Kho = Guid.NewGuid();

    /// <summary>Phép kiểm kho của `Inventory` giả: kho dùng được. Ca kho hỏng là `TC59_*`.</summary>
    private static Task KhoDungDuoc(Guid khoId) => Task.CompletedTask;

    // ── TC-40: hàm thuần ─────────────────────────────────────────────────────────────────────────

    private static TienHoanDong Tinh(int r0, int q, decimal giam, decimal thue = 0m, int n = 3, decimal gia = 100_000m)
        => ReturnRefundCalculator.TinhDong(gia, n, r0, q, giam, thue, "VND");

    [Fact]
    public void TC40_i_ii_iii_giam_ca_dong_30000__tra_1_ra_90000__tra_3_ra_270000__luy_ke_khop()
    {
        Assert.Equal(90_000m, Tinh(0, 1, 30_000m).RefundAmount);
        Assert.Equal(270_000m, Tinh(0, 3, 30_000m).RefundAmount);
        Assert.Equal(270_000m, Tinh(0, 1, 30_000m).RefundAmount + Tinh(1, 2, 30_000m).RefundAmount);
    }

    [Fact]
    public void TC40_iv_vi_khong_chia_het__ba_lan_cong_lai_khop_tung_dong()
    {
        var ba = Enumerable.Range(0, 3).Select(r0 => Tinh(r0, 1, 10_000m, 10_000m)).ToList();

        Assert.Equal(290_000m, ba.Sum(x => x.TienHang));
        Assert.Equal(10_000m, ba.Sum(x => x.Thue));
        Assert.All(ba, x => Assert.Equal(decimal.Truncate(x.Thue), x.Thue));
    }

    [Fact]
    public void TC40_v_co_thue__tien_hang_va_thue_tach_rieng__hoan_gom_ca_thue()
    {
        var mot = Tinh(0, 1, 30_000m, 24_000m);

        Assert.Equal((90_000m, 8_000m, 98_000m), (mot.TienHang, mot.Thue, mot.RefundAmount));
        Assert.Equal(294_000m, Enumerable.Range(0, 3).Sum(r0 => Tinh(r0, 1, 30_000m, 24_000m).RefundAmount));
    }

    private static OrderLine Dong(string id, decimal gia, int soLuong = 1) => new(Guid.Parse(id), "SKU-" + id[..4], soLuong, gia);

    private const string Id1 = "00000001-0000-0000-0000-000000000000";
    private const string Id2 = "00000002-0000-0000-0000-000000000000";

    [Fact]
    public void TC40_viii_xii_phan_bo_cap_don__khong_phu_thuoc_thu_tu_dong_trong_bo_nho()
    {
        OrderLine[] dong = [Dong(Id1, 200_000m), Dong(Id2, 100_000m)];

        foreach (var ds in new[] { dong, dong.Reverse().ToArray() })
        {
            var pb = ReturnRefundCalculator.PhanBo(ds, 10_000m, 29_000m, "VND");

            Assert.Equal(new PhanBoCapDon(6_667m, 19_333m), pb[dong[0].Id]);
            Assert.Equal(new PhanBoCapDon(3_333m, 9_667m), pb[dong[1].Id]);
        }
    }

    /// <summary>Hai dòng bằng nhau, tổng lẻ: đồng dư phải rơi vào dòng có `Id` nhỏ, dù dòng nào đứng trước trong bộ nhớ.</summary>
    [Fact]
    public void TC40_xii_dong_du_roi_vao_Id_nho_hon__dao_thu_tu_van_vay()
    {
        OrderLine[] dong = [Dong(Id1, 50_000m), Dong(Id2, 50_000m)];

        foreach (var ds in new[] { dong, dong.Reverse().ToArray() })
        {
            var pb = ReturnRefundCalculator.PhanBo(ds, 1m, 0m, "VND");

            Assert.Equal((1m, 0m), (pb[dong[0].Id].Giam, pb[dong[1].Id].Giam));
        }
    }

    [Fact]
    public void TC40_ix_x_don_0_dong__co_thue_thi_NEM__khong_co_gi_thi_0()
    {
        OrderLine[] tang = [Dong(Id1, 0m)];

        Assert.Equal(MoneyErrorCodes.InvalidAllocationRatio,
            Assert.Throws<BusinessException>(() => ReturnRefundCalculator.PhanBo(tang, 0m, 5_000m, "VND")).Code);
        Assert.Equal(new PhanBoCapDon(0m, 0m), ReturnRefundCalculator.PhanBo(tang, 0m, 0m, "VND")[tang[0].Id]);
        // Không có dòng nào mà tổng ≠ 0: allocator trả `[]` im lặng ⇒ hàm này phải tự NÉM.
        Assert.Equal(SalesErrorCodes.PhieuTraKhongHopLe,
            Assert.Throws<BusinessException>(() => ReturnRefundCalculator.PhanBo([], 0m, 5_000m, "VND")).Code);
    }

    [Fact]
    public void TC40_xi_phan_bo_doi_so_voi_lan_truoc__NEM__ke_ca_phieu_cu_chua_ghi()
    {
        var nay = new PhanBoCapDon(6_667m, 19_333m);

        ReturnRefundCalculator.KiemPhanBoKhongDoi(nay, 6_667.0000m, 19_333m);       // khác scale, cùng giá trị

        foreach (var (g, t) in new (decimal?, decimal?)[] { (6_668m, 19_333m), (6_667m, 19_332m), (null, null) })
        {
            Assert.Equal(SalesErrorCodes.PhieuTraKhongHopLe,
                Assert.Throws<BusinessException>(() => ReturnRefundCalculator.KiemPhanBoKhongDoi(nay, g, t)).Code);
        }
    }

    [Theory]
    [InlineData(3, 0, 4)]
    [InlineData(3, 2, 2)]
    [InlineData(3, 0, 0)]
    [InlineData(3, -1, 1)]
    public void Tinh_dong__so_luong_khong_khop__NEM(int n, int r0, int q)
        => Assert.Equal(SalesErrorCodes.PhieuTraKhongHopLe,
            Assert.Throws<BusinessException>(() => Tinh(r0, q, 0m, n: n)).Code);

    /// <summary>TC-15 + bất biến của `D-138`: phân bổ giữ nguyên tổng; trả từng cái một cho tới hết khớp từng đồng.</summary>
    [Fact]
    public void TC15_10000_bo_ngau_nhien__tong_phan_bo_va_tong_hoan_khop_tung_dong()
    {
        var rng = new Random(299);

        for (var lan = 0; lan < 10_000; lan++)
        {
            var dong = Enumerable.Range(0, rng.Next(1, 6))
                .Select(_ => new OrderLine(Guid.NewGuid(), "S", rng.Next(1, 5), rng.Next(1, 500_000))).ToList();
            var tongHang = dong.Sum(x => x.LineTotal);
            var giam = (decimal)rng.NextInt64(0, (long)tongHang + 1);
            var thue = (decimal)rng.Next(0, 100_000);

            var pb = ReturnRefundCalculator.PhanBo(dong, giam, thue, "VND");
            Assert.Equal(giam, pb.Values.Sum(x => x.Giam));
            Assert.Equal(thue, pb.Values.Sum(x => x.Thue));

            var tung = dong.SelectMany(d => Enumerable.Range(0, d.Quantity).Select(r0 =>
                ReturnRefundCalculator.TinhDong(d.UnitPrice, d.Quantity, r0, 1, pb[d.Id].Giam, pb[d.Id].Thue, "VND"))).ToList();
            Assert.Equal(tongHang - giam + thue, tung.Sum(x => x.RefundAmount));
            Assert.All(tung, x => Assert.True(x.TienHang >= 0m && x.Thue >= 0m));
        }
    }

    // ── Dịch vụ (repository giả, UoW giả) ────────────────────────────────────────────────────────

    /// <summary>TC-11 tầng dịch vụ: yêu cầu trả của sàn gửi trùng (khoá `SAL-006` §7.3 mang `partnerReturnId`) ⇒ một phiếu.</summary>
    [Fact]
    public async Task TC11_webhook_san_gui_trung_cung_partnerReturnId__mot_phieu__giu_cho_mot_lan()
    {
        var bo = new Bo([(2, 100_000m)]);
        const string khoa = "Webhook:shopee:shop-1:PR-777";

        var mot = await bo.TaoAsync(khoa, [(bo.DongDon[0].Id, 1)]);
        var hai = await bo.TaoAsync(khoa, [(bo.DongDon[0].Id, 1)]);

        Assert.Equal(mot.Id, hai.Id);
        Assert.Single(bo.Phieu.TatCa);
        Assert.Single(bo.DongTra.TatCa);
        Assert.Equal(1, bo.DongDon[0].ReturnedQuantity);
    }

    [Fact]
    public async Task TC40_vii_viii_tra_het_don__bang_tong_hang_tru_giam_cong_thue__hai_cot_phan_bo_co_so()
    {
        var bo = new Bo([(2, 100_000m), (1, 100_000m)], giam: 10_000m, thue: 29_000m);

        var phieu = await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 2), (bo.DongDon[1].Id, 1)]);

        var dong = bo.DongTra.TatCa;
        Assert.Equal(319_000m, dong.Sum(x => x.RefundAmount));
        Assert.Equal(29_000m, phieu.TaxRefundedAmount);
        Assert.Equal(29_000m, dong.Sum(x => x.TinhTienHoan("VND").Thue));
        Assert.Equal(10_000m, dong.Sum(x => x.OrderDiscountAllocatedSnapshot!.Value));
        Assert.Equal(29_000m, dong.Sum(x => x.OrderTaxAllocatedSnapshot!.Value));
        Assert.Equal(ReturnRefundStatus.Pending, phieu.RefundStatus);
    }

    /// <summary>Thuế và giảm **của dòng** lấy từ số đã chốt trên `OrderLine`, mỗi dòng một mức; thuế phiếu = Σ thuế dòng.</summary>
    [Fact]
    public async Task TC23_TC24_thue_va_giam_cua_dong__lay_tu_OrderLine__moi_dong_mot_muc()
    {
        var bo = new Bo([(2, 100_000m), (1, 100_000m)]);
        (bo.DongDon[0].DiscountAmount, bo.DongDon[0].TaxAmount) = (20_000m, 14_400m);
        bo.DongDon[1].TaxAmount = 10_000m;

        var phieu = await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1), (bo.DongDon[1].Id, 1)]);

        var dong = bo.DongTra.TatCa.OrderBy(x => x.Sku, StringComparer.Ordinal).ToList();
        Assert.Equal([(20_000m, 14_400m), (0m, 10_000m)], dong.Select(x => (x.DiscountAmountSnapshot, x.TaxAmountSnapshot)));
        Assert.Equal([97_200m, 110_000m], dong.Select(x => x.RefundAmount));
        Assert.Equal(17_200m, phieu.TaxRefundedAmount);
        Assert.Equal(17_200m, dong.Sum(x => x.TinhTienHoan("VND").Thue));
    }

    /// <summary>Cột phân bổ `0`, không phải `null`: `null` nghĩa là "phiếu cũ sai tiền" và sẽ tự chặn phiếu mới (`AQ7`).</summary>
    [Fact]
    public async Task Don_khong_giam_khong_thue__hai_cot_phan_bo_la_0_khong_phai_null()
    {
        var bo = new Bo([(3, 100_000m)]);

        await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)]);

        var dong = Assert.Single(bo.DongTra.TatCa);
        Assert.Equal((0m, 0m), (dong.OrderDiscountAllocatedSnapshot, dong.OrderTaxAllocatedSnapshot));
    }

    [Fact]
    public async Task Dong_da_co_lan_tra_truoc__phan_bo_doi__NEM__phieu_da_huy_thi_khong_tinh()
    {
        foreach (var daHuy in new[] { false, true })
        {
            var bo = new Bo([(3, 100_000m)], giam: 9_000m);
            var cu = new OrderReturn(Guid.NewGuid(), bo.Don.Id, "RT-CU", "web", Kho, "X", null, "K-CU", "h", "Staff", Ai);
            if (daHuy)
            {
                cu.Huy("Staff", Ai, "Khách đổi ý");
            }

            bo.Phieu.Them(cu);
            bo.DongTra.Them(new OrderReturnLine(
                Guid.NewGuid(), cu.Id, bo.DongDon[0].Id, "SKU", 1, 100_000m, 0m, 0m, 3, 0, orderDiscountAllocated: 6_000m));
            bo.DongDon[0].TangTra(1);

            if (daHuy)
            {
                await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)]);
            }
            else
            {
                Assert.Equal(SalesErrorCodes.PhieuTraKhongHopLe, await bo.MaLoiTaoAsync("K-1", [(bo.DongDon[0].Id, 1)]));
            }
        }
    }

    /// <summary>
    /// Lịch sử **vẫn có** mốc `Delivered`, chỉ trục giao khác: nếu không, ca này vẫn xanh khi bỏ guard trạng thái (bị chặn
    /// bởi "không có mốc giao").
    /// </summary>
    [Theory]
    [InlineData(FulfillmentStatus.OutForDelivery)]
    [InlineData(FulfillmentStatus.Confirmed)]
    public async Task TC03_don_chua_giao__NEM_0005__khong_giu_cho(FulfillmentStatus dung)
    {
        var bo = new Bo([(3, 100_000m)]);
        typeof(Order).GetProperty(nameof(Order.FulfillmentStatus))!.SetValue(bo.Don, dung);

        Assert.Equal(NgoaiCuaSo, await bo.MaLoiTaoAsync("K-1", [(bo.DongDon[0].Id, 1)]));
        bo.KhongGhiGi();
    }

    [Fact]
    public async Task TC02_TC44_qua_cua_so__NEM_0005__dung_mep_thi_duoc()
    {
        var bo = new Bo([(3, 100_000m)]);

        Assert.Equal(NgoaiCuaSo,
            await bo.MaLoiTaoAsync("K-1", [(bo.DongDon[0].Id, 1)], bo.LucGiao.AddDays(7).AddSeconds(1)));
        bo.KhongGhiGi();

        await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)], bo.LucGiao.AddDays(7));
    }

    /// <summary>Cửa sổ đọc từ setting, không phải số 7 viết cứng; giá trị rác ⇒ mặc định 7.</summary>
    [Theory]
    [InlineData("14", 10, true)]
    [InlineData("14", 15, false)]
    [InlineData("bảy", 7, true)]
    [InlineData("bảy", 8, false)]
    public async Task Cua_so_theo_setting(string caiDat, int soNgay, bool duoc)
    {
        var bo = new Bo([(3, 100_000m)], cuaSo: caiDat);
        var luc = bo.LucGiao.AddDays(soNgay);

        if (duoc)
        {
            await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)], luc);
        }
        else
        {
            Assert.Equal(NgoaiCuaSo, await bo.MaLoiTaoAsync("K-1", [(bo.DongDon[0].Id, 1)], luc));
        }
    }

    [Fact]
    public async Task Don_da_giao_nhung_khong_co_moc_giao__NEM_0005()
    {
        var bo = new Bo([(3, 100_000m)], coMocGiao: false);

        Assert.Equal(NgoaiCuaSo, await bo.MaLoiTaoAsync("K-1", [(bo.DongDon[0].Id, 1)]));
    }

    [Fact]
    public async Task TC04_tra_vuot__NEM_Sales_0011__khong_phieu_nao()
    {
        var bo = new Bo([(2, 100_000m)]);

        Assert.Equal(SalesErrorCodes.TraVuotSoDaMua, await bo.MaLoiTaoAsync("K-1", [(bo.DongDon[0].Id, 3)]));
        bo.KhongGhiGi();
    }

    /// <summary>
    /// TC-42 (i): phiếu thứ hai ra `Order:0001` chứ không phải `Sales:0011`, dù số lượng xin trả cũng vượt.
    /// </summary>
    [Fact]
    public async Task TC42_i_phieu_thu_hai__NEM_Order_0001__giu_cho_khong_doi()
    {
        var bo = new Bo([(3, 100_000m)]);
        await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 2)]);

        Assert.Equal(OrderErrorCodes.ChuyenTrangThaiKhongHopLe, await bo.MaLoiTaoAsync("K-2", [(bo.DongDon[0].Id, 2)]));

        Assert.Equal(2, bo.DongDon[0].ReturnedQuantity);
        Assert.Single(bo.Phieu.TatCa);
    }

    // ── F7: khoá chống trùng ─────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task TC09_cung_khoa_cung_noi_dung__tra_phieu_cu__khong_giu_cho_lan_hai()
    {
        var bo = new Bo([(3, 100_000m)]);
        var dau = await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)]);

        // Khoảng trắng thừa quanh khoá là cùng một khoá (entity lưu bản đã cắt).
        var idMoi = Guid.NewGuid();
        var sau = await bo.TaoAsync(" K-1 ", [(bo.DongDon[0].Id, 1)], id: idMoi);

        Assert.Same(dau, sau);
        Assert.NotEqual(idMoi, sau.Id);
        Assert.Single(bo.Phieu.TatCa);
        Assert.Equal(1, bo.DongDon[0].ReturnedQuantity);
    }

    [Theory]
    [InlineData("soLuong")]
    [InlineData("kho")]
    [InlineData("lyDo")]
    [InlineData("don")]
    public async Task TC10_cung_khoa_khac_noi_dung__NEM_Messaging_0001(string doi)
    {
        var bo = new Bo([(3, 100_000m)]);
        await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)]);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Sut.TaoPhieuAsync(
            doi == "don" ? Guid.NewGuid() : bo.Don.Id, doi == "kho" ? Guid.NewGuid() : Kho,
            doi == "lyDo" ? "DOI_Y" : "HANG_LOI", null, [(bo.DongDon[0].Id, doi == "soLuong" ? 2 : 1)], "K-1",
            StatusActorType.Staff, Ai, KhoDungDuoc));

        Assert.Equal(MessagingErrorCodes.PayloadConflict, loi.Code);
        Assert.Single(bo.Phieu.TatCa);
        Assert.Equal(1, bo.DongDon[0].ReturnedQuantity);
    }

    /// <summary>Phiếu tạo trước `W30-2b` băm `đơn|dòng:số`, không có kho và lý do ⇒ gửi lại vẫn phải nhận ra.</summary>
    [Fact]
    public async Task Phieu_bam_cong_thuc_cu__gui_lai_van_nhan_ra__khac_so_luong_thi_NEM()
    {
        var bo = new Bo([(3, 100_000m)]);
        var dongId = bo.DongDon[0].Id;
        var bamCu = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes($"{bo.Don.Id}|{dongId}:1"))).ToLowerInvariant();
        var cu = new OrderReturn(
            Guid.NewGuid(), bo.Don.Id, "RT-CU", "web", Kho, "HANG_LOI", null, "K-CU", bamCu, "Staff", Ai);
        bo.Phieu.Them(cu);

        Assert.Same(cu, await bo.TaoAsync("K-CU", [(dongId, 1)]));
        Assert.Equal(MessagingErrorCodes.PayloadConflict, await bo.MaLoiTaoAsync("K-CU", [(dongId, 2)]));
    }

    [Fact]
    public void Ma_Messaging_0001_o_Sales_khop_nguon()
        => Assert.Equal(MessagingErrorCodes.PayloadConflict, SalesErrorCodes.KhoaChongTrungKhacNoiDung);

    // ── N7: trùng số phiếu ───────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("IX_OrdReturns_TenantId_ReturnNumber", 1, 2, true)]
    [InlineData("IX_OrdReturns_TenantId_ReturnNumber", 2, 2, false)]
    [InlineData("IX_OrdReturns_TenantId_IdempotencyKey", 1, 1, false)]
    public async Task N7_trung_so_phieu__thu_lai_dung_mot_lan__index_khac_thi_NEM(
        string index, int soLanHong, int soUow, bool duoc)
    {
        var bo = new Bo([(3, 100_000m)]);
        for (var i = 0; i < soLanHong; i++)
        {
            bo.Uow.LoiKhiCommit.Enqueue(new InvalidOperationException("EF bọc", new PgGia("23505", index)));
        }

        var viec = bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)]);
        if (duoc)
        {
            await viec;
        }
        else
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => viec);
        }

        // Mỗi lần thử là một UoW riêng, có transaction, và lần hỏng không được commit.
        Assert.Equal(Enumerable.Repeat((true, true), soUow), bo.Uow.LanBegin);
        // Một khoá theo đơn cho cả hai lần thử, nhả khi xong.
        Assert.Equal([$"sales:return:host:{bo.Don.Id}"], bo.Khoa.TenDaXin);
        Assert.Empty(bo.KhoaDangGiu);
    }

    [Fact]
    public async Task Tao_phieu__khoa_nha_SAU_commit()
    {
        var bo = new Bo([(3, 100_000m)]);
        var giuLucCommit = -1;
        bo.Uow.KhiCommit = () => giuLucCommit = bo.KhoaDangGiu.Count;

        await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)]);

        Assert.Equal(1, giuLucCommit);
        Assert.Empty(bo.KhoaDangGiu);
    }

    /// <summary>`Orders.ReturnWindowDays` quá lớn thì kẹp về trần: ép kiểu hoặc `TimeSpan.FromDays` không tràn số.</summary>
    [Theory]
    [InlineData("100000000")]
    [InlineData("99999999999")]
    public async Task Cua_so_doi_tra_qua_lon__khong_tran_so__tao_duoc_phieu(string cuaSo)
    {
        var bo = new Bo([(3, 100_000m)], cuaSo: cuaSo);

        await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)]);

        Assert.Single(bo.Phieu.TatCa);
    }

    // ── TC-59 (`D-682`): kho nhận ─────────────────────────────────────────────────────────────────

    private static Task KhoHong(Guid khoId) => throw new BusinessException("eCommerce:Inventory:0002");

    [Fact]
    public async Task TC59_tao_phieu_kho_hong__NEM_Inventory_0002__0_ghi__gui_lai_yeu_cau_cu_van_tra_phieu_cu()
    {
        var bo = new Bo([(3, 100_000m)]);
        Task<OrderReturn> Tao(Func<Guid, Task> kiemKho) => bo.Sut.TaoPhieuAsync(
            bo.Don.Id, Kho, "HANG_LOI", null, [(bo.DongDon[0].Id, 1)], "K-1", StatusActorType.Staff, Ai, kiemKho);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => Tao(KhoHong));

        Assert.Equal("eCommerce:Inventory:0002", loi.Code);
        bo.KhongGhiGi();

        var dau = await Tao(KhoDungDuoc);
        Assert.Same(dau, await Tao(KhoHong));
    }

    [Fact]
    public async Task TC59_duyet_kho_hong__giu_Requested__tu_choi_van_duoc__phieu_het_Requested_thi_Sales_0010_truoc_kho()
    {
        var bo = new Bo([(3, 100_000m)]);
        var phieu = await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)]);
        var soLichSu = bo.LichSu.TatCa.Count();

        using (bo.Uow.MoUowNgoai())
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(
                () => bo.Sut.DuyetAsync(phieu.Id, StatusActorType.Staff, Ai, KhoHong));
            Assert.Equal("eCommerce:Inventory:0002", loi.Code);
        }

        Assert.Equal((ReturnLifecycleStatus.Requested, 0), (phieu.Status, phieu.Version));
        Assert.Equal(ReturnStatus.ReturnRequested, bo.Don.ReturnStatus);
        Assert.Equal(soLichSu, bo.LichSu.TatCa.Count());

        using (var uow = bo.Uow.MoUowNgoai())
        {
            await bo.Sut.TuChoiAsync(phieu.Id, "Kho đã ngừng", StatusActorType.Staff, Ai);
            await uow.CompleteAsync();
        }

        Assert.Equal(ReturnLifecycleStatus.Rejected, phieu.Status);

        using (bo.Uow.MoUowNgoai())
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(
                () => bo.Sut.DuyetAsync(phieu.Id, StatusActorType.Staff, Ai, KhoHong));
            Assert.Equal(SalesErrorCodes.PhieuTraKhongHopLe, loi.Code);
        }
    }

    // ── N3, BR-016/017/022: khoá theo phiếu ──────────────────────────────────────────────────────

    public static TheoryData<string> ThaoTac => ["Duyet", "TuChoi", "Huy", "NhanHang", "Dong", "GhiNhanHoanTien", "ChotTienHoan"];

    private static Task ChayAsync(OrderReturnService s, string ten, Guid id) => ten switch
    {
        "Duyet" => s.DuyetAsync(id, StatusActorType.Staff, Ai, KhoDungDuoc),
        "TuChoi" => s.TuChoiAsync(id, "Không đạt", StatusActorType.Staff, Ai),
        "Huy" => s.HuyAsync(id, "Khách đổi ý", StatusActorType.Staff, Ai),
        "NhanHang" => s.NhanHangAsync(id, 1, [], StatusActorType.Staff, Ai),
        "Dong" => s.DongAsync(id, StatusActorType.Staff, Ai),
        "GhiNhanHoanTien" => s.GhiNhanHoanTienAsync(
            id, new YeuCauHoanTay(1, 1_000m, "UNC-1"), (_, _, _) => Task.FromResult<GiaoDichDaHoan?>(null), StatusActorType.Staff, Ai),
        "ChotTienHoan" => s.ChotTienHoanAsync(id, "Khách bỏ phần còn lại", StatusActorType.Staff, Ai),
        _ => throw new ArgumentOutOfRangeException(nameof(ten))
    };

    [Theory]
    [MemberData(nameof(ThaoTac))]
    public async Task Moi_thao_tac_sau_khi_tao__xin_khoa_theo_phieu__ban_thi_NEM_Lock_0001(string ten)
    {
        var bo = new Bo([(3, 100_000m)]);
        var phieu = await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)]);
        bo.Khoa.TenDaXin.Clear();
        bo.Khoa.LuonBan = true;

        using var uow = bo.Uow.MoUowNgoai();
        var loi = await Assert.ThrowsAsync<BusinessException>(() => ChayAsync(bo.Sut, ten, phieu.Id));

        Assert.Equal("eCommerce:Lock:0001", loi.Code);
        Assert.Equal([$"sales:return:host:{phieu.Id}"], bo.Khoa.TenDaXin);
        Assert.Equal(ReturnLifecycleStatus.Requested, phieu.Status);
    }

    [Fact]
    public async Task TC35_tao_phieu__khoa_ban__NEM_Lock_0001__dem_lock_timeout__khong_tinh_la_rejected()
    {
        var bo = new Bo([(3, 100_000m)]);
        bo.Khoa.LuonBan = true;

        Assert.Equal("eCommerce:Lock:0001", await bo.MaLoiTaoAsync("K-1", [(bo.DongDon[0].Id, 1)]));

        bo.KhongGhiGi();
        Assert.Equal(["lock_timeout_total|module=sales"], bo.Metric);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Duyet__khoa_giu_toi_het_UoW__commit_hoac_dispose_deu_nha(bool commit)
    {
        var bo = new Bo([(3, 100_000m)]);
        var phieu = await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)]);

        using (var uow = bo.Uow.MoUowNgoai())
        {
            await bo.Sut.DuyetAsync(phieu.Id, StatusActorType.Staff, Ai, KhoDungDuoc);
            Assert.Single(bo.KhoaDangGiu);                     // hàm đã trả về, transaction chưa commit

            if (commit)
            {
                await uow.CompleteAsync();
                Assert.Empty(bo.KhoaDangGiu);
            }
        }

        Assert.Empty(bo.KhoaDangGiu);
    }

    [Fact]
    public async Task Thao_tac_khong_co_UoW__NEM__khong_xin_khoa()
    {
        var bo = new Bo([(3, 100_000m)]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => bo.Sut.DuyetAsync(Guid.NewGuid(), StatusActorType.Staff, Ai, KhoDungDuoc));

        Assert.Empty(bo.Khoa.TenDaXin);
    }

    /// <summary>
    /// `Return:0002` **không** được mang `AbpDbConcurrencyException` làm `InnerException`: bộ lọc Host dò cả chuỗi và sẽ
    /// đổi mã thành `Db:0002`.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("IX_OrdReturnHistory_TenantId_ReturnId_Axis_VersionAfter")]
    [InlineData("IX_OrdStatusHistory_TenantId_OrderId_Axis_VersionAfter")]
    public async Task Xung_dot_phien_ban_luc_commit__NEM_Return_0002__bo_loc_Host_khong_nuot_ma(string? index)
    {
        var bo = new Bo([(3, 100_000m)]);
        bo.Uow.LoiKhiCommit.Enqueue(index is null
            ? new AbpDbConcurrencyException("giả lập", new InvalidOperationException())
            : new InvalidOperationException("EF bọc", new PgGia("23505", index)));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)]));

        Assert.Equal("eCommerce:Return:0002", loi.Code);
        Assert.False(ViPhamRangBuocDb.LaXungDotDuLieu(loi));
        Assert.Single(bo.Uow.LanBegin);
    }

    // ── N8, metric ───────────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task N8_nguoi_yeu_cau_giu_nguyen_sau_khi_nguoi_khac_duyet__nguoi_duyet_o_lich_su()
    {
        var bo = new Bo([(3, 100_000m)]);
        var phieu = await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)]);
        var nguoiDuyet = Guid.NewGuid();

        using (bo.Uow.MoUowNgoai())
        {
            await bo.Sut.DuyetAsync(phieu.Id, StatusActorType.SystemJob, nguoiDuyet, KhoDungDuoc);
        }

        Assert.Equal((Ai, nameof(StatusActorType.Staff)), (phieu.RequestedByActorId, phieu.RequestedByActorType));
        Assert.Contains(bo.LichSu.TatCa, x => x.ActorId == nguoiDuyet && x.ToStatus == (int)ReturnLifecycleStatus.Approved);
    }

    [Fact]
    public async Task Metric_yeu_cau_tra__created_duplicate_rejected__co_kenh()
    {
        var bo = new Bo([(3, 100_000m)]);
        await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)]);
        await bo.TaoAsync("K-1", [(bo.DongDon[0].Id, 1)]);
        await bo.MaLoiTaoAsync("K-2", [(bo.DongDon[0].Id, 1)]);
        await Assert.ThrowsAsync<BusinessException>(() => bo.Sut.TaoPhieuAsync(
            Guid.NewGuid(), Kho, "X", null, [(Guid.NewGuid(), 1)], "K-3", StatusActorType.Staff, Ai, KhoDungDuoc));

        Assert.Equal(
            [
                "sales_return_requested_total|channel=web,result=created",
                "sales_return_requested_total|channel=web,result=duplicate",
                "sales_return_requested_total|channel=web,result=rejected",
                "sales_return_requested_total|channel=unknown,result=rejected"
            ],
            bo.Metric);
    }

    // ── N1 (`sal-003` TC-36) ─────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task TC36_hai_API_tra_hang_cu__luon_NEM_Order_0010__khong_doc_don()
    {
        // Mọi phụ thuộc `null!`: đọc đơn/lịch sử/kho là NullReferenceException ⇒ đỏ.
        var sut = new OrderStatusAppService(null!, null!, null!, null!, null!, null!);

        foreach (var goi in new Func<Task>[]
                 {
                     () => sut.RequestReturnAsync(new RequestReturnDto { OrderId = Guid.NewGuid(), ReasonCode = "X" }),
                     () => sut.ApproveReturnAsync(new ApproveReturnDto { OrderId = Guid.NewGuid(), Approve = true, ReasonCode = "X" }),
                     () => sut.ApproveReturnAsync(new ApproveReturnDto { OrderId = Guid.NewGuid(), Approve = false, ReasonCode = "X" })
                 })
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(goi);

            Assert.Equal("eCommerce:Order:0010", loi.Code);
            Assert.Contains("PHIẾU TRẢ", (string)loi.Data["lyDo"]!, StringComparison.Ordinal);
        }
    }

    // ── TC-29 (ADR-12): quét mã ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Chỗ duy nhất gọi `TryAcquireAsync` là `SalesUowLockHolder`; mỗi method của dịch vụ phiếu trả xin **tối đa một** khoá.
    /// </summary>
    [Fact]
    public void TC29_khong_long_hai_khoa_cua_Sales()
    {
        var goc = Path.Combine(GocRepo(), "modules", "Sales");
        var ma = Directory.EnumerateFiles(goc, "*.cs", SearchOption.AllDirectories)
            .Where(f => !Regex.IsMatch(f, @"[\\/](bin|obj)[\\/]"))
            .ToDictionary(f => Path.GetFileName(f), File.ReadAllText);

        // Ba nơi giữ khoá **job** (`messaging:job:*`), không phải khoá `sales:*` của một thao tác.
        string[] khoaJob = ["OrderDerivedStatusScanWorker.cs", "ReturnRefundReconcileJob.cs", "ReturnOverdueJob.cs"];
        Assert.Equal(["SalesUowLockHolder.cs"],
            ma.Where(x => x.Value.Contains("TryAcquireAsync(", StringComparison.Ordinal) && !khoaJob.Contains(x.Key)).Select(x => x.Key));
        foreach (var job in new[] { ma["ReturnRefundReconcileJob.cs"], ma["ReturnOverdueJob.cs"] })
        {
            Assert.Single(Regex.Matches(job, @"TryAcquireAsync\("));
            Assert.Contains("var tenKhoa = SalesConsts.LockKeys.Job(TenJob, tenantId);", job, StringComparison.Ordinal);
            Assert.DoesNotContain("LockKeys.Return", job, StringComparison.Ordinal);
        }
        Assert.Equal("messaging:job:x:host", SalesConsts.LockKeys.Job("x", null));

        const string xinKhoa = @"KhoaVaLayAsync\(id\)|Khoa\.Giu\w*\(";
        var dichVu = ma["OrderReturnService.cs"];
        var method = Regex.Split(dichVu, @"(?m)^    (?=(?:public|private) (?:static )?(?:async )?[\w<>\[\],\(\) ?]+ \w+\()");
        Assert.Equal(10 + 1 + 1, method.Sum(m => Regex.Matches(m, xinKhoa).Count));     // 10 thao tác + tạo + thân `KhoaVaLayAsync`
        Assert.All(method, m => Assert.True(Regex.Matches(m, xinKhoa).Count <= 1, m));
        Assert.Equal("sales:return:host:" + Kho, SalesConsts.LockKeys.Return(null, Kho));
    }

    private static string GocRepo()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            if (File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
            {
                return d.FullName;
            }
        }

        throw new DirectoryNotFoundException("Không tìm thấy `eCommerce.slnx`.");
    }

    // ── Hạ tầng ──────────────────────────────────────────────────────────────────────────────────

    private sealed class PgGia(string sqlState, string constraintName) : DbException("pg giả")
    {
        public override string SqlState => sqlState;

        public string ConstraintName => constraintName;
    }

    private sealed class Bo
    {
        public Bo(
            (int SoLuong, decimal Gia)[] dong, decimal giam = 0m, decimal thue = 0m, string cuaSo = "7",
            bool coMocGiao = true)
        {
            Don = new Order(Guid.NewGuid(), "WEB-W302B", "web");

            foreach (var buoc in new[]
                     {
                         FulfillmentStatus.Confirmed, FulfillmentStatus.Packing, FulfillmentStatus.AwaitingPickup,
                         FulfillmentStatus.OutForDelivery, FulfillmentStatus.Delivered
                     })
            {
                Don.ChuyenThucHien(buoc, StatusActorType.Staff, Ai, "X", occurredAtUtc: LucGiao);
            }

            foreach (var (soLuong, gia) in dong)
            {
                var d = Don.AddLine(Guid.NewGuid(), "SKU-" + DongDon.Count, soLuong, gia);
                typeof(OrderLine).GetProperty(nameof(OrderLine.OrderId))!.SetValue(d, Don.Id);
                DongDon.Add(d);
                _dongDon.Them(d);
            }

            typeof(Order).GetProperty(nameof(Order.DiscountTotal))!.SetValue(Don, giam);
            typeof(Order).GetProperty(nameof(Order.TaxTotal))!.SetValue(Don, thue);
            _don.Them(Don);

            var lichSuDon = new RepoGia<OrderStatusHistory>();
            if (coMocGiao)
            {
                foreach (var ls in Don.StatusHistory)
                {
                    lichSuDon.Them(ls);
                }
            }

            var meter = new Meter("w302b-" + Guid.NewGuid());
            _listener.InstrumentPublished = (ins, l) =>
            {
                if (ReferenceEquals(ins.Meter, meter))
                {
                    l.EnableMeasurementEvents(ins);
                }
            };
            _listener.SetMeasurementEventCallback<long>((ins, _, nhan, _) =>
                Metric.Add($"{ins.Name}|{string.Join(',', nhan.ToArray().Select(x => $"{x.Key}={x.Value}"))}"));
            _listener.Start();

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(new eCommerceMetrics(meter));
            services.AddSingleton<IUnitOfWorkManager>(Uow);
            services.AddSingleton<ISettingProvider>(new SettingGia(new() { [TenChinhSach.DonHang_CuaSoDoiTra_Ngay] = cuaSo }));
            services.AddSingleton<IRepository<OrderStatusHistory, Guid>>(lichSuDon);
            services.AddSingleton<IOrderReturnEventPublisher>(new SuKienPhieuTraGia());
            services.AddSingleton<ICorrelationIdProvider>(new CorrelationGia());

            Sut = new OrderReturnService(
                Phieu, DongTra, LichSu, _don, _dongDon, Khoa, new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance))
            {
                LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
            };
        }

        private readonly RepoGia<Order> _don = new();
        private readonly RepoGia<OrderLine> _dongDon = new();
        private readonly MeterListener _listener = new();

        public DateTime LucGiao { get; } = DateTime.UtcNow.AddHours(-1);
        public Order Don { get; }
        public List<OrderLine> DongDon { get; } = [];
        public RepoGia<OrderReturn> Phieu { get; } = new();
        public RepoGia<OrderReturnLine> DongTra { get; } = new();
        public RepoGia<OrderReturnHistory> LichSu { get; } = new();
        public KhoaPhanTanGia Khoa { get; } = new();
        public UowManagerTra Uow { get; } = new();
        public List<string> Metric { get; } = [];
        public OrderReturnService Sut { get; }

        public HashSet<string> KhoaDangGiu
            => (HashSet<string>)typeof(KhoaPhanTanGia).GetField("_dangGiu", BindingFlags.NonPublic | BindingFlags.Instance)!
                .GetValue(Khoa)!;

        public Task<OrderReturn> TaoAsync(string khoa, (Guid, int)[] dong, DateTime? luc = null, Guid? id = null)
            => Sut.TaoPhieuAsync(Don.Id, Kho, "HANG_LOI", null, dong, khoa, StatusActorType.Staff, Ai, KhoDungDuoc, luc, id);

        public async Task<string> MaLoiTaoAsync(string khoa, (Guid, int)[] dong, DateTime? luc = null)
            => (await Assert.ThrowsAsync<BusinessException>(() => TaoAsync(khoa, dong, luc))).Code!;

        public void KhongGhiGi()
        {
            Assert.Empty(Phieu.TatCa);
            Assert.Empty(DongTra.TatCa);
            Assert.All(DongDon, x => Assert.Equal(0, x.ReturnedQuantity));
            Assert.Equal(ReturnStatus.Open, Don.ReturnStatus);
        }
    }
}

/// <summary>`IUnitOfWorkManager` giả: ghi lại mỗi `Begin`, cho phép commit hỏng, và bắn `Disposed` thật (đường nhả khoá).</summary>
internal sealed class UowManagerTra : IUnitOfWorkManager
{
    private readonly Stack<IUnitOfWork> _dangMo = new();

    public IUnitOfWork? Current => _dangMo.TryPeek(out var u) ? u : null;

    public List<(bool RequiresNew, bool IsTransactional)> LanBegin { get; } = [];

    /// <summary>Mỗi lần commit lấy ra một lỗi (nếu còn) rồi NÉM.</summary>
    public Queue<Exception> LoiKhiCommit { get; } = new();

    public Action? KhiCommit { get; set; }

    public IUnitOfWork Begin(AbpUnitOfWorkOptions options, bool requiresNew = false)
    {
        LanBegin.Add((requiresNew, options.IsTransactional));
        return Mo();
    }

    /// <summary>UoW do interceptor mở quanh app service — không tính vào <see cref="LanBegin"/>.</summary>
    public IUnitOfWork MoUowNgoai() => Mo();

    private IUnitOfWork Mo()
    {
        var uow = DispatchProxy.Create<IUnitOfWork, UowTra>();
        ((UowTra)(object)uow).Cha = this;
        _dangMo.Push(uow);
        return uow;
    }

    public void Dong() => _dangMo.Pop();

    public IUnitOfWork Reserve(string reservationName, bool requiresNew = false) => throw new NotSupportedException();

    public void BeginReserved(string reservationName, AbpUnitOfWorkOptions options) => throw new NotSupportedException();

    public bool TryBeginReserved(string reservationName, AbpUnitOfWorkOptions options) => throw new NotSupportedException();
}

public class UowTra : DispatchProxy
{
    private readonly List<Func<Task>> _sauCommit = [];
    private EventHandler<UnitOfWorkEventArgs>? _disposed;
    private bool _daDong;

    internal UowManagerTra Cha { get; set; } = null!;

    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        switch (method!.Name)
        {
            case nameof(IUnitOfWork.OnCompleted):
                _sauCommit.Add((Func<Task>)args![0]!);
                return null;
            case "add_Failed":
                return null;
            case "add_Disposed":
                _disposed += (EventHandler<UnitOfWorkEventArgs>)args![0]!;
                return null;
            case nameof(IUnitOfWork.CompleteAsync):
                return CompleteAsync();
            case nameof(IDisposable.Dispose):
                if (!_daDong)
                {
                    _daDong = true;
                    Cha.Dong();
                    _disposed?.Invoke(this, new UnitOfWorkEventArgs((IUnitOfWork)(object)this));
                }

                return null;
            default:
                throw new NotSupportedException($"IUnitOfWork.{method.Name}");
        }
    }

    private async Task CompleteAsync()
    {
        Cha.KhiCommit?.Invoke();

        if (Cha.LoiKhiCommit.TryDequeue(out var loi))
        {
            throw loi;
        }

        foreach (var viec in _sauCommit)
        {
            await viec();
        }
    }
}
