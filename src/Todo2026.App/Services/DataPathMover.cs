namespace Todo2026.App.Services;

// RED skeleton (plan 06-10 Task 1).
public sealed record MoveCopy(IReadOnlyList<string> CreatedFiles, IReadOnlyList<string> CreatedFolders)
{
    public static MoveCopy Empty { get; } = new([], []);
}

public sealed class DataPathMoveException(string cause, MoveCopy partial, Exception? inner)
    : Exception(cause, inner)
{
    public string Cause { get; } = cause;

    public MoveCopy Partial { get; } = partial;
}

public static class DataPathMover
{
    public static MoveCopy Copy(string oldDataPath, string newDataPath) => MoveCopy.Empty;

    public static void Verify(string oldDataPath, string newDataPath, MoveCopy copy)
    {
    }

    public static void Rollback(MoveCopy copy)
    {
    }

    public static IReadOnlyList<string> DeleteOld(string oldDataPath) => [];
}
