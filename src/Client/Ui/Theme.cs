namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// The window's palette, in the colour expressions native labels and tooltips take: black panels, dark red borders,
/// red-orange headings, a red accent, and the game's own item colours. The static parts live in the .ui files written by
/// tools/gen_ui.py with the same values; this is for what is coloured at runtime.
/// </summary>
public static class Theme
{
    public const string Heading = "rgb(255, 122, 92)";
    public const string Text = "rgb(255, 246, 238)";
    public const string TextMuted = "rgb(224, 207, 198)";
    public const string TextFaint = "rgb(196, 174, 164)";
    /// <summary>The accent red: primary buttons, the current page, the active half of a switch.</summary>
    public const string Accent = "rgb(179, 35, 29)";
    public const string AccentBright = "rgb(255, 90, 69)";
    /// <summary>A value the player changed.</summary>
    public const string Changed = "rgb(255, 211, 107)";
    public const string Success = "rgb(182, 245, 168)";
    public const string SuccessBack = "rgb(18, 48, 21)";
    public const string Error = "rgb(255, 179, 163)";
    public const string ErrorBack = "rgb(46, 15, 13)";

    // The game's item colours.
    public const string UniqueItem = "rgb(230, 135, 60)";
    public const string MagicMod = "rgb(136, 136, 255)";
    public const string FracturedMod = "rgb(232, 210, 122)";
    public const string FoulbornMod = "rgb(200, 162, 255)";

    // The names callers used before the black-and-red palette.
    public const string Gold = Heading;
    public const string GoldMuted = TextMuted;
    public const string Warning = Changed;

    /// <summary>A list row's height, in the 1600-high UI space.</summary>
    public const float RowHeight = 36f;

    /// <summary>The same for the GM Commands lists.</summary>
    public const float TallRowHeight = 50f;

    /// <summary>The same for the Item Creator's modifier lists.</summary>
    public const float ModifierRowHeight = 42f;
}
