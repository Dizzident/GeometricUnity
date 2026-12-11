using System.Numerics;
using P665;
using P666;

namespace P671;

/// <summary>Exact integer basis of the so(1,3)-invariants in V = m (x) Cl(m) ("upper components", index b * 16384 + J).
/// Recipe (the same as the exploration's, so that its branch points can serve as Newton starting guesses): candidates
/// are the basis vectors whose spatial parity class is trivial or total; they are grouped into blocks by leg type,
/// Clifford tri-degree and weight class; in each block the kernel of the generators K_01, K_12, K_23 is computed mod
/// p = 2^31 - 1 in reduced echelon form, lifted by rational reconstruction, scaled to integers, and every vector is
/// VERIFIED exactly under all six generators. The isotropy action on m does not involve the trace direction, so the
/// basis is the same for every lambda (checked by the caller).</summary>
public sealed class InvBasis
{
    public const int NAX = 14, NM = 1 << NAX, DIM = NAX * NM;
    public readonly Geom Geo; public int N;
    public int[][] Idx = Array.Empty<int[]>(); public long[][] Val = Array.Empty<long[]>();
    public int[] PivIdx = Array.Empty<int>(), Deg = Array.Empty<int>(), Leg = Array.Empty<int>(), TPar = Array.Empty<int>(), PPar = Array.Empty<int>();
    public long[] PivVal = Array.Empty<long>(); public (int a, int b, int c)[] Tri = Array.Empty<(int, int, int)>();
    public int UpperBound, Failures, CandidateDim, BlockCount, LargestBlock, Nnz; public long MaxEntry;
    public readonly (long[,] A, long D)[] Kint;
    readonly int[][] _blocks; readonly int[] _wJ, _da, _db, _dc;
    readonly List<(int[] idx, long[] val, int piv, long pivval)>[] _found; readonly int[] _ub, _fl;

    public static void RhoColumn(long[,] A, int idx, Action<int, long> emit)
    {
        int b = idx / NM, J = idx % NM;
        for (int c = 0; c < NAX; c++) if (A[c, b] != 0) emit(c * NM + J, A[c, b]);
        for (int c = 0; c < NAX; c++)
        {
            if ((J >> c & 1) == 0) continue;
            for (int d = 0; d < NAX; d++)
            {
                if (d == c || (J >> d & 1) == 1 || A[d, c] == 0) continue;
                int lo = Math.Min(c, d), hi = Math.Max(c, d);
                int between = ((1 << hi) - 1) & ~((1 << (lo + 1)) - 1);
                long sg = (BitOperations.PopCount((uint)(J & between)) & 1) == 0 ? 1 : -1;
                emit(b * NM + (J ^ (1 << c) ^ (1 << d)), A[d, c] * sg);
            }
        }
    }
    public static Dictionary<int, long> Rho(long[,] a, int[] idx, long[] val)
    {
        var res = new Dictionary<int, long>();
        for (int t = 0; t < idx.Length; t++)
        {
            long v = val[t];
            RhoColumn(a, idx[t], (r, x) => { long nv = checked((res.TryGetValue(r, out var o) ? o : 0) + v * x); if (nv == 0) res.Remove(r); else res[r] = nv; });
        }
        return res;
    }

    public InvBasis(Geom geo)
    {
        Geo = geo; Kint = geo.K.Select(Geom.IntScaled).ToArray();
        _wJ = new int[NM]; _da = new int[NM]; _db = new int[NM]; _dc = new int[NM];
        for (int J = 0; J < NM; J++)
            for (int a = 0; a < NAX; a++) if ((J >> a & 1) == 1) { _wJ[J] ^= geo.W[a]; if (a < 4) _da[J]++; else if (a < 13) _db[J]++; else _dc[J]++; }
        var groups = new SortedDictionary<long, List<int>>();
        for (int idx = 0; idx < DIM; idx++)
        {
            int b = idx / NM, J = idx % NM; int w = _wJ[J] ^ geo.W[b]; int ws = (w >> 1) & 7;
            if (ws != 0 && ws != 7) continue;
            CandidateDim++;
            long key = ((((long)geo.FType[b] * 5 + _da[J]) * 10 + _db[J]) * 2 + _dc[J]) * 16 + w;
            if (!groups.TryGetValue(key, out var l)) groups[key] = l = new(); l.Add(idx);
        }
        _blocks = groups.Values.Select(l => l.ToArray()).ToArray();
        BlockCount = _blocks.Length; LargestBlock = _blocks.Max(b => b.Length);
        _found = new List<(int[], long[], int, long)>[BlockCount]; _ub = new int[BlockCount]; _fl = new int[BlockCount];
    }
    public int Blocks => BlockCount;

