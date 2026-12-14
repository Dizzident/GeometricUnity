using System.Numerics;
using P665;
using P666;
using P671;

namespace P679;

/// <summary>Frozen pencil on the full fluctuation space V = m* (x) Cl (14 x 16384 = 229376, lower components), member
/// r = 0, at the LEADING-ORDER background T = -c/kappa (exact, degree one: T_a = (chat_a / (4 kappa)) G_a with chat = 21 on
/// the four horizontal legs and the trace leg, 15 on the nine traceless fibre legs). THIS BACKGROUND IS NOT A CRITICAL
/// POINT. Operators as sparse integer matrices in the integral Gram frame, scaled by 36:
///   S(p) = 36 sigma(p),   (sigma(p) t)_j = - sum_{a != b} g^a g^b p_a { G_jab, t_b };
///   SB = 36 * 4 kappa (N1 + dmid),  N1 t = O(T ^ t + t ^ T),  (dmid t)_j = - sum_{a != b} g^a g^b ( T_a G_jab t_b - t_b G_jab T_a );
///   algebraic part of the Hessian: M_alg = kappa + (1/3) dN(T) = kappa + (2/3)(N1 + dmid), so 216 kappa M_alg = 216 kappa^2 + SB.
/// Pairing: diagonal, Gd[(j,K)] = -6 scal(e_K e_K) / g_j (scaled by 6).</summary>
public sealed class Frozen
{
    public const int NAX = 14, NM = 1 << 14, DIM = NAX * NM;
    public readonly Ctx X; public readonly long[] Gd = new long[DIM];
    public int[][] BRows = new int[DIM][]; public long[][] BVals = new long[DIM][]; public long BNnz;
    static readonly int[] Chat = Enumerable.Range(0, NAX).Select(a => a < 4 || a == 13 ? 21 : 15).ToArray();

    public Frozen(Ctx x)
    {
        X = x; var g = x.Geo.G; var gp = x.Cl.GPl;
        for (int j = 0; j < NAX; j++) for (int K = 0; K < NM; K++) Gd[j * NM + K] = checked(-6 / g[j] * Cliff<Q>.Sgn(K, K) * gp[K]);
        // term lists per (j, b): t_b -> coef * e_L t_b e_R
        var terms = new (int L, int R, long c)[NAX, NAX][];
        (long c, int m) Mono((long c, int m) u, (long c, int m) v) => (checked(u.c * v.c * Cliff<Q>.Sgn(u.m, v.m) * gp[u.m & v.m]), u.m ^ v.m);
        for (int j = 0; j < NAX; j++) for (int b = 0; b < NAX; b++)
            {
                if (b == j) { terms[j, b] = Array.Empty<(int, int, long)>(); continue; }
                var d = new Dictionary<(int, int), long>();
                void Add(int L, int R, long c) { var key = (L, R); long v = (d.TryGetValue(key, out var o) ? o : 0) + c; if (v == 0) d.Remove(key); else d[key] = v; }
                for (int a = 0; a < NAX; a++)
                {
                    if (a == j || a == b) continue;
                    var (m3, s3) = Cliff<Q>.Gam3(j, a, b); (long c, int m) g3 = (s3, m3), ta = (Chat[a], 1 << a);
                    long f = 36 / (g[a] * g[b]); if (f * g[a] * g[b] != 36) throw new InvalidOperationException("scaling");
                    // N1: -f { G_jab, [T_a, t] } = -f ( G3 Ta t - G3 t Ta + Ta t G3 - t Ta G3 )
                    var l1 = Mono(g3, ta); Add(l1.m, 0, -f * l1.c);
                    Add(g3.m, ta.m, f * g3.c * ta.c);
                    Add(ta.m, g3.m, -f * ta.c * g3.c);
                    var r1 = Mono(ta, g3); Add(0, r1.m, f * r1.c);
                    // dmid: -f ( Ta G3 t - t G3 Ta )
                    var l2 = Mono(ta, g3); Add(l2.m, 0, -f * l2.c);
                    var r2 = Mono(g3, ta); Add(0, r2.m, f * r2.c);
                }
                terms[j, b] = d.Select(e => (e.Key.Item1, e.Key.Item2, e.Value)).ToArray();
            }
        long nnz = 0;
        Parallel.For(0, DIM, Report.PO, () => new Dictionary<int, long>(), (col, _, acc) =>
        {
            int b = col / NM, K = col % NM; acc.Clear();
            for (int j = 0; j < NAX; j++)
                foreach (var (L, R, c) in terms[j, b])
                {
                    int mid = L ^ K; long v = c * Cliff<Q>.Sgn(L, K) * gp[L & K] * Cliff<Q>.Sgn(mid, R) * gp[mid & R]; int row = j * NM + (mid ^ R);
                    long nv = (acc.TryGetValue(row, out var o) ? o : 0) + v; if (nv == 0) acc.Remove(row); else acc[row] = nv;
                }
            var rows = acc.Keys.OrderBy(r => r).ToArray(); BRows[col] = rows; BVals[col] = rows.Select(r => acc[r]).ToArray(); Interlocked.Add(ref nnz, rows.Length);
            return acc;
        }, _ => { });
        BNnz = nnz;
    }

