using System.Text.RegularExpressions;
using eCommerce.Kernel.Events;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Events;
using eCommerce.ShippingHub.Shipments;
using Volo.Abp;
using Volo.Abp.Data;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-003` lát `W28-2d1` — cửa tạo dòng `ShpCodRecords` (`D-629`), hai handler sự kiện vận đơn, `CodCollectedEto`, và ghi kết quả lỗi sau khi hãng đã trả lời (`D-637` (2)).
/// UoW ở đây là giả (không rollback) ⇒ hook phải tự trả lại trạng thái cũ; `23505`, `xmin` và rollback thật đo ở `ShippingHubCodRecordHostTests`.
/// </summary>
public partial class ShippingHubCodAdjusterTests
{
    private static ShipmentCreatedEto EtoTao(Shipment s) => new() { TenantId = s.TenantId, ShipmentId = s.Id, OrderId = s.OrderId, ProviderCode = s.ProviderCode, CodAmount = 999_000m, CodCurrency = "USD" };

    private static ShipmentDeliveredEto EtoDaGiao(Shipment s) => new() { TenantId = s.TenantId, ShipmentId = s.Id, OrderId = s.OrderId, ProviderCode = s.ProviderCode, CorrelationId = "corr-giao" };

    private static Exception TrungDong(string sqlState = "23505", string index = ShippingHubConsts.IndexNames.UxCodRecordShipment)
        => new InvalidOperationException("boc", new FakePgException(sqlState, index));

    // ═════════════════════════ ShipmentCreatedEto → dòng COD (TC-60) ═════════════════════════

    /// <summary>TC-60 (a): giao 2 lần ⇒ 1 dòng; số/loại tiền lấy từ vận đơn, không từ sự kiện. Bản ghi chống trùng mất ⇒ vẫn 1 dòng.</summary>
    [Fact]
    public async Task TC60_a_ShipmentCreated_2_lan__1_dong_Pending_theo_so_cua_van_don()
    {
        var r = new Rig();

        await r.HandlerTao.HandleEventAsync(EtoTao(r.VanDon));
        await r.HandlerTao.HandleEventAsync(EtoTao(r.VanDon));
        r.Guard = new IdempotencyGuard(new InMemoryIdempotencyStore(), r.Lock, r.Clock);
        await r.HandlerTao.HandleEventAsync(EtoTao(r.VanDon));

        var dong = Assert.Single(r.CodRecords.TatCa);
        Assert.Equal((r.VanDon.Id, r.VanDon.OrderId, 300_000m, "VND", ShipmentCodRecordStatus.Pending), (dong.ShipmentId, dong.OrderId, dong.Amount, dong.Currency, dong.Status));
        Assert.Equal(1, r.CodRecords.SoLanChen);
        Assert.NotEmpty(r.Uow.RequiresNew);
        Assert.All(r.Uow.RequiresNew, Assert.True);
        Assert.Empty(r.Bus.Published);
    }

    [Fact]
    public async Task TC60_khoa_chong_trung_va_tenant_theo_su_kien()
    {
        var r = new Rig();
        var guard = new GuardGhi(r.Guard);
        r.Guard = guard;
        var tenant = Guid.NewGuid();
        var eto = EtoTao(r.VanDon);
        await r.HandlerTao.HandleEventAsync(eto);
        eto.TenantId = tenant;
        await r.HandlerTao.HandleEventAsync(eto);

        Assert.StartsWith($"CodRecordCreate:host:{r.VanDon.Id} ", guard.Nhan[0], StringComparison.Ordinal);
        Assert.StartsWith($"CodRecordCreate:{tenant}:{r.VanDon.Id} ", guard.Nhan[1], StringComparison.Ordinal);
        Assert.Equal([null, null, null, tenant], r.Tenant.LichSuChange); // mỗi lần: guard ở host, phần ghi ở tenant của sự kiện
        Assert.Null(r.Tenant.Id); // đã trả lại
    }

    [Theory]
    [InlineData(ShipmentStatus.Cancelled, ShipmentCodRecordStatus.Cancelled)]
    [InlineData(ShipmentStatus.Returned, ShipmentCodRecordStatus.Cancelled)]
    [InlineData(ShipmentStatus.Delivered, ShipmentCodRecordStatus.Pending)]
    public async Task TC60_trang_thai_dong_theo_van_don_luc_su_kien_toi_muon(ShipmentStatus vanDon, ShipmentCodRecordStatus mong)
    {
        var r = new Rig();
        Dat(r.VanDon, nameof(Shipment.Status), vanDon);
        await r.HandlerTao.HandleEventAsync(EtoTao(r.VanDon));
        Assert.Equal(mong, r.CodRecords.TatCa.Single().Status);
    }

    /// <summary>Không thấy vận đơn ⇒ NÉM `0301` (inbox thử lại), và lần thử lại sau khi vận đơn có thì ghi được — guard không khoá chết.</summary>
    [Fact]
    public async Task Khong_thay_van_don_thi_nem_0301__thu_lai_thi_duoc()
    {
        var r = new Rig();
        var sau = r.ThemVanDon(120_000m, "TRK-SAU");
        var eto = EtoTao(sau);
        eto.ShipmentId = Guid.NewGuid();
        await NemMa(Ma0301, () => r.HandlerTao.HandleEventAsync(eto));
        Assert.Empty(r.CodRecords.TatCa);

        Dat(sau, nameof(Shipment.Id), eto.ShipmentId);
        r.Shipments.Them(sau);
        await r.HandlerTao.HandleEventAsync(eto);
        Assert.Equal(120_000m, r.CodRecords.TatCa.Single().Amount);
    }

    [Fact]
    public async Task Guard_dang_xu_ly_thi_nem_de_inbox_thu_lai()
    {
        var r = new Rig { Guard = new ShpGuardQa { Outcome = new IdempotencyOutcome(IdempotencyOutcomeKind.DangXuLy, ErrorCode: "eCommerce:Messaging:0002") } };
        await NemMa("eCommerce:Messaging:0002", () => r.HandlerTao.HandleEventAsync(EtoTao(r.VanDon)));
        Assert.Empty(r.CodRecords.TatCa);
    }

    /// <summary>Thua đua chèn (`23505` đúng tên) ⇒ chạy lại ở UoW mới, thấy dòng của luồng kia, không lỗi.</summary>
    [Fact]
    public async Task Trung_dong_COD_theo_ten_thi_coi_nhu_da_co()
    {
        var r = new Rig();
        r.CodRecordsMoc.TruocChen = d =>
        {
            r.CodRecords.Them(new ShipmentCodRecord(Guid.NewGuid(), r.VanDon));
            throw TrungDong();
        };

        await r.HandlerTao.HandleEventAsync(EtoTao(r.VanDon));

        Assert.Single(r.CodRecords.TatCa);
        Assert.Equal(0, r.CodRecords.SoLanChen);
        Assert.Equal(2, r.Uow.RequiresNew.Count); // D-646: mỗi lượt một UoW bao cả guard — lượt chèn hỏng + lượt chạy lại
        Assert.Equal(0, r.Uow.TransactionDangMo);
    }

    private sealed class GuardDoUow(IIdempotencyGuard trong, Func<(int Uow, int Transaction)> do_) : IIdempotencyGuard
    {
        public List<(int Uow, int Transaction)> LucVao { get; } = [];

        public Task<IdempotencyOutcome> ThucThiAsync(IdempotencyKey key, string? payloadJson, Func<CancellationToken, Task<string?>> xuLy, CancellationToken cancellationToken = default)
        {
            LucVao.Add(do_());
            return trong.ThucThiAsync(key, payloadJson, xuLy, cancellationToken);
        }
    }

    /// <summary>`D-646` (1): guard được gọi VÀ dòng được chèn bên trong CÙNG một UoW có transaction, không mở UoW thứ hai.</summary>
    [Fact]
    public async Task D646_guard_va_dong_COD_trong_mot_UoW_co_transaction()
    {
        var r = new Rig();
        var guard = new GuardDoUow(r.Guard, () => (r.Uow.RequiresNew.Count, r.Uow.TransactionDangMo));
        r.Guard = guard;
        var lucChen = (Uow: 0, Transaction: 0);
        r.CodRecordsMoc.TruocChen = _ => lucChen = (r.Uow.RequiresNew.Count, r.Uow.TransactionDangMo);

        await r.HandlerTao.HandleEventAsync(EtoTao(r.VanDon));

        Assert.Equal((1, 1), Assert.Single(guard.LucVao));
        Assert.Equal((1, 1), lucChen);
        Assert.Single(r.Uow.RequiresNew);
        Assert.Equal(0, r.Uow.TransactionDangMo);
    }

    [Theory]
    [InlineData("23505", "UX_ShpCodAdjustments_TenantId_ShipmentId_Open")]
    [InlineData("23514", "UX_ShpCodRecords_TenantId_ShipmentId")]
    public async Task Loi_DB_khac_khi_chen_dong_COD_khong_bi_nuot(string sqlState, string ten)
    {
        var r = new Rig();
        var lan = 0;
        r.CodRecordsMoc.TruocChen = _ =>
        {
            lan++;
            throw TrungDong(sqlState, ten);
        };
        await Assert.ThrowsAsync<InvalidOperationException>(() => r.HandlerTao.HandleEventAsync(EtoTao(r.VanDon)));
        Assert.Equal(1, lan);
    }

    /// <summary>`D-629` (2): chỉ MỘT nơi trong code sản phẩm dựng dòng `ShpCodRecords` mới.</summary>
    [Fact]
    public void D629_chi_mot_cua_chen_ShpCodRecords()
    {
        var goc = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(goc, "eCommerce.slnx")))
            goc = Directory.GetParent(goc)!.FullName;
        var tep = new[] { "modules", "src", "shared" }
            .SelectMany(d => Directory.EnumerateFiles(Path.Combine(goc, d), "*.cs", SearchOption.AllDirectories))
            .Where(f => !Regex.IsMatch(f, @"[\\/](obj|bin|Migrations)[\\/]"))
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"new\s+ShipmentCodRecord\s*\(|_codRecords\s*\.\s*Insert"))
            .Select(Path.GetFileName);
        Assert.Equal(["ShipmentCodRecordProvisioner.cs"], tep);
    }

    // ═════════════════════════ Confirmed khi chưa có dòng (TC-60 (c)) ═════════════════════════

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC60_c_Confirmed_khi_chua_co_dong__tao_dong_Pending_mang_so_moi(bool otp)
    {
        var r = new Rig(otp: otp);
        r.Client.DocLai = CodProviderSnapshot.Read(250_000, "VND");

        var dto = await r.YeuCau(250_000m);
        if (otp)
            dto = await r.Sut.VerifyAsync(dto.Id, Otp);

        Assert.Equal(CodAdjustmentStatus.Confirmed, dto.Status);
        var dong = Assert.Single(r.CodRecords.TatCa);
        Assert.Equal((250_000m, ShipmentCodRecordStatus.Pending, r.VanDon.Id), (dong.Amount, dong.Status, dong.ShipmentId));
        Assert.Empty(r.Discrepancies.TatCa);
    }

    /// <summary>Vận đơn đã huỷ trong lúc hãng áp số mới, chưa có dòng ⇒ dòng `Cancelled` mang đúng số mới, KHÔNG báo lệch tiền giả.</summary>
    [Fact]
    public async Task Confirmed_khi_van_don_vua_huy_va_chua_co_dong__khong_lech_gia()
    {
        var r = new Rig(otp: false);
        r.Client.DocLai = CodProviderSnapshot.Read(250_000, "VND");
        r.Client.TruocLoiGoi = _ => Dat(r.VanDon, nameof(Shipment.Status), ShipmentStatus.Cancelled);

        Assert.Equal(CodAdjustmentStatus.Confirmed, (await r.YeuCau(250_000m)).Status);

        Assert.Equal((250_000m, ShipmentCodRecordStatus.Cancelled), (r.CodRecords.TatCa.Single().Amount, r.CodRecords.TatCa.Single().Status));
        Assert.Empty(r.Discrepancies.TatCa);
    }

    // ═════════════════════════ ShipmentDeliveredEto → Collected (TC-21, TC-63) ═════════════════════════

    private static readonly DateTime LucKhop = T0.AddHours(-2);

    private static ShipmentCodRecord ThemDongDaKhop(Rig r, out Guid lineId)
    {
        var dong = new ShipmentCodRecord(Guid.NewGuid(), r.VanDon);
        lineId = Guid.NewGuid();
        Assert.False(dong.GhiNhanDongDoiSoatKhop(lineId, LucKhop, 300_000, 300_000, "VND", r.VanDon));
        r.CodRecords.Them(dong);
        return dong;
    }

    private static void XacNhanDaGiao(Rig r)
    {
        Dat(r.VanDon, nameof(Shipment.Status), ShipmentStatus.Delivered);
        Dat(r.VanDon, nameof(Shipment.ConfirmedAtUtc), T0.AddMinutes(-5));
    }

    /// <summary>TC-63 (a): dòng khớp trước, vận đơn xác nhận sau ⇒ `Collected`, đúng 1 `CodCollectedEto` qua outbox trong UoW; sự kiện tới lại ⇒ không phát lần hai.</summary>
    [Fact]
    public async Task TC63_a_ShipmentDelivered_dong_da_khop__Collected_va_dung_1_CodCollectedEto()
    {
        var r = new Rig();
        var dong = ThemDongDaKhop(r, out var lineId);
        XacNhanDaGiao(r);

        await r.HandlerDaGiao.HandleEventAsync(EtoDaGiao(r.VanDon));
        await r.HandlerDaGiao.HandleEventAsync(EtoDaGiao(r.VanDon));

        Assert.Equal((ShipmentCodRecordStatus.Collected, (DateTime?)LucKhop, (Guid?)lineId), (dong.Status, dong.CollectedAtUtc, dong.ReconLineId));
        Assert.Equal(1, r.CodRecords.SoLanSua);
        var p = Assert.Single(r.Bus.Published);
        Assert.True(p.OnUow && p.Outbox);
        var eto = Assert.IsType<CodCollectedEto>(p.Data);
        Assert.Equal((r.VanDon.Id, r.VanDon.OrderId, 300_000m, "VND", LucKhop), (eto.ShipmentId, eto.OrderId, eto.Amount, eto.Currency, eto.CollectedAtUtc));
        Assert.Equal((Rig.Hang, "corr-giao", T0, (Guid?)null), (eto.ProviderCode, eto.CorrelationId, eto.OccurredOn, eto.TenantId));
        Assert.NotEqual(Guid.Empty, eto.EventId);
        Assert.Equal([true, true], r.Uow.RequiresNew);
    }

    /// <summary>TC-21 (a)(b), TC-63 (f)(h): chưa có bằng chứng đối soát / vận đơn chưa xác nhận trong DB / chưa có dòng ⇒ 0 ghi, 0 sự kiện, không lỗi — dù sự kiện nói đã giao.</summary>
    [Theory]
    [InlineData("chua-khop")]
    [InlineData("doi-cod-sau-khi-khop")]
    [InlineData("van-don-chua-xac-nhan")]
    [InlineData("chua-co-dong")]
    [InlineData("dong-da-huy")]
    public async Task TC21_TC63_chua_du_dieu_kien_thi_khong_Collected(string ca)
    {
        var r = new Rig();
        if (ca == "chua-khop")
            r.CodRecords.Them(new ShipmentCodRecord(Guid.NewGuid(), r.VanDon));
        else if (ca != "chua-co-dong")
            ThemDongDaKhop(r, out _);
        if (ca == "doi-cod-sau-khi-khop")
            Assert.True(r.CodRecords.TatCa.Single().CapNhatAmountKhiDoiCod(250_000m));
        if (ca == "dong-da-huy")
            Dat(r.CodRecords.TatCa.Single(), nameof(ShipmentCodRecord.Status), ShipmentCodRecordStatus.Cancelled);
        if (ca != "van-don-chua-xac-nhan")
            XacNhanDaGiao(r);

        await r.HandlerDaGiao.HandleEventAsync(EtoDaGiao(r.VanDon));

        Assert.DoesNotContain(r.CodRecords.TatCa, d => d.Status == ShipmentCodRecordStatus.Collected);
        Assert.Equal((0, 0), (r.CodRecords.SoLanSua, r.CodRecords.SoLanChen));
        Assert.Empty(r.Bus.Published);
    }

    [Fact]
    public async Task ShipmentDelivered_gap_xung_dot_xmin_thi_nem__0_ETO()
    {
        var r = new Rig();
        ThemDongDaKhop(r, out _);
        XacNhanDaGiao(r);
        r.CodRecordsMoc.TruocSua = _ => throw new AbpDbConcurrencyException("xmin");

        await Assert.ThrowsAsync<AbpDbConcurrencyException>(() => r.HandlerDaGiao.HandleEventAsync(EtoDaGiao(r.VanDon)));

        Assert.Empty(r.Bus.Published);
    }

    /// <summary>`D-628` (2): `CodCollectedEto` là thông báo; mọi trường có cột nguồn ghi cùng transaction trừ ba trường bao đích danh.</summary>
    [Fact]
    public void D628_CodCollectedEto_la_thong_bao_va_moi_truong_co_cot_nguon()
    {
        Assert.True(typeof(INotificationEvent).IsAssignableFrom(typeof(CodCollectedEto)));
        string[] bao = [nameof(CodCollectedEto.EventId), nameof(CodCollectedEto.OccurredOn), nameof(CodCollectedEto.CorrelationId)];
        var cot = typeof(ShipmentCodRecord).GetProperties().Select(p => p.Name).Append(nameof(Shipment.ProviderCode)).ToHashSet();
        Assert.All(typeof(CodCollectedEto).GetProperties().Select(p => p.Name).Except(bao), n => Assert.Contains(n, cot));
        Assert.DoesNotContain(nameof(CodCollectedEto.CorrelationId), cot); // còn là ngoại lệ thật
    }

    [Fact]
    public void CodCollectedEto_khong_dung_duoc_tu_dong_chua_Collected()
    {
        var r = new Rig();
        Assert.Throws<InvalidOperationException>(() => CodEtoFactory.Collected(new ShipmentCodRecord(Guid.NewGuid(), r.VanDon), r.VanDon, Guid.NewGuid(), T0, null));
    }

    // ═════════════════════════ D-637 (2): ghi kết quả lỗi sau khi hãng đã trả lời ═════════════════════════

    /// <summary>
    /// `soLan` lần ghi `ShpCodAdjustments` đầu tiên SAU khi hãng đã nhận lệnh đổi ném lỗi DB mang OTP trong thông điệp. Trả lại trạng thái trước lần ghi như rollback thật, trừ khi <paramref name="daCommit"/>.
    /// </summary>
    private static Exception GhiKetQuaLoi(Rig r, int soLan, bool daCommit = false)
    {
        var goc = new InvalidOperationException($"loi ghi {Otp}", new FakePgException("57P01", null));
        r.AdjustmentsMoc.TruocSua = a =>
        {
            if (soLan == 0 || !r.Client.LoiGoi.Any(x => x.StartsWith("doi", StringComparison.Ordinal)))
                return;
            var lanDau = r.Client.LoiGoi.Contains("doc") && a.Status == CodAdjustmentStatus.Confirmed;
            soLan--;
            if (!daCommit)
            {
                Dat(a, nameof(a.Status), a.RequiresOtp ? CodAdjustmentStatus.OtpSent : CodAdjustmentStatus.Requested);
                Dat(a, nameof(a.ConfirmedAtUtc), null);
                Dat(a, nameof(a.FailureCode), null);
                Dat(a, nameof(a.FailureReason), null);
                Dat(r.VanDon, nameof(Shipment.CodAmount), 300_000m);
                r.Bus.Published.RemoveAll(p => p.Type != typeof(CodAdjustmentRequestedEto));
            }

            throw lanDau ? goc : new TimeoutException($"lan hai {Otp}");
        };
        return goc;
    }

    private static async Task<Exception?> DoiCod(Rig r, bool otp)
    {
        r.Client.DocLai = CodProviderSnapshot.Read(350_000, "VND");
        return await Record.ExceptionAsync(async () =>
        {
            var dto = await r.YeuCau(350_000m);
            if (otp)
                await r.Sut.VerifyAsync(dto.Id, Otp);
        });
    }

    private static void KhongLoOtp(Rig r) => Assert.DoesNotContain(r.Log.Lines.Concat(r.LogStep.Lines), l => l.Contains(Otp, StringComparison.Ordinal));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task D637_2_ghi_ket_qua_loi_mot_lan__Unknown_1_CodAdjustUnknown_0309_1_loi_goi_hang(bool otp)
    {
        var r = new Rig(otp: otp);
        GhiKetQuaLoi(r, soLan: 1);

        Assert.Equal(Ma0309, Assert.IsType<BusinessException>(await DoiCod(r, otp)).Code);

        var a = Assert.Single(r.Adjustments.TatCa);
        Assert.Equal((CodAdjustmentStatus.Unknown, Ma0309), (a.Status, a.FailureCode));
        Assert.Equal(ShipmentDiscrepancyKind.CodAdjustUnknown, Assert.Single(r.Discrepancies.TatCa).Kind);
        Assert.Single(r.Eto<ShipmentDiscrepancyFoundEto>());
        Assert.Empty(r.Eto<CodAdjustmentConfirmedEto>());
        Assert.Equal(1, r.Client.LoiGoi.Count(x => x.StartsWith("doi", StringComparison.Ordinal)));
        Assert.Equal(300_000m, r.VanDon.CodAmount);
        Assert.DoesNotContain(Otp, a.FailureReason!, StringComparison.Ordinal);
        Assert.Contains(r.LogStep.Lines, l => l.Contains(a.Id.ToString(), StringComparison.Ordinal) && l.Contains(nameof(FakePgException), StringComparison.Ordinal)); // còn dấu nguyên nhân gốc
        KhongLoOtp(r);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task D637_2_ghi_loi_hai_lan__nem_loi_goc__log_co_AdjustmentId_0_OTP(bool otp)
    {
        var r = new Rig(otp: otp);
        var goc = GhiKetQuaLoi(r, soLan: 2);
        r.Client.KetQuaDoi = new CodProviderChangeResult(CodProviderOutcome.Success, $"da nhan {Otp}");

        Assert.Same(goc, await DoiCod(r, otp));

        var a = Assert.Single(r.Adjustments.TatCa);
        Assert.Equal(otp ? CodAdjustmentStatus.OtpSent : CodAdjustmentStatus.Requested, a.Status);
        Assert.Equal(1, r.Client.LoiGoi.Count(x => x.StartsWith("doi", StringComparison.Ordinal)));
        Assert.Contains(r.LogStep.Lines, l => l.Contains("không ghi được Unknown", StringComparison.Ordinal) && l.Contains(a.Id.ToString(), StringComparison.Ordinal));
        KhongLoOtp(r);
    }

    /// <summary>Nhập sai OTP rồi nhập đúng: yêu cầu đang đi từ `OtpFailed`; ghi `Confirmed` lỗi vẫn phải ra `Unknown`, không kẹt ở trạng thái nhập lại được (hãng đã áp số mới).</summary>
    [Fact]
    public async Task D637_2_nhap_lai_OTP_dung_ma_ghi_loi__Unknown_khong_ket_OtpFailed()
    {
        var r = new Rig();
        r.Client.DocLai = CodProviderSnapshot.Read(350_000, "VND");
        var dto = await r.YeuCau(350_000m);
        r.Client.KetQuaDoi = new CodProviderChangeResult(CodProviderOutcome.OtpInvalid);
        await NemMa("eCommerce:Shipping:0303", () => r.Sut.VerifyAsync(dto.Id, "000000"));
        Assert.Equal(CodAdjustmentStatus.OtpFailed, r.Adjustments.TatCa.Single().Status);

        r.Client.KetQuaDoi = new CodProviderChangeResult(CodProviderOutcome.Success);
        r.Client.LoiGoi.Clear(); // hook chỉ được bắn SAU lời gọi đổi của lần nhập này, không phải ở lần ghi mở lượt OTP
        GhiKetQuaLoi(r, soLan: 1);
        await NemMa(Ma0309, () => r.Sut.VerifyAsync(dto.Id, Otp));

        Assert.Equal(CodAdjustmentStatus.Unknown, r.Adjustments.TatCa.Single().Status);
        Assert.Equal(ShipmentDiscrepancyKind.CodAdjustUnknown, Assert.Single(r.Discrepancies.TatCa).Kind);
        KhongLoOtp(r);
    }

    /// <summary>Lỗi báo về SAU khi commit thật ra đã xong ⇒ giữ `Confirmed`, 0 lệch giả, ném lỗi gốc.</summary>
    [Fact]
    public async Task D637_2_commit_that_ra_da_xong__khong_ghi_de_Unknown()
    {
        var r = new Rig();
        var goc = GhiKetQuaLoi(r, soLan: 1, daCommit: true);

        Assert.Same(goc, await DoiCod(r, otp: true));

        Assert.Equal(CodAdjustmentStatus.Confirmed, r.Adjustments.TatCa.Single().Status);
        Assert.Empty(r.Discrepancies.TatCa);
    }

    /// <summary>Cũng phủ nhánh hãng TỪ CHỐI (không qua đọc lại): ghi `Failed` lỗi ⇒ `Unknown`, không kẹt `Requested`.</summary>
    [Fact]
    public async Task D637_2_ghi_Failed_loi_thi_Unknown_0309()
    {
        var r = new Rig(otp: false);
        GhiKetQuaLoi(r, soLan: 1);
        r.Client.KetQuaDoi = new CodProviderChangeResult(CodProviderOutcome.PermissionDenied);

        Assert.Equal(Ma0309, Assert.IsType<BusinessException>(await DoiCod(r, otp: false)).Code);

        Assert.Equal(CodAdjustmentStatus.Unknown, r.Adjustments.TatCa.Single().Status);
        Assert.Empty(r.Eto<CodAdjustmentFailedEto>());
        Assert.Equal(["doi"], r.Client.LoiGoi);
    }

    /// <summary>
    /// `D-645`: xung đột `xmin` cả lần xác nhận lẫn lần ghi `Unknown` ⇒ đúng hai lần thử ghi, ném `0309` GỐC (còn `reason`), hãng không bị gọi lại.
    /// UoW giả không rollback nên trạng thái giữ nguyên và "0 dòng lệch" đo ở `D645_xung_dot_xmin_hai_lan__0_dong_lech` (PostgreSQL).
    /// </summary>
    [Fact]
    public async Task D637_2_xung_dot_xmin_hai_lan__nem_0309_goc_sau_hai_lan_thu_ghi()
    {
        var r = new Rig(otp: false);
        var lan = 0;
        r.AdjustmentsMoc.TruocSua = a =>
        {
            lan++;
            Dat(a, nameof(a.Status), CodAdjustmentStatus.Requested); // rollback giả
            throw new AbpDbConcurrencyException("xmin");
        };

        var ex = Assert.IsType<BusinessException>(await DoiCod(r, otp: false));

        Assert.Equal((Ma0309, "ConcurrencyConflict"), (ex.Code, ex.Data["reason"]));
        Assert.Equal(2, lan);
        Assert.Equal(["doi", "doc"], r.Client.LoiGoi);
    }

    /// <summary>
    /// `D-645` (review A #1): dòng xung đột là `ShpCodRecords`, không phải yêu cầu ⇒ `Unknown` + đúng 1 `CodAdjustUnknown`, `0309`, một lời gọi đổi; nhập OTP lại không gọi hãng;
    /// đối soát sau đó ⇒ `Confirmed` với số mới.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task D645_xung_dot_xmin_dong_ShpCodRecords__Unknown_roi_doi_soat_Confirmed(bool otp)
    {
        var r = new Rig(otp: otp);
        r.CodRecords.Them(new ShipmentCodRecord(Guid.NewGuid(), r.VanDon));
        var lan = 0;
        r.CodRecordsMoc.TruocSua = dong =>
        {
            if (lan++ > 0)
                return;
            // UoW giả không rollback: trả lại mọi thứ lần xác nhận đã đổi, như DB thật.
            var yeuCau = r.Adjustments.TatCa.Single();
            Dat(yeuCau, nameof(yeuCau.Status), otp ? CodAdjustmentStatus.OtpSent : CodAdjustmentStatus.Requested);
            Dat(yeuCau, nameof(yeuCau.ConfirmedAtUtc), null);
            Dat(r.VanDon, nameof(Shipment.CodAmount), 300_000m);
            Dat(r.VanDon, nameof(Shipment.CodLastConfirmedAtUtc), null);
            Dat(dong, nameof(ShipmentCodRecord.Amount), 300_000m);
            throw new AbpDbConcurrencyException("xmin");
        };

        var ex = Assert.IsType<BusinessException>(await DoiCod(r, otp));

        Assert.Equal(Ma0309, ex.Code);
        var a = Assert.Single(r.Adjustments.TatCa);
        Assert.Equal((CodAdjustmentStatus.Unknown, Ma0309), (a.Status, a.FailureCode));
        Assert.Equal(ShipmentDiscrepancyKind.CodAdjustUnknown, Assert.Single(r.Discrepancies.TatCa).Kind);
        Assert.Single(r.Eto<ShipmentDiscrepancyFoundEto>());
        Assert.Equal(1, r.Client.LoiGoi.Count(x => x.StartsWith("doi", StringComparison.Ordinal)));
        Assert.Equal(300_000m, r.VanDon.CodAmount);

        if (otp)
        {
            await Assert.ThrowsAsync<BusinessException>(() => r.Sut.VerifyAsync(a.Id, Otp));
            Assert.Equal(1, r.Client.LoiGoi.Count(x => x.StartsWith("doi", StringComparison.Ordinal)));
        }

        await r.DoiSoat.ReconcileAsync(r.VanDon.Id);

        Assert.Equal(CodAdjustmentStatus.Confirmed, a.Status);
        Assert.Equal(350_000m, r.VanDon.CodAmount);
        Assert.Equal(350_000m, r.CodRecords.TatCa.Single().Amount);
        Assert.Equal(1, r.Client.LoiGoi.Count(x => x.StartsWith("doi", StringComparison.Ordinal)));
        KhongLoOtp(r);
    }
}