    public void SolveBlock(int gi)
    {
        const ulong p = 2147483647UL;
        var gens = new[] { Kint[0].A, Kint[3].A, Kint[5].A };
        var cols = _blocks[gi]; int n = cols.Length; var rowMap = new Dictionary<long, int>(); var rows = new List<ulong[]>();
        for (int g = 0; g < gens.Length; g++)
            for (int c = 0; c < n; c++)
            {
                int cc = c, gg = g;
                RhoColumn(gens[g], cols[c], (r, v) =>
                {
                    long rk = (long)gg * DIM + r;
                    if (!rowMap.TryGetValue(rk, out int ri)) { ri = rows.Count; rowMap[rk] = ri; rows.Add(new ulong[n]); }
                    rows[ri][cc] = (rows[ri][cc] + (ulong)((v % (long)p + (long)p) % (long)p)) % p;
                });
            }
        var a = rows.ToArray(); var piv = rows.Count == 0 ? Array.Empty<int>() : XLA.RrefMod(ref a, n, p);
        var isPiv = new bool[n]; foreach (int c in piv) isPiv[c] = true;
        var list = new List<(int[], long[], int, long)>(); int ub = 0, fl = 0;
        for (int f = 0; f < n; f++)
        {
            if (isPiv[f]) continue; ub++;
            var x = new Q?[n]; x[f] = Q.One; bool ok = true;
            for (int i = 0; i < piv.Length && ok; i++) { var q = XLA.RatRec((p - a[i][f]) % p, p); if (q == null) ok = false; else x[piv[i]] = q; }
            if (!ok) { fl++; continue; }
            BigInteger den = BigInteger.One; foreach (var q in x) if (q != null) den = den * q.Value.D / BigInteger.GreatestCommonDivisor(den, q.Value.D);
            var ids = new List<int>(); var vals = new List<long>();
            for (int c = 0; c < n; c++) if (x[c] != null && !x[c]!.Value.IsZero) { ids.Add(cols[c]); vals.Add((long)(x[c]!.Value.N * (den / x[c]!.Value.D))); }
            var ia = ids.ToArray(); var va = vals.ToArray();
            if (Kint.Any(k => Rho(k.A, ia, va).Count != 0)) { fl++; continue; }      // exact verification under all six generators
            list.Add((ia, va, cols[f], (long)den));
        }
        _found[gi] = list; _ub[gi] = ub; _fl[gi] = fl;
    }

    public void Finish()
    {
        var all = new List<(int[] idx, long[] val, int piv, long pivval)>(); foreach (var l in _found) all.AddRange(l);
        UpperBound = _ub.Sum(); Failures = _fl.Sum(); N = all.Count;
        Idx = all.Select(x => x.idx).ToArray(); Val = all.Select(x => x.val).ToArray(); PivIdx = all.Select(x => x.piv).ToArray(); PivVal = all.Select(x => x.pivval).ToArray();
        Deg = new int[N]; Leg = new int[N]; TPar = new int[N]; PPar = new int[N]; Tri = new (int, int, int)[N];
        for (int i = 0; i < N; i++)
        {
            int c0 = Idx[i][0]; int b = c0 / NM, J = c0 % NM; int w = _wJ[J] ^ Geo.W[b];
            Deg[i] = _da[J] + _db[J] + _dc[J]; Tri[i] = (_da[J], _db[J], _dc[J]); Leg[i] = Geo.FType[b]; TPar[i] = w & 1; PPar[i] = (w >> 1) & 1;
            // every entry of the vector lies in the same block, so degree, leg type and class are well defined
            Nnz += Idx[i].Length; foreach (long v in Val[i]) MaxEntry = Math.Max(MaxEntry, Math.Abs(v));
        }
    }
    public bool InK(int i) => (Deg[i] & 3) == 1 || (Deg[i] & 3) == 2;

