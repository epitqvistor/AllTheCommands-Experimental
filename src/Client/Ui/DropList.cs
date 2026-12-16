using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// A drop-down written by tools/gen_ui.py's <c>choice(id, ...)</c>: the frame <c>{id}</c> with its <c>_button</c> and
/// <c>_value</c>. It stands in for the native ComboBox, which shows three rows at a time and has a brown border and arrow
/// that cannot be recoloured, and works like it: setting <see cref="SelectedIndex"/> raises <see cref="SelectionChanged"/> too.
/// </summary>
public sealed class DropList
{
    /// <summary>gen_ui.py: choice.</summary>
    public const float Height = 46f;

    private readonly IUiControl _host;
    private readonly ILabel? _value;
    private readonly float _width;
    private readonly List<string> _items = [];
    private int _selected = -1;

    public event Action<int>? SelectionChanged;

    public DropList(IUiControl layout, string id, DropPopup popup, float width, IEnumerable<string>? items = null)
    {
        _host = layout.Require<IUiControl>(id);
        _value = layout.Find<ILabel>($"{id}_value");
        _width = width;
        if (layout.Find<IButton>($"{id}_button") is { } button) button.Clicked += () => popup.Toggle(this);
        if (items is null) return;
        _items.AddRange(items);
        _selected = _items.Count > 0 ? 0 : -1;
        ShowValue();
    }

    public IReadOnlyList<string> Items => _items;
    public UiRect Rect => _host.Rect;
    public string? SelectedText => _selected >= 0 && _selected < _items.Count ? _items[_selected] : null;

    public int SelectedIndex
    {
        get => _selected;
        set
        {
            int index = value >= 0 && value < _items.Count ? value : -1;
            if (index == _selected) return;
            _selected = index;
            ShowValue();
            SelectionChanged?.Invoke(index);
        }
    }

    public void ClearItems()
    {
        _items.Clear();
        _selected = -1;
        ShowValue();
    }

    public void AddItem(string text) => _items.Add(text);

    /// <summary>Replaces the items and chooses <paramref name="keep"/>, or the first when it is not one of them.</summary>
    public void Refill(IReadOnlyList<string> items, string? keep)
    {
        ClearItems();
        _items.AddRange(items);
        SelectedIndex = keep is null ? 0 : Math.Max(0, _items.IndexOf(keep));
    }

    private void ShowValue()
    {
        // gen_ui.py: picker's value stops 44 short of its width, before the arrow.
        if (_value is not null) _value.Text = TextFit.FitLine(SelectedText ?? string.Empty, _width - 44f, TextFit.Normal);
    }
}

/// <summary>Where an open drop-down goes, in its tab's units: every item at once, over as many columns as that takes.</summary>
public sealed record DropFlow(float X, float Y, float Width, float Height, int Columns, int RowsPerColumn, float ColumnWidth)
{
    /// <summary>gen_ui.py: drop_popup_host_{i}.</summary>
    public const int MostColumns = 5;
    public const float Inset = 5f;
    private const int MostRows = 20;
    private const float LeastColumn = 260f;

    /// <param name="button">The drop-down in its tab.</param>
    /// <param name="needs">The width the longest item needs.</param>
    public static DropFlow For(int items, float needs, (float X, float Y, float Width, float Height) button, float tabWidth, float tabHeight)
    {
        int columns = Math.Clamp((items + MostRows - 1) / MostRows, 1, MostColumns);
        float column = columns == 1 ? Math.Max(button.Width - 2 * Inset, needs) : Math.Max(LeastColumn, needs);
        column = MathF.Floor(Math.Min(column, (tabWidth - 2 * Inset) / columns));
        int rows = Math.Max(1, (items + columns - 1) / columns);
        int most = (int)((tabHeight - 2 * Inset) / Theme.RowHeight);
        float width = columns * column + 2 * Inset, height = Math.Min(rows, most) * Theme.RowHeight + 2 * Inset;
        // Under the button, or as far up as it takes to show all of it.
        float x = Math.Clamp(button.X, 0f, Math.Max(0f, tabWidth - width));
        float y = Math.Clamp(button.Y + button.Height + 2f, 0f, Math.Max(0f, tabHeight - height));
        return new DropFlow(x, y, width, height, columns, rows, column);
    }
}

