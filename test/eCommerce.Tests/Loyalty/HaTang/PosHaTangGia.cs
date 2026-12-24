using eCommerce.Inventory;
using eCommerce.Application.Contracts.Pos;
using eCommerce.Application.Pos;
using eCommerce.Pos;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Linq;
using Volo.Abp.Security.Claims;
using Volo.Abp.Timing;
using Volo.Abp.Users;

namespace eCommerce.Loyalty.Tests.HaTang;

/// <summary>
/// **CỔNG ĐIỂM THƯỞNG GIẢ** (`ILoyaltyEarnGateway`) cho test tầng app service `Pos` (`LOY-001` lát 2b-4): ghi lại MỌI lời gọi A1/A2/A3 và
/// trả kết quả cấu hình được — để khẳng định Pos truyền đúng tham số và đúng LÚC (không gọi ở nhánh idempotent…).
/// </summary>
internal sealed class CongDiemGia : ILoyaltyEarnGateway
{
    public List<GhiNhanDiemBanLeInput> A1 { get; } = [];

    public List<HuyDiemBanLeInput> A2 { get; } = [];

    public List<(Guid? KhachId, Guid HoaDonId, Guid PhieuId, decimal T, decimal V, decimal VTruoc, decimal TienHangTra, decimal NoGiam, string Nguon)> A3 { get; } = [];

    public Func<GhiNhanDiemBanLeInput, KetQuaDiemBanLe> KetQuaA1 { get; set; } = i => new KetQuaDiemBanLe(i.CustomerId is null ? 0m : 12.5m, 0m, null, null);

    public Func<KetQuaDaoDiem> KetQuaA3 { get; set; } = () => new KetQuaDaoDiem(10m, 7m);

    public Exception? NemA1 { get; set; }

    public Exception? NemA3 { get; set; }

    public List<(Guid? KhachId, Guid DonId, decimal TienHang, decimal DiemSuDung, decimal NoTang, string Nguon)> B1 { get; } = [];

    public List<(Guid? KhachId, Guid DonId, Guid PhieuId, decimal T, decimal V, decimal VTruoc, decimal NoGiam, string Nguon)> B2 { get; } = [];

    public Exception? NemB1 { get; set; }

    public Exception? NemB2 { get; set; }

    public int TongSoLanGoi => A1.Count + A2.Count + A3.Count + B1.Count + B2.Count;

    public Task<KetQuaDiemBanLe> GhiNhanDiemHoaDonBanLeAsync(GhiNhanDiemBanLeInput input)
    {
        A1.Add(input);
        return NemA1 is not null ? throw NemA1 : Task.FromResult(KetQuaA1(input));
    }

    public Task<KetQuaHuyDiemBanLe> HuyDiemHoaDonBanLeAsync(HuyDiemBanLeInput input)
    {
        A2.Add(input);
        return Task.FromResult(new KetQuaHuyDiemBanLe(0m, 0m));
    }

    public Task<KetQuaDaoDiem> GhiNhanDaoDiemTraHangBanLeAsync(
        Guid? customerId, Guid retailBillId, Guid retailReturnId, decimal t, decimal v, decimal vTruoc, decimal tienHangTra, decimal noGiam, string nguon)
    {
        A3.Add((customerId, retailBillId, retailReturnId, t, v, vTruoc, tienHangTra, noGiam, nguon));
        return NemA3 is not null ? throw NemA3 : Task.FromResult(KetQuaA3());
    }

    public Task<KetQuaDiemDonHang> GhiNhanDiemDonHangAsync(
        Guid? customerId, Guid orderId, decimal tienHang, decimal diemSuDung, decimal noTang, string nguon)
    {
        B1.Add((customerId, orderId, tienHang, diemSuDung, noTang, nguon));
        return NemB1 is not null ? throw NemB1 : Task.FromResult(new KetQuaDiemDonHang(0m, 0m, null, null));
    }

    public Task<KetQuaDaoDiem> GhiNhanDaoDiemTraHangAsync(
        Guid? customerId, Guid orderId, Guid returnId, decimal t, decimal v, decimal vTruoc, decimal noGiam, string nguon)
    {
        B2.Add((customerId, orderId, returnId, t, v, vTruoc, noGiam, nguon));
        return NemB2 is not null ? throw NemB2 : Task.FromResult(new KetQuaDaoDiem(0m, 0m));
    }
}

/// <summary>`IPosStockGateway` giả: đếm xuất/nhập; có thể NÉM khi xuất.</summary>
internal sealed class KhoPosGia : IPosStockGateway
{
    public List<(string Number, IReadOnlyCollection<PosStockLine> Dong)> Xuat { get; } = [];

    public List<(string Number, IReadOnlyCollection<PosStockLine> Dong)> Nhap { get; } = [];

    public Exception? NemKhiXuat { get; set; }

    public Task<Guid> XuatBanLeAsync(Guid warehouseId, string number, string retailBillNumber, IReadOnlyCollection<PosStockLine> lines, DateTime atUtc, string? note = null)
    {
        Xuat.Add((number, lines));
        return NemKhiXuat is not null ? throw NemKhiXuat : Task.FromResult(Guid.NewGuid());
    }

