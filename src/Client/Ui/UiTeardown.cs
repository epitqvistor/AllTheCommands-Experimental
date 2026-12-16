namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// Set while the window is dropped after the game freed its controls (leaving the game): disposing then only lets go of
/// managed state (events, tooltips) and makes no native call, which would touch freed memory.
/// </summary>
public static class UiTeardown
{
    [ThreadStatic] private static bool _gameUiFreed;

    public static bool GameUiFreed => _gameUiFreed;

    public static void WhileGameUiFreed(Action action)
    {
        bool before = _gameUiFreed;
        _gameUiFreed = true;
        try { action(); }
        finally { _gameUiFreed = before; }
    }
}
