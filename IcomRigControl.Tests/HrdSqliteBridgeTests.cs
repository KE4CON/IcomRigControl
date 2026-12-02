using System;
using System.IO;
using System.Threading.Tasks;
using IcomRigControl.Services;
using Microsoft.Data.Sqlite;
using Xunit;

namespace IcomRigControl.Tests;

public class HrdSqliteBridgeTests
{
    private static string CreateTempHrdDatabase(bool withCorrectSchema)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        using var connection = new SqliteConnection($"Data Source={path}");
        connection.Open();

        if (withCorrectSchema)
        {
            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE TABLE_HRD_CONTACTS_V01 (
                    col_call TEXT,
                    col_time_on TEXT,
                    col_qso_date TEXT,
                    col_mode TEXT,
                    col_band TEXT,
                    col_freq TEXT
                );";
            cmd.ExecuteNonQuery();
        }
        else
        {
            // A database that exists but has the wrong / no matching table
            var cmd = connection.CreateCommand();
            cmd.CommandText = "CREATE TABLE SomeOtherTable (id INTEGER);";
            cmd.ExecuteNonQuery();
        }

        return path;
    }

    // The HRD v6.9/6.10 Logbook rewrite: the contacts table is TABLE_HRD_CONTACTS_V07
    // (not _V01), the columns are UPPERCASE (COL_CALL, not col_call), and the file is
    // .hrdsql. This reproduces that real schema so we prove the bridge discovers the
    // versioned table and that the case-insensitive column queries still read it.
    private static string CreateV07HrdDatabase()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".hrdsql");
        using var connection = new SqliteConnection($"Data Source={path}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE TABLE_HRD_CONTACTS_V07 (
                COL_PRIMARY_KEY INTEGER PRIMARY KEY,
                COL_CALL TEXT,
                COL_TIME_ON TEXT,
                COL_QSO_DATE TEXT,
                COL_MODE TEXT,
                COL_BAND TEXT,
                COL_FREQ TEXT,
                COL_GRIDSQUARE TEXT,
                COL_STATE TEXT
            );";
        cmd.ExecuteNonQuery();
        return path;
    }

    [Fact]
    public void IsAvailable_DatabaseFileMissing_ReturnsFalse()
    {
        var bridge = new HrdSqliteBridge(@"C:\this\path\does\not\exist.db");
        Assert.False(bridge.IsAvailable());
    }

    [Fact]
    public void IsAvailable_DatabaseExistsButWrongSchema_ReturnsFalse()
    {
        var dbPath = CreateTempHrdDatabase(withCorrectSchema: false);
        try
        {
            var bridge = new HrdSqliteBridge(dbPath);
            Assert.False(bridge.IsAvailable());
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(dbPath);
        }
    }

    [Fact]
    public void IsAvailable_DatabaseExistsWithCorrectSchema_ReturnsTrue()
    {
        var dbPath = CreateTempHrdDatabase(withCorrectSchema: true);
        try
        {
            var bridge = new HrdSqliteBridge(dbPath);
            Assert.True(bridge.IsAvailable());
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(dbPath);
        }
    }

    [Fact]
    public async Task WriteQsoAsync_ValidDatabase_InsertsRow()
    {
        var dbPath = CreateTempHrdDatabase(withCorrectSchema: true);
        try
        {
            var bridge = new HrdSqliteBridge(dbPath);
            var qso = new QsoRecord("W1AW", 14.074, "20M", "USB", DateTime.UtcNow, "59", "59");

            var result = await bridge.WriteQsoAsync(qso);

            Assert.True(result);

            using var connection = new SqliteConnection($"Data Source={dbPath}");
            connection.Open();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT col_call FROM TABLE_HRD_CONTACTS_V01";
            var call = cmd.ExecuteScalar() as string;
            Assert.Equal("W1AW", call);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(dbPath);
        }
    }

    [Fact]
    public async Task WriteQsoAsync_DatabaseMissing_ReturnsFalseWithoutThrowing()
    {
        var bridge = new HrdSqliteBridge(@"C:\this\path\does\not\exist.db");
        var qso = new QsoRecord("W1AW", 14.074, "20M", "USB", DateTime.UtcNow, "59", "59");

        var result = await bridge.WriteQsoAsync(qso);

        Assert.False(result);
    }

    [Fact]
    public async Task WriteQsoAsync_WrongSchema_ReturnsFalseWithoutThrowingOrCorrupting()
    {
        var dbPath = CreateTempHrdDatabase(withCorrectSchema: false);
        try
        {
            var bridge = new HrdSqliteBridge(dbPath);
            var qso = new QsoRecord("W1AW", 14.074, "20M", "USB", DateTime.UtcNow, "59", "59");

            var result = await bridge.WriteQsoAsync(qso);

            Assert.False(result);

            // Confirm the original (unrelated) table is untouched
            using var connection = new SqliteConnection($"Data Source={dbPath}");
            connection.Open();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM SomeOtherTable";
            var count = (long)cmd.ExecuteScalar()!;
            Assert.Equal(0, count);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(dbPath);
        }
    }

    // ── HRD v6.9/6.10 rewrite regression (TABLE_HRD_CONTACTS_V07, UPPERCASE columns) ──

    [Fact]
    public void IsAvailable_V07RewriteSchema_ReturnsTrue()
    {
        // Before the fix the bridge hardcoded TABLE_HRD_CONTACTS_V01 and found nothing
        // on a v6.10 database, so HRD features went dark. It must now discover V07.
        var dbPath = CreateV07HrdDatabase();
        try
        {
            var bridge = new HrdSqliteBridge(dbPath);
            Assert.True(bridge.IsAvailable());
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(dbPath);
        }
    }

    [Fact]
    public async Task WriteThenRead_V07RewriteSchema_RoundTrips()
    {
        var dbPath = CreateV07HrdDatabase();
        try
        {
            var bridge = new HrdSqliteBridge(dbPath);
            var qso = new QsoRecord("K1ABC", 14.074, "20M", "USB", DateTime.UtcNow, "59", "59");

            Assert.True(await bridge.WriteQsoAsync(qso));

            // Add grid + state directly so the richest ReadWorked query path is exercised.
            using (var conn = new SqliteConnection($"Data Source={dbPath}"))
            {
                conn.Open();
                var upd = conn.CreateCommand();
                upd.CommandText = "UPDATE TABLE_HRD_CONTACTS_V07 SET COL_GRIDSQUARE='FN31', COL_STATE='CT' WHERE COL_CALL='K1ABC'";
                upd.ExecuteNonQuery();
            }

            var worked = await bridge.ReadWorkedAsync();
            Assert.Single(worked);
            Assert.Equal("K1ABC", worked[0].Call);
            Assert.Equal("20M", worked[0].Band);
            Assert.Equal("FN31", worked[0].Grid);
            Assert.Equal("CT", worked[0].State);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(dbPath);
        }
    }
}