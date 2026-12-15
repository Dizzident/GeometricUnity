// Phase683 - frozen pencil p S_0 + M(t) on V for a momentum along one horizontal leg and a link with leg-wise
// coefficients.  The half-turns in the planes of the six unused two-dimensional factors are diagonal sign matrices
// commuting with the pencil, so the pencil splits into 64 blocks of dimension 30 (the mechanism of phase673,
// re-implemented here; the splitting is verified entry by entry, not assumed).  Each block determinant is an exact
// polynomial of degree at most 30 in p (31 exact determinants, fraction-free elimination, interpolation).
using System.Numerics;

namespace Phase683;

public static class Shell
{
    public static int[] Signatures()
    {
        var sig = new int[Op.N];
        for (int b = 0; b < 15; b++)
            for (int s = 0; s < 128; s++)
            {
                int c = 0;
                for (int k = 1; k <= 6; k++)
                {
                    int bit = (s >> (6 - k)) & 1;
                    if (b < 14 && b / 2 == k) bit ^= 1;
                    c |= bit << (k - 1);
                }
                sig[b * 128 + s] = c;
            }
        return sig;
    }

    public static bool RespectsBlocks(Op op, int[] sig)
    {
        for (int r = 0; r < Op.N; r++)
            for (int k = op.RowStart[r]; k < op.RowStart[r + 1]; k++)
                if (sig[r] != sig[op.Col[k]]) return false;
        return true;
    }

    public static GZ[,] Restrict(Op op, List<int> idx)
    {
        var pos = new Dictionary<int, int>();
        for (int i = 0; i < idx.Count; i++) pos[idx[i]] = i;
        var m = new GZ[idx.Count, idx.Count];
        for (int i = 0; i < idx.Count; i++)
        {
            int r = idx[i];
            for (int k = op.RowStart[r]; k < op.RowStart[r + 1]; k++) m[i, pos[op.Col[k]]] += op.Val[k];
        }
        return m;
    }

    /// <summary>determinant by fraction-free elimination over the Gaussian integers</summary>
    public static GB Det(GB[,] m)
    {
        int n = m.GetLength(0);
        GB prev = new(BigInteger.One, BigInteger.Zero);
        int sign = 1;
        for (int k = 0; k < n; k++)
        {
            int p = -1;
            for (int i = k; i < n; i++) if (!m[i, k].IsZero) { p = i; break; }
            if (p < 0) return new GB(BigInteger.Zero, BigInteger.Zero);
            if (p != k) { for (int j = 0; j < n; j++) (m[p, j], m[k, j]) = (m[k, j], m[p, j]); sign = -sign; }
            GB piv = m[k, k];
            for (int i = k + 1; i < n; i++)
            {
                GB f = m[i, k];
                for (int j = k + 1; j < n; j++)
                {
                    GB v = m[i, j] * piv - f * m[k, j];
                    m[i, j] = k == 0 ? v : GB.DivExact(v, prev);
                }
            }
            prev = piv;
        }
        GB d = m[n - 1, n - 1];
        return sign > 0 ? d : -d;
    }

    /// <summary>polynomial through the points (x_i, y_i), ascending coefficients</summary>
    public static GQ[] Interpolate(long[] xs, GQ[] ys)
    {
        int n = xs.Length;
        var dd = (GQ[])ys.Clone();
        for (int j = 1; j < n; j++)
            for (int i = n - 1; i >= j; i--) dd[i] = (dd[i] - dd[i - 1]) / (GQ)(xs[i] - xs[i - j]);
        var coef = new GQ[n];
        for (int i = 0; i < n; i++) coef[i] = GQ.Zero;
        // Horner in the Newton basis
        for (int k = n - 1; k >= 0; k--)
        {
            // coef = coef * (x - xs[k]) + dd[k]
            for (int i = n - 1; i >= 1; i--) coef[i] = coef[i - 1] - (GQ)xs[k] * coef[i];
            coef[0] = dd[k] - (GQ)xs[k] * coef[0];
        }
        return coef;
    }

    public static int Degree(GQ[] p) { int d = p.Length - 1; while (d >= 0 && p[d].IsZero) d--; return d; }

    /// <summary>multiplicity of the rational root r</summary>
    public static int Multiplicity(GQ[] p0, Q r)
    {
        var p = p0[..(Degree(p0) + 1)];
        int mult = 0;
        while (p.Length > 1)
        {
            var q = new GQ[p.Length - 1];
            GQ carry = GQ.Zero;
            for (int i = p.Length - 1; i >= 1; i--) { carry = p[i] + carry * (GQ)r; q[i - 1] = carry; }
            GQ rem = p[0] + carry * (GQ)r;
            if (!rem.IsZero) break;
            mult++; p = q;
        }
        return mult;
    }

    public sealed class Result
    {
        public bool Split;
        public int Blocks;
        public bool AllBlocksSize30;
        public int MinDegree = int.MaxValue, MaxDegree = -1;
        public Dictionary<string, (int min, int max, int total)> Mult = new();
        public bool EvenInP = true;
    }

    /// <summary>block determinants of p' S + b L0 - a L1 (u = a/b) and multiplicities of the listed roots p'</summary>
    public static Result Analyse(Op s0, Op l0, Op l1, long a, long b, (string name, long root)[] roots, ParallelOptions po)
    {
        var res = new Result();
        var sig = Signatures();
        res.Split = RespectsBlocks(s0, sig) && RespectsBlocks(l0, sig) && RespectsBlocks(l1, sig);
        var groups = new List<int>[64];
        for (int c = 0; c < 64; c++) groups[c] = new List<int>();
        for (int i = 0; i < Op.N; i++) groups[sig[i]].Add(i);
        res.Blocks = groups.Count(g => g.Count > 0);
        res.AllBlocksSize30 = groups.All(g => g.Count == 30);
        if (!res.Split || !res.AllBlocksSize30) return res;
        var xs = Enumerable.Range(-15, 31).Select(x => (long)x).ToArray();
        var perBlock = new (int deg, int[] mult, bool even)[64];
        Parallel.For(0, 64, po, c =>
        {
            var sb = Restrict(s0, groups[c]); var m0 = Restrict(l0, groups[c]); var m1 = Restrict(l1, groups[c]);
            var ys = new GQ[xs.Length];
            for (int t = 0; t < xs.Length; t++)
            {
                var m = new GB[30, 30];
                for (int i = 0; i < 30; i++)
                    for (int j = 0; j < 30; j++)
                    {
                        long re = checked(xs[t] * sb[i, j].Re + b * m0[i, j].Re - a * m1[i, j].Re);
                        long im = checked(xs[t] * sb[i, j].Im + b * m0[i, j].Im - a * m1[i, j].Im);
                        m[i, j] = new GB(re, im);
                    }
                ys[t] = Det(m).ToGQ();
            }
            var poly = Interpolate(xs, ys);
            bool even = true;
            for (int i = 1; i < poly.Length; i += 2) even &= poly[i].IsZero;
            perBlock[c] = (Degree(poly), roots.Select(r => Multiplicity(poly, r.root)).ToArray(), even);
        });
        for (int c = 0; c < 64; c++)
        {
            res.MinDegree = Math.Min(res.MinDegree, perBlock[c].deg); res.MaxDegree = Math.Max(res.MaxDegree, perBlock[c].deg);
            res.EvenInP &= perBlock[c].even;
        }
        for (int r = 0; r < roots.Length; r++)
            res.Mult[roots[r].name] = (perBlock.Min(x => x.mult[r]), perBlock.Max(x => x.mult[r]), perBlock.Sum(x => x.mult[r]));
        return res;
    }
}
