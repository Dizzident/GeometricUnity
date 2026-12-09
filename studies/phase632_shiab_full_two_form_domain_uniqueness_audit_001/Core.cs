using System.Numerics;

namespace Phase632;

/// <summary>Gaussian integer used while building the e-basis coefficient tables.</summary>
public readonly struct Gi(long re, long im) : IEquatable<Gi>
{
    public long Re { get; } = re;
    public long Im { get; } = im;
    public static Gi Zero => new(0, 0);
    public static Gi One => new(1, 0);
    public static Gi I => new(0, 1);
    public bool IsZero => Re == 0 && Im == 0;
    public static Gi operator +(Gi a, Gi b) => new(checked(a.Re + b.Re), checked(a.Im + b.Im));
    public static Gi operator -(Gi a, Gi b) => new(checked(a.Re - b.Re), checked(a.Im - b.Im));
    public static Gi operator -(Gi a) => new(checked(-a.Re), checked(-a.Im));
    public static Gi operator *(Gi a, Gi b) => new(checked(a.Re * b.Re - a.Im * b.Im), checked(a.Re * b.Im + a.Im * b.Re));
    public static Gi operator *(Gi a, long b) => new(checked(a.Re * b), checked(a.Im * b));
    public bool Equals(Gi o) => Re == o.Re && Im == o.Im;
    public override bool Equals(object? o) => o is Gi g && Equals(g);
    public override int GetHashCode() => HashCode.Combine(Re, Im);
    public static bool operator ==(Gi a, Gi b) => a.Equals(b);
    public static bool operator !=(Gi a, Gi b) => !a.Equals(b);
    public override string ToString() => Im == 0 ? $"{Re}" : Re == 0 ? $"{Im}i" : $"{Re}{(Im < 0 ? "" : "+")}{Im}i";
}

/// <summary>Signature (p,q) exterior/Clifford sign conventions, identical to Phase590/591/592.</summary>
public sealed class Geo
{
    public readonly int N, P, Full, NegMask, Dim, NPairs;
    public readonly int[] PairA, PairB, PairMask;
    public readonly int[,] PairIdx;

    public Geo(int p, int q)
    {
        N = p + q; P = p; Dim = 1 << N; Full = Dim - 1; NegMask = Full & ~((1 << p) - 1);
        NPairs = N * (N - 1) / 2;
        PairA = new int[NPairs]; PairB = new int[NPairs]; PairMask = new int[NPairs]; PairIdx = new int[N, N];
        int idx = 0;
        for (int a = 0; a < N; a++)
            for (int b = a + 1; b < N; b++)
            {
                PairA[idx] = a; PairB[idx] = b; PairMask[idx] = (1 << a) | (1 << b); PairIdx[a, b] = idx; PairIdx[b, a] = idx; idx++;
            }
    }

    public static int Deg(int m) => BitOperations.PopCount((uint)m);
    public int Sigma(int a) => a < P ? 1 : -1;

    public int Shuffle(int a, int b)
    {
        int inv = 0;
        for (int i = 0; i < N; i++) if ((a & (1 << i)) != 0) inv += Deg(b & ((1 << i) - 1));
        return (inv & 1) == 0 ? 1 : -1;
    }

    /// <summary>Sign s with e_a e_b = s e_(a xor b) for increasing-order blades.</summary>
    public int BladeSign(int a, int b) => Shuffle(a, b) * ((Deg(a & b & NegMask) & 1) == 0 ? 1 : -1);
    public int HodgeSign(int m) => Shuffle(m, Full ^ m) * ((Deg(m & NegMask) & 1) == 0 ? 1 : -1);

    /// <summary>u(H) real-form phase: grades 1,2 mod 4 are real, grades 0,3 mod 4 carry a factor i.</summary>
    public static bool PhaseIsI(int grade) => (grade & 3) == 0 || (grade & 3) == 3;

    public static long Binom(int n, int k)
    {
        if (k < 0 || k > n) return 0;
        long r = 1;
        for (int i = 1; i <= k; i++) r = r * (n - k + i) / i;
        return r;
    }
}

