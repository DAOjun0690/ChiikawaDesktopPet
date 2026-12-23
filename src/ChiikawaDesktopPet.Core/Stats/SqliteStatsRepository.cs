// src/ChiikawaDesktopPet.Core/Stats/SqliteStatsRepository.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace ChiikawaDesktopPet.Core.Stats;

public sealed class SqliteStatsRepository : IDisposable
{
    private const int CurrentSchemaVersion = 2;
    private const int SqliteBusy = 5;
    private const int SqliteLocked = 6;
    private const int SqliteIoErr = 10;
    private const int SqliteCorrupt = 11;
    private const int SqliteNotADb = 26;

    private readonly string _dbPath;
    private readonly object _dbLock = new();
    private SqliteConnection? _connection;
    private bool _isDisposed;

    public string DatabasePath => _dbPath;
    public bool IsReadOnlyDueToLock { get; private set; }
    public bool IsReady => _connection != null && !IsReadOnlyDueToLock && !_isDisposed;
    public string? LastCorruptBackupPath { get; private set; }

    public SqliteStatsRepository(string dbPath)
    {
        if (string.IsNullOrWhiteSpace(dbPath))
        {
            throw new ArgumentException("Database path cannot be empty.", nameof(dbPath));
        }

        _dbPath = dbPath;
    }

