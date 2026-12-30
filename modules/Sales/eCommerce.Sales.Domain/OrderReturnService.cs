using System.Data.Common;
using eCommerce.Kernel.Data;
using eCommerce.Kernel.Money;
using eCommerce.Kernel.Observability;
using eCommerce.Settings;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.DistributedLocking;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.Orders;

/// <summary>
/// 🆕 **`S14` phần B — DỊCH VỤ PHIẾU TRẢ HÀNG** (`SAL-006`).
///
/// 🔑 **MỘT chỗ quyết định** *"khi nào đơn chuyển trục kết thúc"*: mọi chuyển dịch đều gọi
/// <see cref="Order.ChuyenKetThuc"/> (máy trạng thái `SAL-003`), **không** gán `ReturnStatus` trực tiếp.
/// 📌 Nhờ vậy cạnh `ReturnRequested → ReturnApproved → Returned` (và 🆕 `S14H`: `ReturnApproved →
/// PartiallyReturned → Returned`) được kiểm **một lần** và lịch sử đơn (`OrdStatusHistory`) vẫn do aggregate
/// đơn ghi — **không** có bản sao thứ hai của luật.
///
/// 🚨 **GIỮ CHỖ TRẢ NGAY KHI TẠO PHIẾU** (`OrderLine.TangTra`): phiếu bị **từ chối/huỷ** thì trả lại
/// (`GiamTra`). Hai phiếu đồng thời cùng dòng đơn ⇒ chỉ một phiếu qua được (khoá + guard) ⇒ **không trả vượt**.
///
/// Khoá phân tán (`BR-SAL-006-016`): tạo phiếu giữ khoá theo **đơn**, mọi thao tác sau giữ khoá theo **phiếu**, đều tới
/// sau khi commit.
/// </summary>
public class OrderReturnService : DomainService
{
    private readonly IRepository<OrderReturn, Guid> _phieuTra;
    private readonly IRepository<OrderReturnLine, Guid> _dongTra;
    private readonly IRepository<OrderReturnHistory, Guid> _lichSu;
    private readonly IRepository<Order, Guid> _don;
    private readonly IRepository<OrderLine, Guid> _dongDon;
    private readonly IAbpDistributedLock _distributedLock;
    private readonly ICurrentTenant _currentTenant;

    public OrderReturnService(
        IRepository<OrderReturn, Guid> phieuTra,
        IRepository<OrderReturnLine, Guid> dongTra,
        IRepository<OrderReturnHistory, Guid> lichSu,
        IRepository<Order, Guid> don,
        IRepository<OrderLine, Guid> dongDon,
        IAbpDistributedLock distributedLock,
        ICurrentTenant currentTenant)
    {
        _phieuTra = phieuTra;
        _dongTra = dongTra;
        _lichSu = lichSu;
        _don = don;
        _dongDon = dongDon;
        _distributedLock = distributedLock;
        _currentTenant = currentTenant;
    }

    private IUnitOfWorkManager UowManager => LazyServiceProvider.LazyGetRequiredService<IUnitOfWorkManager>();

    private ISettingProvider Settings => LazyServiceProvider.LazyGetRequiredService<ISettingProvider>();

    private IRepository<OrderStatusHistory, Guid> LichSuDon
        => LazyServiceProvider.LazyGetRequiredService<IRepository<OrderStatusHistory, Guid>>();

    private IRepository<OrderRefund, Guid> LanHoan => LazyServiceProvider.LazyGetRequiredService<IRepository<OrderRefund, Guid>>();

    private IOrderReturnEventPublisher SuKien => LazyServiceProvider.LazyGetRequiredService<IOrderReturnEventPublisher>();

    private eCommerceMetrics? Metrics => LazyServiceProvider.LazyGetService<eCommerceMetrics>();

    private SalesUowLockHolder Khoa => new(_distributedLock, UowManager, Logger, Metrics);

    /// <summary>Mã tương quan của thao tác đang chạy: chỗ đọc duy nhất cho phiếu, lịch sử phiếu và lịch sử đơn (`D-666`).</summary>
    private string MaTuongQuan()
        => CatMaTuongQuan(LazyServiceProvider.LazyGetRequiredService<ICorrelationIdProvider>().Get());

    /// <summary>
    /// Cắt cho vừa cột: mã do máy khách gửi trong header có thể dài hơn. Sự kiện phiếu trả dùng cùng hàm để mang đúng giá trị đã
    /// ghi. `null` ⇒ chuỗi rỗng ("không có mã").
    /// </summary>
    public static string CatMaTuongQuan(string? ma)
        => ma is { Length: > SalesConsts.DoDaiCorrelationId } ? ma[..SalesConsts.DoDaiCorrelationId] : ma ?? string.Empty;

    /// <summary>
    /// Tạo phiếu trả và **commit** (UoW riêng). NÉM `Sales:0010` khi thiếu dữ liệu/đơn không hợp lệ, `Return:0005` khi đơn
    /// chưa giao hoặc quá cửa sổ, `Sales:0011` khi trả vượt, `Messaging:0001` khi dùng lại khoá với nội dung khác.
    /// Idempotent theo <paramref name="idempotencyKey"/>: gọi lại cùng khoá, cùng nội dung trả về phiếu cũ.
    /// </summary>
    /// <param name="kiemKhoNhan">
    /// Kiểm kho nhận (module `Inventory`, `D-682`): NÉM khi kho không dùng được. Chỉ đọc; chạy sau nhánh trả phiếu cũ và các phép
    /// kiểm đơn, trước khi giữ chỗ trên dòng đơn.
    /// </param>
    /// <param name="id">Id cấp cho phiếu **mới**; kết quả mang id khác ⇒ là phiếu đã có từ trước.</param>
    public async Task<OrderReturn> TaoPhieuAsync(
        Guid orderId,
        Guid warehouseId,
        string reasonCode,
        string? reasonText,
        IReadOnlyCollection<(Guid OrderLineId, int Quantity)> lines,
        string idempotencyKey,
        StatusActorType actorType,
        Guid? actorId,
        Func<Guid, Task> kiemKhoNhan,
        DateTime? atUtc = null,
        Guid? id = null)
    {
        ArgumentNullException.ThrowIfNull(kiemKhoNhan);

        if (lines.Count == 0)
        {
            throw Loi("Phiếu trả phải có ít nhất một dòng.");
        }

        var yeuCau = new YeuCauTao(
            id ?? GuidGenerator.Create(), orderId, warehouseId, reasonCode, reasonText, lines,
            (idempotencyKey ?? string.Empty).Trim(), actorType, actorId, atUtc ?? DateTime.UtcNow);

        await using var khoa = await Khoa.GiuAsync(SalesConsts.LockKeys.Return(_currentTenant.Id, orderId));

        try
        {
            var phieu = await TaoVaThuLaiAsync(yeuCau, kiemKhoNhan);
            DemYeuCauTra(phieu.ChannelCode, phieu.Id == yeuCau.Id ? "created" : "duplicate");
            return phieu;
        }
        catch (BusinessException)
        {
            DemYeuCauTra(yeuCau.Kenh, "rejected");
            throw;
        }
    }

    /// <summary>
    /// Số phiếu cấp bằng phép đếm nên hai **đơn khác nhau** cùng lúc có thể trùng số. `23505` làm hỏng cả transaction ⇒ thử
    /// lại **một** lần bằng UoW mới; lỗi khác hoặc hỏng lần hai thì để nổi lên.
    /// </summary>
    private async Task<OrderReturn> TaoVaThuLaiAsync(YeuCauTao yeuCau, Func<Guid, Task> kiemKhoNhan)
    {
        for (var lan = 1; ; lan++)
        {
            try
            {
                using var uow = UowManager.Begin(requiresNew: true, isTransactional: true);
                var phieu = await TaoTrongUowAsync(yeuCau, kiemKhoNhan);
                await uow.CompleteAsync();
                return phieu;
            }
            catch (Exception ex) when (lan == 1 && LaTrungUnique(ex, SalesConsts.IndexSoPhieuTra))
            {
                Logger.LogWarning("PHIẾU TRẢ: trùng số phiếu khi tạo cho đơn {Don} ⇒ cấp số lại. [SAL-006-TRUNG-SO]", yeuCau.OrderId);
            }
            catch (Exception ex) when (LaXungDotPhienBan(ex))
            {
                throw XungDot(ex).WithData("orderId", yeuCau.OrderId);
            }
        }
    }