/// <summary>
/// Coefficient tables of the 20 base operators of the eq-9.3-shaped family, on single basis inputs
/// theta^I (x) f_J, obtained term by term from the literal star / bracket-wedge chain.
/// f_J = phase(|J|) e_J is the real u(H) basis; all table entries are verified real.
/// </summary>
public sealed class Ops
{
    public const int NOps = 20;
    public readonly Geo G;
    public readonly sbyte[][][] First;   // [i*2+x][pair*2+which][J] true coefficient
    public readonly sbyte[][][] Inner;   // [k*2+x][pair][J] true coefficient
    public readonly sbyte[][][] Outer2;  // [i*2+x][a][J] twice the coefficient (the -1/2 is included)
    public readonly int[][] VecBlade;    // [i][t]
    public readonly int[][] BivBlade;    // [k][pair]
    public bool RealFormPreserved = true;
    public long TableEntries;

    public static int OpFirst(int i, int x) => i * 2 + x;
    public static int OpSecond(int i, int x2, int k, int x3) => 4 + (i * 2 + x2) * 4 + (k * 2 + x3);

    public static string OpName(int op)
    {
        static string B(int x) => x == 0 ? "C" : "A";
        if (op < 4) return $"first[{(op / 2 == 0 ? "G" : "OmegaG")},{B(op % 2)}]";
        int oi = (op - 4) / 4, ki = (op - 4) % 4;
        return $"second[outer {(oi / 2 == 0 ? "G" : "OmegaG")},{B(oi % 2)}; inner {(ki / 2 == 0 ? "Gamma2" : "iOmegaGamma2")},{B(ki % 2)}]";
    }

    public Ops(Geo g)
    {
        G = g;
        int n = g.N;
        VecBlade = [new int[n], new int[n]];
        var vecCoef = new Gi[2][]; vecCoef[0] = new Gi[n]; vecCoef[1] = new Gi[n];
        for (int t = 0; t < n; t++)
        {
            VecBlade[0][t] = 1 << t; vecCoef[0][t] = Gi.One;
            VecBlade[1][t] = g.Full ^ (1 << t); vecCoef[1][t] = new Gi(g.BladeSign(g.Full, 1 << t), 0);
        }
        BivBlade = [new int[g.NPairs], new int[g.NPairs]];
        var bivCoef = new Gi[2][]; bivCoef[0] = new Gi[g.NPairs]; bivCoef[1] = new Gi[g.NPairs];
        for (int p = 0; p < g.NPairs; p++)
        {
            BivBlade[0][p] = g.PairMask[p]; bivCoef[0][p] = Gi.One;
            BivBlade[1][p] = g.Full ^ g.PairMask[p]; bivCoef[1][p] = Gi.I * g.BladeSign(g.Full, g.PairMask[p]);
        }

        First = new sbyte[4][][]; Inner = new sbyte[4][][]; Outer2 = new sbyte[4][][];
        for (int i = 0; i < 2; i++)
            for (int x = 0; x < 2; x++)
            {
                var first = new sbyte[g.NPairs * 2][];
                var outer = new sbyte[n][];
                var inner = new sbyte[g.NPairs][];
                for (int p = 0; p < g.NPairs; p++)
                {
                    int form = g.PairMask[p], comp = g.Full ^ form, hs = g.HodgeSign(form);
                    for (int which = 0; which < 2; which++)
                    {
                        int t = which == 0 ? g.PairA[p] : g.PairB[p];
                        int form1 = comp | (1 << t);
                        long pre = (long)hs * g.Shuffle(1 << t, comp) * g.HodgeSign(form1);
                        var row = new sbyte[g.Dim];
                        int blade = VecBlade[i][t];
                        for (int j = 0; j < g.Dim; j++)
                        {
                            Gi c = vecCoef[i][t] * Bracket(x, blade, j) * pre;
                            row[j] = ToReal(c, j, j ^ blade);
                        }
                        first[p * 2 + which] = row;
                    }
                    // inner contraction with Phi2 variant k=i (same loop indices reused)
                    {
                        int blade = BivBlade[i][p];
                        long pre = (long)hs * g.Shuffle(form, comp) * g.HodgeSign(g.Full);
                        var row = new sbyte[g.Dim];
                        for (int j = 0; j < g.Dim; j++)
                        {
                            Gi c = bivCoef[i][p] * Bracket(x, blade, j) * pre;
                            row[j] = ToReal(c, j, j ^ blade);
                        }
                        inner[p] = row;
                    }
                }
                for (int t = 0; t < n; t++)
                {
                    int blade = VecBlade[i][t];
                    long pre = -(long)g.HodgeSign(1 << t) * g.HodgeSign(g.Full ^ (1 << t));
                    var row = new sbyte[g.Dim];
                    for (int j = 0; j < g.Dim; j++)
                    {
                        Gi c = vecCoef[i][t] * Bracket(x, blade, j) * pre; // = 2 * (-1/2) * literal chain coefficient
                        row[j] = ToReal(c, j, j ^ blade);
                    }
                    outer[t] = row;
                }
                First[i * 2 + x] = first; Inner[i * 2 + x] = inner; Outer2[i * 2 + x] = outer;
                TableEntries += (long)g.Dim * (g.NPairs * 3 + n);
            }
    }

