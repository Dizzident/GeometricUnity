using System.Numerics;
using Phase633;

namespace Phase668;

/// <summary>
/// Clifford algebra on monomials e_J (J a bit mask, product of the generators in increasing order), generators with
/// arbitrary non-zero integer squares q_a. Own code of this study (not the linked phase632 sign tables).
/// </summary>
public sealed class Cl
{
    public readonly int N, Dim, Full;
    public readonly long[] Q;
    public readonly bool Unit;
    private readonly int _neg;

    public Cl(long[] q)
    {
        Q = (long[])q.Clone(); N = q.Length; Dim = 1 << N; Full = Dim - 1;
        Unit = q.All(x => x is 1 or -1);
        for (int i = 0; i < N; i++) if (q[i] < 0) _neg |= 1 << i;
    }

    public static Cl Signature(int p, int q) => new(Enumerable.Range(0, p + q).Select(i => i < p ? 1L : -1L).ToArray());

    public static int Deg(int m) => BitOperations.PopCount((uint)m);

    /// <summary>e_I e_J = Sign(I,J) e_(I xor J).</summary>
    public long Sign(int i, int j)
    {
        int inv = 0, t = i;
        while (t != 0)
        {
            int b = BitOperations.TrailingZeroCount(t); t &= t - 1;
            inv += BitOperations.PopCount((uint)(j & ((1 << b) - 1)));
        }
        if (Unit) return ((inv + BitOperations.PopCount((uint)(i & j & _neg))) & 1) == 0 ? 1 : -1;
        long s = (inv & 1) == 0 ? 1 : -1;
        int c = i & j;
        while (c != 0) { int b = BitOperations.TrailingZeroCount(c); c &= c - 1; s *= Q[b]; }
        return s;
    }

    /// <summary>Fast unit-signature sign as an int.</summary>
    public int S(int i, int j)
    {
        int inv = 0, t = i;
        while (t != 0)
        {
            int b = BitOperations.TrailingZeroCount(t); t &= t - 1;
            inv += BitOperations.PopCount((uint)(j & ((1 << b) - 1)));
        }
        return ((inv + BitOperations.PopCount((uint)(i & j & _neg))) & 1) == 0 ? 1 : -1;
    }

    public int Sigma(int a) => Q[a] > 0 ? 1 : -1;

    /// <summary>Sign of the permutation sorting (j, a, b), all distinct.</summary>
    public static int Perm3(int j, int a, int b)
    {
        int s = 1;
        if (j > a) s = -s;
        if (j > b) s = -s;
        if (a > b) s = -s;
        return s;
    }
}

/// <summary>Exact and modular linear algebra used by this study.</summary>
public static class La
{
    public const long P1 = 2147483629, P2 = 2147483549;   // both prime and = 1 mod 4 (verified at start-up)

    public static bool IsPrime(long n)
    {
        if (n < 2) return false;
        for (long d = 2; d * d <= n; d++) if (n % d == 0) return false;
        return true;
    }

    public static long PowMod(long b, long e, long p)
    {
        long r = 1; b %= p; if (b < 0) b += p;
        while (e > 0) { if ((e & 1) != 0) r = r * b % p; b = b * b % p; e >>= 1; }
        return r;
    }

    public static long InvMod(long a, long p) => PowMod(a, p - 2, p);

    public static long SqrtMinusOne(long p)
    {
        for (long g = 2; g < 1000; g++)
        {
            long x = PowMod(g, (p - 1) / 4, p);
            if (x * x % p == p - 1) return x;
        }
        throw new InvalidOperationException("no square root of -1");
    }

    public static long Mod(long a, long p) { a %= p; return a < 0 ? a + p : a; }

