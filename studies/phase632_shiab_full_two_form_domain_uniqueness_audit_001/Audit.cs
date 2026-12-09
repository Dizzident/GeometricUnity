using System.Numerics;

namespace Phase632;

/// <summary>One operator whose full-domain rank table is computed: a family member or a raw combination of base operators.</summary>
public sealed class SweepItem
{
    public string Id = "", Kind = "reading", Brackets = "", Note = "";
    public long A, B, A2, B2, C, D;
    public long[] Lambda = new long[Ops.NOps];
    public bool TiedParameters => A == A2 && B == B2;
}

public static class Audit
{
    private static readonly (string Id, long A, long B, long C, long D, string Note)[] Points =
    [
        ("first-canonical", 1, 0, 0, 0, "first term only, canonical Phi1 = G"),
        ("first-companion", 0, 1, 0, 0, "first term only, companion Phi1 = Omega G"),
        ("first-chiral-plus", 1, 1, 0, 0, "first term only, Phi1 = (1+Omega)G"),
        ("first-chiral-minus", 1, -1, 0, 0, "first term only, Phi1 = (1-Omega)G"),
        ("first-generic", 2, 1, 0, 0, "first term only, invertible P = 2+Omega"),
        ("canonical-c1", 1, 0, 1, 0, "canonical Phi1 = G, Phi2 = Gamma2 (Phase591 canonical subfamily)"),
        ("canonical-d1", 1, 0, 0, 1, "canonical Phi1, companion Phi2 = i Omega Gamma2"),
        ("canonical-q23", 1, 0, 2, 3, "canonical Phi1, generic Phi2"),
        ("generic-21-23", 2, 1, 2, 3, "invertible P = 2+Omega, generic Phi2 (same Phi2 as canonical-q23)"),
        ("generic-21-35", 2, 1, 3, 5, "generic"),
        ("generic-3m2-14", 3, -2, 1, 4, "generic"),
        ("match-1m1-21", 1, -1, 2, 1, "Phase592 row 1: Einstein-matching chiral member in tied CCA (d=+1, b=-a)"),
        ("match-11-m3m1", 1, 1, -3, -1, "Phase592 row 2: Einstein-matching chiral member in tied CCA (d=-1, b=+a)"),
        ("inv-21-m21", 2, 1, -2, 1, "Phase592 row 4: invertible, does not match"),
        ("null-wrong-d", 1, 1, 0, 1, "Phase592 row 5: chiral with the wrong d"),
        ("match-1m1-01", 1, -1, 0, 1, "Einstein-matching chiral member with c = 0"),
        ("companion-c1", 0, 1, 1, 0, "Phi1 = Omega G, Phi2 = Gamma2"),
        ("companion-d1", 0, 1, 0, 1, "Phi1 = Omega G, Phi2 = i Omega Gamma2"),
        ("canonical-11", 1, 0, 1, 1, "canonical Phi1, Phi2 = (1 + i Omega) Gamma2"),
        ("canonical-1m1", 1, 0, 1, -1, "canonical Phi1, Phi2 = (1 - i Omega) Gamma2"),
    ];

    public static long[] ReadingLambda(int x1, int x2, int x3, long a, long b, long a2, long b2, long c, long d)
        => new Member { X1 = x1, X2 = x2, X3 = x3, A = a, B = b, A2 = a2, B2 = b2, C = c, D = d }.Lambda();

    public static List<SweepItem> Phi3Solutions()
    {
        static long[] L(params (int Op, long V)[] e) { var l = new long[Ops.NOps]; foreach (var (op, v) in e) l[op] = v; return l; }
        return
        [
            new SweepItem { Id = "E3A", Kind = "span", Note = "first[G,C] - second[G,C;Gamma2,C] + second[G,A;Gamma2,A]", Lambda = L((Ops.OpFirst(0, 0), 1), (Ops.OpSecond(0, 0, 0, 0), -1), (Ops.OpSecond(0, 1, 0, 1), 1)) },
            new SweepItem { Id = "E3C", Kind = "span", Note = "-first[G,A] + second[G,C;Gamma2,A] + second[G,A;Gamma2,C]", Lambda = L((Ops.OpFirst(0, 1), -1), (Ops.OpSecond(0, 0, 0, 1), 1), (Ops.OpSecond(0, 1, 0, 0), 1)) },
            new SweepItem { Id = "OmegaE3A", Kind = "span", Note = "first[OmegaG,C] - second[OmegaG,C;Gamma2,C] + second[OmegaG,A;Gamma2,A]", Lambda = L((Ops.OpFirst(1, 0), 1), (Ops.OpSecond(1, 0, 0, 0), -1), (Ops.OpSecond(1, 1, 0, 1), 1)) },
            new SweepItem { Id = "OmegaE3C", Kind = "span", Note = "-first[OmegaG,A] + second[OmegaG,C;Gamma2,A] + second[OmegaG,A;Gamma2,C]", Lambda = L((Ops.OpFirst(1, 1), -1), (Ops.OpSecond(1, 0, 0, 1), 1), (Ops.OpSecond(1, 1, 0, 0), 1)) },
        ];
    }

