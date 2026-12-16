namespace DualMod.AllTheCommands.Client.GmCommands;

/// <summary>
/// Where each part of the chosen command is in detail_panel, top to bottom (tools/gen_ui.py: gm_tab has the same
/// heights): description, parameters, the roll editor, the command's note, the preview and the result bar right under
/// it. A part the command does not have takes no room. Execute stays at the bottom.
/// </summary>
public sealed record DetailFlow(float ParametersTitle, float Parameters, float RollsCaption, float Rolls, float Warning,
    float PreviewTitle, float Preview, float Result)
{
    public const float PanelHeight = 1118f;
    /// <summary>What detail_panel shows starts this far in from its edges.</summary>
    public const float Inset = 24f;

    public const float DescriptionTop = 190f;
    public const float DescriptionLine = 32f;
    /// <summary>A heading with its rule and the space under it.</summary>
    public const float Heading = 56f;
    public const float ParameterPitch = 78f;
    public const float ParameterRow = 64f;
    public const float EditorTop = 8f;
    public const float EditorHeight = 48f;
    public const float ComboHeight = 44f;
    public const float RollPitch = 40f;
    public const float WarningLine = 28f;
    /// <summary>The box of a one-line command.</summary>
    public const float Well = 56f;
    /// <summary>The box of a text too long for one line.</summary>
    public const float TallPreview = 450f;
    public const float Bar = 56f;
    public const float ExecuteTop = 1014f;
    /// <summary>The server's replies: the space above and below them, a line, the well's own edge, and the most lines.</summary>
    public const float RepliesGap = 20f, ReplyLine = 32f, ReplyInset = 12f;
    public const int ReplyLines = 24;

    /// <param name="descriptionLines">Lines the description takes.</param>
    /// <param name="parameters">Parameter rows shown.</param>
    /// <param name="rolls">Rows of the roll editor, 0 for its caption alone, -1 for none.</param>
    /// <param name="warnings">Lines the command's note takes.</param>
    /// <param name="tall">Whether the preview is the long-text one.</param>
    public static DetailFlow Lay(int descriptionLines, int parameters, int rolls, int warnings, bool tall)
    {
        float y = DescriptionTop + descriptionLines * DescriptionLine + 12f;
        float title = y;
        if (parameters > 0) y += Heading;
        float rows = y;
        y += parameters * ParameterPitch;
        float caption = y, rollRows = y + 34f;
        if (rolls >= 0) y = rollRows + rolls * RollPitch;
        float warning = y + 4f;
        if (warnings > 0) y = warning + warnings * WarningLine + 8f;
        float previewTitle = y + 8f, preview = previewTitle + Heading;
        return new DetailFlow(title, rows, caption, rollRows, warning, previewTitle, preview, preview + (tall ? TallPreview : Well));
    }

    /// <summary>The replies fill what the command leaves free: under the result (or the preview while there is none) down
    /// to Execute; with no command chosen, from the description to the panel's foot. No lines: too little room.</summary>
    public RepliesPlace Replies(bool result, bool execute)
    {
        float title = !execute ? PreviewTitle : Result + (result ? Bar : 0f) + RepliesGap, well = title + Heading;
        float height = (execute ? ExecuteTop - RepliesGap : PanelHeight - Inset) - well;
        int lines = (int)((height - 2 * ReplyInset) / ReplyLine);
        return new RepliesPlace(title, well, height, lines < 3 ? 0 : Math.Min(lines, ReplyLines));
    }
}

/// <summary>Where the replies are in detail_panel, and how many lines show (0: none).</summary>
public readonly record struct RepliesPlace(float Title, float Well, float Height, int Lines);
