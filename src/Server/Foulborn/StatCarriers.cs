using DualMod.AllTheCommands.Shared;

namespace DualMod.AllTheCommands.Server.Foulborn;

/// <summary>
/// Free mode's last try for a typed line no modifier words alone: the line is read into stats (<see cref="ModTextParser"/>,
/// from the game's stat descriptions), and any modifier that has those stats can carry it, its other stats at 0, which
/// the item does not show. So a stat the game only rolls together with others ("+# to Armour" on a hybrid row) can be
/// added on its own. A stat no Mods.dat row has at all is still out of reach: that would need a new row, on the client too.
/// </summary>
public sealed class StatCarriers
{
    readonly ModTextParser _parser;
    readonly Dictionary<string, List<FbModInfo>> _byStat = new(StringComparer.Ordinal);

    /// <param name="usable">Whether a modifier may carry other stats: false for one that does more than its stats (grants a
    /// skill, a buff, a monster on death), which would come along at any value.</param>
    public StatCarriers(IEnumerable<StatDescription> descriptions, IEnumerable<FbModInfo> mods, Func<FbModInfo, bool> usable)
    {
        _parser = new ModTextParser(descriptions);
        foreach (var mod in mods)
        {
            if (mod.Stats.Count == 0 || mod.Stats.Any(s => FoulbornProtocol.IsScalingStat(s.Stat)) || !usable(mod)) continue;
            foreach (string stat in mod.Stats.Select(s => s.Stat).Distinct(StringComparer.Ordinal))
            {
                if (!_byStat.TryGetValue(stat, out var list)) _byStat[stat] = list = [];
                list.Add(mod);
            }
        }
    }

    /// <summary>Each modifier that can carry the line, with a value per stat, best first: fewest other stats, then the
    /// item affixes and implicits before the rest.</summary>
    public IEnumerable<(FbModInfo Mod, int[] Values)> For(string line)
    {
        foreach (var reading in _parser.Parse(line))
        {
            var wanted = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < reading.Stats.Count; i++) wanted[reading.Stats[i]] = reading.Values[i];
            var required = wanted.Where(w => w.Value != 0).Select(w => w.Key).ToList();
            if (required.Count == 0 || required.Any(s => !_byStat.ContainsKey(s))) continue;
            var carriers = _byStat[required.MinBy(s => _byStat[s].Count)!]
                .Where(m => required.All(s => m.Stats.Any(x => x.Stat == s)))
                .OrderBy(m => m.Stats.Count(s => !wanted.ContainsKey(s.Stat)))
                .ThenBy(m => m.Id.Contains("Royale", StringComparison.Ordinal) ? 4 : m.Generation switch { 1 or 2 => 0, 3 => 1, 5 => 2, _ => 3 })
                .ThenBy(m => m.Id, StringComparer.Ordinal);
            foreach (var mod in carriers)
                yield return (mod, [.. mod.Stats.Select(s => wanted.GetValueOrDefault(s.Stat))]);
        }
    }
}
