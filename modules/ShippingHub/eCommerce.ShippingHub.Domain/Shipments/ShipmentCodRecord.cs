using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Số tiền COD của một vận đơn</b> (<c>ShpCodRecords</c> — <c>shp-003</c> §3.3, §5.2): đúng một dòng mỗi vận đơn; <c>ShipmentId</c>/<c>ReconLineId</c> tham chiếu mềm.
/// 🚨 <c>Pending → Collected</c> chỉ khi <b>đồng thời</b> có dòng đối soát <c>REC-003</c> khớp và vận đơn <c>Delivered</c> đã xác nhận (<c>D-114</c>/P4, <c>D-123</c>), qua MỘT guard riêng tư
/// <see cref="ChuyenSangCollected"/>; trạng thái hãng báo một mình không đủ. Hai hàm công khai trả <c>true</c> ⇔ vừa chuyển sang <c>Collected</c> ⇒ bên gọi phát <c>CodCollectedEto</c> cùng UoW.
/// 📌 WP-28 không có nơi nào trong mã sản phẩm gọi <see cref="GhiNhanDongDoiSoatKhop"/> (handler thuộc WP-29, <c>D-627</c>) ⇒ <c>Collected</c> chưa đạt được — fail-closed có chủ ý.
/// Cạnh <c>Collected → Remitted → Reconciled</c> cũng thuộc <c>REC-003</c>. Chuyển sai ⇒ NÉM <c>0310</c>.
/// </summary>
public class ShipmentCodRecord : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ShipmentId { get; private set; }
    public Guid OrderId { get; private set; }

    /// <summary>COD hiện hành = <c>ShpShipments.CodAmount</c>.</summary>
    public decimal Amount { get; private set; }

    public string Currency { get; private set; } = default!;
    public ShipmentCodRecordStatus Status { get; private set; }
    public DateTime? CollectedAtUtc { get; private set; }
    public DateTime? RemittedAtUtc { get; private set; }
    public DateTime? ReconciledAtUtc { get; private set; }
    public string? ReconciledByRunId { get; private set; }

    /// <summary>Dòng <c>REC-003</c> khớp gần nhất; <c>null</c> = chưa có. Cùng có/cùng trống với <see cref="ReconMatchedAtUtc"/>.</summary>
    public Guid? ReconLineId { get; private set; }

    public DateTime? ReconMatchedAtUtc { get; private set; }

    /// <summary>Optimistic concurrency — <c>xmin</c> của PostgreSQL, KHÔNG tạo cột thật.</summary>
    public uint RowVersion { get; private set; }

    protected ShipmentCodRecord()
    {
    }

    /// <summary>Dòng COD của <paramref name="shipment"/>: số tiền/loại tiền/đơn lấy từ vận đơn; vận đơn đã huỷ/hoàn ⇒ <c>Cancelled</c>, ngược lại <c>Pending</c> (cùng luật với câu backfill).</summary>
    public ShipmentCodRecord(Guid id, Shipment shipment) : base(id)
    {
        ArgumentNullException.ThrowIfNull(shipment);

        TenantId = shipment.TenantId;
        ShipmentId = shipment.Id;
        OrderId = shipment.OrderId;
        Amount = shipment.CodAmount;
        Currency = shipment.CodCurrency;
        Status = LaHuyHoacHoan(shipment) ? ShipmentCodRecordStatus.Cancelled : ShipmentCodRecordStatus.Pending;
    }

    /// <summary>
    /// Cửa 1: dòng đối soát <c>REC-003</c> khớp. Thứ tự kiểm (§3.3): loại tiền + <b>cả hai</b> số (hãng khai, sổ ta lúc nhập — <c>D-564</c> (7)) phải bằng <see cref="Amount"/> ⇒ dòng
    /// <c>Cancelled</c> NÉM ⇒ dòng đã thu trở đi là no-op (bản lặp batch) ⇒ dòng <c>Pending</c> ghi dòng khớp rồi xét <c>Collected</c>; vận đơn chưa xác nhận ⇒ giữ <c>Pending</c>, không ném.
    /// </summary>
    /// <returns><c>true</c> khi vừa chuyển sang <c>Collected</c>.</returns>
    /// <exception cref="BusinessException"><c>0310</c>, 0 thay đổi.</exception>
    public bool GhiNhanDongDoiSoatKhop(Guid lineId, DateTime matchedAtUtc, long declaredMinorUnits, long ledgerMinorUnits, string currency, Shipment shipment)
    {
        if (lineId == Guid.Empty)
            throw new ArgumentException("LineId bắt buộc.", nameof(lineId));
        DungVanDon(shipment);

        var amount = ShippingMoney.ToVndMinorUnits(Amount);
        if (!string.Equals(currency, Currency, StringComparison.Ordinal) || declaredMinorUnits != amount || ledgerMinorUnits != amount)
            throw Loi("AmountMismatch");
        if (Status == ShipmentCodRecordStatus.Cancelled)
            throw Loi("Absorbing");
        if (Status != ShipmentCodRecordStatus.Pending)
            return false;

        ReconLineId = lineId;
        ReconMatchedAtUtc = matchedAtUtc;
        return ChuyenSangCollected(shipment);
    }

    /// <summary>Cửa 2 (vận đơn được xác nhận) và quét bù của job: chưa đủ điều kiện ⇒ <c>false</c>, 0 thay đổi, không lỗi.</summary>
    /// <returns><c>true</c> khi vừa chuyển sang <c>Collected</c>.</returns>
    public bool DanhGiaLaiKhiVanDonXacNhan(Shipment shipment)
    {
        DungVanDon(shipment);
        return ChuyenSangCollected(shipment);
    }

    /// <summary>
    /// Đổi COD đã <c>Confirmed</c>: dòng <c>Pending</c> ⇒ <see cref="Amount"/> theo số mới và <b>bỏ</b> dòng đối soát đã khớp với số cũ (không còn là bằng chứng cho số mới).
    /// </summary>
    /// <returns><c>false</c> khi dòng không còn <c>Pending</c> (0 thay đổi) ⇒ bên gọi <b>phải</b> ghi <c>Discrepancy(AmountMismatch)</c>.</returns>
    /// <exception cref="BusinessException"><c>0111</c> khi số mới có phần lẻ.</exception>
    public bool CapNhatAmountKhiDoiCod(decimal newAmount)
    {
        _ = ShippingMoney.ToVndMinorUnits(newAmount);
        if (Status != ShipmentCodRecordStatus.Pending)
            return false;

        Amount = newAmount;
        ReconLineId = null;
        ReconMatchedAtUtc = null;
        return true;
    }

    /// <summary><c>Pending → Cancelled</c> khi vận đơn <c>Cancelled</c>/<c>Returned</c>.</summary>
    /// <exception cref="BusinessException"><c>0310</c> khi dòng không ở <c>Pending</c> hoặc vận đơn chưa huỷ/hoàn.</exception>
    public void HuyTheoVanDon(Shipment shipment)
    {
        DungVanDon(shipment);
        if (Status != ShipmentCodRecordStatus.Pending)
            throw Loi("Absorbing");
        if (!LaHuyHoacHoan(shipment))
            throw Loi("ShipmentNotCancelled");

        Status = ShipmentCodRecordStatus.Cancelled;
    }

    /// <summary>Guard DUY NHẤT của cạnh <c>Pending → Collected</c>.</summary>
    private bool ChuyenSangCollected(Shipment shipment)
    {
        if (Status != ShipmentCodRecordStatus.Pending || ReconLineId is null
            || shipment.Status != ShipmentStatus.Delivered || shipment.ConfirmedAtUtc is null)
        {
            return false;
        }

        Status = ShipmentCodRecordStatus.Collected;
        CollectedAtUtc = ReconMatchedAtUtc;
        return true;
    }

    private static bool LaHuyHoacHoan(Shipment shipment) => shipment.Status is ShipmentStatus.Cancelled or ShipmentStatus.Returned;

    private void DungVanDon(Shipment shipment)
    {
        ArgumentNullException.ThrowIfNull(shipment);
        if (shipment.Id != ShipmentId)
            throw new ArgumentException("Vận đơn không phải của dòng COD này.", nameof(shipment));
    }

    private BusinessException Loi(string reason)
    {
        var ex = new BusinessException(ShippingHubErrorCodes.CodAmountMismatch);
        ex.WithData("from", Status.ToString()).WithData("reason", reason);
        return ex;
    }
}
