using DualMod.AllTheCommands.Server.Foulborn;
using Xunit;

namespace AllTheCommands.Server.Tests;

public sealed class ModTextParserTests
{
    static readonly StatDescription Life = new(["base_maximum_life"],
        [new StatVariant(["#"], "{0:+d} to maximum Life", [])]);

    static readonly StatDescription Damage = new(["attack_minimum_added_fire_damage", "attack_maximum_added_fire_damage"],
        [new StatVariant(["#", "#"], "Adds {0} to {1} Fire Damage to Attacks", [])]);

    static readonly StatDescription CritMore = new(["critical_strike_chance_+%_final"],
        [new StatVariant(["1|#"], "{0}% more Critical Strike Chance", []),
         new StatVariant(["#|-1"], "{0}% less Critical Strike Chance", [("negate", 1)])]);

    static readonly StatDescription Speed = new(["attack_speed_+%"],
        [new StatVariant(["1|#"], "{0}% increased Attack Speed", []),
         new StatVariant(["#|-1"], "{0}% reduced Attack Speed", [("negate", 1)])]);

    static readonly StatDescription LocalSpeed = new(["local_attack_speed_+%"],
        [new StatVariant(["1|#"], "{0}% increased Attack Speed", []),
         new StatVariant(["#|-1"], "{0}% reduced Attack Speed", [("negate", 1)])]);

    static readonly StatDescription Regen = new(["life_regeneration_rate_per_minute"],
        [new StatVariant(["#"], "Regenerate {0} Life per second", [("per_minute_to_per_second", 1)])]);

    static readonly StatDescription Gem = new(["local_display_socketed_gems_supported_by_level_x_faster_attacks"],
        [new StatVariant(["#"], "Socketed Gems are Supported by Level {0} Faster Attacks", [])]);

    static readonly StatDescription Flag = new(["cannot_be_frozen"],
        [new StatVariant(["1|#"], "Cannot be Frozen", [])]);

    static readonly StatDescription AnyFlag = new(["base_cannot_be_chilled"],
        [new StatVariant(["#"], "Cannot be Chilled", [])]);

    static readonly StatDescription TwoLines = new(["two_line_stat"],
        [new StatVariant(["#"], "First line {0}\\nSecond line", [])]);

    static readonly ModTextParser Parser = new([Life, Damage, CritMore, Speed, LocalSpeed, Regen, Gem, Flag, AnyFlag, TwoLines]);

    static ParsedStats Single(string line) => Assert.Single(Parser.Parse(line));

    [Fact]
    public void Plus_value()
    {
        var r = Single("+50 to maximum Life");
        Assert.Equal(["base_maximum_life"], r.Stats);
        Assert.Equal([50], r.Values);
    }

    [Fact]
    public void Plus_is_optional_and_case_and_spaces_do_not_matter() =>
        Assert.Equal([50], Single("  50 TO maximum   life.").Values);

    [Fact]
    public void Arbitrary_value_of_a_stat_no_item_rolls() =>
        Assert.Equal([20], Single("20% more critical strike chance").Values);

    [Fact]
    public void Negated_variant_gives_negative_value() =>
        Assert.Equal([-15], Single("15% less Critical Strike Chance").Values);

    [Fact]
    public void Two_stats_one_line()
    {
        var r = Single("Adds 5 to 10 Fire Damage to Attacks");
        Assert.Equal([5, 10], r.Values);
    }

    [Fact]
    public void Handler_is_undone() =>
        Assert.Equal([150], Single("Regenerate 2.5 Life per second").Values);

    [Fact]
    public void Same_words_for_two_stats_gives_both()
    {
        var all = Parser.Parse("12% increased Attack Speed");
        Assert.Equal(2, all.Count);
        Assert.Contains(all, r => r.Stats[0] == "attack_speed_+%" && r.Values[0] == 12);
        Assert.Contains(all, r => r.Stats[0] == "local_attack_speed_+%" && r.Values[0] == 12);
    }

    [Fact]
    public void Number_in_the_middle_of_the_text() =>
        Assert.Equal([25], Single("Socketed Gems are Supported by Level 25 Faster Attacks").Values);

    [Fact]
    public void Line_without_a_number_takes_the_condition() =>
        Assert.Equal([1], Single("Cannot be Frozen").Values);

    [Fact]
    public void Flag_with_any_condition_is_on() =>
        Assert.Equal([1], Single("Cannot be Chilled").Values);

    [Fact]
    public void Two_line_text_typed_on_one_line() =>
        Assert.Equal([7], Single("First line 7 Second line").Values);

    [Fact]
    public void Wrong_variant_for_the_sign_is_rejected() =>
        Assert.Empty(Parser.Parse("-10% more Critical Strike Chance"));

    [Fact]
    public void Unknown_text_reads_nothing() =>
        Assert.Empty(Parser.Parse("20% more fun"));
}
