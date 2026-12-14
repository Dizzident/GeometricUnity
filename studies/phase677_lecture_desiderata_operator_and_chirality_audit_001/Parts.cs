// Phase677 - the computations behind parts B, D and E: intertwiner counts by characters and by brute force, the action on
// Riemann-type and Weyl-type curvature over all Kulkarni-Nomizu products, and the Leibniz-type identities.
using System.Numerics;
using P665;
using P666;

namespace P677;

public sealed class Lcg(ulong seed)
{
    private ulong _s = seed;
    public int Next(int bound) { _s = unchecked(_s * 6364136223846793005UL + 1442695040888963407UL); return (int)((_s >> 33) % (ulong)bound); }
}

/// <summary>
/// dim Hom_so(2m)(X (x) S_a, Y (x) S_b) = multiplicity of the trivial module in (X (x) S_a)^* (x) (Y (x) S_b)
/// = sum over the Weyl group of D_m of sgn(w) mult(rho - w rho) (Weyl's character formula; rho = (m-1, ..., 1, 0)).
/// X and Y are given by their weights (multisets closed under negation); S_+ / S_- are the half-spinors
/// (weights (+-1/2)^m with an even / odd number of minus signs).
/// </summary>
public static class Characters
{
    public static List<int[]> Weights(int m, int degree)
    {
        var w = new List<int[]>();
        if (degree == 0) w.Add(new int[m]);
        else if (degree == 1) for (int i = 0; i < m; i++) foreach (int s in new[] { 1, -1 }) { var v = new int[m]; v[i] = s; w.Add(v); }
        else if (degree == 2)
        {
            for (int i = 0; i < m; i++) w.Add(new int[m]);        // the Cartan directions
            for (int i = 0; i < m; i++) for (int j = i + 1; j < m; j++) foreach (int s in new[] { 1, -1 }) foreach (int t in new[] { 1, -1 }) { var v = new int[m]; v[i] = s; v[j] = t; w.Add(v); }
        }
        else throw new ArgumentException("degree");
        return w;
    }

    /// <summary>Number of pairs (sigma in S_a, tau in S_b) with tau - sigma = t; a, b = 0 (even number of minus signs) or 1 (odd).</summary>
    private static long SpinPairs(int[] t, int a, int b)
    {
        int zeros = 0, plus = 0, minus = 0;
        foreach (int x in t) { if (x == 0) zeros++; else if (x == 1) plus++; else if (x == -1) minus++; else return 0; }
        // sigma has a minus sign where t = +1 and on f of the zero positions; tau where t = -1 and on the same f positions
        if (((plus + minus) & 1) != ((a + b) & 1)) return 0;
        if (zeros == 0) return (plus & 1) == a ? 1 : 0;
        return 1L << (zeros - 1);
    }

    public static long Hom(int m, int degX, int a, int degY, int b)
    {
        var wx = Weights(m, degX); var wy = Weights(m, degY);
        int reach = degX + degY;
        var rho = Enumerable.Range(0, m).Select(i => m - 1 - i).ToArray();
        long total = 0;
        var perm = Enumerable.Range(0, m).ToArray();
        var t = new int[m]; var mu = new int[m];
        void Visit(int[] p, int sgnPerm)
        {
            for (int mask = 0; mask < (1 << m); mask++)
            {
                if ((BitOperations.PopCount((uint)mask) & 1) != 0 && Mut.Level != 5) continue;       // even sign changes only (Mut 5: negative control)
                int excess = 0;
                for (int i = 0; i < m; i++) { int wr = ((mask >> i) & 1) != 0 ? -rho[p[i]] : rho[p[i]]; mu[i] = rho[i] - wr; excess += System.Math.Max(System.Math.Abs(mu[i]) - 1, 0); }
                if (excess > reach) continue;
                long mult = 0;
                foreach (var u in wx)
                    foreach (var v in wy)
                    {
                        for (int i = 0; i < m; i++) t[i] = mu[i] + u[i] - v[i];
                        mult += SpinPairs(t, a, b);
                    }
                total += sgnPerm * mult;
            }
        }
        void Rec(int k, int sgn)
        {
            if (k == m) { Visit(perm, sgn); return; }
            for (int i = k; i < m; i++)
            {
                (perm[k], perm[i]) = (perm[i], perm[k]);
                Rec(k + 1, i == k ? sgn : -sgn);
                (perm[k], perm[i]) = (perm[i], perm[k]);
            }
        }
        Rec(0, 1);
        return total;
    }
}

