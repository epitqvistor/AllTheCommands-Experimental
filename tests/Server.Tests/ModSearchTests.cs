using DualMod.AllTheCommands.Server.Foulborn;
using DualMod.AllTheCommands.Shared;
using Xunit;

namespace AllTheCommands.Server.Tests;

public sealed class ModSearchTests
{
    static FbModInfo Mod(string id, int generation, params string[] lines) =>
        new(id, "", generation, 1, [], [], [new FbStatRange("s", 1, 2)], lines, "Suffix", 0);

    static readonly FbModInfo Block = Mod("RecoverLifePercentOnBlockInfluence1__", 2, "Recover (3-5)% of Life when you Block"),
        Gained = Mod("LifeGainedOnBlock1", 2, "(10-20) Life gained when you Block"),
        Kill = Mod("LifeOnKill1", 2, "Recover (2-3)% of Life on Kill"),
        Mana = Mod("ManaOnBlock1", 1, "Recover (3-5)% of Mana when you Block");

    static readonly FbModInfo[] Pool = [Kill, Mana, Gained, Block];

    static List<string> Find(string query, string? side = null) =>
        [.. FoulbornServer.FilterMods(Pool, query, side, null).Select(m => m.Id)];

    [Fact]
    public void Words_match_fuzzily_in_any_order()
    {
        var found = Find("life on block");
        Assert.Contains(Block.Id, found);
        Assert.Contains(Gained.Id, found);
        Assert.DoesNotContain(Mana.Id, found);
    }

    [Fact]
    public void Letters_in_order_with_gaps_match() => Assert.Contains(Block.Id, Find("reclifblk"));

    [Fact]
    public void Escaped_space_keeps_a_phrase_together() => Assert.Equal([Block.Id], Find(@"'life\ when\ you\ block"));

    [Fact]
    public void Extended_syntax()
    {
        Assert.Equal([Kill.Id], Find("'kill"));
        Assert.Equal([Gained.Id, Block.Id], Find("block !mana"));
        Assert.Equal([Kill.Id], Find("^recover kill$"));
        Assert.Equal(2, Find("'kill | 'gained").Count);
        Assert.DoesNotContain(Block.Id, Find("block !Recover"));
    }

    [Fact]
    public void Smart_case() => Assert.Empty(Find("'block !Block"));

    [Fact]
    public void Empty_query_keeps_order_and_side_filter()
    {
        Assert.Equal([Kill.Id, Mana.Id, Gained.Id, Block.Id], Find(""));
        Assert.Equal([Mana.Id], Find("", "prefix"));
    }
}

public sealed class FuzzySearchTests
{
    [Fact]
    public void Scores_like_fzf()
    {
        var search = FuzzySearch.Parse("fb");
        // Word starts beat letters in the middle of words.
        Assert.True(search.Score("foo bar") > search.Score("afoobar"));
        // Together beats apart.
        Assert.True(FuzzySearch.Parse("bar").Score("xbarx") > FuzzySearch.Parse("bar").Score("xbxaxrx"));
        Assert.Null(search.Score("bf"));
    }

    [Fact]
    public void Terms_must_all_match_on_some_field()
    {
        var search = FuzzySearch.Parse("goto town");
        Assert.NotNull(search.Score("/goto", "Go to a town"));
        Assert.Null(search.Score("/goto", "Go somewhere"));
    }

    [Fact]
    public void Ranked_puts_best_name_match_first() =>
        Assert.Equal(["Svalinn", "Silverblade"],
            FoulbornServer.Ranked(new[] { "Silverblade", "Saviour", "Svalinn" }, "svl", n => n, _ => ""));
}
