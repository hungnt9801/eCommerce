using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using eCommerce.DbMigrator;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using Volo.Abp;
using Volo.Abp.Auditing;
using Volo.Abp.Domain.Entities;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Security.Claims;
using Volo.Abp.Settings;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Volo.Abp.Validation;

namespace eCommerce.IntegrationTests;

/// <summary>Gom log + đồng hồ thời gian chờ khoá + khoá "do test giữ" dùng chung hai lớp `W21-2e` lượt 2b.</summary>
internal static class W212eDb
{
    public sealed class LogGom<T> : ILogger<T>
    {
        public ConcurrentQueue<(LogLevel Level, string Text)> Entries { get; } = new();
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Entries.Enqueue((logLevel, formatter(state, exception)));
    }

    /// <summary>`ISettingProvider` chỉ trả `LockWaitSeconds` (để ca "khoá bận" không chờ 10 s); mọi Setting khác = mặc định (null).</summary>
    public sealed class CaiDatChoKhoa(string giay) : ISettingProvider
    {
        public Task<string?> GetOrNullAsync(string name) => Task.FromResult<string?>(name == ShippingHubSettingNames.LockWaitSeconds ? giay : null);
        public Task<List<SettingValue>> GetAllAsync(string[] names) => Task.FromResult(new List<SettingValue>());
        public Task<List<SettingValue>> GetAllAsync() => Task.FromResult(new List<SettingValue>());
    }

    public static Task<Guid> ChenAnhXaAsync(Npgsql.NpgsqlDataSource nguon, Guid? tenant, string prov, string code, ShipmentStatus dich, DateOnly tu)
    {
        var id = Guid.NewGuid();
        return W212eGieo.ExecAsync(nguon, """
            insert into "ShpCarrierStatusMappings"
              ("Id","TenantId","ProviderCode","ProviderStatusCode","InternalStatus","IsConfirmedByCarrier","Note","EffectiveFrom","EffectiveTo","ApprovedBy","ApprovedAtUtc")
            values ($1,$2::uuid,$3,$4,$5,false,null,$6,null,null,null)
            """, id, tenant, prov, code, (int)dich, tu).ContinueWith(_ => id);
    }

    public static Task<long> DemOutboxAsync(Npgsql.NpgsqlDataSource nguon, string tenEto, Guid shipmentId)
        => W212eGieo.DemAsync(nguon, """select count(*) from "AbpEventOutbox" where "EventName" ilike $1 and convert_from("EventData", 'UTF8') ilike $2""", "%" + tenEto + "%", "%" + shipmentId + "%");

    public static async Task<string?> ChuoiAsync(Npgsql.NpgsqlDataSource nguon, string sql, params object[] tham)
    {
        await using var cmd = nguon.CreateCommand(sql);
        foreach (var t in tham)
            cmd.Parameters.AddWithValue(t);
        var kq = await cmd.ExecuteScalarAsync();
        return kq is null or DBNull ? null : Convert.ToString(kq);
    }
}

/// <summary>
/// `SHP-002` lát `W21-2e` lượt 2b (phiên `N255`, vai `qa`) — <b>D-548 ⑥ (2)(3) + Override trên DB THẬT</b>: Host ABP trong tiến trình + PostgreSQL 17 + Redis 7 (`LoyaltyHostFixture`). `ShipmentDeliveryAdminService` /
/// `ShipmentOverrideService` lấy từ DI THẬT (repo, UoW, khoá Redis, outbox, bộ lọc tenant đều thật; KHÔNG "allow all"); chỉ có lớp bọc để ghi log (đếm lần retry 23505), ép thời gian chờ khoá 1 s (ca khoá bận) và dựng ca đua `xmin`.
/// </summary>
[Collection("loyalty-host")]
public class ShippingHubW212eDbHostTests(LoyaltyHostFixture ha)
{
    private const string Err0205 = "eCommerce:Shipping:0205";
    private const string Err0001 = "eCommerce:Lock:0001";

    private static string MaHang() => W212eGieo.MaHang();

    private ShipmentDeliveryAdminService Admin(IServiceScope scope, ISettingProvider? settings = null, ILogger<ShipmentDeliveryAdminService>? log = null)
    {
        var args = new List<object>();
        if (settings is not null)
            args.Add(settings);
        if (log is not null)
            args.Add(log);
        return ActivatorUtilities.CreateInstance<ShipmentDeliveryAdminService>(scope.ServiceProvider, args.ToArray());
    }

    private static UpsertStatusMappingDto Dto(string prov, string code, ShipmentStatus dich, DateOnly tu, string? note = null) => new()
    {
        ProviderCode = prov,
        ProviderStatusCode = code,
        InternalStatus = dich,
        EffectiveFrom = tu,
        Note = note,
        IsConfirmedByCarrier = false,
    };

