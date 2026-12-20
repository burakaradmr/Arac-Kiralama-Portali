using System.Data;
using System.Data.Common;
using CarRentalPortal.Data;
using CarRentalPortal.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CarRentalPortal.Services;

/// <summary>
/// Veritabani gezgini icin salt-okunur metaveri ve satir okuma servisi.
/// Keyfi SQL calistirmaz; yalnizca sys.tables listesindeki tablolardan TOP 50 satir okur.
/// </summary>
public class DatabaseInfoService
{
    private const int MaxRows = 50;
    private const int MaxCellLength = 160;
    private readonly AppDbContext _db;

    public DatabaseInfoService(AppDbContext db) => _db = db;

    public async Task<DatabaseOverviewViewModel> GetOverviewAsync()
    {
        var vm = new DatabaseOverviewViewModel();
        var conn = _db.Database.GetDbConnection();
        var wasClosed = conn.State != ConnectionState.Open;
        if (wasClosed) await conn.OpenAsync();

        try
        {
            vm.DataSource = conn.DataSource;
            vm.DatabaseName = conn.Database;

            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT @@VERSION, SUSER_SNAME()";
                await using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                {
                    vm.ServerVersion = (r.GetString(0) ?? "").Split('\n')[0].Trim();
                    vm.LoginName = r.IsDBNull(1) ? "-" : r.GetString(1);
                }
            }

            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
SELECT t.name, SUM(p.rows) AS row_count
FROM sys.tables t
JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0, 1)
GROUP BY t.name
ORDER BY t.name";
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    vm.Tables.Add(new DbTableInfoViewModel { Name = r.GetString(0), RowCount = r.IsDBNull(1) ? 0 : Convert.ToInt64(r.GetValue(1)) });
            }

            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId";
                try
                {
                    await using var r = await cmd.ExecuteReaderAsync();
                    while (await r.ReadAsync()) vm.Migrations.Add(r.GetString(0));
                }
                catch (DbException)
                {
                    vm.Migrations.Add("(migration tablosu okunamadi)");
                }
            }
        }
        finally
        {
            if (wasClosed) await conn.CloseAsync();
        }

        return vm;
    }

    /// <summary>Tablo adi sys.tables'tan dogrulanir; bulunamazsa null.</summary>
    public async Task<DbTableViewModel?> GetTableAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 128) return null;

        var conn = _db.Database.GetDbConnection();
        var wasClosed = conn.State != ConnectionState.Open;
        if (wasClosed) await conn.OpenAsync();

        try
        {
            string? realName = null;
            long total = 0;
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
SELECT t.name, SUM(p.rows)
FROM sys.tables t
JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0, 1)
WHERE t.name = @name
GROUP BY t.name";
                var p = cmd.CreateParameter();
                p.ParameterName = "@name";
                p.Value = name;
                cmd.Parameters.Add(p);
                await using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                {
                    realName = r.GetString(0);
                    total = r.IsDBNull(1) ? 0 : Convert.ToInt64(r.GetValue(1));
                }
            }

            if (realName is null) return null;

            var vm = new DbTableViewModel { Name = realName, TotalRows = total };
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = $"SELECT TOP {MaxRows} * FROM [{realName.Replace("]", "]]")}]";
                await using var r = await cmd.ExecuteReaderAsync();
                for (var i = 0; i < r.FieldCount; i++) vm.Columns.Add(r.GetName(i));

                // Identity'ye ait sır/otorizasyon kolonları gezginde maskelenir (hash, stamp, token).
                var mask = new bool[r.FieldCount];
                for (var i = 0; i < r.FieldCount; i++)
                {
                    var col = r.GetName(i);
                    mask[i] = col is "PasswordHash" or "SecurityStamp" or "ConcurrencyStamp" or "AuthenticatorKey"
                              || (realName == "AspNetUserTokens" && col == "Value");
                }

                while (await r.ReadAsync())
                {
                    var row = new List<string>(r.FieldCount);
                    for (var i = 0; i < r.FieldCount; i++)
                    {
                        if (mask[i]) { row.Add("•••"); continue; }
                        var value = r.IsDBNull(i) ? "NULL" : Convert.ToString(r.GetValue(i)) ?? "";
                        if (value.Length > MaxCellLength) value = value.Substring(0, MaxCellLength) + "…";
                        row.Add(value);
                    }
                    vm.Rows.Add(row);
                }
            }

            vm.ShownRows = vm.Rows.Count;
            return vm;
        }
        finally
        {
            if (wasClosed) await conn.CloseAsync();
        }
    }
}
