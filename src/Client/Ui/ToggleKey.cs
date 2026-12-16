using DualMod.AllTheCommands.Shared;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// The window's toggle key as the player sees it. Read from LECE's keybind registry every time, so a rebind in the
/// Pause Menu (Mods page) or in keybinds.json shows up without a restart.
/// </summary>
public static class ToggleKey
{
    public const string Name = "All The Commands";

    /// <summary>The key's text (for example <c>F8</c> or <c>Ctrl+K</c>), or null when it is unbound.</summary>
    public static string? Text(KeyChord? chord) => chord is { IsEmpty: false } c ? c.ToString() : null;

    public static string? Current(IClientContext context) => Text(CurrentChord(context));

    /// <summary>The HUD menu row's caption.</summary>
    public static string MenuLabel(string? key) => key is null ? Name : $"{Name} ({key})";

    /// <summary>The window's footer hint (hotkey_hint_label in Panel.ui).</summary>
    public static string Hint(string? key) => key is null ? "" : $"{key} - show or hide";

    public static KeyChord? CurrentChord(IClientContext context)
    {
        try { return context.Game.Input.Keybinds.GetBinding(AllTheCommandsProtocol.ToggleKeybindId); }
        catch (Exception) { return null; } // a missing key is not worth an error
    }

    /// <summary>Whether a chord does something in a text box (types, or moves the caret: arrows, Home, End): not with
    /// Ctrl or Alt, not a mouse button, and not a function, Page Up/Down, Insert or lock key. Unknown (null) counts as
    /// typing, the safe side for a text box.</summary>
    public static bool CanType(KeyChord? chord) =>
        chord is not { } c
        || (!c.IsEmpty && !c.IsMouseChord && (c.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt)) == 0
            && c.VirtualKey is not (>= 0x70 and <= 0x87 or 0x21 or 0x22 or 0x2D or 0x13 or 0x14 or 0x90 or 0x91));

    /// <summary>Whether the toggle key toggles the window (true) or goes to the game as typing (false). It types only
    /// in a text box and only when it can type (Numpad 0 can, F8 cannot), except when the focus is the one a closed
    /// window left behind: the game keeps it on the hidden box, so the key must still open and close the window.</summary>
    public static bool Toggles(bool textFocused, bool keyCanType, bool focusLeftByWindow) =>
        !textFocused || !keyCanType || focusLeftByWindow;

    /// <summary>Whether a key-down closes the window: Escape (not a held repeat) while it is open and no dropdown of it is open.</summary>
    public static bool EscapeCloses(int virtualKey, bool isRepeat, bool windowOpen, bool dropdownOpen) =>
        virtualKey == 0x1B && !isRepeat && windowOpen && !dropdownOpen;
}