    private static async Task<Exception?> LoiAsync(Func<Task> viec)
    {
        try
        {
            await viec();
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    /// <summary>Lời gọi đọc (`GetQueryableAsync`) cần UoW ambient — ở production do interceptor app service mở; ở đây mở tường minh (không transactional, như GET).</summary>
    private static async Task<T> TrongUowAsync<T>(IServiceScope scope, Func<Task<T>> viec)
    {
        using var uow = scope.ServiceProvider.GetRequiredService<Volo.Abp.Uow.IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
        var kq = await viec();
        await uow.CompleteAsync();
        return kq;
    }

    private IDisposable NguoiGoi(IServiceScope scope, Guid userId)
        => scope.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>().Change(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim(AbpClaimTypes.UserId, userId.ToString())], "qa")));

    // ═════════════════════ (5) D-548 ⑥ (2): tenant filter — đọc ═════════════════════

    /// <summary>D-548 ⑥ (2) / BR-006: tenant A KHÔNG thấy dòng ánh xạ, lệch, sự kiện của tenant B (cả hai chiều); chỉ đọc đúng dòng của mình.</summary>
    [Fact]
    public async Task D548_6_2_tenant_A_khong_thay_anh_xa_va_lech_cua_tenant_B__Get_hai_chieu__GetEvents_van_don_B_NEM_EntityNotFound()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var prov = MaHang();
        var homNay = DateOnly.FromDateTime(DateTime.UtcNow);
        var mapA = await W212eDb.ChenAnhXaAsync(ha.Nguon, a, prov, "da-giao", ShipmentStatus.Delivered, homNay);
        var mapB = await W212eDb.ChenAnhXaAsync(ha.Nguon, b, prov, "da-giao", ShipmentStatus.Returned, homNay);
        var vA = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, tenant: a, prov: prov);
        var vB = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, tenant: b, prov: prov);
        var lechA = await W212eGieo.ChenLechAsync(ha.Nguon, a, vA.ShipmentId, ShipmentDiscrepancyKind.StuckInTransit, ShipmentStatus.InTransit);
        var lechB = await W212eGieo.ChenLechAsync(ha.Nguon, b, vB.ShipmentId, ShipmentDiscrepancyKind.StuckInTransit, ShipmentStatus.InTransit);

        using var scope = ha.Di.CreateScope();
        var tenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>();
        var svc = Admin(scope);

        using (tenant.Change(a))
        {
            var ax = await TrongUowAsync(scope, () => svc.GetMappingsAsync(new GetStatusMappingsInput { ProviderCode = prov, MaxResultCount = 100 }));
            Assert.Equal([mapA], ax.Items.Select(x => x.Id).ToArray());
            Assert.DoesNotContain(ax.Items, x => x.Id == mapB);
            Assert.Equal(1, ax.TotalCount);

            var la = await TrongUowAsync(scope, () => svc.GetDiscrepanciesAsync(new GetDiscrepanciesInput { ShipmentId = vA.ShipmentId, MaxResultCount = 100 }));
            Assert.Equal([lechA], la.Items.Select(x => x.Id).ToArray());
            var lb = await TrongUowAsync(scope, () => svc.GetDiscrepanciesAsync(new GetDiscrepanciesInput { ShipmentId = vB.ShipmentId, MaxResultCount = 100 }));
            Assert.Equal(0, lb.TotalCount);                                       // lệch của B: A không thấy dù biết ShipmentId
            Assert.Empty(lb.Items);

            Assert.IsAssignableFrom<EntityNotFoundException>(await LoiAsync(() => TrongUowAsync(scope, () => svc.GetEventsAsync(new GetShipmentEventsInput { ShipmentId = vB.ShipmentId }))));
        }

        using (tenant.Change(b))
        {
            var bx = await TrongUowAsync(scope, () => svc.GetMappingsAsync(new GetStatusMappingsInput { ProviderCode = prov, MaxResultCount = 100 }));
            Assert.Equal([mapB], bx.Items.Select(x => x.Id).ToArray());
            var lb = await TrongUowAsync(scope, () => svc.GetDiscrepanciesAsync(new GetDiscrepanciesInput { ShipmentId = vB.ShipmentId, MaxResultCount = 100 }));
            Assert.Equal([lechB], lb.Items.Select(x => x.Id).ToArray());
            var la = await TrongUowAsync(scope, () => svc.GetDiscrepanciesAsync(new GetDiscrepanciesInput { ShipmentId = vA.ShipmentId, MaxResultCount = 100 }));
            Assert.Equal(0, la.TotalCount);
        }
    }

    // ═════════════════════ (5) D-548 ⑥ (2): tenant filter — ghi theo Id ═════════════════════

    /// <summary>D-548 ⑥ (2): `Resolve`/`Approve`/`Override` theo Id CỦA TENANT KHÁC ⇒ `EntityNotFoundException`, dòng của B không đổi, 0 dòng `manual:*`, 0 ETO, khoá không bị kẹt (B vẫn xử lý được ngay sau đó).</summary>
    [Fact]
    public async Task D548_6_2_Resolve_Approve_Override_theo_Id_cua_tenant_khac__EntityNotFound_dong_cua_B_khong_doi_0_manual_0_ETO_khoa_khong_ket()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var prov = MaHang();
        var vB = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, tenant: b, prov: prov, moc: DateTime.UtcNow.AddHours(-1));
        var lechB = await W212eGieo.ChenLechAsync(ha.Nguon, b, vB.ShipmentId, ShipmentDiscrepancyKind.StuckInTransit, ShipmentStatus.InTransit);
        var mapB = await W212eDb.ChenAnhXaAsync(ha.Nguon, b, prov, "dang-giao", ShipmentStatus.OutForDelivery, DateOnly.FromDateTime(DateTime.UtcNow));

        using var scope = ha.Di.CreateScope();
        var tenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>();
        var admin = Admin(scope);
        var over = scope.ServiceProvider.GetRequiredService<ShipmentOverrideService>();

        using (NguoiGoi(scope, Guid.NewGuid()))
        using (tenant.Change(a))
        {
            Assert.IsAssignableFrom<EntityNotFoundException>(await LoiAsync(() => admin.ResolveAsync(new ResolveDiscrepancyDto { Id = lechB, ResolutionNote = "A xu ly ho B" })));
            Assert.IsAssignableFrom<EntityNotFoundException>(await LoiAsync(() => admin.ApproveMappingAsync(mapB)));
            Assert.IsAssignableFrom<EntityNotFoundException>(await LoiAsync(() => over.OverrideAsync(new OverrideShipmentStatusDto
            {
                ShipmentId = vB.ShipmentId,
                TargetStatus = ShipmentStatus.OutForDelivery,
                Reason = "A sua ho B",
            })));
        }

        Assert.Null(await W212eDb.ChuoiAsync(ha.Nguon, """select "ResolvedAtUtc"::text from "ShpDiscrepancies" where "Id" = $1""", lechB));
        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCarrierStatusMappings" where "Id" = $1 and ("IsConfirmedByCarrier" or "ApprovedBy" is not null)""", mapB));
        Assert.Equal((int)ShipmentStatus.InTransit, await W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpShipments" where "Id" = $1""", vB.ShipmentId));
        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpShipmentEvents" where "ProviderEventId" like 'manual:%' and "ProviderTrackingCode" = $1""", vB.Tracking!));
        Assert.Equal(0, await W212eDb.DemOutboxAsync(ha.Nguon, "ShipmentStatusChanged", vB.ShipmentId));

        // khoá không kẹt: tenant ĐÚNG (B) xử lý được ngay (khoá tên khác theo tenant, và lần A thất bại đã nhả)
        using (tenant.Change(b))
        {
            var dto = await admin.ResolveAsync(new ResolveDiscrepancyDto { Id = lechB, ResolutionNote = "B tu xu ly" });
            Assert.NotNull(dto.ResolvedAtUtc);
        }
    }

    /// <summary>D-548 ③ / tenant: `Upsert` cùng khoá nghiệp vụ ở tenant khác ⇒ KHÔNG đụng dòng của B (không 400 "cấm sửa đè", không đóng khung B) — tạo dòng RIÊNG của A.</summary>
    [Fact]
    public async Task D548_3_Upsert_cung_khoa_o_tenant_khac__tao_dong_rieng_cua_A_dong_cua_B_nguyen_khong_bi_dong_khung()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var prov = MaHang();
        var homNay = DateOnly.FromDateTime(DateTime.UtcNow);
        var mapB = await W212eDb.ChenAnhXaAsync(ha.Nguon, b, prov, "x", ShipmentStatus.InTransit, homNay.AddDays(-30));

        using var scope = ha.Di.CreateScope();
        var tenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>();
        var svc = Admin(scope);
        using (NguoiGoi(scope, Guid.NewGuid()))
        using (tenant.Change(a))
        {
            // cùng (hãng, mã, EffectiveFrom) với B nhưng KHÁC nội dung; và một khung bắt đầu SAU khung B (nếu thấy B ⇒ sẽ đóng nó)
            var d1 = await svc.UpsertMappingAsync(Dto(prov, "x", ShipmentStatus.Delivered, homNay.AddDays(-30)), canApprove: false);
            var d2 = await svc.UpsertMappingAsync(Dto(prov, "x", ShipmentStatus.Returned, homNay), canApprove: false);
            Assert.NotEqual(mapB, d1.Id);
            Assert.NotEqual(mapB, d2.Id);
        }

        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCarrierStatusMappings" where "TenantId" = $1""", b));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCarrierStatusMappings" where "Id" = $1 and "InternalStatus" = $2 and "EffectiveTo" is null""", mapB, (int)ShipmentStatus.InTransit));
        Assert.Equal(2, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCarrierStatusMappings" where "TenantId" = $1""", a));
    }

    // ═════════════════════ (5) D-548 ⑥ (3): unique 23505 ⇒ retry một lần ═════════════════════

    private async Task<(List<Exception> Loi, List<CarrierStatusMappingDto> Ok, int Retry)> DuaUpsertAsync(string prov, string code, DateOnly tu, Func<int, UpsertStatusMappingDto> dtoCuaTask, int soTask)
    {
        var cong = new TaskCompletionSource();
        var log = new W212eDb.LogGom<ShipmentDeliveryAdminService>();
        var viec = Enumerable.Range(0, soTask).Select(i => Task.Run(async () =>
        {
            using var scope = ha.Di.CreateScope();
            var svc = Admin(scope, log: log);
            await cong.Task;
            try
            {
                return (Dto: (CarrierStatusMappingDto?)await svc.UpsertMappingAsync(dtoCuaTask(i), canApprove: true), Loi: (Exception?)null);
            }
            catch (Exception ex)
            {
                return (null, ex);
            }
        })).ToList();
        cong.SetResult();
        var kq = await Task.WhenAll(viec);
        var retry = log.Entries.Count(e => e.Text.Contains("23505", StringComparison.Ordinal));
        return (kq.Where(k => k.Loi is not null).Select(k => k.Loi!).ToList(), kq.Where(k => k.Dto is not null).Select(k => k.Dto!).ToList(), retry);
    }

    /// <summary>D-548 ⑥ (3): 8 người cùng tạo MỘT khung (cùng nội dung) — unique `UX_…Window` ném `23505` cho kẻ thua ⇒ retry MỘT lần ⇒ thấy dòng đã có ⇒ idempotent: 8 lời gọi cùng `Id`, đúng 1 dòng, KHÔNG lỗi nào lọt ra. Lặp tới khi thấy ĐƯỢC ít nhất một lần retry (bằng chứng 23505 thật).</summary>
    [Fact]
    public async Task D548_6_3_Upsert_dua_cung_noi_dung__23505_thua_retry_mot_lan__idempotent_cung_Id_dung_1_dong_khong_loi_lot()
    {
        var tongRetry = 0;
        for (var vong = 0; vong < 25 && tongRetry == 0; vong++)
        {
            var prov = MaHang();
            var tu = DateOnly.FromDateTime(DateTime.UtcNow);
            var (loi, ok, retry) = await DuaUpsertAsync(prov, "dua", tu, _ => Dto(prov, "dua", ShipmentStatus.InTransit, tu, "cung noi dung"), 8);
            tongRetry += retry;
            Assert.True(loi.Count == 0, "Lỗi lọt ra: " + string.Join(" | ", loi.Select(e => e.GetType().Name + ": " + e.Message)));
            Assert.Equal(8, ok.Count);
            Assert.Single(ok.Select(x => x.Id).Distinct());
            Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCarrierStatusMappings" where "ProviderCode" = $1""", prov));
        }

        Assert.True(tongRetry > 0, "Chưa lần nào thấy nhánh retry 23505 trong 25 vòng — đua không chạm unique index.");
    }

    /// <summary>D-548 ⑥ (3) nhánh còn lại: cùng khoá, KHÁC nội dung ⇒ đúng một người thắng; kẻ thua (sau 23505 + retry) nhận `AbpValidationException` (400 "cấm sửa đè") — KHÔNG phải `DbUpdateException`/500; đúng 1 dòng.</summary>
    [Fact]
    public async Task D548_6_3_Upsert_dua_khac_noi_dung__mot_nguoi_thang_ke_thua_400_cam_sua_de_khong_phai_loi_DB_dung_1_dong()
    {
        var thay400 = false;
        for (var vong = 0; vong < 25 && !thay400; vong++)
        {
            var prov = MaHang();
            var tu = DateOnly.FromDateTime(DateTime.UtcNow);
            var dich = new[] { ShipmentStatus.InTransit, ShipmentStatus.Delivered, ShipmentStatus.Returned, ShipmentStatus.OutForDelivery };
            var (loi, ok, _) = await DuaUpsertAsync(prov, "dua2", tu, i => Dto(prov, "dua2", dich[i % dich.Length], tu), 4);
            Assert.All(loi, e => Assert.IsType<AbpValidationException>(e));
            Assert.True(ok.Count >= 1, "Phải có người thắng.");
            Assert.Equal(4, ok.Count + loi.Count);
            Assert.Single(ok.Select(x => x.Id).Distinct());
            Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCarrierStatusMappings" where "ProviderCode" = $1""", prov));
            thay400 = loi.Count > 0;
        }

        Assert.True(thay400, "Chưa lần nào thấy kẻ thua nhận 400 trong 25 vòng.");
    }

    // ═════════════════════ (5) đua hai Resolve + khoá Redis thật ═════════════════════

    /// <summary>D-548 ② ⑤ ⑥ (2): hai `Resolve` ĐỒNG THỜI cùng một lệch (hai ghi chú khác nhau, khoá Redis THẬT): cả hai thành công, cùng kết quả (ghi chú + `ResolvedAtUtc` của người thắng), DB giữ ghi chú lần đầu, đúng 1 comment audit tổng cộng. Lặp 4 vòng.</summary>
    [Fact]
    public async Task D548_5_Resolve_dua_hai_task_khoa_Redis_that__ca_hai_thanh_cong_cung_ket_qua_ghi_chu_lan_dau_giu_dung_1_comment_audit()
    {
        for (var vong = 0; vong < 4; vong++)
        {
            var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
            var lech = await W212eGieo.ChenLechAsync(ha.Nguon, null, v.ShipmentId, ShipmentDiscrepancyKind.StuckInTransit, ShipmentStatus.InTransit);
            var cong = new TaskCompletionSource();
            var viec = new[] { "ghi chu nguoi 1", "ghi chu nguoi 2" }.Select(note => Task.Run(async () =>
            {
                using var scope = ha.Di.CreateScope();
                var svc = Admin(scope);
                var auditing = scope.ServiceProvider.GetRequiredService<IAuditingManager>();
                using var pham = auditing.BeginScope();
                await cong.Task;
                var dto = await svc.ResolveAsync(new ResolveDiscrepancyDto { Id = lech, ResolutionNote = note });
                return (Dto: dto, Comments: auditing.Current!.Log.Comments.ToList());
            })).ToList();
            cong.SetResult();
            var kq = await Task.WhenAll(viec);

            var trongDb = await W212eDb.ChuoiAsync(ha.Nguon, """select "ResolutionNote" from "ShpDiscrepancies" where "Id" = $1""", lech);
            Assert.Contains(trongDb, new[] { "ghi chu nguoi 1", "ghi chu nguoi 2" });
            Assert.All(kq, k => Assert.Equal(trongDb, k.Dto.ResolutionNote));                       // người thua nhận ghi chú LẦN ĐẦU
            Assert.Single(kq.Select(k => k.Dto.ResolvedAtUtc!.Value.Ticks / 10).Distinct());  // micro giây của PostgreSQL                           // cùng thời điểm lần đầu
            Assert.Equal(1, kq.Sum(k => k.Comments.Count));                                         // đúng 1 comment audit
            Assert.Contains("resolved", kq.SelectMany(k => k.Comments).Single(), StringComparison.Ordinal);
        }
    }

    /// <summary>D-548 ⑤: khoá `discrepancy-resolve` Redis THẬT đang bị giữ ⇒ `eCommerce:Lock:0001`, 0 ghi (lệch vẫn mở); nhả khoá ⇒ `Resolve` chạy được.</summary>
    [Fact]
    public async Task D548_5_Resolve_khoa_Redis_do_test_giu__NEM_Lock_0001_lech_van_mo__nha_khoa_xong_Resolve_chay_duoc()
    {
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        var lech = await W212eGieo.ChenLechAsync(ha.Nguon, null, v.ShipmentId, ShipmentDiscrepancyKind.StuckInTransit, ShipmentStatus.InTransit);
        using var scope = ha.Di.CreateScope();
        var khoa = scope.ServiceProvider.GetRequiredService<IAbpDistributedLock>();
        var svc = Admin(scope, settings: new W212eDb.CaiDatChoKhoa("1"));
        var ten = ShippingHubLockKeys.DiscrepancyResolve(null, lech);

        await using (var giu = await khoa.TryAcquireAsync(ten))
        {
            Assert.NotNull(giu);
            var err = await LoiAsync(() => svc.ResolveAsync(new ResolveDiscrepancyDto { Id = lech, ResolutionNote = "bi chan" }));
            var be = Assert.IsType<BusinessException>(err);
            Assert.Equal(Err0001, be.Code);
            Assert.Null(await W212eDb.ChuoiAsync(ha.Nguon, """select "ResolvedAtUtc"::text from "ShpDiscrepancies" where "Id" = $1""", lech));
        }

        var dto = await svc.ResolveAsync(new ResolveDiscrepancyDto { Id = lech, ResolutionNote = "het chan" });
        Assert.Equal("het chan", dto.ResolutionNote);
    }

    /// <summary>BR-006 trên DB thật: SĐT/email trong ghi chú bị che TRƯỚC khi lưu (cột `ResolutionNote` không chứa bản thô); comment audit không chứa ghi chú.</summary>
    [Fact]
    public async Task BR006_Resolve_che_SDT_email_truoc_khi_luu_DB_that__cot_khong_chua_ban_tho_comment_audit_khong_chua_ghi_chu()
    {
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        var lech = await W212eGieo.ChenLechAsync(ha.Nguon, null, v.ShipmentId, ShipmentDiscrepancyKind.StuckInTransit, ShipmentStatus.InTransit);
        var email = "qa" + Guid.NewGuid().ToString("N")[..8] + "@example.com";
        const string sdt = "0912345678";
        using var scope = ha.Di.CreateScope();
        var auditing = scope.ServiceProvider.GetRequiredService<IAuditingManager>();
        using var pham = auditing.BeginScope();

        await Admin(scope).ResolveAsync(new ResolveDiscrepancyDto { Id = lech, ResolutionNote = $"khach {sdt} mail {email} da nhan hang" });

        var luu = await W212eDb.ChuoiAsync(ha.Nguon, """select "ResolutionNote" from "ShpDiscrepancies" where "Id" = $1""", lech);
        Assert.False(string.IsNullOrWhiteSpace(luu));
        Assert.DoesNotContain(sdt, luu, StringComparison.Ordinal);
        Assert.DoesNotContain(email, luu, StringComparison.Ordinal);
        Assert.Contains("da nhan hang", luu, StringComparison.Ordinal);                             // phần không nhạy cảm giữ nguyên
        var cm = Assert.Single(auditing.Current!.Log.Comments);
        Assert.DoesNotContain(sdt, cm, StringComparison.Ordinal);
        Assert.DoesNotContain("da nhan hang", cm, StringComparison.Ordinal);
    }

    // ═════════════════════ (6) Override trên DB thật ═════════════════════

    /// <summary>(6) BR-002/BR-004: `Override` thành công trên DB thật — `StatusSource = Manual`, `ConfirmedAtUtc` NULL, đúng 1 dòng `manual:*` `Applied`, outbox có ĐÚNG 1 `ShipmentStatusChangedEto`, comment audit che lý do; gửi lại cùng đích ⇒ `0205` và vẫn 1 dòng/1 ETO (không guard idempotency — BR-002).</summary>
    [Fact]
    public async Task Override_DB_that__thanh_cong_Manual_1_dong_manual_Applied_dung_1_ETO_outbox_comment_che_ly_do__gui_lai_0205_van_1_ETO()
    {
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        using var scope = ha.Di.CreateScope();
        var over = scope.ServiceProvider.GetRequiredService<ShipmentOverrideService>();
        var auditing = scope.ServiceProvider.GetRequiredService<IAuditingManager>();
        using var pham = auditing.BeginScope();
        const string sdt = "0987654321";

        var dto = await over.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = v.ShipmentId, TargetStatus = ShipmentStatus.OutForDelivery, Reason = "khach goi " + sdt });

        Assert.Equal(ShipmentStatus.OutForDelivery, dto.Status);
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpShipments" where "Id" = $1 and "Status" = $2 and "StatusSource" = $3 and "ConfirmedAtUtc" is null""", v.ShipmentId, (int)ShipmentStatus.OutForDelivery, (int)ShipmentStatusSource.Manual));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpShipmentEvents" where "ProviderEventId" like 'manual:%' and "ProviderTrackingCode" = $1 and "Status" = $2""", v.Tracking!, (int)ShipmentEventStatus.Applied));
        Assert.Equal(1, await W212eDb.DemOutboxAsync(ha.Nguon, "ShipmentStatusChanged", v.ShipmentId));
        var cm = Assert.Single(auditing.Current!.Log.Comments);
        Assert.Contains("ShipmentOverride", cm, StringComparison.Ordinal);
        Assert.DoesNotContain(sdt, cm, StringComparison.Ordinal);                                   // lý do đã che

        var err = await LoiAsync(() => over.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = v.ShipmentId, TargetStatus = ShipmentStatus.OutForDelivery, Reason = "gui lai" }));
        Assert.Equal(Err0205, Assert.IsType<BusinessException>(err).Code);
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpShipmentEvents" where "ProviderEventId" like 'manual:%' and "ProviderTrackingCode" = $1""", v.Tracking!));
        Assert.Equal(1, await W212eDb.DemOutboxAsync(ha.Nguon, "ShipmentStatusChanged", v.ShipmentId));
    }

    /// <summary>(6) E7 / BR-008: `xmin` lệch (người khác ghi vận đơn đúng lúc ta commit) ⇒ `0205` `reason = ConcurrencyConflict`; rollback — 0 dòng `manual:*`, 0 ETO outbox, trạng thái nguyên; ghi của người kia GIỮ.</summary>
    [Fact]
    public async Task Override_DB_that__xmin_lech__NEM_0205_ConcurrencyConflict_rollback_0_dong_manual_0_ETO_trang_thai_nguyen()
    {
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var events = QaHookRepoProxy.Boc(sp.GetRequiredService<IRepository<ShipmentEvent, Guid>>(),
            () => W212eGieo.ExecAsync(ha.Nguon, """update "ShpShipments" set "ProviderStatusCode" = 'race' where "Id" = $1""", v.ShipmentId));
        var log = new W212eDb.LogGom<ShipmentOverrideService>();
        var over = ActivatorUtilities.CreateInstance<ShipmentOverrideService>(sp, events, log);

        var err = await LoiAsync(() => over.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = v.ShipmentId, TargetStatus = ShipmentStatus.OutForDelivery, Reason = "dua xmin" }));

        var be = Assert.IsType<BusinessException>(err);
        Assert.Equal(Err0205, be.Code);
        Assert.Equal("ConcurrencyConflict", be.Data["reason"]);
        Assert.Equal((int)ShipmentStatus.InTransit, await W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpShipments" where "Id" = $1""", v.ShipmentId));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpShipments" where "Id" = $1 and "ProviderStatusCode" = 'race'""", v.ShipmentId));
        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpShipmentEvents" where "ProviderEventId" like 'manual:%' and "ProviderTrackingCode" = $1""", v.Tracking!));
        Assert.Equal(0, await W212eDb.DemOutboxAsync(ha.Nguon, "ShipmentStatusChanged", v.ShipmentId));
        Assert.Contains(log.Entries, e => e.Level == LogLevel.Warning && e.Text.Contains("xmin", StringComparison.Ordinal));
    }

    /// <summary>(6)/(8) khoá `shipment-override` Redis THẬT: hai `Override` ĐỒNG THỜI cùng đích trên cùng vận đơn ⇒ đúng 1 thắng; người kia (đọc lại trong khoá thấy trạng thái đã đổi) nhận `0205`; đúng 1 dòng `manual:*`, 1 ETO.</summary>
    [Fact]
    public async Task Override_dua_hai_task_khoa_Redis_that__dung_1_thang_1_nhan_0205_dung_1_dong_manual_1_ETO()
    {
        for (var vong = 0; vong < 3; vong++)
        {
            var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
            var cong = new TaskCompletionSource();
            var viec = Enumerable.Range(0, 2).Select(_ => Task.Run(async () =>
            {
                using var scope = ha.Di.CreateScope();
                var over = scope.ServiceProvider.GetRequiredService<ShipmentOverrideService>();
                await cong.Task;
                return await LoiAsync(() => over.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = v.ShipmentId, TargetStatus = ShipmentStatus.OutForDelivery, Reason = "dua override" }));
            })).ToList();
            cong.SetResult();
            var kq = await Task.WhenAll(viec);

            Assert.Equal(1, kq.Count(e => e is null));
            var thua = Assert.IsType<BusinessException>(kq.Single(e => e is not null));
            Assert.Equal(Err0205, thua.Code);
            Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpShipmentEvents" where "ProviderEventId" like 'manual:%' and "ProviderTrackingCode" = $1""", v.Tracking!));
            Assert.Equal(1, await W212eDb.DemOutboxAsync(ha.Nguon, "ShipmentStatusChanged", v.ShipmentId));
        }
    }

    /// <summary>(8) / D-536 AQ1: vận đơn `Created` — khoá `shipment-create` (Redis THẬT) đang bị giữ ⇒ `eCommerce:Lock:0001`, 0 ghi/ETO; khoá `shipment-override` đã được NHẢ (giành lại được ngay).</summary>
    [Fact]
    public async Task Override_van_don_Created__khoa_shipment_create_Redis_that_dang_giu__Lock_0001_0_ghi_khoa_override_da_nha()
    {
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created);
        using var scope = ha.Di.CreateScope();
        var khoa = scope.ServiceProvider.GetRequiredService<IAbpDistributedLock>();
        var over = ActivatorUtilities.CreateInstance<ShipmentOverrideService>(scope.ServiceProvider, new W212eDb.CaiDatChoKhoa("1"));

        await using (var giu = await khoa.TryAcquireAsync(ShippingHubLockKeys.ShipmentCreate(null, v.OrderId)))
        {
            Assert.NotNull(giu);
            var err = await LoiAsync(() => over.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = v.ShipmentId, TargetStatus = ShipmentStatus.PickedUp, Reason = "chan boi shipment-create" }));
            Assert.Equal(Err0001, Assert.IsType<BusinessException>(err).Code);
        }

        Assert.Equal((int)ShipmentStatus.Created, await W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpShipments" where "Id" = $1""", v.ShipmentId));
        Assert.Equal(0, await W212eDb.DemOutboxAsync(ha.Nguon, "ShipmentStatusChanged", v.ShipmentId));
        await using var lai = await khoa.TryAcquireAsync(ShippingHubLockKeys.ShipmentOverride(null, v.ShipmentId));
        Assert.NotNull(lai);                                                                         // khoá override đã nhả
    }
}

