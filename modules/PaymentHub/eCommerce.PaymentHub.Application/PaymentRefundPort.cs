using eCommerce.Kernel.Money;
using eCommerce.PaymentHub.Payments;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Threading;
using Volo.Abp.Uow;

namespace eCommerce.PaymentHub;

/// <inheritdoc cref="IPaymentRefundPort"/>
[RemoteService(IsEnabled = false)]
[ExposeServices(typeof(IPaymentRefundPort))]
public class PaymentRefundPort : IPaymentRefundPort, ITransientDependency
{
    private const int ChoKhoaGiay = 15;

    /// <summary>Trần chờ một lời gọi cổng (`SAL-006` §7.3). Hết giờ ⇒ chưa rõ kết quả, không thử lại.</summary>
    private const int ChoCongGiay = 10;

    private readonly IRepository<PaymentTransaction, Guid> _giaoDich;
    private readonly IRepository<PaymentRefund, Guid> _dongHoanTien;
    private readonly PaymentRefundRecorder _ghi;
    private readonly IPaymentProvider _cong;
    private readonly IAsyncQueryableExecuter _thucThi;
    private readonly IAbpDistributedLock _khoa;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICancellationTokenProvider _huy;
    private readonly ILogger<PaymentRefundPort> _logger;

    public PaymentRefundPort(
        IRepository<PaymentTransaction, Guid> giaoDich,
        IRepository<PaymentRefund, Guid> dongHoanTien,
        PaymentRefundRecorder ghi,
        IPaymentProvider cong,
        IAsyncQueryableExecuter thucThi,
        IAbpDistributedLock khoa,
        IUnitOfWorkManager uow,
        ICancellationTokenProvider huy,
        ILogger<PaymentRefundPort> logger)
    {
        _giaoDich = giaoDich;
        _dongHoanTien = dongHoanTien;
        _ghi = ghi;
        _cong = cong;
        _thucThi = thucThi;
        _khoa = khoa;
        _uow = uow;
        _huy = huy;
        _logger = logger;
    }

    public async Task<RefundableBalanceDto?> GetRefundableAsync(Guid orderId)
    {
        // Đọc bằng phép chiếu: hàm này chưa giữ khoá nên không được để entity cũ nằm lại trong DbContext cho `RecordManualAsync`.
        var daThu = await _thucThi.ToListAsync((await _giaoDich.GetQueryableAsync())
            .Where(x => x.OrderId == orderId && PaymentTransaction.TrangThaiDaThu.Contains(x.Status))
            .Select(x => new RefundableBalanceDto
            {
                PaymentTransactionId = x.Id,
                ProviderCode = x.ProviderCode,
                Currency = x.Currency,
                CollectedAmount = x.Amount,
                RefundedAmount = x.RefundedAmount
            })
            .Take(2));

        return daThu.Count <= 1
            ? daThu.FirstOrDefault()
            : throw new BusinessException(PaymentErrorCodes.NhieuGiaoDichDaThu)
                .WithData("lyDo", "Đơn có nhiều hơn một giao dịch đã thu ⇒ không xác định được hoàn vào giao dịch nào.")
                .WithData("orderId", orderId);
    }

    public async Task<PaymentRefundOutcomeDto> RecordManualAsync(ManualRefundRequest request)
    {
        var gd = await KhoaVaKiemAsync(request);

        var dong = await _ghi.GhiAsync(
            gd, request.Amount, request.Reason, request.PerformedBy, LuatGhiNhanHoanTien.QuyetDinh.GhiDaHoan);

        _logger.LogWarning(
            "HOÀN TAY đã ghi sổ: giao dịch={MerchantReference} · số tiền={SoTien} · đã hoàn tổng={DaHoan} · người={NguoiThucHien} " +
            "· dòng hoàn={MaYeuCau} · correlation={CorrelationId}. [PAY-HOAN-TAY]",
            gd.MerchantReference, request.Amount, gd.RefundedAmount, request.PerformedBy, dong.RefundRequestId, request.CorrelationId);

        return SangKetQua(dong);
    }

