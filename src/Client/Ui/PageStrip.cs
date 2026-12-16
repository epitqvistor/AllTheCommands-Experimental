namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>One button of a numbered pager: a page (1-based), or a gap ("…") where pages are skipped.</summary>
public readonly record struct PageSlot(int Page, bool Gap);

/// <summary>Which page numbers a pager with a fixed number of buttons shows: always the first, the last and the
/// current page, the current page's neighbours, and a gap wherever pages are skipped.</summary>
public static class PageStrip
{
    public static IReadOnlyList<PageSlot> Slots(int page, int pages, int buttons)
    {
        // One page needs no pager.
        if (pages <= 1) return [];
        page = Math.Clamp(page, 1, pages);
        if (pages <= buttons || buttons < 5) return [.. Enumerable.Range(1, Math.Min(pages, Math.Max(buttons, 1))).Select(Number)];

        var slots = new List<PageSlot>(buttons);
        if (page <= buttons - 3)
        {
            slots.AddRange(Enumerable.Range(1, buttons - 2).Select(Number));
            slots.Add(Gap);
            slots.Add(Number(pages));
        }
        else if (page >= pages - (buttons - 4))
        {
            slots.Add(Number(1));
            slots.Add(Gap);
            slots.AddRange(Enumerable.Range(pages - (buttons - 3), buttons - 2).Select(Number));
        }
        else
        {
            int around = (buttons - 5) / 2;
            slots.Add(Number(1));
            slots.Add(Gap);
            slots.AddRange(Enumerable.Range(page - around, 2 * around + 1).Select(Number));
            slots.Add(Gap);
            slots.Add(Number(pages));
        }
        return slots;
    }

    private static PageSlot Number(int page) => new(page, false);
    private static readonly PageSlot Gap = new(0, true);
}

/// <summary>The page a paged list is on, kept within the pages its total makes.</summary>
public sealed class PagerState
{
    public int Page { get; private set; } = 1;
    public int Pages { get; private set; }
    public int PageSize { get; private set; } = 1;

    /// <summary>The index of the first item on the current page.</summary>
    public int Offset => (Page - 1) * PageSize;

    public void SetTotal(int items, int pageSize)
    {
        PageSize = Math.Max(1, pageSize);
        Pages = items <= 0 ? 0 : (items + PageSize - 1) / PageSize;
        Page = Math.Clamp(Page, 1, Math.Max(1, Pages));
    }

    /// <summary>For a list the server pages: the page its answer's offset is on.</summary>
    public void At(int offset, int items, int pageSize)
    {
        SetTotal(items, pageSize);
        Page = Math.Clamp(Math.Max(0, offset) / PageSize + 1, 1, Math.Max(1, Pages));
    }

    public bool Go(int page)
    {
        if (page < 1 || page > Pages || page == Page) return false;
        Page = page;
        return true;
    }

    public bool Prev() => Go(Page - 1);
    public bool Next() => Go(Page + 1);
}
