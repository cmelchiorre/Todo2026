namespace Todo2026.Core.Settings;

public static class DataPathValidator
{
    private static readonly string[] ReservedNames =
    [
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    ];

    public static bool TryValidate(string? stored, out string problem)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            problem = "the Data Path is blank";
            return false;
        }

        if (stored.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            problem = "the path contains characters Windows does not allow";
            return false;
        }

        if (stored.StartsWith(@"\\.\", StringComparison.Ordinal) || stored.StartsWith(@"\\?\", StringComparison.Ordinal))
        {
            problem = "device paths are not allowed as a Data Path";
            return false;
        }

        if (Path.IsPathRooted(stored) && !Path.IsPathFullyQualified(stored))
        {
            problem = "the path is rooted but not fully qualified (a drive-relative or drive-less path)";
            return false;
        }

        foreach (var segment in stored.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries))
        {
            var dot = segment.IndexOf('.', StringComparison.Ordinal);
            var name = (dot >= 0 ? segment[..dot] : segment).TrimEnd(' ');
            if (Array.Exists(ReservedNames, reserved => string.Equals(reserved, name, StringComparison.OrdinalIgnoreCase)))
            {
                problem = $"the path uses the reserved Windows device name '{name}'";
                return false;
            }
        }

        problem = string.Empty;
        return true;
    }
}
