namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// Keeps text on one line inside a fixed-width native Label. A 3.29 Label wraps text that is too wide and the extra
/// lines spill over whatever sits below it, so every runtime text is cut to fit first, ending in "...".
/// The game cannot be asked how wide a text is, so widths are estimated per font, on the generous side (measured in
/// game: Fonts.Normal fits 45-52 characters in 660 units depending on the letters, Fonts.SmallNormal 11 in 140).
/// </summary>
public static class TextFit
{
    /// <summary>Average width of one character, in .ui units.</summary>
    public const float Normal = 15f;
    public const float Small = 12.5f;
    public const float SmallCaps = 14f;
    /// <summary>Fonts.NormalSC.</summary>
    public const float NormalCaps = 17f;

    /// <summary>About how wide a text is in Fonts.Normal or Fonts.SmallNormal, letter by letter. The weights fit 11 lines
    /// measured on screenshots of 2.8.0 within 6%, on the wide side.</summary>
    public static float Width(string text, float charWidth) => Units(text) * charWidth;

    private static float Units(string text) => 1.02f * text.Sum(c => c switch
    {
        'm' or 'M' or 'W' or '%' => 1.6f,
        'w' => 1.45f,
        'i' or 'j' or 'l' or 'I' or ' ' or '.' or ',' or ':' or ';' or '\'' or '|' or '!' or '(' or ')' or '[' or ']' => 0.5f,
        'f' or 'r' or 't' or '1' or '/' or '-' => 0.7f,
        >= 'A' and <= 'Z' => 1.2f,
        'b' or 'd' or 'g' or 'h' or 'n' or 'o' or 'p' or 'q' or 'u' => 1.05f,
        _ => 1f,
    });

    /// <summary>The room one line of <paramref name="text"/> takes in a font of a .ui ("NormalSC" for Fonts.NormalSC), a
    /// little more than the game draws (measured on screenshots; WindowLayoutTests has the samples). In small caps a
    /// capital is wider than a letter, and M, W and % are wider than both.</summary>
    public static float LineWidth(string text, string font) => font switch
    {
        "SmallNormalSC" => Caps(text, 13.8f),
        "NormalSC" => Caps(text, 15.3f),
        "LargeSC" => Caps(text, 22f),
        "SmallNormal" => Width(text, Small) * 1.06f,
        _ => Width(text, Normal),
    };

    private static float Caps(string text, float unit) => unit * text.Sum(c => c switch
    {
        'M' or 'W' => 1.7f,
        'm' or 'w' => 1.55f,
        '%' => 1.4f,
        'i' => 0.62f,
        'I' or ' ' or '\'' or '.' or ',' or ':' or ';' or '!' or '|' or '(' or ')' or '[' or ']' => c == 'I' ? 0.6f : 0.5f,
        '/' or '-' or 'j' or '>' => 0.65f,
        '1' => 0.75f,
        >= '0' and <= '9' => 0.95f,
        'C' or 'D' or 'G' or 'H' or 'N' or 'O' or 'Q' or 'U' or 'A' => 1.25f,
        >= 'A' and <= 'Z' or '&' => 1.05f,
        'n' or 'o' or 'q' or 'u' => 1.2f,
        'h' or 'd' or 'g' or 'c' => 1.1f,
        'e' or 'f' or 'k' or 'l' or 's' or 't' or 'x' or 'z' => 0.9f,
        _ => 1f,
    });

    /// <summary>The text whole when it fits by <see cref="Width"/>, otherwise cut like <see cref="Fit"/>.</summary>
    public static string FitLine(string text, float width, float charWidth) =>
        Width(text, charWidth) <= width ? text : Fit(text, width, charWidth);

    /// <summary>Whether a text box still has room for the hint <paramref name="hint"/> at its right end
    /// (gen_ui.py: placeholder).</summary>
    public static bool LeavesHint(string text, string hint, float boxWidth) =>
        text.Length * Normal + hint.Length * SmallCaps + 40f <= boxWidth;

