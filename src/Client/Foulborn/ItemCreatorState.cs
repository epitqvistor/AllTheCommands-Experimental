using DualMod.AllTheCommands.Client.Ui;
using DualMod.AllTheCommands.Shared;

namespace DualMod.AllTheCommands.Client.Foulborn;

/// <summary>Which of the Item Creator's numbered steps are done.</summary>
public static class ItemSteps
{
    /// <summary>Step 1 is done once a unique or base is chosen, step 2 once the player added a modifier.</summary>
    public static (bool Chosen, bool HasMods) Of(FoulbornDraft draft)
    {
        bool chosen = draft.Unique is not null || draft.Base is not null;
        return (chosen, chosen && draft.Mods.Any(m => m.Added));
    }
}

/// <summary>How many of a side's affix slots are used, out of how many the item may have.</summary>
public sealed record SlotUse(int Used, int Max);

public static class SlotCount
{
    /// <summary>The item's prefixes and suffixes against its limits (1 each when magic), and its fractured and Foulborn
    /// modifiers. Free mode may go past a limit: Used is then over Max.</summary>
    public static (SlotUse Prefixes, SlotUse Suffixes, int Fractured, int Foulborn) Of(FoulbornDraft draft)
    {
        bool magic = draft.Rarity == "magic";
        int Count(int generation) => draft.Mods.Count(m => m.Role is FoulbornRole.Affix or FoulbornRole.FreeExplicit && m.Info.Generation == generation);
        return (new SlotUse(Count(1), magic ? 1 : draft.MaxPrefixes),
                new SlotUse(Count(2), magic ? 1 : draft.MaxSuffixes),
                draft.Mods.Count(m => m.Fractured),
                draft.Mods.Count(m => m.Role == FoulbornRole.Mutated));
    }
}
