// Phase684 - truncated polynomial rings over Q (a downward-closed set of monomials; products outside the set are
// dropped), with derivative, inverse, square root, and the Levi-Civita / Ricci machinery for a metric whose
// components are ring elements.  Elements are plain coefficient arrays Q[] of length Count.
// Accuracy rule used throughout: multiplication never lets a dropped monomial feed a kept one, and a derivative
// lowers the reliable degree by one.
namespace Phase684;

public sealed class TRing
{
    public readonly int NVars, Count;
    private readonly int[][] expo;
    private readonly int[,] mul;      // index of the product monomial or -1 when it is dropped
    private readonly int[,] derIdx;   // [monomial, variable] -> lowered monomial or -1
    private readonly int[,] derFac;
    private readonly Dictionary<ulong, int> index = new();

    public TRing(int nvars, Func<int[], bool> keep)
    {
        NVars = nvars;
        var list = new List<int[]>();
        var cur = new int[nvars];
        void Rec(int v)
        {
            if (v == nvars) { list.Add((int[])cur.Clone()); return; }
            for (int e = 0; e < 8; e++)
            {
                cur[v] = e;
                // the kept set is downward closed, so a partial exponent vector that is rejected ends the branch
                var probe = new int[nvars];
                Array.Copy(cur, probe, v + 1);
                if (!keep(probe)) break;
                Rec(v + 1);
            }
            cur[v] = 0;
        }
        Rec(0);
        list.Sort((a, b) =>
        {
            int da = a.Sum(), db = b.Sum();
            if (da != db) return da.CompareTo(db);
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return b[i].CompareTo(a[i]);
            return 0;
        });
        expo = list.ToArray();
        Count = expo.Length;
        for (int i = 0; i < Count; i++) index[Key(expo[i])] = i;
        mul = new int[Count, Count];
        var sum = new int[nvars];
        for (int i = 0; i < Count; i++)
            for (int j = 0; j < Count; j++)
            {
                for (int v = 0; v < nvars; v++) sum[v] = expo[i][v] + expo[j][v];
                mul[i, j] = index.TryGetValue(Key(sum), out int k) ? k : -1;
            }
        derIdx = new int[Count, nvars];
        derFac = new int[Count, nvars];
        for (int i = 0; i < Count; i++)
            for (int v = 0; v < nvars; v++)
            {
                if (expo[i][v] == 0) { derIdx[i, v] = -1; continue; }
                var e = (int[])expo[i].Clone();
                e[v]--;
                derIdx[i, v] = index[Key(e)];
                derFac[i, v] = expo[i][v];
            }
    }

    private static ulong Key(int[] e)
    {
        ulong k = 0;
        for (int i = 0; i < e.Length; i++) { if (e[i] > 7) return ulong.MaxValue; k = (k << 3) | (uint)e[i]; }
        return k;
    }

    public int Index(params int[] e) => index.TryGetValue(Key(e), out int k) ? k : throw new InvalidOperationException("monomial not in the ring");
    public int[] Exponents(int i) => expo[i];
    public Q[] Zero() => new Q[Count];
    public Q[] Const(Q c) { var r = new Q[Count]; r[0] = c; return r; }
    public Q[] Var(int v)
    {
        var e = new int[NVars];
        e[v] = 1;
        var r = new Q[Count];
        r[Index(e)] = Q.One;
        return r;
    }
    public bool IsZero(Q[] a) { foreach (var x in a) if (!x.IsZero) return false; return true; }
    public bool Same(Q[] a, Q[] b) { for (int i = 0; i < Count; i++) if (a[i] != b[i]) return false; return true; }
    public Q[] Add(Q[] a, Q[] b) { var r = new Q[Count]; for (int i = 0; i < Count; i++) r[i] = a[i] + b[i]; return r; }
    public Q[] Sub(Q[] a, Q[] b) { var r = new Q[Count]; for (int i = 0; i < Count; i++) r[i] = a[i] - b[i]; return r; }
    public Q[] Scale(Q[] a, Q k) { var r = new Q[Count]; if (k.IsZero) return r; for (int i = 0; i < Count; i++) if (!a[i].IsZero) r[i] = a[i] * k; return r; }
    public void AddTo(Q[] acc, Q[] a) { for (int i = 0; i < Count; i++) if (!a[i].IsZero) acc[i] += a[i]; }
    public void SubFrom(Q[] acc, Q[] a) { for (int i = 0; i < Count; i++) if (!a[i].IsZero) acc[i] -= a[i]; }