/// <summary>Brute-force intertwiners Lam^2 (x) S -> Lam^1 (x) S for the Dirac spinor in a small signature (exact integer rank).</summary>
public static class HomBrute
{
    public static (int Total, int Preserving, int Flipping, int Unknowns) Run(Ca ca, Spinor sp)
    {
        int n = ca.N, d = sp.Dim;
        var pairs = new List<(int, int)>(); for (int a = 0; a < n; a++) for (int b = a + 1; b < n; b++) pairs.Add((a, b));
        int d1 = n * d, d2 = pairs.Count * d, unk = d1 * d2;
        long[,] Spin(int c, int e, int copies)
        {
            int bl = (1 << c) | (1 << e); var m = new long[copies * d, copies * d];
            for (int q = 0; q < copies; q++) for (int s = 0; s < d; s++) m[q * d + (s ^ sp.Flip(bl)), q * d + s] = sp.Sign(bl, s);
            return m;
        }
        var baseRows = new List<long[]>();
        void Commutator(long[,] r1, long[,] r2, int sign, List<long[]> rows)
        {
            // (R1 A + sign A R2)[r, col] = 0, unknown A[k, col] at index k * d2 + col
            for (int r = 0; r < d1; r++)
                for (int col = 0; col < d2; col++)
                {
                    var row = new long[unk]; bool any = false;
                    for (int k = 0; k < d1; k++) if (r1[r, k] != 0) { row[k * d2 + col] += r1[r, k]; any = true; }
                    for (int k = 0; k < d2; k++) if (r2[k, col] != 0) { row[r * d2 + k] += sign * r2[k, col]; any = true; }
                    if (any && row.Any(x => x != 0)) rows.Add(row);
                }
        }
        foreach (var (c, e) in pairs)
        {
            var v = new long[n, n]; v[e, c] += -2 * ca.Eta(e); v[c, e] += 2 * ca.Eta(c);
            var r1 = Spin(c, e, n); for (int k = 0; k < n; k++) for (int l = 0; l < n; l++) if (v[k, l] != 0) for (int s = 0; s < d; s++) r1[k * d + s, l * d + s] += v[k, l];
            var r2 = Spin(c, e, pairs.Count);
            for (int q = 0; q < pairs.Count; q++)
            {
                var (a, b) = pairs[q];
                for (int k = 0; k < n; k++)
                    foreach (var (coef, u0, w0) in new[] { (v[a, k], k, b), (v[b, k], a, k) })
                    {
                        if (coef == 0 || u0 == w0) continue;
                        int u = u0, w = w0; long sg = 1; if (u > w) { (u, w) = (w, u); sg = -1; }
                        int q2 = pairs.IndexOf((u, w));
                        for (int s = 0; s < d; s++) r2[q * d + s, q2 * d + s] += sg * coef;
                    }
            }
            Commutator(r1, r2, -1, baseRows);
        }
        int RankOf(List<long[]> rows)
        {
            var flat = new long[(long)rows.Count * unk];
            for (int r = 0; r < rows.Count; r++) Array.Copy(rows[r], 0, flat, (long)r * unk, unk);
            return Phase632.Lin.Rank(flat, rows.Count, unk, new long[flat.Length]);
        }
        var o1 = new long[d1, d1]; var o2 = new long[d2, d2];
        for (int q = 0; q < n; q++) for (int s = 0; s < d; s++) o1[q * d + s, q * d + s] = sp.Chi(s);
        for (int q = 0; q < pairs.Count; q++) for (int s = 0; s < d; s++) o2[q * d + s, q * d + s] = sp.Chi(s);
        int total = unk - RankOf(baseRows);
        var pres = new List<long[]>(baseRows); Commutator(o1, o2, -1, pres);
        var flip = new List<long[]>(baseRows); Commutator(o1, o2, +1, flip);
        return (total, unk - RankOf(pres), unk - RankOf(flip), unk);
    }
}

