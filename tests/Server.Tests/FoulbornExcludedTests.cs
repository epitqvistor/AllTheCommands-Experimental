using DualMod.AllTheCommands.Server.Foulborn;
using DualMod.AllTheCommands.Shared;
using Xunit;

namespace AllTheCommands.Server.Tests;

public sealed class FoulbornExcludedTests
{
    private static FbModsRequest Request(IReadOnlyList<string> ids, IReadOnlyList<int> families) =>
        new(1, "prefix", "base", "", 86, "", "", "", 0, 20, ids, families);

    [Fact]
    public void A_mods_request_excludes_at_most_MaxExcluded_of_each()
    {
        var ids = Enumerable.Range(0, 100_000).Select(i => "Mod" + i).ToList();
        var families = Enumerable.Range(0, 100_000).ToList();
        var (excludedIds, excludedFamilies) = FoulbornServer.Excluded(Request(ids, families));
        Assert.Equal(FoulbornProtocol.MaxExcluded, excludedIds.Count);
        Assert.Equal(FoulbornProtocol.MaxExcluded, excludedFamilies.Count);
        Assert.Contains("Mod0", excludedIds);
    }

    [Fact]
    public void A_full_free_item_fits_under_the_cap_and_missing_lists_exclude_nothing()
    {
        var ids = Enumerable.Range(0, FoulbornProtocol.MaxFreeSpecMods).Select(i => "Mod" + i).ToList();
        Assert.Equal(ids.Count, FoulbornServer.Excluded(Request(ids, [])).Ids.Count);
        var (none, noFamilies) = FoulbornServer.Excluded(Request(null!, null!));
        Assert.Empty(none);
        Assert.Empty(noFamilies);
    }
}
