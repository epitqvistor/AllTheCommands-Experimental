using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class WindowDragTests
{
    private static readonly (float, float, float, float) Screen = (0f, 0f, 2560f, 1600f);

    // A 1460×1000 window at (550, 70) whose title bar is its top 80 units, short of the close button.
    private static WindowDrag Drag() => new((550f, 70f), (1460f, 1000f), (18f, 12f, 1370f, 66f), Screen);

    [Theory]
    [InlineData(550f, 70f, true)]
    [InlineData(2009f, 1069f, true)]
    [InlineData(2010f, 500f, false)]
    [InlineData(549f, 500f, false)]
    [InlineData(1000f, 1070f, false)]
    public void ContainsIsTheWindowRect(float x, float y, bool inside) => Assert.Equal(inside, Drag().Contains(x, y));

    [Fact]
    public void A_press_on_the_title_bar_drags_the_window_with_the_cursor()
    {
        WindowDrag drag = Drag();
        Assert.True(drag.Press(600f, 100f));
        drag.Move(500f, 150f);
        Assert.True(drag.TakeMove((1460f, 1000f), Screen, out var at));
        Assert.Equal((450f, 120f), at);
        Assert.False(drag.TakeMove((1460f, 1000f), Screen, out _)); // nothing new
        drag.Release();
        drag.Move(0f, 0f);
        Assert.Equal((450f, 120f), drag.Position);
    }

    [Theory]
    [InlineData(600f, 60f)]   // above the window
    [InlineData(600f, 200f)]  // below the title bar
    [InlineData(1950f, 100f)] // on the close button
    public void A_press_off_the_title_bar_does_not_grab(float x, float y)
    {
        WindowDrag drag = Drag();
        Assert.False(drag.Press(x, y));
        drag.Move(0f, 0f);
        Assert.False(drag.Dragging);
        Assert.Equal((550f, 70f), drag.Position);
    }

    [Fact]
    public void The_window_stays_on_the_screen()
    {
        WindowDrag drag = Drag();
        Assert.True(drag.Press(600f, 100f));
        drag.Move(-5000f, -5000f);
        Assert.Equal((0f, 0f), drag.Position);
        drag.Move(9000f, 9000f);
        Assert.Equal((1100f, 600f), drag.Position);
    }

    [Fact]
    public void A_smaller_screen_pulls_the_window_back_and_a_too_big_window_keeps_its_corner_on_screen()
    {
        WindowDrag drag = Drag();
        drag.Press(600f, 100f);
        drag.Move(1150f, 630f); // window at (1100, 600)
        drag.Release();
        drag.TakeMove((1460f, 1000f), Screen, out _);
        Assert.True(drag.TakeMove((1460f, 1000f), (0f, 0f, 2000f, 1600f), out var at));
        Assert.Equal((540f, 600f), at);
        Assert.Equal((0f, 0f), drag.Clamp(-10f, -10f));
        drag.TakeMove((3000f, 2000f), (0f, 0f, 2000f, 1600f), out _); // the window outgrew the screen
        Assert.Equal((0f, 0f), drag.Clamp(500f, 500f));
    }

    [Fact]
    public void A_missed_release_ends_at_the_next_press()
    {
        WindowDrag drag = Drag();
        drag.Press(600f, 100f);
        Assert.False(drag.Press(10f, 10f)); // the release never came; this press is elsewhere
        drag.Move(0f, 0f);
        Assert.False(drag.Dragging);
        Assert.Equal((550f, 70f), drag.Position);
    }
}