    /// <summary>Multiplicity of the trivial representation of so(1,3) (complexified: sl2 x sl2) in m (x) Lambda^k(m), by
    /// leg, from the weights: (0,0) - (1,1) - (1,-1) + (2,0).</summary>
    public static (int[] tangent, int[] fibre) WeightCount()
    {
        var w13 = new (int, int)[] { (1, 0), (-1, 0), (0, 1), (0, -1), (2, 0), (-2, 0), (0, 2), (0, -2), (1, 1), (1, -1), (-1, 1), (-1, -1), (0, 0), (0, 0) };
        var cur = new Dictionary<(int k, int a, int b), long> { [(0, 0, 0)] = 1 };
        foreach (var wv in w13) { var nw = new Dictionary<(int, int, int), long>(cur); foreach (var (key, mlt) in cur) { var kk = (key.k + 1, key.a + wv.Item1, key.b + wv.Item2); nw[kk] = (nw.TryGetValue(kk, out var o) ? o : 0) + mlt; } cur = nw; }
        var terms = new ((int, int) w, int s)[] { ((0, 0), 1), ((1, 1), -1), ((1, -1), -1), ((2, 0), 1) };
        int[] Count(IEnumerable<(int, int)> legs)
        {
            var res = new long[15];
            foreach (var (key, mlt) in cur) foreach (var wv in legs) foreach (var (tw, sg) in terms) if ((key.a + wv.Item1, key.b + wv.Item2) == tw) res[key.k] += sg * mlt;
            return res.Select(x => (int)x).ToArray();
        }
        return (Count(w13.Take(4)), Count(w13.Skip(4)));
    }
}

/// <summary>The quadratic system on the 216 invariants for one lambda and one operator of the family
///   O(w)_j = sum_{a&lt;b} g^a g^b ( cL G_jab w_ab + cR w_ab G_jab )   (E3A: cL = cR = -1):
///   Upsilon(T) = O(F_{B+T}) + kappa T = c + M T + Q(T,T) + kappa T   in the coordinates of the invariant basis.
/// Coordinates of an invariant Y: c_k = Y_lower[j_k][K_k] / (g_{j_k} pivval_k) at the pivot (j_k, K_k) of basis vector k.
/// The tables are validated by the caller against the dictionary reference implementation (full comparisons).</summary>
public sealed class Sys
{
    public const int NAX = 14, NM = 1 << NAX, DIM = NAX * NM;
    public readonly Geom Geo; public readonly Cliff<Q> Cl; public readonly InvBasis Inv; public readonly int N; public readonly int CL, CR;
    public readonly Dictionary<int, Q>[][] Forms;         // lower components of the basis invariants
    readonly int[] _rowStart, _rowInv; readonly long[] _rowLow;   // inverted index of lower components
    readonly (int[] i, int[] I, long[] u)[] _legs = new (int[], int[], long[])[NAX];
    public readonly long Dg; public readonly Q[] Den;
    public readonly Dictionary<(int, int), Q>[] Qx;       // coefficient of x_i x_l, i <= l
    public (int a, int b, Q co)[][] Qlist = Array.Empty<(int, int, Q)[]>();
    public Q[] B0 = Array.Empty<Q>(), Ch = Array.Empty<Q>(), C = Array.Empty<Q>(); public Q[,] L1 = new Q[0, 0], M = new Q[0, 0];
    public long QNnzRaw; public bool LinearPartsInSpan = true; public int LinearPartsVerified;
    public Dictionary<int, Q>[] Bf = Array.Empty<Dictionary<int, Q>>();

