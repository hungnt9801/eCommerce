using System.Data.Common;
using System.Diagnostics.Metrics;
using eCommerce.Inventory;
using eCommerce.Kernel.Observability;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.Pos;
using eCommerce.Reporting;
using eCommerce.ShippingHub.Deliveries;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// **TẦNG APP SERVICE — VẬN HÀNH `WP-26`** (`REP-001` §6 / §14.1).
///
/// 🎯 Dựng `ReportAdminAppService` · `ReportAppService` · `TongHopBaoCaoService` bằng `new` + repository giả
/// in-memory (`D-229`/`D-248`), KHÔNG host ABP, KHÔNG PostgreSQL. Mục đích: chứng minh **hành vi** các cổng
/// chặn của `WP-26` — không chỉ hàm thuần:
/// <list type="bullet">
///   <item>**TC-11** idempotency rebuild: gọi 2 lần cùng khoảng + cùng lý do ⇒ **1** `RepRunLog`, lần 2
///     `AlreadyRequested` (BR-005/§7.3).</item>
///   <item>**TC-17** "chưa tổng hợp" ≠ 0: read-model rỗng ⇒ `DaTongHop=false`/`DaCoDuLieu=false` (BR-014).</item>
///   <item>**TC-19** chốt kỳ khi còn dòng lệch mở ⇒ `0014`, kỳ **không** sang `DaChot` (BR-012).</item>
///   <item>**TC-22** `StartRebuild`: khoảng đảo ⇒ `0002`; lý do 9 ký tự ⇒ `0016`; `TonKho` quá khứ ⇒ `0013`;
///     đúng 10 ký tự + hôm nay ⇒ nhận (BR-011, `D-272`/`D-274`).</item>
///   <item>**TC-04** khoá `report:tong-hop` đang bận ⇒ NÉM `KhongGianhDuocKhoa` (BR-007).</item>
///   <item>**BR-006** mỗi nguồn có dòng mốc sau lượt chạy + mốc tiến tới hôm nay.</item>
///   <item>**TC-03** chạy lại 1.000 lần cùng ngày ⇒ số dòng/số liệu không đổi (BR-005/NFR-005).</item>
/// </list>
/// 📌 Không đánh dấu phủ các ca cần **worker/DB thật** (`DoWorkAsync`, UoW commit theo cửa sổ, cách ly tenant
/// runtime) — ghi "chưa kiểm được" trong testplan.
/// </summary>
public partial class RepVanHanhAppServiceTests
{
    private static readonly DateOnly HomNay = new(2026, 9, 15);

    /// <summary>Ngày cuối muộn nhất chốt được (`D-712`): kỳ phải đã kết thúc.</summary>
    private static readonly DateOnly HomQua = HomNay.AddDays(-1);
    private static readonly DateTime Luc = new(2026, 9, 15, 10, 0, 0, DateTimeKind.Utc);

    private static string LyDoDu = new('a', 10);

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // Bộ dựng
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    private sealed class BoVanHanh
    {
        public RepoBaoCaoGia<RepRunLog> LanChay { get; } = new();
        public RepoBaoCaoGia<RepPeriodClose> KyChot { get; } = new();
        public RepoBaoCaoGia<RepConsistencyCheck> Lech { get; } = new();
        public RepoBaoCaoGia<RptAggDailySales> Agg { get; } = new();
        public RepoBaoCaoGia<RptFactSalesLine> Fact { get; } = new();
        public RepoBaoCaoGia<RptFactInventorySnapshot> AnhTonKho { get; } = new();
        public RepoBaoCaoGia<InventoryItem> TonKho { get; } = new();
        public RepoBaoCaoGia<RptWatermark> Moc { get; } = new();
        public RepoBaoCaoGia<RptDimDate> DimNgay { get; } = new();
        public RepoBaoCaoGia<RptDimProduct> DimSanPham { get; } = new();
        public RepoBaoCaoGia<RptDimStore> DimKho { get; } = new();
        public RepoBaoCaoGia<RptDimStaff> DimNhanVien { get; } = new();
        public RepoBaoCaoGia<RetailBill> HoaDon { get; } = new();
        public RepoBaoCaoGia<RetailBillLine> DongHoaDon { get; } = new();
        public RepoBaoCaoGia<Order> DonHang { get; } = new();
        public RepoBaoCaoGia<OrderLine> DongDonHang { get; } = new();
        public RepoBaoCaoGia<Warehouse> Kho { get; } = new();
        public RepoBaoCaoGia<RptInventoryDailySnapshot> AnhNgay { get; } = new();

        /// <summary>Ô kênh của bộ so `HieuSuatKenh`; nguồn `Sales` để trống ⇒ mọi ngày khớp với read-model rỗng.</summary>
        public RepoBaoCaoGia<RptChannelDailyPerformance> OKenh { get; } = new();

        /// <summary>Sổ cái của bộ so `TonKhoNgay`; để trống ⇒ mọi ngày khớp với read-model rỗng.</summary>
        public SoCaiBaoCaoGia SoCai { get; } = new();

        /// <summary>Giá vốn của bộ so `TonKhoNgay`.</summary>
        public GiaVonGia GiaVon { get; } = new();

        /// <summary>Read-model vòng quay của bộ so `VongQuay`; ảnh ngày dùng chung <see cref="AnhNgay"/>.</summary>
        public RepoBaoCaoGia<RptInventoryTurnover> VongQuay { get; } = new();

        /// <summary>Setting đọc qua bộ so `VongQuay`; khoá không đặt ⇒ mặc định.</summary>
        public CaiDatBaoCaoGia CaiDat { get; } = new();

        public KhoaBaoCaoGia Khoa { get; } = new();
        public CongKyChotGia Cong { get; }
        public CongDauVanGia DauVan { get; } = new();
        public DongHoBaoCaoGia DongHo { get; } = new(Luc);
        public TenantBaoCaoGia Tenant { get; } = new();
        public NguoiDungBaoCaoGia NguoiDung { get; } = new();
        public eCommerceMetrics Metrics { get; } = new();
        public UowManagerLoy UowManager { get; } = new();

        /// <summary>UoW đang mở khi app service chạy (interceptor của ABP mở ở bản thật).</summary>
        public UowLoy Uow { get; }

        /// <summary>Log của `ReportAdminAppService`.</summary>
        public LogGhi<ReportAdminAppService> NhatKy { get; } = new();

        /// <summary>Log của `DoiChieuBaoCaoService`.</summary>
        public LogGhi<DoiChieuBaoCaoService> NhatKyDoiChieu { get; } = new();

        public ReportAdminAppService Admin { get; }
        public TongHopBaoCaoService TongHop { get; }
        public ReportAppService Doc { get; }

        /// <param name="theoMocGiao">`null` ⇒ không cấu hình cờ `Reporting:DonHangTheoMocGiao` (mặc định bật).</param>
        /// <param name="congTacRep003">`null` ⇒ không cấu hình `Reporting:BaoCaoTonKhoKenh` (mặc định bật).</param>
        /// <param name="coBoGhi">Phép chiếu có bộ ghi giả đăng ký trong DI (trống ⇒ không bộ ghi nào).</param>
        /// <param name="khongBoSo">Phép chiếu cố ý KHÔNG đăng ký bộ so (`rep-003` §3 R3).</param>
        public BoVanHanh(
            bool? theoMocGiao = null, bool? congTacRep003 = null, RepProjection[]? coBoGhi = null,
            RepProjection? khongBoSo = null)
        {
            var tuyChon = theoMocGiao is { } co ? new ReportingOptions { DonHangTheoMocGiao = co } : new ReportingOptions();

            if (congTacRep003 is { } bat)
            {
                tuyChon.BaoCaoTonKhoKenh = bat;
            }
            Cong = new CongKyChotGia(KyChot);
            Uow = UowManager.MoUowChungTu();

            TongHop = new TongHopBaoCaoService(
                HoaDon, DongHoaDon, DonHang, DongDonHang, TonKho, Kho,
                Fact, Agg, AnhTonKho, DimNgay, DimSanPham, DimKho, DimNhanVien, Moc,
                Khoa, Options.Create(tuyChon), DongHo, new GuidBaoCaoGia(), Cong, new GiaVonGia(), new CaiDatBaoCaoGia())
            {
                LazyServiceProvider = new AbpLazyServiceProvider(
                    new ServiceCollection().AddLogging().AddSingleton<IDeliveredShipmentReader>(new CongVanDonGia()).BuildServiceProvider())
            };

            var chay = new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());

            // Transient như bản thật: bộ so giữ trạng thái giữa các ngày nên mỗi lượt đối chiếu một thể hiện.
            var cacBoSo = new (RepProjection PhepChieu, Func<IBoSoO> Tao)[]
            {
                (RepProjection.BanHang, () => new BoSoBanHang(TongHop, Agg, Fact, chay)),
                (RepProjection.TonKho, () => new BoSoTonKho(AnhTonKho, TonKho, DongHo, Options.Create(tuyChon), chay)),
                (RepProjection.TonKhoNgay, () => new BoSoTonKhoNgay(SoCai, GiaVon, new CongDocAnhGia(AnhNgay), DongHo, Options.Create(tuyChon))),
                (RepProjection.VongQuay, () => new BoSoVongQuay(
                    new DocVongQuay(AnhNgay, Fact, chay, CaiDat, SoCai, Options.Create(tuyChon), NullLogger<DocVongQuay>.Instance),
                    VongQuay, chay, DongHo, Options.Create(tuyChon))),
                (RepProjection.HieuSuatKenh, () => BoSoKenhGia.Tao(Fact, Agg, OKenh, UowManager, DongHo, tuyChon))
            };

            var dichVu = new ServiceCollection();

            foreach (var (phepChieu, tao) in cacBoSo)
            {
                if (phepChieu != khongBoSo)
                {
                    dichVu.AddTransient(_ => tao());
                }
            }

            var boSo = dichVu.BuildServiceProvider();

            var doiChieu = new DoiChieuBaoCaoService(
                LanChay, Lech, Cong, DauVan, SoCai, chay, UowManager, Tenant, DongHo, new GuidBaoCaoGia(), Options.Create(tuyChon),
                Metrics, boSo, NhatKyDoiChieu);

            Admin = HaTangBaoCao.Noi(
                new ReportAdminAppService(
                    LanChay, KyChot, Lech, Agg, Fact, doiChieu,
                    Khoa, DongHo, Tenant, new GuidBaoCaoGia(), Options.Create(tuyChon), Cong),
                DongHo, NguoiDung, Tenant, UowManager, new NhaMayLog(NhatKy),
                services =>
                {
                    foreach (var p in coBoGhi ?? [])
                    {
                        services.AddSingleton<IBoGhiO>(new BoGhiPhepChieu(p));
                    }
                });

            Doc = HaTangBaoCao.Noi(
                new ReportAppService(
                    Agg, AnhTonKho, Moc, DonHang, DongDonHang,
                    tongHop: null!, Options.Create(tuyChon)),
                DongHo, NguoiDung, Tenant);
        }