/// <summary>The one panel (<c>drop_popup</c>) a tab's <see cref="DropList"/>s open in, over everything else on the tab.</summary>
public sealed class DropPopup : IDisposable
{
    private readonly IClientContext _context;
    private readonly IUiControl _root, _popup;
    private readonly IUiControl[] _hosts = new IUiControl[DropFlow.MostColumns];
    private readonly ScrollingList?[] _lists = new ScrollingList?[DropFlow.MostColumns];
    private DropList? _owner;
    private int _rows = 1;
    private int _picked = -1;

    /// <param name="root">The tab's root frame, which holds drop_popup.</param>
    public DropPopup(IClientContext context, IUiControl root)
    {
        _context = context;
        _root = root;
        _popup = root.Require<IUiControl>("drop_popup");
        for (int i = 0; i < _hosts.Length; i++) _hosts[i] = root.Require<IUiControl>($"drop_popup_host_{i}");
    }

    public bool IsOpen => _owner is not null;

    /// <summary>The panel and the drop-down it belongs to: a click anywhere else closes it.</summary>
    public IEnumerable<UiRect> Areas => _owner is { } owner ? [_popup.Rect, owner.Rect] : [];

    public void Toggle(DropList owner)
    {
        bool same = ReferenceEquals(_owner, owner);
        Close();
        if (same || owner.Items.Count == 0) return;

        UiRect tab = _root.Rect, at = owner.Rect;
        float needs = owner.Items.Max(t => TextFit.Width(t, TextFit.Normal)) + 30f;
        DropFlow flow = DropFlow.For(owner.Items.Count, needs, (at.X - tab.X, at.Y - tab.Y, at.Width, at.Height),
            WindowLayout.Current.Tab, WindowLayout.TabHeight);
        _owner = owner;
        _rows = flow.RowsPerColumn;
        UiPlace.At(_popup, flow.X, flow.Y, flow.Width, flow.Height, WindowLayout.Current.Tab, WindowLayout.TabHeight);
        for (int i = 0; i < _hosts.Length; i++)
        {
            bool used = i < flow.Columns;
            _hosts[i].Visible = used;
            if (!used) continue;
            float height = flow.Height - 2 * DropFlow.Inset;
            UiPlace.At(_hosts[i], DropFlow.Inset + i * flow.ColumnWidth, DropFlow.Inset, flow.ColumnWidth, height, flow.Width, flow.Height);
            ScrollingList list = _lists[i] ??= MakeList(i, flow.ColumnWidth, height);
            list.SetSize(flow.ColumnWidth, height);
            int selected = owner.SelectedIndex - i * _rows;
            list.SetRows([.. owner.Items.Skip(i * _rows).Take(_rows).Select(t => new ListRow(t, Theme.Text))], selected >= 0 && selected < _rows ? selected : -1);
        }
        _popup.Visible = true;
        Dropdowns.Opened(this);
    }

    private ScrollingList MakeList(int column, float width, float height)
    {
        var list = new ScrollingList(_context, _hosts[column], $"atc_drop{column}", width, height, scrollbarRoom: ScrollingList.PagedRoom,
            fullWhenItFits: true) { InDropdown = true };
        list.RowSelected += row => _picked = column * _rows + row;
        return list;
    }

    public void Close()
    {
        if (_owner is null) return;
        _owner = null;
        _picked = -1;
        _popup.Visible = false;
        Dropdowns.Closed(this);
    }

    /// <summary>A click picks on the next frame: what it changes may refill these rows, and the clicked one is in use till then.</summary>
    public void OnFrame()
    {
        if (_owner is not { } owner) return;
        if (_picked >= 0)
        {
            int picked = _picked;
            Close();
            owner.SelectedIndex = picked;
            return;
        }
        foreach (ScrollingList? list in _lists) list?.OnFrame();
    }

    public void Dispose()
    {
        _owner = null;
        Dropdowns.Closed(this);
        foreach (ScrollingList? list in _lists) list?.Dispose();
    }
}

/// <summary>The border frame behind a text box (gen_ui.py: textbox), placed with it.</summary>
public static class BoxEdge
{
    /// <summary>gen_ui.py: BOX_INSET and LINE, how far the box is inside its border.</summary>
    public const float Inset = 6f, Line = 2f;

    public static void Place(IUiControl box, IUiControl edge, float left, float top, float width, float height, float parentWidth, float parentHeight)
    {
        UiPlace.At(edge, left, top, width, height, parentWidth, parentHeight);
        UiPlace.At(box, left + Inset, top + Line, width - 2 * Inset, height - 2 * Line, parentWidth, parentHeight);
    }
}