    private async Task<OrderReturn> TaoTrongUowAsync(YeuCauTao yeuCau, Func<Guid, Task> kiemKhoNhan)
    {
        var (orderId, at) = (yeuCau.OrderId, yeuCau.At);
        var daCo = await _phieuTra.FirstOrDefaultAsync(x => x.IdempotencyKey == yeuCau.IdempotencyKey);

        if (daCo is not null)
        {
            // Phiếu tạo trước `W30-2b` băm theo công thức cũ (không có kho, lý do) ⇒ chấp nhận cả hai.
            if (daCo.PayloadHash != BamPayload(yeuCau) && daCo.PayloadHash != BamPayloadCu(orderId, yeuCau.Lines))
            {
                throw new BusinessException(SalesErrorCodes.KhoaChongTrungKhacNoiDung)
                    .WithData("lyDo", "Khoá chống trùng đã dùng cho một yêu cầu trả hàng có nội dung khác.")
                    .WithData("returnId", daCo.Id);
            }

            return daCo;
        }

        var don = await _don.FindAsync(orderId) ?? throw Loi("Không tìm thấy đơn.").WithData("orderId", orderId);
        yeuCau.Kenh = don.ChannelCode;

        if (don.Status == OrderStatus.Cancelled)
        {
            throw Loi("Đơn đã HUỶ ⇒ không tạo phiếu trả.").WithData("orderId", orderId);
        }

        await KiemCuaSoDoiTraAsync(don, at);

        // Qua máy trạng thái, không gán tay.
        void DonSangYeuCauTra() => don.ChuyenKetThuc(ReturnStatus.ReturnRequested, yeuCau.ActorType, yeuCau.ActorId,
            yeuCau.ReasonCode, correlationId: MaTuongQuan(), reasonText: yeuCau.ReasonText, occurredAtUtc: at);

        if (!OrderStateMachine.CoCanh(OrderAxis.Closure, (int)don.ReturnStatus, (int)ReturnStatus.ReturnRequested))
        {
            DonSangYeuCauTra();     // NÉM `Order:0001`/`0006` trước khi giữ chỗ: phiếu thứ hai không được ra `Sales:0011`
        }

        var phieu = new OrderReturn(
            yeuCau.Id, orderId, await CapSoPhieuAsync(at), don.ChannelCode, yeuCau.WarehouseId, yeuCau.ReasonCode,
            yeuCau.ReasonText, yeuCau.IdempotencyKey, BamPayload(yeuCau), yeuCau.ActorType.ToString(), yeuCau.ActorId,
            refundCurrency: don.Currency, correlationId: MaTuongQuan());

        await kiemKhoNhan(yeuCau.WarehouseId);      // trước `TaoDongTraAsync`: bước đó đã giữ chỗ `ReturnedQuantity`

        var dongTra = await TaoDongTraAsync(phieu, don, yeuCau.Lines);

        phieu.KhoiTaoTienHoan(dongTra.Sum(x => x.RefundAmount), dongTra.Sum(x => x.TinhTienHoan(don.Currency).Thue));
        DonSangYeuCauTra();

        await _phieuTra.InsertAsync(phieu, autoSave: false);

        foreach (var dong in dongTra)
        {
            await _dongTra.InsertAsync(dong, autoSave: false);
        }

        await _don.UpdateAsync(don, autoSave: false);

        var moc = await GhiLichSuAsync(phieu, "Lifecycle", -1, (int)ReturnLifecycleStatus.Requested, yeuCau.ActorType,
            yeuCau.ActorId, yeuCau.ReasonCode, yeuCau.ReasonText, at);
        await SuKien.DaYeuCauAsync(phieu, dongTra, moc);

        Logger.LogInformation(
            "PHIẾU TRẢ (`S14`): tạo {Phieu} cho đơn {Don} · {SoDong} dòng · lý do {LyDo}. [S14-TAO]",
            phieu.ReturnNumber, don.Number, dongTra.Count, yeuCau.ReasonCode);

        return phieu;
    }

    /// <summary>`BR-SAL-006-001` (F19): đơn đã giao **và** còn trong `Orders.ReturnWindowDays` ngày kể từ lần giao gần nhất.</summary>
    private async Task KiemCuaSoDoiTraAsync(Order don, DateTime at)
    {
        if (don.FulfillmentStatus != FulfillmentStatus.Delivered)
        {
            throw NgoaiCuaSo("Chỉ tạo phiếu trả khi đơn đã GIAO THÀNH CÔNG.");
        }

        var lichSuGiao = await LichSuDon.GetListAsync(x => x.OrderId == don.Id
            && x.Axis == nameof(OrderAxis.Fulfillment) && x.ToStatus == (int)FulfillmentStatus.Delivered);

        if (lichSuGiao.Count == 0)
        {
            throw NgoaiCuaSo("Đơn không có mốc giao thành công ⇒ không tính được cửa sổ đổi trả.");
        }

        var soNgay = await LayCuaSoDoiTraAsync();
        var mocGiao = lichSuGiao.Max(x => x.OccurredAtUtc);

        if (at - mocGiao > TimeSpan.FromDays(soNgay))
        {
            throw NgoaiCuaSo($"Đã quá cửa sổ đổi trả {soNgay} ngày kể từ lúc giao thành công.")
                .WithData("mocGiaoUtc", mocGiao).WithData("soNgayCuaSo", soNgay);
        }

        BusinessException NgoaiCuaSo(string lyDo) => new BusinessException(SalesErrorCodes.TraHangNgoaiCuaSo)
            .WithData("lyDo", lyDo).WithData("orderId", don.Id);
    }

    /// <summary>`Returns.RequireGoodsReceipt`. Chuỗi không đọc được ⇒ `true` (chặt hơn).</summary>
    private Task<bool> LayDoiNhanDuHangAsync() => LayCoAsync(TenChinhSach.TraHang_DoiNhanHangMoiHoan, macDinh: true);

    private async Task<bool> LayCoAsync(string ten, bool macDinh)
    {
        var giaTriTho = await Settings.GetOrNullAsync(ten);
        var co = ChinhSach.DocCo(giaTriTho, macDinh, out var hopLe);

        if (!hopLe)
        {
            Logger.LogWarning(
                "Setting {Ten} có giá trị KHÔNG hợp lệ ({GiaTri}) ⇒ dùng mặc định `{MacDinh}`. [SAL-006-SETTING]", ten, giaTriTho, macDinh);
        }

        return co;
    }

    private async Task<int> LaySoLanHoanToiDaAsync()
    {
        const int macDinh = 3;
        var giaTriTho = await Settings.GetOrNullAsync(TenChinhSach.TraHang_SoLanHoanToiDa);
        var soLan = ChinhSach.DocSo(giaTriTho, macDinh, out var hopLe);

        if (!hopLe)
        {
            Logger.LogWarning(
                "Setting {Ten} có giá trị KHÔNG hợp lệ ({GiaTri}) ⇒ dùng mặc định {MacDinh}. [SAL-006-SETTING]",
                TenChinhSach.TraHang_SoLanHoanToiDa, giaTriTho, macDinh);
        }

        return KepSoNguyen(TenChinhSach.TraHang_SoLanHoanToiDa, soLan, int.MaxValue);
    }

    /// <summary>Setting sai định dạng ⇒ dùng mặc định và ghi cảnh báo, không làm chết API.</summary>
    private async Task<int> LayCuaSoDoiTraAsync()
    {
        var giaTriTho = await Settings.GetOrNullAsync(TenChinhSach.DonHang_CuaSoDoiTra_Ngay);
        var soNgay = ChinhSach.DocSo(giaTriTho, 7, out var hopLe);

        if (!hopLe)
        {
            Logger.LogWarning(
                "Setting {Ten} có giá trị KHÔNG hợp lệ ({GiaTri}) ⇒ dùng mặc định 7 ngày. [SAL-003-CUA-SO]",
                TenChinhSach.DonHang_CuaSoDoiTra_Ngay, giaTriTho);
        }

        return KepSoNguyen(TenChinhSach.DonHang_CuaSoDoiTra_Ngay, soNgay, TranCuaSoDoiTra_Ngay);
    }

