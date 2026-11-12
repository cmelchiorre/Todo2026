using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.App.Services;

namespace Todo2026.App.ViewModels;

// The ARCHIVE list is ARCH-01 (Phase 6); for now the page only carries the shared Undo/Redo pair of its header.
public sealed class ArchivePageViewModel(SessionHistoryCommands history) : ObservableObject
{
    public SessionHistoryCommands History { get; } = history;
}
