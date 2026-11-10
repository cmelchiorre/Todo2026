using LiteDB;

namespace Todo2026.Core.Storage;

// Plain cause texts for an unavailable Data Path (Start APPLICATION 3b). Users read these, so they contain no technical detail.
public static class StoreFailure
{
    public const string FolderMissing = "The folder does not exist. The drive may be disconnected or the folder may have been moved or removed.";
    public const string NotAFolder = "The path points to a file, not a folder.";
    public const string NoPermission = "Todo2026 has no permission to read and write this folder or its data file.";
    public const string InUse = "The data file is in use by another program. Another Todo2026 may already be running.";
    public const string Damaged = "The data file is damaged or is not a Todo2026 data file.";
    public const string NewerVersion = "The data was created by a newer version of Todo2026.";
    public const string CannotCreate = "The folder could not be created.";
    public const string InvalidPath = "The path is not a valid folder path.";

    private const string SystemReportedPrefix = "The system reported: ";
    private const int ErrorSharingViolation = 32;
    private const int ErrorLockViolation = 33;

    // Any failure while opening the data file that is not an IO or permission problem means the file cannot be used:
    // LiteDB can throw many exception types for a corrupt header. Nothing is written in either case.
    public static string DescribeOpen(Exception exception) => FindKnownCause(exception) ?? Damaged;

    // Describes a failure while creating a folder or a file. Unknown causes keep the system's message.
    public static string Describe(Exception exception)
    {
        var known = FindKnownCause(exception);
        if (known is not null)
        {
            return known;
        }

        if (exception is LiteException)
        {
            return Damaged;
        }

        if (exception is PathTooLongException or ArgumentException or NotSupportedException)
        {
            return InvalidPath;
        }

        return SystemReportedPrefix + exception.Message;
    }

    // The inner exceptions are searched first: LiteDB can wrap the IO error of a locked file in its own exception.
    private static string? FindKnownCause(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is DirectoryNotFoundException or DriveNotFoundException)
            {
                return FolderMissing;
            }

            if (current is UnauthorizedAccessException)
            {
                return NoPermission;
            }

            if (current is IOException io && (io.HResult & 0xFFFF) is ErrorSharingViolation or ErrorLockViolation)
            {
                return InUse;
            }
        }

        return null;
    }
}