    /// <summary>100 năm, coi như không giới hạn; lớn hơn nữa thì `TimeSpan.FromDays` tràn số.</summary>
    private const int TranCuaSoDoiTra_Ngay = 36_500;

    /// <summary>Setting quá lớn ⇒ dùng trần và ghi cảnh báo; để nguyên thì ép kiểu tràn số và API ra `500`.</summary>
    private int KepSoNguyen(string ten, decimal so, int tran)
    {
        if (so <= tran)
        {
            return (int)Math.Floor(so);
        }

        Logger.LogWarning("Setting {Ten} = {GiaTri} vượt trần {Tran} ⇒ dùng trần. [SAL-006-SETTING]", ten, so, tran);
        return tran;
    }

    /// <summary>Giữ chỗ trả trên dòng đơn và dựng dòng trả với tiền hoàn theo `BR-SAL-006-005`. **Chưa** ghi dòng trả.</summary>
    private async Task<List<OrderReturnLine>> TaoDongTraAsync(
        OrderReturn phieu, Order don, IReadOnlyCollection<(Guid OrderLineId, int Quantity)> lines)
    {
        var dongDon = await _dongDon.GetListAsync(x => x.OrderId == don.Id);
        var theoId = dongDon.ToDictionary(x => x.Id);
        var phanBo = ReturnRefundCalculator.PhanBo(dongDon, don.DiscountTotal, don.TaxTotal, don.Currency);
        var ketQua = new List<OrderReturnLine>();

        foreach (var (orderLineId, soLuong) in lines)
        {
            if (!theoId.TryGetValue(orderLineId, out var dongGoc))
            {
                throw Loi("Dòng đơn KHÔNG thuộc đơn này.").WithData("orderLineId", orderLineId);
            }

            var cuaDong = phanBo[orderLineId];
            var daTraTruoc = dongGoc.ReturnedQuantity;      // đọc **trước** `TangTra`

            if (daTraTruoc > 0)
            {
                foreach (var cu in await LayDongTraConHieuLucAsync(don.Id, orderLineId))
                {
                    ReturnRefundCalculator.KiemPhanBoKhongDoi(
                        cuaDong, cu.OrderDiscountAllocatedSnapshot, cu.OrderTaxAllocatedSnapshot);
                }
            }

            // HÀNG RÀO ADR-11 — kiểm **và** giữ chỗ trên chính dòng đơn.
            dongGoc.TangTra(soLuong);
            await _dongDon.UpdateAsync(dongGoc, autoSave: false);

            ketQua.Add(new OrderReturnLine(
                GuidGenerator.Create(), phieu.Id, dongGoc.Id, dongGoc.Sku, soLuong,
                dongGoc.UnitPrice, dongGoc.DiscountAmount, dongGoc.TaxAmount, dongGoc.Quantity, daTraTruoc,
                cuaDong.Giam, cuaDong.Thue, don.Currency));
        }

        return ketQua;
    }

    /// <summary>Các lần trả trước của một dòng đơn, trừ phiếu bị từ chối/huỷ (đã nhả giữ chỗ).</summary>
    private async Task<List<OrderReturnLine>> LayDongTraConHieuLucAsync(Guid orderId, Guid orderLineId)
    {
        var phieu = (await _phieuTra.GetListAsync(x => x.OrderId == orderId
                && x.Status != ReturnLifecycleStatus.Rejected && x.Status != ReturnLifecycleStatus.Cancelled))
            .Select(x => x.Id).ToHashSet();

        return (await _dongTra.GetListAsync(x => x.OrderLineId == orderLineId)).Where(x => phieu.Contains(x.ReturnId)).ToList();
    }

    private void DemYeuCauTra(string kenh, string ketQua)
        => Metrics?.SalesReturnRequested.Add(1,
            new KeyValuePair<string, object?>(eCommerceMetricTags.Channel, kenh),
            new KeyValuePair<string, object?>(eCommerceMetricTags.Result, ketQua));

    private void DemDongPhieu(string kenh, string ketQua)
        => Metrics?.SalesReturnClosed.Add(1,
            new KeyValuePair<string, object?>(eCommerceMetricTags.Channel, kenh),
            new KeyValuePair<string, object?>(eCommerceMetricTags.Result, ketQua));

    /// <summary>Đếm sau commit: UoW rollback (cổng điểm hoặc sổ thanh toán NÉM) thì không có gì để đếm.</summary>
    private void SauCommit(Action phat)
        => UowManager.Current?.OnCompleted(() =>
        {
            phat();
            return Task.CompletedTask;
        });

    /// <summary>
    /// Lỗi lưu do người khác vừa sửa cùng phiếu/đơn: phiên bản lệch, trùng số phiên bản của dòng lịch sử, hoặc trùng lần hoàn.
    /// </summary>
    public static bool LaXungDotPhienBan(Exception ex)
        => ex is AbpDbConcurrencyException
            || LaTrungUnique(ex, [.. SalesConsts.IndexPhienBanLichSu, .. SalesConsts.IndexLanHoanTien]);

    /// <summary>Đọc `SqlState`/`ConstraintName` không phụ thuộc trực tiếp Npgsql.</summary>
    private static bool LaTrungUnique(Exception ex, params string[] tenIndex)
    {
        for (var e = (Exception?)ex; e is not null; e = e.InnerException)
        {
            if (e is DbException db
                && ViPhamRangBuocDb.LaViPhamDuyNhat(db.SqlState)
                && e.GetType().GetProperty("ConstraintName")?.GetValue(e) is string ten && tenIndex.Contains(ten))
            {
                return true;
            }
        }

        return false;
    }

    /// <param name="kiemKhoNhan">Như ở <see cref="TaoPhieuAsync"/>. Từ chối và huỷ không kiểm kho: đó là lối ra của phiếu có kho hỏng.</param>
    public async Task<OrderReturn> DuyetAsync(
        Guid id, StatusActorType actorType, Guid? actorId, Func<Guid, Task> kiemKhoNhan, DateTime? atUtc = null)
    {
        ArgumentNullException.ThrowIfNull(kiemKhoNhan);

        var phieu = await KhoaVaLayAsync(id);
        var truoc = phieu.Status;

        // Trạng thái xét trước kho: phiếu không còn `Requested` thì `Duyet` ném `Sales:0010`, dù kho cũng hỏng.
        if (truoc == ReturnLifecycleStatus.Requested)
        {
            await kiemKhoNhan(phieu.WarehouseId);
        }

        phieu.Duyet(actorType.ToString(), actorId);

        var don = await _don.GetAsync(phieu.OrderId);
        don.ChuyenKetThuc(ReturnStatus.ReturnApproved, actorType, actorId, "DUYET_TRA", correlationId: MaTuongQuan(), occurredAtUtc: atUtc);
        await _don.UpdateAsync(don, autoSave: false);

        var moc = await GhiLichSuAsync(phieu, "Lifecycle", (int)truoc, (int)phieu.Status, actorType, actorId, "DUYET_TRA", null, atUtc ?? DateTime.UtcNow);
        await SuKien.DaDuyetAsync(phieu, await _dongTra.GetListAsync(x => x.ReturnId == id), moc, actorId);

        return await LuuAsync(phieu);
    }

    public async Task<OrderReturn> TuChoiAsync(Guid id, string lyDo, StatusActorType actorType, Guid? actorId, DateTime? atUtc = null)
    {
        var phieu = await KhoaVaLayAsync(id);
        var truoc = phieu.Status;
        var truocTien = phieu.RefundStatus;

        phieu.TuChoi(actorType.ToString(), actorId, lyDo);

        await TraLaiDaGiuAsync(phieu);
        await _phieuTra.UpdateAsync(phieu, autoSave: false);

        var don = await _don.GetAsync(phieu.OrderId);
        don.ChuyenKetThuc(
            ReturnStatus.ReturnRejected, actorType, actorId, "TU_CHOI_TRA", MaTuongQuan(), reasonText: lyDo, occurredAtUtc: atUtc);
        await _don.UpdateAsync(don, autoSave: false);

        var moc = await GhiLichSuAsync(phieu, "Lifecycle", (int)truoc, (int)phieu.Status, actorType, actorId, "TU_CHOI_TRA", lyDo, atUtc ?? DateTime.UtcNow);
        await SuKien.DaTuChoiAsync(phieu, await _dongTra.GetListAsync(x => x.ReturnId == id), moc, "TU_CHOI_TRA");
        await GhiLichSuAsync(phieu, "Refund", (int)truocTien, (int)phieu.RefundStatus, actorType, actorId, "TU_CHOI_TRA", lyDo, atUtc ?? DateTime.UtcNow);

        return await LuuAsync(phieu);
    }

