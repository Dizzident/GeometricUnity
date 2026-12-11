using System.Numerics;
using P665;
using P666;

namespace P667;

/// <summary>Invariants of the stabiliser of the ray (generators K_01, K_02, K_12 acting on the axes 0,1,2) in
/// V = m* (x) Cl(m), and the bilinear forms of the reduced ray-gauge operator on them.</summary>
public sealed class StabInv
{
    const int NAX = Cl.NAX, NM = Cl.NM, DIM = Cl.DIM;
    public readonly Geo Geo;
    public readonly List<Curved.SVec> T = new();
    public int UpperBound, Failures, CandidateDim, BlockCount, LargestBlock; public long MaxEntry;
    public int[] ByDegree = new int[15];
    public int[] Sector = Array.Empty<int>(), T3 = Array.Empty<int>(), Par = Array.Empty<int>(), BClass = Array.Empty<int>();
    public int[][] SecIdx = new int[4][];          // global indices of the invariants of each sector
    public int[] Local = Array.Empty<int>();       // position inside its sector
    public List<long[]> C13 = new(); public int C13UpperBound, C13Failures; public int[] C13Deg = Array.Empty<int>();
    // inverted index: V index -> (invariant, value)
    public int[] RowStart = Array.Empty<int>(), RowInv = Array.Empty<int>(); public long[] RowVal = Array.Empty<long>();
    public readonly (long[,] A, long D)[] Kint;

    static Dictionary<int, long> Rho(long[,] a, IEnumerable<(int idx, long v)> vec)
    {
        var res = new Dictionary<int, long>();
        foreach (var (i, v) in vec) Curved.RhoColumn(a, i, (r, x) => { long nv = checked((res.TryGetValue(r, out var o) ? o : 0) + v * x); if (nv == 0) res.Remove(r); else res[r] = nv; });
        return res;
    }
    public static IEnumerable<(int, long)> Items(Curved.SVec v) { for (int i = 0; i < v.Idx.Length; i++) yield return (v.Idx[i], v.Val[i]); }

