using System.Numerics;
using P665;

namespace P666;

/// <summary>Sections A (real form and splitting), B (algebraic operators), C (principal symbol).</summary>
public static class Algebra
{
    public static readonly long[] Sig86 = { 1, -1, -1, -1, -1, -1, -1, 1, 1, 1, 1, 1, 1, 1 };
    static long Binom(int n, int k) { if (k < 0 || k > n) return 0; long r = 1; for (int i = 0; i < k; i++) r = r * (n - i) / (i + 1); return r; }
    public static long DimHook(int n, int k) => n * Binom(n, k) - Binom(n, k + 1) - Binom(n, k - 1);

    // ------------------------------------------------------------------ A
    public static void SectionA(Report rep, Cl c86p, Cl c86m)
    {
        // A1: degree bookkeeping of products of monomials: e_I e_J = (-1)^(ij - m) e_J e_I, i=|I|, j=|J|, m=|I and J|
        var alg = new ClAlg(Sig86.Select(x => (Q)x).ToArray(), 1); var rnd = new Random(20261210); bool signOk = true;
        for (int t = 0; t < 20000; t++)
        {
            int I = rnd.Next(Cl.NM), J = rnd.Next(Cl.NM);
            var ab = alg.MonoMul(I, J); var ba = alg.MonoMul(J, I);
            int e = Cl.Pop(I) * Cl.Pop(J) - Cl.Pop(I & J);
            if (ab.mask != ba.mask || ab.c != ((e & 1) == 0 ? Q.One : -Q.One) * ba.c) signOk = false;
        }
        bool pairOk = true, e3Ok = true; int triples = 0;
        for (int i = 0; i <= 14; i++) for (int j = 0; j <= 14; j++)
                for (int m = Math.Max(0, i + j - 14); m <= Math.Min(i, j); m++)
                {
                    triples++;
                    bool commNonzero = ((i * j - m) & 1) == 1; int d = i + j - 2 * m;
                    if (commNonzero)
                    {
                        bool expectK = Cl.InK(i) == Cl.InK(j);
                        if (Cl.InK(d) != expectK) pairOk = false;      // [k,k] in k, [k,p] in p, [p,p] in k
                    }
                    if (i == 3 && !commNonzero && Cl.InK(d) != Cl.InK(j)) e3Ok = false;   // {degree 3, X} keeps the class of X
                }
        long dimK = 0, dimP = 0; for (int k = 0; k <= 14; k++) { if (Cl.InK(k)) dimK += Binom(14, k); else dimP += Binom(14, k); }
        rep.Check("A1-symmetric-pair-by-clifford-degree", signOk && pairOk && e3Ok && dimK == 8128 && dimP == 8256,
            $"k := degrees 1,2 mod 4 (dim {dimK}), p := degrees 0,3 mod 4 (dim {dimP}); commutation sign (-1)^(ij-m) confirmed on 20000 random monomial pairs: {signOk}; over all {triples} (degree, degree, overlap) triples: [k,k] in k, [k,p] in p, [p,p] in k: {pairOk}; anticommutator with a degree-3 monomial keeps the class (so E3A maps k-valued two-forms to k-valued one-forms): {e3Ok}. Holds for both eps (degrees only). [proved by exhaustion]");

        // A2: real matrices (eps = +1): the form C = product of the 8 positive generators
        var r128 = new Rep128(Sig86.Select(x => (int)x).ToArray());
        bool rel = r128.CliffordRelations(); int nzTrace = r128.MonomialsWithNonzeroTrace();
        int posMask = 0; for (int a = 0; a < 14; a++) if (Sig86[a] > 0) posMask |= 1 << a;
        var Cm = r128.MonoOf(posMask);
        Mono Tr(Mono x) { var p = new int[128]; var s = new int[128]; for (int i = 0; i < 128; i++) { p[x.Perm[i]] = i; s[x.Perm[i]] = x.Sgn[i]; } return new Mono(p, s); }
        bool cSym = Tr(Cm).Same(Cm), cSq = (Cm * Cm).IsScalar(1); long cTrace = Cm.Trace();
        int badK = 0, badP = 0;
        // Gray-code walk over all monomials would reorder factors; use direct products (cheap)
        var res = new int[Cl.NM];
        Parallel.For(0, Cl.NM, Report.PO, J =>
        {
            var x = r128.MonoOf(J); var lhs = Tr(x) * Cm; var rhs = Cm * x;
            bool minus = lhs.Same(rhs.Scaled(-1)), plus = lhs.Same(rhs);
            res[J] = Cl.InK(Cl.Pop(J)) ? (minus ? 0 : 1) : (plus ? 0 : 2);
        });
        foreach (int v in res) { if (v == 1) badK++; if (v == 2) badP++; }
        bool a2 = rel && nzTrace == 0 && cSym && cSq && cTrace == 0 && badK == 0 && badP == 0;
        rep.Check("A2-so-64-64-for-eps-plus", a2,
            $"eps = +1, signature (8,6): real 128 x 128 signed-permutation generators satisfy the Clifford relations: {rel}; non-scalar monomials with nonzero trace: {nzTrace} (the 16384 monomials are trace-orthogonal, so the algebra is all of M(128,R)); C = product of the 8 positive generators is symmetric: {cSym}, C^2 = 1: {cSq}, trace {cTrace} (signature (64,64)); X^T C + C X = 0 for every monomial of degree 1,2 mod 4 (violations {badK}) and X^T C - C X = 0 for degree 0,3 mod 4 (violations {badP}). So k = so(C) = so(64,64) and p = the C-symmetric matrices. [computed, all 16384 monomials]. For eps = -1 the algebra on signature (8,6) is of quaternionic type [recalled, not computed]: the splitting of A1 holds, the identification with so(64,64) is NOT made there.");

        // A3: operators respect the splitting; T0 in k
        foreach (var (cl, name) in new[] { (c86p, "eps=+1"), (c86m, "eps=-1") })
        {
            long degChange = 0, classChange = 0; var sdeg = new SortedSet<int>();
            for (int j = 0; j < 14; j++) for (int b = 0; b < 14; b++)
                {
                    if (j == b) continue;
                    int m = (1 << j) ^ (1 << b); var nt = cl.Nt(j, b); var np = cl.Npt(j, b);
                    for (int J = 0; J < Cl.NM; J++) if ((nt[J] != 0 || np[J] != 0) && Cl.Pop(J ^ m) != Cl.Pop(J)) degChange++;
                    foreach (int c in new[] { 0, 1 })
                    {
                        if (j == c || b == c) continue;
                        var st = cl.St(c, j, b); int ms = m ^ (1 << c);
                        for (int J = 0; J < Cl.NM; J++) if (st[J] != 0) { int d0 = Cl.Pop(J), d1 = Cl.Pop(J ^ ms); if (Cl.InK(d0) != Cl.InK(d1)) classChange++; lock (sdeg) sdeg.Add(d1 - d0); }
                    }
                }
            rep.Check($"A3-operators-preserve-the-splitting-{(cl.Eps > 0 ? "eps-plus" : "eps-minus")}", degChange == 0 && classChange == 0,
                $"{name}: entries of N or N' changing the Clifford degree: {degChange}; entries of the symbol (axes 0 and 1) changing the k/p class: {classChange}; degree changes of the symbol: {{{string.Join(",", sdeg)}}}. T0 has degree 1, so T0 is in k. With A1 (brackets, E3A, and the pairing being diagonal on monomials) the k-valued fields form a consistent truncation of the cubic action and of the printed equation. [computed on every entry; truncation statement proved from A1]");
        }
    }