    public async Task<OrderReturn> HuyAsync(Guid id, string lyDo, StatusActorType actorType, Guid? actorId, DateTime? atUtc = null)
    {
        var phieu = await KhoaVaLayAsync(id);
        var truoc = phieu.Status;
        var truocTien = phieu.RefundStatus;

        phieu.Huy(actorType.ToString(), actorId, lyDo);

        await TraLaiDaGiuAsync(phieu);
        await _phieuTra.UpdateAsync(phieu, autoSave: false);

        // `SAL-003` CR-3 — đơn về `Open` để tạo lại phiếu được. Ánh xạ **chặt** (`D-135`): bảng cạnh không tự
        // bắt được ca lệch chéo (phiếu `Requested`, đơn `ReturnApproved`) nên phải so ở đây, và **không** dùng
        // nhánh "trùng đích thì bỏ qua" của `ChuyenDonAsync`.
        var don = await _don.GetAsync(phieu.OrderId);
        var canCo = truoc == ReturnLifecycleStatus.Requested ? ReturnStatus.ReturnRequested : ReturnStatus.ReturnApproved;

        if (don.ReturnStatus != canCo)
        {
            throw new BusinessException(OrderErrorCodes.ChuyenTrangThaiKhongHopLe)
                .WithData("axis", nameof(OrderAxis.Closure))
                .WithData("from", (int)don.ReturnStatus)
                .WithData("to", (int)ReturnStatus.Open);
        }

        don.ChuyenKetThuc(ReturnStatus.Open, actorType, actorId, "HUY_TRA", MaTuongQuan(), reasonText: lyDo, occurredAtUtc: atUtc);
        await _don.UpdateAsync(don, autoSave: false);

        await GhiLichSuAsync(phieu, "Lifecycle", (int)truoc, (int)phieu.Status, actorType, actorId, "HUY_TRA", lyDo, atUtc ?? DateTime.UtcNow);
        await GhiLichSuAsync(phieu, "Refund", (int)truocTien, (int)phieu.RefundStatus, actorType, actorId, "HUY_TRA", lyDo, atUtc ?? DateTime.UtcNow);

        return await LuuAsync(phieu);
    }

    /// <summary>
    /// Đánh dấu một phiếu quá hạn gửi hàng (`SAL-006-arch` §5.8, `D-656`). Chạy trong UoW của bên gọi: giữ khoá phiếu rồi mới đọc.
    /// `false` = 0 ghi: phiếu không còn chờ hàng, chưa quá hạn, đã chi tiền, hoặc không thấy mốc duyệt.
    /// </summary>
    public async Task<bool> DanhDauQuaHanGuiHangAsync(Guid id, DateTime lucUtc)
    {
        var phieu = await KhoaVaLayAsync(id);

        if (phieu.Status != ReturnLifecycleStatus.Approved || phieu.GoodsStatus != ReturnGoodsStatus.Awaiting)
        {
            return false;
        }

        // Mốc là lúc DUYỆT, không phải lúc tạo: phiếu duyệt muộn sẽ bị đánh dấu gần như ngay, mà `NotReturned` không quay lại được.
        var duyet = await _lichSu.FirstOrDefaultAsync(
            x => x.ReturnId == id && x.Axis == "Lifecycle" && x.ToStatus == (int)ReturnLifecycleStatus.Approved);

        if (duyet is null)
        {
            Logger.LogWarning("Phiếu {ReturnId} đã duyệt mà không có dòng lịch sử duyệt ⇒ không tính được hạn. [SAL-006-QUA-HAN-THIEU-MOC]", id);
            return false;
        }

        if ((lucUtc - duyet.OccurredAtUtc).TotalDays <= (double)await LayHanGuiHangAsync())
        {
            return false;
        }

        if (!phieu.ChuaChiTien)
        {
            Logger.LogWarning(
                "Phiếu {ReturnId} quá hạn gửi hàng nhưng đã chi tiền (trục tiền {RefundStatus}) ⇒ không đánh dấu, cần người xử lý. " +
                "[SAL-006-QUA-HAN-CO-TIEN]", id, phieu.RefundStatus);
            return false;
        }

        var truoc = phieu.GoodsStatus;
        phieu.DanhDauKhongGuiHang();

        await GhiLichSuAsync(phieu, "Goods", (int)truoc, (int)phieu.GoodsStatus, StatusActorType.SystemJob, null,
            "QUA_HAN_GUI_HANG", null, lucUtc);
        await LuuAsync(phieu);

        return true;
    }

    /// <summary>`Orders.ReturnDeadlineDays`. Chuỗi không đọc được ⇒ 14 ngày và cảnh báo.</summary>
    private async Task<decimal> LayHanGuiHangAsync()
    {
        var giaTriTho = await Settings.GetOrNullAsync(TenChinhSach.TraHang_HanGuiHang_Ngay);
        var soNgay = ChinhSach.DocSo(giaTriTho, 14, out var hopLe);

        if (!hopLe)
        {
            Logger.LogWarning(
                "Setting {Ten} có giá trị KHÔNG hợp lệ ({GiaTri}) ⇒ dùng mặc định 14 ngày. [SAL-006-SETTING]",
                TenChinhSach.TraHang_HanGuiHang_Ngay, giaTriTho);
        }

        return soNgay;
    }

