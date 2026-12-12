using eCommerce.Application.Contracts.Pos;
using eCommerce.Application.Pos;
using eCommerce.Customers;
using eCommerce.Inventory;
using eCommerce.Loyalty;
using eCommerce.Pos;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `LOY-001` lát `2b-4` — **CR POS trên hạ tầng THẬT** (ABP UoW + EF Core + PostgreSQL 17 + Redis 7): `RetailBillAppService`/`RetailReturnAppService`
/// do chính test dựng (repo/gateway THẬT lấy từ DI của Host), chỉ thay `IPosStockGateway` bằng bản giả (Inventory cần tồn/kho riêng, ngoài phạm vi).
/// Phủ `TC-53` (a)–(g), `TC-48` (POS: rollback cả điểm + lô + hoá đơn/phiếu), `D-491` ⑥ (i)(ii)(iii), `TC-26`, `TC-27`-liên quan.
///
/// ⏸ **Hoãn có lý do:** HTTP `/api/v1/pos/*` + `[Authorize]` (`Pos.Sell`/`Pos.Void`/`Pos.Return`) và Inventory thật (tồn/kho) — cần seed kho/SP/người dùng; quyền
/// không đổi ở lát này (chỉ đổi cổng điểm) và đã có probe WP-06. `TC-49` (10.000 bút toán, đối soát) thuộc job đối soát lát `2c`.
/// </summary>
[Collection("loyalty-host")]
public class PostgreSqlLoyaltyPosCrTests(LoyaltyHostFixture ha)
{
    // ── tiện ích ────────────────────────────────────────────────────────────────────────────────

    private sealed class KhoQa : IPosStockGateway
    {
        public Exception? NemKhiXuat { get; set; }

        public Task<Guid> XuatBanLeAsync(Guid warehouseId, string number, string retailBillNumber, IReadOnlyCollection<PosStockLine> lines, DateTime atUtc, string? note = null)
            => NemKhiXuat is not null ? throw NemKhiXuat : Task.FromResult(Guid.NewGuid());

        public Task<Guid> NhapHangTraAsync(Guid warehouseId, string number, string retailBillNumber, IReadOnlyCollection<PosStockLine> lines, DateTime atUtc, string? note = null)
            => Task.FromResult(Guid.NewGuid());
    }

    private async Task<T> TrongUowAsync<T>(Func<IServiceProvider, Task<T>> viec, bool commit = true)
    {
        using var pham = ha.Di.CreateScope();
        var sp = pham.ServiceProvider;
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        var kq = await viec(sp);
        if (commit)
        {
            await uow.CompleteAsync();
        }

        return kq;
    }

    private static RetailBillAppService TaoBan(IServiceProvider sp, IPosStockGateway kho)
        => new(
            sp.GetRequiredService<IRepository<RetailBill, Guid>>(),
            sp.GetRequiredService<IRepository<RetailBillLine, Guid>>(),
            sp.GetRequiredService<IRepository<RetailBillPayment, Guid>>(),
            sp.GetRequiredService<IRepository<CashSession, Guid>>(),
            kho,
            sp.GetRequiredService<IRepository<RetailReturn, Guid>>(),
            sp.GetRequiredService<ILoyaltyEarnGateway>(),
            sp.GetRequiredService<IDataScopeResolver>())
        {
            LazyServiceProvider = sp.GetRequiredService<IAbpLazyServiceProvider>(),
        };

    private static RetailReturnAppService TaoTra(IServiceProvider sp, IPosStockGateway kho)
        => new(
            sp.GetRequiredService<IRepository<RetailReturn, Guid>>(),
            sp.GetRequiredService<IRepository<RetailReturnLine, Guid>>(),
            sp.GetRequiredService<IRepository<RetailBill, Guid>>(),
            sp.GetRequiredService<IRepository<RetailBillLine, Guid>>(),
            sp.GetRequiredService<IRepository<CashSession, Guid>>(),
            kho,
            sp.GetRequiredService<ILoyaltyEarnGateway>())
        {
            LazyServiceProvider = sp.GetRequiredService<IAbpLazyServiceProvider>(),
        };