/// <summary>Riemann-type curvature F_ab = (1/4) R_abcd g^c g^d on all Kulkarni-Nomizu products of the symmetric basis tensors.</summary>
public sealed class Curvature
{
    public readonly Ca Ca; public readonly int N, NPairs;
    public readonly int[,] PairIdx; public readonly (int A, int B)[] Pairs;
    public readonly List<(int P, int Q)> SymBasis = new();
    public Curvature(Ca ca)
    {
        Ca = ca; N = ca.N; NPairs = N * (N - 1) / 2; PairIdx = new int[N, N]; Pairs = new (int, int)[NPairs];
        int idx = 0;
        for (int a = 0; a < N; a++) for (int b = a + 1; b < N; b++) { PairIdx[a, b] = PairIdx[b, a] = idx; Pairs[idx++] = (a, b); }
        for (int p = 0; p < N; p++) for (int q = p; q < N; q++) SymBasis.Add((p, q));
    }
    private static long H((int P, int Q) e, int a, int b) => (a == e.P && b == e.Q) || (a == e.Q && b == e.P) ? 1 : 0;
    /// <summary>Kulkarni-Nomizu product of two symmetric basis tensors: h_ac k_bd + h_bd k_ac - h_ad k_bc - h_bc k_ad.</summary>
    public static long Kn((int, int) h, (int, int) k, int a, int b, int c, int d)
        => H(h, a, c) * H(k, b, d) + H(h, b, d) * H(k, a, c) - H(h, a, d) * H(k, b, c) - (Mut.Level == 3 ? -1 : 1) * H(h, b, c) * H(k, a, d);      // Mut 3: negative control

    /// <summary>Operator entries grouped by the pair (a,b): (j, I, K, integer coefficient).</summary>
    public List<(int J, int I, int K, long C)>[] Group(Dictionary<long, Gq> op)
    {
        var g = Enumerable.Range(0, NPairs).Select(_ => new List<(int, int, int, long)>()).ToArray();
        foreach (var kv in op)
        {
            var (j, a, b, i, k) = Tv.Un(kv.Key);
            if (kv.Value.Im != 0 || kv.Value.Den != 1) throw new InvalidOperationException("integer coefficient expected");
            g[PairIdx[a, b]].Add((j, i, k, kv.Value.Re));
        }
        return g;
    }

    /// <summary>Accumulates 2 O(F)_j on blades for 2 F_ab = sum_{c&lt;d} R_abcd g^c g^d given as a list per pair.</summary>
    public void Apply(List<(int J, int I, int K, long C)>[] op, List<(int Pair, long V)>?[] twoF, long[] acc, List<int> touched)
    {
        for (int ab = 0; ab < NPairs; ab++)
        {
            var f = twoF[ab]; if (f == null || f.Count == 0) continue;
            foreach (var (j, i, k, c) in op[ab])
                foreach (var (cd, v) in f)
                {
                    var (cc, dd) = Pairs[cd]; int bl = (1 << cc) | (1 << dd);
                    long val = c * v * Ca.Eta(cc) * Ca.Eta(dd) * Ca.Sgn(i, bl) * Ca.Sgn(i ^ bl, k);
                    int slot = (j << 14) | (i ^ bl ^ k);
                    if (acc[slot] == 0) touched.Add(slot);
                    acc[slot] += val;
                }
        }
    }

