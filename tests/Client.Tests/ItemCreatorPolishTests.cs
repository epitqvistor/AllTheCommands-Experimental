using DualMod.AllTheCommands.Client.Foulborn;
using DualMod.AllTheCommands.Client.Ui;
using DualMod.AllTheCommands.Shared;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class ItemCreatorPolishTests
{
    static FbModInfo Mod(string id, int generation) =>
        new(id, id, generation, 1, [], [id.GetHashCode()], [new FbStatRange(id + "_stat", 10, 20)], [id], "test", 0);

    static readonly FbBaseInfo BaseInfo = new("base", "Base", "Ring", "Rings", 1, 1, 1, false, []);

    static FoulbornDraft RareDraft(params (string Id, int Generation)[] affixes)
    {
        var draft = new FoulbornDraft();
        draft.StartBase(new FbBaseDetailResponse(1, BaseInfo, [Mod("Impl", 3)], 3, 3, null), new Random(1), 86);
        foreach (var (id, generation) in affixes)
            draft.Mods.Add(new DraftMod(Mod(id, generation), FoulbornRole.Affix, 0, [10]));
        return draft;
    }

    // ---- steps ----

    [Fact]
    public void Steps_NothingChosen() => Assert.Equal((false, false), ItemSteps.Of(new FoulbornDraft()));

    [Fact]
    public void Steps_ChosenNoMods() => Assert.Equal((true, false), ItemSteps.Of(RareDraft()));

    [Fact]
    public void Steps_ChosenWithMods() => Assert.Equal((true, true), ItemSteps.Of(RareDraft(("P1", 1))));

    // ---- slot counters ----

    [Fact]
    public void Slots_Rare_TwoPrefixesOneSuffix()
    {
        var (prefixes, suffixes, fractured, foulborn) = SlotCount.Of(RareDraft(("P1", 1), ("P2", 1), ("S1", 2)));
        Assert.Equal(new SlotUse(2, 3), prefixes);
        Assert.Equal(new SlotUse(1, 3), suffixes);
        Assert.Equal(0, fractured);
        Assert.Equal(0, foulborn);
    }

    [Fact]
    public void Slots_Magic_LimitsOne()
    {
        var draft = RareDraft(("P1", 1));
        draft.Rarity = "magic";
        var (prefixes, suffixes, _, _) = SlotCount.Of(draft);
        Assert.Equal(new SlotUse(1, 1), prefixes);
        Assert.Equal(new SlotUse(0, 1), suffixes);
    }

    [Fact]
    public void Slots_FreeMode_OverLimit_UsedCanExceedMax()
    {
        var draft = RareDraft(("P1", 1), ("P2", 1), ("P3", 1), ("P4", 1));
        draft.Free = true;
        Assert.Equal(new SlotUse(4, 3), SlotCount.Of(draft).Prefixes);
    }

    [Fact]
    public void Slots_CountsFractured()
    {
        var draft = RareDraft(("P1", 1));
        draft.Mods[^1].Fractured = true;
        Assert.Equal(1, SlotCount.Of(draft).Fractured);
    }
}