    /// <summary>
    /// Ghi nhận một **đợt** nhận hàng (số luỹ kế — <see cref="OrderReturn.NhanHang"/>). Trả phần tăng thêm từng dòng để bên
    /// gọi nhập kho **trong cùng UoW**; danh sách rỗng = gửi lại đợt đã áp, 0 ghi.
    /// </summary>
    public async Task<(OrderReturn Phieu, IReadOnlyList<(OrderReturnLine Dong, int Delta)> PhanTang)> NhanHangAsync(
        Guid id,
        int receiptRevision,
        IReadOnlyCollection<(Guid ReturnLineId, int ReceivedQuantity, ReturnDisposition Disposition)> ketQua,
        StatusActorType actorType,
        Guid? actorId,
        DateTime? atUtc = null)
    {
        var at = atUtc ?? DateTime.UtcNow;
        var phieu = await KhoaVaLayAsync(id);

        var dong = await _dongTra.GetListAsync(x => x.ReturnId == id);
        var theoId = dong.ToDictionary(x => x.Id);

        var capNhat = new List<(OrderReturnLine, int, ReturnDisposition)>();

        foreach (var (returnLineId, soLuong, xuLy) in ketQua)
        {
            if (!theoId.TryGetValue(returnLineId, out var d))
            {
                throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                    .WithData("lyDo", "Dòng trả KHÔNG thuộc phiếu này.").WithData("returnLineId", returnLineId);
            }

            if (capNhat.Any(x => x.Item1.Id == returnLineId))
            {
                throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                    .WithData("lyDo", "Một dòng trả bị gửi hai lần trong cùng đợt nhận.").WithData("returnLineId", returnLineId);
            }

            capNhat.Add((d, soLuong, xuLy));
        }

        // 🚨 `S14F` — "nhận đủ" phải tính trên **TOÀN BỘ** dòng của phiếu, không phải tập con của lần gọi.
        // 📌 Số nhận hiệu lực của một dòng sau lần gọi này = số sắp ghi (khi > 0); `0` + `Unset` là **no-op**
        // nên giữ nguyên số đã có. Đây đúng là giá trị `GhiNhanHang` sẽ để lại trên dòng.
        var soNhanSau = dong.ToDictionary(x => x.Id, x => x.ReceivedQuantity);

        foreach (var (d, soLuong, _) in capNhat)
        {
            if (soLuong > 0)
            {
                soNhanSau[d.Id] = soLuong;
            }
        }

        var daNhanDuTatCaDong = dong.Count > 0
            && dong.All(x => soNhanSau[x.Id] >= x.Quantity);

        var truocLifecycle = phieu.Status;
        var truocGoods = phieu.GoodsStatus;

        var phanTang = phieu.NhanHang(actorType.ToString(), actorId, receiptRevision, capNhat, daNhanDuTatCaDong, at);

        if (phanTang.Count == 0)
        {
            return (phieu, phanTang);
        }

        foreach (var (d, _, _) in capNhat)
        {
            await _dongTra.UpdateAsync(d, autoSave: false);
        }

        // Hàng đã về **đủ** ⇒ đơn sang `Returned`; mới về **một phần** ⇒ đơn sang `PartiallyReturned`
        // (qua máy trạng thái, **không** gán tay). 🆕 `S14H`.
        //
        // 🔒 **CHỈ CHUYỂN KHI TRẠNG THÁI ĐƠN THỰC SỰ ĐỔI** — `ChuyenDonAsync` tự bỏ qua khi đơn đã ở đúng
        // trạng thái đích. 📌 Nếu không bỏ qua: nhận thêm một phần nữa khi đơn đã `PartiallyReturned` sẽ gọi
        // cạnh tự thân (`from = to`) ⇒ máy trạng thái NÉM `0001` **dù nghiệp vụ hợp lệ**. Và "nhận một phần"
        // **không** được kéo đơn lùi/xuống trạng thái khác.
        if (phieu.Status == ReturnLifecycleStatus.Received)
        {
            await ChuyenDonAsync(phieu.OrderId, ReturnStatus.Returned, "DA_TRA", actorType, actorId, at);
        }
        else if (phieu.GoodsStatus == ReturnGoodsStatus.PartiallyReceived)
        {
            await ChuyenDonAsync(phieu.OrderId, ReturnStatus.PartiallyReturned, "NHAN_MOT_PHAN", actorType, actorId, at);
        }

        await _phieuTra.UpdateAsync(phieu, autoSave: false);

        var moc = await GhiLichSuAsync(phieu, "Goods", (int)truocGoods, (int)phieu.GoodsStatus, actorType, actorId, "NHAN_HANG", null, at);
        await SuKien.DaNhanHangAsync(phieu, dong, moc);

        if (truocLifecycle != phieu.Status)
        {
            await GhiLichSuAsync(phieu, "Lifecycle", (int)truocLifecycle, (int)phieu.Status, actorType, actorId, "NHAN_HANG", null, at);
        }

        return (await LuuAsync(phieu), phanTang);
    }

    public async Task<OrderReturn> DongAsync(Guid id, StatusActorType actorType, Guid? actorId, DateTime? atUtc = null)
    {
        var phieu = await KhoaVaLayAsync(id);
        var truoc = phieu.Status;
        var dong = await _dongTra.GetListAsync(x => x.ReturnId == id);

        try
        {
            KiemPhieuCuSaiTien(id, dong);
            phieu.Dong(actorType.ToString(), actorId, atUtc ?? DateTime.UtcNow);
        }
        catch (BusinessException) when (phieu.ConMo)
        {
            DemDongPhieu(phieu.ChannelCode, phieu.HangDaXong ? "blocked_refund" : "blocked_goods");
            throw;
        }

        await _phieuTra.UpdateAsync(phieu, autoSave: false);

        var moc = await GhiLichSuAsync(phieu, "Lifecycle", (int)truoc, (int)phieu.Status, actorType, actorId, "DONG_PHIEU", null, atUtc ?? DateTime.UtcNow);
        await SuKien.DaDongAsync(phieu, dong, moc);
        SauCommit(() => DemDongPhieu(phieu.ChannelCode, "closed"));

        return await LuuAsync(phieu);
    }

    /// <summary>`AQ7` — số tiền của phiếu cũ tính theo công thức sai ⇒ không hoàn, không chốt, không đóng.</summary>
    private static void KiemPhieuCuSaiTien(Guid id, IReadOnlyCollection<OrderReturnLine> dong)
    {
        if (dong.Any(x => x.SaiTienKieuCu))
        {
            throw Loi("Phiếu cũ tính sai tiền hoàn ⇒ không hoàn, chốt hay đóng được cho tới khi có người duyệt sửa số tiền.")
                .WithData("returnId", id);
        }
    }

    /// <summary>
    /// Số cần trừ khỏi sổ khách khi đóng <paramref name="phieu"/> (`BR-SAL-006-023`). `null` = không có gì để đảo: đơn không có
    /// khách, hoặc chưa từng ghi sổ khách.
    /// </summary>
    public async Task<DaoSoKhachKhiDong?> TinhDaoSoKhachAsync(OrderReturn phieu)
    {
        var don = await _don.GetAsync(phieu.OrderId);

        if (don.CustomerId is not { } khachId || don.CustomerLedgerPostedAtUtc is null)
        {
            return null;
        }

        var phieuDaDong = await _phieuTra.GetListAsync(x => x.OrderId == phieu.OrderId && x.Id != phieu.Id
            && x.Status == ReturnLifecycleStatus.Closed);
        var idDaDong = phieuDaDong.Select(x => x.Id).ToList();
        var dongDaDong = await _dongTra.GetListAsync(x => idDaDong.Contains(x.ReturnId));
        var dongPhieuNay = await _dongTra.GetListAsync(x => x.ReturnId == phieu.Id);

        // Tiền HÀNG của phiếu, không gồm thuế (`D-136`). `SalesCustomerTurnoverReader` cộng cùng công thức bằng truy vấn.
        var vTruoc = dongDaDong.Sum(x => x.RefundAmount) - phieuDaDong.Sum(x => x.TaxRefundedAmount);
        var phieuNay = dongPhieuNay.Sum(x => x.RefundAmount) - phieu.TaxRefundedAmount;

        return new DaoSoKhachKhiDong(khachId, don.Subtotal - don.DiscountTotal, vTruoc + phieuNay, vTruoc);
    }

    /// <summary>
    /// Ghi nhận một lần **hoàn tay** có chứng từ; không gọi cổng. Thứ tự kiểm cố định theo `SAL-006-arch` §5.5, sai bước nào NÉM ở
    /// bước đó và 0 ghi. Gửi lại đúng lần hoàn cuối với đúng nội dung ⇒ trả phiếu hiện tại, 0 ghi.
    /// </summary>
    /// <param name="ghiVaoGiaoDich">
    /// Kiểm trần và ghi vào giao dịch thanh toán gốc (module `PaymentHub`), chạy sau mọi phép kiểm của phiếu, dưới khoá phiếu, cùng
    /// UoW. Nhận số tiền đã làm tròn và chứng từ đã chuẩn hoá; trả `null` khi đơn không có giao dịch đã thu.
    /// </param>
    public async Task<OrderReturn> GhiNhanHoanTienAsync(
        Guid id,
        YeuCauHoanTay yeuCau,
        Func<OrderReturn, decimal, string, Task<GiaoDichDaHoan?>> ghiVaoGiaoDich,
        StatusActorType actorType,
        Guid? actorId)
    {
        var phieu = await KhoaVaLayAsync(id);
        var lanHoan = await LanHoan.GetListAsync(x => x.ReturnId == id);

        if (LaGuiLaiLanHoan(phieu, lanHoan, yeuCau))
        {
            return phieu;
        }

        KiemTienConMo(phieu, lanHoan);
        var dong = await _dongTra.GetListAsync(x => x.ReturnId == id);
        KiemPhieuCuSaiTien(id, dong);
        phieu.KiemHangTruocKhiHoan(await LayDoiNhanDuHangAsync());
        var chungTu = OrderRefund.ChuanHoaChungTu(yeuCau.ChungTu);
        var tongDeNghi = dong.Sum(x => x.RefundAmount);
        var soTien = phieu.TinhSoHoan(yeuCau.SoTien, tongDeNghi);

        var giaoDich = await ghiVaoGiaoDich(phieu, soTien, chungTu);

        if (giaoDich is null)
        {
            Logger.LogWarning(
                "PHIẾU TRẢ: hoàn tay {SoTien} {TienTe} cho phiếu {Phieu} mà đơn {Don} không có giao dịch đã thu ⇒ trục thanh toán của " +
                "đơn không đổi. [SAL-006-HOAN-KHONG-GIAO-DICH]",
                soTien, phieu.RefundCurrency, phieu.ReturnNumber, phieu.OrderId);
        }

        var truocTien = phieu.RefundStatus;
        var truocVersion = phieu.Version;
        var at = DateTime.UtcNow;

        phieu.GhiNhanHoanTien(soTien, ReturnRefundMethod.Manual, tongDeNghi);
        await _phieuTra.UpdateAsync(phieu, autoSave: false);

        var lan = OrderRefund.HoanTay(
            GuidGenerator.Create(), phieu, yeuCau.AttemptNo, soTien, chungTu, giaoDich, yeuCau.CorrelationId, at);
        await LanHoan.InsertAsync(lan, autoSave: false);

        // Hai cạnh trong một lời gọi ⇒ hai dòng lịch sử trục `Refund`, mỗi dòng một `Version`. Lịch sử giữ
        // **trạng thái**; số tiền ở `RefundedAmount` + audit ABP.
        await GhiLichSuAsync(phieu, "Refund", (int)truocTien, (int)ReturnRefundStatus.Processing,
            actorType, actorId, "HOAN_TIEN", null, at, truocVersion + 1);
        var moc = await GhiLichSuAsync(phieu, "Refund", (int)ReturnRefundStatus.Processing, (int)phieu.RefundStatus,
            actorType, actorId, "HOAN_TIEN", null, at, truocVersion + 2);

        await SuKien.DaHoanTienAsync(phieu, lan, moc);
        SauCommit(() => DemTienHoan(phieu, lan));

        return await LuuAsync(phieu);
    }

