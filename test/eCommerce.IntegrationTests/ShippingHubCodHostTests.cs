using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Settings;
using Volo.Abp.Threading;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SHP-003` lát `W28-2b2` — <see cref="ShipmentCodAdjuster"/> trên hạ tầng THẬT của Host (PostgreSQL 17, Redis, UoW, guard idempotency, outbox). Chỉ thay client hãng (`D-630`: fake chỉ ở test), options và Setting.
/// Đo những gì bản unit không chứng minh được: SQL của các truy vấn, CHECK/unique thật, rollback, `ExecuteUpdate` so-và-đặt, tuần tự hoá bằng khoá Redis.
/// </summary>
[Collection("loyalty-host")]
public partial class ShippingHubCodHostTests(LoyaltyHostFixture ha)
{
    private const string LyDo = "Khach bot mot mon trong don";

    private sealed class HangCodGia(string ma) : ICodProviderClient
    {
        public ConcurrentQueue<string> LoiGoi { get; } = new();
        public Func<string, Task>? GiuaChung { get; set; }
        public CodProviderSnapshot DocLai { get; set; } = CodProviderSnapshot.Unreadable;
        public bool CanOtp { get; init; } = true;
        public Func<string, CodProviderChangeResult> KetQuaDoiCoOtp { get; set; } = _ => new CodProviderChangeResult(CodProviderOutcome.Success);

        public string ProviderCode => ma;
        public bool? RequiresOtpToChangeCod => CanOtp;
        public long? MaxCodAmountMinorUnits => 5_000_000;
        public bool? SupportsReadBackCod => true;
        public bool CanChangeCodInStatus(ShipmentStatus shipmentStatus) => shipmentStatus == ShipmentStatus.Created;
        public Task<CodProviderOtpRequestResult> RequestOtpAsync(CodChangeRequest request, CancellationToken ct = default) => Ghi("otp", new CodProviderOtpRequestResult(CodProviderOutcome.Success, true, "REF"));
        public Task<CodProviderChangeResult> ChangeCodWithOtpAsync(CodChangeRequest request, string otp, CancellationToken ct = default) => Ghi("doi-co-otp", KetQuaDoiCoOtp(otp));
        public Task<CodProviderChangeResult> ChangeCodAsync(CodChangeRequest request, CancellationToken ct = default) => Ghi("doi", new CodProviderChangeResult(CodProviderOutcome.Success));
        public Task<CodProviderSnapshot> ReadCodAsync(string providerTrackingCode, CancellationToken ct = default) => Ghi("doc", DocLai);

        private async Task<T> Ghi<T>(string ten, T kq)
        {
            LoiGoi.Enqueue(ten);
            if (GiuaChung is not null)
                await GiuaChung(ten);
            return kq;
        }
    }

    private sealed class MotHang(HangCodGia hang) : ICodProviderClientFactory
    {
        public ICodProviderClient? TryGet(string providerCode) => providerCode == hang.ProviderCode ? hang : null;
    }

    private sealed class CaiDat(string nguong, string tran = "50") : ISettingProvider
    {
        public Task<string?> GetOrNullAsync(string name) => Task.FromResult<string?>(name switch
        {
            ShippingHubSettingNames.CodApprovalThresholdAmount => nguong,
            ShippingHubSettingNames.CodMaxAdjustmentsPerShipmentPerDay => tran,
            ShippingHubSettingNames.CodOtpTtlSeconds => "300",
            ShippingHubSettingNames.CodOtpMaxAttempts => "5",
            _ => null,
        });

        public Task<List<SettingValue>> GetAllAsync(string[] names) => throw new NotSupportedException();
        public Task<List<SettingValue>> GetAllAsync() => throw new NotSupportedException();
    }

    private sealed class TuyChon(ShippingHubOptions v) : IOptionsMonitor<ShippingHubOptions>
    {
        public ShippingHubOptions CurrentValue => v;
        public ShippingHubOptions Get(string? name) => v;
        public IDisposable? OnChange(Action<ShippingHubOptions, string?> listener) => null;
    }

    /// <summary>Khoá không khoá gì — mô phỏng lease Redis mất giữa chừng (rủi ro R8): chỉ còn hàng rào DB.</summary>
    private sealed class KhoaRong : IAbpDistributedLock
    {
        public Task<IAbpDistributedLockHandle?> TryAcquireAsync(string name, TimeSpan timeout = default, CancellationToken cancellationToken = default)
            => Task.FromResult<IAbpDistributedLockHandle?>(new Tay());

        private sealed class Tay : IAbpDistributedLockHandle
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    private async Task<T> ChayAsync<T>(HangCodGia hang, Func<IShipmentCodAdjuster, Task<T>> viec, string nguong = "2000000", IAbpDistributedLock? khoa = null, Guid? tenant = null, IIdempotencyGuard? guard = null)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var opt = new ShippingHubOptions();
        opt.Providers[hang.ProviderCode] = new ShippingHubProviderOptions
        {
            Enabled = true,
            Cod = new ShippingHubCodProviderOptions { Enabled = true, RequiresOtpToChangeCod = hang.CanOtp, MaxCodAmount = 5_000_000m, CodChangeApiPath = "/doi", CodReadApiPath = "/doc" },
        };
        var caiDat = new CaiDat(nguong);
        var thamSo = new List<object> { new CodProviderGate(new MotHang(hang), new TuyChon(opt), caiDat), caiDat };
        if (khoa is not null)
            thamSo.Add(khoa);
        if (guard is not null)
            thamSo.Add(guard);
        var sut = ActivatorUtilities.CreateInstance<ShipmentCodAdjuster>(sp, thamSo.ToArray());

        var nguoi = new ClaimsPrincipal(new ClaimsIdentity([new Claim(AbpClaimTypes.UserId, Guid.NewGuid().ToString())], "qa"));
        using (sp.GetRequiredService<ICurrentTenant>().Change(tenant))
        using (sp.GetRequiredService<ICurrentPrincipalAccessor>().Change(nguoi))
        using (var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false)) // như [UnitOfWork(isTransactional: false)] của app service
        {
            var kq = await viec(sut);
            await uow.CompleteAsync();
            return kq;
        }
    }

    private static RequestCodAdjustmentDto YeuCau(string key, decimal moi, string lyDo = LyDo) => new() { RequestKey = key, NewCodAmount = moi, Currency = "VND", Reason = lyDo };

    private async Task<(W212eGieo.VanDon VanDon, HangCodGia Hang)> GieoAsync(bool canOtp = true)
    {
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created); // COD 250.000
        return (v, new HangCodGia(v.Prov) { CanOtp = canOtp });
    }

    private Task<long> DemDongAsync(Guid shipmentId) => W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCodAdjustments" where "ShipmentId" = $1""", shipmentId);

    private Task<long> CodAsync(Guid shipmentId) => W212eGieo.DemAsync(ha.Nguon, """select "CodAmount"::bigint from "ShpShipments" where "Id" = $1""", shipmentId);

    private static async Task<string?> MaLoiAsync(Func<Task> viec)
    {
        try
        {
            await viec();
            return null;
        }
        catch (BusinessException ex)
        {
            return ex.Code;
        }
    }

    /// <summary>TC-04: 100 lần tuần tự + 10 luồng đồng thời cùng `RequestKey` ⇒ 1 dòng, 1 lời gọi hãng, 1 ETO; mọi lần trả cùng bản ghi (đồng thời: hoặc `Messaging:0002`/`Lock:0001`).</summary>
    [Fact]
    public async Task TC04_gui_lap_cung_RequestKey_100_lan_va_10_luong_dong_thoi__1_dong_1_loi_goi_hang()
    {
        var (v, hang) = await GieoAsync();
        var cong = new TaskCompletionSource();
        var dongThoi = Enumerable.Range(0, 10).Select(_ => Task.Run(async () =>
        {
            await cong.Task;
            try
            {
                return ((Guid?)(await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)))).Id, (string?)null);
            }
            catch (BusinessException ex)
            {
                return ((Guid?)null, ex.Code);
            }
        })).ToList();
        cong.SetResult();
        var kq = await Task.WhenAll(dongThoi);

        var id = Assert.Single(kq.Where(k => k.Item1 is not null).Select(k => k.Item1!.Value).Distinct());
        Assert.All(kq.Where(k => k.Item1 is null), k => Assert.Contains(k.Item2, new[] { "eCommerce:Messaging:0002", "eCommerce:Lock:0001" }));

        for (var i = 0; i < 100; i++)
        {
            var dto = await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000.00m)));
            Assert.Equal((id, CodAdjustmentStatus.OtpSent), (dto.Id, dto.Status));
        }

        Assert.Equal(1, await DemDongAsync(v.ShipmentId));
        Assert.Equal(["otp"], hang.LoiGoi);
        Assert.Equal(1, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentRequested", v.ShipmentId));
        Assert.Equal(250_000, await CodAsync(v.ShipmentId));
    }

    /// <summary>TC-49 qua app service + TC-58 (a) với guard thật: khoá khác khi còn yêu cầu mở ⇒ `0313`; cùng khoá khác nội dung ⇒ `Messaging:0001`; từ chối xong ⇒ nhận yêu cầu mới, `AttemptNo` tăng.</summary>
    [Fact]
    public async Task TC49_TC58a_yeu_cau_mo_chan_yeu_cau_khac__tu_choi_giai_phong_cho()
    {
        var (v, hang) = await GieoAsync();
        var a = await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("A", 0m, "Bo thu ho, goi 0912345678")));
        Assert.Equal(CodAdjustmentStatus.PendingApproval, a.Status);

        Assert.Equal(ShippingHubErrorCodes.CodAdjustInProgress, await MaLoiAsync(() => ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("B", 300_000m)))));
        Assert.Equal("eCommerce:Messaging:0001", await MaLoiAsync(() => ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("A", 300_000m)))));
        Assert.Equal(1, await DemDongAsync(v.ShipmentId));

        Assert.Equal(CodAdjustmentStatus.Rejected, (await ChayAsync(hang, s => s.RejectAsync(a.Id, "Khach da doi y roi"))).Status);
        Assert.Equal(1, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentFailed", v.ShipmentId));
        Assert.Equal((2, CodAdjustmentStatus.OtpSent), await ChayAsync(hang, async s =>
        {
            var c = await s.RequestAsync(v.ShipmentId, YeuCau("C", 300_000m));
            return (c.AttemptNo, c.Status);
        }));

        // Lý do lưu DB và nằm trong outbox là bản đã che.
        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCodAdjustments" where "ShipmentId" = $1 and "Reason" like '%0912345678%'""", v.ShipmentId));
        Assert.True(await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "AbpEventOutbox" where convert_from("EventData", 'UTF8') ilike $1""", "%" + v.ShipmentId + "%") > 0); // đối chứng dương cho phép đếm dưới
        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "AbpEventOutbox" where convert_from("EventData", 'UTF8') like '%0912345678%' and convert_from("EventData", 'UTF8') ilike $1""", "%" + v.ShipmentId + "%"));
    }

    /// <summary>Khoá phân tán mất tác dụng ⇒ unique của DB vẫn giữ một yêu cầu mở; `23505` THẬT ra `0313` (khoá khác) hoặc bản ghi cũ (cùng khoá), không lộ lỗi DB.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task R8_khong_co_khoa_phan_tan__23505_that_anh_xa_dung(bool cungKhoa)
    {
        for (var vong = 0; vong < 5; vong++)
        {
            var (v, hang) = await GieoAsync();
            var cong = new TaskCompletionSource();
            var kq = Enumerable.Range(0, 4).Select(i => Task.Run(async () =>
            {
                await cong.Task;
                return await MaLoiAsync(() => ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau(cungKhoa ? "k" : "k" + i, 300_000m)), khoa: new KhoaRong()));
            })).ToList();
            cong.SetResult();
            var ma = await Task.WhenAll(kq);

            Assert.Equal(1, await DemDongAsync(v.ShipmentId));
            Assert.Single(hang.LoiGoi);
            Assert.Contains(ma, m => m is null);
            if (!cungKhoa)
                Assert.Equal(3, ma.Count(m => m == ShippingHubErrorCodes.CodAdjustInProgress));
        }
    }

    /// <summary>TC-02 / TC-50 (ca thuận): `ExecuteUpdate` so-và-đặt thật, dòng sổ COD theo số mới, 1 ETO xác nhận.</summary>
    [Fact]
    public async Task TC02_TC50_mot_buoc_doc_lai_khop__CodAmount_va_dong_so_COD_theo_so_moi()
    {
        var (v, hang) = await GieoAsync(canOtp: false);
        await W212eGieo.ExecAsync(ha.Nguon, """
            insert into "ShpCodRecords" ("Id","TenantId","ShipmentId","OrderId","Amount","Currency","Status") values (gen_random_uuid(), null, $1, $2, 250000, 'VND', 0)
            """, v.ShipmentId, v.OrderId);
        hang.DocLai = CodProviderSnapshot.Read(300_000, "VND");

        var dto = await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)));

        Assert.Equal(CodAdjustmentStatus.Confirmed, dto.Status);
        Assert.Equal(300_000, await CodAsync(v.ShipmentId));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpShipments" where "Id" = $1 and "CodLastConfirmedAtUtc" is not null""", v.ShipmentId));
        Assert.Equal(300_000, await W212eGieo.DemAsync(ha.Nguon, """select "Amount"::bigint from "ShpCodRecords" where "ShipmentId" = $1""", v.ShipmentId));
        Assert.Equal(1, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentConfirmed", v.ShipmentId));

        // Gửi lại sau khi đã xác nhận (TC-62 (d)) ⇒ bản ghi cũ.
        Assert.Equal(dto.Id, (await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)))).Id);
        Assert.Equal(["doi", "doc"], hang.LoiGoi);
    }

    /// <summary>TC-50 / E17: đường khác đổi `CodAmount` trong lúc gọi hãng ⇒ cả UoW xác nhận bị huỷ, yêu cầu `Unknown` + `AmountMismatch`, số của đường kia được giữ, `0314`, 0 ETO xác nhận.</summary>
    [Fact]
    public async Task TC50_E17_CodAmount_bi_doi_giua_chung__khong_ghi_de_Unknown_0314()
    {
        var (v, hang) = await GieoAsync(canOtp: false);
        hang.DocLai = CodProviderSnapshot.Read(300_000, "VND");
        hang.GiuaChung = ten => ten == "doc"
            ? W212eGieo.ExecAsync(ha.Nguon, """update "ShpShipments" set "CodAmount" = 270000 where "Id" = $1""", v.ShipmentId)
            : Task.CompletedTask;

        Assert.Equal(ShippingHubErrorCodes.CodAmountChangedConcurrently, await MaLoiAsync(() => ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)))));

        Assert.Equal(270_000, await CodAsync(v.ShipmentId));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """
            select count(*) from "ShpCodAdjustments" where "ShipmentId" = $1 and "Status" = 6 and "ConfirmedAtUtc" is null and "FailureCode" = 'eCommerce:Shipping:0314'
            """, v.ShipmentId));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """
            select count(*) from "ShpDiscrepancies" where "ShipmentId" = $1 and "Kind" = 3 and "ExpectedAmount" = 250000 and "ActualAmount" = 270000 and "RunId" like 'adj:%'
            """, v.ShipmentId));
        Assert.Equal(0, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentConfirmed", v.ShipmentId));
    }

    /// <summary>Webhook đổi trạng thái cùng hàng `ShpShipments` giữa chừng KHÔNG được làm hỏng lần xác nhận (vì sao so-và-đặt theo giá trị, không theo `xmin`).</summary>
    [Fact]
    public async Task S5_van_don_doi_Status_giua_chung__van_Confirmed()
    {
        var (v, hang) = await GieoAsync(canOtp: false);
        hang.DocLai = CodProviderSnapshot.Read(300_000, "VND");
        hang.GiuaChung = _ => W212eGieo.ExecAsync(ha.Nguon, """update "ShpShipments" set "Status" = $2, "StatusSource" = $3 where "Id" = $1""", v.ShipmentId, (int)ShipmentStatus.PickedUp, (int)ShipmentStatusSource.Webhook);

        Assert.Equal(CodAdjustmentStatus.Confirmed, (await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)))).Status);
        Assert.Equal(300_000, await CodAsync(v.ShipmentId));
        Assert.Equal((int)ShipmentStatus.PickedUp, await W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpShipments" where "Id" = $1""", v.ShipmentId));
    }

    /// <summary>TC-24 / NFR-012: tenant khác (và host) không đọc, không đổi, không duyệt/từ chối được COD của tenant B; chính tenant B thì chạy trọn tới `Confirmed` (đối chứng dương cho `ExecuteUpdate` có bộ lọc tenant).</summary>
    [Fact]
    public async Task TC24_cach_ly_tenant__tenant_khac_khong_cham_duoc()
    {
        var b = Guid.NewGuid();
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created, tenant: b);
        var hang = new HangCodGia(v.Prov) { CanOtp = false, DocLai = CodProviderSnapshot.Read(300_000, "VND") };

        foreach (var ke in new Guid?[] { null, Guid.NewGuid() })
            Assert.Equal(ShippingHubErrorCodes.CodShipmentNotFound, await MaLoiAsync(() => ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)), tenant: ke)));
        Assert.Equal(0, await DemDongAsync(v.ShipmentId));
        Assert.Empty(hang.LoiGoi);

        var cho = await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("cho", 0m)), tenant: b);
        Assert.Equal(CodAdjustmentStatus.PendingApproval, cho.Status);
        foreach (var ke in new Guid?[] { null, Guid.NewGuid() })
        {
            await Assert.ThrowsAnyAsync<EntityNotFoundException>(() => ChayAsync(hang, s => s.ApproveAsync(cho.Id), tenant: ke));
            await Assert.ThrowsAnyAsync<EntityNotFoundException>(() => ChayAsync(hang, s => s.RejectAsync(cho.Id, "Khong dong y doi tien"), tenant: ke));
        }

        Assert.Empty(hang.LoiGoi);
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCodAdjustments" where "Id" = $1 and "Status" = 1 and "TenantId" = $2""", cho.Id, b));

        await ChayAsync(hang, s => s.RejectAsync(cho.Id, "Khong dong y doi tien"), tenant: b);
        Assert.Equal(CodAdjustmentStatus.Confirmed, (await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)), tenant: b)).Status);
        Assert.Equal(300_000, await CodAsync(v.ShipmentId));
    }

    /// <summary>Vận đơn đổi trong lúc đang CHỜ khoá ⇒ cả duyệt lẫn yêu cầu mới phải đọc lại TRONG khoá: duyệt ra `0302` (0 gọi hãng), yêu cầu mới lấy `OldCodAmount` hiện hành.</summary>
    [Fact]
    public async Task Doc_lai_van_don_trong_khoa()
    {
        var khoa = ha.Di.GetRequiredService<IAbpDistributedLock>();
        var (v, hang) = await GieoAsync();
        var cho = await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 0m)));

        Task<string?> duyet;
        await using (await khoa.TryAcquireAsync(ShippingHubLockKeys.CodAdjustment(null, v.ShipmentId)))
        {
            duyet = Task.Run(() => MaLoiAsync(() => ChayAsync(hang, s => s.ApproveAsync(cho.Id))));
            await Task.Delay(1000); // lượt duyệt đã đọc vận đơn lần đầu và đang chờ khoá
            Assert.False(duyet.IsCompleted);
            await W212eGieo.ExecAsync(ha.Nguon, """update "ShpShipments" set "Status" = $2, "StatusSource" = $3 where "Id" = $1""", v.ShipmentId, (int)ShipmentStatus.PickedUp, (int)ShipmentStatusSource.Webhook);
        }

        Assert.Equal(ShippingHubErrorCodes.CodChangeNotPermitted, await duyet);
        Assert.Empty(hang.LoiGoi);

        var (v2, hang2) = await GieoAsync();
        Task<CodAdjustmentDto> yeuCau;
        await using (await khoa.TryAcquireAsync(ShippingHubLockKeys.CodAdjustment(null, v2.ShipmentId)))
        {
            yeuCau = Task.Run(() => ChayAsync(hang2, s => s.RequestAsync(v2.ShipmentId, YeuCau("k", 300_000m))));
            await Task.Delay(1000);
            Assert.False(yeuCau.IsCompleted);
            await W212eGieo.ExecAsync(ha.Nguon, """update "ShpShipments" set "CodAmount" = 270000 where "Id" = $1""", v2.ShipmentId);
        }

        Assert.Equal(270_000m, (await yeuCau).OldCodAmount);
    }

    /// <summary>
    /// Client ngắt kết nối (<c>RequestAborted</c>) đúng lúc đang gọi hãng ⇒ hãng đã nhận việc nên kết quả VẪN phải được ghi trọn: yêu cầu không kẹt `Requested`, bản ghi guard không kẹt `DangXuLy`,
    /// gửi lại nhận đúng yêu cầu đó mà không gọi hãng lần nữa.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Client_ngat_ket_noi_luc_dang_goi_hang__ket_qua_van_duoc_ghi(bool canOtp)
    {
        var (v, hang) = await GieoAsync(canOtp);
        hang.DocLai = CodProviderSnapshot.Read(300_000, "VND");

        await ChayRoiNgatAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)));

        await KiemDaGhiTronAsync(v.ShipmentId, canOtp, 300_000);
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """
            select count(*) from "MsgIdempotencyRecords" where "Scope" = 'CodAdjust' and "KeyValue" like $1 and "State" = $2
            """, $"%{v.ShipmentId}%", (int)IdempotencyState.HoanThanh));

        var goi = hang.LoiGoi.Count;
        var lai = await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)));
        Assert.Equal(canOtp ? CodAdjustmentStatus.OtpSent : CodAdjustmentStatus.Confirmed, lai.Status);
        Assert.Equal(goi, hang.LoiGoi.Count);
    }

    /// <summary>Như trên cho đường duyệt: người duyệt đóng trình duyệt lúc đang gọi hãng.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Nguoi_duyet_ngat_ket_noi_luc_dang_goi_hang__ket_qua_van_duoc_ghi(bool canOtp)
    {
        var (v, hang) = await GieoAsync(canOtp);
        hang.DocLai = CodProviderSnapshot.Read(0, "VND");
        var cho = await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 0m)));
        Assert.Equal(CodAdjustmentStatus.PendingApproval, cho.Status);

        await ChayRoiNgatAsync(hang, s => s.ApproveAsync(cho.Id));

        await KiemDaGhiTronAsync(v.ShipmentId, canOtp, 0);
    }

    /// <summary>Chạy trong token của request và huỷ token đó ngay trong lời gọi xin OTP/đổi COD. Ngoại lệ huỷ ở phần trả lời là chấp nhận được (client đã đi) — cái cần đo là dữ liệu.</summary>
    private async Task ChayRoiNgatAsync(HangCodGia hang, Func<IShipmentCodAdjuster, Task<CodAdjustmentDto>> viec)
    {
        using var cts = new CancellationTokenSource();
        hang.GiuaChung = ten =>
        {
            if (ten is "otp" or "doi" or "doi-co-otp")
                cts.Cancel();
            return Task.CompletedTask;
        };
        using (ha.Di.GetRequiredService<ICancellationTokenProvider>().Use(cts.Token))
        {
            try
            {
                await ChayAsync(hang, viec);
            }
            catch (OperationCanceledException)
            {
            }
        }

        Assert.True(cts.IsCancellationRequested); // điểm đo: đã thật sự ngắt giữa lời gọi hãng
        hang.GiuaChung = null;
    }

    private async Task KiemDaGhiTronAsync(Guid shipmentId, bool canOtp, long codMoi)
    {
        var mong = canOtp ? CodAdjustmentStatus.OtpSent : CodAdjustmentStatus.Confirmed;
        Assert.Equal((int)mong, await W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpCodAdjustments" where "ShipmentId" = $1""", shipmentId));
        Assert.Equal(canOtp ? 250_000 : codMoi, await CodAsync(shipmentId));
        Assert.Equal(canOtp ? 0 : 1, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentConfirmed", shipmentId));
    }

    /// <summary>Nhiều người bấm duyệt cùng lúc, kể cả khi khoá phân tán mất tác dụng (R8) ⇒ `xmin` + máy trạng thái cho đúng MỘT lượt gọi hãng.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Duyet_dong_thoi__dung_1_loi_goi_hang(bool coKhoa)
    {
        for (var vong = 0; vong < 5; vong++)
        {
            var (v, hang) = await GieoAsync();
            var a = await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 0m)));
            var cong = new TaskCompletionSource();
            var kq = Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
            {
                await cong.Task;
                return await MaLoiAsync(() => ChayAsync(hang, s => s.ApproveAsync(a.Id), khoa: coKhoa ? null : new KhoaRong()));
            })).ToList();
            cong.SetResult();
            var ma = await Task.WhenAll(kq);

            Assert.Single(ma, m => m is null);
            Assert.All(ma.Where(m => m is not null), m => Assert.Contains(m!, new[] { ShippingHubErrorCodes.CodAdjustNotPendingApproval, ShippingHubErrorCodes.CodAdjustStateUnknown }));
            Assert.Single(hang.LoiGoi);
        }
    }

    /// <summary>Duyệt và từ chối cùng lúc ⇒ đúng một bên thắng; bên kia `0305` (đọc sau) hoặc `0309` (`xmin` thật).</summary>
    [Fact]
    public async Task Duyet_va_tu_choi_dong_thoi__dung_mot_ben_thang()
    {
        for (var vong = 0; vong < 5; vong++)
        {
            var (v, hang) = await GieoAsync();
            var a = await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 0m)));
            var cong = new TaskCompletionSource();
            Task<string?> Goi(Func<IShipmentCodAdjuster, Task<CodAdjustmentDto>> viec) => Task.Run(async () =>
            {
                await cong.Task;
                return await MaLoiAsync(() => ChayAsync(hang, viec));
            });
            var duyet = Goi(s => s.ApproveAsync(a.Id));
            var tuChoi = Goi(s => s.RejectAsync(a.Id, "Khong dong y doi tien"));
            cong.SetResult();
            var ma = await Task.WhenAll(duyet, tuChoi);

            Assert.Single(ma, m => m is null);
            Assert.Contains(ma.Single(m => m is not null), new[] { ShippingHubErrorCodes.CodAdjustNotPendingApproval, ShippingHubErrorCodes.CodAdjustStateUnknown });
            Assert.Equal(ma[0] is null ? 1 : 0, hang.LoiGoi.Count); // bị từ chối ⇒ không được gọi hãng
        }
    }
}

/// <summary>
/// `SHP-003` lát `W28-2b2`, `W28-2c` — 6 route COD qua HTTP thật (Host tiến trình con, môi trường `Development`, token OpenIddict, quyền cấp thẳng vào `AbpPermissionGrants`).
/// Host không có client hãng nào (`D-630`) ⇒ đường gọi hãng dừng ở `0101`; đường không cần hãng (đọc, từ chối) chạy trọn.
/// </summary>
[Collection("loyalty-http")]
public partial class ShippingHubCodHttpTests(LoyaltyHttpHostFixture ha)
{
    private const string V1 = "/api/v1/shipping";
    private const string View = eCommerceConsts.Permissions.Shipping.CodView;
    private const string Adjust = eCommerceConsts.Permissions.Shipping.CodAdjust;
    private const string Approve = eCommerceConsts.Permissions.Shipping.CodApprove;

    private static object Than(object? newCodAmount = null, string key = "k-1", string reason = "Khach bot mot mon trong don") => new { requestKey = key, newCodAmount = newCodAmount ?? 300000, currency = "VND", reason };

    private static async Task<(HttpStatusCode Status, string? Code, JsonElement Body)> DocAsync(Task<HttpResponseMessage> goi)
    {
        using var rp = await goi;
        var chuoi = await rp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(chuoi) ? "{}" : chuoi);
        var body = doc.RootElement.Clone();
        var code = body.ValueKind == JsonValueKind.Object && body.TryGetProperty("error", out var e) && e.ValueKind == JsonValueKind.Object && e.TryGetProperty("code", out var c) ? c.GetString() : null;
        return (rp.StatusCode, code, body);
    }

    private async Task<Guid> GieoYeuCauAsync(Guid shipmentId, CodAdjustmentStatus status)
    {
        var id = Guid.NewGuid();
        await W212eGieo.ExecAsync(ha.Nguon, """
            insert into "ShpCodAdjustments" ("Id","TenantId","ShipmentId","AttemptNo","OldCodAmount","NewCodAmount","Currency","Reason","Status","RequiresOtp","OtpAttemptCount","IdempotencyKey","PayloadHash","RequestedBy","RequestedAtUtc","OtpSentAtUtc","OtpExpiresAtUtc")
            values ($1,null,$2,1,250000,0,'VND','Ly do gieo san cho test',$3,true,0,$4,repeat('a',64),gen_random_uuid(),now(), case when $3 = 2 then now() end, case when $3 = 2 then now() + interval '300 seconds' end)
            """, id, shipmentId, (int)status, "CodAdjust:qa:" + id);
        return id;
    }

    private async Task<Guid> VanDonGhnAsync() => (await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created, prov: "ghn")).ShipmentId;

    /// <summary>`D-630`: body hợp lệ trên Host `Development` ⇒ `400` `0101`, 0 dòng — app không tự đổi COD khi không có hãng thật.</summary>
    [Fact]
    public async Task D630_POST_cod_adjustments_o_Development__400_0101_0_dong()
    {
        var truoc = await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCodAdjustments" """);
        var id = await VanDonGhnAsync();

        var (status, code, body) = await DocAsync(ha.Admin.PostAsJsonAsync($"{V1}/shipments/{id}/cod-adjustments", Than()));

        Assert.True((status, code) == (HttpStatusCode.BadRequest, ShippingHubErrorCodes.CarrierNotConfigured), $"HTTP {(int)status} {body}");
        Assert.Equal(truoc, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCodAdjustments" """));
        Assert.Equal(250_000, await W212eGieo.DemAsync(ha.Nguon, """select "CodAmount"::bigint from "ShpShipments" where "Id" = $1""", id));
    }

    /// <summary>TC-57 qua HTTP: thiếu `requestKey`/header lệch ra đúng `0315` (không phải lỗi validation chung); body thiếu `newCodAmount` bị từ chối, không hiểu thành 0 đồng; mọi ca 0 dòng.</summary>
    [Fact]
    public async Task TC57_HTTP_0315_va_thieu_newCodAmount_bi_tu_choi()
    {
        var id = await VanDonGhnAsync();
        var url = $"{V1}/shipments/{id}/cod-adjustments";

        var thieuKhoa = await DocAsync(ha.Admin.PostAsJsonAsync(url, new { newCodAmount = 300000, currency = "VND", reason = "Khach bot mot mon trong don" }));
        Assert.Equal((HttpStatusCode.BadRequest, ShippingHubErrorCodes.CodRequestKeyInvalid), (thieuKhoa.Status, thieuKhoa.Code));

        async Task<(HttpStatusCode, string?)> CoHeader(string header, string? idempotencyKeyHeader = null)
        {
            using var rq = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(new { requestKey = "A", newCodAmount = 300000, currency = "VND", reason = "Khach bot mot mon trong don", idempotencyKeyHeader }),
            };
            rq.Headers.Add("Idempotency-Key", header);
            var kq = await DocAsync(ha.Admin.SendAsync(rq));
            return (kq.Status, kq.Code);
        }

        Assert.Equal((HttpStatusCode.BadRequest, ShippingHubErrorCodes.CodRequestKeyInvalid), await CoHeader("B"));
        Assert.Equal((HttpStatusCode.BadRequest, ShippingHubErrorCodes.CodRequestKeyInvalid), await CoHeader("B", idempotencyKeyHeader: "A")); // body không giả được header
        Assert.Equal((HttpStatusCode.BadRequest, ShippingHubErrorCodes.CarrierNotConfigured), await CoHeader("A")); // khớp ⇒ qua bước khoá

        var thieuTien = await DocAsync(ha.Admin.PostAsJsonAsync(url, new { requestKey = "A", currency = "VND", reason = "Khach bot mot mon trong don" }));
        Assert.Equal(HttpStatusCode.BadRequest, thieuTien.Status);
        Assert.NotEqual(ShippingHubErrorCodes.CarrierNotConfigured, thieuTien.Code); // dừng ở đọc body, không đi tiếp với 0 đồng

        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCodAdjustments" where "ShipmentId" = $1""", id));
    }

    /// <summary>Ma trận 401 · 403 (không quyền) · 403 (quyền COD khác) · đúng quyền cho 8 route. `verify`/`approve`/`POST` đúng quyền dừng ở `0101` (không có hãng) — vẫn chứng minh đã qua phân quyền.</summary>
    [Fact]
    public async Task Ma_tran_quyen_8_route_COD()
    {
        using var anDanh = new HttpClient { BaseAddress = ha.Host.DiaChi };
        anDanh.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        using var khongQuyen = await ha.NguoiDungAsync();
        using var chiView = await ha.NguoiDungAsync(View);
        using var chiAdjust = await ha.NguoiDungAsync(Adjust);
        using var chiApprove = await ha.NguoiDungAsync(Approve);
        using var chiDong = await ha.NguoiDungAsync(eCommerceConsts.Permissions.Shipping.CodCloseUnknown);
        using var chiDoiSoat = await ha.NguoiDungAsync(eCommerceConsts.Permissions.Shipping.CodReconcile);
        var id = await VanDonGhnAsync();
        var choDoiSoat = await GieoYeuCauAsync(await VanDonGhnAsync(), CodAdjustmentStatus.Unknown);
        var choDuyet = await GieoYeuCauAsync(await VanDonGhnAsync(), CodAdjustmentStatus.PendingApproval);
        var choOtp = await GieoYeuCauAsync(await VanDonGhnAsync(), CodAdjustmentStatus.OtpSent);

        var tuyen = new (string Ten, Func<HttpClient, Task<HttpResponseMessage>> Goi, HttpClient Dung, HttpClient Khac, HttpStatusCode Mong, string? Ma)[]
        {
            ("GET cod", c => c.GetAsync($"{V1}/shipments/{id}/cod"), chiView, chiAdjust, HttpStatusCode.OK, null),
            ("GET cod-adjustments", c => c.GetAsync($"{V1}/shipments/{id}/cod-adjustments"), chiView, chiApprove, HttpStatusCode.OK, null),
            ("POST cod-adjustments", c => c.PostAsJsonAsync($"{V1}/shipments/{id}/cod-adjustments", Than()), chiAdjust, chiApprove, HttpStatusCode.BadRequest, ShippingHubErrorCodes.CarrierNotConfigured),
            ("POST verify", c => c.PostAsJsonAsync($"{V1}/cod-adjustments/{choOtp}/verify", new { otp = "123456" }), chiAdjust, chiApprove, HttpStatusCode.BadRequest, ShippingHubErrorCodes.CarrierNotConfigured),
            ("POST approve", c => c.PostAsync($"{V1}/cod-adjustments/{choDuyet}/approve", null), chiApprove, chiAdjust, HttpStatusCode.BadRequest, ShippingHubErrorCodes.CarrierNotConfigured),
            ("POST reject", c => c.PostAsJsonAsync($"{V1}/cod-adjustments/{choDuyet}/reject", new { reason = "Khong dong y doi tien" }), chiApprove, chiAdjust, HttpStatusCode.OK, null),
            ("POST close-unknown", c => c.PostAsJsonAsync($"{V1}/cod-adjustments/{choDoiSoat}/close-unknown", new { reason = "Ke toan dong yeu cau nay" }), chiDong, chiApprove, HttpStatusCode.OK, null),
            ("POST cod-reconcile", c => c.PostAsync($"{V1}/shipments/{id}/cod-reconcile", null), chiDoiSoat, chiAdjust, HttpStatusCode.OK, null),
        };

        var lech = new List<string>();
        foreach (var t in tuyen)
        {
            foreach (var (ai, client, mong) in new[] { ("an danh", anDanh, HttpStatusCode.Unauthorized), ("khong quyen", khongQuyen, HttpStatusCode.Forbidden), ("quyen khac", t.Khac, HttpStatusCode.Forbidden) })
            {
                using var rp = await t.Goi(client);
                if (rp.StatusCode != mong)
                    lech.Add($"{t.Ten} [{ai}]: mong {(int)mong}, thật {(int)rp.StatusCode}");
            }

            var dung = await DocAsync(t.Goi(t.Dung));
            if ((dung.Status, dung.Code) != (t.Mong, t.Ma))
                lech.Add($"{t.Ten} [đúng quyền]: mong {(int)t.Mong} {t.Ma}, thật {(int)dung.Status} {dung.Body}");
        }

        Assert.True(lech.Count == 0, string.Join("\n", lech));
    }

    /// <summary>Đọc: COD hiện hành + yêu cầu đang mở; lịch sử phân trang mới nhất trước; vận đơn lạ ⇒ 404.</summary>
    [Fact]
    public async Task GET_cod_va_lich_su()
    {
        var id = await VanDonGhnAsync();
        var yeuCau = await GieoYeuCauAsync(id, CodAdjustmentStatus.PendingApproval);

        var cod = (await DocAsync(ha.Admin.GetAsync($"{V1}/shipments/{id}/cod"))).Body;
        Assert.Equal(250000m, cod.GetProperty("codAmount").GetDecimal());
        Assert.Equal("VND", cod.GetProperty("codCurrency").GetString());
        Assert.Equal(JsonValueKind.Null, cod.GetProperty("collectionStatus").ValueKind);
        Assert.Equal(yeuCau, cod.GetProperty("openAdjustment").GetProperty("id").GetGuid());

        var ds = (await DocAsync(ha.Admin.GetAsync($"{V1}/shipments/{id}/cod-adjustments?maxResultCount=5"))).Body;
        Assert.Equal(1, ds.GetProperty("totalCount").GetInt64());
        Assert.Equal(yeuCau, ds.GetProperty("items")[0].GetProperty("id").GetGuid());

        Assert.Equal(HttpStatusCode.NotFound, (await DocAsync(ha.Admin.GetAsync($"{V1}/shipments/{Guid.NewGuid()}/cod"))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await DocAsync(ha.Admin.GetAsync($"{V1}/shipments/{Guid.NewGuid()}/cod-adjustments"))).Status);
    }

    /// <summary>`D-635` + BR-08 qua audit THẬT: từ chối có dòng audit nêu yêu cầu + người, `Parameters` và ghi chú không có lý do thô; yêu cầu đổi COD cũng vậy; `0305` ⇒ `409` (TC-48 (c)).</summary>
    [Fact]
    public async Task D635_audit_that_khong_chua_ly_do_tho__0305_ra_409()
    {
        var dau = "QA-MARK-" + Guid.NewGuid().ToString("N");
        const string sdt = "0912345678";
        var shipmentId = await VanDonGhnAsync();
        var id = await GieoYeuCauAsync(shipmentId, CodAdjustmentStatus.PendingApproval);

        var tuChoi = await DocAsync(ha.Admin.PostAsJsonAsync($"{V1}/cod-adjustments/{id}/reject", new { reason = $"{dau} khach {sdt}" }));
        Assert.True(tuChoi.Status == HttpStatusCode.OK, $"HTTP {(int)tuChoi.Status} {tuChoi.Body}");
        Assert.Equal((int)CodAdjustmentStatus.Rejected, tuChoi.Body.GetProperty("status").GetInt32());
        Assert.DoesNotContain(sdt, tuChoi.Body.GetProperty("failureReason").GetString()!, StringComparison.Ordinal);

        var lanHai = await DocAsync(ha.Admin.PostAsJsonAsync($"{V1}/cod-adjustments/{id}/reject", new { reason = $"{dau} lan hai" }));
        Assert.Equal((HttpStatusCode.Conflict, ShippingHubErrorCodes.CodAdjustNotPendingApproval), (lanHai.Status, lanHai.Code));
        await DocAsync(ha.Admin.PostAsJsonAsync($"{V1}/shipments/{shipmentId}/cod-adjustments", Than(reason: $"{dau} {sdt}")));

        foreach (var url in new[] { $"%/cod-adjustments/{id}/reject%", $"%/shipments/{shipmentId}/cod-adjustments%" })
        {
            var han = DateTime.UtcNow.AddSeconds(15); // audit ghi sau khi trả lời
            while (await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "AbpAuditLogs" where "Url" like $1""", url) == 0 && DateTime.UtcNow < han)
                await Task.Delay(300);

            var hanhDong = await W212eDb.ChuoiAsync(ha.Nguon, """
                select coalesce(string_agg(to_jsonb(a)::text, ' | '), '') from "AbpAuditLogActions" a join "AbpAuditLogs" l on l."Id" = a."AuditLogId" where l."Url" like $1
                """, url) ?? "";
            Assert.Contains(url.Contains("reject", StringComparison.Ordinal) ? nameof(IShipmentCodAppService.RejectAdjustmentAsync) : nameof(IShipmentCodAppService.RequestAdjustmentAsync), hanhDong, StringComparison.Ordinal); // đối chứng dương
            Assert.DoesNotContain(dau, hanhDong, StringComparison.Ordinal);
            Assert.DoesNotContain(sdt, hanhDong, StringComparison.Ordinal);
        }

        var ghiChu = await W212eDb.ChuoiAsync(ha.Nguon, """select string_agg(coalesce("Comments", ''), ' | ') from "AbpAuditLogs" where "Url" like $1""", $"%/cod-adjustments/{id}/reject%") ?? "";
        Assert.Contains($"CodAdjustment {id}: PendingApproval->Rejected; by ", ghiChu, StringComparison.Ordinal);
        Assert.DoesNotContain(dau, ghiChu, StringComparison.Ordinal);
    }
}
