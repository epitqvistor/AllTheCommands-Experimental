"""Writes client/patches/all-the-commands.datpatch.json: one Mods row for each stat description no stock Mods row has
all the stats of, so the Item Creator's free mode can put any stat the game can word on an item.

    py tools/gen_custom_stat_rows.py [--localexile D:\\Games\\LocalExile\\LocalExile-Dev]

Reads the install's data/client.db (Stats, Mods, stat_descriptions). Each row carries the description's stats (all of
them: "Adds # to # Fire Damage" needs both), referenced by Stats row index, with a 1-100 range (1-1 for a flag), no
spawn weights (nothing rolls it), Domain 1 (items), GenerationType 3 (unique). The merger appends the rows to
Mods.datc64; the server half registers the same rows (CustomStatRowsGatewayHost.cs). Run it again after a client update.

Stats are row indices, not $lookup:Stats:<Id>: Waypoint before 0.25.0 rejects $lookup, and a failed merge drops the
dat rows of every installed mod. The indices are only right for the client this ran against (mod.json supportedBuilds).

Saved items name their mods by HASH16, so every row has an explicit one that never changes: a row keeps the value it
has in the patch already, or else the one the merger gave it in the install (content-row-map.json); a new row takes a
free value. No value is one a stock row or another installed mod's row has, and the patch depends on nothing, so it
merges first: other mods' rows keep the hashes they get without it (a mod's row added later could still land on one of
these values and move by one; reinstalling that mod's items is the fix). A stock row taking one of these values in a
client update would fail the merge: run this again then.
"""
import argparse
import hashlib
import json
import re
import sqlite3
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent
OUT = REPO / 'client' / 'patches' / 'all-the-commands.datpatch.json'
CLONE = 'LocalNoAttributeRequirementsUnique__1'   # a plain one-stat unique row, as Foreknowledge clones
MAX_STATS = 8
FLAG = 4                                          # Stats.Semantics


def scaling(stat):
    # FoulbornProtocol.IsScalingStat: free mode refuses these, so no row is made for them.
    return (stat in ('local_item_quality_+', 'local_implicit_modifier_magnitudes_doubled',
                     'local_implicit_modifier_magnitudes_tripled')
            or stat.endswith('_stat_magnitude_+%')
            or (stat.startswith('heist_enchantment_') and stat.endswith('_mod_effect_+%'))
            or ('_per_' in stat and stat.endswith('%_quality')))


def taken_hashes(root):
    """HASH16 of every Mods row other installed mods appended, and the ones these rows got, from content-row-map.json."""
    path = root / 'Client' / 'Mods' / '.merged-cache' / 'content-row-map.json'
    try:
        entries = json.loads(path.read_text(encoding='utf-8-sig'))['tables']['Mods']['entries']
    except (OSError, ValueError, KeyError):
        print(f'warning: no Mods rows in {path}: other mods\' hashes are not avoided')
        return set(), {}
    others, ours = set(), {}
    for key, entry in entries.items():
        if entry.get('hash16'):
            if entry.get('modId') == 'all-the-commands':
                ours[key] = entry['hash16']
            else:
                others.add(entry['hash16'])
    return others, ours


def kept_hashes():
    try:
        rows = json.loads(OUT.read_text(encoding='utf-8'))['tables']['Mods']['append']
    except (OSError, ValueError, KeyError):
        return {}
    return {r['key']: r['fields']['HASH16'] for r in rows if r.get('fields', {}).get('HASH16')}


def free_hash(key, used):
    h = int.from_bytes(hashlib.sha256(key.encode()).digest()[:2], 'little')
    while h == 0 or h in used:
        h = (h + 1) & 0xFFFF
    return h


def descriptions(db):
    for (block,) in db.execute('select block from stat_descriptions'):
        lines = block.replace('\r', '').split('\n')
        for i, line in enumerate(lines):
            if line.strip() != 'description' or i + 1 >= len(lines):
                continue
            head = lines[i + 1].split()
            if len(head) >= 2 and head[0].isdigit():
                yield tuple(head[1:1 + int(head[0])])


