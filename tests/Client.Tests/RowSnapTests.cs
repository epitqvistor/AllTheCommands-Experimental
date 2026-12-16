using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class RowSnapTests
{
    private const float Row = 30f;
    private const float Max = 600f;

    [Fact]
    public void A_small_step_down_moves_one_whole_row_forward() =>
        Assert.Equal(30f, RowSnap.Settle(start: 0f, top: 10f, Row, Max));

    [Fact]
    public void A_small_step_up_moves_one_whole_row_back() =>
        Assert.Equal(60f, RowSnap.Settle(start: 90f, top: 80f, Row, Max));

    [Fact]
    public void A_long_move_lands_on_the_nearest_row() =>
        Assert.Equal(210f, RowSnap.Settle(start: 0f, top: 200f, Row, Max));

    [Fact]
    public void No_move_keeps_the_row() =>
        Assert.Equal(90f, RowSnap.Settle(start: 90f, top: 90f, Row, Max));

    [Fact]
    public void The_result_stays_in_range()
    {
        Assert.Equal(Max, RowSnap.Settle(start: Max, top: Max + 5f, Row, Max));
        Assert.Equal(0f, RowSnap.Settle(start: 0f, top: 0f, Row, Max));
    }

    [Fact]
    public void Wheel_rows_replace_the_distance_the_game_scrolled() =>
        Assert.Equal(270f, RowSnap.Settle(start: 0f, top: 40f, Row, Max, wheelRows: 9));

    [Fact]
    public void Wheel_rows_stop_at_the_range_end() =>
        Assert.Equal(Max, RowSnap.Settle(start: 570f, top: 590f, Row, Max, wheelRows: 6));

    [Fact]
    public void A_read_back_within_the_tolerance_is_no_move() =>
        Assert.Equal(90f, RowSnap.Settle(start: 90f, top: 89.38f, Row, Max, tolerance: 1.8f));

    [Fact]
    public void A_range_end_that_is_not_a_whole_row_is_still_reachable() =>
        Assert.Equal(595f, RowSnap.Settle(start: 570f, top: 595f, Row, 595f));

    [Fact]
    public void A_stop_at_the_lists_own_offset_is_its_own()
    {
        Assert.True(RowSnap.IsOwnStop(offset: 46f, ownOffset: 46f));
        Assert.True(RowSnap.IsOwnStop(offset: 46.4f, ownOffset: 46f));
        Assert.False(RowSnap.IsOwnStop(offset: 40f, ownOffset: 46f)); // the scrollbar moved it
    }

    [Fact]
    public void Its_own_stop_keeps_the_row_it_settled_on() =>
        Assert.Equal(300f, RowSnap.Accept(settled: 300f, top: 299.2f, Row, Max, tolerance: 1.8f));

    [Fact]
    public void A_clamped_stop_settles_where_it_is_not_a_row_further()
    {
        // The wheel asked for row 20 (600) but the game's range stopped the list at 451: it stays on row 15, and the
        // next check finds it there, so it never creeps (Settle would take it one row up each time).
        float settled = RowSnap.Accept(settled: 600f, top: 451f, Row, 900f, tolerance: 1.8f);
        Assert.Equal(450f, settled);
        Assert.Equal(450f, RowSnap.Accept(settled, top: 451f, Row, 900f, tolerance: 1.8f));
    }
}
