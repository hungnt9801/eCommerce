using System.Diagnostics;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Cod;
using eCommerce.ShippingHub.Shipments;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Volo.Abp;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SHP-003` lát `W28-2e` — <see cref="ICodLedgerReader"/> lấy từ DI của Host trên PostgreSQL thật (`TC-65`, `TC-67`, `TC-66` (d)), `TC-34` (d) và `TC-51`.
/// Phần còn lại của lớp ở <c>ShippingHubCodHostTests.cs</c>.
/// </summary>
public partial class ShippingHubCodHostTests
{
    private async Task<T> DocSoAsync<T>(Guid? tenant, Func<ICodLedgerReader, Task<T>> viec)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        using (sp.GetRequiredService<ICurrentTenant>().Change(tenant))
        using (var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false))
        {
            var kq = await viec(sp.GetRequiredService<ICodLedgerReader>());
            await uow.CompleteAsync();
            return kq;
        }
    }

    private async Task<W212eGieo.VanDon> GieoSoAsync(
        string prov, Guid? tenant, ShipmentStatus status = ShipmentStatus.Delivered, DateTime? xacNhan = null, decimal amount = 300_000m,
        ShipmentCodRecordStatus cod = ShipmentCodRecordStatus.Pending, string tracking = "auto")
    {
        var v = await W212eGieo.VanDonAsync(ha.Nguon, status, tenant: tenant, prov: prov, tracking: tracking);
        if (xacNhan is not null)
            await W212eGieo.ExecAsync(ha.Nguon, """update "ShpShipments" set "ConfirmedAtUtc" = $2 where "Id" = $1""", v.ShipmentId, xacNhan.Value);

        var daThu = cod == ShipmentCodRecordStatus.Collected;
        await W212eGieo.ExecAsync(ha.Nguon, """
            insert into "ShpCodRecords" ("Id","TenantId","ShipmentId","OrderId","Amount","Currency","Status","ReconLineId","ReconMatchedAtUtc","CollectedAtUtc")
            values (gen_random_uuid(), $1::uuid, $2, $3, $4::numeric, 'VND', $5, $6::uuid, $7::timestamptz, $7::timestamptz)
            """, tenant, v.ShipmentId, v.OrderId, amount, (int)cod, daThu ? Guid.NewGuid() : null, daThu ? DateTime.UtcNow : null);
        return v;
    }

    /// <summary>Thứ tự <c>(ConfirmedAtUtc, Id)</c> do CHÍNH DB quyết.</summary>
    private async Task<List<Guid>> ThuTuDbAsync(IEnumerable<Guid> ids)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "Id" from "ShpShipments" where "Id" = any($1) order by "ConfirmedAtUtc", "Id" """);
        cmd.Parameters.AddWithValue(ids.ToArray());
        var kq = new List<Guid>();
        await using var doc = await cmd.ExecuteReaderAsync();
        while (await doc.ReadAsync())
            kq.Add(doc.GetGuid(0));
        return kq;
    }

    private static readonly DateTime KyTu = new(2026, 11, 30, 17, 0, 0, DateTimeKind.Utc);  // 01/12 00:00 giờ VN
    private static readonly DateTime KyDen = new(2026, 12, 15, 17, 0, 0, DateTimeKind.Utc); // 16/12 00:00 giờ VN

    private static GetCodLedgerPageInput TrangKy(string prov, int pageSize = 2, CodLedgerEntryDto? sau = null)
        => new() { CarrierCode = prov, FromUtc = KyTu, ToUtc = KyDen, PageSize = pageSize, AfterConfirmedAtUtc = sau?.ConfirmedAtUtc, AfterShipmentId = sau?.ShipmentId };

    private async Task<List<CodLedgerEntryDto>> DocHetAsync(Guid? tenant, string prov, int pageSize, Func<Task>? sauTrangDau = null)
    {
        var tat = new List<CodLedgerEntryDto>();
        CodLedgerEntryDto? sau = null;
        for (var trang = 0; trang < 20; trang++)
        {
            var p = await DocSoAsync(tenant, r => r.GetConfirmedDeliveredPageAsync(TrangKy(prov, pageSize, sau)));
            tat.AddRange(p.Items);
            if (!p.HasMore)
                return tat;
            Assert.Equal(pageSize, p.Items.Count);
            sau = p.Items[^1];
            if (trang == 0 && sauTrangDau is not null)
                await sauTrangDau();
        }

        throw new InvalidOperationException("Con trỏ không tiến: 20 trang vẫn HasMore.");
    }

    /// <summary>TC-65 (+ TC-24 cho đường đọc): đúng tập <c>D-125</c>, trang keyset không lặp/không sót, cách ly tenant/hãng.</summary>
    [Fact]
    public async Task TC65_theo_ky_dung_tap_D125_trang_khong_lap_khong_sot_cach_ly_tenant()
    {
        var a = Guid.NewGuid();
        var prov = W212eGieo.MaHang();
        var cung = KyTu.AddDays(3);

        var v1 = await GieoSoAsync(prov, a, xacNhan: KyTu.AddDays(1));
        var v2 = await GieoSoAsync(prov, a, xacNhan: KyTu.AddDays(2), cod: ShipmentCodRecordStatus.Collected);
        await GieoSoAsync(prov, a, xacNhan: KyTu.AddDays(1), amount: 0m);                                     // (3)
        await GieoSoAsync(prov, a, xacNhan: KyTu.AddDays(1), cod: ShipmentCodRecordStatus.Cancelled);          // (4)
        await GieoSoAsync(prov, a, ShipmentStatus.Returned, KyTu.AddDays(1));                                  // (5)
        var v7 = await GieoSoAsync(prov, a, xacNhan: KyDen);
        var v8 = await GieoSoAsync(prov, a, xacNhan: KyTu);
        var v9 = await GieoSoAsync(prov, a, xacNhan: KyDen.AddTicks(-10));
        await GieoSoAsync(W212eGieo.MaHang(), a, xacNhan: KyTu.AddDays(1));                                    // (10)
        await GieoSoAsync(prov, Guid.NewGuid(), xacNhan: KyTu.AddDays(1));                                     // (11)
        var v12 = await GieoSoAsync(prov, a, xacNhan: cung);
        var v13 = await GieoSoAsync(prov, a, xacNhan: cung);
        var v14 = await GieoSoAsync(prov, a, xacNhan: cung);

        // (6) `Delivered` mà `ConfirmedAtUtc` NULL không tồn tại được: CHECK của DB chặn.
        var chan = await Assert.ThrowsAsync<PostgresException>(() => W212eGieo.ExecAsync(ha.Nguon, """update "ShpShipments" set "ConfirmedAtUtc" = null where "Id" = $1""", v7.ShipmentId));
        Assert.Equal("23514", chan.SqlState);

        var mong = await ThuTuDbAsync(new[] { v1, v2, v8, v9, v12, v13, v14 }.Select(v => v.ShipmentId));
        var tat = await DocHetAsync(a, prov, 2, async () => await GieoSoAsync(prov, a, xacNhan: KyTu.AddSeconds(1))); // (15) chen TRƯỚC con trỏ

        Assert.Equal(mong, tat.Select(i => i.ShipmentId));
        var mot = tat.Single(i => i.ShipmentId == v1.ShipmentId);
        Assert.Equal((300_000L, "VND", ShipmentCodRecordStatus.Pending, v1.OrderId, v1.Tracking), (mot.CodAmountMinorUnits, mot.Currency, mot.Status, mot.OrderId, mot.TrackingCode));
        Assert.All(tat, i => Assert.Equal(DateTimeKind.Utc, i.ConfirmedAtUtc!.Value.Kind)); // con trỏ trang sau phải qua được kiểm `Kind = Utc`

        // Trang MỘT dòng buộc con trỏ đi qua giữa ba dòng cùng `ConfirmedAtUtc` ⇒ so `uuid` của con trỏ chạy ở DB.
        var sauChen = await DocHetAsync(a, prov, 1000);
        Assert.Equal(8, sauChen.Count);
        Assert.Equal(await ThuTuDbAsync(sauChen.Select(i => i.ShipmentId)), (await DocHetAsync(a, prov, 1)).Select(i => i.ShipmentId));

        // Đối chứng cách ly: tenant khác và host không thấy gì của A.
        Assert.Empty(await DocHetAsync(Guid.NewGuid(), prov, 1000));
        Assert.Empty(await DocHetAsync(null, prov, 1000));
    }

    /// <summary>Host (<c>TenantId NULL</c>): join <c>(TenantId, ShipmentId)</c> vẫn phải khớp `NULL` với `NULL` ở cả hai method.</summary>
    [Fact]
    public async Task TC65_host_TenantId_NULL_van_doc_duoc_ca_hai_method()
    {
        var prov = W212eGieo.MaHang();
        var v = await GieoSoAsync(prov, null, xacNhan: KyTu.AddDays(1));

        Assert.Equal(v.ShipmentId, Assert.Single(await DocHetAsync(null, prov, 1000)).ShipmentId);
        Assert.Equal(v.ShipmentId, Assert.Single(await DocSoAsync(null, r => r.GetByTrackingCodesAsync(new() { CarrierCode = prov, TrackingCodes = [v.Tracking!] }))).ShipmentId);
        Assert.Empty(await DocSoAsync(Guid.NewGuid(), r => r.GetByTrackingCodesAsync(new() { CarrierCode = prov, TrackingCodes = [v.Tracking!] })));
    }

    /// <summary>TC-66 (d): dòng có phần lẻ trong kỳ ⇒ <c>0111</c>, không trả trang.</summary>
    [Fact]
    public async Task TC66_d_theo_ky_so_tien_co_phan_le_NEM_0111()
    {
        var a = Guid.NewGuid();
        var prov = W212eGieo.MaHang();
        await GieoSoAsync(prov, a, xacNhan: KyTu.AddDays(1));
        await GieoSoAsync(prov, a, xacNhan: KyTu.AddDays(2), amount: 300_000.5m);

        Assert.Equal(ShippingHubErrorCodes.CodKhongLaSoNguyenVnd, await MaLoiAsync(() => DocSoAsync(a, r => r.GetConfirmedDeliveredPageAsync(TrangKy(prov, 500)))));
    }

    /// <summary>Đếm lệnh SQL EF gửi tới DB của fixture.</summary>
    private sealed class DemLenhSql : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>, IDisposable
    {
        private readonly string _db;
        private readonly List<IDisposable> _dangKy = [];
        private readonly IDisposable _goc;
        public List<string> Lenh { get; } = [];

        public DemLenhSql(string db)
        {
            _db = db;
            _goc = DiagnosticListener.AllListeners.Subscribe(this);
        }

        public void OnNext(DiagnosticListener value)
        {
            if (value.Name == "Microsoft.EntityFrameworkCore")
                _dangKy.Add(value.Subscribe(this));
        }

        public void OnNext(KeyValuePair<string, object?> value)
        {
            if (value.Key == RelationalEventId.CommandExecuting.Name && value.Value is CommandEventData d && d.Command.Connection?.Database == _db)
            {
                lock (Lenh)
                    Lenh.Add(d.Command.CommandText);
            }
        }

        public void OnCompleted()
        {
        }

        public void OnError(Exception error)
        {
        }

        public void Dispose()
        {
            _goc.Dispose();
            _dangKy.ForEach(x => x.Dispose());
        }
    }

    /// <summary>TC-67: không lọc trạng thái/xác nhận/số tiền, cách ly tenant/hãng, MỘT câu SQL cho 1000 mã, <c>0111</c>.</summary>
    [Fact]
    public async Task TC67_theo_ma_khong_loc_trang_thai_cach_ly_1_SQL_cho_1000_ma()
    {
        var a = Guid.NewGuid();
        var prov = W212eGieo.MaHang();
        var goc = "TC67-" + Guid.NewGuid().ToString("N")[..10];

        var v1 = await GieoSoAsync(prov, a, xacNhan: KyTu.AddDays(1), cod: ShipmentCodRecordStatus.Collected, tracking: goc + "-D");
        var v2 = await GieoSoAsync(prov, a, ShipmentStatus.OutForDelivery, tracking: goc + "-C");
        var v3 = await GieoSoAsync(prov, a, ShipmentStatus.Cancelled, cod: ShipmentCodRecordStatus.Cancelled, tracking: goc + "-B");
        var v4 = await GieoSoAsync(prov, a, xacNhan: KyTu.AddDays(1), amount: 0m, tracking: goc + "-A");
        await GieoSoAsync(W212eGieo.MaHang(), a, tracking: goc + "-hang-khac");
        await GieoSoAsync(prov, Guid.NewGuid(), tracking: goc + "-tenant-khac");
        string[] ma = [goc + "-D", goc + "-C", goc + "-B", goc + "-A", goc + "-hang-khac", goc + "-tenant-khac", goc + "-khong-co"];

        Task<IReadOnlyList<CodLedgerEntryDto>> Doc(IReadOnlyCollection<string> codes) => DocSoAsync(a, r => r.GetByTrackingCodesAsync(new() { CarrierCode = prov, TrackingCodes = codes }));

        var kq = await Doc(ma);
        Assert.Equal([v4.ShipmentId, v3.ShipmentId, v2.ShipmentId, v1.ShipmentId], kq.Select(i => i.ShipmentId));
        Assert.Equal((0L, ShipmentCodRecordStatus.Pending), (kq[0].CodAmountMinorUnits, kq[0].Status));
        Assert.Equal(ShipmentCodRecordStatus.Cancelled, kq[1].Status);
        Assert.Null(kq[2].ConfirmedAtUtc);
        Assert.Equal((300_000L, ShipmentCodRecordStatus.Collected), (kq[3].CodAmountMinorUnits, kq[3].Status));
        Assert.NotNull(kq[3].ConfirmedAtUtc);

        string[] lo = [.. ma, .. Enumerable.Range(0, 1000 - ma.Length).Select(i => $"{goc}-{i}")];
        using (var dem = new DemLenhSql(ha.Db))
        {
            Assert.Equal(4, (await Doc(lo)).Count);
            var lenh = Assert.Single(dem.Lenh);
            Assert.Contains("\"ShpCodRecords\"", lenh, StringComparison.Ordinal);
        }

        await GieoSoAsync(prov, a, amount: 300_000.5m, xacNhan: KyTu.AddDays(1), tracking: goc + "-le");
        Assert.Equal(ShippingHubErrorCodes.CodKhongLaSoNguyenVnd, await MaLoiAsync(() => Doc([goc + "-D", goc + "-le"])));
    }

    private Task<long> DemTransactionMoAsync() => W212eGieo.DemAsync(ha.Nguon, """
        select count(*) from pg_stat_activity
        where datname = current_database() and pid <> pg_backend_pid() and xact_start is not null and state like 'idle in transaction%'
        """);

    /// <summary>TC-34 (d) / BR-18: 0 transaction mở trong lúc chờ hãng — xin OTP, xác thực, đổi một bước, job đối soát.</summary>
    [Fact]
    public async Task TC34_d_0_transaction_mo_trong_luc_cho_hang()
    {
        await using (var cn = await ha.Nguon.OpenConnectionAsync())
        await using (var tx = await cn.BeginTransactionAsync())
        {
            await using var cmd = new NpgsqlCommand("select 1", cn, tx);
            await cmd.ExecuteScalarAsync();
            Assert.True(await DemTransactionMoAsync() >= 1, "bộ dò không thấy transaction mở cố ý ⇒ phép đo 0 không đáng tin.");
        }

        var doDuoc = new List<(Guid Van, string Goi, long SoMo)>();
        void Gan(Guid van, HangCodGia h) => h.GiuaChung = async ten =>
        {
            await Task.Delay(100);
            doDuoc.Add((van, ten, await DemTransactionMoAsync()));
        };

        var (v, hang, id) = await GieoChoOtpAsync();
        var (v0, hangOtp) = await GieoAsync();
        Gan(v0.ShipmentId, hangOtp);
        await ChayAsync(hangOtp, s => s.RequestAsync(v0.ShipmentId, YeuCau("k", 300_000m)));
        Gan(v.ShipmentId, hang);
        Assert.Equal(CodAdjustmentStatus.Confirmed, (await ChayAsync(hang, s => s.VerifyAsync(id, Otp))).Status);

        var (v1, motBuoc) = await GieoAsync(canOtp: false);
        Gan(v1.ShipmentId, motBuoc); // đọc lại không được ⇒ Unknown, để job đối soát đọc tiếp
        Assert.Equal(CodAdjustmentStatus.Unknown, (await ChayAsync(motBuoc, s => s.RequestAsync(v1.ShipmentId, YeuCau("k", 300_000m)))).Status);
        await JobDoiSoatAsync(motBuoc, DateTime.UtcNow);

        Assert.Equal(["otp", "doi-co-otp", "doc", "doi", "doc", "doc"], doDuoc.Select(x => x.Goi));
        Assert.All(doDuoc, x => Assert.Equal(0, x.SoMo));
    }

    private static double P95(List<double> ms) => ms.Order().ElementAt((int)Math.Ceiling(ms.Count * 0.95) - 1);

    /// <summary>TC-51 / NFR-001, NFR-002: 100 lần mỗi ca trên PostgreSQL + Redis thật; hãng giả trả ngay / trễ 200 ms mỗi lời gọi.</summary>
    [Fact]
    public async Task TC51_p95_sinh_OTP_duoi_300ms_va_xac_thuc_duoi_2s()
    {
        await GieoChoOtpAsync(); // làm nóng

        var sinh = new List<double>();
        for (var i = 0; i < 100; i++)
        {
            var (v, hang) = await GieoAsync();
            var dongHo = Stopwatch.StartNew();
            var dto = await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)));
            sinh.Add(dongHo.Elapsed.TotalMilliseconds);
            Assert.Equal(CodAdjustmentStatus.OtpSent, dto.Status);
        }

        var xacThuc = new List<double>();
        for (var i = 0; i < 100; i++)
        {
            var (_, hang, id) = await GieoChoOtpAsync();
            hang.GiuaChung = _ => Task.Delay(200);
            var dongHo = Stopwatch.StartNew();
            var dto = await ChayAsync(hang, s => s.VerifyAsync(id, Otp));
            xacThuc.Add(dongHo.Elapsed.TotalMilliseconds);
            Assert.Equal(CodAdjustmentStatus.Confirmed, dto.Status);
        }

        Assert.True(P95(sinh) < 300, $"NFR-001: p95 sinh OTP = {P95(sinh):F0} ms");
        Assert.True(P95(xacThuc) < 2000, $"NFR-002: p95 xác thực = {P95(xacThuc):F0} ms");
        Assert.True(xacThuc.Min() >= 390, $"hãng giả không trễ thật ({xacThuc.Min():F0} ms) ⇒ phép đo vô nghĩa");
    }
}
