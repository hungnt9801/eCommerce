using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.Inventory;

/// <summary>
/// 🆕 **`S14`** — hiện thực <see cref="ICustomerReturnGateway"/>: tạo chứng từ `CustomerReturn` **và ghi sổ ngay**
/// bằng chính `StockPostingService` (cùng đường với màn hình kho) ⇒ **không** có đường ghi thứ hai vào sổ cái.
///
/// Lớp này **không** kiểm quyền (bên gọi đã kiểm) nên không được thành route HTTP: `ApplicationService` kéo theo
/// `IRemoteService`, thiếu `[RemoteService(IsEnabled = false)]` thì ai đăng nhập cũng nhập kho khống được (`SAL-006-arch` N6).
/// </summary>
[RemoteService(IsEnabled = false)]
public class CustomerReturnGateway : ApplicationService, ICustomerReturnGateway
{
    private readonly IRepository<StockDocument, Guid> _chungTu;
    private readonly IRepository<StockDocumentLine, Guid> _dong;
    private readonly IRepository<Warehouse, Guid> _kho;
    private readonly IRepository<StockLedgerEntry, Guid> _soCai;
    private readonly StockPostingService _posting;

    public CustomerReturnGateway(
        IRepository<StockDocument, Guid> chungTu,
        IRepository<StockDocumentLine, Guid> dong,
        IRepository<Warehouse, Guid> kho,
        IRepository<StockLedgerEntry, Guid> soCai,
        StockPostingService posting)
    {
        _chungTu = chungTu;
        _dong = dong;
        _kho = kho;
        _soCai = soCai;
        _posting = posting;
    }

    public async Task KiemKhoNhanAsync(Guid warehouseId)
    {
        var kho = await _kho.FindAsync(warehouseId)
            ?? throw new BusinessException(InventoryErrorCodes.KhoNgungHoatDong)
                .WithData("warehouseId", warehouseId).WithData("lyDo", "Kho KHÔNG tồn tại.");

        kho.YeuCauDangHoatDong();
    }

    public Task<Guid> NhapHangKhachTraAsync(
        Guid warehouseId,
        string number,
        IReadOnlyCollection<(string Sku, int Quantity)> lines,
        DateTime atUtc,
        string? note = null)
        => NhapAsync(warehouseId, number, lines, atUtc, note, hangLoi: false);

    public Task<Guid> NhapHangLoiKhachTraAsync(
        Guid warehouseId,
        string number,
        IReadOnlyCollection<(string Sku, int Quantity)> lines,
        DateTime atUtc,
        string? note = null)
    {
        if (!number.EndsWith("-L", StringComparison.Ordinal))
        {
            throw new BusinessException(InventoryErrorCodes.KieuPhieuKhongKhopLoai)
                .WithData("number", number).WithData("lyDo", "Số chứng từ hàng lỗi phải kết thúc bằng `-L`.");
        }

        return NhapAsync(warehouseId, number, lines, atUtc, note, hangLoi: true);
    }

    private async Task<Guid> NhapAsync(
        Guid warehouseId,
        string number,
        IReadOnlyCollection<(string Sku, int Quantity)> lines,
        DateTime atUtc,
        string? note,
        bool hangLoi)
    {
        if (lines.Count == 0)
        {
            throw new BusinessException(InventoryErrorCodes.ChungTuThieuDong)
                .WithData("lyDo", "Không có dòng hàng hoàn nào để nhập kho.");
        }

        // ── IDEMPOTENT theo SỐ CHỨNG TỪ (chống nhập kho hai lần) ────────────────────────────────
        var daCo = await _chungTu.FirstOrDefaultAsync(x => x.Number == number);

        if (daCo is not null)
        {
            if (hangLoi && !await LaChungTuHangLoiAsync(daCo))
            {
                throw new BusinessException(InventoryErrorCodes.KieuPhieuKhongKhopLoai)
                    .WithData("number", number)
                    .WithData("lyDo", "Số này đã thuộc một chứng từ KHÔNG phải hàng lỗi khách trả.");
            }

            Logger.LogInformation(
                "HÀNG KHÁCH TRẢ: chứng từ {Number} ĐÃ tồn tại ⇒ không nhập kho lần hai (Idempotent). [S14-NHAP-KHO-CU]",
                number);

            return daCo.Id;
        }

        await KiemKhoNhanAsync(warehouseId);

        var ct = new StockDocument(
            GuidGenerator.Create(), StockDocumentType.CustomerReturn, number, warehouseId, atUtc)
        {
            Note = note
        };

        await _chungTu.InsertAsync(ct, autoSave: true);

        await _dong.InsertManyAsync(
            lines.Select(x => new StockDocumentLine(GuidGenerator.Create(), ct.Id, x.Sku.Trim(), x.Quantity)).ToList(),
            autoSave: true);

        // 🚨 GHI SỔ NGAY — hàng đã nằm trong kho thật khi nhân viên đã đếm.
        var soButToan = await _posting.GhiSoAsync(ct.Id, atUtc, hangLoiKhachTra: hangLoi);

        Logger.LogInformation(
            "HÀNG KHÁCH TRẢ: đã nhập kho {Number} ({SoDong} dòng · {SoButToan} bút toán · hàng lỗi: {HangLoi}) cho kho {Kho}. [S14-NHAP-KHO]",
            number, lines.Count, soButToan, hangLoi, warehouseId);

        return ct.Id;
    }

    /// <summary>Chứng từ không mang cờ hàng lỗi ⇒ nhận ra bằng bút toán. Một lần ghi sổ xử lý mọi dòng như nhau nên xem một dòng là đủ.</summary>
    private async Task<bool> LaChungTuHangLoiAsync(StockDocument chungTu)
    {
        var dong = await _dong.FirstOrDefaultAsync(x => x.StockDocumentId == chungTu.Id);

        return dong is not null && await _soCai.AnyAsync(
            x => x.ReferenceLineId == dong.Id && x.MovementType == StockMovementType.DamagedIn);
    }
}
