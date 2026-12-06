using System.Windows.Input;
using Todo2026.Core.Actions;

namespace Todo2026.App.Services;

// KeyBindings are generated from the registry, never written by hand in XAML (DC-10).
public static class ActionKeyBindings
{
    public static IReadOnlyList<KeyBinding> Create(IEnumerable<ActionDefinition> actions, IReadOnlyDictionary<string, ICommand> commandsByActionId)
    {
        var bindings = new List<KeyBinding>();
        foreach (var action in actions)
        {
            if (!commandsByActionId.TryGetValue(action.Id, out var command))
            {
                throw new InvalidOperationException($"No command is registered for the action '{action.Id}'.");
            }

            foreach (var shortcut in action.Shortcuts)
            {
                bindings.Add(new KeyBinding(command, ParseGesture(shortcut)));
            }
        }

        return bindings;
    }

    // Bindings of a single action for a dialog view (Enter and Esc inside the dialog). The caller owns the lifetime.
    public static IReadOnlyList<KeyBinding> CreateScoped(ActionDefinition action, ICommand command) =>
        action.Shortcuts.Select(shortcut => new KeyBinding(command, ParseGesture(shortcut))).ToList();

    // Parses "Ctrl+1" style text. Digit keys and Esc are mapped explicitly (A4, Pitfall 2): Enum.Parse<Key> accepts
    // neither "1" nor "Esc", and a throw here would stop the window from being constructed.
    public static KeyGesture ParseGesture(string text)
    {
        var parts = text.Split('+', StringSplitOptions.TrimEntries);
        var modifiers = ModifierKeys.None;
        for (var i = 0; i < parts.Length - 1; i++)
        {
            modifiers |= parts[i] switch
            {
                "Ctrl" => ModifierKeys.Control,
                "Shift" => ModifierKeys.Shift,
                "Alt" => ModifierKeys.Alt,
                _ => throw new FormatException($"Unknown modifier '{parts[i]}' in '{text}'."),
            };
        }

        var keyText = parts[^1];
        var key = keyText switch
        {
            "Esc" => Key.Escape,
            "-" => Key.OemMinus,
            _ when keyText.Length == 1 && char.IsAsciiDigit(keyText[0]) => Enum.Parse<Key>("D" + keyText),
            _ => Enum.Parse<Key>(keyText, ignoreCase: true),
        };
        return new KeyGesture(key, modifiers);
    }
}