    public sealed class Result
    {
        public int Tensors, KnRank, Groups; public long WeylTensors, WeylNonZero, WeylViolations, TraceViolations, SymmetryViolations;
        public long[] OffBlade = []; public HashSet<(long, long, long)>[] RowsDirect = [], RowsOm = [];
    }

    /// <summary>
    /// For every Kulkarni-Nomizu product of symmetric basis tensors: applies each operator and records (i) entries outside
    /// the blades g_k, Om g_k, (ii) the linear rows for the coefficients of Ric_j^k g_k, R g_j, Om Ric g, Om R g.
    /// For every weylStep-th product: the same on its Weyl part (times 2(n-1)(n-2)), which must give zero.
    /// Also the exact rank of the products, block by block over index multisets.
    /// </summary>
    public Result Run(Dictionary<long, Gq>[] opsIn, int weylStep)
    {
        int n = N, nops = opsIn.Length; var ops = opsIn.Select(Group).ToArray();
        var list = new List<((int, int) H, (int, int) K)>();
        for (int x = 0; x < SymBasis.Count; x++) for (int y = x; y < SymBasis.Count; y++) list.Add((SymBasis[x], SymBasis[y]));
        var res = new Result { Tensors = list.Count, OffBlade = new long[nops], RowsDirect = Enumerable.Range(0, nops).Select(_ => new HashSet<(long, long, long)>()).ToArray(), RowsOm = Enumerable.Range(0, nops).Select(_ => new HashSet<(long, long, long)>()).ToArray() };
        var groups = new Dictionary<string, List<Dictionary<long, long>>>();
        var gate = new object();
        long den = 2L * (n - 1) * (n - 2);
        Parallel.For(0, list.Count, Report.PO,
            () => (Acc: new long[n << 14], Touched: new List<int>(), Off: new long[nops], Rd: Enumerable.Range(0, nops).Select(_ => new HashSet<(long, long, long)>()).ToArray(), Ro: Enumerable.Range(0, nops).Select(_ => new HashSet<(long, long, long)>()).ToArray(),
                   Wt: 0L, Wnz: 0L, Wv: 0L, Tv: 0L, Sv: 0L, Vecs: new List<(string, Dictionary<long, long>)>()),
            (ti, _, st) =>
            {
                var (h, k) = list[ti];
                var support = new SortedSet<int> { h.Item1, h.Item2, k.Item1, k.Item2 }.ToArray();
                long Rm(int a, int b, int c, int d) => Kn(h, k, a, b, c, d);
                // components, symmetries, Ricci
                var twoF = new List<(int, long)>?[NPairs]; var coords = new Dictionary<long, long>();
                foreach (int a in support) foreach (int b in support)
                {
                    if (a >= b) continue;
                    foreach (int c in support) foreach (int d in support)
                    {
                        if (c >= d) continue;
                        long r = Rm(a, b, c, d); if (r == 0) continue;
                        int ab = PairIdx[a, b], cd = PairIdx[c, d];
                        (twoF[ab] ??= new List<(int, long)>()).Add((cd, r));
                        if (ab <= cd) coords[(long)ab * NPairs + cd] = r;
                        if (Rm(c, d, a, b) != r || Rm(b, a, c, d) != -r) st.Sv++;
                    }
                }
                foreach (int a in support) foreach (int b in support) foreach (int c in support) foreach (int d in support)
                    if (Rm(a, b, c, d) + Rm(a, c, d, b) + Rm(a, d, b, c) != 0) st.Sv++;
                var ms = new[] { h.Item1, h.Item2, k.Item1, k.Item2 }; Array.Sort(ms);
                st.Vecs.Add((string.Join(",", ms), coords));
                var ric = new long[n, n]; long rs = 0;
                foreach (int j in support) foreach (int kk in support) { long s = 0; foreach (int a in support) s += Ca.Eta(a) * Rm(a, j, a, kk); ric[j, kk] = s; }
                for (int j = 0; j < n; j++) rs += Ca.Eta(j) * ric[j, j];
                for (int o = 0; o < nops; o++)
                {
                    Apply(ops[o], twoF, st.Acc, st.Touched);
                    var seen = new HashSet<int>();
                    foreach (int slot in st.Touched)
                    {
                        if (st.Acc[slot] == 0 || !seen.Add(slot)) continue;
                        int deg = Ca.Deg(slot & 0x3FFF);
                        if (deg != 1 && deg != n - 1) st.Off[o]++;
                    }
                    for (int j = 0; j < n; j++)
                        for (int kk = 0; kk < n; kk++)
                        {
                            long a1 = 2 * ric[j, kk] * Ca.Eta(kk), a2 = j == kk ? 2 * rs : 0;
                            long vd = st.Acc[(j << 14) | (1 << kk)], vo = st.Acc[(j << 14) | (Ca.Full ^ (1 << kk))];
                            int so = Ca.Sgn(Ca.Full, 1 << kk);        // Om g_k = so e_(Full ^ k)
                            if (a1 != 0 || a2 != 0 || vd != 0) st.Rd[o].Add((a1, a2, vd));
                            if (a1 != 0 || a2 != 0 || vo != 0) st.Ro[o].Add((a1 * so, a2 * so, vo));
                        }
                    foreach (int slot in st.Touched) st.Acc[slot] = 0;
                    st.Touched.Clear();
                }
                if (ti % weylStep == 0)
                {
                    // Weyl part times den: den R - KN(S, eta), S = 2(n-1) Ric - Rs eta
                    long Sch(int a, int b) => 2L * (n - 1) * ric[a, b] - (a == b ? rs * Ca.Eta(a) : 0);
                    long Et(int a, int b) => a == b ? Ca.Eta(a) : 0;
                    long Wd(int a, int b, int c, int d) => den * Rm(a, b, c, d) - (Sch(a, c) * Et(b, d) + Sch(b, d) * Et(a, c) - Sch(a, d) * Et(b, c) - Sch(b, c) * Et(a, d));
                    var wF = new List<(int, long)>?[NPairs]; bool nz = false;
                    for (int ab = 0; ab < NPairs; ab++)
                        for (int cd = 0; cd < NPairs; cd++)
                        {
                            long w = Wd(Pairs[ab].A, Pairs[ab].B, Pairs[cd].A, Pairs[cd].B); if (w == 0) continue;
                            (wF[ab] ??= new List<(int, long)>()).Add((cd, w)); nz = true;
                        }
                    for (int j = 0; j < n; j++) for (int kk = j; kk < n; kk++) { long s = 0; for (int a = 0; a < n; a++) s += Ca.Eta(a) * Wd(a, j, a, kk); if (s != 0) st.Tv++; }
                    st.Wt++; if (nz) st.Wnz++;
                    for (int o = 0; o < nops; o++)
                    {
                        Apply(ops[o], wF, st.Acc, st.Touched);
                        foreach (int slot in st.Touched) { if (st.Acc[slot] != 0) st.Wv++; st.Acc[slot] = 0; }
                        st.Touched.Clear();
                    }
                }
                return st;
            },
            st =>
            {
                lock (gate)
                {
                    for (int o = 0; o < nops; o++) { res.OffBlade[o] += st.Off[o]; res.RowsDirect[o].UnionWith(st.Rd[o]); res.RowsOm[o].UnionWith(st.Ro[o]); }
                    res.WeylTensors += st.Wt; res.WeylNonZero += st.Wnz; res.WeylViolations += st.Wv; res.TraceViolations += st.Tv; res.SymmetryViolations += st.Sv;
                    foreach (var (key, v) in st.Vecs) { if (!groups.TryGetValue(key, out var l)) groups[key] = l = new List<Dictionary<long, long>>(); l.Add(v); }
                }
            });
        // exact rank of the products, block by block (a product only has components whose index multiset equals its own)
        int rank = 0;
        foreach (var g in groups.Values)
        {
            var cols = g.SelectMany(v => v.Keys).Distinct().OrderBy(x => x).ToList();
            if (cols.Count == 0) continue;
            var pos = new Dictionary<long, int>(); for (int i = 0; i < cols.Count; i++) pos[cols[i]] = i;
            var ech = new Echelon();
            foreach (var v in g) { var row = new Q[cols.Count]; for (int i = 0; i < row.Length; i++) row[i] = Q.Zero; foreach (var kv in v) row[pos[kv.Key]] = kv.Value; ech.Add(row); }
            rank += ech.Dim;
        }
        res.KnRank = rank; res.Groups = groups.Count;
        return res;
    }