    public Sys(Geom geo, InvBasis inv, int cL = -1, int cR = -1)
    {
        Geo = geo; Inv = inv; N = inv.N; CL = cL; CR = cR; Cl = new Cliff<Q>(geo);
        Forms = new Dictionary<int, Q>[N][];
        var cnt = new int[DIM + 1];
        for (int i = 0; i < N; i++)
        {
            var f = Cliff<Q>.NewForm();
            for (int t = 0; t < inv.Idx[i].Length; t++) { int ix = inv.Idx[i][t]; f[ix / NM][ix % NM] = (Q)(inv.Val[i][t] * geo.G[ix / NM]); cnt[ix + 1]++; }
            Forms[i] = f;
        }
        for (int i = 0; i < DIM; i++) cnt[i + 1] += cnt[i];
        _rowStart = cnt; int tot = cnt[DIM]; _rowInv = new int[tot]; _rowLow = new long[tot]; var fill = new int[DIM];
        var li = new List<int>[NAX]; var lI = new List<int>[NAX]; var lu = new List<long>[NAX];
        for (int a = 0; a < NAX; a++) { li[a] = new(); lI[a] = new(); lu[a] = new(); }
        for (int i = 0; i < N; i++)
            for (int t = 0; t < inv.Idx[i].Length; t++)
            {
                int ix = inv.Idx[i][t]; long low = checked(inv.Val[i][t] * geo.G[ix / NM]);
                int pos = _rowStart[ix] + fill[ix]++; _rowInv[pos] = i; _rowLow[pos] = low;
                li[ix / NM].Add(i); lI[ix / NM].Add(ix % NM); lu[ix / NM].Add(low);
            }
        for (int a = 0; a < NAX; a++) _legs[a] = (li[a].ToArray(), lI[a].ToArray(), lu[a].ToArray());
        long lc = 1; foreach (long v in geo.G) { long av = Math.Abs(v); lc = lc / (long)BigInteger.GreatestCommonDivisor(lc, av) * av; }
        Dg = lc * lc;
        Den = new Q[N]; for (int k = 0; k < N; k++) Den[k] = (Q)(Dg * geo.G[inv.PivIdx[k] / NM] * inv.PivVal[k]);
        Qx = new Dictionary<(int, int), Q>[N];
    }

    /// <summary>Row k of the bilinear table: q[i,l] = Den[k] * (coordinate k of Q2(basis_i, basis_l)),
    /// Q2(T,S)_j = sum_{a != b; a,b != j} g^a g^b ( cL G_jab T_a S_b + cR T_a S_b G_jab ), so that O(T^T) = Q2(T,T).</summary>
    public void BuildQRow(int k)
    {
        var g = Geo.G; var GP = Cl.GPl; int n = N;
        int piv = Inv.PivIdx[k]; int j = piv / NM, Kp = piv % NM;
        var q = new long[n * n];
        checked
        {
            for (int a = 0; a < NAX; a++)
            {
                if (a == j) continue;
                var (ii, II, uu) = _legs[a];
                if (ii.Length == 0) continue;
                for (int b = 0; b < NAX; b++)
                {
                    if (b == j || b == a) continue;
                    var (m, x) = Cliff<Q>.Gam3(j, a, b);
                    int K = Kp ^ m;
                    long f = x * (CL * Cliff<Q>.Sgn(m, K) + CR * Cliff<Q>.Sgn(K, m)) * GP[m & K];
                    if (f == 0) continue;
                    if (Dg % (g[a] * g[b]) != 0) throw new InvalidOperationException("scaling");
                    f *= Dg / (g[a] * g[b]);
                    int baseB = b * NM;
                    for (int t = 0; t < ii.Length; t++)
                    {
                        int I = II[t], J = I ^ K; int s0 = _rowStart[baseB + J], s1 = _rowStart[baseB + J + 1];
                        if (s0 == s1) continue;
                        long coef = uu[t] * Cliff<Q>.Sgn(I, J) * GP[I & J] * f; int ro = ii[t] * n;
                        for (int s = s0; s < s1; s++) q[ro + _rowInv[s]] += coef * _rowLow[s];
                    }
                }
            }
        }
        var d = new Dictionary<(int, int), Q>(); long nnz = 0; var den = Den[k];
        for (int i = 0; i < n; i++)
            for (int l = i; l < n; l++)
            {
                long v1 = q[i * n + l], v2 = i == l ? 0 : q[l * n + i];
                if (v1 != 0) nnz++; if (v2 != 0) nnz++;
                var s = new BigInteger(v1) + v2;
                if (!s.IsZero) d[(i, l)] = new Q(s, 1) / den;
            }
        Qx[k] = d; Interlocked.Add(ref QNnzRaw, nnz);
    }

