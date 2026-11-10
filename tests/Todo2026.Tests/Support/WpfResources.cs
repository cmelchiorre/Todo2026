using System.IO.Packaging;
using System.Windows;

namespace Todo2026.Tests.Support;

internal static class WpfResources
{
    // Loads a component resource of the App assembly through the pack scheme (assembly short name Todo2026, research A16).
    // Callers must run on an STA thread.
    public static ResourceDictionary Load(string componentPath)
    {
        // Touching the pack URI type registers the pack scheme for this process.
        _ = PackUriHelper.UriSchemePack;

        return new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/Todo2026;component/" + componentPath, UriKind.Absolute),
        };
    }
}
