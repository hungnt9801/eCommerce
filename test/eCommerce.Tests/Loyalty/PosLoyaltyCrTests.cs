using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using eCommerce.Application.Contracts.Pos;
using eCommerce.Application.Pos;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Pos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` lát `2b-4` (`N224`, vai `qa`) — **CR POS** (`LOY-001-arch` §3.2, `D-168`/`D-491`/`D-495`): `Pos` gọi `ILoyaltyEarnGateway`
/// A1/A2/A3 thay `ICustomerLedger`. Phủ: hàm thuần `TinhDiemTraHang` (T/V/V_trước theo DÒNG), `RetailBill.GanDiemTich`/`RetailReturn.GanDiemThuHoi`,
/// app service `RetailBillAppService`/`RetailReturnAppService` (cổng giả ghi lại tham số), ranh giới module (`TC-52`).
/// Phần PG + ABP UoW thật (rollback, `TC-48`/`TC-53`) ở `eCommerce.IntegrationTests/PostgreSqlLoyaltyPosCrTests`.
/// </summary>
public class PosLoyaltyCrTests
{
    // ═══ 1. HÀM THUẦN `TinhDiemTraHang` ═══════════════════════════════════════════════════════════

    private static TinhDiemTraHang.Dong D(decimal thanhTien, decimal sl, decimal truoc, decimal sau) => new(thanhTien, sl, truoc, sau);

    [Fact]
    public void BR021_Tinh_T_la_tong_thanh_tien_dong_V_va_Vtruoc_theo_SL_da_tra()
    {
        // A: 2 × 100.000 − 20.000 = 180.000 (đã trả 1 trước, 2 sau) · B: 150.000 (chưa trả, trả 1/3 sau)
        var kq = TinhDiemTraHang.Tinh([D(180_000m, 2m, 1m, 2m), D(150_000m, 3m, 0m, 1m)]);

        Assert.Equal(330_000m, kq.T);
        Assert.Equal(180_000m + 50_000m, kq.V);   // f_A(2) + f_B(1)
        Assert.Equal(90_000m, kq.VTruoc);          // f_A(1) + f_B(0)
        Assert.InRange(kq.VTruoc, 0m, kq.V);
        Assert.InRange(kq.V, kq.VTruoc, kq.T);
    }

    [Fact]
    public void BR021_Tinh_tra_het_thi_V_bang_T_va_Vtruoc_bang_phan_da_tra_truoc()
    {
        var kq = TinhDiemTraHang.Tinh([D(180_000m, 2m, 0m, 2m), D(150_000m, 3m, 0m, 3m)]);

        Assert.Equal(kq.T, kq.V);
        Assert.Equal(0m, kq.VTruoc);
    }

    [Fact]
    public void BR021_Tinh_khong_tra_gi_thi_V_bang_Vtruoc_bang_0()
    {
        var kq = TinhDiemTraHang.Tinh([D(180_000m, 2m, 0m, 0m)]);

        Assert.Equal((180_000m, 0m, 0m), (kq.T, kq.V, kq.VTruoc));
    }

    [Fact]
    public void BR021_Tinh_dong_Amount_0_cho_0__khong_chia_cho_0_khi_Quantity_duong()
    {
        var kq = TinhDiemTraHang.Tinh([D(0m, 3m, 0m, 3m)]);

        Assert.Equal((0m, 0m, 0m), (kq.T, kq.V, kq.VTruoc));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void BR021_Tinh_Quantity_khong_duong_NEM_Pos_0002(int soLuong)
    {
        var ex = Assert.Throws<BusinessException>(() => TinhDiemTraHang.Tinh([D(100m, soLuong, 0m, 0m)]));

        Assert.Equal(PosErrorCodes.SoLuongKhongHopLe, ex.Code);
    }

    [Fact]
    public void BR021_PhanThanhTien_lam_tron_AwayFromZero_2_chu_so__1_00_x_1_tren_8_ra_0_13_khong_phai_0_12()
    {
        Assert.Equal(0.13m, TinhDiemTraHang.PhanThanhTien(1.00m, 8m, 1m)); // 0,125 ⇒ 0,13 (banker's sẽ ra 0,12)
        Assert.Equal(0m, TinhDiemTraHang.PhanThanhTien(100m, 3m, 0m));
        Assert.Equal(100m, TinhDiemTraHang.PhanThanhTien(100m, 3m, 3m));
    }

    [Fact]
    public void BR021_D491_i_chiet_khau_DONG__tra_het_qua_2_phieu__Sigma_thu_hoi_bang_E__0_lan_0015()
    {
        // 2 dòng có chiết khấu dòng: A 2×100.000−20.000 = 180.000 · B 3×50.000 = 150.000 ⇒ T = 330.000, E = Floor2(330.000 × 0,0001) = 33.
        var bill = DungHoaDon([("A", 2m, 100_000m, 20_000m), ("B", 3m, 50_000m, 0m)]);
        var e = LoyaltyPointsCalculator.CalculateEarn(eCommerce.Kernel.Money.Money.Vnd(bill.Subtotal - bill.DiscountTotal), LoyaltyTestKit.Rule());
        Assert.Equal(33m, e);

        // Phiếu 1: A×1, B×1 · Phiếu 2: phần còn lại.
        var dong = bill.Lines.ToDictionary(x => x.Sku);
        var p1 = TinhDiemTraHang.Tinh(
            [D(dong["A"].Amount, 2m, 0m, 1m), D(dong["B"].Amount, 3m, 0m, 1m)]);
        var p2 = TinhDiemTraHang.Tinh(
            [D(dong["A"].Amount, 2m, 1m, 2m), D(dong["B"].Amount, 3m, 1m, 3m)]);

        var thu1 = LoyaltyPointsCalculator.ComputeReturnPoints(e, p1.T, p1.V, p1.VTruoc);
        var thu2 = LoyaltyPointsCalculator.ComputeReturnPoints(e, p2.T, p2.V, p2.VTruoc); // không ném 0015
        Assert.Equal(p1.V, p2.VTruoc);
        Assert.Equal(p2.T, p2.V);
        Assert.Equal(e, thu1 + thu2);
    }

    [Fact]
    public void BR021_D491_ii_chiet_khau_TONG__T_la_tong_Amount_dong_KHONG_phai_Subtotal_tru_DiscountTotal__tra_het_thu_hoi_dung_E()
    {
        // Chiết khấu tổng 33.000 trên 350.000: E tính trên 317.000 = 31,7; T (tính từ Amount dòng) = 350.000.
        var bill = DungHoaDon([("A", 2m, 100_000m, 0m), ("B", 3m, 50_000m, 0m)], chietKhauHoaDon: 33_000m);
        var tienHangE = bill.Subtotal - bill.DiscountTotal;
        Assert.Equal(317_000m, tienHangE);
        var e = LoyaltyPointsCalculator.CalculateEarn(eCommerce.Kernel.Money.Money.Vnd(tienHangE), LoyaltyTestKit.Rule());
        Assert.Equal(31.7m, e);

        var dong = bill.Lines.ToDictionary(x => x.Sku);
        var p1 = TinhDiemTraHang.Tinh([D(dong["A"].Amount, 2m, 0m, 2m), D(dong["B"].Amount, 3m, 0m, 0m)]);
        var p2 = TinhDiemTraHang.Tinh([D(dong["A"].Amount, 2m, 2m, 2m), D(dong["B"].Amount, 3m, 0m, 3m)]);

        Assert.Equal(350_000m, p1.T);                   // KHÔNG phải 317.000 (nếu T = Subtotal − DiscountTotal thì V > T ⇒ 0015)
        Assert.NotEqual(tienHangE, p1.T);
        var thu1 = LoyaltyPointsCalculator.ComputeReturnPoints(e, p1.T, p1.V, p1.VTruoc);
        var thu2 = LoyaltyPointsCalculator.ComputeReturnPoints(e, p2.T, p2.V, p2.VTruoc);
        Assert.Equal(e, thu1 + thu2);                    // trả hết ⇒ Σ = E
    }

    [Fact]
    public void BR021_D491_iii_SL_le_decimal_18_3__tra_3_lan__V_don_dieu_V_khong_vuot_T__Sigma_thu_hoi_bang_E()
    {
        // 100.000 ₫ cho 3,333 kg; trả 1,111 × 3 (Σ = 3,333 = Quantity).
        const decimal thanhTien = 100_000m, sl = 3.333m;
        var e = LoyaltyPointsCalculator.CalculateEarn(eCommerce.Kernel.Money.Money.Vnd(thanhTien), LoyaltyTestKit.Rule());
        decimal vTruoc = 0m, tongThu = 0m, daTra = 0m;

        for (var lan = 1; lan <= 3; lan++)
        {
            var kq = TinhDiemTraHang.Tinh([D(thanhTien, sl, daTra, daTra + 1.111m)]);
            daTra += 1.111m;
            Assert.Equal(vTruoc, kq.VTruoc);             // V_trước lần này = V lần trước (đơn điệu, liên tục)
            Assert.InRange(kq.V, kq.VTruoc, kq.T);       // V_trước ≤ V ≤ T
            tongThu += LoyaltyPointsCalculator.ComputeReturnPoints(e, kq.T, kq.V, kq.VTruoc); // không ném 0015
            vTruoc = kq.V;
        }

        Assert.Equal(thanhTien, vTruoc);                 // trả hết ⇒ V = T
        Assert.Equal(e, tongThu);
    }

    [Fact]
    public void BR021_Tinh_tinh_chat_ngau_nhien_co_seed__0_leq_Vtruoc_leq_V_leq_T_va_tra_het_thi_V_bang_T()
    {
        var rng = new Random(20261212);
        for (var i = 0; i < 300; i++)
        {
            var soDong = rng.Next(1, 5);
            var dong = Enumerable.Range(0, soDong).Select(_ =>
            {
                var sl = Math.Round((decimal)(rng.NextDouble() * 9 + 0.001), 3);
                var tien = Math.Round((decimal)(rng.NextDouble() * 2_000_000), 2);
                var truoc = Math.Round(sl * (decimal)rng.NextDouble(), 3);
                var sau = Math.Min(sl, truoc + Math.Round((sl - truoc) * (decimal)rng.NextDouble(), 3));
                return D(tien, sl, truoc, sau);
            }).ToList();

            var kq = TinhDiemTraHang.Tinh(dong);

            Assert.True(0m <= kq.VTruoc && kq.VTruoc <= kq.V && kq.V <= kq.T, $"vòng {i}: V_trước {kq.VTruoc} V {kq.V} T {kq.T}");

            var traHet = TinhDiemTraHang.Tinh(dong.Select(d => D(d.ThanhTien, d.SoLuong, d.DaTraTruoc, d.SoLuong)).ToList());
            Assert.Equal(traHet.T, traHet.V);
        }
    }

    // ═══ 2. DOMAIN `GanDiemTich` / `GanDiemThuHoi` ═════════════════════════════════════════════════

    private static RetailBill DungHoaDon(
        IEnumerable<(string Sku, decimal Sl, decimal Gia, decimal Ck)> dongVao, decimal chietKhauHoaDon = 0m, Guid? khach = null, bool hoanTat = true)
    {
        var bill = new RetailBill(Guid.NewGuid(), "POS-20261212-0001", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), khach);
        var dong = dongVao.Select(d => new RetailBillLine(Guid.NewGuid(), bill.Id, d.Sku, d.Sl, d.Gia, d.Ck)).ToList();
        if (hoanTat)
        {
            var tong = dong.Sum(x => x.Quantity * x.UnitPrice - x.DiscountAmount) - chietKhauHoaDon;
            bill.HoanTat(dong, [new RetailBillPayment(Guid.NewGuid(), bill.Id, RetailPaymentMethod.Cash, tong)], chietKhauHoaDon: chietKhauHoaDon);
        }

        return bill;
    }

    [Fact]
    public void BR003_GanDiemTich_gan_dung_so_server_lam_tron_2_chu_so_AwayFromZero()
    {
        var bill = DungHoaDon([("A", 1m, 100_000m, 0m)]);

        bill.GanDiemTich(12.345m);

        Assert.Equal(12.35m, bill.PointsEarned);
    }

    [Fact]
    public void BR003_GanDiemTich_gan_0_hop_le__khach_vang_lai_hoac_rule_0()
    {
        var bill = DungHoaDon([("A", 1m, 100_000m, 0m)]);

        bill.GanDiemTich(0m);

        Assert.Equal(0m, bill.PointsEarned);
    }

    [Fact]
    public void BR003_GanDiemTich_am_NEM_Pos_0015()
        => Assert.Equal(PosErrorCodes.DiemKhongHopLe,
            Assert.Throws<BusinessException>(() => DungHoaDon([("A", 1m, 100_000m, 0m)]).GanDiemTich(-0.01m)).Code);

    [Fact]
    public void BR003_GanDiemTich_hoa_don_da_huy_khong_con_Completed_NEM_Pos_0015()
    {
        var bill = DungHoaDon([("A", 1m, 100_000m, 0m)]);
        bill.Huy(Guid.NewGuid(), "huỷ", LoyaltyTestKit.Now, false);

        Assert.Equal(PosErrorCodes.DiemKhongHopLe, Assert.Throws<BusinessException>(() => bill.GanDiemTich(5m)).Code);
    }

    [Fact]
    public void BR003_GanDiemTich_goi_lan_2_khi_da_co_diem_NEM_Pos_0015__khong_ghi_de()
    {
        var bill = DungHoaDon([("A", 1m, 100_000m, 0m)]);
        bill.GanDiemTich(10m);

        var ex = Assert.Throws<BusinessException>(() => bill.GanDiemTich(20m));

        Assert.Equal(PosErrorCodes.DiemKhongHopLe, ex.Code);
        Assert.Equal(10m, bill.PointsEarned);
    }

    private static RetailReturn DungPhieuTra(bool tinhTien = true)
    {
        var phieu = new RetailReturn(Guid.NewGuid(), "PT-20261212-0001", Guid.NewGuid(), Guid.NewGuid());
        phieu.GanDong([new RetailReturnLine(Guid.NewGuid(), phieu.Id, "A", 1m, 100_000m)]);
        if (tinhTien)
        {
            phieu.TinhTien(0m, 0m, RetailPaymentMethod.Cash);
        }

        return phieu;
    }

    [Fact]
    public void BR010_GanDiemThuHoi_gan_so_THUC_lam_tron_2_chu_so()
    {
        var phieu = DungPhieuTra();

        phieu.GanDiemThuHoi(7.005m);

        Assert.Equal(7.01m, phieu.PointsReversed);
    }

    [Fact]
    public void BR010_GanDiemThuHoi_am_NEM_0015__lan_2_NEM_0015()
    {
        // 📌 Nhánh "chưa Posted" của `GanDiemThuHoi` KHÔNG với tới được qua API công khai: `Status` mặc định `Posted`, `Voided` chưa có đường ghi.
        Assert.Equal(PosErrorCodes.DiemKhongHopLe, Assert.Throws<BusinessException>(() => DungPhieuTra().GanDiemThuHoi(-1m)).Code);

        var phieu = DungPhieuTra();
        phieu.GanDiemThuHoi(3m);
        Assert.Equal(PosErrorCodes.DiemKhongHopLe, Assert.Throws<BusinessException>(() => phieu.GanDiemThuHoi(9m)).Code);
        Assert.Equal(3m, phieu.PointsReversed);
    }

    // ═══ 3. APP SERVICE POS (cổng điểm + kho giả) ════════════════════════════════════════════════

    private static readonly (string Sku, decimal Sl, decimal Gia, decimal Ck)[] HaiDong = [("A", 5m, 100_000m, 0m), ("B", 2m, 50_000m, 0m)];

    private static async Task<RetailBillDto> BanAsync(MoiTruongPos m, Guid? khach, decimal diemClient = 0m, decimal daTra = -1m, Guid? clientBillId = null,
        IEnumerable<(string, decimal, decimal, decimal)>? dong = null, decimal ckHoaDon = 0m)
        => (await m.Ban.CreateAsync(MoiTruongPos.Don(m.KhoId, khach, dong ?? HaiDong, ckHoaDon, diemClient, daTra, clientBillId))).Bill;

    [Fact]
    public async Task BR003_A1_Pos_goi_cong_dung_1_lan_voi_TienHang_Subtotal_tru_DiscountTotal__PointsEarned_la_so_SERVER()
    {
        var m = new MoiTruongPos();
        var khach = Guid.NewGuid();

        var bill = await BanAsync(m, khach, daTra: 500_000m, ckHoaDon: 20_000m); // tổng hàng 600.000 − chiết khấu tổng 20.000; trả 500.000 ⇒ nợ 80.000

        var a1 = Assert.Single(m.Cong.A1);
        Assert.Equal(khach, a1.CustomerId);
        Assert.Equal(bill.Id, a1.RetailBillId);
        Assert.Equal(580_000m, a1.TienHang);          // Subtotal − DiscountTotal
        Assert.Equal(0m, a1.DiemSuDung);
        Assert.Equal(80_000m, a1.NoTang);             // DebtAmount
        Assert.Equal($"POS:{bill.Number}", a1.Nguon);
        Assert.Equal(m.Dong.Now, a1.OccurredAtUtc);
        Assert.Equal(12.5m, bill.PointsEarned);       // số của CỔNG, không phải client
        Assert.Single(m.Kho.Xuat);
    }

    [Fact]
    public async Task BR003_A1_nhanh_idempotent_ClientBillId_da_co__KHONG_goi_cong_lan_hai_va_KHONG_xuat_kho_lan_hai()
    {
        var m = new MoiTruongPos();
        var khach = Guid.NewGuid();
        var clientId = Guid.NewGuid();
        var lan1 = await BanAsync(m, khach, clientBillId: clientId);

        var lan2 = await m.Ban.CreateAsync(MoiTruongPos.Don(m.KhoId, khach, HaiDong, clientBillId: clientId));

        Assert.True(lan2.AlreadyExisted);
        Assert.Equal(lan1.Id, lan2.Bill.Id);
        Assert.Single(m.Cong.A1);                      // 🔑 không gọi cổng ở nhánh idempotent
        Assert.Single(m.Kho.Xuat);
        Assert.Single(m.HoaDon.TatCa);
    }

    [Fact]
    public async Task BR003_A1_khach_vang_lai_CustomerId_null__cong_nhan_null_tra_0__hoa_don_van_ban_duoc()
    {
        var m = new MoiTruongPos();

        var bill = await BanAsync(m, khach: null);

        var a1 = Assert.Single(m.Cong.A1);
        Assert.Null(a1.CustomerId);
        Assert.Equal(0m, bill.PointsEarned);
        Assert.Single(m.Kho.Xuat);
    }

    [Fact]
    public async Task BR003_D491_client_PointsEarned_999_khac_server__thanh_cong__ban_ghi_theo_so_server__log_Information_LOY_D491_du_truong()
    {
        var m = new MoiTruongPos();
        var khach = Guid.NewGuid();
        var clientId = Guid.NewGuid();

        var bill = await BanAsync(m, khach, diemClient: 999m, clientBillId: clientId);

        Assert.Equal(12.5m, bill.PointsEarned);
        Assert.Equal(12.5m, m.HoaDon.TatCa.Single().PointsEarned);
        var log = Assert.Single(m.Log.Dong, d => d.NoiDung.Contains("[LOY-D491]"));
        Assert.Equal(LogLevel.Information, log.Muc);
        Assert.Equal(bill.Id, log.Truong["RetailBillId"]);
        Assert.Equal(clientId, log.Truong["ClientBillId"]);
        Assert.Equal(999m, log.Truong["PointsEarnedClient"]);
        Assert.Equal(12.5m, log.Truong["PointsEarnedServer"]);
    }

    [Theory]
    [InlineData(0)]     // client không gửi
    [InlineData(12.5)]  // client TRÙNG server
    public async Task BR003_D491_KHONG_log_khi_client_bang_0_hoac_trung_so_server(double diemClient)
    {
        var m = new MoiTruongPos();

        var bill = await BanAsync(m, Guid.NewGuid(), diemClient: (decimal)diemClient);

        Assert.Equal(12.5m, bill.PointsEarned);
        Assert.DoesNotContain(m.Log.Dong, d => d.NoiDung.Contains("[LOY-D491]"));
    }

    [Fact]
    public async Task BR003_A1_cong_NEM_thi_loi_lan_nguyen_instance__khong_xuat_kho__PointsEarned_khong_duoc_gan()
    {
        var m = new MoiTruongPos();
        var loi = new BusinessException(LoyaltyErrorCodes.InsufficientPoints);
        m.Cong.NemA1 = loi;

        var bat = await Assert.ThrowsAsync<BusinessException>(() => m.Ban.CreateAsync(MoiTruongPos.Don(m.KhoId, Guid.NewGuid(), HaiDong)));

        Assert.Same(loi, bat);
        Assert.Empty(m.Kho.Xuat);                       // A1 đứng TRƯỚC xuất kho: lỗi ⇒ không làm việc nặng
        Assert.Equal(0m, m.HoaDon.TatCa.Single().PointsEarned);
    }

    [Fact]
    public async Task BR003_A2_Void_goi_cong_dung_RetailReturnIds_cua_hoa_don__Huy_false_lan_2_KHONG_goi_cong()
    {
        var m = new MoiTruongPos();
        var khach = Guid.NewGuid();
        var bill = await BanAsync(m, khach);
        var p1 = await m.Tra.CreateAsync(new CreateRetailReturnDto { RetailBillId = bill.Id, Lines = [new() { Sku = "A", Quantity = 1m }] });
        var p2 = await m.Tra.CreateAsync(new CreateRetailReturnDto { RetailBillId = bill.Id, Lines = [new() { Sku = "B", Quantity = 1m }] });
        // Phiếu trả của HOÁ ĐƠN KHÁC không được lọt vào.
        var bill2 = await BanAsync(m, khach);
        await m.Tra.CreateAsync(new CreateRetailReturnDto { RetailBillId = bill2.Id, Lines = [new() { Sku = "A", Quantity = 1m }] });

        var kq = await m.Ban.VoidAsync(bill.Id, new VoidRetailBillDto { Reason = "huỷ kiểm thử" });

        Assert.True(kq.Voided);
        var a2 = Assert.Single(m.Cong.A2);
        Assert.Equal(khach, a2.CustomerId);
        Assert.Equal(bill.Id, a2.RetailBillId);
        Assert.Equal(600_000m, a2.TienHang);
        Assert.Equal(0m, a2.NoGiam);
        Assert.Equal($"POS-HUY:{bill.Number}", a2.Nguon);
        Assert.Equal(new[] { p1.Id, p2.Id }.OrderBy(x => x), a2.RetailReturnIds.OrderBy(x => x));

        // Huy() == false (đã huỷ) ⇒ KHÔNG gọi cổng, KHÔNG nhập kho lần hai.
        var nhapTruoc = m.Kho.Nhap.Count;
        var lan2 = await m.Ban.VoidAsync(bill.Id, new VoidRetailBillDto { Reason = "lần 2" });

        Assert.False(lan2.Voided);
        Assert.Single(m.Cong.A2);
        Assert.Equal(nhapTruoc, m.Kho.Nhap.Count);
    }

    [Fact]
    public async Task BR003_A2_Void_hoa_don_chua_co_phieu_tra__RetailReturnIds_rong__khach_vang_lai_CustomerId_null()
    {
        var m = new MoiTruongPos();
        var bill = await BanAsync(m, khach: null);

        await m.Ban.VoidAsync(bill.Id, new VoidRetailBillDto { Reason = "x" });

        var a2 = Assert.Single(m.Cong.A2);
        Assert.Null(a2.CustomerId);
        Assert.Empty(a2.RetailReturnIds);
    }

    [Fact]
    public async Task BR010_A3_Pos_goi_cong_dung_9_tham_so__tienHangTra_la_GoodsAmount__noGiam_la_DebtReductionAmount__T_V_Vtruoc_theo_dong()
    {
        var m = new MoiTruongPos();
        var khach = Guid.NewGuid();
        var bill = await BanAsync(m, khach, daTra: 400_000m); // tổng 600.000, trả 400.000 ⇒ nợ 200.000
        m.Cong.KetQuaA3 = () => new KetQuaDaoDiem(10m, 7m);

        var phieu = await m.Tra.CreateAsync(new CreateRetailReturnDto { RetailBillId = bill.Id, Lines = [new() { Sku = "A", Quantity = 2m }] });

        var a3 = Assert.Single(m.Cong.A3);
        Assert.Equal(khach, a3.KhachId);
        Assert.Equal(bill.Id, a3.HoaDonId);
        Assert.Equal(phieu.Id, a3.PhieuId);
        Assert.Equal(600_000m, a3.T);                 // 500.000 + 100.000 (Amount dòng)
        Assert.Equal(200_000m, a3.V);                 // A × 2
        Assert.Equal(0m, a3.VTruoc);
        Assert.Equal(phieu.GoodsAmount, a3.TienHangTra);
        Assert.Equal(200_000m, a3.TienHangTra);
        Assert.Equal(phieu.DebtReductionAmount, a3.NoGiam);
        Assert.Equal(200_000m, a3.NoGiam);
        Assert.Equal($"POS-TRA:{phieu.Number}", a3.Nguon);
        Assert.Equal(7m, phieu.PointsReversed);        // số THỰC của cổng (DiemDaDao), không phải DiemThuHoi danh nghĩa 10
    }

    [Fact]
    public async Task BR010_D491_A3_T_la_tong_Amount_dong__KHONG_phai_Subtotal_tru_DiscountTotal__khi_co_chiet_khau_tong()
    {
        var m = new MoiTruongPos();
        var bill = await BanAsync(m, Guid.NewGuid(), ckHoaDon: 60_000m); // Subtotal 600.000, chiết khấu tổng 60.000 ⇒ TienHang cho E = 540.000

        await m.Tra.CreateAsync(new CreateRetailReturnDto { RetailBillId = bill.Id, Lines = [new() { Sku = "A", Quantity = 5m }, new() { Sku = "B", Quantity = 2m }] });

        Assert.Equal(540_000m, Assert.Single(m.Cong.A1).TienHang);
        var a3 = Assert.Single(m.Cong.A3);
        Assert.Equal(600_000m, a3.T);                    // 🔑 không phải 540.000 (nếu thế V = 600.000 > T ⇒ 0015)
        Assert.Equal(600_000m, a3.V);
        Assert.Equal(0m, a3.VTruoc);
    }

    [Fact]
    public async Task BR010_A3_phieu_2_V_truoc_la_V_cua_phieu_1__V_don_dieu_giua_cac_phieu()
    {
        var m = new MoiTruongPos();
        var bill = await BanAsync(m, Guid.NewGuid());

        await m.Tra.CreateAsync(new CreateRetailReturnDto { RetailBillId = bill.Id, Lines = [new() { Sku = "A", Quantity = 2m }] });
        await m.Tra.CreateAsync(new CreateRetailReturnDto { RetailBillId = bill.Id, Lines = [new() { Sku = "A", Quantity = 3m }, new() { Sku = "B", Quantity = 2m }] });

        Assert.Equal(2, m.Cong.A3.Count);
        Assert.Equal(m.Cong.A3[0].V, m.Cong.A3[1].VTruoc);
        Assert.Equal(m.Cong.A3[1].T, m.Cong.A3[1].V);   // trả hết ⇒ V = T
    }

    [Fact]
    public async Task BR010_D491_thu_tu_chup__phieu_co_2_dong_yeu_cau_cung_dong_goc__V_truoc_KHONG_gom_phan_vua_tra()
    {
        // Hai dòng yêu cầu cùng SKU "A" (cùng dòng gốc): nếu chụp V_trước TRONG vòng CongTra thì yêu cầu thứ hai thấy phần vừa trả của yêu cầu thứ nhất.
        var m = new MoiTruongPos();
        var bill = await BanAsync(m, Guid.NewGuid(), dong: [("A", 5m, 100_000m, 0m)]);

        await m.Tra.CreateAsync(new CreateRetailReturnDto
        {
            RetailBillId = bill.Id,
            Lines = [new() { Sku = "A", Quantity = 1m }, new() { Sku = "A", Quantity = 1m }],
        });

        var a3 = Assert.Single(m.Cong.A3);
        Assert.Equal(500_000m, a3.T);
        Assert.Equal(200_000m, a3.V);
        Assert.Equal(0m, a3.VTruoc);                    // 🔑 không phải 100.000
    }

    [Fact]
    public async Task BR010_D491_phieu_sau_phieu_dau_da_tra_san__V_truoc_gom_phan_tra_truoc_nhung_khong_gom_phan_vua_tra()
    {
        var m = new MoiTruongPos();
        var bill = await BanAsync(m, Guid.NewGuid(), dong: [("A", 5m, 100_000m, 0m)]);
        await m.Tra.CreateAsync(new CreateRetailReturnDto { RetailBillId = bill.Id, Lines = [new() { Sku = "A", Quantity = 1m }] });

        await m.Tra.CreateAsync(new CreateRetailReturnDto
        {
            RetailBillId = bill.Id,
            Lines = [new() { Sku = "A", Quantity = 1m }, new() { Sku = "A", Quantity = 1m }],
        });

        var a3 = m.Cong.A3[1];
        Assert.Equal(100_000m, a3.VTruoc);               // phần phiếu 1
        Assert.Equal(300_000m, a3.V);                    // + 2 phần của phiếu 2
    }

    [Fact]
    public async Task BR010_D491_client_PointsReversed_999_khac_server__thanh_cong__PointsReversed_la_so_server__log_du_truong()
    {
        var m = new MoiTruongPos();
        var bill = await BanAsync(m, Guid.NewGuid());
        m.Cong.KetQuaA3 = () => new KetQuaDaoDiem(10m, 7m);

        var phieu = await m.Tra.CreateAsync(new CreateRetailReturnDto
        {
            RetailBillId = bill.Id, PointsReversed = 999m, Lines = [new() { Sku = "A", Quantity = 1m }],
        });

        Assert.Equal(7m, phieu.PointsReversed);
        Assert.Equal(7m, m.PhieuTra.TatCa.Single().PointsReversed);
        var log = Assert.Single(m.Log.Dong, d => d.NoiDung.Contains("[LOY-D491]"));
        Assert.Equal(LogLevel.Information, log.Muc);
        Assert.Equal(phieu.Id, log.Truong["RetailReturnId"]);
        Assert.Equal(bill.Id, log.Truong["RetailBillId"]);
        Assert.Equal(999m, log.Truong["PointsReversedClient"]);
        Assert.Equal(7m, log.Truong["PointsReversedServer"]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)] // trùng số server
    public async Task BR010_D491_KHONG_log_khi_PointsReversed_client_bang_0_hoac_trung_server(int diemClient)
    {
        var m = new MoiTruongPos();
        var bill = await BanAsync(m, Guid.NewGuid());
        m.Cong.KetQuaA3 = () => new KetQuaDaoDiem(10m, 7m);

        await m.Tra.CreateAsync(new CreateRetailReturnDto { RetailBillId = bill.Id, PointsReversed = diemClient, Lines = [new() { Sku = "A", Quantity = 1m }] });

        Assert.DoesNotContain(m.Log.Dong, d => d.NoiDung.Contains("[LOY-D491]"));
    }

    [Fact]
    public async Task BR010_A3_hoa_don_khong_khach__customerId_null_truyen_xuong_cong()
    {
        var m = new MoiTruongPos();
        var bill = await BanAsync(m, khach: null);
        m.Cong.KetQuaA3 = () => new KetQuaDaoDiem(0m, 0m);

        await m.Tra.CreateAsync(new CreateRetailReturnDto { RetailBillId = bill.Id, Lines = [new() { Sku = "A", Quantity = 1m }] });

        Assert.Null(Assert.Single(m.Cong.A3).KhachId);
    }

    [Fact]
    public async Task BR010_A3_cong_NEM_thi_loi_lan_nguyen_instance__PointsReversed_khong_duoc_gan()
    {
        var m = new MoiTruongPos();
        var bill = await BanAsync(m, Guid.NewGuid());
        var loi = new BusinessException(LoyaltyErrorCodes.InvalidReturnParameters);
        m.Cong.NemA3 = loi;

        var bat = await Assert.ThrowsAsync<BusinessException>(
            () => m.Tra.CreateAsync(new CreateRetailReturnDto { RetailBillId = bill.Id, Lines = [new() { Sku = "A", Quantity = 1m }] }));

        Assert.Same(loi, bat);
        Assert.Equal(0m, m.PhieuTra.TatCa.Single().PointsReversed);
    }

    // ═══ 4. RANH GIỚI MODULE + REFLECTION ════════════════════════════════════════════════════════

    private static string GocRepo()
    {
        var thuMuc = new DirectoryInfo(AppContext.BaseDirectory);
        while (thuMuc is not null && !File.Exists(Path.Combine(thuMuc.FullName, "eCommerce.slnx")))
        {
            thuMuc = thuMuc.Parent;
        }

        Assert.NotNull(thuMuc);
        return thuMuc!.FullName;
    }

    private static readonly Assembly PosApplication = typeof(RetailBillAppService).Assembly;
    private static readonly Assembly PosDomain = typeof(RetailBill).Assembly;

    [Fact]
    public void TC52_Pos_Application_chi_tham_chieu_Loyalty_Application_Contracts__khong_Loyalty_Domain_khong_Loyalty_Application()
    {
        var tep = Path.Combine(GocRepo(), "modules", "Pos", "eCommerce.Pos.Application", "eCommerce.Pos.Application.csproj");
        var refs = XDocument.Load(tep).Descendants("ProjectReference")
            .Select(x => Path.GetFileNameWithoutExtension(((string)x.Attribute("Include")!).Replace('\\', '/'))).ToArray();

        Assert.Contains("eCommerce.Loyalty.Application.Contracts", refs);
        Assert.DoesNotContain("eCommerce.Loyalty.Domain", refs);
        Assert.DoesNotContain("eCommerce.Loyalty.Application", refs);

        foreach (var asm in new[] { PosApplication, PosDomain })
        {
            var daBienDich = asm.GetReferencedAssemblies().Select(a => a.Name!).ToArray();
            Assert.DoesNotContain("eCommerce.Loyalty.Domain", daBienDich);
            Assert.DoesNotContain("eCommerce.Loyalty.Application", daBienDich);
        }
    }

    [Fact]
    public void TC52_Pos_khong_co_field_property_tham_so_ctor_hay_method_kieu_ICustomerLedger()
    {
        const BindingFlags tatCa = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var vi = new List<string>();
        foreach (var kieu in PosApplication.GetTypes().Concat(PosDomain.GetTypes()))
        {
            vi.AddRange(kieu.GetFields(tatCa).Where(f => f.FieldType == typeof(eCommerce.Customers.ICustomerLedger)).Select(f => $"{kieu.Name}.{f.Name}"));
            vi.AddRange(kieu.GetProperties(tatCa).Where(p => p.PropertyType == typeof(eCommerce.Customers.ICustomerLedger)).Select(p => $"{kieu.Name}.{p.Name}"));
            vi.AddRange(kieu.GetConstructors(tatCa).Where(c => c.GetParameters().Any(p => p.ParameterType == typeof(eCommerce.Customers.ICustomerLedger))).Select(_ => $"{kieu.Name}..ctor"));
            vi.AddRange(kieu.GetMethods(tatCa).Where(m => m.GetParameters().Any(p => p.ParameterType == typeof(eCommerce.Customers.ICustomerLedger))).Select(m => $"{kieu.Name}.{m.Name}"));
        }

        Assert.Empty(vi);
    }

    [Fact]
    public void TC52_modules_ngoai_Customers_va_Loyalty_khong_con_goi_ICustomerLedger_trong_ma_khong_phai_chu_thich()
    {
        var goc = Path.Combine(GocRepo(), "modules");
        var phamQuy = new List<string>();
        foreach (var tep in Directory.EnumerateFiles(goc, "*.cs", SearchOption.AllDirectories))
        {
            var tuongDoi = Path.GetRelativePath(goc, tep).Replace('\\', '/');
            if (tuongDoi.StartsWith("Customers/", StringComparison.Ordinal) || tuongDoi.StartsWith("Loyalty/", StringComparison.Ordinal)
                || tuongDoi.Contains("/bin/", StringComparison.Ordinal) || tuongDoi.Contains("/obj/", StringComparison.Ordinal))
            {
                continue;
            }

            var ma = Regex.Replace(File.ReadAllText(tep), @"/\*.*?\*/|//[^\r\n]*", string.Empty, RegexOptions.Singleline);
            if (ma.Contains("ICustomerLedger", StringComparison.Ordinal))
            {
                phamQuy.Add(tuongDoi);
            }
        }

        Assert.Empty(phamQuy);
    }

    [Fact]
    public void BR018_Pos_Application_moi_kieu_cu_the_IRemoteService_phai_co_Authorize_cap_class_hoac_RemoteService_tat()
    {
        // arch §3.1: quét `eCommerce.Pos.Application` + `Loyalty.Application`. Kiểu CŨ của Pos vi phạm (nếu có) là nợ có chủ `Pos`/ORCH — KHÔNG nới test:
        // danh sách `NoCoChu` dưới đây phải RỖNG; nếu xuất hiện vi phạm thì test ĐỎ và liệt kê tên.
        string[] noCoChu = [];
        var viPham = PosApplication.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IRemoteService).IsAssignableFrom(t))
            .Where(t => t.GetCustomAttribute<AuthorizeAttribute>(inherit: true) is null
                        && t.GetCustomAttribute<RemoteServiceAttribute>(inherit: true) is not { IsEnabled: false })
            .Select(t => t.FullName!)
            .Except(noCoChu)
            .ToArray();

        Assert.Empty(viPham);
    }

    [Fact]
    public void BR018_ILoyaltyEarnGateway_khong_phai_IRemoteService_nen_Pos_goi_in_process_khong_sinh_route()
    {
        Assert.False(typeof(IRemoteService).IsAssignableFrom(typeof(ILoyaltyEarnGateway)));
        Assert.False(typeof(IApplicationService).IsAssignableFrom(typeof(ILoyaltyEarnGateway)));
    }

    [Fact]
    public void BR003_RetailBillAppService_va_RetailReturnAppService_ctor_nhan_ILoyaltyEarnGateway__khong_ICustomerLedger()
    {
        var ban = typeof(RetailBillAppService).GetConstructors().Single().GetParameters().Select(p => p.ParameterType).ToArray();
        var tra = typeof(RetailReturnAppService).GetConstructors().Single().GetParameters().Select(p => p.ParameterType).ToArray();

        Assert.Contains(typeof(ILoyaltyEarnGateway), ban);
        Assert.Contains(typeof(Volo.Abp.Domain.Repositories.IRepository<RetailReturn, Guid>), ban);
        Assert.Contains(typeof(ILoyaltyEarnGateway), tra);
        Assert.DoesNotContain(typeof(eCommerce.Customers.ICustomerLedger), ban);
        Assert.DoesNotContain(typeof(eCommerce.Customers.ICustomerLedger), tra);
    }
}
