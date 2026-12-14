using System.Numerics;
using P665;
using P666;
using P672;

namespace P680;

using MV = Dictionary<int, Q>;

/// <summary>Own greatest common divisor and least common multiple on big integers.</summary>
public static class Ar
{
    public static BigInteger CommonDivisor(BigInteger a, BigInteger b) { a = BigInteger.Abs(a); b = BigInteger.Abs(b); while (!b.IsZero) { var t = a % b; a = b; b = t; } return a; }
    public static BigInteger Lcm(BigInteger a, BigInteger b) => a.IsZero || b.IsZero ? BigInteger.Zero : BigInteger.Abs(a / CommonDivisor(a, b) * b);
    public static BigInteger LcmDen(IEnumerable<Q> qs) { BigInteger d = BigInteger.One; foreach (var q in qs) d = Lcm(d, q.D); return d; }
    public static Q Abs(Q q) => q.Sign < 0 ? -q : q;
}

/// <summary>A finite family of vectors of V = m* (x) Cl(m) in one frame: integer upper components Up (T^r), integer
/// lower components Low = g Up, and the inverted index of the upper components. Vector i equals Scale[i] times the
/// vector it was built from.</summary>
public sealed class VSet
{
    public const int NM = Frame.NM, DIM = Frame.DIM;
    public readonly int N; public readonly int[][] Idx; public readonly Int128[][] Low; public readonly long[][] Up; public readonly BigInteger[] Scale;
    public readonly int[] RowStart, RowInv; public readonly long[] RowVal; public readonly bool[] HasRow = new bool[DIM];

    public VSet(StabSector sec)
    {
        N = sec.N; Idx = sec.Idx; Low = sec.Low; Up = sec.St.T.Select(v => v.Val).ToArray(); Scale = Enumerable.Repeat(BigInteger.One, N).ToArray();
        RowStart = sec.St.RowStart; RowInv = sec.St.RowInv; RowVal = sec.St.RowVal;
        for (int r = 0; r < DIM; r++) HasRow[r] = RowStart[r + 1] > RowStart[r];
    }
    /// <summary>From rational lower components (one multivector per leg).</summary>
    public VSet(IReadOnlyList<MV[]> lower, long[] g)
    {
        N = lower.Count; Idx = new int[N][]; Low = new Int128[N][]; Up = new long[N][]; Scale = new BigInteger[N];
        for (int i = 0; i < N; i++)
        {
            var ents = new List<(int ix, Q up)>();
            for (int a = 0; a < Frame.NAX; a++) foreach (var (k, v) in lower[i][a]) if (!v.IsZero) ents.Add((a * NM + k, v / (Q)g[a]));
            ents.Sort((x, y) => x.ix.CompareTo(y.ix));
            var s = Ar.LcmDen(ents.Select(e => e.up)); Scale[i] = s;
            Idx[i] = ents.Select(e => e.ix).ToArray(); Up[i] = ents.Select(e => (long)(e.up.N * (s / e.up.D))).ToArray();
            Low[i] = Idx[i].Select((ix, t) => (Int128)Up[i][t] * g[ix / NM]).ToArray();
        }
        var cnt = new int[DIM + 1];
        foreach (var ix in Idx) foreach (int r in ix) cnt[r + 1]++;
        for (int r = 0; r < DIM; r++) cnt[r + 1] += cnt[r];
        RowStart = cnt; RowInv = new int[cnt[DIM]]; RowVal = new long[cnt[DIM]]; var fill = new int[DIM];
        for (int i = 0; i < N; i++) for (int t = 0; t < Idx[i].Length; t++) { int r = Idx[i][t]; int pos = RowStart[r] + fill[r]++; RowInv[pos] = i; RowVal[pos] = Up[i][t]; }
        for (int r = 0; r < DIM; r++) HasRow[r] = RowStart[r + 1] > RowStart[r];
    }

