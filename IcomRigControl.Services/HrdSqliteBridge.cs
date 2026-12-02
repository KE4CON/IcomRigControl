using Microsoft.Data.Sqlite;

namespace IcomRigControl.Services;

/// <summary>
/// Best-effort direct read/write of HRD Logbook's SQLite database, so QSOs logged in
/// IcomRigControl appear in HRD Logbook, and HRD's worked history feeds award tracking
/// and "new one!" spot alerts — without a manual ADIF export/import step. This is a bonus
/// convenience layer on top of the always-reliable ADIF export path (Phase 8e) — never a
/// replacement for it, and it must never throw or corrupt HRD's live database.
///
/// HRD's schema is reverse-engineered, not officially documented, and it CHANGES between
/// versions: the v6.9/6.10 Logbook rewrite renamed the contacts table from
/// TABLE_HRD_CONTACTS_V01 to TABLE_HRD_CONTACTS_V07, uppercased the column names
/// (col_call -> COL_CALL), and changed the file extension to .hrdsql. So this bridge
/// DISCOVERS the versioned contacts table at runtime (newest TABLE_HRD_CONTACTS_Vnn) rather
/// than hardcoding a version, which keeps it working across HRD schema-version bumps. SQLite
/// identifiers are case-insensitive, so the lowercase col_* names in the queries below match
/// both the old lowercase and the new uppercase HRD columns. See CLAUDE.md Phase 8e.
/// </summary>
public class HrdSqliteBridge
{
    private readonly string _databasePath;

    public HrdSqliteBridge(string databasePath)
    {
        _databasePath = databasePath;
    }

    /// Finds HRD's contacts table in an open connection, or null if none is present.
    /// HRD versions the table (TABLE_HRD_CONTACTS_V01 .. _V07 .. and likely higher in future
    /// releases), so we take the newest versioned table; failing that, any table whose name
    /// contains CONTACT. The name comes from the database's own schema (sqlite_master), never
    /// from user input, so interpolating it into a query is safe.
    private static string? FindContactsTable(SqliteConnection connection)
    {
        var versioned = connection.CreateCommand();
        versioned.CommandText =
            "SELECT name FROM sqlite_master WHERE type='table' " +
            "AND upper(name) LIKE 'TABLE_HRD_CONTACTS_V%' ORDER BY name DESC LIMIT 1";
        if (versioned.ExecuteScalar() is string v && !string.IsNullOrWhiteSpace(v)) return v;

        var anyContacts = connection.CreateCommand();
        anyContacts.CommandText =
            "SELECT name FROM sqlite_master WHERE type='table' " +
            "AND upper(name) LIKE '%CONTACT%' ORDER BY name DESC LIMIT 1";
        return anyContacts.ExecuteScalar() as string;
    }

    /// Checks whether the HRD database file exists and contains a recognizable contacts
    /// table, without writing anything. Used to decide whether to offer this bridge at all.
    public bool IsAvailable()
    {
        try
        {
            if (!File.Exists(_databasePath)) return false;

            using var connection = new SqliteConnection($"Data Source={_databasePath};Mode=ReadOnly");
            connection.Open();
            return FindContactsTable(connection) != null;
        }
        catch
        {
            // Any failure (locked file, corrupt database, permissions,
            // unexpected schema) means "not available" — never throw.
            return false;
        }
    }

    /// Reads the worked contacts (call, band, grid, state) from HRD's log — used by award
    /// tracking and "new one!" spot alerts so they reflect the whole HRD history.
    /// Defensive: any schema/lock/read error yields an empty list, never a throw.
    public async Task<List<WorkedContact>> ReadWorkedAsync()
    {
        var result = new List<WorkedContact>();

        try
        {
            if (!File.Exists(_databasePath)) return result;

            using var connection = new SqliteConnection($"Data Source={_databasePath};Mode=ReadOnly");
            await connection.OpenAsync();

            string? table = FindContactsTable(connection);
            if (table is null) return result;

            // Prefer including grid + state; fall back progressively if columns are absent.
            foreach (string sql in new[]
            {
                $"SELECT col_call, col_band, col_gridsquare, col_state FROM {table}",
                $"SELECT col_call, col_band, col_gridsquare FROM {table}",
                $"SELECT col_call, col_band FROM {table}",
            })
            {
                try
                {
                    result.Clear();
                    var cmd = connection.CreateCommand();
                    cmd.CommandText = sql;
                    using var reader = await cmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        string call = reader.IsDBNull(0) ? "" : reader.GetString(0);
                        string band = reader.FieldCount > 1 && !reader.IsDBNull(1) ? reader.GetString(1) : "";
                        string? grid = reader.FieldCount > 2 && !reader.IsDBNull(2) ? reader.GetString(2) : null;
                        string? state = reader.FieldCount > 3 && !reader.IsDBNull(3) ? reader.GetString(3) : null;
                        if (!string.IsNullOrWhiteSpace(call)) result.Add(new WorkedContact(call, band, grid, state));
                    }
                    return result; // this query worked
                }
                catch { /* try the simpler query */ }
            }
        }
        catch { /* unreachable db etc. */ }

        return result;
    }

    /// Writes a single QSO into HRD's database. Returns false (never throws) if the database
    /// or a contacts table isn't found, or if the write fails for any reason — this bridge
    /// must never be the reason a QSO goes unrecorded (the local QsoLogger already has it per
    /// the Core Design Principle; this is purely a bonus convenience).
    public async Task<bool> WriteQsoAsync(QsoRecord qso)
    {
        try
        {
            if (!File.Exists(_databasePath)) return false;

            using var connection = new SqliteConnection($"Data Source={_databasePath}");
            await connection.OpenAsync();

            string? table = FindContactsTable(connection);
            if (table is null) return false;

            var cmd = connection.CreateCommand();
            cmd.CommandText = $@"
                INSERT INTO {table}
                    (col_call, col_time_on, col_qso_date, col_mode, col_band, col_freq)
                VALUES
                    (@call, @time_on, @qso_date, @mode, @band, @freq)";

            cmd.Parameters.AddWithValue("@call", qso.Callsign);
            cmd.Parameters.AddWithValue("@time_on", qso.DateTimeUtc.ToString("HHmm"));
            cmd.Parameters.AddWithValue("@qso_date", qso.DateTimeUtc.ToString("yyyyMMdd"));
            cmd.Parameters.AddWithValue("@mode", qso.Mode);
            cmd.Parameters.AddWithValue("@band", qso.Band);
            cmd.Parameters.AddWithValue("@freq", qso.FrequencyMHz.ToString("0.######"));

            await cmd.ExecuteNonQueryAsync();
            return true;
        }
        catch
        {
            // Schema mismatch, locked database, disk error, etc. — never
            // throw or risk corrupting HRD's live data.
            return false;
        }
    }
}
