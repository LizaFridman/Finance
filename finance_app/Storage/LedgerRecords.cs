using Microsoft.Data.Sqlite;

namespace Household.Storage;

public sealed record LedgerInput(int Sheet,int Row,DateOnly Date,DateOnly? DebitDate,
    long SignedAgorot,string Fingerprint);

public sealed record LedgerLine(Guid Movement,ReviewSource Source,DateOnly Date,DateOnly? DebitDate,
    long SignedAgorot,ReviewChoice Choice,int EvidenceCount);

public sealed record PostedEvidence(ReviewKey Key, DateOnly Start, DateOnly End);
public sealed record PostedDecision(ReviewChoice? Prior, ReviewChoice Choice, DateTimeOffset When);
public sealed record MovementDetails(IReadOnlyList<PostedEvidence> Evidence, IReadOnlyList<PostedDecision> Decisions);
public sealed record BackupSummary(long Statements, long Movements, long EvidenceRows, long Decisions,
    DateOnly? FirstActivity, DateOnly? LastActivity);

public sealed partial class Vault
{
    void CreateLedgerTables()
    {
        using var tx=db.BeginTransaction();
        using var migration=LedgerCommand(tx,"""
            CREATE TABLE ledger_review (
                slot INTEGER PRIMARY KEY CHECK(slot=1), revision INTEGER NOT NULL, checkpoint TEXT NOT NULL
            );
            CREATE TABLE ledger_statements (
                digest TEXT PRIMARY KEY, bank INTEGER NOT NULL, source INTEGER NOT NULL,
                first_day INTEGER NOT NULL, last_day INTEGER NOT NULL CHECK(last_day>=first_day),
                review_digest TEXT NOT NULL, ordinal INTEGER NOT NULL
            );
            CREATE TABLE ledger_movements (
                id TEXT PRIMARY KEY, bank INTEGER NOT NULL, source INTEGER NOT NULL,
                activity_day INTEGER NOT NULL, debit_day INTEGER, agorot INTEGER NOT NULL,
                fingerprint TEXT NOT NULL, choice INTEGER NOT NULL CHECK(choice IN (1,2,3))
            );
            CREATE TABLE ledger_evidence (
                digest TEXT NOT NULL REFERENCES ledger_statements(digest),
                sheet INTEGER NOT NULL, row_number INTEGER NOT NULL,
                movement TEXT NOT NULL REFERENCES ledger_movements(id),
                PRIMARY KEY(digest,sheet,row_number), UNIQUE(digest,movement)
            );
            CREATE INDEX ledger_movement_evidence ON ledger_evidence(movement);
            CREATE TABLE ledger_decisions (
                sequence INTEGER PRIMARY KEY, movement TEXT NOT NULL REFERENCES ledger_movements(id),
                prior INTEGER, choice INTEGER NOT NULL, changed_utc TEXT NOT NULL
            );
            CREATE TRIGGER ledger_initial_decision AFTER INSERT ON ledger_movements BEGIN
                INSERT INTO ledger_decisions(movement,choice,changed_utc)
                VALUES(NEW.id,NEW.choice,strftime('%Y-%m-%dT%H:%M:%fZ','now'));
            END;
            CREATE TRIGGER ledger_revised_decision AFTER UPDATE OF choice ON ledger_movements
            WHEN OLD.choice<>NEW.choice BEGIN
                INSERT INTO ledger_decisions(movement,prior,choice,changed_utc)
                VALUES(NEW.id,OLD.choice,NEW.choice,strftime('%Y-%m-%dT%H:%M:%fZ','now'));
            END;
            CREATE TABLE ledger_coverage (
                sequence INTEGER PRIMARY KEY, digest TEXT NOT NULL REFERENCES ledger_statements(digest),
                first_day INTEGER NOT NULL, last_day INTEGER NOT NULL, changed_utc TEXT NOT NULL
            );
            CREATE TRIGGER ledger_initial_coverage AFTER INSERT ON ledger_statements BEGIN
                INSERT INTO ledger_coverage(digest,first_day,last_day,changed_utc)
                VALUES(NEW.digest,NEW.first_day,NEW.last_day,strftime('%Y-%m-%dT%H:%M:%fZ','now'));
            END;
            CREATE TRIGGER ledger_revised_coverage AFTER UPDATE ON ledger_statements
            WHEN OLD.first_day<>NEW.first_day OR OLD.last_day<>NEW.last_day BEGIN
                INSERT INTO ledger_coverage(digest,first_day,last_day,changed_utc)
                VALUES(NEW.digest,NEW.first_day,NEW.last_day,strftime('%Y-%m-%dT%H:%M:%fZ','now'));
            END;
            PRAGMA user_version=3;
            """);
        migration.ExecuteNonQuery();
        tx.Commit();
    }

