using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ProjectVI;

/// Replaces one existing primary key. Secondary keys, comments and line endings are preserved.
internal static class KeyBindingEditor
{
    private static readonly HashSet<string> Fields = new(StringComparer.OrdinalIgnoreCase)
    {
        "MoveUp", "MoveDown", "MoveLeft", "MoveRight", "Sprint", "Handbrake", "A", "B", "X", "Y",
        "RB", "LB", "LS", "RS", "DpadUp", "DpadDown", "DpadLeft", "DpadRight", "AircraftYawLeft",
        "AircraftYawRight", "RightStickMouse", "Menu", "View", "Headlights", "Focus", "VehicleAim",
        "SwitchShoulder", "QuickThrow", "Dive", "RT", "LT", "LookUp", "LookDown", "LookLeft", "LookRight"
    };

    private static readonly Regex Key = new(
        @"^(?:[A-Z0-9]|F(?:[1-9]|1[0-2])|Num[0-9]|Mouse[1-5]|[LR]?(?:Shift|Ctrl|Alt)|Left|Right|Up|Down|Space|Tab|CapsLock|Enter|Backspace|Esc|PageUp|PageDown|Insert|Delete|Home|End|Comma|Period|Minus|Equals|LBracket|RBracket|Semicolon|Quote|Backslash|Slash|Grave)\z",
        RegexOptions.CultureInvariant);

    internal static void Change(string file, string field, string original, string replacement)
    {
        if (!Fields.Contains(field) || !Key.IsMatch(replacement))
            throw new InvalidOperationException("Выбери другую клавишу.");
        if (!Path.GetFileName(file).Equals("bindings.ini", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Проверь путь к bindings.ini.");
        var bytes = File.ReadAllBytes(file);
        var text = new UTF8Encoding(false, true).GetString(bytes);
        var line = new Regex(@"(?im)^(\uFEFF?[ \t]*" + field + @"[ \t]*=[ \t]*)([^\r\n;#]*)");
        var matches = line.Matches(text);
        if (matches.Count != 1 || matches[0].Groups[2].Value.Trim() != original)
            throw new InvalidOperationException("Файл клавиш изменился. Открой раскладку заново.");
        var keys = original.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var updated = string.Join(", ", keys.Skip(1).Prepend(replacement).Distinct(StringComparer.OrdinalIgnoreCase));
        var entry = matches[0].Groups[2];
        var result = text.Remove(entry.Index, entry.Value.TrimEnd().Length).Insert(entry.Index, updated);
        var temporary = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, result, new UTF8Encoding(false));
            if (!File.ReadAllBytes(file).AsSpan().SequenceEqual(bytes))
                throw new InvalidOperationException("Файл уже изменён. Повтори назначение.");
            File.Replace(temporary, file, file + ".prime.bak");
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
