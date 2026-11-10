using System.IO;

namespace Todo2026.Tests.Support;

internal static class RepoRoot
{
    public static string Find()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Todo2026.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Todo2026.slnx was not found in any parent of " + AppContext.BaseDirectory);
    }
}