    public Q[] Mul(Q[] a, Q[] b)
    {
        var r = new Q[Count];
        MulInto(r, a, b);
        return r;
    }

    /// <summary>acc += a * b</summary>
    public void MulInto(Q[] acc, Q[] a, Q[] b)
    {
        Span<int> nzb = Count <= 256 ? stackalloc int[Count] : new int[Count];
        int nb = 0;
        for (int j = 0; j < Count; j++) if (!b[j].IsZero) nzb[nb++] = j;
        if (nb == 0) return;
        for (int i = 0; i < Count; i++)
        {
            if (a[i].IsZero) continue;
            Q ai = a[i];
            for (int t = 0; t < nb; t++)
            {
                int k = mul[i, nzb[t]];
                if (k >= 0) acc[k] += ai * b[nzb[t]];
            }
        }
    }

    /// <summary>partial derivative with respect to ring variable v</summary>
    public Q[] D(Q[] a, int v)
    {
        var r = new Q[Count];
        if (v < 0) return r;
        for (int i = 0; i < Count; i++)
        {
            if (a[i].IsZero) continue;
            int k = derIdx[i, v];
            if (k >= 0) r[k] += a[i] * (Q)derFac[i, v];
        }
        return r;
    }

    /// <summary>1/a for an element with nonzero constant term (geometric series; the non-constant part is nilpotent)</summary>
    public Q[] Inv(Q[] a)
    {
        if (a[0].IsZero) throw new DivideByZeroException("TRing.Inv: no constant term");
        Q i0 = Q.One / a[0];
        var nil = Scale(a, -i0);
        nil[0] = Q.Zero;                       // a = a0 (1 - nil)
        var res = Const(Q.One);
        var pw = Const(Q.One);
        for (int it = 0; it < 64; it++)
        {
            pw = Mul(pw, nil);
            if (IsZero(pw)) return Scale(res, i0);
            AddTo(res, pw);
        }
        throw new InvalidOperationException("TRing.Inv: series did not end");
    }

    /// <summary>square root of an element whose constant term is root0^2 (binomial series)</summary>
    public Q[] Sqrt(Q[] a, Q root0)
    {
        if (root0.IsZero || root0 * root0 != a[0]) throw new InvalidOperationException("TRing.Sqrt: constant term is not the stated square");
        var nil = Scale(a, Q.One / a[0]);
        nil[0] = Q.Zero;                       // a = a0 (1 + nil)
        var res = Const(Q.One);
        var pw = Const(Q.One);
        Q binom = Q.One;
        for (int k = 1; k < 64; k++)
        {
            binom = binom * (Q.F(1, 2) - (Q)(k - 1)) / (Q)k;
            pw = Mul(pw, nil);
            if (IsZero(pw)) return Scale(res, root0);
            AddTo(res, Scale(pw, binom));
        }
        throw new InvalidOperationException("TRing.Sqrt: series did not end");
    }
}

/// <summary>metric geometry with ring-valued components: inverse, determinant, Christoffel symbols, Ricci tensor</summary>
public static class RingGeo
{
    public static Q[,][] NewMat(TRing r, int n)
    {
        var m = new Q[n, n][];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = r.Zero();
        return m;
    }

    public static Q[,][] MatMul(TRing r, Q[,][] a, Q[,][] b)
    {
        int n = a.GetLength(0);
        var m = NewMat(r, n);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                for (int k = 0; k < n; k++) r.MulInto(m[i, j], a[i, k], b[k, j]);
        return m;
    }

    public static Q[,] ConstPart(Q[,][] a)
    {
        int n = a.GetLength(0);
        var c = new Q[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) c[i, j] = a[i, j][0];
        return c;
    }

