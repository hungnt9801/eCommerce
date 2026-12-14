using System.Reflection;
using eCommerce.Kernel.Locking;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Events;
using eCommerce.ShippingHub.Shipments;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Auditing;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Linq;
using Volo.Abp.Uow;
using Volo.Abp.Validation;

namespace eCommerce.ShippingHub.Tests;

// ═══════════════════════════════════════════════════════════════════════════════════════════════
//  SHP-002 W21-2e LƯỢT 1 (N254, qa) — tầng UNIT cho ShipmentDeliveryAdminService + ShipmentOverrideService
//  Fake in-memory theo khuôn RepoGia (D-229): MỌI thành viên ngoài đường đi NÉM; khoá/guard/bus ghi lại lời gọi. KHÔNG "allow all".
//  Phần cần PostgreSQL thật (filter tenant, 23505 trùng khung, xmin lệch) ⇒ danh sách "để integration lượt 2" ở docs/tests/SHP-002-testplan.md.
// ═══════════════════════════════════════════════════════════════════════════════════════════════

internal sealed class ShpAuditQa : IAuditingManager
{
    public AuditLogInfo Log { get; } = new();
    public IAuditLogScope? Current { get; }
    public ShpAuditQa() => Current = new AuditLogScope(Log);
    public IAuditLogSaveHandle BeginScope() => throw new NotSupportedException();
}

/// <summary>Bus giả: ghi lại các ETO được phát (<c>PublishAsync(Type, object, …)</c>); mọi lời gọi khác ném.</summary>
public class ShpEventBusQa : DispatchProxy
{
    public List<(Type Type, object Data, bool OnUow, bool Outbox)> Published { get; } = new();

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod!.Name == "PublishAsync" && args is { Length: 4 } && args[0] is Type t)
        {
            Published.Add((t, args[1]!, (bool)args[2]!, (bool)args[3]!));
            return Task.CompletedTask;
        }

        throw new InvalidOperationException($"IDistributedEventBus.'{targetMethod.Name}' không được gọi trong test này.");
    }
}

public class ShippingHubW212eAdminServiceTests
{
    private static readonly DateTime T0 = new(2026, 12, 14, 8, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Nguoi = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private sealed class Rig
    {
        public RepoGia<Shipment> Shipments { get; } = new();
        public RepoGia<ShipmentEvent> Events { get; } = new();
        public RepoGia<ShipmentDiscrepancy> Discrepancies { get; } = new();
        public RepoGia<CarrierStatusMapping> Mappings { get; } = new();
        public NoopUowManagerProxy Uow { get; }
        public TenantDiaChiGia Tenant { get; } = new();
        public NguoiDungDiaChiGia User { get; } = new() { Id = Nguoi };
        public ShpFixedClockQa Clock { get; } = new(T0);
        public ShpLockQa Lock { get; } = new();
        public ShpFakeSettings Settings { get; } = new();
        public ShpAuditQa Audit { get; } = new();
        public ShpCapturingLogger<ShipmentDeliveryAdminService> Log { get; } = new();
        public ShipmentDeliveryAdminService Sut { get; }

        public Rig()
        {
            Uow = (NoopUowManagerProxy)(object)DispatchProxy.Create<IUnitOfWorkManager, NoopUowManagerProxy>();
            Sut = new ShipmentDeliveryAdminService(
                Shipments, Events, Discrepancies, Mappings,
                new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()),
                (IUnitOfWorkManager)(object)Uow, Tenant, User, new FakeGuidGenerator(), Clock, Log, Lock, Settings, Audit);
        }

        public ShipmentDiscrepancy ThemLech(ShipmentDiscrepancyKind kind = ShipmentDiscrepancyKind.StuckInTransit, DateTime? luc = null, Guid? shipmentId = null, string runId = "202612140800")
        {
            var d = new ShipmentDiscrepancy(Guid.NewGuid(), Tenant.Id, shipmentId ?? Guid.NewGuid(), runId, kind, ShipmentStatus.InTransit,
                kind is ShipmentDiscrepancyKind.StatusMismatch or ShipmentDiscrepancyKind.WebhookOnly ? ShipmentStatus.OutForDelivery : null, null, null, null, null, luc ?? T0);
            Discrepancies.Them(d);
            return d;
        }

        public CarrierStatusMapping ThemAnhXa(string provider, string code, DateOnly tu, DateOnly? den = null, bool xacNhan = false, ShipmentStatus status = ShipmentStatus.Delivered, string? note = "ghi chu")
        {
            var m = new CarrierStatusMapping(Guid.NewGuid(), Tenant.Id, provider, code, status, tu, den, note, isConfirmedByCarrier: xacNhan,
                approvedBy: xacNhan ? Guid.NewGuid() : null, approvedAtUtc: xacNhan ? T0 : null);
            Mappings.Them(m);
            return m;
        }

        public Shipment ThemVanDon(ShipmentStatus status, string? maHang = "TRK-1", string provider = "ghn")
        {
            var orderId = Guid.NewGuid();
            var s = new Shipment(Guid.NewGuid(), Tenant.Id, orderId, "DH-ADM", 1, "pos", provider, ShipmentCodes.TaoClientOrderCode(orderId, 1), 250000m, "VND", T0.AddDays(-1));
            void Dat(string ten, object? v) => typeof(Shipment).GetProperty(ten, BindingFlags.Public | BindingFlags.Instance)!.SetValue(s, v);
            Dat(nameof(Shipment.Status), status);
            Dat(nameof(Shipment.ProviderTrackingCode), maHang);
            Shipments.Them(s);
            return s;
        }

        public ShipmentEvent ThemSuKien(string tracking, DateTime nhan, DateTime? hang, string eventId, string provider = "ghn", string? statusCode = "delivering")
        {
            var e = new ShipmentEvent(Guid.NewGuid(), Tenant.Id, provider, eventId, tracking, statusCode, hang, nhan, new string('a', 64), 1,
                "{\"secret\":\"***\",\"phone\":\"***678\"}", "198.51.100.7", "corr");
            Events.Them(e);
            return e;
        }
    }

    // ═════════════════════════ ResolveDiscrepancyAsync (D-548 (2)(5), BR-006, BR-013) ═════════════════════════

