using System.Globalization;
using LiteDB;

namespace Todo2026.Core.Storage;

public static class StoreCollections
{
    public const string Items = "items";
    public const string Tags = "tags";
    public const string BacklogOrder = "backlog_order";
}

// Owns the database when ready: disposing the result closes the store.
public sealed record StoreOpenResult(LiteDatabase? Database, bool Created, string? UnavailableCause) : IDisposable
{
    public bool IsReady => Database is not null;

    public static StoreOpenResult Ready(LiteDatabase database, bool created) => new(database, created, null);

    public static StoreOpenResult Unavailable(string cause) => new(null, false, cause);

    public void Dispose() => Database?.Dispose();
}

// The only place in src/ that constructs a LiteDatabase (arch §1.4, DC-05).
public static class StoreFile
{
    public const string FileName = "Todo2026.db";

    // The LiteDB sidecar next to the data file: it holds writes that are not yet checkpointed. It is data of the application
    // (Change Data Path 2c) and travels with the store when the Data Path moves (Pitfalls 1, 19).
    public const string LogFileName = "Todo2026-log.db";

    public const int SchemaVersion = 1;

    // LiteDB 5 file format: the page size, and the text its header page holds at a fixed offset.
    private const int PageSize = 8192;
    private const int HeaderTextOffset = 32;
    private static ReadOnlySpan<byte> HeaderText => "** This is a LiteDB file **"u8;

    // D-27 step 3: opens a copied data file read-only and reports whether it is a store of this schema whose documents (ITEMs,
    // TAGs, BACKLOG order) can be read.
    // The read-only open writes nothing (the file timestamp stays). Any failure means "not a usable copy".
    public static bool IsReadableCopy(string absoluteDbPath)
    {
        if (!File.Exists(absoluteDbPath))
        {
            return false;
        }

        try
        {
            var connection = new ConnectionString
            {
                Filename = absoluteDbPath,
                Connection = ConnectionType.Direct,
                ReadOnly = true,
                Collation = new Collation(CultureInfo.InvariantCulture.LCID, CompareOptions.Ordinal),
            };

            using var database = new LiteDatabase(connection, StoreMapper.Create());
            if (database.UserVersion != SchemaVersion)
            {
                return false;
            }

            // Every document is read, not counted: a count answers from the index alone. An empty store may lack a collection.
            foreach (var name in new[] { StoreCollections.Items, StoreCollections.Tags, StoreCollections.BacklogOrder })
            {
                if (database.CollectionExists(name))
                {
                    _ = database.GetCollection(name).FindAll().ToList();
                }
            }

            return true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return false;
        }
    }

    public static LiteDatabase Open(string absoluteDbPath)
    {
        // ConnectionString object, never string concatenation: a Data Path containing ';' or '=' must not inject options (T-1-06).
        var connection = new ConnectionString
        {
            Filename = absoluteDbPath,
            Connection = ConnectionType.Direct,
            Collation = new Collation(CultureInfo.InvariantCulture.LCID, CompareOptions.Ordinal),
        };

        return new LiteDatabase(connection, StoreMapper.Create());
    }

    public static void InitializeNew(LiteDatabase database)
    {
        database.GetCollection(StoreCollections.Tags).EnsureIndex("NameKey", "$.NameKey", unique: true);
        database.UserVersion = SchemaVersion;
    }

    // True for an empty file (an interrupted creation) and for a file whose first page carries the LiteDB header text.
    private static bool IsStoreOrEmpty(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        if (stream.Length == 0)
        {
            return true;
        }

        if (stream.Length < PageSize)
        {
            return false;
        }

        var header = new byte[HeaderTextOffset + HeaderText.Length];
        stream.ReadExactly(header);
        return header.AsSpan(HeaderTextOffset).SequenceEqual(HeaderText);
    }

    // Nothing is created before the decision to create is made (research Pitfall 2).
    public static StoreOpenResult OpenOrCreate(string dataPath, bool mayCreateFolder)
    {
        if (!Directory.Exists(dataPath))
        {
            if (File.Exists(dataPath))
            {
                return StoreOpenResult.Unavailable(StoreFailure.NotAFolder);
            }

            if (!mayCreateFolder)
            {
                return StoreOpenResult.Unavailable(StoreFailure.FolderMissing);
            }

            try
            {
                Directory.CreateDirectory(dataPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return StoreOpenResult.Unavailable(StoreFailure.CannotCreate + " " + StoreFailure.Describe(ex));
            }
        }

        var databasePath = Path.Combine(dataPath, FileName);
        var existed = File.Exists(databasePath);
        LiteDatabase? database = null;
        try
        {
            // Checked before LiteDB opens the file: it takes a file shorter than one page for an empty one and cuts any other
            // file to whole pages, so data that cannot be read would be changed (Start APPLICATION 3b).
            if (existed && !IsStoreOrEmpty(databasePath))
            {
                return StoreOpenResult.Unavailable(StoreFailure.Damaged);
            }

            database = Open(databasePath);
            var version = database.UserVersion;

            if (version > SchemaVersion)
            {
                database.Dispose();
                return StoreOpenResult.Unavailable(StoreFailure.NewerVersion);
            }

            if (version == SchemaVersion)
            {
                return StoreOpenResult.Ready(database, created: false);
            }

            // UserVersion 0: either a fresh file or an interrupted creation.
            if (database.GetCollectionNames().Any())
            {
                database.Dispose();
                return StoreOpenResult.Unavailable(StoreFailure.Damaged);
            }

            InitializeNew(database);
            return StoreOpenResult.Ready(database, created: !existed);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            database?.Dispose();
            return StoreOpenResult.Unavailable(StoreFailure.DescribeOpen(ex));
        }
    }
}
