using System.Numerics;
using P665;

namespace P666;

/// <summary>Sections D, F, G: the frozen pencil i sigma(p) + M in its real form (odd Clifford degrees times i).</summary>
public static class Frozen
{
    public sealed class Shell
    {
        public string Kind = ""; public int Index; public string Sub = ""; public long Mult; public int[] Degrees = Array.Empty<int>();
        public UPoly A = UPoly.Const(0), Bu = UPoly.Const(0);     // det of the sub-block = A(c) + Bu(c) u
        public Q[,] M = new Q[0, 0], S = new Q[0, 0]; public int[] Par = Array.Empty<int>();
        public string Label => $"{Kind} {(Kind == "hook" ? "H" : "Lambda^")}{Index}(W) [{Sub}; degrees {string.Join(",", Degrees)}]";
        public Q U(Q c) => -A.Eval(c) / Bu.Eval(c);
    }
    public sealed class Reduction
    {
        public List<Shell> Shells = new(); public List<(string Sector, string Sub, long Mult, Q Mu)> Algebraic = new();
        public bool Invariant = true, Consistent = true, NoMixing = true, DetStructure = true; public long Leftover, HookPairsChecked;
    }

    static long Binom(int n, int k) { if (k < 0 || k > n) return 0; long r = 1; for (int i = 0; i < k; i++) r = r * (n - i) / (i + 1); return r; }