    [Fact]
    public async Task Resolve_happy__ghi_chu_duoc_CHE_PII_luu_ResolvedAtUtc_dung_1_comment_audit_khoa_dung_ten_discrepancy_resolve_va_nha_khoa()
    {
        var rig = new Rig();
        var d = rig.ThemLech();

        var dto = await rig.Sut.ResolveAsync(new ResolveDiscrepancyDto { Id = d.Id, ResolutionNote = "  da goi khach 0912345678 va mail a.b@gmail.com xac nhan  " });

        Assert.Equal(d.Id, dto.Id);
        Assert.Equal(T0, dto.ResolvedAtUtc);
        Assert.NotNull(dto.ResolutionNote);
        Assert.DoesNotContain("0912345678", dto.ResolutionNote!, StringComparison.Ordinal); // BR-006: không lưu SĐT thô
        Assert.DoesNotContain("a.b@gmail.com", dto.ResolutionNote!, StringComparison.Ordinal);
        Assert.Contains("***", dto.ResolutionNote!, StringComparison.Ordinal);
        Assert.Equal(dto.ResolutionNote, d.ResolutionNote); // cột lưu = bản đã che
        Assert.Equal(1, rig.Discrepancies.SoLanSua);

        var comment = Assert.Single(rig.Audit.Log.Comments);
        Assert.Contains(d.Id.ToString(), comment, StringComparison.Ordinal);
        Assert.Contains(Nguoi.ToString("N"), comment, StringComparison.Ordinal);
        Assert.DoesNotContain("0912345678", comment, StringComparison.Ordinal);

        var xin = Assert.Single(rig.Lock.Asked);
        Assert.Equal($"shipping:discrepancy-resolve:host:{d.Id:N}", xin.Name);            // D-548 ⑥ (5): đúng tên khoá
        Assert.Equal(TimeSpan.FromSeconds(ShippingHubSettingNames.Defaults.LockWaitSeconds), xin.Timeout);
        Assert.Equal(1, rig.Lock.Released);
        Assert.Equal(1, rig.Uow.Begins);
        Assert.Equal(1, rig.Uow.Completes);
    }

