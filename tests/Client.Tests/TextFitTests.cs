using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class TextFitTests
{
    [Fact]
    public void FitLine_keeps_a_text_that_fits_by_its_own_letters_and_cuts_a_longer_one()
    {
        Assert.Equal("/item_mods", TextFit.FitLine("/item_mods", 134f, TextFit.Small));
        Assert.Equal(TextFit.Fit("/add_passive_points", 124f, TextFit.Small), TextFit.FitLine("/add_passive_points", 124f, TextFit.Small));
    }

    /// <summary>A title and its command share a list row: in a narrow one the command is cut, never drawn over a second line.</summary>
    [Theory]
    [InlineData(400f)]
    [InlineData(560f)]
    public void A_command_row_keeps_its_command_on_one_line(float row)
    {
        const string Title = "Show Held Item Mods", Command = "/item_mods";
        var (_, note) = ScrollingList.NoteRoom(row, TextFit.Width(Title, TextFit.Normal) + 8f, TextFit.Width(Command, TextFit.Small) + 8f);
        string shown = note > 0f ? TextFit.FitLine(Command, note, TextFit.Small) : string.Empty;
        Assert.True(TextFit.Width(shown, TextFit.Small) <= note);
        if (row > 500f) Assert.Equal(Command, shown);
    }

    [Fact]
    public void Width_counts_narrow_letters_as_narrower_but_not_below_the_measured_average()
    {
        Assert.True(TextFit.Width("[rarity]", TextFit.Normal) < 7f * TextFit.Normal);
        // Measured in game: Fonts.Normal fits at most 52 characters of running text in 660 units.
        const string Text = "Puts an item into the inventory by base type, Id, name or unique name.";
        Assert.True(TextFit.Width(Text, TextFit.Normal) >= Text.Length * 660f / 52f);
    }

    /// <summary>The card of 2.8.0 put this on one line of 500 units; the game broke it and drew the next one over it.</summary>
    [Fact]
    public void A_line_of_wide_letters_is_broken_before_the_game_does_it()
    {
        const string Text = "Summon Skeletons cannot Summon more than 1 Skeleton Warrior";
        Assert.Equal("Summon Skeletons cannot Summon", TextFit.WrapLine(Text, 500f, TextFit.Normal)[0]);
        Assert.Equal("Summon Skeletons cannot Summon", TextFit.Wrap(Text, 500f, TextFit.Normal)[0]);
        Assert.EndsWith("...", TextFit.Fit("Summon Skeletons cannot Summon more", 525f, TextFit.Normal));
    }

    /// <summary>2.7.0 gave "God Mode" 124 units in a list row and the game wrapped it.</summary>
    [Fact]
    public void A_capital_M_counts_as_wide() => Assert.True(TextFit.Width("God Mode", TextFit.Normal) + 20f > 135f);

    [Fact]
    public void ShortTextIsKept() => Assert.Equal("type to search", TextFit.Fit("type to search", 20));

    [Fact]
    public void LongTextIsCutWithEllipsis()
    {
        string fitted = TextFit.Fit("[passives] [sockets] [theme] [mods]", 17);
        Assert.Equal(17, fitted.Length);
        Assert.EndsWith("...", fitted);
    }

    [Fact]
    public void LineBreaksBecomeSpaces() => Assert.Equal("a b", TextFit.Fit("a\nb", 10));

    [Fact]
    public void EmptyStaysEmpty() => Assert.Equal(string.Empty, TextFit.Fit(null, 10));

    [Fact]
    public void WidthBecomesCharacterCount() => Assert.Equal(16, TextFit.Chars(200f, TextFit.Small));

    [Fact]
    public void Wrap_breaks_at_spaces_and_cuts_long_words()
    {
        Assert.Equal(["Adds 10 to 20", "Physical Damage"], TextFit.Wrap("Adds 10 to 20 Physical Damage", 15));
        Assert.Equal(["abcdef", "ghij"], TextFit.Wrap("abcdefghij", 6));
        Assert.Empty(TextFit.Wrap("  ", 10));
    }

    [Fact]
    public void Wrapped_list_entry_keeps_every_word_and_indents_continuations()
    {
        string text = "32% increased Life Reservation Efficiency of Skills";
        Assert.Equal([text], ScrollingList.Lines(text, 20, wrap: false));
        var lines = ScrollingList.Lines(text, 20, wrap: true);
        Assert.True(lines.Count > 1);
        Assert.All(lines, l => Assert.True(l.Length <= 20));
        Assert.All(lines.Skip(1), l => Assert.StartsWith("   ", l));
        Assert.Equal(text, string.Join(" ", lines.Select(l => l.Trim())));
        Assert.Equal(["short"], ScrollingList.Lines("short", 20, wrap: true));
    }

    [Fact]
    public void WrapKeepsToMaxLinesEndingInEllipsis()
    {
        IReadOnlyList<string> lines = TextFit.Wrap(new string('x', 50), 10, 3);
        Assert.Equal(3, lines.Count);
        Assert.Equal("xxxxxxxxxx", lines[0]);
        Assert.Equal("xxxxxxx...", lines[2]);
        Assert.Equal(["abcd", "efgh"], TextFit.Wrap("abcdefgh", 4, 2));
    }
}
