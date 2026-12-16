using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `LOY-001` **vòng sửa REV `W31-4`** (`N229`, vai `qa`; `D-503` Q1–Q3, `D-504`) — mặt **HTTP + PostgreSQL thật** của `TC-54`, `TC-56`, `TC-57`:
/// host thật (tiến trình con, DB dựng bằng **DbMigrator ⇒ áp CẢ migration mới** `Added_LoyAdjustmentRequests_Ticket_Unique`), Redis thật, `Idempotency-Key` đi qua
/// `HttpLoyaltyIdempotencyKeyAccessor` thật. Không stub, không fixture "allow all". Khuôn: <see cref="PostgreSqlLoyaltyHttpGhiTests"/>.
/// </summary>
[Collection("loyalty-http")]
public class PostgreSqlLoyaltyD503Tests(LoyaltyHttpHostFixture ha)
{
    private const string V1 = "/api/v1/loyalty";

    private const int EntryAdjust = 5;   // LoyaltyLedgerEntryType.Adjust
    private const int EntryRedeem = 1;   // LoyaltyLedgerEntryType.Redeem

    private static async Task<(HttpStatusCode Status, JsonElement Body)> DocAsync(HttpResponseMessage phanHoi)
    {
        using (phanHoi)
        {
            var chuoi = await phanHoi.Content.ReadAsStringAsync();
            JsonElement body = default;
            if (chuoi.Length > 0 && chuoi[0] is '{' or '[')
            {
                using var doc = JsonDocument.Parse(chuoi);
                body = doc.RootElement.Clone();
            }

            return (phanHoi.StatusCode, body);
        }
    }

    private static (int Status, string? Ma) Loi((HttpStatusCode Status, JsonElement Body) kq)
    {
        Assert.True(kq.Body.ValueKind == JsonValueKind.Object && kq.Body.TryGetProperty("error", out _), $"HTTP {(int)kq.Status} {kq.Body}");
        return ((int)kq.Status, kq.Body.GetProperty("error").GetProperty("code").GetString());
    }

    private async Task<Guid> TaoKhachAsync()
    {
        var (status, body) = await DocAsync(await ha.Admin.PostAsJsonAsync(
            "/api/v1/customers", new { name = "QA Loy D503", email = $"{Guid.NewGuid():N}@example.com", phone = "09" + Random.Shared.Next(10_000_000, 99_999_999) }));
        Assert.True(status == HttpStatusCode.OK, $"POST /api/v1/customers: HTTP {(int)status} {body}\n{ha.Host.Duoi()}");
        return body.GetProperty("id").GetGuid();
    }

    private static string Phieu() => "D503-" + Guid.NewGuid().ToString("N")[..12];