    public StabInv(Geo geo)
    {
        Geo = geo; Kint = geo.K.Select(Geo.IntScaled).ToArray();
        ulong p = Fp.P1;
        var wJ = new int[NM]; var keyJ = new int[NM];
        for (int J = 0; J < NM; J++)
        {
            int w = 0; var pd = new int[6];
            for (int a = 0; a < NAX; a++) if ((J >> a & 1) == 1) { w ^= geo.W[a]; pd[Geo.Piece[a]]++; }
            int key = 0; for (int q = 0; q < 6; q++) key = key * 6 + pd[q];
            wJ[J] = w; keyJ[J] = key;
        }
        var groups = new SortedDictionary<long, List<int>>();
        for (int idx = 0; idx < DIM; idx++)
        {
            int b = idx / NM, J = idx % NM; int w = wJ[J] ^ geo.W[b]; int ws = w & 7;
            if (ws != 0 && ws != 7) continue;        // rotations by pi in the planes of the axes 0,1,2 (complexified stabiliser)
            CandidateDim++;
            long key = ((long)keyJ[J] * 6 + Geo.Piece[b]) * 16 + w;
            if (!groups.TryGetValue(key, out var l)) groups[key] = l = new(); l.Add(idx);
        }
        BlockCount = groups.Count; LargestBlock = groups.Values.Max(l => l.Count);
        var keys = groups.Keys.ToArray(); var found = new List<Curved.SVec>[keys.Length]; var ubs = new int[keys.Length]; var fails = new int[keys.Length];
        var gens = new[] { Kint[0].A, Kint[3].A }; var ver = new[] { Kint[0].A, Kint[1].A, Kint[3].A };
        Parallel.For(0, keys.Length, Report.PO, gi =>
        {
            var cols = groups[keys[gi]].ToArray(); int n = cols.Length; var rowMap = new Dictionary<long, int>(); var rows = new List<ulong[]>();
            for (int g = 0; g < gens.Length; g++)
                for (int c = 0; c < n; c++)
                {
                    int cc = c, gg = g;
                    Curved.RhoColumn(gens[g], cols[c], (r, v) =>
                    {
                        long rk = (long)gg * DIM + r;
                        if (!rowMap.TryGetValue(rk, out int ri)) { ri = rows.Count; rowMap[rk] = ri; rows.Add(new ulong[n]); }
                        rows[ri][cc] = (rows[ri][cc] + (ulong)((v % (long)p + (long)p) % (long)p)) % p;
                    });
                }
            var a = rows.ToArray(); var piv = XLA.RrefMod(ref a, n, p); var isPiv = new bool[n]; foreach (int c in piv) isPiv[c] = true;
            var list = new List<Curved.SVec>(); int ub = 0, fl = 0;
            for (int f = 0; f < n; f++)
            {
                if (isPiv[f]) continue; ub++;
                var x = new Q?[n]; x[f] = Q.One; bool ok = true;
                for (int i = 0; i < piv.Length && ok; i++) { var q = XLA.RatRec((p - a[i][f]) % p, p); if (q == null) ok = false; else x[piv[i]] = q; }
                if (!ok) { fl++; continue; }
                BigInteger den = BigInteger.One; foreach (var q in x) if (q != null) den = den * q.Value.D / BigInteger.GreatestCommonDivisor(den, q.Value.D);
                var ids = new List<int>(); var vals = new List<long>();
                for (int c = 0; c < n; c++) if (x[c] != null && !x[c]!.Value.IsZero) { ids.Add(cols[c]); vals.Add((long)(x[c]!.Value.N * (den / x[c]!.Value.D))); }
                var sv = new Curved.SVec { Idx = ids.ToArray(), Val = vals.ToArray(), Deg = Cl.DegOf(cols[0]), Cls = wJ[cols[0] % NM] ^ geo.W[cols[0] / NM] };
                if (ver.Any(k => Rho(k, Items(sv)).Count != 0)) { fl++; continue; }      // exact verification
                list.Add(sv);
            }
            found[gi] = list; ubs[gi] = ub; fails[gi] = fl;
        });
        var all = new List<Curved.SVec>(); foreach (var l in found) all.AddRange(l);
        UpperBound = ubs.Sum(); Failures = fails.Sum();
        // order: sector, Clifford parity, index-3 parity, degree
        int SecOf(Curved.SVec v) => (Cl.InK(v.Deg) ? 0 : 1) * 2 + ((v.Cls & 7) == 7 ? 1 : 0);
        T = all.Select((v, i) => (v, i)).OrderBy(x => SecOf(x.v)).ThenBy(x => x.v.Deg % 2).ThenBy(x => (x.v.Cls >> 3) & 1).ThenBy(x => x.v.Deg).ThenBy(x => x.i).Select(x => x.v).ToList();
        int nT = T.Count; Sector = new int[nT]; T3 = new int[nT]; Par = new int[nT]; BClass = new int[nT]; Local = new int[nT];
        var secLists = Enumerable.Range(0, 4).Select(_ => new List<int>()).ToArray();
        for (int i = 0; i < nT; i++)
        {
            var v = T[i]; ByDegree[v.Deg]++; Sector[i] = SecOf(v); T3[i] = (v.Cls >> 3) & 1; Par[i] = v.Deg % 2; BClass[i] = (v.Cls & 7) == 7 ? 1 : 0;
            Local[i] = secLists[Sector[i]].Count; secLists[Sector[i]].Add(i);
            foreach (long x in v.Val) MaxEntry = Math.Max(MaxEntry, Math.Abs(x));
        }
        for (int s = 0; s < 4; s++) SecIdx[s] = secLists[s].ToArray();
        // inverted index
        var cnt = new int[DIM + 1];
        foreach (var v in T) foreach (int ix in v.Idx) cnt[ix + 1]++;
        for (int i = 0; i < DIM; i++) cnt[i + 1] += cnt[i];
        RowStart = cnt; int tot = cnt[DIM]; RowInv = new int[tot]; RowVal = new long[tot]; var fill = new int[DIM];
        for (int i = 0; i < nT; i++) { var v = T[i]; for (int t = 0; t < v.Idx.Length; t++) { int ix = v.Idx[t]; int pos = RowStart[ix] + fill[ix]++; RowInv[pos] = i; RowVal[pos] = v.Val[t]; } }
        FindFullInvariants();
    }