    /// <summary>F[i,j] = sum_r Up_i^r pn(r) (X v_j)_r, numerators over the returned denominator.</summary>
    public BigInteger[,] Form(Func<Scratch, Scratch, int[], Int128[], BigInteger> apply, long[] pn, out BigInteger den)
    {
        var m = new BigInteger[N, N]; var dens = new BigInteger[N]; var self = this;
        Parallel.For(0, N, Report.PO, () => (s1: new Scratch(), s2: new Scratch(), acc: new BigInteger[N], hit: new List<int>()), (j, _, st) =>
        {
            dens[j] = apply(st.s1, st.s2, self.Idx[j], self.Low[j]); var (ix, vl) = st.s1.Take(); var acc = st.acc; var hit = st.hit;
            for (int t = 0; t < ix.Length; t++)
            {
                int r = ix[t]; BigInteger yp = (BigInteger)vl[t] * pn[r % NM];
                for (int q = self.RowStart[r]; q < self.RowStart[r + 1]; q++) { int i = self.RowInv[q]; if (acc[i].IsZero) hit.Add(i); acc[i] += self.RowVal[q] * yp; }
            }
            foreach (int i in hit) { var v = acc[i]; acc[i] = BigInteger.Zero; if (!v.IsZero) m[i, j] = v; }
            hit.Clear();
            return st;
        }, _ => { });
        den = N > 0 ? dens[0] : BigInteger.One; if (dens.Any(d => d != dens[0])) throw new InvalidOperationException("denominator not constant");
        return m;
    }
}

/// <summary>The invariants spanning the stable subspace, in one frame: integer lower components; entry m equals
/// Scale[m] times the basis invariant b_m.</summary>
public sealed class InvTab
{
    public readonly int M; public readonly (int a, int n, long c)[][] Ent; public readonly BigInteger[] Scale;
    public InvTab(IReadOnlyList<MV[]> lower)
    {
        M = lower.Count; Ent = new (int, int, long)[M][]; Scale = new BigInteger[M];
        for (int m = 0; m < M; m++)
        {
            var s = Ar.LcmDen(lower[m].SelectMany(x => x.Values)); Scale[m] = s; var l = new List<(int, int, long)>();
            for (int a = 0; a < Frame.NAX; a++) foreach (var (k, v) in lower[m][a].OrderBy(e => e.Key)) if (!v.IsZero) l.Add((a, k, (long)(v.N * (s / v.D))));
            Ent[m] = l.ToArray();
        }
    }
}

/// <summary>The second variation of the cubic of the action on the FULL space, as bilinear forms on a vector family.
/// For the member r the cubic is c3(T) = &lt;T, O_r(T^T)&gt; = 2 sum_{j,a,b distinct} g^j g^a g^b scal(Gam_jab T_j T_a T_b),
/// Gam_jab = (1 + r Omega^) G_j G_a G_b (totally antisymmetric, cyclic under the scalar part), so its pairing-gradient is
///   N(T)_j = -2 sum_{a != b, both != j} g^a g^b ( Gam T_a T_b + T_a T_b Gam + T_a Gam T_b )
/// and
///   (dN(T) t)_j = -2 sum_{a != b, both != j} g^a g^b ( Gam T_a t_b - Gam t_b T_a + T_a t_b Gam - t_b T_a Gam + T_a Gam t_b - t_b Gam T_a ).
/// For monomials Gam = e_gm, T_a = e_n, t_b = e_K the bracket is S * (e_gm e_n e_K) with
///   S = 1 - x + y z - x y z + y - x z,  x, y, z = commutation signs of (n,K), (gm,n), (gm,K).
/// Part A uses Gam = G_j G_a G_b; part W uses Gam = omegaSign Omega G_j G_a G_b, Omega = the top monomial of the frame
/// (the factor 1/root of Omega^ is left to the caller; omegaSign = -1 when the frame has the opposite orientation).
/// Raw integer form of the invariant m:  R_m[i,j] = sum_r Up_i^r pn(r) ( 36 * dN_part(Scale_m b_m) v_j )_r.
/// The routine accumulates, per sector block, sum_m coef[c][m] R_m for each requested combination c and
/// sum_m absW[m] |R_m| (an entrywise bound for every combination with |coefficient_m| &lt;= absW[m]).</summary>
public sealed class HessForms
{
    public const int NAX = Frame.NAX, NM = Frame.NM, DIM = Frame.DIM, FULL = Frame.FULL;
    public Int128[][][] Acc = Array.Empty<Int128[][]>();     // [combination][sector] flat n_s x n_s
    public Int128[][] Abs = Array.Empty<Int128[]>();         // [sector]
    public long Cross; public long Combos;

