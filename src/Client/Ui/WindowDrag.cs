namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// Moving the window by its title bar, as Spectre Manager does: a left press on the title bar starts a drag, moves
/// follow the cursor, any release ends it. All in UI units, positions are the window's
/// top-left corner. The input handler only updates this state; the game thread applies the position once a frame after
/// checking the window is still mounted, so a drag never touches a control the game freed.
/// </summary>
public sealed class WindowDrag
{
    private readonly object _lock = new();
    private readonly float _titleX, _titleY, _titleWidth, _titleHeight;
    private float _width, _height;
    private (float X, float Y, float Width, float Height) _screen;
    private (float X, float Y) _position;
    private (float X, float Y)? _grab;
    private bool _moved;

    /// <param name="position">Where the window is now.</param>
    /// <param name="title">The draggable part of the title bar, relative to the window's top-left corner.</param>
    public WindowDrag((float X, float Y) position, (float Width, float Height) size,
        (float X, float Y, float Width, float Height) title, (float X, float Y, float Width, float Height) screen)
    {
        _position = position;
        (_width, _height) = size;
        (_titleX, _titleY, _titleWidth, _titleHeight) = title;
        _screen = screen;
    }

    public (float X, float Y) Position { get { lock (_lock) return _position; } }

    public bool Dragging { get { lock (_lock) return _grab is not null; } }

    /// <summary>A left press at (<paramref name="x"/>, <paramref name="y"/>): <c>true</c> when it grabbed the title bar.</summary>
    public bool Press(float x, float y)
    {
        lock (_lock)
        {
            _grab = null; // a release that never arrived ends the last drag here
            float left = _position.X + _titleX, top = _position.Y + _titleY;
            if (x < left || x >= left + _titleWidth || y < top || y >= top + _titleHeight) return false;
            _grab = (x - _position.X, y - _position.Y);
            return true;
        }
    }

    /// <summary>Whether (<paramref name="x"/>, <paramref name="y"/>) is on the window.</summary>
    public bool Contains(float x, float y)
    {
        lock (_lock)
            return x >= _position.X && x < _position.X + _width && y >= _position.Y && y < _position.Y + _height;
    }

    public void Move(float x, float y)
    {
        lock (_lock)
        {
            if (_grab is not { } grab) return;
            _position = Clamp(x - grab.X, y - grab.Y);
            _moved = true;
        }
    }

    public void Release()
    {
        lock (_lock) _grab = null;
    }

    /// <summary>Game thread, once a frame: the window's size and the screen now; the new position if it moved.</summary>
    public bool TakeMove((float Width, float Height) size, (float X, float Y, float Width, float Height) screen, out (float X, float Y) position)
    {
        lock (_lock)
        {
            (_width, _height) = size;
            if (screen.Width > 0f && screen.Height > 0f && screen != _screen)
            {
                _screen = screen;
                (float X, float Y) kept = Clamp(_position.X, _position.Y);
                _moved |= kept != _position;
                _position = kept;
            }
            position = _position;
            bool moved = _moved;
            _moved = false;
            return moved;
        }
    }

    /// <summary>Keeps the whole window on the screen; one larger than the screen keeps its top-left corner (and title) on it.</summary>
    public (float X, float Y) Clamp(float x, float y) =>
        (Fit(x, _width, _screen.X, _screen.Width), Fit(y, _height, _screen.Y, _screen.Height));

    private static float Fit(float at, float length, float start, float span) =>
        Math.Clamp(at, start, Math.Max(start, start + span - length));
}