    public StatsRepositoryOpenStatus Open()
    {
        lock (_dbLock)
        {
            if (_isDisposed) return StatsRepositoryOpenStatus.Failed;
            if (_connection != null) return StatsRepositoryOpenStatus.Ready;

            try
            {
                string? dir = Path.GetDirectoryName(_dbPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                _connection = OpenAndInitializeConnection();
                return StatsRepositoryOpenStatus.Ready;
            }
            catch (SqliteException ex) when (IsLockOrIoException(ex))
            {
                CloseConnectionInternal();
                IsReadOnlyDueToLock = true;
                return StatsRepositoryOpenStatus.LockedOrIoError;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                CloseConnectionInternal();
                IsReadOnlyDueToLock = true;
                return StatsRepositoryOpenStatus.LockedOrIoError;
            }
            catch (SqliteException ex) when (IsCorruptException(ex))
            {
                CloseConnectionInternal();
                return RecoverFromCorruptDatabase();
            }
            catch
            {
                CloseConnectionInternal();
                return StatsRepositoryOpenStatus.Failed;
            }
        }
    }

    public bool FlushDelta(ActivityStatsDelta delta)
    {
        if (delta == null || delta.IsEmpty) return true;

        lock (_dbLock)
        {
            if (!IsReady || _connection == null) return false;

            try
            {
                using var tx = _connection.BeginTransaction();

                if (delta.Daily.Count > 0)
                {
                    using var cmd = _connection.CreateCommand();
                    cmd.Transaction = tx;
                    cmd.CommandText = """
                        INSERT INTO daily_summary (
                            date, active_seconds, key_presses, left_clicks, right_clicks,
                            middle_clicks, other_clicks, wheel_scrolls, mouse_distance_px, mouse_distance_m
                        )
                        VALUES ($date, $active, $keys, $left, $right, $middle, $other, $wheel, $px, $m)
                        ON CONFLICT(date) DO UPDATE SET
                            active_seconds = active_seconds + excluded.active_seconds,
                            key_presses = key_presses + excluded.key_presses,
                            left_clicks = left_clicks + excluded.left_clicks,
                            right_clicks = right_clicks + excluded.right_clicks,
                            middle_clicks = middle_clicks + excluded.middle_clicks,
                            other_clicks = other_clicks + excluded.other_clicks,
                            wheel_scrolls = wheel_scrolls + excluded.wheel_scrolls,
                            mouse_distance_px = mouse_distance_px + excluded.mouse_distance_px,
                            mouse_distance_m = mouse_distance_m + excluded.mouse_distance_m;
                        """;

                    var pDate = cmd.Parameters.Add("$date", SqliteType.Text);
                    var pActive = cmd.Parameters.Add("$active", SqliteType.Integer);
                    var pKeys = cmd.Parameters.Add("$keys", SqliteType.Integer);
                    var pLeft = cmd.Parameters.Add("$left", SqliteType.Integer);
                    var pRight = cmd.Parameters.Add("$right", SqliteType.Integer);
                    var pMiddle = cmd.Parameters.Add("$middle", SqliteType.Integer);
                    var pOther = cmd.Parameters.Add("$other", SqliteType.Integer);
                    var pWheel = cmd.Parameters.Add("$wheel", SqliteType.Integer);
                    var pPx = cmd.Parameters.Add("$px", SqliteType.Real);
                    var pM = cmd.Parameters.Add("$m", SqliteType.Real);

                    foreach (var (date, d) in delta.Daily)
                    {
                        if (d.IsEmpty) continue;
                        pDate.Value = FormatDate(date);
                        pActive.Value = d.ActiveSeconds;
                        pKeys.Value = d.KeyPresses;
                        pLeft.Value = d.LeftClicks;
                        pRight.Value = d.RightClicks;
                        pMiddle.Value = d.MiddleClicks;
                        pOther.Value = d.OtherClicks;
                        pWheel.Value = d.WheelScrolls;
                        pPx.Value = d.MouseDistancePx;
                        pM.Value = d.MouseDistanceMeters;
                        cmd.ExecuteNonQuery();
                    }
                }

                if (delta.Hourly.Count > 0)
                {
                    using var cmd = _connection.CreateCommand();
                    cmd.Transaction = tx;
                    cmd.CommandText = """
                        INSERT INTO hourly_activity (date, hour, active_seconds, key_presses, mouse_clicks)
                        VALUES ($date, $hour, $active, $keys, $clicks)
                        ON CONFLICT(date, hour) DO UPDATE SET
                            active_seconds = active_seconds + excluded.active_seconds,
                            key_presses = key_presses + excluded.key_presses,
                            mouse_clicks = mouse_clicks + excluded.mouse_clicks;
                        """;

                    var pDate = cmd.Parameters.Add("$date", SqliteType.Text);
                    var pHour = cmd.Parameters.Add("$hour", SqliteType.Integer);
                    var pActive = cmd.Parameters.Add("$active", SqliteType.Integer);
                    var pKeys = cmd.Parameters.Add("$keys", SqliteType.Integer);
                    var pClicks = cmd.Parameters.Add("$clicks", SqliteType.Integer);

                    foreach (var ((date, hour), h) in delta.Hourly)
                    {
                        pDate.Value = FormatDate(date);
                        pHour.Value = hour;
                        pActive.Value = h.ActiveSeconds;
                        pKeys.Value = h.KeyPresses;
                        pClicks.Value = h.MouseClicks;
                        cmd.ExecuteNonQuery();
                    }
                }

                if (delta.AppUsage.Count > 0)
                {
                    using var cmd = _connection.CreateCommand();
                    cmd.Transaction = tx;
                    cmd.CommandText = """
                        INSERT INTO app_usage (date, process_name, display_name, active_seconds)
                        VALUES ($date, $proc, $display, $active)
                        ON CONFLICT(date, process_name) DO UPDATE SET
                            display_name = CASE
                                WHEN length(excluded.display_name) > 0 THEN excluded.display_name
                                ELSE app_usage.display_name
                            END,
                            active_seconds = active_seconds + excluded.active_seconds;
                        """;

                    var pDate = cmd.Parameters.Add("$date", SqliteType.Text);
                    var pProc = cmd.Parameters.Add("$proc", SqliteType.Text);
                    var pDisplay = cmd.Parameters.Add("$display", SqliteType.Text);
                    var pActive = cmd.Parameters.Add("$active", SqliteType.Integer);

                    foreach (var ((date, proc), app) in delta.AppUsage)
                    {
                        pDate.Value = FormatDate(date);
                        pProc.Value = proc;
                        pDisplay.Value = app.DisplayName;
                        pActive.Value = app.ActiveSeconds;
                        cmd.ExecuteNonQuery();
                    }
                }

                if (delta.KeyCounts.Count > 0)
                {
                    using var cmd = _connection.CreateCommand();
                    cmd.Transaction = tx;
                    cmd.CommandText = """
                        INSERT INTO key_counts (date, vk_code, press_count)
                        VALUES ($date, $vk, $count)
                        ON CONFLICT(date, vk_code) DO UPDATE SET
                            press_count = press_count + excluded.press_count;
                        """;

                    var pDate = cmd.Parameters.Add("$date", SqliteType.Text);
                    var pVk = cmd.Parameters.Add("$vk", SqliteType.Integer);
                    var pCount = cmd.Parameters.Add("$count", SqliteType.Integer);

                    foreach (var ((date, vk), count) in delta.KeyCounts)
                    {
                        pDate.Value = FormatDate(date);
                        pVk.Value = vk;
                        pCount.Value = count;
                        cmd.ExecuteNonQuery();
                    }
                }

                if (delta.ShortcutCounts.Count > 0)
                {
                    using var cmd = _connection.CreateCommand();
                    cmd.Transaction = tx;
                    cmd.CommandText = """
                        INSERT INTO shortcut_counts (date, combo, press_count)
                        VALUES ($date, $combo, $count)
                        ON CONFLICT(date, combo) DO UPDATE SET
                            press_count = press_count + excluded.press_count;
                        """;

                    var pDate = cmd.Parameters.Add("$date", SqliteType.Text);
                    var pCombo = cmd.Parameters.Add("$combo", SqliteType.Text);
                    var pCount = cmd.Parameters.Add("$count", SqliteType.Integer);

                    foreach (var ((date, combo), count) in delta.ShortcutCounts)
                    {
                        pDate.Value = FormatDate(date);
                        pCombo.Value = combo;
                        pCount.Value = count;
                        cmd.ExecuteNonQuery();
                    }
                }

                tx.Commit();
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    public List<DailySummaryRecord> GetDailySummaries(DateOnly startDate, DateOnly endDate)
    {
        lock (_dbLock)
        {
            var result = new List<DailySummaryRecord>();
            if (_connection == null) return result;

            using var cmd = _connection.CreateCommand();
            cmd.CommandText = """
                SELECT date, active_seconds, key_presses, left_clicks, right_clicks,
                       middle_clicks, other_clicks, wheel_scrolls, mouse_distance_px, mouse_distance_m
                FROM daily_summary
                WHERE date >= $start AND date <= $end
                ORDER BY date ASC;
                """;
            cmd.Parameters.AddWithValue("$start", FormatDate(startDate));
            cmd.Parameters.AddWithValue("$end", FormatDate(endDate));

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                if (!DateOnly.TryParseExact(reader.GetString(0), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                {
                    continue;
                }

                result.Add(new DailySummaryRecord(
                    d,
                    reader.GetInt64(1),
                    reader.GetInt64(2),
                    reader.GetInt64(3),
                    reader.GetInt64(4),
                    reader.GetInt64(5),
                    reader.GetInt64(6),
                    reader.GetInt64(7),
                    reader.GetDouble(8),
                    reader.GetDouble(9)));
            }

            return result;
        }
    }

    public List<HourlyActivityRecord> GetHourlyActivity(DateOnly startDate, DateOnly endDate)
    {
        lock (_dbLock)
        {
            var byHour = new HourlyActivityRecord[24];
            for (int h = 0; h < 24; h++)
            {
                byHour[h] = new HourlyActivityRecord(h, 0, 0, 0);
            }

            if (_connection == null) return new List<HourlyActivityRecord>(byHour);

            using var cmd = _connection.CreateCommand();
            cmd.CommandText = """
                SELECT hour, SUM(active_seconds), SUM(key_presses), SUM(mouse_clicks)
                FROM hourly_activity
                WHERE date >= $start AND date <= $end
                GROUP BY hour;
                """;
            cmd.Parameters.AddWithValue("$start", FormatDate(startDate));
            cmd.Parameters.AddWithValue("$end", FormatDate(endDate));

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                int hour = reader.GetInt32(0);
                if (hour >= 0 && hour < 24)
                {
                    byHour[hour] = new HourlyActivityRecord(
                        hour,
                        reader.GetInt64(1),
                        reader.GetInt64(2),
                        reader.GetInt64(3));
                }
            }

            return new List<HourlyActivityRecord>(byHour);
        }
    }

    public List<AppUsageRecord> GetAppUsage(DateOnly startDate, DateOnly endDate, int? limit = null)
    {
        lock (_dbLock)
        {
            var result = new List<AppUsageRecord>();
            if (_connection == null) return result;

            using var cmd = _connection.CreateCommand();
            cmd.CommandText = limit.HasValue
                ? """
                  SELECT process_name, MAX(display_name), SUM(active_seconds) AS total_sec
                  FROM app_usage
                  WHERE date >= $start AND date <= $end
                  GROUP BY process_name
                  ORDER BY total_sec DESC
                  LIMIT $limit;
                  """
                : """
                  SELECT process_name, MAX(display_name), SUM(active_seconds) AS total_sec
                  FROM app_usage
                  WHERE date >= $start AND date <= $end
                  GROUP BY process_name
                  ORDER BY total_sec DESC;
                  """;

            cmd.Parameters.AddWithValue("$start", FormatDate(startDate));
            cmd.Parameters.AddWithValue("$end", FormatDate(endDate));
            if (limit.HasValue)
            {
                cmd.Parameters.AddWithValue("$limit", Math.Max(1, limit.Value));
            }

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new AppUsageRecord(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetInt64(2)));
            }

            return result;
        }
    }

    public List<KeyCountRecord> GetKeyCounts(DateOnly startDate, DateOnly endDate)
    {
        lock (_dbLock)
        {
            var result = new List<KeyCountRecord>();
            if (_connection == null) return result;

            using var cmd = _connection.CreateCommand();
            cmd.CommandText = """
                SELECT vk_code, SUM(press_count) AS total_count
                FROM key_counts
                WHERE date >= $start AND date <= $end
                GROUP BY vk_code
                ORDER BY total_count DESC;
                """;
            cmd.Parameters.AddWithValue("$start", FormatDate(startDate));
            cmd.Parameters.AddWithValue("$end", FormatDate(endDate));

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                int vk = reader.GetInt32(0);
                result.Add(new KeyCountRecord(vk, VirtualKeyCatalog.GetLabel(vk), reader.GetInt64(1)));
            }

            return result;
        }
    }

    public List<ShortcutCountRecord> GetShortcutCounts(DateOnly startDate, DateOnly endDate, int limit = 15)
    {
        lock (_dbLock)
        {
            var result = new List<ShortcutCountRecord>();
            if (_connection == null) return result;

            using var cmd = _connection.CreateCommand();
            cmd.CommandText = """
                SELECT combo, SUM(press_count) AS total_count
                FROM shortcut_counts
                WHERE date >= $start AND date <= $end
                GROUP BY combo
                ORDER BY total_count DESC
                LIMIT $limit;
                """;
            cmd.Parameters.AddWithValue("$start", FormatDate(startDate));
            cmd.Parameters.AddWithValue("$end", FormatDate(endDate));
            cmd.Parameters.AddWithValue("$limit", Math.Max(1, limit));

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new ShortcutCountRecord(reader.GetString(0), reader.GetInt64(1)));
            }

            return result;
        }
    }

    public List<UnlockedAchievementRecord> GetUnlockedAchievements()
    {
        lock (_dbLock)
        {
            var result = new List<UnlockedAchievementRecord>();
            if (_connection == null) return result;

            using var cmd = _connection.CreateCommand();
            cmd.CommandText = """
                SELECT achievement_id, unlocked_at_utc
                FROM unlocked_achievements
                ORDER BY unlocked_at_utc ASC;
                """;
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new UnlockedAchievementRecord(reader.GetString(0), reader.GetString(1)));
            }
            return result;
        }
    }

    public HashSet<string> GetUnlockedAchievementIds()
    {
        lock (_dbLock)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (_connection == null) return set;

            using var cmd = _connection.CreateCommand();
            cmd.CommandText = "SELECT achievement_id FROM unlocked_achievements;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                set.Add(reader.GetString(0));
            }
            return set;
        }
    }

    public bool TryUnlockAchievement(string achievementId, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(achievementId)) return false;

        lock (_dbLock)
        {
            if (!IsReady || _connection == null) return false;

            try
            {
                using var cmd = _connection.CreateCommand();
                cmd.CommandText = """
                    INSERT OR IGNORE INTO unlocked_achievements (achievement_id, unlocked_at_utc)
                    VALUES ($id, $ts);
                    """;
                cmd.Parameters.AddWithValue("$id", achievementId);
                cmd.Parameters.AddWithValue("$ts", utcNow.ToUniversalTime().ToString("O"));
                return cmd.ExecuteNonQuery() > 0;
            }
            catch
            {
                return false;
            }
        }
    }

    public StatsLifetimeTotals GetLifetimeTotals(DateOnly today)
    {
        lock (_dbLock)
        {
            if (_connection == null)
            {
                return new StatsLifetimeTotals(0, 0, 0, 0, 0, 0, 0, 0, false);
            }

            long activeSec = 0, keys = 0, clicks = 0, wheels = 0;
            double distM = 0;
            using (var cmd = _connection.CreateCommand())
            {
                cmd.CommandText = """
                    SELECT
                        COALESCE(SUM(active_seconds), 0),
                        COALESCE(SUM(key_presses), 0),
                        COALESCE(SUM(left_clicks + right_clicks + middle_clicks + other_clicks), 0),
                        COALESCE(SUM(wheel_scrolls), 0),
                        COALESCE(SUM(mouse_distance_m), 0)
                    FROM daily_summary;
                    """;
                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    activeSec = reader.GetInt64(0);
                    keys = reader.GetInt64(1);
                    clicks = reader.GetInt64(2);
                    wheels = reader.GetInt64(3);
                    distM = reader.GetDouble(4);
                }
            }

            var activeDates = new List<DateOnly>();
            using (var cmd = _connection.CreateCommand())
            {
                cmd.CommandText = """
                    SELECT date
                    FROM daily_summary
                    WHERE active_seconds > 0 OR key_presses > 0 OR (left_clicks + right_clicks + middle_clicks + other_clicks) > 0
                    ORDER BY date ASC;
                    """;
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    if (DateOnly.TryParseExact(reader.GetString(0), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                    {
                        activeDates.Add(d);
                    }
                }
            }

            bool hasLateNight = false;
            using (var cmd = _connection.CreateCommand())
            {
                cmd.CommandText = """
                    SELECT EXISTS(
                        SELECT 1 FROM hourly_activity
                        WHERE hour >= 1 AND hour <= 4 AND (active_seconds > 0 OR key_presses > 0 OR mouse_clicks > 0)
                    );
                    """;
                hasLateNight = Convert.ToInt64(cmd.ExecuteScalar()) == 1;
            }

            int currentStreak = ActivityReportBuilder.ComputeCurrentStreak(activeDates, today);
            int longestStreak = ActivityReportBuilder.ComputeLongestStreak(activeDates);

            return new StatsLifetimeTotals(
                activeSec,
                keys,
                clicks,
                wheels,
                distM,
                activeDates.Count,
                currentStreak,
                longestStreak,
                hasLateNight);
        }
    }

    public bool ExportAllToJson(string outputPath)
    {
        lock (_dbLock)
        {
            if (_connection == null) return false;

            var minDate = new DateOnly(2000, 1, 1);
            var maxDate = new DateOnly(2100, 12, 31);
            var bundle = new StatsExportBundle
            {
                ExportedAtUtc = DateTime.UtcNow.ToString("O"),
                SchemaVersion = CurrentSchemaVersion,
                DailySummaries = GetDailySummaries(minDate, maxDate),
                TopApps = GetAppUsage(minDate, maxDate, limit: 200),
                KeyCounts = GetKeyCounts(minDate, maxDate),
                ShortcutCounts = GetShortcutCounts(minDate, maxDate, limit: 100),
                UnlockedAchievements = GetUnlockedAchievements()
            };

            string json = JsonSerializer.Serialize(bundle, new JsonSerializerOptions { WriteIndented = true });
            SettingsManager.WriteAllTextAtomically(outputPath, json, flushToDisk: true);
            return true;
        }
    }

    public bool ClearAllData()
    {
        lock (_dbLock)
        {
            if (!IsReady || _connection == null) return false;

            try
            {
                using var tx = _connection.BeginTransaction();
                using var cmd = _connection.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = """
                    DELETE FROM daily_summary;
                    DELETE FROM hourly_activity;
                    DELETE FROM app_usage;
                    DELETE FROM key_counts;
                    DELETE FROM shortcut_counts;
                    DELETE FROM unlocked_achievements;
                    """;
                cmd.ExecuteNonQuery();
                tx.Commit();
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    private SqliteConnection OpenAndInitializeConnection()
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = _dbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        };

        var conn = new SqliteConnection(builder.ConnectionString);
        conn.Open();

        try
        {
            using (var pragma = conn.CreateCommand())
            {
                pragma.CommandText = """
                    PRAGMA journal_mode=WAL;
                    PRAGMA synchronous=NORMAL;
                    PRAGMA busy_timeout=3000;
                    """;
                pragma.ExecuteNonQuery();
            }

            using (var schema = conn.CreateCommand())
            {
                schema.CommandText = """
                    CREATE TABLE IF NOT EXISTS daily_summary (
                        date TEXT PRIMARY KEY,
                        active_seconds INTEGER NOT NULL DEFAULT 0,
                        key_presses INTEGER NOT NULL DEFAULT 0,
                        left_clicks INTEGER NOT NULL DEFAULT 0,
                        right_clicks INTEGER NOT NULL DEFAULT 0,
                        middle_clicks INTEGER NOT NULL DEFAULT 0,
                        other_clicks INTEGER NOT NULL DEFAULT 0,
                        wheel_scrolls INTEGER NOT NULL DEFAULT 0,
                        mouse_distance_px REAL NOT NULL DEFAULT 0,
                        mouse_distance_m REAL NOT NULL DEFAULT 0
                    );

                    CREATE TABLE IF NOT EXISTS hourly_activity (
                        date TEXT NOT NULL,
                        hour INTEGER NOT NULL,
                        active_seconds INTEGER NOT NULL DEFAULT 0,
                        key_presses INTEGER NOT NULL DEFAULT 0,
                        mouse_clicks INTEGER NOT NULL DEFAULT 0,
                        PRIMARY KEY (date, hour)
                    );

                    CREATE TABLE IF NOT EXISTS app_usage (
                        date TEXT NOT NULL,
                        process_name TEXT NOT NULL,
                        display_name TEXT NOT NULL,
                        active_seconds INTEGER NOT NULL DEFAULT 0,
                        PRIMARY KEY (date, process_name)
                    );

                    CREATE TABLE IF NOT EXISTS key_counts (
                        date TEXT NOT NULL,
                        vk_code INTEGER NOT NULL,
                        press_count INTEGER NOT NULL DEFAULT 0,
                        PRIMARY KEY (date, vk_code)
                    );

                    CREATE TABLE IF NOT EXISTS shortcut_counts (
                        date TEXT NOT NULL,
                        combo TEXT NOT NULL,
                        press_count INTEGER NOT NULL DEFAULT 0,
                        PRIMARY KEY (date, combo)
                    );

                    CREATE TABLE IF NOT EXISTS unlocked_achievements (
                        achievement_id TEXT PRIMARY KEY,
                        unlocked_at_utc TEXT NOT NULL
                    );

                    CREATE TABLE IF NOT EXISTS schema_meta (
                        key TEXT PRIMARY KEY,
                        value TEXT NOT NULL
                    );

                    INSERT OR REPLACE INTO schema_meta (key, value) VALUES ('schema_version', '2');
                    """;
                schema.ExecuteNonQuery();
            }

            return conn;
        }
        catch
        {
            conn.Dispose();
            throw;
        }
    }

    private StatsRepositoryOpenStatus RecoverFromCorruptDatabase()
    {
        try
        {
            SqliteConnection.ClearAllPools();

            if (File.Exists(_dbPath))
            {
                LastCorruptBackupPath = ProfileManager.BackupUnreadableFile(_dbPath);
                File.Delete(_dbPath);
            }

            TryDeleteSidecar(_dbPath + "-wal");
            TryDeleteSidecar(_dbPath + "-shm");

            _connection = OpenAndInitializeConnection();
            return StatsRepositoryOpenStatus.CorruptRecovered;
        }
        catch
        {
            CloseConnectionInternal();
            return StatsRepositoryOpenStatus.Failed;
        }
    }

    private static void TryDeleteSidecar(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch
        {
            // Ignore cleanup errors on WAL/SHM sidecars
        }
    }

    private static bool IsLockOrIoException(SqliteException ex) =>
        ex.SqliteErrorCode is SqliteBusy or SqliteLocked or SqliteIoErr;

    private static bool IsCorruptException(SqliteException ex) =>
        ex.SqliteErrorCode is SqliteCorrupt or SqliteNotADb;

    private static string FormatDate(DateOnly date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private void CloseConnectionInternal()
    {
        if (_connection != null)
        {
            try
            {
                _connection.Close();
                _connection.Dispose();
            }
            catch
            {
                // Ignore dispose errors
            }
            _connection = null;
        }
    }

    public void Dispose()
    {
        lock (_dbLock)
        {
            if (_isDisposed) return;
            _isDisposed = true;
            CloseConnectionInternal();
        }
    }
}
