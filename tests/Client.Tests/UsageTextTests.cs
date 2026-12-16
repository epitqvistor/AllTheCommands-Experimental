using DualMod.AllTheCommands.Client.GmCommands;
using Xunit;

namespace DualMod.AllTheCommands.Client.Tests;

public class UsageTextPartsTests
{
    [Fact]
    public void Parts_Simple()
    {
        var parts = UsageText.Parts("/gold <amount>");
        Assert.Equal(
            [new UsagePart("/gold", UsagePartKind.Command), new UsagePart(" ", UsagePartKind.Text), new UsagePart("<amount>", UsagePartKind.Required)],
            parts);
    }

    [Fact]
    public void Parts_Nested()
    {
        var parts = UsageText.Parts("/atlas_points [<n>]");
        Assert.Equal(
            [new UsagePart("/atlas_points", UsagePartKind.Command), new UsagePart(" ", UsagePartKind.Text), new UsagePart("[<n>]", UsagePartKind.Optional)],
            parts);
    }

    [Fact]
    public void Parts_WordsBetween_AreText()
    {
        var parts = UsageText.Parts("/ec take <name> [count|stack]");
        Assert.Equal(UsagePartKind.Command, parts[0].Kind);
        Assert.Equal(new UsagePart(" take ", UsagePartKind.Text), parts[1]);
        Assert.Equal(new UsagePart("<name>", UsagePartKind.Required), parts[2]);
        Assert.Equal(new UsagePart("[count|stack]", UsagePartKind.Optional), parts[4]);
    }

    [Fact]
    public void Parts_Unclosed_RestIsItsPart() =>
        Assert.Equal(new UsagePart("<name", UsagePartKind.Required), UsageText.Parts("/gem <name")[^1]);

    [Theory]
    [InlineData("/add_xp <amount>")]
    [InlineData("/atlas_complete <map name or AtlasNode id | all>")]
    [InlineData("/cluster_jewel <small|medium|large> [passives] [sockets] [theme] [mod ...]")]
    [InlineData("/gem <name> [level] [quality] (a gem into the inventory)")]
    [InlineData("/goto <area id or name> [seed] (dev: change area as if through an area transition)")]
    [InlineData("/item <BaseItemTypes row, Id, name or unique> [count] [magic|rare] [max] (into the inventory, e.g. /item Small Life Flask 2)")]
    [InlineData("/level <n> [x]")]
    [InlineData("/reload")]
    public void Parts_RejoinToOriginal(string usage)
    {
        string shortUsage = UsageText.ShortUsage(usage);
        Assert.Equal(shortUsage, string.Concat(UsageText.Parts(shortUsage).Select(p => p.Text)));
    }
}