    [Fact]
    public async Task Resolve_lan_hai_khac_ghi_chu__tra_ghi_chu_va_ResolvedAtUtc_cua_LAN_DAU_dung_1_comment_0_ghi_them__D548_6_2()
    {
        var rig = new Rig();
        var d = rig.ThemLech();
        var lan1 = await rig.Sut.ResolveAsync(new ResolveDiscrepancyDto { Id = d.Id, ResolutionNote = "ghi chu lan 1" });
        rig.Clock.Utc = T0.AddHours(3);

        var lan2 = await rig.Sut.ResolveAsync(new ResolveDiscrepancyDto { Id = d.Id, ResolutionNote = "ghi chu lan 2 KHAC" });

        Assert.Equal("ghi chu lan 1", lan2.ResolutionNote);   // không ghi đè
        Assert.Equal(lan1.ResolvedAtUtc, lan2.ResolvedAtUtc); // thời điểm lần đầu
        Assert.Equal(T0, lan2.ResolvedAtUtc);
        Assert.Equal(1, rig.Discrepancies.SoLanSua);          // 0 ghi ở lần 2
        Assert.Single(rig.Audit.Log.Comments);                // đúng 1 comment
        Assert.Equal(2, rig.Lock.Asked.Count);                // lần 2 vẫn xin khoá (đọc lại TRONG khoá) rồi nhả
        Assert.Equal(2, rig.Lock.Released);
        Assert.Contains(rig.Log.Lines, l => l.Contains("đã xử lý trước đó", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Resolve_khoa_ban__NEM_eCommerce_Lock_0001_voi_ten_khoa__0_doc_0_ghi_0_uow_0_comment__D548_6_5()
    {
        var rig = new Rig();
        var d = rig.ThemLech();
        rig.Lock.AlwaysBusy = true;

        var ex = await Assert.ThrowsAsync<BusinessException>(() => rig.Sut.ResolveAsync(new ResolveDiscrepancyDto { Id = d.Id, ResolutionNote = "x" }));

        Assert.Equal(LockErrorCodes.KhongGianhDuocKhoa, ex.Code);
        Assert.Equal("eCommerce:Lock:0001", ex.Code);
        Assert.Equal($"shipping:discrepancy-resolve:host:{d.Id:N}", ex.Data["khoa"]);
        Assert.Null(d.ResolvedAtUtc);
        Assert.Null(d.ResolutionNote);
        Assert.Equal(0, rig.Discrepancies.SoLanSua);
        Assert.Equal(0, rig.Uow.Begins);
        Assert.Empty(rig.Audit.Log.Comments);
    }

    [Fact]
    public async Task Resolve_khoa_theo_tenant_hien_tai__ten_khoa_mang_tenantId_khong_phai_host()
    {
        var rig = new Rig();
        rig.Tenant.Id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var d = rig.ThemLech();

        await rig.Sut.ResolveAsync(new ResolveDiscrepancyDto { Id = d.Id, ResolutionNote = "ok" });

        Assert.Equal($"shipping:discrepancy-resolve:11111111-1111-1111-1111-111111111111:{d.Id:N}", Assert.Single(rig.Lock.Asked).Name);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("")]
    public async Task Resolve_setting_LockWaitSeconds_sai__roi_ve_mac_dinh_10_giay(string raw)
    {
        var rig = new Rig();
        rig.Settings.GiaTri[ShippingHubSettingNames.LockWaitSeconds] = raw;
        var d = rig.ThemLech();

        await rig.Sut.ResolveAsync(new ResolveDiscrepancyDto { Id = d.Id, ResolutionNote = "ok" });

        Assert.Equal(TimeSpan.FromSeconds(10), Assert.Single(rig.Lock.Asked).Timeout);
    }

    [Fact]
    public async Task Resolve_setting_LockWaitSeconds_hop_le__dung_gia_tri_cau_hinh()
    {
        var rig = new Rig();
        rig.Settings.GiaTri[ShippingHubSettingNames.LockWaitSeconds] = "7";
        var d = rig.ThemLech();

        await rig.Sut.ResolveAsync(new ResolveDiscrepancyDto { Id = d.Id, ResolutionNote = "ok" });

        Assert.Equal(TimeSpan.FromSeconds(7), Assert.Single(rig.Lock.Asked).Timeout);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    public async Task Resolve_sai_du_lieu_ghi_chu_rong__AbpValidation_400_TRUOC_khoa__0_khoa_0_ghi(string? note)
    {
        var rig = new Rig();
        var d = rig.ThemLech();

        await Assert.ThrowsAsync<AbpValidationException>(() => rig.Sut.ResolveAsync(new ResolveDiscrepancyDto { Id = d.Id, ResolutionNote = note! }));

        Assert.Empty(rig.Lock.Asked);
        Assert.Equal(0, rig.Discrepancies.SoLanSua);
        Assert.Null(d.ResolvedAtUtc);
    }

    [Fact]
    public async Task Resolve_ghi_chu_dai_hon_2048_hoac_Id_rong__AbpValidation_0_khoa()
    {
        var rig = new Rig();
        var d = rig.ThemLech();

        await Assert.ThrowsAsync<AbpValidationException>(() => rig.Sut.ResolveAsync(new ResolveDiscrepancyDto { Id = d.Id, ResolutionNote = new string('a', 2049) }));
        await Assert.ThrowsAsync<AbpValidationException>(() => rig.Sut.ResolveAsync(new ResolveDiscrepancyDto { Id = Guid.Empty, ResolutionNote = "ok" }));
        await Assert.ThrowsAsync<ArgumentNullException>(() => rig.Sut.ResolveAsync(null!));

        Assert.Empty(rig.Lock.Asked);
    }

    [Fact]
    public async Task Resolve_ghi_chu_dung_tran_2048_duoc_luu()
    {
        var rig = new Rig();
        var d = rig.ThemLech();

        var dto = await rig.Sut.ResolveAsync(new ResolveDiscrepancyDto { Id = d.Id, ResolutionNote = new string('a', 2048) });

        Assert.Equal(2048, dto.ResolutionNote!.Length);
    }

    [Fact]
    public async Task Resolve_khong_thay_lech__EntityNotFound_va_khoa_van_duoc_NHA()
    {
        var rig = new Rig();

        await Assert.ThrowsAsync<EntityNotFoundException>(() => rig.Sut.ResolveAsync(new ResolveDiscrepancyDto { Id = Guid.NewGuid(), ResolutionNote = "ok" }));

        Assert.Equal(1, rig.Lock.Released);
        Assert.Empty(rig.Audit.Log.Comments);
    }

    // ═════════════════════════ GetDiscrepanciesAsync ═════════════════════════

    [Fact]
    public async Task GetDiscrepancies_thu_tu_co_dinh_DetectedAtUtc_giam_dan_roi_Id_giam_dan_phan_trang_va_Total()
    {
        var rig = new Rig();
        var cu = rig.ThemLech(luc: T0.AddHours(-3));
        var moi = rig.ThemLech(luc: T0);
        var giua = rig.ThemLech(luc: T0.AddHours(-1));

        var trang = await rig.Sut.GetDiscrepanciesAsync(new GetDiscrepanciesInput { MaxResultCount = 2 });

        Assert.Equal(3, trang.TotalCount);
        Assert.Equal(new[] { moi.Id, giua.Id }, trang.Items.Select(i => i.Id).ToArray());
        var trang2 = await rig.Sut.GetDiscrepanciesAsync(new GetDiscrepanciesInput { SkipCount = 2, MaxResultCount = 2 });
        Assert.Equal(new[] { cu.Id }, trang2.Items.Select(i => i.Id).ToArray());
    }

    [Fact]
    public async Task GetDiscrepancies_loc_Resolved_true_false_null_Kind_va_ShipmentId()
    {
        var rig = new Rig();
        var shipment = Guid.NewGuid();
        var mo = rig.ThemLech(ShipmentDiscrepancyKind.StuckInTransit, shipmentId: shipment);
        var xong = rig.ThemLech(ShipmentDiscrepancyKind.StatusMismatch);
        xong.Resolve("da xu ly", T0.AddHours(1));

        Assert.Equal(new[] { mo.Id }, (await rig.Sut.GetDiscrepanciesAsync(new GetDiscrepanciesInput { Resolved = false })).Items.Select(i => i.Id).ToArray());
        Assert.Equal(new[] { xong.Id }, (await rig.Sut.GetDiscrepanciesAsync(new GetDiscrepanciesInput { Resolved = true })).Items.Select(i => i.Id).ToArray());
        Assert.Equal(2, (await rig.Sut.GetDiscrepanciesAsync(new GetDiscrepanciesInput { Resolved = null })).TotalCount);
        Assert.Equal(new[] { xong.Id }, (await rig.Sut.GetDiscrepanciesAsync(new GetDiscrepanciesInput { Kind = ShipmentDiscrepancyKind.StatusMismatch })).Items.Select(i => i.Id).ToArray());
        Assert.Equal(new[] { mo.Id }, (await rig.Sut.GetDiscrepanciesAsync(new GetDiscrepanciesInput { ShipmentId = shipment })).Items.Select(i => i.Id).ToArray());
        Assert.Empty((await rig.Sut.GetDiscrepanciesAsync(new GetDiscrepanciesInput { ShipmentId = Guid.NewGuid() })).Items);
    }

    [Fact]
    public async Task GetDiscrepancies_DTO_mang_tien_va_loai_tien_RIENG_cho_tung_so_D544_Q5()
    {
        var rig = new Rig();
        var d = new ShipmentDiscrepancy(Guid.NewGuid(), null, Guid.NewGuid(), "202612140800", ShipmentDiscrepancyKind.AmountMismatch, ShipmentStatus.OutForDelivery, null, 250000m, 249000m, "VND", "VND", T0);
        rig.Discrepancies.Them(d);

        var dto = Assert.Single((await rig.Sut.GetDiscrepanciesAsync(new GetDiscrepanciesInput())).Items);

        Assert.Equal(250000m, dto.ExpectedAmount);
        Assert.Equal(249000m, dto.ActualAmount);
        Assert.Equal("VND", dto.Currency);
        Assert.Equal("VND", dto.ActualCurrency);
        Assert.Equal(ShipmentDiscrepancyKind.AmountMismatch, dto.Kind);
        Assert.Equal("202612140800", dto.RunId);
    }

    // ═════════════════════════ GetEventsAsync ═════════════════════════

    [Fact]
    public async Task GetEvents_thu_tu_ProviderOccurredAt_hoac_ReceivedAt_tang_dan_va_chi_lay_su_kien_cua_van_don_theo_hang_ma()
    {
        var rig = new Rig();
        var s = rig.ThemVanDon(ShipmentStatus.InTransit, "TRK-1");
        var muon = rig.ThemSuKien("TRK-1", nhan: T0.AddHours(-1), hang: T0.AddHours(-1), "E3");
        var som = rig.ThemSuKien("TRK-1", nhan: T0, hang: T0.AddHours(-5), "E1");          // hãng báo sớm nhưng nhận muộn
        var khongGio = rig.ThemSuKien("TRK-1", nhan: T0.AddHours(-3), hang: null, "E2");  // dùng ReceivedAtUtc
        rig.ThemSuKien("TRK-OTHER", nhan: T0, hang: null, "E9");                          // vận đơn khác
        rig.ThemSuKien("TRK-1", nhan: T0, hang: null, "E8", provider: "ghtk");            // hãng khác cùng mã

        var trang = await rig.Sut.GetEventsAsync(new GetShipmentEventsInput { ShipmentId = s.Id });

        Assert.Equal(3, trang.TotalCount);
        Assert.Equal(new[] { som.Id, khongGio.Id, muon.Id }, trang.Items.Select(i => i.Id).ToArray());
        Assert.All(trang.Items, i => Assert.Equal(ShipmentEventStatus.Received, i.Status));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task GetEvents_van_don_chua_co_ma_hang__tra_rong_khong_nem(string? ma)
    {
        var rig = new Rig();
        var s = rig.ThemVanDon(ShipmentStatus.Draft, ma);
        rig.ThemSuKien("TRK-1", T0, null, "E1");

        var trang = await rig.Sut.GetEventsAsync(new GetShipmentEventsInput { ShipmentId = s.Id });

        Assert.Equal(0, trang.TotalCount);
        Assert.Empty(trang.Items);
    }

    [Fact]
    public async Task GetEvents_khong_thay_van_don__EntityNotFound()
    {
        var rig = new Rig();

        await Assert.ThrowsAsync<EntityNotFoundException>(() => rig.Sut.GetEventsAsync(new GetShipmentEventsInput { ShipmentId = Guid.NewGuid() }));
    }

    [Fact]
    public async Task GetEvents_phan_trang_Skip_Max_giu_Total()
    {
        var rig = new Rig();
        var s = rig.ThemVanDon(ShipmentStatus.InTransit);
        for (var i = 0; i < 5; i++)
            rig.ThemSuKien("TRK-1", T0.AddMinutes(i), null, "E" + i);

        var trang = await rig.Sut.GetEventsAsync(new GetShipmentEventsInput { ShipmentId = s.Id, SkipCount = 3, MaxResultCount = 10 });

        Assert.Equal(5, trang.TotalCount);
        Assert.Equal(2, trang.Items.Count);
    }

    // ═════════════════════════ GetStatusMappingsAsync ═════════════════════════

    [Fact]
    public async Task GetMappings_thu_tu_hang_ma_tho_EffectiveFrom_giam_dan__loc_hang_khong_phan_biet_hoa_thuong_va_IsConfirmed()
    {
        var rig = new Rig();
        var a2 = rig.ThemAnhXa("ghn", "delivered", new DateOnly(2026, 6, 1));
        var a1 = rig.ThemAnhXa("ghn", "delivered", new DateOnly(2026, 1, 1), new DateOnly(2026, 6, 1), xacNhan: true);
        var b = rig.ThemAnhXa("ghn", "cancel", new DateOnly(2026, 1, 1));
        var c = rig.ThemAnhXa("ghtk", "delivered", new DateOnly(2026, 1, 1));

        var tatCa = await rig.Sut.GetMappingsAsync(new GetStatusMappingsInput());
        Assert.Equal(new[] { b.Id, a2.Id, a1.Id, c.Id }, tatCa.Items.Select(i => i.Id).ToArray());

        Assert.Equal(new[] { b.Id, a2.Id, a1.Id }, (await rig.Sut.GetMappingsAsync(new GetStatusMappingsInput { ProviderCode = "  GHN " })).Items.Select(i => i.Id).ToArray());
        Assert.Equal(new[] { a1.Id }, (await rig.Sut.GetMappingsAsync(new GetStatusMappingsInput { IsConfirmedByCarrier = true })).Items.Select(i => i.Id).ToArray());
        Assert.Equal(2, (await rig.Sut.GetMappingsAsync(new GetStatusMappingsInput { ProviderStatusCode = "delivered", ProviderCode = "ghn" })).TotalCount);
        Assert.True(tatCa.Items.All(i => i.IsShared)); // host ⇒ dòng dùng chung
    }

    // ═════════════════════════ UpsertStatusMappingAsync (D-548 (3)) ═════════════════════════

    private static UpsertStatusMappingDto Up(string code = "delivered", DateOnly? tu = null, DateOnly? den = null, ShipmentStatus st = ShipmentStatus.Delivered, string? note = "ghi chu", bool xacNhan = false, string provider = "ghn")
        => new() { ProviderCode = provider, ProviderStatusCode = code, InternalStatus = st, EffectiveFrom = tu ?? new DateOnly(2026, 12, 20), EffectiveTo = den, Note = note, IsConfirmedByCarrier = xacNhan };

    [Fact]
    public async Task Upsert_ma_moi__tao_dong_chuan_hoa_hang_chu_thuong_tenant_hien_tai_va_ghi_dung_1_comment_audit()
    {
        var rig = new Rig();

        var dto = await rig.Sut.UpsertMappingAsync(Up(provider: " GHN ", code: " delivered "), canApprove: false);

        Assert.Equal("ghn", dto.ProviderCode);
        Assert.Equal("delivered", dto.ProviderStatusCode);
        Assert.False(dto.IsConfirmedByCarrier);
        Assert.Null(dto.ApprovedBy);
        Assert.True(dto.IsShared);
        Assert.Equal(1, rig.Mappings.SoLanChen);
        Assert.Equal(0, rig.Mappings.SoLanSua);
        var cmt = Assert.Single(rig.Audit.Log.Comments);
        Assert.Contains("ghn/delivered", cmt, StringComparison.Ordinal);
        Assert.Contains("old=none", cmt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Upsert_cung_khoa_cung_noi_dung__tra_dong_cu_cung_Id_0_ghi_0_comment_idempotent()
    {
        var rig = new Rig();
        var cu = rig.ThemAnhXa("ghn", "delivered", new DateOnly(2026, 12, 20), note: "ghi chu");

        var dto = await rig.Sut.UpsertMappingAsync(Up(), canApprove: false);

        Assert.Equal(cu.Id, dto.Id);
        Assert.Equal(0, rig.Mappings.SoLanChen);
        Assert.Equal(0, rig.Mappings.SoLanSua);
        Assert.Empty(rig.Audit.Log.Comments);
    }

    [Fact]
    public async Task Upsert_cung_khoa_KHAC_noi_dung__400_cam_sua_de_0_ghi_dong_cu_nguyen_ven()
    {
        var rig = new Rig();
        var cu = rig.ThemAnhXa("ghn", "delivered", new DateOnly(2026, 12, 20), status: ShipmentStatus.Delivered);

        await Assert.ThrowsAsync<AbpValidationException>(() => rig.Sut.UpsertMappingAsync(Up(st: ShipmentStatus.Returned), canApprove: false));

        Assert.Equal(ShipmentStatus.Delivered, cu.InternalStatus);
        Assert.Equal(0, rig.Mappings.SoLanChen);
        Assert.Equal(0, rig.Mappings.SoLanSua);
    }

    [Fact]
    public async Task Upsert_dong_khung_dang_hieu_luc_tai_EffectiveFrom_moi__khung_cu_EffectiveTo_dat_bang_EffectiveFrom_moi_va_dong_moi_duoc_tao()
    {
        var rig = new Rig();
        var cu = rig.ThemAnhXa("ghn", "delivered", new DateOnly(2026, 1, 1), status: ShipmentStatus.Delivered);

        var dto = await rig.Sut.UpsertMappingAsync(Up(tu: new DateOnly(2026, 12, 20), st: ShipmentStatus.Returned), canApprove: false);

        Assert.Equal(new DateOnly(2026, 12, 20), cu.EffectiveTo);
        Assert.Equal(ShipmentStatus.Delivered, cu.InternalStatus); // dòng cũ KHÔNG bị sửa nội dung
        Assert.Equal(ShipmentStatus.Returned, dto.InternalStatus);
        Assert.NotEqual(cu.Id, dto.Id);
        Assert.Equal(1, rig.Mappings.SoLanChen);
        Assert.Equal(1, rig.Mappings.SoLanSua);
        Assert.Contains("closed@2026-12-20", Assert.Single(rig.Audit.Log.Comments), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Upsert_D548_3b_dong_khung_lui_ve_qua_khu__400_0_ghi_khung_cu_van_mo__ngay_hom_nay_UTC_van_duoc()
    {
        var rig = new Rig();
        var cu = rig.ThemAnhXa("ghn", "delivered", new DateOnly(2026, 1, 1));

        // hôm qua (clock = 2026-12-14) ⇒ 400
        await Assert.ThrowsAsync<AbpValidationException>(() => rig.Sut.UpsertMappingAsync(Up(tu: new DateOnly(2026, 12, 13), st: ShipmentStatus.Returned), canApprove: false));
        Assert.Null(cu.EffectiveTo);
        Assert.Equal(0, rig.Mappings.SoLanChen);
        Assert.Equal(0, rig.Mappings.SoLanSua);

        // đúng hôm nay ⇒ được
        var dto = await rig.Sut.UpsertMappingAsync(Up(tu: new DateOnly(2026, 12, 14), st: ShipmentStatus.Returned), canApprove: false);
        Assert.Equal(new DateOnly(2026, 12, 14), cu.EffectiveTo);
        Assert.Equal(ShipmentStatus.Returned, dto.InternalStatus);
    }

    [Fact]
    public async Task Upsert_D548_3b_ma_MOI_chua_co_khung_nao__EffectiveFrom_qua_khu_van_tao_duoc()
    {
        var rig = new Rig();

        var dto = await rig.Sut.UpsertMappingAsync(Up(tu: new DateOnly(2026, 1, 5)), canApprove: false);

        Assert.Equal(new DateOnly(2026, 1, 5), dto.EffectiveFrom);
        Assert.Equal(1, rig.Mappings.SoLanChen);
    }

    [Fact]
    public async Task Upsert_D548_3a_khung_moi_CHONG_len_khung_sau_cua_cung_ma__400_0_ghi__EffectiveTo_dung_dau_khung_sau_thi_hop_le()
    {
        var rig = new Rig();
        var sau = rig.ThemAnhXa("ghn", "delivered", new DateOnly(2027, 1, 1));

        // không hạn ⇒ chồng
        await Assert.ThrowsAsync<AbpValidationException>(() => rig.Sut.UpsertMappingAsync(Up(tu: new DateOnly(2026, 12, 20), den: null), canApprove: false));
        // EffectiveTo vượt đầu khung sau ⇒ chồng
        await Assert.ThrowsAsync<AbpValidationException>(() => rig.Sut.UpsertMappingAsync(Up(tu: new DateOnly(2026, 12, 20), den: new DateOnly(2027, 1, 2)), canApprove: false));
        Assert.Equal(0, rig.Mappings.SoLanChen);
        Assert.Equal(0, rig.Mappings.SoLanSua);

        // EffectiveTo = đầu khung sau (loại trừ) ⇒ không chồng
        var dto = await rig.Sut.UpsertMappingAsync(Up(tu: new DateOnly(2026, 12, 20), den: new DateOnly(2027, 1, 1)), canApprove: false);
        Assert.Equal(new DateOnly(2027, 1, 1), dto.EffectiveTo);
        Assert.Null(sau.EffectiveTo);
    }

    [Fact]
    public async Task Upsert_IsConfirmedByCarrier_true_thieu_quyen_Approve__AbpAuthorization_0_ghi__co_quyen_thi_ApprovedBy_la_nguoi_goi()
    {
        var rig = new Rig();

        await Assert.ThrowsAsync<AbpAuthorizationException>(() => rig.Sut.UpsertMappingAsync(Up(xacNhan: true), canApprove: false));
        Assert.Equal(0, rig.Mappings.SoLanChen);

        var dto = await rig.Sut.UpsertMappingAsync(Up(xacNhan: true), canApprove: true);

        Assert.True(dto.IsConfirmedByCarrier);
        Assert.Equal(Nguoi, dto.ApprovedBy);
        Assert.Equal(T0, dto.ApprovedAtUtc);
    }

    [Fact]
    public async Task Upsert_xac_nhan_nhung_khong_xac_dinh_duoc_nguoi_goi__AbpAuthorization_0_ghi()
    {
        var rig = new Rig();
        rig.User.Id = null;

        await Assert.ThrowsAsync<AbpAuthorizationException>(() => rig.Sut.UpsertMappingAsync(Up(xacNhan: true), canApprove: true));

        Assert.Equal(0, rig.Mappings.SoLanChen);
    }

    [Fact]
    public async Task Upsert_thay_khung_DA_xac_nhan_cuoi_thieu_quyen_Approve__AbpAuthorization_va_khung_cu_KHONG_bi_dong()
    {
        var rig = new Rig();
        var cu = rig.ThemAnhXa("ghn", "delivered", new DateOnly(2026, 1, 1), xacNhan: true);

        await Assert.ThrowsAsync<AbpAuthorizationException>(() => rig.Sut.UpsertMappingAsync(Up(tu: new DateOnly(2026, 12, 20), st: ShipmentStatus.Returned), canApprove: false));

        Assert.Null(cu.EffectiveTo);
        Assert.Equal(0, rig.Mappings.SoLanChen);
        Assert.Equal(0, rig.Mappings.SoLanSua);

        // có quyền Approve ⇒ đóng khung được
        await rig.Sut.UpsertMappingAsync(Up(tu: new DateOnly(2026, 12, 20), st: ShipmentStatus.Returned), canApprove: true);
        Assert.Equal(new DateOnly(2026, 12, 20), cu.EffectiveTo);
    }

    [Theory]
    [InlineData("provider_rong")]
    [InlineData("code_rong")]
    [InlineData("status_Draft")]
    [InlineData("status_Submitting")]
    [InlineData("status_SubmitFailed")]
    [InlineData("status_la")]
    [InlineData("den_bang_tu")]
    [InlineData("den_truoc_tu")]
    [InlineData("note_513")]
    [InlineData("provider_33")]
    [InlineData("code_65")]
    public async Task Upsert_sai_du_lieu__AbpValidation_400_0_ghi_0_comment(string ca)
    {
        var rig = new Rig();
        var dto = ca switch
        {
            "provider_rong" => Up(provider: "  "),
            "code_rong" => Up(code: ""),
            "status_Draft" => Up(st: ShipmentStatus.Draft),
            "status_Submitting" => Up(st: ShipmentStatus.Submitting),
            "status_SubmitFailed" => Up(st: ShipmentStatus.SubmitFailed),
            "status_la" => Up(st: (ShipmentStatus)999),
            "den_bang_tu" => Up(tu: new DateOnly(2026, 12, 20), den: new DateOnly(2026, 12, 20)),
            "den_truoc_tu" => Up(tu: new DateOnly(2026, 12, 20), den: new DateOnly(2026, 12, 1)),
            "note_513" => Up(note: new string('n', 513)),
            "provider_33" => Up(provider: new string('p', 33)),
            "code_65" => Up(code: new string('c', 65)),
            _ => throw new InvalidOperationException(ca),
        };

        await Assert.ThrowsAsync<AbpValidationException>(() => rig.Sut.UpsertMappingAsync(dto, canApprove: true));

        Assert.Equal(0, rig.Mappings.SoLanChen);
        Assert.Equal(0, rig.Mappings.SoLanSua);
        Assert.Empty(rig.Audit.Log.Comments);
        Assert.Equal(0, rig.Uow.Begins); // kiểm đầu vào TRƯỚC khi mở UoW
    }

    [Fact]
    public async Task Upsert_ghi_chu_chi_khoang_trang_duoc_luu_la_null_va_cung_noi_dung_voi_dong_note_null__idempotent()
    {
        var rig = new Rig();
        var cu = rig.ThemAnhXa("ghn", "delivered", new DateOnly(2026, 12, 20), note: null);

        var dto = await rig.Sut.UpsertMappingAsync(Up(note: "   "), canApprove: false);

        Assert.Equal(cu.Id, dto.Id);
        Assert.Equal(0, rig.Mappings.SoLanChen);
    }

    [Fact]
    public async Task Upsert_null_input__ArgumentNullException()
        => await Assert.ThrowsAsync<ArgumentNullException>(() => new Rig().Sut.UpsertMappingAsync(null!, canApprove: true));

    // ═════════════════════════ ApproveMappingAsync ═════════════════════════

    [Fact]
    public async Task Approve_happy__IsConfirmedByCarrier_true_ApprovedBy_la_nguoi_goi_dung_1_comment__lan_hai_tra_dong_cu_khong_doi_nguoi_duyet()
    {
        var rig = new Rig();
        var m = rig.ThemAnhXa("ghn", "delivered", new DateOnly(2026, 1, 1));

        var dto = await rig.Sut.ApproveMappingAsync(m.Id);

        Assert.True(dto.IsConfirmedByCarrier);
        Assert.Equal(Nguoi, dto.ApprovedBy);
        Assert.Equal(T0, dto.ApprovedAtUtc);
        Assert.Equal(1, rig.Mappings.SoLanSua);
        var cmt = Assert.Single(rig.Audit.Log.Comments);
        Assert.Contains("confirmed False->True", cmt, StringComparison.Ordinal);
        Assert.Contains(Nguoi.ToString("N"), cmt, StringComparison.Ordinal);

        rig.User.Id = Guid.NewGuid(); // người khác bấm lại
        rig.Clock.Utc = T0.AddDays(2);
        var lai = await rig.Sut.ApproveMappingAsync(m.Id);

        Assert.Equal(Nguoi, lai.ApprovedBy);      // không đổi người duyệt gốc
        Assert.Equal(T0, lai.ApprovedAtUtc);
        Assert.Equal(1, rig.Mappings.SoLanSua);   // 0 ghi thêm
        Assert.Single(rig.Audit.Log.Comments);    // 0 comment thêm
    }

    [Fact]
    public async Task Approve_sai_du_lieu_va_khong_nguoi_goi_va_khong_thay__400_AbpAuthorization_EntityNotFound()
    {
        var rig = new Rig();
        var m = rig.ThemAnhXa("ghn", "delivered", new DateOnly(2026, 1, 1));

        await Assert.ThrowsAsync<AbpValidationException>(() => rig.Sut.ApproveMappingAsync(Guid.Empty));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => rig.Sut.ApproveMappingAsync(Guid.NewGuid()));

        rig.User.Id = null;
        await Assert.ThrowsAsync<AbpAuthorizationException>(() => rig.Sut.ApproveMappingAsync(m.Id));

        Assert.False(m.IsConfirmedByCarrier);
        Assert.Equal(0, rig.Mappings.SoLanSua);
    }

    // ═════════════════════════ OverrideStatusAsync (ShipmentOverrideService) ═════════════════════════

    private sealed class OvRig
    {
        public RepoGia<Shipment> Shipments { get; } = new();
        public RepoGia<ShipmentEvent> Events { get; } = new();
        public NoopUowManagerProxy Uow { get; }
        public ShpLockQa Lock { get; } = new();
        public ShpEventBusQa Bus { get; }
        public ShpFakeSettings Settings { get; } = new();
        public ShpFixedClockQa Clock { get; } = new(T0);
        public NguoiDungDiaChiGia User { get; } = new() { Id = Nguoi };
        public ShpAuditQa Audit { get; } = new();
        public ShpCapturingLogger<ShipmentOverrideService> Log { get; } = new();
        public ShipmentOverrideService Sut { get; }

        public OvRig()
        {
            Uow = (NoopUowManagerProxy)(object)DispatchProxy.Create<IUnitOfWorkManager, NoopUowManagerProxy>();
            var bus = DispatchProxy.Create<IDistributedEventBus, ShpEventBusQa>();
            Bus = (ShpEventBusQa)(object)bus;
            Sut = new ShipmentOverrideService(Shipments, Events, (IUnitOfWorkManager)(object)Uow, Lock, bus, Settings, new FakeGuidGenerator(), Clock,
                new FakeCorrelationIdProvider("corr-ov"), User, Log, Audit);
        }

        public Shipment ThemVanDon(ShipmentStatus status, string? ma = "TRK-1")
        {
            var orderId = Guid.NewGuid();
            var s = new Shipment(Guid.NewGuid(), null, orderId, "DH-OV", 1, "pos", "ghn", ShipmentCodes.TaoClientOrderCode(orderId, 1), 250000m, "VND", T0.AddDays(-1));
            void Dat(string ten, object? v) => typeof(Shipment).GetProperty(ten, BindingFlags.Public | BindingFlags.Instance)!.SetValue(s, v);
            Dat(nameof(Shipment.Status), status);
            Dat(nameof(Shipment.ProviderTrackingCode), ma);
            Shipments.Them(s);
            return s;
        }

        public void AssertKhongGhi()
        {
            Assert.Equal(0, Shipments.SoLanSua);
            Assert.Equal(0, Events.SoLanChen);
            Assert.Empty(Bus.Published);
            Assert.Empty(Audit.Log.Comments);
        }
    }

    [Fact]
    public async Task Override_happy_InTransit_sang_OutForDelivery__Status_Source_Manual_1_dong_manual_Applied_1_ETO_outbox_1_comment_audit_che_ly_do()
    {
        var rig = new OvRig();
        var s = rig.ThemVanDon(ShipmentStatus.InTransit);

        var dto = await rig.Sut.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = s.Id, TargetStatus = ShipmentStatus.OutForDelivery, Reason = "  hang bao dang giao, goi 0912345678  " });

        Assert.Equal(ShipmentStatus.OutForDelivery, dto.Status);
        Assert.Equal(ShipmentStatus.OutForDelivery, s.Status);
        Assert.Equal(ShipmentStatusSource.Manual, s.StatusSource);
        Assert.Null(s.ConfirmedAtUtc); // Manual không đặt ConfirmedAtUtc (BR-004)

        var ev = Assert.Single(rig.Events.TatCa);
        Assert.StartsWith("manual:", ev.ProviderEventId, StringComparison.Ordinal);
        Assert.Equal(ShipmentEventStatus.Applied, ev.Status);
        Assert.Equal(ShipmentStatus.OutForDelivery, ev.MappedStatus);
        Assert.Null(ev.SourceIp);
        Assert.DoesNotContain("0912345678", ev.RawPayloadMasked, StringComparison.Ordinal);
        Assert.DoesNotContain("hang bao", ev.RawPayloadMasked, StringComparison.Ordinal); // thân sổ KHÔNG chứa lý do

        var eto = Assert.Single(rig.Bus.Published);
        Assert.IsType<ShipmentStatusChangedEto>(eto.Data);
        Assert.True(eto.OnUow);
        Assert.True(eto.Outbox);

        var cmt = Assert.Single(rig.Audit.Log.Comments);
        Assert.Contains("InTransit->OutForDelivery", cmt, StringComparison.Ordinal);
        Assert.Contains(Nguoi.ToString("N"), cmt, StringComparison.Ordinal);
        Assert.DoesNotContain("0912345678", cmt, StringComparison.Ordinal); // lý do ở audit ĐÃ che

        Assert.Equal(ShippingHubLockKeys.ShipmentOverride(null, s.Id), Assert.Single(rig.Lock.Asked).Name); // không phải Created ⇒ chỉ MỘT khoá
        Assert.Equal(1, rig.Lock.Released);
    }

    [Fact]
    public async Task Override_van_don_Created__xin_HAI_khoa_theo_thu_tu_co_dinh_ShipmentOverride_roi_shipment_create_va_nha_ca_hai()
    {
        var rig = new OvRig();
        var s = rig.ThemVanDon(ShipmentStatus.Created);

        await rig.Sut.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = s.Id, TargetStatus = ShipmentStatus.PickedUp, Reason = "da lay hang" });

        Assert.Equal(
            new[] { ShippingHubLockKeys.ShipmentOverride(null, s.Id), ShippingHubLockKeys.ShipmentCreate(null, s.OrderId) },
            rig.Lock.Asked.Select(a => a.Name).ToArray());
        Assert.Equal(2, rig.Lock.Released);
        Assert.Equal(ShipmentStatus.PickedUp, s.Status);
    }

    [Fact]
    public async Task Override_khoa_sua_tay_ban__NEM_Lock_0001_khong_xin_khoa_shipment_create_0_ghi_0_ETO_0_comment()
    {
        var rig = new OvRig();
        var s = rig.ThemVanDon(ShipmentStatus.Created);
        rig.Lock.Busy.Add(ShippingHubLockKeys.ShipmentOverride(null, s.Id));

        var ex = await Assert.ThrowsAsync<BusinessException>(() => rig.Sut.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = s.Id, TargetStatus = ShipmentStatus.PickedUp, Reason = "x" }));

        Assert.Equal("eCommerce:Lock:0001", ex.Code);
        Assert.Equal(ShippingHubLockKeys.ShipmentOverride(null, s.Id), ex.Data["khoa"]);
        Assert.Single(rig.Lock.Asked); // không xin tiếp shipment-create
        Assert.Equal(ShipmentStatus.Created, s.Status);
        rig.AssertKhongGhi();
    }

    [Fact]
    public async Task Override_khoa_shipment_create_ban__NEM_Lock_0001_khoa_sua_tay_DA_NHA_0_ghi()
    {
        var rig = new OvRig();
        var s = rig.ThemVanDon(ShipmentStatus.Created);
        rig.Lock.Busy.Add(ShippingHubLockKeys.ShipmentCreate(null, s.OrderId));

        var ex = await Assert.ThrowsAsync<BusinessException>(() => rig.Sut.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = s.Id, TargetStatus = ShipmentStatus.PickedUp, Reason = "x" }));

        Assert.Equal("eCommerce:Lock:0001", ex.Code);
        Assert.Equal(ShippingHubLockKeys.ShipmentCreate(null, s.OrderId), ex.Data["khoa"]);
        Assert.Equal(2, rig.Lock.Asked.Count);
        Assert.Equal(1, rig.Lock.Released); // khoá sửa tay được nhả khi ném
        Assert.Equal(ShipmentStatus.Created, s.Status);
        rig.AssertKhongGhi();
    }

