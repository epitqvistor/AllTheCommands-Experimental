using DualMod.AllTheCommands.Client.Foulborn;
using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class ItemArtFitTests
{
    [Fact]
    public void Fits_Unchanged_WhenSmallEnough() => Assert.Equal((140f, 140f), ItemArtView.Fit(2, 2, 142f, 292f));

    [Fact]
    public void Tall_ShrinksToHeight_KeepsRatio()
    {
        var (w, h) = ItemArtView.Fit(2, 4, 84f, 76f);
        Assert.Equal(76f, h, 3);
        Assert.Equal(38f, w, 3);
    }

    [Fact]
    public void NoSize_TreatedAsOneCell() => Assert.Equal((70f, 70f), ItemArtView.Fit(0, 0, 100f, 100f));

    /// <summary>The game's sprite list has no item art, so the texture is named by its own path (as in the stock credits).</summary>
    [Fact]
    public void An_art_is_one_picture_of_its_texture_at_the_asked_size()
    {
        const string Art = "Art/2DItems/Armours/Helmets/TheGull.dds";
        string ui = ItemArt.Layout(Art, 140, 141);
        Assert.Equal(1, ui.Split("begin Picture").Length - 1);
        Assert.Contains($"source_texture = \"{Art}\";", ui);
        Assert.Equal(2, ui.Split("size = 140, 141;").Length - 1);
        Assert.NotEqual(ItemArt.UiPath(Art, 140, 141), ItemArt.UiPath(Art, 32, 32));
        Assert.NotEqual(ItemArt.UiPath("Art/2DItems/Belts/Coward's Chains.dds", 1, 1), ItemArt.UiPath("Art/2DItems/Belts/Coward s Chains.dds", 1, 1));
    }

    /// <summary>A flask's texture is its glass, shade and contents side by side: shown over each other, the glass on top.</summary>
    [Fact]
    public void A_flask_is_put_together_from_its_sheet()
    {
        string ui = ItemArt.Layout("Art/2DItems/Flasks/AtzirisPromise.dds", 70, 140);
        Assert.Equal(["-70, 0", "-140, 0", "0, 0"], ui.Split("location = ").Skip(2).Select(p => p.Split(';')[0]));
        Assert.Equal(3, ui.Split("size = 210, 140;").Length - 1);
        Assert.Contains("clip = true;", ui);
        Assert.False(ItemArt.IsFlaskSheet("Art/2DItems/Flasks/UniqueAshbark.dds"));
        Assert.False(ItemArt.IsFlaskSheet("Art/2DItems/Flasks/BleedSap.dds"));
    }

    [Theory]
    [InlineData("Art/2DItems/Belts/Coward's Chains.dds", true)]
    [InlineData("Art/2DItems/a\"; end.dds", false)]
    [InlineData("Art/2DItems/../x.dds", false)]
    [InlineData("Metadata/x.dds", false)]
    [InlineData("Art/2DItems/Gems/Fireball.dds", false)]
    public void Only_item_art_paths_go_into_a_layout(string art, bool ok) => Assert.Equal(ok, ItemArt.IsItemArt(art));
}