    public Q[] Coords(Dictionary<int, Q>[] Y)
    {
        var r = new Q[N];
        for (int k = 0; k < N; k++) { int piv = Inv.PivIdx[k]; int j = piv / NM; r[k] = Y[j].TryGetValue(piv % NM, out var v) ? v / (Q)(Geo.G[j] * Inv.PivVal[k]) : Q.Zero; }
        return r;
    }
    public Dictionary<int, Q>[] FromCoords(Q[] c)
    {
        var y = Cliff<Q>.NewForm();
        for (int i = 0; i < N; i++) if (!c[i].IsZero) for (int a = 0; a < NAX; a++) if (Forms[i][a].Count != 0) Cliff<Q>.AddTo(y[a], Forms[i][a], c[i]);
        return y;
    }
    /// <summary>Coordinates of an invariant one-form, with the full check that the one-form IS the combination.</summary>
    public Q[]? CoordsVerified(Dictionary<int, Q>[] Y) { var c = Coords(Y); return Cliff<Q>.Same(FromCoords(c), Y) ? c : null; }

    /// <summary>b0 (coordinates of B = sigma o Lambda), ch (constant part), L1 (linear part in A = B + T), then c and M.</summary>
    public void BuildLinearParts()
    {
        Bf = Cl.Bform();
        var b0 = CoordsVerified(Bf); if (b0 == null) { LinearPartsInSpan = false; b0 = Coords(Bf); }
        B0 = b0;
        var yh = Cl.E3(Cl.IsotropyTerm(), CL, CR); var ch = CoordsVerified(yh); if (ch == null) { LinearPartsInSpan = false; ch = Coords(yh); }
        Ch = ch; LinearPartsVerified = 2;
        L1 = new Q[N, N];
        for (int i = 0; i < N; i++)
        {
            var y = Cl.E3(Cl.StructureTerm(Forms[i]), CL, CR);
            Q[] ci;
            if (i < 12 || i % 17 == 0) { var cv = CoordsVerified(y); if (cv == null) { LinearPartsInSpan = false; cv = Coords(y); } ci = cv; LinearPartsVerified++; }
            else ci = Coords(y);
            for (int k = 0; k < N; k++) L1[k, i] = ci[k];
        }
    }
    public void Assemble()
    {
        C = new Q[N]; M = new Q[N, N]; Qlist = new (int, int, Q)[N][];
        var nz0 = Enumerable.Range(0, N).Where(i => !B0[i].IsZero).ToArray();
        for (int k = 0; k < N; k++)
        {
            Q v = Ch[k]; foreach (int i in nz0) v += L1[k, i] * B0[i];
            foreach (var ((i, l), co) in Qx[k])
            {
                if (!B0[i].IsZero && !B0[l].IsZero) v += co * B0[i] * B0[l];
                if (!B0[l].IsZero) M[k, i] += co * B0[l];
                if (!B0[i].IsZero) M[k, l] += co * B0[i];
            }
            C[k] = v;
            for (int i = 0; i < N; i++) M[k, i] += L1[k, i];
            Qlist[k] = Qx[k].OrderBy(e => e.Key).Select(e => (e.Key.Item1, e.Key.Item2, e.Value)).ToArray();
        }
    }
    /// <summary>Exact residual Upsilon_kappa(T) in coordinates.</summary>
    public Q[] Fx(Q[] T, Q kappa)
    {
        var r = new Q[N];
        var nz = Enumerable.Range(0, N).Where(i => !T[i].IsZero).ToArray();
        for (int k = 0; k < N; k++)
        {
            Q v = C[k] + kappa * T[k]; foreach (int i in nz) if (!M[k, i].IsZero) v += M[k, i] * T[i];
            foreach (var (a, b, co) in Qlist[k]) if (!T[a].IsZero && !T[b].IsZero) v += co * T[a] * T[b];
            r[k] = v;
        }
        return r;
    }
    /// <summary>Coordinates of O(T^T) from the table.</summary>
    public Q[] QuadCoords(Q[] T)
    {
        var r = new Q[N];
        for (int k = 0; k < N; k++) { Q v = Q.Zero; foreach (var (a, b, co) in Qlist[k]) if (!T[a].IsZero && !T[b].IsZero) v += co * T[a] * T[b]; r[k] = v; }
        return r;
    }
    /// <summary>Coordinates of O(F_{B+T}) from b0, ch, L1 and the table (not through c and M).</summary>
    public Q[] CurvCoordsFromRawTables(Q[] T)
    {
        var A = new Q[N]; for (int i = 0; i < N; i++) A[i] = B0[i] + T[i];
        var nz = Enumerable.Range(0, N).Where(i => !A[i].IsZero).ToArray(); var r = new Q[N];
        for (int k = 0; k < N; k++)
        {
            Q v = Ch[k]; foreach (int i in nz) v += L1[k, i] * A[i];
            foreach (var ((i, l), co) in Qx[k]) if (!A[i].IsZero && !A[l].IsZero) v += co * A[i] * A[l];
            r[k] = v;
        }
        return r;
    }
    /// <summary>Exact Jacobian d Upsilon / dT at T.</summary>
    public Q[,] Jx(Q[] T, Q kappa)
    {
        var jm = (Q[,])M.Clone();
        for (int k = 0; k < N; k++)
        {
            jm[k, k] += kappa;
            foreach (var (a, b, co) in Qlist[k]) { if (!T[b].IsZero) jm[k, a] += co * T[b]; if (!T[a].IsZero) jm[k, b] += co * T[a]; }
        }
        return jm;
    }
}

