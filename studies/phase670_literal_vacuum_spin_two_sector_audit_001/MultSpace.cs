using System.Numerics;
using P665;
using P666;
using P667;

namespace P670;

/// <summary>Dense work vector on V with a duplicate-free list of touched indices.</summary>
public sealed class Buf
{
    public readonly Int128[] A = new Int128[Cl.DIM]; public readonly List<int> Touched = new(); readonly bool[] _in = new bool[Cl.DIM];
    public void Add(int r, Int128 v) { if (!_in[r]) { _in[r] = true; Touched.Add(r); } A[r] += v; }
    public void Clear() { foreach (int r in Touched) { A[r] = 0; _in[r] = false; } Touched.Clear(); }
    public bool IsZero() { foreach (int r in Touched) if (A[r] != 0) return false; return true; }
    public int NonZero() { int c = 0; foreach (int r in Touched) if (A[r] != 0) c++; return c; }
}

/// <summary>rho(A) on V for an integer matrix A (same map as phase666's Curved.RhoColumn, in a pre-sorted sparse form;
/// equality with the linked routine is tested at start-up by <see cref="SelfTest"/>).</summary>
public sealed class RhoMat
{
    const int NAX = Cl.NAX, NM = Cl.NM;
    readonly (int c, long v)[][] _vec = new (int, long)[NAX][];
    readonly (int c, int d, int between, long v)[] _pairs;
    public readonly long[,] A;
    public RhoMat(long[,] a)
    {
        A = a;
        for (int b = 0; b < NAX; b++) { var l = new List<(int, long)>(); for (int c = 0; c < NAX; c++) if (a[c, b] != 0) l.Add((c, a[c, b])); _vec[b] = l.ToArray(); }
        var p = new List<(int, int, int, long)>();
        for (int c = 0; c < NAX; c++) for (int d = 0; d < NAX; d++) { if (c == d || a[d, c] == 0) continue; int lo = Math.Min(c, d), hi = Math.Max(c, d); p.Add((c, d, ((1 << hi) - 1) & ~((1 << (lo + 1)) - 1), a[d, c])); }
        _pairs = p.ToArray();
    }
    public void Column(int idx, Int128 v, Buf dst)
    {
        int b = idx / NM, J = idx % NM;
        foreach (var (c, x) in _vec[b]) dst.Add(c * NM + J, v * x);
        foreach (var (c, d, between, x) in _pairs)
        {
            if ((J >> c & 1) == 0 || (J >> d & 1) == 1) continue;
            dst.Add(b * NM + (J ^ 1 << c ^ 1 << d), (Cl.Pop(J & between) & 1) == 0 ? v * x : -v * x);
        }
    }
    public void Apply(Buf src, Buf dst) { foreach (int r in src.Touched) { var v = src.A[r]; if (v != 0) Column(r, v, dst); } }
    public Dictionary<int, Int128> Apply(Dictionary<int, Int128> v, Buf work)
    {
        work.Clear(); foreach (var (i, x) in v) Column(i, x, work);
        var res = new Dictionary<int, Int128>(); foreach (int r in work.Touched) if (work.A[r] != 0) res[r] = work.A[r];
        work.Clear(); return res;
    }
    public bool SelfTest(int samples)
    {
        var rnd = new Random(670); var w = new Buf();
        for (int s = 0; s < samples; s++)
        {
            int idx = rnd.Next(Cl.DIM); w.Clear(); Column(idx, 1, w);
            var refd = new Dictionary<int, long>(); Curved.RhoColumn(A, idx, (r, x) => refd[r] = (refd.TryGetValue(r, out var o) ? o : 0) + x);
            foreach (var (r, x) in refd) { if (w.A[r] != x) return false; }
            foreach (int r in w.Touched) if (w.A[r] != 0 && !refd.ContainsKey(r)) return false;
        }
        w.Clear(); return true;
    }
}

