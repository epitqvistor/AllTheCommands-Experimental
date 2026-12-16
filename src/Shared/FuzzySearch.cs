namespace DualMod.AllTheCommands.Shared;

/// <summary>
/// A search that works like fzf's: each space-separated term is a fuzzy match (its letters in order, with gaps allowed),
/// and every term must match. A match scores higher when its letters are together and start words, so the best
/// matches can be listed first. Terms take fzf's extended syntax:
/// <list type="bullet">
/// <item><c>'word</c>: the exact text, not fuzzy</item>
/// <item><c>^word</c>: at the start; <c>word$</c>: at the end; <c>^word$</c>: the whole text</item>
/// <item><c>!word</c>: must not contain the word (also <c>!^word</c>, <c>!word$</c>)</item>
/// <item><c>a | b</c>: either term</item>
/// <item><c>life\ on\ block</c>: a space inside a term (as in fzf, escaped with a backslash)</item>
/// </list>
/// Smart case, as in fzf: a term with a capital letter matches case-sensitively, otherwise case is ignored.
/// </summary>
public sealed class FuzzySearch
{
    // fzf's scores (src/algo/algo.go).
    private const int ScoreMatch = 16, ScoreGapStart = -3, ScoreGapExtension = -1;
    private const int BonusBoundary = ScoreMatch / 2, BonusNonWord = ScoreMatch / 2;
    private const int BonusCamel123 = BonusBoundary + ScoreGapExtension;
    private const int BonusConsecutive = -(ScoreGapStart + ScoreGapExtension);
    private const int BonusFirstCharMultiplier = 2;
    private const int BonusBoundaryWhite = BonusBoundary + 2, BonusBoundaryDelimiter = BonusBoundary + 1;

    private enum Kind { Fuzzy, Exact, Prefix, Suffix, Equal }

    private sealed record Term(string Text, Kind Kind, bool Inverse, bool CaseSensitive);

    // Each group must match; a group matches when any of its terms does (terms joined by "|").
    private readonly List<List<Term>> _groups = [];

    private FuzzySearch() { }

    /// <summary>No terms: everything matches, with score 0.</summary>
    public bool IsEmpty => _groups.Count == 0;

    public static FuzzySearch Parse(string? query)
    {
        var search = new FuzzySearch();
        bool join = false;
        foreach (string raw in (query ?? string.Empty).Replace("\\ ", "\u0001", StringComparison.Ordinal)
                     .Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string token = raw.Replace('\u0001', ' ');
            if (token == "|")
            {
                join = search._groups.Count > 0;
                continue;
            }
            if (ParseTerm(token) is not { } term) continue;
            if (join) search._groups[^1].Add(term);
            else search._groups.Add([term]);
            join = false;
        }
        return search;
    }

    private static Term? ParseTerm(string token)
    {
        string text = token;
        bool inverse = false;
        Kind kind = Kind.Fuzzy;
        if (text.StartsWith('!'))
        {
            inverse = true;
            text = text[1..];
            kind = Kind.Exact; // fzf: an inverse term is exact
        }
        if (text.StartsWith('\''))
        {
            kind = Kind.Exact;
            text = text[1..];
        }
        else if (text.StartsWith('^'))
        {
            kind = Kind.Prefix;
            text = text[1..];
        }
        if (text.Length > 1 && text.EndsWith('$') && !text.EndsWith("\\$", StringComparison.Ordinal))
        {
            kind = kind == Kind.Prefix ? Kind.Equal : Kind.Suffix;
            text = text[..^1];
        }
        if (text.Length == 0) return null;
        return new Term(text, kind, inverse, text.Any(char.IsUpper));
    }

    /// <summary>The match's score over <paramref name="fields"/> (each term scored on the field it fits best), or null
    /// when the query does not match. Higher is better.</summary>
    public int? Score(params string?[] fields) => Score((IReadOnlyList<string?>)fields);

    /// <inheritdoc cref="Score(string?[])"/>
    public int? Score(IReadOnlyList<string?> fields)
    {
        int total = 0;
        foreach (List<Term> group in _groups)
        {
            int? best = null;
            foreach (Term term in group)
            {
                int? score = TermScore(term, fields);
                if (score is int s && (best is null || s > best)) best = s;
            }
            if (best is not int found) return null;
            total += found;
        }
        return total;
    }

    /// <summary>Whether the query matches any of <paramref name="fields"/>.</summary>
    public bool Matches(params string?[] fields) => Score(fields) is not null;

    private static int? TermScore(Term term, IReadOnlyList<string?> fields)
    {
        int? best = null;
        foreach (string? field in fields)
        {
            if (string.IsNullOrEmpty(field)) continue;
            int? score = Match(term, field);
            if (term.Inverse)
            {
                if (score is not null) return null; // any field with the word fails the term
                continue;
            }
            if (score is int s && (best is null || s > best)) best = s;
        }
        return term.Inverse ? 0 : best;
    }

