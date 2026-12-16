using eCommerce.Customers;
using eCommerce.Loyalty;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `LOY-001` lát `2c` **lượt ①** (`N225`, vai `qa`) — **5 method ĐỌC của `LoyaltyAppService` trên hạ tầng THẬT** (ABP + EF Core + PostgreSQL 17):
/// phần mà unit (LINQ-to-objects) không chứng minh được — dịch `GroupBy`/`Sum`/`Contains`/`OrderBy…ThenBy…`/`Take` sang SQL, kiểu `timestamptz`,
/// enum lưu `int`, và ràng buộc DB. App service do test dựng bằng `ActivatorUtilities` (không qua proxy `[Authorize]`; quyền ở `PostgreSqlLoyaltyHttpTests`).
/// 📌 DB dùng chung với các ca `loyalty-host` (chạy tuần tự): mỗi ca tự đặt rule, dùng khách riêng, dọn dữ liệu quét tenant của mình.
/// </summary>
[Collection("loyalty-host")]
public class PostgreSqlLoyaltyDocTests(LoyaltyHostFixture ha)
{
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

    /// <summary>Chạy một lời gọi đọc qua app service THẬT (repo/EF/DB thật) trong một UoW riêng.</summary>
    private Task<T> DocAsync<T>(Func<LoyaltyAppService, Task<T>> viec)
        => TrongUowAsync(sp => viec(ActivatorUtilities.CreateInstance<LoyaltyAppService>(sp)), commit: false);

