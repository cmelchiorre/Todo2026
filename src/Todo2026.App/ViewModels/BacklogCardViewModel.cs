using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.Core.Domain;

namespace Todo2026.App.ViewModels;

// One card of the BACKLOG. The id is the identity: the page reconciles cards by id and calls Update on survivors.
public sealed partial class BacklogCardViewModel : ObservableObject
{
    public BacklogCardViewModel(Item item)
    {
        Id = item.Id;
        Title = item.Title;
        Description = item.Description;
    }

    public Guid Id { get; }

    [ObservableProperty]
    public partial string Title { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDescription))]
    public partial string Description { get; private set; } = "";

    public bool HasDescription => !string.IsNullOrEmpty(Description);

    public void Update(Item item)
    {
        Title = item.Title;
        Description = item.Description;
    }
}