    public Task<Guid> NhapHangTraAsync(Guid warehouseId, string number, string retailBillNumber, IReadOnlyCollection<PosStockLine> lines, DateTime atUtc, string? note = null)
    {
        Nhap.Add((number, lines));
        return Task.FromResult(Guid.NewGuid());
    }
}

/// <summary>`ILoggerFactory` trả MỘT logger ghi lại cho mọi category.</summary>
internal sealed class NhaMayLog(ILogger logger) : ILoggerFactory
{
    public ILogger CreateLogger(string categoryName) => logger;

    public void AddProvider(ILoggerProvider provider)
    {
    }

    public void Dispose()
    {
    }
}

internal sealed class DongHoGia : IClock
{
    public DateTime Now { get; set; } = LoyaltyTestKit.Now;
    public DateTimeKind Kind => DateTimeKind.Utc;
    public bool SupportsMultipleTimezone => false;
    public DateTime Normalize(DateTime dateTime) => dateTime;
    public DateTime ConvertToUserTime(DateTime utcDateTime) => utcDateTime;
    public DateTimeOffset ConvertToUserTime(DateTimeOffset dateTimeOffset) => dateTimeOffset;
    public DateTime ConvertToUtc(DateTime dateTime) => dateTime;
}

/// <summary>Môi trường dựng `RetailBillAppService`/`RetailReturnAppService` bằng `new` + repo in-memory + cổng điểm/kho giả (khuôn `D-229`).</summary>
internal sealed class MoiTruongPos
{
    public RepoLoy<RetailBill> HoaDon { get; } = new();
    public RepoLoy<RetailBillLine> DongHoaDon { get; } = new();
    public RepoLoy<RetailBillPayment> ThanhToan { get; } = new();
    public RepoLoy<CashSession> Ca { get; } = new();
    public RepoLoy<RetailReturn> PhieuTra { get; } = new();
    public RepoLoy<RetailReturnLine> DongTra { get; } = new();

    public CongDiemGia Cong { get; } = new();
    public KhoPosGia Kho { get; } = new();
    public LogGhi<RetailBillAppService> Log { get; } = new();
    public DongHoGia Dong { get; } = new();
    public Guid KhoId { get; } = Guid.NewGuid();
    public RetailBillAppService Ban { get; }
    public RetailReturnAppService Tra { get; }

    public MoiTruongPos()
    {
        Ca.Them(new CashSession(Guid.NewGuid(), "CA-QA-1", KhoId, null, 0m, LoyaltyTestKit.Now));

        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(new NhaMayLog(Log)); // `ApplicationService.Logger` lấy từ `ILoggerFactory`, KHÔNG từ `ILogger` đăng ký
        services.AddSingleton<IClock>(Dong);
        services.AddSingleton<Volo.Abp.Guids.IGuidGenerator>(new GuidLoy());
        services.AddSingleton<ILogger>(Log);
        services.AddSingleton<IAsyncQueryableExecuter>(new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()));
        services.AddSingleton<ICurrentPrincipalAccessor, ThreadCurrentPrincipalAccessor>();
        services.AddTransient<ICurrentUser, CurrentUser>();
        var sp = services.BuildServiceProvider();

        Ban = new RetailBillAppService(HoaDon, DongHoaDon, ThanhToan, Ca, Kho, PhieuTra, Cong, phamVi: null!)
        {
            LazyServiceProvider = new AbpLazyServiceProvider(sp),
        };
        Tra = new RetailReturnAppService(PhieuTra, DongTra, HoaDon, DongHoaDon, Ca, Kho, Cong)
        {
            LazyServiceProvider = new AbpLazyServiceProvider(sp),
        };
    }

    public static CreateRetailBillDto Don(
        Guid khoId, Guid? khach, IEnumerable<(string Sku, decimal Sl, decimal Gia, decimal Ck)> dong,
        decimal ckHoaDon = 0m, decimal diemEarnClient = 0m, decimal daTra = -1m, Guid? clientBillId = null)
    {
        var lines = dong.Select(d => new CreateRetailBillLineDto { Sku = d.Sku, Quantity = d.Sl, UnitPrice = d.Gia, DiscountAmount = d.Ck }).ToList();
        var tong = lines.Sum(l => l.Quantity * l.UnitPrice - l.DiscountAmount) - ckHoaDon;
        var thu = daTra < 0m ? tong : daTra;
        return new CreateRetailBillDto
        {
            ClientBillId = clientBillId ?? Guid.NewGuid(),
            WarehouseId = khoId,
            CustomerId = khach,
            DiscountAmount = ckHoaDon,
            PointsEarned = diemEarnClient,
            DueDateUtc = thu < tong ? LoyaltyTestKit.Now.AddDays(7) : null,
            Lines = lines,
            Payments = thu > 0m ? [new CreateRetailBillPaymentDto { Method = RetailPaymentMethod.Cash, Amount = thu }] : [],
        };
    }
}
