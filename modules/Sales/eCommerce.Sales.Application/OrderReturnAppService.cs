using eCommerce.Kernel.Money;
using eCommerce.Loyalty;
using eCommerce.Orders;
using eCommerce.PaymentHub;
using eCommerce.PaymentHub.Payments;
using eCommerce.Sales.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Threading;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.Sales;

/// <summary>
/// 🆕 **`S14` — APP SERVICE PHIẾU TRẢ HÀNG** (`SAL_006`). 🚨 **Không** chứa nghiệp vụ: guard + máy trạng thái
/// nằm ở `OrderReturn`/`OrderReturnService` (một định nghĩa cho API và mọi consumer sau này).
/// </summary>
[Authorize(eCommerceConsts.Permissions.Orders.Default)]
public class OrderReturnAppService : ApplicationService, IOrderReturnAppService
{
    private readonly IRepository<OrderReturn, Guid> _phieuTra;
    private readonly IRepository<OrderReturnLine, Guid> _dongTra;
    private readonly OrderReturnService _xuLy;
    private readonly eCommerce.Inventory.ICustomerReturnGateway _nhapKhoHangHoan;
    private readonly ILoyaltyEarnGateway _diemThuong;
    private readonly IRepository<OrderRefund, Guid> _lanHoan;
    private readonly IPaymentRefundPort _hoanTien;
    private readonly ICorrelationIdProvider _correlation;

    public OrderReturnAppService(
        IRepository<OrderReturn, Guid> phieuTra,
        IRepository<OrderReturnLine, Guid> dongTra,
        OrderReturnService xuLy,
        eCommerce.Inventory.ICustomerReturnGateway nhapKhoHangHoan,
        ILoyaltyEarnGateway diemThuong,
        IRepository<OrderRefund, Guid> lanHoan,
        IPaymentRefundPort hoanTien,
        ICorrelationIdProvider correlation)
    {
        _phieuTra = phieuTra;
        _dongTra = dongTra;
        _xuLy = xuLy;
        _nhapKhoHangHoan = nhapKhoHangHoan;
        _diemThuong = diemThuong;
        _lanHoan = lanHoan;
        _hoanTien = hoanTien;
        _correlation = correlation;
    }

    public async Task<List<OrderReturnDto>> GetListAsync(Guid? orderId = null)
    {
        var danhSach = orderId is { } id
            ? await _phieuTra.GetListAsync(x => x.OrderId == id)
            : await _phieuTra.GetListAsync();

        var dong = await _dongTra.GetListAsync();
        var theoPhieu = dong.GroupBy(x => x.ReturnId).ToDictionary(g => g.Key, g => g.ToList());
        var lanCuoi = (await _lanHoan.GetListAsync()).GroupBy(x => x.ReturnId).ToDictionary(g => g.Key, g => g.Max(x => x.AttemptNo));

        return danhSach
            .OrderByDescending(x => x.CreationTime)
            .Select(x => ToDto(
                x, theoPhieu.TryGetValue(x.Id, out var ds) ? ds : [], lanCuoi.TryGetValue(x.Id, out var so) ? so : null))
            .ToList();
    }

    public async Task<OrderReturnDto> GetAsync(Guid id)
    {
        var phieu = await _phieuTra.GetAsync(id);
        var dong = await _dongTra.GetListAsync(x => x.ReturnId == id);
        var lanHoan = await _lanHoan.GetListAsync(x => x.ReturnId == id);

        return ToDto(phieu, dong, lanHoan.Max(x => (int?)x.AttemptNo));
    }

    /// <remarks>UoW ngoài không transaction: dịch vụ miền tự mở UoW riêng và commit, để thử lại được khi trùng số phiếu.</remarks>
    [Authorize(eCommerceConsts.Permissions.Orders.ReturnRequest)]
    [UnitOfWork(isTransactional: false)]
    public async Task<OrderReturnDto> TaoPhieuAsync(CreateOrderReturnInput input)
    {
        var idMoi = GuidGenerator.Create();
        var phieu = await _xuLy.TaoPhieuAsync(
            input.OrderId, input.WarehouseId, input.ReasonCode, input.ReasonText,
            input.Lines.Select(l => (l.OrderLineId, l.Quantity)).ToList(),
            input.IdempotencyKey, StatusActorType.Staff, CurrentUser.Id, id: idMoi);

        Logger.LogInformation(
            "PHIẾU TRẢ (`S14`): {Phieu} cho đơn {Don} · {SoDong} dòng. [S14-API-TAO]",
            phieu.ReturnNumber, phieu.OrderId, input.Lines.Count);

        var dto = await GetAsync(phieu.Id);
        dto.AlreadyExists = phieu.Id != idMoi;

        return dto;
    }

