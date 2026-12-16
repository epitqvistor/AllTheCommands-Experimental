using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// A one-line green (done) or red (failed) bar, written by tools/gen_ui.py's <c>result_bar(id, ...)</c>: hidden frames
/// <c>{id}_ok</c> and <c>{id}_err</c>, each with a sign and its <c>_label</c>.
/// </summary>
public sealed class ResultBar
{
    private readonly int _chars;

    /// <summary>What the sign and the edges take of the bar's width (gen_ui.py: result_bar).</summary>
    public const float Inset = 60f;

    /// <summary>The characters a bar of this width holds.</summary>
    public static int CharsFor(float width, float charWidth = TextFit.Small) => TextFit.Chars(width - Inset, charWidth);

    private readonly IUiControl? _ok, _err;
    private readonly ILabel? _okLabel, _errLabel;

    public ResultBar(IUiControl layout, string id, float width, float charWidth = TextFit.Small)
    {
        _chars = CharsFor(width, charWidth);
        _ok = layout.Find<IUiControl>($"{id}_ok");
        _err = layout.Find<IUiControl>($"{id}_err");
        _okLabel = layout.Find<ILabel>($"{id}_ok_label");
        _errLabel = layout.Find<ILabel>($"{id}_err_label");
    }

    /// <summary>Moves the bar in a parent of the given size.</summary>
    public void Place(float left, float top, float width, float height, float parentWidth, float parentHeight)
    {
        foreach (IUiControl? bar in new[] { _ok, _err })
            if (bar is not null) UiPlace.At(bar, left, top, width, height, parentWidth, parentHeight);
    }

    public void Show(bool ok, string text)
    {
        if (_ok is not null) _ok.Visible = ok;
        if (_err is not null) _err.Visible = !ok;
        ILabel? label = ok ? _okLabel : _errLabel;
        if (label is not null) label.Text = Fit(text, _chars);
    }

    public void Hide()
    {
        if (_ok is not null) _ok.Visible = false;
        if (_err is not null) _err.Visible = false;
    }

    /// <summary>The first line of a text, cut with "..." to at most <paramref name="chars"/> characters.</summary>
    public static string Fit(string text, int chars)
    {
        string line = text.Split('\n')[0].TrimEnd('\r').Trim();
        return line.Length <= chars ? line : line[..Math.Max(0, chars - 3)] + "...";
    }
}
