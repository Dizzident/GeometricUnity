using System.Numerics;

namespace Phase645;

/// <summary>
/// Weight multisets of so(2m,C) x ... in doubled units, keyed by a packed 64-bit code (7 bits per coordinate,
/// rank at most 9). Multiplicities of irreducibles come from the Weyl alternating-sum formula
/// mult(lambda) = sum_w sgn(w) N(lambda + rho - w rho) over a product of D_m Weyl groups (one per block of
/// coordinates). Everything is exact integer arithmetic.
/// </summary>
public sealed class WSet
{
    public const int Bits = 7, Off = 64;
    public readonly int Rank;
    public readonly Dictionary<ulong, int> M = new();
    public WSet(int rank)
    {
        if (rank < 1 || rank > 9) throw new ArgumentOutOfRangeException(nameof(rank));
        Rank = rank;
    }

    public static ulong Enc(int[] w)
    {
        ulong k = 0;
        for (int i = 0; i < w.Length; i++)
        {
            if (w[i] < -Off || w[i] >= Off) throw new InvalidOperationException("weight coordinate out of packing range");
            k |= (ulong)(w[i] + Off) << (Bits * i);
        }
        return k;
    }

    public int[] Dec(ulong k)
    {
        var w = new int[Rank];
        for (int i = 0; i < Rank; i++) w[i] = (int)((k >> (Bits * i)) & 127) - Off;
        return w;
    }

    public ulong Zero => Enc(new int[Rank]);

    public void Add(int[] w, int c) => AddKey(Enc(w), c);

    public void AddKey(ulong k, int c)
    {
        _maxAbs = -1;
        int v = M.GetValueOrDefault(k) + c;
        if (v == 0) M.Remove(k); else M[k] = v;
    }

    public int Count => M.Values.Sum();
    public int Get(int[] w) => M.GetValueOrDefault(Enc(w));

    private int _maxAbs = -1;
    public int MaxAbs()
    {
        if (_maxAbs >= 0) return _maxAbs;
        int mx = 0;
        foreach (var k in M.Keys) foreach (var c in Dec(k)) mx = System.Math.Max(mx, System.Math.Abs(c));
        _maxAbs = mx;
        return mx;
    }

    public bool Same(WSet b) => Rank == b.Rank && M.Count == b.M.Count && M.All(kv => b.M.GetValueOrDefault(kv.Key) == kv.Value);

    public static WSet Sum(params WSet[] parts)
    {
        var r = new WSet(parts[0].Rank);
        foreach (var p in parts) foreach (var (k, c) in p.M) r.AddKey(k, c);
        return r;
    }

    /// <summary>a - b as multisets; throws when b is not contained in a.</summary>
    public static WSet Minus(WSet a, WSet b)
    {
        var r = new WSet(a.Rank);
        foreach (var (k, c) in a.M) r.M[k] = c;
        foreach (var (k, c) in b.M)
        {
            int have = r.M.GetValueOrDefault(k);
            if (have < c) throw new InvalidOperationException("multiset difference negative");
            if (have == c) r.M.Remove(k); else r.M[k] = have - c;
        }
        return r;
    }

    public static WSet Tensor(WSet a, WSet b)
    {
        var r = new WSet(a.Rank);
        ulong z = r.Zero;
        foreach (var (ka, ca) in a.M)
            foreach (var (kb, cb) in b.M)
            {
                // packed codes carry the offset once each; valid while every coordinate stays in range (checked below)
                ulong k = ka + kb - z;
                r.M[k] = r.M.GetValueOrDefault(k) + ca * cb;
            }
        if (a.MaxAbs() + b.MaxAbs() >= Off) throw new InvalidOperationException("tensor product leaves the packing range");
        return r;
    }

    public List<int[]> Expand()
    {
        var l = new List<int[]>();
        foreach (var (k, c) in M) for (int i = 0; i < c; i++) l.Add(Dec(k));
        return l;
    }

    /// <summary>Symmetric (sign = +1) or exterior (sign = -1) square.</summary>
    public WSet Square(int sign)
    {
        var l = Expand();
        var r = new WSet(Rank);
        var w = new int[Rank];
        for (int i = 0; i < l.Count; i++)
            for (int j = sign > 0 ? i : i + 1; j < l.Count; j++)
            {
                for (int t = 0; t < Rank; t++) w[t] = l[i][t] + l[j][t];
                r.Add(w, 1);
            }
        return r;
    }

    public WSet Negated()
    {
        var r = new WSet(Rank);
        foreach (var (k, c) in M) r.Add(Dec(k).Select(x => -x).ToArray(), c);
        return r;
    }

    // ---- constructors ---------------------------------------------------------------------------------

    /// <summary>Half-spinor on the index set idx: all sign patterns with the given parity of minus signs.</summary>
    public static WSet Spinor(int rank, int[] idx, int parity)
    {
        var r = new WSet(rank);
        for (int mask = 0; mask < 1 << idx.Length; mask++)
        {
            if (BitOperations.PopCount((uint)mask) % 2 != parity) continue;
            var w = new int[rank];
            for (int i = 0; i < idx.Length; i++) w[idx[i]] = (mask >> i & 1) == 1 ? -1 : 1;
            r.Add(w, 1);
        }
        return r;
    }

    public static WSet Trivial(int rank)
    {
        var r = new WSet(rank);
        r.Add(new int[rank], 1);
        return r;
    }