    sealed class MTab { public int[] BStart = new int[NAX + 1]; public int[] EN = Array.Empty<int>(); public byte[] EPar = Array.Empty<byte>(); public int[] TRowBase = Array.Empty<int>(), TGm = Array.Empty<int>(), TM2 = Array.Empty<int>(); public long[] TCo = Array.Empty<long>(); public byte[] TY = Array.Empty<byte>(), TPg = Array.Empty<byte>(); }

    static int Par(int x) => BitOperations.PopCount((uint)x) & 1;

    public HessForms(Frame f, InvTab tab, bool omega, VSet W, int[] sectorOf, int[] local, int[] secSize, Int128[][] coef, Int128[] absW, int omegaSign = 1)
    {
        if (f.Lcm != 6) throw new InvalidOperationException("frame scale"); int nsec = secSize.Length, nc = coef.Length, M = tab.M;
        // ---- tables per invariant and input leg
        var tabs = new MTab[M]; var g = f.G;
        Parallel.For(0, M, Report.PO, m =>
        {
            var mt = new MTab(); var en = new List<int>(); var ep = new List<byte>(); var rb = new List<int>(); var gm = new List<int>(); var m2 = new List<int>(); var co = new List<long>(); var ty = new List<byte>(); var pg = new List<byte>();
            for (int b = 0; b < NAX; b++)
            {
                mt.BStart[b] = en.Count;
                foreach (var (a, n, c) in tab.Ent[m])
                {
                    if (a == b) continue;
                    en.Add(n); ep.Add((byte)Par(n)); long wab = -2 * 36 / (g[a] * g[b]); if (wab * g[a] * g[b] != -72) throw new InvalidOperationException("weight");
                    for (int j = 0; j < NAX; j++)
                    {
                        if (j == a || j == b) continue;
                        var (m3, s3) = SOp.Gam3(f, j, a, b); int gmask = m3; long gco = s3;
                        if (omega) { gmask = FULL ^ m3; gco = checked(omegaSign * s3 * f.Coef(FULL, m3)); }
                        long cl = checked(checked(wab * gco) * checked(f.Coef(gmask, n) * c));
                        int y = (Par(gmask) & Par(n)) ^ Par(gmask & n);
                        rb.Add(j * NM); gm.Add(gmask); m2.Add(gmask ^ n); co.Add(cl); ty.Add((byte)y); pg.Add((byte)Par(gmask));
                    }
                }
            }
            mt.BStart[NAX] = en.Count; mt.EN = en.ToArray(); mt.EPar = ep.ToArray(); mt.TRowBase = rb.ToArray(); mt.TGm = gm.ToArray(); mt.TM2 = m2.ToArray(); mt.TCo = co.ToArray(); mt.TY = ty.ToArray(); mt.TPg = pg.ToArray();
            tabs[m] = mt;
        });
        // S as a function of the three anticommutation bits
        var stab = new int[8];
        for (int bits = 0; bits < 8; bits++) { int x = 1 - 2 * (bits & 1), y = 1 - 2 * ((bits >> 1) & 1), z = 1 - 2 * ((bits >> 2) & 1); stab[bits] = 1 - x + y * z - x * y * z + y - x * z; }
        Acc = new Int128[nc][][]; for (int c = 0; c < nc; c++) { Acc[c] = new Int128[nsec][]; for (int s = 0; s < nsec; s++) Acc[c][s] = new Int128[(long)secSize[s] * secSize[s]]; }
        Abs = new Int128[nsec][]; for (int s = 0; s < nsec; s++) Abs[s] = new Int128[(long)secSize[s] * secSize[s]];
        long cross = 0, combos = 0; var xl = f.XL; var gp = f.GP; var hasRow = W.HasRow; int nW = W.N;
        long[] pn = new long[NM]; for (int J = 0; J < NM; J++) pn[J] = -f.Coef(J, J);
        var acc0 = Acc; var abs0 = Abs;
        Parallel.For(0, nW, Report.PO, () => (buf: new Int128[DIM], touched: new List<int>(1 << 16), ai: new Int128[nW], hit: new List<int>()), (jv, _, st) =>
        {
            var (buf, touched, ai, hit) = st; var idx = W.Idx[jv]; var low = W.Low[jv]; int sj = sectorOf[jv], lj = local[jv], ns = secSize[sj]; long lc = 0;
            for (int m = 0; m < M; m++)
            {
                var mt = tabs[m]; var eN = mt.EN; var tRow = mt.TRowBase; var tGm = mt.TGm; var tM2 = mt.TM2; var tCo = mt.TCo; var tY = mt.TY; var tPg = mt.TPg; var ePar = mt.EPar;
                for (int t = 0; t < idx.Length; t++)
                {
                    int b = idx[t] / NM, K = idx[t] % NM; Int128 val = low[t]; int pK = Par(K);
                    int e0 = mt.BStart[b], e1 = mt.BStart[b + 1];
                    for (int e = e0; e < e1; e++)
                    {
                        int nn = eN[e]; int x = (ePar[e] & pK) ^ Par(nn & K); int q0 = 12 * e;
                        for (int q = q0; q < q0 + 12; q++)
                        {
                            int gmask = tGm[q]; int z = (tPg[q] & pK) ^ Par(gmask & K);
                            int S = stab[x | (tY[q] << 1) | (z << 2)]; if (S == 0) continue;
                            int mm = tM2[q]; int row = tRow[q] + (mm ^ K); if (!hasRow[row]) continue;
                            long c2 = gp[mm & K]; if ((BitOperations.PopCount((uint)(K & xl[mm])) & 1) != 0) c2 = -c2;
                            Int128 add = val * (Int128)(tCo[q] * S * c2);
                            if (buf[row] == 0) touched.Add(row);
                            buf[row] += add;
                        }
                    }
                    lc += (e1 - e0) * 12;
                }
                // flush
                foreach (int r in touched)
                {
                    var y = buf[r]; if (y == 0) continue; buf[r] = 0; Int128 yp = y * pn[r % NM];
                    for (int q = W.RowStart[r]; q < W.RowStart[r + 1]; q++) { int i = W.RowInv[q]; if (ai[i] == 0) hit.Add(i); ai[i] += W.RowVal[q] * yp; }
                }
                touched.Clear();
                foreach (int i in hit)
                {
                    var v = ai[i]; if (v == 0) continue; ai[i] = 0;
                    if (sectorOf[i] != sj) { Interlocked.Increment(ref cross); continue; }
                    long pos = (long)local[i] * ns + lj;
                    checked
                    {
                        for (int c = 0; c < nc; c++) { var cf = coef[c][m]; if (cf != 0) acc0[c][sj][pos] += cf * v; }
                        abs0[sj][pos] += absW[m] * (v < 0 ? -v : v);
                    }
                }
                hit.Clear();
            }
            Interlocked.Add(ref combos, lc);
            return st;
        }, _ => { });
        Cross = cross; Combos = combos;
    }
}