    public void PostReviewed(ReviewJournal journal,string digest,IReadOnlyList<LedgerInput> rows)
    {
        using var reviewLock=journal.LockCurrent();
        var file=journal.Find(digest);
        if(file is null || file.Source.Number<1 || file.Start is not DateOnly start ||
            file.End is not DateOnly end || start>end)
            throw new InvalidOperationException("Confirm the statement source and coverage before posting.");
        if(rows.Count==0 || digest.Length!=64 || !digest.All(char.IsAsciiHexDigit))
            throw new ArgumentException("Invalid statement evidence.");
        journal.ValidateMapping(digest,rows.Select(row=>(row.Sheet,row.Row,row.Fingerprint)));
        var items=file.Items.ToDictionary(i=>(i.Key.Sheet,i.Key.Row));
        using var tx=db.BeginTransaction();
        var (_,previous)=ReadReviewHead(tx);
        if(!journal.Follows(previous))
            throw new InvalidOperationException("Unlock the ledger to reconcile a different review checkpoint.");
        using var revision=LedgerCommand(tx,"""
            INSERT INTO ledger_review VALUES(1,$revision,$checkpoint)
            ON CONFLICT(slot) DO UPDATE SET revision=excluded.revision,checkpoint=excluded.checkpoint
            WHERE revision<excluded.revision OR
                  (revision=excluded.revision AND checkpoint=excluded.checkpoint)
            """,("$revision",journal.Revision),("$checkpoint",journal.Checkpoint.ToString("N")));
        if(revision.ExecuteNonQuery()!=1)
            throw new InvalidOperationException("The ledger has a newer or different review revision.");

        using var statement=LedgerCommand(tx,"""
            INSERT INTO ledger_statements VALUES($digest,$bank,$source,$first,$last,$reviewDigest,0)
            ON CONFLICT(digest) DO UPDATE SET first_day=excluded.first_day,last_day=excluded.last_day
            WHERE bank=excluded.bank AND source=excluded.source AND review_digest=excluded.review_digest
            """,("$digest",digest.ToUpperInvariant()),("$bank",file.Source.Bank),
            ("$source",file.Source.Number),("$first",start.DayNumber),("$last",end.DayNumber),
            ("$reviewDigest",digest));
        if(statement.ExecuteNonQuery()!=1)
            throw new InvalidOperationException("The archived statement source changed.");
        foreach(var row in rows)
        {
            var item=items[(row.Sheet,row.Row)];
            var choice=journal.Choice(item.Key);
            if(choice is not (ReviewChoice.Shared or ReviewChoice.Personal or ReviewChoice.Excluded))
                throw new InvalidOperationException("Resolve all statement rows before posting.");
            if(item.Movement==Guid.Empty)
                throw new InvalidDataException("The reviewed movement has no identity.");
            var movement=item.Movement.ToString("N");
            using var save=LedgerCommand(tx,"""
                INSERT INTO ledger_movements VALUES($id,$bank,$source,$day,$debit,$agorot,$fingerprint,$choice)
                ON CONFLICT(id) DO UPDATE SET choice=excluded.choice
                WHERE bank=excluded.bank AND source=excluded.source AND activity_day=excluded.activity_day
                  AND debit_day IS excluded.debit_day AND agorot=excluded.agorot AND fingerprint=excluded.fingerprint
                """,("$id",movement),("$bank",file.Source.Bank),("$source",file.Source.Number),
                ("$day",row.Date.DayNumber),("$debit",row.DebitDate?.DayNumber),("$agorot",row.SignedAgorot),
                ("$fingerprint",row.Fingerprint),("$choice",(int)choice));
            if(save.ExecuteNonQuery()!=1)
                throw new InvalidOperationException("The movement source or financial facts changed.");

            using var evidence=LedgerCommand(tx,"""
                INSERT INTO ledger_evidence VALUES($digest,$sheet,$row,$id)
                ON CONFLICT(digest,sheet,row_number) DO UPDATE SET movement=excluded.movement
                WHERE movement=excluded.movement
                """,("$digest",digest.ToUpperInvariant()),("$sheet",row.Sheet),("$row",row.Row),("$id",movement));
            if(evidence.ExecuteNonQuery()!=1)
                throw new InvalidOperationException("The archived statement mapping changed.");
        }
        using var order=LedgerCommand(tx,"UPDATE ledger_statements SET ordinal=$ordinal WHERE review_digest=$digest AND ordinal<>$ordinal",
            ("$ordinal",0),("$digest",string.Empty));
        for(int index=0;index<journal.Files.Count;index++)
        {
            order.Parameters["$ordinal"].Value=index;
            order.Parameters["$digest"].Value=journal.Files[index].Digest;
            order.ExecuteNonQuery();
        }
        journal.ProtectPosting(digest,previous);
        tx.Commit();
    }

