using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// One line of text in several colours: labels <c>{prefix}_{i}</c> in a well, laid out left to right by their
/// estimated widths (a native Label has one colour). Pieces that do not fit are joined and cut.
/// </summary>
public sealed class PieceLine
{
    private const float Inset = 16f;
    private const float Gap = 8f;

    private readonly ILabel[] _labels;
    private readonly float _width, _height;

    public PieceLine(IUiControl layout, string prefix, int count, float width, float height)
    {
        _labels = [.. Enumerable.Range(0, count).Select(i => layout.Require<ILabel>($"{prefix}_{i}"))];
        _width = width;
        _height = height;
    }

    public void Show(IReadOnlyList<(string Text, string Colour)> pieces)
    {
        float x = Inset, end = _width - Inset;
        for (int i = 0; i < _labels.Length; i++)
        {
            bool shown = i < pieces.Count && end - x >= 4 * TextFit.Normal;
            _labels[i].Visible = shown;
            if (!shown) continue;
            string text = i == _labels.Length - 1 ? string.Join(' ', pieces.Skip(i).Select(p => p.Text)) : pieces[i].Text;
            float width = Math.Min(end - x, TextFit.Width(text, TextFit.Normal) + 4f);
            UiPlace.At(_labels[i], x, 0f, width, _height, _width, _height);
            _labels[i].Text = TextFit.FitLine(text, width, TextFit.Normal);
            _labels[i].ForegroundColor = pieces[i].Colour;
            x += width + Gap;
        }
    }
}
