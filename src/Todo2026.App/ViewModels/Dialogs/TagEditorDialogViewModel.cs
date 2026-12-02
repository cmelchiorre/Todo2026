using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.Core.Tags;

namespace Todo2026.App.ViewModels.Dialogs;

public enum TagEditorMode
{
    Create,
    Edit,
}

// The result of the TAG dialog: the name as typed and the color as upper-case #RRGGBB. A null dialog result means Cancel.
public sealed record TagEditorResult(string Name, string Color);

// One round color choice. IsChecked is two-way so a click, the space key and UI Automation all choose the color; the dialog
// sets it back through Apply, which never chooses again.
public sealed class TagSwatchViewModel : ObservableObject
{
    private readonly Action<string> _choose;
    private bool _isChecked;

    internal TagSwatchViewModel(string hex, Action<string> choose)
    {
        Hex = hex;
        _choose = choose;
    }

    public string Hex { get; }

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            // A radio button cannot be unchecked by the USER; only choosing another swatch moves the check.
            if (value && !_isChecked)
            {
                _choose(Hex);
            }
        }
    }

    internal void Apply(bool isChecked) => SetProperty(ref _isChecked, isChecked, nameof(IsChecked));
}

// The TAG dialog of Create new TAG and Edit TAG (D-OPEN-2, P4-09): a name, a row of palette swatches and a #RRGGBB field.
// It validates for display and to disable the confirmation; TagService validates again (Core is the guard). The page calls
// the service only after this dialog completed.
public sealed partial class TagEditorDialogViewModel : DialogViewModel<TagEditorResult>
{
    private readonly TagEditorMode _mode;
    private readonly string _initialName;
    private readonly string? _initialColor;
    private readonly Func<string, string?> _findOtherTag;
    private readonly IReadOnlyList<string> _palette;
    private TagSwatchViewModel? _custom;

    // findOtherTag returns the stored name of ANOTHER TAG that matches the typed name (ignoring case), or null. In Create mode
    // every TAG is "other" (a match recolors it); in Edit mode the edited TAG itself is excluded, so a case-only rename is free.
    public TagEditorDialogViewModel(
        TagEditorMode mode,
        string initialName,
        string initialColor,
        IReadOnlyList<string> palette,
        Func<string, string?> findOtherTag)
    {
        _mode = mode;
        _initialName = initialName;
        _initialColor = TagRules.NormalizeColor(initialColor);
        _findOtherTag = findOtherTag;
        _palette = palette;

        Heading = mode == TagEditorMode.Create ? "New TAG" : "Edit TAG";
        ConfirmLabel = mode == TagEditorMode.Create ? "Create" : "Save";

        foreach (var hex in palette)
        {
            Swatches.Add(new TagSwatchViewModel(hex, Choose));
        }

        Name = initialName;
        Hex = initialColor;
    }

    public string Heading { get; }

    public string ConfirmLabel { get; }

    public string NamePrompt { get; } = "TAG name";

    public string HexPrompt { get; } = "#RRGGBB";

    // The palette in its order, plus at most one custom swatch for a valid color outside it (the current color of a TAG being
    // edited, or the last valid #RRGGBB typed).
    public ObservableCollection<TagSwatchViewModel> Swatches { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    [NotifyPropertyChangedFor(nameof(Message))]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    public partial string Name { get; set; } = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    [NotifyPropertyChangedFor(nameof(Message))]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    public partial string Hex { get; set; } = "";

    // Why the confirmation is not available, or, in Create mode, that an existing TAG will be recolored. Empty while the
    // name is blank (nothing was typed yet) and when there is nothing to say.
    public string Message
    {
        get
        {
            if (Name.Length > 0 && CurrentNameError() is { } nameError)
            {
                return nameError;
            }

            if (NormalizedColor is null)
            {
                return TagRules.ColorFormat;
            }

            if (Name.Length > 0 && _findOtherTag(Name) is { } other)
            {
                return _mode == TagEditorMode.Create ? $"A TAG named '{other}' exists: its color will change." : TagRules.NameTaken;
            }

            return "";
        }
    }

    public bool HasMessage => Message.Length > 0;

    private string? NormalizedColor => TagRules.NormalizeColor(Hex);

    // A typed name follows the new-name rules (invisible characters refused, D-30, IN-02). The stored name of the TAG being
    // edited, left as it is, follows the stored-data rules only: such a TAG can still be recolored (RESEARCH Pitfall 11).
    private string? CurrentNameError() =>
        _mode == TagEditorMode.Edit && string.Equals(Name, _initialName, StringComparison.Ordinal)
            ? TagRules.NameError(Name)
            : TagRules.NewNameError(Name);

    partial void OnHexChanged(string value) => SyncSwatches();

    [RelayCommand]
    private void SelectSwatch(string? hex)
    {
        if (hex is not null)
        {
            Hex = hex;
        }
    }

    private void Choose(string hex) => Hex = hex;

    private bool CanConfirm()
    {
        if (Name.Length == 0 || CurrentNameError() is not null || NormalizedColor is not { } color)
        {
            return false;
        }

        if (_mode == TagEditorMode.Create)
        {
            return true;
        }

        // Edit: another TAG's name is refused, and so is a save that changes nothing (Edit TAG 3b).
        return _findOtherTag(Name) is null
            && (!string.Equals(Name, _initialName, StringComparison.Ordinal) || !string.Equals(color, _initialColor, StringComparison.Ordinal));
    }

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm()
    {
        if (!CanConfirm() || NormalizedColor is not { } color)
        {
            return;
        }

        Complete(new TagEditorResult(Name, color));
    }

    // Checks the swatch that matches the typed color (none for an incomplete one) and keeps one custom swatch for a valid
    // color outside the palette.
    private void SyncSwatches()
    {
        var color = NormalizedColor;
        if (color is not null && !_palette.Contains(color, StringComparer.OrdinalIgnoreCase))
        {
            if (_custom is null)
            {
                _custom = new TagSwatchViewModel(color, Choose);
                Swatches.Add(_custom);
            }
            else if (!string.Equals(_custom.Hex, color, StringComparison.Ordinal))
            {
                var replacement = new TagSwatchViewModel(color, Choose);
                Swatches[Swatches.IndexOf(_custom)] = replacement;
                _custom = replacement;
            }
        }

        foreach (var swatch in Swatches)
        {
            swatch.Apply(color is not null && string.Equals(swatch.Hex, color, StringComparison.OrdinalIgnoreCase));
        }
    }
}
