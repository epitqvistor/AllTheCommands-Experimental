using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class UiTeardownTests
{
    [Fact]
    public void FlagIsSetOnlyInsideTheScope()
    {
        bool inside = false;
        UiTeardown.WhileGameUiFreed(() => inside = UiTeardown.GameUiFreed);
        Assert.True(inside);
        Assert.False(UiTeardown.GameUiFreed);
    }

    [Fact]
    public void FlagIsClearedWhenTheActionThrows()
    {
        Assert.Throws<InvalidOperationException>(() => UiTeardown.WhileGameUiFreed(() => throw new InvalidOperationException()));
        Assert.False(UiTeardown.GameUiFreed);
    }
}
