// Phase677 - the real spinor module of split signature (m,m) as signed permutations, sparse integer matrices on
// form-index (x) spinor-index spaces, block decomposition, exact ranks and exact determinants.
using System.Numerics;

namespace P677;

/// <summary>
/// Real gamma matrices of signature (m,m) on R^(2^m): g_k = Z..Z X 1..1 (k less than m, square +1) and
/// g_(m+k) = Z..Z E 1..1 with E|0> = -|1>, E|1> = |0> (square -1). Every blade acts as a signed permutation.
/// </summary>
public sealed class Spinor
{
    public readonly int M, N, Dim; public readonly Ca Ca;
    private readonly sbyte[] _sign;      // [blade * Dim + state]
    private readonly int[] _flip;        // [blade]
    public Spinor(Ca ca)
    {
        if (ca.P * 2 != ca.N) throw new ArgumentException("split signature expected");
        Ca = ca; M = ca.P; N = ca.N; Dim = 1 << M;
        int nb = 1 << N;
        _sign = new sbyte[(long)nb * Dim]; _flip = new int[nb];
        for (int blade = 0; blade < nb; blade++)
        {
            _flip[blade] = (blade & (Dim - 1)) ^ (blade >> M);
            for (int s = 0; s < Dim; s++)
            {
                int st = s, sg = 1;
                for (int i = N - 1; i >= 0; i--)
                {
                    if (((blade >> i) & 1) == 0) continue;
                    var (t, g) = Gen(i, st); st = t; sg *= g;
                }
                if (st != (s ^ _flip[blade])) throw new InvalidOperationException("flip table");
                _sign[(long)blade * Dim + s] = (sbyte)sg;
            }
        }
    }
    /// <summary>Generator i on the basis state s: returns the target state and the sign.</summary>
    public (int State, int Sign) Gen(int i, int s)
    {
        int k = i < M ? i : i - M;
        int sg = (BitOperations.PopCount((uint)(s & ((1 << k) - 1))) & 1) == 0 ? 1 : -1;
        if (i >= M && ((s >> k) & 1) == 0) sg = -sg;
        return (s ^ (1 << k), sg);
    }
    public int Flip(int blade) => _flip[blade];
    public int Sign(int blade, int s) => _sign[(long)blade * Dim + s];
    /// <summary>Chirality of the basis state: the eigenvalue of Om = g_0 ... g_(N-1) (which is diagonal).</summary>
    public int Chi(int s) => Sign(Ca.Full, s);
}

/// <summary>Sparse integer matrix with BigInteger-free small entries (long), keyed by (row, column).</summary>
public sealed class Sm(int rows, int cols)
{
    public readonly int Rows = rows, Cols = cols;
    public readonly Dictionary<long, long> E = new();
    public void Add(int r, int c, long v)
    {
        if (v == 0) return;
        long key = (long)r * Cols + c;
        if (E.TryGetValue(key, out long cur)) { cur = checked(cur + v); if (cur == 0) E.Remove(key); else E[key] = cur; }
        else E[key] = v;
    }
    public IEnumerable<(int R, int C, long V)> Entries() { foreach (var kv in E) yield return ((int)(kv.Key / Cols), (int)(kv.Key % Cols), kv.Value); }