    static Q[,]? Restrict(Func<Dictionary<int, Q>, Dictionary<int, Q>> op, List<Dictionary<int, Q>> vs)
    {
        int r = vs.Count; var imgs = vs.Select(op).ToList();
        var keys = new SortedSet<int>(); foreach (var v in vs) keys.UnionWith(v.Keys); foreach (var v in imgs) keys.UnionWith(v.Keys);
        var kl = keys.ToArray();
        Q[] Arr(Dictionary<int, Q> v) => kl.Select(k => v.TryGetValue(k, out var x) ? x : Q.Zero).ToArray();
        var basis = vs.Select(Arr).ToList(); var X = new Q[r, r];
        for (int i = 0; i < r; i++) { var c = Lin.Coordinates(basis, Arr(imgs[i])); if (c == null) return null; for (int j = 0; j < r; j++) X[j, i] = c[j]; }
        return X;
    }
    static bool Same(Q[,] a, Q[,] b) { if (a.GetLength(0) != b.GetLength(0)) return false; for (int i = 0; i < a.GetLength(0); i++) for (int j = 0; j < a.GetLength(1); j++) if (a[i, j] != b[i, j]) return false; return true; }
    static UPoly Det(UPoly[,] m)
    {
        int n = m.GetLength(0);
        if (n == 1) return m[0, 0];
        var acc = UPoly.Const(0);
        for (int j = 0; j < n; j++)
        {
            if (m[0, j].IsZero) continue;
            var sub = new UPoly[n - 1, n - 1];
            for (int i = 1; i < n; i++) { int cc = 0; for (int t = 0; t < n; t++) { if (t == j) continue; sub[i - 1, cc++] = m[i, t]; } }
            var term = m[0, j] * Det(sub);
            acc = (j & 1) == 0 ? acc + term : acc - term;
        }
        return acc;
    }
    static UPoly DetAt(Q[,] M, Q[,] S, Q s)
    {
        int n = M.GetLength(0); var m = new UPoly[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = UPoly.Linear(M[i, j] + s * S[i, j], i == j ? -Q.One : Q.Zero);
        return Det(m);
    }

    public static Reduction Reduce(Cl cl, int axis, bool theoryI, IEnumerable<Q> candidateEigenvalues)
    {
        var red = new Reduction(); var bs = Algebra.BlockSet.For(axis); var types = bs.Types(cl);
        const int NM = Cl.NM;
        Dictionary<int, Q> LeftC(Dictionary<int, Q> v) => v.ToDictionary(kv => (kv.Key / NM) * NM + ((kv.Key % NM) | 1 << axis), kv => kv.Value * (Q)cl.SL(axis, kv.Key % NM));
        Dictionary<int, Q> OpS(Dictionary<int, Q> v) => cl.ApplyUp(Cl.Op.S, axis, v);
        Dictionary<int, Q> OpN(Dictionary<int, Q> v) => cl.ApplyUp(Cl.Op.N, -1, v);
        Dictionary<int, Q> OpNp(Dictionary<int, Q> v) => cl.ApplyUp(Cl.Op.Np, -1, v);
        var formred = new SortedDictionary<int, (int[] deg, Q[,] XS, Q[,] XN, Q[,] XNp)>();
        var hookred = new SortedDictionary<int, (Q[,] XS, Q[,] XN, Q[,] XNp)>();
        foreach (var (_, list) in types.OrderBy(kv => kv.Key))
        {
            int K = list[0], m = Cl.Pop(K);
            var vw = new Dictionary<int, Q>(); var vc = new Dictionary<int, Q>();
            for (int j = 0; j < 14; j++)
            {
                if (j != axis && (K >> j & 1) == 0) vw[j * NM + (K | 1 << j)] = (Q)(cl.G[j] * cl.SL(j, K));
                if ((K >> j & 1) == 1) vc[j * NM + (K ^ 1 << j)] = (Q)(cl.Eps * cl.SL(j, K));
            }
            var v6 = new Dictionary<int, Q> { [axis * NM + K] = Q.One };
            var vs = new List<Dictionary<int, Q>>(); var degs = new List<int>();
            if (vw.Count > 0) { vs.Add(vw); degs.Add(m + 1); }
            if (vc.Count > 0) { vs.Add(vc); degs.Add(m - 1); }
            vs.Add(v6); degs.Add(m);
            if (vw.Count > 0) { vs.Add(LeftC(vw)); degs.Add(m + 2); }
            if (vc.Count > 0) { vs.Add(LeftC(vc)); degs.Add(m); }
            vs.Add(LeftC(v6)); degs.Add(m + 1);
            var XS = Restrict(OpS, vs); var XN = Restrict(OpN, vs); var XNp = Restrict(OpNp, vs);
            if (XS == null || XN == null || XNp == null) { red.Invariant = false; continue; }
            if (formred.TryGetValue(m, out var old)) { if (!old.deg.SequenceEqual(degs) || !Same(old.XS, XS) || !Same(old.XN, XN) || !Same(old.XNp, XNp)) red.Consistent = false; }
            else formred[m] = (degs.ToArray(), XS, XN, XNp);
            // hook pairs: every pair of coordinates of the two form vectors
            foreach (var (src, k) in new[] { (vw, m + 1), (vc, m - 1) })
            {
                var keys = src.Keys.OrderBy(x => x).ToArray();
                for (int a = 0; a < keys.Length; a++) for (int b = a + 1; b < keys.Length; b++)
                    {
                        int i1 = keys[a], i2 = keys[b];
                        var h = new Dictionary<int, Q> { [i1] = (Q)cl.GUp(i2, true) * src[i2], [i2] = -(Q)cl.GUp(i1, true) * src[i1] };
                        var pair = new List<Dictionary<int, Q>> { h, LeftC(h) };
                        var hS = Restrict(OpS, pair); var hN = Restrict(OpN, pair); var hNp = Restrict(OpNp, pair);
                        red.HookPairsChecked++;
                        if (hS == null || hN == null || hNp == null) { red.Invariant = false; continue; }
                        if (hookred.TryGetValue(k, out var oh)) { if (!Same(oh.XS, hS) || !Same(oh.XN, hN) || !Same(oh.XNp, hNp)) red.Consistent = false; }
                        else hookred[k] = (hS, hN, hNp);
                    }
            }
        }
        long gax = cl.G[axis]; var cands = candidateEigenvalues.ToArray();
        void Process(string kind, int index, long mult, int[] degs, Q[,] XS, Q[,] XN, Q[,] XNp)
        {
            int n = degs.Length; var M = new Q[n, n]; var St = new Q[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
                {
                    M[i, j] = theoryI ? (2 * XN[i, j] + XNp[i, j]) / 3 : XN[i, j];
                    St[i, j] = degs[i] % 2 == 0 && degs[j] % 2 == 1 ? -XS[i, j] : XS[i, j];
                    if (Cl.InK(degs[i]) != Cl.InK(degs[j]) && (!M[i, j].IsZero || !St[i, j].IsZero)) red.NoMixing = false;
                }
            foreach (bool inK in new[] { true, false })
            {
                var ii = Enumerable.Range(0, n).Where(i => Cl.InK(degs[i]) == inK).ToArray(); if (ii.Length == 0) continue;
                int q = ii.Length; var Ms = new Q[q, q]; var Ss = new Q[q, q];
                for (int i = 0; i < q; i++) for (int j = 0; j < q; j++) { Ms[i, j] = M[ii[i], ii[j]]; Ss[i, j] = St[ii[i], ii[j]]; }
                var A = DetAt(Ms, Ss, 0); var d1 = DetAt(Ms, Ss, 1); var B = d1 - A;
                if (!DetAt(Ms, Ss, -1).Same(d1) || !DetAt(Ms, Ss, 2).Same(A + (Q)4 * B) || !DetAt(Ms, Ss, 3).Same(A + (Q)9 * B)) red.DetStructure = false;
                string sub = inK ? "k" : "p"; var sd = ii.Select(i => degs[i]).ToArray();
                if (!B.IsZero)
                {
                    red.Shells.Add(new Shell { Kind = kind, Index = index, Sub = sub, Mult = mult, Degrees = sd, A = A, Bu = (Q)gax * B, M = Ms, S = Ss, Par = sd.Select(d => d % 2).ToArray() });
                    red.Leftover += mult * (q - 2);
                }
                else
                {
                    var rest = A;
                    foreach (var mu in cands)
                        while (rest.Deg > 0 && rest.Eval(mu).IsZero) { rest = UPoly.DivRem(rest, UPoly.Linear(-mu, 1)).Quo; red.Algebraic.Add(($"{kind} {index} [degrees {string.Join(",", sd)}]", sub, mult, mu)); }
                    if (rest.Deg > 0) red.DetStructure = false;
                    red.Leftover += mult * q;
                }
            }
        }
        foreach (var (k, h) in hookred) Process("hook", k, Algebra.DimHook(13, k), new[] { k, k + 1 }, h.XS, h.XN, h.XNp);
        foreach (var (m, f) in formred) Process("form", m, Binom(13, m), f.deg, f.XS, f.XN, f.XNp);
        return red;
    }

    // ---------------- exploration's closed forms (theory I, eps = +1): f = lead * prod (c - root) / c^(#roots - 2)
    public static readonly (string kind, int idx, string sub, long mult, string lead, string roots)[] Expected =
    {
        ("hook", 1, "k", 90, "-1/4", "-48,-56/3"), ("hook", 3, "p", 2925, "-1/4", "-24,-128/3"), ("hook", 5, "k", 14300, "-1/4", "-88/3,-112/3"),
        ("hook", 7, "p", 19305, "-1/4", "-32,-104/3"), ("hook", 9, "k", 7722, "-1/4", "-40,-80/3"), ("hook", 11, "p", 715, "-1/4", "-64/3,-136/3"),
        ("form", 0, "k", 1, "-1/576", "624,224,-48"), ("form", 1, "k", 13, "-1/48", "224,48,-48,-56/3"), ("form", 1, "p", 13, "-1/48", "0,1408/3"),
        ("form", 2, "k", 78, "-1/4", "48,112/3,-56/3"), ("form", 2, "p", 78, "-1/400", "240,1408/3,-128/3"), ("form", 3, "k", 286, "-1/120", "336,112/3"),
        ("form", 3, "p", 286, "-1/120", "240,128,-24,-128/3"), ("form", 4, "k", 715, "-1/256", "336,704/3,-112/3"), ("form", 4, "p", 715, "-1/36", "128,96,-24"),
        ("form", 5, "k", 1287, "-1/160", "704/3,560/3,-88/3,-112/3"), ("form", 5, "p", 1287, "-1/160", "224,96"), ("form", 6, "k", 1716, "-1/100", "176,560/3,-88/3"),
        ("form", 6, "p", 1716, "-1/144", "224,208,-32"), ("form", 7, "k", 1716, "-1/168", "176,400/3"), ("form", 7, "p", 1716, "-1/168", "224,208,-32,-104/3"),
        ("form", 8, "k", 1287, "-1/64", "160,400/3,-80/3"), ("form", 8, "p", 1287, "-1/196", "224,832/3,-104/3"), ("form", 9, "k", 715, "-1/144", "240,160,-40,-80/3"),
        ("form", 9, "p", 715, "-1/144", "64,832/3"), ("form", 10, "k", 286, "-1/324", "400,240,-40"), ("form", 10, "p", 286, "-1/16", "64,272/3,-64/3"),
        ("form", 11, "k", 78, "-1/88", "400,16"), ("form", 11, "p", 78, "-1/88", "704/3,272/3,-64/3,-136/3"), ("form", 12, "p", 13, "-1/484", "544,704/3,-136/3"),
    };
    public static Q ParseQ(string s) { var p = s.Split('/'); return p.Length == 1 ? new Q(BigInteger.Parse(p[0]), 1) : new Q(BigInteger.Parse(p[0]), BigInteger.Parse(p[1])); }

    /// <summary>Own factorisation of a shell function: lead, numerator roots, pole order at c = 0 (null if not of that shape).</summary>
    public static (Q lead, List<Q> roots, int pole)? Factor(Shell s, IEnumerable<Q> candidates)
    {
        var g = UPoly.Gcd(s.A, s.Bu); var num = UPoly.DivRem(-s.A, g).Quo; var den = UPoly.DivRem(s.Bu, g).Quo;
        int pole = 0; while (den.Deg > 0 && den.C[0].IsZero) { den = new UPoly(den.C.Skip(1)); pole++; }
        if (den.Deg != 0) return null;
        var roots = new List<Q>(); var rest = num;
        foreach (var mu in candidates) while (rest.Deg > 0 && rest.Eval(mu).IsZero) { rest = UPoly.DivRem(rest, UPoly.Linear(-mu, 1)).Quo; roots.Add(mu); }
        if (rest.Deg != 0) return null;
        return (rest.C[0] / den.C[0], roots, pole);
    }
    public static string FormStr((Q lead, List<Q> roots, int pole) f) => $"({f.lead})" + string.Concat(f.roots.Select(r => r.Sign >= 0 ? $"(c-{r})" : $"(c+{-r})")) + (f.pole > 0 ? $"/c^{f.pole}" : "");

    // ---------------- brute force on full 28-dimensional blocks
    public sealed class Block28
    {
        public int K0; public long Mult; public long[,] M3 = new long[0, 0], St = new long[0, 0]; public long[] Gu = Array.Empty<long>(); public int[] Deg = Array.Empty<int>(); public int NegParity;
        public int[] ClassIdx(bool inK) => Enumerable.Range(0, 28).Where(i => Cl.InK(Deg[i]) == inK).OrderBy(i => Deg[i] % 2).ToArray();
    }
    public static List<Block28> Blocks28(Cl cl, int axis, bool theoryI, bool allBlocks = false)
    {
        var bs = Algebra.BlockSet.For(axis); var res = new List<Block28>();
        var work = allBlocks ? bs.Bases().Select(K => (K, 1L)).ToList() : bs.Types(cl).OrderBy(kv => kv.Key).Select(kv => (kv.Value[0], (long)kv.Value.Count)).ToList();
        var arr = new Block28[work.Count];
        Parallel.For(0, work.Count, Report.PO, w =>
        {
            int K0 = work[w].Item1; var n = bs.Matrix(cl, K0, Cl.Op.N, -1, false); var np = bs.Matrix(cl, K0, Cl.Op.Np, -1, false);
            var b = new Block28 { K0 = K0, Mult = work[w].Item2, St = bs.Matrix(cl, K0, Cl.Op.S, axis, true), M3 = new long[28, 28], Gu = new long[28], Deg = new int[28] };
            for (int i = 0; i < 28; i++) { int g = bs.Global(K0, i); b.Gu[i] = cl.GUp(g, true); b.Deg[i] = Cl.DegOf(g); for (int j = 0; j < 28; j++) b.M3[i, j] = theoryI ? 2 * n[i, j] + np[i, j] : 3 * n[i, j]; }
            int neg = 0; for (int a = 0; a < 14; a++) if ((K0 >> a & 1) == 1 && cl.G[a] < 0) neg++;
            b.NegParity = neg & 1; arr[w] = b;
        });
        res.AddRange(arr);
        return res;
    }
    /// <summary>Symmetric integer pencil H(s2) = sd*H0 + sn*H1 on the index set idx (s2 = sn/sd = square of the modulus of p
    /// along the axis): a positive multiple of diag(s2 G_e, G_o) [[M_ee - c, S_eo],[s2 S_oe, M_oo - c]].</summary>
    public static (BigInteger[,] H, BigInteger[,] H1) Pencil(Block28 b, int[] idx, Q c, Q s2)
    {
        int n = idx.Length; var H = new BigInteger[n, n]; var H1 = new BigInteger[n, n];
        BigInteger cn = c.N, cd = c.D, sn = s2.N, sd = s2.D;
        for (int x = 0; x < n; x++) for (int y = 0; y < n; y++)
            {
                int i = idx[x], j = idx[y]; bool ei = b.Deg[i] % 2 == 0, ej = b.Deg[j] % 2 == 0;
                BigInteger mi = cd * b.M3[i, j] - (i == j ? 3 * cn : BigInteger.Zero), st = 3 * cd * b.St[i, j];
                if (ei != ej && b.M3[i, j] != 0 || ei == ej && b.St[i, j] != 0) throw new InvalidOperationException("parity structure violated");
                BigInteger h1 = ei && ej ? mi : ei != ej ? st : BigInteger.Zero, h0 = !ei && !ej ? mi : BigInteger.Zero;
                H1[x, y] = b.Gu[i] * h1; H[x, y] = b.Gu[i] * (sd * h0 + sn * h1);
            }
        for (int x = 0; x < n; x++) for (int y = 0; y < x; y++) if (H[x, y] != H[y, x] || H1[x, y] != H1[y, x]) throw new InvalidOperationException("pencil not symmetric");
        return (H, H1);
    }
    static bool FullRankMod(BigInteger[,] m)
    {
        int n = m.GetLength(0); uint p = XLA.Primes[0]; var a = new ulong[n][];
        for (int i = 0; i < n; i++) { a[i] = new ulong[n]; for (int j = 0; j < n; j++) a[i][j] = XLA.ModOf(m[i, j], p); }
        return XLA.RankMod(a, n, p) == n;
    }
    public static int NullityExact(BigInteger[,] m) => FullRankMod(m) ? 0 : m.GetLength(0) - XLA.RankBig(m);

    public sealed class ShellSample { public int Shell; public Q U; public long KerPos, KerNeg; public long Pos, Neg, Zero; public bool ParityRule = true; public long EvenStates, OddStates; }
    public sealed class Sample { public Q C; public List<ShellSample> Shells = new(); public long RankSoe, SumKernelAxisPos; public bool Complete; }

    /// <summary>At the coupling c: exact kernel of the pencil at every shell value on both axes (all 110 block types,
    /// k and p parts separately), and the inertia of the derivative form on the kernel on the axis with real p.</summary>
    public static Sample BruteSample(Cl cl, List<Block28>[] blocks, Reduction red, Q c)
    {
        var smp = new Sample { C = c };
        for (int i = 0; i < red.Shells.Count; i++) smp.Shells.Add(new ShellSample { Shell = i, U = red.Shells[i].U(c) });
        object lk = new(); bool complete = true;
        for (int ax = 0; ax < 2; ax++)
        {
            long gax = cl.G[ax]; int axl = ax;
            Parallel.ForEach(blocks[ax], Report.PO, b =>
            {
                foreach (bool inK in new[] { true, false })
                {
                    var idx = b.ClassIdx(inK); if (idx.Length == 0) continue;
                    string sub = inK ? "k" : "p"; int ne = idx.Count(i => b.Deg[i] % 2 == 0);
                    // exact rank of the odd-to-even part of the symbol on this class
                    var soe = new long[ne, idx.Length - ne];
                    for (int x = 0; x < ne; x++) for (int y = ne; y < idx.Length; y++) soe[x, y - ne] = b.St[idx[x], idx[y]];
                    int rk = ne == 0 || ne == idx.Length ? 0 : XLA.RankExact(soe); long sumKer = 0;
                    foreach (var grp in smp.Shells.Where(s => red.Shells[s.Shell].Sub == sub).GroupBy(s => s.U))
                    {
                        Q u = grp.Key; Q s2 = u * (Q)gax;
                        var (H, H1) = Pencil(b, idx, c, s2);
                        if (FullRankMod(H)) continue;
                        var ker = XLA.Nullspace(H); int d = ker.Count; if (d == 0) continue;
                        sumKer += d;
                        (int Pos, int Neg, int Zero) ine = (0, 0, 0);
                        if (s2.Sign > 0)
                        {
                            var R = new BigInteger[d, d];
                            for (int x = 0; x < d; x++) for (int y = 0; y < d; y++) { BigInteger acc = BigInteger.Zero; for (int i = 0; i < idx.Length; i++) { if (ker[x][i].IsZero) continue; BigInteger row = BigInteger.Zero; for (int j = 0; j < idx.Length; j++) if (!H1[i, j].IsZero && !ker[y][j].IsZero) row += H1[i, j] * ker[y][j]; acc += ker[x][i] * row; } R[x, y] = acc; }
                            ine = XLA.Inertia(R); if (gax < 0) ine = (ine.Neg, ine.Pos, ine.Zero);
                        }
                        lock (lk)
                        {
                            // a common value of u shared by several shells of the same class is attributed to the first; totals are unaffected
                            var tgt = grp.First();
                            if (axl == 0) tgt.KerPos += d * b.Mult; else tgt.KerNeg += d * b.Mult;
                            if (s2.Sign > 0)
                            {
                                tgt.Pos += ine.Pos * b.Mult; tgt.Neg += ine.Neg * b.Mult; tgt.Zero += ine.Zero * b.Mult;
                                bool rule = b.NegParity == 0 ? ine.Neg == 0 && ine.Zero == 0 : ine.Pos == 0 && ine.Zero == 0;
                                if (!rule) tgt.ParityRule = false;
                                if (b.NegParity == 0) tgt.EvenStates += d * b.Mult; else tgt.OddStates += d * b.Mult;
                            }
                        }
                    }
                    lock (lk) { if (axl == 0) { smp.RankSoe += rk * b.Mult; smp.SumKernelAxisPos += sumKer * b.Mult; } if (sumKer != rk) complete = false; }
                }
            });
        }
        smp.Complete = complete;
        return smp;
    }

    /// <summary>Dimension of the kernel of the pencil at a generic non-null p (u = s2 * g_axis), summed over all blocks; exact.</summary>
    public static long GenericKernel(List<Block28> blocks, Q c, Q s2)
    {
        long tot = 0;
        Parallel.ForEach(blocks, Report.PO, b =>
        {
            long loc = 0;
            foreach (bool inK in new[] { true, false }) { var idx = b.ClassIdx(inK); if (idx.Length == 0) continue; loc += NullityExact(Pencil(b, idx, c, s2).H); }
            Interlocked.Add(ref tot, loc * b.Mult);
        });
        return tot;
    }

    // ---------------- 56-dimensional blocks for null p
    public sealed class Block56 { public long Mult; public long[,] M3 = new long[0, 0], St0 = new long[0, 0], St1 = new long[0, 0], R0 = new long[0, 0], R1 = new long[0, 0]; public long[] Gu = Array.Empty<long>(); }
    public static List<Block56> Blocks56(Cl cl)
    {
        var bs = Algebra.BlockSet.For(0, 1); var res = new List<Block56>();
        foreach (var (_, list) in bs.Types(cl).OrderBy(kv => kv.Key))
        {
            int K0 = list[0]; var n = bs.Matrix(cl, K0, Cl.Op.N, -1, false); var np = bs.Matrix(cl, K0, Cl.Op.Np, -1, false);
            var b = new Block56 { Mult = list.Count, St0 = bs.Matrix(cl, K0, Cl.Op.S, 0, true), St1 = bs.Matrix(cl, K0, Cl.Op.S, 1, true), R0 = bs.Matrix(cl, K0, Cl.Op.S, 0, false), R1 = bs.Matrix(cl, K0, Cl.Op.S, 1, false), M3 = new long[56, 56], Gu = new long[56] };
            for (int i = 0; i < 56; i++) { b.Gu[i] = cl.GUp(bs.Global(K0, i), true); for (int j = 0; j < 56; j++) b.M3[i, j] = 2 * n[i, j] + np[i, j]; }
            res.Add(b);
        }
        return res;
    }
    /// <summary>6 cd (M - c + ((u+1)/2) S0 + ((u-1)/2) S1) at u = 0, and S0 + S1 (twice the derivative in u).</summary>
    static (BigInteger[,] P0, BigInteger[,] P1) NullPencil(Block56 b, Q c)
    {
        var P0 = new BigInteger[56, 56]; var P1 = new BigInteger[56, 56];
        for (int i = 0; i < 56; i++) for (int j = 0; j < 56; j++)
            {
                P0[i, j] = 2 * c.D * b.M3[i, j] - (i == j ? 6 * c.N : BigInteger.Zero) + 3 * c.D * (b.St0[i, j] - b.St1[i, j]);
                P1[i, j] = b.St0[i, j] + b.St1[i, j];
            }
        return (P0, P1);
    }
    public static bool NullConeKernelZero(List<Block56> blocks, Q c) => blocks.AsParallel().WithDegreeOfParallelism(Report.Threads).All(b => FullRankMod(NullPencil(b, c).P0));

    public static (long Kernel, long Leaders, long LeadersAnnihilatedBySymbol, bool Symmetric) NullConeChains(List<Block56> blocks, Q c)
    {
        long ker = 0, lead = 0, ann = 0; bool sym = true; object lk = new();
        Parallel.ForEach(blocks, Report.PO, b =>
        {
            var (P0, P1) = NullPencil(b, c);
            bool s = true;
            for (int i = 0; i < 56 && s; i++) for (int j = 0; j < i; j++) if (b.Gu[i] * P0[i, j] != b.Gu[j] * P0[j, i] || b.Gu[i] * P1[i, j] != b.Gu[j] * P1[j, i]) { s = false; break; }
            var K1 = XLA.Nullspace(P0); int k = K1.Count; long l = 0, a = 0;
            if (k > 0)
            {
                // leaders: t in ker P0 with P1 t in Im P0  <=>  radical of the form K1^T G P1 K1 (left kernel of P0 = G ker P0)
                var PK = K1.Select(v => { var w = new BigInteger[56]; for (int i = 0; i < 56; i++) { BigInteger acc = BigInteger.Zero; for (int j = 0; j < 56; j++) if (!P1[i, j].IsZero && !v[j].IsZero) acc += P1[i, j] * v[j]; w[i] = b.Gu[i] * acc; } return w; }).ToList();
                var T = new BigInteger[k, k];
                for (int x = 0; x < k; x++) for (int y = 0; y < k; y++) { BigInteger acc = BigInteger.Zero; for (int i = 0; i < 56; i++) acc += K1[x][i] * PK[y][i]; T[x, y] = acc; }
                var coef = XLA.Nullspace(T); l = coef.Count;
                if (l > 0)
                {
                    var img = new BigInteger[56, (int)l];
                    for (int q = 0; q < l; q++)
                    {
                        var v = new BigInteger[56]; for (int x = 0; x < k; x++) if (!coef[q][x].IsZero) for (int i = 0; i < 56; i++) v[i] += coef[q][x] * K1[x][i];
                        for (int i = 0; i < 56; i++) { BigInteger acc = BigInteger.Zero; for (int j = 0; j < 56; j++) { long sg = b.R0[i, j] - b.R1[i, j]; if (sg != 0 && !v[j].IsZero) acc += sg * v[j]; } img[i, q] = acc; }
                    }
                    a = l - XLA.RankBig(img);
                }
            }
            lock (lk) { ker += k * b.Mult; lead += l * b.Mult; ann += a * b.Mult; sym &= s; }
        });
        return (ker, lead, ann, sym);
    }
}