    private async Task<long> DemAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private async Task<decimal> SoAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        return Convert.ToDecimal(await cmd.ExecuteScalarAsync());
    }

    private async Task DatRuleAsync(decimal rate = 0.0001m)
    {
        await using (var cmd = ha.Nguon.CreateCommand("""delete from "LoyProgramRules" """))
        {
            await cmd.ExecuteNonQueryAsync();
        }

        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<LoyaltyProgramRule, Guid>>().InsertAsync(
                new LoyaltyProgramRule(Guid.NewGuid(), "qa-pos", rate, 10m, 50, null, new DateOnly(2026, 1, 1)), autoSave: true);
            return true;
        });
    }

    private async Task<Guid> TaoKhachAsync()
    {
        var id = Guid.NewGuid();
        await TrongUowAsync(async sp =>
        {
            var khach = new Customer(id, "QA Pos", $"{id:N}@example.com", "0912345678");
            khach.KichHoat();
            await sp.GetRequiredService<IRepository<Customer, Guid>>().InsertAsync(khach, autoSave: true);
            return true;
        });
        return id;
    }

    private async Task<Guid> MoCaAsync()
    {
        var kho = Guid.NewGuid();
        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<CashSession, Guid>>().InsertAsync(
                new CashSession(Guid.NewGuid(), "CA-" + Guid.NewGuid().ToString("N")[..10], kho, null, 0m, DateTime.UtcNow), autoSave: true);
            return true;
        });
        return kho;
    }

    private async Task<Customer> KhachAsync(Guid id)
        => await TrongUowAsync(sp => sp.GetRequiredService<IRepository<Customer, Guid>>().GetAsync(id));

    private async Task<string[]> KhoaLoyaltyAsync()
    {
        var ra = await ha.MoiTruong.RedisCliAsync("--scan", "--pattern", "*loyalty:*");
        return ra.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static CreateRetailBillDto Don(
        Guid kho, Guid? khach, (string Sku, decimal Sl, decimal Gia, decimal Ck)[] dong,
        decimal ckHoaDon = 0m, decimal diemDung = 0m, decimal daTra = -1m, decimal diemClient = 0m, Guid? clientBillId = null)
    {
        var tong = dong.Sum(d => d.Sl * d.Gia - d.Ck) - ckHoaDon - TinhTienHoaDon.QuyDoiDiem(diemDung);
        var thu = daTra < 0m ? tong : daTra;
        return new CreateRetailBillDto
        {
            ClientBillId = clientBillId ?? Guid.NewGuid(),
            WarehouseId = kho,
            CustomerId = khach,
            DiscountAmount = ckHoaDon,
            PointsUsed = diemDung,
            PointsEarned = diemClient,
            DueDateUtc = thu < tong ? DateTime.UtcNow.AddDays(7) : null,
            Lines = dong.Select(d => new CreateRetailBillLineDto { Sku = d.Sku, Quantity = d.Sl, UnitPrice = d.Gia, DiscountAmount = d.Ck }).ToList(),
            Payments = thu > 0m ? [new CreateRetailBillPaymentDto { Method = RetailPaymentMethod.Cash, Amount = thu }] : [],
        };
    }

    private Task<RetailBillDto> BanAsync(CreateRetailBillDto dto, KhoQa? kho = null, bool commit = true)
        => TrongUowAsync(async sp => (await TaoBan(sp, kho ?? new KhoQa()).CreateAsync(dto)).Bill, commit);

    private Task<RetailReturnDto> TraAsync(Guid billId, decimal diemClient = 0m, bool commit = true, params (string Sku, decimal Sl)[] dong)
        => TrongUowAsync(sp => TaoTra(sp, new KhoQa()).CreateAsync(new CreateRetailReturnDto
        {
            RetailBillId = billId,
            PointsReversed = diemClient,
            Lines = dong.Select(d => new CreateRetailReturnLineDto { Sku = d.Sku, Quantity = d.Sl }).ToList(),
        }), commit);

    private Task<bool> HuyAsync(Guid billId)
        => TrongUowAsync(async sp => (await TaoBan(sp, new KhoQa()).VoidAsync(billId, new VoidRetailBillDto { Reason = "qa huỷ" })).Voided);

    private Task<decimal> TongLoAsync(Guid khach)
        => SoAsync("""select coalesce(sum("RemainingAmount"),0) from "LoyCreditLots" where "AccountId" in (select "Id" from "LoyAccounts" where "CustomerId" = $1)""", khach);

    private Task<decimal> TongThuHoiAsync(Guid khach)
        => SoAsync("""select coalesce(sum(-"AmountDelta"),0) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 3""", khach);

    // ═══ TC-53 (a)–(g) ══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task TC53_ab_c_POS_ban_25_diem__tieu_10__huy__client_PointsEarned_sai_bi_bo_qua__so_lo_ve_truoc_hoa_don()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var kho = await MoCaAsync();

        // (a) bán 250.000 ₫ ⇒ 25 điểm; client gửi PointsEarned = 999 (sai) ⇒ bỏ qua.
        var b1 = await BanAsync(Don(kho, khach, [("A", 5m, 50_000m, 0m)], diemClient: 999m));
        Assert.Equal(25m, b1.PointsEarned);
        Assert.Equal(25m, await SoAsync("""select "PointsEarned" from "PosRetailBills" where "Id" = $1""", b1.Id));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 0""", khach));
        Assert.Equal(25m, await TongLoAsync(khach));
        Assert.Equal(25m, (await KhachAsync(khach)).Points);

        // (b) tiêu 10 + tích: hoá đơn 100.000 ₫ (10 điểm) dùng 10 điểm.
        var b2 = await BanAsync(Don(kho, khach, [("B", 2m, 50_000m, 0m)], diemDung: 10m));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyConsumptions" where "RedemptionId" in (select "Id" from "LoyRedemptions" where "RetailBillId" = $1)""", b2.Id));
        Assert.Equal(25m + b2.PointsEarned - 10m, await TongLoAsync(khach)); // Σ lô = Points
        Assert.Equal(await TongLoAsync(khach), (await KhachAsync(khach)).Points);

        // (c) huỷ hoá đơn 2: VoidRedeem + Reversal; Σ lô = trạng thái TRƯỚC hoá đơn 2 = 25.
        Assert.True(await HuyAsync(b2.Id));
        Assert.Equal(25m, await TongLoAsync(khach));
        Assert.Equal(25m, (await KhachAsync(khach)).Points);
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 2""", khach));
        Assert.Equal(b2.PointsEarned, await TongThuHoiAsync(khach));
        Assert.Equal(3, await SoAsync("""select "Status" from "LoyRedemptions" where "RetailBillId" = $1""", b2.Id)); // Voided
        Assert.Empty(await KhoaLoyaltyAsync());

        // TC-26: lịch sử còn nguyên (0 DELETE) — Redeem gốc vẫn ở sổ cái.
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 1""", khach));
    }

    [Fact]
    public async Task TC53_d_POS_tra_mot_phan__client_PointsReversed_sai_bi_bo_qua__PosRetailReturns_ghi_so_server__Reversal_RetailReturn()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var kho = await MoCaAsync();
        var bill = await BanAsync(Don(kho, khach, [("A", 6m, 100_000m, 0m)])); // 600.000 ⇒ E = 60

        var phieu = await TraAsync(bill.Id, diemClient: 999m, dong: [("A", 2m)]); // trả 200.000/600.000 ⇒ 20

        Assert.Equal(20m, phieu.PointsReversed);
        Assert.Equal(20m, await SoAsync("""select "PointsReversed" from "PosRetailReturns" where "Id" = $1""", phieu.Id));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "ReferenceType" = 'RetailReturn' and "ReferenceId" = $2""", khach, phieu.Id.ToString("D")));
        Assert.Equal(40m, (await KhachAsync(khach)).Points);
        Assert.Equal(40m, await TongLoAsync(khach));       // Σ lô giảm đúng DiemDaDao
        Assert.Equal(400_000m, (await KhachAsync(khach)).AccumulatedAmount); // sổ khách giảm GoodsAmount
    }

    [Fact]
    public async Task TC53_e_rule_EarningRate_0__0_Earn_0_lo__so_khach_van_ghi_tien_tich_luy()
    {
        await DatRuleAsync(rate: 0m);
        var khach = await TaoKhachAsync();
        var kho = await MoCaAsync();

        var bill = await BanAsync(Don(kho, khach, [("A", 1m, 300_000m, 0m)]));

        Assert.Equal(0m, bill.PointsEarned);
        Assert.Equal(0, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach));
        Assert.Equal(0m, await TongLoAsync(khach));
        Assert.Equal(300_000m, (await KhachAsync(khach)).AccumulatedAmount);
    }

    [Fact]
    public async Task TC53_f_POS_tra_hang_hoa_don_E_bang_0_co_no__0_Reversal__so_khach_giam_tien_tich_luy_theo_GoodsAmount_va_no_theo_noGiam()
    {
        await DatRuleAsync(rate: 0m);
        var khach = await TaoKhachAsync();
        var kho = await MoCaAsync();
        var bill = await BanAsync(Don(kho, khach, [("A", 4m, 100_000m, 0m)], daTra: 100_000m)); // 400.000, trả 100.000 ⇒ nợ 300.000
        var truoc = await KhachAsync(khach);
        Assert.Equal(300_000m, truoc.DebtBalance);

        var phieu = await TraAsync(bill.Id, dong: [("A", 1m)]); // GoodsAmount 100.000, giảm nợ 100.000

        Assert.Equal(0m, phieu.PointsReversed);
        Assert.Equal(0, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach));
        var sau = await KhachAsync(khach);
        Assert.Equal(300_000m, sau.AccumulatedAmount);
        Assert.Equal(phieu.DebtReductionAmount, truoc.DebtBalance - sau.DebtBalance);
        Assert.Equal(200_000m, sau.DebtBalance);
    }

    [Fact]
    public async Task TC53_g_POS_tra_mot_phan_roi_huy__Sigma_Reversal_bang_E__khong_dao_hai_lan__diem_cua_hoa_don_khac_khong_bi_dao_lan()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var kho = await MoCaAsync();
        await BanAsync(Don(kho, khach, [("X", 1m, 150_000m, 0m)])); // hoá đơn KHÁC: 15 điểm — không được bị đụng
        var bill = await BanAsync(Don(kho, khach, [("A", 6m, 100_000m, 0m)])); // E = 60
        await TraAsync(bill.Id, dong: [("A", 2m)]); // thu 20

        Assert.True(await HuyAsync(bill.Id));

        Assert.Equal(60m, await SoAsync(
            """select coalesce(sum(-"AmountDelta"),0) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 3 and "ReferenceType" in ('RetailReturn','RetailBillVoid')""", khach));
        Assert.Equal(15m, (await KhachAsync(khach)).Points);   // 🔑 huỷ chỉ đảo E_còn = 40 (không đảo lại 20 đã thu ⇒ không ăn vào 15 điểm khác)
        Assert.Equal(15m, await TongLoAsync(khach));
        // 📌 KHÔNG khẳng định `AccumulatedAmount`: huỷ-sau-trả vẫn đảo `tienHang` TOÀN PHẦN ở Pos (nợ có chủ `Pos`, arch §3.1 A2 ⚠️, `D-491` (3)) — ngoài phạm vi điểm.
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "ReferenceType" = 'RetailBillVoid'""", khach));
        Assert.Equal(-40m, await SoAsync("""select "AmountDelta" from "LoyLedgerEntries" where "CustomerId" = $1 and "ReferenceType" = 'RetailBillVoid'""", khach));
    }

    [Fact]
    public async Task D491_iv_phieu_co_2_dong_yeu_cau_cung_dong_goc__V_truoc_khong_gom_phan_vua_tra__thu_hoi_dung_20_khong_phai_10()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var kho = await MoCaAsync();
        var bill = await BanAsync(Don(kho, khach, [("A", 6m, 100_000m, 0m)])); // T = 600.000, E = 60

        var phieu = await TraAsync(bill.Id, dong: [("A", 1m), ("A", 1m)]);      // V = 200.000, V_trước = 0 ⇒ 20

        Assert.Equal(20m, phieu.PointsReversed);
        Assert.Equal(40m, (await KhachAsync(khach)).Points);
    }

    // ═══ D-491 ⑥ (i)(ii)(iii) end-to-end ═══════════════════════════════════════════════════════

    [Fact]
    public async Task D491_i_chiet_khau_DONG__tra_het_qua_2_phieu__Sigma_thu_hoi_bang_E__0_lan_0015()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var kho = await MoCaAsync();
        var bill = await BanAsync(Don(kho, khach, [("A", 2m, 100_000m, 20_000m), ("B", 3m, 50_000m, 0m)])); // T = 330.000 ⇒ E = 33
        Assert.Equal(33m, bill.PointsEarned);

        await TraAsync(bill.Id, dong: [("A", 1m), ("B", 1m)]);
        await TraAsync(bill.Id, dong: [("A", 1m), ("B", 2m)]); // không ném 0015

        Assert.Equal(33m, await TongThuHoiAsync(khach));
        Assert.Equal(0m, (await KhachAsync(khach)).Points);
    }

    [Fact]
    public async Task D491_ii_chiet_khau_TONG__tra_het_qua_2_phieu__Sigma_thu_hoi_bang_E_tren_TienHang_sau_chiet_khau()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var kho = await MoCaAsync();
        var bill = await BanAsync(Don(kho, khach, [("A", 2m, 100_000m, 0m), ("B", 3m, 50_000m, 0m)], ckHoaDon: 33_000m)); // E trên 317.000 = 31,7
        Assert.Equal(31.7m, bill.PointsEarned);

        await TraAsync(bill.Id, dong: [("A", 2m)]);
        await TraAsync(bill.Id, dong: [("B", 3m)]);

        Assert.Equal(31.7m, await TongThuHoiAsync(khach));
        Assert.Equal(0m, (await KhachAsync(khach)).Points);
    }

    [Fact]
    public async Task D491_iii_SL_le_decimal_18_3__tra_3_lan__khong_0015__Sigma_thu_hoi_bang_E()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var kho = await MoCaAsync();
        var bill = await BanAsync(Don(kho, khach, [("KG", 3.333m, 30_003m, 0m)])); // Amount = 99.999,999 → làm tròn; E = Floor2(Amount × 0,0001)
        var e = bill.PointsEarned;
        Assert.True(e > 0m);

        for (var lan = 0; lan < 3; lan++)
        {
            await TraAsync(bill.Id, dong: [("KG", 1.111m)]); // 3 × 1,111 = 3,333
        }

        Assert.Equal(e, await TongThuHoiAsync(khach));
        Assert.Equal(3, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "ReferenceType" = 'RetailReturn'""", khach));
        Assert.Equal(0m, (await KhachAsync(khach)).Points);
    }

    // ═══ TC-48 (POS): cùng UoW ⇒ rollback cả điểm, lô, chứng từ ═══════════════════════════════════════

    [Fact]
    public async Task TC48_a_POS_ban__xuat_kho_NEM_sau_khi_cong_diem_da_ghi__rollback_ca_diem_lo_va_hoa_don__khoa_nha()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var kho = await MoCaAsync();
        var clientId = Guid.NewGuid();
        var loi = new InvalidOperationException("kho hỏng (giả lập)");

        var bat = await Assert.ThrowsAsync<InvalidOperationException>(
            () => BanAsync(Don(kho, khach, [("A", 5m, 50_000m, 0m)], clientBillId: clientId), new KhoQa { NemKhiXuat = loi }));

        Assert.Same(loi, bat);
        Assert.Equal(0, await DemAsync("""select count(*) from "PosRetailBills" where "ClientBillId" = $1""", clientId));  // hoá đơn không lưu
        Assert.Equal(0, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach));      // 0 Earn
        Assert.Equal(0m, await TongLoAsync(khach));                                                                          // 0 lô
        var k = await KhachAsync(khach);
        Assert.Equal((0m, 0m), (k.Points, k.AccumulatedAmount));                                                             // sổ khách không đổi
        Assert.Empty(await KhoaLoyaltyAsync());
    }

    [Fact]
    public async Task TC48_c_POS_tra_hang__UoW_bo_sau_khi_cong_A3_da_ghi__rollback_Reversal_lo_phieu_va_ReturnedQuantity()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var kho = await MoCaAsync();
        var bill = await BanAsync(Don(kho, khach, [("A", 6m, 100_000m, 0m)])); // E = 60
        var phieuTruoc = await DemAsync("""select count(*) from "PosRetailReturns" where "RetailBillId" = $1""", bill.Id);

        await TraAsync(bill.Id, commit: false, dong: [("A", 2m)]); // `using` thoát không Complete ⇒ rollback

        Assert.Equal(phieuTruoc, await DemAsync("""select count(*) from "PosRetailReturns" where "RetailBillId" = $1""", bill.Id));
        Assert.Equal(0, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 3""", khach));
        Assert.Equal(60m, (await KhachAsync(khach)).Points);
        Assert.Equal(60m, await TongLoAsync(khach));
        Assert.Equal(0m, await SoAsync("""select "ReturnedQuantity" from "PosRetailBillLines" where "RetailBillId" = $1""", bill.Id));
        Assert.Empty(await KhoaLoyaltyAsync());
    }

    [Fact]
    public async Task TC48_b_POS_ban_gui_lai_cung_ClientBillId__khong_goi_cong_lan_hai__dung_1_Earn_1_lo()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var kho = await MoCaAsync();
        var dto = Don(kho, khach, [("A", 5m, 50_000m, 0m)]);

        var lan1 = await BanAsync(dto);
        var lan2 = await TrongUowAsync(sp => TaoBan(sp, new KhoQa()).CreateAsync(dto));

        Assert.True(lan2.AlreadyExisted);
        Assert.Equal(lan1.Id, lan2.Bill.Id);
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 0""", khach));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyCreditLots" where "AccountId" in (select "Id" from "LoyAccounts" where "CustomerId" = $1)""", khach));
        Assert.Equal(25m, (await KhachAsync(khach)).Points);
        Assert.Equal(250_000m, (await KhachAsync(khach)).AccumulatedAmount); // sổ khách KHÔNG bị gọi lần hai (không cộng kép tiền tích luỹ)
    }
}
