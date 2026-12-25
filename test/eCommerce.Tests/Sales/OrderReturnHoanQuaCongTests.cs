using System.Reflection;
using System.Text.RegularExpressions;
using eCommerce.Orders;
using eCommerce.PaymentHub;
using eCommerce.Sales;
using eCommerce.Sales.Dtos;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Uow;

namespace eCommerce.Tests.Sales;

/// <summary>
/// `SAL-006` lát `W30-2f` — hoàn **qua cổng** (`SAL-006-arch` §5.6, `D-670`): TC-14, TC-17, TC-19, TC-50, TC-51, TC-54 (ii),
/// TC-56 (ii). Commit thật, CHECK/unique và việc đọc bằng kết nối khác đo ở `eCommerce.IntegrationTests`.
/// </summary>
public class OrderReturnHoanQuaCongTests
{
    private const string Sales0010 = "eCommerce:Sales:0010";

    /// <summary>Thao tác NÉM đúng mã, không ghi gì và **không** gửi lệnh hoàn nào.</summary>
    private static async Task<BusinessException> NemKhongGhiAsync(BoHoanQuaCong bo, string ma, int lan = 1, decimal soTien = 1_000m)
    {
        var truoc = (bo.P.RefundStatus, bo.P.RefundedAmount, bo.P.Version, bo.LanHoan.SoLanChen, bo.LichSu.SoLanChen,
            bo.SuKien.DaPhat.Count, bo.Cong.DaChuanBi.Count, bo.Cong.DaGui.Count);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.HoanCongAsync(lan, soTien));

