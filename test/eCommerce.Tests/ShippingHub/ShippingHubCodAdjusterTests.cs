using System.Reflection;
using System.Text.RegularExpressions;
using eCommerce.HttpApi.Controllers;
using eCommerce.Kernel.Events;
using eCommerce.Kernel.Locking;
using eCommerce.Messaging;
using eCommerce.Messaging.Idempotency;
using eCommerce.Permissions;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Events;
using eCommerce.ShippingHub.Shipments;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Auditing;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Linq;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Tests;

/// <summary>UoW giả: đếm, và biết đang có transaction nào mở không (để bắt lời gọi hãng nằm trong transaction — BR-18).</summary>
public class CodUowManagerProxy : DispatchProxy
{
    public int TransactionDangMo;
    public List<bool> RequiresNew { get; } = [];

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        switch (targetMethod!.Name)
        {
            case "get_Current":
                return null;
            case "Begin":
                var u = Create<IUnitOfWork, CodUowProxy>();
                var p = (CodUowProxy)(object)u;
                p.Chu = this;
                p.CoTransaction = ((AbpUnitOfWorkOptions)args![0]!).IsTransactional;
                RequiresNew.Add((bool)args[1]!);
                if (p.CoTransaction)
                    TransactionDangMo++;
                return u;
            default:
                throw new InvalidOperationException($"IUnitOfWorkManager.'{targetMethod.Name}' không được gọi.");
        }
    }
}

public class CodUowProxy : DispatchProxy
{
    public CodUowManagerProxy Chu { get; set; } = null!;
    public bool CoTransaction { get; set; }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        switch (targetMethod!.Name)
        {
            case "CompleteAsync":
                return Task.CompletedTask;
            case "Dispose":
                if (CoTransaction)
                    Chu.TransactionDangMo--;
                return null;
            default:
                throw new InvalidOperationException($"IUnitOfWork.'{targetMethod.Name}' không được gọi.");
        }
    }
}

/// <summary>Bọc <see cref="RepoGia{T}"/>, chen việc trước INSERT/UPDATE (ném lỗi DB giả, hoặc mô phỏng luồng khác vừa ghi).</summary>
public class CodRepoProxy<T> : DispatchProxy where T : class, IEntity<Guid>
{
    public RepoGia<T> Trong { get; set; } = null!;
    public Action<T>? TruocChen { get; set; }
    public Action<T>? TruocSua { get; set; }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod!.Name == "InsertAsync")
            TruocChen?.Invoke((T)args![0]!);
        if (targetMethod.Name == "UpdateAsync")
            TruocSua?.Invoke((T)args![0]!);
        try
        {
            return targetMethod.Invoke(Trong, args);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }

    public static (IRepository<T, Guid> Repo, CodRepoProxy<T> Proxy) Tao(RepoGia<T> trong)
    {
        var r = Create<IRepository<T, Guid>, CodRepoProxy<T>>();
        var p = (CodRepoProxy<T>)(object)r;
        p.Trong = trong;
        return (r, p);
    }
}

/// <summary>Bus giả: gom ETO phát qua <c>PublishAsync&lt;T&gt;(eto, onUnitOfWorkComplete, useOutbox)</c>; lời gọi khác ném.</summary>
public class CodBusProxy : DispatchProxy
{
    public List<(Type Type, object Data, bool OnUow, bool Outbox)> Published { get; } = [];

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod!.Name != "PublishAsync" || args is not [{ } eto, bool onUow, bool outbox])
            throw new InvalidOperationException($"IDistributedEventBus.'{targetMethod.Name}' không được gọi.");
        Published.Add((eto.GetType(), eto, onUow, outbox));
        return Task.CompletedTask;
    }
}

/// <summary>
/// `SHP-003` lát `W28-2b2`, `W28-2c` — <see cref="ShipmentCodAdjuster"/> (yêu cầu / xác thực OTP / duyệt / từ chối, bước gọi hãng, metric) + bề mặt app service/controller COD.
/// Guard idempotency là bản THẬT (lưu bộ nhớ); hãng là <see cref="FakeCodProviderClient"/>. Rollback, `ExecuteUpdate`, `23505`/`xmin` thật ⇒ `ShippingHubCodHostTests` (PostgreSQL).
/// </summary>
public partial class ShippingHubCodAdjusterTests
{
    private static readonly DateTime T0 = new(2026, 12, 23, 3, 0, 0, DateTimeKind.Utc); // 10:00 giờ VN
    private static readonly Guid NguoiYeuCau = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid NguoiDuyet = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private const string LyDo = "Khach bot mot mon trong don";

    private sealed class LedgerGia(RepoGia<Shipment> shipments) : IShipmentCodLedgerRepository
    {
        /// <summary>UoW giả không rollback ⇒ hook trả lại entity như DB thật.</summary>
        public Action? KhiLech { get; init; }

        public Task<bool> TrySetCodAmountAsync(Guid shipmentId, decimal oldCodAmount, decimal newCodAmount, DateTime confirmedAtUtc, CancellationToken cancellationToken = default)
        {
            var s = shipments.TatCa.Single(x => x.Id == shipmentId);
            if (s.CodAmount.CompareTo(oldCodAmount) != 0)
            {
                KhiLech?.Invoke();
                return Task.FromResult(false);
            }

            Dat(s, nameof(Shipment.CodAmount), newCodAmount);
            Dat(s, nameof(Shipment.CodLastConfirmedAtUtc), confirmedAtUtc);
            return Task.FromResult(true);
        }
    }

    private sealed class CorrGia : ICorrelationIdProvider
    {
        public string? Get() => "corr-qa";
        public IDisposable Change(string? correlationId) => throw new NotSupportedException();
    }

    private static void Dat(object o, string ten, object? v) => o.GetType().GetProperty(ten, BindingFlags.Public | BindingFlags.Instance)!.SetValue(o, v);

    private sealed class Rig
    {
        public const string Hang = "hanggia";
        public FakeCodProviderClient Client { get; } = new();
        public ShippingHubCodProviderOptions Cod { get; } = new() { Enabled = true, RequiresOtpToChangeCod = true, MaxCodAmount = 5_000_000m, CodChangeApiPath = "/doi", CodReadApiPath = "/doc" };
        public ShpFakeSettings Setting { get; } = new();
        public RepoGia<Shipment> Shipments { get; } = new();
        public RepoGia<ShipmentCodAdjustment> Adjustments { get; } = new();
        public RepoGia<ShipmentCodRecord> CodRecords { get; } = new();
        public RepoGia<ShipmentDiscrepancy> Discrepancies { get; } = new();
        public CodRepoProxy<ShipmentCodAdjustment> AdjustmentsMoc { get; }
        public CodRepoProxy<ShipmentCodRecord> CodRecordsMoc { get; }
        public CodUowManagerProxy Uow { get; }
        public ShpLockQa Lock { get; } = new();
        public CodBusProxy Bus { get; }
        public ShpFixedClockQa Clock { get; } = new(T0);
        public WebhookMetricsRig Metric { get; } = new();
        public NguoiDungDiaChiGia User { get; } = new() { Id = NguoiYeuCau };
        public ShpAuditQa Audit { get; } = new();
        public ShpCapturingLogger<ShipmentCodAdjuster> Log { get; } = new();
        public ShpCapturingLogger<ShipmentCodProviderStep> LogStep { get; } = new();
        public ShpCapturingLogger<ShipmentCodRecordProvisioner> LogCuaDong { get; } = new();
        public ShpCapturingLogger<ShipmentCodRecordDeliveredHandler> LogDaGiao { get; } = new();
        public WebhookLevelLogger<CodReconcileJob> LogJob { get; } = new();
        public TenantDiaChiCoChange Tenant { get; } = new();
        public Action? KhiSoLech { get; set; }
        public IIdempotencyGuard Guard { get; set; }
        public Shipment VanDon { get; }

        public Rig(decimal cod = 300_000m, bool otp = true)
        {
            Client.RequiresOtpToChangeCod = otp;
            Cod.RequiresOtpToChangeCod = otp;
            Client.TruocLoiGoi = _ => Assert.Equal(0, Uow!.TransactionDangMo); // BR-18: mọi lời gọi hãng ở NGOÀI transaction, trong mọi ca của lớp này
            Setting.GiaTri[ShippingHubSettingNames.CodApprovalThresholdAmount] = "2000000";
            Setting.GiaTri[ShippingHubSettingNames.CodMaxAdjustmentsPerShipmentPerDay] = "3";
            Setting.GiaTri[ShippingHubSettingNames.CodOtpTtlSeconds] = "300";
            Setting.GiaTri[ShippingHubSettingNames.CodOtpMaxAttempts] = "5";
            Uow = (CodUowManagerProxy)(object)DispatchProxy.Create<IUnitOfWorkManager, CodUowManagerProxy>();
            Bus = (CodBusProxy)(object)DispatchProxy.Create<IDistributedEventBus, CodBusProxy>();
            Guard = new IdempotencyGuard(new InMemoryIdempotencyStore(), Lock, Clock);
            AdjustmentsMoc = CodRepoProxy<ShipmentCodAdjustment>.Tao(Adjustments).Proxy;
            CodRecordsMoc = CodRepoProxy<ShipmentCodRecord>.Tao(CodRecords).Proxy;
            VanDon = ThemVanDon(cod);
        }