    /// <summary>inverse of a matrix of ring elements: exact inverse of the constant part, then the terminating Neumann series</summary>
    public static Q[,][] MatInv(TRing r, Q[,][] g)
    {
        int n = g.GetLength(0);
        var a0i = Lin.Inverse(ConstPart(g));
        var a0 = NewMat(r, n);
        var x = NewMat(r, n);                  // x = -A0^-1 (g - A0)
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                a0[i, j] = r.Const(a0i[i, j]);
                for (int k = 0; k < n; k++)
                {
                    if (a0i[i, k].IsZero) continue;
                    var d = (Q[])g[k, j].Clone();
                    d[0] = Q.Zero;
                    r.SubFrom(x[i, j], r.Scale(d, a0i[i, k]));
                }
            }
        var sum = NewMat(r, n);
        for (int i = 0; i < n; i++) sum[i, i] = r.Const(Q.One);
        var pw = sum;
        for (int it = 0; it < 64; it++)
        {
            pw = MatMul(r, pw, x);
            bool zero = true;
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { if (!r.IsZero(pw[i, j])) zero = false; r.AddTo(sum[i, j], pw[i, j]); }
            if (zero) return MatMul(r, sum, a0);
        }
        throw new InvalidOperationException("RingGeo.MatInv: series did not end");
    }

    /// <summary>determinant of a 4 x 4 matrix of ring elements (expansion over the 24 permutations)</summary>
    public static Q[] Det4(TRing r, Q[,][] g)
    {
        var acc = r.Zero();
        int[] p = { 0, 1, 2, 3 };
        void Perm(int k, int sign)
        {
            if (k == 4)
            {
                var t = r.Mul(r.Mul(g[0, p[0]], g[1, p[1]]), r.Mul(g[2, p[2]], g[3, p[3]]));
                if (sign > 0) r.AddTo(acc, t); else r.SubFrom(acc, t);
                return;
            }
            for (int i = k; i < 4; i++)
            {
                (p[k], p[i]) = (p[i], p[k]);
                Perm(k + 1, i == k ? sign : -sign);
                (p[k], p[i]) = (p[i], p[k]);
            }
        }
        Perm(0, 1);
        return acc;
    }

    /// <summary>Gam[a][b][c] = (1/2) g^{ad} (d_b g_dc + d_c g_db - d_d g_bc); coordVar[c] = ring variable of coordinate c or -1</summary>
    public static Q[][][][] Christoffel(TRing r, Q[,][] g, Q[,][] gi, int[] coordVar)
    {
        int n = g.GetLength(0);
        var dg = new Q[n, n, n][];             // dg[d,b,c] = d_c g_db
        for (int d = 0; d < n; d++) for (int b = 0; b < n; b++) for (int c = 0; c < n; c++) dg[d, b, c] = r.D(g[d, b], coordVar[c]);
        var s = new Q[n, n, n][];
        for (int d = 0; d < n; d++)
            for (int b = 0; b < n; b++)
                for (int c = b; c < n; c++)
                {
                    var e = r.Add(dg[d, c, b], dg[d, b, c]);
                    r.SubFrom(e, dg[b, c, d]);
                    s[d, b, c] = r.Scale(e, Q.F(1, 2));
                    s[d, c, b] = s[d, b, c];
                }
        var gam = new Q[n][][][];
        for (int a = 0; a < n; a++)
        {
            gam[a] = new Q[n][][];
            for (int b = 0; b < n; b++) gam[a][b] = new Q[n][];
            for (int b = 0; b < n; b++)
                for (int c = b; c < n; c++)
                {
                    var e = r.Zero();
                    for (int d = 0; d < n; d++) r.MulInto(e, gi[a, d], s[d, b, c]);
                    gam[a][b][c] = e;
                    gam[a][c][b] = e;
                }
        }
        return gam;
    }

    /// <summary>Ric_bd = d_a Gam^a_bd - d_d Gam^a_ba + Gam^a_ac Gam^c_bd - Gam^a_dc Gam^c_ba  (R^a_bcd = d_c Gam^a_db - ..., Ric_bd = R^a_bad)</summary>
    public static Q[,][] Ricci(TRing r, Q[][][][] gam, int[] coordVar)
    {
        int n = gam.Length;
        var tr = new Q[n][];                   // tr[c] = Gam^a_ac
        for (int c = 0; c < n; c++) { tr[c] = r.Zero(); for (int a = 0; a < n; a++) r.AddTo(tr[c], gam[a][a][c]); }
        var ric = new Q[n, n][];
        for (int b = 0; b < n; b++)
            for (int d = b; d < n; d++)
            {
                var e = r.Zero();
                for (int a = 0; a < n; a++) r.AddTo(e, r.D(gam[a][b][d], coordVar[a]));
                r.SubFrom(e, r.D(tr[b], coordVar[d]));
                for (int c = 0; c < n; c++) r.MulInto(e, tr[c], gam[c][b][d]);
                var q = r.Zero();
                for (int a = 0; a < n; a++) for (int c = 0; c < n; c++) r.MulInto(q, gam[a][d][c], gam[c][b][a]);
                r.SubFrom(e, q);
                ric[b, d] = e;
                ric[d, b] = e;
            }
        return ric;
    }
}