    /// <summary>Connected components of the index graph of a square matrix (rows and columns share the index set).</summary>
    public List<int[]> Blocks()
    {
        if (Rows != Cols) throw new InvalidOperationException("square matrix expected");
        var parent = Enumerable.Range(0, Rows).ToArray();
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        foreach (var (r, c, _) in Entries()) { int a = Find(r), b = Find(c); if (a != b) parent[a] = b; }
        var groups = new Dictionary<int, List<int>>();
        for (int i = 0; i < Rows; i++) { int f = Find(i); if (!groups.TryGetValue(f, out var l)) groups[f] = l = new List<int>(); l.Add(i); }
        return groups.Values.Select(l => l.ToArray()).OrderBy(b => b[0]).ToList();
    }
    public BigInteger[,] Dense(int[] idx)
    {
        var pos = new Dictionary<int, int>(); for (int i = 0; i < idx.Length; i++) pos[idx[i]] = i;
        var d = new BigInteger[idx.Length, idx.Length];
        foreach (var (r, c, v) in Entries()) if (pos.TryGetValue(r, out int a) && pos.TryGetValue(c, out int b)) d[a, b] = v;
        return d;
    }
    /// <summary>Exact rank over Q: sum of the exact ranks of the diagonal blocks (integer elimination of the linked phase632 routine, with its BigInteger fallback).</summary>
    public (int Rank, int BlockCount, int MaxBlock) ExactRank()
    {
        var blocks = Blocks();
        var index = new int[Rows]; var which = new int[Rows];
        for (int b = 0; b < blocks.Count; b++) for (int i = 0; i < blocks[b].Length; i++) { which[blocks[b][i]] = b; index[blocks[b][i]] = i; }
        var dense = blocks.Select(b => new long[(long)b.Length * b.Length]).ToArray();
        foreach (var (r, c, v) in Entries()) dense[which[r]][(long)index[r] * blocks[which[r]].Length + index[c]] = v;
        var ranks = new int[blocks.Count];
        Parallel.For(0, blocks.Count, P666.Report.PO, b =>
        {
            int n = blocks[b].Length;
            ranks[b] = n == 1 ? (dense[b][0] != 0 ? 1 : 0) : Phase632.Lin.Rank(dense[b], n, n, new long[(long)n * n]);
        });
        return (ranks.Sum(), blocks.Count, blocks.Max(b => b.Length));
    }
    /// <summary>Exact determinant as the product of exact block determinants (the block permutation is the same on rows and columns, sign +1).</summary>
    public (BigInteger Det, int BlockCount, int MaxBlock) ExactDet()
    {
        var blocks = Blocks();
        var dets = new BigInteger[blocks.Count];
        var dense = blocks.Select(Dense).ToArray();
        Parallel.For(0, blocks.Count, P666.Report.PO, b => dets[b] = Up.Det(dense[b]));
        BigInteger d = BigInteger.One; foreach (var x in dets) d *= x;
        return (d, blocks.Count, blocks.Max(b => b.Length));
    }
}

/// <summary>Symbols of first-order operators on spinor-valued forms at an integer covector.</summary>
public static class Sym
{
    /// <summary>
    /// Symbol of zeta -> O(d zeta) for a left-only operator O (coefficient table with K = 0) on spinor-valued one-forms:
    /// (d zeta)_ab -> p_a zeta_b - p_b zeta_a. Row (j, s'), column (b, s); twice-free: true values (the operator must have integer coefficients).
    /// </summary>
    public static Sm Left(Spinor sp, Dictionary<long, Gq> op, long[] p)
    {
        int n = sp.N, d = sp.Dim; var m = new Sm(n * d, n * d);
        foreach (var kv in op)
        {
            var (j, a, b, i, k) = Tv.Un(kv.Key);
            if (k != 0) throw new InvalidOperationException("left-only operator expected");
            if (kv.Value.Im != 0 || kv.Value.Den != 1) throw new InvalidOperationException("integer coefficient expected");
            long c = kv.Value.Re; int fl = sp.Flip(i);
            for (int s = 0; s < d; s++)
            {
                long v = c * sp.Sign(i, s); int row = j * d + (s ^ fl);
                if (p[a] != 0) m.Add(row, b * d + s, v * p[a]);
                if (p[b] != 0) m.Add(row, a * d + s, -v * p[b]);
            }
        }
        return m;
    }

    /// <summary>
    /// The frozen fermionic symbol on (zeta_b, nu), dimension (n+1) 2^m, at integer values:
    /// E_j = L(p ^ zeta)_j + k1 zeta_j + k2 p_j nu,  E_nu = p^b zeta_b + c nu.
    /// </summary>
    public static Sm Frozen(Spinor sp, Dictionary<long, Gq> opL, long[] p, long k1, long k2, long c)
    {
        int n = sp.N, d = sp.Dim; var l = Left(sp, opL, p); var m = new Sm((n + 1) * d, (n + 1) * d);
        foreach (var (r, cc, v) in l.Entries()) m.Add(r, cc, v);
        for (int j = 0; j < n; j++)
            for (int s = 0; s < d; s++)
            {
                m.Add(j * d + s, j * d + s, k1);
                m.Add(j * d + s, n * d + s, k2 * p[j]);
                m.Add(n * d + s, j * d + s, (Mut.Level == 4 ? 1 : sp.Ca.Eta(j)) * p[j]);      // Mut 4: negative control (index not raised)
            }
        for (int s = 0; s < d; s++) m.Add(n * d + s, n * d + s, c);
        return m;
    }
}
