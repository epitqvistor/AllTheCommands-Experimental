namespace DualMod.AllTheCommands.Client.Net;

/// <summary>
/// Holds server replies while the window may not be live (an area load can free its controls, and a reply updates them
/// natively), and hands them on in order once it is. Game thread only.
/// </summary>
public sealed class ReplyGate(Func<bool> canDeliver)
{
    private readonly Queue<Action> _held = new();

    public int Held => _held.Count;

    public void Run(Action action)
    {
        if (_held.Count == 0 && canDeliver()) action();
        else _held.Enqueue(action);
    }

    /// <summary>Hands on what was held, as far as the window allows now. Call each frame.</summary>
    public void Flush()
    {
        while (_held.Count > 0 && canDeliver())
            _held.Dequeue()();
    }
}
