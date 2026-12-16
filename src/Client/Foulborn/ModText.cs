using System.Globalization;
using DualMod.AllTheCommands.Shared;

namespace DualMod.AllTheCommands.Client.Foulborn;

/// <summary>A modifier of the item worded with its chosen values.</summary>
public static class ModText
{
    /// <summary>
    /// The modifier's lines with each "(min-max)" replaced by the value. The server words a range in the units the game
    /// shows, which may not be the stat's own (per minute, hundredths); the values then follow the text, as they are.
    /// </summary>
    public static string Of(DraftMod mod)
    {
        string text = mod.Info.Lines.Count > 0 ? string.Join(" / ", mod.Info.Lines) : mod.Info.Id;
        string filled = text;
        bool all = mod.Values.Length == mod.Info.Stats.Count;
        for (int i = 0; all && i < mod.Values.Length; i++)
        {
            FbStatRange range = mod.Info.Stats[i];
            int value = mod.Values[i];
            if (range.Min == range.Max) all = value == range.Min;
            // A stat the line words the other way round ("reduced") has its range negated there.
            else all = Put(ref filled, range.Min, range.Max, value) || Put(ref filled, -range.Max, -range.Min, -value);
        }
        return all ? filled : $"{text} = {string.Join(", ", mod.Values.Select(Number))}";
    }

    /// <summary>What the values may be, for the row's right end; empty when none can change.</summary>
    public static string Ranges(IEnumerable<(int Low, int High)> bounds) =>
        string.Join(" | ", bounds.Where(b => b.Low != b.High).Select(b => $"{Number(b.Low)}-{Number(b.High)}"));

    private static bool Put(ref string text, int min, int max, int value)
    {
        string range = $"({Number(min)}-{Number(max)})";
        int at = text.IndexOf(range, StringComparison.Ordinal);
        if (at < 0) return false;
        text = text[..at] + Number(value) + text[(at + range.Length)..];
        return true;
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