/// <summary>Tilde maps (upper to lower components) of phase666's Clifford tables, applied to work vectors without
/// delegates (same entries as Cl.TildeColumn; tested at start-up).</summary>
public static class Tilde
{
    const int NAX = Cl.NAX, NM = Cl.NM;
    /// <summary>dst += f * (2 N~ + N~') e_idx * v</summary>
    public static void H(Cl cl, int idx, Int128 v, Buf dst)
    {
        int b = idx / NM, J = idx % NM;
        for (int j = 0; j < NAX; j++) { if (j == b) continue; long x = 2 * cl.Nt(j, b)[J] + cl.Npt(j, b)[J]; if (x != 0) dst.Add(j * NM + (J ^ (1 << j) ^ (1 << b)), v * x); }
    }
    public static void N(Cl cl, bool prime, int idx, Int128 v, Buf dst)
    {
        int b = idx / NM, J = idx % NM;
        for (int j = 0; j < NAX; j++) { if (j == b) continue; long x = prime ? cl.Npt(j, b)[J] : cl.Nt(j, b)[J]; if (x != 0) dst.Add(j * NM + (J ^ (1 << j) ^ (1 << b)), v * x); }
    }
    /// <summary>dst += v * St[c] e_idx  (sigma(theta^c) = St[c] / g_c)</summary>
    public static void S(Cl cl, int c, int idx, Int128 v, Buf dst)
    {
        int b = idx / NM, J = idx % NM; if (b == c) return;
        for (int j = 0; j < NAX; j++) { if (j == b || j == c) continue; long x = cl.St(c, j, b)[J]; if (x != 0) dst.Add(j * NM + (J ^ (1 << j) ^ (1 << b) ^ (1 << c)), v * x); }
    }
    public static bool SelfTest(Cl cl, int samples)
    {
        var rnd = new Random(671); var w = new Buf();
        for (int s = 0; s < samples; s++)
        {
            int idx = rnd.Next(Cl.DIM); int c = rnd.Next(NAX);
            foreach (int kind in new[] { 0, 1, 2 })
            {
                w.Clear(); if (kind == 0) N(cl, false, idx, 1, w); else if (kind == 1) N(cl, true, idx, 1, w); else S(cl, c, idx, 1, w);
                var refd = new Dictionary<int, long>(); cl.TildeColumn(kind == 0 ? Cl.Op.N : kind == 1 ? Cl.Op.Np : Cl.Op.S, c, idx, (r, x) => refd[r] = (refd.TryGetValue(r, out var o) ? o : 0) + x);
                foreach (var (r, x) in refd) if (w.A[r] != x) return false;
                foreach (int r in w.Touched) if (w.A[r] != 0 && !refd.ContainsKey(r)) return false;
            }
        }
        w.Clear(); return true;
    }
}

/// <summary>The real multiplicity space U_l = Hom_stab(D_l, V), realised as the zero-weight slice
///   U_l = { v in V : rho(K_c) v = 0, Cas v = - l(l+1) v },  Cas = sum_{i&lt;j&lt;3} eta_i eta_j rho(K_ij)^2,
/// K_c the compact generator (K_01 on side T, K_12 on side S). Integer basis found block by block modulo a prime,
/// rationally reconstructed, and verified EXACTLY vector by vector.</summary>
public sealed class MultSpace
{
    const int NAX = Cl.NAX, NM = Cl.NM, DIM = Cl.DIM;
    public readonly Geo Geo; public readonly int L;
    public List<Curved.SVec> T = new();
    public int UpperBound, Failures, CandidateDim, BlockCount, LargestBlock; public long MaxEntry; public long NonZeros;
    public int[] ByDegree = new int[15];
    public int[] Sector = Array.Empty<int>(), T3 = Array.Empty<int>(), Par = Array.Empty<int>(), Deg = Array.Empty<int>(), Local = Array.Empty<int>();
    public int[][] SecIdx = new int[4][];
    public int[] RowStart = Array.Empty<int>(), RowInv = Array.Empty<int>(); public long[] RowVal = Array.Empty<long>();
    public readonly RhoMat[] Kstab = new RhoMat[3];     // K_01, K_02, K_12 (integer matrices)
    public readonly int[] CasSign = new int[3]; public readonly int Cartan; public readonly int[] GoodClasses;
    public static readonly string[] SecNames = { "(k,P+)", "(k,P-)", "(p,P+)", "(p,P-)" };