    /// <summary>Rank mod p of a flat r x c matrix with entries already reduced to [0,p); destroys the matrix.</summary>
    public static int RankMod(long[] a, int r, int c, long p)
    {
        int rk = 0;
        for (int col = 0; col < c && rk < r; col++)
        {
            int piv = -1;
            for (int i = rk; i < r; i++) if (a[i * c + col] != 0) { piv = i; break; }
            if (piv < 0) continue;
            if (piv != rk) for (int k = col; k < c; k++) (a[piv * c + k], a[rk * c + k]) = (a[rk * c + k], a[piv * c + k]);
            long inv = InvMod(a[rk * c + col], p);
            int ro = rk * c;
            for (int k = col; k < c; k++) a[ro + k] = a[ro + k] * inv % p;
            for (int i = rk + 1; i < r; i++)
            {
                long f = a[i * c + col];
                if (f == 0) continue;
                int io = i * c;
                for (int k = col; k < c; k++)
                {
                    long v = a[ro + k];
                    if (v != 0) { long x = a[io + k] - f * v % p; a[io + k] = x < 0 ? x + p : x; }
                }
            }
            rk++;
        }
        return rk;
    }

    /// <summary>Reduced row echelon form mod p of a list of dense rows (in place); returns the pivot columns.</summary>
    public static List<int> RrefMod(List<long[]> rows, int nc, long p)
    {
        var piv = new List<int>();
        int rk = 0;
        for (int col = 0; col < nc && rk < rows.Count; col++)
        {
            int pr = -1;
            for (int i = rk; i < rows.Count; i++) if (rows[i][col] != 0) { pr = i; break; }
            if (pr < 0) continue;
            (rows[rk], rows[pr]) = (rows[pr], rows[rk]);
            var row = rows[rk];
            long inv = InvMod(row[col], p);
            for (int k = 0; k < nc; k++) row[k] = row[k] * inv % p;
            for (int i = 0; i < rows.Count; i++)
            {
                if (i == rk) continue;
                long f = rows[i][col];
                if (f == 0) continue;
                var ri = rows[i];
                for (int k = 0; k < nc; k++) if (row[k] != 0) { long x = ri[k] - f * row[k] % p; ri[k] = x < 0 ? x + p : x; }
            }
            piv.Add(col); rk++;
        }
        rows.RemoveRange(rk, rows.Count - rk);
        return piv;
    }

    /// <summary>
    /// Kernel mod p of the linear map v -> image(v) given on k basis vectors: returns coefficient vectors (length k)
    /// of all combinations with zero image. Exact linear algebra over F_p.
    /// </summary>
    public static List<long[]> KernelOfImagesMod(List<long[]> images, int width, long p)
    {
        int k = images.Count;
        var pivRows = new List<(int Col, long[] Img, long[] Comb)>();
        var kernel = new List<long[]>();
        var byCol = new Dictionary<int, int>();
        for (int i = 0; i < k; i++)
        {
            var img = (long[])images[i].Clone();
            var comb = new long[k]; comb[i] = 1;
            for (int col = 0; col < width; col++)
            {
                long f = img[col];
                if (f == 0) continue;
                if (byCol.TryGetValue(col, out int pi))
                {
                    var (_, pimg, pcomb) = pivRows[pi];
                    for (int t = col; t < width; t++) if (pimg[t] != 0) { long x = img[t] - f * pimg[t] % p; img[t] = x < 0 ? x + p : x; }
                    for (int t = 0; t < k; t++) if (pcomb[t] != 0) { long x = comb[t] - f * pcomb[t] % p; comb[t] = x < 0 ? x + p : x; }
                }
                else
                {
                    long inv = InvMod(f, p);
                    for (int t = col; t < width; t++) img[t] = img[t] * inv % p;
                    for (int t = 0; t < k; t++) comb[t] = comb[t] * inv % p;
                    byCol[col] = pivRows.Count; pivRows.Add((col, img, comb));
                    img = null!;
                    break;
                }
            }
            if (img is not null) kernel.Add(comb);
        }
        return kernel;
    }

