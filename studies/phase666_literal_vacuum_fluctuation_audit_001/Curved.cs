using System.Numerics;
using P665;

namespace P666;

/// <summary>Section E: the exactly solvable sector on the curved background at lambda = 1/5 (L = 1):
/// parallel modes, and modes homogeneous under the unimodular affine group.</summary>
public static class Curved
{
    const int NAX = Cl.NAX, NM = Cl.NM, DIM = Cl.DIM;

    public sealed class Geom
    {
        public long[] G = new long[NAX]; public Q[] Sc = new Q[NAX];
        public Q[][,] Lam = new Q[NAX][,]; public Q[][,] K = new Q[6][,]; public Q[,][,] R = new Q[NAX, NAX][,];
        public int[] W = new int[NAX], FType = new int[NAX]; public bool SoOk = true; public string[] Names = new string[NAX];
        public Geom()
        {
            var aff = new Aff(4); var hom = new Hom<Q>(aff, Q.One, Q.F(1, 5), Q.One);
            for (int a = 0; a < NAX; a++) Sc[a] = a == 13 ? Q.F(5, 4) : Q.One;
            for (int a = 0; a < NAX; a++)
            {
                var g = hom.G[a] * Sc[a] * Sc[a]; if (!g.D.IsOne) throw new InvalidOperationException("Gram not integral"); G[a] = (long)g.N;
                char kd = aff.Kind[a]; var ix = aff.Idx[a];
                W[a] = kd == 'e' ? 1 << ix.i : kd == 'S' ? (1 << ix.i) | (1 << ix.j) : 0; FType[a] = kd == 'e' ? 0 : kd == 'I' ? 2 : 1;
                Names[a] = kd == 'e' ? $"e{ix.i}" : kd == 'S' ? $"S{ix.i}{ix.j}" : kd == 'D' ? $"D{ix.i}" : "I'";
            }
            Q[,] Conj(Q[,] A, Q f) { var m = new Q[NAX, NAX]; for (int c = 0; c < NAX; c++) for (int b = 0; b < NAX; b++) m[c, b] = f * A[c, b] * Sc[b] / Sc[c]; return m; }
            for (int a = 0; a < NAX; a++) Lam[a] = Conj(hom.Lam[a], Sc[a]);
            for (int k = 0; k < 6; k++) K[k] = Conj(hom.Adh[k], Q.One);
            for (int a = 0; a < NAX; a++) for (int b = 0; b < NAX; b++) R[a, b] = Conj(hom.R[a, b], Sc[a] * Sc[b]);
            foreach (var A in K.Concat(Lam)) for (int c = 0; c < NAX; c++) for (int b = 0; b < NAX; b++) if (!((Q)G[c] * A[c, b] + (Q)G[b] * A[b, c]).IsZero) SoOk = false;
        }
        public static (long[,] A, long D) IntScaled(Q[,] A)
        {
            BigInteger d = BigInteger.One; foreach (var q in A) d = d * q.D / BigInteger.GreatestCommonDivisor(d, q.D);
            var m = new long[NAX, NAX]; for (int i = 0; i < NAX; i++) for (int j = 0; j < NAX; j++) m[i, j] = (long)(A[i, j].N * (d / A[i, j].D));
            return (m, (long)d);
        }
    }

    /// <summary>Column idx of rho(A) on V: rho(A)(theta_b (x) X) = theta_b (x) [s(A),X] + sum_c A^c_b theta_c (x) X.</summary>
    public static void RhoColumn(long[,] A, int idx, Action<int, long> emit)
    {
        int b = idx / NM, J = idx % NM;
        for (int c = 0; c < NAX; c++) if (A[c, b] != 0) emit(c * NM + J, A[c, b]);
        for (int c = 0; c < NAX; c++)
        {
            if ((J >> c & 1) == 0) continue;
            for (int d = 0; d < NAX; d++)
            {
                if ((J >> d & 1) == 1 || A[d, c] == 0) continue;
                int lo = Math.Min(c, d), hi = Math.Max(c, d); int between = ((1 << hi) - 1) & ~((1 << (lo + 1)) - 1);
                long sgn = (Cl.Pop(J & between) & 1) == 0 ? 1 : -1;
                emit(b * NM + (J ^ 1 << c ^ 1 << d), sgn * A[d, c]);
            }
        }
    }
    public sealed class SVec { public int[] Idx = Array.Empty<int>(); public long[] Val = Array.Empty<long>(); public int Deg, Cls; }
    static Dictionary<int, long> Rho(long[,] A, IEnumerable<(int idx, long v)> vec)
    {
        var res = new Dictionary<int, long>();
        foreach (var (i, v) in vec) RhoColumn(A, i, (r, x) => { long nv = checked((res.TryGetValue(r, out var o) ? o : 0) + v * x); if (nv == 0) res.Remove(r); else res[r] = nv; });
        return res;
    }
    static IEnumerable<(int, long)> Items(SVec v) { for (int i = 0; i < v.Idx.Length; i++) yield return (v.Idx[i], v.Val[i]); }