    /// <summary>C: XY-YX, A: i(XY+YX) on blades; returns the coefficient of e_(b xor j).</summary>
    private Gi Bracket(int x, int b, int j)
    {
        int xy = G.BladeSign(b, j), yx = G.BladeSign(j, b);
        return x == 0 ? new Gi(xy - yx, 0) : new Gi(0, xy + yx);
    }

    /// <summary>Converts an e-basis coefficient (input blade j, output blade jo) to the real f basis.</summary>
    private sbyte ToReal(Gi c, int j, int jo)
    {
        bool pi = Geo.PhaseIsI(Geo.Deg(j)), po = Geo.PhaseIsI(Geo.Deg(jo));
        // S(f_J) = phase_J S(e_J) = sum c phase_J / phase_J' f_J'
        if (pi && !po) c *= Gi.I; else if (!pi && po) c *= new Gi(0, -1);
        if (c.Im != 0) RealFormPreserved = false;
        return checked((sbyte)c.Re);
    }

    /// <summary>
    /// Twice the coefficient of base operator op applied to theta^pair (x) f_J, one-form component j.
    /// At most one output blade is produced; returns 0 when the component vanishes.
    /// </summary>
    public int Comp2(int op, int pair, int blade, int j, out int outBlade)
    {
        if (op < 4)
        {
            int i = op >> 1, a = G.PairA[pair], b = G.PairB[pair];
            int which;
            if (j == b) which = 0; else if (j == a) which = 1; else { outBlade = 0; return 0; }
            int t = which == 0 ? a : b;
            outBlade = blade ^ VecBlade[i][t];
            return 2 * First[op][pair * 2 + which][blade];
        }
        int oi = (op - 4) >> 2, ki = (op - 4) & 3;
        int ci = Inner[ki][pair][blade];
        if (ci == 0) { outBlade = 0; return 0; }
        int mid = blade ^ BivBlade[ki >> 1][pair];
        outBlade = mid ^ VecBlade[oi >> 1][j];
        return ci * Outer2[oi][j][mid];
    }
}

/// <summary>Exact integer / rational linear algebra helpers (no floating point).</summary>
public static class Lin
{
    public static long Gcd(long a, long b)
    {
        a = System.Math.Abs(a); b = System.Math.Abs(b);
        while (b != 0) { long r = a % b; a = b; b = r; }
        return a;
    }