    /// <summary>Hoàn qua cổng tắt mặc định (`Returns.GatewayRefundEnabled`), giá trị không đọc được cũng là tắt ⇒ NÉM `Return:0015`.</summary>
    public async Task KiemHoanQuaCongDangBatAsync()
    {
        if (!await LayCoAsync(TenChinhSach.TraHang_BatHoanQuaCong, macDinh: false))
        {
            throw new BusinessException(SalesErrorCodes.HoanQuaCongDangTat)
                .WithData("lyDo", "Chưa bật hoàn tiền qua cổng, hãy ghi nhận hoàn tay có chứng từ.");
        }
    }

    /// <summary>
    /// UoW 1 của hoàn **qua cổng** (`SAL-006-arch` §5.6): kiểm theo thứ tự cố định rồi ghi lần hoàn `Processing`. Không gọi cổng. Bên
    /// gọi phải commit UoW này **trước** khi gửi lệnh hoàn, để tiến trình chết giữa chừng vẫn còn dấu vết.
    /// </summary>
    /// <param name="timGiaoDich">Giao dịch đã thu của đơn; `null` khi không có.</param>
    /// <param name="chuanBi">Kiểm trần giao dịch và chuẩn bị dòng hoàn ở `PaymentHub`, chạy sau mọi phép kiểm của phiếu.</param>
    public async Task<OrderRefund> BatDauHoanQuaCongAsync<TGiaoDich>(
        Guid id,
        YeuCauHoanQuaCong yeuCau,
        Func<OrderReturn, Task<TGiaoDich?>> timGiaoDich,
        Func<OrderReturn, decimal, TGiaoDich, Task<GiaoDichDaHoan>> chuanBi,
        StatusActorType actorType,
        Guid? actorId)
        where TGiaoDich : class
    {
        var phieu = await KhoaVaLayAsync(id);
        var lanHoan = await LanHoan.GetListAsync(x => x.ReturnId == id);
        var lanCuoi = lanHoan.Max(x => (int?)x.AttemptNo) ?? 0;

        if (yeuCau.AttemptNo != lanCuoi + 1)
        {
            throw LoiSoLanHoan(id, yeuCau.AttemptNo, lanCuoi);
        }

        KiemTienConMo(phieu, lanHoan);
        var dong = await _dongTra.GetListAsync(x => x.ReturnId == id);
        KiemPhieuCuSaiTien(id, dong);
        phieu.KiemHangTruocKhiHoan(await LayDoiNhanDuHangAsync());

        var giaoDich = await timGiaoDich(phieu)
            ?? throw new BusinessException(SalesErrorCodes.HoanTienKhongCoGiaoDich)
                .WithData("lyDo", "Đơn chưa thu tiền, không thể hoàn qua cổng thanh toán.").WithData("orderId", phieu.OrderId);

        await KiemConLuotQuaCongAsync(id, lanHoan);
        var soTien = phieu.TinhSoHoan(yeuCau.SoTien, dong.Sum(x => x.RefundAmount));
        var daChuanBi = await chuanBi(phieu, soTien, giaoDich);

        var truocTien = phieu.RefundStatus;
        var at = DateTime.UtcNow;
        phieu.BatDauHoanQuaCong();
        await _phieuTra.UpdateAsync(phieu, autoSave: false);

        var lan = OrderRefund.QuaCong(GuidGenerator.Create(), phieu, yeuCau.AttemptNo, soTien, daChuanBi, yeuCau.CorrelationId, at);
        await LanHoan.InsertAsync(lan, autoSave: false);

        await GhiLichSuAsync(phieu, "Refund", (int)truocTien, (int)phieu.RefundStatus, actorType, actorId, "HOAN_QUA_CONG", null, at);
        await LuuAsync(phieu);

        return lan;
    }

    /// <summary>
    /// Ghi kết quả của một lần hoàn qua cổng (UoW 2, hoặc job đối soát). Lần hoàn đã có kết luận ⇒ NÉM `Sales:0010`, 0 ghi: tiền không
    /// bao giờ được cộng hai lần cho một lần hoàn.
    /// </summary>
    /// <param name="nguon">Định danh nguồn kết quả (mã cổng, tên job), vào lịch sử vì không có người thao tác.</param>
    public async Task<OrderReturn> GhiKetQuaHoanQuaCongAsync(
        Guid id, Guid lanHoanId, KetQuaHoanQuaCong ketQua, StatusActorType actorType, string nguon)
    {
        var phieu = await KhoaVaLayAsync(id);
        var lan = await LanHoan.FindAsync(lanHoanId);

        if (lan is null || lan.ReturnId != id)
        {
            throw Loi("Không tìm thấy lần hoàn của phiếu.").WithData("returnId", id).WithData("refundId", lanHoanId);
        }

        var dong = await _dongTra.GetListAsync(x => x.ReturnId == id);
        var truocTien = phieu.RefundStatus;

        lan.GhiKetQuaCong(ketQua);
        phieu.GhiKetQuaHoanQuaCong(ketQua.Status, lan.Amount, dong.Sum(x => x.RefundAmount));
        await LanHoan.UpdateAsync(lan, autoSave: false);
        await _phieuTra.UpdateAsync(phieu, autoSave: false);

        var moc = await GhiLichSuAsync(phieu, GhepKetQuaHoan.TrucTien, (int)truocTien, (int)phieu.RefundStatus, actorType, null,
            GhepKetQuaHoan.LyDoKetQuaCong, nguon, DateTime.UtcNow);

        if (ketQua.Status == OrderRefundStatus.Succeeded)
        {
            await SuKien.DaHoanTienAsync(phieu, lan, moc);
        }

        if (ketQua.Status == OrderRefundStatus.Unknown)
        {
            Logger.LogWarning(
                "PHIẾU TRẢ: CHƯA RÕ kết quả hoàn qua cổng — phiếu {Phieu} ({ReturnId}), lần {Lan}, {SoTien} {TienTe}. CẤM hoàn lại, chờ " +
                "đối soát. [SAL-006-HOAN-CHUA-RO]",
                phieu.ReturnNumber, phieu.Id, lan.AttemptNo, lan.Amount, lan.Currency);
        }

        SauCommit(() =>
        {
            DemTienHoan(phieu, lan);

            if (lan.Status == OrderRefundStatus.Unknown)
            {
                Metrics?.SalesRefundUnknown.Add(1,
                    new KeyValuePair<string, object?>(eCommerceMetricTags.Channel, phieu.ChannelCode),
                    new KeyValuePair<string, object?>(eCommerceMetricTags.Result, "unknown"));
            }
        });

        return await LuuAsync(phieu);
    }

