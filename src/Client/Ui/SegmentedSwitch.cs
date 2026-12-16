using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// A row of 2–3 options where exactly one is on, written by tools/gen_ui.py's <c>switch(id, ...)</c>:
/// <c>{id}_{i}_button</c> with <c>_label</c> and <c>_highlight</c> and <c>_edge</c> per slot, inside <c>{id}</c>. The options in use are
/// spread over the switch's width; the rest are hidden.
/// </summary>
public sealed class SegmentedSwitch
{
    private readonly IUiControl? _root;
    private readonly (IButton? Button, ILabel? Label, IUiControl? Highlight, IUiControl? Edge)[] _slots;
    private readonly float _room, _height;
    private readonly (float Left, float Top, float ParentWidth, float ParentHeight)? _place;
    private float _width;
    private int _count;

    public int Selected { get; private set; }

    /// <summary>Raised with the option the player clicked (not when <see cref="SetOptions"/> sets it).</summary>
    public event Action<int>? Changed;

    /// <param name="place">Where the switch is in its parent: it is then only as wide as its options need
    /// (<see cref="WidthFor"/>), up to <paramref name="width"/>.</param>
    public SegmentedSwitch(IUiControl layout, string id, int slots, float width, float height,
        (float Left, float Top, float ParentWidth, float ParentHeight)? place = null)
    {
        _place = place;
        _root = layout.Find<IUiControl>(id);
        _room = _width = width;
        _height = height;
        _slots = new (IButton?, ILabel?, IUiControl?, IUiControl?)[slots];
        for (int i = 0; i < slots; i++)
        {
            int slot = i;
            var button = layout.Find<IButton>($"{id}_{i}_button");
            if (button is not null)
                button.Clicked += () =>
                {
                    if (slot >= _count || slot == Selected) return;
                    Selected = slot;
                    Paint();
                    Changed?.Invoke(slot);
                };
            _slots[i] = (button, layout.Find<ILabel>($"{id}_{i}_label"), layout.Find<IUiControl>($"{id}_{i}_highlight"),
                layout.Find<IUiControl>($"{id}_{i}_edge"));
        }
    }

    public bool Visible
    {
        get => _root?.Visible ?? false;
        set { if (_root is not null) _root.Visible = value; }
    }

    public void SetOptions(IReadOnlyList<string> captions, int selected)
    {
        _count = Math.Min(captions.Count, _slots.Length);
        Selected = Math.Clamp(selected, 0, Math.Max(0, _count - 1));
        if (_place is { } at)
        {
            _width = WidthFor(captions, _room);
            if (_root is not null) UiPlace.At(_root, at.Left, at.Top, _width, _height, at.ParentWidth, at.ParentHeight);
        }
        var parts = Spread(_width, _count);
        for (int i = 0; i < _slots.Length; i++)
        {
            var (button, label, highlight, edge) = _slots[i];
            bool used = i < _count;
            if (button is not null)
            {
                button.Visible = used;
                // In the switch frame, which is _width wide.
                if (used) UiPlace.At(button, parts[i].X, 0f, parts[i].Width, _height, _width, _height);
            }
            if (!used) continue;
            if (label is not null)
            {
                UiPlace.At(label, 0f, 0f, parts[i].Width, _height, parts[i].Width, _height);
                label.Text = captions[i];
            }
            if (edge is not null) UiPlace.At(edge, 0f, 0f, parts[i].Width, _height, parts[i].Width, _height);
            if (highlight is not null) UiPlace.At(highlight, 0f, 0f, parts[i].Width, _height, parts[i].Width, _height);
        }
        Paint();
    }

    public void Select(int index)
    {
        if (index < 0 || index >= _count) return;
        Selected = index;
        Paint();
    }

    private void Paint()
    {
        for (int i = 0; i < _count; i++)
        {
            var (_, label, highlight, _) = _slots[i];
            bool on = i == Selected;
            if (highlight is not null) highlight.Visible = on;
            if (label is not null) label.ForegroundColor = on ? "rgb(255, 255, 255)" : Theme.TextMuted;
        }
    }

    /// <summary>The width these options need, each as wide as the longest, within <paramref name="room"/>.</summary>
    public static float WidthFor(IReadOnlyList<string> captions, float room) => captions.Count == 0 ? room
        : Math.Min(room, captions.Count * Math.Max(160f, captions.Max(c => c.Length) * TextFit.SmallCaps + 32f));

    /// <summary>Equal parts of a width, side by side with no gap; the widths sum to <paramref name="width"/>.</summary>
    public static (float X, float Width)[] Spread(float width, int count)
    {
        if (count <= 0) return [];
        var parts = new (float, float)[count];
        for (int i = 0; i < count; i++)
        {
            float x = width * i / count, next = width * (i + 1) / count;
            parts[i] = (x, next - x);
        }
        return parts;
    }
}