    /// <summary>Columns of S(p) = 36 sigma(p) for an integer covector p (lower components).</summary>
    public (int[][] rows, long[][] vals) Symbol(int[] p)
    {
        var g = X.Geo.G; var gp = X.Cl.GPl; var rowsAll = new int[DIM][]; var valsAll = new long[DIM][];
        var act = Enumerable.Range(0, NAX).Where(a => p[a] != 0).ToArray();
        Parallel.For(0, DIM, Report.PO, () => new Dictionary<int, long>(), (col, _, acc) =>
        {
            int b = col / NM, K = col % NM; acc.Clear();
            for (int j = 0; j < NAX; j++)
            {
                if (j == b) continue;
                foreach (int a in act)
                {
                    if (a == j || a == b) continue;
                    var (m3, s3) = Cliff<Q>.Gam3(j, a, b); long f = -36 / (g[a] * g[b]) * p[a] * s3;
                    long v = f * gp[m3 & K] * (Cliff<Q>.Sgn(m3, K) + Cliff<Q>.Sgn(K, m3)); if (v == 0) continue;
                    int row = j * NM + (m3 ^ K); long nv = (acc.TryGetValue(row, out var o) ? o : 0) + v; if (nv == 0) acc.Remove(row); else acc[row] = nv;
                }
            }
            var rows = acc.Keys.OrderBy(r => r).ToArray(); rowsAll[col] = rows; valsAll[col] = rows.Select(r => acc[r]).ToArray();
            return acc;
        }, _ => { });
        return (rowsAll, valsAll);
    }
    /// <summary>Image of a vector of V (sparse, rational) under a column-stored integer operator.</summary>
    public static Dictionary<int, Q> Apply(int[][] rows, long[][] vals, Dictionary<int, Q> v)
    {
        var r = new Dictionary<int, Q>();
        foreach (var (col, xq) in v) for (int t = 0; t < rows[col].Length; t++) Cliff<Q>.Acc(r, rows[col][t], xq * (Q)vals[col][t]);
        return r;
    }

    public sealed class Result
    {
        public string Name = ""; public int[] P = Array.Empty<int>(); public Q Norm; public int Blocks, LargestBlock; public long RankSymbolModP, KernelVerified; public bool PSymbolAntisymmetric, PBSymmetric, KernelsExact;
        public List<(Q kappa, long rankModP, long kernelVerified, bool exact, (long pos, long neg, long zero)? inertia)> Compression = new();
        public List<ShellResult> Shells = new();
    }
    /// <summary>Exact shell data of one covector direction and one kappa: per block the polynomial det(W S + Mi), W = 6 kappa i s
    /// for p = s p^; it is even, q(y), y = W^2 = -36 kappa^2 s^2. Roots counted with multiplicity over all blocks; distinct
    /// roots counted through a refinement into pairwise coprime squarefree factors.</summary>
    public sealed class ShellResult
    {
        public Q Kappa; public bool AllEven, DegreesEqualRank; public long Roots, Negative, Positive, NonReal, Zero; public int MaxMultInBlock, DistinctPolynomials, DistinctNegative, DistinctPositive, DistinctNonReal; public bool InsideBracket; public string Bracket = ""; public List<UPoly> Atoms = new();
    }