    /// <summary>Solves x A1 + y A2 = V over all recorded rows; null if inconsistent or under-determined.</summary>
    public static (Q X, Q Y)? Solve(HashSet<(long, long, long)> rows)
    {
        // the rows come from a hash set filled by several threads: their order is not fixed, so the rows are sorted first
        // and the result is read off by pivot column, not by position
        var ech = new Echelon();
        foreach (var (a1, a2, v) in rows.OrderBy(r => r)) ech.Add([(Q)a1, (Q)a2, (Q)v]);
        int ix = ech.Piv.IndexOf(0), iy = ech.Piv.IndexOf(1);
        if (ech.Dim != 2 || ix < 0 || iy < 0) return null;
        return (ech.Rows[ix][2], ech.Rows[iy][2]);
    }
}

/// <summary>
/// Leibniz-type identities for an operator O and a companion O0 on zero-forms, with F and phi arbitrary algebra elements:
///   O([F,phi]) - [O(F),phi] = sum_{a&lt;b} [F_ab, O0(phi)_j^{ab}]          (sign = -1, Lie-Leibniz)
///   O([F,phi]) - [O(F),phi] = sum_{a&lt;b} {F_ab, O0(phi)_j^{ab}}          (sign = +1, mixed bracket)
/// where O0 has the shape of a member with phi in the place of F_ab. Formal monomials: e_A F e_B phi e_C (order 0) and
/// e_A phi e_B F e_C (order 1). Formal vanishing is SUFFICIENT; evaluation on basis inputs is NECESSARY.
/// </summary>
public static class Leibniz
{
    public static long FKey(int j, int a, int b, int ord, int x, int y, int z) => ((long)((((j << 8) | (a << 4) | b) << 1) | ord) << 42) | ((long)x << 28) | ((long)y << 14) | (uint)z;
    public static (int J, int A, int B, int Ord, int X, int Y, int Z) FUn(long key)
    {
        int head = (int)(key >> 42);
        return (head >> 9, (head >> 5) & 15, (head >> 1) & 15, head & 1, (int)((key >> 28) & 0x3FFF), (int)((key >> 14) & 0x3FFF), (int)(key & 0x3FFF));
    }
    public static Dictionary<long, Gq> Lhs(Dictionary<long, Gq> op)
    {
        var r = new Dictionary<long, Gq>();
        foreach (var kv in op)
        {
            var (j, a, b, i, k) = Tv.Un(kv.Key); Gq c = kv.Value;
            Tv.Add(r, FKey(j, a, b, 0, i, 0, k), c);        // e_I F phi e_K
            Tv.Add(r, FKey(j, a, b, 1, i, 0, k), -c);       // - e_I phi F e_K
            Tv.Add(r, FKey(j, a, b, 0, i, k, 0), -c);       // - e_I F e_K phi
            Tv.Add(r, FKey(j, a, b, 1, 0, i, k), c);        // + phi e_I F e_K
        }
        return r;
    }
    public static Dictionary<long, Gq> Rhs(Dictionary<long, Gq> op, int sign)
    {
        var r = new Dictionary<long, Gq>();
        foreach (var kv in op)
        {
            var (j, a, b, i, k) = Tv.Un(kv.Key); Gq c = kv.Value;
            Tv.Add(r, FKey(j, a, b, 0, 0, i, k), c);              // F e_I phi e_K
            Tv.Add(r, FKey(j, a, b, 1, i, k, 0), c * sign);       // +- e_I phi e_K F
        }
        return r;
    }
    /// <summary>Evaluates a formal vector on the inputs F = e_K0 on the pair (a0,b0) (zero elsewhere), phi = e_M0.</summary>
    public static Dictionary<long, Gq> Eval(Ca ca, Dictionary<long, Gq> formal, (int A, int B, int K0, int M0)[] inputs)
    {
        var byPair = new Dictionary<int, List<int>>();
        for (int q = 0; q < inputs.Length; q++) { int key = inputs[q].A * 16 + inputs[q].B; if (!byPair.TryGetValue(key, out var l)) byPair[key] = l = new List<int>(); l.Add(q); }
        var r = new Dictionary<long, Gq>();
        foreach (var kv in formal)
        {
            var (j, a, b, ord, x, y, z) = FUn(kv.Key);
            if (!byPair.TryGetValue(a * 16 + b, out var qs)) continue;
            foreach (int q in qs)
            {
                int first = ord == 0 ? inputs[q].K0 : inputs[q].M0, second = ord == 0 ? inputs[q].M0 : inputs[q].K0;
                int b1 = x ^ first, b2 = b1 ^ y, b3 = b2 ^ second;
                int s = ca.Sgn(x, first) * ca.Sgn(b1, y) * ca.Sgn(b2, second) * ca.Sgn(b3, z);
                Tv.Add(r, ((long)(q * 16 + j) << 14) | (uint)(b3 ^ z), kv.Value * s);
            }
        }
        return r;
    }

