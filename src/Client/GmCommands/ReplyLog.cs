using DualMod.AllTheCommands.Client.Ui;

namespace DualMod.AllTheCommands.Client.GmCommands;

public enum ReplyKind { Command, Done, Failed }

/// <summary>What the server answered to the commands run from the window, newest first.</summary>
public sealed class ReplyLog
{
    public const int Kept = 20;

    private readonly List<(string Command, bool Success, string[] Replies)> _all = [];

    public void Add(string command, bool success, IEnumerable<string> replies)
    {
        _all.Insert(0, (command, success, [.. replies.SelectMany(r => r.Split('\n')).Select(r => r.Trim()).Where(r => r.Length > 0)]));
        if (_all.Count > Kept) _all.RemoveRange(Kept, _all.Count - Kept);
    }

    /// <summary>At most <paramref name="max"/> lines of at most <paramref name="chars"/> characters: each command, then its
    /// replies. A command whose replies have no room left is not shown.</summary>
    public IReadOnlyList<(string Text, ReplyKind Kind)> Lines(int max, int chars)
    {
        var lines = new List<(string, ReplyKind)>();
        foreach (var (command, success, replies) in _all)
        {
            if (lines.Count + (replies.Length > 0 ? 2 : 1) > max) break;
            lines.Add((TextFit.Fit(command, chars), ReplyKind.Command));
            foreach (string part in replies.SelectMany(r => TextFit.Wrap(r, chars)).Take(max - lines.Count))
                lines.Add((part, success ? ReplyKind.Done : ReplyKind.Failed));
        }
        return lines;
    }
}