    public sealed class Invariants
    {
        public List<SVec> T = new(); public int UpperBound, Failures, CandidateDim, BlockCount, LargestBlock; public int[] ByDegree = new int[15]; public int Class0, Class15, OtherClass;
        public List<long[]> C23 = new(); public int UpperBound23, Failures23; public int[] Deg23 = Array.Empty<int>();
    }

    public static Invariants FindInvariants(Geom geo)
    {
        var inv = new Invariants(); uint p = XLA.Primes[0];
        var Kint = geo.K.Select(k => Geom.IntScaled(k).A).ToArray(); var Xint = Enumerable.Range(0, 4).Select(m => Geom.IntScaled(geo.Lam[m]).A).ToArray();
        // labels
        var wJ = new int[NM]; var triJ = new int[NM];
        for (int J = 0; J < NM; J++) { int w = 0, da = 0, db = 0, dc = 0; for (int a = 0; a < NAX; a++) if ((J >> a & 1) == 1) { w ^= geo.W[a]; if (a < 4) da++; else if (a < 13) db++; else dc++; } wJ[J] = w; triJ[J] = (da * 10 + db) * 2 + dc; }
        var groups = new Dictionary<int, List<int>>();
        for (int idx = 0; idx < DIM; idx++)
        {
            int b = idx / NM, J = idx % NM; int w = wJ[J] ^ geo.W[b]; int ws = w >> 1 & 7;
            if (ws != 0 && ws != 7) continue;       // invariance under rotations by pi in the three spatial planes
            inv.CandidateDim++;
            int key = (geo.FType[b] * 100 + triJ[J]) * 16 + w;
            if (!groups.TryGetValue(key, out var l)) groups[key] = l = new(); l.Add(idx);
        }
        inv.BlockCount = groups.Count; inv.LargestBlock = groups.Values.Max(l => l.Count);
        var gens = new[] { Kint[0], Kint[3], Kint[5] };
        var found = new List<SVec>[groups.Count]; var ubs = new int[groups.Count]; var fails = new int[groups.Count]; var keys = groups.Keys.OrderBy(x => x).ToArray();
        Parallel.For(0, keys.Length, Report.PO, gi =>
        {
            var cols = groups[keys[gi]].ToArray(); int n = cols.Length; var rowMap = new Dictionary<long, int>(); var rows = new List<ulong[]>();
            for (int g = 0; g < 3; g++)
                for (int c = 0; c < n; c++)
                {
                    int cc = c; int gg = g;
                    RhoColumn(gens[g], cols[c], (r, v) =>
                    {
                        long rk = (long)gg * DIM + r;
                        if (!rowMap.TryGetValue(rk, out int ri)) { ri = rows.Count; rowMap[rk] = ri; rows.Add(new ulong[n]); }
                        rows[ri][cc] = (rows[ri][cc] + (ulong)((v % p + p) % p)) % p;
                    });
                }
            var a = rows.ToArray(); var piv = XLA.RrefMod(ref a, n, p); var isPiv = new bool[n]; foreach (int c in piv) isPiv[c] = true;
            var list = new List<SVec>(); int ub = 0, fl = 0;
            for (int f = 0; f < n; f++)
            {
                if (isPiv[f]) continue; ub++;
                var x = new Q?[n]; x[f] = Q.One; bool ok = true;
                for (int i = 0; i < piv.Length && ok; i++) { var q = XLA.RatRec((p - a[i][f]) % p, p); if (q == null) ok = false; else x[piv[i]] = q; }
                if (!ok) { fl++; continue; }
                BigInteger den = BigInteger.One; foreach (var q in x) if (q != null) den = den * q.Value.D / BigInteger.GreatestCommonDivisor(den, q.Value.D);
                var ids = new List<int>(); var vals = new List<long>();
                for (int c = 0; c < n; c++) if (x[c] != null && !x[c]!.Value.IsZero) { ids.Add(cols[c]); vals.Add((long)(x[c]!.Value.N * (den / x[c]!.Value.D))); }
                var sv = new SVec { Idx = ids.ToArray(), Val = vals.ToArray(), Deg = Cl.DegOf(cols[0]), Cls = wJ[cols[0] % NM] ^ geo.W[cols[0] / NM] };
                if (Kint.Any(k => Rho(k, Items(sv)).Count != 0)) { fl++; continue; }      // exact verification, all six generators
                list.Add(sv);
            }
            found[gi] = list; ubs[gi] = ub; fails[gi] = fl;
        });
        foreach (var l in found) inv.T.AddRange(l);
        inv.UpperBound = ubs.Sum(); inv.Failures = fails.Sum();
        foreach (var v in inv.T) { inv.ByDegree[v.Deg]++; if (v.Cls == 0) inv.Class0++; else if (v.Cls == 15) inv.Class15++; else inv.OtherClass++; }
        // parallel tensors: kernel of rho(X_0) on the invariants, degree by degree; verified with all four X_m
        var deg23 = new List<int>();
        for (int d = 0; d <= 14; d++)
        {
            var sel = Enumerable.Range(0, inv.T.Count).Where(i => inv.T[i].Deg == d).ToArray(); int n = sel.Length; if (n == 0) continue;
            var rowMap = new Dictionary<int, int>(); var rows = new List<ulong[]>();
            for (int c = 0; c < n; c++)
                foreach (var (r, v) in Rho(Xint[0], Items(inv.T[sel[c]])))
                {
                    if (!rowMap.TryGetValue(r, out int ri)) { ri = rows.Count; rowMap[r] = ri; rows.Add(new ulong[n]); }
                    rows[ri][c] = (ulong)((v % p + p) % p);
                }
            var a = rows.ToArray(); var piv = XLA.RrefMod(ref a, n, p); var isPiv = new bool[n]; foreach (int c in piv) isPiv[c] = true;
            for (int f = 0; f < n; f++)
            {
                if (isPiv[f]) continue; inv.UpperBound23++;
                var x = new Q[n]; x[f] = Q.One; bool ok = true;
                for (int i = 0; i < piv.Length && ok; i++) { var q = XLA.RatRec((p - a[i][f]) % p, p); if (q == null) ok = false; else x[piv[i]] = q.Value; }
                if (!ok) { inv.Failures23++; continue; }
                BigInteger den = BigInteger.One; foreach (var q in x) den = den * q.D / BigInteger.GreatestCommonDivisor(den, q.D);
                var coef = new long[inv.T.Count]; for (int c = 0; c < n; c++) coef[sel[c]] = (long)(x[c].N * (den / x[c].D));
                var full = new Dictionary<int, long>();
                for (int i = 0; i < coef.Length; i++) if (coef[i] != 0) foreach (var (ix, v) in Items(inv.T[i])) full[ix] = checked((full.TryGetValue(ix, out var o) ? o : 0) + coef[i] * v);
                var items = full.Where(kv => kv.Value != 0).Select(kv => (kv.Key, kv.Value)).ToList();
                if (Xint.Any(xm => Rho(xm, items).Count != 0)) { inv.Failures23++; continue; }
                inv.C23.Add(coef); deg23.Add(d);
            }
        }
        inv.Deg23 = deg23.ToArray();
        return inv;
    }

