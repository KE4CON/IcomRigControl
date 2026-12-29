using System;
using System.IO;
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
}
