namespace DualMod.AllTheCommands.Client.GmCommands;

/// <summary>One row of the command list: a command, or with none a category's header.</summary>
public sealed record CommandRow(string Category, CommandEntry? Entry, int CommandCount = 0, bool Open = false);

/// <summary>What the command list shows: headers that close and open, and the commands of the open categories.</summary>
public static class CommandRows
{
    /// <param name="entries">The commands to show, already ordered by category.</param>
    /// <param name="closed">The categories the player closed.</param>
    /// <param name="openAll">Shows every command whatever is closed: a search must not hide what it found.</param>
    public static List<CommandRow> Grouped(IReadOnlyList<CommandEntry> entries, IReadOnlySet<string> closed, bool openAll)
    {
        var rows = new List<CommandRow>();
        foreach (IGrouping<string, CommandEntry> group in entries.GroupBy(e => e.Category))
        {
            bool shown = openAll || !closed.Contains(group.Key);
            rows.Add(new CommandRow(group.Key, null, group.Count(), shown));
            if (shown) rows.AddRange(group.Select(e => new CommandRow(group.Key, e)));
        }
        return rows;
    }
}
