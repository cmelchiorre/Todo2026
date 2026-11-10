namespace Todo2026.Core.Actions;

// One row of the Action Registry (ui-ux-specs §2). Id is the spec id without the "<Action:" and ">" wrapper.
public sealed record ActionDefinition(string Id, string Surface, string Label, IReadOnlyList<string> Shortcuts, string Trigger);