        /// <summary>Một hoá đơn bán lẻ 100.000 của ngày, chưa tổng hợp ⇒ lệch số dòng, số chứng từ và doanh thu.</summary>
        public void GieoHoaDonChuaTongHop(DateOnly ngay)
        {
            var hoaDon = new RetailBill(Guid.NewGuid(), "HD-2B2", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid())
            {
                CreationTime = ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc)
            };

            var dong = new RetailBillLine(Guid.NewGuid(), hoaDon.Id, "SKU-2B2", 1m, 100_000m);
            hoaDon.HoanTat([dong], [new RetailBillPayment(Guid.NewGuid(), hoaDon.Id, RetailPaymentMethod.Cash, 100_000m)]);

            HoaDon.Them(hoaDon);
            DongHoaDon.Them(dong);
        }

        public RepConsistencyCheck GieoLechMo(DateOnly ngay, RepMismatchKind kind)
        {
            var dong = RepConsistencyCheck.GhiNhan(
                Guid.NewGuid(), ngay, RepProjection.BanHang, kind, $"ban-hang:{ngay:yyyy-MM-dd}", 100_000m, 99_000m, Luc);
            Lech.Them(dong);
            return dong;
        }

        /// <summary>Các log "đã đóng dòng lệch" (§4.4: mức `Information`, khoảng ngày và số dòng), xếp theo phép chiếu.</summary>
        public List<(string?, DateOnly, DateOnly, int)> LogDongDong()
            => NhatKyDoiChieu.Dong
                .Where(x => x.Muc == LogLevel.Information && x.Truong.ContainsKey("SoDong"))
                .Select(x => ((string?)x.Truong["Projection"], (DateOnly)x.Truong["From"]!, (DateOnly)x.Truong["To"]!,
                    (int)x.Truong["SoDong"]!))
                .OrderBy(x => x.Item1, StringComparer.Ordinal)
                .ToList();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // TC-11 / BR-005 — idempotency rebuild
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task TC11_StartRebuild_HAI_lan_cung_khoang_cung_ly_do__MOT_dong_lan_hai_AlreadyRequested()
    {
        var bo = new BoVanHanh();
        var input = new StartRebuildInput
        {
            FromDate = HomNay.AddDays(-2), ToDate = HomNay, Projection = RepProjection.BanHang, Reason = LyDoDu
        };

        var lan1 = await bo.Admin.StartRebuildAsync(input);
        var lan2 = await bo.Admin.StartRebuildAsync(input);

        Assert.False(lan1.AlreadyRequested);
        Assert.True(lan2.AlreadyRequested);
        Assert.Equal(lan1.Id, lan2.Id);
        Assert.Equal(1, bo.LanChay.SoLanChen);
        Assert.Single(bo.LanChay.TatCa);
    }

    [Fact]
    public async Task BR011_StartRebuild_hop_le__ghi_MOT_dong_Queued_va_so_cua_so_bang_so_ngay()
    {
        var bo = new BoVanHanh();

        var dto = await bo.Admin.StartRebuildAsync(new StartRebuildInput
        {
            FromDate = HomNay.AddDays(-2), ToDate = HomNay, Projection = RepProjection.BanHang, Reason = "  " + LyDoDu + "  "
        });

        var run = Assert.Single(bo.LanChay.TatCa);
        Assert.Equal(RepRunStatus.Queued, run.Status);
        Assert.Equal(3, run.WindowsTotal);
        Assert.Equal(LyDoDu, run.Reason);                  // Trim trước khi lưu
        Assert.Equal(bo.NguoiDung.Id, run.RequestedBy);    // audit: ai yêu cầu
        Assert.Equal(run.Id, dto.Id);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // TC-22 / BR-011 — cổng chặn StartRebuild
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task TC22_StartRebuild_khoang_DAO_nem_0002_va_KHONG_chen()
    {
        var bo = new BoVanHanh();

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.StartRebuildAsync(new StartRebuildInput
        {
            FromDate = HomNay, ToDate = HomNay.AddDays(-1), Projection = RepProjection.BanHang, Reason = LyDoDu
        }));

        Assert.Equal(ReportingErrorCodes.KhoangKhongHopLe, loi.Code);
        Assert.Equal(0, bo.LanChay.SoLanChen);
    }

    [Fact]
    public async Task TC22_StartRebuild_ly_do_DUNG_9_ky_tu_nem_0016_va_KHONG_chen()
    {
        var bo = new BoVanHanh();

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.StartRebuildAsync(new StartRebuildInput
        {
            FromDate = HomNay, ToDate = HomNay, Projection = RepProjection.BanHang, Reason = new string('a', 9)
        }));

        Assert.Equal(ReportingErrorCodes.ThieuLyDo, loi.Code);
        Assert.Equal(0, bo.LanChay.SoLanChen);
    }

    [Fact]
    public async Task TC22_StartRebuild_TonKho_ngay_QUA_KHU_nem_0013_va_KHONG_chen()
    {
        var bo = new BoVanHanh();

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.StartRebuildAsync(new StartRebuildInput
        {
            FromDate = HomNay.AddDays(-1), ToDate = HomNay.AddDays(-1), Projection = RepProjection.TonKho, Reason = LyDoDu
        }));

        Assert.Equal(ReportingErrorCodes.KhongHoTroRebuild, loi.Code);
        Assert.Equal(0, bo.LanChay.SoLanChen);
    }

    [Fact]
    public async Task TC22_StartRebuild_TonKho_HOM_NAY__nhan_va_MOT_cua_so()
    {
        var bo = new BoVanHanh();

        await bo.Admin.StartRebuildAsync(new StartRebuildInput
        {
            FromDate = HomNay, ToDate = HomNay, Projection = RepProjection.TonKho, Reason = LyDoDu
        });

        var run = Assert.Single(bo.LanChay.TatCa);
        Assert.Equal(RepProjection.TonKho, run.Projection);
        Assert.Equal(1, run.WindowsTotal);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // TC-17 / BR-014 — "chưa tổng hợp" ≠ 0
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task TC17_doanh_thu_read_model_RONG__DaTongHop_false_va_KHONG_co_ngay_moc()
    {
        var bo = new BoVanHanh();

        var dto = await bo.Doc.GetDoanhThuAsync(new DoanhThuInput
        {
            TuNgay = HomNay.AddDays(-1), DenNgay = HomNay
        });

        // 📌 0 đồng nhưng `DaTongHop = false`: UI phải hiện "chưa tổng hợp", KHÔNG hiện "0 đồng".
        Assert.False(dto.DaTongHop);
        Assert.Null(dto.NgayTongHopMoiNhat);
        Assert.Equal(0m, dto.TongDoanhThu);
    }

    [Fact]
    public async Task TC17_ton_kho_read_model_RONG__DaCoDuLieu_false()
    {
        var bo = new BoVanHanh();

        var dto = await bo.Doc.GetTongQuanTonKhoAsync(new TongQuanTonKhoInput());

        Assert.False(dto.DaCoDuLieu);
        Assert.Null(dto.NgayChup);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // TC-19 / BR-012 — chốt kỳ khi còn lệch mở ⇒ 0014, kỳ KHÔNG sang DaChot
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task TC19_chot_ky_con_dong_lech_MO__nem_0014_va_ky_giu_Mo()
    {
        var bo = new BoVanHanh();

        // Lệch phải là THẬT: nguồn và read-model đều rỗng thì đối chiếu trong lượt chốt đóng dòng này (`D-696`).
        bo.GieoHoaDonChuaTongHop(HomQua);

        bo.Lech.Them(RepConsistencyCheck.GhiNhan(
            Guid.NewGuid(), HomQua, RepProjection.BanHang, RepMismatchKind.DoanhThu,
            "ban-hang:2026-09-14", 100_000m, 99_000m, Luc));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);

        var ky = Assert.Single(bo.KyChot.TatCa);
        Assert.Equal(RepPeriodStatus.Mo, ky.Status);   // chưa chốt
        Assert.Null(ky.SnapshotHash);

        // Dòng gieo sẵn trùng đúng khoá của lệch thật ⇒ vẫn là MỘT dòng doanh thu và vẫn mở.
        Assert.Null(Assert.Single(bo.Lech.TatCa, x => x.MismatchKind == RepMismatchKind.DoanhThu).ResolvedAtUtc);
    }

    [Fact]
    public async Task TC19_chot_ky_KHONG_con_lech__ky_sang_DaChot_va_co_hash_64_hex()
    {
        var bo = new BoVanHanh();

        var dto = await bo.Admin.ClosePeriodAsync(ChotHomQua);

        Assert.Equal(RepPeriodStatus.DaChot, dto.Status);
        Assert.NotNull(dto.SnapshotHash);
        Assert.Matches("^[0-9a-f]{64}$", dto.SnapshotHash!);
        Assert.Equal(1, bo.KyChot.SoLanChen);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // TC-99 ①② ⑥–⑩ — cờ `Reporting:DonHangTheoMocGiao` ở chốt kỳ (`D-705`) và ở câu `DinhNghiaTien` (`D-706`, `D-708`)
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    private const string PhanChung =
        "Doanh thu = Σ thành tiền dòng (CHƯA gồm VAT) − chiết khấu chứng từ. CHƯA trừ hàng trả lại; hoá đơn đã huỷ và đơn đã huỷ KHÔNG được tính.";

    private const string CauCoBat =
        "Đơn hàng tính theo ngày giao, chỉ gồm đơn có vận đơn đã được đối soát xác nhận giao thành công; ngày giao thuộc kỳ đã chốt thì tính vào ngày xác nhận. Kỳ đã chốt giữ nguyên số và cách tính lúc chốt.";

    private const string CauCoTat =
        "Đơn hàng tính theo ngày tạo đơn, gồm cả đơn chưa giao. Kỳ đã chốt giữ nguyên số và cách tính lúc chốt; đơn tạo trong kỳ đã chốt mà đã tính vào kỳ sau thì giữ ở kỳ sau.";

    [Theory]
    [InlineData(false, CauCoTat)]
    [InlineData(true, CauCoBat)]
    [InlineData(null, CauCoBat)]
    public async Task TC99_1_2_DinhNghiaTien_nguyen_van_theo_co__doanh_thu_va_dashboard(bool? theoMocGiao, string cau)
    {
        var bo = new BoVanHanh(theoMocGiao);

        string[] baCho =
        [
            ReportingConsts.DinhNghiaTien(theoMocGiao ?? true),
            (await bo.Doc.GetDoanhThuAsync(new DoanhThuInput { TuNgay = HomNay, DenNgay = HomNay })).DinhNghiaTien,
            (await bo.Doc.GetDashboardAsync()).DinhNghiaTien
        ];

        Assert.All(baCho, x => Assert.Equal($"{PhanChung} {cau}", x));
        var coBat = theoMocGiao ?? true;
        Assert.Equal((coBat, !coBat), (baCho[0].Contains("theo ngày giao", StringComparison.Ordinal), baCho[0].Contains("theo ngày tạo đơn", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC99_6_7_co_tat__chot_ky_sach_lech_hoac_chi_co_ban_le__nem_0021__khong_tao_ky(bool coBanLe)
    {
        var bo = new BoVanHanh(theoMocGiao: false);

        if (coBanLe)
        {
            bo.GieoHoaDonChuaTongHop(HomQua);
            await bo.TongHop.ChayKhoangAsync(HomQua);   // sạch lệch: không có cổng thì kỳ này chốt được
        }

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Equal("eCommerce:Reports:0021", loi.Code);
        Assert.Empty(bo.KyChot.TatCa);
        Assert.Empty(bo.Lech.TatCa);
        Assert.DoesNotContain("doi-chieu", bo.Cong.LoiGoi);   // ném trước đối chiếu
    }

    [Fact]
    public async Task TC99_8_9_co_tat__goi_lai_ky_DaChot_tra_AlreadyClosed__mo_lai_duoc__mo_roi_thi_khong_chot_lai_duoc()
    {
        var bo = new BoVanHanh(theoMocGiao: false);
        var ky = new RepPeriodClose(Guid.NewGuid(), HomQua, HomQua, LyDoDu, RepIdempotency.PeriodClose(bo.Tenant.Id, HomQua, HomQua));
        ky.BatDauChot(Guid.NewGuid(), LyDoDu);
        ky.Chot(new string('a', 64), Guid.NewGuid(), Luc);
        bo.KyChot.Them(ky);

        var goiLai = await bo.Admin.ClosePeriodAsync(ChotHomQua);
        Assert.Equal((ky.Id, true, RepPeriodStatus.DaChot), (goiLai.Id, goiLai.AlreadyClosed, goiLai.Status));

        var mo = await bo.Admin.ReopenPeriodAsync(new ReopenPeriodInput { PeriodId = ky.Id, Reason = "Mở lại kỳ khi cờ đang tắt" });
        Assert.Equal(RepPeriodStatus.DaMoLai, mo.Status);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));
        Assert.Equal((ReportingErrorCodes.ChotKyKhiCoMocGiaoTat, RepPeriodStatus.DaMoLai), (loi.Code, ky.Status));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(true)]
    public async Task TC99_10_thieu_cau_hinh_hoac_co_bat__chot_ky_duoc(bool? theoMocGiao)
        => Assert.Equal(RepPeriodStatus.DaChot, (await new BoVanHanh(theoMocGiao).Admin.ClosePeriodAsync(ChotHomQua)).Status);

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // TC-29 (`D-712`) — không chốt được kỳ chưa kết thúc
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    private static ClosePeriodInput ChotToi(DateOnly den) => new() { FromDate = HomQua.AddDays(-1), ToDate = den, Reason = LyDoDu };

    private static RepPeriodClose KyDaChotToiHomNay(BoVanHanh bo)
    {
        var input = ChotToi(HomNay);
        var ky = new RepPeriodClose(
            Guid.NewGuid(), input.FromDate, input.ToDate, LyDoDu, RepIdempotency.PeriodClose(bo.Tenant.Id, input.FromDate, input.ToDate));
        ky.BatDauChot(Guid.NewGuid(), LyDoDu);
        ky.Chot(new string('a', 64), Guid.NewGuid(), Luc);
        bo.KyChot.Them(ky);
        return ky;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task TC29_chot_ky_chua_ket_thuc__nem_0002__0_dong_ky(int soNgaySauHomNay)
    {
        var bo = new BoVanHanh(theoMocGiao: true);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotToi(HomNay.AddDays(soNgaySauHomNay))));

        Assert.Equal(ReportingErrorCodes.KhoangKhongHopLe, loi.Code);
        Assert.Empty(bo.KyChot.TatCa);
    }

    [Fact]
    public async Task TC29_chot_toi_hom_qua__duoc()
        => Assert.Equal(RepPeriodStatus.DaChot, (await new BoVanHanh(theoMocGiao: true).Admin.ClosePeriodAsync(ChotToi(HomQua))).Status);

    /// <summary>00:30 ngày 15/9 giờ VN còn là 14/9 theo UTC: so bằng ngày UTC thì kỳ tới hôm qua (14/9) bị từ chối oan.</summary>
    [Fact]
    public async Task TC29_luc_00h30_gio_VN_chot_toi_hom_qua__duoc()
    {
        var bo = new BoVanHanh(theoMocGiao: true);
        bo.DongHo.Now = new DateTime(2026, 9, 14, 17, 30, 0, DateTimeKind.Utc);

        Assert.Equal(RepPeriodStatus.DaChot, (await bo.Admin.ClosePeriodAsync(ChotToi(HomQua))).Status);
    }

    [Fact]
    public async Task TC29_goi_lai_ky_da_chot_toi_hom_nay__AlreadyClosed()
    {
        var bo = new BoVanHanh(theoMocGiao: true);
        var ky = KyDaChotToiHomNay(bo);

        var dto = await bo.Admin.ClosePeriodAsync(ChotToi(HomNay));

        Assert.Equal((ky.Id, true, RepPeriodStatus.DaChot), (dto.Id, dto.AlreadyClosed, dto.Status));
    }

    [Fact]
    public async Task TC29_co_tat_va_ky_chua_ket_thuc__van_0021()
    {
        var bo = new BoVanHanh(theoMocGiao: false);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotToi(HomNay)));

        Assert.Equal(ReportingErrorCodes.ChotKyKhiCoMocGiaoTat, loi.Code);
        Assert.Empty(bo.KyChot.TatCa);
    }

    [Fact]
    public async Task TC29_mo_lai_ky_chua_ket_thuc_duoc__chot_lai_thi_0002()
    {
        var bo = new BoVanHanh(theoMocGiao: true);
        var ky = KyDaChotToiHomNay(bo);

        var mo = await bo.Admin.ReopenPeriodAsync(new ReopenPeriodInput { PeriodId = ky.Id, Reason = "Mở lại kỳ lỡ chốt khi chưa kết thúc" });
        Assert.Equal(RepPeriodStatus.DaMoLai, mo.Status);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotToi(HomNay)));

        Assert.Equal((ReportingErrorCodes.KhoangKhongHopLe, RepPeriodStatus.DaMoLai), (loi.Code, ky.Status));
    }

    [Fact]
    public async Task TC29_rebuild_va_doi_chieu_toi_hom_nay__van_chay()
    {
        var bo = new BoVanHanh(theoMocGiao: true);

        var rebuild = await bo.Admin.StartRebuildAsync(new StartRebuildInput
        {
            FromDate = HomQua, ToDate = HomNay, Projection = RepProjection.BanHang, Reason = LyDoDu
        });
        var doiChieu = await bo.Admin.RunReconciliationAsync(new RunReconciliationInput
        {
            FromDate = HomQua, ToDate = HomNay, Projection = RepProjection.BanHang
        });

        Assert.Equal((RepRunStatus.Queued, 2), (Assert.Single(bo.LanChay.TatCa, x => x.Id == rebuild.Id).Status, doiChieu.SoNgayDaSo));
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // `REP-002-arch` §4.4 (`D-695`, `D-696`) — khoá → đối chiếu → LƯU → đếm. Đường DB thật: TC-95, TC-96 ở integration.
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    private static readonly ClosePeriodInput ChotHomQua = new() { FromDate = HomQua, ToDate = HomQua, Reason = LyDoDu };

    private static readonly RunReconciliationInput DoiChieuHomNay =
        new() { FromDate = HomNay, ToDate = HomNay, Projection = RepProjection.BanHang };

    /// <summary>Đo `reporting_projection_failed_total` của riêng một bộ.</summary>
    private static MeterListener NgheLech(BoVanHanh bo, List<(long SoDong, string? LyDo, string? Projection)> ghi)
    {
        var nghe = new MeterListener
        {
            InstrumentPublished = (ins, l) =>
            {
                if (ReferenceEquals(ins, bo.Metrics.ReportingProjectionFailed))
                {
                    l.EnableMeasurementEvents(ins);
                }
            }
        };

        nghe.SetMeasurementEventCallback<long>((_, soDong, nhan, _) =>
        {
            var ds = nhan.ToArray().ToDictionary(x => x.Key, x => x.Value?.ToString());
            ghi.Add((soDong, ds[eCommerceMetricTags.Reason], ds[eCommerceMetricTags.Projection]));
        });
        nghe.Start();
        return nghe;
    }

    private sealed class LoiDbGia(string sqlState) : DbException("giả lập")
    {
        public override string? SqlState => sqlState;
    }

    [Fact]
    public async Task D696_chot_ky__dong_lech_mo_da_khop_duoc_dong__DaChot__khoa_ky_chot_truoc_khoa_doi_chieu()
    {
        var bo = new BoVanHanh();
        var dong = bo.GieoLechMo(HomQua, RepMismatchKind.DoanhThu);
        var ghi = new List<(long, string?, string?)>();
        using var nghe = NgheLech(bo, ghi);

        var ky = await bo.Admin.ClosePeriodAsync(ChotHomQua);

        Assert.Equal(RepPeriodStatus.DaChot, ky.Status);
        Assert.Equal((Luc, (Guid?)null), (dong.ResolvedAtUtc!.Value, dong.ResolvedBy));
        Assert.Equal(["chot", "doi-chieu"], bo.Cong.LoiGoi);
        Assert.Equal(1, bo.Uow.SoLanLuu);
        Assert.Equal([(1L, "resolved", "ban-hang")], ghi);
        Assert.Equal([("ban-hang", HomQua, HomQua, 1)], bo.LogDongDong());
    }

    [Fact]
    public async Task D696_chot_ky_bi_0014__khong_bao_metric_hay_log_cho_dong_se_bi_lui()
    {
        var bo = new BoVanHanh();
        bo.GieoLechMo(HomQua.AddDays(-1), RepMismatchKind.DoanhThu);   // đã khớp
        bo.GieoHoaDonChuaTongHop(HomQua);                              // lệch thật
        var ghi = new List<(long SoDong, string? LyDo, string? Projection)>();
        using var nghe = NgheLech(bo, ghi);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(
            new ClosePeriodInput { FromDate = HomQua.AddDays(-1), ToDate = HomQua, Reason = LyDoDu }));

        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
        Assert.DoesNotContain(ghi, x => x.LyDo == "resolved");
        Assert.Equal(3, ghi.Count(x => x.LyDo == "mismatch"));   // bộ đo có chạy
        Assert.Empty(bo.LogDongDong());
    }

    [Fact]
    public async Task D696_doi_chieu__tra_so_dong_da_dong__chi_xin_khoa_doi_chieu__luu_mot_lan()
    {
        var bo = new BoVanHanh();
        bo.GieoHoaDonChuaTongHop(HomNay);
        var conLech = bo.GieoLechMo(HomNay, RepMismatchKind.DoanhThu);
        var suKienTre = bo.GieoLechMo(HomNay, RepMismatchKind.SuKienTre);
        var homQua = bo.GieoLechMo(HomNay.AddDays(-1), RepMismatchKind.SoDong);

        var kq = await bo.Admin.RunReconciliationAsync(new RunReconciliationInput
        {
            FromDate = HomNay.AddDays(-1), ToDate = HomNay, Projection = RepProjection.BanHang
        });

        Assert.Equal((2, 3, 2, 1), (kq.SoNgayDaSo, kq.SoDongLech, kq.SoDongLechMoi, kq.SoDongDaDong));
        Assert.NotNull(homQua.ResolvedAtUtc);
        Assert.Null(conLech.ResolvedAtUtc);
        Assert.Null(suKienTre.ResolvedAtUtc);
        Assert.Equal(["doi-chieu"], bo.Cong.LoiGoi);
        Assert.Equal(1, bo.Uow.SoLanLuu);
        Assert.Equal([("ban-hang", HomNay.AddDays(-1), HomNay, 1)], bo.LogDongDong());
    }

    /// <summary>`TonKho` hôm nay là phép so thật (§4.4): khớp ⇒ đóng, còn lệch ⇒ giữ mở. Bỏ trống `Projection` ⇒ cộng dồn hai phép chiếu.</summary>
    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 1)]
    public async Task D696_doi_chieu_hai_phep_chieu__anh_ton_kho_hom_nay_khop_thi_dong__con_lech_thi_giu(bool conLechTonKho, int soDongDong)
    {
        var bo = new BoVanHanh();

        if (conLechTonKho)
        {
            bo.TonKho.Them(new InventoryItem(Guid.NewGuid(), Guid.NewGuid(), "SKU-2B2"));   // 1 dòng tồn, 0 ảnh
        }

        var banHang = bo.GieoLechMo(HomNay, RepMismatchKind.DoanhThu);
        var tonKho = RepConsistencyCheck.GhiNhan(
            Guid.NewGuid(), HomNay, RepProjection.TonKho, RepMismatchKind.AnhTonKho, $"ton-kho:{HomNay:yyyy-MM-dd}", 1m, 0m, Luc);
        bo.Lech.Them(tonKho);

        var kq = await bo.Admin.RunReconciliationAsync(new RunReconciliationInput { FromDate = HomNay, ToDate = HomNay });

        Assert.Equal((soDongDong, 0), (kq.SoDongDaDong, kq.SoDongLechMoi));
        Assert.NotNull(banHang.ResolvedAtUtc);
        Assert.Equal(conLechTonKho, tonKho.ResolvedAtUtc is null);
        Assert.Equal(
            conLechTonKho ? ["ban-hang"] : new[] { "ban-hang", "ton-kho" },
            bo.LogDongDong().Select(x => x.Item1));
    }

    [Fact]
    public async Task Khoa_doi_chieu_ban__nem_Lock_0001_truoc_khi_ghi_dong_lech_hay_RepRunLog()
    {
        var bo = new BoVanHanh();
        bo.GieoHoaDonChuaTongHop(HomNay);
        bo.Cong.KhiDoiChieu = () => throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa);

        foreach (var goi in new Func<Task>[]
                 {
                     () => bo.Admin.RunReconciliationAsync(DoiChieuHomNay),
                     () => bo.Admin.ClosePeriodAsync(ChotHomQua)
                 })
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(goi);
            Assert.Equal(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa, loi.Code);
        }

        Assert.Equal(0, bo.Lech.SoLanChen + bo.LanChay.SoLanChen + bo.Uow.SoLanLuu);
    }

    [Fact]
    public async Task Luu_doi_chieu_va_23505__ra_Lock_0001__loi_DB_khac_giu_nguyen()
    {
        var bo = new BoVanHanh();
        bo.GieoHoaDonChuaTongHop(HomNay);

        bo.Uow.KhiLuu = () => throw new InvalidOperationException("EF bọc ngoài", new LoiDbGia("23505"));
        var trung = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.RunReconciliationAsync(DoiChieuHomNay));
        Assert.Equal((eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa, "report:pg:doi-chieu"), (trung.Code, trung.Data["khoa"]));

        bo.Uow.KhiLuu = () => throw new InvalidOperationException("EF bọc ngoài", new LoiDbGia("23514"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => bo.Admin.RunReconciliationAsync(DoiChieuHomNay));
    }

    /// <summary>Bỏ qua im lặng (`?.`) là lỗi `D-695` quay lại: lệch vừa thấy không được đếm mà kỳ vẫn chốt.</summary>
    [Fact]
    public async Task Khong_co_UoW__chot_ky_NEM_chu_khong_chot()
    {
        var bo = new BoVanHanh();
        bo.UowManager.Current = null;

        await Assert.ThrowsAnyAsync<Exception>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Equal(["chot", "doi-chieu"], bo.Cong.LoiGoi);   // nổ ở bước lưu, không phải trước đó
        Assert.DoesNotContain(bo.KyChot.TatCa, x => x.Status == RepPeriodStatus.DaChot);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // TC-04 / BR-007 — khoá `report:tong-hop` đang bận ⇒ NÉM KhongGianhDuocKhoa
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task TC04_tong_hop_khi_KHONG_giu_duoc_khoa__nem_KhongGianhDuocKhoa()
    {
        var bo = new BoVanHanh();
        bo.Khoa.ChoGiu = false;

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => bo.TongHop.ChayAsync(null, null, ghiAnhTonKho: false));

        Assert.Equal(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa, loi.Code);
        Assert.Equal(TongHopBaoCaoService.TenKhoaPhanTan, bo.Khoa.KhoaCuoi);
        Assert.Equal("report:tong-hop", bo.Khoa.KhoaCuoi);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // BR-006 — mỗi nguồn có dòng mốc; mốc tiến tới ngày kinh doanh hôm nay
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR006_chay_tong_hop_tao_du_BA_dong_moc_va_moc_doanh_thu_TIEN_toi_hom_nay()
    {
        var bo = new BoVanHanh();

        var ketQua = await bo.TongHop.ChayAsync(null, null, ghiAnhTonKho: false);

        // 📌 `NapMocAsync` bảo đảm MỌI nguồn có dòng mốc (3 dòng) — mốc `null` = chưa từng chạy.
        Assert.Equal(3, bo.Moc.TatCa.Count);

        var banLe = Assert.Single(bo.Moc.TatCa, x => x.Nguon == NguonBaoCao.BanLe);
        var donHang = Assert.Single(bo.Moc.TatCa, x => x.Nguon == NguonBaoCao.DonHang);
        var tonKho = Assert.Single(bo.Moc.TatCa, x => x.Nguon == NguonBaoCao.TonKho);

        Assert.Equal(HomNay, banLe.LastAggregatedDate);
        Assert.Equal(HomNay, donHang.LastAggregatedDate);
        Assert.Null(tonKho.LastAggregatedDate);        // không chụp ảnh tồn kho ⇒ mốc tồn kho KHÔNG tiến
        Assert.False(ketQua.Rong);
        Assert.Equal(0, ketQua.SoDongSuKien);          // nguồn rỗng ⇒ 0 dòng, nhưng lượt VẪN chạy
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // TC-03 / BR-005 / NFR-005 — chạy lại 1.000 lần cùng ngày KHÔNG nhân đôi
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void TC03_chay_lai_1000_lan_cung_ngay__so_dong_va_so_lieu_KHONG_doi()
    {
        var chungTu = new ChungTuBanHangNguon(
            NguonBaoCao.BanLe, Guid.NewGuid(), "HD-1000", HomNay, Luc, null, null, null, 50_000m);

        var ketQua = TongHopDoanhThu.TinhNgay(
            new[] { chungTu },
            new[]
            {
                new DongBanHangNguon(
                    Guid.NewGuid(), chungTu.ChungTuId, "SP-1", null, 2m, 100_000m, 0m, 200_000m, null, 0m)
            });

        var dong = (IReadOnlyList<DongSuKienBanHang>)Array.Empty<DongSuKienBanHang>();
        var tong = (IReadOnlyList<DongTongHopNgay>)Array.Empty<DongTongHopNgay>();

        for (var i = 0; i < 1_000; i++)
        {
            dong = TongHopDoanhThu.GopTheoNgay(dong, ketQua.Dong);
            tong = TongHopDoanhThu.GopTongHopTheoNgay(tong, ketQua.TongHop);
        }

        Assert.Equal(ketQua.Dong.Count, dong.Count);
        Assert.Equal(ketQua.TongHop.Count, tong.Count);
        Assert.Equal(150_000m, tong.Sum(x => x.DoanhThu));   // 200.000 − 50.000
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // P1 REV vòng 2 — CỔNG `0011` Ở **ĐƯỜNG GHI** (`TongHopBaoCaoService`), không chỉ fail-sớm ở app service
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    private static RepPeriodClose TaoKyDaChot(DateOnly from, DateOnly to)
    {
        var ky = new RepPeriodClose(Guid.NewGuid(), from, to, "Lý do đóng kỳ đủ dài", "ky-" + Guid.NewGuid());
        ky.BatDauChot(Guid.NewGuid(), "Lý do đóng kỳ đủ dài");
        ky.Chot(new string('a', 64), Guid.NewGuid(), Luc);
        return ky;
    }

    [Fact]
    public async Task BR011_ChayKhoangAsync_ngay_nam_trong_ky_DaChot__nem_0011_va_KHONG_ghi_gi()
    {
        var bo = new BoVanHanh();
        bo.KyChot.Them(TaoKyDaChot(HomNay, HomNay));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.TongHop.ChayKhoangAsync(HomNay));

        Assert.Equal(ReportingErrorCodes.KyDaChot, loi.Code);

        // 🚨 Bất biến tài chính: cổng kiểm TRƯỚC `DELETE` ⇒ 0 lời gọi xoá, 0 dòng bị xoá/ghi.
        Assert.Equal(0, bo.Fact.SoLanGoiXoa);
        Assert.Equal(0, bo.Agg.SoLanGoiXoa);
        Assert.Equal(0, bo.Fact.SoLanXoa);
        Assert.Equal(0, bo.Agg.SoLanXoa);
        Assert.Equal(0, bo.Fact.SoLanChen);
        Assert.Equal(0, bo.Agg.SoLanChen);
    }

    [Fact]
    public async Task BR011_ChayAsync_gap_ngay_trong_ky_DaChot__nem_0011()
    {
        var bo = new BoVanHanh();
        bo.KyChot.Them(TaoKyDaChot(HomNay, HomNay));   // kỳ chốt phủ hôm nay = ngày cuối của khoảng

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => bo.TongHop.ChayAsync(null, null, ghiAnhTonKho: false));

        Assert.Equal(ReportingErrorCodes.KyDaChot, loi.Code);
    }

    [Fact]
    public async Task BR011_ky_DaChot_KHONG_phu_ngay__ChayKhoangAsync_chay_duoc()
    {
        var bo = new BoVanHanh();
        bo.KyChot.Them(TaoKyDaChot(HomNay.AddDays(-40), HomNay.AddDays(-30)));   // không phủ hôm nay
        bo.GieoHoaDonChuaTongHop(HomNay);

        var soDong = await bo.TongHop.ChayKhoangAsync(HomNay);

        // 📌 Vẫn chạy lượt thay thế: xoá fact + agg của ô `BanLe` (2 lời gọi) rồi chèn. Ô `DonHang` trống như bản đang lưu ⇒ không đụng.
        Assert.Equal(1, soDong);
        Assert.Equal((1, 1), (bo.Fact.SoLanGoiXoa, bo.Agg.SoLanGoiXoa));
        Assert.Equal((1, 1), (bo.Fact.SoLanChen, bo.Agg.SoLanChen));
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // `REP-002-arch` §4.3 — thứ tự khoá của cổng kỳ chốt (khoá thật: `ReportingCongKyChotHostTests`)
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task Duong_ghi_xin_khoa_ky_chot_roi_moi_xin_khoa_ghi_DonHang__anh_ton_kho_chi_xin_khoa_ky_chot()
    {
        var bo = new BoVanHanh();

        await bo.TongHop.ChayAsync(null, null, ghiAnhTonKho: true);
        Assert.Equal(["ghi", "ghi-don-hang"], bo.Cong.LoiGoi);

        bo.Cong.LoiGoi.Clear();
        await bo.TongHop.ChayKhoangAsync(HomNay, ghiAnhTonKho: true);
        Assert.Equal(["ghi", "ghi-don-hang"], bo.Cong.LoiGoi);

        bo.Cong.LoiGoi.Clear();
        await bo.TongHop.ChupTonKhoAsync(HomNay);
        Assert.Equal(["ghi"], bo.Cong.LoiGoi);
    }

    [Fact]
    public async Task ChayAsync_doc_moc_SAU_khi_co_khoa_ghi_DonHang__thay_moc_cua_luot_vua_commit()
    {
        var bo = new BoVanHanh();

        // Lượt kia commit mốc đúng lúc lượt này còn chờ khoá: đọc mốc trước khoá thì khoảng tính từ bản cũ (chưa có mốc).
        bo.Cong.KhiGhiDonHang = () =>
        {
            foreach (var nguon in new[] { NguonBaoCao.BanLe, NguonBaoCao.DonHang })
            {
                var moc = new RptWatermark(Guid.NewGuid(), nguon);
                moc.GhiNhan(HomNay.AddDays(-3), Luc, 0);
                bo.Moc.Them(moc);
            }
        };

        var ketQua = await bo.TongHop.ChayAsync(null, null, ghiAnhTonKho: false);

        Assert.Equal((HomNay.AddDays(-3), HomNay), (ketQua.TuNgay, ketQua.DenNgay));   // gồm ngày của mốc (D-711)
    }

    [Fact]
    public async Task Khoa_ky_chot_ban__duong_ghi_nem_Lock_0001_va_KHONG_xoa_KHONG_chen()
    {
        var bo = new BoVanHanh();
        bo.Cong.KhiGhi = () => throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa);

        foreach (var ghi in new Func<Task>[]
                 {
                     () => bo.TongHop.ChayAsync(null, null, ghiAnhTonKho: true),
                     () => bo.TongHop.ChayKhoangAsync(HomNay),
                     () => bo.TongHop.ChupTonKhoAsync(HomNay)
                 })
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(ghi);
            Assert.Equal(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa, loi.Code);
        }

        Assert.Equal(0, bo.Fact.SoLanGoiXoa + bo.Agg.SoLanGoiXoa + bo.AnhTonKho.SoLanGoiXoa);
        Assert.Equal(0, bo.Moc.SoLanChen + bo.DimNgay.SoLanChen);
    }

    [Fact]
    public async Task BR011_ChupTonKhoAsync_ngay_nam_trong_ky_DaChot__nem_0011_va_KHONG_xoa_anh()
    {
        var bo = new BoVanHanh();
        bo.KyChot.Them(TaoKyDaChot(HomNay, HomNay));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.TongHop.ChupTonKhoAsync(HomNay));

        Assert.Equal(ReportingErrorCodes.KyDaChot, loi.Code);
        Assert.Equal(0, bo.AnhTonKho.SoLanGoiXoa);
    }

    [Fact]
    public async Task ClosePeriod_doc_ky_SAU_khi_co_khoa__luot_khac_vua_chot_xong_thi_tra_AlreadyClosed()
    {
        var bo = new BoVanHanh();
        var input = ChotHomQua;

        // Lượt kia commit đúng lúc lượt này còn chờ khoá.
        var kyKia = new RepPeriodClose(Guid.NewGuid(), HomQua, HomQua, LyDoDu, RepIdempotency.PeriodClose(null, HomQua, HomQua));
        kyKia.BatDauChot(null, LyDoDu);
        kyKia.Chot(new string('b', 64), Guid.NewGuid(), Luc);
        bo.Cong.KhiChot = () => bo.KyChot.Them(kyKia);

        var dto = await bo.Admin.ClosePeriodAsync(input);

        Assert.Equal(["chot"], bo.Cong.LoiGoi);
        Assert.True(dto.AlreadyClosed);
        Assert.Equal(kyKia.Id, dto.Id);
        Assert.Equal(0, bo.KyChot.SoLanChen);
    }

    [Fact]
    public async Task ReopenPeriod_doc_ky_SAU_khi_co_khoa__luot_khac_vua_mo_xong_thi_nem_0015()
    {
        var bo = new BoVanHanh();
        var cu = TaoKyDaChot(HomNay, HomNay);
        bo.KyChot.Them(cu);

        var moi = new RepPeriodClose(cu.Id, HomNay, HomNay, LyDoDu, cu.IdempotencyKey);
        moi.BatDauChot(null, LyDoDu);
        moi.Chot(new string('a', 64), Guid.NewGuid(), Luc);
        moi.MoLai(Guid.NewGuid(), "Lượt khác đã mở lại kỳ này", Luc);
        bo.Cong.KhiChot = () => bo.KyChot.Them(moi);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ReopenPeriodAsync(
            new ReopenPeriodInput { PeriodId = cu.Id, Reason = "Lý do mở lại đủ hai mươi ký tự" }));

        Assert.Equal(ReportingErrorCodes.ChuyenTrangThaiKhongHopLe, loi.Code);
        Assert.Equal("Lượt khác đã mở lại kỳ này", Assert.Single(bo.KyChot.TatCa).ReopenReason);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // P2 #1 REV vòng 2 — đã có lượt `Rebuild` Queued cùng projection, khoảng/lý do KHÁC ⇒ AlreadyRequested
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR005_StartRebuild_khi_da_co_luot_Queued_cung_projection__AlreadyRequested_khong_chen()
    {
        var bo = new BoVanHanh();

        var dangChay = new RepRunLog(
            Guid.NewGuid(), RepRunLog.TenJob.Rebuild, RepProjection.BanHang,
            HomNay.AddDays(-5), HomNay.AddDays(-3), 3, "Lý do rebuild đủ dài", null, "idem-dang-chay");

        bo.LanChay.Them(dangChay);
        Assert.Equal(RepRunStatus.Queued, dangChay.Status);

        var dto = await bo.Admin.StartRebuildAsync(new StartRebuildInput
        {
            FromDate = HomNay.AddDays(-2), ToDate = HomNay, Projection = RepProjection.BanHang,
            Reason = "Lý do KHÁC đủ dài"
        });

        // 🚨 Trước `UX_RepRunLogs_..._DangChay`: nếu cứ chèn thì `23505` nổi thành 500. Phải trả lượt đang chạy.
        Assert.True(dto.AlreadyRequested);
        Assert.Equal(dangChay.Id, dto.Id);
        Assert.Equal(0, bo.LanChay.SoLanChen);
        Assert.Single(bo.LanChay.TatCa);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // P2 #2 REV vòng 2 — đối chiếu `TonKho` phát ĐÚNG `MismatchKind.AnhTonKho` (3) khi số ảnh lệch
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR012_doi_chieu_TonKho_lech_so_anh__phat_MismatchKind_AnhTonKho()
    {
        var bo = new BoVanHanh();

        // Nguồn: 1 dòng tồn kho. Read-model: 0 ảnh của hôm nay ⇒ lệch 1.
        bo.TonKho.Them(new InventoryItem(Guid.NewGuid(), Guid.NewGuid(), "SKU-ANH"));

        var ketQua = await bo.Admin.RunReconciliationAsync(new RunReconciliationInput
        {
            FromDate = HomNay, ToDate = HomNay, Projection = RepProjection.TonKho
        });

        Assert.Equal(1, ketQua.SoDongLechMoi);

        var lech = Assert.Single(bo.Lech.TatCa);
        Assert.Equal(RepMismatchKind.AnhTonKho, lech.MismatchKind);
        Assert.Equal(HomNay, lech.FactDate);
        Assert.Equal(RepProjection.TonKho, lech.Projection);
        Assert.Equal(1m, lech.ExpectedValue);
        Assert.Equal(0m, lech.ActualValue);
        Assert.Equal(-1m, lech.Delta);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // `REP-003` lát 2 — R3, R5, R6 (`rep-003` §3) + công tắc (`REP-003-arch` §10)
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    private sealed class BoGhiPhepChieu(RepProjection phepChieu) : IBoGhiO
    {
        public RepProjection Projection => phepChieu;

        public Task<long> GhiNgayAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid runId, CancellationToken ct)
            => Task.FromResult(0L);
    }

    private static readonly RepProjection[] BaPhepChieuMoi =
        [RepProjection.TonKhoNgay, RepProjection.VongQuay, RepProjection.HieuSuatKenh];

    private static StartRebuildInput Rebuild(RepProjection p, DateOnly tu, DateOnly den)
        => new() { FromDate = tu, ToDate = den, Projection = p, Reason = LyDoDu };

    /// <summary>TC-46 (vi) phần `WindowsTotal`: số cửa sổ = số NGÀY, ngày quá khứ không bị `0013`.</summary>
    [Theory]
    [InlineData(RepProjection.TonKhoNgay)]
    [InlineData(RepProjection.VongQuay)]
    [InlineData(RepProjection.HieuSuatKenh)]
    public async Task REP003_R6_rebuild_ba_ngay_qua_khu__ba_cua_so(RepProjection p)
    {
        var bo = new BoVanHanh(coBoGhi: BaPhepChieuMoi);

        await bo.Admin.StartRebuildAsync(Rebuild(p, HomNay.AddDays(-3), HomQua));

        var run = Assert.Single(bo.LanChay.TatCa);
        Assert.Equal((p, RepRunStatus.Queued, 3), (run.Projection, run.Status, run.WindowsTotal));
    }

    /// <summary>TC-46 (vii), TC-20: ngày chưa hết thì chưa có số cuối ngày.</summary>
    [Theory]
    [InlineData(RepProjection.TonKhoNgay, 0)]
    [InlineData(RepProjection.TonKhoNgay, 1)]
    [InlineData(RepProjection.VongQuay, 0)]
    [InlineData(RepProjection.VongQuay, 1)]
    public async Task REP003_R5_rebuild_toi_hom_nay_hoac_tuong_lai__0002_va_khong_chen(RepProjection p, int sauHomNay)
    {
        var bo = new BoVanHanh(coBoGhi: BaPhepChieuMoi);

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => bo.Admin.StartRebuildAsync(Rebuild(p, HomQua, HomNay.AddDays(sauHomNay))));

        Assert.Equal(ReportingErrorCodes.KhoangKhongHopLe, loi.Code);
        Assert.Empty(bo.LanChay.TatCa);
    }

    [Theory]
    [InlineData(RepProjection.HieuSuatKenh)]
    [InlineData(RepProjection.BanHang)]
    public async Task REP003_R5_HieuSuatKenh_va_BanHang_rebuild_duoc_hom_nay(RepProjection p)
    {
        var bo = new BoVanHanh(coBoGhi: BaPhepChieuMoi);

        await bo.Admin.StartRebuildAsync(Rebuild(p, HomQua, HomNay));

        Assert.Equal(2, Assert.Single(bo.LanChay.TatCa).WindowsTotal);
    }

    /// <summary>TC-20: khoảng đảo và khoảng 400 ngày giữ nguyên mã với cả ba phép chiếu mới.</summary>
    [Theory]
    [InlineData(RepProjection.TonKhoNgay, -1, -2, "eCommerce:Reports:0002")]
    [InlineData(RepProjection.VongQuay, -1, -2, "eCommerce:Reports:0002")]
    [InlineData(RepProjection.HieuSuatKenh, -1, -2, "eCommerce:Reports:0002")]
    [InlineData(RepProjection.TonKhoNgay, -400, -1, "eCommerce:Reports:0003")]
    [InlineData(RepProjection.VongQuay, -400, -1, "eCommerce:Reports:0003")]
    [InlineData(RepProjection.HieuSuatKenh, -400, -1, "eCommerce:Reports:0003")]
    public async Task REP003_TC20_khoang_sai_va_qua_dai(RepProjection p, int tu, int den, string ma)
    {
        var bo = new BoVanHanh(coBoGhi: BaPhepChieuMoi);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.StartRebuildAsync(
            Rebuild(p, HomNay.AddDays(tu), HomNay.AddDays(den))));

        Assert.Equal(ma, loi.Code);
        Assert.Empty(bo.LanChay.TatCa);
    }

    /// <summary>Công tắc tắt ⇒ `0013`; chưa có bộ ghi ⇒ `0013`. Cả hai không xếp hàng lượt nào.</summary>
    [Theory]
    [InlineData(RepProjection.TonKhoNgay, false, true)]
    [InlineData(RepProjection.VongQuay, false, true)]
    [InlineData(RepProjection.HieuSuatKenh, false, true)]
    [InlineData(RepProjection.TonKhoNgay, true, false)]
    [InlineData(RepProjection.VongQuay, true, false)]
    [InlineData(RepProjection.HieuSuatKenh, true, false)]
    public async Task REP003_cong_tac_tat_hoac_chua_co_bo_ghi__rebuild_0013_va_khong_chen(
        RepProjection p, bool congTac, bool coBoGhi)
    {
        // Ca "chưa có bộ ghi" vẫn đăng ký bộ ghi của phép chiếu KHÁC: phải so đúng phép chiếu.
        var bo = new BoVanHanh(congTacRep003: congTac, coBoGhi: coBoGhi ? BaPhepChieuMoi : [RepProjection.BanHang]);

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => bo.Admin.StartRebuildAsync(Rebuild(p, HomNay.AddDays(-3), HomQua)));

        Assert.Equal(ReportingErrorCodes.KhongHoTroRebuild, loi.Code);
        Assert.Empty(bo.LanChay.TatCa);
    }

    [Fact]
    public async Task REP003_cong_tac_tat_khong_chi_phoi_REP002()
    {
        var bo = new BoVanHanh(congTacRep003: false);

        await bo.Admin.StartRebuildAsync(Rebuild(RepProjection.BanHang, HomNay.AddDays(-2), HomNay));

        Assert.Equal(3, Assert.Single(bo.LanChay.TatCa).WindowsTotal);
    }

    private static RepRunLog LuotDoDang(BoVanHanh bo)
    {
        var run = new RepRunLog(
            Guid.NewGuid(), RepRunLog.TenJob.Rebuild, RepProjection.TonKhoNgay, HomNay.AddDays(-3), HomQua, 3,
            "Lý do rebuild đủ dài", null, "idem-resume-rep003");
        run.BatDau(Luc, "may");
        run.GhiCuaSo(HomNay.AddDays(-3), 1);
        run.MotPhan("Loi");
        bo.LanChay.Them(run);
        return run;
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task REP003_cong_tac_tat_hoac_chua_co_bo_ghi__resume_0013_va_dong_khong_doi(bool congTac, bool coBoGhi)
    {
        var bo = new BoVanHanh(congTacRep003: congTac, coBoGhi: coBoGhi ? BaPhepChieuMoi : [RepProjection.BanHang]);
        var run = LuotDoDang(bo);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ResumeRebuildAsync(run.Id));

        Assert.Equal(ReportingErrorCodes.KhongHoTroRebuild, loi.Code);
        Assert.Equal(RepRunStatus.PartiallySucceeded, run.Status);
    }

    /// <summary>Đối chứng của ca trên: bật công tắc và có bộ ghi thì cùng lượt đó được xếp hàng lại.</summary>
    [Fact]
    public async Task REP003_cong_tac_bat_va_co_bo_ghi__resume_ve_Queued()
    {
        var bo = new BoVanHanh(coBoGhi: BaPhepChieuMoi);
        var run = LuotDoDang(bo);

        await bo.Admin.ResumeRebuildAsync(run.Id);

        Assert.Equal(RepRunStatus.Queued, run.Status);
    }

    /// <summary>
    /// R3: thiếu bộ so thì NÉM, không trả "0 lệch". Các ca của bộ so nằm ở `RepVanHanhAppServiceTests.DoiChieuTonNgay.cs`
    /// và `Rep003VongQuayBoSoTests.cs`.
    /// </summary>
    [Theory]
    [InlineData(RepProjection.TonKhoNgay)]
    [InlineData(RepProjection.VongQuay)]
    [InlineData(RepProjection.HieuSuatKenh)]
    public async Task REP003_R3_doi_chieu_phep_chieu_chua_co_bo_so__NEM_khong_bao_0_lech(RepProjection p)
    {
        // Cả năm phép chiếu nay đã có bộ so: "chưa có" dựng bằng cách không đăng ký đúng bộ của phép chiếu đang thử.
        var bo = new BoVanHanh(khongBoSo: p);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.RunReconciliationAsync(
            new RunReconciliationInput { FromDate = HomQua, ToDate = HomQua, Projection = p }));

        Assert.Equal(ReportingErrorCodes.NguonKhongHopLe, loi.Code);
        Assert.Empty(bo.Lech.TatCa);
        Assert.DoesNotContain(bo.LanChay.TatCa, x => x.Status == RepRunStatus.Succeeded);
    }

    [Fact]
    public async Task REP003_doi_chieu_phep_chieu_la__0001_khong_phai_loi_he_thong()
    {
        var bo = new BoVanHanh();

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.RunReconciliationAsync(
            new RunReconciliationInput { FromDate = HomQua, ToDate = HomQua, Projection = (RepProjection)99 }));

        Assert.Equal(ReportingErrorCodes.NguonKhongHopLe, loi.Code);
        Assert.Empty(bo.LanChay.TatCa);
    }
}