    // ------------------------------------------------------------------ B
    public sealed class OpTable
    {
        public Q[] HN = new Q[15], HNp = new Q[15], AN = new Q[15], ANp = new Q[15], BN = new Q[15], BNp = new Q[15];
        public long[] W = new long[15], Cn = new long[15];
        public bool Scalar, Decomp, SymU, SymGl, T0Ok, RefOk;
        public Q HH(int k) => (2 * HN[k] + HNp[k]) / 3; public Q AH(int k) => (2 * AN[k] + ANp[k]) / 3; public Q BH(int k) => (2 * BN[k] + BNp[k]) / 3;
    }

    static Dictionary<int, long> ApplyUpLong(Cl cl, Cl.Op op, Dictionary<int, long> v)
    {
        var res = new Dictionary<int, long>();
        foreach (var (idx, val) in v) cl.UpColumn(op, -1, idx, (r, x) => { res[r] = (res.TryGetValue(r, out var o) ? o : 0) + val * x; });
        return res;
    }
    static Dictionary<int, long> WVec(Cl cl, int K) { var v = new Dictionary<int, long>(); for (int j = 0; j < 14; j++) if ((K >> j & 1) == 0) v[j * Cl.NM + (K | 1 << j)] = cl.G[j] * cl.SL(j, K); return v; }
    static Dictionary<int, long> CVec(Cl cl, int K) { var v = new Dictionary<int, long>(); for (int j = 0; j < 14; j++) if ((K >> j & 1) == 1) v[j * Cl.NM + (K ^ 1 << j)] = cl.Eps * cl.SL(j, K); return v; }