    /// <summary>Rational reconstruction of a residue mod p with |numerator|, denominator below the bound; null if impossible.</summary>
    public static Fr? Reconstruct(long a, long p, long bound)
    {
        long r0 = p, r1 = a, t0 = 0, t1 = 1;
        while (r1 > bound)
        {
            long q = r0 / r1;
            (r0, r1) = (r1, r0 - q * r1);
            (t0, t1) = (t1, t0 - q * t1);
        }
        if (t1 == 0 || Math.Abs(t1) > bound) return null;
        return Fr.Of(t1 < 0 ? -r1 : r1, Math.Abs(t1));
    }

    private static readonly Int128 Guard = (Int128)1 << 62;
    public static long BigFallbacks;

    /// <summary>Exact rank over Q of an integer matrix (fraction-free elimination; 128-bit with a guarded BigInteger fallback).</summary>
    public static int RankExact(long[] src, int r, int c)
    {
        var a = new Int128[r * c];
        for (int i = 0; i < a.Length; i++) a[i] = src[i];
        int rk = 0; Int128 prev = 1;
        bool overflow = false;
        for (int col = 0; col < c && rk < r && !overflow; col++)
        {
            int piv = -1;
            for (int i = rk; i < r; i++) if (a[i * c + col] != 0) { piv = i; break; }
            if (piv < 0) continue;
            if (piv != rk) for (int k = 0; k < c; k++) (a[piv * c + k], a[rk * c + k]) = (a[rk * c + k], a[piv * c + k]);
            Int128 pv = a[rk * c + col];
            for (int i = rk + 1; i < r && !overflow; i++)
            {
                Int128 f = a[i * c + col];
                for (int k = 0; k < c; k++)
                {
                    Int128 x = a[i * c + k], y = a[rk * c + k];
                    var (qv, rem) = Int128.DivRem(pv * x - f * y, prev);
                    if (rem != 0) throw new InvalidOperationException("fraction-free division not exact");
                    if (qv >= Guard || qv <= -Guard) { overflow = true; break; }
                    a[i * c + k] = qv;
                }
            }
            prev = pv; rk++;
        }
        if (!overflow) return rk;
        Interlocked.Increment(ref BigFallbacks);
        var b = new BigInteger[r * c];
        for (int i = 0; i < b.Length; i++) b[i] = src[i];
        rk = 0; BigInteger bp = BigInteger.One;
        for (int col = 0; col < c && rk < r; col++)
        {
            int piv = -1;
            for (int i = rk; i < r; i++) if (!b[i * c + col].IsZero) { piv = i; break; }
            if (piv < 0) continue;
            if (piv != rk) for (int k = 0; k < c; k++) (b[piv * c + k], b[rk * c + k]) = (b[rk * c + k], b[piv * c + k]);
            var pv = b[rk * c + col];
            for (int i = rk + 1; i < r; i++)
            {
                var f = b[i * c + col];
                for (int k = 0; k < c; k++)
                {
                    var qv = BigInteger.DivRem(pv * b[i * c + k] - f * b[rk * c + k], bp, out var rem);
                    if (!rem.IsZero) throw new InvalidOperationException("fraction-free division not exact");
                    b[i * c + k] = qv;
                }
            }
            bp = pv; rk++;
        }
        return rk;
    }

    /// <summary>Exact rank over Q of a BigInteger matrix (fraction-free elimination).</summary>
    public static int RankExactBig(BigInteger[,] src)
    {
        int r = src.GetLength(0), c = src.GetLength(1);
        var b = (BigInteger[,])src.Clone();
        int rk = 0; BigInteger prev = BigInteger.One;
        for (int col = 0; col < c && rk < r; col++)
        {
            int piv = -1;
            for (int i = rk; i < r; i++) if (!b[i, col].IsZero) { piv = i; break; }
            if (piv < 0) continue;
            if (piv != rk) for (int k = 0; k < c; k++) (b[piv, k], b[rk, k]) = (b[rk, k], b[piv, k]);
            var pv = b[rk, col];
            for (int i = rk + 1; i < r; i++)
            {
                var f = b[i, col];
                for (int k = col; k < c; k++)
                {
                    var qv = BigInteger.DivRem(pv * b[i, k] - f * b[rk, k], prev, out var rem);
                    if (!rem.IsZero) throw new InvalidOperationException("fraction-free division not exact");
                    b[i, k] = qv;
                }
            }
            prev = pv; rk++;
        }
        return rk;
    }

