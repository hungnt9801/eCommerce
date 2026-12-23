using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;
using eCommerce.HttpApi.Controllers;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.Permissions;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Shipments;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Auditing;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Tests;

// ═══════════════════════════════════════════════════════════════════════════════════════════════
//  SHP-002 lát W21-2e, LƯỢT 1 (phiên N254, vai qa) — TẦNG UNIT: 4 lớp test
//   (1) ShippingHubW212eSurfaceTests      — 401/403 + hình dạng bề mặt (reflection) của 8 action/method mới + 7 quyền
//   (2) ShippingHubW212eManualReconcileTests — logic thuần của ShipmentManualReconcileService (S25 bước 1b + nhánh guard)
//   (3) ShippingHubW212eEntityTests       — ShipmentDiscrepancy.Resolve · CarrierStatusMapping.CloseWindow/Approve
//  (admin service + override: ShippingHubW212eAdminServiceTests — tệp riêng)
//  Không "allow all": mọi fake ghi lại lời gọi và NÉM khi bị gọi ngoài đường đi dự kiến.
// ═══════════════════════════════════════════════════════════════════════════════════════════════

/// <summary>Đồng hồ cố định (đổi được) cho test đường tay — <c>RunId = "man:" + yyyyMMddHHmm</c>.</summary>
internal sealed class ShpFixedClockQa(DateTime utc) : IClock
{
    public DateTime Utc { get; set; } = utc;
    public DateTime Now => Utc;
    public DateTimeKind Kind => DateTimeKind.Utc;
    public bool SupportsMultipleTimezone => false;
    public DateTime Normalize(DateTime dateTime) => dateTime.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(dateTime, DateTimeKind.Utc) : dateTime.ToUniversalTime();
    public DateTime ConvertToUserTime(DateTime utcDateTime) => utcDateTime;
    public DateTimeOffset ConvertToUserTime(DateTimeOffset dateTimeOffset) => dateTimeOffset;
    public DateTime ConvertToUtc(DateTime dateTime) => dateTime.ToUniversalTime();
}

/// <summary>Khoá phân tán giả: ghi tên + timeout đã xin, <see cref="Busy"/> ⇒ trả <c>null</c> (không giành được), đếm số lần nhả.</summary>
internal sealed class ShpLockQa : IAbpDistributedLock
{
    public List<(string Name, TimeSpan Timeout)> Asked { get; } = new();
    public HashSet<string> Busy { get; } = new(StringComparer.Ordinal);
    public bool AlwaysBusy { get; set; }
    public int Released;

    public Task<IAbpDistributedLockHandle?> TryAcquireAsync(string name, TimeSpan timeout = default, CancellationToken cancellationToken = default)
    {
        Asked.Add((name, timeout));
        if (AlwaysBusy || Busy.Contains(name))
            return Task.FromResult<IAbpDistributedLockHandle?>(null);
        return Task.FromResult<IAbpDistributedLockHandle?>(new Handle(this));
    }

    private sealed class Handle(ShpLockQa owner) : IAbpDistributedLockHandle
    {
        public ValueTask DisposeAsync()
        {
            Interlocked.Increment(ref owner.Released);
            return ValueTask.CompletedTask;
        }
    }
}

/// <summary>Guard idempotency giả: ghi (key, payload), trả kết cục đặt sẵn, KHÔNG chạy <c>xuLy</c> (không chạm reconciler). Chưa đặt kết cục mà bị gọi ⇒ ném.</summary>
internal sealed class ShpGuardQa : IIdempotencyGuard
{
    public List<(IdempotencyKey Key, string? Payload)> Calls { get; } = new();
    public IdempotencyOutcome? Outcome { get; set; }

    public Task<IdempotencyOutcome> ThucThiAsync(IdempotencyKey key, string? payloadJson, Func<CancellationToken, Task<string?>> xuLy, CancellationToken cancellationToken = default)
    {
        Calls.Add((key, payloadJson));
        return Outcome is null
            ? throw new InvalidOperationException("Guard bị gọi nhưng test chưa đặt kết cục — đường này KHÔNG được chạm guard.")
            : Task.FromResult(Outcome);
    }
}

// ───────────────────────────────────────── (1) BỀ MẶT: 401/403 + hình dạng ─────────────────────────────────────────

public class ShippingHubW212eSurfaceTests
{
    /// <summary>action controller · method app service · quyền SRS §9 · verb · template.</summary>
    public static TheoryData<string, string, string> MaTran => new()
    {
        { nameof(ShipmentController.GetEventsAsync), eCommerceConsts.Permissions.Shipping.ShipmentsView, nameof(IShipmentAppService.GetEventsAsync) },
        { nameof(ShipmentController.ReconcileAsync), eCommerceConsts.Permissions.Shipping.ShipmentsReconcile, nameof(IShipmentAppService.TriggerReconcileAsync) },
        { nameof(ShipmentController.OverrideStatusAsync), eCommerceConsts.Permissions.Shipping.ShipmentsOverride, nameof(IShipmentAppService.OverrideStatusAsync) },
        { nameof(ShipmentController.GetDiscrepanciesAsync), eCommerceConsts.Permissions.Shipping.DiscrepanciesView, nameof(IShipmentAppService.GetDiscrepanciesAsync) },
        { nameof(ShipmentController.ResolveDiscrepancyAsync), eCommerceConsts.Permissions.Shipping.DiscrepanciesResolve, nameof(IShipmentAppService.ResolveDiscrepancyAsync) },
        { nameof(ShipmentController.GetStatusMappingsAsync), eCommerceConsts.Permissions.Shipping.StatusMappingsView, nameof(IShipmentAppService.GetStatusMappingsAsync) },
        { nameof(ShipmentController.UpsertStatusMappingAsync), eCommerceConsts.Permissions.Shipping.StatusMappingsManage, nameof(IShipmentAppService.UpsertStatusMappingAsync) },
        { nameof(ShipmentController.ApproveStatusMappingAsync), eCommerceConsts.Permissions.Shipping.StatusMappingsApprove, nameof(IShipmentAppService.ApproveStatusMappingAsync) },
    };

