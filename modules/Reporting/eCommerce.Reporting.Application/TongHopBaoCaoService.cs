using System.Diagnostics;
using eCommerce.Inventory;
using eCommerce.Kernel.Money;
using eCommerce.Orders;
using eCommerce.Pos;
using eCommerce.Pricing;
using eCommerce.Pricing.Dtos;
using eCommerce.ShippingHub.Deliveries;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// **JOB TỔNG HỢP READ-MODEL** (`WP-08`) — đọc chứng từ nguồn, ghi `RptFactSalesLines` +
/// `RptAggDailySales` + `RptFactInventorySnapshots` + các chiều, theo **mốc** (watermark) hoặc theo
/// **khoảng** (backfill).
///
/// 🚨 **BỐN BẤT BIẾN (mỗi cái đều là một lỗi đã biết của read-model):**
/// <list type="number">
///   <item>**THAY THẾ theo ô `(Ngày, Nguồn)`, không cộng thêm** — ô có số đổi được `DELETE` rồi `INSERT` lại
///     **trong cùng transaction**; ô giống hệt bản đang lưu thì để nguyên. Đây là định nghĩa của *"job chạy lại
///     2 lần không nhân đôi dữ liệu"* (DoD `WP-08`). Cộng thêm là cách mọi read-model chết: chạy lại đúng một lượt, doanh thu gấp đôi,
///     **không lỗi nào**. Đơn đổi ngày kéo cả ô cũ lẫn ô mới vào cùng lượt (<see cref="BaoDongNgay"/>).</item>
///   <item>**Loại chứng từ KHÔNG phải doanh thu**: hoá đơn `Voided`, đơn `IsCancelled`. 📌 Huỷ **không xoá**
///     chứng từ (audit phải còn) ⇒ bộ lọc nằm **ở đây**, không dựa vào việc chứng từ biến mất.</item>
///   <item>**Mốc chỉ tiến, và chỉ tiến khi khoảng liền với mốc** — phủ cả ngày của mốc (`RptWatermark.GhiNhanKhoang`): backfill khoảng cũ không hạ
///     mốc, gọi tay riêng một ngày không làm lượt tự động bỏ qua các ngày chưa chạy ở giữa.</item>
///   <item>**MỘT lượt chạy tại một thời điểm cho mỗi tenant** (khoá phân tán). Hai lượt chồng nhau có thể xoá dòng vừa ghi
///     của nhau ⇒ báo cáo **thiếu** dòng mà không có lỗi.</item>
/// </list>
///
/// 📌 **Không đọc qua app service của module khác** — read-model đọc **repository** (không đi qua
/// `[Authorize]`/phân trang), đúng tiền lệ `WP-07`. Worker gọi **service này** (không gọi `*AppService` —
/// worker không có principal ⇒ `AbpAuthorizationException`, xem `BackgroundWorkerCoCheTests`).
/// </summary>
public class TongHopBaoCaoService : DomainService
{
    /// <summary>
    /// Khoá phân tán của host; tenant có khoá riêng (<see cref="ReportingLockKeys.TongHopTheoTenant"/>). ⚠️ **KHÔNG** thêm tiền tố
    /// `ecommerce:` — `AbpDistributedLockOptions.KeyPrefix` đã thêm (bài học C11/C13: tiền tố bị nhân đôi).
    /// </summary>
    public const string TenKhoaPhanTan = ReportingLockKeys.TongHop;

    private static readonly NguonBaoCao[] CacNguonDoanhThu = [NguonBaoCao.BanLe, NguonBaoCao.DonHang];

    // Chứng từ nguồn chỉ đọc: repository chỉ đọc không theo dõi entity (`D-754`).
    private readonly IReadOnlyRepository<RetailBill, Guid> _hoaDonBanLe;
    private readonly IReadOnlyRepository<RetailBillLine, Guid> _dongHoaDonBanLe;
    private readonly IReadOnlyRepository<Order, Guid> _donHang;
    private readonly IReadOnlyRepository<OrderLine, Guid> _dongDonHang;
    private readonly IRepository<InventoryItem, Guid> _tonKho;
    private readonly IRepository<Warehouse, Guid> _kho;
    private readonly IRepository<RptFactSalesLine, Guid> _dongSuKien;
    private readonly IRepository<RptAggDailySales, Guid> _tongHopNgay;
    private readonly IRepository<RptFactInventorySnapshot, Guid> _anhTonKho;
    private readonly IRepository<RptDimDate, Guid> _dimNgay;
    private readonly IRepository<RptDimProduct, Guid> _dimSanPham;
    private readonly IRepository<RptDimStore, Guid> _dimKho;
    private readonly IRepository<RptDimStaff, Guid> _dimNhanVien;
    private readonly IRepository<RptWatermark, Guid> _moc;
    private readonly ICongKyChot _congKyChot;
    private readonly ICostPriceLookup _giaVon;
    private readonly ISettingProvider _caiDat;
    private readonly IAbpDistributedLock _khoaPhanTan;
    private readonly IOptions<ReportingOptions> _tuyChon;
    private readonly IClock _dongHo;
    private readonly IGuidGenerator _boSinhId;

