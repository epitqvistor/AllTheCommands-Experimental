using DualMod.AllTheCommands.Client.Ui;
using LocalExile.Client.Sdk.Engine;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class ToggleKeyTests
{
    [Fact]
    public void TextNamesTheBoundChord()
    {
        Assert.Equal("F8", ToggleKey.Text(KeyChord.FromKey(0x77)));
        Assert.Equal("Ctrl+F6", ToggleKey.Text(KeyChord.FromKey(0x75, KeyModifiers.Control)));
        Assert.Null(ToggleKey.Text(KeyChord.None));
        Assert.Null(ToggleKey.Text(null));
    }

    [Fact]
    public void MenuLabelAndHintFollowTheKey()
    {
        Assert.Equal("All The Commands (F9)", ToggleKey.MenuLabel("F9"));
        Assert.Equal("All The Commands", ToggleKey.MenuLabel(null));
        Assert.Equal("F9 - show or hide", ToggleKey.Hint("F9"));
        Assert.Equal("", ToggleKey.Hint(null));
    }

    [Theory]
    [InlineData(false, true, false, true)] // no text box: toggles
    [InlineData(true, true, false, false)] // a key that types, in a text box (the window's, the chat, a stash search): types
    [InlineData(true, false, false, true)] // F8 types nothing: toggles even in a text box
    [InlineData(true, true, true, true)] // the focus a closed window left on its hidden box: opens, and closes again
    public void ToggleKeyTypesInTextBoxes(bool textFocused, bool keyCanType, bool focusLeftByWindow, bool toggles) =>
        Assert.Equal(toggles, ToggleKey.Toggles(textFocused, keyCanType, focusLeftByWindow));

    [Theory]
    [InlineData(0x60, KeyModifiers.None, true)] // Numpad 0
    [InlineData(0x4B, KeyModifiers.Shift, true)] // Shift+K
    [InlineData(0x20, KeyModifiers.None, true)] // Space
    [InlineData(0x77, KeyModifiers.None, false)] // F8
    [InlineData(0x87, KeyModifiers.None, false)] // F24
    [InlineData(0x2D, KeyModifiers.None, false)] // Insert
    [InlineData(0x24, KeyModifiers.None, true)] // Home: moves the caret
    [InlineData(0x23, KeyModifiers.None, true)] // End
    [InlineData(0x25, KeyModifiers.None, true)] // Left arrow
    [InlineData(0x28, KeyModifiers.None, true)] // Down arrow
    [InlineData(0x21, KeyModifiers.None, false)] // Page Up
    [InlineData(0x22, KeyModifiers.None, false)] // Page Down
    [InlineData(0x4B, KeyModifiers.Control, false)] // Ctrl+K
    [InlineData(0x60, KeyModifiers.Alt, false)]
    public void CanTypeKnowsKeysThatType(int key, KeyModifiers modifiers, bool types) =>
        Assert.Equal(types, ToggleKey.CanType(KeyChord.FromKey(key, modifiers)));

    [Fact]
    public void CanTypeOfMouseUnboundAndUnknown()
    {
        Assert.False(ToggleKey.CanType(KeyChord.FromMouse(MouseButton.Left)));
        Assert.False(ToggleKey.CanType(KeyChord.None));
        Assert.True(ToggleKey.CanType(null)); // unknown: let a text box have it
    }

    [Theory]
    [InlineData(0x1B, false, true, false, true)]
    [InlineData(0x1B, true, true, false, false)] // held: one close per press
    [InlineData(0x1B, false, false, false, false)] // window closed: the game menu
    [InlineData(0x1B, false, true, true, false)] // an open dropdown keeps it
    [InlineData(0x77, false, true, false, false)]
    public void EscapeClosesAnOpenWindow(int key, bool repeat, bool open, bool dropdown, bool closes) =>
        Assert.Equal(closes, ToggleKey.EscapeCloses(key, repeat, open, dropdown));
}
