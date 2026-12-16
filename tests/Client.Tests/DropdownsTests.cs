using DualMod.AllTheCommands.Client.Ui;
using LocalExile.Client.Sdk.Engine;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class DropdownsTests
{
    [Fact]
    public void A_click_closes_only_outside_the_panel_and_its_button()
    {
        UiRect[] areas = [new(100f, 100f, 200f, 50f), new(100f, 150f, 200f, 300f)];
        Assert.False(Dropdowns.ClosedBy(areas, 150f, 120f));
        Assert.False(Dropdowns.ClosedBy(areas, 150f, 440f));
        Assert.True(Dropdowns.ClosedBy(areas, 350f, 120f));
        Assert.False(Dropdowns.ClosedBy([], 0f, 0f)); // opened this frame
    }

    /// <summary>Every item is on screen as soon as the list opens: nothing to scroll.</summary>
    [Theory]
    [InlineData(3)]
    [InlineData(20)]
    [InlineData(45)]
    [InlineData(150)]
    public void An_open_list_shows_every_item_inside_the_tab(int items)
    {
        foreach (WindowLayout at in new[] { WindowLayout.Wide, WindowLayout.Compact })
            foreach (var button in new[] { (X: 600f, Y: 180f, Width: 480f, Height: 46f), (X: at.Tab - 400f, Y: 1150f, Width: 380f, Height: 46f) })
            {
                DropFlow flow = DropFlow.For(items, 240f, button, at.Tab, WindowLayout.TabHeight);
                Assert.True(flow.Columns * flow.RowsPerColumn >= items);
                Assert.True(flow.Height >= flow.RowsPerColumn * Theme.RowHeight + 2 * DropFlow.Inset);
                Assert.True(flow.Width >= flow.Columns * flow.ColumnWidth + 2 * DropFlow.Inset);
                Assert.True(flow.X >= 0f && flow.Y >= 0f && flow.X + flow.Width <= at.Tab && flow.Y + flow.Height <= WindowLayout.TabHeight);
            }
    }

    [Fact]
    public void A_short_list_opens_right_under_its_button_as_wide_as_it()
    {
        DropFlow flow = DropFlow.For(5, 200f, (600f, 180f, 480f, 46f), 2330f, WindowLayout.TabHeight);
        Assert.Equal((600f, 228f, 480f, 1), (flow.X, flow.Y, flow.Width, flow.Columns));
    }
}
