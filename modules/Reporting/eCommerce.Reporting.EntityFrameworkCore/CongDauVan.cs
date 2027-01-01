using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// Hiện thực <see cref="ICongDauVan"/> trên kết nối và giao dịch của UoW hiện tại, khuôn <see cref="CongDocAnhTon"/>
/// (`REP-003-arch` §5.7.4). `xmin` là giao dịch ghi bản hiện tại của dòng, nên sửa dòng mà giữ nguyên số vẫn đổi dấu vân.
/// </summary>
public class CongDauVan : ICongDauVan, ITransientDependency
{
    /// <summary>Hai câu thay vì `IS NOT DISTINCT FROM`: PostgreSQL không đi index với phép so đó.</summary>
    private sealed record CauDauVan(BangDauVan Bang, string CauHost, string CauTenant);

    private static readonly CauDauVan AnhTon = Cau(BangDauVan.AnhTon, "RptInventoryDailySnapshots", "BusinessDate");
    private static readonly CauDauVan FactBan = Cau(BangDauVan.FactBan, "RptFactSalesLines", "BusinessDate");
    private static readonly CauDauVan OGop = Cau(BangDauVan.OGop, "RptAggDailySales", "BusinessDate");
    private static readonly CauDauVan OKenh = Cau(BangDauVan.OKenh, "RptChannelDailyPerformance", "BusinessDate");
    private static readonly CauDauVan VongQuay = Cau(BangDauVan.VongQuay, "RptInventoryTurnover", "PeriodEnd");

    private readonly IRepository<RptInventoryDailySnapshot, Guid> _anh;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;

    public CongDauVan(IRepository<RptInventoryDailySnapshot, Guid> anh, IUnitOfWorkManager uow, ICurrentTenant tenant)
    {
        _anh = anh;
        _uow = uow;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DauVanO>> DocAsync(PhamViDauVan phamVi, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(phamVi);

        if (_uow.Current is null)
        {
            throw new InvalidOperationException("Đọc dấu vân phải chạy trong một UoW.");
        }

        var db = (await _anh.GetDbContextAsync()).Database;
        var tuMo = db.GetDbConnection().State != ConnectionState.Open;

        if (tuMo)
        {
            await db.OpenConnectionAsync(ct);
        }

        try
        {
            var o = new List<DauVanO>();

            await DocMotBangAsync(db, FactBan, phamVi.TuFact, phamVi.Den, o, ct);
            await DocMotBangAsync(db, OGop, phamVi.Tu, phamVi.Den, o, ct);

            if (phamVi.CoRep003)
            {
                await DocMotBangAsync(db, AnhTon, phamVi.TuAnhTon, phamVi.Den, o, ct);
                await DocMotBangAsync(db, OKenh, phamVi.Tu, phamVi.Den, o, ct);
                await DocMotBangAsync(db, VongQuay, phamVi.Tu, phamVi.Den, o, ct);
            }

            return o;
        }
        finally
        {
            if (tuMo)
            {
                await db.CloseConnectionAsync();
            }
        }
    }

    private async Task DocMotBangAsync(
        DatabaseFacade db, CauDauVan cau, DateOnly tu, DateOnly den, List<DauVanO> o, CancellationToken ct)
    {
        await using var lenh = db.GetDbConnection().CreateCommand();

        lenh.Transaction = db.CurrentTransaction?.GetDbTransaction();
        lenh.CommandText = _tenant.Id is null ? cau.CauHost : cau.CauTenant;

        if (db.GetCommandTimeout() is { } han)
        {
            lenh.CommandTimeout = han;
        }

        Them(lenh, "tu", DbType.Date, tu);
        Them(lenh, "den", DbType.Date, den);

        if (_tenant.Id is { } id)
        {
            Them(lenh, "tenant", DbType.Guid, id);
        }

        await using var doc = await lenh.ExecuteReaderAsync(ct);

        while (await doc.ReadAsync(ct))
        {
            o.Add(new DauVanO(cau.Bang, doc.GetFieldValue<DateOnly>(0), doc.GetInt64(1), doc.GetDecimal(2)));
        }
    }

    private static CauDauVan Cau(BangDauVan bang, string ten, string cotNgay)
    {
        return new CauDauVan(bang, Dung("\"TenantId\" IS NULL"), Dung("\"TenantId\" = @tenant"));

        string Dung(string locTenant) => $"""
            SELECT "{cotNgay}", count(*), sum(uuid_hash_extended("Id", xmin::text::bigint))
            FROM "{ten}"
            WHERE {locTenant} AND "{cotNgay}" BETWEEN @tu AND @den
            GROUP BY 1
            """;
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