    /// <summary>Invariants of the whole isotropy algebra inside V^stab: kernel of rho(K_03) (K_03 and the stabiliser
    /// generate so(eta)); every vector is verified exactly under all six generators.</summary>
    void FindFullInvariants()
    {
        ulong p = Fp.P1; var degs = new List<int>();
        foreach (var grp in Enumerable.Range(0, T.Count).GroupBy(i => (T[i].Deg, T[i].Cls)).OrderBy(g => g.Key))
        {
            var sel = grp.ToArray(); int n = sel.Length; var rowMap = new Dictionary<int, int>(); var rows = new List<ulong[]>();
            for (int c = 0; c < n; c++)
                foreach (var (r, v) in Rho(Kint[2].A, Items(T[sel[c]])))
                {
                    if (!rowMap.TryGetValue(r, out int ri)) { ri = rows.Count; rowMap[r] = ri; rows.Add(new ulong[n]); }
                    rows[ri][c] = (ulong)((v % (long)p + (long)p) % (long)p);
                }
            var a = rows.ToArray(); var piv = XLA.RrefMod(ref a, n, p); var isPiv = new bool[n]; foreach (int c in piv) isPiv[c] = true;
            for (int f = 0; f < n; f++)
            {
                if (isPiv[f]) continue; C13UpperBound++;
                var x = new Q[n]; x[f] = Q.One; bool ok = true;
                for (int i = 0; i < piv.Length && ok; i++) { var q = XLA.RatRec((p - a[i][f]) % p, p); if (q == null) ok = false; else x[piv[i]] = q.Value; }
                if (!ok) { C13Failures++; continue; }
                BigInteger den = BigInteger.One; foreach (var q in x) den = den * q.D / BigInteger.GreatestCommonDivisor(den, q.D);
                var coef = new long[T.Count]; for (int c = 0; c < n; c++) coef[sel[c]] = (long)(x[c].N * (den / x[c].D));
                var full = new Dictionary<int, long>();
                for (int i = 0; i < coef.Length; i++) if (coef[i] != 0) foreach (var (ix, v) in Items(T[i])) full[ix] = checked((full.TryGetValue(ix, out var o) ? o : 0) + coef[i] * v);
                var items = full.Where(kv => kv.Value != 0).Select(kv => (kv.Key, kv.Value)).ToList();
                if (Kint.Any(k => Rho(k.A, items).Count != 0)) { C13Failures++; continue; }
                C13.Add(coef); degs.Add(grp.Key.Deg);
            }
        }
        C13Deg = degs.ToArray();
    }

    /// <summary>Number of invariants of so(3) (complexified stabiliser) in m* (x) Lambda^k(m): multiplicity of weight 0
    /// minus multiplicity of weight 1 (all weights are integral).</summary>
    public static int[] CharacterCount()
    {
        int[] w3 = { 1, 0, -1, 0, 2, 1, 0, -1, -2, 1, 0, -1, 0, 0 };   // vector, scalar, quintet, vector, scalar, scalar
        var cur = new Dictionary<(int k, int a), long> { [(0, 0)] = 1 };
        foreach (int wv in w3) { var nw = new Dictionary<(int, int), long>(cur); foreach (var (key, mlt) in cur) { var kk = (key.k + 1, key.a + wv); nw[kk] = (nw.TryGetValue(kk, out var o) ? o : 0) + mlt; } cur = nw; }
        var res = new long[15];
        foreach (var (key, mlt) in cur) foreach (int wv in w3) { int wt = key.a + wv; if (wt == 0) res[key.k] += mlt; if (wt == 1) res[key.k] -= mlt; }
        return res.Select(x => (int)x).ToArray();
    }
}