    public static int[] ClassOfIndex(Geo geo)
    {
        var wJ = new int[NM]; for (int J = 0; J < NM; J++) { int w = 0; for (int a = 0; a < NAX; a++) if ((J >> a & 1) == 1) w ^= geo.W[a]; wJ[J] = w; }
        var cls = new int[DIM]; for (int idx = 0; idx < DIM; idx++) cls[idx] = wJ[idx % NM] ^ geo.W[idx / NM];
        return cls;
    }
    public static int SectorOf(int deg, int cls) => (Cl.InK(deg) ? 0 : 1) * 2 + (Cl.Pop(cls & 7) & 1);

    MultSpace(Geo geo, int l)
    {
        Geo = geo; L = l; int[] ks = { 0, 1, 3 }; (int, int)[] ij = { (0, 1), (0, 2), (1, 2) };
        for (int q = 0; q < 3; q++)
        {
            var (a, d) = Geo.IntScaled(geo.K[ks[q]]); if (d != 1) throw new InvalidOperationException("stabiliser generator not integral");
            Kstab[q] = new RhoMat(a); CasSign[q] = geo.Eta[ij[q].Item1] * geo.Eta[ij[q].Item2];
        }
        Cartan = geo.Side == "T" ? 0 : 2;
        if (CasSign[Cartan] != 1) throw new InvalidOperationException("Cartan generator not compact");
        // zero-weight vector of D_l: even under the rotation by pi about the Cartan axis, parity (-1)^l under a rotation by pi about a perpendicular axis
        GoodClasses = geo.Side == "T" ? (l % 2 == 0 ? new[] { 0, 7 } : new[] { 4, 3 }) : (l % 2 == 0 ? new[] { 0, 7 } : new[] { 1, 6 });
    }
    /// <summary>Wrap an existing list of vectors (used for the control against phase667's own basis).</summary>
    public static MultSpace FromVectors(Geo geo, int l, IEnumerable<Curved.SVec> vecs) { var m = new MultSpace(geo, l); m.T = vecs.ToList(); m.UpperBound = m.T.Count; m.Finish(false); return m; }

    /// <summary>(Cas + l(l+1)) v, exact.</summary>
    public Dictionary<int, Int128> CasimirDefect(Dictionary<int, Int128> v, Buf work)
    {
        var tot = new Dictionary<int, Int128>(); long ll = (long)L * (L + 1);
        foreach (var (i, x) in v) tot[i] = x * ll;
        for (int q = 0; q < 3; q++)
        {
            var w2 = Kstab[q].Apply(Kstab[q].Apply(v, work), work);
            foreach (var (i, x) in w2) { var nv = (tot.TryGetValue(i, out var o) ? o : 0) + x * CasSign[q]; if (nv == 0) tot.Remove(i); else tot[i] = nv; }
        }
        foreach (var k in tot.Where(kv => kv.Value == 0).Select(kv => kv.Key).ToList()) tot.Remove(k);
        return tot;
    }