/// <summary>The system restricted to a coordinate subspace (index list Piv of the 216 coordinates) that is stable:
/// exact rational data and floating-point copies.</summary>
public sealed class WSys
{
    public readonly int[] Piv; public readonly int Mdim; public readonly Q[] C; public readonly Q[,] M; public readonly (int a, int b, Q co)[][] Qd;
    public readonly double[] Cf; public readonly double[,] Mf; public readonly (int a, int b, double co)[][] Qf;
    public readonly bool Closed;      // the subspace is stable: no component of c, M, Q leaves it
    public int NnzC, NnzM, NnzQ;

    public WSys(Sys s, int[] piv)
    {
        Piv = piv; int m = Mdim = piv.Length; var pos = new int[s.N]; Array.Fill(pos, -1); for (int a = 0; a < m; a++) pos[piv[a]] = a;
        C = new Q[m]; M = new Q[m, m]; Qd = new (int, int, Q)[m][]; bool closed = true;
        for (int k = 0; k < s.N; k++)
        {
            int pk = pos[k];
            if (pk < 0)
            {
                if (!s.C[k].IsZero) closed = false;
                foreach (int i in piv) if (!s.M[k, i].IsZero) closed = false;
                foreach (var (a, b, _) in s.Qlist[k]) if (pos[a] >= 0 && pos[b] >= 0) closed = false;
                continue;
            }
            C[pk] = s.C[k]; for (int i = 0; i < m; i++) M[pk, i] = s.M[k, piv[i]];
            Qd[pk] = s.Qlist[k].Where(e => pos[e.a] >= 0 && pos[e.b] >= 0).Select(e => (pos[e.a], pos[e.b], e.co)).ToArray();
        }
        Closed = closed;
        Cf = C.Select(Fl.D).ToArray(); Mf = new double[m, m]; for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) Mf[i, j] = Fl.D(M[i, j]);
        Qf = Qd.Select(r => r.Select(e => (e.a, e.b, Fl.D(e.co))).ToArray()).ToArray();
        NnzC = C.Count(x => !x.IsZero); foreach (var x in M) if (!x.IsZero) NnzM++; NnzQ = Qd.Sum(r => r.Length);
    }
    public double[] F(double[] T, double kap)
    {
        int m = Mdim; var r = new double[m];
        for (int k = 0; k < m; k++) { double v = Cf[k] + kap * T[k]; for (int i = 0; i < m; i++) v += Mf[k, i] * T[i]; foreach (var (a, b, co) in Qf[k]) v += co * T[a] * T[b]; r[k] = v; }
        return r;
    }
    public double[,] J(double[] T, double kap)
    {
        int m = Mdim; var jm = (double[,])Mf.Clone();
        for (int k = 0; k < m; k++) { jm[k, k] += kap; foreach (var (a, b, co) in Qf[k]) { jm[k, a] += co * T[b]; jm[k, b] += co * T[a]; } }
        return jm;
    }
    /// <summary>Symmetric bilinear Q(u,v) (exact).</summary>
    public Q[] Qsym(Q[] u, Q[] v)
    {
        int m = Mdim; var r = new Q[m]; var half = Q.F(1, 2);
        for (int k = 0; k < m; k++)
        {
            Q acc = Q.Zero;
            foreach (var (a, b, co) in Qd[k])
            {
                if (!u[a].IsZero && !v[b].IsZero) acc += co * u[a] * v[b];
                if (!u[b].IsZero && !v[a].IsZero) acc += co * u[b] * v[a];
            }
            r[k] = acc * half;
        }
        return r;
    }
    public Q[] Mapply(Q[] u)
    {
        int m = Mdim; var r = new Q[m];
        for (int k = 0; k < m; k++) { Q acc = Q.Zero; for (int i = 0; i < m; i++) if (!u[i].IsZero && !M[k, i].IsZero) acc += M[k, i] * u[i]; r[k] = acc; }
        return r;
    }
    /// <summary>Newton iteration in floating point; returns false if it does not converge.</summary>
    public bool Newton(ref double[] T, double kap, int maxIt = 30)
    {
        var t = (double[])T.Clone();
        for (int it = 0; it < maxIt; it++)
        {
            var r = F(t, kap); double rm = r.Max(Math.Abs), tm = t.Max(Math.Abs);
            if (rm < 1e-13 * (1 + tm * tm + Math.Abs(kap) * tm)) { T = t; return true; }
            var d = Fl.Solve(J(t, kap), r); if (d == null) return false;
            for (int i = 0; i < t.Length; i++) t[i] -= d[i];
            if (t.Any(x => !double.IsFinite(x))) return false;
        }
        { var r = F(t, kap); if (r.Max(Math.Abs) < 1e-9) { T = t; return true; } }
        return false;
    }
}