/// <summary>One closed sector (Clifford part k/p, class b) of the reduced operator for one side and one Clifford sign.
/// All forms are G-lowered bilinear forms in the invariant basis, stored as integers over the stated denominators:
///   G, Gabs (the same Gram in the positive monomial form), Hn/3 (H = (2N + N')/3), An/Ad (A_nu), AIn/AId (A_I),
///   Bn/Bd (B), Cn/Cd (C), CKn/CKd (C_K), Csn/Csd (C_s = C + C_K - (al_nu/2) A_nu - (al_I/2) A_I).</summary>
public sealed class Sec
{
    public string Side = "", Name = ""; public int Eps, S, N; public int[] Deg = Array.Empty<int>(), T3 = Array.Empty<int>(), Par = Array.Empty<int>(), Glob = Array.Empty<int>();
    public long[,] G = new long[0, 0], Gabs = new long[0, 0], Hn = new long[0, 0], An = new long[0, 0], AIn = new long[0, 0], Bn = new long[0, 0], Cn = new long[0, 0], CKn = new long[0, 0], Csn = new long[0, 0];
    public long Ad, AId, Bd, Cd, CKd, Csd; public Q AlNu, AlI;
    public int[] E => Enumerable.Range(0, N).Where(i => Par[i] == 0).ToArray();
    public int[] O => Enumerable.Range(0, N).Where(i => Par[i] == 1).ToArray();
    public Q CVal(Q rho) => (Q)312 - (Q)Eps * Q.F(15, 2) / rho;
    public int[] Sel(Func<int, bool> f) => Enumerable.Range(0, N).Where(f).ToArray();

    /// <summary>Integer matrix = (positive factor) x [ sign * Khat(rho; c) + sum_k extra_k ] on the index list ix, where
    /// Khat = [[M_ee, C_s],[C_s^t, rho M_oo]], M = H - c G (congruent to K0 = C_s + x0 M for x0 > 0), and each extra is
    /// (coefficient on even-even block, coefficient on odd-odd block, parity-diagonal integer matrix).</summary>
    public BigInteger[,] KhatInt(int[] ix, Q rho, Q c, int sign = 1, (Q even, Q odd, BigInteger[,] m)[]? extras = null)
    {
        BigInteger F = BigInteger.One;
        void Clear(Q q) { F = F * q.D / BigInteger.GreatestCommonDivisor(F, q.D); }
        Clear(Q.F(1, 3)); Clear(c); Clear(rho / 3); Clear(rho * c); Clear(Q.F(1, Csd));
        if (extras != null) foreach (var (ev, od, _) in extras) { Clear(ev); Clear(od); }
        BigInteger I(Q q) { var v = q * new Q(F, 1); if (!v.D.IsOne) throw new InvalidOperationException("scaling"); return v.N * sign; }
        BigInteger aE = I(Q.F(1, 3)), bE = I(c), aO = I(rho / 3), bO = I(rho * c), fc = I(Q.F(1, Csd));
        int n = ix.Length; var k = new BigInteger[n, n];
        for (int a = 0; a < n; a++)
            for (int b = 0; b < n; b++)
            {
                int i = ix[a], j = ix[b]; bool ei = Par[i] == 0, ej = Par[j] == 0;
                if (ei != ej) k[a, b] = fc * Csn[i, j];
                else if (ei) k[a, b] = aE * Hn[i, j] - bE * G[i, j];
                else k[a, b] = aO * Hn[i, j] - bO * G[i, j];
            }
        if (extras != null)
            foreach (var (ev, od, m) in extras)
            {
                BigInteger fe = (ev * new Q(F, 1)).N, fo = (od * new Q(F, 1)).N;
                for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) { var v = m[ix[a], ix[b]]; if (v.IsZero) continue; bool ei = Par[ix[a]] == 0, ej = Par[ix[b]] == 0; if (ei != ej) throw new InvalidOperationException("extra term not parity-diagonal"); k[a, b] += (ei ? fe : fo) * v; }
            }
        return k;
    }

    /// <summary>The pencil s~ A_nu + sig~ A_I + [omega B] + C_s + x0 (H - c G) modulo a prime. Mode 0: without the B term;
    /// mode 1: real form of the complex pencil with + i omega B (conjugation by diag(1 on index-3-even, i on index-3-odd):
    /// entries + on even-even, - on odd-odd, - omega B on mixed; determinant = (-1)^(#odd) det);
    /// mode 2: the continuation omega -> i omega, i.e. - omega B, no conjugation.</summary>
    public ulong[][] PencilMod(Fp f, Q st, Q sgt, Q om, Q x0, Q c, int mode, int[]? rows = null, int[]? cols = null)
    {
        rows ??= Enumerable.Range(0, N).ToArray(); cols ??= rows;
        ulong ca = f.Mul(f.Of(st), f.Inv(f.Of(Ad))), cai = f.Mul(f.Of(sgt), f.Inv(f.Of(AId))), cb = f.Mul(f.Of(om), f.Inv(f.Of(Bd)));
        ulong cc = f.Inv(f.Of(Csd)), ch = f.Mul(f.Of(x0), f.Inv(3)), cg = f.Neg(f.Of(x0 * c));
        var m = new ulong[rows.Length][];
        for (int a = 0; a < rows.Length; a++)
        {
            int i = rows[a]; var row = new ulong[cols.Length];
            for (int b = 0; b < cols.Length; b++)
            {
                int j = cols[b];
                ulong v = f.Red(f.Mul(ca, f.Of(An[i, j])) + f.Mul(cai, f.Of(AIn[i, j])) + f.Mul(cc, f.Of(Csn[i, j])) + f.Mul(ch, f.Of(Hn[i, j])) + f.Mul(cg, f.Of(G[i, j])));
                ulong bv = Bn[i, j] == 0 ? 0 : f.Mul(cb, f.Of(Bn[i, j]));
                if (mode == 1) { if (T3[i] == T3[j]) { if (T3[i] == 1) v = f.Neg(v); if (bv != 0) throw new InvalidOperationException("B preserves the index-3 parity"); } else { if (v != 0) throw new InvalidOperationException("non-B term flips the index-3 parity"); v = f.Neg(bv); } }
                else if (mode == 2) v = f.Red(v + f.Neg(bv));
                row[b] = v;
            }
            m[a] = row;
        }
        return m;
    }
}

