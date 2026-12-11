// Phase673 - the zeroth-order term that links the two chirality halves of the fermionic operator on the literal
// background in the adopted signature, and the frozen-symbol shells it does or does not produce.
// OUR analysis of one reading of the April 2021 draft on one fixed background. Exact arithmetic only in every verdict
// (integers, rationals, exact determinants by Chinese remaindering under Hadamard bounds, exact polynomial identities,
// Sturm counts); anything modular or floating point is labelled and enters no verdict.
// No measured value, no unit, no comparison with observation; nothing here is a statement about any observed particle.
//
// Optional argument (diagnostics only): a string of part letters among Q A B C D E F G X to run only those parts.
// The recorded outputs are written only by a full run.
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using P665;
using P666;
using P673;

var rep = new Report(); var ctx = new Ctx(rep);
string only = args.FirstOrDefault() ?? ""; bool full = only.Length == 0;
bool Do(string part) => only.Length == 0 || only.Contains(part);
string? studyDir = AppContext.BaseDirectory;
while (studyDir != null && !File.Exists(Path.Combine(studyDir, "Phase673FermionChiralLinkAndFrozenShellAudit.csproj"))) studyDir = Path.GetDirectoryName(studyDir.TrimEnd(Path.DirectorySeparatorChar));
if (studyDir == null) throw new InvalidOperationException("study directory not found from " + AppContext.BaseDirectory);
string repoRoot = Path.GetFullPath(Path.Combine(studyDir, "..", ".."));
string outDir = Path.Combine(studyDir, "output");
const string MirrorRelative = "docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt";
var tables = new Dictionary<string, object>();
Console.WriteLine("phase673: adopted signature (7,7), fibre parameter 1/2, L = n_E = 1; at most 4 worker threads");

// ---- Q: the draft passages, each checked at its 1-based line of the text mirror
if (Do("Q"))
{
    static string Norm(string x)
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
    var mirror = File.ReadAllText(Path.Combine(repoRoot, MirrorRelative), Encoding.UTF8).Split('\n');
    var study = File.ReadAllText(Path.Combine(studyDir, "STUDY.md"), Encoding.UTF8).Split('\n');
    int b = Array.FindIndex(study, l => l.Trim() == "<!-- quote-table-begin -->"), e = Array.FindIndex(study, l => l.Trim() == "<!-- quote-table-end -->");
    var lines = new List<string>();
    if (b >= 0 && e > b) for (int i = b + 1; i < e; i++) { var l = study[i].TrimEnd('\r'); if (l.Trim().Length == 0 || l.StartsWith("```")) continue; lines.Add(l); }
    string sha = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", lines)))).ToLowerInvariant();
    var frags = new List<Dictionary<string, object>>(); var bad = new List<string>();
    foreach (var l in lines)
    {
        var parts = l.Split(" | ", 4);
        if (parts.Length != 4 || !parts[0].StartsWith('L') || !int.TryParse(parts[0].AsSpan(1), out int ln)) { bad.Add("unparsable: " + l); continue; }
        bool found = ln >= 1 && ln <= mirror.Length && Norm(parts[3]).Length > 0 && Norm(mirror[ln - 1]).Contains(Norm(parts[3]), StringComparison.Ordinal);
        frags.Add(new Dictionary<string, object> { ["line"] = ln, ["role"] = parts[1].Trim(), ["topic"] = parts[2].Trim(), ["fragment"] = parts[3], ["foundAtLine"] = found });
        if (!found) bad.Add($"L{ln}: fragment not found on that line");
    }
    const int TableCount = 41;
    rep.Check("Q1-draft-fragments-at-their-lines", frags.Count == TableCount && bad.Count == 0,
        $"{frags.Count(f => (bool)f["foundAtLine"])} of {frags.Count} fragments of the quote table of STUDY.md (expected {TableCount}; sha256 of the table {sha}) found at their 1-based line of {MirrorRelative} after the normalisation of phase669 (NFKC, private-use glyphs and control characters removed, blanks collapsed)" + (bad.Count > 0 ? " | " + string.Join(" | ", bad.Take(6)) : "")
        + ". Passages: L2296-2315 (eq. 9.16 and the remark on other versions), L2331/L2336 (eq. 9.18), L2705-2708 (decoupling into two operators when no sub-field of the connection-type field is pulled away from zero), L3162-3197 (section 12.9: the stylised two-by-two system with the scalar curvature as the zeroth-order link), L3241-3246 (the spinless part of the ad-valued one-form plays the role of the zeroth-order term), L3252-3253, L3365-3372 (summary item). The interview transcript of 2025 is NOT quoted in this study.");
    // the pairing of the labels printed in eq. 9.16
    string dollar = "$";
    var row1 = new[] { "∗}· " + dollar + "++", "∗} · (d0 + " + dollar + "+− )", dollar + "++", "d0 + " + dollar + "+−" };
    var row2 = new[] { "∗} · (d0 + " + dollar + "−+ )", "∗}· " + dollar + "−−", "d0 + " + dollar + "−+", dollar + "−−" };
    string n1 = Norm(mirror[2301]), n2 = Norm(mirror[2302]), n3 = Norm(mirror[2305]), n4 = Norm(mirror[2308]);
    bool rowsOk = n1 == Norm(string.Join(" ", row1) + " ζ+") && n2 == Norm(string.Join(" ", row2) + " ζ−") && n3.EndsWith("0 0 ν+", StringComparison.Ordinal) && n4.StartsWith("0 0 ν−", StringComparison.Ordinal);
    var labels = new[] { "zeta_+", "zeta_-", "nu_+", "nu_-" };
    string Acts(string[] row) => string.Join(" and ", Enumerable.Range(0, 4).Where(i => row[i].Contains("d0")).Select(i => labels[i]));
    string a1 = Acts(row1), a2 = Acts(row2);
    rep.Check("Q2-labels-printed-in-eq-9-16-pair-zeta-and-nu-of-equal-sign", rowsOk && a1 == "zeta_- and nu_-" && a2 == "zeta_+ and nu_+",
        $"machine-read from the text mirror: the normalised lines L2302 and L2303 are exactly the two upper rows of eq. 9.16 with four entries each and the column labels zeta_+, zeta_-, nu_+, nu_- read off the right-hand vector (L2302, L2303, L2306, L2309): {rowsOk}. In row 1 the derivative d_0 stands in the columns of {a1}; in row 2 in the columns of {a2}. So the PRINTED labels pair zeta with nu of the same sign. (The symbol rendered '$' in the mirror is the draft's letter for the connection-type field. The same reading of the rows is recorded in the transcription table of phase669/STUDY.md and in the check against the original PDF in docs/Phases/Implementation/IMPLEMENTATION_P669.md: 'the one-form/zero-form block has (d_0 + connection block) and a bare connection block' in the same order as the one-form/one-form block. Those two files were read by the porting agent, not by this program.)");
    tables["draftFragments"] = frags; tables["draftFragmentTableSha256"] = sha;
}

