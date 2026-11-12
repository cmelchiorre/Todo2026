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

    // Parses "Ctrl+1" style text. Digit keys are mapped explicitly (A4): the WPF converter does not accept the digit names.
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
        var key = keyText.Length == 1 && char.IsAsciiDigit(keyText[0])
            ? Enum.Parse<Key>("D" + keyText)
            : Enum.Parse<Key>(keyText, ignoreCase: true);
        return new KeyGesture(key, modifiers);
    }
}
