using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace DualMod.AllTheCommands.Client.Tests;

public class PageStripTests
{
    /// <summary>The slots as text: page numbers, "…" for a gap.</summary>
    private static string Shown(int page, int pages, int buttons = 7) =>
        string.Join(" ", PageStrip.Slots(page, pages, buttons).Select(s => s.Gap ? "…" : s.Page.ToString()));

    [Fact]
    public void FewPages_ShowsAll() => Assert.Equal("1 2 3 4", Shown(2, 4));

    [Fact]
    public void ManyPages_Middle() => Assert.Equal("1 … 9 10 11 … 20", Shown(10, 20));

    [Fact]
    public void ManyPages_Start() => Assert.Equal("1 2 3 4 5 … 20", Shown(1, 20));

    [Fact]
    public void LastPage_End() => Assert.Equal("1 … 16 17 18 19 20", Shown(20, 20));

    [Fact]
    public void NoPages_Empty() => Assert.Equal("", Shown(1, 0));

    /// <summary>Everything on one page: no pager at all, not a lone "1".</summary>
    [Fact]
    public void OnePage_Empty() => Assert.Equal("", Shown(1, 1));

    [Fact]
    public void ExactlyAsManyPagesAsButtons_NoGap() => Assert.Equal("1 2 3 4 5 6 7", Shown(4, 7));

    [Theory]
    [InlineData(1, 8)]
    [InlineData(4, 8)]
    [InlineData(5, 8)]
    [InlineData(8, 8)]
    [InlineData(13, 100)]
    public void ManyPages_NeverMoreSlotsThanButtons_AndKeepFirstCurrentLast(int page, int pages)
    {
        var slots = PageStrip.Slots(page, pages, 7);
        Assert.True(slots.Count <= 7);
        Assert.Equal(1, slots[0].Page);
        Assert.Equal(pages, slots[^1].Page);
        Assert.Contains(slots, s => !s.Gap && s.Page == page);
    }
}

public class PagerStateTests
{
    [Fact]
    public void TotalShrinks_ClampsPage()
    {
        var state = new PagerState();
        state.SetTotal(9 * 24, 24);
        Assert.True(state.Go(5));
        state.SetTotal(30, 24);
        Assert.Equal(2, state.Pages);
        Assert.Equal(2, state.Page);
        state.SetTotal(0, 24);
        Assert.Equal(0, state.Pages);
        Assert.Equal(1, state.Page);
    }

    [Fact]
    public void PrevNext_StopAtEnds()
    {
        var state = new PagerState();
        state.SetTotal(50, 24);
        Assert.False(state.Prev());
        Assert.True(state.Next());
        Assert.True(state.Next());
        Assert.False(state.Next());
        Assert.Equal(3, state.Page);
    }

    [Fact]
    public void LastPage_OffsetOfPartialPage()
    {
        var state = new PagerState();
        state.SetTotal(246, 24);
        Assert.Equal(11, state.Pages);
        Assert.True(state.Go(11));
        Assert.Equal(240, state.Offset);
    }

    [Fact]
    public void At_ServerOffset_PicksItsPage()
    {
        var state = new PagerState();
        state.At(offset: 48, items: 100, pageSize: 24);
        Assert.Equal(3, state.Page);
        Assert.Equal(5, state.Pages);
        state.At(offset: 0, items: 0, pageSize: 24);
        Assert.Equal(1, state.Page);
    }
}
