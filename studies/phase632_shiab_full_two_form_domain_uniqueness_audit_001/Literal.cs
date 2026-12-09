using System.Numerics;
using LTensor = System.Collections.Generic.Dictionary<(int Form, int Blade), Phase632.Gi>;

namespace Phase632;

/// <summary>
/// Signature-generic literal sparse-tensor evaluation of the eq-9.3 chain (star, bracket-wedge, star ...),
/// written independently of the coefficient tables. Used for the exhaustive small-signature brute force.
/// </summary>
public sealed class Literal
{
    public readonly Geo G;
    private readonly LTensor[] _phi1 = new LTensor[2], _phi2 = new LTensor[2];

    public Literal(Geo g)
    {
        G = g;
        var one = new LTensor(); var two = new LTensor();
        for (int a = 0; a < g.N; a++) one[(1 << a, 1 << a)] = Gi.One;
        for (int p = 0; p < g.NPairs; p++) two[(g.PairMask[p], g.PairMask[p])] = Gi.One;
        _phi1[0] = one; _phi1[1] = OmegaLeft(one);
        _phi2[0] = two; _phi2[1] = Scale(OmegaLeft(two), Gi.I);
    }

    private static void Put(LTensor t, (int, int) key, Gi v)
    {
        if (v.IsZero) return;
        Gi s = t.GetValueOrDefault(key) + v;
        if (s.IsZero) t.Remove(key); else t[key] = s;
    }

    public static LTensor Scale(LTensor a, Gi s) { var r = new LTensor(); foreach (var x in a) Put(r, x.Key, x.Value * s); return r; }
    public LTensor OmegaLeft(LTensor a) { var r = new LTensor(); foreach (var x in a) Put(r, (x.Key.Form, G.Full ^ x.Key.Blade), x.Value * G.BladeSign(G.Full, x.Key.Blade)); return r; }
    public LTensor Star(LTensor a) { var r = new LTensor(); foreach (var x in a) Put(r, (G.Full ^ x.Key.Form, x.Key.Blade), x.Value * G.HodgeSign(x.Key.Form)); return r; }

    public LTensor BracketWedge(LTensor a, LTensor b, int bracket)
    {
        var r = new LTensor();
        foreach (var x in a)
            foreach (var y in b)
            {
                if ((x.Key.Form & y.Key.Form) != 0) continue;
                int xy = G.BladeSign(x.Key.Blade, y.Key.Blade), yx = G.BladeSign(y.Key.Blade, x.Key.Blade);
                long coefficient = G.Shuffle(x.Key.Form, y.Key.Form) * (bracket == 0 ? xy - yx : xy + yx);
                Gi value = x.Value * y.Value * coefficient;
                if (bracket == 1) value *= Gi.I;
                Put(r, (x.Key.Form | y.Key.Form, x.Key.Blade ^ y.Key.Blade), value);
            }
        return r;
    }

    /// <summary>Twice base operator op applied to an e-basis tensor of two-forms; result is a one-form tensor.</summary>
    public LTensor Apply2(int op, LTensor f)
    {
        var dual = Star(f);
        if (op < 4)
        {
            var raw = BracketWedge(_phi1[op >> 1], dual, op & 1);
            if (raw.Keys.Any(k => Geo.Deg(k.Form) != G.N - 1)) throw new InvalidOperationException("expected degree n-1");
            return Scale(Star(raw), new Gi(2, 0));
        }
        int oi = (op - 4) >> 2, ki = (op - 4) & 3;
        var inner = Star(BracketWedge(_phi2[ki >> 1], dual, ki & 1));
        if (inner.Keys.Any(k => k.Form != 0)) throw new InvalidOperationException("expected zero-form");
        var rawOuter = Star(BracketWedge(_phi1[oi >> 1], inner, oi & 1));
        return Scale(Star(rawOuter), new Gi(-1, 0)); // 2 * (-1/2)
    }

    /// <summary>e-basis coefficient to the real f basis for input blade j and output blade jo; null if not real.</summary>
    public static long? ToReal(Gi c, int j, int jo)
    {
        bool pi = Geo.PhaseIsI(Geo.Deg(j)), po = Geo.PhaseIsI(Geo.Deg(jo));
        if (pi && !po) c *= Gi.I; else if (!pi && po) c *= new Gi(0, -1);
        return c.Im != 0 ? null : c.Re;
    }

