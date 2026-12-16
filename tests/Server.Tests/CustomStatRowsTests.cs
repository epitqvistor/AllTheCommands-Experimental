using DualMod.AllTheCommands.Server.Foulborn;
using Xunit;

namespace AllTheCommands.Server.Tests;

public sealed class CustomStatRowsTests
{
    [Fact]
    public void Reads_appended_rows_and_their_stats()
    {
        const string json = """
            { "schemaVersion": 1, "modId": "all-the-commands", "tables": { "Mods": { "append": [
              { "key": "atc_stat_a", "cloneFromId": "X", "fields": { "Id": "AllTheCommandsStat_a",
                "StatsKey1": 10, "Stat1Min": 1, "Stat1Max": 100,
                "StatsKey2": 11, "Stat2Min": 1, "Stat2Max": 100, "StatsKey3": null } },
              { "key": "atc_stat_flag", "fields": { "Id": "AllTheCommandsStat_flag", "StatsKey1": 0, "Stat1Min": 1, "Stat1Max": 1 } },
              { "key": "no_stats", "fields": { "Id": "Nothing", "StatsKey1": null, "StatsKey2": "$lookup:Stats:x" } },
              { "fields": { "Id": "NoKey", "StatsKey1": 5 } }
            ] } } }
            """;
        var rows = CustomStatRows.Parse(json);
        Assert.Equal(2, rows.Count);
        Assert.Equal("atc_stat_a", rows[0].Key);
        Assert.Equal("AllTheCommandsStat_a", rows[0].Id);
        Assert.Equal([(10, 1, 100), (11, 1, 100)], rows[0].Stats);
        Assert.Equal([(0, 1, 1)], rows[1].Stats);
    }

    [Fact]
    public void Other_tables_or_no_tables_read_nothing()
    {
        Assert.Empty(CustomStatRows.Parse("""{ "tables": { "Words": { "append": [] } } }"""));
        Assert.Empty(CustomStatRows.Parse("{}"));
    }
}
