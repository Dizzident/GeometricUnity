using Phase632;
using Phase636;

namespace Phase637;

/// <summary>One term Coef * tr(e_M1 X e_M2 Y e_M3 Z); the action uses the real part.</summary>
public sealed record Term(int M1, int M2, int M3, Gi Coef);

/// <summary>
/// S = Integral eps^{mu nu rho sigma} Re sum_terms Coef tr(m1 theta_mu m2 theta_nu m3 F_{rho sigma}),
/// theta_mu in span_R{f_K : K in W}, A_mu in span_R{f_J : J in g}, F = dA + A^A.
/// </summary>
public sealed class Member
{
    public readonly string Name;
    public readonly Alg A;
    public readonly Term[] Terms;
    public readonly int[] GBl, WBl, GIdx, WIdx;

    public Member(string name, Alg alg, Term[] terms, int[] gBlades, int[] wBlades)
    {
        Name = name; A = alg; Terms = terms; GBl = gBlades; WBl = wBlades;
        GIdx = Enumerable.Repeat(-1, alg.Dim).ToArray(); WIdx = Enumerable.Repeat(-1, alg.Dim).ToArray();
        for (int i = 0; i < gBlades.Length; i++) GIdx[gBlades[i]] = i;
        for (int i = 0; i < wBlades.Length; i++) WIdx[wBlades[i]] = i;
    }

    /// <summary>Phase exponent of tr(m1 x m2 y m3 z), or -1 when the trace vanishes.</summary>
    public static int TrPh(Alg a, Term t, Mono x, Mono y, Mono z)
    {
        if ((t.M1 ^ t.M2 ^ t.M3 ^ x.B ^ y.B ^ z.B) != 0) return -1;
        var m = a.Mul(a.Mul(a.Mul(a.Mul(a.Mul(Alg.E(t.M1), x), Alg.E(t.M2)), y), Alg.E(t.M3)), z);
        return m.Ph;
    }

    public static Gi TermVal(Alg a, Term t, Mono x, Mono y, Mono z)
    {
        int ph = TrPh(a, t, x, y, z);
        return ph < 0 ? Gi.Zero : t.Coef * Alg.Unit(ph);
    }

    public long T(Mono x, Mono y, Mono z)
    {
        long s = 0;
        foreach (var t in Terms) s += TermVal(A, t, x, y, z).Re;
        return s;
    }
}

/// <summary>
/// Quadratic action at theta = dx^mu gamma_mu, A = 0:  L2 = (1/2) a^T Q a + h^T c^rho d_rho a.
/// The symbol pencil is H(k) = [[Q, C(k)], [C(k)^T, 0]] with C(k) = sum_rho k_rho c^rho (a rescaled by i, a unitary
/// congruence); its Schur complement on h is the eliminated symbol form M(k) = -C(k)^T Q^-1 C(k) when Q is invertible.
/// </summary>
public sealed class QuadModel
{
    public readonly Member M;
    public readonly int Ng, Nw, Na, Nh;
    public readonly List<(int J, long V)>[] QRow;
    public readonly List<(int J, long[] C)>[] CRowA;
    public readonly List<(int I, long[] C)>[] CColH;
    public static readonly int[,,,] Eps = BuildEps();

