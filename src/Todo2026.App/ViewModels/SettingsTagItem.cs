namespace Todo2026.App.ViewModels;

// One TAG of the global set as the SETTINGS PAGE lists it. The badge template binds Color through Style.TagBadge.
public sealed record SettingsTagItem(Guid Id, string Name, string Color);