        private IRepository<ShipmentCodRecord, Guid> CodRecordsRepo => (IRepository<ShipmentCodRecord, Guid>)(object)CodRecordsMoc;

        public ShipmentCodRecordProvisioner CuaDong => new(Shipments, CodRecordsRepo, new FakeGuidGenerator(), LogCuaDong);

        public ShipmentCodRecordCreatedHandler HandlerTao => new(CuaDong, Guard, (IUnitOfWorkManager)(object)Uow, Tenant);

        public ShipmentCodRecordDeliveredHandler HandlerDaGiao
            => new(Shipments, CodRecordsRepo, (IUnitOfWorkManager)(object)Uow, (IDistributedEventBus)(object)Bus, Tenant, new FakeGuidGenerator(), Clock, LogDaGiao, Metric.Metrics);

        private static DataFilter LocDuLieu()
        {
            var sc = new ServiceCollection();
            sc.AddOptions<AbpDataFilterOptions>();
            sc.AddSingleton(typeof(IDataFilter<>), typeof(DataFilter<>));
            return new DataFilter(sc.BuildServiceProvider());
        }

        public ShipmentCodAdjuster Sut => Dung().Adjuster;

        public ShipmentCodReconciler DoiSoat => Dung().Reconciler;

        public Task<CodAdjustmentDto> DongTay(Guid id, string? lyDo)
        {
            var p = Dung();
            return p.Adjuster.CloseUnknownAsync(id, lyDo, p.Reconciler);
        }

        public CodReconcileJob JobDoiSoat
        {
            get
            {
                var p = Dung();
                return new CodReconcileJob(
                    Shipments, p.Adjustments, CodRecordsRepo, p.Reconciler, CuaDong, Lock, Guard, (IDistributedEventBus)(object)Bus, (IUnitOfWorkManager)(object)Uow, Tenant, LocDuLieu(),
                    new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()), Setting, Clock, new FakeGuidGenerator(), new CorrGia(), LogJob, metrics: Metric.Metrics);
            }
        }