    private static int[,,,] BuildEps()
    {
        var e = new int[4, 4, 4, 4];
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) for (int c = 0; c < 4; c++) for (int d = 0; d < 4; d++)
        {
            if (a == b || a == c || a == d || b == c || b == d || c == d) continue;
            int[] p = [a, b, c, d]; int inv = 0;
            for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) if (p[i] > p[j]) inv++;
            e[a, b, c, d] = (inv & 1) == 0 ? 1 : -1;
        }
        return e;
    }

    /// <summary>Background theta_mu = sum of the monomials Bg[mu] (default: the single monomial gamma_mu).</summary>
    public readonly Mono[][] Bg;

    public QuadModel(Member m, Mono[][]? background = null, IEnumerable<(int I, int J, int Rho, long V)>? extraC = null, long baseScale = 1)
    {
        M = m; var alg = m.A;
        Bg = background ?? alg.TBit.Select(b => new[] { Alg.E(b) }).ToArray();
        Ng = m.GBl.Length; Nw = m.WBl.Length; Na = 4 * Ng; Nh = 4 * Nw;
        var qd = new Dictionary<int, long>[Na];
        var cd = new Dictionary<int, long[]>[Na];
        for (int i = 0; i < Na; i++) { qd[i] = new(); cd[i] = new(); }
        for (int rho = 0; rho < 4; rho++)
            for (int gi = 0; gi < Ng; gi++)
            {
                int i = rho * Ng + gi, bj = m.GBl[gi];
                var fj = alg.F(bj);
                for (int sigma = 0; sigma < 4; sigma++)
                {
                    if (sigma == rho) continue;
                    for (int mu = 0; mu < 4; mu++)
                        for (int nu = 0; nu < 4; nu++)
                        {
                            int e = Eps[mu, nu, rho, sigma];
                            if (e == 0) continue;
                            // Q: eps T(gamma_mu, gamma_nu, [f_J, f_J']) a_{rho J} a_{sigma J'}
                            foreach (var t in m.Terms)
                            foreach (var gm in Bg[mu])
                            foreach (var gn in Bg[nu])
                            {
                                int bj2 = bj ^ gm.B ^ gn.B ^ t.M1 ^ t.M2 ^ t.M3;
                                int gj = m.GIdx[bj2];
                                if (gj < 0) continue;
                                var fj2 = alg.F(bj2);
                                long v = baseScale * e * (Member.TermVal(alg, t, gm, gn, alg.Mul(fj, fj2)).Re - Member.TermVal(alg, t, gm, gn, alg.Mul(fj2, fj)).Re);
                                if (v == 0) continue;
                                int j = sigma * Ng + gj;
                                qd[i][j] = qd[i].GetValueOrDefault(j) + v;
                                qd[j][i] = qd[j].GetValueOrDefault(i) + v;
                            }
                        }
                }
            }
        // C: 2 eps^{mu nu rho sigma} [T(f_K, gamma_nu, f_J) - T(gamma_nu, f_K, f_J)] h_{mu K} d_rho a_{sigma J}
        for (int sigma = 0; sigma < 4; sigma++)
            for (int gi = 0; gi < Ng; gi++)
            {
                int i = sigma * Ng + gi, bj = m.GBl[gi];
                var fj = alg.F(bj);
                for (int rho = 0; rho < 4; rho++)
                    for (int mu = 0; mu < 4; mu++)
                        for (int nu = 0; nu < 4; nu++)
                        {
                            int e = Eps[mu, nu, rho, sigma];
                            if (e == 0) continue;
                            foreach (var t in m.Terms)
                            foreach (var gn in Bg[nu])
                            {
                                int bk = bj ^ gn.B ^ t.M1 ^ t.M2 ^ t.M3;
                                int wk = m.WIdx[bk];
                                if (wk < 0) continue;
                                var fk = alg.F(bk);
                                long v = baseScale * 2L * e * (Member.TermVal(alg, t, fk, gn, fj).Re - Member.TermVal(alg, t, gn, fk, fj).Re);
                                if (v == 0) continue;
                                int j = mu * Nw + wk;
                                if (!cd[i].TryGetValue(j, out var arr)) cd[i][j] = arr = new long[4];
                                arr[rho] += v;
                            }
                        }
            }
        if (extraC is not null)
            foreach (var (i, j, rho, v) in extraC)
            {
                if (!cd[i].TryGetValue(j, out var arr)) cd[i][j] = arr = new long[4];
                arr[rho] += v;
            }
        QRow = new List<(int, long)>[Na]; CRowA = new List<(int, long[])>[Na]; CColH = new List<(int, long[])>[Nh];
        for (int j = 0; j < Nh; j++) CColH[j] = [];
        for (int i = 0; i < Na; i++)
        {
            QRow[i] = qd[i].Where(kv => kv.Value != 0).Select(kv => (kv.Key, kv.Value)).OrderBy(x => x.Key).ToList();
            CRowA[i] = cd[i].Where(kv => kv.Value.Any(x => x != 0)).Select(kv => (kv.Key, kv.Value)).OrderBy(x => x.Key).ToList();
            foreach (var (j, c) in CRowA[i]) CColH[j].Add((i, c));
        }
    }

    public static long Dot(long[] c, long[] k) => c[0] * k[0] + c[1] * k[1] + c[2] * k[2] + c[3] * k[3];

    public (long[,] Q, long[][,] C) Dense()
    {
        var q = new long[Na, Na];
        var c = new long[4][,];
        for (int r = 0; r < 4; r++) c[r] = new long[Na, Nh];
        for (int i = 0; i < Na; i++)
        {
            foreach (var (j, v) in QRow[i]) q[i, j] = v;
            foreach (var (j, cc) in CRowA[i]) for (int r = 0; r < 4; r++) c[r][i, j] = cc[r];
        }
        return (q, c);
    }

    public List<(int[] A, int[] H)> Components()
    {
        int n = Na + Nh;
        var parent = new int[n];
        for (int i = 0; i < n; i++) parent[i] = i;
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        void Union(int x, int y) { int a = Find(x), b = Find(y); if (a != b) parent[a] = b; }
        for (int i = 0; i < Na; i++)
        {
            foreach (var (j, _) in QRow[i]) Union(i, j);
            foreach (var (j, _) in CRowA[i]) Union(i, Na + j);
        }
        var groups = new Dictionary<int, (List<int> A, List<int> H)>();
        for (int i = 0; i < n; i++)
        {
            int r = Find(i);
            if (!groups.TryGetValue(r, out var g)) groups[r] = g = ([], []);
            if (i < Na) g.A.Add(i); else g.H.Add(i - Na);
        }
        return groups.Values.Select(g => (g.A.ToArray(), g.H.ToArray())).ToList();
    }

    public static readonly long[][] Covectors = [[1, 0, 0, 0], [0, 1, 0, 0], [1, 1, 0, 0], [2, 1, 0, 0], [1, 2, 0, 0]];
    public static readonly string[] CovectorNames = ["timelike(1,0,0,0)", "spacelike(0,1,0,0)", "null(1,1,0,0)", "timelike(2,1,0,0)", "spacelike(1,2,0,0)"];
    public static readonly long[] Null2 = [5, 3, 4, 0], Null2Shift = [1, 0, 0, 0];

    private static int Rank(long[,] m, int[] rows, int[] cols)
    {
        if (rows.Length == 0 || cols.Length == 0) return 0;
        var flat = new long[rows.Length * cols.Length];
        for (int r = 0; r < rows.Length; r++) for (int c = 0; c < cols.Length; c++) flat[r * cols.Length + c] = m[rows[r], cols[c]];
        return Lin.Rank(flat, rows.Length, cols.Length, new long[flat.Length]);
    }

    /// <summary>Exact analysis, component by component. Statistics are accumulated under "all|" and under "sec:label|".</summary>
    public Acc Analyze(int threads)
    {
        var alg = M.A;
        var comps = Components();
        var loc = new int[Na + Nh];
        foreach (var (ca, ch) in comps)
        {
            for (int i = 0; i < ca.Length; i++) loc[ca[i]] = i;
            for (int j = 0; j < ch.Length; j++) loc[Na + ch[j]] = j;
        }
        var total = new Acc();
        var gate = new object();
        Parallel.ForEach(comps, new ParallelOptions { MaxDegreeOfParallelism = threads }, () => new Acc(), (comp, _, acc) =>
        {
            var (ca, ch) = comp;
            int na = ca.Length, nh = ch.Length, n = na + nh;
            var aTypes = ca.Select(i => alg.AType(M.GBl[i % Ng])).ToArray();
            var hTypes = ch.Select(j => alg.HType(M.WBl[j % Nw])).ToArray();
            string label = string.Join("+", aTypes.Concat(hTypes).Distinct().OrderBy(s => s, StringComparer.Ordinal));
            string[] pre = ["all|", $"sec:{label}|"];
            void Add(string key, params long[] v) { foreach (var p in pre) acc.Add(p + key, v); }

            var q = new long[na, na];
            var c = new long[4][,];
            for (int r = 0; r < 4; r++) c[r] = new long[na, nh];
            long qCross = 0;
            for (int i = 0; i < na; i++)
            {
                foreach (var (j, v) in QRow[ca[i]]) { q[i, loc[j]] = v; if (aTypes[i] != aTypes[loc[j]]) qCross++; }
                foreach (var (j, cc) in CRowA[ca[i]]) for (int r = 0; r < 4; r++) c[r][i, loc[Na + j]] = cc[r];
            }
            // stacked [Q ; C0^T ; .. ; C3^T] (columns = a) and [C0 ; .. ; C3] (columns = h)
            var stackA = new long[na + 4 * nh, na];
            for (int i = 0; i < na; i++) for (int j = 0; j < na; j++) stackA[i, j] = q[i, j];
            for (int r = 0; r < 4; r++) for (int j = 0; j < nh; j++) for (int i = 0; i < na; i++) stackA[na + r * nh + j, i] = c[r][i, j];
            var stackH = new long[4 * na, nh];
            for (int r = 0; r < 4; r++) for (int i = 0; i < na; i++) for (int j = 0; j < nh; j++) stackH[r * na + i, j] = c[r][i, j];
            int[] allA = Enumerable.Range(0, na).ToArray(), allH = Enumerable.Range(0, nh).ToArray();
            int[] rowsSA = Enumerable.Range(0, na + 4 * nh).ToArray(), rowsSH = Enumerable.Range(0, 4 * na).ToArray();
            int rankQ = Rank(q, allA, allA);
            int aDrop = na - Rank(stackA, rowsSA, allA);
            int hDrop = nh - Rank(stackH, rowsSH, allH);
            Add("components", 1); Add("na", na); Add("nh", nh); Add("rankQ", rankQ); Add("aDrop", aDrop); Add("hDrop", hDrop); Add("qCrossTypeEntries", qCross);
            Add("aMultiplier", na - rankQ - aDrop);
            foreach (var ty in aTypes.Distinct())
            {
                var cols = allA.Where(i => aTypes[i] == ty).ToArray();
                int kerCap = cols.Length - Rank(q, allA, cols), dropCap = cols.Length - Rank(stackA, rowsSA, cols);
                acc.Add($"all|a|{ty}", cols.Length, Rank(q, cols, cols), kerCap, dropCap);
            }
            foreach (var ty in hTypes.Distinct())
            {
                var cols = allH.Where(j => hTypes[j] == ty).ToArray();
                acc.Add($"all|h|{ty}", cols.Length, cols.Length - Rank(stackH, rowsSH, cols));
            }
            var iq = Sym.Inertia(q);
            Add("inQ", iq.Pos, iq.Neg, iq.Zero);
            long[,] H(long[] k)
            {
                var h = new long[n, n];
                for (int i = 0; i < na; i++)
                {
                    for (int j = 0; j < na; j++) h[i, j] = q[i, j];
                    for (int j = 0; j < nh; j++)
                    {
                        long v = k[0] * c[0][i, j] + k[1] * c[1][i, j] + k[2] * c[2][i, j] + k[3] * c[3][i, j];
                        h[i, na + j] = v; h[na + j, i] = v;
                    }
                }
                return h;
            }
            var all = Enumerable.Range(0, n).ToArray();
            for (int x = 0; x < Covectors.Length; x++)
            {
                var ih = Sym.Inertia(H(Covectors[x]));
                Add($"inH|{x}", ih.Pos, ih.Neg, ih.Zero);
                Add($"eff|{x}", ih.Pos - iq.Pos, ih.Neg - iq.Neg, ih.Zero);
            }
            void Residue(string key, long[] k0, long[] shift)
            {
                var h0 = H(k0);
                var r = new long[n, n];
                for (int i = 0; i < na; i++)
                    for (int j = 0; j < nh; j++)
                    {
                        long v = shift[0] * c[0][i, j] + shift[1] * c[1][i, j] + shift[2] * c[2][i, j] + shift[3] * c[3][i, j];
                        r[i, na + j] = v; r[na + j, i] = v;
                    }
                var res = Sym.OnKernel(h0, r, all);
                Add(key, res.Pos, res.Neg, res.Zero);
                Add(key + "|ker", res.KerDim);
            }
            Residue("res", Covectors[2], Covectors[0]);
            Residue("res2", Null2, Null2Shift);
            return acc;
        }, acc => { lock (gate) total.Merge(acc); });
        return total;
    }

    /// <summary>
    /// Checks H(k) v = 0 for the linearised gauge vector of lambda = f_L: a_sigma = k_sigma f_L, h_mu = s [gamma_mu, f_L].
    /// Returns, for each sign s, the number of generators violating invariance at some tested covector, and the
    /// number of generators whose h-part leaves span_R(W).
    /// </summary>
    /// <summary>h-part of the gauge vector of f_L with sign s = +1: h_mu = [theta_mu, f_L] in the f-basis.</summary>
    public List<(int J, long V)> GaugeHPart(int gi)
    {
        var alg = M.A; int bl = M.GBl[gi]; var fl = alg.F(bl);
        var hPart = new List<(int J, long V)>();
        for (int mu = 0; mu < 4; mu++)
            foreach (var gm in Bg[mu])
            {
                if (Alg.Commute(gm.B, bl)) continue;
                var prod = alg.Mul(gm, fl);
                int wk = M.WIdx[prod.B];
                int rel = (prod.Ph - alg.F(prod.B).Ph) & 3;
                if (wk < 0 || (rel & 1) != 0) continue;
                hPart.Add((mu * Nw + wk, rel == 0 ? 2 : -2));
            }
        return hPart;
    }

    public (long ViolMinus, long ViolPlus, long Leak, List<int> ViolatingBlades) GaugeCheck(long[][] ks)
    {
        var alg = M.A;
        long violM = 0, violP = 0, leak = 0;
        var bad = new List<int>();
        for (int gi = 0; gi < Ng; gi++)
        {
            int bl = M.GBl[gi];
            var fl = alg.F(bl);
            var hPart = new List<(int J, long V)>();
            bool leaked = false;
            for (int mu = 0; mu < 4; mu++)
                foreach (var gm in Bg[mu])
                {
                    if (Alg.Commute(gm.B, bl)) continue;
                    var prod = alg.Mul(gm, fl); // [theta, f] = 2 theta f
                    int wk = M.WIdx[prod.B];
                    int rel = (prod.Ph - alg.F(prod.B).Ph) & 3;
                    if (wk < 0 || (rel & 1) != 0) { leaked = true; continue; }
                    hPart.Add((mu * Nw + wk, rel == 0 ? 2 : -2));
                }
            if (leaked) leak++;
            bool okM = true, okP = true;
            foreach (var k in ks)
                foreach (int s in new[] { -1, 1 })
                {
                    var outA = new Dictionary<int, long>(); var outH = new Dictionary<int, long>();
                    for (int sigma = 0; sigma < 4; sigma++)
                    {
                        if (k[sigma] == 0) continue;
                        int j = sigma * Ng + gi;
                        foreach (var (i, v) in QRow[j]) outA[i] = outA.GetValueOrDefault(i) + v * k[sigma];
                        foreach (var (jh, c) in CRowA[j]) outH[jh] = outH.GetValueOrDefault(jh) + Dot(c, k) * k[sigma];
                    }
                    foreach (var (jh, hv) in hPart)
                        foreach (var (i, c) in CColH[jh]) outA[i] = outA.GetValueOrDefault(i) + Dot(c, k) * hv * s;
                    bool zero = outA.Values.All(v => v == 0) && outH.Values.All(v => v == 0);
                    if (!zero) { if (s < 0) okM = false; else okP = false; }
                }
            if (!okM) { violM++; bad.Add(bl); }
            if (!okP) violP++;
        }
        return (violM, violP, leak, bad);
    }

    /// <summary>Linearised diffeomorphisms h_mu = k_mu xi^nu theta_nu (background theta), a = 0: number of (k, nu) with H(k) v != 0.</summary>
    public long DiffeoViolations(long[][] ks)
    {
        long viol = 0;
        foreach (var k in ks)
            for (int nu = 0; nu < 4; nu++)
            {
                var outA = new Dictionary<int, long>();
                bool leak = false;
                foreach (var gn in Bg[nu])
                {
                    int wk = M.WIdx[gn.B];
                    int rel = (gn.Ph - M.A.F(gn.B).Ph) & 3;
                    if (wk < 0 || (rel & 1) != 0) { leak = true; continue; }
                    for (int mu = 0; mu < 4; mu++)
                        foreach (var (i, c) in CColH[mu * Nw + wk]) outA[i] = outA.GetValueOrDefault(i) + Dot(c, k) * k[mu] * (rel == 0 ? 1 : -1);
                }
                if (leak || outA.Values.Any(v => v != 0)) viol++;
            }
        return viol;
    }
}
