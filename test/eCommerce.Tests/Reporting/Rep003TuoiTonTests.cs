using eCommerce.Reporting;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003` lát `9c` — hàm thuần <see cref="TinhTuoiTon"/> (`BR-REP-003-013`, `D-725`, `D-762` (5), (6); TC-56 (i), (iii), (v)).
/// Biên nhóm qua câu truy vấn: `Rep003TuoiTonAppServiceTests` và `ReportingCongKyChotHostTests.TuoiTon`.
/// </summary>
public class Rep003TuoiTonTests
{
    [Theory]
    [InlineData("2026-12-09", "2026-11-09", "2026-10-10", "2026-09-10", "2026-06-12")]
    [InlineData("2024-03-01", "2024-01-31", "2024-01-01", "2023-12-02", "2023-09-03")] // qua 29/02 và qua năm
    public void Moc__lui_dung_30_60_90_180_ngay(string ngayXem, string tu30, string tu60, string tu90, string tu180)
    {
        static DateOnly Ngay(string x) => DateOnly.ParseExact(x, "yyyy-MM-dd");

        Assert.Equal(new MocTuoiTon(Ngay(tu30), Ngay(tu60), Ngay(tu90), Ngay(tu180)), TinhTuoiTon.Moc(Ngay(ngayXem)));
    }

    /// <summary>Tồn, năm tổng nhập theo nhóm, rồi năm nhóm và "không rõ tuổi".</summary>
    [Theory]
    [InlineData(10, 4, 3, 0, 0, 0, 4, 3, 0, 0, 0, 3)]      // TC-56 (i): phần dư KHÔNG vào > 180
    [InlineData(10, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 10)]     // cặp không nhập
    [InlineData(0, 10, 2, 3, 4, 5, 0, 0, 0, 0, 0, 0)]      // tồn 0 dù có nhập
    [InlineData(5, 10, 10, 10, 10, 10, 5, 0, 0, 0, 0, 0)]  // nhóm gần lấy trước
    [InlineData(9, 2, 2, 2, 2, 1, 2, 2, 2, 2, 1, 0)]       // vừa đủ
    [InlineData(12, 2, 2, 2, 2, 9, 2, 2, 2, 2, 4, 0)]      // nhóm cuối chỉ lấy phần còn lại
    [InlineData(7, 1, 2, 3, 4, 5, 1, 2, 3, 1, 0, 0)]       // cắt ở giữa một nhóm
    public void Tinh__lay_tu_nhom_gan_nhat__phan_du_la_khong_ro_tuoi(
        int ton, int n1, int n2, int n3, int n4, int n5, int k1, int k2, int k3, int k4, int k5, int khongRo)
        => Assert.Equal(
            new TuoiTon(ton, k1, k2, k3, k4, k5, khongRo), TinhTuoiTon.Tinh(ton, new NhapTheoTuoi(n1, n2, n3, n4, n5)));

    [Fact]
    public void Tinh__so_luong_ba_chu_so_le_khong_lam_tron()
        => Assert.Equal(
            new TuoiTon(10.125m, 0.001m, 2.5m, 0.124m, 0m, 0m, 7.5m),
            TinhTuoiTon.Tinh(10.125m, new NhapTheoTuoi(0.001m, 2.5m, 0.124m, 0m, 0m)));

    /// <summary>`D-762` (5): số âm là dữ liệu hỏng, ném, không kẹp `0` (kể cả khi phần tồn còn lại đã hết).</summary>
    [Theory]
    [InlineData(-1, 0, 0, 0, 0, 0)]
    [InlineData(5, -1, 0, 0, 0, 0)]
    [InlineData(5, 0, -1, 0, 0, 0)]
    [InlineData(5, 0, 0, -1, 0, 0)]
    [InlineData(5, 0, 0, 0, -1, 0)]
    [InlineData(5, 0, 0, 0, 0, -1)]
    [InlineData(0, 0, 0, 0, 0, -1)]
    public void Tinh__so_am__nem(int ton, int n1, int n2, int n3, int n4, int n5)
        => Assert.Throws<ArgumentOutOfRangeException>(() => TinhTuoiTon.Tinh(ton, new NhapTheoTuoi(n1, n2, n3, n4, n5)));

    [Fact]
    public void Cong__cong_du_bay_so()
        => Assert.Equal(
            new TuoiTon(11m, 22m, 33m, 44m, 55m, 66m, 77m),
            new TuoiTon(1m, 2m, 3m, 4m, 5m, 6m, 7m).Cong(new TuoiTon(10m, 20m, 30m, 40m, 50m, 60m, 70m)));

    /// <summary>TC-56 (v): chia theo tổng của nhóm trùng với trừ từng ngày, trên dữ liệu ngẫu nhiên có hạt giống.</summary>
    [Fact]
    public void Tinh__trung_voi_tru_tung_ngay__2000_bo_ngau_nhien()
    {
        var ngauNhien = new Random(56);
        var (coConDu, coTren180) = (0, 0);

        for (var lan = 0; lan < 2000; lan++)
        {
            // Lượng nhập theo tuổi 0..399; phần lớn ngày không nhập.
            var theoTuoi = Enumerable.Range(0, 400)
                .Select(_ => ngauNhien.Next(20) == 0 ? ngauNhien.Next(1, 5000) / 1000m : 0m)
                .ToArray();
            var ton = ngauNhien.Next(0, 60_000) / 1000m;

            decimal[] nhom = new decimal[5];
            decimal[] lay = new decimal[5];
            var conLai = ton;

            for (var tuoi = 0; tuoi < theoTuoi.Length; tuoi++)
            {
                var i = tuoi <= 30 ? 0 : tuoi <= 60 ? 1 : tuoi <= 90 ? 2 : tuoi <= 180 ? 3 : 4;
                var x = Math.Min(conLai, theoTuoi[tuoi]);
                conLai -= x;
                lay[i] += x;
                nhom[i] += theoTuoi[tuoi];
            }

            var kq = TinhTuoiTon.Tinh(ton, new NhapTheoTuoi(nhom[0], nhom[1], nhom[2], nhom[3], nhom[4]));

            Assert.Equal(new TuoiTon(ton, lay[0], lay[1], lay[2], lay[3], lay[4], conLai), kq);
            coConDu += conLai > 0 ? 1 : 0;
            coTren180 += lay[4] > 0 ? 1 : 0;
        }

        // Bộ dữ liệu phải chạm cả hai nhánh khó, không thì phép so vô nghĩa.
        Assert.True(coConDu > 50 && coTren180 > 50, $"conDu={coConDu}, tren180={coTren180}");
    }
}