    public static List<SweepItem> Items()
    {
        var list = new List<SweepItem>();
        for (int x1 = 0; x1 < 2; x1++) for (int x2 = 0; x2 < 2; x2++) for (int x3 = 0; x3 < 2; x3++)
        {
            string br = string.Concat(new[] { x1, x2, x3 }.Select(x => x == 0 ? 'C' : 'A'));
            foreach (var (id, a, b, c, d, note) in Points)
                list.Add(new SweepItem { Id = $"{br}:{id}", Brackets = br, A = a, B = b, A2 = a, B2 = b, C = c, D = d, Note = note, Lambda = ReadingLambda(x1, x2, x3, a, b, a, b, c, d) });
        }
        list.Add(new SweepItem { Id = "CCA:untied-parameters-einstein-invertible", Brackets = "CCA", A = 1, B = 0, A2 = 0, B2 = -1, C = 0, D = 1, Note = "untied Phi1 occurrences: first G, outer -Omega G, inner i Omega Gamma2; matches Einstein on Riemann with invertible first Phi1", Lambda = ReadingLambda(0, 0, 1, 1, 0, 0, -1, 0, 1) });
        var e3 = Phi3Solutions();
        list.AddRange(e3);
        long[] Combo(params long[] w) { var l = new long[Ops.NOps]; for (int i = 0; i < 4; i++) for (int k = 0; k < Ops.NOps; k++) l[k] += w[i] * e3[i].Lambda[k]; return l; }
        list.Add(new SweepItem { Id = "E3A-plus-OmegaE3A", Kind = "span", Note = "chiral combination of the anticommutator-type degree-three contractions", Lambda = Combo(1, 0, 1, 0) });
        list.Add(new SweepItem { Id = "E3A-minus-OmegaE3A", Kind = "span", Note = "opposite chiral combination", Lambda = Combo(1, 0, -1, 0) });
        list.Add(new SweepItem { Id = "2E3A-plus-OmegaE3A", Kind = "span", Note = "invertible combination of the anticommutator-type degree-three contractions", Lambda = Combo(2, 0, 1, 0) });
        list.Add(new SweepItem { Id = "E3-generic", Kind = "span", Note = "2 E3A + 3 E3C + OmegaE3A - OmegaE3C", Lambda = Combo(2, 3, 1, -1) });
        return list;
    }

    public static BigInteger Dot(BigInteger[] row, long[] lambda)
    {
        BigInteger s = 0;
        for (int i = 0; i < lambda.Length; i++) s += row[i] * lambda[i];
        return s;
    }

    public static bool SameSpace(List<BigInteger[]> a, List<BigInteger[]> b)
        => a.Count == b.Count && a.Zip(b).All(p => p.First.AsSpan().SequenceEqual(p.Second));

    /// <summary>True when span(inner) is contained in span(outer) (both given as row bases of equal width).</summary>
    public static bool Contains(List<BigInteger[]> outer, List<BigInteger[]> inner)
        => inner.Count == 0 || Lin.Rref(outer.Concat(inner), outer.Count > 0 ? outer[0].Length : inner[0].Length).Count == outer.Count;

    public static string LambdaText(long[] l) => string.Join(" ", Enumerable.Range(0, l.Length).Where(i => l[i] != 0).Select(i => $"{(l[i] > 0 ? "+" : "")}{l[i]}*{Ops.OpName(i)}"));

    public static string RowText(BigInteger[] r)
    {
        static string Name(int i) => i < Ops.NOps ? Ops.OpName(i) : new[] { "J", "OmegaJ", "(R/2)G", "(R/2)OmegaG" }[i - Ops.NOps];
        return string.Join(" ", Enumerable.Range(0, r.Length).Where(i => !r[i].IsZero).Select(i => $"{(r[i].Sign > 0 ? "+" : "")}{r[i]}*{Name(i)}"));
    }

    /// <summary>All ways to write the hook rank as x*H_(k+1) + y*H_(k-1) with x,y in {0,1/2,1} (halves only for the self-dual hook).</summary>
    public static List<string> HookOptions(int n, int k, long hookRank)
    {
        long h1 = Pipeline.HookDimension(n, k + 1), h2 = Pipeline.HookDimension(n, k - 1);
        var res = new List<string>();
        for (int x = 0; x <= 2; x++)
            for (int y = 0; y <= 2; y++)
            {
                if (x == 1 && k + 1 != n / 2) continue;
                if (y == 1 && k - 1 != n / 2) continue;
                if (h1 == 0 && x != 0) continue;
                if (h2 == 0 && y != 0) continue;
                if (2 * hookRank == x * h1 + y * h2) res.Add($"{x}/2*hook(k+1) + {y}/2*hook(k-1)");
            }
        return res;
    }

