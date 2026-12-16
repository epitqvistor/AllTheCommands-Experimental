using DualMod.AllTheCommands.Client.GmCommands;
using DualMod.AllTheCommands.Shared;
using Xunit;

namespace DualMod.AllTheCommands.Client.Tests;

public class CommandRowsTests
{
    private static CommandEntry Entry(string name, string category) =>
        CommandCatalog.Describe(new CommandInfo(name, "/" + name, [])) with { Category = category };

    private static readonly CommandEntry[] Entries = [Entry("a", "Character"), Entry("b", "Character"), Entry("c", "Items")];

    private static string[] Shown(HashSet<string> closed, bool openAll = false) =>
        [.. CommandRows.Grouped(Entries, closed, openAll).Select(r => r.Entry?.Name ?? $"{r.Category} {r.CommandCount} {r.Open}")];

    [Fact]
    public void Grouped_AllClosed_ShowsOnlyHeaders() =>
        Assert.Equal(["Character 2 False", "Items 1 False"], Shown(["Character", "Items"]));

    [Fact]
    public void Grouped_ClosedCategory_HidesItsCommands() =>
        Assert.Equal(["Character 2 True", "a", "b", "Items 1 False"], Shown(["Items"]));

    [Fact]
    public void Grouped_OpenAll_ShowsEveryCommand() =>
        Assert.Equal(["Character 2 True", "a", "b", "Items 1 True", "c"], Shown(["Character"], openAll: true));
}