    const ulong Pm = 2147483629UL;
    static ulong Md(long v) { long r = v % (long)Pm; if (r < 0) r += (long)Pm; return (ulong)r; }
    static ulong Md(BigInteger v) { var r = v % Pm; if (r.Sign < 0) r += Pm; return (ulong)r; }

    /// <summary>Kernel of an integer matrix (rows x cols, given by rows as BigInteger arrays): modular echelon form,
    /// rational reconstruction of the reduced kernel basis, EXACT verification. Returns the verified integer kernel
    /// vectors and the modular rank; rank over Q = modular rank whenever cols - rank = number of verified vectors.</summary>
    static (List<BigInteger[]> ker, int rankModP) VerifiedKernel(BigInteger[][] a, int nc)
    {
        var am = a.Select(row => row.Select(Md).ToArray()).ToArray();
        var piv = am.Length == 0 ? Array.Empty<int>() : XLA.RrefMod(ref am, nc, Pm);
        var isPiv = new bool[nc]; foreach (int c in piv) isPiv[c] = true; var ker = new List<BigInteger[]>();
        for (int f = 0; f < nc; f++)
        {
            if (isPiv[f]) continue; var xq = new Q[nc]; xq[f] = Q.One; bool ok = true;
            for (int i = 0; i < piv.Length && ok; i++) { var q = XLA.RatRec((Pm - am[i][f]) % Pm, Pm); if (q == null) ok = false; else xq[piv[i]] = q.Value; }
            if (!ok) continue;
            BigInteger den = BigInteger.One; foreach (var q in xq) den = den * q.D / BigInteger.GreatestCommonDivisor(den, q.D);
            var v = xq.Select(q => q.N * (den / q.D)).ToArray(); bool zero = true;
            foreach (var row in a) { BigInteger s = BigInteger.Zero; for (int t = 0; t < nc; t++) if (!row[t].IsZero && !v[t].IsZero) s += row[t] * v[t]; if (!s.IsZero) { zero = false; break; } }
            if (zero) ker.Add(v);
        }
        return (ker, piv.Length);
    }