    private async Task<long> DemAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private async Task<int> LenhAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        return await cmd.ExecuteNonQueryAsync();
    }

    private async Task<HttpResponseMessage> GuiAsync(string duong, object than, string? khoa)
    {
        using var yeuCau = new HttpRequestMessage(HttpMethod.Post, duong) { Content = JsonContent.Create(than) };
        if (khoa is not null)
        {
            yeuCau.Headers.Add("Idempotency-Key", khoa);
        }

        return await ha.Admin.SendAsync(yeuCau);
    }

    private async Task<(string Redeem, string Void)> TuyenAppAsync()
    {
        var (_, swagger) = await DocAsync(await ha.Admin.GetAsync("/swagger/v1/swagger.json"));
        var duong = swagger.GetProperty("paths").EnumerateObject().Select(p => p.Name).Where(p => p.StartsWith("/api/app/loyalty", StringComparison.Ordinal)).ToList();
        return (duong.Single(p => p.EndsWith("/redeem", StringComparison.Ordinal)), duong.Single(p => p.EndsWith("/void", StringComparison.Ordinal)));
    }

    /// <summary>Cấp điểm thật: adjust(+amount) rồi approve (admin).</summary>
    private async Task CapDiemAsync(Guid khach, decimal amount)
    {
        var (s1, b1) = await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/adjust", new { customerId = khach, amount, reason = "cap diem qa d503", ticketId = Phieu() }));
        Assert.True(s1 == HttpStatusCode.OK, $"adjust HTTP {(int)s1} {b1}\n{ha.Host.Duoi()}");
        var (s2, b2) = await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/adjustments/{b1.GetProperty("id").GetGuid()}/approve", new { }));
        Assert.True(s2 == HttpStatusCode.OK, $"approve HTTP {(int)s2} {b2}\n{ha.Host.Duoi()}");
    }

    private async Task<decimal> SoDuAsync(Guid khach)
    {
        var (s, b) = await DocAsync(await ha.Admin.GetAsync($"{V1}/balance?customerId={khach}"));
        Assert.Equal(HttpStatusCode.OK, s);
        return b.GetProperty("balance").GetDecimal();
    }

    private Task<long> DemLoTieuTheoDonAsync(Guid orderId) => DemAsync("""select count(*) from "LoyRedemptions" where "OrderId" = $1""", orderId);

    private Task<long> DemButToanAsync(Guid khach, int loai) => DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = $2""", khach, loai);

    // ══ TC-54 — redeem trùng orderId (D-503 Q1) ══════════════════════════════════════════════════════

    [Fact]
    public async Task BR011_TC54_redeem_trung_orderId__a_lo_cu_Applied_khoa_MOI_409_0010__b_lo_cu_Voided_409_0010__c_orderId_MOI_200()
    {
        var (duongRedeem, duongVoid) = await TuyenAppAsync();
        var khach = await TaoKhachAsync();
        await CapDiemAsync(khach, 100m);
        var order = Guid.NewGuid();
        var than = new { customerId = khach, orderId = order, amount = 40, currency = "VND" };

        var (s1, b1) = await DocAsync(await GuiAsync(duongRedeem, than, "k1-" + Guid.NewGuid().ToString("N")));
        Assert.True(s1 == HttpStatusCode.OK, $"redeem lan 1 HTTP {(int)s1} {b1}\n{ha.Host.Duoi()}");
        Assert.Equal(60m, await SoDuAsync(khach));
        var loId = b1.GetProperty("id").GetGuid();

        // (a) lô cũ Applied + Idempotency-Key MỚI ⇒ 409 0010; 0 lô/Consumption/bút toán mới; điểm không đổi.
        var truocBt = await DemButToanAsync(khach, EntryRedeem);
        var truocCons = await DemAsync("""select count(*) from "LoyConsumptions" where "RedemptionId" = $1""", loId);
        Assert.Equal((409, "eCommerce:Loyalty:0010"), Loi(await DocAsync(await GuiAsync(duongRedeem, than, "k2-" + Guid.NewGuid().ToString("N")))));
        Assert.Equal(1L, await DemLoTieuTheoDonAsync(order));
        Assert.Equal(truocBt, await DemButToanAsync(khach, EntryRedeem));
        Assert.Equal(truocCons, await DemAsync("""select count(*) from "LoyConsumptions" where "RedemptionId" = $1""", loId));
        Assert.Equal(60m, await SoDuAsync(khach));

        // (b) lô cũ Voided ⇒ redeem lại cùng orderId vẫn 409 0010 (không tái dùng đơn đã void).
        var (sv, bv) = await DocAsync(await ha.Admin.PostAsJsonAsync(duongVoid.Replace("{id}", loId.ToString()), new { reason = "huy don qa d503" }));
        Assert.True(sv == HttpStatusCode.OK, $"void HTTP {(int)sv} {bv}\n{ha.Host.Duoi()}");
        Assert.Equal(100m, await SoDuAsync(khach));
        Assert.Equal((409, "eCommerce:Loyalty:0010"), Loi(await DocAsync(await GuiAsync(duongRedeem, than, "k3-" + Guid.NewGuid().ToString("N")))));
        Assert.Equal(1L, await DemLoTieuTheoDonAsync(order));
        Assert.Equal(100m, await SoDuAsync(khach));

        // (c) cùng khách, orderId MỚI ⇒ 200, thêm đúng 1 lô tiêu mới.
        var order2 = Guid.NewGuid();
        var (s4, b4) = await DocAsync(await GuiAsync(duongRedeem, new { customerId = khach, orderId = order2, amount = 40, currency = "VND" }, "k4-" + Guid.NewGuid().ToString("N")));
        Assert.True(s4 == HttpStatusCode.OK, $"redeem orderId moi HTTP {(int)s4} {b4}\n{ha.Host.Duoi()}");
        Assert.Equal("Applied", b4.GetProperty("status").GetString());
        Assert.Equal(1L, await DemLoTieuTheoDonAsync(order2));
        Assert.Equal(60m, await SoDuAsync(khach));
    }

    [Fact]
    public async Task BR011_TC54_redeem_KHACH_KHAC_cung_orderId_409_0010__khong_loc_theo_khach()
    {
        var (duongRedeem, _) = await TuyenAppAsync();
        var a = await TaoKhachAsync();
        var b = await TaoKhachAsync();
        await CapDiemAsync(a, 100m);
        await CapDiemAsync(b, 100m);
        var order = Guid.NewGuid();

        var (s1, b1) = await DocAsync(await GuiAsync(duongRedeem, new { customerId = a, orderId = order, amount = 20, currency = "VND" }, "ka-" + Guid.NewGuid().ToString("N")));
        Assert.True(s1 == HttpStatusCode.OK, $"redeem A HTTP {(int)s1} {b1}\n{ha.Host.Duoi()}");

        Assert.Equal((409, "eCommerce:Loyalty:0010"), Loi(await DocAsync(await GuiAsync(duongRedeem, new { customerId = b, orderId = order, amount = 20, currency = "VND" }, "kb-" + Guid.NewGuid().ToString("N")))));
        Assert.Equal(1L, await DemLoTieuTheoDonAsync(order));
        Assert.Equal(100m, await SoDuAsync(b));
    }

    // ══ TC-56 — 2 POST /adjust song song cùng ticket (D-503 Q2/Q3) ═══════════════════════════════════

    [Fact]
    public async Task BR012_BR024_TC56_hai_POST_adjust_song_song_cung_ticket__dung_1_yeu_cau__toi_da_1_but_toan__0_lan_500()
    {
        const int Vong = 4;
        const int SongSong = 2;
        var tong500 = 0;

        for (var vong = 0; vong < Vong; vong++)
        {
            var khach = await TaoKhachAsync();
            var phieu = Phieu();
            var than = new { customerId = khach, amount = 7, reason = "song song qa", ticketId = phieu };

            var ketQua = await Task.WhenAll(Enumerable.Range(0, SongSong).Select(async _ => await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/adjust", than))));

            tong500 += ketQua.Count(k => (int)k.Status >= 500);
            Assert.All(ketQua, k =>
            {
                var chapNhan = k.Status == HttpStatusCode.OK
                               || (k.Status == HttpStatusCode.Conflict && k.Body.GetProperty("error").GetProperty("code").GetString() == "eCommerce:Messaging:0002");
                Assert.True(chapNhan, $"vong {vong}: HTTP {(int)k.Status} {k.Body}\n{ha.Host.Duoi()}");
            });
            Assert.Contains(ketQua, k => k.Status == HttpStatusCode.OK);

            Assert.Equal(1L, await DemAsync("""select count(*) from "LoyAdjustmentRequests" where "CustomerId" = $1 and "TicketId" = $2""", khach, phieu));
            Assert.True(await DemButToanAsync(khach, EntryAdjust) <= 1L);

            // Mọi lượt 200 cùng trả MỘT yêu cầu.
            var ids = ketQua.Where(k => k.Status == HttpStatusCode.OK).Select(k => k.Body.GetProperty("id").GetGuid()).Distinct().ToList();
            Assert.Single(ids);
        }

        Assert.Equal(0, tong500);
    }

    // ══ TC-57 — unique ticket KHÔNG HẠN: mất bản ghi guard rồi gửi lại (D-503 Q2, D-504) ═════════════

    private async Task HetHanGuardAsync(string phieu)
    {
        var dong = await LenhAsync(
            """update "MsgIdempotencyRecords" set "ExpiresAtUtc" = now() - interval '1 hour' where "Scope" = 'LoyaltyAdjustment' and "KeyValue" like '%:' || $1""", phieu);
        Assert.Equal(1, dong); // điều kiện tiên quyết: đúng 1 bản ghi guard của ticket (không ⇒ test không chứng minh gì)
    }

    [Fact]
    public async Task BR012_BR024_TC57a_guard_het_han_gui_lai_CUNG_noi_dung__tra_yeu_cau_CU__0_but_toan_moi()
    {
        var khach = await TaoKhachAsync();
        var phieu = Phieu();
        var than = new { customerId = khach, amount = 5, reason = "het han guard", ticketId = phieu };
        var (s1, b1) = await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/adjust", than));
        Assert.True(s1 == HttpStatusCode.OK, $"adjust lan 1 HTTP {(int)s1} {b1}\n{ha.Host.Duoi()}");
        var id = b1.GetProperty("id").GetGuid();
        var truocBt = await DemButToanAsync(khach, EntryAdjust);

        await HetHanGuardAsync(phieu);
        var (s2, b2) = await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/adjust", than));

        Assert.True(s2 == HttpStatusCode.OK, $"adjust gui lai HTTP {(int)s2} {b2}\n{ha.Host.Duoi()}");
        Assert.Equal(id, b2.GetProperty("id").GetGuid());
        Assert.Equal(1L, await DemAsync("""select count(*) from "LoyAdjustmentRequests" where "CustomerId" = $1 and "TicketId" = $2""", khach, phieu));
        Assert.Equal(truocBt, await DemButToanAsync(khach, EntryAdjust));

        // Xoá hẳn bản ghi guard (không chỉ hết hạn) ⇒ cùng kết quả.
        await LenhAsync("""delete from "MsgIdempotencyRecords" where "Scope" = 'LoyaltyAdjustment' and "KeyValue" like '%:' || $1""", phieu);
        var (s3, b3) = await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/adjust", than));
        Assert.True(s3 == HttpStatusCode.OK, $"adjust sau xoa guard HTTP {(int)s3} {b3}\n{ha.Host.Duoi()}");
        Assert.Equal(id, b3.GetProperty("id").GetGuid());
        Assert.Equal(1L, await DemAsync("""select count(*) from "LoyAdjustmentRequests" where "CustomerId" = $1 and "TicketId" = $2""", khach, phieu));
    }

    [Theory]
    [InlineData(6, "het han guard")]
    [InlineData(5, "ly do khac")]
    public async Task BR012_BR024_TC57b_guard_het_han_gui_lai_KHAC_noi_dung__409_Messaging_0001__0_ghi(int soTien, string lyDo)
    {
        var khach = await TaoKhachAsync();
        var phieu = Phieu();
        var (s1, b1) = await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/adjust", new { customerId = khach, amount = 5, reason = "het han guard", ticketId = phieu }));
        Assert.True(s1 == HttpStatusCode.OK, $"adjust lan 1 HTTP {(int)s1} {b1}\n{ha.Host.Duoi()}");
        var truocBt = await DemButToanAsync(khach, EntryAdjust);

        await HetHanGuardAsync(phieu);
        var kq = Loi(await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/adjust", new { customerId = khach, amount = soTien, reason = lyDo, ticketId = phieu })));

        Assert.Equal((409, "eCommerce:Messaging:0001"), kq);
        Assert.Equal(1L, await DemAsync("""select count(*) from "LoyAdjustmentRequests" where "CustomerId" = $1 and "TicketId" = $2""", khach, phieu));
        Assert.Equal(5m, Convert.ToDecimal(await DemAsync("""select "Amount" from "LoyAdjustmentRequests" where "CustomerId" = $1 and "TicketId" = $2""", khach, phieu)));
        Assert.Equal(truocBt, await DemButToanAsync(khach, EntryAdjust));
    }

    [Fact]
    public async Task BR012_TC57c_schema_DB_that_do_DbMigrator_dung_co_unique_ticket_NULLS_NOT_DISTINCT_va_dong_lich_su_migration_moi()
    {
        Assert.Equal(1L, await DemAsync(
            """
            select count(*) from pg_indexes
            where schemaname = 'public' and indexname = 'UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId' and indexdef like '%NULLS NOT DISTINCT%'
            """));
        Assert.Equal(1L, await DemAsync("""select count(*) from "__EFMigrationsHistory" where "MigrationId" like '%_Added_LoyAdjustmentRequests_Ticket_Unique'"""));
    }
}
