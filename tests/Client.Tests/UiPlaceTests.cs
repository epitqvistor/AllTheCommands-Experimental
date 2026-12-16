using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace DualMod.AllTheCommands.Client.Tests;

/// <summary>SetPosition offsets a control from where it would sit centred in its parent (seen in game: a switch's
/// first half, placed at 0, drew a quarter of the switch to the right).</summary>
public class UiPlaceTests
{
    [Fact]
    public void LeftEdge_AtParentLeft_IsMinusHalfTheSpare() => Assert.Equal(-104f, UiPlace.Offset(0f, 208f, 416f));

    [Fact]
    public void SecondHalf_StartsAtTheMiddle() => Assert.Equal(104f, UiPlace.Offset(208f, 208f, 416f));

    [Fact]
    public void SameSizeAsParent_NoOffset() => Assert.Equal(0f, UiPlace.Offset(0f, 36f, 36f));
}