/// <summary>Floating-point helpers. Floating point only PROPOSES (starting points, approximate inverses, weights, boxes,
/// pivots); no verdict is taken from it except where a check is explicitly labelled float-only.</summary>
public static class Fl
{
    public static double D(Q q)
    {
        if (q.IsZero) return 0.0;
        // scale to keep 80 significant bits before the conversion
        int sh = (int)(q.D.GetBitLength() - q.N.GetBitLength()) + 80;
        var num = sh >= 0 ? (q.N << sh) / q.D : (q.N >> -sh) / q.D;
        return Math.ScaleB((double)num, -sh);
    }
    /// <summary>Exact dyadic value of a double.</summary>
    public static Q Exact(double v)
    {
        if (v == 0.0) return Q.Zero;
        if (!double.IsFinite(v)) throw new ArgumentException("not finite");
        long bits = BitConverter.DoubleToInt64Bits(v); bool neg = bits < 0; int e = (int)((bits >> 52) & 0x7FF); long mant = bits & 0xFFFFFFFFFFFFFL;
        if (e == 0) e++; else mant |= 1L << 52;
        e -= 1075; BigInteger n = mant; if (neg) n = -n;
        return e >= 0 ? new Q(n << e, 1) : new Q(n, BigInteger.One << -e);
    }
    /// <summary>round(v * 2^p) as an integer.</summary>
    public static BigInteger RoundScaled(double v, int p)
    {
        var q = Exact(v); var num = q.N << p; var den = q.D;
        var two = num * 2 + (num.Sign >= 0 ? den : -den);
        return BigInteger.Divide(two, den * 2);
    }
    public static double[]? Solve(double[,] a0, double[] b0)
    {
        int n = b0.Length; var a = (double[,])a0.Clone(); var b = (double[])b0.Clone();
        for (int c = 0; c < n; c++)
        {
            int p = c; double best = Math.Abs(a[c, c]);
            for (int i = c + 1; i < n; i++) { double v = Math.Abs(a[i, c]); if (v > best) { best = v; p = i; } }
            if (best == 0.0 || !double.IsFinite(best)) return null;
            if (p != c) { for (int t = c; t < n; t++) (a[c, t], a[p, t]) = (a[p, t], a[c, t]); (b[c], b[p]) = (b[p], b[c]); }
            double inv = 1.0 / a[c, c];
            for (int i = c + 1; i < n; i++)
            {
                double f = a[i, c] * inv; if (f == 0.0) continue;
                for (int t = c + 1; t < n; t++) a[i, t] -= f * a[c, t];
                b[i] -= f * b[c];
            }
        }
        var x = new double[n];
        for (int i = n - 1; i >= 0; i--) { double s = b[i]; for (int t = i + 1; t < n; t++) s -= a[i, t] * x[t]; x[i] = s / a[i, i]; }
        return x;
    }
    /// <summary>Sign of the determinant by elimination with partial pivoting (floating point; 0 if a pivot vanishes).</summary>
    public static int DetSign(double[,] a0)
    {
        int n = a0.GetLength(0); var a = (double[,])a0.Clone(); int sgn = 1;
        for (int c = 0; c < n; c++)
        {
            int p = c; for (int i = c + 1; i < n; i++) if (Math.Abs(a[i, c]) > Math.Abs(a[p, c])) p = i;
            if (a[p, c] == 0.0) return 0;
            if (p != c) { sgn = -sgn; for (int t = 0; t < n; t++) (a[c, t], a[p, t]) = (a[p, t], a[c, t]); }
            if (a[c, c] < 0) sgn = -sgn;
            for (int i = c + 1; i < n; i++) { double f = a[i, c] / a[c, c]; if (f == 0.0) continue; for (int t = c; t < n; t++) a[i, t] -= f * a[c, t]; }
        }
        return sgn;
    }
    public static double[,]? Inverse(double[,] a0)
    {
        int n = a0.GetLength(0); var a = new double[n, 2 * n];
        for (int i = 0; i < n; i++) { for (int j = 0; j < n; j++) a[i, j] = a0[i, j]; a[i, n + i] = 1.0; }
        for (int c = 0; c < n; c++)
        {
            int p = c; double best = Math.Abs(a[c, c]);
            for (int i = c + 1; i < n; i++) { double v = Math.Abs(a[i, c]); if (v > best) { best = v; p = i; } }
            if (best == 0.0 || !double.IsFinite(best)) return null;
            if (p != c) for (int t = 0; t < 2 * n; t++) (a[c, t], a[p, t]) = (a[p, t], a[c, t]);
            double inv = 1.0 / a[c, c];
            for (int t = 0; t < 2 * n; t++) a[c, t] *= inv;
            for (int i = 0; i < n; i++)
            {
                if (i == c) continue; double f = a[i, c]; if (f == 0.0) continue;
                for (int t = 0; t < 2 * n; t++) a[i, t] -= f * a[c, t];
            }
        }
        var r = new double[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) r[i, j] = a[i, n + j];
        return r;
    }
    /// <summary>Gaussian elimination with complete pivoting on an nr x nc matrix; returns the chosen pivot rows and columns.</summary>
    public static (int[] rows, int[] cols) CompletePivots(double[,] a0, int want)
    {
        int nr = a0.GetLength(0), nc = a0.GetLength(1); var a = (double[,])a0.Clone();
        var usedR = new bool[nr]; var usedC = new bool[nc]; var rows = new List<int>(); var cols = new List<int>();
        for (int step = 0; step < want; step++)
        {
            int pr = -1, pc = -1; double best = 0.0;
            for (int i = 0; i < nr; i++) { if (usedR[i]) continue; for (int j = 0; j < nc; j++) { if (usedC[j]) continue; double v = Math.Abs(a[i, j]); if (v > best) { best = v; pr = i; pc = j; } } }
            if (pr < 0) break;
            usedR[pr] = true; usedC[pc] = true; rows.Add(pr); cols.Add(pc);
            double inv = 1.0 / a[pr, pc];
            for (int i = 0; i < nr; i++)
            {
                if (usedR[i]) continue; double f = a[i, pc] * inv; if (f == 0.0) continue;
                for (int j = 0; j < nc; j++) if (!usedC[j]) a[i, j] -= f * a[pr, j];
            }
        }
        return (rows.ToArray(), cols.ToArray());
    }
}