    public static MultSpace Build(Geo geo, int l)
    {
        var ms = new MultSpace(geo, l); ulong p = Fp.P1;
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
            if (ws != ms.GoodClasses[0] && ws != ms.GoodClasses[1]) continue;
            ms.CandidateDim++;
            long key = ((long)keyJ[J] * 6 + Geo.Piece[b]) * 16 + w;
            if (!groups.TryGetValue(key, out var lst)) groups[key] = lst = new(); lst.Add(idx);
        }
        ms.BlockCount = groups.Count; ms.LargestBlock = groups.Values.Max(x => x.Count);
        var keys = groups.Keys.ToArray(); var found = new List<Curved.SVec>[keys.Length]; var ubs = new int[keys.Length]; var fails = new int[keys.Length];
        Parallel.For(0, keys.Length, Report.PO, () => new Buf(), (gi, _, work) =>
        {
            var cols = groups[keys[gi]].ToArray(); int n = cols.Length; var rowMap = new Dictionary<long, int>(); var rows = new List<ulong[]>();
            void Put(int gen, int c, int r, Int128 v)
            {
                long rk = (long)gen * DIM + r;
                if (!rowMap.TryGetValue(rk, out int ri)) { ri = rows.Count; rowMap[rk] = ri; rows.Add(new ulong[n]); }
                long m = (long)(v % (long)p); if (m < 0) m += (long)p; rows[ri][c] = (rows[ri][c] + (ulong)m) % p;
            }
            for (int c = 0; c < n; c++)
            {
                var e = new Dictionary<int, Int128> { [cols[c]] = 1 };
                foreach (var (r, v) in ms.Kstab[ms.Cartan].Apply(e, work)) Put(0, c, r, v);
                foreach (var (r, v) in ms.CasimirDefect(e, work)) Put(1, c, r, v);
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
                var ids = new List<int>(); var vals = new List<long>(); BigInteger g = BigInteger.Zero;
                for (int c = 0; c < n; c++) if (x[c] != null && !x[c]!.Value.IsZero) { var iv = x[c]!.Value.N * (den / x[c]!.Value.D); ids.Add(cols[c]); vals.Add((long)iv); g = BigInteger.GreatestCommonDivisor(g, iv); }
                if (g > 1) for (int t = 0; t < vals.Count; t++) vals[t] /= (long)g;
                var sv = new Curved.SVec { Idx = ids.ToArray(), Val = vals.ToArray(), Deg = Cl.DegOf(cols[0]), Cls = wJ[cols[0] % NM] ^ geo.W[cols[0] / NM] };
                var dv = new Dictionary<int, Int128>(); for (int t = 0; t < sv.Idx.Length; t++) dv[sv.Idx[t]] = sv.Val[t];
                if (ms.Kstab[ms.Cartan].Apply(dv, work).Count != 0 || ms.CasimirDefect(dv, work).Count != 0) { fl++; continue; }   // exact verification
                list.Add(sv);
            }
            found[gi] = list; ubs[gi] = ub; fails[gi] = fl;
            return work;
        }, _ => { });
        foreach (var lst in found) ms.T.AddRange(lst);
        ms.UpperBound = ubs.Sum(); ms.Failures = fails.Sum();
        ms.Finish(true);
        return ms;
    }

    void Finish(bool sort)
    {
        if (sort) T = T.Select((v, i) => (v, i)).OrderBy(x => SectorOf(x.v.Deg, x.v.Cls)).ThenBy(x => x.v.Deg % 2).ThenBy(x => (x.v.Cls >> 3) & 1).ThenBy(x => x.v.Deg).ThenBy(x => x.i).Select(x => x.v).ToList();
        int nT = T.Count; Sector = new int[nT]; T3 = new int[nT]; Par = new int[nT]; Deg = new int[nT]; Local = new int[nT];
        var secLists = Enumerable.Range(0, 4).Select(_ => new List<int>()).ToArray();
        for (int i = 0; i < nT; i++)
        {
            var v = T[i]; ByDegree[v.Deg]++; Sector[i] = SectorOf(v.Deg, v.Cls); T3[i] = (v.Cls >> 3) & 1; Par[i] = v.Deg % 2; Deg[i] = v.Deg;
            Local[i] = secLists[Sector[i]].Count; secLists[Sector[i]].Add(i); NonZeros += v.Idx.Length;
            foreach (long x in v.Val) MaxEntry = Math.Max(MaxEntry, Math.Abs(x));
        }
        for (int s = 0; s < 4; s++) SecIdx[s] = secLists[s].ToArray();
        var cnt = new int[DIM + 1];
        foreach (var v in T) foreach (int ix in v.Idx) cnt[ix + 1]++;
        for (int i = 0; i < DIM; i++) cnt[i + 1] += cnt[i];
        RowStart = cnt; int tot = cnt[DIM]; RowInv = new int[tot]; RowVal = new long[tot]; var fill = new int[DIM];
        for (int i = 0; i < nT; i++) { var v = T[i]; for (int t = 0; t < v.Idx.Length; t++) { int ix = v.Idx[t]; int pos = RowStart[ix] + fill[ix]++; RowInv[pos] = i; RowVal[pos] = v.Val[t]; } }
    }

    /// <summary>Exact membership test of an UPPER-component work vector in U_l: rho(K_c) y = 0 and (Cas + l(l+1)) y = 0.
    /// (The Cartan term of the Casimir is skipped once rho(K_c) y = 0 has been verified.)</summary>
    public bool Contains(Buf y, Buf w1, Buf w2, Buf tot)
    {
        w1.Clear(); Kstab[Cartan].Apply(y, w1); bool ok = w1.IsZero(); w1.Clear(); if (!ok) return false;
        tot.Clear(); long ll = (long)L * (L + 1);
        foreach (int r in y.Touched) { var v = y.A[r]; if (v != 0) tot.Add(r, v * ll); }
        for (int q = 0; q < 3; q++)
        {
            if (q == Cartan) continue;
            w1.Clear(); Kstab[q].Apply(y, w1); w2.Clear(); Kstab[q].Apply(w1, w2);
            foreach (int r in w2.Touched) { var v = w2.A[r]; if (v != 0) tot.Add(r, v * CasSign[q]); }
        }
        w1.Clear(); w2.Clear(); ok = tot.IsZero(); tot.Clear(); return ok;
    }

    /// <summary>Character count (side T; the complexified stabiliser is the same on side S): multiplicity of D_l in
    /// m* (x) Lambda^k(m) with the given spatial parity P and index-3 parity; -1 means "any".</summary>
    public sealed class Characters
    {
        readonly Dictionary<(int k, int a, int q, int r), long> _n = new();
        public readonly int LMax;
        public Characters()
        {
            // axes e0,e1,e2,e3, S01,S02,S03,S12,S13,S23, D0,D1,D2,I : (weight, P odd, index-3 odd)
            (int w, int p, int t)[] ax = { (1, 1, 0), (0, 1, 0), (-1, 1, 0), (0, 0, 1), (2, 0, 0), (1, 0, 0), (1, 1, 1), (-1, 0, 0), (0, 1, 1), (-1, 1, 1), (-2, 0, 0), (0, 0, 0), (0, 0, 0), (0, 0, 0) };
            var cur = new Dictionary<(int, int, int, int), long> { [(0, 0, 0, 0)] = 1 };
            foreach (var (w, p, t) in ax)
            {
                var nw = new Dictionary<(int, int, int, int), long>(cur);
                foreach (var (key, m) in cur) { var kk = (key.Item1 + 1, key.Item2 + w, key.Item3 ^ p, key.Item4 ^ t); nw[kk] = (nw.TryGetValue(kk, out var o) ? o : 0) + m; }
                cur = nw;
            }
            foreach (var (key, m) in cur) foreach (var (w, p, t) in ax) { var kk = (key.Item1, key.Item2 + w, key.Item3 ^ p, key.Item4 ^ t); _n[kk] = (_n.TryGetValue(kk, out var o) ? o : 0) + m; }
            LMax = _n.Keys.Max(k => k.a);
        }
        public long Total => _n.Values.Sum();
        public int Mult(int l, int k = -1, int q = -1, int r = -1, int part = -1)
        {
            long tot = 0;
            foreach (var (key, m) in _n)
            {
                if (k >= 0 && key.k != k) continue; if (q >= 0 && key.q != q) continue; if (r >= 0 && key.r != r) continue;
                if (part >= 0 && (Cl.InK(key.k) ? 0 : 1) != part) continue;
                if (key.a == l) tot += m; if (key.a == l + 1) tot -= m;
            }
            return (int)tot;
        }
    }
}