    /// <summary>Block-by-block analysis for one covector: exact rank and kernel of the symbol; compression of the form
    /// P M_alg to the kernel for each kappa: rank modulo a prime (lower bound) and verified kernel (upper bound).</summary>
    public Result Analyse(string name, int[] p, Q[] kappas, bool inertia, bool shells = false, (Q lo, Q hi)[]? brackets = null, bool zeroB = false)
    {
        var polys = kappas.Select(_ => new System.Collections.Concurrent.ConcurrentDictionary<string, (UPoly q, int rank, long count, bool even)>()).ToArray();
        var g = X.Geo.G; var res = new Result { Name = name, P = p }; Q nrm = Q.Zero; for (int a = 0; a < NAX; a++) nrm += Q.F((long)p[a] * p[a], g[a]); res.Norm = nrm;
        var (sr, sv) = Symbol(p);
        // connected components of the joint pattern of S and SB
        var par = new int[DIM]; for (int i = 0; i < DIM; i++) par[i] = i;
        int Find(int a) { while (par[a] != a) { par[a] = par[par[a]]; a = par[a]; } return a; }
        for (int c = 0; c < DIM; c++) { foreach (int r in sr[c]) { int x1 = Find(r), x2 = Find(c); if (x1 != x2) par[x1] = x2; } foreach (int r in BRows[c]) { int x1 = Find(r), x2 = Find(c); if (x1 != x2) par[x1] = x2; } }
        var groups = new Dictionary<int, List<int>>(); for (int i = 0; i < DIM; i++) { int f = Find(i); if (!groups.TryGetValue(f, out var l)) groups[f] = l = new(); l.Add(i); }
        var blocks = groups.Values.Select(l => l.ToArray()).ToArray(); res.Blocks = blocks.Length; res.LargestBlock = blocks.Max(b => b.Length);
        int nk = kappas.Length; long rankS = 0, kerS = 0; int antiBad = 0, symBad = 0, inexact = 0;
        var cRank = new long[nk]; var cKer = new long[nk]; var cInexact = new int[nk]; var inPos = new long[nk]; var inNeg = new long[nk]; var inZero = new long[nk];
        var kn = kappas.Select(k => k.N).ToArray(); var kd = kappas.Select(k => k.D).ToArray(); var locker = new object();
        Parallel.For(0, blocks.Length, Report.PO, () => new Dictionary<int, int>(), (bi, _, loc) =>
        {
            var ix = blocks[bi]; int m = ix.Length; loc.Clear(); for (int t = 0; t < m; t++) loc[ix[t]] = t;
            var sb = new BigInteger[m][]; var bb = new long[m, m]; for (int i = 0; i < m; i++) sb[i] = new BigInteger[m];
            var sl = new long[m, m];
            for (int c = 0; c < m; c++)
            {
                int col = ix[c];
                for (int t = 0; t < sr[col].Length; t++) { int r = loc[sr[col][t]]; sl[r, c] = sv[col][t]; sb[r][c] = sv[col][t]; }
                for (int t = 0; t < BRows[col].Length; t++) bb[loc[BRows[col][t]], c] = BVals[col][t];
            }
            int ab = 0, sbad = 0;
            for (int i = 0; i < m; i++) for (int j = 0; j <= i; j++)
                {
                    if ((Int128)Gd[ix[i]] * sl[i, j] + (Int128)Gd[ix[j]] * sl[j, i] != 0) ab++;
                    if ((Int128)Gd[ix[i]] * bb[i, j] != (Int128)Gd[ix[j]] * bb[j, i]) sbad++;
                }
            var (ker, rk) = VerifiedKernel(sb, m); int kz = ker.Count; bool exact = kz == m - rk;
            if (shells && rk > 0)
                for (int q = 0; q < nk; q++)
                {
                    if (!kd[q].IsOne) continue;
                    var sa = new BigInteger[m, m]; var ma = new BigInteger[m, m]; BigInteger dq0 = 216 * kn[q] * kn[q];
                    for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) { sa[i, j] = sl[i, j]; ma[i, j] = (zeroB ? 0 : bb[i, j]) + (i == j ? dq0 : BigInteger.Zero); }
                    var pol = Pencil.DetPoly(sa, ma, rk); bool even = true; for (int d = 1; d < pol.C.Length; d += 2) if (!pol.C[d].IsZero) even = false;
                    var qy = new UPoly(Enumerable.Range(0, (pol.C.Length + 1) / 2).Select(d => pol.C[2 * d])).Primitive();
                    string key = rk + "|" + (even ? "e" : "o") + "|" + string.Join(",", qy.C.Select(c => c.N.ToString()));
                    polys[q].AddOrUpdate(key, _ => (qy, rk, 1, even), (_, o) => (o.q, o.rank, o.count + 1, o.even));
                }
            var lr = new long[nk]; var lk = new long[nk]; var li = new int[nk]; var ip = new long[nk]; var ineg = new long[nk]; var iz = new long[nk];
            if (kz > 0)
                for (int q = 0; q < nk; q++)
                {
                    // form F = Gd * (216 kn^2 + kd^2 SB) (integer, symmetric); compression C = Z F Z^t
                    var fz = new BigInteger[kz][];        // F Z^t columns: fz[u][i] = sum_j F[i,j] z_u[j]
                    BigInteger dq = 216 * kn[q] * kn[q], d2 = kd[q] * kd[q];
                    for (int u = 0; u < kz; u++)
                    {
                        var z = ker[u]; var w = new BigInteger[m];
                        for (int i = 0; i < m; i++) { BigInteger s = dq * z[i]; for (int j = 0; j < m; j++) if (bb[i, j] != 0 && !z[j].IsZero) s += d2 * bb[i, j] * z[j]; w[i] = s * Gd[ix[i]]; }
                        fz[u] = w;
                    }
                    var cm = new BigInteger[kz][];
                    for (int u = 0; u < kz; u++) { cm[u] = new BigInteger[kz]; for (int v = 0; v < kz; v++) { BigInteger s = BigInteger.Zero; for (int i = 0; i < m; i++) if (!ker[u][i].IsZero) s += ker[u][i] * fz[v][i]; cm[u][v] = s; } }
                    var (ck, crk) = VerifiedKernel(cm, kz); lr[q] = crk; lk[q] = ck.Count; if (ck.Count != kz - crk) li[q] = 1;
                    if (inertia) { var c2 = new BigInteger[kz, kz]; for (int u = 0; u < kz; u++) for (int v = 0; v < kz; v++) c2[u, v] = cm[u][v]; var inr = XLA.Inertia(c2); ip[q] = inr.Pos; ineg[q] = inr.Neg; iz[q] = inr.Zero; }
                }
            lock (locker)
            {
                rankS += rk; kerS += kz; antiBad += ab; symBad += sbad; if (!exact) inexact++;
                for (int q = 0; q < nk; q++) { cRank[q] += lr[q]; cKer[q] += lk[q]; cInexact[q] += li[q]; inPos[q] += ip[q]; inNeg[q] += ineg[q]; inZero[q] += iz[q]; }
            }
            return loc;
        }, _ => { });
        res.RankSymbolModP = rankS; res.KernelVerified = kerS; res.KernelsExact = inexact == 0; res.PSymbolAntisymmetric = antiBad == 0; res.PBSymmetric = symBad == 0;
        for (int q = 0; q < nk; q++) res.Compression.Add((kappas[q], cRank[q], cKer[q], cInexact[q] == 0, inertia ? (inPos[q], inNeg[q], inZero[q]) : null));
        if (shells)
            for (int q = 0; q < nk; q++)
            {
                if (!kd[q].IsOne) continue;
                var sh = new ShellResult { Kappa = kappas[q], AllEven = true, DegreesEqualRank = true, DistinctPolynomials = polys[q].Count }; var atoms = new List<UPoly>();
                foreach (var (qy, rank, count, even) in polys[q].Values.OrderBy(v => v.q.Deg))
                {
                    if (!even) sh.AllEven = false; if (2 * qy.Deg != rank) sh.DegreesEqualRank = false;
                    if (qy.Deg <= 0) continue;
                    var rc = qy.RootCounts(); sh.Roots += count * qy.Deg; sh.Negative += count * rc.Neg; sh.Positive += count * rc.Pos; sh.NonReal += count * rc.NonReal; sh.Zero += count * rc.Zero; sh.MaxMultInBlock = Math.Max(sh.MaxMultInBlock, rc.MaxMult);
                    // squarefree part, then refinement against the pairwise coprime atoms
                    var f = UPoly.DivRem(qy, UPoly.Gcd(qy, qy.Deriv())).Quo.Primitive();
                    for (int ai = 0; ai < atoms.Count && f.Deg > 0; ai++)
                    {
                        var gcd = UPoly.Gcd(atoms[ai], f); if (gcd.Deg <= 0) continue;
                        var rest = UPoly.DivRem(atoms[ai], gcd).Quo.Primitive(); f = UPoly.DivRem(f, gcd).Quo.Primitive();
                        atoms[ai] = gcd.Primitive(); if (rest.Deg > 0) atoms.Add(rest);
                    }
                    if (f.Deg > 0) atoms.Add(f);
                }
                bool inside = brackets != null; Q lo = brackets != null ? brackets[q].lo : Q.Zero, hi = brackets != null ? brackets[q].hi : Q.Zero;
                foreach (var a in atoms)
                {
                    var st = new UPoly.Sturm(a); int ng = st.CountBelow(Q.Zero), ps = st.CountAbove(Q.Zero); sh.DistinctNegative += ng; sh.DistinctPositive += ps; sh.DistinctNonReal += a.Deg - ng - ps;
                    if (brackets != null && st.Count(lo, hi) != ng + ps) inside = false;
                }
                sh.Atoms = atoms; sh.InsideBracket = inside; sh.Bracket = brackets != null ? $"({lo}, {hi})" : "";
                res.Shells.Add(sh);
            }
        return res;
    }
}