    public sealed class Solution
    {
        public int FormalDim, NecessaryDim, XDimFormal, XDimNecessary; public List<Gq[]> XBasis = new(); public List<Gq[]> YBasis = new();
    }

    /// <summary>Solution space of sum x_k Lhs(ops_k) = sum y_k Rhs(ops0_k): formal (sufficient) and by evaluation (necessary).</summary>
    public static Solution Solve(Ca ca, Dictionary<long, Gq>[] ops, Dictionary<long, Gq>[] ops0, int sign, (int, int, int, int)[] inputs)
    {
        var formal = ops.Select(Lhs).Concat(ops0.Select(o => { var r = Rhs(o, sign); return Tv.Comb((-1, r)); })).ToList();
        var (_, relsF) = Tv.Reduce(formal);
        var evals = formal.Select(f => Eval(ca, f, inputs)).ToList();
        var (_, relsN) = Tv.Reduce(evals);
        int nx = ops.Length;
        int XDim(List<Dictionary<int, Gq>> rels)
        {
            var vs = rels.Select(t => t.Where(kv => kv.Key < nx).ToDictionary(kv => (long)kv.Key, kv => kv.Value)).ToList();
            return Tv.Rank(vs);
        }
        var sol = new Solution { FormalDim = relsF.Count, NecessaryDim = relsN.Count, XDimFormal = XDim(relsF), XDimNecessary = XDim(relsN) };
        foreach (var t in relsF)
        {
            var x = new Gq[nx]; var y = new Gq[ops0.Length];
            foreach (var kv in t) { if (kv.Key < nx) x[kv.Key] = kv.Value; else y[kv.Key - nx] = kv.Value; }
            sol.XBasis.Add(x); sol.YBasis.Add(y);
        }
        return sol;
    }

    /// <summary>Is the coordinate vector m in the span of the given vectors?</summary>
    public static bool InSpan(List<Gq[]> basis, Gq[] m)
    {
        static Dictionary<long, Gq> D(Gq[] v) { var d = new Dictionary<long, Gq>(); for (int i = 0; i < v.Length; i++) if (!v[i].IsZero) d[i] = v[i]; return d; }
        var bs = basis.Select(D).ToList();
        int r0 = Tv.Rank(bs); bs.Add(D(m));
        return Tv.Rank(bs) == r0;
    }
}
