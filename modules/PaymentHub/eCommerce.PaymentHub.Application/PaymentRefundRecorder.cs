using eCommerce.PaymentHub.Events;
using eCommerce.PaymentHub.Payments;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;

namespace eCommerce.PaymentHub;

/// <summary>
/// **Lõi ghi một lần hoàn tiền**, dùng chung cho `PaymentAppService.HoanTienAsync` và `PaymentRefundPort` (một luật). Ghi dòng
/// `PayRefunds` cho **mọi** kết quả; chỉ khi tiền đã ra (`GhiDaHoan`) mới tăng `RefundedAmount` và phát `PaymentRefundedEto`.
/// Không kiểm quyền, không giành khoá, không gọi cổng: đó là việc của bên gọi.
/// </summary>
public class PaymentRefundRecorder : ITransientDependency
{
    private readonly IRepository<PaymentTransaction, Guid> _giaoDich;
    private readonly IRepository<PaymentRefund, Guid> _dongHoanTien;
    private readonly IGuidGenerator _guid;
    private readonly IAsyncQueryableExecuter _thucThi;
    private readonly PaymentEventPublisher _suKien;

    public PaymentRefundRecorder(
        IRepository<PaymentTransaction, Guid> giaoDich,
        IRepository<PaymentRefund, Guid> dongHoanTien,
        IGuidGenerator guid,
        IAsyncQueryableExecuter thucThi,
        PaymentEventPublisher suKien)
    {
        _giaoDich = giaoDich;
        _dongHoanTien = dongHoanTien;
        _guid = guid;
        _thucThi = thucThi;
        _suKien = suKien;
    }

    public async Task<PaymentRefund> GhiAsync(
        PaymentTransaction gd,
        decimal soTien,
        string lyDo,
        string nguoiThucHien,
        LuatGhiNhanHoanTien.QuyetDinh quyetDinh,
        string? maPhanHoi = null,
        string? maGiaoDichHoan = null,
        string? loi = null)
    {
        var soLanDaHoan = await _thucThi.CountAsync(
            (await _dongHoanTien.GetQueryableAsync()).Where(x => x.PaymentTransactionId == gd.Id));

        var dong = new PaymentRefund(
            _guid.Create(), gd.Id, PaymentRefund.SinhMaYeuCauHoan(soLanDaHoan + 1), soTien, lyDo, nguoiThucHien);
        dong.GhiKetQua(LuatGhiNhanHoanTien.SangTrangThaiDong(quyetDinh), maPhanHoi, maGiaoDichHoan, loi);

        await _dongHoanTien.InsertAsync(dong, autoSave: true);

        await GhiSoNeuTienDaRaAsync(gd, dong, quyetDinh);

        return dong;
    }

    /// <summary>Ghi kết quả của cổng lên dòng đã chuẩn bị trước. Dòng đã có kết luận ⇒ không đổi gì, không ghi sổ lần hai.</summary>
    public async Task GhiKetQuaCongAsync(
        PaymentTransaction gd,
        PaymentRefund dong,
        LuatGhiNhanHoanTien.QuyetDinh quyetDinh,
        string? maPhanHoi,
        string? maGiaoDichHoan,
        string? loi)
    {
        if (dong.LaTrangThaiCuoi)
        {
            return;
        }

        dong.GhiKetQua(LuatGhiNhanHoanTien.SangTrangThaiDong(quyetDinh), maPhanHoi, maGiaoDichHoan, loi);
        await _dongHoanTien.UpdateAsync(dong, autoSave: true);

        await GhiSoNeuTienDaRaAsync(gd, dong, quyetDinh);
    }

    private async Task GhiSoNeuTienDaRaAsync(PaymentTransaction gd, PaymentRefund dong, LuatGhiNhanHoanTien.QuyetDinh quyetDinh)
    {
        if (!LuatGhiNhanHoanTien.PhaiGhiSo(quyetDinh))
        {
            return;
        }

        gd.RegisterRefund(dong.Amount);   // entity tự chặn hoàn vượt
        await _giaoDich.UpdateAsync(gd, autoSave: true);

        // Chỉ phát khi sổ đã ghi: phát sớm làm đơn sang `PartiallyRefunded` khi khách chưa nhận được tiền.
        await _suKien.PhatDaHoanTienAsync(gd, dong);
    }
}
