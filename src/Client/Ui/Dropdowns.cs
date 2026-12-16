using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// Knows which <see cref="DropPopup"/> is open: the lists under it leave it the mouse wheel, and a click outside it or
/// Escape closes it, on the next frame.
/// </summary>
public static class Dropdowns
{
    private static volatile DropPopup? _open;
    private static volatile UiRect[] _areas = [];
    private static volatile float _uiPerPixel;
    private static volatile bool _close;
    private static IDisposable? _mouse, _key;
    private static IClientContext? _context;

    /// <summary><c>true</c> while a drop-down is open.</summary>
    public static bool IsOpen => _open is not null;

    public static void Initialize(IClientContext context)
    {
        _context = context;
        _mouse = context.Game.Input.OnMouse(OnMouse, priority: 100, allowWhenTextInputFocused: true);
        _key = context.Game.Input.OnKey(OnKey, priority: 100, allowWhenTextInputFocused: true);
    }

    public static void Shutdown()
    {
        _mouse?.Dispose();
        _key?.Dispose();
        _mouse = _key = null;
        _context = null;
        Reset();
    }

    public static void Opened(DropPopup popup)
    {
        _areas = [];
        _close = false;
        _open = popup;
    }

    public static void Closed(DropPopup popup)
    {
        if (ReferenceEquals(_open, popup)) Reset();
    }

    /// <summary>Forgets the open drop-down without touching it (its window closed).</summary>
    public static void Reset()
    {
        _open = null;
        _areas = [];
        _close = false;
    }

    /// <summary>Closes what a click or Escape asked to, and snapshots where the drop-down is for the input handler; on the
    /// game thread, each frame.</summary>
    public static void OnFrame()
    {
        if (_context is not { } context || _open is not { } popup) return;
        if (_close)
        {
            popup.Close();
            return;
        }
        CameraState camera = context.Game.Camera.GetState();
        _uiPerPixel = camera.ViewportHeight > 0f ? CameraState.VirtualUiHeight / camera.ViewportHeight : 0f;
        _areas = [.. popup.Areas];
    }

    private static void OnMouse(MouseEventArgs e)
    {
        if (_open is null || e.Kind != InputEventKind.Down) return;
        float scale = _uiPerPixel;
        if (scale > 0f && ClosedBy(_areas, e.X * scale, e.Y * scale)) _close = true;
    }

    private static void OnKey(KeyEventArgs e)
    {
        if (!e.IsDown || e.VirtualKey != 0x1B || _open is null) return; // VK_ESCAPE
        _close = true;
        e.Handled = true; // The game does not know this list, and would open its menu over the window.
    }

    /// <summary>Whether a click at (x, y) is outside every one of an open drop-down's areas (none known yet: no).</summary>
    public static bool ClosedBy(IReadOnlyList<UiRect> areas, float x, float y) =>
        areas.Count > 0 && !areas.Any(a => x >= a.X && x < a.X + a.Width && y >= a.Y && y < a.Y + a.Height);
}
