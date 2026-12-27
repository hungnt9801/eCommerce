using eCommerce.Reporting;
using Volo.Abp;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `D-275` — **quyết định ghi `RepRunLog` cho lượt tổng hợp định kỳ** (hàm thuần) + 3 ca bắt buộc
/// (có việc / rỗng / lỗi). 📌 Worker thật (`DoWorkAsync`) **chưa** có harness cho module `Reporting` —
/// QA dựng khuôn `D-248`; các ca dưới đây kiểm phần logic thuần, **không** đánh dấu phủ `DoWorkAsync`.
/// </summary>
public class NhatKyAggregateTests
{
    private static readonly DateOnly Tu = new(2026, 9, 1);
    private static readonly DateOnly Den = new(2026, 9, 3);
    private static readonly DateOnly HomNay = new(2026, 9, 15);
    private static readonly DateTime Luc = new(2026, 9, 15, 10, 0, 0, DateTimeKind.Utc);

    /// <summary>Lượt có ô được ghi lại trong `[dau, cuoi]`; trống ⇒ không ô nào đổi số.</summary>
    private static KetQuaLuotTongHop Luot(KetQuaTongHopDto dto, DateOnly? dau = null, DateOnly? cuoi = null, int soO = 0, int soDong = 0)
        => new(dto, dau, cuoi, soO, soDong);

    // ── Ca 1: CÓ VIỆC ⇒ ghi dòng BanHang + TonKho ──────────────────────────────────────────────────────

    [Fact]
    public void CoViec__ghi_BanHang_va_TonKho()
    {
        var ketQua = new KetQuaTongHopDto
        {
            TuNgay = Tu,
            DenNgay = Den,
            SoNgay = 3,
            SoDongSuKien = 5,
            SoDongTongHop = 2,
            SoAnhTonKho = 7,
            Rong = false
        };

        var quyetDinh = NhatKyAggregate.QuyetDinh(Luot(ketQua, Tu, Den, soO: 2, soDong: 5), HomNay);

        Assert.Equal(2, quyetDinh.Count);

        var banHang = quyetDinh.Single(x => x.Projection == RepProjection.BanHang);
        Assert.Equal(Tu, banHang.FromDate);
        Assert.Equal(Den, banHang.ToDate);
        Assert.Equal(3, banHang.WindowsTotal);
        Assert.Equal(5, banHang.RowsWritten);

        var tonKho = quyetDinh.Single(x => x.Projection == RepProjection.TonKho);
        Assert.Equal(HomNay, tonKho.FromDate);
        Assert.Equal(HomNay, tonKho.ToDate);
        Assert.Equal(1, tonKho.WindowsTotal);
        Assert.Equal(7, tonKho.RowsWritten);
    }

    [Fact]
    public void CoViec__chi_TonKho_khi_chi_co_anh_ton_kho()
    {
        // 📌 Lượt Rong (watermark đã ở cuối) nhưng vẫn chụp ảnh tồn kho ⇒ ĐÚNG MỘT dòng TonKho.
        var ketQua = new KetQuaTongHopDto
        {
            TuNgay = Den.AddDays(1),
            DenNgay = Den,
            SoNgay = 0,
            SoDongSuKien = 0,
            SoDongTongHop = 0,
            SoAnhTonKho = 3,
            Rong = true
        };

        var quyetDinh = NhatKyAggregate.QuyetDinh(Luot(ketQua), HomNay);

        var dong = Assert.Single(quyetDinh);
        Assert.Equal(RepProjection.TonKho, dong.Projection);
        Assert.Equal(HomNay, dong.FromDate);
        Assert.Equal(3, dong.RowsWritten);
    }

    // ── Ca 2: RỖNG ⇒ 0 dòng ───────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Rong__khong_ghi_dong_nao()
    {
        var khongViec = new KetQuaTongHopDto
        {
            TuNgay = Tu,
            DenNgay = Den,
            SoNgay = 3,
            SoDongSuKien = 0,
            SoDongTongHop = 0,
            SoAnhTonKho = 0,
            Rong = false
        };

        Assert.Empty(NhatKyAggregate.QuyetDinh(Luot(khongViec), HomNay));

        var rong = new KetQuaTongHopDto
        {
            TuNgay = Den.AddDays(1),
            DenNgay = Den,
            SoNgay = 0,
            Rong = true
        };

        Assert.Empty(NhatKyAggregate.QuyetDinh(Luot(rong), HomNay));
    }

    // ── `REP-002-arch` §5.4 — khoảng của lượt ≠ khoảng đã ghi ─────────────────────────────────────────

