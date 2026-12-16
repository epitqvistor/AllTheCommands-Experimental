using System.Text.Json;

namespace DualMod.AllTheCommands.Server.Foulborn;

/// <summary>
/// The Mods rows this mod appends to the client's Mods.datc64 (client/patches/all-the-commands.datpatch.json, written by
/// tools/gen_custom_stat_rows.py): one per stat description no stock row has all the stats of. The server registers the
/// same rows (CustomStatRowsGatewayHost.cs) at the HASH16 each row sets, so free mode's typed modifiers reach every stat
/// the game can word.
/// </summary>
public static class CustomStatRows
{
    public const string FileName = "all-the-commands.datpatch.json";

    public sealed record Row(string Key, string Id, IReadOnlyList<(int StatRow, int Min, int Max)> Stats);

    /// <summary>The appended Mods rows of a datpatch; a row without an Id or a stat (a Stats row index) is skipped.</summary>
    public static IReadOnlyList<Row> Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("tables", out var tables) || !tables.TryGetProperty("Mods", out var mods)
            || !mods.TryGetProperty("append", out var append) || append.ValueKind != JsonValueKind.Array)
            return [];
        var rows = new List<Row>();
        foreach (var entry in append.EnumerateArray())
        {
            if (!entry.TryGetProperty("key", out var key) || key.GetString() is not { Length: > 0 } keyText
                || !entry.TryGetProperty("fields", out var fields)
                || !fields.TryGetProperty("Id", out var id) || id.GetString() is not { Length: > 0 } idText)
                continue;
            var stats = new List<(int, int, int)>();
            for (int i = 1; i <= 8; i++)
            {
                if (!fields.TryGetProperty($"StatsKey{i}", out var stat) || stat.ValueKind != JsonValueKind.Number
                    || !stat.TryGetInt32(out int statRow) || statRow < 0)
                    continue;
                int min = fields.TryGetProperty($"Stat{i}Min", out var a) && a.TryGetInt32(out int x) ? x : 0;
                int max = fields.TryGetProperty($"Stat{i}Max", out var b) && b.TryGetInt32(out int y) ? y : min;
                stats.Add((statRow, min, max));
            }
            if (stats.Count > 0) rows.Add(new Row(keyText, idText, stats));
        }
        return rows;
    }
}