    /// <param name="congKyChot">
    /// 🚨 **BẮT BUỘC** — cổng `0011` ở **đường ghi** (`REP-001` §3.3 hàng cuối, §8.2 #7, §12). Mọi đường ghi `Rpt*` giữ khoá của
    /// cổng này tới commit, nên bên gọi phải mở UoW **transactional** (không có ⇒ ném, không fail-open).
    /// </param>
    public TongHopBaoCaoService(
        IReadOnlyRepository<RetailBill, Guid> hoaDonBanLe,
        IReadOnlyRepository<RetailBillLine, Guid> dongHoaDonBanLe,
        IReadOnlyRepository<Order, Guid> donHang,
        IReadOnlyRepository<OrderLine, Guid> dongDonHang,
        IRepository<InventoryItem, Guid> tonKho,
        IRepository<Warehouse, Guid> kho,
        IRepository<RptFactSalesLine, Guid> dongSuKien,
        IRepository<RptAggDailySales, Guid> tongHopNgay,
        IRepository<RptFactInventorySnapshot, Guid> anhTonKho,
        IRepository<RptDimDate, Guid> dimNgay,
        IRepository<RptDimProduct, Guid> dimSanPham,
        IRepository<RptDimStore, Guid> dimKho,
        IRepository<RptDimStaff, Guid> dimNhanVien,
        IRepository<RptWatermark, Guid> moc,
        IAbpDistributedLock khoaPhanTan,
        IOptions<ReportingOptions> tuyChon,
        IClock dongHo,
        IGuidGenerator boSinhId,
        ICongKyChot congKyChot,
        ICostPriceLookup giaVon,
        ISettingProvider caiDat)
    {
        _hoaDonBanLe = hoaDonBanLe;
        _dongHoaDonBanLe = dongHoaDonBanLe;
        _donHang = donHang;
        _dongDonHang = dongDonHang;
        _tonKho = tonKho;
        _kho = kho;
        _dongSuKien = dongSuKien;
        _tongHopNgay = tongHopNgay;
        _anhTonKho = anhTonKho;
        _dimNgay = dimNgay;
        _dimSanPham = dimSanPham;
        _dimKho = dimKho;
        _dimNhanVien = dimNhanVien;
        _moc = moc;
        _congKyChot = congKyChot;
        _giaVon = giaVon;
        _caiDat = caiDat;
        _khoaPhanTan = khoaPhanTan;
        _tuyChon = tuyChon;
        _dongHo = dongHo;
        _boSinhId = boSinhId;
    }

    /// <summary>Chạy một lượt tổng hợp. `tu`/`den` = `null` ⇒ lượt tự động (từ mốc hoặc khoảng đọc lại tới hôm nay).</summary>
    public async Task<KetQuaTongHopDto> ChayAsync(DateOnly? tu, DateOnly? den, bool ghiAnhTonKho)
        => (await ChayLuotAsync(tu, den, ghiAnhTonKho)).Dto;

    /// <summary>Như <see cref="ChayAsync"/>, kèm khoảng và số ô thật sự ghi lại để worker lập `RepRunLog`.</summary>
    public async Task<KetQuaLuotTongHop> ChayLuotAsync(DateOnly? tu, DateOnly? den, bool ghiAnhTonKho)
    {
        var batDauDo = Stopwatch.GetTimestamp();

        // 🔒 MỘT lượt tại một thời điểm cho mỗi tenant. Chờ 2 giây rồi bỏ: job chạy lại ở nhịp sau, còn API thì
        // trả `409` cho client (biết *"đang chạy"* thay vì tưởng mất dữ liệu).
        var tenKhoa = ReportingLockKeys.TongHopTheoTenant(LazyServiceProvider.LazyGetService<ICurrentTenant>()?.Id);
        await using var giuKhoa = await _khoaPhanTan.TryAcquireAsync(tenKhoa, TimeSpan.FromSeconds(2));

        if (giuKhoa is null)
        {
            throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
                .WithData("khoa", tenKhoa)
                .WithData("lyDo", "Một lượt tổng hợp KHÁC đang chạy — chờ rồi thử lại.");
        }

        // 🔒 Khoá giao dịch, giữ tới COMMIT (khoá Redis ở trên nhả khi hàm trả về, tức là TRƯỚC commit). Xin trước khi đọc mốc
        // và chứng từ để lượt đến sau thấy bản đã commit của lượt trước.
        var kyChot = await _congKyChot.GiuDeGhiAsync();
        await _congKyChot.GiuDeGhiDonHangAsync();

        var luc = _dongHo.Now.ToUniversalTime();
        var homNay = NgayKinhDoanh.TuUtc(luc, _tuyChon.Value.GioLechUtc);

        var moc = await NapMocAsync();
        var khoang = await XacDinhKhoangAsync(tu, den, homNay, CacNguonDoanhThu.Select(x => moc[x].LastAggregatedDate).ToList());

        var ghi = await TinhVaGhiAsync(khoang, ChonNgayDuocGhi(khoang, kyChot), kyChot, luc);

        // 🚨 Ảnh tồn kho **KHÔNG** phụ thuộc khoảng doanh thu: ngày không phát sinh giao dịch vẫn phải có ảnh
        // (nếu không, báo cáo tồn kho "nhảy" về ngày cũ mà không ai biết vì sao).
        var soAnhTonKho = 0;

        if (ghiAnhTonKho && (moc[NguonBaoCao.TonKho].LastAggregatedDate is null
                             || moc[NguonBaoCao.TonKho].LastAggregatedDate < homNay))
        {
            soAnhTonKho = await ChupAnhTonKhoAsync(homNay, luc, kyChot);

            // 🚨 `N18` — CHỈ GHI MỐC KHI ĐÃ CÓ ẢNH THẬT (sửa lỗi đo được trên DB TRỐNG của CI).
            // Ghi mốc cho một lượt chụp **0 dòng** (kho chưa có hàng, DB vừa migrate) làm mốc = **hôm nay**
            // ⇒ mọi lượt sau trong ngày **bỏ qua** bước chụp (điều kiện `moc < homNay`) ⇒ báo cáo tồn kho
            // của cả ngày **rỗng mà không lỗi nào**; UI hiện *"chưa chụp ảnh tồn kho"* và nút `Xuất CSV`
            // **bị vô hiệu** ⇒ `E2E` luồng ⑧ đỏ ở `waitForEvent('download')` (run `41961196209`, job
            // `e2e-playwright`: **7 passed · 1 failed**). 📌 Mốc = *"ngày đã CÓ ảnh"*, không phải *"ngày đã
            // THỬ chụp"* — lượt chụp rỗng để nguyên mốc thì lượt kế tiếp (15 phút) chụp lại.
            if (soAnhTonKho > 0)
            {
                moc[NguonBaoCao.TonKho].GhiNhan(homNay, luc, soAnhTonKho);
                await _moc.UpdateAsync(moc[NguonBaoCao.TonKho]);
            }
        }

        // 📌 `LastRowCount` là số dòng **của lượt này** (cả hai nguồn cùng một lượt) — nó không phải
        // số dòng của riêng nguồn, nên ghi **tổng** cho cả hai để không có con số nửa thật nửa giả.
        if (!khoang.Rong)
        {
            await GhiMocDoanhThuAsync(moc, khoang, homNay, luc, ghi.SoDongTinh);
        }

        if (ghi.OGhi.Count > 0)
        {
            Logger.LogInformation(
                "Tổng hợp {TuNgay}..{DenNgay}: ghi lại {SoOGhi} ô, {SoDongGhi} dòng — {OGhi} ({DurationMs} ms).",
                khoang.Tu, khoang.Den, ghi.OGhi.Count, ghi.SoDongGhi,
                string.Join(", ", ghi.OGhi.Select(x => $"{x.Ngay:yyyy-MM-dd}/{x.Nguon}")),
                (long)Stopwatch.GetElapsedTime(batDauDo).TotalMilliseconds);
        }

        var dto = new KetQuaTongHopDto
        {
            TuNgay = khoang.Tu,
            DenNgay = khoang.Den,
            SoNgay = khoang.SoNgay,
            Rong = khoang.Rong,
            SoDongSuKien = ghi.SoDongTinh,
            SoDongTongHop = ghi.SoOTinh,
            SoAnhTonKho = soAnhTonKho,
            MocBanLe = moc[NguonBaoCao.BanLe].LastAggregatedDate,
            MocDonHang = moc[NguonBaoCao.DonHang].LastAggregatedDate,
            MocTonKho = moc[NguonBaoCao.TonKho].LastAggregatedDate
        };

        // `OGhi` xếp theo ngày tăng dần.
        return new KetQuaLuotTongHop(
            dto, ghi.OGhi.FirstOrDefault()?.Ngay, ghi.OGhi.LastOrDefault()?.Ngay, ghi.OGhi.Count, ghi.SoDongGhi);
    }