    /// <summary>Cờ và trần của đường hoàn qua cổng cho bên đọc (màn hình), cùng nguồn với hai guard. 0 ghi.</summary>
    public async Task<ChinhSachHoanQuaCong> LayChinhSachHoanQuaCongAsync()
        => new(await LayCoAsync(TenChinhSach.TraHang_BatHoanQuaCong, macDinh: false), await LaySoLanHoanToiDaAsync());

    /// <summary>
    /// Số đơn cho bên đọc (màn hình), **một** truy vấn cho mọi đơn được hỏi, qua repository nên giữ tenant filter. Đơn không
    /// đọc được thì vắng mặt trong kết quả. 0 ghi.
    /// </summary>
    public async Task<IReadOnlyDictionary<Guid, string>> LaySoDonAsync(IReadOnlyCollection<Guid> orderIds)
    {
        var ids = orderIds.Distinct().ToList();

        return ids.Count == 0
            ? new Dictionary<Guid, string>()
            : (await _don.GetListAsync(x => ids.Contains(x.Id))).ToDictionary(x => x.Id, x => x.Number);
    }

    /// <summary>Trần số lần cổng từ chối, đếm cả đời phiếu (`D-657`): hoàn tay xen giữa không làm mới số lần, và không bị trần này.</summary>
    private async Task KiemConLuotQuaCongAsync(Guid id, IReadOnlyCollection<OrderRefund> lanHoan)
    {
        var toiDa = await LaySoLanHoanToiDaAsync();
        var daHong = ChinhSachHoanQuaCong.DemLanCongTuChoi(lanHoan);

        if (daHong < toiDa)
        {
            return;
        }

        Logger.LogWarning(
            "PHIẾU TRẢ: phiếu {ReturnId} đã bị cổng từ chối hoàn {DaHong}/{ToiDa} lần ⇒ chỉ còn hoàn tay. [SAL-006-HET-LUOT-CONG]",
            id, daHong, toiDa);

        throw new BusinessException(SalesErrorCodes.HoanTienHetLanThu)
            .WithData("lyDo", "Đã vượt số lần thử hoàn tiền qua cổng, hãy ghi nhận hoàn tay có chứng từ.")
            .WithData("returnId", id).WithData("soLanHong", daHong).WithData("toiDa", toiDa);
    }

    private void DemTienHoan(OrderReturn phieu, OrderRefund lan)
        => Metrics?.SalesRefundedMinorUnits.Add(DonViNhoNhat(lan.Amount, lan.Currency),
            new KeyValuePair<string, object?>(eCommerceMetricTags.Channel, phieu.ChannelCode),
            new KeyValuePair<string, object?>(eCommerceMetricTags.Result, lan.Status switch
            {
                OrderRefundStatus.Succeeded => "succeeded",
                OrderRefundStatus.Failed => "failed",
                _ => "unknown"
            }));

    /// <summary>
    /// "Chốt tiền hoàn": kế toán xác nhận không trả thêm nữa, bắt buộc lý do. Không chi tiền nên không đòi hàng đã về; phiếu vẫn không
    /// đóng được khi hàng chưa về.
    /// </summary>
    public async Task<OrderReturn> ChotTienHoanAsync(Guid id, string? lyDo, StatusActorType actorType, Guid? actorId)
    {
        var phieu = await KhoaVaLayAsync(id);
        KiemTienConMo(phieu, await LanHoan.GetListAsync(x => x.ReturnId == id));
        KiemPhieuCuSaiTien(id, await _dongTra.GetListAsync(x => x.ReturnId == id));

        var truocTien = phieu.RefundStatus;
        phieu.ChotTienHoan(lyDo);
        await _phieuTra.UpdateAsync(phieu, autoSave: false);

        await GhiLichSuAsync(phieu, "Refund", (int)truocTien, (int)phieu.RefundStatus, actorType, actorId,
            "CHOT_TIEN_HOAN", lyDo!.Trim(), DateTime.UtcNow);

        return await LuuAsync(phieu);
    }

    /// <summary>`true` = gửi lại đúng lần hoàn cuối. Số lần không phải lần kế tiếp, hoặc cùng số mà khác nội dung ⇒ NÉM.</summary>
    private static bool LaGuiLaiLanHoan(OrderReturn phieu, IReadOnlyCollection<OrderRefund> lanHoan, YeuCauHoanTay yeuCau)
    {
        var cuoi = lanHoan.MaxBy(x => x.AttemptNo);

        if (yeuCau.AttemptNo == (cuoi?.AttemptNo ?? 0) + 1)
        {
            return false;
        }

        if (cuoi is not null && yeuCau.AttemptNo == cuoi.AttemptNo && cuoi.KhopHoanTay(yeuCau.SoTien, yeuCau.ChungTu))
        {
            return true;
        }

        throw LoiSoLanHoan(phieu.Id, yeuCau.AttemptNo, cuoi?.AttemptNo ?? 0);
    }

    private static BusinessException LoiSoLanHoan(Guid returnId, int attemptNo, int lanCuoi)
        => Loi("Số lần hoàn phải là lần kế tiếp của phiếu ⇒ tải lại phiếu rồi thao tác.")
            .WithData("returnId", returnId).WithData("attemptNo", attemptNo).WithData("lastAttemptNo", lanCuoi);

    /// <summary>Trục tiền của phiếu cho đi tiếp **và** không còn lần hoàn nào đang chạy/chưa rõ (`D-657`).</summary>
    private static void KiemTienConMo(OrderReturn phieu, IReadOnlyCollection<OrderRefund> lanHoan)
    {
        phieu.KiemTienConMo();

        if (lanHoan.Any(x => x.Status is OrderRefundStatus.Processing or OrderRefundStatus.Unknown))
        {
            throw Loi("Lần hoàn trước chưa có kết quả ⇒ chờ đối soát rồi mới hoàn hay chốt tiền.").WithData("returnId", phieu.Id);
        }
    }

    private static long DonViNhoNhat(decimal soTien, string loaiTien)
    {
        for (var i = Currency.FromCode(loaiTien).DecimalDigits; i > 0; i--)
        {
            soTien *= 10m;
        }

        return (long)soTien;
    }

    /// <summary>
    /// 🆕 **`S14` phần C** — gắn chứng từ **nhập kho hàng hoàn** cho các dòng của một nhánh (sau khi gateway tạo+ghi sổ):
    /// `Restock`, hoặc hàng lỗi khi <paramref name="hangLoi"/>. Không giành khoá: `NhanHangAsync` cùng UoW đang giữ.
    /// 🔒 Kiểm **thuộc phiếu** trước khi gán: hai phiếu khác nhau không được trỏ vào cùng một dòng.
    /// </summary>
    public async Task GanChungTuKhoAsync(
        Guid returnId, Guid chungTuId, IReadOnlyCollection<Guid> returnLineIds, bool hangLoi = false)
    {
        var dong = await _dongTra.GetListAsync(x => x.ReturnId == returnId);
        var theoId = dong.ToDictionary(x => x.Id);

        foreach (var id in returnLineIds)
        {
            if (!theoId.TryGetValue(id, out var d))
            {
                throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                    .WithData("lyDo", "Dòng trả KHÔNG thuộc phiếu này.").WithData("returnLineId", id);
            }

            if (hangLoi)
            {
                d.GanChungTuHangLoi(chungTuId);
            }
            else
            {
                d.GanChungTuKho(chungTuId);
            }

            await _dongTra.UpdateAsync(d, autoSave: true);
        }
    }

