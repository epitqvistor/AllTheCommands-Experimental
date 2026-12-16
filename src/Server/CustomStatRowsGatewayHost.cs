#nullable enable
// The Mods rows this mod appends to the client's Mods.datc64 (client/patches/all-the-commands.datpatch.json, from
// tools/gen_custom_stat_rows.py), registered on the server too, so an item can carry them: one row per stat description
// no stock row has all the stats of. Compiled by LocalExile's ModHost against the live Gateway, like
// AllTheCommandsLocalExileEntry.cs; the datpatch is read by CustomStatRows.cs.
//
// Gateway APIs used (all public):
// - ServerConfig.ClientFolder: the installed client half's datpatch, Client/Mods/all-the-commands/files/patches;
// - ContentRowMap.Load / Find: the row index and HASH16 LECE's merger gave each appended row. A row the map lacks (the
//   client half not installed, or LECE off) is not registered: the client could not show it;
// - ClientTables "Stats" (IsLocal, IsScalable): each stat's kind, as ExcitingItems reads them; a stat's key is its row
//   index + 1, as Program.Stats.Key gives it;
// - ModCatalog.RegisterOverlay: the row, for every league's catalog (removed when this mod unloads).

using System;
using System.Collections.Generic;
using System.IO;
using DualMod.AllTheCommands.Server.Foulborn;
using GameServer.Core;

public static class CustomStatRowsGatewayHost
{
    public static IDisposable Register(string owner, Action<string> log)
    {
        var registered = new List<IDisposable>();
        try
        {
            string path = Path.Combine(ServerConfig.ClientFolder, "Mods", owner, "files", "patches", CustomStatRows.FileName);
            if (!File.Exists(path))
            {
                log($"[all-the-commands] no custom stat rows ({path} is missing: is the client half installed?)");
                return new Undo(registered);
            }
            var rows = CustomStatRows.Parse(File.ReadAllText(path));
            if (ContentRowMap.Load() is not { } map)
            {
                log("[all-the-commands] no custom stat rows: the client's content-row-map.json is missing (is LECE on?)");
                return new Undo(registered);
            }
            var statsTable = ClientTables.TableOrEmpty("Stats");
            int unmapped = 0, unknown = 0;
            foreach (var row in rows)
            {
                if (map.Find("Mods", row.Key) is not { Hash16: ushort hash and not 0 } entry) { unmapped++; continue; }
                var stats = new List<ModCatalog.ModStat>();
                foreach (var (index, min, max) in row.Stats)
                {
                    if (index >= statsTable.Count) break;
                    bool local = statsTable[index].Bool("IsLocal");
                    bool scalable = statsTable[index].BoolOrNull("IsScalable") ?? true;
                    stats.Add(new ModCatalog.ModStat((uint)index + 1, min, max, local) { Scalable = scalable });
                }
                if (stats.Count != row.Stats.Count) { unknown++; continue; }
                registered.Add(ModCatalog.RegisterOverlay(owner,
                    new ModCatalog.Mod(entry.RowIndex, row.Id, hash, "", Domain: 1, GenerationType: 3, Level: 1, Stats: stats)));
            }
            log($"[all-the-commands] registered {registered.Count} custom stat rows" +
                (unmapped > 0 ? $"; {unmapped} not in content-row-map.json (restart the game to merge them)" : "") +
                (unknown > 0 ? $"; {unknown} with a stat this server lacks" : ""));
        }
        catch (Exception ex)
        {
            log($"[all-the-commands] custom stat rows failed: {ex.Message}");
        }
        return new Undo(registered);
    }

    sealed class Undo(List<IDisposable> all) : IDisposable
    {
        public void Dispose()
        {
            foreach (var d in all) d.Dispose();
            all.Clear();
        }
    }
}
