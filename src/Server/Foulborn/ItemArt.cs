namespace DualMod.AllTheCommands.Server.Foulborn;

/// <summary>
/// The inventory art (an ItemVisualIdentity DDSFile, e.g. <c>Art/2DItems/.../Name.dds</c>) of bases and uniques, from
/// the client tables the Gateway reads: BaseItemTypes.ItemVisualIdentity for a base, UniqueStashLayout (a unique's name
/// in Words and its ItemVisualIdentity) for a unique, or the identity the game data gives it. Null where the tables give none.
/// </summary>
public sealed class ItemArt
{
    private readonly Dictionary<string, string> _bases = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _identities = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _uniques = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="ddsFiles">ItemVisualIdentity rows' DDSFile, by row.</param>
    /// <param name="bases">BaseItemTypes rows: Id and ItemVisualIdentity row.</param>
    /// <param name="uniques">UniqueStashLayout rows: the unique's name and ItemVisualIdentity row. A later row of a name
    /// already there is left out, so the names a word has had (Words.Text2) go last.</param>
    /// <param name="identities">ItemVisualIdentity rows' Id, by row.</param>
    public ItemArt(IReadOnlyList<string?> ddsFiles, IEnumerable<(string Id, int? Visual)> bases, IEnumerable<(string? Name, int? Visual)> uniques,
        IReadOnlyList<string?>? identities = null)
    {
        string? Dds(int? row) => row is int r && r >= 0 && r < ddsFiles.Count && ddsFiles[r] is { Length: > 0 } path ? path : null;
        foreach (var (id, visual) in bases)
            if (Dds(visual) is { } path) _bases.TryAdd(id, path);
        foreach (var (name, visual) in uniques)
            if (name is { Length: > 0 } && Dds(visual) is { } path) _uniques.TryAdd(name, path);
        for (int i = 0; i < (identities?.Count ?? 0); i++)
            if (identities![i] is { Length: > 0 } id && Dds(i) is { } path) _identities.TryAdd(id, path);
    }

    public static ItemArt Empty { get; } = new([], [], []);

    public string? ForBase(string baseId) => _bases.GetValueOrDefault(baseId);

    /// <summary>A unique's own art (by its identity when it has one, a variant "Name (Variant)" by its name), else its base's.</summary>
    public string? ForUnique(string name, string baseId, string? identity = null)
    {
        if (identity is not null && _identities.GetValueOrDefault(identity) is { } own) return own;
        int variant = name.IndexOf(" (", StringComparison.Ordinal);
        string plain = variant > 0 && name.EndsWith(')') ? name[..variant] : name;
        return _uniques.GetValueOrDefault(name) ?? _uniques.GetValueOrDefault(plain) ?? ForBase(baseId);
    }
}
