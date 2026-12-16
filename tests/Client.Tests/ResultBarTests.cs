using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace DualMod.AllTheCommands.Client.Tests;

public class ResultBarTests
{
    [Fact]
    public void Fit_LongText_EndsWithEllipsis()
    {
        string fitted = ResultBar.Fit("Death's Door is in your inventory, next to the other one.", 20);
        Assert.Equal(20, fitted.Length);
        Assert.EndsWith("...", fitted);
    }

    [Fact]
    public void Fit_ShortText_Unchanged() => Assert.Equal("Done.", ResultBar.Fit("Done.", 20));

    [Fact]
    public void Fit_MultiLine_KeepsFirstLine() => Assert.Equal("Unknown item", ResultBar.Fit("Unknown item\nat line 2", 40));
}
