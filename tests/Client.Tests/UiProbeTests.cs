using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class UiProbeTests
{
#if !DEBUG
    // The ATC_UI_PROBE debug aid loads extra controls into the game's root; release packages must not carry it.
    [Fact]
    public void ReleaseBuildsHaveNoUiProbe() =>
        Assert.Null(typeof(PanelHost).Assembly.GetType("DualMod.AllTheCommands.Client.Ui.UiProbe"));
#endif
}