    /// <summary>Reference check against the dictionary-based Clifford algebra of phase665 on random sparse vectors.</summary>
    public static bool ReferenceCheck(Cl cl, int[] symbolAxes, int seed)
    {
        var alg = new ClAlg(cl.G.Select(x => (Q)x).ToArray(), cl.Eps); var rnd = new Random(seed); bool ok = true;
        ClE[] Low(Dictionary<int, long> up) { var t = Enumerable.Range(0, 14).Select(_ => new ClE()).ToArray(); foreach (var (i, v) in up) t[i / Cl.NM].AddTerm(i % Cl.NM, (Q)(cl.G[i / Cl.NM] * v)); return t; }
        Dictionary<int, long> Rand(int nnz, bool low) { var v = new Dictionary<int, long>(); while (v.Count < nnz) { int J = rnd.Next(Cl.NM); if (low && Cl.Pop(J) > 5 && Cl.Pop(J) < 12) continue; v[rnd.Next(14) * Cl.NM + J] = rnd.Next(1, 4) * (rnd.Next(2) == 0 ? 1 : -1); } return v; }
        ClE[] Tilde(Cl.Op op, int c, Dictionary<int, long> up) { var t = Enumerable.Range(0, 14).Select(_ => new ClE()).ToArray(); foreach (var (i, v) in up) cl.TildeColumn(op, c, i, (r, x) => t[r / Cl.NM].AddTerm(r % Cl.NM, (Q)(v * x))); return t; }
        var t0 = alg.Gam;
        ClE?[,] SymWedge(ClE[] a, ClE[] b) { var w1 = alg.Wedge(a, b); var w2 = alg.Wedge(b, a); var w = new ClE?[14, 14]; for (int i = 0; i < 14; i++) for (int j = i + 1; j < 14; j++) w[i, j] = w1[i, j]! + w2[i, j]!; return w; }
        for (int trial = 0; trial < 4; trial++)
        {
            var tv = Rand(5, trial < 2); var sv = Rand(5, false); var tl = Low(tv); var sl = Low(sv);
            var refN = alg.E3A(SymWedge(t0, tl)); var fast = Tilde(Cl.Op.N, -1, tv);
            for (int j = 0; j < 14; j++) if (!refN[j].Same(fast[j])) ok = false;
            var np = Tilde(Cl.Op.Np, -1, tv);
            if (alg.Pair(sl, np) != alg.Pair(t0, alg.E3A(SymWedge(sl, tl)))) ok = false;
            foreach (int c in symbolAxes)
            {
                // p = theta_c (upper component 1 on axis c): lower components p_c = g_c
                var w = new ClE?[14, 14];
                for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++)
                    {
                        var x = new ClE();
                        if (a == c) x = x + (Q)cl.G[c] * tl[b];
                        if (b == c) x = x - (Q)cl.G[c] * tl[a];
                        w[a, b] = x;
                    }
                var refS = alg.E3A(w); var fs = Tilde(Cl.Op.S, c, tv);
                for (int j = 0; j < 14; j++) if (!refS[j].Same(fs[j])) ok = false;
            }
        }
        return ok;
    }

    public static OpTable BuildTable(Cl cl)
    {
        var t = new OpTable();
        // T0 eigenvector
        var t0 = new Dictionary<int, long>(); for (int a = 0; a < 14; a++) t0[a * Cl.NM + (1 << a)] = cl.G[a];
        bool Prop(Dictionary<int, long> y, Dictionary<int, long> x, long f) => y.All(kv => kv.Value == f * (x.TryGetValue(kv.Key, out var v) ? v : 0)) && x.All(kv => (y.TryGetValue(kv.Key, out var v) ? v : 0) == f * kv.Value);
        t.T0Ok = Prop(ApplyUpLong(cl, Cl.Op.N, t0), t0, 624) && Prop(ApplyUpLong(cl, Cl.Op.Np, t0), t0, 624);
        // intertwiners: eigenvalues on the form-type components, all 16384 K
        var bN = new long?[15]; var bNp = new long?[15]; var aN = new long?[15]; var aNp = new long?[15]; var wn = new long?[15]; var cn = new long?[15];
        bool scalar = true; object lk = new();
        Parallel.For(0, Cl.NM, Report.PO, K =>
        {
            int d = Cl.Pop(K);
            foreach (bool isW in new[] { true, false })
            {
                var v = isW ? WVec(cl, K) : CVec(cl, K); if (v.Count == 0) continue;
                int kv = isW ? d + 1 : d - 1;
                var first = v.First(); long?[] tabN = isW ? bN : aN, tabNp = isW ? bNp : aNp, tabNorm = isW ? wn : cn;
                foreach (var (op, tab) in new[] { (Cl.Op.N, tabN), (Cl.Op.Np, tabNp) })
                {
                    var y = ApplyUpLong(cl, op, v);
                    long num = y.TryGetValue(first.Key, out var yv) ? yv : 0;
                    bool good = num % first.Value == 0; long lam = good ? num / first.Value : 0;
                    good = good && Prop(y, v, lam);
                    lock (lk) { if (!good) scalar = false; else if (tab[kv] == null) tab[kv] = lam; else if (tab[kv] != lam) scalar = false; }
                }
                long norm = 0; foreach (var (i, x) in v) norm += cl.GUp(i, true) * x * x;
                long gl = cl.PnU[K]; long ratio = norm * gl; // gl = +-1
                lock (lk) { if (tabNorm[kv] == null) tabNorm[kv] = ratio; else if (tabNorm[kv] != ratio) scalar = false; }
            }
        });
        t.Scalar = scalar;
        for (int k = 0; k <= 14; k++)
        {
            t.BN[k] = bN[k] ?? 0; t.BNp[k] = bNp[k] ?? 0; t.AN[k] = aN[k] ?? 0; t.ANp[k] = aNp[k] ?? 0; t.W[k] = wn[k] ?? 0; t.Cn[k] = cn[k] ?? 0;
            long dh = DimHook(14, k);
            // N and N' have no diagonal entries (j != b), so the trace on each degree vanishes
            if (dh > 0) { t.HN[k] = -((Q)Binom(14, k - 1) * t.BN[k] + (Q)Binom(14, k + 1) * t.AN[k]) / dh; t.HNp[k] = -((Q)Binom(14, k - 1) * t.BNp[k] + (Q)Binom(14, k + 1) * t.ANp[k]) / dh; }
        }
        // decomposition on every basis vector: M = h + (b-h) P_W + (a-h) P_C on degree k; symmetry of G M
        bool decomp = true, symU = true, symGl = true;
        Parallel.For(0, 14, Report.PO, b =>
        {
            bool dOk = true, sU = true, sG = true;
            for (int J = 0; J < Cl.NM; J++)
            {
                int idx = b * Cl.NM + J, k = Cl.Pop(J);
                foreach (var op in new[] { Cl.Op.N, Cl.Op.Np })
                {
                    Q h = op == Cl.Op.N ? t.HN[k] : t.HNp[k], bb = op == Cl.Op.N ? t.BN[k] : t.BNp[k], aa = op == Cl.Op.N ? t.AN[k] : t.ANp[k];
                    // expected image, scaled by den = denominator(h) * w_k * c_k
                    var exp = new Dictionary<int, Q> { [idx] = h };
                    if ((J >> b & 1) == 1)
                    {   // P_W e = (1/w_k) GL(K) G(e) Wcoef (W e_K), K = J - b
                        int K = J ^ 1 << b; var wv = WVec(cl, K);
                        Q f = (bb - h) * (Q)(cl.PnU[K] * cl.GUp(idx, true) * wv[idx]) / (Q)t.W[k];
                        foreach (var (i, x) in wv) exp[i] = (exp.TryGetValue(i, out var o) ? o : Q.Zero) + f * (Q)x;
                    }
                    else
                    {   // P_C e = (1/c_k) GL(K) G(e) Ccoef (C e_K), K = J + b
                        int K = J | 1 << b; var cv = CVec(cl, K);
                        Q f = (aa - h) * (Q)(cl.PnU[K] * cl.GUp(idx, true) * cv[idx]) / (Q)t.Cn[k];
                        foreach (var (i, x) in cv) exp[i] = (exp.TryGetValue(i, out var o) ? o : Q.Zero) + f * (Q)x;
                    }
                    var got = new Dictionary<int, long>();
                    cl.UpColumn(op, -1, idx, (r, x) => got[r] = x);
                    foreach (var (i, x) in exp) { long g = got.TryGetValue(i, out var gv) ? gv : 0; if (x != (Q)g) dOk = false; }
                    foreach (var (i, x) in got) if (x != 0 && !exp.ContainsKey(i)) dOk = false;
                    // symmetry: G(r) M[r,idx] == G(idx) M[idx,r]
                    foreach (var (r, x) in got)
                    {
                        int j = r / Cl.NM, J2 = r % Cl.NM;
                        long back = cl.G[b] * (op == Cl.Op.N ? cl.Nt(b, j)[J2] : cl.Npt(b, j)[J2]);
                        if (cl.GUp(r, true) * x != cl.GUp(idx, true) * back) sU = false;
                        if (cl.GUp(r, false) * x != cl.GUp(idx, false) * back) sG = false;
                    }
                }
            }
            lock (lk) { decomp &= dOk; symU &= sU; symGl &= sG; }
        });
        t.Decomp = decomp; t.SymU = symU; t.SymGl = symGl;
        return t;
    }

    public static Q ClosedN(string comp, int k) => comp switch
    {
        "hook" => -24 + 4 * (k % 2 == 0 ? 1 : -1) * (7 - k),
        "up" => k % 2 == 0 ? 4 * k * (k - 1) : 4 * k * (13 - k),
        _ => k % 2 == 0 ? 4 * (k - 1) * (14 - k) : 4 * (13 - k) * (14 - k),
    };
    public static Q ClosedNp(string comp, int k) => comp switch { "hook" => -48, "up" => 48 * k, _ => 48 * (14 - k) };

    public static OpTable SectionB(Report rep, (Cl cl, string name)[] insts)
    {
        var tabs = insts.Select(x => BuildTable(x.cl)).ToArray();
        for (int i = 0; i < insts.Length; i++) tabs[i].RefOk = ReferenceCheck(insts[i].cl, new[] { 0, 1 }, 11 + i);
        var t = tabs[0];
        rep.Check("B0-controls", tabs.All(x => x.T0Ok && x.RefOk),
            $"for {string.Join("; ", insts.Select(x => x.name))}: N T0 = 624 T0 and N' T0 = 624 T0: {tabs.All(x => x.T0Ok)}; fast operators N, N', sigma equal the reference dictionary-algebra computation of E3A(T0^t + t^T0), <T0,E3A(s^t+t^s)>, E3A(p^t) on 4 random sparse vectors each: {tabs.All(x => x.RefOk)}");
        rep.Check("B1-scalar-on-each-component-full-space", tabs.All(x => x.Scalar && x.Decomp),
            $"N and N' act as one scalar on the image of each of the two intertwiners Lambda^(k-1) -> V_k, Lambda^(k+1) -> V_k (all 16384 monomials): {tabs.All(x => x.Scalar)}; the identity M = h_k + (b_k - h_k) P_W + (a_k - h_k) P_C holds on every one of the 229376 basis vectors, with h_k fixed by the vanishing trace (N and N' have no diagonal entry): {tabs.All(x => x.Decomp)}. Since P_W, P_C are the G-orthogonal projectors on the two form-type components (Schur norms nonzero, supports disjoint), the operators are scalar on hook, Lambda^(k+1), Lambda^(k-1). [computed exactly on the full space, {insts.Length} conventions]");
        rep.Check("B2-g-symmetry", tabs.All(x => x.SymU && x.SymGl), $"G N and G N' symmetric for both real forms of the pairing, every entry: {tabs.All(x => x.SymU && x.SymGl)}");
        bool same = true, closed = true; var rows = new List<Dictionary<string, object>>(); var specH = new SortedDictionary<Q, long>(); var specN = new SortedDictionary<Q, long>(); long total = 0;
        for (int k = 0; k <= 14; k++)
        {
            foreach (var x in tabs) if (x.HN[k] != t.HN[k] || x.HNp[k] != t.HNp[k] || x.AN[k] != t.AN[k] || x.ANp[k] != t.ANp[k] || x.BN[k] != t.BN[k] || x.BNp[k] != t.BNp[k]) same = false;
            void Row(string comp, string label, long mult, Q n, Q np)
            {
                if (mult == 0) return;
                var h = (2 * n + np) / 3; total += mult;
                if (n != ClosedN(comp, k) || np != ClosedNp(comp, k)) closed = false;
                specH[h] = (specH.TryGetValue(h, out var o) ? o : 0) + mult; specN[n] = (specN.TryGetValue(n, out var o2) ? o2 : 0) + mult;
                rows.Add(new Dictionary<string, object> { ["cliffordDegree"] = k, ["component"] = label, ["multiplicity"] = mult, ["n"] = n.ToString(), ["nPrime"] = np.ToString(), ["h"] = h.ToString() });
            }
            Row("hook", $"hook H_{k}", DimHook(14, k), t.HN[k], t.HNp[k]);
            if (k <= 13) Row("up", $"Lambda^{k + 1}", Binom(14, k + 1), t.AN[k], t.ANp[k]);
            if (k >= 1) Row("down", $"Lambda^{k - 1}", Binom(14, k - 1), t.BN[k], t.BNp[k]);
        }
        rep.Table("algebraicOperatorTable", rows, true);
        rep.Check("B3-table-equals-closed-formulas", closed && total == Cl.DIM,
            $"hook: N = -24 + 4(-1)^k(7-k), N' = -48; Lambda^(k+1): N = 4k(k-1) (k even), 4k(13-k) (k odd), N' = 48k; Lambda^(k-1): N = 4(k-1)(14-k) (even), 4(13-k)(14-k) (odd), N' = 48(14-k): all 41 components agree: {closed}; multiplicities sum to {total}");
        var hookH = Enumerable.Range(1, 13).Select(k => t.HH(k) * Q.F(3, 8)).ToArray();
        var expHook = new long[] { -18, -7, -16, -9, -14, -11, -12, -13, -10, -15, -8, -17, -6 };
        bool hookOk = hookH.Select((q, i) => q == (Q)expHook[i]).All(x => x) && t.BH(1) == 624;
        rep.Check("B4-hessian-hook-values-and-scalar-mode", hookOk, $"H = (2N+N')/3 on hooks k=1..13 equals (8/3) * {{{string.Join(",", hookH.Select(q => q.ToString()))}}}; scalar mode (Lambda^0 in V_1): {t.BH(1)}");
        rep.Check("B5-independent-of-signature-and-eps", same, $"the six eigenvalue lists are identical for: {string.Join("; ", insts.Select(x => x.name))}: {same}");
        rep.Table("hessianSpectrum", specH.Select(kv => new Dictionary<string, object> { ["value"] = kv.Key.ToString(), ["multiplicity"] = kv.Value }).ToList(), true);
        rep.Table("equationFirstSpectrum", specN.Select(kv => new Dictionary<string, object> { ["value"] = kv.Key.ToString(), ["multiplicity"] = kv.Value }).ToList());
        var exp35 = "-48,-136/3,-128/3,-40,-112/3,-104/3,-32,-88/3,-80/3,-24,-64/3,-56/3,-16,0,16,112/3,48,64,272/3,96,128,400/3,160,176,560/3,208,224,704/3,240,832/3,336,400,1408/3,544,624";
        string got35 = string.Join(",", specH.Keys.Select(q => q.ToString()));
        // gauge images [T0, e_J] = 2 W e_J (|J| odd), 2 C e_J (|J| even)
        var cl = insts[0].cl; bool gaugeOk = true;
        for (int J = 1; J < Cl.NM; J++)
        {
            var v = new Dictionary<int, long>();
            for (int b = 0; b < 14; b++)
            {   // upper component g^bb [G_b, e_J]
                var alg0 = cl.SL(b, J); long l = alg0 * ((J >> b & 1) == 1 ? cl.Eps * cl.G[b] : 1);
                long sr = (Cl.Pop(J >> (b + 1)) & 1) == 0 ? 1 : -1; long r = sr * ((J >> b & 1) == 1 ? cl.Eps * cl.G[b] : 1);
                long d = cl.G[b] * (l - r); if (d != 0) v[b * Cl.NM + (J ^ 1 << b)] = d;
            }
            var e = Cl.Pop(J) % 2 == 1 ? WVec(cl, J) : CVec(cl, J);
            if (v.Count != e.Count || e.Any(kv => !v.TryGetValue(kv.Key, out var x) || x != 2 * kv.Value)) gaugeOk = false;
        }
        var gaugeRows = new List<Dictionary<string, object>>(); var gaugeEig = new SortedSet<Q>();
        for (int d = 1; d <= 14; d++)
        {
            int k = d % 2 == 1 ? d + 1 : d - 1; Q h = d % 2 == 1 ? t.BH(k) : t.AH(k); gaugeEig.Add(h);
            gaugeRows.Add(new Dictionary<string, object> { ["degreeOfParameter"] = d, ["landsIn"] = d % 2 == 1 ? $"Lambda^{d} in V_{k}" : $"Lambda^{d} in V_{k}", ["h"] = h.ToString() });
        }
        rep.Table("gaugeImages", gaugeRows);
        rep.Check("B6-invertibility-and-gauge-images", got35 == exp35 && gaugeOk && gaugeEig.Max < 312,
            $"M = n_E x0 (H - c) is invertible unless c is one of {specH.Count} rationals: {got35}. [T0, e_J] = 2 W e_J (|J| odd) or 2 C e_J (|J| even) for all 16383 non-scalar monomials: {gaugeOk}; so M [T0,e_J] = n_E x0 (h - c) [T0,e_J] with h in {{{string.Join(",", gaugeEig.Select(q => q.ToString()))}}}: the gauge images are in ker M only at those tuned c, all below 312 (never for eps = -1, where c > 312; for eps = +1 only at those values). The unqualified 'never' is true for generic c only.");
        return t;
    }

    // ------------------------------------------------------------------ C
    public sealed class BlockSet
    {
        public int[] Axes = Array.Empty<int>(); public int[] Shifts = Array.Empty<int>(); public int AMask;
        public int Size => 14 * Shifts.Length;
        public int Local(int K0, int idx) { int cls = Cl.ParityClass(idx) ^ K0; int pos = Array.IndexOf(Shifts, cls); if (pos < 0) throw new InvalidOperationException("outside block"); return pos * 14 + idx / Cl.NM; }
        public int Global(int K0, int loc) { int cls = K0 ^ Shifts[loc / 14]; int b = loc % 14; return b * Cl.NM + (cls ^ 1 << b); }
        public static BlockSet For(params int[] axes)
        {
            var sh = new List<int>();
            for (int s = 0; s < 1 << axes.Length; s++) { int m = 0; for (int i = 0; i < axes.Length; i++) if ((s >> i & 1) == 1) m |= 1 << axes[i]; sh.Add(m); }
            return new BlockSet { Axes = axes, Shifts = sh.ToArray(), AMask = sh[^1] };
        }
        public IEnumerable<int> Bases() { for (int K = 0; K < Cl.NM; K++) if ((K & AMask) == 0) yield return K; }
        public long[,] Matrix(Cl cl, int K0, Cl.Op op, int c, bool tilde)
        {
            int n = Size; var m = new long[n, n];
            for (int col = 0; col < n; col++)
            {
                int idx = Global(K0, col); int pc = Cl.DegOf(idx) & 1;
                cl.UpColumn(op, c, idx, (r, v) => { int pr = Cl.DegOf(r) & 1; m[Local(K0, r), col] += tilde && pr == 0 && pc == 1 ? -v : v; });
            }
            return m;
        }
        public (int pos, int neg) TypeOf(Cl cl, int K0) { int p = 0, n = 0; for (int a = 0; a < 14; a++) if ((K0 >> a & 1) == 1) { if (cl.G[a] > 0) p++; else n++; } return (p, n); }
        public Dictionary<(int, int), List<int>> Types(Cl cl) { var d = new Dictionary<(int, int), List<int>>(); foreach (int K in Bases()) { var t = TypeOf(cl, K); if (!d.TryGetValue(t, out var l)) d[t] = l = new(); l.Add(K); } return d; }
    }

    public static void SectionC(Report rep, Cl cl)
    {
        string tag = cl.Eps > 0 ? "eps-plus" : "eps-minus";
        // antisymmetry of G sigma, both forms, axes 0 and 1, every entry
        long bad = 0;
        foreach (int c in new[] { 0, 1 })
            Parallel.For(0, 14, Report.PO, b =>
            {
                long lb = 0;
                for (int J = 0; J < Cl.NM; J++)
                {
                    int idx = b * Cl.NM + J;
                    cl.UpColumn(Cl.Op.S, c, idx, (r, v) =>
                    {
                        int j = r / Cl.NM; long back = cl.G[b] * cl.St(c, b, j)[r % Cl.NM];
                        if (cl.GUp(r, true) * v != -cl.GUp(idx, true) * back || cl.GUp(r, false) * v != -cl.GUp(idx, false) * back) lb++;
                    });
                }
                Interlocked.Add(ref bad, lb);
            });
        var results = new List<Dictionary<string, object>>(); bool allOk = bad == 0;
        foreach (var (label, comps) in new[] { ("positive-norm p = theta_0", new (int ax, long v)[] { (0, 1) }), ("negative-norm p = theta_1", new (int ax, long v)[] { (1, 1) }), ("null p = theta_0 + theta_1", new (int ax, long v)[] { (0, 1), (1, 1) }) })
        {
            var bs = BlockSet.For(comps.Select(x => x.ax).ToArray()); var bases = bs.Bases().ToArray(); long rank = 0; long p2 = comps.Sum(x => cl.G[x.ax] * x.v * x.v);
            Parallel.ForEach(bases, Report.PO, K0 =>
            {
                int n = bs.Size; var m = new long[n, n];
                foreach (var (ax, v) in comps) { var s = bs.Matrix(cl, K0, Cl.Op.S, ax, false); for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] += v * s[i, j]; }
                Interlocked.Add(ref rank, XLA.RankExact(m));
            });
            // pure-gradient directions p (x) e_J are annihilated
            bool grad = true;
            if (comps.Length == 2)
                for (int J = 0; J < Cl.NM && grad; J++)
                {
                    var acc = new Dictionary<int, long>();
                    cl.UpColumn(Cl.Op.S, 0, 1 * Cl.NM + J, (r, v) => acc[r] = (acc.TryGetValue(r, out var o) ? o : 0) + v);
                    cl.UpColumn(Cl.Op.S, 1, 0 * Cl.NM + J, (r, v) => acc[r] = (acc.TryGetValue(r, out var o) ? o : 0) + v);
                    if (acc.Values.Any(x => x != 0)) grad = false;
                }
            bool ok = rank == 122850 && grad; allOk &= ok;
            results.Add(new Dictionary<string, object> { ["p"] = label, ["gOfPP"] = p2, ["blocks"] = bases.Length, ["blockSize"] = bs.Size, ["rank"] = rank, ["kernel"] = Cl.DIM - rank, ["kernelBeyondPureGradient"] = Cl.DIM - rank - Cl.NM, ["pureGradientAnnihilated"] = grad });
        }
        rep.Table(cl.Eps > 0 ? "symbolEpsPlus" : "symbolEpsMinus", results, true);
        rep.Check($"C1-symbol-antisymmetric-and-rank-{tag}", allOk,
            $"G sigma(theta_c) antisymmetric for both real forms, c = 0, 1 (violations {bad}); exact rank over Q, summed over ALL multi-parity blocks (8192 of size 28, 8192 of size 28, 4096 of size 56): {string.Join(", ", results.Select(r => r["rank"]))}; kernel {Cl.DIM - 122850}, of which pure gradients p (x) e_J 16384, beyond them {Cl.DIM - 122850 - Cl.NM}. [computed exactly; the three p are representatives of the three orbit types of nonzero covectors]");
    }
}