    /// <summary>Lượt đọc lại 3 ngày có 10 dòng nhưng không số nào đổi ⇒ 0 dòng log.</summary>
    [Fact]
    public void Luot_co_dong_nhung_khong_o_nao_doi__0_dong()
    {
        var dto = new KetQuaTongHopDto { TuNgay = Tu, DenNgay = Den, SoNgay = 3, SoDongSuKien = 10, SoDongTongHop = 4 };

        Assert.Empty(NhatKyAggregate.QuyetDinh(Luot(dto), HomNay));
    }

    /// <summary>`WindowsTotal` đếm NGÀY từ ô ghi đầu tới ô ghi cuối: không phải `SoNgay` của lượt, không phải số ô.</summary>
    [Theory]
    [InlineData(2, 2, 1, 4, 1)]
    [InlineData(0, 2, 2, 7, 3)]
    [InlineData(1, 1, 2, 0, 1)]   // ô vừa bị làm rỗng: 0 dòng vẫn là thay đổi
    [InlineData(-2, 3, 2, 5, 6)]  // ô ngoài khoảng của lượt (30/11 và 05/12 ở lát 2d2)
    public void Khoang_da_ghi_quyet_dinh_From_To_WindowsTotal_RowsWritten(int dau, int cuoi, int soO, int soDong, int soCuaSo)
    {
        var dto = new KetQuaTongHopDto { TuNgay = Tu, DenNgay = Den, SoNgay = 3, SoDongSuKien = 99, SoDongTongHop = 6 };

        var q = Assert.Single(NhatKyAggregate.QuyetDinh(Luot(dto, Tu.AddDays(dau), Tu.AddDays(cuoi), soO, soDong), HomNay));

        Assert.Equal(
            new QuyetDinhNhatKy(RepProjection.BanHang, Tu.AddDays(dau), Tu.AddDays(cuoi), soCuaSo, soDong), q);
    }

    // ── Ca 3: LỖI ⇒ một dòng Failed có LastErrorCode đúng ────────────────────────────────────────────

    [Fact]
    public void Loi__ma_loi_dung_quy_tac()
    {
        var be = new BusinessException(ReportingErrorCodes.ChuyenTrangThaiKhongHopLe);
        Assert.Equal(ReportingErrorCodes.ChuyenTrangThaiKhongHopLe, NhatKyAggregate.MaLoi(be));

        // Exception KHÔNG phải BusinessException ⇒ tên kiểu (không bịa mã 00xx).
        Assert.Equal("InvalidOperationException", NhatKyAggregate.MaLoi(new InvalidOperationException()));
    }

    [Fact]
    public void Loi__dong_Failed_dung_mot_dong_va_co_LastErrorCode()
    {
        var loi = new BusinessException(ReportingErrorCodes.ConLechChuaXuLy);

        var q = new QuyetDinhNhatKy(RepProjection.BanHang, HomNay, HomNay, 1, 0);
        var run = new RepRunLog(
            Guid.NewGuid(), RepRunLog.TenJob.Aggregate, q.Projection, q.FromDate, q.ToDate,
            q.WindowsTotal, RepRunLog.LyDoHeThong.TongHopDinhKy, null,
            RepIdempotency.AggregateRun(null, q.Projection, Guid.NewGuid()));

        run.BatDau(Luc, "host");
        run.ThatBai(NhatKyAggregate.MaLoi(loi), Luc);

        Assert.Equal(RepRunStatus.Failed, run.Status);
        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, run.LastErrorCode);
    }

    // ── Bất biến (cùng vòng mà worker chạy): có việc ⇒ Succeeded, WindowsDone == WindowsTotal ───────────

    [Fact]
    public void CoViec__chay_may_trang_thai_toi_Succeeded_bat_bien_RowsWritten()
    {
        var ketQua = new KetQuaTongHopDto
        {
            TuNgay = Tu, DenNgay = Den, SoNgay = 3, SoDongSuKien = 5, SoDongTongHop = 2, SoAnhTonKho = 0
        };

        var q = NhatKyAggregate.QuyetDinh(Luot(ketQua, Tu, Den, soO: 2, soDong: 5), HomNay).Single();

        var run = new RepRunLog(
            Guid.NewGuid(), RepRunLog.TenJob.Aggregate, q.Projection, q.FromDate, q.ToDate,
            q.WindowsTotal, RepRunLog.LyDoHeThong.TongHopDinhKy, null,
            RepIdempotency.AggregateRun(null, q.Projection, Guid.NewGuid()));

        run.BatDau(Luc, "host");

        for (var ngay = q.FromDate; ngay <= q.ToDate; ngay = ngay.AddDays(1))
        {
            run.GhiCuaSo(ngay, ngay == q.ToDate ? q.RowsWritten : 0);
        }

        run.HoanTat(Luc);

        Assert.Equal(RepRunStatus.Succeeded, run.Status);
        Assert.Equal(run.WindowsTotal, run.WindowsDone);
        Assert.Equal(5, run.RowsWritten);
        Assert.Equal(q.ToDate, run.CheckpointDate);
    }
}