/// <summary>
/// `SHP-002` lát `W21-2e` lượt 2b (phiên `N255`, vai `qa`) — <b>HTTP thật</b>: (6) audit `AbpAuditLogActions.Parameters`/`AbpAuditLogs` KHÔNG chứa `Reason`/`ResolutionNote` thô (D-548 ①) và (8) <b>hai tiến trình Host
/// + Redis thật</b> (Host 1 của `LoyaltyHttpHostFixture` + Host 2 mở thêm cùng DB/Redis; token lấy từ từng Host) cho khoá `discrepancy-resolve` / `shipment-create`.
/// </summary>
[Collection("loyalty-http")]
public class ShippingHubW212eDbHttpTests(LoyaltyHttpHostFixture ha)
{
    private const string V1 = "/api/v1/shipping";

    private async Task<(string Hanh, string Dong, int SoDong)> DocAuditAsync(string urlLike)
    {
        // Audit ghi SAU khi trả lời ⇒ chờ tối đa 15 s cho tới khi có dòng.
        var han = DateTime.UtcNow.AddSeconds(15);
        long n;
        do
        {
            n = await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "AbpAuditLogs" where "Url" like $1""", urlLike);
            if (n > 0)
                break;
            await Task.Delay(300);
        }
        while (DateTime.UtcNow < han);

        var hanh = await W212eDb.ChuoiAsync(ha.Nguon, """
            select coalesce(string_agg(to_jsonb(a)::text, ' | '), '') from "AbpAuditLogActions" a
            where a."AuditLogId" in (select "Id" from "AbpAuditLogs" where "Url" like $1)
            """, urlLike) ?? "";
        var dong = await W212eDb.ChuoiAsync(ha.Nguon, """select coalesce(string_agg(to_jsonb(l)::text, ' | '), '') from "AbpAuditLogs" l where l."Url" like $1""", urlLike) ?? "";
        return (hanh, dong, (int)n);
    }

    /// <summary>D-548 ① / BR-006 (HTTP thật, audit bật): `override-status` — dòng audit CÓ (đối chứng dương: `Parameters` có `shipmentId`), nhưng `Parameters` KHÔNG chứa `Reason` thô (dấu riêng + SĐT + email); `AbpAuditLogs` KHÔNG chứa SĐT/email thô; comment audit CÓ.</summary>
    [Fact]
    public async Task D548_1_audit_Override_HTTP__Parameters_khong_chua_Reason_tho__AbpAuditLogs_khong_chua_SDT_email_tho_comment_co()
    {
        var dau = "QA-MARK-" + Guid.NewGuid().ToString("N");
        var email = "qa" + Guid.NewGuid().ToString("N")[..8] + "@example.com";
        const string sdt = "0912345678";
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        using var client = await ha.NguoiDungAsync(eCommerceConsts.Permissions.Shipping.ShipmentsOverride);

        using var rp = await client.PostAsJsonAsync($"{V1}/shipments/{v.ShipmentId}/override-status",
            new { targetStatus = (int)ShipmentStatus.OutForDelivery, reason = $"{dau} khach {sdt} {email}" });
        var body = await rp.Content.ReadAsStringAsync();
        Assert.True(rp.StatusCode == HttpStatusCode.OK, $"HTTP {(int)rp.StatusCode} {body}");

        var (hanh, dong, n) = await DocAuditAsync($"%/shipments/{v.ShipmentId}/override-status%");
        Assert.True(n >= 1, "Host KHÔNG ghi AbpAuditLogs cho route override-status (audit không bật?).");
        Assert.Contains(v.ShipmentId.ToString(), hanh, StringComparison.OrdinalIgnoreCase);         // đối chứng dương: có tham số, không rỗng
        Assert.DoesNotContain(dau, hanh, StringComparison.Ordinal);
        Assert.DoesNotContain(sdt, hanh, StringComparison.Ordinal);
        Assert.DoesNotContain(email, hanh, StringComparison.Ordinal);
        Assert.DoesNotContain(sdt, dong, StringComparison.Ordinal);
        Assert.DoesNotContain(email, dong, StringComparison.Ordinal);
        Assert.Contains("ShipmentOverride", dong, StringComparison.Ordinal);                        // comment audit có
    }

    /// <summary>D-548 ① / BR-006 (HTTP thật): `resolve` — `Parameters` và cả `AbpAuditLogs` KHÔNG chứa `ResolutionNote` thô (dấu riêng + SĐT + email); comment audit CÓ ("resolved"); cột `ResolutionNote` trong DB đã che.</summary>
    [Fact]
    public async Task D548_1_audit_Resolve_HTTP__Parameters_va_AbpAuditLogs_khong_chua_ResolutionNote_tho_comment_co_cot_DB_da_che()
    {
        var dau = "QA-NOTE-" + Guid.NewGuid().ToString("N");
        var email = "qa" + Guid.NewGuid().ToString("N")[..8] + "@example.com";
        const string sdt = "0933445566";
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        var lech = await W212eGieo.ChenLechAsync(ha.Nguon, null, v.ShipmentId, ShipmentDiscrepancyKind.StuckInTransit, ShipmentStatus.InTransit);
        using var client = await ha.NguoiDungAsync(eCommerceConsts.Permissions.Shipping.DiscrepanciesResolve);

        using var rp = await client.PostAsJsonAsync($"{V1}/discrepancies/{lech}/resolve", new { resolutionNote = $"{dau} {sdt} {email}" });
        var body = await rp.Content.ReadAsStringAsync();
        Assert.True(rp.StatusCode == HttpStatusCode.OK, $"HTTP {(int)rp.StatusCode} {body}");

        var (hanh, dong, n) = await DocAuditAsync($"%/discrepancies/{lech}/resolve%");
        Assert.True(n >= 1, "Host KHÔNG ghi AbpAuditLogs cho route resolve (audit không bật?).");
        Assert.Contains(lech.ToString(), hanh, StringComparison.OrdinalIgnoreCase);                 // đối chứng dương
        foreach (var thuMuc in new[] { hanh, dong })
        {
            Assert.DoesNotContain(dau, thuMuc, StringComparison.Ordinal);
            Assert.DoesNotContain(sdt, thuMuc, StringComparison.Ordinal);
            Assert.DoesNotContain(email, thuMuc, StringComparison.Ordinal);
        }

        Assert.Contains("resolved", dong, StringComparison.Ordinal);                                // comment audit có
        var luu = await W212eDb.ChuoiAsync(ha.Nguon, """select "ResolutionNote" from "ShpDiscrepancies" where "Id" = $1""", lech);
        Assert.DoesNotContain(sdt, luu, StringComparison.Ordinal);
        Assert.DoesNotContain(email, luu, StringComparison.Ordinal);
    }

    /// <summary>
    /// (8) <b>HAI TIẾN TRÌNH Host + Redis thật</b> (D-548 ⑤, D-536 AQ1): (a) hai request `resolve` ĐỒNG THỜI cùng một lệch, mỗi request vào một Host khác nhau ⇒ cả hai `200`, cùng ghi chú (lần đầu), 1 dòng DB,
    /// đúng 1 comment audit "resolved" (lặp 3 vòng); (b) vận đơn `Created`, tiến trình TEST giữ khoá `shipment-create` trên Redis ⇒ `override-status` qua Host 2 trả `409` `eCommerce:Lock:0001` (0 ghi), khoá `shipment-override` đã nhả;
    /// nhả khoá ⇒ không còn `Lock:0001`.
    /// </summary>
    [Fact]
    public async Task Hai_tien_trinh_Host_Redis_that__Resolve_dong_thoi_hai_Host_dung_1_comment__shipment_create_giu_boi_tien_trinh_khac_409_Lock_0001()
    {
        await using var host2 = await ha.MoiTruong.MoHostAsync(ha.Db);
        var (st, tk) = await host2.DangNhapAsync("admin", eCommerceIdentityDataSeedContributor.AdminPassword);
        Assert.True(st == HttpStatusCode.OK, $"host2 /connect/token: HTTP {(int)st} {tk}");
        using var client2 = new HttpClient { BaseAddress = host2.DiaChi, Timeout = TimeSpan.FromSeconds(90) };
        client2.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tk.GetProperty("access_token").GetString());
        client2.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        Assert.NotEqual(ha.Host.DiaChi, host2.DiaChi);                                              // đúng là hai tiến trình/cổng khác nhau

        // (a) đua Resolve giữa hai tiến trình
        for (var vong = 0; vong < 3; vong++)
        {
            var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
            var lech = await W212eGieo.ChenLechAsync(ha.Nguon, null, v.ShipmentId, ShipmentDiscrepancyKind.StuckInTransit, ShipmentStatus.InTransit);
            var cong = new TaskCompletionSource();
            Task<HttpResponseMessage> Goi(HttpClient c, string note) => Task.Run(async () =>
            {
                await cong.Task;
                return await c.PostAsJsonAsync($"{V1}/discrepancies/{lech}/resolve", new { resolutionNote = note });
            });
            var t1 = Goi(ha.Admin, "ghi chu host 1");
            var t2 = Goi(client2, "ghi chu host 2");
            cong.SetResult();
            var rs = await Task.WhenAll(t1, t2);
            var bodies = new List<string>();
            foreach (var r in rs)
            {
                var b = await r.Content.ReadAsStringAsync();
                bodies.Add(b);
                Assert.True(r.StatusCode == HttpStatusCode.OK, $"HTTP {(int)r.StatusCode} {b}");
                r.Dispose();
            }

            var luu = await W212eDb.ChuoiAsync(ha.Nguon, """select "ResolutionNote" from "ShpDiscrepancies" where "Id" = $1""", lech);
            Assert.Contains(luu, new[] { "ghi chu host 1", "ghi chu host 2" });
            Assert.All(bodies, b => Assert.Equal(luu, JsonDocument.Parse(b).RootElement.GetProperty("resolutionNote").GetString()));

            // chờ cả hai request đều có dòng audit rồi mới đếm comment
            var han = DateTime.UtcNow.AddSeconds(20);
            while (DateTime.UtcNow < han && await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "AbpAuditLogs" where "Url" like $1""", $"%/discrepancies/{lech}/resolve%") < 2)
                await Task.Delay(300);
            Assert.Equal(2, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "AbpAuditLogs" where "Url" like $1""", $"%/discrepancies/{lech}/resolve%"));
            Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "AbpAuditLogs" where "Url" like $1 and position($2 in "Comments") > 0""", $"%/discrepancies/{lech}/resolve%", $"ShipmentDiscrepancy {lech}"));
        }

        // (b) khoá `shipment-create` do tiến trình TEST giữ, request đi qua tiến trình Host 2
        var c = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created);
        var tenKhoa = "ecommerce:" + ShippingHubLockKeys.ShipmentCreate(null, c.OrderId);
        await using var redis = await ConnectionMultiplexer.ConnectAsync(ha.MoiTruong.ChuoiRedis);
        var db = redis.GetDatabase();
        Assert.True(await db.StringSetAsync(tenKhoa, "qa-giu", TimeSpan.FromSeconds(60), When.NotExists), "Không đặt được khoá giả lập (đã có người giữ?).");
        try
        {
            using var chan = await client2.PostAsJsonAsync($"{V1}/shipments/{c.ShipmentId}/override-status", new { targetStatus = (int)ShipmentStatus.PickedUp, reason = "chan khoa" });
            var chanBody = await chan.Content.ReadAsStringAsync();
            Assert.True(chan.StatusCode == HttpStatusCode.Conflict, $"HTTP {(int)chan.StatusCode} {chanBody}");
            Assert.Contains("eCommerce:Lock:0001", chanBody, StringComparison.Ordinal);
        }
        finally
        {
            await db.KeyDeleteAsync(tenKhoa);
        }

        Assert.Equal((int)ShipmentStatus.Created, await W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpShipments" where "Id" = $1""", c.ShipmentId));
        Assert.Equal(0, await W212eDb.DemOutboxAsync(ha.Nguon, "ShipmentStatusChanged", c.ShipmentId));
        Assert.False(await db.KeyExistsAsync("ecommerce:" + ShippingHubLockKeys.ShipmentOverride(null, c.ShipmentId)), "khoá shipment-override phải được nhả");

        using var sau = await client2.PostAsJsonAsync($"{V1}/shipments/{c.ShipmentId}/override-status", new { targetStatus = (int)ShipmentStatus.PickedUp, reason = "het chan" });
        var sauBody = await sau.Content.ReadAsStringAsync();
        Assert.DoesNotContain("eCommerce:Lock:0001", sauBody, StringComparison.Ordinal);            // nhả khoá ⇒ không còn bị chặn (200 hoặc lỗi nghiệp vụ khác)
    }
}
