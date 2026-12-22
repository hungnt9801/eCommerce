using System.Net;
using System.Net.Http.Json;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Shipments;
using Volo.Abp.DependencyInjection;

namespace eCommerce.IntegrationTests;

/// <summary>`SHP-003` lát `W28-2c` — xác thực OTP trên PostgreSQL/Redis/guard/outbox thật (phần còn lại của lớp ở `ShippingHubCodHostTests.cs`).</summary>
public partial class ShippingHubCodHostTests
{
    private const string Otp = "OTP7391QX"; // có chữ để không trùng ngẫu nhiên với GUID/số khác khi quét DB

    private async Task<(W212eGieo.VanDon VanDon, HangCodGia Hang, Guid Id)> GieoChoOtpAsync(long docLai = 300_000)
    {
        var (v, hang) = await GieoAsync();
        hang.DocLai = CodProviderSnapshot.Read(docLai, "VND");
        var dto = await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)));
        Assert.Equal(CodAdjustmentStatus.OtpSent, dto.Status);
        return (v, hang, dto.Id);
    }

    private Task<long> TrangThaiAsync(Guid id) => W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpCodAdjustments" where "Id" = $1""", id);

    private Task<long> DemLechAsync(Guid shipmentId) => W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpDiscrepancies" where "ShipmentId" = $1""", shipmentId);

    /// <summary>TC-01 / TC-03 / TC-56 trên DB thật: sai một lần, nhập lại đúng ⇒ `Confirmed`, đủ cột audit, đúng 1 ETO xác nhận, 0 ETO thất bại; gửi lại ⇒ kết quả cũ, 0 lời gọi thêm.</summary>
    [Fact]
    public async Task TC01_TC03_TC56_sai_mot_lan_roi_dung__Confirmed_du_audit()
    {
        var (v, hang, id) = await GieoChoOtpAsync();
        hang.KetQuaDoiCoOtp = otp => new CodProviderChangeResult(otp == Otp ? CodProviderOutcome.Success : CodProviderOutcome.OtpInvalid);

        Assert.Equal(ShippingHubErrorCodes.CodOtpInvalidOrExpired, await MaLoiAsync(() => ChayAsync(hang, s => s.VerifyAsync(id, "000000"))));
        Assert.Equal(((long)CodAdjustmentStatus.OtpFailed, 250_000L), (await TrangThaiAsync(id), await CodAsync(v.ShipmentId)));

        Assert.Equal(CodAdjustmentStatus.Confirmed, (await ChayAsync(hang, s => s.VerifyAsync(id, Otp))).Status);

        Assert.Equal(300_000, await CodAsync(v.ShipmentId));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """
            select count(*) from "ShpCodAdjustments" where "Id" = $1 and "Status" = 5 and "OtpAttemptCount" = 1 and length("Reason") >= 10
              and "RequestedBy" is not null and "ConfirmedAtUtc" is not null and "FailureCode" is null and "CorrelationId" is not null
            """, id));
        Assert.Equal(1, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentConfirmed", v.ShipmentId));
        Assert.Equal(0, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentFailed", v.ShipmentId));

        Assert.Equal(CodAdjustmentStatus.Confirmed, (await ChayAsync(hang, s => s.VerifyAsync(id, Otp))).Status);
        Assert.Equal(["otp", "doi-co-otp", "doi-co-otp", "doc"], hang.LoiGoi);
    }

    /// <summary>TC-05 trên DB thật: hãng lặp lại OTP trong thông điệp ⇒ 0 OTP ở mọi bảng mà luồng ghi.</summary>
    [Theory]
    [InlineData(CodProviderOutcome.OtpInvalid)]
    [InlineData(CodProviderOutcome.PermissionDenied)]
    [InlineData(CodProviderOutcome.Unknown)]
    public async Task TC05_hang_lap_lai_OTP_trong_thong_diep__DB_khong_co_OTP(CodProviderOutcome outcome)
    {
        var (_, hang, id) = await GieoChoOtpAsync();
        hang.KetQuaDoiCoOtp = otp => new CodProviderChangeResult(outcome, $"ma {otp} khong dung");

        Assert.NotNull(await MaLoiAsync(() => ChayAsync(hang, s => s.VerifyAsync(id, Otp))));

        Assert.Equal("ma *** khong dung", await W212eDb.ChuoiAsync(ha.Nguon, """select "FailureReason" from "ShpCodAdjustments" where "Id" = $1""", id));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "MsgIdempotencyRecords" where "Scope" = 'CodAdjustVerify' and "KeyValue" = $1""", $"{id}:0")); // đối chứng dương cho phép quét dưới
        foreach (var bang in new[] { "ShpCodAdjustments", "ShpDiscrepancies", "MsgIdempotencyRecords" })
            Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, $"""select count(*) from "{bang}" t where to_jsonb(t)::text ilike $1""", $"%{Otp}%"));
        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "AbpEventOutbox" where convert_from("EventData", 'UTF8') ilike $1""", $"%{Otp}%"));
    }

    /// <summary>TC-05 trên DB thật, client NÉM ngoại lệ mang OTP (URL/thân yêu cầu của thư viện HTTP): `Unknown`, 0 OTP ở mọi bảng — gồm thông điệp lỗi của bản ghi chống trùng.</summary>
    [Fact]
    public async Task TC05_client_nem_ngoai_le_mang_OTP__DB_khong_co_OTP()
    {
        var (_, hang, id) = await GieoChoOtpAsync();
        var daNem = false;
        hang.KetQuaDoiCoOtp = otp =>
        {
            daNem = true;
            throw new HttpRequestException($"POST https://hang.invalid/doi?otp={otp}");
        };

        Assert.Equal(ShippingHubErrorCodes.CodAdjustStateUnknown, await MaLoiAsync(() => ChayAsync(hang, s => s.VerifyAsync(id, Otp))));

        Assert.True(daNem);
        Assert.Equal((long)CodAdjustmentStatus.Unknown, await TrangThaiAsync(id));
        foreach (var bang in new[] { "ShpCodAdjustments", "ShpDiscrepancies", "MsgIdempotencyRecords" })
            Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, $"""select count(*) from "{bang}" t where to_jsonb(t)::text ilike $1""", $"%{Otp}%"));
        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "AbpEventOutbox" where convert_from("EventData", 'UTF8') ilike $1""", $"%{Otp}%"));
    }

    /// <summary>TC-11 dưới tải: 10 lần nhập SAI cùng lúc với khoá + guard thật ⇒ mỗi lời gọi tới hãng đều được đếm (`OtpAttemptCount` = số lời gọi); dồn tiếp thì hãng nhận đúng 5 lời gọi rồi thôi.</summary>
    [Fact]
    public async Task TC11_nhap_sai_dong_thoi__moi_loi_goi_hang_deu_duoc_dem__khong_qua_5()
    {
        var (_, hang, id) = await GieoChoOtpAsync();
        hang.KetQuaDoiCoOtp = _ => new CodProviderChangeResult(CodProviderOutcome.OtpInvalid);
        Task<long> SoLanSaiAsync() => W212eGieo.DemAsync(ha.Nguon, """select "OtpAttemptCount" from "ShpCodAdjustments" where "Id" = $1""", id);

        var ma = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Task.Run(() => MaLoiAsync(() => ChayAsync(hang, s => s.VerifyAsync(id, "000000"))))));

        Assert.All(ma, Assert.NotNull);
        var soGoi = hang.LoiGoi.Count(x => x == "doi-co-otp");
        Assert.InRange(soGoi, 1, 5);
        Assert.Equal(soGoi, await SoLanSaiAsync());

        for (var i = 0; i < 6; i++)
            Assert.NotNull(await MaLoiAsync(() => ChayAsync(hang, s => s.VerifyAsync(id, "000000"))));

        Assert.Equal(5, hang.LoiGoi.Count(x => x == "doi-co-otp"));
        Assert.Equal((5L, (long)CodAdjustmentStatus.OtpExpired), (await SoLanSaiAsync(), await TrangThaiAsync(id)));
    }

    /// <summary>Ngắt kết nối đúng lúc hãng đang kiểm OTP SAI ⇒ lần sai vẫn được đếm (nếu không, huỷ request là cách né trần số lần thử), bản ghi guard không kẹt `DangXuLy`.</summary>
    [Fact]
    public async Task Ngat_ket_noi_luc_hang_kiem_OTP_sai__van_dem_lan_thu()
    {
        var (_, hang, id) = await GieoChoOtpAsync();
        hang.KetQuaDoiCoOtp = _ => new CodProviderChangeResult(CodProviderOutcome.OtpInvalid);

        await ChayRoiNgatAsync(hang, async s =>
        {
            Assert.Equal(ShippingHubErrorCodes.CodOtpInvalidOrExpired, await MaLoiAsync(() => s.VerifyAsync(id, "000000")));
            return null!;
        });

        Assert.Equal((long)CodAdjustmentStatus.OtpFailed, await TrangThaiAsync(id));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select "OtpAttemptCount" from "ShpCodAdjustments" where "Id" = $1""", id));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """
            select count(*) from "MsgIdempotencyRecords" where "Scope" = 'CodAdjustVerify' and "KeyValue" = $1 and "State" = $2
            """, $"{id}:0", (int)IdempotencyState.ThatBai));
    }

    /// <summary>Guard không khoá, không nhớ — cùng <see cref="KhoaRong"/> mô phỏng mất toàn bộ Redis (R8): chỉ còn hàng rào DB.</summary>
    [DisableConventionalRegistration]
    private sealed class GuardRong : IIdempotencyGuard
    {
        public async Task<IdempotencyOutcome> ThucThiAsync(IdempotencyKey key, string? payloadJson, Func<CancellationToken, Task<string?>> xuLy, CancellationToken cancellationToken = default)
            => new(IdempotencyOutcomeKind.DaThucThi, await xuLy(cancellationToken));
    }

    /// <summary>TC-17: hai luồng cùng `Verify`, cả hai đã được hãng nhận ⇒ đúng một luồng ghi được, luồng kia `0309`; `CodAmount` đổi một lần, 1 ETO, 0 lệch giả.</summary>
    [Theory]
    [InlineData(CodProviderOutcome.Success)]
    [InlineData(CodProviderOutcome.OtpInvalid)]
    public async Task TC17_hai_luong_cung_verify_khi_mat_khoa__mot_luong_ghi_luong_kia_0309(CodProviderOutcome outcome)
    {
        for (var vong = 0; vong < 5; vong++)
        {
            var (v, hang, id) = await GieoChoOtpAsync();
            hang.KetQuaDoiCoOtp = _ => new CodProviderChangeResult(outcome);
            var duHai = new TaskCompletionSource();
            var den = 0;
            hang.GiuaChung = async ten =>
            {
                if (ten != "doi-co-otp")
                    return;
                if (Interlocked.Increment(ref den) == 2)
                    duHai.SetResult();
                await duHai.Task.WaitAsync(TimeSpan.FromSeconds(30)); // cả hai cùng ở trong lời gọi hãng
            };

            var ma = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Task.Run(() => MaLoiAsync(() => ChayAsync(hang, s => s.VerifyAsync(id, Otp), khoa: new KhoaRong(), guard: new GuardRong())))));

            var thang = outcome == CodProviderOutcome.Success ? null : ShippingHubErrorCodes.CodOtpInvalidOrExpired;
            Assert.Equal(new[] { thang, ShippingHubErrorCodes.CodAdjustStateUnknown }.Order(), ma.Order());
            Assert.Equal((long)(outcome == CodProviderOutcome.Success ? CodAdjustmentStatus.Confirmed : CodAdjustmentStatus.OtpFailed), await TrangThaiAsync(id));
            Assert.Equal(outcome == CodProviderOutcome.Success ? 0 : 1, await W212eGieo.DemAsync(ha.Nguon, """select "OtpAttemptCount" from "ShpCodAdjustments" where "Id" = $1""", id));
            Assert.Equal(outcome == CodProviderOutcome.Success ? 300_000 : 250_000, await CodAsync(v.ShipmentId));
            Assert.Equal(outcome == CodProviderOutcome.Success ? 1 : 0, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentConfirmed", v.ShipmentId));
            Assert.Equal(0, await DemLechAsync(v.ShipmentId));
        }
    }

    /// <summary>Khoá + guard thật: bấm nhiều lần cùng lúc ⇒ đúng 1 lời gọi đổi; các lần khác nhận kết quả của lần đó hoặc báo đang xử lý.</summary>
    [Fact]
    public async Task Verify_dong_thoi_co_khoa__dung_1_loi_goi_doi()
    {
        var (v, hang, id) = await GieoChoOtpAsync();
        var ma = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Task.Run(() => MaLoiAsync(() => ChayAsync(hang, s => s.VerifyAsync(id, Otp))))));

        Assert.Contains(ma, m => m is null);
        Assert.All(ma.Where(m => m is not null), m => Assert.Contains(m, new[] { "eCommerce:Lock:0001", "eCommerce:Messaging:0002" }));
        Assert.Equal(["otp", "doi-co-otp", "doc"], hang.LoiGoi);
        Assert.Equal(300_000, await CodAsync(v.ShipmentId));
    }

    /// <summary>TC-50 / E17 qua xác thực OTP: đường khác đổi `CodAmount` ⇒ UoW xác nhận bị huỷ trọn, `Unknown` + `AmountMismatch`, `0314`.</summary>
    [Fact]
    public async Task TC50_E17_verify_CodAmount_bi_doi_giua_chung__Unknown_0314()
    {
        var (v, hang, id) = await GieoChoOtpAsync();
        hang.GiuaChung = ten => ten == "doc"
            ? W212eGieo.ExecAsync(ha.Nguon, """update "ShpShipments" set "CodAmount" = 270000 where "Id" = $1""", v.ShipmentId)
            : Task.CompletedTask;

        Assert.Equal(ShippingHubErrorCodes.CodAmountChangedConcurrently, await MaLoiAsync(() => ChayAsync(hang, s => s.VerifyAsync(id, Otp))));

        Assert.Equal((270_000L, (long)CodAdjustmentStatus.Unknown), (await CodAsync(v.ShipmentId), await TrangThaiAsync(id)));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """
            select count(*) from "ShpDiscrepancies" where "ShipmentId" = $1 and "Kind" = 3 and "ExpectedAmount" = 250000 and "ActualAmount" = 270000
            """, v.ShipmentId));
        Assert.Equal(0, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentConfirmed", v.ShipmentId));
    }

    /// <summary>TC-19 (b)(c) + TC-61 (ii): kết quả đã commit trước khi ném; `Unknown` giữ chỗ, `Failed` nhả chỗ (partial UNIQUE thật).</summary>
    [Theory]
    [InlineData(CodProviderOutcome.Unknown, ShippingHubErrorCodes.CodAdjustStateUnknown, CodAdjustmentStatus.Unknown)]
    [InlineData(CodProviderOutcome.PermissionDenied, ShippingHubErrorCodes.CodChangeNotPermitted, CodAdjustmentStatus.Failed)]
    [InlineData(CodProviderOutcome.AmountInvalid, ShippingHubErrorCodes.CodAmountInvalid, CodAdjustmentStatus.Failed)]
    [InlineData(CodProviderOutcome.NotFound, ShippingHubErrorCodes.CodShipmentNotFound, CodAdjustmentStatus.Failed)]
    public async Task TC19_TC61_ket_cuc_hang_da_commit_truoc_khi_nem(CodProviderOutcome outcome, string ma, CodAdjustmentStatus mong)
    {
        var (v, hang, id) = await GieoChoOtpAsync();
        hang.KetQuaDoiCoOtp = _ => new CodProviderChangeResult(outcome);

        Assert.Equal(ma, await MaLoiAsync(() => ChayAsync(hang, s => s.VerifyAsync(id, Otp))));

        Assert.Equal(((long)mong, 250_000L), (await TrangThaiAsync(id), await CodAsync(v.ShipmentId)));
        Assert.Single(hang.LoiGoi, x => x == "doi-co-otp");
        Assert.Equal(mong == CodAdjustmentStatus.Failed ? 1 : 0, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentFailed", v.ShipmentId));
        Assert.Equal(mong == CodAdjustmentStatus.Failed ? 0 : 1, await DemLechAsync(v.ShipmentId));
        Assert.Equal(mong == CodAdjustmentStatus.Failed ? null : ShippingHubErrorCodes.CodAdjustInProgress, await MaLoiAsync(() => ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k2", 300_000m)))));
    }

    /// <summary>CSKH đóng trình duyệt đúng lúc hãng đang nhận OTP ⇒ kết quả vẫn được ghi trọn, guard không kẹt `DangXuLy`.</summary>
    [Fact]
    public async Task Ngat_ket_noi_luc_dang_verify__ket_qua_van_duoc_ghi()
    {
        var (v, hang, id) = await GieoChoOtpAsync();

        await ChayRoiNgatAsync(hang, s => s.VerifyAsync(id, Otp));

        await KiemDaGhiTronAsync(v.ShipmentId, canOtp: false, 300_000);
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """
            select count(*) from "MsgIdempotencyRecords" where "Scope" = 'CodAdjustVerify' and "KeyValue" = $1 and "State" = $2
            """, $"{id}:0", (int)IdempotencyState.HoanThanh));
    }

    /// <summary>TC-10 trên DB thật + TC-24: hết hạn ⇒ `OtpExpired` + 1 ETO, 0 lời gọi đổi; tenant khác không chạm được yêu cầu.</summary>
    [Fact]
    public async Task TC10_TC24_het_han_dong_yeu_cau__tenant_khac_khong_thay()
    {
        var (v, hang, id) = await GieoChoOtpAsync();
        await Assert.ThrowsAnyAsync<Volo.Abp.Domain.Entities.EntityNotFoundException>(() => ChayAsync(hang, s => s.VerifyAsync(id, Otp), tenant: Guid.NewGuid()));

        await W212eGieo.ExecAsync(ha.Nguon, """update "ShpCodAdjustments" set "OtpExpiresAtUtc" = now() - interval '1 second' where "Id" = $1""", id);
        Assert.Equal(ShippingHubErrorCodes.CodOtpInvalidOrExpired, await MaLoiAsync(() => ChayAsync(hang, s => s.VerifyAsync(id, Otp))));

        Assert.Equal((long)CodAdjustmentStatus.OtpExpired, await TrangThaiAsync(id));
        Assert.Equal(1, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentFailed", v.ShipmentId));
        Assert.Equal(["otp"], hang.LoiGoi);
    }
}

/// <summary>`SHP-003` lát `W28-2c` — route `verify` qua HTTP thật.</summary>
public partial class ShippingHubCodHttpTests
{
    /// <summary>TC-05 qua HTTP: OTP không vào `AbpAuditLogs`/`AbpAuditLogActions` (kể cả khi bị từ chối), không có trong thân trả lời.</summary>
    [Fact]
    public async Task TC05_audit_that_khong_chua_OTP()
    {
        var otp = "OTP" + Guid.NewGuid().ToString("N")[..12];
        var id = await GieoYeuCauAsync(await VanDonGhnAsync(), CodAdjustmentStatus.OtpSent);

        var kq = await DocAsync(ha.Admin.PostAsJsonAsync($"{V1}/cod-adjustments/{id}/verify", new { otp }));
        Assert.Equal((HttpStatusCode.BadRequest, ShippingHubErrorCodes.CarrierNotConfigured), (kq.Status, kq.Code));
        Assert.DoesNotContain(otp, kq.Body.ToString(), StringComparison.Ordinal);

        var url = $"%/cod-adjustments/{id}/verify%";
        var han = DateTime.UtcNow.AddSeconds(15); // audit ghi sau khi trả lời
        while (await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "AbpAuditLogs" where "Url" like $1""", url) == 0 && DateTime.UtcNow < han)
            await Task.Delay(300);

        var thamSo = await W212eDb.ChuoiAsync(ha.Nguon, """
            select a."Parameters" from "AbpAuditLogActions" a join "AbpAuditLogs" l on l."Id" = a."AuditLogId" where l."Url" like $1 and a."MethodName" = 'VerifyAdjustmentAsync' limit 1
            """, url) ?? "";
        Assert.Contains("\"input\"", thamSo, StringComparison.Ordinal); // đối chứng dương: audit THẬT có ghi tham số mang DTO, nên phép quét dưới không rỗng
        var audit = await W212eDb.ChuoiAsync(ha.Nguon, """
            select coalesce(string_agg(to_jsonb(l)::text || ' ' || to_jsonb(a)::text, ' | '), '') from "AbpAuditLogActions" a join "AbpAuditLogs" l on l."Id" = a."AuditLogId" where l."Url" like $1
            """, url) ?? "";
        Assert.Contains(nameof(IShipmentCodAppService.VerifyAdjustmentAsync), audit, StringComparison.Ordinal); // đối chứng dương
        Assert.DoesNotContain(otp, audit, StringComparison.Ordinal);
    }

    /// <summary>Thiếu/rỗng/quá dài `otp` ⇒ `400` ở bước đọc đầu vào, không đi tới hãng; thông báo lỗi không lặp lại giá trị đã gửi.</summary>
    [Fact]
    public async Task Verify_thieu_hoac_qua_dai_otp_thi_400_validation()
    {
        var id = await GieoYeuCauAsync(await VanDonGhnAsync(), CodAdjustmentStatus.OtpSent);
        var dai = new string('9', 33);
        foreach (var than in new object[] { new { }, new { otp = "" }, new { otp = "   " }, new { otp = dai }, new { otp = 739154 } })
        {
            var kq = await DocAsync(ha.Admin.PostAsJsonAsync($"{V1}/cod-adjustments/{id}/verify", than));
            Assert.True(kq.Status == HttpStatusCode.BadRequest && kq.Code != ShippingHubErrorCodes.CarrierNotConfigured, $"{than} ⇒ HTTP {(int)kq.Status} {kq.Body}");
            Assert.DoesNotContain(dai, kq.Body.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain("739154", kq.Body.ToString(), StringComparison.Ordinal);
        }

        Assert.Equal((long)CodAdjustmentStatus.OtpSent, await W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpCodAdjustments" where "Id" = $1""", id));
    }

    /// <summary>TC-68: duyệt/từ chối yêu cầu đang `OtpSent` ⇒ `409` mang `0305`; thiếu quyền `.Approve` trên yêu cầu chờ duyệt ⇒ `403`, không mang `0305`; 0 dòng đổi ở cả hai.</summary>
    [Fact]
    public async Task TC68_0305_ra_409__thieu_quyen_ra_403()
    {
        var dangOtp = await GieoYeuCauAsync(await VanDonGhnAsync(), CodAdjustmentStatus.OtpSent);
        var choDuyet = await GieoYeuCauAsync(await VanDonGhnAsync(), CodAdjustmentStatus.PendingApproval);
        using var chiAdjust = await ha.NguoiDungAsync(Adjust);

        foreach (var viec in new[] { "approve", "reject" })
        {
            var a = await DocAsync(ha.Admin.PostAsJsonAsync($"{V1}/cod-adjustments/{dangOtp}/{viec}", new { reason = "Khong dong y doi tien" }));
            Assert.Equal((HttpStatusCode.Conflict, ShippingHubErrorCodes.CodAdjustNotPendingApproval), (a.Status, a.Code));
            var b = await DocAsync(chiAdjust.PostAsJsonAsync($"{V1}/cod-adjustments/{choDuyet}/{viec}", new { reason = "Khong dong y doi tien" }));
            Assert.Equal(HttpStatusCode.Forbidden, b.Status);
            Assert.NotEqual(ShippingHubErrorCodes.CodAdjustNotPendingApproval, b.Code);
        }

        Assert.Equal((long)CodAdjustmentStatus.OtpSent, await W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpCodAdjustments" where "Id" = $1""", dangOtp));
        Assert.Equal((long)CodAdjustmentStatus.PendingApproval, await W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpCodAdjustments" where "Id" = $1""", choDuyet));
    }
}