    /// <summary>
    /// Danh sách tenant mà job phải chạy (`REP-002-arch` §5.7): host, rồi mọi `TenantId` có mốc, hoá đơn bán lẻ, đơn hàng hoặc tồn kho,
    /// tăng dần. Repo không có danh mục tenant nên suy từ dữ liệu (khuôn `LoyaltyJobGate.LietKeTenantAsync`).
    /// 🚨 Tắt filter tenant **có chủ**: chỉ lấy id tenant cho job, không ra client. UoW đọc đóng trước khi bên gọi đổi tenant.
    /// </summary>
    public async Task<IReadOnlyList<Guid?>> LietKeTenantAsync()
    {
        var tenant = new HashSet<Guid>();
        var boLoc = LazyServiceProvider.LazyGetRequiredService<IDataFilter>();

        using var uow = LazyServiceProvider.LazyGetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);

        using (boLoc.Disable<IMultiTenant>())
        {
            await GomTenantAsync(_moc, tenant);
            await GomTenantAsync(_hoaDonBanLe, tenant);
            await GomTenantAsync(_donHang, tenant);
            await GomTenantAsync(_tonKho, tenant);
        }

        await uow.CompleteAsync();

        return [null, .. tenant.Order()];
    }

    private async Task GomTenantAsync<TEntity>(IReadOnlyRepository<TEntity, Guid> repo, HashSet<Guid> tenant)
        where TEntity : class, IEntity<Guid>, IMultiTenant
    {
        var truyVan = await repo.GetQueryableAsync();

        tenant.UnionWith((await AsyncExecuter.ToListAsync(truyVan.Select(x => x.TenantId).Distinct())).OfType<Guid>());
    }

    /// <summary>
    /// 🆕 `WP-26` — **XỬ LÝ MỘT NGÀY, KHÔNG GIÀNH KHOÁ** (rebuild gọi dưới `report:rebuild`).
    ///
    /// 🔑 Tách khỏi <see cref="ChayAsync"/> để rebuild tenant A **không** phải giành khoá **toàn cục**
    /// `report:tong-hop` (khoá của job và `POST /aggregate` cùng tenant). Cùng đường đọc/hàm thuần/`DELETE`+`INSERT` theo ô
    /// ⇒ chạy lại cùng ngày **thay thế**, không nhân đôi (`D-47` ①). Không đụng mốc.
    /// 📌 Trả **số dòng fact thật sự ghi lại** (để `RepRunLog.GhiCuaSo` cộng `RowsWritten`): ngày không đổi số ⇒ `0`.
    /// </summary>
    public async Task<int> ChayKhoangAsync(DateOnly ngay, bool ghiAnhTonKho = false)
    {
        // 🚨 CỔNG `0011` — TRƯỚC mọi ghi/thay thế của ngày (trước `DELETE`), trong UoW của ngày đó
        // (worker mở `requiresNew`): kỳ chốt chen giữa lúc xếp hàng và lúc worker chạy KHÔNG được lọt.
        var kyChot = await _congKyChot.GiuDeGhiAsync();
        await _congKyChot.GiuDeGhiDonHangAsync();
        LuatKyChot.ChanNeuDaChot(kyChot, ngay);

        var luc = _dongHo.Now.ToUniversalTime();
        var ghi = await TinhVaGhiAsync(new KhoangNgay(ngay, ngay, Rong: false), [ngay], kyChot, luc);

        if (ghiAnhTonKho)
        {
            await ChupAnhTonKhoAsync(ngay, luc, kyChot);
        }

        return ghi.SoDongGhi;
    }

    /// <summary>🆕 `WP-26` — chụp ảnh tồn kho **mới nhất** gán vào `ngay` (rebuild projection `TonKho`).</summary>
    public async Task<int> ChupTonKhoAsync(DateOnly ngay)
        => await ChupAnhTonKhoAsync(ngay, _dongHo.Now.ToUniversalTime(), await _congKyChot.GiuDeGhiAsync());

    /// <summary>🆕 `WP-26` — dựng lại số **nguồn** của một ngày (cùng đường đọc của job, KHÔNG ghi).</summary>
    /// <param name="kyChot">Các kỳ đã chốt, đọc một lần cho cả lượt đối chiếu (<see cref="ICongKyChot.DocKyDaChotAsync"/>).</param>
    internal async Task<KetQuaTinhNgay> TinhNgayNguonAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot)
    {
        var gioLech = _tuyChon.Value.GioLechUtc;
        var ungVien = await TaoBoNap().NapUngVienAsync(ngay, gioLech);
        var don = ungVien.Where(x => !x.DaHuy && BaoDongNgay.Xep(x, kyChot, gioLech).Ngay == ngay).ToList();

        return await TinhNgayAsync(ngay, coBanLe: true, don, gioLech);
    }

    private async Task<KhoangNgay> XacDinhKhoangAsync(DateOnly? tu, DateOnly? den, DateOnly homNay, IReadOnlyList<DateOnly?> cacMoc)
    {
        if (tu is null && den is null)
        {
            var lookbackNgay = ReportingSettingNames.DocLookbackNgay(await _caiDat.GetOrNullAsync(ReportingSettingNames.LookbackNgay));

            return KhoangTongHop.XacDinhTuDong(cacMoc, homNay, lookbackNgay);
        }

        return KhoangTongHop.XacDinh(cacMoc.Min(), tu, den, homNay);
    }

    /// <summary>
    /// 🚨 CỔNG `0011` của cả lượt, trước mọi `DELETE`. Danh sách kỳ đọc dưới khoá nên không kỳ nào chốt thêm được tới khi commit.
    /// Ngày thuộc kỳ đã chốt mà chỉ có mặt nhờ đọc lại thì bỏ khỏi lượt: nếu ném, mọi lượt trong hai ngày đầu của kỳ mới đều hỏng.
    /// </summary>
    private List<DateOnly> ChonNgayDuocGhi(KhoangNgay khoang, IReadOnlyList<KyDaChot> kyChot)
    {
        var duocGhi = new List<DateOnly>(khoang.SoNgay);
        var boQua = new List<DateOnly>();

        foreach (var ngay in khoang.CacNgay())
        {
            if (khoang.LaDocLai(ngay) && LuatKyChot.TimKy(kyChot, ngay) is not null)
            {
                boQua.Add(ngay);
                continue;
            }

            LuatKyChot.ChanNeuDaChot(kyChot, ngay);
            duocGhi.Add(ngay);
        }

        if (boQua.Count > 0)
        {
            Logger.LogInformation(
                "Tổng hợp: bỏ ô của {NgayBoO} (cả hai nguồn) — ngày thuộc kỳ đã chốt, chỉ vào lượt nhờ đọc lại.",
                string.Join(", ", boQua.Select(x => $"{x:yyyy-MM-dd}")));
        }

        return duocGhi;
    }

    /// <summary>Tiến mốc hai nguồn doanh thu. Khoảng hở với mốc của nguồn nào thì mốc nguồn đó giữ nguyên (`REP-002-arch` §5.3).</summary>
    private async Task GhiMocDoanhThuAsync(
        IReadOnlyDictionary<NguonBaoCao, RptWatermark> moc, KhoangNgay khoang, DateOnly homNay, DateTime luc, long soDong)
    {
        var ho = new List<NguonBaoCao>();

        foreach (var nguon in CacNguonDoanhThu)
        {
            if (moc[nguon].GhiNhanKhoang(khoang.Tu, khoang.Den, homNay, luc, soDong))
            {
                await _moc.UpdateAsync(moc[nguon]);
            }
            else
            {
                ho.Add(nguon);
            }
        }

        if (ho.Count > 0)
        {
            Logger.LogInformation(
                "Tổng hợp {TuNgay}..{DenNgay}: giữ nguyên mốc của {NguonGiuMoc} — khoảng này không liền với mốc (không gồm ngày " +
                "của mốc; hoặc nguồn chưa có mốc mà khoảng bắt đầu quá muộn hay kết thúc quá cũ). Lượt tự động kế tiếp chạy từ " +
                "ngày của mốc, chưa có mốc thì chạy 30 ngày gần nhất.",
                khoang.Tu, khoang.Den, string.Join(", ", ho));
        }
    }

    /// <summary>Một ô read-model `(ngày, nguồn)` vừa tính. `Gop` trống ⇔ ô không có dòng nào.</summary>
    private sealed record OVuaTinh(DateOnly Ngay, NguonBaoCao Nguon, IReadOnlyList<RptFactSalesLine> Dong, RptAggDailySales? Gop);

    /// <param name="SoDongTinh">Số dòng fact của mọi ô đã tính, kể cả ô giống hệt bản đang lưu.</param>
    /// <param name="SoOTinh">Số dòng gộp của mọi ô đã tính.</param>
    /// <param name="OGhi">Các ô thật sự xoá–chèn, ngày tăng dần.</param>
    private sealed record KetQuaGhi(int SoDongTinh, int SoOTinh, IReadOnlyList<OVuaTinh> OGhi)
    {
        public int SoDongGhi => OGhi.Sum(x => x.Dong.Count);
    }

    /// <summary>
    /// Tính lại các ô rồi thay thế **chỉ** các ô có số đổi: ô `BanLe` của ngày yêu cầu và ô `DonHang` của mọi ngày trong bao đóng S.
    /// Bên gọi đã qua cổng `0011` cho các ngày yêu cầu; <see cref="BaoDongNgay"/> chặn các ngày lan thêm.
    /// </summary>
    /// <param name="khoang">Khoảng của lượt, kể cả ngày đã chốt mà <paramref name="ngayYeuCau"/> bỏ ra.</param>
    private async Task<KetQuaGhi> TinhVaGhiAsync(
        KhoangNgay khoang, IReadOnlyList<DateOnly> ngayYeuCau, IReadOnlyList<KyDaChot> kyChot, DateTime luc)
    {
        var gioLech = _tuyChon.Value.GioLechUtc;
        var (tuUtc, denUtc) = (NgayKinhDoanh.BatDauUtc(khoang.Tu, gioLech), NgayKinhDoanh.KetThucUtc(khoang.Den, gioLech));
        var boNap = TaoBoNap();

        // Lượt tự động theo mốc giao: ô `DonHang` suy từ vận đơn trong cửa sổ, GỒM cả ngày đã chốt. Bỏ các ngày đó thì đơn đối soát sau
        // lúc chốt không vào kỳ nào mà không có lỗi.
        var theoDonMam = boNap.TheoMocGiao && khoang.BatBuocTu is not null;
        var donMam = theoDonMam ? await boNap.NapDonMamAsync(tuUtc, denUtc) : [];
        var baoDong = await BaoDongNgay.TinhAsync(
            theoDonMam ? [] : ngayYeuCau, donMam, ngay => boNap.NapUngVienAsync(ngay, gioLech), kyChot, gioLech);

        GhiLogBaoDong(baoDong);

        if (boNap.TheoMocGiao)
        {
            GhiLogMocGiao(khoang, baoDong, await boNap.DemDonGiaoKhongVanDonAsync(tuUtc, denUtc));
        }

        var yeuCau = ngayYeuCau.ToHashSet();
        var s = baoDong.CacNgay.ToHashSet();
        var cacNgay = s.Union(yeuCau).Order().ToList();

        if (cacNgay.Count == 0)
        {
            return new KetQuaGhi(0, 0, []);
        }

        var tinh = new List<KetQuaTinhNgay>(cacNgay.Count);

        // Duyệt ngày, không duyệt khoá của `DonTheoNgay`: ngày của S vắng ở đó là ô rỗng và fact cũ của nó vẫn phải xoá.
        foreach (var ngay in cacNgay)
        {
            tinh.Add(await TinhNgayAsync(ngay, yeuCau.Contains(ngay), baoDong.DonTheoNgay.GetValueOrDefault(ngay) ?? [], gioLech));
        }

        var (tu, den) = (cacNgay[0], cacNgay[^1]);
        var dongDangLuu = await _dongSuKien.GetListAsync(x => x.BusinessDate >= tu && x.BusinessDate <= den);
        var gopDangLuu = await _tongHopNgay.GetListAsync(x => x.BusinessDate >= tu && x.BusinessDate <= den);

        // Tính hết các ngày rồi mới ghi: giá vốn tra MỘT lần cho cả lượt, và phải đọc số đã chụp trước khi xoá fact cũ.
        var coGiaVon = await ChupGiaVonAsync(tinh, dongDangLuu);

        var dongCu = dongDangLuu.ToLookup(x => (x.BusinessDate, x.Nguon));
        var gopCu = gopDangLuu.ToDictionary(x => (x.BusinessDate, x.Nguon));

        var oGhi = cacNgay
            .Zip(coGiaVon, (ngay, ketQua) => (ngay, ketQua))
            .SelectMany(x => CacNguonDoanhThu
                .Where(nguon => (nguon == NguonBaoCao.BanLe ? yeuCau : s).Contains(x.ngay))
                .Select(nguon => DungO(x.ngay, nguon, x.ketQua, luc)))
            .Where(o => !SoSanhO.GiongHet(dongCu[(o.Ngay, o.Nguon)].ToList(), gopCu.GetValueOrDefault((o.Ngay, o.Nguon)), o.Dong, o.Gop))
            .OrderBy(o => o.Ngay)
            .ToList();

        await ThayTheCacOAsync(oGhi);
        await CapNhatChieuAsync(oGhi.SelectMany(x => x.Dong).ToList());

        foreach (var ngay in cacNgay)
        {
            await DamBaoDimNgayAsync(ngay);
        }

        return new KetQuaGhi(tinh.Sum(x => x.Dong.Count), tinh.Sum(x => x.TongHop.Count), oGhi);
    }

    /// <summary>
    /// Chỗ DUY NHẤT của phần tổng hợp đọc cờ `DonHangTheoMocGiao`. Cổng vận đơn chỉ được lấy khi cờ bật, và thiếu cổng lúc đó thì ném:
    /// rơi về ngày tạo đơn là báo cáo sai cách tính mà không ai biết.
    /// </summary>
    private BoNapDon TaoBoNap() => new(
        _tuyChon.Value.DonHangTheoMocGiao ? LazyServiceProvider.LazyGetRequiredService<IDeliveredShipmentReader>() : null,
        _donHang, _dongDonHang, _dongSuKien, Logger);

    private void GhiLogBaoDong(KetQuaBaoDong<DonDaNap> baoDong)
    {
        if (baoDong.SoDonGiuNguyen.Count > 0)
        {
            Logger.LogInformation(
                "Tổng hợp: giữ nguyên {SoDon} đơn có fact ở kỳ đã chốt — ngày {OGiuNguyen}.",
                baoDong.SoDonGiuNguyen.Values.Sum(), DanhSachNgay(baoDong.SoDonGiuNguyen.Keys));
        }

        if (baoDong.SoDonGiuOMo.Count > 0)
        {
            Logger.LogWarning(
                "Tổng hợp: {SoDon} đơn tạo trong kỳ đã chốt được giữ ở ô đang chứa fact — ngày {NgayGiuOMo}.",
                baoDong.SoDonGiuOMo.Values.Sum(), DanhSachNgay(baoDong.SoDonGiuOMo.Keys));
        }
    }

    /// <summary>Hai số đếm người vận hành theo dõi mỗi lượt theo mốc giao; `0` vẫn log để phân biệt với lượt không đếm (`D-697`, `D-698`).</summary>
    private void GhiLogMocGiao(KhoangNgay khoang, KetQuaBaoDong<DonDaNap> baoDong, int soDonKhongVanDon)
    {
        Logger.LogWarning(
            "Tổng hợp {TuNgay}..{DenNgay}: {SoDon} đơn đã tính vào doanh thu mà trạng thái giao hàng chưa là Delivered.",
            khoang.Tu, khoang.Den,
            baoDong.DonTheoNgay.Values.Sum(ds => ds.Count(x => x.Dong.Count > 0 && x.Don.FulfillmentStatus != FulfillmentStatus.Delivered)));

        Logger.LogWarning(
            "Tổng hợp {TuNgay}..{DenNgay}: {SoDon} đơn đã Delivered nhưng không có vận đơn được xác nhận, không tính vào doanh thu.",
            khoang.Tu, khoang.Den, soDonKhongVanDon);
    }

    private static string DanhSachNgay(IEnumerable<DateOnly> cacNgay)
        => string.Join(", ", cacNgay.Order().Select(x => $"{x:yyyy-MM-dd}"));

    private OVuaTinh DungO(DateOnly ngay, NguonBaoCao nguon, KetQuaTinhNgay ketQua, DateTime luc)
        => new(
            ngay,
            nguon,
            ketQua.Dong.Where(x => x.Nguon == nguon).Select(x => RptFactSalesLine.TuSuKien(_boSinhId.Create(), x)).ToList(),
            ketQua.TongHop.SingleOrDefault(x => x.Nguon == nguon) is { } gop
                ? RptAggDailySales.TuTongHop(_boSinhId.Create(), gop, luc)
                : null);

    /// <summary>
    /// Xoá hết rồi mới chèn, để một dòng nguồn đổi ngày không vấp UNIQUE. 🚨 Lệnh xoá lọc CẢ nguồn: ô `DonHang` đổi số không được kéo
    /// theo doanh thu `BanLe` cùng ngày (ô đó giống hệt nên không được chèn lại).
    /// </summary>
    private async Task ThayTheCacOAsync(IReadOnlyList<OVuaTinh> cacO)
    {
        foreach (var (ngay, nguon, _, _) in cacO)
        {
            await _dongSuKien.DeleteAsync(x => x.BusinessDate == ngay && x.Nguon == nguon);
            await _tongHopNgay.DeleteAsync(x => x.BusinessDate == ngay && x.Nguon == nguon);
        }

        foreach (var o in cacO)
        {
            if (o.Dong.Count > 0)
            {
                await _dongSuKien.InsertManyAsync(o.Dong);
            }

            if (o.Gop is not null)
            {
                await _tongHopNgay.InsertAsync(o.Gop);
            }
        }
    }

    /// <summary>
    /// **CHỤP GIÁ VỐN** cho mọi dòng của lượt (`REP-002-arch` §5.5). Gọi TRƯỚC khi xoá fact cũ.
    /// <list type="bullet">
    ///   <item>Dòng đã chụp ở cùng ngày giữ số cũ, không tra lại: tổng hợp lại một ngày không được đổi giá vốn của ngày đó.</item>
    ///   <item>Dòng chưa có giá vốn thì tra lại, nhưng chỉ khi ô của ngày đó được tính lại (ngày còn trong khoảng đọc lại, hoặc rebuild /
    ///     gọi tay khoảng đó): giá vốn duyệt muộn không tự vào ngày cũ hơn (`D-717`).</item>
    ///   <item>Không tra được hoặc khác loại tiền doanh thu ⇒ để trống (`CostMissing`), không ghi `0`, không quy đổi, không ném.</item>
    /// </list>
    /// </summary>
    private async Task<IReadOnlyList<KetQuaTinhNgay>> ChupGiaVonAsync(
        IReadOnlyList<KetQuaTinhNgay> cacNgay, IReadOnlyList<RptFactSalesLine> dongDangLuu)
    {
        var tatCaDong = cacNgay.SelectMany(x => x.Dong).ToList();

        if (tatCaDong.Count == 0)
        {
            return cacNgay;
        }

        var daChup = dongDangLuu
            .Where(x => !x.CostMissing)
            .ToDictionary(x => (x.Nguon, x.SourceLineId, x.BusinessDate), x => x.CostUnitAmount);

        var traDuoc = await TraGiaVonAsync(tatCaDong
            .Where(x => !daChup.ContainsKey((x.Nguon, x.DongNguonId, x.NgayKinhDoanh)))
            .ToList());

        return cacNgay
            .Select(n => n with
            {
                Dong = n.Dong
                    .Select(d => d with
                    {
                        DonGiaVon = daChup.TryGetValue((d.Nguon, d.DongNguonId, d.NgayKinhDoanh), out var giaCu)
                            ? giaCu
                            : traDuoc.GetValueOrDefault((d.Sku.Trim(), d.NgayKinhDoanh))
                    })
                    .ToList()
            })
            .ToList();
    }

    /// <summary>Đơn giá vốn VND đã duyệt theo `(SKU, ngày)`; cặp không tra được hoặc khác loại tiền thì vắng mặt.</summary>
    private async Task<IReadOnlyDictionary<(string Sku, DateOnly Ngay), decimal?>> TraGiaVonAsync(
        IReadOnlyList<DongSuKienBanHang> dong)
    {
        var ketQua = new Dictionary<(string Sku, DateOnly Ngay), decimal?>();
        var canTra = dong.Select(x => (Sku: x.Sku.Trim(), Ngay: x.NgayKinhDoanh)).Distinct().ToList();

        if (canTra.Count == 0)
        {
            return ketQua;
        }

        var traVe = await _giaVon.GetApprovedCostManyAsync(new GetApprovedCostManyInput
        {
            Items = canTra.Select(x => new CostLookupItemDto { Sku = x.Sku, At = x.Ngay }).ToList()
        });

        // Kết quả ghép theo THỨ TỰ đầu vào. Lệch một dòng là mọi SKU phía sau nhận giá vốn của SKU khác mà không có lỗi nào.
        if (!traVe.Select(x => (x.Sku, x.At)).SequenceEqual(canTra))
        {
            throw new InvalidOperationException(
                $"`ICostPriceLookup` trả {traVe.Count} kết quả không khớp thứ tự {canTra.Count} cặp (SKU, ngày) đã hỏi.");
        }

        var khacLoaiTien = new Dictionary<(string Sku, DateOnly Ngay), string>();

        foreach (var (cap, giaVon) in canTra.Zip(traVe))
        {
            if (giaVon.AmountValue is null)
            {
                continue;
            }

            if (string.Equals(giaVon.CurrencyCode, Currency.Vnd.Code, StringComparison.OrdinalIgnoreCase))
            {
                ketQua[cap] = giaVon.AmountValue;
            }
            else
            {
                khacLoaiTien[cap] = giaVon.CurrencyCode ?? "(trống)";
            }
        }

        foreach (var nhom in dong.Where(x => khacLoaiTien.ContainsKey((x.Sku.Trim(), x.NgayKinhDoanh))).GroupBy(x => x.NgayKinhDoanh))
        {
            Logger.LogWarning(
                "Tổng hợp {Ngay}: {SoDong} dòng có giá vốn không phải VND ({CurrencyCode}), ghi là thiếu giá vốn. SKU: {Sku}",
                nhom.Key, nhom.Count(),
                string.Join(", ", nhom.Select(x => khacLoaiTien[(x.Sku.Trim(), x.NgayKinhDoanh)]).Distinct().Order()),
                string.Join(", ", nhom.Select(x => x.Sku.Trim()).Distinct().Take(10)));
        }

        return ketQua;
    }

    /// <summary>Tính **một ngày** từ chứng từ nguồn (đọc repo, không qua app service).</summary>
    /// <param name="coBanLe">`false` ⇒ không đọc hoá đơn quầy.</param>
    /// <param name="donHang">Đơn đã được xếp vào ngày này, không còn đơn huỷ.</param>
    private async Task<KetQuaTinhNgay> TinhNgayAsync(DateOnly ngay, bool coBanLe, IReadOnlyList<DonDaNap> donHang, int gioLech)
    {
        var batDau = NgayKinhDoanh.BatDauUtc(ngay, gioLech);
        var ketThuc = NgayKinhDoanh.KetThucUtc(ngay, gioLech);

        // 🚨 Lọc Ở SERVER theo NỬA KHOẢNG `[batDau, ketThuc)` — xem `NgayKinhDoanh.KetThucUtc`: `BETWEEN`
        // làm mất chứng từ phát sinh ở 23:59:59.5.
        var hoaDon = coBanLe
            ? await _hoaDonBanLe.GetListAsync(
                x => x.Status == RetailBillStatus.Completed && x.CreationTime >= batDau && x.CreationTime < ketThuc)
            : [];

        var chungTu = new List<ChungTuBanHangNguon>();
        var dong = new List<DongBanHangNguon>();

        if (hoaDon.Count > 0)
        {
            var ids = hoaDon.Select(x => x.Id).ToList();
            var dongHoaDon = await _dongHoaDonBanLe.GetListAsync(x => ids.Contains(x.RetailBillId));

            var khongCoDong = hoaDon.Count(x => dongHoaDon.All(d => d.RetailBillId != x.Id));

            if (khongCoDong > 0)
            {
                // 🚨 KHÔNG ném: một chứng từ rỗng (dữ liệu nhập hỏng) **không được** làm chết cả ngày ⇒ job
                // không tiến mốc ⇒ **mọi báo cáo đứng im** và chỉ có log mới thấy. Bỏ qua + la lên.
                Logger.LogWarning(
                    "Tổng hợp {Ngay}: {SoChungTu} hoá đơn bán lẻ KHÔNG có dòng nào — bỏ qua (không đóng góp doanh thu).",
                    ngay, khongCoDong);
            }

            foreach (var hd in hoaDon)
            {
                var dongCuaHoaDon = dongHoaDon.Where(x => x.RetailBillId == hd.Id).ToList();

                if (dongCuaHoaDon.Count == 0)
                {
                    continue;
                }

                var (ct, ds) = AnhXaNguonBanHang.TuHoaDonBanLe(hd, dongCuaHoaDon, gioLech);

                chungTu.Add(ct);
                dong.AddRange(ds);
            }
        }

        var khongCoDongDon = donHang.Count(x => x.Dong.Count == 0);

        if (khongCoDongDon > 0)
        {
            Logger.LogWarning(
                "Tổng hợp {Ngay}: {SoDon} đơn hàng KHÔNG có dòng nào — bỏ qua (không đóng góp doanh thu).",
                ngay, khongCoDongDon);
        }

        foreach (var dh in donHang.Where(x => x.Dong.Count > 0))
        {
            // Trống vận đơn chỉ gặp khi đối chiếu fact cũ nằm trong kỳ đã chốt; fact đó dựng theo ngày tạo đơn.
            var (ct, ds) = AnhXaNguonBanHang.TuDonHang(dh.Don, dh.Dong, ngay, dh.VanDon?.MocGiaoUtc ?? dh.Don.CreationTime);

            chungTu.Add(ct);
            dong.AddRange(ds);
        }

        return TongHopDoanhThu.TinhNgay(chungTu, dong);
    }

    /// <summary>Chụp ảnh tồn kho **mới nhất** và gán vào `ngay` (thay thế ảnh cũ của ngày đó).</summary>
    /// <param name="kyChot">Danh sách kỳ đọc dưới khoá của UoW hiện tại (<see cref="ICongKyChot.GiuDeGhiAsync"/>).</param>
    private async Task<int> ChupAnhTonKhoAsync(DateOnly ngay, DateTime luc, IReadOnlyList<KyDaChot> kyChot)
    {
        // 🚨 CỔNG `0011` — ảnh tồn kho cũng là FACT của ngày ⇒ kiểm trước `DELETE` (đường `ChupTonKhoAsync`
        // của rebuild `TonKho` không đi qua `ChayKhoangAsync`).
        LuatKyChot.ChanNeuDaChot(kyChot, ngay);

        var ton = await _tonKho.GetListAsync();

        await _anhTonKho.DeleteAsync(x => x.SnapshotDate == ngay);

        var anh = ton
            .Select(t => RptFactInventorySnapshot.TuTonKho(
                _boSinhId.Create(),
                ngay,
                t.WarehouseId,
                t.Sku,
                t.OnHand,
                t.Reserved,
                t.Transferring,
                t.Shipping,
                t.Holding,
                t.Damaged,
                t.Warranty,
                t.WarrantyHolding,
                t.PreOrder,
                t.WaitingInbound,
                luc))
            .ToList();

        if (anh.Count > 0)
        {
            await _anhTonKho.InsertManyAsync(anh);
        }

        return anh.Count;
    }

    private async Task<Dictionary<NguonBaoCao, RptWatermark>> NapMocAsync()
    {
        var tatCa = await _moc.GetListAsync();
        var ket = new Dictionary<NguonBaoCao, RptWatermark>();

        foreach (var nguon in Enum.GetValues<NguonBaoCao>())
        {
            var moc = tatCa.FirstOrDefault(x => x.Nguon == nguon);

            if (moc is null)
            {
                moc = new RptWatermark(_boSinhId.Create(), nguon);
                await _moc.InsertAsync(moc);
            }

            ket[nguon] = moc;
        }

        return ket;
    }

    private async Task DamBaoDimNgayAsync(DateOnly ngay)
    {
        var coNgay = await _dimNgay.FirstOrDefaultAsync(x => x.BusinessDate == ngay);

        if (coNgay is null)
        {
            await _dimNgay.InsertAsync(new RptDimDate(_boSinhId.Create(), ngay));
        }
    }

    /// <summary>Ghi các chiều MỘT lần cho mọi dòng vừa ghi (không upsert từng dòng). Tên trống ở chứng từ này lấy từ chứng từ khác.</summary>
    private async Task CapNhatChieuAsync(IReadOnlyList<RptFactSalesLine> dong)
    {
        var sanPham = dong
            .GroupBy(x => x.Sku, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key, g => g.Select(x => x.ProductName).FirstOrDefault(x => x is not null), StringComparer.OrdinalIgnoreCase);
        var khoCuaDong = dong.Select(x => x.WarehouseId).OfType<Guid>().ToHashSet();
        var nhanVienCuaDong = dong.Select(x => x.StaffId).OfType<Guid>().ToHashSet();

        if (sanPham.Count > 0)
        {
            var skus = sanPham.Keys.ToList();
            var coSan = (await _dimSanPham.GetListAsync(x => skus.Contains(x.Sku)))
                .ToDictionary(x => x.Sku, StringComparer.OrdinalIgnoreCase);

            foreach (var (sku, ten) in sanPham)
            {
                if (coSan.TryGetValue(sku, out var dim))
                {
                    dim.CapNhatTen(ten);
                    await _dimSanPham.UpdateAsync(dim);
                }
                else
                {
                    await _dimSanPham.InsertAsync(new RptDimProduct(_boSinhId.Create(), sku, ten));
                }
            }
        }

        if (khoCuaDong.Count > 0)
        {
            var tatCaKho = await _kho.GetListAsync();
            var coSan = (await _dimKho.GetListAsync()).ToDictionary(x => x.WarehouseId);

            foreach (var khoId in khoCuaDong)
            {
                var nguon = tatCaKho.FirstOrDefault(x => x.Id == khoId);

                if (coSan.TryGetValue(khoId, out var dim))
                {
                    dim.CapNhat(nguon?.Code, nguon?.Name);
                    await _dimKho.UpdateAsync(dim);
                }
                else
                {
                    await _dimKho.InsertAsync(new RptDimStore(_boSinhId.Create(), khoId, nguon?.Code, nguon?.Name));
                }
            }
        }

        if (nhanVienCuaDong.Count > 0)
        {
            var coSan = (await _dimNhanVien.GetListAsync()).Select(x => x.StaffId).ToHashSet();

            foreach (var nv in nhanVienCuaDong.Where(x => !coSan.Contains(x)))
            {
                // 📌 Tên nhân viên nằm ở module `Customers` (`SetStaffs`) và `WP-08` **không** tham chiếu nó —
                // ghi `null` rồi để màn nhân viên (`WP-07`) bổ sung sau, thay vì bịa tên từ GUID.
                await _dimNhanVien.InsertAsync(new RptDimStaff(_boSinhId.Create(), nv));
            }
        }
    }
}

