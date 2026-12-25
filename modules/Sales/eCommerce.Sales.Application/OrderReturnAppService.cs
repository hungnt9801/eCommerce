using eCommerce.Kernel.Money;
using eCommerce.Loyalty;
using eCommerce.Orders;
using eCommerce.PaymentHub;
using eCommerce.PaymentHub.Payments;
using eCommerce.Sales.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Threading;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;
using Volo.Abp.Validation;

namespace eCommerce.Sales;

/// <summary>
/// 🆕 **`S14` — APP SERVICE PHIẾU TRẢ HÀNG** (`SAL_006`). 🚨 **Không** chứa nghiệp vụ: guard + máy trạng thái
/// nằm ở `OrderReturn`/`OrderReturnService` (một định nghĩa cho API và mọi consumer sau này).
/// </summary>
[Authorize(eCommerceConsts.Permissions.Orders.Default)]
[RemoteService(IsEnabled = false)]      // Route duy nhất là `api/v1/order-returns` (`OrderReturnsController`).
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

    [Authorize(eCommerceConsts.Permissions.Orders.ReturnView)]
    public async Task<List<OrderReturnDto>> GetListAsync(Guid? orderId = null)
    {
        var danhSach = orderId is { } id
            ? await _phieuTra.GetListAsync(x => x.OrderId == id)
            : await _phieuTra.GetListAsync();

        return await ToDtoAsync(
            danhSach.OrderByDescending(x => x.CreationTime).ToList(), await _dongTra.GetListAsync(), await _lanHoan.GetListAsync());
    }

    [Authorize(eCommerceConsts.Permissions.Orders.ReturnView)]
    public async Task<PagedResultDto<OrderReturnDto>> GetPagedAsync(OrderReturnListInput input)
    {
        var trangThai = DocBoLoc<ReturnLifecycleStatus>(input.Status, nameof(input.Status));
        var hang = DocBoLoc<ReturnGoodsStatus>(input.GoodsStatus, nameof(input.GoodsStatus));
        var tien = DocBoLoc<ReturnRefundStatus>(input.RefundStatus, nameof(input.RefundStatus));

        var q = await _phieuTra.GetQueryableAsync();

        if (input.OrderId is { } donId)
        {
            q = q.Where(x => x.OrderId == donId);
        }

        if (trangThai is { } tt)
        {
            q = q.Where(x => x.Status == tt);
        }

        if (hang is { } h)
        {
            q = q.Where(x => x.GoodsStatus == h);
        }

        if (tien is { } t)
        {
            q = q.Where(x => x.RefundStatus == t);
        }

        if (input.FromUtc is { } tu)
        {
            q = q.Where(x => x.CreationTime >= tu);
        }

        if (input.ToUtc is { } den)
        {
            q = q.Where(x => x.CreationTime <= den);
        }

        var tong = await AsyncExecuter.CountAsync(q);

        // `Id` phá hoà để phân trang không lặp/mất dòng.
        var boQua = (int)Math.Min((input.Page - 1L) * input.PageSize, int.MaxValue);
        var trang = await AsyncExecuter.ToListAsync(
            q.OrderByDescending(x => x.CreationTime).ThenBy(x => x.Id).Skip(boQua).Take(input.PageSize));

        var ids = trang.Select(x => x.Id).ToList();

        return new PagedResultDto<OrderReturnDto>(
            tong,
            await ToDtoAsync(
                trang,
                await _dongTra.GetListAsync(x => ids.Contains(x.ReturnId)),
                await _lanHoan.GetListAsync(x => ids.Contains(x.ReturnId))));
    }

    [Authorize(eCommerceConsts.Permissions.Orders.ReturnView)]
    public async Task<OrderReturnDto> GetAsync(Guid id)
    {
        var phieu = await _phieuTra.GetAsync(id);
        var dong = await _dongTra.GetListAsync(x => x.ReturnId == id);
        var lanHoan = await _lanHoan.GetListAsync(x => x.ReturnId == id);

        return (await ToDtoAsync([phieu], dong, lanHoan))[0];
    }

    [Authorize(eCommerceConsts.Permissions.Orders.ReturnView)]
    public async Task<PagedResultDto<OrderReturnHistoryDto>> GetHistoryAsync(Guid id, PagedResultRequestDto input)
    {
        // Phiếu của tenant khác hoặc không có ⇒ không tìm thấy, không trả danh sách rỗng.
        await _phieuTra.GetAsync(id);

        var lichSu = LazyServiceProvider.LazyGetRequiredService<IRepository<OrderReturnHistory, Guid>>();
        var q = (await lichSu.GetQueryableAsync()).Where(x => x.ReturnId == id);
        var tong = await AsyncExecuter.CountAsync(q);
        var trang = await AsyncExecuter.ToListAsync(
            q.OrderByDescending(x => x.OccurredAtUtc).ThenByDescending(x => x.VersionAfter).ThenBy(x => x.Id)
                .Skip(input.SkipCount).Take(input.MaxResultCount));

        return new PagedResultDto<OrderReturnHistoryDto>(tong, trang.Select(ToDto).ToList());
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
            input.IdempotencyKey, StatusActorType.Staff, CurrentUser.Id, _nhapKhoHangHoan.KiemKhoNhanAsync, id: idMoi);

        Logger.LogInformation(
            "PHIẾU TRẢ (`S14`): {Phieu} cho đơn {Don} · {SoDong} dòng. [S14-API-TAO]",
            phieu.ReturnNumber, phieu.OrderId, input.Lines.Count);

        var dto = await GetAsync(phieu.Id);
        dto.AlreadyExists = phieu.Id != idMoi;

        return dto;
    }

    [Authorize(eCommerceConsts.Permissions.Orders.ReturnApprove)]
    public async Task<OrderReturnDto> DuyetAsync(Guid id)
        => await GetAsync((await _xuLy.DuyetAsync(id, StatusActorType.Staff, CurrentUser.Id, _nhapKhoHangHoan.KiemKhoNhanAsync)).Id);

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
            if (!DocTenEnum<ReturnDisposition>(l.Disposition, out var xuLy))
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
    /// phiếu trả. Action của controller cũng phải `[UnitOfWork(isTransactional: false)]`, nếu không UoW ngoài có transaction.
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

    /// <summary>Loại lọc lạ ⇒ NÉM lỗi validation, không lặng lẽ bỏ bộ lọc.</summary>
    private static T? DocBoLoc<T>(string? giaTri, string truong) where T : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(giaTri))
        {
            return null;
        }

        if (DocTenEnum<T>(giaTri, out var ketQua))
        {
            return ketQua;
        }

        throw new AbpValidationException(
            "Bộ lọc trạng thái không hợp lệ.", [new ValidationResult($"Giá trị `{truong}` không hợp lệ.", [truong])]);
    }

    /// <summary>
    /// Chỉ nhận đúng **một tên** của enum (không phân biệt hoa thường): `Enum.TryParse` trên chuỗi thô nhận cả số và danh sách
    /// phẩy rồi OR lại thành một giá trị khác.
    /// </summary>
    private static bool DocTenEnum<T>(string? giaTri, out T ketQua) where T : struct, Enum
    {
        var ten = Array.Find(Enum.GetNames<T>(), x => x.Equals(giaTri?.Trim(), StringComparison.OrdinalIgnoreCase));

        return Enum.TryParse(ten, out ketQua);
    }

    private async Task<List<OrderReturnDto>> ToDtoAsync(
        IReadOnlyCollection<OrderReturn> phieu, IReadOnlyCollection<OrderReturnLine> dong, IReadOnlyCollection<OrderRefund> lanHoan)
    {
        var chinhSach = await _xuLy.LayChinhSachHoanQuaCongAsync();
        var soDon = await _xuLy.LaySoDonAsync(phieu.Select(x => x.OrderId).ToList());
        var dongTheoPhieu = dong.ToLookup(x => x.ReturnId);
        var lanTheoPhieu = lanHoan.ToLookup(x => x.ReturnId);

        return phieu
            .Select(x => ToDto(x, dongTheoPhieu[x.Id].ToList(), lanTheoPhieu[x.Id].ToList(), chinhSach, soDon.GetValueOrDefault(x.OrderId)))
            .ToList();
    }

    private static OrderReturnDto ToDto(
        OrderReturn phieu,
        IReadOnlyCollection<OrderReturnLine> dong,
        IReadOnlyCollection<OrderRefund> lanHoan,
        ChinhSachHoanQuaCong chinhSach,
        string? soDon) => new()
    {
        Id = phieu.Id,
        OrderId = phieu.OrderId,
        OrderNumber = soDon,
        CreationTime = phieu.CreationTime,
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
        TaxRefundedAmount = phieu.TaxRefundedAmount,
        LastRefundAttemptNo = lanHoan.Max(x => (int?)x.AttemptNo),
        GatewayRefundEnabled = chinhSach.DangBat,
        GatewayRefundAttemptsExhausted = chinhSach.HetLuot(lanHoan),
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
                RefundAmount = x.RefundAmount,
                TaxAmount = x.SaiTienKieuCu ? null : x.TinhTienHoan(phieu.RefundCurrency).Thue,
                OrderLineQuantity = x.OrderLineQuantitySnapshot
            })
            .ToList(),
        Refunds = lanHoan
            .OrderBy(x => x.AttemptNo)
            .Select(x => new OrderRefundDto
            {
                Id = x.Id,
                AttemptNo = x.AttemptNo,
                Amount = x.Amount,
                Currency = x.Currency,
                Status = x.Status.ToString(),
                Method = x.Method.ToString(),
                ProviderCode = x.ProviderCode,
                ProviderRefundId = x.ProviderRefundId,
                // Lần qua cổng chỉ giữ con trỏ nội bộ `PayRefunds:…` ở cột này, không phải số chứng từ (`D-671`).
                EvidenceReference = x.Method == ReturnRefundMethod.Manual ? x.EvidenceReference : null,
                FailureCode = x.FailureCode,
                OccurredAtUtc = x.OccurredAtUtc
            })
            .ToList()
    };

    private static OrderReturnHistoryDto ToDto(OrderReturnHistory x) => new()
    {
        Id = x.Id,
        Axis = x.Axis,
        FromStatus = TenTrangThai(x.Axis, x.FromStatus),
        ToStatus = TenTrangThai(x.Axis, x.ToStatus),
        ActorType = x.ActorType,
        ActorId = x.ActorId,
        ReasonCode = x.ReasonCode,
        ReasonText = x.ReasonText,
        CorrelationId = x.CorrelationId,
        VersionAfter = x.VersionAfter,
        OccurredAtUtc = x.OccurredAtUtc
    };

    private static string TenTrangThai(string truc, int so) => truc switch
    {
        "Lifecycle" => ((ReturnLifecycleStatus)so).ToString(),
        "Goods" => ((ReturnGoodsStatus)so).ToString(),
        "Refund" => ((ReturnRefundStatus)so).ToString(),
        _ => so.ToString()
    };
}