    public IReadOnlyList<LedgerLine> LedgerLines()
    {
        using var command=LedgerCommand(null,"""
            SELECT id,bank,source,activity_day,debit_day,agorot,choice,
                   (SELECT COUNT(*) FROM ledger_evidence WHERE movement=id)
            FROM ledger_movements ORDER BY activity_day,id
            """);
        using var reader=command.ExecuteReader();
        List<LedgerLine> lines=[];
        while(reader.Read())
            lines.Add(new(Guid.ParseExact(reader.GetString(0),"N"),new(reader.GetBoolean(1),reader.GetInt32(2)),
                DateOnly.FromDayNumber(reader.GetInt32(3)),
                reader.IsDBNull(4) ? null : DateOnly.FromDayNumber(reader.GetInt32(4)),
                reader.GetInt64(5),(ReviewChoice)reader.GetInt32(6),reader.GetInt32(7)));
        return lines;
    }

    internal BackupSummary SummarizeBackup()
    {
        using var command = LedgerCommand(null, """
            SELECT (SELECT COUNT(*) FROM ledger_statements), COUNT(*),
                   (SELECT COUNT(*) FROM ledger_evidence), (SELECT COUNT(*) FROM ledger_decisions),
                   MIN(activity_day), MAX(activity_day)
            FROM ledger_movements
            """);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) throw new InvalidDataException("Missing backup summary.");
        return new(reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2), reader.GetInt64(3),
            reader.IsDBNull(4) ? null : DateOnly.FromDayNumber(reader.GetInt32(4)),
            reader.IsDBNull(5) ? null : DateOnly.FromDayNumber(reader.GetInt32(5)));
    }

    public MovementDetails Details(Guid movement)
    {
        // Read both lists from one committed snapshot. Draft review edits have no place here.
        using var tx = db.BeginTransaction(deferred: true);
        string id = movement.ToString("N");
        using var sources = LedgerCommand(tx, """
            SELECT e.digest,e.sheet,e.row_number,s.first_day,s.last_day
            FROM ledger_evidence e JOIN ledger_statements s ON s.digest=e.digest
            WHERE e.movement=$id ORDER BY e.digest
            """, ("$id", id));
        List<PostedEvidence> evidence = [];
        using (var reader = sources.ExecuteReader())
            while (reader.Read())
                evidence.Add(new(new(reader.GetString(0), reader.GetInt32(1), reader.GetInt32(2)),
                    DateOnly.FromDayNumber(reader.GetInt32(3)), DateOnly.FromDayNumber(reader.GetInt32(4))));

        using var changes = LedgerCommand(tx, """
            SELECT prior,choice,changed_utc FROM ledger_decisions WHERE movement=$id ORDER BY sequence
            """, ("$id", id));
        List<PostedDecision> decisions = [];
        using (var reader = changes.ExecuteReader())
            while (reader.Read())
                decisions.Add(new(reader.IsDBNull(0) ? null : (ReviewChoice)reader.GetInt32(0),
                    (ReviewChoice)reader.GetInt32(1),
                    DateTimeOffset.Parse(reader.GetString(2), System.Globalization.CultureInfo.InvariantCulture)));
        if (evidence.Count == 0 || decisions.Count == 0)
            throw new InvalidDataException("Missing posted evidence or decision history.");
        tx.Commit();
        return new(evidence, decisions);
    }

    public IReadOnlyList<string> ArchivedDigests()
    {
        using var command=LedgerCommand(null,"SELECT digest FROM ledger_statements ORDER BY digest");
        using var reader=command.ExecuteReader();
        List<string> digests=[];
        while(reader.Read()) digests.Add(reader.GetString(0));
        return digests;
    }

    public ReviewJournal RestorePostedReview(string directory)
    {
        using var tx=db.BeginTransaction(deferred:true);
        var (revision,checkpoint)=ReadReviewHead(tx);

        using var statements=LedgerCommand(tx,"""
            SELECT s.review_digest,s.bank,s.source,s.first_day,s.last_day,e.sheet,e.row_number,
                   m.fingerprint,m.id
            FROM ledger_statements s JOIN ledger_evidence e ON e.digest=s.digest
            JOIN ledger_movements m ON m.id=e.movement
            ORDER BY s.ordinal,s.digest,e.sheet,e.row_number
            """);
        List<(string Digest,ReviewSource Source,DateOnly Start,DateOnly End,ReviewItem Item)> rows=[];
        using(var reader=statements.ExecuteReader())
            while(reader.Read())
            {
                string digest=reader.GetString(0);
                ReviewKey key=new(digest,reader.GetInt32(5),reader.GetInt32(6));
                rows.Add((digest,new(reader.GetBoolean(1),reader.GetInt32(2)),
                    DateOnly.FromDayNumber(reader.GetInt32(3)),DateOnly.FromDayNumber(reader.GetInt32(4)),
                    new(key,reader.GetString(7),Guid.ParseExact(reader.GetString(8),"N"))));
            }
        var files=rows.GroupBy(row=>(row.Digest,row.Source,row.Start,row.End))
            .Select(group=>new ReviewedFile(group.Key.Digest,group.Key.Source,group.Key.Start,group.Key.End,
                group.Select(row=>row.Item).ToArray())).ToList();

        using var decisions=LedgerCommand(tx,"""
            SELECT movement,choice,changed_utc FROM ledger_decisions ORDER BY sequence
            """);
        List<Decision> changes=[];
        using(var reader=decisions.ExecuteReader())
            while(reader.Read())
                changes.Add(new(Guid.ParseExact(reader.GetString(0),"N"),(ReviewChoice)reader.GetInt32(1),
                    DateTimeOffset.Parse(reader.GetString(2),System.Globalization.CultureInfo.InvariantCulture)));
        tx.Commit();
        return ReviewJournal.RestorePosted(directory,revision,checkpoint,files,changes);
    }

    (long Revision,Guid Checkpoint) ReadReviewHead(SqliteTransaction tx)
    {
        using var metadata=LedgerCommand(tx,"SELECT revision,checkpoint FROM ledger_review WHERE slot=1");
        using var reader=metadata.ExecuteReader();
        return reader.Read() ? (reader.GetInt64(0),Guid.ParseExact(reader.GetString(1),"N")) : (0,Guid.Empty);
    }

    public void CheckIntegrity()
    {
        using var tx=db.BeginTransaction(deferred:true);
        using var cipher=LedgerCommand(tx,"PRAGMA cipher_integrity_check");
        if(cipher.ExecuteScalar() is not null)
            throw new InvalidDataException("Encrypted database page verification failed.");
        using var integrity=LedgerCommand(tx,"PRAGMA integrity_check");
        if(!Equals(integrity.ExecuteScalar(),"ok"))
            throw new InvalidDataException("Database integrity check failed.");
        using var foreignKeys=LedgerCommand(tx,"PRAGMA foreign_key_check");
        if(foreignKeys.ExecuteScalar() is not null)
            throw new InvalidDataException("Database contains broken evidence references.");
        using var evidence=LedgerCommand(tx,"""
            SELECT 1 FROM ledger_evidence e
            JOIN ledger_movements m ON m.id=e.movement
            JOIN ledger_statements s ON s.digest=e.digest
            WHERE m.bank<>s.bank OR m.source<>s.source
            UNION ALL
            SELECT 1 FROM ledger_movements m
            WHERE NOT EXISTS(SELECT 1 FROM ledger_evidence e WHERE e.movement=m.id)
            UNION ALL
            SELECT 1 FROM ledger_statements s
            WHERE NOT EXISTS(SELECT 1 FROM ledger_evidence e WHERE e.digest=s.digest)
            LIMIT 1
            """);
        if(evidence.ExecuteScalar() is not null)
            throw new InvalidDataException("Database contains inconsistent statement evidence.");
        tx.Commit();
    }

    SqliteCommand LedgerCommand(SqliteTransaction? transaction,string sql,params (string Name,object? Value)[] values)
    {
        var command=db.CreateCommand();
        command.CommandText=sql;
        command.Transaction=transaction;
        foreach(var (name,value) in values)
            command.Parameters.AddWithValue(name,value??DBNull.Value);
        return command;
    }
}

public sealed partial class LedgerStore
{
    public MovementDetails Details(Guid movement)
    {
        lock (gate)
        {
            ThrowIfDisposed();
            return vault.Details(movement);
        }
    }

    public ReviewJournal RestorePostedReview(string directory)
    {
        lock(gate)
        {
            ThrowIfDisposed();
            return vault.RestorePostedReview(directory);
        }
    }
}
