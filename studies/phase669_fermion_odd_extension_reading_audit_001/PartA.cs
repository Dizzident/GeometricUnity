using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace P669;

/// <summary>Part A: the document test. Draft fragments are NOT stored in source code: they are read from the
/// delimited table in STUDY.md (pinned here by a SHA-256) and each is checked at its 1-based line of the text mirror.</summary>
public static class PartA
{
    public const string MirrorRelative = "docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt";
    public const string TableBegin = "<!-- quote-table-begin -->";
    public const string TableEnd = "<!-- quote-table-end -->";

    /// <summary>SHA-256 of the table lines of STUDY.md joined by '\n' (UTF-8).</summary>
    public const string TableSha256 = "725805e438d7b3a5d206027cffec4b26fc0a7dcbb00d4946df79d66e2dbf454b";
    public const int TableCount = 92;

    /// <summary>Normalisation applied to BOTH the fragment and the mirror line: NFKC (the mirror mixes two code points
    /// for the capital omega), removal of private-use glyphs (bracket pieces of the PDF extraction), of control and
    /// format characters, collapse of runs of blanks.</summary>
    public static string Norm(string x)
    {
        x = x.Normalize(NormalizationForm.FormKC);
        var sb = new StringBuilder();
        foreach (var ch in x)
        {
            if (ch >= 0xE000 && ch <= 0xF8FF) continue;
            var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat == UnicodeCategory.Control || cat == UnicodeCategory.Format) { if (ch == '\t') sb.Append(' '); continue; }
            sb.Append(ch);
        }
        return string.Join(" ", sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    public sealed record Fragment(int Line, string Role, string Topic, string Text, bool Found);

    public static void Run(Ctx ctx, string repoRoot, string studyDir)
    {
        var mirror = File.ReadAllText(Path.Combine(repoRoot, MirrorRelative), Encoding.UTF8).Split('\n');
        var study = File.ReadAllText(Path.Combine(studyDir, "STUDY.md"), Encoding.UTF8).Split('\n');
        int b = Array.FindIndex(study, l => l.Trim() == TableBegin), e = Array.FindIndex(study, l => l.Trim() == TableEnd);
        var tableLines = new List<string>();
        if (b >= 0 && e > b)
            for (int i = b + 1; i < e; i++)
            {
                var l = study[i].TrimEnd('\r');
                if (l.Trim().Length == 0 || l.StartsWith("```")) continue;
                tableLines.Add(l);
            }
        string sha = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", tableLines)))).ToLowerInvariant();
        var frags = new List<Fragment>();
        var bad = new List<string>();
        foreach (var l in tableLines)
        {
            var parts = l.Split(" | ", 4);
            if (parts.Length != 4 || !parts[0].StartsWith('L') || !int.TryParse(parts[0].AsSpan(1), out int ln)) { bad.Add("unparsable: " + l); continue; }
            bool found = ln >= 1 && ln <= mirror.Length && Norm(mirror[ln - 1]).Contains(Norm(parts[3]), StringComparison.Ordinal) && Norm(parts[3]).Length > 0;
            frags.Add(new Fragment(ln, parts[1].Trim(), parts[2].Trim(), parts[3], found));
            if (!found) bad.Add($"L{ln}: fragment not found on that line");
        }
        bool pinned = sha == TableSha256 && frags.Count == TableCount;
        ctx.Check("a-quote-table-pinned", pinned, $"quote table of STUDY.md: {frags.Count} fragments (expected {TableCount}), sha256 {sha} (expected {TableSha256})");
        ctx.Check("a-every-fragment-at-its-line", frags.Count > 0 && bad.Count == 0,
            $"{frags.Count(f => f.Found)} of {frags.Count} fragments found at their 1-based line of {MirrorRelative} after the stated normalisation" + (bad.Count > 0 ? " | " + string.Join(" | ", bad.Take(8)) : ""));

        bool Has(string role, params int[] lines) => lines.All(ln => frags.Any(f => f.Line == ln && f.Role == role && f.Found));
        bool forOk = Has("FOR", 2002, 2003, 1687, 1688, 1689, 1690, 3158, 3159);
        ctx.Check("a-fragments-for-the-reading", forOk,
            "present and verified: L2002-2003 (the half-integral spin fields give a version of the inhomogeneous group of the kind the draft itself likens to a graded space); L1687-1690 (nubar.zeta can be given meaning directly as an element of N, zetabar.zeta does not initially land there); L3158-3159 (the relevant charges may already be present in the form of the nu and zeta fields)");
        bool againstOk = Has("AGAINST", 3392, 3393, 3537, 2314, 2315, 2504, 2389, 2391, 2221, 2223);
        ctx.Check("a-fragments-against-the-reading", againstOk,
            "present and verified: L3392-3393 (the branching rules of nu lead to one family of Fermions) and L3537 (first generation located in nu): nu is treated as matter, not as a compensator; L2314-2315 with eq. 9.16 (other versions have a non-trivial map in the lower right quadrant: the nu-nu slot is a model choice); L2504 (kappa_2 printed as a zeroth-order map in diagram 10.10); L2389-2391 (the deformation complex lists only the even gauge symmetries T_e H under 'Symmetries'); L2221-2223 (the epsilon-equation is called redundant while the nu-equation is kept)");
        bool silentOk = Has("SILENT", 2873, 2874, 2876, 1556);
        string text = string.Join("\n", mirror);
        int Count(string pat) => CountOccurrences(text, pat);
        var counts = new List<object>();
        var patterns = new[] { "superalgebra", "super-algebra", "graded", "compensat", "kinetic", "pure gauge", "superconnection", "super-connection", "supergroup", "super-group", "Berezin", "Rarita", "κ1", "κ2" };
        foreach (var pat in patterns) counts.Add(new { pattern = pat, occurrences = Count(pat) });
        int cSuper = Count("superalgebra") + Count("super-algebra"), cKin = Count("kinetic");
        ctx.Check("a-silences", silentOk && cSuper == 0 && cKin == 0,
            $"occurrences in the whole mirror (case-insensitive): 'superalgebra' or 'super-algebra' {cSuper}, 'kinetic' {cKin}; L2873-2876 (the theory of sections involving graded spaces is 'not entered into') and L1556 (only epsilon is non-linear: the gauge group acts on nu and zeta linearly, no inhomogeneous shift of nu is printed) present and verified: {silentOk}");
        var k2Lines = new List<int>();
        for (int i = 0; i < mirror.Length; i++) if (mirror[i].Contains("κ2", StringComparison.Ordinal)) k2Lines.Add(i + 1);
        bool k2Ok = k2Lines.SequenceEqual(new[] { 2280, 2504 }) && mirror[2279].Contains("κ21", StringComparison.Ordinal) && Norm(mirror[2503]).Contains("∗κ2 0", StringComparison.Ordinal);
        ctx.Check("a-kappa2-occurrences", k2Ok,
            $"the string kappa-2 occurs on lines [{string.Join(", ", k2Lines)}]: at L2504 as a symbol of its own inside the label '( *kappa_2 0 )' of diagram 10.10 (zeroth-order map nu -> nu-equation); at L2280 only as part of a garbled 'kappa 2 1' in eq. 9.13 (an index/exponent of kappa_1). So kappa_2 is printed once as a coupling of its own. The exploration's count (2 occurrences) is the same; its prose said 'printed once'.");
        ctx.Tables["partAFragments"] = frags.Select(f => new { line = f.Line, role = f.Role, topic = f.Topic, fragment = f.Text, foundAtLine = f.Found }).ToList();
        ctx.Tables["partAOccurrenceCounts"] = counts;
        ctx.Tables["partAKappa2Lines"] = k2Lines;
        ctx.Tables["partATableSha256"] = sha;
    }

    private static int CountOccurrences(string text, string pat)
    {
        int c = 0, idx = 0;
        while ((idx = text.IndexOf(pat, idx, StringComparison.OrdinalIgnoreCase)) >= 0) { c++; idx += pat.Length; }
        return c;
    }
}