        public CodStaleRequestJob JobTreo
        {
            get
            {
                var p = Dung();
                return new CodStaleRequestJob(
                    p.Adjustments, Shipments, p.Writer, p.Step, Lock, Guard, (IUnitOfWorkManager)(object)Uow, Tenant, LocDuLieu(),
                    new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()), Setting, Clock, new FakeGuidGenerator(), new ShpCapturingLogger<CodStaleRequestJob>(), metrics: Metric.Metrics);
            }
        }

        private (ShipmentCodAdjuster Adjuster, ShipmentCodReconciler Reconciler, ShipmentCodProviderStep Step, CodAdjustmentWriter Writer, IRepository<ShipmentCodAdjustment, Guid> Adjustments) Dung()
        {
            var sc = new ServiceCollection();
            sc.AddSingleton(Client);
            var opt = new ShippingHubOptions();
            opt.Providers[Hang] = new ShippingHubProviderOptions { Enabled = true, Cod = Cod };
            var gate = new CodProviderGate(
                new CodProviderClientFactory(sc.BuildServiceProvider(), [new CodProviderClientRegistration(Hang, typeof(FakeCodProviderClient))]), new ShpFakeOptionsMonitor(opt), Setting);
            var exec = new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());
            var uow = (IUnitOfWorkManager)(object)Uow;
            var bus = (IDistributedEventBus)(object)Bus;
            var guid = new FakeGuidGenerator();
            var adjustments = (IRepository<ShipmentCodAdjustment, Guid>)(object)AdjustmentsMoc;
            var writer = new CodAdjustmentWriter(adjustments, uow, bus);
            var step = new ShipmentCodProviderStep(
                writer, Shipments, CodRecordsRepo, CuaDong, new LedgerGia(Shipments) { KhiLech = KhiSoLech }, new ShipmentDiscrepancyWriter(Discrepancies, exec, uow, new ShpCapturingLogger<ShipmentDiscrepancyWriter>(), Metric.Metrics),
                bus, guid, Clock, LogStep, Metric.Metrics);
            var reconciler = new ShipmentCodReconciler(
                Shipments, adjustments, gate, writer, step, uow, Lock, Setting, guid, Clock, new ShpCapturingLogger<ShipmentCodReconciler>(), metrics: Metric.Metrics);
            var adjuster = new ShipmentCodAdjuster(
                Shipments, adjustments, gate, writer, step, exec, uow, Lock, Guard, Setting, guid, Clock, User, new CorrGia(), Log, Audit, metrics: Metric.Metrics);
            return (adjuster, reconciler, step, writer, adjustments);
        }

        public Shipment ThemVanDon(decimal cod, string? maHang = "TRK-COD-1", ShipmentStatus status = ShipmentStatus.Created)
        {
            var orderId = Guid.NewGuid();
            var s = new Shipment(Guid.NewGuid(), null, orderId, "DH-COD", 1, "pos", Hang, ShipmentCodes.TaoClientOrderCode(orderId, 1), cod, "VND", T0.AddDays(-1));
            Dat(s, nameof(Shipment.Status), status);
            Dat(s, nameof(Shipment.ProviderTrackingCode), maHang);
            Shipments.Them(s);
            return s;
        }

        /// <summary>Yêu cầu cũ ĐÃ ĐÓNG (vẫn đếm vào trần — `D-600`), không chiếm chỗ yêu cầu mở.</summary>
        public void ThemDaDong(int soLuong, DateTime? luc = null)
        {
            for (var i = 0; i < soLuong; i++)
            {
                var a = new ShipmentCodAdjustment(Guid.NewGuid(), null, VanDon.Id, Adjustments.TatCa.Count + 1, 300_000m, 310_000m, "VND", LyDo, requiresApproval: true, requiresOtp: true,
                    $"CodAdjust:cu:{Guid.NewGuid()}", new string('a', 64), NguoiYeuCau, luc ?? T0.AddMinutes(-30));
                a.Reject("Tu choi trong du lieu mau");
                Adjustments.Them(a);
            }
        }

        public Task<CodAdjustmentDto> YeuCau(decimal moi, string key = "k-1", string? lyDo = LyDo, string? tien = "VND", string? header = null, Guid? vanDon = null)
            => Sut.RequestAsync(vanDon ?? VanDon.Id, new RequestCodAdjustmentDto { RequestKey = key, NewCodAmount = moi, Currency = tien, Reason = lyDo, IdempotencyKeyHeader = header });

        /// <summary>Ném đúng mã, 0 dòng mới, 0 lời gọi hãng.</summary>
        public async Task<BusinessException> NemKhongDauVet(string ma, Func<Task> viec)
        {
            var (dong, goi, eto) = (Adjustments.TatCa.Count, Client.LoiGoi.Count, Bus.Published.Count);
            var ex = await Assert.ThrowsAsync<BusinessException>(viec);
            Assert.Equal(ma, ex.Code);
            Assert.Equal(dong, Adjustments.TatCa.Count);
            Assert.Equal(goi, Client.LoiGoi.Count);
            Assert.Equal(eto, Bus.Published.Count);
            Assert.Equal(0, Discrepancies.SoLanChen);
            return ex;
        }

        public T[] Eto<T>() => Bus.Published.Where(p => p.Type == typeof(T)).Select(p => (T)p.Data).ToArray();

        public Task<CodAdjustmentDto> Duyet(Guid id, Guid? nguoi = null)
        {
            User.Id = nguoi ?? NguoiDuyet;
            return Sut.ApproveAsync(id);
        }
    }

    private const string Ma0101 = "eCommerce:Shipping:0101";
    private const string Ma0111 = "eCommerce:Shipping:0111";
    private const string Ma0301 = "eCommerce:Shipping:0301";
    private const string Ma0302 = "eCommerce:Shipping:0302";
    private const string Ma0304 = "eCommerce:Shipping:0304";
    private const string Ma0305 = "eCommerce:Shipping:0305";
    private const string Ma0307 = "eCommerce:Shipping:0307";
    private const string Ma0308 = "eCommerce:Shipping:0308";
    private const string Ma0309 = "eCommerce:Shipping:0309";
    private const string Ma0311 = "eCommerce:Shipping:0311";
    private const string Ma0312 = "eCommerce:Shipping:0312";
    private const string Ma0313 = "eCommerce:Shipping:0313";
    private const string Ma0315 = "eCommerce:Shipping:0315";

    // ═════════════════════════ Đường thuận ═════════════════════════

    /// <summary>Bước 1 của luồng OTP: dòng, hạn OTP, ETO, tên khoá và mọi UoW `requiresNew`.</summary>
    [Fact]
    public async Task Yeu_cau_hang_can_OTP__ghi_dong_goi_hang_1_lan_ra_OtpSent()
    {
        var r = new Rig();
        r.Client.KetQuaOtp = new CodProviderOtpRequestResult(CodProviderOutcome.Success, otpSent: true, "REF-1");

        var dto = await r.YeuCau(350_000.00m);

        Assert.Equal(CodAdjustmentStatus.OtpSent, dto.Status);
        Assert.Equal((300_000m, 350_000m, 1), (dto.OldCodAmount, dto.NewCodAmount, dto.AttemptNo));
        Assert.Equal(T0.AddSeconds(300), dto.OtpExpiresAtUtc);
        Assert.True(dto.RequiresOtp);
        Assert.Equal(NguoiYeuCau, dto.RequestedBy);
        Assert.Equal(["otp"], r.Client.LoiGoi);
        Assert.Equal(300_000m, r.VanDon.CodAmount); // chưa có gì xác nhận ⇒ COD giữ nguyên

        var dong = Assert.Single(r.Adjustments.TatCa);
        Assert.Equal($"CodAdjust:host:{r.VanDon.Id}:k-1", dong.IdempotencyKey);
        Assert.Equal(("REF-1", "corr-qa"), (dong.ProviderRequestRef, dong.CorrelationId));

        var eto = Assert.Single(r.Eto<CodAdjustmentRequestedEto>());
        Assert.Equal((dong.Id, 1, r.VanDon.OrderId, Rig.Hang, "pos"), (eto.AggregateId, eto.AggregateVersion, eto.OrderId, eto.ProviderCode, eto.ChannelCode));
        Assert.All(r.Bus.Published, p => Assert.True(p.OnUow && p.Outbox));

        Assert.Equal($"shipping:cod-adjust:host:{r.VanDon.Id}", r.Lock.Asked[0].Name); // khoá vận đơn TRƯỚC khoá guard
        Assert.Equal(TimeSpan.FromSeconds(ShippingHubSettingNames.Defaults.LockWaitSeconds), r.Lock.Asked[0].Timeout);
        Assert.Equal(r.Lock.Asked.Count, r.Lock.Released);
        Assert.All(r.Uow.RequiresNew, Assert.True);
    }

    [Fact]
    public async Task TC02_hang_khong_can_OTP__doi_mot_buoc_roi_doc_lai_moi_Confirmed()
    {
        var r = new Rig(otp: false);
        r.CodRecords.Them(new ShipmentCodRecord(Guid.NewGuid(), r.VanDon));
        r.Client.DocLai = CodProviderSnapshot.Read(250_000, "VND");

        var dto = await r.YeuCau(250_000m);

        Assert.Equal(CodAdjustmentStatus.Confirmed, dto.Status);
        Assert.Equal(T0, dto.ConfirmedAtUtc);
        Assert.Null(dto.OtpExpiresAtUtc);
        Assert.Equal(["doi", "doc"], r.Client.LoiGoi); // 0 lần xin OTP
        Assert.Equal((250_000m, (DateTime?)T0), (r.VanDon.CodAmount, r.VanDon.CodLastConfirmedAtUtc));
        Assert.Equal(250_000m, r.CodRecords.TatCa.Single().Amount);
        Assert.Equal(T0, Assert.Single(r.Eto<CodAdjustmentConfirmedEto>()).ConfirmedAtUtc);
        Assert.Empty(r.Discrepancies.TatCa);
    }

    /// <summary>BR-10 trên đường một bước: hãng báo thành công nhưng đọc lại không thấy số mới / không đọc được / khác loại tiền ⇒ `Unknown`, KHÔNG ném, COD giữ nguyên.</summary>
    [Theory]
    [InlineData(300_000L, "VND")]
    [InlineData(250_000L, "USD")]
    [InlineData(null, null)]
    public async Task BR10_A1_doc_lai_khong_khop_thi_Unknown_va_lech_CodAdjustNotApplied(long? docLai, string? tien)
    {
        var r = new Rig(otp: false);
        r.Client.DocLai = docLai is { } so ? CodProviderSnapshot.Read(so, tien!) : CodProviderSnapshot.Unreadable;

        var dto = await r.YeuCau(250_000m);

        Assert.Equal(CodAdjustmentStatus.Unknown, dto.Status);
        Assert.Equal(300_000m, r.VanDon.CodAmount);
        var lech = Assert.Single(r.Discrepancies.TatCa);
        Assert.Equal((ShipmentDiscrepancyKind.CodAdjustNotApplied, $"adj:{dto.Id:N}", (decimal?)250_000m, (decimal?)docLai), (lech.Kind, lech.RunId, lech.ExpectedAmount, lech.ActualAmount));
        Assert.Single(r.Eto<ShipmentDiscrepancyFoundEto>());
        Assert.Empty(r.Eto<CodAdjustmentConfirmedEto>());
    }

    /// <summary>Dòng sổ COD không còn `Pending` ⇒ không tự sửa, ghi lệch cùng UoW.</summary>
    [Fact]
    public async Task A1_Confirmed_khi_dong_so_COD_da_dong_thi_ghi_AmountMismatch_khong_sua_dong_so()
    {
        var r = new Rig(otp: false);
        var dongSo = new ShipmentCodRecord(Guid.NewGuid(), r.VanDon);
        Dat(dongSo, nameof(ShipmentCodRecord.Status), ShipmentCodRecordStatus.Cancelled);
        r.CodRecords.Them(dongSo);
        r.Client.DocLai = CodProviderSnapshot.Read(250_000, "VND");

        Assert.Equal(CodAdjustmentStatus.Confirmed, (await r.YeuCau(250_000m)).Status);

        Assert.Equal(300_000m, dongSo.Amount);
        Assert.Equal(ShipmentDiscrepancyKind.AmountMismatch, Assert.Single(r.Discrepancies.TatCa).Kind);
    }

    // ═════════════════════════ Kết cục hãng (§5.2) — ghi rồi mới ném ═════════════════════════

    public static TheoryData<bool, CodProviderOutcome, string, CodAdjustmentStatus> BangKetCuc
    {
        get
        {
            var d = new TheoryData<bool, CodProviderOutcome, string, CodAdjustmentStatus>();
            foreach (var otp in new[] { true, false })
            {
                d.Add(otp, CodProviderOutcome.PermissionDenied, Ma0302, CodAdjustmentStatus.Failed);
                d.Add(otp, CodProviderOutcome.StatusNotAllowed, Ma0302, CodAdjustmentStatus.Failed);
                d.Add(otp, CodProviderOutcome.AmountInvalid, Ma0308, CodAdjustmentStatus.Failed);
                d.Add(otp, CodProviderOutcome.NotFound, Ma0301, CodAdjustmentStatus.Failed);
                d.Add(otp, CodProviderOutcome.Unknown, Ma0309, CodAdjustmentStatus.Unknown);
                d.Add(otp, CodProviderOutcome.QuotaExceeded, Ma0311, CodAdjustmentStatus.Unknown);
            }

            return d;
        }
    }

    [Theory]
    [MemberData(nameof(BangKetCuc))]
    public async Task Hang_tu_choi_thi_Failed__khong_biet_thi_Unknown__ghi_xong_roi_nem_dung_ma__1_loi_goi(bool otp, CodProviderOutcome outcome, string ma, CodAdjustmentStatus mong)
    {
        var r = new Rig(otp: otp);
        const string thongDiep = "loi hang, lien he 0912345678";
        r.Client.KetQuaOtp = new CodProviderOtpRequestResult(outcome, otpSent: false, failureMessage: thongDiep);
        r.Client.KetQuaDoi = new CodProviderChangeResult(outcome, thongDiep);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => r.YeuCau(350_000m));

        Assert.Equal(ma, ex.Code);
        var a = Assert.Single(r.Adjustments.TatCa);
        Assert.Equal((mong, ma), (a.Status, a.FailureCode));
        Assert.DoesNotContain("0912345678", a.FailureReason!, StringComparison.Ordinal);
        Assert.DoesNotContain(r.LogStep.Lines, l => l.Contains("0912345678", StringComparison.Ordinal));
        Assert.Single(r.Client.LoiGoi); // 0 lần thử lại
        Assert.Equal(300_000m, r.VanDon.CodAmount);
        if (mong == CodAdjustmentStatus.Failed)
        {
            Assert.Equal(ma, Assert.Single(r.Eto<CodAdjustmentFailedEto>()).FailureCode);
            Assert.Empty(r.Discrepancies.TatCa);
            r.Client.KetQuaOtp = new CodProviderOtpRequestResult(CodProviderOutcome.Success, otpSent: true);
            r.Client.KetQuaDoi = new CodProviderChangeResult(CodProviderOutcome.Success);
            Assert.Equal(2, (await r.YeuCau(350_000m, "k-2")).AttemptNo); // đã giải phóng chỗ ⇒ yêu cầu mới được nhận
        }
        else
        {
            Assert.Equal(ShipmentDiscrepancyKind.CodAdjustUnknown, Assert.Single(r.Discrepancies.TatCa).Kind);
            Assert.Empty(r.Eto<CodAdjustmentFailedEto>());
            Assert.Equal(Ma0313, (await Assert.ThrowsAsync<BusinessException>(() => r.YeuCau(350_000m, "k-2"))).Code); // còn giữ chỗ
        }

        // Gửi lại cùng khoá sau khi lần đầu lỗi ⇒ bản ghi cũ, không gọi hãng lần nữa.
        var goi = r.Client.LoiGoi.Count;
        var lai = await r.YeuCau(350_000m);
        Assert.Equal((a.Id, mong), (lai.Id, lai.Status));
        Assert.Equal(goi, r.Client.LoiGoi.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Client_hang_nem_ngoai_le_thi_Unknown_0309__khong_lo_thong_diep_ngoai_le(bool otp)
    {
        var r = new Rig(otp: otp);
        r.Client.Nem = new TimeoutException("https://hang.invalid?token=bi-mat");

        Assert.Equal(Ma0309, (await Assert.ThrowsAsync<BusinessException>(() => r.YeuCau(350_000m))).Code);

        var a = Assert.Single(r.Adjustments.TatCa);
        Assert.Equal(CodAdjustmentStatus.Unknown, a.Status);
        Assert.Contains(nameof(TimeoutException), a.FailureReason, StringComparison.Ordinal);
        Assert.DoesNotContain("bi-mat", a.FailureReason!, StringComparison.Ordinal);
        Assert.DoesNotContain(r.LogStep.Lines, l => l.Contains("bi-mat", StringComparison.Ordinal));
        Assert.Single(r.Client.LoiGoi);
    }

    [Fact]
    public async Task Hang_bao_thanh_cong_ma_khong_gui_OTP_thi_Unknown_va_0307()
    {
        var r = new Rig();
        r.Client.KetQuaOtp = new CodProviderOtpRequestResult(CodProviderOutcome.Success, otpSent: false);

        Assert.Equal(Ma0307, (await Assert.ThrowsAsync<BusinessException>(() => r.YeuCau(350_000m))).Code);

        Assert.Equal(CodAdjustmentStatus.Unknown, r.Adjustments.TatCa.Single().Status);
        Assert.Equal(ShipmentDiscrepancyKind.CodAdjustUnknown, r.Discrepancies.TatCa.Single().Kind);
    }

    /// <summary>BR-10/BR-11: hãng báo đổi thành công rồi lời ĐỌC LẠI ném (timeout) ⇒ không coi là thành công, không để kẹt `Requested`, không lộ thông điệp ngoại lệ.</summary>
    [Fact]
    public async Task BR10_doc_lai_nem_ngoai_le_thi_Unknown__COD_giu_nguyen()
    {
        var r = new Rig(otp: false);
        r.Client.TruocLoiGoi = ten =>
        {
            Assert.Equal(0, r.Uow.TransactionDangMo);
            if (ten == "doc")
                throw new TimeoutException("https://hang.invalid?token=bi-mat");
        };

        var dto = await r.YeuCau(250_000m);

        Assert.Equal(CodAdjustmentStatus.Unknown, dto.Status);
        Assert.Equal(300_000m, r.VanDon.CodAmount);
        Assert.Equal(ShipmentDiscrepancyKind.CodAdjustNotApplied, Assert.Single(r.Discrepancies.TatCa).Kind);
        Assert.Empty(r.Eto<CodAdjustmentConfirmedEto>());
        Assert.DoesNotContain(r.LogStep.Lines, l => l.Contains("bi-mat", StringComparison.Ordinal));
    }

    /// <summary>`OtpInvalid` trả về cho lời đổi KHÔNG gửi OTP là phản hồi vô nghĩa ⇒ không biết kết quả (`0309` + `Unknown`), không phải `Failed` (giải phóng chỗ sớm).</summary>
    [Fact]
    public async Task OtpInvalid_o_luong_khong_OTP_thi_Unknown_0309()
    {
        var r = new Rig(otp: false);
        r.Client.KetQuaDoi = new CodProviderChangeResult(CodProviderOutcome.OtpInvalid);

        Assert.Equal(Ma0309, (await Assert.ThrowsAsync<BusinessException>(() => r.YeuCau(350_000m))).Code);

        Assert.Equal(CodAdjustmentStatus.Unknown, r.Adjustments.TatCa.Single().Status);
        Assert.Equal(["doi"], r.Client.LoiGoi);
        Assert.Empty(r.Eto<CodAdjustmentFailedEto>());
    }

    // ═════════════════════════ Kiểm đầu vào (bước 2) ═════════════════════════

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("65")]
    public async Task TC57_a_RequestKey_thieu_rong_hoac_qua_64_ky_tu_thi_0315(string? key)
    {
        var r = new Rig();
        await r.NemKhongDauVet(Ma0315, () => r.YeuCau(350_000m, key == "65" ? new string('x', 65) : key!));
        Assert.Empty(r.Lock.Asked);
    }

    [Theory]
    [InlineData("B")]
    [InlineData("")]
    public async Task TC57_b_header_co_ma_khac_body_thi_0315(string header)
    {
        var r = new Rig();
        await r.NemKhongDauVet(Ma0315, () => r.YeuCau(350_000m, "A", header: header));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("A")]
    public async Task TC57_c_d_header_vang_hoac_trung_body_thi_ghi_1_dong(string? header)
    {
        var r = new Rig();
        await r.YeuCau(350_000m, "A", header: header);
        Assert.Single(r.Adjustments.TatCa);
    }

    [Fact]
    public async Task Van_don_khong_co_hoac_chua_co_ma_hang_thi_0301()
    {
        var r = new Rig();
        await r.NemKhongDauVet(Ma0301, () => r.YeuCau(350_000m, vanDon: Guid.NewGuid()));
        await r.NemKhongDauVet(Ma0301, () => r.YeuCau(350_000m, vanDon: r.ThemVanDon(300_000m, maHang: null).Id));
    }

    [Fact]
    public async Task TC08_vuot_tran_COD_cua_hang_thi_0308__dung_tran_thi_qua()
    {
        var r = new Rig();
        Assert.Equal("AboveProviderMax", (await r.NemKhongDauVet(Ma0308, () => r.YeuCau(5_000_001m))).Data["reason"]);
        Assert.Equal(CodAdjustmentStatus.PendingApproval, (await r.YeuCau(5_000_000m)).Status); // chênh > ngưỡng ⇒ chờ duyệt, nhưng không bị trần chặn
    }

    [Fact]
    public async Task TC40_COD_le_thi_0111_khong_lam_tron()
        => await Nem(Ma0111, r => r.YeuCau(250_000.5m));

    [Fact]
    public async Task TC62_a_so_am_thi_0308_khong_phai_ArgumentOutOfRange()
        => await Nem(Ma0308, r => r.YeuCau(-1000m));

    [Theory]
    [InlineData("USD")]
    [InlineData("vnd")]
    [InlineData(null)]
    public async Task S9_tien_te_khac_van_don_thi_0308(string? tien)
        => await Nem(Ma0308, r => r.YeuCau(350_000m, tien: tien));

    [Theory]
    [InlineData(null)]
    [InlineData("abc")]
    [InlineData("  123456789  ")]
    [InlineData("0912345678")] // đủ 10 ký tự nhưng che xong còn 6 ⇒ không phải lý do
    public async Task TC14_ly_do_yeu_cau_thieu_hoac_ngan_thi_0312(string? lyDo)
        => await Nem(Ma0312, r => r.YeuCau(350_000m, lyDo: lyDo));

    private static async Task Nem(string ma, Func<Rig, Task> viec)
    {
        var r = new Rig();
        await r.NemKhongDauVet(ma, () => viec(r));
        Assert.Empty(r.Lock.Asked); // kiểm đầu vào đứng trước khoá
    }

    /// <summary>Thứ tự `SHP-003-arch` §5.1: cấu hình (`0101`, gồm Setting không parse được) đứng TRƯỚC số tiền (`0308`), số tiền trước lý do (`0312`); khoá chống trùng đứng đầu.</summary>
    [Fact]
    public async Task Thu_tu_kiem_buoc_2__0315_roi_0101_roi_0308_roi_0312()
    {
        var r = new Rig();
        r.Setting.GiaTri[ShippingHubSettingNames.CodApprovalThresholdAmount] = "2.000.000";
        await r.NemKhongDauVet(Ma0315, () => r.YeuCau(-1m, "", lyDo: "abc"));
        await r.NemKhongDauVet(Ma0101, () => r.YeuCau(-1m, lyDo: "abc"));
        r.Setting.GiaTri[ShippingHubSettingNames.CodApprovalThresholdAmount] = "2000000";
        await r.NemKhongDauVet(Ma0308, () => r.YeuCau(-1m, lyDo: "abc"));
        await r.NemKhongDauVet(Ma0312, () => r.YeuCau(350_000m, lyDo: "abc"));
    }

    [Fact]
    public async Task TC16_hang_chua_cau_hinh_thi_0101_0_dong_0_loi_goi()
    {
        var r = new Rig();
        r.Cod.Enabled = false;
        await r.NemKhongDauVet(Ma0101, () => r.YeuCau(350_000m));
    }

    [Fact]
    public async Task Khoa_van_don_ban_thi_Lock_0001_0_dong()
    {
        var r = new Rig();
        r.Lock.Busy.Add($"shipping:cod-adjust:host:{r.VanDon.Id}");
        await r.NemKhongDauVet(LockErrorCodes.KhongGianhDuocKhoa, () => r.YeuCau(350_000m));
    }

    [Fact]
    public async Task Khong_co_nguoi_dung_thi_khong_ghi_yeu_cau_vo_chu()
    {
        var r = new Rig();
        r.User.Id = null;
        await Assert.ThrowsAsync<Volo.Abp.Authorization.AbpAuthorizationException>(() => r.YeuCau(350_000m));
        Assert.Empty(r.Adjustments.TatCa);
    }

    // ═════════════════════════ Kiểm phụ thuộc trạng thái (bước 3) ═════════════════════════

    [Fact]
    public async Task TC09_trang_thai_van_don_khong_cho_doi_thi_0302()
    {
        var r = new Rig();
        Dat(r.VanDon, nameof(Shipment.Status), ShipmentStatus.Delivered);
        await r.NemKhongDauVet(Ma0302, () => r.YeuCau(350_000m));
    }

    [Fact]
    public async Task Da_co_yeu_cau_mo_khac_khoa_thi_0313__dung_truoc_0302_va_0304()
    {
        var r = new Rig();
        await r.YeuCau(350_000m, "A");
        Dat(r.VanDon, nameof(Shipment.Status), ShipmentStatus.Delivered);
        r.Setting.GiaTri[ShippingHubSettingNames.CodMaxAdjustmentsPerShipmentPerDay] = "1";
        await r.NemKhongDauVet(Ma0313, () => r.YeuCau(360_000m, "B"));
    }

    [Fact]
    public async Task TC15_yeu_cau_thu_4_trong_ngay_thi_0304()
    {
        var r = new Rig();
        r.ThemDaDong(3);
        await r.NemKhongDauVet(Ma0304, () => r.YeuCau(350_000m));
    }

    /// <summary>"Ngày" là ngày lịch giờ VN: 23:59:59 hôm qua (16:59:59Z) không đếm, 00:00 hôm nay (17:00Z hôm trước) có đếm.</summary>
    [Fact]
    public async Task R6_tran_dem_theo_ngay_lich_gio_VN()
    {
        var dauNgay = new DateTime(2026, 12, 22, 17, 0, 0, DateTimeKind.Utc);
        var r = new Rig();
        r.ThemDaDong(3, dauNgay.AddSeconds(-1));
        r.ThemDaDong(2, dauNgay);
        Assert.Equal(CodAdjustmentStatus.OtpSent, (await r.YeuCau(350_000m)).Status); // 2 trong ngày + 3 của hôm qua

        var r2 = new Rig();
        r2.ThemDaDong(3, dauNgay);
        await r2.NemKhongDauVet(Ma0304, () => r2.YeuCau(350_000m));
    }

    [Theory]
    [InlineData("2026-12-22T16:59:59Z", "2026-12-21T17:00:00Z")]
    [InlineData("2026-12-22T17:00:00Z", "2026-12-22T17:00:00Z")]
    [InlineData("2026-12-23T03:00:00Z", "2026-12-22T17:00:00Z")]
    public void R6_DailyCapWindow_nua_khoang_UTC(string luc, string dau)
    {
        static DateTime U(string s) => DateTimeOffset.Parse(s, System.Globalization.CultureInfo.InvariantCulture).UtcDateTime;
        var (start, end) = CodApprovalPolicy.DailyCapWindow(U(luc));
        Assert.Equal((U(dau), U(dau).AddDays(1), DateTimeKind.Utc), (start, end, start.Kind));
        Assert.Throws<ArgumentException>(() => CodApprovalPolicy.DailyCapWindow(DateTime.SpecifyKind(U(luc), DateTimeKind.Unspecified)));
    }

    [Fact]
    public async Task TC62_b_so_khong_doi_thi_0308_va_khong_dem_vao_tran()
    {
        var r = new Rig();
        r.ThemDaDong(2);
        Assert.Equal("Unchanged", (await r.NemKhongDauVet(Ma0308, () => r.YeuCau(300_000.00m))).Data["reason"]);
        Assert.Equal(CodAdjustmentStatus.OtpSent, (await r.YeuCau(250_000m, "k-2")).Status);
    }

    [Fact]
    public async Task TC62_c_0_ve_0_thi_0308_khong_PendingApproval()
    {
        var r = new Rig(cod: 0m);
        await r.NemKhongDauVet(Ma0308, () => r.YeuCau(0m));
    }

    [Fact]
    public async Task TC62_d_gui_lai_yeu_cau_da_Confirmed_thi_tra_ban_ghi_cu__khong_0308()
    {
        var r = new Rig(otp: false);
        r.Client.DocLai = CodProviderSnapshot.Read(250_000, "VND");
        var dau = await r.YeuCau(250_000m);
        Assert.Equal(CodAdjustmentStatus.Confirmed, dau.Status);

        var lai = await r.YeuCau(250_000m);

        Assert.Equal((dau.Id, CodAdjustmentStatus.Confirmed), (lai.Id, lai.Status));
        Assert.Equal(["doi", "doc"], r.Client.LoiGoi);
        Assert.Single(r.Adjustments.TatCa);
    }

    [Fact]
    public async Task TC62_e_du_tran_ma_so_khong_doi_thi_0304_khong_phai_0308()
    {
        var r = new Rig();
        r.ThemDaDong(3);
        await r.NemKhongDauVet(Ma0304, () => r.YeuCau(300_000.00m));
    }

    // ═════════════════════════ Chống trùng (TC-58) ═════════════════════════

    [Fact]
    public async Task TC58_a_cung_khoa_khac_so_tien_thi_Messaging_0001__ca_trong_guard_lan_sau_ThatBai()
    {
        var r = new Rig();
        await r.YeuCau(350_000m);
        await r.NemKhongDauVet(MessagingErrorCodes.PayloadConflict, () => r.YeuCau(360_000m)); // guard đang HoanThanh

        var r2 = new Rig();
        r2.Client.KetQuaOtp = new CodProviderOtpRequestResult(CodProviderOutcome.PermissionDenied, otpSent: false);
        await Assert.ThrowsAsync<BusinessException>(() => r2.YeuCau(350_000m)); // guard ThatBai ⇒ guard không so nội dung
        await r2.NemKhongDauVet(MessagingErrorCodes.PayloadConflict, () => r2.YeuCau(360_000m));
        await r2.NemKhongDauVet(MessagingErrorCodes.PayloadConflict, () => r2.YeuCau(350_000m, lyDo: LyDo + " them"));
        Assert.Equal(350_000m, r2.Adjustments.TatCa.Single().NewCodAmount);
    }

    [Fact]
    public async Task TC58_b_guard_dang_xu_ly_thi_Messaging_0002()
    {
        var r = new Rig { Guard = new ShpGuardQa { Outcome = new IdempotencyOutcome(IdempotencyOutcomeKind.DangXuLy, ErrorCode: MessagingErrorCodes.DangXuLy) } };
        await r.NemKhongDauVet(MessagingErrorCodes.DangXuLy, () => r.YeuCau(350_000m));
    }

    /// <summary>Guard mới mỗi lần (bản ghi chống trùng đã hết hạn/mất) ⇒ chính bước tra theo dòng phải trả bản ghi cũ. Đỏ nếu trần/trạng thái được kiểm trước bước đó.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC58_c_d_gui_lai_sau_khi_cham_tran_hoac_van_don_doi_trang_thai_thi_tra_ban_ghi_cu(bool guardConBanGhi)
    {
        var r = new Rig();
        r.ThemDaDong(2);
        var dau = await r.YeuCau(350_000m); // yêu cầu thứ 3 ⇒ đủ trần
        Dat(r.VanDon, nameof(Shipment.Status), ShipmentStatus.Delivered);
        if (!guardConBanGhi)
            r.Guard = new IdempotencyGuard(new InMemoryIdempotencyStore(), r.Lock, r.Clock);

        var lai = await r.YeuCau(350_000m);

        Assert.Equal((dau.Id, CodAdjustmentStatus.OtpSent), (lai.Id, lai.Status));
        Assert.Equal(3, r.Adjustments.TatCa.Count);
        Assert.Equal(["otp"], r.Client.LoiGoi);
    }

    /// <summary>
    /// Guard dùng chung giữ mã băm của lần thử ĐẦU kể cả khi lần đó bị từ chối ⇒ phát lại phải tra theo DÒNG đã ghi, không theo guard: gửi lại đúng nội dung đã ghi ⇒ bản ghi cũ,
    /// gửi nội dung của lần bị từ chối ⇒ xung đột (không phải `200` kèm yêu cầu của nội dung khác).
    /// </summary>
    [Fact]
    public async Task TC58_a_sau_mot_lan_bi_tu_choi_cung_khoa__phat_lai_theo_dong_da_ghi()
    {
        var r = new Rig();
        await r.NemKhongDauVet(Ma0308, () => r.YeuCau(300_000m)); // số không đổi: 0 dòng, guard ThatBai
        var dau = await r.YeuCau(250_000m);                      // cùng khoá, đã sửa số

        var lai = await r.YeuCau(250_000m);

        Assert.Equal(dau.Id, lai.Id);
        Assert.Single(r.Adjustments.TatCa);
        Assert.Equal(["otp"], r.Client.LoiGoi);
    }

    [Fact]
    public async Task TC58_a_gui_noi_dung_cua_lan_bi_tu_choi_sau_khi_da_co_dong_thi_PayloadConflict()
    {
        var r = new Rig();
        await r.NemKhongDauVet(Ma0308, () => r.YeuCau(300_000m));
        await r.YeuCau(250_000m);

        await r.NemKhongDauVet(MessagingErrorCodes.PayloadConflict, () => r.YeuCau(300_000m));
    }

    // ═════════════════════════ 23505 theo tên ═════════════════════════

    public static TheoryData<string> BaUnique => new() { ShippingHubConsts.IndexNames.UxCodAdjustmentOpen, ShippingHubConsts.IndexNames.UxCodAdjustmentAttemptNo, ShippingHubConsts.IndexNames.UxCodAdjustmentIdempotencyKey };

    [Theory]
    [MemberData(nameof(BaUnique))]
    public async Task Trung_unique_vi_luong_khac_khoa_thi_0313(string index)
    {
        var r = new Rig();
        r.AdjustmentsMoc.TruocChen = _ => throw new InvalidOperationException("boc", new FakePgException("23505", index));
        await r.NemKhongDauVet(Ma0313, () => r.YeuCau(350_000m));
    }

    [Theory]
    [MemberData(nameof(BaUnique))]
    public async Task Trung_unique_vi_chinh_ban_gui_lai_thi_tra_ban_ghi_cua_luong_kia(string index)
    {
        var r = new Rig();
        var idLuongKia = Guid.NewGuid();
        r.AdjustmentsMoc.TruocChen = a =>
        {
            r.Adjustments.Them(new ShipmentCodAdjustment(
                idLuongKia, null, a.ShipmentId, a.AttemptNo, a.OldCodAmount, a.NewCodAmount, a.Currency, a.Reason, false, true, a.IdempotencyKey, a.PayloadHash, a.RequestedBy, a.RequestedAtUtc));
            throw new InvalidOperationException("boc", new FakePgException("23505", index));
        };

        Assert.Equal(idLuongKia, (await r.YeuCau(350_000m)).Id);
        Assert.Empty(r.Client.LoiGoi);
    }

    [Theory]
    [InlineData("23505", "UX_ShpCodRecords_TenantId_ShipmentId")]
    [InlineData("23514", "UX_ShpCodAdjustments_TenantId_ShipmentId_Open")]
    public async Task Loi_DB_la_thi_khong_bi_nuot_thanh_0313(string sqlState, string ten)
    {
        var r = new Rig();
        r.AdjustmentsMoc.TruocChen = _ => throw new InvalidOperationException("boc", new FakePgException(sqlState, ten));
        await Assert.ThrowsAsync<InvalidOperationException>(() => r.YeuCau(350_000m));
    }

    // ═════════════════════════ Duyệt ═════════════════════════

    [Fact]
    public async Task TC12_vuot_nguong_thi_cho_duyet__duyet_xong_goi_hang_ngay_khong_quay_lai_cho_duyet()
    {
        var r = new Rig();
        r.Setting.GiaTri[ShippingHubSettingNames.CodApprovalThresholdAmount] = "10000";

        var dto = await r.YeuCau(350_000m);
        Assert.Equal(CodAdjustmentStatus.PendingApproval, dto.Status);
        Assert.Empty(r.Client.LoiGoi);
        Assert.Contains(r.Log.Lines, l => l.Contains("PendingReason=AboveThreshold", StringComparison.Ordinal));

        var sau = await r.Duyet(dto.Id);

        Assert.Equal((CodAdjustmentStatus.OtpSent, (Guid?)NguoiDuyet, (DateTime?)T0), (sau.Status, sau.ApprovedBy, sau.ApprovedAtUtc));
        Assert.Equal(["otp"], r.Client.LoiGoi);
        Assert.Contains(r.Audit.Log.Comments, c => c == $"CodAdjustment {dto.Id}: PendingApproval->Requested; by {NguoiDuyet:N}.");
        Assert.Equal(Ma0305, (await Assert.ThrowsAsync<BusinessException>(() => r.Duyet(dto.Id))).Code); // duyệt lần hai
        Assert.Single(r.Client.LoiGoi);
    }

    [Fact]
    public async Task TC12_b_duyet_khi_hang_khong_can_OTP_thi_Confirmed_trong_cung_loi_goi()
    {
        var r = new Rig(otp: false);
        r.Setting.GiaTri[ShippingHubSettingNames.CodApprovalThresholdAmount] = "";
        r.Client.DocLai = CodProviderSnapshot.Read(350_000, "VND");
        var dto = await r.YeuCau(350_000m);

        Assert.Equal(CodAdjustmentStatus.Confirmed, (await r.Duyet(dto.Id)).Status);
        Assert.Equal(350_000m, r.VanDon.CodAmount);
    }

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    [InlineData(null)]
    public async Task TC13_tu_duyet_theo_Setting(string? khacNguoi)
    {
        var r = new Rig();
        r.Setting.GiaTri[ShippingHubSettingNames.CodApprovalThresholdAmount] = "";
        r.Setting.GiaTri[ShippingHubSettingNames.CodRequireDistinctApprover] = khacNguoi;
        var dto = await r.YeuCau(350_000m);

        if (khacNguoi == "true")
        {
            await r.NemKhongDauVet(Ma0302, () => r.Duyet(dto.Id, NguoiYeuCau));
            Assert.Equal(CodAdjustmentStatus.PendingApproval, r.Adjustments.TatCa.Single().Status);
            Assert.Contains(r.Log.Lines, l => l.Contains("[SHP-AUDIT]", StringComparison.Ordinal) && l.Contains("self-approval", StringComparison.Ordinal));
        }
        else
        {
            Assert.Equal(NguoiYeuCau, (await r.Duyet(dto.Id, NguoiYeuCau)).ApprovedBy);
        }

        Assert.Contains(NguoiYeuCau.ToString("N"), Assert.Single(r.Audit.Log.Comments), StringComparison.Ordinal); // cả hai nhánh đều có audit
    }

    [Theory]
    [InlineData(ShippingHubSettingNames.CodApprovalThresholdAmount, "ThresholdUnset")]
    [InlineData(ShippingHubSettingNames.CodMaxAdjustmentsPerShipmentPerDay, "DailyCapUnset")]
    public async Task TC43_a_b_Setting_trong_thi_cho_duyet(string setting, string lyDo)
    {
        var r = new Rig();
        r.Setting.GiaTri[setting] = "";
        Assert.Equal(CodAdjustmentStatus.PendingApproval, (await r.YeuCau(350_000m)).Status);
        Assert.Empty(r.Client.LoiGoi);
        Assert.Contains(r.Log.Lines, l => l.Contains("PendingReason=" + lyDo, StringComparison.Ordinal));
        Assert.Single(r.Eto<CodAdjustmentRequestedEto>());
    }

    [Fact]
    public async Task TC43_d_ve_0_luon_cho_duyet_du_chenh_duoi_nguong__duyet_xong_chay_tiep()
    {
        var r = new Rig();
        var dto = await r.YeuCau(0m);
        Assert.Equal(CodAdjustmentStatus.PendingApproval, dto.Status);
        Assert.Empty(r.Client.LoiGoi);
        Assert.Equal(CodAdjustmentStatus.OtpSent, (await r.Duyet(dto.Id)).Status);
    }

    [Fact]
    public async Task TC43_e_ve_0_khi_da_du_tran_thi_0304()
    {
        var r = new Rig();
        r.ThemDaDong(3);
        await r.NemKhongDauVet(Ma0304, () => r.YeuCau(0m));
    }

    /// <summary>Trong lúc chờ duyệt: vận đơn đã giao ⇒ `0302`; cấu hình OTP của hãng đổi ⇒ `0101`. Cả hai 0 ghi, yêu cầu vẫn chờ (còn từ chối được).</summary>
    [Fact]
    public async Task Duyet_khi_van_don_hoac_cau_hinh_da_doi_thi_chan_truoc_khi_ghi()
    {
        var r = new Rig();
        var dto = await r.YeuCau(0m);

        Dat(r.VanDon, nameof(Shipment.Status), ShipmentStatus.Delivered);
        await r.NemKhongDauVet(Ma0302, () => r.Duyet(dto.Id));
        Dat(r.VanDon, nameof(Shipment.Status), ShipmentStatus.Created);

        r.Cod.RequiresOtpToChangeCod = false;
        r.Client.RequiresOtpToChangeCod = false;
        await r.NemKhongDauVet(Ma0101, () => r.Duyet(dto.Id));

        var a = r.Adjustments.TatCa.Single();
        Assert.Equal((CodAdjustmentStatus.PendingApproval, (Guid?)null), (a.Status, a.ApprovedBy));
        Assert.Empty(r.Audit.Log.Comments);
    }

    [Fact]
    public async Task Duyet_gap_xung_dot_xmin_thi_0309_0_loi_goi_hang()
    {
        var r = new Rig();
        var dto = await r.YeuCau(0m);
        r.AdjustmentsMoc.TruocSua = _ => throw new AbpDbConcurrencyException("xmin");
        await r.NemKhongDauVet(Ma0309, () => r.Duyet(dto.Id));
        Assert.Empty(r.Audit.Log.Comments);
    }

    // ═════════════════════════ Từ chối (TC-48, D-635) ═════════════════════════

    [Fact]
    public async Task TC48_a_tu_choi__Rejected_ETO_0_loi_goi_hang_roi_nhan_yeu_cau_moi()
    {
        var r = new Rig();
        var dto = await r.YeuCau(0m);
        r.User.Id = NguoiDuyet;

        var sau = await r.Sut.RejectAsync(dto.Id, "Khong dong y, goi lai 0912345678");

        Assert.Equal(CodAdjustmentStatus.Rejected, sau.Status);
        Assert.Contains("***", sau.FailureReason, StringComparison.Ordinal);
        Assert.DoesNotContain("0912345678", sau.FailureReason!, StringComparison.Ordinal);
        Assert.Equal((null, null), (sau.ApprovedBy, sau.ClosedBy)); // D-635: không mượn cột người duyệt/đóng
        var eto = Assert.Single(r.Eto<CodAdjustmentFailedEto>());
        Assert.Equal((dto.Id, sau.FailureReason, (string?)null), (eto.AggregateId, eto.FailureReason, eto.FailureCode));
        Assert.Empty(r.Client.LoiGoi);

        Assert.Equal(CodAdjustmentStatus.OtpSent, (await r.YeuCau(350_000m, "k-2")).Status);
    }

    [Fact]
    public async Task TC48_c_TC14_tu_choi_sai_trang_thai_thi_0305__ly_do_ngan_thi_0312()
    {
        var r = new Rig();
        var dto = await r.YeuCau(350_000m); // OtpSent
        await r.NemKhongDauVet(Ma0305, () => r.Sut.RejectAsync(dto.Id, LyDo));
        await r.NemKhongDauVet(Ma0305, () => r.Sut.ApproveAsync(dto.Id));
        await r.NemKhongDauVet(Ma0312, () => r.Sut.RejectAsync(dto.Id, "abc"));
        await r.NemKhongDauVet(Ma0312, () => r.Sut.RejectAsync(dto.Id, null));
        Assert.Empty(r.Audit.Log.Comments);
    }

    /// <summary>`D-635` (2) — điều 1: thiếu `virtual` ⇒ interceptor audit không chạy ⇒ không có dòng audit nào.</summary>
    [Fact]
    public void D635_1_method_ghi_la_public_virtual()
    {
        foreach (var ten in new[] { nameof(IShipmentCodAppService.RejectAdjustmentAsync), nameof(IShipmentCodAppService.ApproveAdjustmentAsync), nameof(IShipmentCodAppService.RequestAdjustmentAsync), nameof(IShipmentCodAppService.VerifyAdjustmentAsync), nameof(IShipmentCodAppService.CloseUnknownAdjustmentAsync), nameof(IShipmentCodAppService.TriggerReconcileAsync) })
        {
            var m = App(ten);
            Assert.True(m.IsPublic && m.IsVirtual && !m.IsFinal, ten + " phải là public virtual.");
        }
    }

    /// <summary>`D-635` (2) — điều 2: ghi chú audit + log nêu yêu cầu, bước chuyển, người từ chối; KHÔNG có lý do (thô lẫn đã che).</summary>
    [Fact]
    public async Task D635_2_audit_va_log_co_nguoi_tu_choi_khong_co_ly_do()
    {
        var r = new Rig();
        var dto = await r.YeuCau(0m);
        r.User.Id = NguoiDuyet;
        r.Log.Lines.Clear();

        await r.Sut.RejectAsync(dto.Id, "DAUVET-LYDO khach so 0912345678");

        Assert.Equal($"CodAdjustment {dto.Id}: PendingApproval->Rejected; by {NguoiDuyet:N}.", Assert.Single(r.Audit.Log.Comments));
        var dong = Assert.Single(r.Log.Lines, l => l.Contains("[SHP-AUDIT]", StringComparison.Ordinal));
        Assert.Contains(dto.Id.ToString(), dong, StringComparison.Ordinal);
        Assert.Contains(NguoiDuyet.ToString("N"), dong, StringComparison.Ordinal);
        Assert.DoesNotContain(r.Log.Lines, l => l.Contains("DAUVET-LYDO", StringComparison.Ordinal) || l.Contains("0912345678", StringComparison.Ordinal));
    }

    /// <summary>`D-635` (2) — điều 3: lý do thô không vào `AbpAuditLogActions.Parameters`. Bản HTTP thật ở `ShippingHubCodHttpTests`.</summary>
    [Fact]
    public void D635_3_ly_do_tho_mang_DisableAuditing()
    {
        Assert.NotNull(typeof(CodReasonDto).GetProperty(nameof(CodReasonDto.Reason))!.GetCustomAttribute<DisableAuditingAttribute>());
        Assert.NotNull(typeof(RequestCodAdjustmentDto).GetProperty(nameof(RequestCodAdjustmentDto.Reason))!.GetCustomAttribute<DisableAuditingAttribute>());
    }

    [Fact]
    public async Task Ly_do_yeu_cau_luu_ban_da_che_va_khong_ra_log()
    {
        var r = new Rig();
        var dto = await r.YeuCau(350_000m, lyDo: "  DAUVET khach 0912345678 a.b@gmail.com  ");
        Assert.DoesNotContain("0912345678", dto.Reason, StringComparison.Ordinal);
        Assert.DoesNotContain("a.b@gmail.com", dto.Reason, StringComparison.Ordinal);
        Assert.Equal(dto.Reason, r.Eto<CodAdjustmentRequestedEto>().Single().Reason);
        Assert.DoesNotContain(r.Log.Lines.Concat(r.LogStep.Lines), l => l.Contains("DAUVET", StringComparison.Ordinal));
    }

    // ═════════════════════════ Bề mặt: app service ↔ controller ═════════════════════════

    private static MethodInfo App(string ten) => typeof(ShipmentCodAppService).GetMethod(ten, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;

    private static MethodInfo Ctl(string ten) => typeof(ShipmentController).GetMethod(ten, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;

    /// <summary>action · method · quyền SRS §9 · verb · route SRS §6.2 · gọi hãng/ghi (UoW không transaction).</summary>
    public static TheoryData<string, string, string, string, string, bool> BangCod => new()
    {
        { nameof(ShipmentController.GetCodAsync), nameof(IShipmentCodAppService.GetAsync), "eCommerce.Shipping.Cod.View", "GET", "shipments/{id:guid}/cod", false },
        { nameof(ShipmentController.GetCodAdjustmentsAsync), nameof(IShipmentCodAppService.GetAdjustmentsAsync), "eCommerce.Shipping.Cod.View", "GET", "shipments/{id:guid}/cod-adjustments", false },
        { nameof(ShipmentController.RequestCodAdjustmentAsync), nameof(IShipmentCodAppService.RequestAdjustmentAsync), "eCommerce.Shipping.Cod.Adjust", "POST", "shipments/{id:guid}/cod-adjustments", true },
        { nameof(ShipmentController.VerifyCodAdjustmentAsync), nameof(IShipmentCodAppService.VerifyAdjustmentAsync), "eCommerce.Shipping.Cod.Adjust", "POST", "cod-adjustments/{adjustmentId:guid}/verify", true },
        { nameof(ShipmentController.ApproveCodAdjustmentAsync), nameof(IShipmentCodAppService.ApproveAdjustmentAsync), "eCommerce.Shipping.Cod.Approve", "POST", "cod-adjustments/{adjustmentId:guid}/approve", true },
        { nameof(ShipmentController.RejectCodAdjustmentAsync), nameof(IShipmentCodAppService.RejectAdjustmentAsync), "eCommerce.Shipping.Cod.Approve", "POST", "cod-adjustments/{adjustmentId:guid}/reject", true },
        { nameof(ShipmentController.CloseUnknownCodAdjustmentAsync), nameof(IShipmentCodAppService.CloseUnknownAdjustmentAsync), "eCommerce.Shipping.Cod.CloseUnknown", "POST", "cod-adjustments/{adjustmentId:guid}/close-unknown", true },
        { nameof(ShipmentController.ReconcileCodAsync), nameof(IShipmentCodAppService.TriggerReconcileAsync), "eCommerce.Shipping.Cod.Reconcile", "POST", "shipments/{id:guid}/cod-reconcile", true },
    };

    [Theory]
    [MemberData(nameof(BangCod))]
    public void TC25_TC26_route_quyen_va_UoW_dong_bo_controller_va_app_service(string action, string method, string quyen, string verb, string route, bool uowKhongTransaction)
    {
        Assert.Equal(quyen, Assert.Single(Ctl(action).GetCustomAttributes<AuthorizeAttribute>(false)).Policy);
        Assert.Equal(quyen, Assert.Single(App(method).GetCustomAttributes<AuthorizeAttribute>(false)).Policy);
        Assert.Contains(quyen, DinhNghiaQuyen()); // TC-26: quyền không mồ côi

        var http = Assert.Single(Ctl(action).GetCustomAttributes<HttpMethodAttribute>(false));
        Assert.Equal((verb, route), (http.HttpMethods.Single(), http.Template));

        bool? mong = uowKhongTransaction ? false : null;
        Assert.Equal(mong, Ctl(action).GetCustomAttribute<UnitOfWorkAttribute>(false)?.IsTransactional);
        Assert.Equal(mong, App(method).GetCustomAttribute<UnitOfWorkAttribute>(false)?.IsTransactional);
    }

    [Fact]
    public void TC25_Authorize_tran_cap_class_0_AllowAnonymous_va_bang_phu_du_method()
    {
        var t = typeof(ShipmentCodAppService);
        Assert.Null(Assert.Single(t.GetCustomAttributes<AuthorizeAttribute>(false)).Policy);
        Assert.False(t.GetCustomAttribute<RemoteServiceAttribute>()!.IsEnabled);
        Assert.Empty(t.GetMethods().Cast<MemberInfo>().Append(t).SelectMany(m => m.GetCustomAttributes<AllowAnonymousAttribute>(true)));

        Assert.Equal(8, typeof(IShipmentCodAppService).GetMethods().Length); // SHP-003-arch §3.1
        Assert.Equal(typeof(IShipmentCodAppService).GetMethods().Select(m => m.Name).Order(), BangCod.Select(h => (string)h[1]).Order());
    }

    private static List<string> DinhNghiaQuyen()
    {
        static IEnumerable<PermissionDefinition> Cay(PermissionDefinition p) => p.Children.SelectMany(Cay).Prepend(p);
        var ctx = new PermissionDefinitionContext(new ServiceCollection().BuildServiceProvider());
        new eCommercePermissionDefinitionProvider().Define(ctx);
        return ctx.Groups.Values.SelectMany(g => g.Permissions).SelectMany(Cay).Select(p => p.Name).ToList();
    }

    /// <summary>Controller chuyển header `Idempotency-Key` nguyên trạng; vắng header ⇒ `null` (không phải chuỗi rỗng — chuỗi rỗng sẽ ra `0315`).</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("khoa-1")]
    public async Task Controller_chuyen_header_Idempotency_Key(string? header)
    {
        var cod = DispatchProxy.Create<IShipmentCodAppService, CodAppProxy>();
        var c = new ShipmentController(null!, cod) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        if (header is not null)
            c.Request.Headers["Idempotency-Key"] = header;

        await c.RequestCodAdjustmentAsync(Guid.NewGuid(), new RequestCodAdjustmentDto { RequestKey = "khoa-1", IdempotencyKeyHeader = "gia-mao" });

        Assert.Equal(header, ((CodAppProxy)(object)cod).Nhan!.IdempotencyKeyHeader);
    }

    public class CodAppProxy : DispatchProxy
    {
        public RequestCodAdjustmentDto? Nhan { get; private set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            Assert.Equal(nameof(IShipmentCodAppService.RequestAdjustmentAsync), targetMethod!.Name);
            Nhan = (RequestCodAdjustmentDto)args![1]!;
            return Task.FromResult(new CodAdjustmentDto());
        }
    }

    // ═════════════════════════ Hằng + hợp đồng ETO ═════════════════════════

    /// <summary>`D-504`/`D-515` (1): hằng bản sao phải bằng mã gốc; chuỗi mã Messaging chỉ gõ ở `ShippingHubConsts.cs`.</summary>
    [Fact]
    public void D504_hang_ban_sao_Messaging_0001_bang_goc_va_chi_khai_mot_cho()
    {
        Assert.Equal(MessagingErrorCodes.PayloadConflict, ShippingHubConsts.MaXungDotPayloadMessaging);

        var goc = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(goc, "eCommerce.slnx")))
            goc = Directory.GetParent(goc)!.FullName;
        var tep = Directory.EnumerateFiles(Path.Combine(goc, "modules", "ShippingHub"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !Regex.IsMatch(f, @"[\\/](obj|bin)[\\/]"))
            .Where(f => File.ReadAllText(f).Contains("\"eCommerce:Messaging:", StringComparison.Ordinal))
            .Select(Path.GetFileName);
        Assert.Equal(["ShippingHubConsts.cs"], tep);
    }

    /// <summary>`D-628` (2): 3 ETO `CodAdjustment*` là thông báo (`CodCollectedEto` ở `ShippingHubCodRecordTests.cs`), và mỗi trường có cột nguồn ghi cùng transaction, trừ hai trường bao.</summary>
    [Theory]
    [InlineData(typeof(CodAdjustmentRequestedEto))]
    [InlineData(typeof(CodAdjustmentConfirmedEto))]
    [InlineData(typeof(CodAdjustmentFailedEto))]
    public void D628_ETO_la_thong_bao_va_moi_truong_co_cot_nguon(Type eto)
    {
        Assert.True(typeof(INotificationEvent).IsAssignableFrom(eto));
        string[] bao = ["EventId", "OccurredOn"];
        Dictionary<string, string> khoa = new() { ["AggregateId"] = "Id", ["AggregateVersion"] = "AttemptNo" };
        var cot = typeof(ShipmentCodAdjustment).GetProperties().Select(p => p.Name)
            .Concat([nameof(Shipment.OrderId), nameof(Shipment.ProviderCode), nameof(Shipment.ChannelCode)]).ToHashSet();
        Assert.All(eto.GetProperties().Select(p => p.Name).Except(bao), n => Assert.Contains(khoa.GetValueOrDefault(n, n), cot));
        Assert.DoesNotContain(eto.GetProperties(), p => p.Name.Equals("Otp", StringComparison.OrdinalIgnoreCase));
    }
}