    public async Task<Guid> PrepareAsync(GatewayRefundRequest request)
    {
        var gd = await KhoaVaKiemAsync(request);

        // Hoàn tay để `RegisterRefund` chặn vượt trần lúc ghi sổ; ở đây chưa ghi sổ nên phải chặn trước khi tiền ra.
        if (request.Amount > gd.ConHoanDuoc)
        {
            throw new BusinessException(PaymentErrorCodes.HoanVuotSoDaThu)
                .WithData("paymentTransactionId", gd.Id)
                .WithData("conHoanDuoc", gd.ConHoanDuoc).WithData("soTienYeuCau", request.Amount);
        }

        if (!gd.DungDuocDeHoan)
        {
            throw new BusinessException(PaymentErrorCodes.ChuaThuDuocTienKhongHoanDuoc)
                .WithData("paymentTransactionId", gd.Id).WithData("trangThai", gd.Status.ToString());
        }

        var dong = await _ghi.GhiAsync(
            gd, request.Amount, request.Reason, request.PerformedBy, LuatGhiNhanHoanTien.QuyetDinh.ChoXacNhan);

        _logger.LogInformation(
            "CHUẨN BỊ hoàn qua cổng: giao dịch={MerchantReference} · số tiền={SoTien} · người={NguoiThucHien} · dòng hoàn={MaYeuCau} " +
            "· correlation={CorrelationId}. [PAY-HOAN-CHUAN-BI]",
            gd.MerchantReference, request.Amount, request.PerformedBy, dong.RefundRequestId, request.CorrelationId);

        return dong.Id;
    }

    public async Task<PaymentRefundOutcomeDto> ExecuteAsync(Guid paymentRefundId)
    {
        // Người dùng đóng trình duyệt giữa chừng sẽ huỷ mọi lệnh DB của request; lệnh hoàn đã gửi thì kết quả vẫn phải ghi được.
        using var khongHuyTheoRequest = _huy.Use(CancellationToken.None);

        var (gd, dong) = await DocAsync(paymentRefundId);

        // Lưới cuối cho lời gọi lặp: dòng đã mang dấu trả lời của cổng thì chắc chắn đã gửi rồi.
        if (dong.Status != TrangThaiDongHoanTien.ChoXacNhan || dong.ProviderResponseCode is not null)
        {
            _logger.LogError("Dòng hoàn {DongHoanId} đã gửi cổng trước đó ⇒ không gửi lại. [PAY-HOAN-GUI-LAP]", dong.Id);
            return SangKetQua(dong);
        }

        var kq = await GuiLenhHoanAsync(gd, dong);
        var quyetDinh = LuatGhiNhanHoanTien.Quyet(kq);

        // Không có mã phản hồi thì chưa có căn cứ nói cổng đã từ chối (ví dụ phản hồi rỗng): cổng có thể đã trả tiền (`D-670`).
        if (quyetDinh == LuatGhiNhanHoanTien.QuyetDinh.TuChoi && string.IsNullOrWhiteSpace(kq.MaPhanHoi))
        {
            quyetDinh = LuatGhiNhanHoanTien.QuyetDinh.KhongXacDinh;
        }

        // Ghi log TRƯỚC khi ghi DB: DB hỏng thì đây là dấu vết duy nhất của câu trả lời.
        _logger.LogWarning(
            "CỔNG TRẢ LỜI lệnh hoàn: giao dịch={MerchantReference} · dòng hoàn={DongHoanId} · số tiền={SoTien} · kết luận={QuyetDinh} " +
            "· mã phản hồi={MaPhanHoi} · mã giao dịch hoàn={MaHoan} · lỗi={Loi}. [PAY-HOAN-KET-QUA]",
            gd.MerchantReference, dong.Id, dong.Amount, quyetDinh, kq.MaPhanHoi, kq.MaGiaoDichHoan, kq.LoiHaTang ?? kq.LyDoThatBai);

        try
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
            await GiuKhoaDenHetUowAsync(gd.Id);

            var gdMoi = await LayGiaoDichAsync(gd.Id);
            var dongMoi = await LayDongHoanAsync(dong.Id);
            await _ghi.GhiKetQuaCongAsync(
                gdMoi, dongMoi, quyetDinh, kq.MaPhanHoi, kq.MaGiaoDichHoan, kq.LoiHaTang ?? kq.LyDoThatBai);

            await uow.CompleteAsync();
            return SangKetQua(dongMoi);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "KHÔNG GHI ĐƯỢC kết quả hoàn của dòng {DongHoanId} (cổng kết luận {QuyetDinh}) ⇒ dòng còn chưa rõ, cần người đối chiếu, " +
                "CẤM gửi lại. [PAY-HOAN-KHONG-GHI-DUOC]",
                dong.Id, quyetDinh);

