using System;
using Microsoft.Data.Sqlite;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Guards the SQLitePCLRaw.lib.e_sqlite3 pin (CLAUDE.md "NuGet Packages"; KE4CON Engineering Standard,
/// STACK-DOTNET "Packages"): Microsoft.Data.Sqlite on its own pulls a native SQLite vulnerable to
/// CVE-2025-6965 (fixed in SQLite 3.50.2). If the pin is ever lost, this test fails.
/// </summary>
public class NativeSqliteVersionTests
{
    [Fact]
    public void Loaded_native_sqlite_is_not_vulnerable_to_CVE_2025_6965()
    {
        using var conn = new SqliteConnection("Data Source=:memory:");
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT sqlite_version()";
        var version = Version.Parse((string)cmd.ExecuteScalar()!);
        Assert.True(version >= new Version(3, 50, 2),
            $"Loaded SQLite {version} is vulnerable to CVE-2025-6965; check the SQLitePCLRaw.lib.e_sqlite3 pin.");
    }
}
