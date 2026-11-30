using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace DesktopPet.TaskContinuity;

// One small per-user database, independent of chat history and the general memory library.
// Writes and presentation receipts are transactional. Suppressed items remain as tombstones
// until explicitly deleted, so observing the same unfinished task cannot resurrect a reminder.
internal sealed class TaskContinuityStore : IDisposable
{
    internal static readonly TimeSpan RepeatInterval = TimeSpan.FromHours(24);
    private const int MaximumPerScope = 128;
    private readonly object _gate = new();
    private readonly string _path;
    private SqliteConnection? _connection;
    private bool _disposed;

    internal TaskContinuityStore(string? path = null)
    {
        path ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AIPet", "task-continuity.db");
        _path = path == ":memory:" ? path : Path.GetFullPath(path);
    }

    private SqliteConnection? Open(bool create)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_connection != null) return _connection;
        if (!create && (_path == ":memory:" || !File.Exists(_path))) return null;
        if (create && _path != ":memory:") Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var db = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = _path, Pooling = false, ForeignKeys = true, DefaultTimeout = 3,
            Mode = _path == ":memory:" ? SqliteOpenMode.Memory : create ? SqliteOpenMode.ReadWriteCreate : SqliteOpenMode.ReadWrite
        }.ToString());
        try
        {
            db.Open();
            using (var settings = Command(db, null, "PRAGMA trusted_schema=OFF; PRAGMA secure_delete=ON;"))
                settings.ExecuteNonQuery();
            using var tx = db.BeginTransaction();
            using var version = Command(db, tx, "PRAGMA user_version;");
            using var identity = Command(db, tx, "PRAGMA application_id;");
            long schema = (long)version.ExecuteScalar()!, appId = (long)identity.ExecuteScalar()!;
            if (schema == 0 && appId == 0)
            {
                using var tables = Command(db, tx, "SELECT COUNT(*) FROM sqlite_master WHERE name NOT LIKE 'sqlite_%';");
                if ((long)tables.ExecuteScalar()! != 0) throw new InvalidDataException("Unrecognized task continuity database.");
                using var init = Command(db, tx, """
                    CREATE TABLE tasks (
                        id TEXT PRIMARY KEY, scope TEXT NOT NULL, scene TEXT NOT NULL, topic TEXT NOT NULL,
                        app TEXT NOT NULL, has_title INTEGER NOT NULL, summary BLOB NOT NULL, state INTEGER NOT NULL,
                        updated INTEGER NOT NULL, revision INTEGER NOT NULL, blocked_visit TEXT NOT NULL,
                        shown_visit TEXT NOT NULL DEFAULT '', eligible_after INTEGER NOT NULL DEFAULT 0,
                        UNIQUE(scope, scene, topic)
                    );
                    CREATE TABLE prompts (
                        scope TEXT NOT NULL, conversation TEXT NOT NULL,
                        item TEXT NOT NULL UNIQUE REFERENCES tasks(id) ON DELETE CASCADE,
                        revision INTEGER NOT NULL, transcript_seq INTEGER NOT NULL, PRIMARY KEY(scope, conversation)
                    );
                    CREATE TABLE evidence (
                        scope TEXT NOT NULL, scene TEXT NOT NULL, proof TEXT NOT NULL,
                        item TEXT NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
                        PRIMARY KEY(scope,scene,proof)
                    );
                    PRAGMA application_id=1095324739;
                    PRAGMA user_version=1;
                    """);
                init.ExecuteNonQuery();
            }
            else if (schema != 1 || appId != 1095324739) throw new InvalidDataException("Unsupported task continuity database.");
            tx.Commit();
            return _connection = db;
        }
        catch { db.Dispose(); throw; }
    }

    private static SqliteCommand Command(SqliteConnection db, SqliteTransaction? tx, string sql,
        params (string Key, object Value)[] values)
    {
        var cmd = db.CreateCommand();
        cmd.Transaction = tx; cmd.CommandText = sql;
        foreach (var value in values) cmd.Parameters.AddWithValue(value.Key, value.Value);
        return cmd;
    }

    internal bool Remember(ContinuityScope scope, ContinuityScene scene, string summary, string visitId, DateTimeOffset now,
        string? evidenceKey = null)
    {
        summary = summary?.Trim() ?? "";
        if (!ContinuityKeys.SafeSummary(summary) || !ContinuityKeys.IsReference(visitId)) return false;
        string topic = ContinuityKeys.Topic(summary);
        if (topic.Length < 2 || evidenceKey != null && (evidenceKey.Length != 64 || !evidenceKey.All(Uri.IsHexDigit))) return false;
        string digest = ContinuityKeys.Hash(topic);
        evidenceKey = evidenceKey?.ToUpperInvariant();
        lock (_gate)
        {
            var db = Open(true)!;
            using var tx = db.BeginTransaction();
            if (evidenceKey != null)
            {
                // Screen evidence is hashed upstream. Different paraphrases of the same
                // evidence must also respect a previous mute or completion.
                using var seen = Command(db, tx, """
                    SELECT 1 FROM evidence WHERE scope=$scope AND scene=$scene AND proof=$proof
                    UNION ALL SELECT 1 WHERE (SELECT COUNT(*) FROM evidence WHERE scope=$scope)>=$limit LIMIT 1;
                    """, ("$scope", scope.Key), ("$scene", scene.Key), ("$proof", evidenceKey), ("$limit", MaximumPerScope * 8));
                if (seen.ExecuteScalar() != null) return false;
            }
            using var cmd = Command(db, tx, """
                INSERT INTO tasks(id,scope,scene,topic,app,has_title,summary,state,updated,revision,blocked_visit)
                SELECT $id,$scope,$scene,$topic,$app,$title,$summary,$open,$now,1,$visit
                WHERE (SELECT COUNT(*) FROM tasks WHERE scope=$scope) < $limit
                ON CONFLICT(scope,scene,topic) DO NOTHING;
                """, ("$id", Guid.NewGuid().ToString("N")), ("$scope", scope.Key), ("$scene", scene.Key),
                ("$topic", digest), ("$app", scene.App), ("$title", scene.HasTitle), ("$summary", ProtectSummary(summary)),
                ("$open", (int)ContinuityState.Open), ("$now", now.ToUnixTimeMilliseconds()),
                ("$visit", ContinuityKeys.Hash(visitId)), ("$limit", MaximumPerScope));
            bool inserted = cmd.ExecuteNonQuery() == 1;
            if (evidenceKey != null)
            {
                // Also link newly seen evidence when a chat turn already created this item.
                using var link = Command(db, tx, """
                    INSERT INTO evidence(scope,scene,proof,item)
                    SELECT scope,scene,$proof,id FROM tasks WHERE scope=$scope AND scene=$scene AND topic=$topic;
                    """, ("$proof", evidenceKey), ("$scope", scope.Key), ("$scene", scene.Key), ("$topic", digest));
                link.ExecuteNonQuery();
            }
            tx.Commit();
            return inserted;
        }
    }

    private const string Columns = "id,summary,app,has_title,state,updated,revision";
    private const string Eligible = """
        scope=$scope AND scene=$scene AND state IN ($open,$later)
        AND blocked_visit<>$visit AND eligible_after <= $now
        AND NOT EXISTS(SELECT 1 FROM tasks other WHERE other.scope=$scope AND other.scene=$scene AND other.shown_visit=$visit)
        """;

    private static SqliteCommand ReminderCommand(SqliteConnection db, SqliteTransaction? tx, string sql,
        ContinuityScope scope, ContinuityScene scene, string visitId, DateTimeOffset now)
        => Command(db, tx, sql, ("$scope", scope.Key), ("$scene", scene.Key), ("$open", (int)ContinuityState.Open),
            ("$later", (int)ContinuityState.Snoozed), ("$visit", ContinuityKeys.Hash(visitId)), ("$now", now.ToUnixTimeMilliseconds()));

    private static byte[] ProtectSummary(string summary)
    {
        byte[] plain = Encoding.UTF8.GetBytes(summary);
        try { return ChatDataProtection.Transform(plain, true, 8192); }
        finally { CryptographicOperations.ZeroMemory(plain); }
    }

    private static string ReadSummary(SqliteDataReader row)
    {
        byte[] plain = ChatDataProtection.Transform((byte[])row[1], false, 8192);
        try { return Encoding.UTF8.GetString(plain); }
        finally { CryptographicOperations.ZeroMemory(plain); }
    }

    private static ContinuityItem Read(SqliteDataReader row) => new(row.GetString(0), ReadSummary(row), row.GetString(2),
        row.GetBoolean(3), (ContinuityState)row.GetInt32(4), DateTimeOffset.FromUnixTimeMilliseconds(row.GetInt64(5)), row.GetInt64(6));

    internal ContinuityItem? FindReminder(ContinuityScope scope, ContinuityScene scene, string visitId, DateTimeOffset now)
    {
        if (!ContinuityKeys.IsReference(visitId)) return null;
        lock (_gate)
        {
            if (Open(false) is not { } db) return null;
            using var cmd = ReminderCommand(db, null, "SELECT " + Columns + " FROM tasks WHERE " + Eligible +
                " ORDER BY (state=$later) DESC, updated, id LIMIT 1;", scope, scene, visitId, now);
            using var rows = cmd.ExecuteReader();
            return rows.Read() ? Read(rows) : null;
        }
    }

    internal bool IsEligible(ContinuityScope scope, ContinuityItem item, ContinuityScene scene, string visitId, DateTimeOffset now)
    {
        if (!ContinuityKeys.IsReference(visitId)) return false;
        lock (_gate)
        {
            if (Open(false) is not { } db) return false;
            using var cmd = ReminderCommand(db, null, "SELECT 1 FROM tasks WHERE id=$id AND revision=$rev AND " + Eligible, scope, scene, visitId, now);
            cmd.Parameters.AddWithValue("$id", item.Id); cmd.Parameters.AddWithValue("$rev", item.Version);
            return cmd.ExecuteScalar() != null;
        }
    }

    internal bool MarkShown(ContinuityScope scope, ContinuityItem item, ContinuityScene scene, string visitId,
        string conversationId, DateTimeOffset now, long transcriptSequence)
    {
        if (!ContinuityKeys.IsReference(visitId) || !ContinuityKeys.IsReference(conversationId)) return false;
        lock (_gate)
        {
            if (Open(false) is not { } db) return false;
            using var tx = db.BeginTransaction();
            using var claim = ReminderCommand(db, tx, "UPDATE tasks SET state=$open,updated=$now,revision=revision+1," +
                "blocked_visit=$visit,shown_visit=$visit,eligible_after=$next WHERE id=$id AND revision=$rev AND " + Eligible,
                scope, scene, visitId, now);
            claim.Parameters.AddWithValue("$id", item.Id); claim.Parameters.AddWithValue("$rev", item.Version);
            claim.Parameters.AddWithValue("$next", (now + RepeatInterval).ToUnixTimeMilliseconds());
            if (claim.ExecuteNonQuery() != 1) return false;
            // At most one outstanding offer per conversation and per task. Earlier messages
            // must never silence another task, including after switching between chats.
            string chat = ContinuityKeys.Hash(conversationId);
            using var discard = Command(db, tx, "DELETE FROM prompts WHERE (scope=$scope AND conversation=$chat) OR item=$id;",
                ("$scope", scope.Key), ("$chat", chat), ("$id", item.Id));
            discard.ExecuteNonQuery();
            if (transcriptSequence > 0)
            {
                using var bind = Command(db, tx, """
                    INSERT INTO prompts(scope,conversation,item,revision,transcript_seq) VALUES($scope,$chat,$id,$rev,$seq);
                    """, ("$scope", scope.Key), ("$chat", chat), ("$id", item.Id), ("$rev", item.Version + 1), ("$seq", transcriptSequence));
                bind.ExecuteNonQuery();
            }
            tx.Commit();
            return true;
        }
    }

    private static string? FeedbackTarget(SqliteConnection db, SqliteTransaction? tx, ContinuityScope scope,
        string conversationId, long transcriptSequence)
    {
        using var pending = Command(db, tx, """
            SELECT p.item FROM prompts p JOIN tasks t ON t.id=p.item AND t.revision=p.revision AND t.scope=p.scope
            WHERE p.scope=$scope AND p.conversation=$conversation AND p.transcript_seq=$seq;
            """, ("$scope", scope.Key), ("$conversation", ContinuityKeys.Hash(conversationId)), ("$seq", transcriptSequence));
        return pending.ExecuteScalar() as string;
    }

    internal bool HasFeedbackTarget(ContinuityScope scope, string conversationId, long transcriptSequence)
    {
        if (transcriptSequence <= 0 || !ContinuityKeys.IsReference(conversationId)) return false;
        lock (_gate)
            return Open(false) is { } db && FeedbackTarget(db, null, scope, conversationId, transcriptSequence) != null;
    }

    internal bool ApplyFeedback(ContinuityScope scope, string conversationId, ContinuityFeedback feedback, string visitId,
        DateTimeOffset now, long transcriptSequence)
    {
        if (transcriptSequence <= 0 || !ContinuityKeys.IsReference(conversationId) || !ContinuityKeys.IsReference(visitId) ||
            feedback == ContinuityFeedback.Resume) return false;
        lock (_gate)
        {
            if (Open(false) is not { } db) return false;
            using var tx = db.BeginTransaction();
            if (FeedbackTarget(db, tx, scope, conversationId, transcriptSequence) is not string id ||
                !Transition(db, tx, scope, id, feedback, now, visitId)) return false;
            tx.Commit();
            return true;
        }
    }

    internal bool SetState(ContinuityScope scope, string id, ContinuityFeedback feedback, DateTimeOffset now, string? visitId = null)
    {
        if (visitId != null && !ContinuityKeys.IsReference(visitId)) return false;
        lock (_gate)
        {
            if (Open(false) is not { } db) return false;
            using var tx = db.BeginTransaction();
            if (!Transition(db, tx, scope, id, feedback, now, visitId)) return false;
            tx.Commit();
            return true;
        }
    }

    private static bool Transition(SqliteConnection db, SqliteTransaction tx, ContinuityScope scope, string id,
        ContinuityFeedback feedback, DateTimeOffset now, string? visitId)
    {
        var state = feedback switch
        {
            ContinuityFeedback.Later => ContinuityState.Snoozed, ContinuityFeedback.Mute => ContinuityState.Muted,
            ContinuityFeedback.Done => ContinuityState.Completed, ContinuityFeedback.Resume => ContinuityState.Open,
            _ => throw new ArgumentOutOfRangeException(nameof(feedback))
        };
        using var update = Command(db, tx, """
            UPDATE tasks SET state=$state,updated=$now,revision=revision+1,
            blocked_visit=COALESCE($visit,blocked_visit),eligible_after=0
            WHERE scope=$scope AND id=$id AND state<>$state
              AND ($state<>$later OR state=$open);
            """, ("$state", (int)state), ("$now", now.ToUnixTimeMilliseconds()), ("$scope", scope.Key), ("$id", id),
            ("$later", (int)ContinuityState.Snoozed), ("$open", (int)ContinuityState.Open),
            ("$visit", visitId == null ? DBNull.Value : ContinuityKeys.Hash(visitId)));
        if (update.ExecuteNonQuery() != 1) return false;
        using var forget = Command(db, tx, "DELETE FROM prompts WHERE item=$id;", ("$id", id));
        forget.ExecuteNonQuery();
        return true;
    }

    internal IReadOnlyList<ContinuityItem> List(ContinuityScope scope)
    {
        lock (_gate)
        {
            var items = new List<ContinuityItem>();
            if (Open(false) is not { } db) return items;
            using var cmd = Command(db, null, "SELECT " + Columns + " FROM tasks WHERE scope=$scope ORDER BY updated DESC,id;", ("$scope",scope.Key));
            using var rows = cmd.ExecuteReader();
            while (rows.Read()) items.Add(Read(rows));
            return items;
        }
    }

    internal bool Remove(ContinuityScope scope, string id)
    {
        lock (_gate)
        {
            if (Open(false) is not { } db) return false;
            using var cmd = Command(db, null, "DELETE FROM tasks WHERE scope=$scope AND id=$id;", ("$scope", scope.Key), ("$id", id));
            return cmd.ExecuteNonQuery() != 0;
        }
    }

    internal bool Clear(ContinuityScope scope)
    {
        lock (_gate)
        {
            if (Open(false) is not { } db) return false;
            using var cmd = Command(db, null, "DELETE FROM tasks WHERE scope=$scope;", ("$scope", scope.Key));
            return cmd.ExecuteNonQuery() != 0;
        }
    }

    public void Dispose()
    {
        lock (_gate) { _disposed = true; _connection?.Dispose(); _connection = null; }
    }
}