    [Authorize(eCommerceConsts.Permissions.Orders.ReturnApprove)]
    public async Task<OrderReturnDto> DuyetAsync(Guid id)
        => await GetAsync((await _xuLy.DuyetAsync(id, StatusActorType.Staff, CurrentUser.Id)).Id);

    [Authorize(eCommerceConsts.Permissions.Orders.ReturnApprove)]
    public async Task<OrderReturnDto> TuChoiAsync(Guid id, LyDoTraHangInput input)
        => await GetAsync((await _xuLy.TuChoiAsync(id, input.LyDo, StatusActorType.Staff, CurrentUser.Id)).Id);

    [Authorize(eCommerceConsts.Permissions.Orders.ReturnRequest)]
    public async Task<OrderReturnDto> HuyAsync(Guid id, LyDoTraHangInput input)
        => await GetAsync((await _xuLy.HuyAsync(id, input.LyDo, StatusActorType.Staff, CurrentUser.Id)).Id);

    [Authorize(eCommerceConsts.Permissions.Orders.ReturnReceive)]
    public async Task<OrderReturnDto> NhanHangAsync(Guid id, ReceiveOrderReturnInput input)
    {
        var ketQua = input.Lines.Select(l =>
        {
            if (!Enum.TryParse<ReturnDisposition>(l.Disposition, ignoreCase: true, out var xuLy) || !Enum.IsDefined(xuLy))
            {
                throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                    .WithData("lyDo", "Cách xử lý hàng không hợp lệ.")
                    .WithData("disposition", l.Disposition);
            }

            return (l.ReturnLineId, l.ReceivedQuantity, xuLy);
        }).ToList();

        var luc = DateTime.UtcNow;
        var (phieu, phanTang) = await _xuLy.NhanHangAsync(
            id, input.ReceiptRevision, ketQua, StatusActorType.Staff, CurrentUser.Id, luc);

        // Mọi lời gọi cổng nằm trong UoW của method này: nhánh sau NÉM thì cả đợt rollback, kể cả chứng từ nhánh trước.
        foreach (var ct in KeHoachNhapHangTra.Lap(phieu.ReturnNumber, input.ReceiptRevision, phanTang))
        {
            var chungTuId = ct.HangLoi
                ? await _nhapKhoHangHoan.NhapHangLoiKhachTraAsync(
                    phieu.WarehouseId, ct.So, ct.Dong, luc, note: $"Hàng lỗi khách trả · phiếu {phieu.ReturnNumber}")
                : await _nhapKhoHangHoan.NhapHangKhachTraAsync(
                    phieu.WarehouseId, ct.So, ct.Dong, luc, note: $"Hàng khách trả · phiếu {phieu.ReturnNumber}");

            await _xuLy.GanChungTuKhoAsync(id, chungTuId, ct.DongTraIds, ct.HangLoi);
        }

        return await GetAsync(id);
    }

    [Authorize(eCommerceConsts.Permissions.Orders.ReturnApprove)]
    public async Task<OrderReturnDto> DongAsync(Guid id)
    {
        var phieu = await _xuLy.DongAsync(id, StatusActorType.Staff, CurrentUser.Id);

        // Cùng UoW với việc đóng: cổng NÉM thì phiếu cũng không đóng (`BR-SAL-006-023`).
        if (await _xuLy.TinhDaoSoKhachAsync(phieu) is { } dao)
        {
            await _diemThuong.GhiNhanDaoDiemTraHangAsync(
                dao.KhachId, phieu.OrderId, phieu.Id, dao.T, dao.V, dao.VTruoc, noGiam: 0m, nguon: $"RMA:{phieu.ReturnNumber}");
        }

        return await GetAsync(id);
    }

    [Authorize(eCommerceConsts.Permissions.Orders.ReturnRefundManual)]
    public async Task<OrderReturnDto> GhiNhanHoanTienAsync(Guid id, GhiNhanHoanTienInput input)
    {
        var yeuCau = new YeuCauHoanTay(input.AttemptNo, input.SoTien, input.EvidenceReference, _correlation.Get() ?? string.Empty);
        var phieu = await _xuLy.GhiNhanHoanTienAsync(id, yeuCau, GhiVaoGiaoDichAsync, StatusActorType.Staff, CurrentUser.Id);

        return await GetAsync(phieu.Id);
    }

