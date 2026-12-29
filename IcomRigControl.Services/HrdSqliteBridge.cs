using System.Globalization;
using System.Text.RegularExpressions;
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

    /// Columns a contact cannot be written without.
    private static readonly string[] RequiredColumns =
        { "COL_CALL", "COL_QSO_DATE", "COL_TIME_ON", "COL_FREQ", "COL_BAND", "COL_MODE" };

    private const string PrimaryKeyColumn = "COL_PRIMARY_KEY";
    private const string FirstIsoFormatTable = "TABLE_HRD_CONTACTS_V07";

    /// How long to wait for HRD to finish with its own database before giving up, in seconds.
    private const int BusyTimeoutSeconds = 5;

    /// Writes a single QSO into HRD's database. Never throws, and never the reason a QSO goes
    /// unrecorded (the local QsoLogger already has it, per the Core Design Principle).
    ///
    /// FORMAT: grounded on HRD Software's own Logbook Validator page
    /// (utilities.hamradiodeluxe.com/HRD_Logbook_Validator.html, read 2026-12-29), whose code
    /// says "SQLite dates are stored as YYYY-MM-DD, times as HH:MM:SS" and reads COL_FREQ as a
    /// whole number of Hz. Second, community source: Cloudlog's table of the same name keeps
    /// COL_FREQ as a bigint. That is the v6.9+ table (V07). Older tables stored date and time
    /// differently, so nothing is written to those; and when the log already holds contacts,
    /// the newest must be in this format too, otherwise nothing is written.
    ///
    /// Blocking (SQLite has no true async I/O): call it off the UI thread.
    public HrdWriteResult WriteQso(QsoRecord qso)
    {
        try
        {
            if (!File.Exists(_databasePath))
                return new(HrdWriteStatus.Failed, "the HRD logbook file was not found");

            // ReadWrite, not the default ReadWriteCreate: never create a file at HRD's path.
            // No pooling, so HRD's file is not held open between contacts.
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = _databasePath,
                Mode = SqliteOpenMode.ReadWrite,
                Pooling = false,
                DefaultTimeout = BusyTimeoutSeconds,
            }.ToString());
            connection.Open();

            string? table = FindContactsTable(connection);
            if (table is null)
                return new(HrdWriteStatus.Failed, "no HRD contacts table in that file");
            if (!table.StartsWith("TABLE_HRD_CONTACTS_V", StringComparison.OrdinalIgnoreCase)
                || string.Compare(table, FirstIsoFormatTable, StringComparison.OrdinalIgnoreCase) < 0)
                return new(HrdWriteStatus.Failed, "this logbook is from an HRD older than 6.9, which is read only here");

            // One write transaction covers the checks and the insert, so HRD cannot change the
            // log in between.
            using var transaction = connection.BeginTransaction(deferred: false);

            if (CheckLayout(connection, transaction, table, out var columns) is { } layoutProblem)
                return new(HrdWriteStatus.Failed, layoutProblem);
            if (CheckNewestContact(connection, transaction, table, out bool lowercaseBands) is { } formatProblem)
                return new(HrdWriteStatus.Failed, formatProblem);

            string date = qso.DateTimeUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string time = qso.DateTimeUtc.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            string? band = qso.Band == "UNKNOWN" ? null : lowercaseBands ? qso.Band.ToLowerInvariant() : qso.Band;

            // The contact may already be there: another link (QSO broadcast, JTAlert) can log it too.
            using (var find = connection.CreateCommand())
            {
                find.Transaction = transaction;
                find.CommandText = $"SELECT COUNT(*) FROM {table} WHERE upper(COL_CALL) = @call " +
                    "AND COL_QSO_DATE = @date AND substr(COL_TIME_ON, 1, 5) = @minute " +
                    "AND upper(COL_MODE) = @mode AND upper(coalesce(COL_BAND, '')) = @band";
                find.Parameters.AddWithValue("@call", qso.Callsign.ToUpperInvariant());
                find.Parameters.AddWithValue("@date", date);
                find.Parameters.AddWithValue("@minute", time[..5]);
                find.Parameters.AddWithValue("@mode", qso.Mode.ToUpperInvariant());
                find.Parameters.AddWithValue("@band", (band ?? "").ToUpperInvariant());
                if (Convert.ToInt64(find.ExecuteScalar(), CultureInfo.InvariantCulture) > 0)
                    return new(HrdWriteStatus.AlreadyThere, null);
            }

            var values = new Dictionary<string, object?>
            {
                ["COL_CALL"] = qso.Callsign,
                ["COL_QSO_DATE"] = date,
                ["COL_TIME_ON"] = time,
                ["COL_FREQ"] = (long)Math.Round(qso.FrequencyMHz * 1_000_000),
                ["COL_BAND"] = band,
                ["COL_MODE"] = qso.Mode,
                ["COL_RST_SENT"] = qso.RstSent,
                ["COL_RST_RCVD"] = qso.RstReceived,
                ["COL_NAME"] = qso.Name,
                ["COL_GRIDSQUARE"] = qso.GridSquare,
                ["COL_STATE"] = qso.State,
                ["COL_NOTES"] = qso.Notes,
            };
            // Only boxes that are filled in and that this HRD version has a column for.
            var used = values.Where(v => columns.Contains(v.Key) && v.Value is not (null or "")).ToList();

            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = $"INSERT INTO {table} ({string.Join(", ", used.Select(v => v.Key))}) " +
                                 $"VALUES ({string.Join(", ", used.Select(v => "@" + v.Key))})";
            foreach (var (name, value) in used) insert.Parameters.AddWithValue("@" + name, value);
            insert.ExecuteNonQuery();
            transaction.Commit();
            return new(HrdWriteStatus.Added, null);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode is 5 or 6) // SQLITE_BUSY, SQLITE_LOCKED
        {
            return new(HrdWriteStatus.Failed, "HRD was busy with its logbook");
        }
        catch (Exception ex)
        {
            // Schema mismatch, disk error, etc. The transaction rolls back; HRD's log is as it was.
            return new(HrdWriteStatus.Failed, ex.Message);
        }
    }

    /// Copies HRD's logbook file with SQLite's own backup, which is safe while HRD has it open.
    /// Null when the copy was made, otherwise what went wrong. Never throws.
    public string? BackupTo(string backupPath)
    {
        try
        {
            if (!File.Exists(_databasePath)) return "the HRD logbook file was not found";
            using var source = new SqliteConnection($"Data Source={_databasePath};Mode=ReadOnly;Pooling=False");
            source.Open();
            using var target = new SqliteConnection($"Data Source={backupPath};Pooling=False");
            target.Open();
            source.BackupDatabase(target);
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    /// Null when the table has every needed column and numbers its own rows; otherwise the reason.
    private static string? CheckLayout(SqliteConnection connection, SqliteTransaction transaction,
        string table, out HashSet<string> columns)
    {
        columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool numbersRows = false;
        using var info = connection.CreateCommand();
        info.Transaction = transaction;
        info.CommandText = $"SELECT name, type, pk FROM pragma_table_info('{table}')";
        using var reader = info.ExecuteReader();
        while (reader.Read())
        {
            string name = reader.GetString(0);
            columns.Add(name);
            // SQLite fills in a missing key only for a column declared exactly INTEGER PRIMARY KEY.
            if (name.Equals(PrimaryKeyColumn, StringComparison.OrdinalIgnoreCase))
                numbersRows = reader.GetInt64(2) == 1
                    && reader.GetString(1).Equals("INTEGER", StringComparison.OrdinalIgnoreCase);
        }

        foreach (string needed in RequiredColumns)
            if (!columns.Contains(needed)) return $"this HRD version's logbook has no {needed} column";
        return numbersRows ? null : "this HRD version numbers its contacts in a way this program does not know";
    }

    /// Null when the log is empty or its newest complete contact is in the known format; otherwise the reason.
    private static string? CheckNewestContact(SqliteConnection connection, SqliteTransaction transaction,
        string table, out bool lowercaseBands)
    {
        lowercaseBands = false;
        using var newest = connection.CreateCommand();
        newest.Transaction = transaction;
        newest.CommandText = "SELECT CAST(COL_QSO_DATE AS TEXT), CAST(COL_TIME_ON AS TEXT), CAST(COL_FREQ AS TEXT), COL_BAND " +
            $"FROM {table} WHERE coalesce(COL_QSO_DATE, '') <> '' AND coalesce(COL_TIME_ON, '') <> '' " +
            $"AND coalesce(COL_FREQ, 0) <> 0 ORDER BY {PrimaryKeyColumn} DESC LIMIT 1";
        using var reader = newest.ExecuteReader();
        if (!reader.Read()) return null;

        bool known = Regex.IsMatch(reader.GetString(0), @"^\d{4}-\d{2}-\d{2}$")
            && Regex.IsMatch(reader.GetString(1), @"^\d{2}:\d{2}:\d{2}")
            && Regex.IsMatch(reader.GetString(2), @"^\d{6,}$");
        if (!known) return "the contacts already in it are stored in a way this program does not know";

        string band = reader.IsDBNull(3) ? "" : reader.GetString(3);
        lowercaseBands = band.Length > 0 && band == band.ToLowerInvariant();
        return null;
    }
}

public enum HrdWriteStatus { Added, AlreadyThere, Failed }

/// <summary>What happened to one contact sent to HRD Logbook; <c>Problem</c> is set only when it failed.</summary>
public sealed record HrdWriteResult(HrdWriteStatus Status, string? Problem);
