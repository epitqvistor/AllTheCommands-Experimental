using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// The window's tabs in its own black and red: the buttons <c>tab_{i}</c> and pages <c>tab_page_{i}</c> of Panel.ui's
/// tabs_host. The game's TabContainer always draws its tabs in bronze.
/// </summary>
public sealed class TabStrip
{
    // gen_ui.py: panel has the same sizes.
    public const int Most = 10;
    public const float Gap = 6f, ButtonHeight = 46f, PageInset = 11f, PageTop = 60f;
    public const float PageHeight = WindowLayout.TabsHeight - PageTop;
    private const string Font = "NormalSC";
    private const float Padding = 48f;

    private sealed record Tab(IButton Button, ILabel Label, IUiControl Highlight, IUiControl Page);

    private readonly List<Tab> _tabs = [];

    /// <summary>The player clicked another tab; it is already the one shown.</summary>
    public event Action<int>? Selected;

    public int Active { get; private set; } = -1;

    /// <param name="titles">At most <see cref="Most"/>.</param>
    public TabStrip(IUiControl window, IReadOnlyList<string> titles, float innerWidth)
    {
        var places = Lay(titles, innerWidth - 2 * PageInset);
        for (int i = 0; i < titles.Count; i++)
        {
            int index = i;
            var tab = new Tab(window.Require<IButton>($"tab_{i}_button"), window.Require<ILabel>($"tab_{i}_label"),
                window.Require<IUiControl>($"tab_{i}_highlight"), window.Require<IUiControl>($"tab_page_{i}"));
            float width = places[i].Width;
            UiPlace.At(tab.Button, PageInset + places[i].X, 0f, width, ButtonHeight, innerWidth, WindowLayout.TabsHeight);
            foreach (IUiControl part in new[] { window.Require<IUiControl>($"tab_{i}_edge"), tab.Highlight, tab.Label })
                UiPlace.At(part, 0f, 0f, width, ButtonHeight, width, ButtonHeight);
            tab.Label.Text = TextFit.LineWidth(titles[i], Font) <= width ? titles[i] : TextFit.Fit(titles[i], width, TextFit.NormalCaps);
            tab.Button.Visible = true;
            tab.Button.Clicked += () =>
            {
                if (index == Active) return;
                Select(index);
                Selected?.Invoke(index);
            };
            _tabs.Add(tab);
        }
    }

    /// <summary>What tab <paramref name="index"/> shows its controls in.</summary>
    public IUiControl Page(int index) => _tabs[index].Page;

    public void Select(int index)
    {
        Active = index;
        for (int i = 0; i < _tabs.Count; i++)
        {
            bool on = i == index;
            _tabs[i].Page.Visible = _tabs[i].Highlight.Visible = on;
            _tabs[i].Label.ForegroundColor = on ? "rgb(255, 255, 255)" : Theme.TextMuted;
        }
    }

    /// <summary>Each tab as wide as its name, side by side from 0; all narrowed alike when they need more than
    /// <paramref name="room"/>.</summary>
    public static IReadOnlyList<(float X, float Width)> Lay(IReadOnlyList<string> titles, float room)
    {
        float[] widths = [.. titles.Select(t => MathF.Ceiling(TextFit.LineWidth(t, Font) + Padding))];
        float free = room - Gap * Math.Max(0, titles.Count - 1), scale = Math.Min(1f, free / Math.Max(1f, widths.Sum()));
        var places = new List<(float, float)>();
        float x = 0f;
        foreach (float width in widths)
        {
            float w = scale < 1f ? MathF.Floor(width * scale) : width;
            places.Add((x, w));
            x += w + Gap;
        }
        return places;
    }
}