    /// <summary>Dense matrices (twice each base operator) in the real f basis: [op][row = j*Dim+J'][col = pair*Dim+J].</summary>
    public long[][,] DenseOps(out bool real)
    {
        real = true;
        int rows = G.N * G.Dim, cols = G.NPairs * G.Dim;
        var d = new long[Ops.NOps][,];
        for (int op = 0; op < Ops.NOps; op++)
        {
            d[op] = new long[rows, cols];
            for (int p = 0; p < G.NPairs; p++)
                for (int blade = 0; blade < G.Dim; blade++)
                {
                    var f = new LTensor { [(G.PairMask[p], blade)] = Gi.One };
                    foreach (var t in Apply2(op, f))
                    {
                        int j = BitOperations.TrailingZeroCount(t.Key.Form);
                        if (t.Key.Form != 1 << j) throw new InvalidOperationException("expected one-form");
                        long? v = ToReal(t.Value, blade, t.Key.Blade);
                        if (v is null) { real = false; continue; }
                        d[op][j * G.Dim + t.Key.Blade, p * G.Dim + blade] = v.Value;
                    }
                }
        }
        return d;
    }
}

/// <summary>Exhaustive dense brute force for a small signature; compared against the block pipeline.</summary>
public static class BruteForce
{
    public static (long Total, long[] Sector, long[] OutGrade) Ranks(Geo g, long[][,] dense, long[] lambda)
    {
        int rows = g.N * g.Dim, cols = g.NPairs * g.Dim;
        var m = new long[rows * cols];
        for (int op = 0; op < Ops.NOps; op++)
        {
            if (lambda[op] == 0) continue;
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) m[r * cols + c] += lambda[op] * dense[op][r, c];
        }
        var scratch = new long[rows * cols]; var sub = new long[rows * cols];
        long total = Lin.Rank(m, rows, cols, scratch);
        var sector = new long[g.N + 1]; var outGrade = new long[g.N + 1];
        for (int k = 0; k <= g.N; k++)
        {
            var cs = Enumerable.Range(0, cols).Where(c => Geo.Deg(c % g.Dim) == k).ToArray();
            for (int r = 0; r < rows; r++) for (int i = 0; i < cs.Length; i++) sub[r * cs.Length + i] = m[r * cols + cs[i]];
            sector[k] = Lin.Rank(sub, rows, cs.Length, scratch);
            var rs = Enumerable.Range(0, rows).Where(r => Geo.Deg(r % g.Dim) == k).ToArray();
            for (int i = 0; i < rs.Length; i++) Array.Copy(m, rs[i] * cols, sub, i * cols, cols);
            outGrade[k] = Lin.Rank(sub, rs.Length, cols, scratch);
        }
        return (total, sector, outGrade);
    }

    /// <summary>Dense, independently coded versions of the three kernel-type selectors.</summary>
    public static (RowSpace Contraction, RowSpace Wedge, RowSpace Joint, long[] KerC, long[] KerW, long[] KerJ) KernelSelectors(Geo g, long[][,] dense)
    {
        int rows = g.N * g.Dim;
        var rc = new RowSpace(Ops.NOps); var rw = new RowSpace(Ops.NOps); var rj = new RowSpace(Ops.NOps);
        var kc = new long[g.N + 1]; var kw = new long[g.N + 1]; var kj = new long[g.N + 1];
        var sparse = new List<(int Row, int Op, long Value)>[g.NPairs * g.Dim];
        for (int c = 0; c < sparse.Length; c++)
        {
            sparse[c] = new();
            for (int op = 0; op < Ops.NOps; op++)
                for (int r = 0; r < rows; r++)
                    if (dense[op][r, c] != 0) sparse[c].Add((r, op, dense[op][r, c]));
        }
        for (int k = 0; k <= g.N; k++)
        {
            var cols = new List<int>();
            for (int p = 0; p < g.NPairs; p++) for (int blade = 0; blade < g.Dim; blade++) if (Geo.Deg(blade) == k) cols.Add(p * g.Dim + blade);
            var contraction = new Dictionary<int, long[]>(); var wedge = new Dictionary<int, long[]>();
            long[] Row(Dictionary<int, long[]> d, int key) { if (!d.TryGetValue(key, out var r)) { r = new long[cols.Count]; d[key] = r; } return r; }
            for (int ci = 0; ci < cols.Count; ci++)
            {
                int p = cols[ci] / g.Dim, blade = cols[ci] % g.Dim, a = g.PairA[p], b = g.PairB[p];
                // theta^ab (x) Y -> theta^b (x) gamma^a Y - theta^a (x) gamma^b Y, split by grade change
                foreach (var (t, j, sign) in new[] { (a, b, 1), (b, a, -1) })
                {
                    int coef = sign * g.Sigma(t) * g.BladeSign(1 << t, blade), key = j * g.Dim + (blade ^ (1 << t));
                    if ((blade & (1 << t)) != 0) Row(contraction, key)[ci] += coef; else Row(wedge, key)[ci] += coef;
                }
            }
            var kerC = Lin.Nullspace(contraction.Values.ToList(), cols.Count);
            var kerW = Lin.Nullspace(wedge.Values.ToList(), cols.Count);
            var kerJ = Lin.Nullspace(contraction.Values.Concat(wedge.Values).ToList(), cols.Count);
            kc[k] = kerC.Count; kw[k] = kerW.Count; kj[k] = kerJ.Count;
            foreach (var (kernel, target) in new[] { (kerC, rc), (kerW, rw), (kerJ, rj) })
            {
                var res = new long[rows, Ops.NOps];
                var row = new long[Ops.NOps];
                foreach (var v in kernel)
                {
                    Array.Clear(res);
                    for (int ci = 0; ci < cols.Count; ci++)
                    {
                        if (v[ci] == 0) continue;
                        foreach (var (r, op, e) in sparse[cols[ci]]) res[r, op] += checked(v[ci] * e);
                    }
                    for (int r = 0; r < rows; r++) { for (int op = 0; op < Ops.NOps; op++) row[op] = res[r, op]; target.Add(row); }
                }
            }
        }
        return (rc, rw, rj, kc, kw, kj);
    }

    /// <summary>Dense versions of the symbol-level selectors (no component shortcuts).</summary>
    public static (RowSpace GaugePerp, RowSpace HelmholtzAnti, RowSpace HelmholtzSym) SymbolSelectors(Geo g, long[][,] dense)
    {
        int n = g.N, dim = g.Dim;
        var gp = new RowSpace(Ops.NOps); var ha = new RowSpace(Ops.NOps); var hs = new RowSpace(Ops.NOps);
        var row = new long[Ops.NOps]; var row2 = new long[Ops.NOps];
        long Entry(int op, int outJ, int outBlade, int x, int r, int blade)
        {
            if (x == r) return 0;
            return (x < r ? 1 : -1) * dense[op][outJ * dim + outBlade, g.PairIdx[x, r] * dim + blade];
        }
        for (int r = 0; r < n; r++)
            for (int blade = 0; blade < dim; blade++)
            {
                for (int p = 0; p < n; p++)
                    for (int q = p; q < n; q++)
                        for (int ob = 0; ob < dim; ob++)
                        {
                            for (int op = 0; op < Ops.NOps; op++)
                                row[op] = p == q ? g.Sigma(p) * Entry(op, p, ob, p, r, blade)
                                    : g.Sigma(p) * Entry(op, p, ob, q, r, blade) + g.Sigma(q) * Entry(op, q, ob, p, r, blade);
                            gp.Add(row);
                        }
                int gAlpha = g.Sigma(r) * Pipeline.Kappa(blade) * g.BladeSign(blade, blade);
                for (int p = 0; p < n; p++)
                    for (int s = 0; s < n; s++)
                        for (int l = 0; l < dim; l++)
                        {
                            int gBeta = g.Sigma(s) * Pipeline.Kappa(l) * g.BladeSign(l, l);
                            bool any = false;
                            for (int op = 0; op < Ops.NOps; op++)
                            {
                                long f = Entry(op, s, l, p, r, blade), back = Entry(op, r, blade, p, s, l);
                                row[op] = gBeta * f + gAlpha * back; row2[op] = gBeta * f - gAlpha * back;
                                any |= f != 0 || back != 0;
                            }
                            if (any) { ha.Add(row); hs.Add(row2); }
                        }
            }
        return (gp, ha, hs);
    }
}
