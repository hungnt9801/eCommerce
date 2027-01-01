using System.Diagnostics;
using eCommerce.Reporting;
using eCommerce.Reporting.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003` lát `9c` — tuổi tồn trên PostgreSQL thật (TC-56, `BR-REP-003-001`, `BR-REP-003-012`, `BR-REP-003-013`, `D-762`):
/// mọi mép ngày trong câu truy vấn, số câu đọc, chuỗi ngày liền, hai cờ. Dòng read-model gieo thẳng; mỗi ca một tenant mới nên
/// dùng ngày cố định. Quyền và JSON qua HTTP: `…HttpTests.TonKho`.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private static readonly DateOnly NgayXemTuoi = new(2021, 8, 31);

    private static DateOnly Tuoi(int tuoi) => NgayXemTuoi.AddDays(-tuoi);

    /// <summary>Một dòng ảnh tồn; cột bán, điều chỉnh, chuyển đi để số khác `0` vì tuổi tồn không được đọc chúng.</summary>
    private static RptInventoryDailySnapshot Anh(
        Guid tenant, DateOnly ngay, Guid kho, string sku, decimal ton, decimal nhap = 0m, decimal chuyenDen = 0m,
        decimal khachTra = 0m)
        => new(
            Guid.NewGuid(), tenant, ngay,
            new TonNgay(1m, nhap, 99m, khachTra, 98m, chuyenDen, 97m, new SoDuKho(kho, sku, ton, 0m, 0m, 0m)),
            null, DateTime.UtcNow, Guid.NewGuid());

    /// <summary>Một dòng mỗi ngày trong `[D − soNgayLui, D]`, nhập ở các tuổi cho trước.</summary>
    private static IEnumerable<RptInventoryDailySnapshot> LichAnh(
        Guid tenant, Guid kho, string sku, decimal ton, int soNgayLui, params (int Tuoi, decimal Luong)[] nhapTheoTuoi)
        => Enumerable.Range(0, soNgayLui + 1)
            .Select(t => Anh(tenant, Tuoi(t), kho, sku, ton, nhap: nhapTheoTuoi.Where(x => x.Tuoi == t).Sum(x => x.Luong)));

    private Task<bool> GieoTuoiAsync(Guid tenant, IEnumerable<RptInventoryDailySnapshot> dong)
        => TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<RptInventoryDailySnapshot, Guid>>().InsertManyAsync(dong.ToList());
            return true;
        }, tenant);

    private Task<InventoryAgingDto> DocTuoiAsync(Guid tenant, DateOnly? ngay = null, Guid? kho = null, string? sku = null)
        => DocTonAsync(tenant, x => x.GetAgingAsync(new GetInventoryAgingInput { Ngay = ngay, WarehouseId = kho, Sku = sku }));

    /// <summary>`(tồn, 0–30, 31–60, 61–90, 91–180, > 180, không rõ)`, kiểm luôn tổng sáu nhóm bằng tồn.</summary>
    private static (decimal, decimal, decimal, decimal, decimal, decimal, decimal) BaySo(InventoryAgingDto kq)
    {
        var t = Assert.IsType<InventoryAgingTotalDto>(kq.Total);
        Assert.Equal(
            t.ClosingOnHand,
            t.Age0To30Qty + t.Age31To60Qty + t.Age61To90Qty + t.Age91To180Qty + t.AgeOver180Qty + t.UnknownAgeQty);

        return (t.ClosingOnHand, t.Age0To30Qty, t.Age31To60Qty, t.Age61To90Qty, t.Age91To180Qty, t.AgeOver180Qty, t.UnknownAgeQty);
    }

    // ═════════════════════════ Mép ngày (TC-56 (ii)) ═════════════════════════

    /// <summary>
    /// Mỗi mép một SKU: tồn `2`, đúng một lần nhập `1`. Mất dòng ở mép ⇒ không rõ `2`; đếm hai lần ⇒ hai nhóm cùng `1`.
    /// `200` là ngày đầu của lịch sử (`BusinessDate == TuNgay`).
    /// </summary>
    [Fact]
    public async Task TC56_ii_moi_mep_nhom_mot_SKU__PostgreSQL()
    {
        var tenant = await TenantDocTonAsync();
        (int Tuoi, int Nhom)[] mep = [(0, 1), (30, 1), (31, 2), (60, 2), (61, 3), (90, 3), (91, 4), (180, 4), (181, 5), (200, 5)];
        await GieoTuoiAsync(tenant, mep.SelectMany(m => LichAnh(tenant, KhoMot, $"T{m.Tuoi}", 2m, 200, (m.Tuoi, 1m))));

        foreach (var (tuoi, nhom) in mep)
        {
            var kq = await DocTuoiAsync(tenant, NgayXemTuoi, sku: $"T{tuoi}");

            Assert.Equal(
                (tuoi, (2m, nhom == 1 ? 1m : 0m, nhom == 2 ? 1m : 0m, nhom == 3 ? 1m : 0m, nhom == 4 ? 1m : 0m,
                    nhom == 5 ? 1m : 0m, 1m)),
                (tuoi, BaySo(kq)));
            Assert.Equal(Tuoi(200), kq.TuNgay);
        }
    }

    [Theory]
    [InlineData(9, 0)]   // đúng ca của `D-762` ⑥ (ii)
    [InlineData(20, 11)] // tồn lớn hơn tổng nhập: thấy đủ tổng thô của từng nhóm
    public async Task TC56_ii_chin_muc_mot_SKU__2_2_2_2_1(int ton, int khongRo)
    {
        var tenant = await TenantDocTonAsync();
        await GieoTuoiAsync(tenant, LichAnh(
            tenant, KhoMot, "S", ton, 200, [.. new[] { 0, 30, 31, 60, 61, 90, 91, 180, 181 }.Select(x => (x, 1m))]));

        Assert.Equal(((decimal)ton, 2m, 2m, 2m, 2m, 1m, (decimal)khongRo), BaySo(await DocTuoiAsync(tenant, NgayXemTuoi)));
    }

    /// <summary>Lịch sử ngắn hơn 180 ngày: mép dưới của câu gần là `TuNgay`, lần nhập đúng ngày đó vẫn tính.</summary>
    [Fact]
    public async Task D762_6_lich_su_ngan__nhap_dung_ngay_TuNgay_van_tinh()
    {
        var tenant = await TenantDocTonAsync();
        await GieoTuoiAsync(tenant, LichAnh(tenant, KhoMot, "S", 3m, 40, (40, 2m)));

        var kq = await DocTuoiAsync(tenant, NgayXemTuoi);

        Assert.Equal((3m, 0m, 2m, 0m, 0m, 0m, 1m), BaySo(kq));
        Assert.Equal((Tuoi(40), NgayXemTuoi), (kq.TuNgay, kq.DenNgay));
    }

    /// <summary>Lần nhập nằm trước chỗ thiếu ảnh không dùng, kể cả ở câu đọc phần trên 180 ngày.</summary>
    [Fact]
    public async Task D762_4_lich_su_dai__nhap_truoc_cho_thieu_anh_khong_duoc_dung()
    {
        var tenant = await TenantDocTonAsync();
        await GieoTuoiAsync(tenant, LichAnh(tenant, KhoMot, "S", 10m, 200, (185, 2m), (195, 4m))
            .Where(x => x.BusinessDate != Tuoi(190)));

        var kq = await DocTuoiAsync(tenant, NgayXemTuoi);

        Assert.Equal((10m, 0m, 0m, 0m, 0m, 2m, 8m), BaySo(kq));
        Assert.Equal(Tuoi(189), kq.TuNgay);
    }

    /// <summary>
    /// Nhập = mua vào + chuyển đến + khách trả, ở cả năm nhóm. Mỗi ngày chỉ một cột khác `0` (1, 2, 4) nên bỏ một cột khỏi câu
    /// cộng hoặc khỏi điều kiện "có nhập" đều đổi số.
    /// </summary>
    [Fact]
    public async Task TC56_ba_cot_nhap__o_ca_nam_nhom()
    {
        var tenant = await TenantDocTonAsync();
        int[] dauNhom = [5, 45, 75, 120, 190];
        await GieoTuoiAsync(tenant, Enumerable.Range(0, 201).Select(t =>
        {
            var vi = dauNhom.Where(x => t >= x && t <= x + 2).Select(x => t - x).DefaultIfEmpty(-1).First();
            return Anh(
                tenant, Tuoi(t), KhoMot, "S", 35m, nhap: vi == 0 ? 1m : 0m, chuyenDen: vi == 1 ? 2m : 0m,
                khachTra: vi == 2 ? 4m : 0m);
        }));

        Assert.Equal((35m, 7m, 7m, 7m, 7m, 7m, 0m), BaySo(await DocTuoiAsync(tenant, NgayXemTuoi)));
    }

    // ═════════════════════════ TC-56 (i), (iii), (iv) ═════════════════════════

    [Fact]
    public async Task TC56_i_iii_iv_tren_PostgreSQL()
    {
        var mot = await TenantDocTonAsync();
        await GieoTuoiAsync(mot, LichAnh(mot, KhoMot, "A", 10m, 40, (5, 4m), (40, 3m)));
        Assert.Equal((10m, 4m, 3m, 0m, 0m, 0m, 3m), BaySo(await DocTuoiAsync(mot, NgayXemTuoi)));

        var hai = await TenantDocTonAsync();
        await GieoTuoiAsync(hai, [Anh(hai, NgayXemTuoi, KhoMot, "A", 10m), Anh(hai, NgayXemTuoi, KhoMot, "B", 0m, nhap: 10m)]);
        Assert.Equal((10m, 0m, 0m, 0m, 0m, 0m, 10m), BaySo(await DocTuoiAsync(hai, NgayXemTuoi)));

        var ba = await TenantDocTonAsync();
        await GieoTuoiAsync(ba, LichAnh(ba, KhoMot, "A", 5m, 45, (40, 5m)).Where(x => x.BusinessDate != Tuoi(20)));
        var thieu = await DocTuoiAsync(ba, NgayXemTuoi);
        Assert.Equal((5m, 0m, 0m, 0m, 0m, 0m, 5m), BaySo(thieu));
        Assert.Equal(Tuoi(19), thieu.TuNgay);

        await GieoTuoiAsync(ba, [Anh(ba, Tuoi(20), KhoMot, "A", 5m)]);
        var du = await DocTuoiAsync(ba, NgayXemTuoi);
        Assert.Equal((5m, 0m, 5m, 0m, 0m, 0m, 0m), BaySo(du));
        Assert.Equal(Tuoi(45), du.TuNgay);
    }

    // ═════════════════════════ TC-56 (v) ═════════════════════════

    /// <summary>
    /// Hai kho CHUNG SKU, lịch sử 261 ngày, dữ liệu ngẫu nhiên có hạt giống; so với cách trừ từng ngày viết ngay ở đây, theo
    /// bốn kiểu lọc. Có cặp còn dư sau bốn nhóm đầu và có cặp không còn dòng ở ngày xem.
    /// </summary>
    [Fact]
    public async Task TC56_v_trung_voi_tru_tung_ngay__hai_kho_chung_SKU__lich_su_dai_hon_181_ngay()
    {
        const int soNgayLui = 260;
        var ngauNhien = new Random(9);
        var tenant = await TenantDocTonAsync();
        var cac = new List<(Guid Kho, string Sku, int Tuoi, decimal Ton, decimal Nhap, int Cot)>();

        foreach (var kho in new[] { KhoMot, KhoHai })
        {
            for (var s = 0; s < 8; s++)
            {
                // `S7` ở kho hai bán hết từ 10 ngày trước: có lịch sử, không có dòng ở ngày xem.
                for (var t = kho == KhoHai && s == 7 ? 10 : 0; t <= soNgayLui; t++)
                {
                    var nhap = ngauNhien.Next(15) == 0 ? ngauNhien.Next(1, 4000) / 1000m : 0m;
                    var ton = t == 0 ? ngauNhien.Next(0, s % 2 == 0 ? 60_000 : 8_000) / 1000m : 1m;
                    cac.Add((kho, $"S{s}", t, ton, nhap, ngauNhien.Next(3)));
                }
            }
        }

        await GieoTuoiAsync(tenant, cac.Select(x => Anh(
            tenant, Tuoi(x.Tuoi), x.Kho, x.Sku, x.Ton, nhap: x.Cot == 0 ? x.Nhap : 0m, chuyenDen: x.Cot == 1 ? x.Nhap : 0m,
            khachTra: x.Cot == 2 ? x.Nhap : 0m)));

        (decimal, decimal, decimal, decimal, decimal, decimal, decimal) TruTungNgay(Guid? kho, string? sku)
        {
            var tong = new decimal[7];

            foreach (var cap in cac.Where(x => (kho is null || x.Kho == kho) && (sku is null || x.Sku == sku))
                         .GroupBy(x => (x.Kho, x.Sku)).Where(g => g.Any(x => x.Tuoi == 0)))
            {
                var conLai = cap.Single(x => x.Tuoi == 0).Ton;
                tong[0] += conLai;

                foreach (var x in cap.OrderBy(x => x.Tuoi))
                {
                    var lay = Math.Min(conLai, x.Nhap);
                    conLai -= lay;
                    tong[x.Tuoi <= 30 ? 1 : x.Tuoi <= 60 ? 2 : x.Tuoi <= 90 ? 3 : x.Tuoi <= 180 ? 4 : 5] += lay;
                }

                tong[6] += conLai;
            }

            return (tong[0], tong[1], tong[2], tong[3], tong[4], tong[5], tong[6]);
        }

        var tatCa = TruTungNgay(null, null);
        // Không có cặp còn dư sau bốn nhóm đầu, hoặc không có phần không rõ, thì phép so không chạm câu đọc thứ ba.
        Assert.True(tatCa.Item6 > 0 && tatCa.Item7 > 0, tatCa.ToString());

        foreach (var (kho, sku) in new (Guid?, string?)[]
        {
            (null, null), (KhoMot, null), (KhoHai, null), (null, "S0"), (null, "S2"), (null, "S7"), (KhoMot, "S4"), (KhoHai, "S6")
        })
        {
            var kq = await DocTuoiAsync(tenant, NgayXemTuoi, kho, sku);

            Assert.Equal((kho, sku, TruTungNgay(kho, sku)), (kho, sku, BaySo(kq)));
            Assert.Equal(Tuoi(soNgayLui), kq.TuNgay);
        }

        Assert.Null((await DocTuoiAsync(tenant, NgayXemTuoi, KhoHai, "S7")).Total);
    }

    /// <summary>
    /// 2001 SKU ở kho một và một SKU ở kho hai, mọi cặp chỉ có nhập trên 180 ngày nên đều còn dư sau bốn nhóm đầu. `MOC` là
    /// cặp mẫu của bước tìm chuỗi ngày: đủ dòng mọi ngày, tồn `0`.
    /// </summary>
    private static List<RptInventoryDailySnapshot> AnhHon2000Cap(Guid tenant)
    {
        var dong = LichAnh(tenant, KhoMot, "MOC", 0m, 190).ToList();

        for (var i = 0; i < 2001; i++)
        {
            dong.Add(Anh(tenant, NgayXemTuoi, KhoMot, $"L{i:D4}", 1m));
            dong.Add(Anh(tenant, Tuoi(185), KhoMot, $"L{i:D4}", 1m, nhap: 1m));
        }

        dong.Add(Anh(tenant, NgayXemTuoi, KhoHai, "L0000", 5m));
        dong.Add(Anh(tenant, Tuoi(185), KhoHai, "L0000", 5m, nhap: 3m));
        return dong;
    }

    /// <summary>`D-762` (6): cặp thứ 2001 và kho thứ hai không được rơi.</summary>
    [Fact]
    public async Task D762_6_hon_2000_cap_con_du__doc_du_moi_cap_va_moi_kho()
    {
        var tenant = await TenantDocTonAsync();
        await GieoTuoiAsync(tenant, AnhHon2000Cap(tenant));

        Assert.Equal((2006m, 0m, 0m, 0m, 0m, 2004m, 2m), BaySo(await DocTuoiAsync(tenant, NgayXemTuoi)));
        Assert.Equal((6m, 0m, 0m, 0m, 0m, 4m, 2m), BaySo(await DocTuoiAsync(tenant, NgayXemTuoi, sku: "L0000")));
    }

    /// <summary>TC-56 (xi), `D-763` ⑥ (i): số câu đọc bảng ảnh tồn không phụ thuộc số cặp còn dư.</summary>
    [Fact]
    public async Task TC56_xi_so_cau_doc_anh_ton__1_cap_con_du_bang_2001_SKU_hai_kho()
    {
        var mot = await TenantDocTonAsync();
        await GieoTuoiAsync(mot,
        [
            .. LichAnh(mot, KhoMot, "MOC", 0m, 190),
            Anh(mot, NgayXemTuoi, KhoMot, "L0000", 1m),
            Anh(mot, Tuoi(185), KhoMot, "L0000", 1m, nhap: 1m)
        ]);
        var nhieu = await TenantDocTonAsync();
        await GieoTuoiAsync(nhieu, AnhHon2000Cap(nhieu));

        async Task<(InventoryAgingDto KetQua, int SoCau)> DemAsync(Guid tenant)
        {
            using var dem = new DemCauDocAnhTon(tenant);
            var kq = await DocTuoiAsync(tenant, NgayXemTuoi);
            return (kq, dem.SoCau);
        }

        var (kqMot, cauMot) = await DemAsync(mot);
        var (kqNhieu, cauNhieu) = await DemAsync(nhieu);

        Assert.Equal((1m, 0m, 0m, 0m, 0m, 1m, 0m), BaySo(kqMot));
        Assert.Equal((2006m, 0m, 0m, 0m, 0m, 2004m, 2m), BaySo(kqNhieu));
        // Bộ đếm không bắt được câu nào thì hai số `0` bằng nhau một cách vô nghĩa.
        Assert.NotEqual(0, cauMot);
        Assert.Equal(cauMot, cauNhieu);
    }

    /// <summary>TC-56 (xii), `D-763` ⑥ (ii): lần nhập trên 180 ngày không được lọt vào nhóm 91–180.</summary>
    [Fact]
    public async Task TC56_xii_chi_nhap_tu_tuoi_181__ton_nho_hon_luong_nhap__chi_o_nhom_tren_180()
    {
        var tenant = await TenantDocTonAsync();
        await GieoTuoiAsync(tenant, LichAnh(tenant, KhoMot, "S", 3m, 200, (181, 5m), (190, 4m)));

        Assert.Equal((3m, 0m, 0m, 0m, 0m, 3m, 0m), BaySo(await DocTuoiAsync(tenant, NgayXemTuoi)));
    }

    /// <summary>Đếm câu EF gửi đi có đọc `RptInventoryDailySnapshots` và mang tham số đúng tenant.</summary>
    private sealed class DemCauDocAnhTon : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>, IDisposable
    {
        private readonly Guid _tenant;
        private readonly List<IDisposable> _dangKy = [];
        private int _soCau;

        public DemCauDocAnhTon(Guid tenant)
        {
            _tenant = tenant;
            var dangKy = DiagnosticListener.AllListeners.Subscribe(this);

            lock (_dangKy)
            {
                _dangKy.Add(dangKy);
            }
        }

        public int SoCau => Volatile.Read(ref _soCau);

        public void OnNext(DiagnosticListener nguon)
        {
            if (nguon.Name == DbLoggerCategory.Name)
            {
                var dangKy = nguon.Subscribe(this);

                lock (_dangKy)
                {
                    _dangKy.Add(dangKy);
                }
            }
        }

        public void OnNext(KeyValuePair<string, object?> suKien)
        {
            if (suKien.Key == RelationalEventId.CommandExecuting.Name
                && suKien.Value is CommandEventData { Command: NpgsqlCommand lenh }
                && lenh.CommandText.Contains("\"RptInventoryDailySnapshots\"")
                && lenh.Parameters.Any(x => _tenant.Equals(x.Value)))
            {
                Interlocked.Increment(ref _soCau);
            }
        }

        public void OnCompleted() { }

        public void OnError(Exception error) { }

        public void Dispose()
        {
            lock (_dangKy)
            {
                foreach (var d in _dangKy)
                {
                    d.Dispose();
                }
            }
        }
    }

    // ═════════════════════════ TC-56 (vi), (x) ═════════════════════════

    [Fact]
    public async Task TC56_vi_khong_co_so_thi_Total_trong__TuNgay_tinh_tren_ca_tenant()
    {
        var tenant = await TenantDocTonAsync();
        var homNay = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));

        // Bảng chưa có dòng nào.
        var trong = await DocTuoiAsync(tenant, NgayXemTuoi);
        Assert.Null(trong.Total);
        Assert.Equal((NgayXemTuoi, NgayXemTuoi), (trong.TuNgay, trong.DenNgay));

        await GieoTuoiAsync(tenant,
        [
            .. LichAnh(tenant, KhoMot, "CU", 4m, 60).Where(x => x.BusinessDate != Tuoi(30)),
            Anh(tenant, NgayXemTuoi, KhoHai, "MOI", 3m, nhap: 3m),
            Anh(tenant, NgayXemTuoi, KhoMot, "HET", 0m, nhap: 7m),
            Anh(tenant, homNay, KhoMot, "CU", 4m)
        ]);

        var tatCa = await DocTuoiAsync(tenant, NgayXemTuoi);
        var la = await DocTuoiAsync(tenant, NgayXemTuoi, sku: "KHONG-CO");
        var moi = await DocTuoiAsync(tenant, NgayXemTuoi, sku: "MOI");
        var het = await DocTuoiAsync(tenant, NgayXemTuoi, sku: "HET");

        Assert.Equal(Tuoi(29), tatCa.TuNgay);
        Assert.Null(la.Total);
        Assert.Equal((Tuoi(29), Tuoi(29), Tuoi(29)), (la.TuNgay, moi.TuNgay, het.TuNgay));
        Assert.Equal((3m, 3m, 0m, 0m, 0m, 0m, 0m), BaySo(moi));
        Assert.Equal((0m, 0m, 0m, 0m, 0m, 0m, 0m), BaySo(het));

        // Hôm nay chưa kết thúc dù đã có dòng; ngày trước ảnh đầu tiên và khoảng trống ở giữa không có số.
        var nay = await DocTuoiAsync(tenant, homNay);
        Assert.Equal((true, homNay, homNay, false, false),
            (nay.PeriodNotEnded, nay.TuNgay, nay.DenNgay, nay.HasOpenMismatch, nay.ReadModelBeforeChannelReport));
        Assert.Null(nay.Total);

        foreach (var ngay in new[] { Tuoi(100), Tuoi(30) })
        {
            var kq = await DocTuoiAsync(tenant, ngay);

            Assert.Null(kq.Total);
            Assert.Equal((ngay, ngay, false), (kq.TuNgay, kq.DenNgay, kq.PeriodNotEnded));
        }

        // `D-762` (1): không chọn ngày ⇒ hôm qua giờ Việt Nam.
        var macDinh = await DocTuoiAsync(tenant);
        Assert.InRange(macDinh.DenNgay, homNay.AddDays(-1), DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(-1));
        Assert.False(macDinh.PeriodNotEnded);

        var loi = await Assert.ThrowsAsync<Volo.Abp.BusinessException>(() => DocTuoiAsync(tenant, homNay.AddDays(2)));
        Assert.Equal(ReportingErrorCodes.KhoangKhongHopLe, loi.Code);
    }

    /// <summary>
    /// Ảnh bắt đầu ngày D0; cặp đứng đầu index ở D0 thiếu dòng trong kỳ chốt ngay sau đó, cặp khác đủ ảnh ⇒ `TuNgay` = D0.
    /// </summary>
    [Fact]
    public async Task TC56_x_cap_mau_thieu_dong_trong_ky_chot__hoi_lai_ca_tenant()
    {
        var tenant = await TenantDocTonAsync();
        var d0 = Tuoi(40);
        await ChotThatAsync(tenant, Tuoi(39), Tuoi(20));
        await GieoTuoiAsync(tenant,
        [
            .. LichAnh(tenant, KhoMot, "A-MAU", 0m, 40).Where(x => x.BusinessDate == d0 || x.BusinessDate > Tuoi(20)),
            .. LichAnh(tenant, KhoHai, "B", 2m, 40, (35, 2m))
        ]);

        var kq = await DocTuoiAsync(tenant, NgayXemTuoi);

        Assert.Equal(d0, kq.TuNgay);
        Assert.Equal((2m, 0m, 2m, 0m, 0m, 0m, 0m), BaySo(kq));
        Assert.False(kq.ReadModelBeforeChannelReport);
    }

    // ═════════════════════════ Cờ (TC-56 (viii)) ═════════════════════════

    /// <summary>Chuỗi ngày là `[D − 10, D]` vì cả tenant thiếu ảnh ngày `D − 11`.</summary>
    [Theory]
    [InlineData(0, RepProjection.TonKhoNgay, false, true)]
    [InlineData(-10, RepProjection.TonKhoNgay, false, true)]
    [InlineData(-11, RepProjection.TonKhoNgay, false, false)]
    [InlineData(1, RepProjection.TonKhoNgay, false, false)]
    [InlineData(-5, RepProjection.VongQuay, false, false)]
    [InlineData(-5, RepProjection.BanHang, false, false)]
    [InlineData(-5, RepProjection.TonKhoNgay, true, false)]
    public async Task TC56_viii_HasOpenMismatch__PostgreSQL(int lech, RepProjection phepChieu, bool daDong, bool mong)
    {
        var tenant = await TenantDocTonAsync();
        await GieoTuoiAsync(tenant, [.. LichAnh(tenant, KhoMot, "A", 1m, 10), Anh(tenant, Tuoi(12), KhoMot, "A", 1m)]);
        await GieoLechAsync(tenant, phepChieu, NgayXemTuoi.AddDays(lech));

        if (daDong)
        {
            await SuaAsync("""update "RepConsistencyChecks" set "ResolvedAtUtc" = now() where "TenantId" = $1""", tenant);
        }

        var kq = await DocTuoiAsync(tenant, NgayXemTuoi, KhoHai, "KHONG-CO");

        Assert.Equal((Tuoi(10), mong), (kq.TuNgay, kq.HasOpenMismatch));
    }

    /// <summary>docreview vòng 12 #1: cờ kỳ chốt chỉ xét NGÀY XEM và cả tenant. Kèm trạng thái lượt gần nhất của tồn theo ngày.</summary>
    [Fact]
    public async Task TC56_viii_ReadModelBeforeChannelReport__va_LatestRunStatus()
    {
        var tenant = await TenantDocTonAsync();
        var (chot, mo) = (Tuoi(3), Tuoi(2));

        await DungXongAsync(tenant, Tuoi(300), Tuoi(300), RepProjection.VongQuay);
        Assert.Null((await DocTuoiAsync(tenant, chot)).LatestRunStatus);

        await DungXongAsync(tenant, Tuoi(300), Tuoi(300), RepProjection.TonKhoNgay);
        await ChotThatAsync(tenant, chot, chot);
        await GieoTuoiAsync(tenant, [Anh(tenant, NgayXemTuoi, KhoMot, "A", 1m)]);

        var chotKhongAnh = await DocTuoiAsync(tenant, chot);
        var moKhongAnh = await DocTuoiAsync(tenant, mo);
        var ngayKhac = await DocTuoiAsync(tenant, NgayXemTuoi);

        Assert.Equal((true, (RepRunStatus?)RepRunStatus.Succeeded), (chotKhongAnh.ReadModelBeforeChannelReport, chotKhongAnh.LatestRunStatus));
        Assert.Null(chotKhongAnh.Total);
        Assert.False(moKhongAnh.ReadModelBeforeChannelReport);
        Assert.False(ngayKhac.ReadModelBeforeChannelReport);

        await GieoTuoiAsync(tenant, [Anh(tenant, chot, KhoMot, "A", 1m)]);

        // Có ảnh của SKU khác thì bộ lọc không bật cờ; chuỗi ngày đi qua kỳ chốt cũng không.
        var locLa = await DocTuoiAsync(tenant, chot, sku: "KHONG-CO");
        Assert.Null(locLa.Total);
        Assert.False(locLa.ReadModelBeforeChannelReport);
    }

    // ═════════════════════════ Lọc, hai tenant (TC-56 (ix)) ═════════════════════════

    [Fact]
    public async Task D762_1_loc_kho_va_SKU__PostgreSQL()
    {
        var tenant = await TenantDocTonAsync();
        await GieoTuoiAsync(tenant,
        [
            .. LichAnh(tenant, KhoMot, "S", 3m, 200, (10, 2m), (190, 10m)),
            .. LichAnh(tenant, KhoHai, "S", 7m, 200, (45, 1m), (195, 4m)),
            Anh(tenant, NgayXemTuoi, KhoMot, "T", 100m)
        ]);

        Task<InventoryAgingDto> Doc(Guid? kho = null, string? sku = null) => DocTuoiAsync(tenant, NgayXemTuoi, kho, sku);

        Assert.Equal((110m, 2m, 1m, 0m, 0m, 5m, 102m), BaySo(await Doc()));
        Assert.Equal((10m, 2m, 1m, 0m, 0m, 5m, 2m), BaySo(await Doc(sku: "  S ")));
        Assert.Equal((103m, 2m, 0m, 0m, 0m, 1m, 100m), BaySo(await Doc(kho: KhoMot)));
        Assert.Equal((7m, 0m, 1m, 0m, 0m, 4m, 2m), BaySo(await Doc(KhoHai, "S")));
        Assert.Null((await Doc(KhoHai, "T")).Total);
    }

    [Fact]
    public async Task TC56_ix_hai_tenant__A_khong_thay_anh_lech_va_lich_su_cua_B()
    {
        var a = await TenantDocTonAsync();
        var b = await TenantDocTonAsync();
        await GieoTuoiAsync(a, LichAnh(a, KhoMot, "CHUNG", 5m, 10, (3, 1m)));
        await GieoTuoiAsync(b, LichAnh(b, KhoMot, "CHUNG", 9m, 200, (5, 4m), (190, 5m)));
        await GieoTuoiAsync(b, [Anh(b, NgayXemTuoi, KhoHai, "RIENG-B", 50m)]);
        await GieoLechAsync(b, RepProjection.TonKhoNgay, Tuoi(3));

        var cuaA = await DocTuoiAsync(a, NgayXemTuoi);
        var cuaB = await DocTuoiAsync(b, NgayXemTuoi);

        Assert.Equal((5m, 1m, 0m, 0m, 0m, 0m, 4m), BaySo(cuaA));
        Assert.Equal((Tuoi(10), false), (cuaA.TuNgay, cuaA.HasOpenMismatch));
        Assert.Null((await DocTuoiAsync(a, NgayXemTuoi, sku: "RIENG-B")).Total);
        Assert.Equal((59m, 4m, 0m, 0m, 0m, 5m, 50m), BaySo(cuaB));
        Assert.Equal((Tuoi(200), true), (cuaB.TuNgay, cuaB.HasOpenMismatch));
    }
}
