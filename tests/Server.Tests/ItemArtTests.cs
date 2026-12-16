using DualMod.AllTheCommands.Server.Foulborn;
using Xunit;

namespace AllTheCommands.Server.Tests;

public sealed class ItemArtTests
{
    // ItemVisualIdentity rows: index -> DDSFile.
    private static readonly string?[] Dds =
    [
        "Art/2DItems/Armours/Boots/BootsStr1.dds",
        "Art/2DItems/Armours/Boots/Uniques/DeathsDoor.dds",
        null,
    ];

    private static ItemArt Art() => new(
        Dds,
        [("Metadata/Items/Armours/Boots/BootsStr1", 0), ("Metadata/Items/NoArt", 2), ("Metadata/Items/Broken", 99)],
        [("Death's Door", 1), ("Nameless", null)]);

    [Fact]
    public void Base_HasItsArt() => Assert.Equal("Art/2DItems/Armours/Boots/BootsStr1.dds", Art().ForBase("Metadata/Items/Armours/Boots/BootsStr1"));

    [Fact]
    public void Unique_HasItsOwnArt_EndingDds()
    {
        string? path = Art().ForUnique("Death's Door", "Metadata/Items/Armours/Boots/BootsStr1");
        Assert.Equal("Art/2DItems/Armours/Boots/Uniques/DeathsDoor.dds", path);
        Assert.EndsWith(".dds", path);
    }

    [Fact]
    public void Unique_Variant_UsesItsNameBeforeTheVariant() =>
        Assert.Equal("Art/2DItems/Armours/Boots/Uniques/DeathsDoor.dds", Art().ForUnique("Death's Door (Old)", "x"));

    [Fact]
    public void Unique_WithoutArt_FallsBackToItsBase() =>
        Assert.Equal("Art/2DItems/Armours/Boots/BootsStr1.dds", Art().ForUnique("Nameless", "Metadata/Items/Armours/Boots/BootsStr1"));

    [Fact]
    public void Unique_WithAnIdentity_HasThatIdentitysArt()
    {
        var art = new ItemArt(Dds, [("Base", 0)], [], ["BootsStr1", "Relic", null]);
        Assert.Equal(Dds[1], art.ForUnique("The Night Lamp", "Base", "Relic"));
        Assert.Equal(Dds[0], art.ForUnique("The Night Lamp", "Base", "Unknown"));
    }

    [Theory]
    [InlineData("Metadata/Items/NoArt")]
    [InlineData("Metadata/Items/Broken")]
    [InlineData("Metadata/Items/Unknown")]
    public void Base_WithoutArt_Null(string id) => Assert.Null(Art().ForBase(id));
}
