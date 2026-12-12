using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;

namespace DesktopPet.PetGrowth;

// One independent database, one complete snapshot per stable skin ID. Purchases
// and their receipts commit together. No access to settings, chat, or memory.
internal sealed class GrowthStore : IDisposable
{
    private sealed record Backup(int Version, GrowthProfile Character);
    private const int BackupVersion = 4;
    // The SQLite schema is unchanged. Read each legacy row in place and
    // upgrade it on that character's next write, without touching receipts.
    private static readonly string[] CollectionFields =
    [
        nameof(GrowthProfile.Drinks), nameof(GrowthProfile.TriedDrink),
        nameof(GrowthProfile.HasToy), nameof(GrowthProfile.HasPillow), nameof(GrowthProfile.HasTool),
        nameof(GrowthProfile.ToyEquipped), nameof(GrowthProfile.PillowEquipped), nameof(GrowthProfile.ToolEquipped),
        nameof(GrowthProfile.ToyBonusUsed), nameof(GrowthProfile.ToolSeconds),
        nameof(GrowthProfile.Wish2Date), nameof(GrowthProfile.Wish3Date), nameof(GrowthProfile.PinnedCard)
    ];
    private static readonly string[] PlayFields =
    [
        nameof(GrowthProfile.GameWins), nameof(GrowthProfile.AddressChoice), nameof(GrowthProfile.DeskVisible)
    ];
    private static readonly string[] RoomFields =
    [
        nameof(GrowthProfile.RoomNight), nameof(GrowthProfile.RoomVisits)
    ];
    private static readonly JsonSerializerOptions Format = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true,
        AllowDuplicateProperties = false, MaxDepth = 8
    };
    private readonly object _gate = new();
    private readonly string _path;
    private SqliteConnection? _db;
    private bool _disposed;

    internal GrowthStore(string? path = null)
    {
        path ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AIPet", "pet-growth.db");
        _path = path == ":memory:" ? path : Path.GetFullPath(path);
    }

    private SqliteConnection Open()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_db != null) return _db;
        if (_path != ":memory:") Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var db = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = _path, Pooling = false, ForeignKeys = true, DefaultTimeout = 3,
            Mode = _path == ":memory:" ? SqliteOpenMode.Memory : SqliteOpenMode.ReadWriteCreate
        }.ToString());
        try
        {
            db.Open();
            using (var settings = Command(db, null, "PRAGMA trusted_schema=OFF; PRAGMA secure_delete=ON;"))
                settings.ExecuteNonQuery();
            using var tx = db.BeginTransaction();
            using var identity = Command(db, tx, "PRAGMA application_id;");
            using var version = Command(db, tx, "PRAGMA user_version;");
            long appId = (long)identity.ExecuteScalar()!, schema = (long)version.ExecuteScalar()!;
            if (appId == 0 && schema == 0)
            {
                using var objects = Command(db, tx, "SELECT COUNT(*) FROM sqlite_master WHERE name NOT LIKE 'sqlite_%';");
                if ((long)objects.ExecuteScalar()! != 0) throw InvalidSave();
                using var init = Command(db, tx, """
                    CREATE TABLE profiles (
                        skin TEXT PRIMARY KEY, revision INTEGER NOT NULL, state TEXT NOT NULL
                    );
                    CREATE TABLE receipts (
                        operation TEXT PRIMARY KEY, skin TEXT NOT NULL REFERENCES profiles(skin),
                        action TEXT NOT NULL, day INTEGER NOT NULL, delta INTEGER NOT NULL, balance INTEGER NOT NULL
                    );
                    CREATE INDEX receipts_by_skin ON receipts(skin);
                    PRAGMA application_id=1095323728;
                    PRAGMA user_version=1;
                    """);
                init.ExecuteNonQuery();
            }
            else if (appId != 1095323728 || schema != 1) throw InvalidSave();
            tx.Commit();
            return _db = db;
        }
        catch { db.Dispose(); throw; }
    }

    private static SqliteCommand Command(SqliteConnection db, SqliteTransaction? tx, string sql,
        params (string Name, object Value)[] values)
    {
        var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        foreach (var (name, value) in values) cmd.Parameters.AddWithValue(name, value);
        return cmd;
    }

    private static InvalidOperationException InvalidSave() =>
        new(L.T("养成存档无效，或版本不兼容。", "Invalid or incompatible growth save."));

    private static string Key(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Length > 80 || !id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
            throw InvalidSave();
        return id.ToLowerInvariant();
    }

    private static void Validate(GrowthProfile p)
    {
        static bool Need(double n) => n is >= 0 and <= 100;
        if (p.SkinId != Key(p.SkinId) || p.Day == default || p.WishDate == DateOnly.MinValue || p.WishDate > p.Day ||
            p.Coins is < 0 or > 1_000_000_000 || p.Meals is < 0 or > 100_000_000 || p.Bond is < 0 or > 300 ||
            p.WorkSeconds is < 0 or > 30_000_000_000 || p.Xp != p.WorkSeconds / GrowthBalance.PaySeconds ||
            p.TodaySeconds < 0 || p.TodaySeconds > p.WorkSeconds || p.TodaySeconds > 1_000_000_000 ||
            p.CareMask is < 0 or > 15 || p.NotifiedMask is < 0 or > 15 ||
            !Need(p.Food) || !Need(p.Water) || !Need(p.Energy) || !Need(p.Fun) ||
            !GrowthCollection.Valid(p) || !GrowthPlayRules.Valid(p) || !p.ValidRoom()) throw InvalidSave();
    }

    private static T Parse<T>(string json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > 16384) throw InvalidSave();
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = Format.MaxDepth });
            var value = doc.RootElement.Deserialize<T>(Format) ?? throw InvalidSave();
            // Each generation must be complete and include all earlier fields.
            // SQLite can hold rows from all generations during an upgrade.
            var state = value is Backup ? doc.RootElement.GetProperty(nameof(Backup.Character)) : doc.RootElement;
            if (state.ValueKind != JsonValueKind.Object) throw InvalidSave();
            int collection = CollectionFields.Count(name => state.TryGetProperty(name, out _));
            int play = PlayFields.Count(name => state.TryGetProperty(name, out _));
            int room = RoomFields.Count(name => state.TryGetProperty(name, out _));
            int version = (collection, play, room) switch
            {
                (0, 0, 0) => 1,
                (_, 0, 0) when collection == CollectionFields.Length => 2,
                (_, _, 0) when collection == CollectionFields.Length && play == PlayFields.Length => 3,
                _ when collection == CollectionFields.Length && play == PlayFields.Length && room == RoomFields.Length => BackupVersion,
                _ => throw InvalidSave()
            };
            if (value is Backup backup && backup.Version != version) throw InvalidSave();
            return value;
        }
        catch (JsonException) { throw InvalidSave(); }
    }

    private GrowthProfile Read(string key, DateOnly day, SqliteTransaction? tx = null)
    {
        using var cmd = Command(Open(), tx, "SELECT state, revision FROM profiles WHERE skin=$id;", ("$id", key));
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return new GrowthProfile(key) { Day = day };
        var p = Parse<GrowthProfile>(reader.GetString(0)) with { Revision = reader.GetInt64(1) };
        Validate(p);
        if (p.SkinId != key || p.Revision <= 0) throw InvalidSave();
        return GrowthRules.ForDay(p, day);
    }

    internal GrowthProfile Load(string skinId, DateOnly day)
    {
        lock (_gate) return Read(Key(skinId), day);
    }

    // A stale in-memory clock update must not overwrite a purchase or a reset.
    private static GrowthProfile Write(GrowthProfile p, SqliteTransaction tx)
    {
        Validate(p);
        using var cmd = Command(tx.Connection!, tx, p.Revision == 0
            ? "INSERT INTO profiles(skin,revision,state) VALUES($id,1,$state) ON CONFLICT(skin) DO NOTHING;"
            : "UPDATE profiles SET revision=revision+1,state=$state WHERE skin=$id AND revision=$revision;",
            ("$id", p.SkinId), ("$state", JsonSerializer.Serialize(p, Format)));
        if (p.Revision != 0) cmd.Parameters.AddWithValue("$revision", p.Revision);
        if (cmd.ExecuteNonQuery() != 1)
            throw new InvalidOperationException(L.T("角色存档已更新，请重新载入。", "The character save changed. Reload it before continuing."));
        return p with { Revision = checked(p.Revision + 1) };
    }

    internal GrowthProfile Save(GrowthProfile profile)
    {
        lock (_gate)
        {
            using var tx = Open().BeginTransaction();
            var result = Write(profile, tx);
            tx.Commit();
            return result;
        }
    }

    internal GrowthProfile Apply(GrowthProfile profile, GrowthAction action, DateOnly day, string operationId) =>
        Transact(profile, action.ToString(), day, operationId, () => GrowthRules.Apply(profile, action, day));

    internal GrowthProfile Visit(GrowthProfile profile, string guest, VisitKind kind, DateOnly day, string operationId)
    {
        profile.CheckVisit(guest, kind);
        return Transact(profile, $"Visit/{guest}/{kind}", day, operationId,
            () => GrowthRules.ForDay(profile, day) with { RoomVisits = profile.RoomVisits.Record(guest, kind) });
    }

    private GrowthProfile Transact(GrowthProfile profile, string action, DateOnly day, string operationId,
        Func<GrowthProfile> update)
    {
        if (string.IsNullOrWhiteSpace(operationId) || operationId.Length > 128) throw InvalidSave();
        lock (_gate)
        {
            var db = Open();
            using var tx = db.BeginTransaction();
            using (var lookup = Command(db, tx, "SELECT skin,action FROM receipts WHERE operation=$op;", ("$op", operationId)))
            using (var row = lookup.ExecuteReader())
            {
                if (row.Read())
                {
                    if (row.GetString(0) != profile.SkinId || row.GetString(1) != action)
                        throw new InvalidOperationException(L.T("该操作号已用于其他交易。", "Operation ID already used for a different transaction."));
                    row.Close();
                    var current = Read(profile.SkinId, day, tx);
                    return current.Revision == profile.Revision ? GrowthRules.ForDay(profile, day) : current;
                }
            }
            var result = Write(update(), tx);
            using var cmd = Command(db, tx, """
                INSERT INTO receipts(operation,skin,action,day,delta,balance)
                VALUES($op,$id,$action,$day,$delta,$balance);
                """, ("$op", operationId), ("$id", result.SkinId), ("$action", action),
                ("$day", day.DayNumber), ("$delta", result.Coins - profile.Coins), ("$balance", result.Coins));
            cmd.ExecuteNonQuery();
            tx.Commit();
            return result;
        }
    }

    internal string Export(GrowthProfile profile)
    {
        Validate(profile);
        return JsonSerializer.Serialize(new Backup(BackupVersion, profile), Format);
    }

    internal GrowthProfile Restore(string skinId, string json, DateOnly day)
    {
        var backup = Parse<Backup>(json);
        Validate(backup.Character);
        if (backup.Character.SkinId != Key(skinId))
            throw new InvalidOperationException(L.T("请选择本角色的备份。", "Choose a backup for this character."));
        return Replace(GrowthRules.ForDay(backup.Character, day));
    }

    internal GrowthProfile Reset(string skinId, DateOnly day) =>
        Replace(new GrowthProfile(Key(skinId)) { Day = day });

    private GrowthProfile Replace(GrowthProfile replacement)
    {
        lock (_gate)
        {
            var db = Open();
            using var tx = db.BeginTransaction();
            using var version = Command(db, tx, "SELECT revision FROM profiles WHERE skin=$id;", ("$id", replacement.SkinId));
            long revision = (long?)version.ExecuteScalar() ?? 0;
            var result = Write(replacement with { Revision = revision }, tx);
            using var clear = Command(db, tx, "DELETE FROM receipts WHERE skin=$id;", ("$id", replacement.SkinId));
            clear.ExecuteNonQuery();
            tx.Commit();
            return result;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _db?.Dispose();
        }
    }
}
