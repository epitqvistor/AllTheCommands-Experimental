using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>The row a pager's buttons are centred in (or start at the left of), inside a panel (tools/gen_ui.py: gm_tab's pagers).</summary>
public sealed record PagerPlace(float X, float Y, float Width, float Height, float Each, float ParentWidth, float ParentHeight,
    bool Centred = true)
{
    public const float Gap = 6f;

    /// <summary>The bottom row of one of the GM Commands columns.</summary>
    public static PagerPlace In(float panel)
    {
        float width = panel - 48f;
        int buttons = PagerView.Buttons + 2;
        return new PagerPlace(24f, GmCommands.DetailFlow.PanelHeight - 68f, width, 44f,
            Math.Min(56f, MathF.Floor((width - (buttons - 1) * Gap) / buttons)), panel, GmCommands.DetailFlow.PanelHeight);
    }

    /// <summary>The left edge of button <paramref name="index"/> of <paramref name="count"/>.</summary>
    public float Left(int index, int count) =>
        X + (Centred ? (Width - count * Each - (count - 1) * Gap) / 2f : 0f) + index * (Each + Gap);
}

/// <summary>
/// A numbered pager written by tools/gen_ui.py's <c>pager(prefix, ...)</c>: <c>{prefix}_prev_button</c>,
/// <c>{prefix}_page_{i}_button</c> (with <c>_label</c> and <c>_highlight</c>) and <c>{prefix}_next_button</c>. Shows a
/// <see cref="PagerState"/>, centred when it has a <see cref="PagerPlace"/> (previous, pages, next), and raises <see cref="PageChosen"/> with the page a click asks for.
/// </summary>
public sealed class PagerView
{
    public const int Buttons = 7;

    private readonly IButton? _prev, _next;
    private readonly (IButton? Button, ILabel? Label, IUiControl? Highlight)[] _slots;
    private IReadOnlyList<PageSlot> _shown = [];
    private PagerState _state = new();

    public event Action<int>? PageChosen;

    private readonly PagerPlace? _place;

    public PagerView(IUiControl layout, string prefix, PagerPlace? place = null)
    {
        _place = place;
        _prev = layout.Find<IButton>($"{prefix}_prev_button");
        _next = layout.Find<IButton>($"{prefix}_next_button");
        if (_prev is not null) _prev.Clicked += () => { if (_state.Page > 1) PageChosen?.Invoke(_state.Page - 1); };
        if (_next is not null) _next.Clicked += () => { if (_state.Page < _state.Pages) PageChosen?.Invoke(_state.Page + 1); };
        _slots = new (IButton?, ILabel?, IUiControl?)[Buttons];
        for (int i = 0; i < Buttons; i++)
        {
            int slot = i;
            var button = layout.Find<IButton>($"{prefix}_page_{i}_button");
            if (button is not null)
                button.Clicked += () =>
                {
                    if (slot < _shown.Count && !_shown[slot].Gap && _shown[slot].Page != _state.Page) PageChosen?.Invoke(_shown[slot].Page);
                };
            _slots[i] = (button, layout.Find<ILabel>($"{prefix}_page_{i}_label"), layout.Find<IUiControl>($"{prefix}_page_{i}_highlight"));
        }
    }

    public void Show(PagerState state)
    {
        _state = state;
        _shown = PageStrip.Slots(state.Page, state.Pages, Buttons);
        for (int i = 0; i < Buttons; i++)
        {
            var (button, label, highlight) = _slots[i];
            bool used = i < _shown.Count;
            if (button is not null) button.Visible = used;
            if (!used) continue;
            PageSlot slot = _shown[i];
            bool current = !slot.Gap && slot.Page == state.Page;
            if (label is not null)
            {
                label.Text = slot.Gap ? "..." : slot.Page.ToString(System.Globalization.CultureInfo.InvariantCulture);
                label.ForegroundColor = current ? "rgb(255, 255, 255)" : slot.Gap ? Theme.TextFaint : Theme.Text;
            }
            if (highlight is not null) highlight.Visible = current;
        }
        if (_prev is not null) _prev.Visible = state.Pages > 1;
        if (_next is not null) _next.Visible = state.Pages > 1;
        Place(_prev, 0);
        for (int i = 0; i < _shown.Count; i++) Place(_slots[i].Button, i + 1);
        Place(_next, _shown.Count + 1);
    }

    private void Place(IButton? button, int index)
    {
        if (button is null || _place is not { } at) return;
        UiPlace.At(button, at.Left(index, _shown.Count + 2), at.Y, at.Each, at.Height, at.ParentWidth, at.ParentHeight);
    }
}
