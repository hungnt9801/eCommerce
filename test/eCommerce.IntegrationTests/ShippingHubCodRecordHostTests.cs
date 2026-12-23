using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Events;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Volo.Abp;
using Volo.Abp.DistributedLocking;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SHP-003` lát `W28-2d1` — dòng sổ COD, hai handler sự kiện vận đơn và ghi kết quả lỗi (`D-637` (2)) trên PostgreSQL/Redis/outbox thật; handler lấy từ DI của Host.
/// </summary>
public partial class ShippingHubCodHostTests
{
    private async Task PhatTaoAsync(W212eGieo.VanDon v)
    {
        using var scope = ha.Di.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ShipmentCodRecordCreatedHandler>()
            .HandleEventAsync(new ShipmentCreatedEto { TenantId = v.Tenant, ShipmentId = v.ShipmentId, OrderId = v.OrderId, ProviderCode = v.Prov });
    }

    private async Task PhatDaGiaoAsync(W212eGieo.VanDon v)
    {
        using var scope = ha.Di.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ShipmentCodRecordDeliveredHandler>()
            .HandleEventAsync(new ShipmentDeliveredEto { TenantId = v.Tenant, ShipmentId = v.ShipmentId, OrderId = v.OrderId, ProviderCode = v.Prov, CorrelationId = "corr-qa" });
    }

    /// <summary>Đúng một dòng COD của vận đơn với số tiền, trạng thái và tenant cho trước.</summary>
    private async Task KiemMotDongAsync(W212eGieo.VanDon v, long amount, ShipmentCodRecordStatus status)
    {
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCodRecords" where "ShipmentId" = $1""", v.ShipmentId));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """
            select count(*) from "ShpCodRecords" where "ShipmentId" = $1 and "OrderId" = $2 and "Amount" = $3 and "Currency" = 'VND' and "Status" = $4 and coalesce("TenantId"::text, '') = $5
            """, v.ShipmentId, v.OrderId, (decimal)amount, (int)status, v.Tenant?.ToString() ?? ""));
    }

    private const string ChenDongCodSql = """
        insert into "ShpCodRecords" ("Id","TenantId","ShipmentId","OrderId","Amount","Currency","Status","ReconLineId","ReconMatchedAtUtc")
        values (gen_random_uuid(), $1::uuid, $2, $3, 250000, 'VND', 0, $4::uuid, $5::timestamptz)
        """;

    private Task GieoDongAsync(W212eGieo.VanDon v, Guid? lineId = null)
        => W212eGieo.ExecAsync(ha.Nguon, ChenDongCodSql, v.Tenant, v.ShipmentId, v.OrderId, lineId, lineId is null ? null : DateTime.UtcNow.AddHours(-3));

    /// <summary>Luồng khác giữ một dòng COD CHƯA commit, <paramref name="viec"/> chạy tới chỗ chèn và phải chờ, rồi luồng kia commit ⇒ `23505` thật.</summary>
    private async Task ThuaDuaChenAsync(W212eGieo.VanDon v, Func<Task> viec)
    {
        await using var ketNoi = await ha.Nguon.OpenConnectionAsync();
        await using var tx = await ketNoi.BeginTransactionAsync();
        await using (var cmd = new NpgsqlCommand(ChenDongCodSql, ketNoi, tx))
        {
            foreach (var t in new object?[] { v.Tenant, v.ShipmentId, v.OrderId, null, null })
                cmd.Parameters.AddWithValue(t ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
        }

        var chay = Task.Run(viec);
        var han = DateTime.UtcNow.AddSeconds(20);
        while (await W212eGieo.DemAsync(ha.Nguon, """select count(*) from pg_stat_activity where datname = current_database() and wait_event_type = 'Lock' and query ilike '%INSERT INTO "ShpCodRecords"%'""") == 0)
        {
            Assert.True(DateTime.UtcNow < han && !chay.IsCompleted, "Không dựng được ca đua: luồng đang đo không chờ ở câu chèn ShpCodRecords.");
            await Task.Delay(50);
        }

        await tx.CommitAsync();
        await chay;
    }

    [Fact]
    public void Hai_handler_duoc_dang_ky_voi_bus()
    {
        var handlers = ha.Di.GetRequiredService<IOptions<AbpDistributedEventBusOptions>>().Value.Handlers;
        Assert.Contains(typeof(ShipmentCodRecordCreatedHandler), handlers);
        Assert.Contains(typeof(ShipmentCodRecordDeliveredHandler), handlers);
    }

    /// <summary>TC-60 (a)(e): giao lặp tuần tự và đồng thời, có và không có dòng backfill sẵn ⇒ 1 dòng của đúng tenant, không ném.</summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task TC60_a_e_ShipmentCreated_giao_lap__1_dong(bool coTenant, bool daBackfill)
    {
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created, tenant: coTenant ? Guid.NewGuid() : null);
        if (daBackfill)
            await GieoDongAsync(v);

        await PhatTaoAsync(v);
        await PhatTaoAsync(v);
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Task.Run(() => PhatTaoAsync(v))));

        await KiemMotDongAsync(v, 250_000, ShipmentCodRecordStatus.Pending);
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """
            select count(*) from "MsgIdempotencyRecords" where "Scope" = 'CodRecordCreate' and "KeyValue" = $1 and "State" = $2
            """, $"{v.Tenant?.ToString() ?? "host"}:{v.ShipmentId}", (int)IdempotencyState.HoanThanh));
    }

    /// <summary>
    /// Bên giao sự kiện đang đứng SẴN trong tenant: guard không gán <c>TenantId</c> cho bản ghi nên handler phải chạy guard ở phía host — nếu không, lần giao lại ném `23505` thay vì phát lại
    /// (lỗi ở `IdempotencyGuard`, ngoài lát này). Ca lỗi: vận đơn chưa thấy ⇒ `0301` ở MỌI lần giao, không đổi thành lỗi DB.
    /// </summary>
    [Fact]
    public async Task ShipmentCreated_giao_lai_khi_da_o_trong_tenant__phat_lai_khong_23505()
    {
        var tenant = Guid.NewGuid();
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created, tenant: tenant);
        var chuaCo = v with { ShipmentId = Guid.NewGuid() };
        using var doiTenant = ha.Di.GetRequiredService<ICurrentTenant>().Change(tenant);

        await PhatTaoAsync(v);
        await PhatTaoAsync(v);
        Assert.Equal(ShippingHubErrorCodes.CodShipmentNotFound, await MaLoiAsync(() => PhatTaoAsync(chuaCo)));
        Assert.Equal(ShippingHubErrorCodes.CodShipmentNotFound, await MaLoiAsync(() => PhatTaoAsync(chuaCo)));

        await KiemMotDongAsync(v, 250_000, ShipmentCodRecordStatus.Pending);
    }

    /// <summary>Sự kiện mang tenant khác tenant của vận đơn ⇒ không thấy vận đơn/dòng: 0 ghi, 0 sự kiện (không rò tenant).</summary>
    [Fact]
    public async Task Su_kien_sai_tenant__khong_cham_du_lieu_tenant_khac()
    {
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Delivered, tenant: Guid.NewGuid());
        var sai = v with { Tenant = Guid.NewGuid() };

        Assert.Equal(ShippingHubErrorCodes.CodShipmentNotFound, await MaLoiAsync(() => PhatTaoAsync(sai)));
        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCodRecords" where "ShipmentId" = $1""", v.ShipmentId));

        await GieoDongAsync(v, Guid.NewGuid());
        await PhatDaGiaoAsync(sai);
        await PhatDaGiaoAsync(v with { Tenant = null });

        await KiemMotDongAsync(v, 250_000, ShipmentCodRecordStatus.Pending);
        Assert.Equal(0, await W212eDb.DemOutboxAsync(ha.Nguon, "CodCollected", v.ShipmentId));
    }

    /// <summary>`23505` thật khi handler chèn: coi như đã có, không ném, guard ghi hoàn thành.</summary>
    [Fact]
    public async Task ShipmentCreated_thua_dua_chen__23505_that_coi_nhu_da_co()
    {
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created);
        await ThuaDuaChenAsync(v, () => PhatTaoAsync(v));
        await KiemMotDongAsync(v, 250_000, ShipmentCodRecordStatus.Pending);
        Assert.Equal((int)IdempotencyState.HoanThanh, await W212eGieo.DemAsync(ha.Nguon, """select "State" from "MsgIdempotencyRecords" where "Scope" = 'CodRecordCreate' and "KeyValue" = $1""", $"host:{v.ShipmentId}"));
    }

    /// <summary>Bản ghi guard không chốt được (lỗi ở bước cuối, sau khi dòng COD đã ghi) — khuôn của `SalesCodAdjustmentHostTests`.</summary>
    private sealed class StoreHongKhiChot(IIdempotencyStore trong) : IIdempotencyStore
    {
        public int LanChot { get; private set; }

        public Task<IdempotencyRecord?> TimAsync(IdempotencyKey key, CancellationToken cancellationToken = default) => trong.TimAsync(key, cancellationToken);
        public Task ThemAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) => trong.ThemAsync(record, cancellationToken);
        public Task CapNhatAsync(IdempotencyRecord record, CancellationToken cancellationToken = default)
        {
            LanChot++;
            throw new InvalidOperationException("chốt guard hỏng (giả)");
        }

        public Task<int> XoaHetHanAsync(DateTime nowUtc, int toiDa, CancellationToken cancellationToken = default) => trong.XoaHetHanAsync(nowUtc, toiDa, cancellationToken);
    }

    /// <summary>`D-646`: ghi `HoanThanh` hỏng ⇒ có ném, 0 bản ghi guard, 0 dòng sổ; giao lại bằng store thật ⇒ đúng một dòng, guard `HoanThanh`.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task D646_guard_khong_chot_duoc__khong_de_ban_ghi__giao_lai_duoc(bool coTenant)
    {
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created, tenant: coTenant ? Guid.NewGuid() : null);
        var khoa = $"{v.Tenant?.ToString() ?? "host"}:{v.ShipmentId}";
        const string demGuard = """select count(*) from "MsgIdempotencyRecords" where "Scope" = 'CodRecordCreate' and "KeyValue" = $1""";

        using (var scope = ha.Di.CreateScope())
        {
            var sp = scope.ServiceProvider;
            var store = new StoreHongKhiChot(sp.GetRequiredService<IIdempotencyStore>());
            var handler = new ShipmentCodRecordCreatedHandler(
                sp.GetRequiredService<ShipmentCodRecordProvisioner>(),
                new IdempotencyGuard(store, sp.GetRequiredService<IAbpDistributedLock>(), sp.GetRequiredService<IClock>()),
                sp.GetRequiredService<IUnitOfWorkManager>(),
                sp.GetRequiredService<ICurrentTenant>());
            // Guard hiện có che lỗi gốc bằng lỗi chuyển trạng thái của chính nó ⇒ chỉ khẳng định là CÓ ném, và lỗi giả đã được chạm tới.
            Assert.NotNull(await Record.ExceptionAsync(() => handler.HandleEventAsync(
                new ShipmentCreatedEto { TenantId = v.Tenant, ShipmentId = v.ShipmentId, OrderId = v.OrderId, ProviderCode = v.Prov })));
            Assert.True(store.LanChot >= 1);
        }

        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, demGuard, khoa));
        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCodRecords" where "ShipmentId" = $1""", v.ShipmentId));

        await PhatTaoAsync(v);

        await KiemMotDongAsync(v, 250_000, ShipmentCodRecordStatus.Pending);
        Assert.Equal((int)IdempotencyState.HoanThanh, await W212eGieo.DemAsync(ha.Nguon, """select "State" from "MsgIdempotencyRecords" where "Scope" = 'CodRecordCreate' and "KeyValue" = $1""", khoa));
    }

    /// <summary>
    /// `D-645` trên PostgreSQL: câu UPDATE dòng `ShpCodRecords` chạm 0 hàng (EF báo xung đột đồng thời, như `xmin` đã đổi) sau khi hãng đã trả lời ⇒ cả lần xác nhận bị huỷ,
    /// `Unknown` + đúng 1 `CodAdjustUnknown`, `0309`, 1 lời gọi đổi, COD giữ nguyên.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task D645_xung_dot_dong_ShpCodRecords_that__Unknown(bool canOtp)
    {
        var (v, hang) = await GieoAsync(canOtp);
        await GieoDongAsync(v);
        hang.DocLai = CodProviderSnapshot.Read(300_000, "VND");

        var (loi, lanChan) = await ChayVoiUpdateChamKhongHangAsync("ShpCodRecords", $"""old."ShipmentId" = '{v.ShipmentId}'""", () => ChayAsync(hang, async s =>
        {
            var dto = await s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m));
            return canOtp ? await s.VerifyAsync(dto.Id, Otp) : dto;
        }));

        Assert.Equal(1, lanChan);
        Assert.Equal(ShippingHubErrorCodes.CodAdjustStateUnknown, Assert.IsType<BusinessException>(loi).Code);
        Assert.Equal((int)CodAdjustmentStatus.Unknown, await W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpCodAdjustments" where "ShipmentId" = $1""", v.ShipmentId));
        Assert.Equal(1, await DemLechAsync(v.ShipmentId));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpDiscrepancies" where "ShipmentId" = $1 and "Kind" = $2""", v.ShipmentId, (int)ShipmentDiscrepancyKind.CodAdjustUnknown));
        Assert.Equal(1, hang.LoiGoi.Count(x => x.StartsWith("doi", StringComparison.Ordinal)));
        Assert.Equal(250_000, await CodAsync(v.ShipmentId));
        Assert.Equal(0, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentConfirmed", v.ShipmentId));
    }

    /// <summary>`D-645` (2): xung đột cả lần ghi `Confirmed` lẫn `Unknown` ⇒ đúng hai lần thử ghi, `0309` gốc còn `reason`, rollback thật để lại 0 dòng lệch.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task D645_xung_dot_xmin_hai_lan__0_dong_lech(bool canOtp)
    {
        var (v, hang) = await GieoAsync(canOtp);
        hang.DocLai = CodProviderSnapshot.Read(300_000, "VND");

        var (loi, lanChan) = await ChayVoiUpdateChamKhongHangAsync(
            "ShpCodAdjustments", $"""new."ShipmentId" = '{v.ShipmentId}' and new."Status" in ({(int)CodAdjustmentStatus.Confirmed}, {(int)CodAdjustmentStatus.Unknown})""", () => ChayAsync(hang, async s =>
            {
                var dto = await s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m));
                return canOtp ? await s.VerifyAsync(dto.Id, Otp) : dto;
            }));

        Assert.Equal(2, lanChan);
        var ex = Assert.IsType<BusinessException>(loi);
        Assert.Equal((ShippingHubErrorCodes.CodAdjustStateUnknown, "ConcurrencyConflict"), (ex.Code, ex.Data["reason"]));
        Assert.Equal((int)(canOtp ? CodAdjustmentStatus.OtpSent : CodAdjustmentStatus.Requested),
            await W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpCodAdjustments" where "ShipmentId" = $1""", v.ShipmentId));
        Assert.Equal(0, await DemLechAsync(v.ShipmentId));
        Assert.Equal(250_000, await CodAsync(v.ShipmentId));
        Assert.Equal(1, hang.LoiGoi.Count(x => x.StartsWith("doi", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Trigger trả <c>null</c> ⇒ UPDATE khớp <paramref name="dieuKien"/> chạm 0 hàng ⇒ EF báo xung đột đồng thời. Đếm bằng sequence vì rollback không lùi sequence.
    /// </summary>
    private async Task<(Exception? Loi, long LanChan)> ChayVoiUpdateChamKhongHangAsync(string bang, string dieuKien, Func<Task> viec)
    {
        var ten = "qa_d645_" + Guid.NewGuid().ToString("N");
        await W212eGieo.ExecAsync(ha.Nguon, $"create sequence {ten}_seq");
        try
        {
            await W212eGieo.ExecAsync(ha.Nguon, $"create function {ten}() returns trigger language plpgsql as $f$ begin perform nextval('{ten}_seq'); return null; end $f$");
            await W212eGieo.ExecAsync(ha.Nguon, $"""create trigger {ten} before update on "{bang}" for each row when ({dieuKien}) execute function {ten}()""");
            var loi = await Record.ExceptionAsync(viec);
            return (loi, await W212eGieo.DemAsync(ha.Nguon, $"select case when is_called then last_value else 0 end from {ten}_seq"));
        }
        finally
        {
            await W212eGieo.ExecAsync(ha.Nguon, $"drop function if exists {ten}() cascade");
            await W212eGieo.ExecAsync(ha.Nguon, $"drop sequence if exists {ten}_seq");
        }
    }

    /// <summary>TC-60 (c): `Confirmed` khi chưa có dòng ⇒ dòng `Pending` mang số mới, cùng UoW.</summary>
    [Fact]
    public async Task TC60_c_Confirmed_khi_chua_co_dong__tao_dong_theo_so_moi()
    {
        var b = Guid.NewGuid();
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created, tenant: b);
        var hang = new HangCodGia(v.Prov) { CanOtp = false, DocLai = CodProviderSnapshot.Read(300_000, "VND") };

        Assert.Equal(CodAdjustmentStatus.Confirmed, (await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)), tenant: b)).Status);

        await KiemMotDongAsync(v, 300_000, ShipmentCodRecordStatus.Pending);
        Assert.Equal(300_000, await CodAsync(v.ShipmentId));
        await PhatTaoAsync(v); // sự kiện tạo vận đơn tới muộn
        await KiemMotDongAsync(v, 300_000, ShipmentCodRecordStatus.Pending);
    }

    /// <summary>Handler tạo dòng (số cũ) thắng đua đúng lúc đang xác nhận số mới ⇒ cả UoW xác nhận chạy lại: dòng của luồng kia được đổi sang số mới, 1 ETO, 0 lệch, hãng không bị gọi lại.</summary>
    [Fact]
    public async Task Confirmed_thua_dua_chen_dong__van_Confirmed_dong_theo_so_moi()
    {
        var (v, hang) = await GieoAsync(canOtp: false);
        hang.DocLai = CodProviderSnapshot.Read(300_000, "VND");

        await ThuaDuaChenAsync(v, async () => Assert.Equal(CodAdjustmentStatus.Confirmed, (await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)))).Status));

        await KiemMotDongAsync(v, 300_000, ShipmentCodRecordStatus.Pending);
        Assert.Equal(300_000, await CodAsync(v.ShipmentId));
        Assert.Equal(1, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentConfirmed", v.ShipmentId));
        Assert.Equal(0, await DemLechAsync(v.ShipmentId));
        Assert.Equal(["doi", "doc"], hang.LoiGoi);
    }

    /// <summary>TC-63 (a) + TC-21 (b): dòng đã khớp ⇒ `Collected`, giao lặp và đồng thời vẫn đúng 1 ETO (bên thua `xmin` ném để inbox thử lại); dòng chưa khớp ⇒ giữ `Pending`, 0 ETO.</summary>
    [Fact]
    public async Task TC63_a_TC21_ShipmentDelivered__Collected_chi_khi_da_khop__dung_1_ETO()
    {
        for (var vong = 0; vong < 5; vong++)
        {
            var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Delivered, tenant: vong == 0 ? Guid.NewGuid() : null);
            var lineId = Guid.NewGuid();
            await GieoDongAsync(v, lineId);

            var loi = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() => Record.ExceptionAsync(() => PhatDaGiaoAsync(v)))));
            Assert.Contains(loi, l => l is null);
            Assert.All(loi.Where(l => l is not null), l => Assert.IsType<Volo.Abp.Data.AbpDbConcurrencyException>(l));
            await PhatDaGiaoAsync(v);

            await KiemMotDongAsync(v, 250_000, ShipmentCodRecordStatus.Collected);
            Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCodRecords" where "ShipmentId" = $1 and "ReconLineId" = $2 and "CollectedAtUtc" = "ReconMatchedAtUtc" """, v.ShipmentId, lineId));
            Assert.Equal(1, await W212eDb.DemOutboxAsync(ha.Nguon, "CodCollected", v.ShipmentId));
        }

        var chuaKhop = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Delivered);
        await GieoDongAsync(chuaKhop);
        await PhatDaGiaoAsync(chuaKhop);
        await KiemMotDongAsync(chuaKhop, 250_000, ShipmentCodRecordStatus.Pending);
        Assert.Equal(0, await W212eDb.DemOutboxAsync(ha.Nguon, "CodCollected", chuaKhop.ShipmentId));
    }

    /// <summary>
    /// `D-637` (2) với lỗi DB THẬT (trigger chặn ghi `Status` của đúng vận đơn này). Lỗi một lần ⇒ cả lần xác nhận bị huỷ, `Unknown` + đúng 1 `CodAdjustUnknown`, `0309`; lỗi cả lần ghi `Unknown` ⇒ ném lỗi DB gốc,
    /// 0 lệch. Cả hai: 1 lời gọi đổi, COD giữ nguyên, 0 dòng COD, 0 ETO xác nhận, 0 OTP trong bản ghi chống trùng.
    /// </summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task D637_2_loi_DB_that_khi_ghi_ket_qua(bool canOtp, bool loiHaiLan)
    {
        var (v, hang) = await GieoAsync(canOtp);
        hang.DocLai = CodProviderSnapshot.Read(300_000, "VND");
        var ten = "qa_d637_" + v.ShipmentId.ToString("N");
        await W212eGieo.ExecAsync(ha.Nguon, $"""
            create function {ten}() returns trigger language plpgsql as $f$ begin raise exception 'qa-d637' using errcode = '53100'; end $f$
            """);
        try
        {
            await W212eGieo.ExecAsync(ha.Nguon, $"""
                create trigger {ten} before update on "ShpCodAdjustments" for each row
                when (new."ShipmentId" = '{v.ShipmentId}' and new."Status" in ({(loiHaiLan ? "5, 6" : "5")})) execute function {ten}()
                """);

            var loi = await Record.ExceptionAsync(() => ChayAsync(hang, async s =>
            {
                var dto = await s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m));
                return canOtp ? await s.VerifyAsync(dto.Id, Otp) : dto;
            }));

            if (loiHaiLan)
                Assert.Equal("53100", Assert.IsType<PostgresException>(loi!.GetBaseException()).SqlState);
            else
                Assert.Equal(ShippingHubErrorCodes.CodAdjustStateUnknown, Assert.IsType<BusinessException>(loi).Code);
        }
        finally
        {
            await W212eGieo.ExecAsync(ha.Nguon, $"drop function {ten}() cascade");
        }

        var mong = loiHaiLan ? canOtp ? CodAdjustmentStatus.OtpSent : CodAdjustmentStatus.Requested : CodAdjustmentStatus.Unknown;
        Assert.Equal((int)mong, await W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpCodAdjustments" where "ShipmentId" = $1""", v.ShipmentId));
        Assert.Equal(loiHaiLan ? 0 : 1, await DemLechAsync(v.ShipmentId));
        Assert.Equal(loiHaiLan ? 0 : 1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpDiscrepancies" where "ShipmentId" = $1 and "Kind" = $2""", v.ShipmentId, (int)ShipmentDiscrepancyKind.CodAdjustUnknown));
        Assert.Equal(1, hang.LoiGoi.Count(x => x.StartsWith("doi", StringComparison.Ordinal)));
        Assert.Equal(250_000, await CodAsync(v.ShipmentId));
        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCodRecords" where "ShipmentId" = $1""", v.ShipmentId));
        Assert.Equal(0, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentConfirmed", v.ShipmentId));
        foreach (var bang in new[] { "ShpCodAdjustments", "ShpDiscrepancies", "MsgIdempotencyRecords" })
            Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, $"""select count(*) from "{bang}" t where to_jsonb(t)::text ilike $1""", $"%{Otp}%"));
    }
}