    /// <summary>Rank of an nr x nc integer matrix stored flat (row major). Destroys the buffer.</summary>
    public static int RankFlat(long[] a, int nr, int nc)
    {
        int rank = 0;
        for (int c = 0; c < nc && rank < nr; c++)
        {
            int piv = -1; long best = long.MaxValue;
            for (int r = rank; r < nr; r++)
            {
                long v = System.Math.Abs(a[r * nc + c]);
                if (v != 0 && v < best) { best = v; piv = r; }
            }
            if (piv < 0) continue;
            if (piv != rank)
                for (int k = c; k < nc; k++) (a[piv * nc + k], a[rank * nc + k]) = (a[rank * nc + k], a[piv * nc + k]);
            long p = a[rank * nc + c];
            int pb = rank * nc;
            for (int r = rank + 1; r < nr; r++)
            {
                int rb = r * nc;
                long x = a[rb + c];
                if (x == 0) continue;
                long g = Gcd(p, x), mp = p / g, mx = x / g;
                long max = 0;
                for (int k = c; k < nc; k++)
                {
                    long v = checked(mp * a[rb + k] - mx * a[pb + k]);
                    a[rb + k] = v;
                    long av = v < 0 ? -v : v;
                    if (av > max) max = av;
                }
                if (max > (1L << 28))
                {
                    long gg = 0;
                    for (int k = c; k < nc; k++) { if (a[rb + k] != 0) gg = Gcd(gg, a[rb + k]); if (gg == 1) break; }
                    if (gg > 1) for (int k = c; k < nc; k++) a[rb + k] /= gg;
                }
            }
            rank++;
        }
        return rank;
    }

    /// <summary>Rank via BigInteger fraction-free elimination (fallback and independent cross-check).</summary>
    public static int RankBig(BigInteger[][] m, int nc)
    {
        int nr = m.Length, rank = 0;
        for (int c = 0; c < nc && rank < nr; c++)
        {
            int piv = -1;
            for (int r = rank; r < nr; r++) if (!m[r][c].IsZero) { piv = r; break; }
            if (piv < 0) continue;
            (m[piv], m[rank]) = (m[rank], m[piv]);
            for (int r = rank + 1; r < nr; r++)
            {
                if (m[r][c].IsZero) continue;
                BigInteger g = BigInteger.GreatestCommonDivisor(m[rank][c], m[r][c]);
                BigInteger mp = m[rank][c] / g, mx = m[r][c] / g;
                BigInteger gg = BigInteger.Zero;
                for (int k = c; k < nc; k++)
                {
                    m[r][k] = mp * m[r][k] - mx * m[rank][k];
                    if (!m[r][k].IsZero) gg = BigInteger.GreatestCommonDivisor(gg, m[r][k]);
                }
                if (gg > BigInteger.One) for (int k = c; k < nc; k++) m[r][k] /= gg;
            }
            rank++;
        }
        return rank;
    }

    /// <summary>Rank with checked-Int64 fast path and BigInteger fallback on overflow.</summary>
    public static int Rank(long[] source, int nr, int nc, long[] scratch)
    {
        if (nr == 0 || nc == 0) return 0;
        Array.Copy(source, scratch, nr * nc);
        try { return RankFlat(scratch, nr, nc); }
        catch (OverflowException)
        {
            var big = new BigInteger[nr][];
            for (int r = 0; r < nr; r++) { big[r] = new BigInteger[nc]; for (int c = 0; c < nc; c++) big[r][c] = source[r * nc + c]; }
            return RankBig(big, nc);
        }
    }

    /// <summary>Reduced row echelon form over Q with primitive integer rows and positive pivots.</summary>
    public static List<BigInteger[]> Rref(IEnumerable<BigInteger[]> rowsIn, int nc)
    {
        var m = rowsIn.Select(r => (BigInteger[])r.Clone()).ToList();
        var basis = new List<BigInteger[]>();
        var pivots = new List<int>();
        int rank = 0;
        for (int c = 0; c < nc && rank < m.Count; c++)
        {
            int piv = -1;
            for (int r = rank; r < m.Count; r++) if (!m[r][c].IsZero) { piv = r; break; }
            if (piv < 0) continue;
            (m[piv], m[rank]) = (m[rank], m[piv]);
            for (int r = 0; r < m.Count; r++)
            {
                if (r == rank || m[r][c].IsZero) continue;
                BigInteger g = BigInteger.GreatestCommonDivisor(m[rank][c], m[r][c]);
                BigInteger mp = m[rank][c] / g, mx = m[r][c] / g;
                for (int k = 0; k < nc; k++) m[r][k] = mp * m[r][k] - mx * m[rank][k];
                Primitive(m[r]);
            }
            pivots.Add(c); rank++;
        }
        for (int r = 0; r < rank; r++)
        {
            Primitive(m[r]);
            if (m[r][pivots[r]].Sign < 0) for (int k = 0; k < nc; k++) m[r][k] = -m[r][k];
            basis.Add(m[r]);
        }
        return basis;
    }

