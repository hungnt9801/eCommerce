using System.Linq.Expressions;
using System.Reflection;
using eCommerce.Application.Sales;
using eCommerce.Orders;
using eCommerce.Sales;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace eCommerce.Tests.Sales;

/// <summary>
/// Test **cổng đọc đơn cho vận chuyển** `IOrderShippingDirectory` (`SHP-001-arch.md` §3.3/§7, lát `W20-2b`;
/// `D-514` (4); `SAL-002` TC-30; quyết định `SHP-001-Q-N235-1`: đơn xoá mềm ⇒ `null`).
///
/// 🎯 Lỗi im lặng nguy hiểm nhất: **trả đơn của tenant khác / đơn đã xoá mềm** (tạo vận đơn cho đơn không thuộc mình),
/// **lẫn dòng của đơn khác** vào vận đơn, hoặc **tự bịa `Delivery`/`UnitWeightGram`** (ShippingHub phải NÉM `0107`
/// khi `Delivery = null`, không được đoán địa chỉ).
///
/// 📌 Dựng `OrderShippingDirectory` THẬT bằng `new` + repo in-memory (khuôn `D-229`), KHÔNG host ABP/PostgreSQL.
/// Repo giả ở đây **mô phỏng bộ lọc mặc định của ABP** (tenant + xoá mềm, có đọc `IDataFilter` THẬT) trên MỌI đường
/// đọc ⇒ nếu hiện thực rẽ sang đường đọc khác hoặc tắt lọc, kết quả vẫn lộ ra. Phần lọc SQL thật thuộc tầng Integration.
/// </summary>
public class OrderShippingDirectoryTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaa0-0000-0000-0000-00000000000a");
    private static readonly Guid TenantB = Guid.Parse("bbbbbbb0-0000-0000-0000-00000000000b");

    // ───────────────────────────── hạ tầng dựng ─────────────────────────────

    /// <summary>Dòng đơn có `OrderId` (EF gán qua nav-fixup; ở in-memory phải gán tay vì `OrderId` là `protected set`).</summary>
    private sealed class DongDonGia : OrderLine
    {
        public DongDonGia(Guid id, Guid orderId, string sku, int quantity)
            : base(id, sku, quantity, 10_000m)
        {
            OrderId = orderId;
        }
    }

    /// <summary>
    /// Repo giả in-memory: áp **`BoLoc`** (mô phỏng bộ lọc tenant + xoá mềm của ABP) trên MỌI đường đọc,
    /// **đếm lệnh ghi** (Insert/Update/Delete), và có cờ `HongDoc` mô phỏng "DB chết".
    /// </summary>
    private sealed class RepoDonGia<T> : IRepository<T, Guid> where T : class, IEntity<Guid>
    {
        private readonly Dictionary<Guid, T> _duLieu = [];

        public Func<T, bool>? BoLoc { get; set; }
        public bool HongDoc { get; set; }
        public int SoLanGhi { get; private set; }
        public int SoLanDoc { get; private set; }

        public void Them(T entity) => _duLieu[entity.Id] = entity;

        private IEnumerable<T> NguonDaLoc
        {
            get
            {
                SoLanDoc++;
                if (HongDoc)
                {
                    throw new InvalidOperationException("DB chết (giả)");
                }

                return BoLoc is null ? _duLieu.Values : _duLieu.Values.Where(BoLoc);
            }
        }

        public string? EntityName { get; set; } = typeof(T).Name;
        public string ProviderName => "Test";
        public bool? IsChangeTrackingEnabled => false;
        public IAsyncQueryableExecuter AsyncExecuter { get; } = new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());

        public Task<T?> FindAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default)
            => Task.FromResult(NguonDaLoc.FirstOrDefault(e => e.Id == id));

        public Task<T> GetAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default)
            => Task.FromResult(NguonDaLoc.FirstOrDefault(e => e.Id == id) ?? throw new EntityNotFoundException(typeof(T), id));

        public Task<T?> FindAsync(Expression<Func<T, bool>> predicate, bool includeDetails = true, CancellationToken cancellationToken = default)
            => Task.FromResult(NguonDaLoc.FirstOrDefault(predicate.Compile()));

        public Task<List<T>> GetListAsync(bool includeDetails = false, CancellationToken cancellationToken = default)
            => Task.FromResult(NguonDaLoc.ToList());

        public Task<List<T>> GetListAsync(Expression<Func<T, bool>> predicate, bool includeDetails = false, CancellationToken cancellationToken = default)
            => Task.FromResult(NguonDaLoc.Where(predicate.Compile()).ToList());

        public Task<long> GetCountAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
            => Task.FromResult((long)NguonDaLoc.Count(predicate.Compile()));

        public Task<long> GetCountAsync(CancellationToken cancellationToken = default)
            => Task.FromResult((long)NguonDaLoc.Count());

        public IQueryable<T> GetQueryable() => NguonDaLoc.ToList().AsQueryable();

        public Task<IQueryable<T>> GetQueryableAsync() => Task.FromResult(NguonDaLoc.ToList().AsQueryable());

        // ── ghi: ĐẾM (không ném) để khẳng định "0 ghi" mà không che lỗi bằng exception ──
        public Task<T> InsertAsync(T entity, bool autoSave = false, CancellationToken cancellationToken = default)
        {
            SoLanGhi++;
            return Task.FromResult(entity);
        }

        public Task InsertManyAsync(IEnumerable<T> entities, bool autoSave = false, CancellationToken cancellationToken = default)
        {
            SoLanGhi++;
            return Task.CompletedTask;
        }

        public Task<T> UpdateAsync(T entity, bool autoSave = false, CancellationToken cancellationToken = default)
        {
            SoLanGhi++;
            return Task.FromResult(entity);
        }

        public Task UpdateManyAsync(IEnumerable<T> entities, bool autoSave = false, CancellationToken cancellationToken = default)
        {
            SoLanGhi++;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(T entity, bool autoSave = false, CancellationToken cancellationToken = default)
        {
            SoLanGhi++;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Guid id, bool autoSave = false, CancellationToken cancellationToken = default)
        {
            SoLanGhi++;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Expression<Func<T, bool>> predicate, bool autoSave = false, CancellationToken cancellationToken = default)
        {
            SoLanGhi++;
            return Task.CompletedTask;
        }

        public Task DeleteManyAsync(IEnumerable<T> entities, bool autoSave = false, CancellationToken cancellationToken = default)
        {
            SoLanGhi++;
            return Task.CompletedTask;
        }

        public Task DeleteManyAsync(IEnumerable<Guid> ids, bool autoSave = false, CancellationToken cancellationToken = default)
        {
            SoLanGhi++;
            return Task.CompletedTask;
        }

        public Task DeleteDirectAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        {
            SoLanGhi++;
            return Task.CompletedTask;
        }

        // ── không nằm trên đường đi ⇒ NÉM (lỗi thiết kế nổi ngay) ──
        public Task<T> GetAsync(Expression<Func<T, bool>> predicate, bool includeDetails = true, CancellationToken cancellationToken = default)
            => throw Nem(nameof(GetAsync));

        public Task<IQueryable<T>> WithDetailsAsync() => throw Nem(nameof(WithDetailsAsync));

        public Task<IQueryable<T>> WithDetailsAsync(Expression<Func<T, object>> propertySelector) => throw Nem(nameof(WithDetailsAsync));

        public Task<IQueryable<T>> WithDetailsAsync(params Expression<Func<T, object>>[] propertySelectors) => throw Nem(nameof(WithDetailsAsync));

        public IQueryable<T> WithDetails() => throw Nem(nameof(WithDetails));

        public IQueryable<T> WithDetails(params Expression<Func<T, object>>[] propertySelectors) => throw Nem(nameof(WithDetails));

        public Task<List<T>> GetPagedListAsync(int skipCount, int maxResultCount, string sorting, bool includeDetails = false,
            CancellationToken cancellationToken = default) => throw Nem(nameof(GetPagedListAsync));

        private static Exception Nem(string thanhVien)
            => new NotSupportedException($"`RepoDonGia<{typeof(T).Name}>.{thanhVien}` không nằm trên đường đi của OrderShippingDirectory.");
    }

    /// <summary>Bộ dựng: tenant hiện tại + `IDataFilter` THẬT + 2 repo có bộ lọc mô phỏng ABP.</summary>
    private sealed class Bo
    {
        public Guid? Tenant { get; set; }
        public IDataFilter Loc { get; }
        public RepoDonGia<Order> Don { get; } = new();
        public RepoDonGia<OrderLine> Dong { get; } = new();

        public Bo(Guid? tenant = null)
        {
            Tenant = tenant;

            var sc = new ServiceCollection();
            sc.AddOptions<AbpDataFilterOptions>();
            sc.AddSingleton(typeof(IDataFilter<>), typeof(DataFilter<>));
            Loc = new DataFilter(sc.BuildServiceProvider());

            // Bộ lọc MẶC ĐỊNH của ABP: IMultiTenant (== tenant hiện tại) + ISoftDelete (ẩn bản ghi xoá mềm).
            Don.BoLoc = o => o.TenantId == Tenant && (!o.IsDeleted || !Loc.IsEnabled<ISoftDelete>());
            Dong.BoLoc = l => !l.IsDeleted || !Loc.IsEnabled<ISoftDelete>();
        }

        public OrderShippingDirectory Sut => new(Don, Dong);

        public Order ThemDon(Guid? tenant, string number = "DON-1", string kenh = "web", Guid? id = null)
        {
            var don = new Order(id ?? Guid.NewGuid(), number, kenh, tenant);
            Don.Them(don);
            return don;
        }

        public OrderLine ThemDong(Order don, string sku, int soLuong, Guid? id = null)
        {
            var dong = new DongDonGia(id ?? Guid.NewGuid(), don.Id, sku, soLuong);
            Dong.Them(dong);
            return dong;
        }
    }

    // ───────────────────────────── 1. map đơn ─────────────────────────────

    [Fact]
    public async Task TC30_BR01_don_co_o_tenant_hien_tai_map_dung_cac_truong()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA, number: "SO-2026-0001", kenh: "shopee");
        don.Currency = "USD";
        don.DatVanChuyen(codAmount: 250_000.5m, weightGram: 1_200);

        var ra = await bo.Sut.GetAsync(don.Id);

        Assert.NotNull(ra);
        Assert.Equal(don.Id, ra.OrderId);
        Assert.Equal("SO-2026-0001", ra.OrderNumber); // OrderNumber ← Order.Number
        Assert.Equal("shopee", ra.ChannelCode);
        Assert.Equal("USD", ra.Currency);
        Assert.Equal(250_000.5m, ra.CodAmount);
        Assert.Equal(1_200, ra.OrderWeightGram); // OrderWeightGram ← Order.WeightGram
    }

    [Fact]
    public async Task TC30_BR01_CodAmount_va_WeightGram_null_thi_giu_null_khong_doi_thanh_0()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA);

        var ra = await bo.Sut.GetAsync(don.Id);

        Assert.NotNull(ra);
        Assert.Null(ra.CodAmount); // null ⇒ ShippingHub NÉM 0109; đổi thành 0 là che lỗi
        Assert.Null(ra.OrderWeightGram);
        Assert.Equal("VND", ra.Currency); // mặc định của Order
    }

    [Fact]
    public async Task TC30_BR01_CodAmount_0_la_gia_tri_hop_le_khac_null()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA);
        don.DatVanChuyen(codAmount: 0m, weightGram: 0);

        var ra = await bo.Sut.GetAsync(don.Id);

        Assert.NotNull(ra);
        Assert.Equal(0m, ra.CodAmount);
        Assert.Equal(0, ra.OrderWeightGram);
    }

    // ───────────────────────────── 2. dòng đơn ─────────────────────────────

    [Fact]
    public async Task TC30_BR02_Lines_dung_so_dong_Sku_Quantity_decimal_va_UnitWeightGram_null()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA);
        bo.ThemDong(don, "SKU-A", 3);
        bo.ThemDong(don, "SKU-B", 12);

        var ra = await bo.Sut.GetAsync(don.Id);

        Assert.NotNull(ra);
        Assert.Equal(2, ra.Lines.Count);
        Assert.Equal("SKU-A", ra.Lines[0].Sku);
        Assert.Equal(3m, ra.Lines[0].Quantity);
        Assert.Equal("SKU-B", ra.Lines[1].Sku);
        Assert.Equal(12m, ra.Lines[1].Quantity);
        Assert.All(ra.Lines, l => Assert.Null(l.UnitWeightGram)); // tới SAL-002/CAT-001: không bịa khối lượng đơn vị
    }

    [Fact]
    public async Task TC30_BR02_thu_tu_Lines_on_dinh__SKU_theo_Ordinal_roi_Id__khong_theo_thu_tu_nap_hay_culture()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA);
        var id1 = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var id2 = Guid.Parse("00000000-0000-0000-0000-000000000002");

        // Nạp NGƯỢC thứ tự mong đợi. Ordinal: "A" < "B" < "a" < "b" (culture sẽ cho a < A < b < B).
        bo.ThemDong(don, "b", 1);
        bo.ThemDong(don, "a", 2);
        bo.ThemDong(don, "B", 3);
        bo.ThemDong(don, "A", 4);
        // Cùng SKU: phân thắng bại bằng Id (nạp id2 trước id1).
        bo.ThemDong(don, "Z", 20, id2);
        bo.ThemDong(don, "Z", 10, id1);

        var ra = await bo.Sut.GetAsync(don.Id);

        Assert.NotNull(ra);
        Assert.Equal(["A", "B", "Z", "Z", "a", "b"], ra.Lines.Select(l => l.Sku).ToArray());
        Assert.Equal([10m, 20m], ra.Lines.Where(l => l.Sku == "Z").Select(l => l.Quantity).ToArray()); // id1 trước id2
    }

    [Fact]
    public async Task TC30_BR02_khong_lan_dong_cua_don_khac()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA, number: "DON-1");
        var khac = bo.ThemDon(TenantA, number: "DON-2");
        bo.ThemDong(don, "SKU-CUA-DON-1", 1);
        bo.ThemDong(khac, "SKU-CUA-DON-2", 7);
        bo.ThemDong(khac, "SKU-CUA-DON-2B", 8);

        var ra = await bo.Sut.GetAsync(don.Id);
        var raKhac = await bo.Sut.GetAsync(khac.Id);

        Assert.NotNull(ra);
        Assert.Equal(["SKU-CUA-DON-1"], ra.Lines.Select(l => l.Sku).ToArray());
        Assert.NotNull(raKhac);
        Assert.Equal(["SKU-CUA-DON-2", "SKU-CUA-DON-2B"], raKhac.Lines.Select(l => l.Sku).ToArray());
    }

    [Fact]
    public async Task TC30_BR02_don_khong_co_dong_thi_Lines_rong_khong_null()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA);

        var ra = await bo.Sut.GetAsync(don.Id);

        Assert.NotNull(ra);
        Assert.NotNull(ra.Lines);
        Assert.Empty(ra.Lines);
    }

    [Fact]
    public async Task TC30_BR02_dong_xoa_mem_khong_duoc_tra_theo_bo_loc_mac_dinh()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA);
        bo.ThemDong(don, "CON", 1);
        var daXoa = bo.ThemDong(don, "DA-XOA", 5);
        daXoa.IsDeleted = true;

        var ra = await bo.Sut.GetAsync(don.Id);

        Assert.NotNull(ra);
        Assert.Equal(["CON"], ra.Lines.Select(l => l.Sku).ToArray());
    }

    // ───────────────────────────── 3. không tồn tại ─────────────────────────────

    [Fact]
    public async Task TC30_BR03_don_khong_ton_tai_thi_null_va_khong_doc_dong()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA);
        bo.ThemDong(don, "SKU", 1);
        var docDongTruoc = bo.Dong.SoLanDoc;

        Assert.Null(await bo.Sut.GetAsync(Guid.NewGuid()));
        Assert.Null(await bo.Sut.GetAsync(Guid.Empty));
        Assert.Equal(docDongTruoc, bo.Dong.SoLanDoc); // không tìm thấy đơn ⇒ không truy vấn dòng
    }

    // ───────────────────────────── 4. cách ly tenant ─────────────────────────────

    [Fact]
    public async Task TC30_BR04_don_cua_tenant_A_goi_tu_B_thi_null_goi_tu_A_thi_co__khong_tat_bo_loc_tenant()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA);
        bo.ThemDong(don, "SKU", 1);

        Assert.NotNull(await bo.Sut.GetAsync(don.Id)); // từ A: có

        bo.Tenant = TenantB;
        Assert.Null(await bo.Sut.GetAsync(don.Id)); // từ B: không thấy đơn của A

        bo.Tenant = TenantA;
        Assert.NotNull(await bo.Sut.GetAsync(don.Id)); // quay lại A: lại có
    }

    [Fact]
    public async Task TC30_BR04_don_host_TenantId_null_khong_thay_tu_tenant_va_nguoc_lai()
    {
        var bo = new Bo(TenantA);
        var donHost = bo.ThemDon(null);
        var donA = bo.ThemDon(TenantA);

        Assert.Null(await bo.Sut.GetAsync(donHost.Id)); // đang ở tenant A: không thấy dữ liệu host

        bo.Tenant = null;
        Assert.NotNull(await bo.Sut.GetAsync(donHost.Id)); // ở host: thấy đơn host
        Assert.Null(await bo.Sut.GetAsync(donA.Id)); // ở host: không thấy đơn của tenant A (filter ABP)
    }

    // ───────────────────────────── 5. xoá mềm / huỷ ─────────────────────────────

    [Fact]
    public async Task TC30_BR05_don_xoa_mem_thi_null__SHP001_Q_N235_1()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA);
        bo.ThemDong(don, "SKU", 1);
        don.IsDeleted = true;

        var ra = await bo.Sut.GetAsync(don.Id);

        Assert.Null(ra); // không thể vận chuyển đơn đã xoá
        Assert.True(bo.Loc.IsEnabled<ISoftDelete>()); // không tắt bộ lọc xoá mềm
    }

    [Fact]
    public async Task TC30_BR05_doi_xung__cung_don_xoa_mem_OrderExistenceProbe_van_tra_co_con_Directory_tra_null()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA);
        don.IsDeleted = true;
        var probe = new OrderExistenceProbe(bo.Don, bo.Don.AsyncExecuter, bo.Loc);

        var tonTai = await probe.LocateExistingAsync([don.Id]);
        var cho = await bo.Sut.GetAsync(don.Id);

        // Hai hiện thực KHÁC Ý ĐỊNH, ghim chủ ý: probe tắt ISoftDelete (bằng chứng "không tồn tại" phải chặt, D-490),
        // còn cổng vận chuyển giữ bộ lọc (không vận chuyển đơn đã xoá). Sửa một bên cho giống bên kia = đổi hợp đồng.
        Assert.Contains(don.Id, tonTai);
        Assert.Null(cho);
    }

    [Fact]
    public async Task TC30_BR05_don_da_huy_IsCancelled_KHONG_bi_loc_van_tra_don()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA, number: "DON-HUY");
        bo.ThemDong(don, "SKU", 2);
        don.HuyDon(StatusActorType.Staff, Guid.NewGuid(), "KhachYeuCauHuy");
        Assert.True(don.IsCancelled);

        var ra = await bo.Sut.GetAsync(don.Id);

        Assert.NotNull(ra); // quyết định "có vận chuyển được không" là của ShippingHub/Sales, không phải cổng đọc
        Assert.Equal("DON-HUY", ra.OrderNumber);
        Assert.Single(ra.Lines);
    }

    // ───────────────────────────── 6. Delivery luôn null ─────────────────────────────

    [Fact]
    public async Task TC30_BR06_Delivery_luon_null_ke_ca_don_day_du_du_lieu()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA, number: "DON-FULL", kenh: "tiktok");
        don.DatVanChuyen(carrierCode: "GHN", trackingNumber: "TRK-1", codAmount: 500_000m, phiShipBaoKhach: 30_000m, phiShipThucTe: 25_000m, weightGram: 800);
        bo.ThemDong(don, "SKU-1", 2);
        bo.ThemDong(don, "SKU-2", 1);

        var ra = await bo.Sut.GetAsync(don.Id);

        Assert.NotNull(ra);
        Assert.Null(ra.Delivery); // hôm nay Order chưa có snapshot giao ⇒ ShippingHub NÉM 0107; không tự suy địa chỉ
        Assert.Equal(2, ra.Lines.Count);
        Assert.Equal(500_000m, ra.CodAmount);
    }

    // ───────────────────────────── 9. chỉ đọc + fail-closed ─────────────────────────────

    [Fact]
    public async Task TC30_BR09_hien_thuc_chi_doc__0_lenh_ghi_tren_ca_hai_repo_ke_ca_khi_khong_thay_don()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA);
        bo.ThemDong(don, "SKU", 1);

        Assert.NotNull(await bo.Sut.GetAsync(don.Id));
        Assert.Null(await bo.Sut.GetAsync(Guid.NewGuid()));
        Assert.Null(await bo.Sut.GetAsync(Guid.Empty));

        Assert.Equal(0, bo.Don.SoLanGhi);
        Assert.Equal(0, bo.Dong.SoLanGhi);
        Assert.True(bo.Don.SoLanDoc > 0); // bộ đo hoạt động (không xanh vì không đọc gì)
    }

    [Fact]
    public async Task TC30_BR09_loi_DB_khi_doc_don_hoac_doc_dong_thi_NEM__khong_nuot_thanh_null()
    {
        var bo = new Bo(TenantA);
        var don = bo.ThemDon(TenantA);
        bo.ThemDong(don, "SKU", 1);

        bo.Don.HongDoc = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => bo.Sut.GetAsync(don.Id));

        bo.Don.HongDoc = false;
        bo.Dong.HongDoc = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => bo.Sut.GetAsync(don.Id));
    }

    // ───────────────────────────── 8/10. hình dạng hợp đồng (reflection) ─────────────────────────────

    [Fact]
    public void TC30_BR08_interface_o_namespace_eCommerce_Sales_assembly_Contracts_va_khong_la_app_service()
    {
        var kieu = typeof(IOrderShippingDirectory);

        Assert.Equal("eCommerce.Sales", kieu.Namespace); // KHÔNG eCommerce.Orders (trùng namespace entity Order, D-514 (1))
        Assert.Equal("eCommerce.Sales.Application.Contracts", kieu.Assembly.GetName().Name);
        Assert.False(typeof(IApplicationService).IsAssignableFrom(kieu));
        Assert.False(typeof(Volo.Abp.IRemoteService).IsAssignableFrom(kieu));
        Assert.Empty(kieu.GetInterfaces()); // không kế thừa gì (không kéo theo marker ABP nào)
        Assert.Empty(kieu.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true));
    }

    [Fact]
    public void TC30_BR08_interface_dung_1_method_GetAsync_tra_Task_OrderShippingSourceDto_nullable()
    {
        var phuongThuc = Assert.Single(typeof(IOrderShippingDirectory).GetMethods());

        Assert.Equal("GetAsync", phuongThuc.Name);
        Assert.Equal(typeof(Task<OrderShippingSourceDto>), phuongThuc.ReturnType);
        Assert.Equal([typeof(Guid), typeof(CancellationToken)], phuongThuc.GetParameters().Select(p => p.ParameterType).ToArray());
    }

    [Fact]
    public void TC30_BR08_cac_DTO_o_eCommerce_Sales_la_record_sealed_va_khong_lo_kieu_domain_Order_ra_chu_ky_cong_khai()
    {
        var dto = new[] { typeof(OrderShippingSourceDto), typeof(OrderShippingLineDto), typeof(OrderDeliverySnapshotDto) };
        var assemblyDomain = typeof(Order).Assembly;

        foreach (var k in dto)
        {
            Assert.Equal("eCommerce.Sales", k.Namespace);
            Assert.True(k.IsSealed);
            Assert.NotNull(k.GetMethod("<Clone>$")); // dấu hiệu `record`
        }

        // Chữ ký công khai (interface + thuộc tính DTO) không dùng kiểu nào của assembly Domain (Order/OrderLine/…).
        var kieuTrongChuKy = dto
            .SelectMany(k => k.GetProperties().Select(p => p.PropertyType))
            .Concat(typeof(IOrderShippingDirectory).GetMethods().SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)))
            .SelectMany(Bung)
            .ToList();

        Assert.DoesNotContain(kieuTrongChuKy, t => t.Assembly == assemblyDomain);
    }

    private static IEnumerable<Type> Bung(Type t)
    {
        yield return t;
        if (t.IsGenericType)
        {
            foreach (var doi in t.GetGenericArguments().SelectMany(Bung))
            {
                yield return doi;
            }
        }
    }

    [Fact]
    public void TC30_BR10_hien_thuc_la_ITransientDependency_khong_phai_app_service__0_route_va_chi_expose_interface_cua_no()
    {
        var kieu = typeof(OrderShippingDirectory);

        Assert.True(typeof(ITransientDependency).IsAssignableFrom(kieu));
        Assert.False(typeof(IApplicationService).IsAssignableFrom(kieu)); // ABP chỉ sinh route cho IApplicationService/IRemoteService
        Assert.False(typeof(Volo.Abp.IRemoteService).IsAssignableFrom(kieu));
        Assert.Contains(typeof(IOrderShippingDirectory), kieu.GetInterfaces());

        var expose = (ExposeServicesAttribute)Attribute.GetCustomAttribute(kieu, typeof(ExposeServicesAttribute))!;
        Assert.Equal([typeof(IOrderShippingDirectory)], expose.ServiceTypes);

        Assert.Empty(kieu.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true)); // quyền ở bên gọi
        Assert.Empty(kieu.GetCustomAttributes(typeof(Volo.Abp.RemoteServiceAttribute), true));
        Assert.Equal("eCommerce.Sales.Application", kieu.Assembly.GetName().Name);
    }

    [Fact]
    public void TC30_BR10_hien_thuc_chi_phu_thuoc_hai_repo_khong_co_IDataFilter_hay_ICurrentTenant__khong_tat_loc_khong_Change()
    {
        var thamSo = typeof(OrderShippingDirectory).GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .Single().GetParameters().Select(p => p.ParameterType).ToArray();

        Assert.Equal(
            [typeof(IRepository<Order, Guid>), typeof(IRepository<OrderLine, Guid>)],
            thamSo); // không có IDataFilter/ICurrentTenant ⇒ không thể tắt bộ lọc hay đổi tenant (D-514 ⑥)
    }
}