        Assert.Equal(ma, loi.Code);
        Assert.Equal(truoc, (bo.P.RefundStatus, bo.P.RefundedAmount, bo.P.Version, bo.LanHoan.SoLanChen, bo.LichSu.SoLanChen,
            bo.SuKien.DaPhat.Count, bo.Cong.DaChuanBi.Count, bo.Cong.DaGui.Count));
        return loi;
    }

    // ── TC-51 (i): cờ tắt mặc định ────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    [InlineData("")]
    [InlineData("khong-doc-duoc")]
    public async Task TC51_i_co_tat_hoac_khong_doc_duoc__NEM_Return_0015__0_ghi__0_loi_goi_cong(string? bat)
    {
        using var bo = new BoHoanQuaCong(bat: bat);

        await NemKhongGhiAsync(bo, "eCommerce:Return:0015");

        Assert.Equal((0, 0), (bo.Cong.SoLanDocSoDu, bo.Uow.LanBegin.Count));
        Assert.Empty(bo.Khoa.TenDaXin);
    }

    // ── TC-58 (`D-681`), BR-SAL-006-001/009: phiếu chưa duyệt không hoàn, ở tầng dịch vụ ─────────────

    /// <summary>
    /// Shop tắt `Returns.RequireGoodsReceipt` (`false`) nên không còn phép kiểm hàng nào chặn hộ: chỉ còn điều kiện "đã duyệt".
    /// (i) hoàn tay, (ii) qua cổng: 0 `OrdRefunds`, 0 lời gọi cổng; (iv) cũng phiếu đó, duyệt rồi thì hoàn được.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC58_i_ii_iv_phieu_Requested__NEM_Sales_0010__0_OrdRefunds__duyet_roi_hoan_duoc(bool quaCong)
    {
        using var bo = new BoHoanQuaCong(doiNhanHang: "false", daDuyet: false);
        Task Hoan() => quaCong ? bo.HoanCongAsync(1, 200_000m) : bo.HoanTayAsync(1, 200_000m);

        var loi = await Assert.ThrowsAsync<BusinessException>(Hoan);

        Assert.Equal(Sales0010, loi.Code);
        Assert.Contains("chưa được duyệt", (string)loi.Data["lyDo"]!, StringComparison.Ordinal);
        Assert.Equal((0, 0), (bo.LanHoan.SoLanChen, bo.LichSu.SoLanChen));
        Assert.Equal((0, 0, 0, 0), (bo.Cong.DaChuanBi.Count, bo.Cong.DaGui.Count, bo.Cong.DaGhi.Count, bo.SuKien.DaPhat.Count));
        Assert.Equal(
            (ReturnLifecycleStatus.Requested, ReturnRefundStatus.Pending, 0m, 0),
            (bo.P.Status, bo.P.RefundStatus, bo.P.RefundedAmount, bo.P.Version));

        bo.P.Duyet("Staff", BoHoanQuaCong.Ai);
        await Hoan();

        Assert.Equal((ReturnRefundStatus.Succeeded, 200_000m), (bo.P.RefundStatus, bo.P.RefundedAmount));
        Assert.Single(bo.LanHoan.TatCa);
    }

    /// <summary>TC-58 (iii): chốt tiền hoàn không chi tiền nên không đòi phiếu đã duyệt.</summary>
    [Fact]
    public async Task TC58_iii_phieu_Requested__chot_tien_hoan_van_duoc__0_OrdRefunds()
    {
        using var bo = new BoHoanQuaCong(doiNhanHang: "false", daDuyet: false);

        using (var u = bo.Uow.MoUowNgoai())
        {
            var dto = await bo.Sut.ChotTienHoanAsync(bo.P.Id, new ChotTienHoanInput { LyDo = "Khách bỏ" });
            await u.CompleteAsync();
            Assert.Equal("NotRequired", dto.RefundStatus);
        }

        Assert.Equal(ReturnLifecycleStatus.Requested, bo.P.Status);
        Assert.Empty(bo.LanHoan.TatCa);
    }

    /// <summary>`Returns.MaxRefundAttempts` quá lớn thì kẹp về trần, không ép kiểu tràn số.</summary>
    [Fact]
    public async Task Tran_so_lan_hoan_qua_lon__khong_tran_so__van_hoan_duoc()
    {
        using var bo = new BoHoanQuaCong(toiDa: "99999999999");

        Assert.Equal("Succeeded", (await bo.HoanCongAsync(1, 200_000m)).RefundStatus);
    }

    // ── Đường thành công: hai UoW, cổng ở giữa ────────────────────────────────────────────────────

    [Fact]
    public async Task TC51_ii_luc_gui_lenh__UoW1_da_commit__khong_con_UoW_nao_mo__dong_Processing()
    {
        using var bo = new BoHoanQuaCong();
        (int Commit, bool CoUow, OrderRefundStatus Dong, ReturnRefundStatus Phieu, int SoLichSu) thay = default;
        bo.Cong.KhiGui = () => thay = (bo.SoLanCommit, bo.Uow.Current is not null, bo.Lan(1).Status, bo.P.RefundStatus, bo.LichSuTien.Count);

        await bo.HoanCongAsync(1, 200_000m);

        Assert.Equal((1, false, OrderRefundStatus.Processing, ReturnRefundStatus.Processing, 1), thay);
        // Đúng hai UoW giao dịch, cả hai `requiresNew`.
        Assert.Equal([(true, true), (true, true)], bo.Uow.LanBegin);
        Assert.Equal(2, bo.SoLanCommit);
    }

    [Fact]
    public async Task Cong_da_tra_tien__phieu_Succeeded__dong_Original__lich_su_su_kien_metric__Execute_dung_1_lan()
    {
        using var bo = new BoHoanQuaCong();
        bo.Cong.SoDu!.RefundedAmount = 0m;

        var dto = await bo.HoanCongAsync(1, 200_000m);

        Assert.Equal(("Succeeded", 200_000m, 1), (dto.RefundStatus, dto.RefundedAmount, dto.LastRefundAttemptNo));
        var lan = bo.Lan(1);
        Assert.Equal(
            (OrderRefundStatus.Succeeded, ReturnRefundMethod.Original, "VNP-RF", (string?)null, "vnpay", (Guid?)bo.Cong.IdDaChuanBi[0], "corr-2f"),
            (lan.Status, lan.Method, lan.ProviderRefundId, lan.EvidenceReference, lan.ProviderCode, lan.PaymentRefundId, lan.CorrelationId));
        Assert.Equal(bo.Cong.SoDu.PaymentTransactionId, lan.PaymentTransactionId);
        Assert.Equal(ReturnRefundMethod.Original, bo.P.RefundMethod);
        Assert.Equal([bo.Cong.IdDaChuanBi[0]], bo.Cong.DaGui);

        var yeuCau = Assert.Single(bo.Cong.DaChuanBi);
        Assert.Equal(("RMA:RT-1", "qa", 200_000m, "VND", "corr-2f", bo.Cong.SoDu.PaymentTransactionId),
            (yeuCau.Reason, yeuCau.PerformedBy, yeuCau.Amount, yeuCau.Currency, yeuCau.CorrelationId, yeuCau.PaymentTransactionId));

        Assert.Equal(
            [(1, 2, "Staff", (Guid?)BoHoanQuaCong.Ai, "HOAN_QUA_CONG", (string?)null), (2, 3, "PaymentGateway", null, "KET_QUA_CONG", "vnpay")],
            bo.LichSuTien.Select(x => (x.FromStatus, x.ToStatus, x.ActorType, x.ActorId, x.ReasonCode!, x.ReasonText)));
        Assert.Equal(["HoanTien"], bo.SuKien.DaPhat.Select(x => x.Ten));
        Assert.Equal(bo.LichSuTien[1].EventId, bo.SuKien.DaPhat[0].Moc.EventId);
        Assert.Equal(["sales_refunded_minor_units_total|channel=web,result=succeeded|200000"], bo.Metric);
    }

    [Fact]
    public async Task So_tien_lam_tron__so_gui_cong_bang_so_ghi()
    {
        using var bo = new BoHoanQuaCong();

        await bo.HoanCongAsync(1, 1_000.5m);

        Assert.Equal((1_001m, 1_001m, 1_001m), (Assert.Single(bo.Cong.DaChuanBi).Amount, bo.Lan(1).Amount, bo.P.RefundedAmount));
    }

    /// <summary>Cổng nói đã trả mà không kèm mã hoàn: vẫn ghi được, bằng chứng trỏ về dòng `PayRefunds` (`D-671` (5)).</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Cong_da_tra_ma_khong_kem_ma_hoan__bang_chung_PayRefunds_id(string? maHoan)
    {
        using var bo = new BoHoanQuaCong();
        bo.Cong.MaHoanCong = maHoan;

        await bo.HoanCongAsync(1, 200_000m);

        var lan = bo.Lan(1);
        Assert.Equal((null, $"PayRefunds:{bo.Cong.IdDaChuanBi[0]}"), (lan.ProviderRefundId, lan.EvidenceReference));
    }

    [Fact]
    public async Task TC50_hoan_mot_phan__Pending__lan_sau_du__Succeeded__moi_lan_mot_lenh()
    {
        using var bo = new BoHoanQuaCong();

        Assert.Equal("Pending", (await bo.HoanCongAsync(1, 50_000m)).RefundStatus);
        Assert.Equal("Succeeded", (await bo.HoanCongAsync(2, 150_000m)).RefundStatus);

        Assert.Equal(200_000m, bo.P.RefundedAmount);
        Assert.Equal(bo.Cong.IdDaChuanBi, bo.Cong.DaGui);
        Assert.Equal(2, bo.Cong.DaGui.Count);
        Assert.NotEqual(bo.Lan(1).IdempotencyKey, bo.Lan(2).IdempotencyKey);
    }

    // ── Cổng từ chối rõ ⇒ commit `Failed` rồi NÉM 0016 ────────────────────────────────────────────

    [Fact]
    public async Task Cong_tu_choi_co_ma__ghi_Failed_va_commit_roi_NEM_Return_0016()
    {
        using var bo = new BoHoanQuaCong();
        bo.Cong.KetQua = PaymentRefundOutcomeStatus.Failed;
        bo.Cong.MaLoiCong = "94";

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.HoanCongAsync(1, 200_000m));

        Assert.Equal("eCommerce:Return:0016", loi.Code);
        Assert.Equal((bo.P.Id, 1, "94"), ((Guid)loi.Data["returnId"]!, (int)loi.Data["attemptNo"]!, (string)loi.Data["failureCode"]!));
        Assert.Contains("tiền chưa ra", (string)loi.Data["lyDo"]!, StringComparison.Ordinal);
        Assert.Equal(2, bo.SoLanCommit);                                       // cả UoW 2 đã commit trước khi ném
        Assert.Equal((OrderRefundStatus.Failed, "94"), (bo.Lan(1).Status, bo.Lan(1).FailureCode));
        Assert.Equal((ReturnRefundStatus.Failed, 0m), (bo.P.RefundStatus, bo.P.RefundedAmount));
        Assert.Empty(bo.SuKien.DaPhat);
        Assert.Equal(["sales_refunded_minor_units_total|channel=web,result=failed|200000"], bo.Metric);
    }

    /// <summary>Miền không tự bịa mã: `Failed` thiếu mã của cổng ⇒ NÉM `Sales:0010` (`D-670` (4)).</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void GhiKetQuaCong_Failed_thieu_ma__NEM_Sales_0010__dong_giu_Processing(string? ma)
    {
        using var bo = new BoHoanQuaCong();
        var lan = DongQuaCong(bo);

        var loi = Assert.Throws<BusinessException>(
            () => lan.GhiKetQuaCong(new KetQuaHoanQuaCong(OrderRefundStatus.Failed, FailureCode: ma)));

        Assert.Equal(Sales0010, loi.Code);
        Assert.Equal((OrderRefundStatus.Processing, (string?)null), (lan.Status, lan.FailureCode));
    }

    // ── Chưa rõ / không ghi được ⇒ 0009, không bao giờ `Failed` ───────────────────────────────────

    [Fact]
    public async Task TC51_iii_cong_chua_ro__DB_giu_Unknown_va_NEM_Return_0009()
    {
        using var bo = new BoHoanQuaCong();
        bo.Cong.KetQua = PaymentRefundOutcomeStatus.Unknown;

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.HoanCongAsync(1, 200_000m));

        Assert.Equal("eCommerce:Return:0009", loi.Code);
        Assert.Equal(2, bo.SoLanCommit);
        Assert.Equal((OrderRefundStatus.Unknown, ReturnRefundStatus.Unknown, 0m), (bo.Lan(1).Status, bo.P.RefundStatus, bo.P.RefundedAmount));
        Assert.Empty(bo.SuKien.DaPhat);
        Assert.Equal(
            [
                "sales_refunded_minor_units_total|channel=web,result=unknown|200000",
                "sales_refund_unknown_total|channel=web,result=unknown|1"
            ],
            bo.Metric);
    }

    [Theory]
    [InlineData(typeof(TimeoutException))]
    [InlineData(typeof(OperationCanceledException))]
    [InlineData(typeof(InvalidOperationException))]
    public async Task Port_NEM_khi_gui__NEM_Return_0009__dong_giu_Processing__khong_Failed__khong_gui_lai(Type kieu)
    {
        using var bo = new BoHoanQuaCong();
        bo.Cong.NemKhiGui = (Exception)Activator.CreateInstance(kieu)!;

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.HoanCongAsync(1, 200_000m));

        Assert.Equal("eCommerce:Return:0009", loi.Code);
        Assert.Null(loi.InnerException);                     // bộ lọc ở Host không được đổi mã thành `Db:*`
        Assert.Single(bo.Cong.DaGui);
        Assert.Equal((OrderRefundStatus.Processing, ReturnRefundStatus.Processing), (bo.Lan(1).Status, bo.P.RefundStatus));
        Assert.Single(bo.LichSuTien);
        Assert.Empty(bo.Metric);
    }

    [Theory]
    [InlineData(PaymentRefundOutcomeStatus.Succeeded)]
    [InlineData(PaymentRefundOutcomeStatus.Failed)]
    [InlineData(PaymentRefundOutcomeStatus.Unknown)]
    public async Task UoW2_commit_hong__luon_NEM_Return_0009__du_cong_noi_gi__khong_gui_lai(PaymentRefundOutcomeStatus congNoi)
    {
        using var bo = new BoHoanQuaCong();
        bo.Cong.KetQua = congNoi;
        bo.Cong.MaLoiCong = "94";
        var soCommit = 0;
        bo.Uow.KhiCommit = () =>
        {
            if (++soCommit == 2)
            {
                throw new InvalidOperationException("DB hỏng lúc ghi kết quả");
            }
        };

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.HoanCongAsync(1, 200_000m));

        Assert.Equal("eCommerce:Return:0009", loi.Code);
        Assert.Null(loi.InnerException);
        Assert.Single(bo.Cong.DaGui);
        Assert.Empty(bo.Metric);                             // UoW 2 không commit ⇒ không đếm
    }

    /// <summary>UoW 1 hỏng ⇒ chưa gửi lệnh nào.</summary>
    [Fact]
    public async Task UoW1_commit_hong__khong_gui_lenh_hoan()
    {
        using var bo = new BoHoanQuaCong();
        bo.Uow.LoiKhiCommit.Enqueue(new InvalidOperationException("commit hỏng"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => bo.HoanCongAsync(1, 200_000m));

        Assert.Empty(bo.Cong.DaGui);
    }

    // ── Ghi kết quả lần hai ───────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(OrderRefundStatus.Succeeded)]
    [InlineData(OrderRefundStatus.Failed)]
    [InlineData(OrderRefundStatus.Unknown)]
    public async Task Ghi_ket_qua_lan_hai__NEM_Sales_0010__khong_cong_doi(OrderRefundStatus lanHai)
    {
        using var bo = new BoHoanQuaCong();
        await bo.HoanCongAsync(1, 50_000m);
        var truoc = (bo.P.RefundedAmount, bo.P.RefundStatus, bo.P.Version, bo.LichSu.SoLanChen, bo.SuKien.DaPhat.Count, bo.Metric.Count);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GhiTrongUowAsync(
            bo, bo.Lan(1).Id, new KetQuaHoanQuaCong(lanHai, "VNP-KHAC", "94")));

        Assert.Equal(Sales0010, loi.Code);
        Assert.Equal(truoc, (bo.P.RefundedAmount, bo.P.RefundStatus, bo.P.Version, bo.LichSu.SoLanChen, bo.SuKien.DaPhat.Count, bo.Metric.Count));
        Assert.Equal((50_000m, "VNP-RF"), (bo.P.RefundedAmount, bo.Lan(1).ProviderRefundId));
    }

    /// <summary>Dòng hoàn tay không bao giờ nhận "kết quả của cổng".</summary>
    [Fact]
    public async Task Ghi_ket_qua_len_dong_hoan_tay__NEM_Sales_0010()
    {
        using var bo = new BoHoanQuaCong();
        await bo.HoanTayAsync(1, 50_000m);
        BoHoanQuaCong.Dat(bo.Lan(1), nameof(OrderRefund.Status), OrderRefundStatus.Processing);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GhiTrongUowAsync(
            bo, bo.Lan(1).Id, new KetQuaHoanQuaCong(OrderRefundStatus.Succeeded, "VNP")));

        Assert.Equal(Sales0010, loi.Code);
        Assert.Equal(50_000m, bo.P.RefundedAmount);
    }

    [Fact]
    public async Task Ghi_ket_qua_cua_lan_hoan_thuoc_phieu_khac__NEM_Sales_0010()
    {
        using var bo = new BoHoanQuaCong();
        var lan = DongQuaCong(bo);
        BoHoanQuaCong.Dat(lan, nameof(OrderRefund.ReturnId), Guid.NewGuid());
        bo.LanHoan.Them(lan);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GhiTrongUowAsync(
            bo, lan.Id, new KetQuaHoanQuaCong(OrderRefundStatus.Succeeded, "VNP")));

        Assert.Equal(Sales0010, loi.Code);
        Assert.Equal(0m, bo.P.RefundedAmount);
    }

    // ── attemptNo, lần hoàn chưa rõ (TC-17, D-657) ────────────────────────────────────────────────

    [Theory]
    [InlineData(1)]     // gửi lại đúng số vừa dùng: khác hoàn tay, vẫn NÉM
    [InlineData(3)]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Sai_so_lan__NEM_Sales_0010__lenh_hoan_chi_gui_1_lan(int lan)
    {
        using var bo = new BoHoanQuaCong();
        await bo.HoanCongAsync(1, 50_000m);

        await NemKhongGhiAsync(bo, Sales0010, lan, 50_000m);

        Assert.Single(bo.Cong.DaGui);
    }

    [Theory]
    [InlineData(PaymentRefundOutcomeStatus.Unknown)]
    [InlineData(null)]                                   // lần trước đang `Processing`
    public async Task TC17_lan_truoc_chua_ro__hoan_lai_qua_cong_va_hoan_tay_deu_NEM_Sales_0010(PaymentRefundOutcomeStatus? ketQua)
    {
        using var bo = new BoHoanQuaCong();
        if (ketQua is { } k)
        {
            bo.Cong.KetQua = k;
        }
        else
        {
            bo.Cong.NemKhiGui = new TimeoutException();
        }

        await Assert.ThrowsAsync<BusinessException>(() => bo.HoanCongAsync(1, 50_000m));
        bo.Cong.NemKhiGui = null;
        bo.Cong.KetQua = PaymentRefundOutcomeStatus.Succeeded;

        await NemKhongGhiAsync(bo, Sales0010, lan: 2);
        Assert.Equal(Sales0010, (await Assert.ThrowsAsync<BusinessException>(() => bo.HoanTayAsync(2, 1_000m))).Code);
        Assert.Single(bo.Cong.DaGui);
        Assert.Empty(bo.Cong.DaGhi);
        Assert.False(ReturnRefundStateMachine.CoCanh(ReturnRefundStatus.Unknown, ReturnRefundStatus.Processing));
    }

    // ── Guard của phiếu và của giao dịch ──────────────────────────────────────────────────────────

    [Fact]
    public async Task TC14_don_chua_thu_tien__NEM_Return_0008__0_ghi()
    {
        using var bo = new BoHoanQuaCong(daThu: null);

        await NemKhongGhiAsync(bo, "eCommerce:Return:0008");
    }

    [Fact]
    public async Task Hai_giao_dich_da_thu__NEM_Payment_0012__0_ghi()
    {
        using var bo = new BoHoanQuaCong();
        bo.Cong.NemKhiDocSoDu = new BusinessException("eCommerce:Payment:0012");

        await NemKhongGhiAsync(bo, "eCommerce:Payment:0012");
    }

    [Fact]
    public async Task TC56_ii_giao_dich_con_lan_hoan_chua_ro__NEM_Payment_0011__0_ghi__0_loi_goi_cong()
    {
        using var bo = new BoHoanQuaCong();
        bo.Cong.NemKhiChuanBi = new BusinessException("eCommerce:Payment:0011");

        await NemKhongGhiAsync(bo, "eCommerce:Payment:0011");
    }

    /// <summary>`D-667`: lần hoàn khác chen vào làm vượt trần giao dịch lúc chuẩn bị ⇒ `Return:0007`.</summary>
    [Fact]
    public async Task Chen_nhau_vuot_tran_giao_dich_luc_chuan_bi__NEM_Return_0007()
    {
        using var bo = new BoHoanQuaCong();
        bo.Cong.NemKhiChuanBi = new BusinessException("eCommerce:Payment:0002");

        await NemKhongGhiAsync(bo, "eCommerce:Return:0007");
    }

    [Theory]
    [InlineData(200_000, 200_001)]     // vượt trần phiếu
    [InlineData(150_000, 150_001)]     // vượt số còn hoàn được của giao dịch
    public async Task Vuot_tran__NEM_Return_0007__khong_chuan_bi(int daThu, int soTien)
    {
        using var bo = new BoHoanQuaCong(daThu: daThu);

        await NemKhongGhiAsync(bo, "eCommerce:Return:0007", soTien: soTien);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.4)]
    public async Task So_tien_lam_tron_bang_0__NEM_Sales_0010(double soTien)
    {
        using var bo = new BoHoanQuaCong();

        await NemKhongGhiAsync(bo, Sales0010, soTien: (decimal)soTien);
    }

    [Theory]
    [InlineData(nameof(OrderReturnLine.OrderDiscountAllocatedSnapshot))]
    [InlineData(nameof(OrderReturnLine.OrderTaxAllocatedSnapshot))]
    public async Task TC54_ii_phieu_cu_sai_tien__NEM_Sales_0010__0_ghi__0_loi_goi_cong(string cotNull)
    {
        using var bo = new BoHoanQuaCong();
        BoHoanQuaCong.Dat(bo.Dong.TatCa.Single(), cotNull, null);

        await NemKhongGhiAsync(bo, Sales0010);

        Assert.Equal(0, bo.Cong.SoLanDocSoDu);
    }

    [Theory]
    [InlineData(ReturnGoodsStatus.Awaiting, "true")]
    [InlineData(ReturnGoodsStatus.PartiallyReceived, "true")]
    [InlineData(ReturnGoodsStatus.NotReturned, "true")]
    [InlineData(ReturnGoodsStatus.NotReturned, "false")]
    public async Task TC55_hang_chua_ve__NEM_Sales_0010__0_ghi__0_loi_goi_cong(ReturnGoodsStatus hang, string doiNhanHang)
    {
        using var bo = new BoHoanQuaCong(hang, doiNhanHang: doiNhanHang);

        await NemKhongGhiAsync(bo, Sales0010);
    }

    // ── TC-19: trần số lần cổng từ chối ───────────────────────────────────────────────────────────

    private static async Task CongTuChoiAsync(BoHoanQuaCong bo, int soLan)
    {
        bo.Cong.KetQua = PaymentRefundOutcomeStatus.Failed;
        bo.Cong.MaLoiCong = "94";
        for (var lan = 1; lan <= soLan; lan++)
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.HoanCongAsync(lan, 1_000m));
            Assert.Equal("eCommerce:Return:0016", loi.Code);
        }

        bo.Cong.KetQua = PaymentRefundOutcomeStatus.Succeeded;
    }

    [Fact]
    public async Task TC19_i_cong_tu_choi_3_lan__lan_4_NEM_Return_0010__khong_goi_cong()
    {
        using var bo = new BoHoanQuaCong();
        await CongTuChoiAsync(bo, 3);

        var loi = await NemKhongGhiAsync(bo, "eCommerce:Return:0010", lan: 4);

        Assert.Equal((3, 3), ((int)loi.Data["soLanHong"]!, (int)loi.Data["toiDa"]!));
    }

    [Fact]
    public async Task TC19_ii_hoan_tay_khong_tinh_vao_tran_qua_cong()
    {
        using var bo = new BoHoanQuaCong();
        for (var lan = 1; lan <= 3; lan++)
        {
            await bo.HoanTayAsync(lan, 1_000m, "UNC-" + lan);
        }

        Assert.Equal("Pending", (await bo.HoanCongAsync(4, 1_000m)).RefundStatus);
    }

    [Fact]
    public async Task TC19_iii_het_luot_cong_roi_hoan_tay_du__Succeeded()
    {
        using var bo = new BoHoanQuaCong();
        await CongTuChoiAsync(bo, 3);

        Assert.Equal("Succeeded", (await bo.HoanTayAsync(4, 200_000m)).RefundStatus);
        Assert.Single(bo.LanHoan.TatCa, x => x.Method == ReturnRefundMethod.Manual);
    }

    /// <summary>Hoàn tay một phần đưa phiếu `Failed` về `Pending`: trần vẫn phải chặn đường qua cổng (`D-657`).</summary>
    [Fact]
    public async Task TC19_iv_hoan_tay_mot_phan_sau_3_lan_hong__qua_cong_van_NEM_Return_0010()
    {
        using var bo = new BoHoanQuaCong();
        await CongTuChoiAsync(bo, 3);
        Assert.Equal("Pending", (await bo.HoanTayAsync(4, 50_000m)).RefundStatus);

        await NemKhongGhiAsync(bo, "eCommerce:Return:0010", lan: 5);
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("khong-phai-so", 3)]
    public async Task TC19_tran_doc_tu_thiet_lap__sai_dinh_dang_thi_mac_dinh_3(string toiDa, int soLan)
    {
        using var bo = new BoHoanQuaCong(toiDa: toiDa);
        await CongTuChoiAsync(bo, soLan);

        await NemKhongGhiAsync(bo, "eCommerce:Return:0010", lan: soLan + 1);
    }

    // ── Quyền, UoW, và "đúng một nơi gửi lệnh hoàn" ───────────────────────────────────────────────

    [Fact]
    public void HoanQuaCong__quyen_Payments_Refund__khong_transaction__khong_route_quy_uoc()
    {
        var method = typeof(OrderReturnAppService).GetMethod(nameof(OrderReturnAppService.HoanQuaCongAsync))!;

        Assert.Equal(eCommerceConsts.Permissions.Payments.Refund, method.GetCustomAttribute<AuthorizeAttribute>()!.Policy);
        Assert.False(method.GetCustomAttribute<UnitOfWorkAttribute>()!.IsTransactional);
        Assert.False(method.GetCustomAttribute<RemoteServiceAttribute>()!.IsEnabled);
    }

    private static Dictionary<string, string> MaNguon()
    {
        var goc = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(goc, "eCommerce.slnx")))
        {
            goc = Path.GetDirectoryName(goc.TrimEnd(Path.DirectorySeparatorChar))!;
        }

        return new[] { "modules", "src" }
            .SelectMany(x => Directory.EnumerateFiles(Path.Combine(goc, x), "*.cs", SearchOption.AllDirectories))
            .Where(f => !Regex.IsMatch(f, @"[\\/](bin|obj|node_modules)[\\/]"))
            .ToDictionary(f => f, File.ReadAllText);
    }

    /// <summary>
    /// `SAL-006-arch` §3.1: `ExecuteAsync` không tự phân biệt được dòng chưa gửi với dòng đã gửi ⇒ cả `modules/**`, `src/**` có đúng
    /// **một** nơi gọi.
    /// </summary>
    [Fact]
    public void Dung_mot_noi_gui_lenh_hoan__job_doi_soat_khong_bao_gio_gui()
    {
        var ma = MaNguon();
        var dungPort = ma.Where(x => x.Value.Contains("IPaymentRefundPort", StringComparison.Ordinal)).ToList();
        Assert.True(dungPort.Count >= 4, "Quét hụt: phải thấy hợp đồng, port, app service và job.");

        var noiGoi = dungPort.SelectMany(x => Regex.Matches(x.Value, @"\w+\??\.ExecuteAsync\(")
            .Select(m => $"{Path.GetFileName(x.Key)}:{m.Value}"));
        Assert.Equal(["OrderReturnAppService.cs:_hoanTien.ExecuteAsync("], noiGoi);
        Assert.Single(ma.Values.SelectMany(x => Regex.Matches(x, @"_hoanTien\.ExecuteAsync\(")));

        var job = ma.Single(x => Path.GetFileName(x.Key) == "ReturnRefundReconcileJob.cs").Value;
        Assert.Contains("_hoanTien.QueryAsync(", job, StringComparison.Ordinal);
        Assert.DoesNotContain("ExecuteAsync(", job, StringComparison.Ordinal);
        Assert.DoesNotContain("PrepareAsync(", job, StringComparison.Ordinal);
        Assert.DoesNotContain("RefundAsync(", job, StringComparison.Ordinal);

        // Lệnh hoàn tới cổng cũng chỉ đi từ hai chỗ đã biết: `PaymentAppService.HoanTienAsync` và port.
        Assert.Equal(["PaymentAppService.cs", "PaymentRefundPort.cs"],
            ma.Where(x => Regex.IsMatch(x.Value, @"\b_cong\.RefundAsync\(")).Select(x => Path.GetFileName(x.Key)).Order(StringComparer.Ordinal));
    }

    // ── Tiện ích ──────────────────────────────────────────────────────────────────────────────────

    /// <summary>Phiếu đang chờ cổng, dòng hoàn `Processing` chưa gửi.</summary>
    private static OrderRefund DongQuaCong(BoHoanQuaCong bo)
    {
        var lan = OrderRefund.QuaCong(
            Guid.NewGuid(), bo.P, 1, 50_000m, new GiaoDichDaHoan(Guid.NewGuid(), Guid.NewGuid(), "vnpay"), "c", DateTime.UtcNow);
        bo.P.BatDauHoanQuaCong();
        return lan;
    }

    private static async Task GhiTrongUowAsync(BoHoanQuaCong bo, Guid lanHoanId, KetQuaHoanQuaCong ketQua)
    {
        using var u = bo.Uow.MoUowNgoai();
        await bo.XuLy.GhiKetQuaHoanQuaCongAsync(bo.P.Id, lanHoanId, ketQua, StatusActorType.Reconciliation, "qa");
        await u.CompleteAsync();
    }
}