    public static void Primitive(BigInteger[] row)
    {
        BigInteger g = BigInteger.Zero;
        foreach (var v in row) if (!v.IsZero) g = BigInteger.GreatestCommonDivisor(g, v);
        if (g > BigInteger.One) for (int k = 0; k < row.Length; k++) row[k] /= g;
    }

    /// <summary>Integer kernel basis of a small integer matrix (rows given), checked Int64 Gauss-Jordan.</summary>
    public static List<long[]> Nullspace(List<long[]> rowsIn, int nc)
    {
        var m = rowsIn.Select(r => (long[])r.Clone()).ToList();
        var pivCol = new List<int>();
        int rank = 0;
        for (int c = 0; c < nc && rank < m.Count; c++)
        {
            int piv = -1;
            for (int r = rank; r < m.Count; r++) if (m[r][c] != 0) { piv = r; break; }
            if (piv < 0) continue;
            (m[piv], m[rank]) = (m[rank], m[piv]);
            for (int r = 0; r < m.Count; r++)
            {
                if (r == rank || m[r][c] == 0) continue;
                long g = Gcd(m[rank][c], m[r][c]), mp = m[rank][c] / g, mx = m[r][c] / g, gg = 0;
                for (int k = 0; k < nc; k++)
                {
                    m[r][k] = checked(mp * m[r][k] - mx * m[rank][k]);
                    if (m[r][k] != 0) gg = Gcd(gg, m[r][k]);
                }
                if (gg > 1) for (int k = 0; k < nc; k++) m[r][k] /= gg;
            }
            pivCol.Add(c); rank++;
        }
        var isPivot = new bool[nc];
        foreach (int c in pivCol) isPivot[c] = true;
        var kernel = new List<long[]>();
        for (int f = 0; f < nc; f++)
        {
            if (isPivot[f]) continue;
            long l = 1;
            for (int r = 0; r < rank; r++)
                if (m[r][f] != 0) { long d = System.Math.Abs(m[r][pivCol[r]]); l = checked(l / Gcd(l, d) * d); }
            var v = new long[nc];
            v[f] = l;
            for (int r = 0; r < rank; r++)
                if (m[r][f] != 0) v[pivCol[r]] = checked(-m[r][f] * (l / m[r][pivCol[r]]));
            kernel.Add(v);
        }
        return kernel;
    }
}

/// <summary>Accumulates the row space of many small integer constraint rows with exact arithmetic.</summary>
public sealed class RowSpace(int width)
{
    private sealed class RowComparer : IEqualityComparer<long[]>
    {
        public bool Equals(long[]? a, long[]? b) => a is not null && b is not null && a.AsSpan().SequenceEqual(b);
        public int GetHashCode(long[] a) { var h = new HashCode(); foreach (long v in a) h.Add(v); return h.ToHashCode(); }
    }

    public int Width { get; } = width;
    public long RowsOffered;
    public long NonzeroRowsOffered;
    private readonly HashSet<long[]> _distinct = new(new RowComparer());

    public void Add(ReadOnlySpan<long> row)
    {
        RowsOffered++;
        long g = 0; int lead = 0;
        foreach (long v in row) { if (v != 0) { if (g == 0) lead = v < 0 ? -1 : 1; g = Lin.Gcd(g, v); } }
        if (g == 0) return;
        NonzeroRowsOffered++;
        var r = new long[Width];
        for (int k = 0; k < Width; k++) r[k] = row[k] / g * lead;
        if (_distinct.Add(r) && _distinct.Count > 4096) Compress();
    }

    private void Compress()
    {
        var basis = Basis();
        _distinct.Clear();
        foreach (var b in basis) _distinct.Add(b.Select(v => (long)v).ToArray());
    }

    public void Merge(RowSpace other)
    {
        RowsOffered += other.RowsOffered; NonzeroRowsOffered += other.NonzeroRowsOffered;
        foreach (var r in other._distinct) _distinct.Add(r);
    }