    /// <remarks>
    /// Hai UoW, gọi cổng ở giữa và **ngoài** transaction (`SAL-006-arch` §5.6). Đây là nơi duy nhất trong hệ thống gửi lệnh hoàn của
    /// phiếu trả. Chưa có route: controller `v1` khai ở lát sau, và action đó cũng phải `[UnitOfWork(isTransactional: false)]`.
    /// </remarks>
    [Authorize(eCommerceConsts.Permissions.Payments.Refund)]
    [UnitOfWork(isTransactional: false)]
    [RemoteService(IsEnabled = false)]
    public async Task<OrderReturnDto> HoanQuaCongAsync(Guid id, HoanQuaCongInput input)
    {
        await _xuLy.KiemHoanQuaCongDangBatAsync();

        var yeuCau = new YeuCauHoanQuaCong(input.AttemptNo, input.SoTien, _correlation.Get() ?? string.Empty);
        OrderRefund lan;

        using (var uow1 = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true))
        {
            lan = await _xuLy.BatDauHoanQuaCongAsync(
                id, yeuCau, phieu => _hoanTien.GetRefundableAsync(phieu.OrderId), ChuanBiHoanQuaCongAsync,
                StatusActorType.Staff, CurrentUser.Id);
            await uow1.CompleteAsync();
        }

        // Từ đây tiền có thể đã ra: người dùng ngắt kết nối cũng không được huỷ việc ghi kết quả.
        var huy = LazyServiceProvider.LazyGetService<ICancellationTokenProvider>(NullCancellationTokenProvider.Instance);
        using var khongHuyTheoRequest = huy.Use(CancellationToken.None);
        KetQuaHoanQuaCong ketQua;

        try
        {
            ketQua = SangKetQua(await _hoanTien.ExecuteAsync(lan.PaymentRefundId!.Value));

            using var uow2 = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            await _xuLy.GhiKetQuaHoanQuaCongAsync(id, lan.Id, ketQua, StatusActorType.PaymentGateway, lan.ProviderCode!);
            await uow2.CompleteAsync();
        }
        catch (Exception ex)
        {
            // Không gọi lại cổng. Không gắn `ex` làm lỗi gốc: bộ lọc ở Host dò cả chuỗi và có thể đổi mã thành `Db:*`.
            Logger.LogError(ex,
                "HOÀN QUA CỔNG: chưa ghi được kết quả lần hoàn {LanHoanId} của phiếu {ReturnId} ⇒ giữ `Processing`, job đối soát xử lý. " +
                "[SAL-006-HOAN-UOW2]",
                lan.Id, id);
            throw LoiChuaRoKetQua(id);
        }