    [Theory]
    [InlineData(ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returned)]
    [InlineData(ShipmentStatus.Cancelled)]
    public async Task Override_dich_anh_huong_tien_Delivered_Returned_Cancelled__NEM_0206_0_ghi_0_ETO__kiem_DAU_TIEN_ca_khi_nguon_da_hap_thu(ShipmentStatus dich)
    {
        var rig = new OvRig();
        var s = rig.ThemVanDon(ShipmentStatus.InTransit);
        var hapThu = rig.ThemVanDon(ShipmentStatus.Delivered);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => rig.Sut.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = s.Id, TargetStatus = dich, Reason = "x" }));
        Assert.Equal(ShippingHubErrorCodes.ManualStatusNotAllowed, ex.Code);
        Assert.Equal("eCommerce:Shipping:0206", ex.Code);

        // 0206 kiểm TRƯỚC 0208 (nguồn hấp thụ) — D-541 #3
        var ex2 = await Assert.ThrowsAsync<BusinessException>(() => rig.Sut.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = hapThu.Id, TargetStatus = dich, Reason = "x" }));
        Assert.Equal("eCommerce:Shipping:0206", ex2.Code);

        Assert.Equal(ShipmentStatus.InTransit, s.Status);
        rig.AssertKhongGhi();
    }

    [Fact]
    public async Task Override_nguon_da_hap_thu_sang_trang_thai_cho_phep__NEM_0208_0_ghi()
    {
        var rig = new OvRig();
        var s = rig.ThemVanDon(ShipmentStatus.Delivered);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => rig.Sut.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = s.Id, TargetStatus = ShipmentStatus.InTransit, Reason = "x" }));

        Assert.Equal(ShippingHubErrorCodes.ShipmentAlreadyTerminal, ex.Code);
        Assert.Equal(ShipmentStatus.Delivered, s.Status);
        rig.AssertKhongGhi();
    }

    [Fact]
    public async Task Override_dich_trung_trang_thai_hien_tai__NEM_0205_khong_co_Unchanged_cho_sua_tay_D543_Q1()
    {
        var rig = new OvRig();
        var s = rig.ThemVanDon(ShipmentStatus.InTransit);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => rig.Sut.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = s.Id, TargetStatus = ShipmentStatus.InTransit, Reason = "x" }));

        Assert.Equal(ShippingHubErrorCodes.DeliveryStatusTransitionInvalid, ex.Code);
        rig.AssertKhongGhi();
    }

    [Theory]
    [InlineData("reason_rong")]
    [InlineData("reason_khoang_trang")]
    [InlineData("reason_501")]
    [InlineData("target_la")]
    [InlineData("id_rong")]
    public async Task Override_sai_du_lieu__AbpValidation_400_TRUOC_khoa_0_khoa_0_ghi(string ca)
    {
        var rig = new OvRig();
        var s = rig.ThemVanDon(ShipmentStatus.InTransit);
        var dto = ca switch
        {
            "reason_rong" => new OverrideShipmentStatusDto { ShipmentId = s.Id, TargetStatus = ShipmentStatus.OutForDelivery, Reason = "" },
            "reason_khoang_trang" => new OverrideShipmentStatusDto { ShipmentId = s.Id, TargetStatus = ShipmentStatus.OutForDelivery, Reason = "   " },
            "reason_501" => new OverrideShipmentStatusDto { ShipmentId = s.Id, TargetStatus = ShipmentStatus.OutForDelivery, Reason = new string('r', 501) },
            "target_la" => new OverrideShipmentStatusDto { ShipmentId = s.Id, TargetStatus = (ShipmentStatus)999, Reason = "x" },
            "id_rong" => new OverrideShipmentStatusDto { ShipmentId = Guid.Empty, TargetStatus = ShipmentStatus.OutForDelivery, Reason = "x" },
            _ => throw new InvalidOperationException(ca),
        };

        await Assert.ThrowsAsync<AbpValidationException>(() => rig.Sut.OverrideAsync(dto));

        Assert.Empty(rig.Lock.Asked);
        rig.AssertKhongGhi();
    }

    [Fact]
    public async Task Override_ly_do_dung_tran_500_duoc_chap_nhan()
    {
        var rig = new OvRig();
        var s = rig.ThemVanDon(ShipmentStatus.InTransit);

        await rig.Sut.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = s.Id, TargetStatus = ShipmentStatus.OutForDelivery, Reason = new string('r', 500) });

        Assert.Equal(ShipmentStatus.OutForDelivery, s.Status);
    }

    [Fact]
    public async Task Override_khong_thay_van_don__EntityNotFound_0_khoa()
    {
        var rig = new OvRig();

        await Assert.ThrowsAsync<EntityNotFoundException>(() => rig.Sut.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = Guid.NewGuid(), TargetStatus = ShipmentStatus.OutForDelivery, Reason = "x" }));

        Assert.Empty(rig.Lock.Asked);
        rig.AssertKhongGhi();
    }

    [Fact]
    public async Task Override_van_don_chua_co_ma_hang_InTransit__van_ban_thanh_cong_tai_service_chan_ma_hang_la_viec_cua_domain_hoac_ETO()
    {
        // Ghi nhận hành vi as-built: vận đơn Draft (chưa có mã hãng) ⇒ 0205 (Draft không có cạnh sang đích sửa tay) — KHÔNG ghi gì.
        var rig = new OvRig();
        var s = rig.ThemVanDon(ShipmentStatus.Draft, ma: null);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => rig.Sut.OverrideAsync(new OverrideShipmentStatusDto { ShipmentId = s.Id, TargetStatus = ShipmentStatus.PickedUp, Reason = "x" }));

        Assert.Equal(ShippingHubErrorCodes.DeliveryStatusTransitionInvalid, ex.Code);
        rig.AssertKhongGhi();
    }
}
