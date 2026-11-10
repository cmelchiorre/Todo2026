using LiteDB;

namespace Todo2026.Core.Startup;

public enum StoreStatus
{
    Ready,
    Unavailable,
}

public sealed record StartupNotice(string Title, string Detail);

public sealed class StartupResult
{
    public required string SettingsFilePath { get; init; }

    public required string StoredDataPath { get; init; }

    public required string DataPath { get; init; }

    public required bool IsFirstRun { get; init; }

    public required StoreStatus Status { get; init; }

    public LiteDatabase? Database { get; init; }

    public string? UnavailableCause { get; init; }

    public required IReadOnlyList<StartupNotice> Notices { get; init; }
}