    /// <summary>Describes where a reading has nontrivial parameter solutions and whether any gives a nonzero operator.</summary>
    public static (string Locus, List<object> Examples, bool AnyNonzero) Solutions(ReadingResult r, int x1, int x2, int x3, List<BigInteger[]> zero, bool requireFirstPhi1Nonzero = false)
    {
        var examples = new List<object>();
        var points = new List<(long C, long D)>();
        string locus;
        if (r.Rows.Count == 0) { locus = "unconstrained: every parameter value"; points.AddRange([(2, 3), (1, 0), (0, 1)]); }
        else if (r.GenericRank < r.Unknowns) { locus = $"every (c,d): solution space of dimension >= {r.Unknowns - r.GenericRank}"; points.AddRange([(2, 3), (1, 0), (0, 1), (0, 0)]); }
        else
        {
            bool constant = r.MinorPolys.Any(p => p.Terms.Count == 1 && p.Terms.ContainsKey((0, 0)));
            bool pureC = r.MinorPolys.Any(p => p.Terms.Count == 1 && p.Terms.Keys.First().D == 0 && p.Terms.Keys.First().C > 0);
            bool pureD = r.MinorPolys.Any(p => p.Terms.Count == 1 && p.Terms.Keys.First().C == 0 && p.Terms.Keys.First().D > 0);
            bool allDivD = r.MinorPolys.All(p => p.Terms.Keys.All(k => k.D > 0)), allDivC = r.MinorPolys.All(p => p.Terms.Keys.All(k => k.C > 0));
            if (constant) locus = "empty: a solvability minor is a nonzero constant, so only a = b = a' = b' = 0";
            else if (pureC && pureD) { locus = "c = d = 0 only"; points.Add((0, 0)); }
            else if (pureD && allDivD) { locus = "d = 0 (c arbitrary)"; points.AddRange([(1, 0), (2, 0), (0, 0)]); }
            else if (pureC && allDivC) { locus = "c = 0 (d arbitrary)"; points.AddRange([(0, 1), (0, 2), (0, 0)]); }
            else
            {
                locus = "common real zeros of the listed minors (integer points with |c|,|d| <= 3 are listed as examples)";
                for (long c = -3; c <= 3; c++) for (long d = -3; d <= 3; d++) if (r.MinorPolys.All(p => p.Eval(c, d).IsZero)) points.Add((c, d));
            }
        }
        bool any = false;
        int[] coords = Member.Coords(x1, x2, x3);
        foreach (var (c, d) in points)
        {
            var kernelAt = r.KernelAt(c, d);
            // with requireFirstPhi1Nonzero a solution only counts when some kernel vector has (a,b) != 0 (target -P(...) with P != 0)
            foreach (var x in kernelAt)
            {
                BigInteger a = x[0], b = x[1], a2 = r.TiedParameters ? x[0] : x[2], b2 = r.TiedParameters ? x[1] : x[3];
                var lambda = new BigInteger[Ops.NOps];
                lambda[coords[0]] = a; lambda[coords[1]] = b; lambda[coords[2]] = a2 * c; lambda[coords[3]] = a2 * d; lambda[coords[4]] = b2 * c; lambda[coords[5]] = b2 * d;
                bool nonzero = zero.Any(row => { BigInteger s = 0; for (int i = 0; i < Ops.NOps; i++) s += row[i] * lambda[i]; return !s.IsZero; });
                any |= nonzero && (!requireFirstPhi1Nonzero || !a.IsZero || !b.IsZero);
                if (examples.Count < 8) examples.Add(new { c, d, a = a.ToString(), b = b.ToString(), aOuter = a2.ToString(), bOuter = b2.ToString(), operatorNonzero = nonzero });
            }
        }
        return (locus, examples, any);
    }

    public static object SmallAnalogue(Geo g, List<SweepItem> items, SweepAcc[] sweeps, KernelAcc kernel, (RowSpace GaugePerp, RowSpace HelmholtzAnti, RowSpace HelmholtzSym, RowSpace[] GaugePerpBySector) symbol, Func<SweepItem, int> index)
        => new
        {
            signature = "(3,3)", domainDimension = g.NPairs * g.Dim, codomainDimension = g.N * g.Dim,
            operatorIdentityConstraintRank = kernel.OperatorZero.Basis().Count,
            killsKerContractionRank = kernel.KillsKerContraction.Basis().Count, killsKerWedgeRank = kernel.KillsKerWedge.Basis().Count, killsCartanRank = kernel.KillsJoint.Basis().Count,
            gaugePerpRank = symbol.GaugePerp.Basis().Count, helmholtzAntiRank = symbol.HelmholtzAnti.Basis().Count, helmholtzSymRank = symbol.HelmholtzSym.Basis().Count,
            cartanDimensionByAdDegree = kernel.KerJoint,
            members = items.Select(m => new { memberId = m.Id, totalRank = sweeps[index(m)].Total, sectorRanks = sweeps[index(m)].Sector }).ToArray(),
        };
}