    /// <summary>k-th exterior power of the vector representation on the index set idx (k = 1: the vector).</summary>
    public static WSet Exterior(int rank, int[] idx, int k)
    {
        var basis = new List<(int I, int S)>();
        foreach (var i in idx) { basis.Add((i, 2)); basis.Add((i, -2)); }
        var r = new WSet(rank);
        var w = new int[rank];
        void Rec(int start, int left)
        {
            if (left == 0) { r.Add(w, 1); return; }
            for (int b = start; b <= basis.Count - left; b++)
            {
                w[basis[b].I] += basis[b].S;
                Rec(b + 1, left - 1);
                w[basis[b].I] -= basis[b].S;
            }
        }
        if (k >= 0 && k <= basis.Count) Rec(0, k);
        return r;
    }

    public static WSet Vector(int rank, int[] idx) => Exterior(rank, idx, 1);
}

/// <summary>A product of D_m Weyl groups acting on disjoint coordinate blocks.</summary>
public sealed class WeylProduct
{
    public readonly int Rank;
    public readonly int[][] Blocks;
    private readonly (long Delta, int Sign)[][] _shifts;
    public readonly int MaxShift;

    public WeylProduct(int rank, params int[][] blocks)
    {
        Rank = rank; Blocks = blocks;
        _shifts = blocks.Select(BlockShifts).ToArray();
        MaxShift = blocks.Length == 0 ? 0 : blocks.Max(b => 4 * (b.Length - 1));
    }

    // rho - w(rho) for D_m (doubled units), w = signed permutation with an even number of sign changes, sgn = permutation sign.
    private static (long, int)[] BlockShifts(int[] block)
    {
        int m = block.Length;
        var res = new List<(long, int)>();
        if (m == 1) { res.Add((0L, 1)); return res.ToArray(); }
        var rho = Enumerable.Range(0, m).Select(i => 2 * (m - 1 - i)).ToArray();
        var perm = Enumerable.Range(0, m).ToArray();
        void Emit(int sign)
        {
            for (int mask = 0; mask < 1 << m; mask++)
            {
                if (BitOperations.PopCount((uint)mask) % 2 != 0) continue;
                long d = 0;
                for (int i = 0; i < m; i++)
                {
                    int wr = ((mask >> i & 1) == 1 ? -1 : 1) * rho[perm[i]];
                    d += (long)(rho[i] - wr) << (WSet.Bits * block[i]);
                }
                res.Add((d, sign));
            }
        }
        void Heap(int k, int sign)
        {
            if (k == m) { Emit(sign); return; }
            for (int i = k; i < m; i++)
            {
                (perm[k], perm[i]) = (perm[i], perm[k]);
                Heap(k + 1, i == k ? sign : -sign);
                (perm[k], perm[i]) = (perm[i], perm[k]);
            }
        }
        Heap(0, 1);
        return res.ToArray();
    }

    public bool Dominant(int[] w)
    {
        foreach (var b in Blocks)
        {
            int m = b.Length;
            if (m == 1) continue;
            for (int i = 0; i + 1 < m - 1; i++) if (w[b[i]] < w[b[i + 1]]) return false;
            if (w[b[m - 2]] < System.Math.Abs(w[b[m - 1]])) return false;
        }
        return true;
    }

    /// <summary>Coordinates outside every block must vanish for the block decomposition to be meaningful.</summary>
    public bool Covers(int[] w)
    {
        var inBlock = new bool[Rank];
        foreach (var b in Blocks) foreach (var i in b) inBlock[i] = true;
        for (int i = 0; i < Rank; i++) if (!inBlock[i] && w[i] != 0) return false;
        return true;
    }

    public int Mult(WSet s, int[] lambda)
    {
        if (s.MaxAbs() + MaxShift + lambda.Max(System.Math.Abs) >= WSet.Off) throw new InvalidOperationException("Weyl sum leaves the packing range");
        long total = 0;
        void Rec(int b, ulong key, int sign)
        {
            if (b == _shifts.Length) { total += sign * s.M.GetValueOrDefault(key); return; }
            foreach (var (d, sg) in _shifts[b]) Rec(b + 1, unchecked(key + (ulong)d), sign * sg);
        }
        Rec(0, WSet.Enc(lambda), 1);
        return checked((int)total);
    }

    public BigInteger Dim(int[] lambda)
    {
        BigInteger d = 1;
        foreach (var b in Blocks)
            if (b.Length >= 2) d *= Phase629.Alg.WeylDimD(b.Select(i => lambda[i]).ToArray());
        return d;
    }

    /// <summary>Full decomposition into irreducibles (highest weights with multiplicity); the dimension total is verified.</summary>
    public List<(int[] Hw, int Mult)> Decompose(WSet s)
    {
        var res = new List<(int[], int)>();
        BigInteger dim = 0;
        foreach (var k in s.M.Keys)
        {
            var w = s.Dec(k);
            if (!Covers(w)) throw new InvalidOperationException("weight outside the blocks");
            if (!Dominant(w)) continue;
            int m = Mult(s, w);
            if (m < 0) throw new InvalidOperationException("negative multiplicity");
            if (m == 0) continue;
            res.Add((w, m));
            dim += m * Dim(w);
        }
        if (dim != s.Count) throw new InvalidOperationException($"decomposition dimension {dim} differs from {s.Count}");
        res.Sort((x, y) =>
        {
            for (int i = x.Item1.Length - 1; i >= 0; i--) if (x.Item1[i] != y.Item1[i]) return y.Item1[i].CompareTo(x.Item1[i]);
            return 0;
        });
        return res;
    }
}