public sealed class Build
{
    const int NAX = Cl.NAX, NM = Cl.NM, DIM = Cl.DIM;
    public readonly Geo Geo; public readonly Cl Cl; public readonly StabInv Inv; public readonly Sec[] Secs = new Sec[4];
    public readonly Dictionary<string, long> CrossSector = new(), ParityViolations = new(), T3Violations = new();
    public bool Symmetries = true, GIsSignedGram = true, ShiftsExact = true, IsotropyAloneInSpan = true; public Q AlNu, AlI;
    public string GSignRule = "";
    public static readonly string[] SecNames = { "(k,0)", "(k,1)", "(p,0)", "(p,1)" };

    public Build(Geo geo, Cl cl, StabInv inv, Calc calc)
    {
        Geo = geo; Cl = cl; Inv = inv; int nT = inv.T.Count;
        // integer combinations
        Q[] nuq = Enumerable.Range(0, NAX).Select(c => geo.Nu[c] / (Q)geo.G[c]).ToArray(), trq = Enumerable.Range(0, NAX).Select(c => geo.Tr[c] / (Q)geo.G[c]).ToArray();
        static long Lcd(IEnumerable<Q> qs) { BigInteger d = BigInteger.One; foreach (var q in qs) d = d * q.D / BigInteger.GreatestCommonDivisor(d, q.D); return (long)d; }
        long ad = Lcd(nuq), aid = Lcd(trq), bd = Math.Abs(geo.G[3]);
        var lam = Enumerable.Range(0, 4).Select(m => Geo.IntScaled(geo.Lam[m])).ToArray();
        var cTerms = Enumerable.Range(0, 4).Select(m => (axis: m, a: lam[m].A, coef: Q.F(1, geo.G[m] * lam[m].D))).ToList();
        var ckTerms = calc.IsotropyTerms().Select(t => { var (a, d) = inv.Kint[t.k]; return (t.axis, a, coef: t.coef / (Q)(geo.G[t.axis] * d)); }).ToList();
        long cd = Lcd(cTerms.Select(t => t.coef)), ckd = Lcd(ckTerms.Select(t => t.coef));
        string[] names = { "G", "Gabs", "N", "Np", "A_nu", "A_I", "B", "C", "C_K" };
        var mats = new long[9][][,];
        for (int o = 0; o < 9; o++) { mats[o] = new long[4][,]; for (int s = 0; s < 4; s++) mats[o][s] = new long[inv.SecIdx[s].Length, inv.SecIdx[s].Length]; }
        var cross = new long[9]; var parViol = new long[9]; var t3Viol = new long[9];
        var pnAbs = cl.PnU.Select(Math.Abs).ToArray();
        Parallel.For(0, nT, Report.PO, () => (buf: new Int128[DIM], acc: new Int128[nT], touched: new List<int>(), hit: new List<int>()), (j, _, st) =>
        {
            var (buf, acc, touched, hit) = st; var tj = inv.T[j]; int sj = inv.Sector[j], lj = inv.Local[j];
            void Add(int r, Int128 v) { if (buf[r] == 0) touched.Add(r); buf[r] = checked(buf[r] + v); }
            void Flush(int o, long[] pn)
            {
                foreach (int r in touched)
                {
                    var y = buf[r]; buf[r] = 0; if (y == 0) continue; Int128 yp = checked(y * pn[r % NM]);
                    for (int q = inv.RowStart[r]; q < inv.RowStart[r + 1]; q++) { int i = inv.RowInv[q]; if (acc[i] == 0) hit.Add(i); acc[i] = checked(acc[i] + inv.RowVal[q] * yp); }
                }
                touched.Clear();
                foreach (int i in hit)
                {
                    var v = acc[i]; acc[i] = 0; if (v == 0) continue;
                    if (inv.Sector[i] != sj) { Interlocked.Increment(ref cross[o]); continue; }
                    bool flipPar = inv.Par[i] != inv.Par[j], flipT3 = inv.T3[i] != inv.T3[j];
                    if ((o <= 3) == flipPar) Interlocked.Increment(ref parViol[o]);
                    if ((o == 6) != flipT3) Interlocked.Increment(ref t3Viol[o]);
                    mats[o][sj][inv.Local[i], lj] = checked((long)v);
                }
                hit.Clear();
            }
            for (int t = 0; t < tj.Idx.Length; t++) Add(tj.Idx[t], (Int128)geo.G[tj.Idx[t] / NM] * tj.Val[t]);
            Flush(0, cl.PnU);
            for (int t = 0; t < tj.Idx.Length; t++) Add(tj.Idx[t], (Int128)Math.Abs(geo.G[tj.Idx[t] / NM]) * tj.Val[t]);
            Flush(1, pnAbs);
            for (int t = 0; t < tj.Idx.Length; t++) { long v = tj.Val[t]; cl.TildeColumn(Cl.Op.N, -1, tj.Idx[t], (r, x) => Add(r, (Int128)v * x)); }
            Flush(2, cl.PnU);
            for (int t = 0; t < tj.Idx.Length; t++) { long v = tj.Val[t]; cl.TildeColumn(Cl.Op.Np, -1, tj.Idx[t], (r, x) => Add(r, (Int128)v * x)); }
            Flush(3, cl.PnU);
            void Cov(Q[] q, long den) { for (int c = 0; c < NAX; c++) { if (q[c].IsZero) continue; long f = (long)(q[c] * (Q)den).N; for (int t = 0; t < tj.Idx.Length; t++) { long v = tj.Val[t] * f; cl.TildeColumn(Cl.Op.S, c, tj.Idx[t], (r, x) => Add(r, (Int128)v * x)); } } }
            Cov(nuq, ad); Flush(4, cl.PnU);
            Cov(trq, aid); Flush(5, cl.PnU);
            for (int t = 0; t < tj.Idx.Length; t++) { long v = tj.Val[t] * (bd / geo.G[3]); cl.TildeColumn(Cl.Op.S, 3, tj.Idx[t], (r, x) => Add(r, (Int128)v * x)); }
            Flush(6, cl.PnU);
            void Conn(List<(int axis, long[,] a, Q coef)> terms, long den)
            {
                foreach (var (axis, a, coef) in terms)
                {
                    long f = (long)(coef * (Q)den).N; var img = new Dictionary<int, long>();
                    for (int t = 0; t < tj.Idx.Length; t++) { long v = tj.Val[t]; Curved.RhoColumn(a, tj.Idx[t], (r, x) => { long nv = checked((img.TryGetValue(r, out var o2) ? o2 : 0) + v * x); if (nv == 0) img.Remove(r); else img[r] = nv; }); }
                    foreach (var (ix, v) in img) { long vv = checked(v * f); cl.TildeColumn(Cl.Op.S, axis, ix, (r, x) => Add(r, (Int128)vv * x)); }
                }
            }
            Conn(cTerms, cd); Flush(7, cl.PnU);
            Conn(ckTerms, ckd); Flush(8, cl.PnU);
            return st;
        }, _ => { });
        for (int o = 0; o < 9; o++) { CrossSector[names[o]] = cross[o]; ParityViolations[names[o]] = parViol[o]; T3Violations[names[o]] = t3Viol[o]; }
        // sectors
        for (int s = 0; s < 4; s++)
        {
            var gl = inv.SecIdx[s]; int n = gl.Length;
            var sec = new Sec { Side = geo.Side, Eps = cl.Eps, S = s, N = n, Name = $"{geo.Side} eps={(cl.Eps > 0 ? "+1" : "-1")} {SecNames[s]}", Glob = gl,
                Deg = gl.Select(i => inv.T[i].Deg).ToArray(), T3 = gl.Select(i => inv.T3[i]).ToArray(), Par = gl.Select(i => inv.Par[i]).ToArray(),
                G = mats[0][s], Gabs = mats[1][s], An = mats[4][s], AIn = mats[5][s], Bn = mats[6][s], Cn = mats[7][s], CKn = mats[8][s], Ad = ad, AId = aid, Bd = bd, Cd = cd, CKd = ckd };
            var hn = new long[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) hn[i, j] = checked(2 * mats[2][s][i, j] + mats[3][s][i, j]);
            sec.Hn = hn; Secs[s] = sec;
            for (int i = 0; i < n; i++) for (int j = 0; j <= i; j++)
                {
                    if (sec.G[i, j] != sec.G[j, i] || hn[i, j] != hn[j, i] || mats[2][s][i, j] != mats[2][s][j, i] || sec.Gabs[i, j] != sec.Gabs[j, i]) Symmetries = false;
                    if (sec.An[i, j] != -sec.An[j, i] || sec.AIn[i, j] != -sec.AIn[j, i] || sec.Bn[i, j] != -sec.Bn[j, i]) Symmetries = false;
                }
        }
        // G = sign x positive Gram
        bool tSide = geo.Side == "T";
        GSignRule = (tSide ? "(-1)^b" : "(-1)^(index-3 parity)") + (cl.Eps == 1 ? " x (-1)^(Clifford degree)" : "");
        for (int s = 0; s < 4; s++)
        {
            var sec = Secs[s];
            for (int i = 0; i < sec.N; i++) for (int j = 0; j < sec.N; j++)
                {
                    int si = SignOf(sec, i), sj2 = SignOf(sec, j);
                    if (sec.G[i, j] != si * sec.Gabs[i, j]) GIsSignedGram = false;
                    if (sec.G[i, j] != 0 && si != sj2) GIsSignedGram = false;
                }
        }
        // unitary shifts: (C + C_K) - (C + C_K)^t = al_nu A_nu + al_I A_I, solved from two entries, verified on all
        {
            Q X(Sec sec, int i, int j) => Q.F(sec.Cn[i, j] - sec.Cn[j, i], cd) + Q.F(sec.CKn[i, j] - sec.CKn[j, i], ckd);
            (Q, Q)? sol = null;
            var s0 = Secs[0]; var cand = new List<(int, int)>();
            for (int i = 0; i < s0.N && cand.Count < 4000; i++) for (int j = 0; j < i; j++) if (s0.An[i, j] != 0 || s0.AIn[i, j] != 0) cand.Add((i, j));
            for (int u = 0; u < cand.Count && sol == null; u++)
                for (int v = u + 1; v < cand.Count && sol == null; v++)
                {
                    var (i1, j1) = cand[u]; var (i2, j2) = cand[v];
                    Q a11 = Q.F(s0.An[i1, j1], ad), a12 = Q.F(s0.AIn[i1, j1], aid), a21 = Q.F(s0.An[i2, j2], ad), a22 = Q.F(s0.AIn[i2, j2], aid);
                    var det = a11 * a22 - a12 * a21; if (det.IsZero) continue;
                    Q r1 = X(s0, i1, j1), r2 = X(s0, i2, j2);
                    sol = ((r1 * a22 - a12 * r2) / det, (a11 * r2 - a21 * r1) / det);
                }
            if (sol == null) throw new InvalidOperationException("unitary shifts not solvable");
            (AlNu, AlI) = sol.Value;
            // is the antisymmetric part of C_K ALONE a combination of A_nu and A_I? (if not, only one multiple of C_K is admissible)
            foreach (var sec in Secs) for (int i = 0; i < sec.N && IsotropyAloneInSpan; i++) for (int j = 0; j < i; j++) if (sec.An[i, j] == 0 && sec.AIn[i, j] == 0 && sec.CKn[i, j] != sec.CKn[j, i]) { IsotropyAloneInSpan = false; break; }
            if (IsotropyAloneInSpan)
            {
                (Q, Q)? sk = null;
                for (int u = 0; u < cand.Count && sk == null; u++)
                    for (int v = u + 1; v < cand.Count && sk == null; v++)
                    {
                        var (i1, j1) = cand[u]; var (i2, j2) = cand[v];
                        Q a11 = Q.F(s0.An[i1, j1], ad), a12 = Q.F(s0.AIn[i1, j1], aid), a21 = Q.F(s0.An[i2, j2], ad), a22 = Q.F(s0.AIn[i2, j2], aid);
                        var det = a11 * a22 - a12 * a21; if (det.IsZero) continue;
                        Q r1 = Q.F(s0.CKn[i1, j1] - s0.CKn[j1, i1], ckd), r2 = Q.F(s0.CKn[i2, j2] - s0.CKn[j2, i2], ckd);
                        sk = ((r1 * a22 - a12 * r2) / det, (a11 * r2 - a21 * r1) / det);
                    }
                if (sk != null)
                    foreach (var sec in Secs) for (int i = 0; i < sec.N && IsotropyAloneInSpan; i++) for (int j = 0; j < i; j++)
                                if (Q.F(sec.CKn[i, j] - sec.CKn[j, i], ckd) != sk.Value.Item1 * Q.F(sec.An[i, j], ad) + sk.Value.Item2 * Q.F(sec.AIn[i, j], aid)) { IsotropyAloneInSpan = false; break; }
            }
            foreach (var sec in Secs)
            {
                sec.AlNu = AlNu; sec.AlI = AlI;
                // C_s over the denominator csd
                BigInteger dd = BigInteger.One; foreach (var q in new[] { Q.F(1, cd), Q.F(1, ckd), AlNu / 2 / ad, AlI / 2 / aid }) dd = dd * q.D / BigInteger.GreatestCommonDivisor(dd, q.D);
                long csd = (long)dd; long f1 = csd / cd, f2 = csd / ckd, f3 = (long)(AlNu / 2 / ad * (Q)csd).N, f4 = (long)(AlI / 2 / aid * (Q)csd).N;
                var cs = new long[sec.N, sec.N];
                for (int i = 0; i < sec.N; i++) for (int j = 0; j < sec.N; j++) cs[i, j] = checked(f1 * sec.Cn[i, j] + f2 * sec.CKn[i, j] - f3 * sec.An[i, j] - f4 * sec.AIn[i, j]);
                for (int i = 0; i < sec.N; i++) for (int j = 0; j < i; j++) if (cs[i, j] != cs[j, i]) ShiftsExact = false;
                sec.Csn = cs; sec.Csd = csd;
            }
        }
    }
    public int SignOf(Sec sec, int i)
    {
        int s = Geo.Side == "T" ? (sec.S % 2 == 0 ? 1 : -1) : (sec.T3[i] == 0 ? 1 : -1);
        if (Cl.Eps == 1 && sec.Par[i] == 1) s = -s;
        return s;
    }
}
