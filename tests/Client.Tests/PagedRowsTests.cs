using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace DualMod.AllTheCommands.Client.Tests;

public class PagedRowsTests
{
    private static readonly int[] Ten = [.. Enumerable.Range(0, 10)];

    [Fact]
    public void Slice_FirstPage() => Assert.Equal([0, 1, 2, 3], PagedRows.Slice(Ten, 1, 4));

    [Fact]
    public void Slice_LastPartialPage() => Assert.Equal([8, 9], PagedRows.Slice(Ten, 3, 4));

    [Fact]
    public void Slice_PageBeyondEnd_Empty() => Assert.Empty(PagedRows.Slice(Ten, 4, 4));

    [Theory]
    [InlineData(0, 1)]
    [InlineData(3, 1)]
    [InlineData(4, 2)]
    [InlineData(9, 3)]
    public void PageOf_Index(int index, int page) => Assert.Equal(page, PagedRows.PageOf(index, 4));

    [Fact]
    public void PageFor_KeepPage_WinsOverSelection() => Assert.Equal(3, PagedRows.PageFor(selectIndex: 2, currentPage: 3, keepPage: true, pageSize: 4));

    [Fact]
    public void PageFor_Selection_ShowsItsPage() => Assert.Equal(2, PagedRows.PageFor(selectIndex: 5, currentPage: 3, keepPage: false, pageSize: 4));

    [Fact]
    public void PageFor_Nothing_FirstPage() => Assert.Equal(1, PagedRows.PageFor(selectIndex: -1, currentPage: 3, keepPage: false, pageSize: 4));
}

public class ScrollingListLinesTests
{
    [Fact]
    public void RowChars_NotedRow_LeavesRoomForTheNote() =>
        Assert.Equal(40, ScrollingList.TextChars(new ListRow("x", "c", Note: "Prefix"), rowChars: 56, noteChars: 16));

    [Fact]
    public void RowChars_PlainRow_Full() => Assert.Equal(56, ScrollingList.TextChars(new ListRow("x", "c"), rowChars: 56, noteChars: 16));
}

public class ResultBarFitWidthTests
{
    [Fact]
    public void CharsFor_Width_MatchesTextFit() => Assert.Equal(TextFit.Chars(600f - ResultBar.Inset, TextFit.Small), ResultBar.CharsFor(600f));
}