def name_of(stats, used):
    base = 'AllTheCommandsStat_' + re.sub(r'[^A-Za-z0-9]+', '_', stats[0].replace('+%', '_pct').replace('%', '_pct')
                                          .replace('+', '_plus')).strip('_')
    name, n = base, 2
    while name.lower() in used:
        name, n = f'{base}_{n}', n + 1
    used.add(name.lower())
    return name


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--localexile', default=r'D:\Games\LocalExile\LocalExile-Dev')
    args = parser.parse_args()
    db = sqlite3.connect(f"file:{Path(args.localexile) / 'data' / 'client.db'}?mode=ro", uri=True)

    stat_by_row, row_of, semantics = {}, {}, {}
    for row, stat_id, sem in db.execute('select _row, Id, Semantics from Stats'):
        stat_by_row[row] = stat_id
        row_of[stat_id] = row
        semantics[stat_id] = sem
    stock_hashes = {h for (h,) in db.execute('select HASH16 from Mods')}
    other_hashes, installed = taken_hashes(Path(args.localexile))
    kept = {**installed, **kept_hashes()}
    keys = ', '.join(f'StatsKey{i}' for i in range(1, 9))
    carried = {}
    for row in db.execute(f'select {keys} from Mods'):
        stats = frozenset(stat_by_row[k] for k in row if k is not None and k in stat_by_row)
        for stat in stats:
            carried.setdefault(stat, []).append(stats)

    rows, seen, used = [], set(), set()
    for description in descriptions(db):
        if description in seen:
            continue
        seen.add(description)
        if len(description) > MAX_STATS or any(s not in semantics or scaling(s) for s in description):
            continue
        if any(all(s in have for s in description) for have in carried.get(description[0], [])):
            continue
        name = name_of(description, used)
        fields = {'Id': name, 'HASH16': None, 'Name': '', 'Level': 1, 'Domain': 1, 'GenerationType': 3}
        for i in range(MAX_STATS):
            if i < len(description):
                flag = semantics[description[i]] == FLAG
                fields[f'StatsKey{i + 1}'] = row_of[description[i]]
                fields[f'Stat{i + 1}Min'] = 1
                fields[f'Stat{i + 1}Max'] = 1 if flag else 100
            else:
                fields[f'StatsKey{i + 1}'] = None
        fields.update({'Families': [], 'TagsKeys': [], 'ImplicitTagsKeys': [], 'GrantedEffectsPerLevelKeys': [],
                       'SpawnWeight_TagsKeys': [], 'SpawnWeight_Values': [], 'GenerationWeight_TagsKeys': [],
                       'GenerationWeight_Values': [], 'CraftingItemClassRestrictions': []})
        rows.append({'key': 'atc_stat_' + name[len('AllTheCommandsStat_'):].lower(), 'cloneFromId': CLONE, 'fields': fields})

    used, moved = stock_hashes | other_hashes, []
    for row in rows:
        h = kept.get(row['key'])
        if h and h not in used:
            row['fields']['HASH16'] = h
            used.add(h)
    for row in rows:
        if row['fields']['HASH16'] is None:
            if row['key'] in kept:
                moved.append(row['key'])
            row['fields']['HASH16'] = free_hash(row['key'], used)
            used.add(row['fields']['HASH16'])
    if moved:
        print(f'warning: {len(moved)} rows lost their HASH16 to a stock or other mod row (items with them change): {moved[:5]}')

    # One row per line, so a regeneration diffs row by row.
    OUT.parent.mkdir(parents=True, exist_ok=True)
    head = {'schemaVersion': 1, 'modId': 'all-the-commands', 'depends': []}
    lines = [json.dumps(r, separators=(',', ':')) for r in rows]
    text = json.dumps(head)[:-1] + ', "tables": {"Mods": {"append": [\n' + ',\n'.join(lines) + '\n]}}}\n'
    OUT.write_text(text, encoding='utf-8', newline='\n')
    print(f'{len(rows)} rows ({sum(1 for r in rows if r["fields"]["StatsKey2"] is not None)} with several stats, '
          f'{len(rows) - sum(1 for r in rows if r["key"] in kept) } new hashes) -> {OUT}')


if __name__ == '__main__':
    main()
