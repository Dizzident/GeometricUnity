using System.Numerics;
using P665;
using P666;
using P667;

namespace P670;

/// <summary>Sparse integer vector in sector-local coordinates.</summary>
public sealed class SVecL { public int[] Idx = Array.Empty<int>(); public long[] Val = Array.Empty<long>(); }

/// <summary>Structure of the differential-algebraic system of one sector: exact rank of A_nu (modular rank = lower
/// bound; exactly verified rational kernel of complementary dimension = upper bound), exact compressions of other
/// forms to ker A_nu, non-degeneracy of (H - cG) on ker A_nu modulo a prime, regularity modulo a prime.</summary>
public sealed class Structure
{
    public bool Ok = true; public string Status = "ok"; public int N, Dim; public int[] RankByT3 = new int[2];
    public List<SVecL> Ze = new(), Zo = new(); public long MaxEntry;
    public long BNonZero = -1, CsNonZero = -1, AINonZero = -1, Pairs;
    public bool? Index1a, Index1b, Regular;
    public int KernelDim => Ze.Count + Zo.Count;
    public IEnumerable<SVecL> Kernel => Ze.Concat(Zo);

    static long[,] Sub(long[,] m, int[] r, int[] c) { var s = new long[r.Length, c.Length]; for (int i = 0; i < r.Length; i++) for (int j = 0; j < c.Length; j++) s[i, j] = m[r[i], c[j]]; return s; }
    static long[,] Tr(long[,] m) { int r = m.GetLength(0), c = m.GetLength(1); var t = new long[c, r]; for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) t[j, i] = m[i, j]; return t; }
    static SVecL Lift(BigInteger[] v, int[] map, Structure st)
    {
        var ids = new List<int>(); var vals = new List<long>();
        for (int q = 0; q < v.Length; q++) if (!v[q].IsZero) { ids.Add(map[q]); long x = (long)v[q]; vals.Add(x); st.MaxEntry = Math.Max(st.MaxEntry, Math.Abs(x)); }
        return new SVecL { Idx = ids.ToArray(), Val = vals.ToArray() };
    }

    /// <summary>Kernel of A_nu (which preserves the index-3 class and flips the Clifford parity), block by block.</summary>
    public static Structure Ranks(Sec s)
    {
        var res = new Structure { Dim = s.N };
        for (int t = 0; t < 2; t++)
        {
            var e = s.Sel(i => s.Par[i] == 0 && s.T3[i] == t); var o = s.Sel(i => s.Par[i] == 1 && s.T3[i] == t);
            var x = Sub(s.An, e, o);
            var ko = ExactKernel.Kernel(x, out int r1, out string st1); var ke = ExactKernel.Kernel(Tr(x), out int r2, out string st2);
            if (ko == null || ke == null || r1 != r2 || ko.Count != o.Length - r1 || ke.Count != e.Length - r1) { res.Ok = false; res.Status = $"{st1}/{st2}"; return res; }
            res.RankByT3[t] = 2 * r1; res.N += 2 * r1;
            foreach (var v in ko) res.Zo.Add(Lift(v, o, res));
            foreach (var v in ke) res.Ze.Add(Lift(v, e, res));
        }
        // exact verification of the whole kernel against the full A_nu (all blocks, including those assumed to vanish)
        var rows = SparseRows(s.An);
        foreach (var z in res.Kernel)
        {
            var acc = new Dictionary<int, Int128>();
            for (int q = 0; q < z.Idx.Length; q++) { var (cs, vs) = rows[z.Idx[q]]; for (int u = 0; u < cs.Length; u++) acc[cs[u]] = (acc.TryGetValue(cs[u], out var o2) ? o2 : 0) + (Int128)vs[u] * z.Val[q]; }
            if (acc.Values.Any(v => v != 0)) { res.Ok = false; res.Status = "kernel verification"; return res; }
        }
        return res;
    }
    public static (int[] c, long[] v)[] SparseRows(long[,] m)
    {
        int nr = m.GetLength(0), nc = m.GetLength(1); var rows = new (int[], long[])[nr];
        for (int i = 0; i < nr; i++) { var cl = new List<int>(); var vl = new List<long>(); for (int j = 0; j < nc; j++) if (m[i, j] != 0) { cl.Add(j); vl.Add(m[i, j]); } rows[i] = (cl.ToArray(), vl.ToArray()); }
        return rows;
    }
    /// <summary>Number of non-zero entries of Zl^t X Zr (exact, 128-bit; X an nl x nr integer matrix).</summary>
    public static long Compress(IReadOnlyList<SVecL> zl, long[,] x, IReadOnlyList<SVecL> zr)
    {
        var rows = SparseRows(x); int nc = x.GetLength(1); long nz = 0; var w = new Int128[nc]; var touched = new List<int>();
        foreach (var a in zl)
        {
            touched.Clear();
            for (int q = 0; q < a.Idx.Length; q++) { var (cs, vs) = rows[a.Idx[q]]; long av = a.Val[q]; for (int u = 0; u < cs.Length; u++) { int c = cs[u]; if (w[c] == 0) touched.Add(c); w[c] = checked(w[c] + (Int128)vs[u] * av); } }
            bool any = false; foreach (int c in touched) if (w[c] != 0) { any = true; break; }
            if (any) foreach (var b in zr) { Int128 d = 0; for (int q = 0; q < b.Idx.Length; q++) d = checked(d + w[b.Idx[q]] * b.Val[q]); if (d != 0) nz++; }
            foreach (int c in touched) w[c] = 0;
        }
        return nz;
    }
    public void Compressions(Sec s)
    {
        var all = Kernel.ToList(); Pairs = (long)all.Count * all.Count;
        BNonZero = Compress(all, s.Bn, all); CsNonZero = Compress(all, s.Csn, all); AINonZero = Compress(all, s.AIn, all);
    }
    /// <summary>det of the compression of (H - cG) to ker A_nu is non-zero modulo 2^31 - 1 (block by block: the form
    /// preserves the Clifford parity and the index-3 class).</summary>
    public bool Index1(Sec s, Q x0)
    {
        var f = new Fp(Fp.P1); var c = s.CVal(x0 * x0); ulong ch = f.Inv(3), cg = f.Neg(f.Of(c));
        for (int par = 0; par < 2; par++) for (int t = 0; t < 2; t++)
            {
                var ix = s.Sel(i => s.Par[i] == par && s.T3[i] == t); var pos = new Dictionary<int, int>(); for (int q = 0; q < ix.Length; q++) pos[ix[q]] = q;
                var zs = (par == 0 ? Ze : Zo).Where(z => z.Idx.Length > 0 && s.T3[z.Idx[0]] == t).ToList(); int m = zs.Count; if (m == 0) continue;
                var mm = new ulong[ix.Length][]; for (int a = 0; a < ix.Length; a++) { mm[a] = new ulong[ix.Length]; for (int b = 0; b < ix.Length; b++) mm[a][b] = f.Red(f.Mul(ch, f.Of(s.Hn[ix[a], ix[b]])) + f.Mul(cg, f.Of(s.G[ix[a], ix[b]]))); }
                var zm = zs.Select(z => { var r = new ulong[ix.Length]; for (int q = 0; q < z.Idx.Length; q++) r[pos[z.Idx[q]]] = f.Of(z.Val[q]); return r; }).ToArray();
                var kz = f.MatMul(f.MatMul(zm, mm, ix.Length), Fp.Transpose(zm, ix.Length), m);
                if (f.Det(kz) == 0) return false;
            }
        return true;
    }
    public static bool RegularAt(Sec s, Q st, Q sgt, Q om, Q x0)
    {
        var f = new Fp(Fp.P1);
        return Mersenne.Rank(s.PencilMod(f, st, sgt, om, x0, s.CVal(x0 * x0), 1), s.N) == s.N;
    }
    public static SortedSet<(int, int)> DegreeEdges(Sec s)
    {
        var e = new SortedSet<(int, int)>();
        for (int i = 0; i < s.N; i++) for (int j = 0; j < s.N; j++) if (s.Deg[i] < s.Deg[j] && (s.An[i, j] != 0 || s.AIn[i, j] != 0 || s.Bn[i, j] != 0 || s.Csn[i, j] != 0)) e.Add((s.Deg[i], s.Deg[j]));
        return e;
    }
}