int linkSignMinus = -1;
if (Do("A") || Do("E")) linkSignMinus = PartsABC.RunA(ctx, tables);
if (Do("B")) PartsABC.RunB(ctx);
if (Do("C")) PartsABC.RunC(ctx, tables);
if (Do("D")) PartD.Run(ctx, tables);
if (Do("E")) PartE.Run(ctx, tables, linkSignMinus);
if (Do("F")) PartE.RunF(ctx, tables);
if (Do("G")) PartE.RunG(ctx, tables, studyDir);
if (Do("X")) Extra.Run(ctx, tables);

Statements.Fill(tables);
var summaryKeys = new[] { "verdict", "limits", "labels", "disagreements", "upgradesFromModularToExact", "stillModularOrFloat", "notDone", "failuresAndRedefinitions", "inputFiles", "method", "plainLinkCofactor", "plainLinkInvarianceTable", "plainLinkDegeneracyTable", "floatOnlyFiniteKappa", "geometryByFibreParameter" };
var summaryTables = tables.Where(kv => summaryKeys.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);

int passed = rep.Checks.Count(c => (bool)c["passed"]), total = rep.Checks.Count;
string status = passed == total
    ? "fermion-chiral-link-and-frozen-shell-audit-complete-link-exists-shell-reading-dependent-ratio-not-promoted"
    : "review-required-check-failures";
if (!full) status = "partial-diagnostic-run-not-recorded";
Dictionary<string, object> Doc(Dictionary<string, object> t) => new()
{
    ["phaseId"] = "phase673-fermion-chiral-link-and-frozen-shell-audit", ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0, ["exactArithmeticOnlyInVerdicts"] = true, ["maxThreads"] = Report.Threads, ["checks"] = rep.Checks, ["tables"] = t,
    ["scope"] = "OUR frozen-coefficient analysis of one reading of the fermionic operator of the April 2021 draft on one fixed homogeneous background (total space of Lorentzian metrics over flat four-space, tautological metric, fibre parameter 1/2, signature (7,7)); pure mathematics of the stated setting on the fourteen-dimensional space; no measured value, no unit, no comparison with observation, nothing validated as a property of any observed particle; the shell ratio of the construction is not promoted",
};
if (full)
{
    Directory.CreateDirectory(outDir);
    var jo = new JsonSerializerOptions { WriteIndented = true };
    File.WriteAllText(Path.Combine(outDir, "fermion_chiral_link_and_frozen_shell_audit.json"), JsonSerializer.Serialize(Doc(tables), jo));
    File.WriteAllText(Path.Combine(outDir, "fermion_chiral_link_and_frozen_shell_audit_summary.json"), JsonSerializer.Serialize(Doc(summaryTables), jo));
}
if (!full && Environment.GetEnvironmentVariable("P673_DUMP") is { Length: > 0 } dump) File.WriteAllText(dump, JsonSerializer.Serialize(tables, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{total}");
Console.WriteLine($"elapsed: {rep.Clock.Elapsed.TotalSeconds:F1}s; peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / (1024 * 1024)} MiB; worker threads at most {Report.Threads}");
return 0;