    private static MethodInfo Action(string ten) => typeof(ShipmentController).GetMethod(ten, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;

    private static MethodInfo AppMethod(string ten) => typeof(ShipmentAppService).GetMethod(ten, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;

    private static IEnumerable<PermissionDefinition> LayCaCay(PermissionDefinition p) => new[] { p }.Concat(p.Children.SelectMany(LayCaCay));

    private static List<PermissionDefinition> DinhNghiaQuyen()
    {
        var ctx = new PermissionDefinitionContext(new ServiceCollection().BuildServiceProvider());
        new eCommercePermissionDefinitionProvider().Define(ctx);
        return ctx.Groups.Values.SelectMany(g => g.Permissions).SelectMany(LayCaCay).ToList();
    }

    // ── 401: ẩn danh bị chặn ──

    [Theory]
    [MemberData(nameof(MaTran))]
    public void W212e_401_an_danh__Authorize_tran_cap_class_va_0_AllowAnonymous_o_class_action_method_app_service(string action, string quyen, string appMethod)
    {
        Assert.False(string.IsNullOrWhiteSpace(quyen)); // điểm đo: hàng ma trận không rỗng

        var lop = Assert.Single(typeof(ShipmentController).GetCustomAttributes<AuthorizeAttribute>(inherit: false));
        Assert.True(string.IsNullOrEmpty(lop.Policy), "[Authorize] cấp class phải trần — chặn ẩn danh (401) cho MỌI action kể cả action quên gắn quyền.");
        Assert.Empty(typeof(ShipmentController).GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
        Assert.Empty(Action(action).GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));

        var appLop = Assert.Single(typeof(ShipmentAppService).GetCustomAttributes<AuthorizeAttribute>(inherit: false));
        Assert.True(string.IsNullOrEmpty(appLop.Policy));
        Assert.Empty(AppMethod(appMethod).GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
    }

    // ── 403: đăng nhập nhưng thiếu quyền ──

    [Theory]
    [MemberData(nameof(MaTran))]
    public void W212e_403_thieu_quyen__action_va_method_gan_DUNG_MOT_quyen_SRS_9_trung_nhau_va_la_la_trong_provider(string action, string quyen, string appMethod)
    {
        var qCtrl = Assert.Single(Action(action).GetCustomAttributes<AuthorizeAttribute>(inherit: false)).Policy;
        var qApp = Assert.Single(AppMethod(appMethod).GetCustomAttributes<AuthorizeAttribute>(inherit: false)).Policy;

        Assert.Equal(quyen, qCtrl);
        Assert.Equal(quyen, qApp); // hai tầng cùng quyền — lệch ⇒ thủng hoặc khoá nhầm

        // Quyền phải CÓ ĐỊNH NGHĨA ở provider (thiếu ⇒ 403 cho mọi người — lỗi đã xảy ra thật ở Phase 0, XC-004 TC-02) và là LÁ trong nhóm.
        var dn = DinhNghiaQuyen().Where(p => p.Name == quyen).ToList();
        Assert.Single(dn);
        Assert.Empty(dn[0].Children);
        Assert.StartsWith("eCommerce.Shipping.", quyen, StringComparison.Ordinal);
    }

    [Fact]
    public void W212e_403_quyen_cua_route_khac_khong_du__7_quyen_moi_moi_quyen_dung_MOT_action_chi_Shipments_View_dung_chung_voi_Get_List_Attempts()
    {
        string P(MethodInfo m) => m.GetCustomAttributes<AuthorizeAttribute>(inherit: false).Single().Policy!;

        var tatCa = typeof(ShipmentController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Select(m => (Ten: m.Name, Quyen: P(m))).ToList();
        Assert.Equal(27, tatCa.Count); // +8 action COD (SHP-003 W28-2b2, W28-2c, W28-2d2)

        var bayMoi = new[]
        {
            eCommerceConsts.Permissions.Shipping.ShipmentsReconcile, eCommerceConsts.Permissions.Shipping.ShipmentsOverride,
            eCommerceConsts.Permissions.Shipping.DiscrepanciesView, eCommerceConsts.Permissions.Shipping.DiscrepanciesResolve,
            eCommerceConsts.Permissions.Shipping.StatusMappingsView, eCommerceConsts.Permissions.Shipping.StatusMappingsManage,
            eCommerceConsts.Permissions.Shipping.StatusMappingsApprove,
        };
        foreach (var q in bayMoi)
            Assert.Single(tatCa, x => x.Quyen == q); // đúng 1 action/quyền ⇒ quyền của route này không mở route kia

        // Người chỉ có Shipments.View KHÔNG đủ cho 4 route ghi/đối soát (Reconcile/Override/Resolve/Manage/Approve đều ≠ View).
        Assert.DoesNotContain(bayMoi, q => q == eCommerceConsts.Permissions.Shipping.ShipmentsView);

        // Đọc sự kiện dùng CHUNG Shipments.View (không thêm quyền thứ 8) cùng 3 action đọc SHP-001.
        var viewChung = tatCa.Where(x => x.Quyen == eCommerceConsts.Permissions.Shipping.ShipmentsView).Select(x => x.Ten).OrderBy(x => x).ToArray();
        Assert.Equal(
            new[] { nameof(ShipmentController.GetAsync), nameof(ShipmentController.GetCreateAttemptsAsync), nameof(ShipmentController.GetEventsAsync), nameof(ShipmentController.GetListAsync) }.OrderBy(x => x).ToArray(),
            viewChung);

        // Quyền ĐỌC ≠ quyền GHI của cùng miền (đọc không mở ghi): View ≠ Resolve, View ≠ Manage ≠ Approve.
        Assert.NotEqual(eCommerceConsts.Permissions.Shipping.DiscrepanciesView, eCommerceConsts.Permissions.Shipping.DiscrepanciesResolve);
        Assert.Equal(3, new[]
        {
            eCommerceConsts.Permissions.Shipping.StatusMappingsView, eCommerceConsts.Permissions.Shipping.StatusMappingsManage, eCommerceConsts.Permissions.Shipping.StatusMappingsApprove,
        }.Distinct().Count());
    }

    [Fact]
    public void W212e_D548_4_nam_method_ghi_audit_cua_ShipmentAppService_deu_public_virtual_khong_final__va_ca_8_method_moi_co_Authorize_theo_method()
    {
        foreach (var ten in new[]
                 {
                     nameof(IShipmentAppService.TriggerReconcileAsync), nameof(IShipmentAppService.OverrideStatusAsync), nameof(IShipmentAppService.ResolveDiscrepancyAsync),
                     nameof(IShipmentAppService.UpsertStatusMappingAsync), nameof(IShipmentAppService.ApproveStatusMappingAsync),
                 })
        {
            var m = AppMethod(ten);
            Assert.NotNull(m);
            Assert.True(m.IsVirtual && !m.IsFinal, $"{ten} phải public virtual (interceptor audit/UoW/authorization của ABP — D-530, D-548 (4)).");
        }

        foreach (var (_, quyen, appMethod) in MaTran.Select(r => ((string)r[0], (string)r[1], (string)r[2])))
            Assert.Equal(quyen, Assert.Single(AppMethod(appMethod).GetCustomAttributes<AuthorizeAttribute>(inherit: false)).Policy);
    }

    // ── UoW controller ↔ app service (D-503 Q3): đường tay gọi hãng NGOÀI transaction ──

    [Fact]
    public void W212e_D503Q3_ReconcileAsync_va_TriggerReconcileAsync_cung_UnitOfWork_isTransactional_false__7_action_con_lai_khong_gan()
    {
        var uCtrl = Assert.Single(Action(nameof(ShipmentController.ReconcileAsync)).GetCustomAttributes<UnitOfWorkAttribute>(inherit: false));
        var uApp = Assert.Single(AppMethod(nameof(IShipmentAppService.TriggerReconcileAsync)).GetCustomAttributes<UnitOfWorkAttribute>(inherit: false));

        Assert.False(uCtrl.IsTransactional);
        Assert.True(uCtrl.IsTransactional.HasValue); // false thật, không phải null (POST mặc định transactional nếu thiếu)
        Assert.Equal(uApp.IsTransactional, uCtrl.IsTransactional);
        Assert.False(uCtrl.IsDisabled);
        Assert.False(uApp.IsDisabled);

        foreach (var (action, _, appMethod) in MaTran.Select(r => ((string)r[0], (string)r[1], (string)r[2])).Where(r => r.Item1 != nameof(ShipmentController.ReconcileAsync)))
        {
            Assert.Empty(Action(action).GetCustomAttributes<UnitOfWorkAttribute>(inherit: false));
            Assert.Empty(AppMethod(appMethod).GetCustomAttributes<UnitOfWorkAttribute>(inherit: false));
        }
    }

    // ── DTO: [DisableAuditing] đúng 2 thuộc tính (D-548 ①) ──

    [Fact]
    public void W212e_D548_1_D635_DisableAuditing_dung_NAM_thuoc_tinh__2_cua_SHP002_2_ly_do_COD_va_OTP__Upsert_Note_KHONG_gan()
    {
        var contracts = typeof(ShipmentEventDto).Assembly;
        var coGan = contracts.GetTypes()
            .Where(t => t.Namespace == "eCommerce.ShippingHub.Shipments")
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(p => p.GetCustomAttribute<DisableAuditingAttribute>(inherit: false) is not null)
                .Select(p => $"{t.Name}.{p.Name}"))
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(new[] { "CodReasonDto.Reason", "OverrideShipmentStatusDto.Reason", "RequestCodAdjustmentDto.Reason", "ResolveDiscrepancyDto.ResolutionNote", "VerifyCodAdjustmentDto.Otp" }, coGan);

        Assert.Null(typeof(UpsertStatusMappingDto).GetProperty(nameof(UpsertStatusMappingDto.Note))!.GetCustomAttribute<DisableAuditingAttribute>(inherit: false));
        Assert.Null(typeof(ResolveDiscrepancyDto).GetProperty(nameof(ResolveDiscrepancyDto.Id))!.GetCustomAttribute<DisableAuditingAttribute>(inherit: false));
        Assert.Null(typeof(OverrideShipmentStatusDto).GetProperty(nameof(OverrideShipmentStatusDto.TargetStatus))!.GetCustomAttribute<DisableAuditingAttribute>(inherit: false));
    }

    // ── DTO đọc: không lộ payload/IP/snapshot (BR-006, TC-48 (b)) ──

    public static TheoryData<Type, string> DtoDoc => new()
    {
        { typeof(ShipmentEventDto), "Id,Status,MappedStatus,ProviderStatusCode,ProviderOccurredAtUtc,ReceivedAtUtc,ProcessedAtUtc,FailureCode" },
        {
            typeof(DiscrepancyDto),
            "Id,ShipmentId,RunId,Kind,ExpectedStatus,ActualStatus,ExpectedAmount,ActualAmount,Currency,ActualCurrency,DetectedAtUtc,LastSeenAtUtc,ResolvedAtUtc,ResolutionNote"
        },
        {
            typeof(CarrierStatusMappingDto),
            "Id,IsShared,ProviderCode,ProviderStatusCode,InternalStatus,IsConfirmedByCarrier,Note,EffectiveFrom,EffectiveTo,ApprovedBy,ApprovedAtUtc"
        },
    };

    [Theory]
    [MemberData(nameof(DtoDoc))]
    public void W212e_TC48b_BR006_DTO_doc_khong_co_RawPayload_SourceIp_Recipient_snapshot__va_tap_thuoc_tinh_dung_nhu_SRS_6_1(Type dto, string kyVong)
    {
        var ten = dto.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name).ToArray();
        Assert.NotEmpty(ten); // điểm đo

        Assert.DoesNotContain(ten, n => n.StartsWith("RawPayload", StringComparison.Ordinal));
        Assert.DoesNotContain(ten, n => n.Contains("SourceIp", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(ten, n => n.StartsWith("Recipient", StringComparison.Ordinal));
        Assert.DoesNotContain(ten, n => n.Contains("Payload", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(ten, n => n.Contains("Snapshot", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(ten, n => n.Contains("Phone", StringComparison.OrdinalIgnoreCase) || n.Contains("Email", StringComparison.OrdinalIgnoreCase));

        // Tập thuộc tính ĐÍCH DANH (thêm trường lạ vào DTO đọc ⇒ phải sửa SRS §6.1 + test này).
        Assert.Equal(kyVong.Split(',').OrderBy(x => x, StringComparer.Ordinal).ToArray(), ten.OrderBy(x => x, StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void W212e_DiscrepancyDto_tien_la_decimal_va_loai_tien_RIENG_cho_tung_so__D544_Q5()
    {
        Assert.Equal(typeof(decimal?), typeof(DiscrepancyDto).GetProperty(nameof(DiscrepancyDto.ExpectedAmount))!.PropertyType);
        Assert.Equal(typeof(decimal?), typeof(DiscrepancyDto).GetProperty(nameof(DiscrepancyDto.ActualAmount))!.PropertyType);
        Assert.NotNull(typeof(DiscrepancyDto).GetProperty(nameof(DiscrepancyDto.Currency)));
        Assert.NotNull(typeof(DiscrepancyDto).GetProperty(nameof(DiscrepancyDto.ActualCurrency)));
    }

    [Theory]
    [InlineData(typeof(GetShipmentEventsInput))]
    [InlineData(typeof(GetDiscrepanciesInput))]
    [InlineData(typeof(GetStatusMappingsInput))]
    public void W212e_3_input_danh_sach_phan_trang_nhung_KHONG_co_Sorting__thu_tu_co_dinh(Type input)
    {
        Assert.True(typeof(IPagedResultRequest).IsAssignableFrom(input));
        Assert.False(typeof(ISortedResultRequest).IsAssignableFrom(input));
        Assert.Null(input.GetProperty("Sorting"));
    }

    [Fact]
    public void W212e_Tran_do_dai_DTO_bang_hang_so_Domain__Reason_500_ResolutionNote_2048_Note_512__va_body_controller_khop()
    {
        static int Tran(Type t, string prop) => t.GetProperty(prop)!.GetCustomAttribute<StringLengthAttribute>()!.MaximumLength;
        static bool BatBuoc(Type t, string prop) => t.GetProperty(prop)!.GetCustomAttribute<RequiredAttribute>() is not null;

        Assert.Equal(ShippingHubConsts.OverrideReasonMaxLength, Tran(typeof(OverrideShipmentStatusDto), nameof(OverrideShipmentStatusDto.Reason)));
        Assert.Equal(500, ShippingHubConsts.OverrideReasonMaxLength);
        Assert.Equal(ShippingHubConsts.ResolutionNoteMaxLength, Tran(typeof(ResolveDiscrepancyDto), nameof(ResolveDiscrepancyDto.ResolutionNote)));
        Assert.Equal(2048, ShippingHubConsts.ResolutionNoteMaxLength);
        Assert.Equal(ShippingHubConsts.StatusMappingNoteMaxLength, Tran(typeof(UpsertStatusMappingDto), nameof(UpsertStatusMappingDto.Note)));
        Assert.Equal(512, ShippingHubConsts.StatusMappingNoteMaxLength);

        Assert.True(BatBuoc(typeof(OverrideShipmentStatusDto), nameof(OverrideShipmentStatusDto.Reason)));
        Assert.True(BatBuoc(typeof(ResolveDiscrepancyDto), nameof(ResolveDiscrepancyDto.ResolutionNote)));

        // Body controller: id lấy từ route (không nhận từ body — chống ghi đè id), trần = trần DTO app service.
        Assert.Equal(
            new[] { nameof(OverrideShipmentStatusRequest.Reason), nameof(OverrideShipmentStatusRequest.TargetStatus) },
            typeof(OverrideShipmentStatusRequest).GetProperties().Select(p => p.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray());
        Assert.Equal(new[] { nameof(ResolveDiscrepancyRequest.ResolutionNote) }, typeof(ResolveDiscrepancyRequest).GetProperties().Select(p => p.Name).ToArray());
        Assert.Equal(ShippingHubConsts.OverrideReasonMaxLength, Tran(typeof(OverrideShipmentStatusRequest), nameof(OverrideShipmentStatusRequest.Reason)));
        Assert.Equal(ShippingHubConsts.ResolutionNoteMaxLength, Tran(typeof(ResolveDiscrepancyRequest), nameof(ResolveDiscrepancyRequest.ResolutionNote)));
        Assert.True(BatBuoc(typeof(OverrideShipmentStatusRequest), nameof(OverrideShipmentStatusRequest.Reason)));
        Assert.True(BatBuoc(typeof(ResolveDiscrepancyRequest), nameof(ResolveDiscrepancyRequest.ResolutionNote)));
    }

    // ── ba lớp dịch vụ nội bộ: không phải app service, không sinh route (P10) ──

    [Theory]
    [InlineData(typeof(ShipmentManualReconcileService))]
    [InlineData(typeof(ShipmentOverrideService))]
    [InlineData(typeof(ShipmentDeliveryAdminService))]
    public void W212e_P10_ba_lop_dich_vu_noi_bo_la_ITransientDependency_khong_IApplicationService_khong_Authorize_khong_RemoteService(Type t)
    {
        Assert.True(typeof(ITransientDependency).IsAssignableFrom(t));
        Assert.False(typeof(IApplicationService).IsAssignableFrom(t));
        Assert.Null(t.GetCustomAttribute<AuthorizeAttribute>(inherit: true)); // quyền kiểm ở ShipmentAppService, một cửa
        Assert.Null(t.GetCustomAttribute<Volo.Abp.RemoteServiceAttribute>(inherit: true));
        Assert.True(t.IsPublic && !t.IsAbstract);
    }

    // ── khoá D-548 (5) ──

    [Fact]
    public void W212e_D548_5_ten_khoa_discrepancy_resolve__host_va_tenant__khac_khoa_ShipmentOverride_va_khac_nhau_theo_lech_va_tenant()
    {
        var id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var tenantA = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var tenantB = Guid.Parse("22222222-2222-2222-2222-222222222222");

        Assert.Equal("shipping:discrepancy-resolve:host:aaaaaaaabbbbccccddddeeeeeeeeeeee", ShippingHubLockKeys.DiscrepancyResolve(null, id));
        Assert.Equal("shipping:discrepancy-resolve:11111111-1111-1111-1111-111111111111:aaaaaaaabbbbccccddddeeeeeeeeeeee", ShippingHubLockKeys.DiscrepancyResolve(tenantA, id));

        Assert.NotEqual(ShippingHubLockKeys.DiscrepancyResolve(tenantA, id), ShippingHubLockKeys.DiscrepancyResolve(tenantB, id));
        Assert.NotEqual(ShippingHubLockKeys.DiscrepancyResolve(null, id), ShippingHubLockKeys.DiscrepancyResolve(tenantA, id));
        Assert.NotEqual(ShippingHubLockKeys.DiscrepancyResolve(tenantA, id), ShippingHubLockKeys.DiscrepancyResolve(tenantA, Guid.NewGuid()));
        Assert.NotEqual(ShippingHubLockKeys.DiscrepancyResolve(null, id), ShippingHubLockKeys.ShipmentOverride(null, id)); // không đụng khoá sửa tay cùng Guid
        Assert.DoesNotContain("ecommerce:", ShippingHubLockKeys.DiscrepancyResolve(null, id), StringComparison.OrdinalIgnoreCase); // tiền tố do KeyPrefix cấp (C13)
    }
}

// ───────────────────────────────────────── (2) ShipmentManualReconcileService — logic thuần ─────────────────────────────────────────

public class ShippingHubW212eManualReconcileTests
{
    private static readonly DateTime T0 = new(2026, 12, 14, 8, 5, 30, DateTimeKind.Utc);

    private sealed class Rig : IDisposable
    {
        public RepoGia<Shipment> Shipments { get; } = new();
        public ThrowProxy ReconcilerShipments { get; }
        public ThrowProxy ReconcilerEvents { get; }
        public ThrowProxy ReconcilerUow { get; }
        public ThrowProxy ReconcilerFactory { get; }
        public NoopUowManagerProxy Uow { get; }
        public ShpLockQa Lock { get; } = new();
        public ShpGuardQa Guard { get; } = new();
        public ShpFixedClockQa Clock { get; } = new(T0);
        public ShpCapturingLogger<ShipmentManualReconcileService> Log { get; } = new();
        public WebhookMetricsRig? Metrics { get; }
        public ShipmentManualReconcileService Sut { get; }

        public Rig(bool voiMetric = false)
        {
            var rShip = System.Reflection.DispatchProxy.Create<IRepository<Shipment, Guid>, ThrowProxy>();
            var rEv = System.Reflection.DispatchProxy.Create<IRepository<ShipmentEvent, Guid>, ThrowProxy>();
            var rUow = System.Reflection.DispatchProxy.Create<IUnitOfWorkManager, ThrowProxy>();
            var rFac = System.Reflection.DispatchProxy.Create<eCommerce.ShippingHub.Carriers.IShippingCarrierProviderFactory, ThrowProxy>();
            ReconcilerShipments = (ThrowProxy)(object)rShip;
            ReconcilerEvents = (ThrowProxy)(object)rEv;
            ReconcilerUow = (ThrowProxy)(object)rUow;
            ReconcilerFactory = (ThrowProxy)(object)rFac;

            // Reconciler THẬT, mọi phụ thuộc là proxy NÉM ⇒ nếu đường tay lỡ chạm reconciler (đối soát/gọi hãng) thì lời gọi bị ghi lại VÀ test nổ.
            var reconciler = new ShipmentReconciler(rShip, rEv, rUow, rFac, null!, null!, null!, new FakeGuidGenerator(), Clock, null!, null!, NullLogger<ShipmentReconciler>.Instance);

            var uow = System.Reflection.DispatchProxy.Create<Volo.Abp.Uow.IUnitOfWorkManager, NoopUowManagerProxy>();
            Uow = (NoopUowManagerProxy)(object)uow;
            Metrics = voiMetric ? new WebhookMetricsRig() : null;
            Sut = new ShipmentManualReconcileService(Shipments, uow, Lock, Guard, reconciler, Clock, Log, Metrics?.Metrics);
        }

        public void AssertReconcilerKhongBiCham()
        {
            Assert.Empty(ReconcilerShipments.Calls);
            Assert.Empty(ReconcilerEvents.Calls);
            Assert.Empty(ReconcilerUow.Calls);
            Assert.Empty(ReconcilerFactory.Calls); // reader giả: 0 lần gọi (TryGetStatusReader không được hỏi)
        }

        public void Dispose() => Metrics?.Dispose();
    }


    private static Shipment VanDon(ShipmentStatus status, string? maHang = "TRK-1", Guid? tenantId = null, ShipmentStatus? pending = null, int daDem = 3, DateTime? lanCuoi = null)
    {
        var orderId = Guid.NewGuid();
        var s = new Shipment(Guid.NewGuid(), tenantId, orderId, "DH-W212E", 1, "pos", "ghn", ShipmentCodes.TaoClientOrderCode(orderId, 1), codAmount: 250000m, codCurrency: "VND", T0.AddDays(-2));
        void Dat(string ten, object? v) => typeof(Shipment).GetProperty(ten, BindingFlags.Public | BindingFlags.Instance)!.SetValue(s, v);
        Dat(nameof(Shipment.Status), status);
        Dat(nameof(Shipment.ProviderTrackingCode), maHang);
        Dat(nameof(Shipment.ReconcileAttemptCount), daDem);
        Dat(nameof(Shipment.PendingConfirmStatus), pending);
        Dat(nameof(Shipment.LastReconciledAtUtc), lanCuoi);
        Dat(nameof(Shipment.FailureReason), "0113: timeout cu");
        return s;
    }

    // ═════════════════════════ TC-53 (f)(g) — bước 1b: NotEligible TRƯỚC khoá + guard ═════════════════════════

    [Theory]
    [InlineData(ShipmentStatus.Draft)]
    [InlineData(ShipmentStatus.Submitting)]
    [InlineData(ShipmentStatus.SubmitFailed)]
    [InlineData(ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returned)]
    [InlineData(ShipmentStatus.Cancelled)]
    public async Task TC53_fg_S25_1b_6_trang_thai_khong_hoat_dong__NotEligible_0_khoa_0_guard_0_reader_RunId_null_IsReplay_false_FailureCode_null_dem_giu(ShipmentStatus status)
    {
        using var rig = new Rig();
        var lanCuoi = T0.AddHours(-5);
        // Delivered/Returned/Cancelled thường ĐÃ có mã hãng; Draft/Submitting/SubmitFailed chưa — vẫn NotEligible ở cả hai (vị từ = IsActive ∧ có mã).
        var s = VanDon(status, maHang: status is ShipmentStatus.Delivered or ShipmentStatus.Returned or ShipmentStatus.Cancelled ? "TRK-1" : null, lanCuoi: lanCuoi);
        rig.Shipments.Them(s);

        var r = await rig.Sut.TriggerAsync(s.Id);

        Assert.Equal(ShipmentReconcileOutcome.NotEligible, r.Outcome);
        Assert.Equal(s.Id, r.ShipmentId);
        Assert.Equal(status, r.Status);                 // Status giữ
        Assert.Null(r.PendingConfirmStatus);
        Assert.Null(r.RunId);                           // không có kỳ chạy
        Assert.False(r.IsReplay);
        Assert.Null(r.FailureCode);

        // 0 khoá shipment-create · 0 bản ghi guard · 0 lần chạm reconciler/reader
        Assert.Empty(rig.Lock.Asked);
        Assert.Empty(rig.Guard.Calls);
        rig.AssertReconcilerKhongBiCham();

        // Dữ liệu vận đơn không đổi: 0 ghi, đếm + mốc + lý do giữ nguyên.
        Assert.Equal(0, rig.Shipments.SoLanSua);
        Assert.Equal(0, rig.Shipments.SoLanChen);
        Assert.Equal(status, s.Status);
        Assert.Equal(3, s.ReconcileAttemptCount);
        Assert.Equal(lanCuoi, s.LastReconciledAtUtc);
        Assert.Equal("0113: timeout cu", s.FailureReason);

        Assert.Equal(1, rig.Uow.Begins); // chỉ UoW đọc ở bước 1
        Assert.Equal(1, rig.Uow.Completes);
    }

    [Theory]
    [InlineData(ShipmentStatus.Created, null)]
    [InlineData(ShipmentStatus.Created, "")]
    [InlineData(ShipmentStatus.InTransit, "   ")]
    [InlineData(ShipmentStatus.OutForDelivery, null)]
    [InlineData(ShipmentStatus.Returning, "")]
    public async Task TC53_fg_S25_1b_ma_hang_rong_o_trang_thai_hoat_dong__van_NotEligible_0_khoa_0_guard(ShipmentStatus status, string? maHang)
    {
        using var rig = new Rig();
        var s = VanDon(status, maHang);
        rig.Shipments.Them(s);

        var r = await rig.Sut.TriggerAsync(s.Id);

        Assert.Equal(ShipmentReconcileOutcome.NotEligible, r.Outcome);
        Assert.Equal(status, r.Status);
        Assert.Null(r.RunId);
        Assert.False(r.IsReplay);
        Assert.Null(r.FailureCode);
        Assert.Empty(rig.Lock.Asked);   // kể cả Created: KHÔNG xin khoá shipment-create trước 1b
        Assert.Empty(rig.Guard.Calls);
        rig.AssertReconcilerKhongBiCham();
        Assert.Equal(3, s.ReconcileAttemptCount);
    }

    [Fact]
    public async Task TC53_fg_S25_bam_hai_lan_cung_phut_tren_van_don_NotEligible__ca_hai_IsReplay_false_va_van_0_guard()
    {
        using var rig = new Rig();
        var s = VanDon(ShipmentStatus.Delivered);
        rig.Shipments.Them(s);

        var r1 = await rig.Sut.TriggerAsync(s.Id);
        var r2 = await rig.Sut.TriggerAsync(s.Id);

        Assert.All(new[] { r1, r2 }, r =>
        {
            Assert.Equal(ShipmentReconcileOutcome.NotEligible, r.Outcome);
            Assert.False(r.IsReplay);
            Assert.Null(r.RunId);
        });
        // Tín hiệu đỏ khi bỏ 1b / dời 1b ra sau guard: bản ghi guard `shipping:reconcile-manual:*` ≠ 0 và lần 2 IsReplay = true.
        Assert.Empty(rig.Guard.Calls);
        Assert.Empty(rig.Lock.Asked);
    }

    [Fact]
    public async Task TC53_fg_khong_thay_van_don__EntityNotFoundException_0_khoa_0_guard()
    {
        using var rig = new Rig();

        await Assert.ThrowsAsync<EntityNotFoundException>(() => rig.Sut.TriggerAsync(Guid.NewGuid()));

        Assert.Empty(rig.Lock.Asked);
        Assert.Empty(rig.Guard.Calls);
        rig.AssertReconcilerKhongBiCham();
    }

    // ═════════════════════════ khoá shipment-create (chỉ Created) + guard ═════════════════════════

    [Fact]
    public async Task S19_Created_xin_khoa_shipment_create_cho_0__ban_Busy_RunId_null_0_guard_dem_giu_va_khong_nem()
    {
        using var rig = new Rig(voiMetric: true);
        var s = VanDon(ShipmentStatus.Created);
        rig.Shipments.Them(s);
        var ten = ShippingHubLockKeys.ShipmentCreate(s.TenantId, s.OrderId);
        rig.Lock.Busy.Add(ten);

        var r = await rig.Sut.TriggerAsync(s.Id);

        Assert.Equal(ShipmentReconcileOutcome.Busy, r.Outcome);
        Assert.Null(r.RunId);
        Assert.False(r.IsReplay);
        Assert.Null(r.FailureCode);
        Assert.Equal(ShipmentStatus.Created, r.Status);
        var xin = Assert.Single(rig.Lock.Asked);
        Assert.Equal(ten, xin.Name);
        Assert.Equal(TimeSpan.Zero, xin.Timeout);          // chờ 0: bận ⇒ Busy ngay, không treo request
        Assert.Empty(rig.Guard.Calls);                      // 0 bản ghi guard khi bận
        rig.AssertReconcilerKhongBiCham();                  // 0 gọi hãng
        Assert.Equal(3, s.ReconcileAttemptCount);           // không đổi đếm
        Assert.Equal(0, rig.Lock.Released);                 // không giữ khoá nào để nhả
        Assert.Equal(1, rig.Metrics!.Sum(eCommerceMetricNames.LockSkippedTotal));
    }

    [Fact]
    public async Task S19_Created_khoa_ban_ket_qua_giong_nhau_khi_khong_co_metric__TC31_duong_tay_BR014()
    {
        using var rig = new Rig(voiMetric: false);
        var s = VanDon(ShipmentStatus.Created);
        rig.Shipments.Them(s);
        rig.Lock.AlwaysBusy = true;

        var r = await rig.Sut.TriggerAsync(s.Id); // metrics = null: mất metric không làm hỏng nghiệp vụ

        Assert.Equal(ShipmentReconcileOutcome.Busy, r.Outcome);
        Assert.Null(r.RunId);
    }

    [Fact]
    public async Task S19_Created_gianh_duoc_khoa__chay_guard_ung_voi_RunId_man_va_NHA_khoa_sau_khi_xong()
    {
        using var rig = new Rig();
        var s = VanDon(ShipmentStatus.Created);
        rig.Shipments.Them(s);
        rig.Guard.Outcome = new IdempotencyOutcome(IdempotencyOutcomeKind.DangXuLy);

        await rig.Sut.TriggerAsync(s.Id);

        var xin = Assert.Single(rig.Lock.Asked);
        Assert.Equal(ShippingHubLockKeys.ShipmentCreate(s.TenantId, s.OrderId), xin.Name);
        Assert.Equal(1, rig.Lock.Released); // finally nhả khoá
        Assert.Single(rig.Guard.Calls);
    }

    [Theory]
    [InlineData(ShipmentStatus.PickedUp)]
    [InlineData(ShipmentStatus.InTransit)]
    [InlineData(ShipmentStatus.OutForDelivery)]
    [InlineData(ShipmentStatus.DeliveryFailed)]
    [InlineData(ShipmentStatus.Redelivery)]
    [InlineData(ShipmentStatus.Returning)]
    public async Task S19_trang_thai_hoat_dong_khac_Created__KHONG_xin_khoa_shipment_create_va_chay_thang_guard(ShipmentStatus status)
    {
        using var rig = new Rig();
        var s = VanDon(status);
        rig.Shipments.Them(s);
        rig.Guard.Outcome = new IdempotencyOutcome(IdempotencyOutcomeKind.DangXuLy);

        await rig.Sut.TriggerAsync(s.Id);

        Assert.Empty(rig.Lock.Asked);
        Assert.Single(rig.Guard.Calls);
    }

    // ═════════════════════════ khoá guard + RunId đường tay (TC-53 b/c/d) ═════════════════════════

    [Fact]
    public async Task TC53_b_khoa_guard_theo_hang_tenant_van_don_RunId__man_202612140805_toi_da_40_ky_tu__payload_tat_dinh()
    {
        using var rig = new Rig();
        var s = VanDon(ShipmentStatus.InTransit);
        rig.Shipments.Them(s);
        rig.Guard.Outcome = new IdempotencyOutcome(IdempotencyOutcomeKind.DangXuLy);

        await rig.Sut.TriggerAsync(s.Id);

        var (key, payload) = Assert.Single(rig.Guard.Calls);
        Assert.Equal("shipping:reconcile-manual:ghn", key.Scope);
        Assert.Equal(ShipmentManualReconcileService.IdempotencyScopePrefix + "ghn", key.Scope);
        Assert.Equal($"host:{s.Id:N}:man:202612140805", key.Value); // host + vận đơn + RunId
        Assert.True(key.Value.Length <= IdempotencyKey.DoDaiGiaTriToiDa);
        Assert.True("man:202612140805".Length <= ShippingHubConsts.RunIdMaxLength);
        using var doc = JsonDocument.Parse(payload!);
        Assert.Equal(s.Id.ToString("N"), doc.RootElement.GetProperty("shipmentId").GetString());
        Assert.Equal("man:202612140805", doc.RootElement.GetProperty("runId").GetString());
    }

    [Fact]
    public async Task TC53_a_hai_tenant_cung_hang_cung_phut__khoa_guard_KHAC_nhau_va_ca_hai_deu_di_qua_guard()
    {
        using var rig = new Rig();
        var tenantA = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var tenantB = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var a = VanDon(ShipmentStatus.InTransit, tenantId: tenantA);
        var b = VanDon(ShipmentStatus.InTransit, tenantId: tenantB);
        rig.Shipments.Them(a);
        rig.Shipments.Them(b);
        rig.Guard.Outcome = new IdempotencyOutcome(IdempotencyOutcomeKind.DangXuLy);

        await rig.Sut.TriggerAsync(a.Id);
        await rig.Sut.TriggerAsync(b.Id);

        Assert.Equal(2, rig.Guard.Calls.Count);
        Assert.StartsWith(tenantA.ToString() + ":", rig.Guard.Calls[0].Key.Value, StringComparison.Ordinal);
        Assert.StartsWith(tenantB.ToString() + ":", rig.Guard.Calls[1].Key.Value, StringComparison.Ordinal);
        Assert.NotEqual(rig.Guard.Calls[0].Key.Value, rig.Guard.Calls[1].Key.Value);
        Assert.Equal(rig.Guard.Calls[0].Key.Scope, rig.Guard.Calls[1].Key.Scope);
    }

    [Fact]
    public async Task TC53_cd_cung_van_don_cung_phut_cung_khoa__khac_phut_khac_khoa__hai_van_don_cung_phut_hai_khoa_khac()
    {
        using var rig = new Rig();
        var x = VanDon(ShipmentStatus.InTransit);
        var y = VanDon(ShipmentStatus.OutForDelivery);
        rig.Shipments.Them(x);
        rig.Shipments.Them(y);
        rig.Guard.Outcome = new IdempotencyOutcome(IdempotencyOutcomeKind.DangXuLy);

        await rig.Sut.TriggerAsync(x.Id);                 // 08:05:30
        rig.Clock.Utc = T0.AddSeconds(20);                // 08:05:50 — CÙNG phút
        await rig.Sut.TriggerAsync(x.Id);
        await rig.Sut.TriggerAsync(y.Id);                 // (d) vận đơn khác, cùng phút
        rig.Clock.Utc = T0.AddMinutes(1);                 // 08:06:30 — phút khác
        await rig.Sut.TriggerAsync(x.Id);

        var khoa = rig.Guard.Calls.Select(c => c.Key.Value).ToArray();
        Assert.Equal(4, khoa.Length);
        Assert.Equal(khoa[0], khoa[1]);                   // (c) bấm lại cùng phút ⇒ cùng khoá guard ⇒ guard mới trả kết quả cũ
        Assert.NotEqual(khoa[0], khoa[2]);                // (d) vận đơn khác ⇒ khoá khác
        Assert.NotEqual(khoa[0], khoa[3]);                // phút khác ⇒ khoá khác (chạy thật)
        Assert.EndsWith(":man:202612140806", khoa[3], StringComparison.Ordinal);
    }

    // ═════════════════════════ ánh xạ nhánh guard → outcome ═════════════════════════

    [Fact]
    public async Task S23_guard_TraVeKetQuaCu__IsReplay_true_giu_Outcome_va_RunId_cua_lan_dau__0_gia_tri_nao_khac_bi_doi()
    {
        using var rig = new Rig();
        var s = VanDon(ShipmentStatus.InTransit);
        rig.Shipments.Them(s);
        var lanDau = new ReconcileResultDto
        {
            ShipmentId = s.Id, Outcome = ShipmentReconcileOutcome.Applied, Status = ShipmentStatus.OutForDelivery,
            PendingConfirmStatus = null, RunId = "man:202612140805", FailureCode = null, IsReplay = false,
        };
        rig.Guard.Outcome = new IdempotencyOutcome(IdempotencyOutcomeKind.TraVeKetQuaCu, JsonSerializer.Serialize(lanDau));

        var r = await rig.Sut.TriggerAsync(s.Id);

        Assert.True(r.IsReplay);                                         // bấm lại cùng phút
        Assert.Equal(ShipmentReconcileOutcome.Applied, r.Outcome);       // giữ kết cục lần đầu
        Assert.Equal("man:202612140805", r.RunId);
        Assert.Equal(ShipmentStatus.OutForDelivery, r.Status);
        Assert.Equal(s.Id, r.ShipmentId);
        Assert.Null(r.FailureCode);
        rig.AssertReconcilerKhongBiCham();                               // 0 gọi hãng ở lần phát lại
        Assert.Equal(0, rig.Shipments.SoLanSua);
    }

    [Fact]
    public async Task S23_guard_TraVeKetQuaCu_mang_CarrierFailed__phat_lai_van_giu_CarrierFailed_va_FailureCode()
    {
        using var rig = new Rig();
        var s = VanDon(ShipmentStatus.InTransit);
        rig.Shipments.Them(s);
        var lanDau = new ReconcileResultDto
        {
            ShipmentId = s.Id, Outcome = ShipmentReconcileOutcome.CarrierFailed, Status = ShipmentStatus.InTransit, RunId = "man:202612140805", FailureCode = "eCommerce:Shipping:0113",
        };
        rig.Guard.Outcome = new IdempotencyOutcome(IdempotencyOutcomeKind.TraVeKetQuaCu, JsonSerializer.Serialize(lanDau));

        var r = await rig.Sut.TriggerAsync(s.Id);

        Assert.True(r.IsReplay);
        Assert.Equal(ShipmentReconcileOutcome.CarrierFailed, r.Outcome);
        Assert.Equal("eCommerce:Shipping:0113", r.FailureCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task S23_guard_TraVeKetQuaCu_Result_rong__NEM_InvalidOperation_loi_lap_trinh_khong_im_lang(string? result)
    {
        using var rig = new Rig();
        var s = VanDon(ShipmentStatus.InTransit);
        rig.Shipments.Them(s);
        rig.Guard.Outcome = new IdempotencyOutcome(IdempotencyOutcomeKind.TraVeKetQuaCu, result);

        await Assert.ThrowsAsync<InvalidOperationException>(() => rig.Sut.TriggerAsync(s.Id));
    }

    [Fact]
    public async Task S21_guard_DangXuLy__Busy_RunId_null_IsReplay_false__KHONG_nem_Messaging_0002_dem_giu_0_gia_tri_khac_bi_doi()
    {
        using var rig = new Rig();
        var s = VanDon(ShipmentStatus.OutForDelivery, pending: ShipmentStatus.Delivered);
        rig.Shipments.Them(s);
        rig.Guard.Outcome = new IdempotencyOutcome(IdempotencyOutcomeKind.DangXuLy);

        var r = await rig.Sut.TriggerAsync(s.Id); // không ném (eCommerce:Messaging:0002 chưa map ở Host ⇒ sẽ thành 403)

        Assert.Equal(ShipmentReconcileOutcome.Busy, r.Outcome);
        Assert.Null(r.RunId);
        Assert.False(r.IsReplay);
        Assert.Null(r.FailureCode);
        Assert.Equal(ShipmentStatus.OutForDelivery, r.Status);
        Assert.Equal(ShipmentStatus.Delivered, r.PendingConfirmStatus); // trạng thái chờ giữ nguyên
        Assert.Single(rig.Guard.Calls);
        rig.AssertReconcilerKhongBiCham();
        Assert.Equal(3, s.ReconcileAttemptCount);
    }

    [Fact]
    public async Task S23_guard_XungDotPayload__NEM_InvalidOperation_payload_tat_dinh_khong_the_xung_dot__khong_tra_Busy_im_lang()
    {
        using var rig = new Rig();
        var s = VanDon(ShipmentStatus.InTransit);
        rig.Shipments.Them(s);
        rig.Guard.Outcome = new IdempotencyOutcome(IdempotencyOutcomeKind.XungDotPayload, ErrorCode: "eCommerce:Messaging:0001");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => rig.Sut.TriggerAsync(s.Id));

        Assert.Contains("lỗi lập trình", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void S19_dung_cac_phu_thuoc_dich_danh__ctor_8_tham_so_va_ShipmentReconciler_la_lop_THAT_khong_phai_interface()
    {
        var ctor = Assert.Single(typeof(ShipmentManualReconcileService).GetConstructors());
        Assert.Equal(
            new[] { "IRepository`2", "IUnitOfWorkManager", "IAbpDistributedLock", "IIdempotencyGuard", "ShipmentReconciler", "IClock", "ILogger`1", "eCommerceMetrics" },
            ctor.GetParameters().Select(p => p.ParameterType.Name).ToArray());
        Assert.Equal("shipping:reconcile-manual:", ShipmentManualReconcileService.IdempotencyScopePrefix);
    }
}

// ───────────────────────────────────────── (3) Entity: Resolve · CloseWindow · Approve ─────────────────────────────────────────

public class ShippingHubW212eEntityTests
{
    private static readonly DateTime T0 = new(2026, 12, 14, 8, 0, 0, DateTimeKind.Utc);

    private static ShipmentDiscrepancy Lech(ShipmentDiscrepancyKind kind = ShipmentDiscrepancyKind.StuckInTransit)
        => new(Guid.NewGuid(), null, Guid.NewGuid(), "202612140800", kind, ShipmentStatus.InTransit,
            kind is ShipmentDiscrepancyKind.StatusMismatch or ShipmentDiscrepancyKind.WebhookOnly ? ShipmentStatus.OutForDelivery : null, null, null, null, null, T0);

    private static CarrierStatusMapping AnhXa(DateOnly tu, DateOnly? den = null, bool xacNhan = false)
        => new(Guid.NewGuid(), null, "ghn", "delivered", ShipmentStatus.Delivered, tu, den, "ghi chu", isConfirmedByCarrier: xacNhan,
            approvedBy: xacNhan ? Guid.NewGuid() : null, approvedAtUtc: xacNhan ? T0 : null);

    // ═════════════════════════ ShipmentDiscrepancy.Resolve ═════════════════════════

    [Fact]
    public void Resolve__dat_ResolvedAtUtc_va_luu_dung_ghi_chu_ben_goi_da_che_va_cat_khoang_trang_la_viec_cua_app_service()
    {
        var d = Lech();

        d.Resolve("  da lien he hang  ", T0.AddHours(2));

        Assert.Equal(T0.AddHours(2), d.ResolvedAtUtc);
        Assert.Equal("  da lien he hang  ", d.ResolutionNote); // entity KHÔNG tự trim/che: bên gọi (ShipmentDeliveryAdminService) chịu trách nhiệm
    }

    [Fact]
    public void Resolve_lan_hai__NEM_InvalidOperation_va_KHONG_ghi_de_ghi_chu_cung_nhu_thoi_diem_cua_lan_dau__D548_2_luoi_cuoi()
    {
        var d = Lech();
        d.Resolve("ghi chu lan 1", T0.AddHours(1));

        var ex = Assert.Throws<InvalidOperationException>(() => d.Resolve("ghi chu lan 2", T0.AddHours(9)));

        Assert.Contains("đã xử lý", ex.Message, StringComparison.Ordinal);
        Assert.Equal("ghi chu lan 1", d.ResolutionNote);        // không ghi đè
        Assert.Equal(T0.AddHours(1), d.ResolvedAtUtc);
    }

    [Fact]
    public void Resolve_lan_hai_cung_noi_dung__van_NEM_domain_khong_tu_nuot__tinh_idempotent_nam_o_app_service_khong_phai_entity()
        => Assert.Throws<InvalidOperationException>(() =>
        {
            var d = Lech();
            d.Resolve("x", T0);
            d.Resolve("x", T0);
        });

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Resolve_ghi_chu_rong__NEM_ArgumentException_va_lech_van_CHUA_xu_ly(string? note)
    {
        var d = Lech();

        Assert.ThrowsAny<ArgumentException>(() => d.Resolve(note!, T0));

        Assert.Null(d.ResolvedAtUtc);
        Assert.Null(d.ResolutionNote);
    }

    [Fact]
    public void Resolve_ghi_chu_dung_tran_2048_duoc__tran_cong_1_NEM()
    {
        var d = Lech();
        d.Resolve(new string('a', ShippingHubConsts.ResolutionNoteMaxLength), T0);
        Assert.Equal(2048, d.ResolutionNote!.Length);

        var d2 = Lech();
        Assert.ThrowsAny<ArgumentException>(() => d2.Resolve(new string('a', ShippingHubConsts.ResolutionNoteMaxLength + 1), T0));
        Assert.Null(d2.ResolvedAtUtc);
    }

    [Fact]
    public void Resolve_roi_partial_unique_cho_mo__MarkSeen_sau_Resolve_NEM__lech_tai_dien_phai_la_dong_MOI_BR013()
    {
        var d = Lech();
        d.Resolve("xong", T0.AddHours(1));

        Assert.Throws<InvalidOperationException>(() => d.MarkSeen(T0.AddHours(2)));
        Assert.Equal(T0, d.LastSeenAtUtc); // LastSeenAtUtc không bị đẩy tiếp trên dòng đã xử lý
    }

    // ═════════════════════════ CarrierStatusMapping.CloseWindow ═════════════════════════

    [Fact]
    public void CloseWindow_khung_khong_han__dat_EffectiveTo_dau_ngay_UTC_va_khong_doi_trang_thai_xac_nhan()
    {
        var m = AnhXa(new DateOnly(2026, 1, 1), xacNhan: true);

        m.CloseWindow(new DateOnly(2026, 12, 15));

        Assert.Equal(new DateOnly(2026, 12, 15), m.EffectiveTo);
        Assert.Equal(ShipmentStatus.Delivered, m.InternalStatus); // không đổi nội dung (cấm sửa đè)
        Assert.True(m.IsConfirmedByCarrier);
        Assert.False(m.IsEffectiveOn(new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc))); // loại trừ biên
        Assert.True(m.IsEffectiveOn(new DateTime(2026, 12, 14, 23, 59, 59, DateTimeKind.Utc)));
    }

    [Fact]
    public void CloseWindow_RUT_NGAN_khung_co_han_duoc__MO_RONG_khung_NEM__chi_rut_ngan()
    {
        var m = AnhXa(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));

        m.CloseWindow(new DateOnly(2026, 6, 1)); // rút ngắn: OK
        Assert.Equal(new DateOnly(2026, 6, 1), m.EffectiveTo);

        var ex = Assert.Throws<ArgumentException>(() => m.CloseWindow(new DateOnly(2026, 9, 1))); // mở rộng
        Assert.Contains("rút ngắn", ex.Message, StringComparison.Ordinal);
        Assert.Equal(new DateOnly(2026, 6, 1), m.EffectiveTo); // không đổi khi ném

        m.CloseWindow(new DateOnly(2026, 6, 1)); // cùng giá trị: không mở rộng ⇒ chấp nhận (idempotent)
        Assert.Equal(new DateOnly(2026, 6, 1), m.EffectiveTo);
    }

    [Theory]
    [InlineData(2026, 1, 1)]  // = EffectiveFrom
    [InlineData(2025, 12, 31)] // trước EffectiveFrom
    public void CloseWindow_EffectiveTo_khong_sau_EffectiveFrom__NEM_va_khung_giu_nguyen(int nam, int thang, int ngay)
    {
        var m = AnhXa(new DateOnly(2026, 1, 1));

        Assert.Throws<ArgumentException>(() => m.CloseWindow(new DateOnly(nam, thang, ngay)));

        Assert.Null(m.EffectiveTo);
    }

    [Fact]
    public void CloseWindow_ngay_ke_tiep_EffectiveFrom_la_khung_1_ngay_hop_le()
    {
        var m = AnhXa(new DateOnly(2026, 1, 1));

        m.CloseWindow(new DateOnly(2026, 1, 2));

        Assert.True(m.IsEffectiveOn(new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)));
        Assert.False(m.IsEffectiveOn(new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc)));
    }

    // ═════════════════════════ CarrierStatusMapping.Approve ═════════════════════════

    [Fact]
    public void Approve_lan_dau__true_dat_IsConfirmedByCarrier_ApprovedBy_ApprovedAtUtc()
    {
        var m = AnhXa(new DateOnly(2026, 1, 1));
        var nguoi = Guid.NewGuid();
        Assert.False(m.IsConfirmedByCarrier);

        var doi = m.Approve(nguoi, T0);

        Assert.True(doi);
        Assert.True(m.IsConfirmedByCarrier);
        Assert.Equal(nguoi, m.ApprovedBy);
        Assert.Equal(T0, m.ApprovedAtUtc);
    }

    [Fact]
    public void Approve_lan_hai_nguoi_khac__false_va_KHONG_doi_ApprovedBy_ApprovedAtUtc__idempotent_BR004()
    {
        var m = AnhXa(new DateOnly(2026, 1, 1));
        var nguoi1 = Guid.NewGuid();
        m.Approve(nguoi1, T0);

        var doi = m.Approve(Guid.NewGuid(), T0.AddDays(3));

        Assert.False(doi);
        Assert.Equal(nguoi1, m.ApprovedBy);
        Assert.Equal(T0, m.ApprovedAtUtc);
    }

    [Fact]
    public void Approve_dong_dung_tao_voi_xac_nhan_san__false_khong_ghi_de_nguoi_duyet_goc()
    {
        var m = AnhXa(new DateOnly(2026, 1, 1), xacNhan: true);
        var goc = m.ApprovedBy;

        Assert.False(m.Approve(Guid.NewGuid(), T0.AddDays(1)));

        Assert.Equal(goc, m.ApprovedBy);
        Assert.Equal(T0, m.ApprovedAtUtc);
    }

    [Fact]
    public void Approve_nguoi_duyet_rong__NEM_va_dong_van_chua_xac_nhan()
    {
        var m = AnhXa(new DateOnly(2026, 1, 1));

        Assert.Throws<ArgumentException>(() => m.Approve(Guid.Empty, T0));

        Assert.False(m.IsConfirmedByCarrier);
        Assert.Null(m.ApprovedBy);
        Assert.Null(m.ApprovedAtUtc);
    }
}