    /// <summary>The characters a text counts for: its own, or more when its letters are wide.</summary>
    private static float Takes(string text) => Math.Max(text.Length, Units(text));

    /// <summary>How many characters fit in <paramref name="width"/> units.</summary>
    public static int Chars(float width, float charWidth) => Math.Max(4, (int)(width / charWidth));

    /// <summary><paramref name="text"/> cut to <paramref name="maxChars"/> characters, ending in "..." when cut. A text of wide
    /// letters counts as longer than it is (<see cref="Units"/>).</summary>
    public static string Fit(string? text, int maxChars)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        text = text.ReplaceLineEndings(" ");
        if (Takes(text) <= maxChars) return text;
        int keep = Math.Clamp(maxChars - 3, 1, text.Length);
        while (keep > 1 && Takes(text[..keep]) > maxChars - 3) keep--;
        return text[..keep].TrimEnd() + "...";
    }

    /// <summary><paramref name="text"/> cut to fit a Label <paramref name="width"/> units wide in a font of
    /// <paramref name="charWidth"/>.</summary>
    public static string Fit(string? text, float width, float charWidth) => Fit(text, Chars(width, charWidth));

    /// <summary><paramref name="text"/> broken into lines of at most <paramref name="maxChars"/> characters, at spaces
    /// where it can be (a word longer than a line is cut; wide letters count as more than one), for showing a long text as several one-line rows.</summary>
    public static IReadOnlyList<string> Wrap(string? text, int maxChars)
    {
        var lines = new List<string>();
        if (string.IsNullOrWhiteSpace(text)) return lines;
        maxChars = Math.Max(4, maxChars);
        var line = new System.Text.StringBuilder();
        foreach (string word in text.ReplaceLineEndings(" ").Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string rest = word;
            if (line.Length > 0 && Takes($"{line} {rest}") > maxChars)
            {
                lines.Add(line.ToString());
                line.Clear();
            }
            while (rest.Length > maxChars)
            {
                lines.Add(rest[..maxChars]);
                rest = rest[maxChars..];
            }
            if (line.Length > 0) line.Append(' ');
            line.Append(rest);
        }
        if (line.Length > 0) lines.Add(line.ToString());
        return lines;
    }

    /// <summary><paramref name="text"/> broken into lines no wider than <paramref name="width"/> by <see cref="Width"/>,
    /// which is closer than a character count.</summary>
    public static IReadOnlyList<string> WrapLine(string text, float width, float charWidth)
    {
        var lines = new List<string>();
        string line = string.Empty;
        foreach (string word in text.ReplaceLineEndings(" ").Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length > 0 && Width($"{line} {word}", charWidth) <= width) { line = $"{line} {word}"; continue; }
            if (line.Length > 0) lines.Add(line);
            line = word;
            while (line.Length > 1 && Width(line, charWidth) > width)
            {
                int fits = line.Length - 1;
                while (fits > 1 && Width(line[..fits], charWidth) > width) fits--;
                lines.Add(line[..fits]);
                line = line[fits..];
            }
        }
        if (line.Length > 0) lines.Add(line);
        return lines;
    }

    /// <summary><see cref="Wrap(string?, int)"/> kept to <paramref name="maxLines"/> lines, the last ending in "..."
    /// when text was left out.</summary>
    public static IReadOnlyList<string> Wrap(string? text, int maxChars, int maxLines)
    {
        IReadOnlyList<string> lines = Wrap(text, maxChars);
        if (lines.Count <= maxLines) return lines;
        var kept = lines.Take(Math.Max(1, maxLines)).ToList();
        string last = kept[^1];
        int room = Math.Max(1, Math.Max(4, maxChars) - 3);
        kept[^1] = (last.Length > room ? last[..room] : last).TrimEnd() + "...";
        return kept;
    }

    /// <summary><see cref="Wrap(string?, int)"/> for a row <paramref name="width"/> units wide.</summary>
    public static IReadOnlyList<string> Wrap(string? text, float width, float charWidth) => Wrap(text, Chars(width, charWidth));
}