/// <summary>The linear isometry between the side-S frame (eta = (+,-,-,-)) and the side-T frame (eta = (-,-,-,+)) induced
/// by exchanging the base axes 0 and 3 (conjugation by a permutation matrix: a group automorphism mapping the isotropy
/// group of one frame onto that of the other). Phi[b,a]: image of the frame vector a of S in the frame of T.</summary>
public sealed class Transport
{
    public const int NAX = Frame.NAX, NM = Frame.NM;
    public readonly Q[,] Phi = new Q[NAX, NAX]; public readonly bool NoIsotropyPart, Isometry; public readonly int OmegaSign; readonly Frame _fT; readonly long[] _gS, _gT; readonly MV[] _gen = new MV[NAX];
    readonly Dictionary<int, MV> _cache = new();

    public Transport(GeoData gS, GeoData gT, Frame fT)
    {
        _fT = fT; _gS = gS.G; _gT = gT.G; int[] perm = { 3, 1, 2, 0 };
        // coordinates in the basis of T: 20 x 20 system on the entries (i, j), i < 4, j < 5
        var mb = new Q[20, 20];
        for (int k = 0; k < 20; k++) for (int i = 0; i < 4; i++) for (int j = 0; j < 5; j++) mb[i * 5 + j, k] = gT.B5[k][i, j];
        var minv = Lin.Inverse(mb); bool noIso = true;
        for (int a = 0; a < NAX; a++)
        {
            var img = new Q[20];
            for (int i = 0; i < 4; i++) for (int j = 0; j < 5; j++) { int pi = perm[i], pj = j < 4 ? perm[j] : 4; img[pi * 5 + pj] = gS.B5[a][i, j]; }
            for (int k = 0; k < 20; k++) { Q s = Q.Zero; for (int t = 0; t < 20; t++) if (!minv[k, t].IsZero && !img[t].IsZero) s += minv[k, t] * img[t]; if (k < NAX) Phi[k, a] = s; else if (!s.IsZero) noIso = false; }
        }
        NoIsotropyPart = noIso; bool iso = true;
        for (int a = 0; a < NAX; a++) for (int c = 0; c < NAX; c++) { Q s = Q.Zero; for (int b = 0; b < NAX; b++) s += Phi[b, a] * (Q)_gT[b] * Phi[b, c]; if (s != (a == c ? (Q)_gS[a] : Q.Zero)) iso = false; }
        Isometry = iso;
        for (int a = 0; a < NAX; a++) { _gen[a] = new MV(); for (int b = 0; b < NAX; b++) if (!Phi[b, a].IsZero) _gen[a][1 << b] = Phi[b, a]; }
        var top = Mono(Frame.FULL); OmegaSign = top.Count == 1 && top.TryGetValue(Frame.FULL, out var tv) ? (tv == Q.One ? 1 : tv == -Q.One ? -1 : 0) : 0;
    }
    MV Mono(int J)
    {
        lock (_cache) { if (_cache.TryGetValue(J, out var hit)) return hit; }
        var cur = new MV { [0] = Q.One };
        for (int a = 0; a < NAX; a++) if ((J >> a & 1) == 1) cur = GeoData.Mul(_fT, cur, _gen[a], Q.One);
        lock (_cache) { _cache[J] = cur; }
        return cur;
    }
    /// <summary>Lower components in the frame of T: t'_b = sum_a Phi[b,a] (g'_b / g_a) phi(t_a).</summary>
    public MV[] Apply(MV[] t)
    {
        var img = new MV[NAX]; var res = new MV[NAX];
        for (int a = 0; a < NAX; a++) { img[a] = new MV(); foreach (var (k, v) in t[a]) GeoData.AddTo(img[a], Mono(k), v); }
        for (int b = 0; b < NAX; b++) { res[b] = new MV(); for (int a = 0; a < NAX; a++) if (!Phi[b, a].IsZero && img[a].Count != 0) GeoData.AddTo(res[b], img[a], Phi[b, a] * (Q)_gT[b] / (Q)_gS[a]); }
        return res;
    }
}