        // Ném sau khi UoW 2 đã commit: kết quả nằm trong DB rồi, lỗi chỉ để không ai đọc nhầm thành "đã hoàn" (`D-670`).
        return ketQua.Status switch
        {
            OrderRefundStatus.Succeeded => await GetAsync(id),
            OrderRefundStatus.Failed => throw new BusinessException(SalesErrorCodes.HoanTienCongTuChoi)
                .WithData("lyDo", "Cổng thanh toán từ chối, tiền chưa ra. Tải lại phiếu để thử lại hoặc ghi nhận hoàn tay có chứng từ.")
                .WithData("returnId", id).WithData("attemptNo", lan.AttemptNo).WithData("failureCode", ketQua.FailureCode!),
            _ => throw LoiChuaRoKetQua(id)
        };
    }

    [Authorize(eCommerceConsts.Permissions.Orders.ReturnRefundManual)]
    public async Task<OrderReturnDto> ChotTienHoanAsync(Guid id, ChotTienHoanInput input)
        => await GetAsync((await _xuLy.ChotTienHoanAsync(id, input.LyDo, StatusActorType.Staff, CurrentUser.Id)).Id);

    /// <summary>Trần giao dịch rồi ghi vào giao dịch gốc. `null` = đơn không có giao dịch đã thu (thường là COD): chỉ còn trần phiếu.</summary>
    private async Task<GiaoDichDaHoan?> GhiVaoGiaoDichAsync(OrderReturn phieu, decimal soTien, string chungTu)
    {
        if (await _hoanTien.GetRefundableAsync(phieu.OrderId) is not { } soDu)
        {
            return null;
        }

        KiemTranGiaoDich(phieu, soTien, soDu);

        var kq = await DichLoiVuotTranGiaoDichAsync(phieu.Id, soTien, () => _hoanTien.RecordManualAsync(
            TaoYeuCau<ManualRefundRequest>(phieu, soTien, soDu, $"MANUAL:{phieu.ReturnNumber}:{chungTu}")));

        return new GiaoDichDaHoan(soDu.PaymentTransactionId, kq.PaymentRefundId, soDu.ProviderCode);
    }

    private async Task<GiaoDichDaHoan> ChuanBiHoanQuaCongAsync(OrderReturn phieu, decimal soTien, RefundableBalanceDto soDu)
    {
        KiemTranGiaoDich(phieu, soTien, soDu);

        var dongHoanId = await DichLoiVuotTranGiaoDichAsync(phieu.Id, soTien, () => _hoanTien.PrepareAsync(
            TaoYeuCau<GatewayRefundRequest>(phieu, soTien, soDu, $"RMA:{phieu.ReturnNumber}")));

        return new GiaoDichDaHoan(soDu.PaymentTransactionId, dongHoanId, soDu.ProviderCode);
    }

    /// <summary>So bằng `Money`: phiếu và giao dịch khác tiền tệ ⇒ NÉM `Money:0001`.</summary>
    private static void KiemTranGiaoDich(OrderReturn phieu, decimal soTien, RefundableBalanceDto soDu)
    {
        if (Money.Cua(soTien, Currency.FromCode(phieu.RefundCurrency))
            > Money.Cua(soDu.RefundableAmount, Currency.FromCode(soDu.Currency)))
        {
            throw new BusinessException(SalesErrorCodes.TraHangVuotSoHoan)
                .WithData("returnId", phieu.Id).WithData("soTien", soTien).WithData("conHoanDuoc", soDu.RefundableAmount);
        }
    }

    private T TaoYeuCau<T>(OrderReturn phieu, decimal soTien, RefundableBalanceDto soDu, string lyDo)
        where T : PaymentRefundRequest, new()
        => new()
        {
            PaymentTransactionId = soDu.PaymentTransactionId,
            Amount = soTien,
            Currency = phieu.RefundCurrency,
            Reason = lyDo,
            PerformedBy = CurrentUser.UserName ?? CurrentUser.Id?.ToString() ?? string.Empty,
            CorrelationId = _correlation.Get() ?? string.Empty
        };

    internal static KetQuaHoanQuaCong SangKetQua(PaymentRefundOutcomeDto kq) => kq.Status switch
    {
        PaymentRefundOutcomeStatus.Succeeded => new(OrderRefundStatus.Succeeded, kq.ProviderRefundId),
        PaymentRefundOutcomeStatus.Failed => new(OrderRefundStatus.Failed, FailureCode: kq.FailureCode),
        _ => new(OrderRefundStatus.Unknown)
    };

    private static BusinessException LoiChuaRoKetQua(Guid returnId)
        => new BusinessException(SalesErrorCodes.HoanTienKhongRoKetQua)
            .WithData("lyDo", "Chưa xác định được kết quả hoàn tiền, hệ thống sẽ đối soát. Không hoàn lại.").WithData("returnId", returnId);

    /// <summary>
    /// Bọc **một** lời gọi cổng hoàn tiền: có lần hoàn khác chen vào làm vượt trần giao dịch (`Payment:0002`) ⇒ NÉM `Return:0007`,
    /// cùng mã với phép kiểm trần trước đó (`D-667`). Mã khác để nổi lên. Số tiền phải do người nhập lại, không tự hạ rồi hoàn.
    /// </summary>
    internal static async Task<T> DichLoiVuotTranGiaoDichAsync<T>(Guid returnId, decimal soTien, Func<Task<T>> goiCong)
    {
        try
        {
            return await goiCong();
        }
        catch (BusinessException ex) when (ex.Code == PaymentErrorCodes.HoanVuotSoDaThu)
        {
            throw new BusinessException(SalesErrorCodes.TraHangVuotSoHoan, innerException: ex)
                .WithData("returnId", returnId)
                .WithData("soTien", soTien)
                .WithData("lyDo", "Có lần hoàn khác vừa ghi vào giao dịch này, tải lại để xem số còn hoàn được.");
        }
    }

    private static OrderReturnDto ToDto(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, int? lanHoanCuoi) => new()
    {
        Id = phieu.Id,
        OrderId = phieu.OrderId,
        ReturnNumber = phieu.ReturnNumber,
        ChannelCode = phieu.ChannelCode,
        Status = phieu.Status.ToString(),
        GoodsStatus = phieu.GoodsStatus.ToString(),
        RefundStatus = phieu.RefundStatus.ToString(),
        ReasonCode = phieu.ReasonCode,
        ReasonText = phieu.ReasonText,
        WarehouseId = phieu.WarehouseId,
        RefundMethod = phieu.RefundMethod.ToString(),
        RefundedAmount = phieu.RefundedAmount,
        RefundProposedAmount = dong.Sum(x => x.RefundAmount),
        LastRefundAttemptNo = lanHoanCuoi,
        RefundCurrency = phieu.RefundCurrency,
        Version = phieu.Version,
        ReceivedAtUtc = phieu.ReceivedAtUtc,
        LastReceiptRevision = phieu.LastReceiptRevision,
        Lines = dong
            .OrderBy(x => x.Sku, StringComparer.Ordinal)
            .Select(x => new OrderReturnLineDto
            {
                Id = x.Id,
                OrderLineId = x.OrderLineId,
                Sku = x.Sku,
                Quantity = x.Quantity,
                ReceivedQuantity = x.ReceivedQuantity,
                Disposition = x.Disposition.ToString(),
                RefundAmount = x.RefundAmount
            })
            .ToList()
    };
}