            return new PaymentRefundOutcomeDto { PaymentRefundId = dong.Id, Status = PaymentRefundOutcomeStatus.Unknown };
        }
    }

    public async Task<PaymentRefundOutcomeDto> QueryAsync(Guid paymentRefundId)
    {
        var (gd, dong) = await DocAsync(paymentRefundId);

        if (!dong.LaTrangThaiCuoi)
        {
            await HoiCongChiGhiLogAsync(gd, dong);
        }

        return SangKetQua(dong);
    }

    /// <summary>Mọi lỗi ném ra từ cổng, kể cả hết giờ, là "chưa rõ": lệnh có thể đã tới nơi.</summary>
    private async Task<RefundResult> GuiLenhHoanAsync(PaymentTransaction gd, PaymentRefund dong)
    {
        using var hetGio = new CancellationTokenSource(TimeSpan.FromSeconds(ChoCongGiay));

        try
        {
            return await _cong.RefundAsync(gd.MerchantReference, dong.Amount, dong.Reason, gd.ProviderTransactionId, hetGio.Token)
                ?? new RefundResult { LoiHaTang = "Cổng không trả kết quả." };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Cổng NÉM khi nhận lệnh hoàn của dòng {DongHoanId}. [PAY-HOAN-CONG-NEM]", dong.Id);
            return new RefundResult { LoiHaTang = ex.GetType().Name };
        }
    }

    /// <summary>
    /// Trả lời của cổng chỉ vào log cho người đối chiếu, **không** suy ra kết quả hoàn: `querydr` nói về giao dịch gốc, chưa có tài
    /// liệu hay sandbox xác nhận trường nào nói về lần hoàn (`SAL-006-arch` §5.6 (i), (ii)).
    /// </summary>
    private async Task HoiCongChiGhiLogAsync(PaymentTransaction gd, PaymentRefund dong)
    {
        using var hetGio = new CancellationTokenSource(TimeSpan.FromSeconds(ChoCongGiay));

        try
        {
            var kq = await _cong.QueryStatusDetailAsync(gd.MerchantReference, hetGio.Token);

            _logger.LogWarning(
                "ĐỐI CHIẾU lần hoàn chưa rõ: giao dịch={MerchantReference} · dòng hoàn={DongHoanId} · số tiền={SoTien} · cổng trả mã={Ma} " +
                "trạng thái={TrangThai} loại={Loai} số tiền={SoTienCong} ⇒ chưa đủ căn cứ, giữ chưa rõ. [PAY-HOAN-DOI-CHIEU]",
                gd.MerchantReference, dong.Id, dong.Amount, kq.ResponseCode, kq.TransactionStatus, kq.TransactionType, kq.AmountMinorUnits);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không hỏi được cổng về dòng hoàn {DongHoanId} ⇒ giữ chưa rõ. [PAY-HOAN-DOI-CHIEU]", dong.Id);
        }
    }

    /// <summary>Phép kiểm chung của hoàn tay và qua cổng, chạy sau khi giữ khoá giao dịch.</summary>
    private async Task<PaymentTransaction> KhoaVaKiemAsync(PaymentRefundRequest request)
    {
        await GiuKhoaDenHetUowAsync(request.PaymentTransactionId);

        var gd = await LayGiaoDichAsync(request.PaymentTransactionId);

        if (!string.Equals(request.Currency, gd.Currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(MoneyErrorCodes.CurrencyMismatch)
                .WithData("expected", gd.Currency).WithData("actual", request.Currency).WithData("paymentTransactionId", gd.Id);
        }

        if (await _dongHoanTien.AnyAsync(x => x.PaymentTransactionId == gd.Id
                && (x.Status == TrangThaiDongHoanTien.ChoXacNhan || x.Status == TrangThaiDongHoanTien.KhongXacDinh)))
        {
            throw new BusinessException(PaymentErrorCodes.ConLanHoanChuaRo)
                .WithData("lyDo", "Giao dịch còn một khoản hoàn chưa rõ kết quả ⇒ đối chiếu với cổng trước khi hoàn tiếp.")
                .WithData("paymentTransactionId", gd.Id);
        }

        return gd;
    }

    private async Task<(PaymentTransaction GiaoDich, PaymentRefund Dong)> DocAsync(Guid paymentRefundId)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var dong = await LayDongHoanAsync(paymentRefundId);
        var gd = await LayGiaoDichAsync(dong.PaymentTransactionId);
        await uow.CompleteAsync();

        return (gd, dong);
    }

    private async Task<PaymentTransaction> LayGiaoDichAsync(Guid id)
        => await _giaoDich.FindAsync(id)
            ?? throw new BusinessException(PaymentErrorCodes.KhongTimThayGiaoDich).WithData("paymentTransactionId", id);

    private async Task<PaymentRefund> LayDongHoanAsync(Guid id)
        => await _dongHoanTien.FindAsync(id)
            ?? throw new BusinessException(PaymentErrorCodes.KhongTimThayGiaoDich).WithData("paymentRefundId", id);

    private static PaymentRefundOutcomeDto SangKetQua(PaymentRefund dong) => new()
    {
        PaymentRefundId = dong.Id,
        Status = dong.Status switch
        {
            TrangThaiDongHoanTien.DaHoan => PaymentRefundOutcomeStatus.Succeeded,
            TrangThaiDongHoanTien.TuChoi => PaymentRefundOutcomeStatus.Failed,
            _ => PaymentRefundOutcomeStatus.Unknown
        },
        ProviderRefundId = dong.ProviderRefundTransactionId,
        FailureCode = dong.Status == TrangThaiDongHoanTien.TuChoi ? dong.ProviderResponseCode : null
    };

    /// <summary>
    /// Cùng tên khoá với `PaymentAppService.HoanTienAsync`. `await using` nhả **trước** commit nên bên sau chưa thấy dòng vừa ghi;
    /// ở đây nhả khi UoW bị dispose, tức sau commit hoặc rollback.
    /// </summary>
    private async Task GiuKhoaDenHetUowAsync(Guid paymentTransactionId)
    {
        var uow = _uow.Current
            ?? throw new InvalidOperationException("Khoá hoàn tiền giữ tới hết UoW nhưng không có UoW hiện tại.");

        var giu = await _khoa.TryAcquireAsync($"payments:refund:{paymentTransactionId}", TimeSpan.FromSeconds(ChoKhoaGiay))
            ?? throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
                .WithData("khoa", "payments:refund").WithData("choGiay", ChoKhoaGiay);

        uow.Disposed += (_, _) =>
        {
            try
            {
                giu.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KHÔNG NHẢ ĐƯỢC khoá hoàn tiền (sẽ tự hết hạn theo TTL). [PAY-NHA-KHOA]");
            }
        };
    }
}