    private async Task ExecAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<long> DemAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private async Task DatRuleAsync(decimal min = 10m, int phanTram = 50, int? hanNgay = null)
    {
        await ExecAsync("""delete from "LoyProgramRules" """);
        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<LoyaltyProgramRule, Guid>>().InsertAsync(
                new LoyaltyProgramRule(Guid.NewGuid(), "qa-doc", 0.0001m, min, phanTram, hanNgay, new DateOnly(2026, 1, 1)), autoSave: true);
            return true;
        });
    }

    private async Task XoaRuleAsync() => await ExecAsync("""delete from "LoyProgramRules" """);

    private async Task<Guid> TaoKhachAsync(decimal diem)
    {
        var id = Guid.NewGuid();
        await TrongUowAsync(async sp =>
        {
            var khach = new Customer(id, "QA Doc", $"{id:N}@example.com", "0912345678");
            khach.KichHoat();
            if (diem > 0m)
            {
                khach.GhiNhanMuaHang(0m, diemTich: diem, diemSuDung: 0m, noTang: 0m);
            }

            await sp.GetRequiredService<IRepository<Customer, Guid>>().InsertAsync(khach, autoSave: true);
            return true;
        });
        return id;
    }

    private async Task<Guid> TaoTaiKhoanAsync(Guid khachId)
    {
        var id = Guid.NewGuid();
        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<LoyaltyAccount, Guid>>().InsertAsync(new LoyaltyAccount(id, null, khachId), autoSave: true);
            return true;
        });
        return id;
    }

    /// <summary>Một lô điểm: cần bút toán `Earn` thật làm nguồn (FK trong module) rồi lô.</summary>
    private async Task ThemLoAsync(Guid khachId, Guid taiKhoanId, decimal soDiem, DateTime? hanUtc)
    {
        await TrongUowAsync(async sp =>
        {
            var earn = LoyaltyPointLedgerEntry.Create(
                Guid.NewGuid(), null, taiKhoanId, khachId, LoyaltyLedgerEntryType.Earn, soDiem, soDiem, "RetailBill", Guid.NewGuid().ToString("N"), null, DateTime.UtcNow.AddDays(-60));
            await sp.GetRequiredService<IRepository<LoyaltyPointLedgerEntry, Guid>>().InsertAsync(earn, autoSave: true);
            await sp.GetRequiredService<IRepository<LoyaltyPointCreditLot, Guid>>().InsertAsync(
                new LoyaltyPointCreditLot(Guid.NewGuid(), null, taiKhoanId, earn.Id, soDiem, DateTime.UtcNow.AddDays(-60), hanUtc), autoSave: true);
            return true;
        });
    }

    // ═══ GET balance ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR003_Balance_that__chua_co_account_HasAccount_false_roi_co_account_ExpiringSoon_tu_PG_loai_lo_het_han_va_lo_xa()
    {
        var khach = await TaoKhachAsync(80m);

        var truoc = await DocAsync(d => d.GetBalanceAsync(khach));
        Assert.Equal((80m, false, null, 0m), (truoc.Balance, truoc.HasAccount, truoc.Status, truoc.ExpiringSoon));

        var tk = await TaoTaiKhoanAsync(khach);
        await ThemLoAsync(khach, tk, 5m, DateTime.UtcNow.AddDays(10));   // sắp hết hạn
        await ThemLoAsync(khach, tk, 7m, DateTime.UtcNow.AddDays(29));   // sắp hết hạn
        await ThemLoAsync(khach, tk, 11m, DateTime.UtcNow.AddDays(31));  // quá cửa sổ 30 ngày
        await ThemLoAsync(khach, tk, 13m, DateTime.UtcNow.AddDays(-1));  // đã hết hạn chưa quét
        await ThemLoAsync(khach, tk, 17m, null);                         // không hạn

        var sau = await DocAsync(d => d.GetBalanceAsync(khach));

        Assert.Equal(80m, sau.Balance);          // Customer.Points, không phải Σ lô
        Assert.True(sau.HasAccount);
        Assert.Equal("Active", sau.Status);
        Assert.Equal(12m, sau.ExpiringSoon);
        Assert.Equal(30, sau.ExpiringSoonWindowDays);
    }

    [Fact]
    public async Task TC_Balance_that__khach_khong_ton_tai_NEM_0004()
    {
        var loi = await Assert.ThrowsAsync<BusinessException>(() => DocAsync(d => d.GetBalanceAsync(Guid.NewGuid())));

        Assert.Equal(LoyaltyErrorCodes.AccountNotFound, loi.Code);
    }

    [Fact]
    public async Task TC_Balance_that__khach_da_xoa_mem_thi_0004_khong_lo_khach_da_xoa()
    {
        var khach = await TaoKhachAsync(5m);
        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<Customer, Guid>>().DeleteAsync(khach, autoSave: true);
            return true;
        });

        var loi = await Assert.ThrowsAsync<BusinessException>(() => DocAsync(d => d.GetBalanceAsync(khach)));

        Assert.Equal(LoyaltyErrorCodes.AccountNotFound, loi.Code);
    }

    // ═══ GET ledger ═════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR004_Ledger_that__OccurredAtUtc_giam_dan_tie_break_CreationTime_roi_Id__asc_dao_nguoc__phan_trang_va_Total()
    {
        var khach = await TaoKhachAsync(10m);
        var tk = await TaoTaiKhoanAsync(khach);
        var t = DateTime.UtcNow.AddDays(-2);
        // 4 dòng cùng OccurredAtUtc (Earn, ReferenceId khác nhau); CreationTime/Id đặt tay để khoá tie-break.
        var ids = new[]
        {
            Guid.Parse("00000000-0000-0000-0000-000000000001"), Guid.Parse("00000000-0000-0000-0000-000000000002"),
            Guid.Parse("00000000-0000-0000-0000-000000000003"), Guid.Parse("00000000-0000-0000-0000-000000000004")
        };
        // Id thật phải duy nhất toàn bảng ⇒ gắn tiền tố ngẫu nhiên nhưng GIỮ thứ tự so sánh theo byte đầu.
        var tien = Guid.NewGuid().ToString("N")[..8];
        var thuc = ids.Select((g, i) => Guid.Parse($"{tien}-0000-0000-0000-00000000000{i + 1}")).ToArray();
        var tao = DateTime.UtcNow.AddHours(-5);
        var cacLop = new[] { tao, tao.AddMinutes(1), tao.AddMinutes(2), tao.AddMinutes(2) }; // c & d cùng CreationTime
        for (var i = 0; i < 4; i++)
        {
            await ExecAsync(
                """
                insert into "LoyLedgerEntries"
                  ("Id","TenantId","AccountId","CustomerId","EntryType","AmountDelta","BalanceAfter","ReferenceType","ReferenceId","OccurredAtUtc","ExtraProperties","ConcurrencyStamp","CreationTime")
                values ($1, null, $2, $3, 0, 1, 10, 'RetailBill', $4, $5, '{}', 'x', $6)
                """,
                thuc[i], tk, khach, "qa-doc-" + i + Guid.NewGuid().ToString("N"), t, cacLop[i]);
        }

        // + một dòng MỚI HƠN (OccurredAtUtc lớn hơn) và một của khách khác (không được lẫn).
        var khac = await TaoKhachAsync(1m);
        var tkKhac = await TaoTaiKhoanAsync(khac);
        await ExecAsync(
            """
            insert into "LoyLedgerEntries"
              ("Id","TenantId","AccountId","CustomerId","EntryType","AmountDelta","BalanceAfter","ReferenceType","ReferenceId","OccurredAtUtc","ExtraProperties","ConcurrencyStamp","CreationTime")
            values (gen_random_uuid(), null, $1, $2, 0, 1, 1, 'RetailBill', $3, $4, '{}', 'x', now())
            """,
            tkKhac, khac, "qa-doc-khac" + Guid.NewGuid().ToString("N"), t);

        var giam = await DocAsync(d => d.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = khach }));
        var tang = await DocAsync(d => d.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = khach, Sorting = "OccurredAtUtc asc" }));
        var trang2 = await DocAsync(d => d.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = khach, SkipCount = 2, MaxResultCount = 2 }));
        var ngoai = await DocAsync(d => d.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = khach, Sorting = "AmountDelta asc; drop table x" }));

        Assert.Equal(4, giam.TotalCount);
        // giảm: CreationTime giảm ⇒ {c,d} trước b trước a; trong {c,d} Id giảm ⇒ d (…4) trước c (…3)
        Assert.Equal([thuc[3], thuc[2], thuc[1], thuc[0]], giam.Items.Select(x => x.Id));
        Assert.Equal([thuc[0], thuc[1], thuc[2], thuc[3]], tang.Items.Select(x => x.Id));
        Assert.Equal([thuc[1], thuc[0]], trang2.Items.Select(x => x.Id));
        Assert.Equal(4, trang2.TotalCount);
        Assert.Equal(giam.Items.Select(x => x.Id), ngoai.Items.Select(x => x.Id)); // Sorting lạ ⇒ mặc định
        Assert.All(giam.Items, x => Assert.Equal("Earn", x.EntryType));
        Assert.All(giam.Items, x => Assert.Equal(khach, x.CustomerId));
        Assert.Equal(t, giam.Items[0].OccurredAtUtc, TimeSpan.FromMilliseconds(1));
    }

    // ═══ POST preview ═══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task D500_i_Preview_that__kha_dung_100_rule_10pc_don_50000_ra_100_va_DTO_mang_tham_so_rule_tu_PG()
    {
        await DatRuleAsync(min: 25m, phanTram: 10);
        var khach = await TaoKhachAsync(100m);
        var tk = await TaoTaiKhoanAsync(khach);
        await ThemLoAsync(khach, tk, 100m, null);

        var kq = await DocAsync(d => d.PreviewAsync(new PreviewRedeemDto { CustomerId = khach, OrderAmount = 50_000m, Currency = "VND" }));

        Assert.Equal((100m, 100m, 25m, 10), (kq.MaxRedeemable, kq.Balance, kq.MinRedeemAmount, kq.MaxRedeemPercentOfOrder));
    }

    [Fact]
    public async Task BR005_BR006_Preview_that__lo_het_han_loai_khoi_MaxRedeemable_nhung_Balance_van_la_Points()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync(50m);
        var tk = await TaoTaiKhoanAsync(khach);
        await ThemLoAsync(khach, tk, 30m, DateTime.UtcNow.AddDays(-1)); // hết hạn, job chưa quét
        await ThemLoAsync(khach, tk, 20m, DateTime.UtcNow.AddDays(30));

        var kq = await DocAsync(d => d.PreviewAsync(new PreviewRedeemDto { CustomerId = khach, OrderAmount = 1m, Currency = "VND" }));

        Assert.Equal((20m, 50m), (kq.MaxRedeemable, kq.Balance));
    }

    [Fact]
    public async Task BR015_Preview_that__khong_co_rule_hieu_luc_NEM_0002_va_0_ghi_vao_DB()
    {
        await XoaRuleAsync();
        var khach = await TaoKhachAsync(10m);
        var truoc = await DemAsync("""select count(*) from "LoyAccounts" where "CustomerId" = $1""", khach);

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => DocAsync(d => d.PreviewAsync(new PreviewRedeemDto { CustomerId = khach, OrderAmount = 1m, Currency = "VND" })));

        Assert.Equal(LoyaltyErrorCodes.NoEffectiveRule, loi.Code);
        Assert.Equal(truoc, await DemAsync("""select count(*) from "LoyAccounts" where "CustomerId" = $1""", khach));
    }

    [Fact]
    public async Task BR011_Preview_that__tai_khoan_Suspended_NEM_0009_va_khach_chua_co_account_khong_tao_account()
    {
        await DatRuleAsync();
        var khachMoi = await TaoKhachAsync(0m);
        var kq = await DocAsync(d => d.PreviewAsync(new PreviewRedeemDto { CustomerId = khachMoi, OrderAmount = 1m, Currency = "VND" }));
        Assert.Equal(0m, kq.MaxRedeemable);
        Assert.Equal(0, await DemAsync("""select count(*) from "LoyAccounts" where "CustomerId" = $1""", khachMoi)); // preview KHÔNG tạo account

        var khach = await TaoKhachAsync(10m);
        var tk = await TaoTaiKhoanAsync(khach);
        await ThemLoAsync(khach, tk, 10m, null);
        await ExecAsync("""update "LoyAccounts" set "Status" = 1 where "Id" = $1""", tk);

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => DocAsync(d => d.PreviewAsync(new PreviewRedeemDto { CustomerId = khach, OrderAmount = 1m, Currency = "VND" })));
        Assert.Equal(LoyaltyErrorCodes.AccountNotActive, loi.Code);
    }

    [Fact]
    public async Task BR018_Preview_that__khong_side_effect__lo_Remaining_va_Points_khong_doi_0_but_toan_moi()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync(100m);
        var tk = await TaoTaiKhoanAsync(khach);
        await ThemLoAsync(khach, tk, 100m, null);
        var butToan = await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach);

        for (var i = 0; i < 3; i++)
        {
            await DocAsync(d => d.PreviewAsync(new PreviewRedeemDto { CustomerId = khach, OrderAmount = 50_000m, Currency = "VND" }));
        }

        Assert.Equal(butToan, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach));
        Assert.Equal(100m, Convert.ToDecimal(await ScalarAsync("""select sum("RemainingAmount") from "LoyCreditLots" where "AccountId" = $1""", tk)));
        Assert.Equal(100m, Convert.ToDecimal(await ScalarAsync("""select "Points" from "CusCustomers" where "Id" = $1""", khach)));
    }

    private async Task<object?> ScalarAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        return await cmd.ExecuteScalarAsync();
    }

    // ═══ GET adjustments ════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR024_Adjustments_that__loc_Status_va_CustomerId_dich_duoc_sang_SQL_sap_CreationTime_giam_dan()
    {
        var khach = await TaoKhachAsync(0m);
        var tk = await TaoTaiKhoanAsync(khach);
        var khac = await TaoKhachAsync(0m);
        var tkKhac = await TaoTaiKhoanAsync(khac);
        var ids = new List<Guid>();

        await TrongUowAsync(async sp =>
        {
            var repo = sp.GetRequiredService<IRepository<LoyaltyAdjustmentRequest, Guid>>();
            var taiKhoan = await sp.GetRequiredService<IRepository<LoyaltyAccount, Guid>>().GetAsync(tk);
            var taiKhoanKhac = await sp.GetRequiredService<IRepository<LoyaltyAccount, Guid>>().GetAsync(tkKhac);
            var nguoi = Guid.NewGuid();
            var a = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), taiKhoan, 5m, "ly do a", "T-" + Guid.NewGuid().ToString("N")[..8], nguoi, null, DateTime.UtcNow);
            var b = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), taiKhoan, -3m, "ly do b", "T-" + Guid.NewGuid().ToString("N")[..8], nguoi, null, DateTime.UtcNow);
            b.Approve(Guid.NewGuid(), false, DateTime.UtcNow);
            var c = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), taiKhoanKhac, 9m, "ly do c", "T-" + Guid.NewGuid().ToString("N")[..8], nguoi, null, DateTime.UtcNow);
            foreach (var x in new[] { a, b, c })
            {
                await repo.InsertAsync(x, autoSave: true);
                await Task.Delay(15); // CreationTime tăng dần theo thứ tự chèn
                ids.Add(x.Id);
            }

            return true;
        });

        var cuaKhach = await DocAsync(d => d.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { CustomerId = khach }));
        var choDuyet = await DocAsync(d => d.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { CustomerId = khach, Status = "PendingApproval" }));
        var daDuyet = await DocAsync(d => d.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { CustomerId = khach, Status = "Approved" }));
        var tangDan = await DocAsync(d => d.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { CustomerId = khach, Sorting = "CreationTime asc" }));

        Assert.Equal([ids[1], ids[0]], cuaKhach.Items.Select(x => x.Id)); // mới nhất trước
        Assert.Equal(2, cuaKhach.TotalCount);
        Assert.Equal([ids[0]], choDuyet.Items.Select(x => x.Id));
        Assert.Equal([ids[1]], daDuyet.Items.Select(x => x.Id));
        Assert.Equal([ids[0], ids[1]], tangDan.Items.Select(x => x.Id));
        Assert.Equal("Approved", daDuyet.Items[0].Status);
        Assert.Equal(-3m, daDuyet.Items[0].Amount);
        Assert.Equal(khach, daDuyet.Items[0].CustomerId);
    }

    // ═══ GET reconciliation ═════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task NFR003_Reconciliation_that__lo_het_han_chua_quet_van_tinh__GroupBy_Sum_dich_duoc_SQL__lech_thi_Difference_dung_dau()
    {
        var khop = await TaoKhachAsync(100m);
        var tkKhop = await TaoTaiKhoanAsync(khop);
        await ThemLoAsync(khop, tkKhop, 60m, DateTime.UtcNow.AddDays(30));
        await ThemLoAsync(khop, tkKhop, 40m, DateTime.UtcNow.AddDays(-3)); // hết hạn, chưa quét

        var lech = await TaoKhachAsync(20m);
        var tkLech = await TaoTaiKhoanAsync(lech);
        await ThemLoAsync(lech, tkLech, 25m, null);

        var motKhop = await DocAsync(d => d.GetReconciliationAsync(khop));
        var motLech = await DocAsync(d => d.GetReconciliationAsync(lech));
        var quet = await DocAsync(d => d.GetReconciliationAsync(null));

        Assert.Equal((100m, 100m, 0m, 1), (motKhop.PointsFromDirectory, motKhop.PointsFromLots, motKhop.Difference, motKhop.CustomersChecked));
        Assert.Single(motKhop.Items);
        Assert.Equal((20m, 25m, -5m), (motLech.PointsFromDirectory, motLech.PointsFromLots, motLech.Difference));

        // Quét tenant: dòng lệch của mình CÓ, dòng khớp của mình KHÔNG (DB chung có thể còn dòng lệch của ca khác — không khẳng định tổng).
        Assert.Contains(quet.Items, x => x.CustomerId == lech && x.Difference == -5m);
        Assert.DoesNotContain(quet.Items, x => x.CustomerId == khop);
        Assert.All(quet.Items, x => Assert.NotEqual(0m, x.Difference));
        Assert.True(quet.CustomersChecked >= 2);
        Assert.Null(quet.CustomerId);
    }

    [Fact]
    public async Task NFR003_Reconciliation_that__khach_chua_co_account_Difference_bang_Points_va_khach_la_0004()
    {
        var khach = await TaoKhachAsync(15m);

        var kq = await DocAsync(d => d.GetReconciliationAsync(khach));
        Assert.Equal((15m, 0m, 15m), (kq.PointsFromDirectory, kq.PointsFromLots, kq.Difference));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => DocAsync(d => d.GetReconciliationAsync(Guid.NewGuid())));
        Assert.Equal(LoyaltyErrorCodes.AccountNotFound, loi.Code);
    }

    [Fact]
    public async Task NFR003_Reconciliation_that__tran_500_tai_khoan_khi_quet_tenant__Take_501_dich_SQL__CustomersChecked_500_Truncated()
    {
        var danhDau = Guid.NewGuid().ToString("N")[..8];
        try
        {
            // 501 account "mồ côi" (0 FK sang Customers — B1) ⇒ chắc chắn vượt trần dù DB chung còn account khác.
            await ExecAsync(
                """
                insert into "LoyAccounts" ("Id","TenantId","CustomerId","Status","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
                select gen_random_uuid(), null, gen_random_uuid(), 0, $1, 'x', now(), false from generate_series(1, 501)
                """,
                $$"""{"qa":"{{danhDau}}"}""");

            var kq = await DocAsync(d => d.GetReconciliationAsync(null));

            Assert.Equal(500, kq.CustomersChecked);
            Assert.True(kq.Truncated);
            Assert.True(kq.Items.Count <= 500);
        }
        finally
        {
            await ExecAsync("""delete from "LoyAccounts" where "ExtraProperties" = $1""", $$"""{"qa":"{{danhDau}}"}""");
        }
    }

    // ═══ Bảng mã lỗi → HTTP (SRS §6.2) — cấu hình THẬT của Host ═════════════════════════════════════════

    [Fact]
    public void TC_moi_ma_loi_Loyalty_deu_duoc_map_HTTP_o_Host_dung_bang_SRS_6_2__0007_khong_phat_nen_khong_co()
    {
        var map = ha.Di.GetRequiredService<IOptions<AbpExceptionHttpStatusCodeOptions>>().Value.ErrorCodeToHttpStatusCodeMappings;

        var tatCaHangSo = typeof(LoyaltyErrorCodes).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!).ToArray();

        // Không map ⇒ ABP trả 403 và client đọc thành "không có quyền" (lỗi thật: hết điểm/khoá bận/sai trạng thái).
        Assert.Equal(16, tatCaHangSo.Length);
        Assert.All(tatCaHangSo, ma => Assert.True(map.ContainsKey(ma), $"{ma} chưa map HTTP"));
        Assert.DoesNotContain("eCommerce:Loyalty:0007", map.Keys);

        var kyVong = new Dictionary<string, int>
        {
            ["0001"] = 409, ["0002"] = 500, ["0003"] = 400, ["0004"] = 404, ["0005"] = 409, ["0006"] = 400, ["0009"] = 409,
            ["0010"] = 409, ["0011"] = 409, ["0012"] = 409, ["0015"] = 409, ["0016"] = 409, ["0017"] = 400
        };
        foreach (var (so, http) in kyVong)
        {
            Assert.Equal(http, (int)map["eCommerce:Loyalty:" + so]);
        }

        // 0008/0013/0014: "không lộ HTTP" (SRS) — vẫn phải map để KHÔNG thành 403.
        Assert.NotEqual(403, (int)map["eCommerce:Loyalty:0008"]);
        Assert.NotEqual(403, (int)map["eCommerce:Loyalty:0013"]);
        Assert.NotEqual(403, (int)map["eCommerce:Loyalty:0014"]);
        Assert.Equal(400, (int)map["eCommerce:Money:0001"]); // T2: tiền tệ khác VND
    }
}