    public List<BigInteger[]> Basis() => Lin.Rref(_distinct.Select(r => r.Select(v => (BigInteger)v).ToArray()), Width);

    public static List<BigInteger[]> Restrict(List<BigInteger[]> basis, int[] coords)
        => Lin.Rref(basis.Select(r => coords.Select(c => r[c]).ToArray()), coords.Length);
}

/// <summary>Sparse polynomials in (c,d) with BigInteger coefficients, for the small solvability minors.</summary>
public sealed class Poly2
{
    public readonly SortedDictionary<(int C, int D), BigInteger> Terms = new();
    public static Poly2 Const(BigInteger v) { var p = new Poly2(); if (!v.IsZero) p.Terms[(0, 0)] = v; return p; }
    public static Poly2 Mono(int c, int d, BigInteger v) { var p = new Poly2(); if (!v.IsZero) p.Terms[(c, d)] = v; return p; }
    public bool IsZero => Terms.Count == 0;
    public static Poly2 operator +(Poly2 a, Poly2 b)
    {
        var r = new Poly2();
        foreach (var t in a.Terms) r.Terms[t.Key] = t.Value;
        foreach (var t in b.Terms) { var s = r.Terms.GetValueOrDefault(t.Key) + t.Value; if (s.IsZero) r.Terms.Remove(t.Key); else r.Terms[t.Key] = s; }
        return r;
    }
    public static Poly2 operator -(Poly2 a, Poly2 b) => a + b * Const(-1);
    public static Poly2 operator *(Poly2 a, Poly2 b)
    {
        var r = new Poly2();
        foreach (var x in a.Terms)
            foreach (var y in b.Terms)
            {
                var k = (x.Key.C + y.Key.C, x.Key.D + y.Key.D);
                var s = r.Terms.GetValueOrDefault(k) + x.Value * y.Value;
                if (s.IsZero) r.Terms.Remove(k); else r.Terms[k] = s;
            }
        return r;
    }
    public BigInteger Eval(BigInteger c, BigInteger d)
    {
        BigInteger s = 0;
        foreach (var t in Terms) s += t.Value * BigInteger.Pow(c, t.Key.C) * BigInteger.Pow(d, t.Key.D);
        return s;
    }
    public void Normalize()
    {
        if (IsZero) return;
        BigInteger g = 0;
        foreach (var v in Terms.Values) g = BigInteger.GreatestCommonDivisor(g, v);
        var lead = Terms.Last().Value.Sign;
        foreach (var k in Terms.Keys.ToList()) Terms[k] = Terms[k] / g * lead;
    }
    public string Key() => ToString();
    public override string ToString()
    {
        if (IsZero) return "0";
        var parts = new List<string>();
        foreach (var t in Terms.Reverse())
        {
            string mono = (t.Key.C > 0 ? (t.Key.C == 1 ? "c" : $"c^{t.Key.C}") : "") + (t.Key.C > 0 && t.Key.D > 0 ? "*" : "") + (t.Key.D > 0 ? (t.Key.D == 1 ? "d" : $"d^{t.Key.D}") : "");
            BigInteger v = t.Value;
            string coef = mono.Length == 0 ? BigInteger.Abs(v).ToString() : BigInteger.Abs(v).IsOne ? "" : BigInteger.Abs(v) + "*";
            parts.Add((v.Sign < 0 ? "-" : parts.Count > 0 ? "+" : "") + coef + mono);
        }
        return string.Concat(parts);
    }

    public static Poly2 Det(Poly2[][] m)
    {
        int n = m.Length;
        if (n == 0) return Const(1);
        if (n == 1) return m[0][0];
        Poly2 s = new();
        for (int c = 0; c < n; c++)
        {
            if (m[0][c].IsZero) continue;
            var minor = new Poly2[n - 1][];
            for (int r = 1; r < n; r++) minor[r - 1] = m[r].Where((_, k) => k != c).ToArray();
            var term = m[0][c] * Det(minor);
            s = (c & 1) == 0 ? s + term : s - term;
        }
        return s;
    }
}
