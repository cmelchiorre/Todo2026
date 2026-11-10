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
    public const int SchemaVersion = 1;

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

    public static StoreOpenResult OpenOrCreate(string dataPath, bool mayCreateFolder)
    {
        if (!Directory.Exists(dataPath))
        {
            if (!mayCreateFolder)
            {
                return StoreOpenResult.Unavailable("The folder does not exist; the drive may be disconnected or the folder removed.");
            }

            try
            {
                Directory.CreateDirectory(dataPath);
            }
            catch (IOException ex)
            {
                return StoreOpenResult.Unavailable(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StoreOpenResult.Unavailable(ex.Message);
            }
        }

        var databasePath = Path.Combine(dataPath, FileName);
        var existed = File.Exists(databasePath);
        LiteDatabase? database = null;
        try
        {
            database = Open(databasePath);
            var version = database.UserVersion;

            if (version > SchemaVersion)
            {
                database.Dispose();
                return StoreOpenResult.Unavailable("The data was created by a newer version of Todo2026.");
            }

            if (version == SchemaVersion)
            {
                return StoreOpenResult.Ready(database, created: false);
            }

            // UserVersion 0: either a fresh file or an interrupted creation.
            var hasCollections = database.GetCollectionNames().Any();
            if (hasCollections)
            {
                database.Dispose();
                return StoreOpenResult.Unavailable("The file is not a Todo2026 data file.");
            }

            InitializeNew(database);
            return StoreOpenResult.Ready(database, created: !existed);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or LiteException)
        {
            database?.Dispose();
            return StoreOpenResult.Unavailable(ex.Message);
        }
    }
}
