using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace AllTheCommands.Client.Tests;

/// <summary>A ScrollTo made right after SetRows waits for the game's range, and in a long list for its rows to be made.</summary>
public sealed class PendingScrollTests
{
    [Fact]
    public void It_is_set_as_soon_as_the_range_reaches_it()
    {
        int frames = 10;
        Assert.True(ScrollingList.PendingScrollReady(maxOffset: 400f, pending: 400f, built: 24, needed: 300, ref frames));
        Assert.Equal(10, frames);
    }

    [Fact]
    public void A_far_row_waits_until_it_is_made_then_counts_down()
    {
        int frames = 10;
        // 300 rows needed, 24 made a frame: far more than 10 frames go by before the target row exists.
        for (int built = 24; built < 300; built += 24)
            Assert.False(ScrollingList.PendingScrollReady(maxOffset: 50f, pending: 400f, built, needed: 300, ref frames));
        Assert.Equal(10, frames);

        for (int i = 0; i < 9; i++)
            Assert.False(ScrollingList.PendingScrollReady(50f, 400f, built: 300, needed: 300, ref frames));
        Assert.True(ScrollingList.PendingScrollReady(50f, 400f, built: 300, needed: 300, ref frames));
    }

    [Fact]
    public void A_short_list_keeps_the_ten_frame_wait()
    {
        int frames = 10;
        int calls = 0;
        while (!ScrollingList.PendingScrollReady(0f, 40f, built: 30, needed: 30, ref frames)) calls++;
        Assert.Equal(9, calls);
    }
}
