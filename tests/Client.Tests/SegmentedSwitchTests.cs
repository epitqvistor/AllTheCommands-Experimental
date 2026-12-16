using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace DualMod.AllTheCommands.Client.Tests;

public class SegmentedSwitchTests
{
    [Fact]
    public void Spread_Two() => Assert.Equal([(0f, 150f), (150f, 150f)], SegmentedSwitch.Spread(300f, 2));

    [Fact]
    public void Spread_Three_SumsToWidth()
    {
        var parts = SegmentedSwitch.Spread(301f, 3);
        Assert.Equal(3, parts.Length);
        Assert.Equal(301f, parts.Sum(p => p.Width), 3);
        Assert.Equal(parts[1].X, parts[0].X + parts[0].Width, 3);
        Assert.Equal(parts[2].X, parts[1].X + parts[1].Width, 3);
    }

    [Fact]
    public void Spread_None_Empty() => Assert.Empty(SegmentedSwitch.Spread(300f, 0));
}