    /// <summary>Weight count of invariants in m* (x) Lambda^k(m): alternating sum over the Weyl group (recalled formula).</summary>
    public static int[] WeightCount((int, int)[] wts, ((int, int) w, int sg)[] terms)
    {
        var cur = new Dictionary<(int k, int a, int b), long> { [(0, 0, 0)] = 1 };
        foreach (var (wa, wb) in wts) { var nw = new Dictionary<(int, int, int), long>(cur); foreach (var (key, mlt) in cur) { var kk = (key.k + 1, key.a + wa, key.b + wb); nw[kk] = (nw.TryGetValue(kk, out var o) ? o : 0) + mlt; } cur = nw; }
        var res = new long[15];
        foreach (var (key, mlt) in cur) foreach (var (wa, wb) in wts) foreach (var (tw, sg) in terms) if ((key.a + wa, key.b + wb) == tw) res[key.k] += sg * mlt;
        return res.Select(x => (int)x).ToArray();
    }

    public sealed class Forms
    {
        public int N; public Q[,] Gi = new Q[0, 0], BN = new Q[0, 0], BNp = new Q[0, 0], BA = new Q[0, 0], BC = new Q[0, 0], BCs = new Q[0, 0], BH = new Q[0, 0]; public Q Alpha; public long GI;
        public int[] Deg = Array.Empty<int>(), Cls = Array.Empty<int>(); public int Eps;
        public SortedDictionary<(int cls, int kp), int[]> Blocks = new();
        public Q CVal(Q rho) => (Q)312 - (Q)Eps * Q.F(15, 2) / rho;
    }

