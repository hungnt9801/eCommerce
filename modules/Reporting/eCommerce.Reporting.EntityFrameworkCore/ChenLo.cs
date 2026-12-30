using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>Một cột của câu chèn lô: tên cột, kiểu PostgreSQL của phần tử và cách lấy mảng giá trị của một lô.</summary>
internal sealed record CotChen<T>(string Ten, string KieuPg, Func<T[], Array> Lay);

/// <summary>
/// Thân chung chèn theo lô bằng <c>INSERT … FROM unnest(…)</c> trên kết nối và giao dịch của `DbContext` đang mở
/// (`REP-003-arch` §5.3, `D-744`). Không phát sự kiện entity của ABP; bảng dùng nó phải xét lại điều kiện ở §5.3.
/// </summary>
internal static class ChenLo
{
    public const int CoLo = 10_000;

    /// <summary>Cột tenant do thân chung tự ghi từ <see cref="ICurrentTenant"/>, không nằm trong mảng cột.</summary>
    public const string CotTenant = "TenantId";

    /// <param name="bang">Hằng tên bảng trong code, không nhận dữ liệu người dùng.</param>
    /// <param name="cacCot">Mọi cột trừ <see cref="CotTenant"/>; tên và kiểu là hằng trong code.</param>
    public static async Task ChenAsync<T>(
        IUnitOfWorkManager uow,
        ICurrentTenant tenant,
        Func<Task<DbContext>> layDb,
        string bang,
        IReadOnlyList<CotChen<T>> cacCot,
        IReadOnlyList<T> dong,
        CancellationToken ct)
        where T : class, IMultiTenant
    {
        ArgumentNullException.ThrowIfNull(dong);

        // Chèn ngoài giao dịch thì lô sau hỏng không lùi được lô trước lẫn lệnh xoá ô ⇒ fail-closed.
        if (uow.Current is not { Options.IsTransactional: true })
        {
            throw new InvalidOperationException("Chèn lô phải chạy trong UoW transactional.");
        }

        var db = await layDb();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Chèn lô: DbContext không có giao dịch đang mở.");
        }

        // SQL thẳng không qua bộ lọc tenant: đây là hàng rào thay thế, kiểm MỌI dòng trước lô đầu tiên.
        var tenantId = tenant.Id;

        if (dong.Any(x => x.TenantId != tenantId))
        {
            throw new InvalidOperationException($"Chèn lô vào {bang}: có dòng không thuộc tenant hiện tại.");
        }

        if (dong.Count == 0)
        {
            return;
        }

        var cau = DungCau(bang, cacCot);

        foreach (var lo in dong.Chunk(CoLo))
        {
            var daChen = await db.Database.ExecuteSqlRawAsync(cau, ThamSo(db, tenantId, cacCot, lo), ct);

            if (daChen != lo.Length)
            {
                throw new InvalidOperationException($"Chèn lô vào {bang}: DB báo {daChen} dòng, lô có {lo.Length}.");
            }
        }
    }

    private static string DungCau<T>(string bang, IReadOnlyList<CotChen<T>> cacCot)
    {
        var tenCot = string.Join(", ", cacCot.Select(x => $"\"{x.Ten}\""));
        var mang = string.Join(", ", cacCot.Select((x, i) => $"@p{i}::{x.KieuPg}[]"));

        return $"""
            INSERT INTO "{bang}" ("{CotTenant}", {tenCot})
            SELECT @tenant::uuid, t.* FROM unnest({mang}) AS t
            """;
    }

    /// <summary>Tham số tạo từ chính kết nối của `DbContext` nên dự án này không phải tham chiếu gói Npgsql.</summary>
    private static List<object> ThamSo<T>(DbContext db, Guid? tenantId, IReadOnlyList<CotChen<T>> cacCot, T[] lo)
    {
        using var mau = db.Database.GetDbConnection().CreateCommand();

        DbParameter Tao(string ten, object giaTri)
        {
            var thamSo = mau.CreateParameter();
            thamSo.ParameterName = ten;
            thamSo.Value = giaTri;

            return thamSo;
        }

        var tenantThamSo = Tao("tenant", (object?)tenantId ?? DBNull.Value);
        tenantThamSo.DbType = DbType.Guid;

        var ketQua = new List<object>(cacCot.Count + 1) { tenantThamSo };
        ketQua.AddRange(cacCot.Select((x, i) => Tao($"p{i}", x.Lay(lo))));

        return ketQua;
    }
}
