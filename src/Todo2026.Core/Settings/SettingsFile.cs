using System.Text;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Todo2026.Core.Settings;

// Concrete type only: no tag-driven type selection (T-1-05).
public sealed class SettingsDocument
{
    public string? DataPath { get; set; }
}

public enum SettingsLoadStatus
{
    Missing,
    Valid,
    Invalid,
    Unreadable,
}

public sealed record SettingsLoadResult(SettingsLoadStatus Status, string? StoredDataPath, string? Problem)
{
    public static SettingsLoadResult Missing() => new(SettingsLoadStatus.Missing, null, null);

    public static SettingsLoadResult Valid(string storedDataPath) => new(SettingsLoadStatus.Valid, storedDataPath, null);

    public static SettingsLoadResult Invalid(string problem) => new(SettingsLoadStatus.Invalid, null, problem);

    public static SettingsLoadResult Unreadable(string problem) => new(SettingsLoadStatus.Unreadable, null, problem);
}

public enum SettingsWriteOutcome
{
    Created,
    AlreadyExists,
    Replaced,
    Failed,
}

public sealed record SettingsWriteResult(SettingsWriteOutcome Outcome, string? Problem);

public static class SettingsFile
{
    public const long MaxSizeBytes = 65536;

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public static SettingsLoadResult Load(string path)
    {
        if (!File.Exists(path))
        {
            return SettingsLoadResult.Missing();
        }

        try
        {
            if (new FileInfo(path).Length > MaxSizeBytes)
            {
                return SettingsLoadResult.Invalid("the file is larger than 64 KB");
            }

            var text = File.ReadAllText(path, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(text))
            {
                return SettingsLoadResult.Invalid("the file is empty");
            }

            var deserializer = new DeserializerBuilder()
                .WithNamingConvention(CamelCaseNamingConvention.Instance)
                .Build();

            SettingsDocument? document = deserializer.Deserialize<SettingsDocument?>(text);
            if (document is null || string.IsNullOrWhiteSpace(document.DataPath))
            {
                return SettingsLoadResult.Invalid("dataPath is missing or empty");
            }

            if (!DataPathValidator.TryValidate(document.DataPath, out var problem))
            {
                return SettingsLoadResult.Invalid(problem);
            }

            return SettingsLoadResult.Valid(document.DataPath);
        }
        catch (YamlException ex)
        {
            // Plain words with the line; the parser's own message can name internal types.
            return SettingsLoadResult.Invalid($"line {ex.Start.Line} is not a setting Todo2026 understands (the only setting is dataPath)");
        }
        catch (IOException)
        {
            return SettingsLoadResult.Unreadable("the file could not be read because another program may be using it");
        }
        catch (UnauthorizedAccessException)
        {
            return SettingsLoadResult.Unreadable("the file could not be read: access to it is denied");
        }
    }

    // Temp file plus a no-overwrite move: an interrupted write leaves no settings.yaml or a complete one,
    // and an existing settings.yaml is never overwritten (T-1-09).
    public static SettingsWriteResult CreateNew(string path, string storedDataPath)
    {
        if (File.Exists(path))
        {
            return new SettingsWriteResult(SettingsWriteOutcome.AlreadyExists, null);
        }

        var tempPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(tempPath, Serialize(storedDataPath), Utf8NoBom);

            try
            {
                File.Move(tempPath, path, overwrite: false);
                return new SettingsWriteResult(SettingsWriteOutcome.Created, null);
            }
            catch (IOException) when (File.Exists(path))
            {
                TryDelete(tempPath);
                return new SettingsWriteResult(SettingsWriteOutcome.AlreadyExists, null);
            }
        }
        catch (IOException ex)
        {
            TryDelete(tempPath);
            return new SettingsWriteResult(SettingsWriteOutcome.Failed, ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            TryDelete(tempPath);
            return new SettingsWriteResult(SettingsWriteOutcome.Failed, ex.Message);
        }
    }

    // Change Data Path 6 (T-06-15): the CreateNew format, written to a temp file in the same folder and moved over the existing
    // file. A failed write leaves the old settings.yaml intact and no temp file behind; the cause is a plain sentence.
    public static SettingsWriteResult Replace(string path, string storedDataPath)
    {
        var tempPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(tempPath, Serialize(storedDataPath), Utf8NoBom);
            File.Move(tempPath, path, overwrite: true);
            return new SettingsWriteResult(SettingsWriteOutcome.Replaced, null);
        }
        catch (IOException)
        {
            TryDelete(tempPath);
            return new SettingsWriteResult(
                SettingsWriteOutcome.Failed,
                $"the settings file {path} could not be saved because another program may be using it");
        }
        catch (UnauthorizedAccessException)
        {
            TryDelete(tempPath);
            return new SettingsWriteResult(SettingsWriteOutcome.Failed, $"the settings file {path} could not be saved: access to it is denied");
        }
    }

    // The file contract uses LF line endings on every platform.
    private static string Serialize(string storedDataPath)
    {
        var serializer = new SerializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();
        var yaml = serializer.Serialize(new SettingsDocument { DataPath = storedDataPath })
            .Replace("\r\n", "\n", StringComparison.Ordinal);
        return yaml.EndsWith('\n') ? yaml : yaml + "\n";
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // best effort: the temp file name is unique and never read back
        }
        catch (UnauthorizedAccessException)
        {
            // best effort: the temp file name is unique and never read back
        }
    }
}
