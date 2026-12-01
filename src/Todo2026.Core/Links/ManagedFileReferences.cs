using System.Security;
using Todo2026.Core.Contents;
using Todo2026.Core.Domain;

namespace Todo2026.Core.Links;

// Which managed LINK files are still referenced (code review WR-07, the architect's decision): a managed file is never deleted from
// disk while something still references it. A reference is a LINK target or an embedded link of the Contents (a Hyperlink
// NavigateUri) that names the same managed file, however its relative path is spelled (the ManagedPath.Normalize key, compared with
// KeyComparer). Every deletion point asks here, and only when a managed file is about to be offered for deletion or deleted, never on
// a hot path: Remove LINK (the three-choice dialog), Save ITEM (the staged and unlinked created files), Delete ITEM (the files the
// managed-files dialog lists) and Export ARCHIVE with the deletion of the exported ITEMs (the same dialog, D-21).
//
// Fail-safe: Contents that cannot be read as XML are searched for the file name instead (ignoring case, as typed or XML-escaped), so
// an unreadable document keeps every file it mentions. Pure work over the values given, no store and no disk access.
public static class ManagedFileReferences
{
    // The keys among `keys` (each taken as its Normalize key; a text that is not a managed file is ignored) that the given LINK
    // targets or the embedded links of `contents` reference, as Normalize keys.
    public static HashSet<string> ReferencedIn(IEnumerable<string> linkTargets, string contents, IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(linkTargets);
        var wanted = KeySet(keys);
        var found = new HashSet<string>(ManagedPath.KeyComparer);
        if (wanted.Count > 0)
        {
            Collect(linkTargets, contents, wanted, found);
        }

        return found;
    }

    // The keys among `keys` that any ITEM of `items` other than `excludedId` references by a LINK or by an embedded link of its
    // Contents. Every stored ITEM counts, whatever its Status (BACKLOG and ARCHIVE alike).
    public static HashSet<string> ReferencedByOtherItems(IEnumerable<Item> items, Guid excludedId, IEnumerable<string> keys) =>
        ReferencedByItemsOutside(items, new HashSet<Guid> { excludedId }, keys);

    // The multi-ITEM form (Export ARCHIVE 6b, ARCH-07): the keys among `keys` that any ITEM of `items` whose id is not in
    // `excludedIds` references by a LINK or by an embedded link of its Contents, archived or not. The excluded ITEMs go away
    // together, so their own references do not count; one rule for one ITEM and for several (WR-07).
    public static HashSet<string> ReferencedByItemsOutside(IEnumerable<Item> items, IReadOnlySet<Guid> excludedIds, IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(excludedIds);
        var wanted = KeySet(keys);
        var found = new HashSet<string>(ManagedPath.KeyComparer);
        foreach (var item in items)
        {
            if (found.Count == wanted.Count)
            {
                break; // every key is referenced already
            }

            if (!excludedIds.Contains(item.Id))
            {
                Collect(item.Links.Select(link => link.Target), item.Contents ?? "", wanted, found);
            }
        }

        return found;
    }

    private static HashSet<string> KeySet(IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        return new HashSet<string>(keys.Select(key => ManagedPath.Normalize(key)).OfType<string>(), ManagedPath.KeyComparer);
    }

    private static void Collect(IEnumerable<string> linkTargets, string contents, HashSet<string> wanted, HashSet<string> found)
    {
        foreach (var target in linkTargets)
        {
            AddIfWanted(target, wanted, found);
        }

        if (found.Count == wanted.Count || string.IsNullOrWhiteSpace(contents))
        {
            return;
        }

        if (ContentsXaml.LinkTargets(contents) is { } embedded)
        {
            foreach (var target in embedded)
            {
                AddIfWanted(target, wanted, found);
            }

            return;
        }

        // The Contents cannot be read: any mention of the file name keeps the file.
        foreach (var key in wanted)
        {
            if (!found.Contains(key) && MentionsFileName(contents, key))
            {
                found.Add(key);
            }
        }
    }

    private static void AddIfWanted(string target, HashSet<string> wanted, HashSet<string> found)
    {
        if (ManagedPath.Normalize(target ?? "") is { } key && wanted.TryGetValue(key, out var wantedKey))
        {
            found.Add(wantedKey);
        }
    }

    private static bool MentionsFileName(string contents, string key)
    {
        var name = key[(key.LastIndexOf('\\') + 1)..];
        return contents.Contains(name, StringComparison.OrdinalIgnoreCase)
            || contents.Contains(SecurityElement.Escape(name), StringComparison.OrdinalIgnoreCase);
    }
}
