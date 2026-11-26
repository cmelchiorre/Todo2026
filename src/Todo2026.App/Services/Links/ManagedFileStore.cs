namespace Todo2026.App.Services.Links;

// A managed LINK file that Save could not delete, named by its file name, with the plain cause.
public sealed record FileLeftOnDisk(string FileName, string Cause);

// RED skeleton (plan 05-09 Task 1): resolves nothing and deletes nothing yet.
public sealed class ManagedFileStore(string dataPath)
{
    private readonly string _dataPath = dataPath;

    public string? Resolve(string relativeTarget) => _dataPath.Length < 0 ? relativeTarget : null;

    public IReadOnlyList<FileLeftOnDisk> DeleteFiles(IEnumerable<string> relativeTargets) =>
        _dataPath.Length < 0 ? [new FileLeftOnDisk(relativeTargets.First(), "")] : [];
}
