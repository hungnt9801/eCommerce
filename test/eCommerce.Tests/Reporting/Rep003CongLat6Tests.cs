using System.Reflection;
using System.Runtime.CompilerServices;
using eCommerce.Catalog;
using eCommerce.ChannelHub.Channels;
using eCommerce.ChannelHub.Directory;
using eCommerce.Orders;
using eCommerce.Reporting;
using eCommerce.Sales.Reporting;
using eCommerce.Tax;
using eCommerce.Tax.Classifications;
using eCommerce.Tax.RateSchedules;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.Application.Services;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Linq;

namespace eCommerce.Tests.Reporting;

/// <summary>`REP-003-arch` §6.1, §6.3, lát 6 — ba cổng: khuôn, đầu vào sai, luật "dòng đầu", thuế.</summary>
public class Rep003CongLat6Tests
{
    private static readonly DateTime Tu = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Den = Tu.AddDays(1);
    private static readonly IAsyncQueryableExecuter Exec = new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());

    [Theory]
    [InlineData(typeof(OrderReportReader), typeof(IOrderReportReader), "OrderReportReader")]
    [InlineData(typeof(ChannelHubChannelDirectory), typeof(IChannelDirectory), "ChannelDirectory")]
    [InlineData(typeof(UnclassifiedTaxSkuLookup), typeof(IUnclassifiedTaxSkuLookup), "UnclassifiedTaxSkuLookup")]
    public void Cong_khong_phai_app_service__khong_Authorize__ten_ket_thuc_bang_ten_interface(Type lop, Type cong, string hau)
    {
        Assert.True(cong.IsAssignableFrom(lop));
        Assert.True(typeof(ITransientDependency).IsAssignableFrom(lop));
        Assert.False(typeof(IApplicationService).IsAssignableFrom(lop));
        Assert.False(typeof(Volo.Abp.IRemoteService).IsAssignableFrom(lop));
        Assert.Empty(lop.GetCustomAttributes<AuthorizeAttribute>(inherit: true));
        Assert.Equal("I" + hau, cong.Name);
        Assert.EndsWith(hau, lop.Name, StringComparison.Ordinal);
    }

    [Fact]
    public void Danh_muc_shop_khong_lo_token_hay_trang_thai_ket_noi()
        => Assert.Equal(
            ["ChannelCode", "Id", "ShopName"],
            typeof(ChannelShopInfoDto).GetProperties().Select(x => x.Name).Order(StringComparer.Ordinal));

    // Mọi repository trống (null): đụng tới truy vấn là NullReferenceException, không phải ArgumentException.
    private static OrderReportReader KhongCoDb()
        => new(null!, null!, null!, null!, null!, null!, NullLogger<OrderReportReader>.Instance);

    public static TheoryData<string, Func<OrderReportReader, Task>> DauVaoSai()
    {
        var local = DateTime.SpecifyKind(Tu, DateTimeKind.Local);
        var trung = Guid.NewGuid();
        GetOrderCountEventsInput G(DateTime? tu = null, DateTime? den = null, int size = 5000, DateTime? sau = null, Guid? don = null, OrderCountKind? loai = null)
            => new() { FromUtc = tu ?? Tu, ToUtc = den ?? Den, PageSize = size, AfterRecordedAtUtc = sau, AfterOrderId = don, AfterKind = loai };

        return new()
        {
            { "ids null", r => r.GetByIdsAsync(null!) },
            { "ids rỗng", r => r.GetByIdsAsync([]) },
            { "1001 ids", r => r.GetByIdsAsync([.. Enumerable.Range(0, 1001).Select(_ => Guid.NewGuid())]) },
            { "ids trùng", r => r.GetByIdsAsync([trung, trung]) },
            { "input null", r => r.GetCountEventsAsync(null!) },
            { "From Local", r => r.GetCountEventsAsync(G(tu: local)) },
            { "From = To", r => r.GetCountEventsAsync(G(den: Tu)) },
            { "PageSize 0", r => r.GetCountEventsAsync(G(size: 0)) },
            { "PageSize 5001", r => r.GetCountEventsAsync(G(size: 5001)) },
            { "chỉ mốc", r => r.GetCountEventsAsync(G(sau: Tu)) },
            { "thiếu loại", r => r.GetCountEventsAsync(G(sau: Tu, don: trung)) },
            { "thiếu đơn", r => r.GetCountEventsAsync(G(sau: Tu, loai: OrderCountKind.Created)) },
            { "mốc con trỏ Local", r => r.GetCountEventsAsync(G(sau: local, don: trung, loai: OrderCountKind.Created)) },
            { "loại lạ", r => r.GetCountEventsAsync(G(sau: Tu, don: trung, loai: (OrderCountKind)9)) },
            { "refunds Local", r => r.GetRefundsAsync(local, Den) },
            { "refunds ngược", r => r.GetRefundsAsync(Den, Tu) },
            { "đối soát Unspecified", r => r.GetReconciliationChangedOrderIdsAsync(Tu, DateTime.SpecifyKind(Den, DateTimeKind.Unspecified)) },
            { "đối soát rỗng", r => r.GetReconciliationChangedOrderIdsAsync(Tu, Tu) },
            { "thiếu lịch sử Local", r => r.CountEndedWithoutHistoryAsync(local, Den) },
            { "thiếu lịch sử ngược", r => r.CountEndedWithoutHistoryAsync(Den, Tu) },
        };
    }

    [Theory]
    [MemberData(nameof(DauVaoSai))]
    public async Task Dau_vao_sai_NEM_ArgumentException_truoc_moi_truy_van(string ca, Func<OrderReportReader, Task> goi)
    {
        var ex = await Record.ExceptionAsync(() => goi(KhongCoDb()));
        Assert.True(ex is ArgumentException, $"{ca}: {ex?.GetType().Name ?? "không ném"}");
    }

    private sealed class Bo
    {
        public RepoBaoCaoGia<Order> Don { get; } = new();
        public RepoBaoCaoGia<OrderStatusHistory> LichSu { get; } = new();

        public OrderReportReader Cong => new(Don, LichSu, new RepoBaoCaoGia<OrderReturn>(), new RepoBaoCaoGia<OrderReturnHistory>(),
            new RepoBaoCaoGia<OrderRefund>(), Exec, NullLogger<OrderReportReader>.Instance);

        public Order TaoDon(DateTime luc)
        {
            var don = new Order(Guid.NewGuid(), "R6-" + Guid.NewGuid().ToString("N")[..10], "web");
            DatLucTao(don, luc);
            Don.Them(don);
            return don;
        }

        public void Ghi(Order don, OrderAxis truc, int den, DateTime ghiLuc, DateTime xayRa, Guid? id = null)
        {
            var d = new OrderStatusHistory(id ?? Guid.NewGuid(), don.Id, truc.ToString(), 0, den, StatusActorType.SystemJob, null, "X", null, 1, xayRa);
            DatLucTao(d, ghiLuc);
            LichSu.Them(d);
        }

        private static void DatLucTao<T>(T x, DateTime luc) => typeof(T).GetProperty("CreationTime")!.SetValue(x, luc);
    }

    private static async Task<List<OrderCountEventDto>> SuKienAsync(OrderReportReader cong, DateTime tu, DateTime den, int trang = 5000)
    {
        var ds = new List<OrderCountEventDto>();
        OrderCountEventDto? cuoi = null;
        while (true)
        {
            var p = await cong.GetCountEventsAsync(new GetOrderCountEventsInput
            {
                FromUtc = tu, ToUtc = den, PageSize = trang,
                AfterRecordedAtUtc = cuoi?.RecordedAtUtc, AfterOrderId = cuoi?.OrderId, AfterKind = cuoi?.Kind,
            });
            ds.AddRange(p.Items);
            if (!p.HasMore)
            {
                return ds;
            }

            cuoi = p.Items[^1];
            Assert.True(ds.Count < 100, "con trỏ không tiến");
        }
    }

    [Theory]
    [InlineData(OrderCountKind.Cancelled, OrderAxis.Closure, 5, OrderAxis.Fulfillment, 14)]
    [InlineData(OrderCountKind.Returned, OrderAxis.Fulfillment, 8, OrderAxis.Closure, 4)]
    public async Task Dong_thu_hai_mang_gio_som_hon_KHONG_doi_dong_dau(
        OrderCountKind loai, OrderAxis truc1, int den1, OrderAxis truc2, int den2)
    {
        var bo = new Bo();
        var don = bo.TaoDon(Tu.AddDays(-30));
        var dau = Tu.AddHours(5);
        bo.Ghi(don, truc1, den1, ghiLuc: dau, xayRa: dau);
        // Ghi SAU (CreationTime lớn hơn) nhưng giờ nghiệp vụ sớm hơn, rơi vào ngày trước.
        bo.Ghi(don, truc2, den2, ghiLuc: dau.AddDays(2), xayRa: Tu.AddHours(-20));

        var su = Assert.Single(await SuKienAsync(bo.Cong, Tu.AddDays(-3), Tu.AddDays(5)));
        Assert.Equal((loai, dau, dau), (su.Kind, su.OccurredAtUtc, su.RecordedAtUtc));
        // Cửa sổ chỉ chạm dòng thứ hai: không được trả nó như một sự kiện mới.
        Assert.Empty(await SuKienAsync(bo.Cong, Tu.AddDays(-1), Tu));
        Assert.Empty(await SuKienAsync(bo.Cong, Tu.AddDays(2), Tu.AddDays(3)));
    }

    [Fact]
    public async Task Cung_CreationTime_thi_dong_co_Id_nho_hon_la_dong_dau()
    {
        var bo = new Bo();
        var don = bo.TaoDon(Tu.AddDays(-30));
        var nho = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var lon = Guid.Parse("f0000000-0000-0000-0000-000000000001");
        bo.Ghi(don, OrderAxis.Fulfillment, 14, Tu.AddHours(1), Tu.AddHours(3), lon);
        bo.Ghi(don, OrderAxis.Closure, 5, Tu.AddHours(1), Tu.AddHours(2), nho);

        var su = Assert.Single(await SuKienAsync(bo.Cong, Tu, Den));
        Assert.Equal(Tu.AddHours(2), su.OccurredAtUtc);
    }

    [Fact]
    public async Task Cua_so_nhan_theo_moc_he_thong_HOAC_moc_goc__nua_khoang()
    {
        var bo = new Bo();
        var theoGhi = bo.TaoDon(Tu.AddDays(-30));
        bo.Ghi(theoGhi, OrderAxis.Closure, 5, ghiLuc: Tu, xayRa: Tu.AddDays(-5));
        var theoXayRa = bo.TaoDon(Tu.AddDays(-30));
        bo.Ghi(theoXayRa, OrderAxis.Closure, 5, ghiLuc: Den.AddDays(5), xayRa: Tu);
        var ngoai = bo.TaoDon(Tu.AddDays(-30));
        bo.Ghi(ngoai, OrderAxis.Closure, 5, ghiLuc: Den, xayRa: Den);
        var taoTrongKy = bo.TaoDon(Tu);
        bo.TaoDon(Den); // biên phải không gồm

        var kq = await SuKienAsync(bo.Cong, Tu, Den);

        Assert.Equal(
            new[] { (theoGhi.Id, OrderCountKind.Cancelled), (theoXayRa.Id, OrderCountKind.Cancelled), (taoTrongKy.Id, OrderCountKind.Created) }.Order(),
            kq.Select(x => (x.OrderId, x.Kind)).Order());
    }

    [Fact]
    public async Task Trang_keyset_nhieu_loai_cung_moc__khong_sot_khong_lap()
    {
        var bo = new Bo();
        var luc = Tu.AddHours(1);
        foreach (var _ in Enumerable.Range(0, 3))
        {
            var don = bo.TaoDon(luc);
            bo.Ghi(don, OrderAxis.Closure, 5, luc, luc);
            bo.Ghi(don, OrderAxis.Fulfillment, 8, luc, luc);
        }

        var motTrang = await SuKienAsync(bo.Cong, Tu, Den);
        Assert.Equal(9, motTrang.Count);

        foreach (var co in new[] { 1, 2, 4 })
        {
            var nhieuTrang = await SuKienAsync(bo.Cong, Tu, Den, co);
            Assert.Equal(motTrang.Select(x => (x.OrderId, x.Kind)), nhieuTrang.Select(x => (x.OrderId, x.Kind)));
        }
    }

    [Fact]
    public async Task Don_ket_thuc_khong_co_dong_lich_su__dem_moi_don_mot_lan()
    {
        var bo = new Bo();
        var nguoi = Guid.NewGuid();

        var coDong = bo.TaoDon(Tu.AddHours(1));
        coDong.HuyDon(StatusActorType.Staff, nguoi, "X");
        bo.Ghi(coDong, OrderAxis.Closure, 5, Tu.AddHours(2), Tu.AddHours(2));

        var thieu = bo.TaoDon(Tu.AddHours(1));
        thieu.HuyDon(StatusActorType.Staff, nguoi, "X");

        // Có dòng HOÀN nhưng đơn đang huỷ: vẫn là thiếu dòng huỷ.
        var saiLoai = bo.TaoDon(Tu.AddHours(1));
        saiLoai.HuyDonNhanh(FulfillmentStatus.CustomerCancelled, StatusActorType.Staff, nguoi, "X");
        bo.Ghi(saiLoai, OrderAxis.Fulfillment, 8, Tu.AddHours(2), Tu.AddHours(2));

        var ngoaiKy = bo.TaoDon(Den);
        ngoaiKy.HuyDon(StatusActorType.Staff, nguoi, "X");
        bo.TaoDon(Tu.AddHours(1)); // đang sống

        Assert.Equal(2, await bo.Cong.CountEndedWithoutHistoryAsync(Tu, Den));
    }

    [Fact]
    public async Task Bien_hop_le_duoc_nhan__1_va_1000_id__trang_1_va_5000__1000_shop()
    {
        var cong = new Bo().Cong;
        Assert.Empty(await cong.GetByIdsAsync([Guid.NewGuid()]));
        Assert.Empty(await cong.GetByIdsAsync([.. Enumerable.Range(0, 1000).Select(_ => Guid.NewGuid())]));
        foreach (var trang in new[] { 1, 5000 })
        {
            Assert.Empty((await cong.GetCountEventsAsync(new GetOrderCountEventsInput { FromUtc = Tu, ToUtc = Den, PageSize = trang })).Items);
        }

        var shop = new ChannelHubChannelDirectory(new RepoBaoCaoGia<Channel>(), new RepoBaoCaoGia<ChannelShop>(), Exec);
        Assert.Empty(await shop.GetShopsAsync([.. Enumerable.Range(0, 1000).Select(_ => Guid.NewGuid())]));
    }

    /// <summary>Con trỏ qua NHIỀU mốc khác nhau (ca cùng mốc không đi vào nhánh "sau mốc"); trang vừa khít thì không còn trang sau.</summary>
    [Fact]
    public async Task Trang_keyset_nhieu_moc__va_HasMore_o_trang_vua_khit()
    {
        var bo = new Bo();
        foreach (var i in Enumerable.Range(0, 3))
        {
            var don = bo.TaoDon(Tu.AddHours(1 + i));
            bo.Ghi(don, OrderAxis.Closure, 5, Tu.AddHours(10 - i), Tu.AddHours(10 - i));
            bo.Ghi(don, OrderAxis.Fulfillment, 8, Tu.AddHours(12 + i), Tu.AddHours(12 + i));
        }

        var motTrang = await SuKienAsync(bo.Cong, Tu, Den);
        Assert.Equal(9, motTrang.Count);
        Assert.Equal(motTrang.Select(x => x.RecordedAtUtc).Order(), motTrang.Select(x => x.RecordedAtUtc));
        foreach (var co in new[] { 1, 2, 4 })
        {
            var nhieuTrang = await SuKienAsync(bo.Cong, Tu, Den, co);
            Assert.Equal(motTrang.Select(x => (x.OrderId, x.Kind)), nhieuTrang.Select(x => (x.OrderId, x.Kind)));
        }

        foreach (var (co, con) in new[] { (8, true), (9, false), (10, false) })
        {
            var trang = await bo.Cong.GetCountEventsAsync(new GetOrderCountEventsInput { FromUtc = Tu, ToUtc = Den, PageSize = co });
            Assert.Equal((Math.Min(co, 9), con), (trang.Items.Count, trang.HasMore));
        }
    }

    [Fact]
    public async Task Doi_soat__chi_truc_doi_soat__khong_trung__nua_khoang()
    {
        var bo = new Bo();
        var haiDong = bo.TaoDon(Tu.AddDays(-30));
        bo.Ghi(haiDong, OrderAxis.Reconciliation, 1, Tu.AddHours(1), Tu.AddDays(-9));
        bo.Ghi(haiDong, OrderAxis.Reconciliation, 2, Tu.AddHours(2), Tu.AddDays(-9));
        var trucKhac = bo.TaoDon(Tu.AddDays(-30));
        bo.Ghi(trucKhac, OrderAxis.Fulfillment, 8, Tu.AddHours(1), Tu.AddHours(1));
        var bienTrai = bo.TaoDon(Tu.AddDays(-30));
        bo.Ghi(bienTrai, OrderAxis.Reconciliation, 1, Tu, Tu);
        var bienPhai = bo.TaoDon(Tu.AddDays(-30));
        bo.Ghi(bienPhai, OrderAxis.Reconciliation, 1, Den, Tu); // mốc ghi ngoài khoảng, giờ nghiệp vụ trong khoảng: không nhận

        var kq = await bo.Cong.GetReconciliationChangedOrderIdsAsync(Tu, Den);

        Assert.Equal(new[] { haiDong.Id, bienTrai.Id }.Order(), kq.Order());
    }

    [Fact]
    public async Task Don_thieu_ca_dong_huy_lan_dong_hoan__dem_MOT_lan()
    {
        var bo = new Bo();
        var don = bo.TaoDon(Tu.AddHours(1));
        Dat(don, nameof(Order.IsCancelled), true);
        Dat(don, nameof(Order.ReturnStatus), ReturnStatus.Returned);

        Assert.Equal(1, await bo.Cong.CountEndedWithoutHistoryAsync(Tu, Den));
    }

    private static void Dat(object x, string ten, object? giaTri)
    {
        for (var t = x.GetType(); t is not null; t = t.BaseType)
        {
            var p = t.GetProperty(ten, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (p?.SetMethod is not null)
            {
                p.SetValue(x, giaTri);
                return;
            }
        }

        throw new InvalidOperationException($"Không đặt được {ten}.");
    }

    /// <summary>Dựng thẳng dòng DB (bỏ qua máy trạng thái) để chọn từng mốc giờ.</summary>
    private static T Dong<T>(params (string Ten, object? GiaTri)[] cot) where T : class
    {
        var x = (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
        Dat(x, "Id", Guid.NewGuid());
        foreach (var (ten, giaTri) in cot)
        {
            Dat(x, ten, giaTri);
        }

        return x;
    }

    private sealed class BoHoan
    {
        public RepoBaoCaoGia<Order> Don { get; } = new();
        public RepoBaoCaoGia<OrderReturn> Phieu { get; } = new();
        public RepoBaoCaoGia<OrderReturnHistory> LichSu { get; } = new();
        public RepoBaoCaoGia<OrderRefund> Lan { get; } = new();

        public OrderReportReader Cong => new(Don, new RepoBaoCaoGia<OrderStatusHistory>(), Phieu, LichSu, Lan, Exec,
            NullLogger<OrderReportReader>.Instance);

        public (Order Don, OrderReturn Phieu) TaoPhieu(string kenh)
        {
            var don = new Order(Guid.NewGuid(), "R6-" + Guid.NewGuid().ToString("N")[..10], kenh) { ChannelShopId = Guid.NewGuid() };
            Don.Them(don);
            var phieu = Dong<OrderReturn>(("OrderId", don.Id), ("ChannelCode", kenh));
            Phieu.Them(phieu);
            return (don, phieu);
        }

        public void Hoan(OrderReturn phieu, ReturnRefundMethod cach, decimal soTien, DateTime gui, DateTime taoLuc, int lan = 1)
            => Lan.Them(Dong<OrderRefund>(("ReturnId", phieu.Id), ("AttemptNo", lan), ("Method", cach),
                ("Status", OrderRefundStatus.Succeeded), ("Amount", soTien), ("Currency", "VND"), ("OccurredAtUtc", gui),
                ("CreationTime", taoLuc)));

        public void KetQua(OrderReturn phieu, DateTime xayRa, DateTime ghiLuc, long version = 5)
            => LichSu.Them(Dong<OrderReturnHistory>(("ReturnId", phieu.Id), ("VersionAfter", version), ("Axis", GhepKetQuaHoan.TrucTien),
                ("ReasonCode", GhepKetQuaHoan.LyDoKetQuaCong), ("ToStatus", (int)ReturnRefundStatus.Succeeded),
                ("OccurredAtUtc", xayRa), ("CreationTime", ghiLuc)));
    }

    /// <summary>Hai phiếu ghép riêng; kênh và shop lấy của đơn; mốc gốc HOẶC mốc ghi trong <c>[from, to)</c>.</summary>
    [Fact]
    public async Task Hoan_qua_cong__hai_phieu__moc_goc_HOAC_moc_ghi__nua_khoang()
    {
        var bo = new BoHoan();
        var (donA, a) = bo.TaoPhieu("shopee");
        var (donB, b) = bo.TaoPhieu("tiktok");
        var ngay1 = Tu.AddDays(1);
        var ngay2 = Tu.AddDays(2);
        bo.Hoan(a, ReturnRefundMethod.Original, 10m, gui: Tu, taoLuc: Tu);
        bo.KetQua(a, xayRa: ngay1.AddHours(23), ghiLuc: ngay2.AddHours(1)); // vắt qua nửa đêm
        bo.Hoan(b, ReturnRefundMethod.Original, 20m, gui: Tu, taoLuc: Tu);
        bo.KetQua(b, xayRa: ngay1.AddHours(10), ghiLuc: ngay1.AddHours(11));

        var trong1 = await bo.Cong.GetRefundsAsync(ngay1, ngay2);
        Assert.Equal(
            [
                (20m, donB.Id, "tiktok", donB.ChannelShopId, (DateTime?)ngay1.AddHours(10), (DateTime?)ngay1.AddHours(11)),
                (10m, donA.Id, "shopee", donA.ChannelShopId, ngay1.AddHours(23), ngay2.AddHours(1)),
            ],
            trong1.Select(x => (x.Amount, x.OrderId, x.ChannelCode, x.ChannelShopId, x.OccurredAtUtc, x.RecordedAtUtc)));
        // Chỉ mốc GHI rơi vào ngày 2.
        Assert.Equal(10m, Assert.Single(await bo.Cong.GetRefundsAsync(ngay2, ngay2.AddDays(1))).Amount);
        // Biên phải không gồm, biên trái gồm.
        Assert.Empty(await bo.Cong.GetRefundsAsync(ngay1, ngay1.AddHours(10)));
        Assert.Equal(20m, Assert.Single(await bo.Cong.GetRefundsAsync(ngay1.AddHours(10), ngay1.AddHours(11))).Amount);
        // Ngày gửi lệnh không phải mốc.
        Assert.Empty(await bo.Cong.GetRefundsAsync(Tu, ngay1));
    }

    /// <summary>
    /// Phiếu đã là ứng viên (nhờ một lần hoàn trong khoảng) không kéo theo lần hoàn khác của nó nằm ngoài khoảng, kể cả đúng biên phải.
    /// </summary>
    [Fact]
    public async Task Phieu_ung_vien__moi_lan_hoan_loc_rieng__bien_phai_khong_gom()
    {
        var bo = new BoHoan();
        var (_, phieu) = bo.TaoPhieu("web");
        bo.Hoan(phieu, ReturnRefundMethod.Original, 10m, gui: Tu, taoLuc: Tu, lan: 1);
        bo.Hoan(phieu, ReturnRefundMethod.Original, 20m, gui: Tu, taoLuc: Tu, lan: 2);
        bo.KetQua(phieu, xayRa: Tu.AddHours(1), ghiLuc: Tu.AddHours(1), version: 3);
        bo.KetQua(phieu, xayRa: Den, ghiLuc: Den.AddHours(1), version: 4);

        Assert.Equal(10m, Assert.Single(await bo.Cong.GetRefundsAsync(Tu, Den)).Amount);
        Assert.Equal(20m, Assert.Single(await bo.Cong.GetRefundsAsync(Den, Den.AddDays(1))).Amount);
    }

    [Fact]
    public async Task Hoan_tay__nua_khoang_cho_ca_hai_moc()
    {
        var bo = new BoHoan();
        var (don, phieu) = bo.TaoPhieu("web");
        bo.Hoan(phieu, ReturnRefundMethod.Manual, 10m, gui: Tu, taoLuc: Den);

        var x = Assert.Single(await bo.Cong.GetRefundsAsync(Tu, Tu.AddHours(1)));
        Assert.Equal((don.Id, (DateTime?)Tu, (DateTime?)Den), (x.OrderId, x.OccurredAtUtc, x.RecordedAtUtc));
        Assert.Single(await bo.Cong.GetRefundsAsync(Den, Den.AddHours(1)));
        Assert.Empty(await bo.Cong.GetRefundsAsync(Tu.AddHours(-1), Tu));
        Assert.Empty(await bo.Cong.GetRefundsAsync(Den.AddHours(-1), Den));
    }

    [Fact]
    public async Task Danh_muc_kenh__va_shop_rong_khong_truy_van()
    {
        var kenh = new RepoBaoCaoGia<Channel>();
        kenh.Them(new Channel(Guid.NewGuid(), "web", "Web", 0));
        kenh.Them(new Channel(Guid.NewGuid(), "shopee", "Shopee", 1) { IsActive = false });
        var shop = new RepoBaoCaoGia<ChannelShop>();
        var s = new ChannelShop(Guid.NewGuid(), "shopee", "ext-1", "Shop A") { AccessTokenEncrypted = "bi-mat" };
        shop.Them(s);
        shop.Them(new ChannelShop(Guid.NewGuid(), "web", "ext-2", "Shop không được hỏi"));
        var cong = new ChannelHubChannelDirectory(kenh, shop, Exec);

        Assert.Equal(
            [("shopee", "Shopee", ChannelType.Marketplace), ("web", "Web", ChannelType.OwnStorefront)],
            (await cong.GetChannelsAsync()).Select(x => (x.Code, x.Name, x.Type)));
        var kq = Assert.Single(await cong.GetShopsAsync([s.Id, Guid.NewGuid()]));
        Assert.Equal((s.Id, "shopee", "Shop A"), (kq.Id, kq.ChannelCode, kq.ShopName));

        var khongDb = new ChannelHubChannelDirectory(null!, null!, null!);
        Assert.Empty(await khongDb.GetShopsAsync([]));
        await Assert.ThrowsAsync<ArgumentNullException>(() => khongDb.GetShopsAsync(null!));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => khongDb.GetShopsAsync([.. Enumerable.Range(0, 1001).Select(_ => Guid.NewGuid())]));
    }

    [Fact]
    public async Task Thue_cung_luat_voi_bo_dem__SKU_la_thi_chua_phan_loai()
    {
        var ngay = new DateOnly(2026, 11, 1);
        var bienThe = new RepoBaoCaoGia<ProductVariant>();
        var phanLoai = new RepoBaoCaoGia<TaxClassification>();
        var bieuThue = new RepoBaoCaoGia<TaxRateSchedule>();
        bieuThue.Them(new TaxRateSchedule(Guid.NewGuid(), "VAT10", "VAT 10%", 10m, TaxRateKind.Standard, new DateOnly(2025, 7, 1)));

        ProductVariant Sku(string sku, bool ngungBan = false)
        {
            var v = new ProductVariant(Guid.NewGuid(), sku, 1m);
            if (ngungBan)
            {
                v.NgungBan();
            }

            bienThe.Them(v);
            return v;
        }

        void PhanLoai(ProductVariant v, DateOnly tuNgay, bool duyet = true)
        {
            var c = new TaxClassification(Guid.NewGuid(), TaxClassificationTargetType.Sku, v.Id, "VAT10", false, tuNgay);
            if (duyet)
            {
                c.Approve(Guid.NewGuid(), DateTime.UtcNow);
            }

            phanLoai.Them(c);
        }

        PhanLoai(Sku("DA"), new DateOnly(2026, 1, 1));
        PhanLoai(Sku("NHAP"), new DateOnly(2026, 1, 1), duyet: false);
        PhanLoai(Sku("TUONG-LAI"), ngay.AddDays(1));
        Sku("TRONG");
        PhanLoai(Sku("NGUNG-DA", ngungBan: true), new DateOnly(2026, 1, 1));
        Sku("NGUNG-TRONG", ngungBan: true);
        Sku("khong-hoi");

        var cong = new UnclassifiedTaxSkuLookup(bienThe, phanLoai, bieuThue, Exec);
        var kq = await cong.GetUnclassifiedAsync(
            ["DA", "NHAP", "TUONG-LAI", "TRONG", "NGUNG-DA", "NGUNG-TRONG", "KHONG-CO", "da"], ngay);

        Assert.Equal(
            ["KHONG-CO", "NGUNG-TRONG", "NHAP", "TRONG", "TUONG-LAI", "da"],
            kq.Order(StringComparer.Ordinal));

        var khongDb = new UnclassifiedTaxSkuLookup(null!, null!, null!, null!);
        Assert.Empty(await khongDb.GetUnclassifiedAsync([], ngay));
        await Assert.ThrowsAsync<ArgumentNullException>(() => khongDb.GetUnclassifiedAsync(null!, ngay));
        await Assert.ThrowsAsync<ArgumentException>(() => khongDb.GetUnclassifiedAsync(["A", " "], ngay));
    }
}