    private static int? Match(Term term, string text)
    {
        StringComparison comparison = term.CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        string pattern = term.Text;
        switch (term.Kind)
        {
            case Kind.Fuzzy:
                return Fuzzy(pattern, text, term.CaseSensitive);
            case Kind.Prefix:
                return text.StartsWith(pattern, comparison) ? Window(pattern, text, 0, pattern.Length - 1, term.CaseSensitive) : null;
            case Kind.Suffix:
                return text.EndsWith(pattern, comparison)
                    ? Window(pattern, text, text.Length - pattern.Length, text.Length - 1, term.CaseSensitive) : null;
            case Kind.Equal:
                return text.Equals(pattern, comparison) ? Window(pattern, text, 0, text.Length - 1, term.CaseSensitive) : null;
            default:
            {
                // The best-scoring occurrence, as fzf's exact match does.
                int? best = null;
                for (int at = text.IndexOf(pattern, comparison); at >= 0; at = text.IndexOf(pattern, at + 1, comparison))
                {
                    int score = Window(pattern, text, at, at + pattern.Length - 1, term.CaseSensitive);
                    if (best is null || score > best) best = score;
                    if (at + 1 >= text.Length) break;
                }
                return best;
            }
        }
    }

    /// <summary>fzf's FuzzyMatchV1: the first place the letters fit in order, narrowed from its end back to the shortest
    /// window, then scored.</summary>
    private static int? Fuzzy(string pattern, string text, bool caseSensitive)
    {
        int p = 0, end = -1;
        for (int i = 0; i < text.Length; i++)
        {
            if (!Same(text[i], pattern[p], caseSensitive)) continue;
            if (++p == pattern.Length) { end = i; break; }
        }
        if (end < 0) return null;
        p = pattern.Length - 1;
        int start = end;
        for (int i = end; i >= 0; i--)
        {
            if (!Same(text[i], pattern[p], caseSensitive)) continue;
            if (--p < 0) { start = i; break; }
        }
        return Window(pattern, text, start, end, caseSensitive);
    }

    /// <summary>fzf's calculateScore over text[start..end].</summary>
    private static int Window(string pattern, string text, int start, int end, bool caseSensitive)
    {
        int p = 0, score = 0, consecutive = 0, firstBonus = 0;
        bool inGap = false;
        CharClass previous = start > 0 ? Class(text[start - 1]) : CharClass.White;
        for (int i = start; i <= end; i++)
        {
            CharClass current = Class(text[i]);
            if (p < pattern.Length && Same(text[i], pattern[p], caseSensitive))
            {
                score += ScoreMatch;
                int bonus = Bonus(previous, current);
                if (consecutive == 0) firstBonus = bonus;
                else
                {
                    // A boundary in the middle of a run starts a new chunk.
                    if (bonus >= BonusBoundary && bonus > firstBonus) firstBonus = bonus;
                    bonus = Math.Max(Math.Max(bonus, firstBonus), BonusConsecutive);
                }
                score += p == 0 ? bonus * BonusFirstCharMultiplier : bonus;
                inGap = false;
                consecutive++;
                p++;
            }
            else
            {
                score += inGap ? ScoreGapExtension : ScoreGapStart;
                inGap = true;
                consecutive = 0;
                firstBonus = 0;
            }
            previous = current;
        }
        return score;
    }

    private static bool Same(char a, char b, bool caseSensitive) =>
        a == b || (!caseSensitive && char.ToLowerInvariant(a) == char.ToLowerInvariant(b));

    private enum CharClass { White, NonWord, Delimiter, Lower, Upper, Letter, Number }

    private static CharClass Class(char c) => c switch
    {
        _ when char.IsWhiteSpace(c) => CharClass.White,
        '/' or ',' or ':' or ';' or '|' => CharClass.Delimiter,
        >= 'a' and <= 'z' => CharClass.Lower,
        >= 'A' and <= 'Z' => CharClass.Upper,
        >= '0' and <= '9' => CharClass.Number,
        _ when char.IsLower(c) => CharClass.Lower,
        _ when char.IsUpper(c) => CharClass.Upper,
        _ when char.IsLetter(c) => CharClass.Letter,
        _ when char.IsDigit(c) => CharClass.Number,
        _ => CharClass.NonWord,
    };

    private static bool IsWord(CharClass c) => c >= CharClass.Lower;

    private static int Bonus(CharClass previous, CharClass current)
    {
        if (IsWord(current))
        {
            switch (previous)
            {
                case CharClass.White: return BonusBoundaryWhite;
                case CharClass.Delimiter: return BonusBoundaryDelimiter;
                case CharClass.NonWord: return BonusBoundary;
            }
        }
        if ((previous == CharClass.Lower && current == CharClass.Upper)
            || (previous != CharClass.Number && current == CharClass.Number))
            return BonusCamel123; // camelCase and letter-to-number
        return current switch
        {
            CharClass.NonWord or CharClass.Delimiter => BonusNonWord,
            CharClass.White => BonusBoundaryWhite,
            _ => 0,
        };
    }

    /// <summary>The items <paramref name="search"/> matches, best first (equal scores keep their order); all of them,
    /// in order, for an empty query.</summary>
    public static List<T> Filter<T>(IEnumerable<T> items, string? query, Func<T, IReadOnlyList<string?>> fields)
    {
        FuzzySearch search = Parse(query);
        if (search.IsEmpty) return [.. items];
        return [.. items
            .Select(item => (Item: item, Score: search.Score(fields(item))))
            .Where(x => x.Score is not null)
            .OrderByDescending(x => x.Score)
            .Select(x => x.Item)];
    }
}
