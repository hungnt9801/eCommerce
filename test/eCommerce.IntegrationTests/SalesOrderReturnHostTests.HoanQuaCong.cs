using System.Security.Claims;
using eCommerce.Application.Sales;
using eCommerce.Orders;
using eCommerce.PaymentHub;
using eCommerce.PaymentHub.Payments;
using eCommerce.Sales;
using eCommerce.Sales.Dtos;
using eCommerce.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Security.Claims;
using Volo.Abp.SettingManagement;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SAL-006` lát `W30-2f` trên Host thật: hoàn qua cổng hai UoW (TC-51), job đối soát (TC-51 (iv), hai tenant), huỷ request giữa
/// chừng, quyền `Payments.Refund`, TC-19 (iii)(iv), TC-54 (ii), TC-56 (ii). Cổng thật được thay **một** lời gọi `RefundAsync`.
/// Ảnh tiền: xem <see cref="TienAsync"/>.
/// </summary>
public partial class SalesOrderReturnHostTests
{
    /// <summary>Đặt `true` để dựng phiếu thứ hai trong cùng một ca (xUnit tạo thể hiện mới cho mỗi ca).</summary>
    internal bool _giuPhieuCu;

    internal static Func<Task<RefundResult>> CongTra(bool daHoan, string? ma, string? maHoan = null)
        => () => Task.FromResult(new RefundResult { DaHoanThat = daHoan, MaPhanHoi = ma, MaGiaoDichHoan = maHoan });

    internal static HoanQuaCongInput QuaCong(int lan, decimal soTien) => new() { AttemptNo = lan, SoTien = soTien };

    internal async Task DatThietLapCongAsync(string giaTri)
    {
        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<ISettingManager>().SetGlobalAsync(TenChinhSach.TraHang_BatHoanQuaCong, giaTri);
            return true;
        });
    }

    /// <summary>Bật cờ và đặt kịch bản cổng cho một ca; ra khỏi phạm vi thì trả lại như cũ (DB dùng chung cả collection).</summary>
    internal async Task<IAsyncDisposable> BatCongAsync(Func<Task<RefundResult>>? khiHoan = null)
    {
        await DatThietLapCongAsync("true");
        ha.CongHoan.Dat(khiHoan ?? CongTra(daHoan: true, "00", "VNP-" + Guid.NewGuid().ToString("N")[..12]));
        return new TatCong(this);
    }

    private sealed class TatCong(SalesOrderReturnHostTests ca) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            ca.CongHoanDat(null);
            await ca.DatThietLapCongAsync("false");
        }
    }

    private void CongHoanDat(Func<Task<RefundResult>>? khiHoan) => ha.CongHoan.Dat(khiHoan);

    /// <summary>`Status|Method|FailureCode|ProviderRefundId|EvidenceReference` của từng lần hoàn, nối bằng `;`.</summary>
    private async Task<string> LanHoanAsync(Guid phieuId)
        => (string)(await DocAsync("""
            select coalesce(string_agg(concat_ws('|', "Status", "Method", coalesce("FailureCode",'-'),
                       coalesce("ProviderRefundId",'-'), coalesce("EvidenceReference",'-')), ';' order by "AttemptNo"), '')
            from "OrdRefunds" where "ReturnId" = $1
            """, phieuId))!;

    private async Task<string> DongCongAsync(Guid giaoDichId)
        => (string)(await DocAsync("""
            select coalesce(string_agg("Status"::text, ';' order by "RefundRequestId"), '') from "PayRefunds" where "PaymentTransactionId" = $1
            """, giaoDichId))!;

    private async Task<string> TrucTienAsync(Guid phieuId)
        => (string)(await DocAsync("""select concat_ws('|', "RefundStatus", "RefundedAmount"::bigint) from "OrdReturns" where "Id" = $1""", phieuId))!;

    /// <summary>Một nhịp job lấy từ DI, không có UoW bao quanh — như worker. Xoá vết cửa sổ 15 phút của nhịp trước trong cùng ca.</summary>
    private async Task<int> ChayJobAsync()
    {
        await DocAsync("""delete from "MsgIdempotencyRecords" where "Scope" = 'RefundReconcile'""");
        using var scope = ha.Di.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ReturnRefundReconcileJob>().ChayAsync();
    }

    private Task<object?> LuiGioGuiAsync(Guid phieuId, int phut)
        => DocAsync("""update "OrdRefunds" set "OccurredAtUtc" = "OccurredAtUtc" - make_interval(mins => $2) where "ReturnId" = $1""", phieuId, phut);

    /// <summary>Làm hỏng đúng việc ghi kết quả: DB từ chối mọi lần đổi `Status` của `OrdRefunds` (UoW 1 chỉ `INSERT`).</summary>
    private async Task<IAsyncDisposable> HongGhiKetQuaAsync()
    {
        await DocAsync("""
            create or replace function qa_w302f_hong() returns trigger language plpgsql as $f$ begin raise exception 'qa: hong UoW2'; end $f$;
            create trigger qa_w302f_hong before update on "OrdRefunds" for each row
                when (old."Status" is distinct from new."Status") execute function qa_w302f_hong();
            """);
        return new GoTrigger(this);
    }

    private sealed class GoTrigger(SalesOrderReturnHostTests ca) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() => await ca.DocAsync("""drop trigger if exists qa_w302f_hong on "OrdRefunds" """);
    }

    // ── TC-51 (i)(ii) ─────────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task W302f_TC51_i_co_tat_mac_dinh__NEM_Return_0015__0_ghi__worker_tat()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        ha.CongHoan.Dat(CongTra(daHoan: true, "00", "VNP-X"));
        try
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(1, 200_000m))));

            Assert.Equal("eCommerce:Return:0015", loi.Code);
            Assert.Equal("0|0|0|0|0|0", await TienAsync(p.PhieuId, p.GiaoDichId));
            Assert.Equal(0, ha.CongHoan.SoLanHoan);
            Assert.False(ha.Di.GetRequiredService<IOptions<SalesWorkersOptions>>().Value.Enabled);
        }
        finally
        {
            ha.CongHoan.Dat(null);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]      // cổng không trả mã hoàn: bằng chứng phải qua được `CK_OrdRefunds_ThanhCong_CoBangChung`
    public async Task W302f_TC51_ii_luc_cong_bi_goi__ket_noi_khac_thay_da_commit__roi_ghi_hai_so(bool coMaHoan)
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        var maHoan = coMaHoan ? "VNP-" + Guid.NewGuid().ToString("N")[..12] : null;
        string? thay = null;
        await using var cong = await BatCongAsync(async () =>
        {
            // `ha.Nguon` là kết nối riêng: chỉ thấy được thứ đã commit.
            thay = await LanHoanAsync(p.PhieuId) + " / " + await DongCongAsync(p.GiaoDichId!.Value) + " / " + await TrucTienAsync(p.PhieuId);
            return new RefundResult { DaHoanThat = true, MaPhanHoi = "00", MaGiaoDichHoan = maHoan };
        });

        var dto = await GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(1, 200_000m)));

        Assert.Equal("0|0|-|-|- / 0 / 2|0", thay);
        Assert.Equal(("Succeeded", 200_000m, 1), (dto.RefundStatus, dto.RefundedAmount, dto.LastRefundAttemptNo));
        var lanDong = (Guid)(await DocAsync("""select "PaymentRefundId" from "OrdRefunds" where "ReturnId" = $1""", p.PhieuId))!;
        Assert.Equal(coMaHoan ? $"1|0|-|{maHoan}|-" : $"1|0|-|-|PayRefunds:{lanDong}", await LanHoanAsync(p.PhieuId));
        Assert.Equal("1", await DongCongAsync(p.GiaoDichId!.Value));
        Assert.Equal("1|200000|1|200000|1|1", await TienAsync(p.PhieuId, p.GiaoDichId));
        Assert.Equal(1, ha.CongHoan.SoLanHoan);
        Assert.Equal(2L, await DemLichSuAsync(p.PhieuId, "Refund"));
        Assert.Equal("Closed", (await GoiAsync(s => s.DongAsync(p.PhieuId))).Status);
    }

    [Fact]
    public async Task W302f_hai_lan_bam_song_song__mot_lenh_hoan__ben_kia_NEM_Sales_0010()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await using var cong = await BatCongAsync();

        var ketQua = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Task.Run(async () =>
        {
            try
            {
                await GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(1, 50_000m)));
                return "ok";
            }
            catch (BusinessException ex)
            {
                return ex.Code!;
            }
        })));

        Assert.Equal(["eCommerce:Sales:0010", "ok"], ketQua.Order(StringComparer.Ordinal));
        Assert.Equal(1, ha.CongHoan.SoLanHoan);
        Assert.Equal("1|50000|1|50000|1|1", await TienAsync(p.PhieuId, p.GiaoDichId));
    }

    // ── Cổng từ chối / không rõ ───────────────────────────────────────────────────────────────────

    [Fact]
    public async Task W302f_cong_tu_choi_co_ma__NEM_Return_0016__DB_da_commit_Failed()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await using var cong = await BatCongAsync(CongTra(daHoan: false, "94"));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(1, 200_000m))));

        Assert.Equal(("eCommerce:Return:0016", "94"), (loi.Code, loi.Data["failureCode"]));
        Assert.Equal("2|0|94|-|-", await LanHoanAsync(p.PhieuId));
        Assert.Equal("2", await DongCongAsync(p.GiaoDichId!.Value));
        Assert.Equal("4|0", await TrucTienAsync(p.PhieuId));
        Assert.Equal("1|0|1|0|0|0", await TienAsync(p.PhieuId, p.GiaoDichId));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task W302f_TC51_iii_cong_tra_khong_ma_khong_loi__Return_0009__Unknown__hoan_tay_bi_chan(string? ma)
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await using var cong = await BatCongAsync(CongTra(daHoan: false, ma));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(1, 200_000m))));

        Assert.Equal("eCommerce:Return:0009", loi.Code);
        Assert.Equal("3|0|-|-|-", await LanHoanAsync(p.PhieuId));
        Assert.Equal("3", await DongCongAsync(p.GiaoDichId!.Value));        // `KhongXacDinh`, không phải `TuChoi`
        Assert.Equal("5|0", await TrucTienAsync(p.PhieuId));
        var tay = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(2, 1_000m))));
        Assert.Equal("eCommerce:Sales:0010", tay.Code);
        Assert.Equal("1|0|1|0|0|0", await TienAsync(p.PhieuId, p.GiaoDichId));
        Assert.Equal(1, ha.CongHoan.SoLanHoan);
    }

    // ── TC-51 (iv): UoW 2 hỏng, job đối soát ──────────────────────────────────────────────────────

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task W302f_TC51_iv_UoW2_hong__Return_0009__dong_giu_Processing__job_dua_ve_ket_qua_cua_PayRefunds(bool congDaTra)
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await using var cong = await BatCongAsync(
            congDaTra ? CongTra(daHoan: true, "00", "VNP-" + Guid.NewGuid().ToString("N")[..12]) : CongTra(daHoan: false, "94"));

        await using (await HongGhiKetQuaAsync())
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(1, 200_000m))));

            Assert.Equal("eCommerce:Return:0009", loi.Code);      // cổng từ chối cũng không được ra `0016` khi chưa ghi được
            Assert.StartsWith("0|0|-|", await LanHoanAsync(p.PhieuId), StringComparison.Ordinal);
            Assert.Equal(congDaTra ? "1" : "2", await DongCongAsync(p.GiaoDichId!.Value));
            Assert.Equal("2|0", await TrucTienAsync(p.PhieuId));

            // Job cũng không ghi được: báo lỗi, không đổi gì.
            await LuiGioGuiAsync(p.PhieuId, 20);
            Assert.Equal(1, await ChayJobAsync());
            Assert.Equal("2|0", await TrucTienAsync(p.PhieuId));
        }

        Assert.Equal(0, await ChayJobAsync());

        Assert.StartsWith(congDaTra ? "1|0|-|VNP-" : "2|0|94|", await LanHoanAsync(p.PhieuId), StringComparison.Ordinal);
        Assert.Equal(congDaTra ? "3|200000" : "4|0", await TrucTienAsync(p.PhieuId));
        Assert.Equal(congDaTra ? "1|200000|1|200000|1|1" : "1|0|1|0|0|0", await TienAsync(p.PhieuId, p.GiaoDichId));
        Assert.Equal(2L, await DemLichSuAsync(p.PhieuId, "Refund"));
        Assert.Equal(1, ha.CongHoan.SoLanHoan);
        Assert.Equal("Reconciliation", await DocAsync("""
            select "ActorType" from "OrdReturnHistory" where "ReturnId" = $1 and "Axis" = 'Refund' and "ReasonCode" = 'KET_QUA_CONG'
            """, p.PhieuId));
    }

    [Fact]
    public async Task W302f_hai_tenant__job_xu_ly_tung_tenant__ma_tuong_quan_rieng__ActorType_Reconciliation()
    {
        var dau = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        _giuPhieuCu = true;
        var sau = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await using var cong = await BatCongAsync();

        await using (await HongGhiKetQuaAsync())
        {
            foreach (var p in new[] { dau, sau })
            {
                CongHoanDat(CongTra(daHoan: true, "00", "VNP-" + Guid.NewGuid().ToString("N")[..12]));
                await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(1, 200_000m))));
            }
        }

        foreach (var p in new[] { dau, sau })
        {
            var tenant = Guid.NewGuid();
            foreach (var sql in new[]
                     {
                         """update "OrdReturns" set "TenantId" = $2 where "Id" = $1""",
                         """update "OrdReturnLines" set "TenantId" = $2 where "ReturnId" = $1""",
                         """update "OrdReturnHistory" set "TenantId" = $2 where "ReturnId" = $1""",
                         """update "OrdRefunds" set "TenantId" = $2 where "ReturnId" = $1"""
                     })
            {
                await DocAsync(sql, p.PhieuId, tenant);
            }

            await DocAsync("""update "PayTransactions" set "TenantId" = $2 where "Id" = $1""", p.GiaoDichId!, tenant);
            await DocAsync("""update "PayRefunds" set "TenantId" = $2 where "PaymentTransactionId" = $1""", p.GiaoDichId!, tenant);
            await LuiGioGuiAsync(p.PhieuId, 20);
        }

        Assert.Equal(0, await ChayJobAsync());

        var ma = new List<string>();
        foreach (var p in new[] { dau, sau })
        {
            Assert.Equal("3|200000", await TrucTienAsync(p.PhieuId));
            var dong = (string)(await DocAsync("""
                select concat_ws('|', "ActorType", "CorrelationId") from "OrdReturnHistory"
                where "ReturnId" = $1 and "Axis" = 'Refund' and "ReasonCode" = 'KET_QUA_CONG'
                """, p.PhieuId))!;
            Assert.StartsWith("Reconciliation|", dong, StringComparison.Ordinal);
            ma.Add(dong.Split('|')[1]);
        }

        Assert.All(ma, x => Assert.Matches("^[0-9a-f]{32}$", x));
        Assert.NotEqual(ma[0], ma[1]);
        Assert.Equal(2L, await DocAsync("""select count(*) from "MsgIdempotencyRecords" where "Scope" = 'RefundReconcile'"""));
    }

    // ── Người dùng ngắt kết nối giữa lúc gọi cổng ─────────────────────────────────────────────────

    /// <summary>Dựng một request thật cho `ICancellationTokenProvider` của Host, huỷ nó trong lúc lệnh hoàn đang ở cổng.</summary>
    private async Task VoiRequestBiHuyAsync(Func<Task> viec, string maHoan)
    {
        var accessor = ha.Di.GetRequiredService<IHttpContextAccessor>();
        using var huy = new CancellationTokenSource();
        using var scope = ha.Di.CreateScope();
        CongHoanDat(() =>
        {
            huy.Cancel();
            return Task.FromResult(new RefundResult { DaHoanThat = true, MaPhanHoi = "00", MaGiaoDichHoan = maHoan });
        });
        accessor.HttpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider, RequestAborted = huy.Token };
        try
        {
            await viec();
        }
        catch (OperationCanceledException)
        {
            // Khách đã đi: phần việc của UoW bao ngoài (ghi cache) được phép bỏ. Điều phải giữ là dữ liệu, kiểm ở ca gọi.
        }
        finally
        {
            accessor.HttpContext = null;
        }

        Assert.True(huy.IsCancellationRequested);
    }

    [Fact]
    public async Task W302f_request_bi_huy_luc_goi_cong__app_service_van_ghi_ket_qua()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await using var cong = await BatCongAsync();
        var maHoan = "VNP-" + Guid.NewGuid().ToString("N")[..12];

        await VoiRequestBiHuyAsync(() => GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(1, 200_000m))), maHoan);

        Assert.Equal($"1|0|-|{maHoan}|-", await LanHoanAsync(p.PhieuId));
        Assert.Equal("1|200000|1|200000|1|1", await TienAsync(p.PhieuId, p.GiaoDichId));
    }

    /// <summary>Lưới của chính port: bên gọi không đổi token thì kết quả của cổng vẫn được ghi.</summary>
    [Fact]
    public async Task W302f_request_bi_huy_luc_goi_cong__port_van_ghi_PayRefunds()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await using var cong = await BatCongAsync();
        var dongHoan = await TrongUowAsync(sp => sp.GetRequiredService<IPaymentRefundPort>().PrepareAsync(new GatewayRefundRequest
        {
            PaymentTransactionId = p.GiaoDichId!.Value, Amount = 200_000m, Currency = "VND", Reason = "RMA:qa", PerformedBy = "qa"
        }));
        PaymentRefundOutcomeDto? kq = null;

        await VoiRequestBiHuyAsync(async () =>
        {
            using var scope = ha.Di.CreateScope();
            kq = await scope.ServiceProvider.GetRequiredService<IPaymentRefundPort>().ExecuteAsync(dongHoan);
        }, "VNP-" + Guid.NewGuid().ToString("N")[..12]);

        Assert.Equal(PaymentRefundOutcomeStatus.Succeeded, kq!.Status);
        Assert.Equal("1", await DongCongAsync(p.GiaoDichId!.Value));
        Assert.Equal(200_000L, await DocAsync("""select "RefundedAmount"::bigint from "PayTransactions" where "Id" = $1""", p.GiaoDichId!));
    }

    // ── TC-19 (iii)(iv), TC-51 (v), TC-54 (ii), TC-56 (ii), quyền ─────────────────────────────────

    [Fact]
    public async Task W302f_TC19_iii_iv_TC51_v_het_luot_cong__hoan_tay_mot_phan_roi_qua_cong_NEM_Return_0010__hoan_tay_du()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await using var cong = await BatCongAsync(CongTra(daHoan: false, "94"));
        for (var lan = 1; lan <= 3; lan++)
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(lan, 1_000m))));
            Assert.Equal("eCommerce:Return:0016", loi.Code);
        }

        await GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(4, 50_000m, "UNC-4")));
        var het = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(5, 1_000m))));

        Assert.Equal("eCommerce:Return:0010", het.Code);
        Assert.Equal(3, ha.CongHoan.SoLanHoan);
        Assert.Equal("Succeeded", (await GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(5, 150_000m, "UNC-5")))).RefundStatus);
        Assert.Equal("5|200000|5|200000|2|2", await TienAsync(p.PhieuId, p.GiaoDichId));
        Assert.Equal(2L, await DocAsync("""select count(*) from "OrdRefunds" where "ReturnId" = $1 and "Method" = 1""", p.PhieuId));
    }

    [Fact]
    public async Task W302f_TC51_v_da_hoan_tay_mot_phan__hoan_not_qua_cong__dong_cu_giu_Manual()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(1, 50_000m, "UNC-1")));
        var maHoan = "VNP-" + Guid.NewGuid().ToString("N")[..12];
        await using var cong = await BatCongAsync(CongTra(daHoan: true, "00", maHoan));

        var dto = await GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(2, 150_000m)));

        Assert.Equal(("Succeeded", 200_000m), (dto.RefundStatus, dto.RefundedAmount));
        Assert.Equal($"1|1|-|-|UNC-1;1|0|-|{maHoan}|-", await LanHoanAsync(p.PhieuId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public async Task W302f_TC56_ii_giao_dich_con_lan_hoan_chua_ro__NEM_Payment_0011__0_ghi__0_lenh_hoan(int trangThai)
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await DocAsync("""
            insert into "PayRefunds" ("Id","PaymentTransactionId","RefundRequestId","Amount","Reason","PerformedBy","Status","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
            values (gen_random_uuid(), $1, 'RF001', 10000, 'goi thang', 'qa', $2, '{}', 'x', now(), false)
            """, p.GiaoDichId!, trangThai);
        await using var cong = await BatCongAsync();

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(1, 1_000m))));

        Assert.Equal("eCommerce:Payment:0011", loi.Code);
        Assert.Equal("0|0|1|0|0|0", await TienAsync(p.PhieuId, p.GiaoDichId));
        Assert.Equal("1|0", await TrucTienAsync(p.PhieuId));
        Assert.Equal(0, ha.CongHoan.SoLanHoan);
    }

    [Fact]
    public async Task W302f_TC54_ii_phieu_cu_sai_tien__NEM_Sales_0010__0_lenh_hoan()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await DocAsync("""update "OrdReturnLines" set "OrderTaxAllocatedSnapshot" = null where "ReturnId" = $1""", p.PhieuId);
        await using var cong = await BatCongAsync();

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(1, 1_000m))));

        Assert.Equal("eCommerce:Sales:0010", loi.Code);
        Assert.Equal("0|0|0|0|0|0", await TienAsync(p.PhieuId, p.GiaoDichId));
        Assert.Equal(0, ha.CongHoan.SoLanHoan);
    }

    [Theory]
    [InlineData(eCommerceConsts.Permissions.Orders.ReturnRefundManual, false)]
    [InlineData(eCommerceConsts.Permissions.Payments.Refund, true)]
    public async Task W302f_quyen_hoan_qua_cong__chi_Payments_Refund(string quyen, bool duoc)
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        var nguoiId = Guid.NewGuid();
        foreach (var q in new[] { "eCommerce.Orders", quyen })
        {
            await DocAsync("""
                insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey") values (gen_random_uuid(), null, $1, 'U', $2)
                """, q, nguoiId.ToString());
        }

        await using var cong = await BatCongAsync();
        using var scope = ha.Di.CreateScope();
        var nguoi = new ClaimsPrincipal(new ClaimsIdentity([new Claim(AbpClaimTypes.UserId, nguoiId.ToString())], "qa-w302f"));
        using var _ = scope.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>().Change(nguoi);
        var sut = scope.ServiceProvider.GetRequiredService<IOrderReturnAppService>();
        Task<OrderReturnDto> Hoan1() => sut.HoanQuaCongAsync(p.PhieuId, QuaCong(1, 1_000m));

        if (duoc)
        {
            Assert.Equal("Pending", (await Hoan1()).RefundStatus);
            Assert.Equal(1, ha.CongHoan.SoLanHoan);
        }
        else
        {
            await Assert.ThrowsAsync<Volo.Abp.Authorization.AbpAuthorizationException>(Hoan1);
            Assert.Equal("0|0|0|0|0|0", await TienAsync(p.PhieuId, p.GiaoDichId));
            Assert.Equal(0, ha.CongHoan.SoLanHoan);
        }
    }
}