    public static Forms BuildForms(Geom geo, Invariants inv, Cl cl)
    {
        int n = inv.T.Count; var f = new Forms { N = n, Eps = cl.Eps, GI = geo.G[13], Deg = inv.T.Select(v => v.Deg).ToArray(), Cls = inv.T.Select(v => v.Cls).ToArray() };
        var Xs = Enumerable.Range(0, 4).Select(m => Geom.IntScaled(geo.Lam[m])).ToArray();
        var gi = new Q[n, n]; var bn = new Q[n, n]; var bnp = new Q[n, n]; var ba = new Q[n, n]; var bc = new Q[n, n];
        Parallel.For(0, n, Report.PO, () => new Int128[DIM], (j, _, buf) =>
        {
            var tj = inv.T[j]; var touched = new List<int>();
            void Clear() { foreach (int r in touched) buf[r] = 0; touched.Clear(); }
            Q[] Dots()
            {
                var res = new Q[n];
                for (int i = 0; i < n; i++) { var ti = inv.T[i]; Int128 acc = 0; for (int t = 0; t < ti.Idx.Length; t++) { var y = buf[ti.Idx[t]]; if (y != 0) acc = checked(acc + (Int128)ti.Val[t] * cl.PnU[ti.Idx[t] % NM] * y); } res[i] = new Q((BigInteger)acc, 1); }
                return res;
            }
            void Add(int r, Int128 v) { if (buf[r] == 0) touched.Add(r); buf[r] = checked(buf[r] + v); }
            // G
            for (int t = 0; t < tj.Idx.Length; t++) Add(tj.Idx[t], (Int128)cl.G[tj.Idx[t] / NM] * tj.Val[t]);
            var d = Dots(); for (int i = 0; i < n; i++) gi[i, j] = d[i]; Clear();
            foreach (var (op, tgt) in new[] { (Cl.Op.N, bn), (Cl.Op.Np, bnp) })
            {
                for (int t = 0; t < tj.Idx.Length; t++) { long v = tj.Val[t]; cl.TildeColumn(op, -1, tj.Idx[t], (r, x) => Add(r, (Int128)v * x)); }
                d = Dots(); for (int i = 0; i < n; i++) tgt[i, j] = d[i]; Clear();
            }
            for (int t = 0; t < tj.Idx.Length; t++) { long v = tj.Val[t]; cl.TildeColumn(Cl.Op.S, 13, tj.Idx[t], (r, x) => Add(r, (Int128)v * x)); }
            d = Dots(); for (int i = 0; i < n; i++) ba[i, j] = d[i] / (Q)geo.G[13]; Clear();
            var accC = new Q[n];
            for (int m = 0; m < 4; m++)
            {
                foreach (var (ix, v) in Rho(Xs[m].A, Items(tj))) cl.TildeColumn(Cl.Op.S, m, ix, (r, x) => Add(r, (Int128)v * x));
                d = Dots(); var fac = Q.One / (Q)(geo.G[m] * Xs[m].D); for (int i = 0; i < n; i++) accC[i] += fac * d[i]; Clear();
            }
            for (int i = 0; i < n; i++) bc[i, j] = accC[i];
            return buf;
        }, _ => { });
        f.Gi = gi; f.BN = bn; f.BNp = bnp; f.BA = ba; f.BC = bc;
        Q al = Q.Zero; for (int a = 0; a < NAX; a++) al += geo.Lam[a][13, a] / (Q)geo.G[a];
        f.Alpha = -(Q)geo.G[13] * al;
        f.BCs = new Q[n, n]; f.BH = new Q[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { f.BCs[i, j] = bc[i, j] - f.Alpha / 2 * ba[i, j]; f.BH[i, j] = (2 * bn[i, j] + bnp[i, j]) / 3; }
        foreach (var grp in Enumerable.Range(0, n).GroupBy(i => (f.Cls[i], Cl.InK(f.Deg[i]) ? 0 : 1)))
            f.Blocks[grp.Key] = grp.OrderBy(i => f.Deg[i] % 2).ToArray();
        return f;
    }

    /// <summary>Entry of the rescaled pencil [[M_ee, K_eo],[K_oe, rho M_oo]], K = sv B_A + B_Cs (zero-frequency form at sv = 0),
    /// M = B_H - c G; rowScaleEven multiplies the even rows (used for the polynomial in rho).</summary>
    static Func<int, int, Q> PencilEntry(Forms f, int[] idx, Q rho, Q c, Q sv, Q rowScaleEven)
    {
        return (a, b) =>
        {
            int i = idx[a], j = idx[b]; bool ei = f.Deg[i] % 2 == 0, ej = f.Deg[j] % 2 == 0;
            Q v = ei == ej ? (f.BH[i, j] - c * f.Gi[i, j]) * (ei ? Q.One : rho) : sv * f.BA[i, j] + f.BCs[i, j];
            return ei ? v * rowScaleEven : v;
        };
    }
    public static UPoly CharPoly(Forms f, int[] idx, Q rho)
    {
        int ne = idx.Count(i => f.Deg[i] % 2 == 0), no = idx.Length - ne; int dmax = Math.Min(ne, no) + 2; Q c = f.CVal(rho);
        var xs = new List<Q>(); var ys = new List<Q>();
        for (int sv = 0; sv <= dmax; sv++) { xs.Add((Q)(sv * sv)); ys.Add(XLA.DetCombination(idx.Length, PencilEntry(f, idx, rho, c, sv, Q.One), Report.Threads)); }
        return UPoly.Interpolate(xs, ys);
    }
    /// <summary>det of [[rho M_ee, rho C_eo],[C_oe, rho M_oo]] as an exact polynomial in rho (degree at most the block size).</summary>
    public static UPoly MassDetPoly(Forms f, int[] idx)
    {
        int n = idx.Length; var xs = new List<Q>(); var ys = new List<Q>();
        for (int k = -(n / 2); xs.Count < n + 2; k++)
        {
            if (k == 0) continue;
            Q rho = k; xs.Add(rho); ys.Add(XLA.DetCombination(n, PencilEntry(f, idx, rho, f.CVal(rho), Q.Zero, rho), Report.Threads));
        }
        return UPoly.Interpolate(xs, ys);
    }
    public static (int Pos, int Neg, int Zero) MassInertia(Forms f, int[] idx, Q rho)
    {
        int n = idx.Length; var e = PencilEntry(f, idx, rho, f.CVal(rho), Q.Zero, Q.One); var m = new Q[n, n];
        for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) m[a, b] = e(a, b);
        return XLA.InertiaQ(m);
    }
    public static (int Pos, int Neg, int Zero) GInertia(Forms f, int[] idx)
    {
        int n = idx.Length; var m = new Q[n, n]; for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) m[a, b] = f.Gi[idx[a], idx[b]];
        return XLA.InertiaQ(m);
    }

    // ---------------- validation of the curved operator against d_B d_B = F_B (dictionary algebra of phase665)
    public static (Q? alphaB, bool rhoIsCommutator, bool[] middle, bool[] curvature, int[] nonzero) CurvatureCheck(Geom geo, Cl cl)
    {
        var alg = new ClAlg(geo.G.Select(x => (Q)x).ToArray(), cl.Eps);
        var F = new ClE?[NAX, NAX];
        for (int a = 0; a < NAX; a++) for (int b = a + 1; b < NAX; b++) F[a, b] = alg.Sigma(geo.R[a, b]);
        var alphaB = alg.PropToGamma(alg.E3A(F));
        // rho on the Clifford factor is the commutator with the spin lift
        bool rhoOk = true; var rnd = new Random(7);
        foreach (var A in new[] { geo.K[0], geo.K[4], geo.Lam[0], geo.Lam[2] })
        {
            var (Ai, D) = Geom.IntScaled(A); var s = alg.Sigma(A);
            for (int t = 0; t < 6; t++)
            {
                int J = rnd.Next(NM); var comm = alg.Comm(s, ClAlg.Monomial(J, Q.One)); var mine = new ClE();
                RhoColumn(Ai, 0 * NM + J, (r, v) => { if (r / NM == 0) mine.AddTerm(r % NM, Q.F(v, D)); });
                // remove the form-part contribution theta_0 -> A^0_0 theta_0 (zero by antisymmetry)
                if (!mine.Same(comm)) rhoOk = false;
            }
        }
        ClE[] TildeLow(Cl.Op op, int c, ClE[] up) { var t = Enumerable.Range(0, NAX).Select(_ => new ClE()).ToArray(); for (int b = 0; b < NAX; b++) foreach (var (J, v) in up[b].T) cl.TildeColumn(op, c, b * NM + J, (r, x) => t[r / NM].AddTerm(r % NM, v * (Q)x)); return t; }
        ClE[] RhoUp(Q[,] A, ClE[] up)
        {   // rho(A) on upper components: theta_b (x) X -> theta_b (x) [s(A),X] + sum_c A^c_b theta_c (x) X
            var s = alg.Sigma(A); var t = Enumerable.Range(0, NAX).Select(_ => new ClE()).ToArray();
            for (int b = 0; b < NAX; b++) { if (up[b].IsZero) continue; t[b] = t[b] + alg.Comm(s, up[b]); for (int c = 0; c < NAX; c++) if (!A[c, b].IsZero) t[c] = t[c] + A[c, b] * up[b]; }
            return t;
        }
        ClE[] CLow(ClE[] up) { var acc = Enumerable.Range(0, NAX).Select(_ => new ClE()).ToArray(); for (int m = 0; m < 4; m++) { var part = TildeLow(Cl.Op.S, m, RhoUp(geo.Lam[m], up)); for (int j = 0; j < NAX; j++) acc[j] = acc[j] + (Q.One / (Q)geo.G[m]) * part[j]; } return acc; }
        ClE[] ALow(ClE[] up) { var part = TildeLow(Cl.Op.S, 13, up); return part.Select(x => (Q.One / (Q)geo.G[13]) * x).ToArray(); }
        var eps0s = new[] { ClAlg.Monomial(1 << 13, Q.One), ClAlg.Monomial(0b1111, Q.One), ClAlg.Monomial(0b1111 | 1 << 13, Q.One) };
        var mid = new bool[3]; var cur = new bool[3]; var nz = new int[3];
        for (int q = 0; q < 3; q++)
        {
            var e0 = eps0s[q];
            if (geo.K.Any(k => !alg.Comm(alg.Sigma(k), e0).IsZero)) throw new InvalidOperationException("test element not invariant");
            // tau_b = nabla eps0: lower components [s(Lambda_m), eps0], m < 4; upper = lower / g_m
            var tbUp = Enumerable.Range(0, NAX).Select(m => m < 4 ? (Q.One / (Q)geo.G[m]) * alg.Comm(alg.Sigma(geo.Lam[m]), e0) : new ClE()).ToArray();
            var om = new ClE?[NAX, NAX]; for (int a = 0; a < NAX; a++) for (int b = a + 1; b < NAX; b++) om[a, b] = alg.Comm(alg.Sigma(geo.R[a, b]), e0);
            var rhs = alg.E3A(om); var lhs = CLow(tbUp);
            cur[q] = Enumerable.Range(0, NAX).All(j => lhs[j].Same(rhs[j])); nz[q] = rhs.Sum(x => x.T.Count);
            var taUp = Enumerable.Range(0, NAX).Select(m => m == 13 ? (Q.One / (Q)geo.G[13]) * e0 : new ClE()).ToArray();
            var cta = CLow(taUp); var atb = ALow(tbUp);
            mid[q] = Enumerable.Range(0, NAX).All(j => (cta[j] + atb[j]).IsZero) && ALow(taUp).All(x => x.IsZero);
        }
        return (alphaB, rhoOk, mid, cur, nz);
    }
}