    /// <summary>
    /// 🆕 **`S14H`** — đồng bộ **trục kết thúc của ĐƠN** với mức hàng hoàn đã nhận, **qua máy trạng thái**
    /// (`Order.ChuyenKetThuc`) — không gán `ReturnStatus` trực tiếp, không tự ghi `OrdStatusHistory`
    /// (aggregate đơn ghi lịch sử + phát ETO trong **cùng** transaction).
    ///
    /// 🔒 **KHÔNG chuyển khi trạng thái KHÔNG đổi:** đơn đã ở đúng trạng thái đích ⇒ trả về ngay. Hai lý do:
    /// ① máy trạng thái **không có cạnh tự thân** (`from = to` ⇒ NÉM `0001`);
    /// ② nhận thêm **một phần nữa** (đơn đã `PartiallyReturned`) là nghiệp vụ **hợp lệ** — không được biến
    /// nó thành lỗi. Đây là điểm khác với `DatTrangThaiThanhToan` (trả `false`) — ở đây là nội bộ, không lộ API.
    /// </summary>
    private async Task ChuyenDonAsync(
        Guid orderId,
        ReturnStatus moi,
        string reasonCode,
        StatusActorType actorType,
        Guid? actorId,
        DateTime at)
    {
        var don = await _don.GetAsync(orderId);

        if (don.ReturnStatus == moi)
        {
            return;
        }

        don.ChuyenKetThuc(moi, actorType, actorId, reasonCode, correlationId: MaTuongQuan(), occurredAtUtc: at);

        await _don.UpdateAsync(don, autoSave: false);
    }

    /// <summary>Giành khoá **trước** rồi mới đọc: đọc trước thì người thua khoá vẫn thao tác trên dữ liệu cũ.</summary>
    private async Task<OrderReturn> KhoaVaLayAsync(Guid id)
    {
        await Khoa.GiuDenHetUowAsync(SalesConsts.LockKeys.Return(_currentTenant.Id, id));

        // Không có hoặc thuộc tenant khác: `404` như đường đọc (`BR-SAL-006-019`).
        return await _phieuTra.FindAsync(id) ?? throw new EntityNotFoundException(typeof(OrderReturn), id);
    }

    /// <summary>Hàng rào DB khi khoá phân tán không giữ được (`BR-SAL-006-022`): phiên bản lệch ⇒ `Return:0002`.</summary>
    private async Task<OrderReturn> LuuAsync(OrderReturn phieu)
    {
        try
        {
            await _phieuTra.UpdateAsync(phieu, autoSave: true);
        }
        catch (Exception ex) when (LaXungDotPhienBan(ex))
        {
            throw XungDot(ex).WithData("returnId", phieu.Id);
        }

        return phieu;
    }

    /// <summary>
    /// **Không** gắn <paramref name="ex"/> làm `InnerException`: bộ lọc ở Host (`ViPhamRangBuocDb.LaXungDotDuLieu`) dò cả
    /// chuỗi và sẽ đổi mã thành `Db:0002`.
    /// </summary>
    private BusinessException XungDot(Exception ex)
    {
        Logger.LogWarning(ex, "PHIẾU TRẢ: xung đột phiên bản lúc lưu. [SAL-006-XUNG-DOT]");

        return new BusinessException(SalesErrorCodes.TraHangXungDotPhienBan)
            .WithData("lyDo", "Phiếu trả hoặc đơn vừa bị người khác sửa ⇒ tải lại rồi thao tác.");
    }

    /// <summary>Trả lại phần **giữ chỗ trả** khi phiếu bị từ chối/huỷ (đối xứng với `TangTra`).</summary>
    private async Task TraLaiDaGiuAsync(OrderReturn phieu)
    {
        var dong = await _dongTra.GetListAsync(x => x.ReturnId == phieu.Id);

        foreach (var d in dong)
        {
            var dongDon = await _dongDon.FindAsync(d.OrderLineId);

            if (dongDon is null)
            {
                continue;
            }

            dongDon.GiamTra(d.Quantity);
            await _dongDon.UpdateAsync(dongDon, autoSave: false);
        }
    }

    /// <summary>Trả mốc của lần đổi (trùng `EventId` với dòng lịch sử) để phát sự kiện.</summary>
    private async Task<MocSuKienPhieuTra> GhiLichSuAsync(
        OrderReturn phieu, string axis, int tu, int den,
        StatusActorType actorType, Guid? actorId, string reasonCode, string? reasonText, DateTime atUtc,
        long? version = null)
    {
        var moc = new MocSuKienPhieuTra(GuidGenerator.Create(), version ?? phieu.Version, atUtc);

        if (tu == den)
        {
            return moc;   // 📌 Không có chuyển dịch ⇒ không ghi dòng vô nghĩa (`CHECK` cũng cấm `from = to`).
        }

        await _lichSu.InsertAsync(new OrderReturnHistory(
            GuidGenerator.Create(), phieu.Id, axis, tu, den, actorType.ToString(), actorId,
            reasonCode, reasonText, moc.EventId, moc.Version, moc.AtUtc, MaTuongQuan()), autoSave: false);

        return moc;
    }

    /// <summary>
    /// Số kế tiếp = số phiếu **mang tiền tố của ngày** + 1, kể cả phiếu huỷ/từ chối/xoá mềm (unique
    /// `(TenantId, ReturnNumber)` vẫn giữ chỗ của chúng). Đếm theo tiền tố, không theo `CreationTime` (khác múi giờ
    /// với `atUtc` được). Hai đơn cùng lúc có thể ra cùng số: DB chặn bằng unique, <see cref="TaoVaThuLaiAsync"/> thử lại.
    /// </summary>
    private async Task<string> CapSoPhieuAsync(DateTime atUtc)
    {
        var tienTo = SinhSoPhieuTra.TienTo(atUtc);

        using var gomCaXoaMem = LazyServiceProvider.LazyGetService<IDataFilter>()?.Disable<ISoftDelete>();
        var daCap = (int)await _phieuTra.CountAsync(x => x.ReturnNumber.StartsWith(tienTo));

        return SinhSoPhieuTra.Sinh(atUtc, daCap + 1);
    }

    /// <summary>SHA-256 của payload **canonical** (đơn, kho, lý do, các dòng đã sắp xếp) — phát hiện dùng lại khoá.</summary>
    private static string BamPayload(YeuCauTao yeuCau)
        => Bam($"{yeuCau.WarehouseId}|{yeuCau.ReasonCode?.Trim()}|{NoiDungDon(yeuCau.OrderId, yeuCau.Lines)}");

    /// <summary>Công thức của phiếu tạo trước `W30-2b`. Chỉ dùng để **so**, không ghi mới.</summary>
    private static string BamPayloadCu(Guid orderId, IReadOnlyCollection<(Guid OrderLineId, int Quantity)> lines)
        => Bam(NoiDungDon(orderId, lines));

    private static string NoiDungDon(Guid orderId, IReadOnlyCollection<(Guid OrderLineId, int Quantity)> lines)
        => orderId + "|" + string.Join(";", lines
            .OrderBy(x => x.OrderLineId)
            .Select(x => $"{x.OrderLineId}:{x.Quantity}"));

    private static string Bam(string noiDung)
    {
        var bam = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(noiDung));
        return Convert.ToHexString(bam).ToLowerInvariant();
    }

    private static BusinessException Loi(string lyDo)
        => new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe).WithData("lyDo", lyDo);

    private sealed record YeuCauTao(
        Guid Id,
        Guid OrderId,
        Guid WarehouseId,
        string ReasonCode,
        string? ReasonText,
        IReadOnlyCollection<(Guid OrderLineId, int Quantity)> Lines,
        string IdempotencyKey,
        StatusActorType ActorType,
        Guid? ActorId,
        DateTime At)
    {
        /// <summary>Nhãn metric khi yêu cầu bị từ chối trước lúc đọc được đơn.</summary>
        public string Kenh { get; set; } = "unknown";
    }
}

/// <summary>Tham số đảo sổ khách của một phiếu trả vừa đóng.</summary>
/// <param name="T">Tiền hàng của cả đơn.</param>
/// <param name="V">Σ tiền hàng của các phiếu đã đóng, kể cả phiếu này.</param>
/// <param name="VTruoc">Như <paramref name="V"/>, không tính phiếu này.</param>
public sealed record DaoSoKhachKhiDong(Guid KhachId, decimal T, decimal V, decimal VTruoc);

/// <summary>🆕 **`S14`** — sinh **mã phiếu trả** `RT-yyyyMMdd-N` (hàm **THUẦN**, test được không cần DB).</summary>
public static class SinhSoPhieuTra
{
    public static string TienTo(DateTime atUtc) => $"RT-{atUtc:yyyyMMdd}-";

    public static string Sinh(DateTime atUtc, int soThuTu)
        => $"{TienTo(atUtc)}{Math.Max(1, soThuTu)}";
}