    /// <summary>Exact determinant of an integer n x n matrix (fraction-free elimination over BigInteger).</summary>
    public static BigInteger DetExact(long[] src, int n)
    {
        var b = new BigInteger[n * n];
        for (int i = 0; i < b.Length; i++) b[i] = src[i];
        BigInteger prev = BigInteger.One; int sign = 1;
        for (int col = 0; col < n; col++)
        {
            int piv = -1;
            for (int i = col; i < n; i++) if (!b[i * n + col].IsZero) { piv = i; break; }
            if (piv < 0) return BigInteger.Zero;
            if (piv != col) { for (int k = 0; k < n; k++) (b[piv * n + k], b[col * n + k]) = (b[col * n + k], b[piv * n + k]); sign = -sign; }
            var pv = b[col * n + col];
            for (int i = col + 1; i < n; i++)
            {
                var f = b[i * n + col];
                for (int k = col; k < n; k++)
                {
                    var qv = BigInteger.DivRem(pv * b[i * n + k] - f * b[col * n + k], prev, out var rem);
                    if (!rem.IsZero) throw new InvalidOperationException("fraction-free division not exact");
                    b[i * n + k] = qv;
                }
            }
            prev = pv;
        }
        return sign * b[n * n - 1];
    }

    /// <summary>Incremental exact row space over Q (reduced rows keyed by pivot column).</summary>
    public sealed class RowSpaceQ(int width)
    {
        private readonly SortedDictionary<int, Fr[]> _rows = new();
        public int Rank => _rows.Count;
        public bool Add(Fr[] rowIn)
        {
            var row = (Fr[])rowIn.Clone();
            for (int col = 0; col < width; col++)
            {
                if (row[col].IsZero) continue;
                if (_rows.TryGetValue(col, out var pr))
                {
                    var f = row[col];
                    for (int k = col; k < width; k++) if (!pr[k].IsZero) row[k] -= f * pr[k];
                }
                else
                {
                    var inv = Fr.One / row[col];
                    for (int k = col; k < width; k++) row[k] *= inv;
                    _rows[col] = row;
                    return true;
                }
            }
            return false;
        }
        public List<Fr[]> Rows => _rows.Values.ToList();
        public List<Fr[]> NullSpace() => Mx.NullSpace(_rows.Values, width);
    }

    public static Fr[,] ToMatrix(List<Fr[]> cols, int n)
    {
        var m = new Fr[n, cols.Count];
        for (int j = 0; j < cols.Count; j++) for (int i = 0; i < n; i++) m[i, j] = cols[j][i];
        return m;
    }

    /// <summary>B^T S B for column vectors B.</summary>
    public static Fr[,] Restrict(Fr[,] s, List<Fr[]> vecs)
    {
        int n = s.GetLength(0), k = vecs.Count;
        var sv = new Fr[k][];
        for (int a = 0; a < k; a++)
        {
            sv[a] = new Fr[n];
            for (int i = 0; i < n; i++) { Fr acc = Fr.Zero; for (int j = 0; j < n; j++) if (!s[i, j].IsZero && !vecs[a][j].IsZero) acc += s[i, j] * vecs[a][j]; sv[a][i] = acc; }
        }
        var r = new Fr[k, k];
        for (int a = 0; a < k; a++) for (int b = 0; b < k; b++) { Fr acc = Fr.Zero; for (int i = 0; i < n; i++) if (!vecs[a][i].IsZero && !sv[b][i].IsZero) acc += vecs[a][i] * sv[b][i]; r[a, b] = acc; }
        return r;
    }
}
