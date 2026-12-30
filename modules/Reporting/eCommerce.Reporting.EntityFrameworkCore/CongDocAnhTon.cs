using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// Hiện thực <see cref="ICongDocAnhTon"/> bằng `DbDataReader` trên kết nối của `DbContext` hiện tại (`REP-003-arch` §5.6).
/// Không đòi giao dịch; có giao dịch đang mở thì đọc trong đó.
/// </summary>
public class CongDocAnhTon : ICongDocAnhTon, ITransientDependency
{
    // Hai câu hằng thay vì `IS NOT DISTINCT FROM`: PostgreSQL không đi index với phép so đó.
    private const string CauHost = """
        SELECT "WarehouseId", "Sku", "ClosingOnHand", "ClosingReserved", "ClosingAvailable", "InventoryValueAmount"
        FROM "RptInventoryDailySnapshots"
        WHERE "TenantId" IS NULL AND "BusinessDate" = @ngay
        """;

    private const string CauTenant = """
        SELECT "WarehouseId", "Sku", "ClosingOnHand", "ClosingReserved", "ClosingAvailable", "InventoryValueAmount"
        FROM "RptInventoryDailySnapshots"
        WHERE "TenantId" = @tenant AND "BusinessDate" = @ngay
        """;

    private readonly IRepository<RptInventoryDailySnapshot, Guid> _anh;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;

    public CongDocAnhTon(IRepository<RptInventoryDailySnapshot, Guid> anh, IUnitOfWorkManager uow, ICurrentTenant tenant)
    {
        _anh = anh;
        _uow = uow;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DongAnhTon>> DocNgayAsync(DateOnly ngay, CancellationToken ct = default)
    {
        if (_uow.Current is null)
        {
            throw new InvalidOperationException("Đọc ảnh tồn phải chạy trong một UoW.");
        }

        var tenantId = _tenant.Id;
        var db = (await _anh.GetDbContextAsync()).Database;
        var ketNoi = db.GetDbConnection();
        var tuMo = ketNoi.State != ConnectionState.Open;

        if (tuMo)
        {
            await db.OpenConnectionAsync(ct);
        }

        try
        {
            await using var lenh = ketNoi.CreateCommand();

            lenh.Transaction = db.CurrentTransaction?.GetDbTransaction();
            lenh.CommandText = tenantId is null ? CauHost : CauTenant;

            if (db.GetCommandTimeout() is { } han)
            {
                lenh.CommandTimeout = han;
            }

            Them(lenh, "ngay", DbType.Date, ngay);

            if (tenantId is { } id)
            {
                Them(lenh, "tenant", DbType.Guid, id);
            }

            var dong = new List<DongAnhTon>();
            await using var doc = await lenh.ExecuteReaderAsync(ct);

            while (await doc.ReadAsync(ct))
            {
                dong.Add(new DongAnhTon(
                    doc.GetGuid(0),
                    doc.GetString(1),
                    doc.GetDecimal(2),
                    doc.GetDecimal(3),
                    doc.GetDecimal(4),
                    doc.IsDBNull(5) ? null : doc.GetDecimal(5)));
            }

            return dong;
        }
        finally
        {
            if (tuMo)
            {
                await db.CloseConnectionAsync();
            }
        }
    }

    private static void Them(DbCommand lenh, string ten, DbType kieu, object giaTri)
    {
        var thamSo = lenh.CreateParameter();
        thamSo.ParameterName = ten;
        thamSo.DbType = kieu;
        thamSo.Value = giaTri;
        lenh.Parameters.Add(thamSo);
    }
}
