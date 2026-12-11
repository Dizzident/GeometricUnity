namespace P669;

/// <summary>Signed permutation matrix M[i, C[i]] = S[i]. Every Clifford monomial in the representation below is one.</summary>
public sealed class SP
{
    public readonly int[] C;
    public readonly sbyte[] S;
    public int N => C.Length;

    public SP(int[] c, sbyte[] s) { C = c; S = s; }

    public static SP Identity(int n)
    {
        var c = new int[n]; var s = new sbyte[n];
        for (int i = 0; i < n; i++) { c[i] = i; s[i] = 1; }
        return new SP(c, s);
    }

    public static SP operator *(SP a, SP b)
    {
        int n = a.N;
        var c = new int[n]; var s = new sbyte[n];
        for (int i = 0; i < n; i++)
        {
            int k = a.C[i];
            c[i] = b.C[k];
            s[i] = (sbyte)(a.S[i] * b.S[k]);
        }
        return new SP(c, s);
    }

    public SP T()
    {
        int n = N;
        var c = new int[n]; var s = new sbyte[n];
        for (int i = 0; i < n; i++) { c[C[i]] = i; s[C[i]] = S[i]; }
        return new SP(c, s);
    }

    public SP Neg()
    {
        var s = new sbyte[N];
        for (int i = 0; i < N; i++) s[i] = (sbyte)(-S[i]);
        return new SP(C, s);
    }

    /// <summary>+1 if this == o, -1 if this == -o, 0 otherwise.</summary>
    public int Compare(SP o)
    {
        int n = N;
        int sign = 0;
        for (int i = 0; i < n; i++)
        {
            if (C[i] != o.C[i]) return 0;
            int r = S[i] * o.S[i];
            if (sign == 0) sign = r; else if (sign != r) return 0;
        }
        return sign;
    }

    public bool SamePattern(SP o)
    {
        for (int i = 0; i < N; i++) if (C[i] != o.C[i]) return false;
        return true;
    }

    public bool IsSymmetric() => Compare(T()) == 1;
    public bool IsAntisymmetric() => Compare(T()) == -1;

    /// <summary>sign of the square if the square is +-1, else 0.</summary>
    public int SquareSign() => (this * this).Compare(Identity(N));

    public long Trace()
    {
        long t = 0;
        for (int i = 0; i < N; i++) if (C[i] == i) t += S[i];
        return t;
    }

    public long[,] Dense()
    {
        var m = new long[N, N];
        for (int i = 0; i < N; i++) m[i, C[i]] = S[i];
        return m;
    }

    public string PatternKey() => string.Join(",", C);
}

/// <summary>Cl(m,m): {G_a, G_b} = 2 g_ab, g = diag(+1 (m times), -1 (m times)); real 2^m-dimensional representation
/// built from tensor products of 2x2 blocks (all generators are signed permutations).</summary>
public sealed class Cl
{
    public readonly int M, Nv, Ns;      // m, n = 2m (vector dimension), N = 2^m (spinor dimension)
    public readonly SP[] G;
    public readonly int[] Sig;
    private readonly SP?[,,] _g3;

    public Cl(int m)
    {
        M = m; Nv = 2 * m; Ns = 1 << m;
        G = new SP[Nv];
        Sig = new int[Nv];
        for (int k = 0; k < m; k++)
        {
            G[k] = Build(k, false);
            Sig[k] = 1;
            G[m + k] = Build(k, true);
            Sig[m + k] = -1;
        }
        _g3 = new SP?[Nv, Nv, Nv];
        for (int j = 0; j < Nv; j++)
            for (int a = 0; a < Nv; a++)
                for (int b = 0; b < Nv; b++)
                    if (j != a && j != b && a != b) _g3[j, a, b] = G[j] * G[a] * G[b];
    }

    // factor k is s1 = [[0,1],[1,0]] (square +1) or e2 = [[0,1],[-1,0]] (square -1); factors before k are
    // s3 = diag(1,-1); factors after are the identity. Tensor factor 0 is the most significant bit.
    private SP Build(int k, bool negative)
    {
        var c = new int[Ns]; var s = new sbyte[Ns];
        for (int i = 0; i < Ns; i++)
        {
            int sign = 1;
            for (int f = 0; f < k; f++) if (((i >> (M - 1 - f)) & 1) != 0) sign = -sign;
            int bit = (i >> (M - 1 - k)) & 1;
            // s1: row 0 -> col 1 (+1), row 1 -> col 0 (+1); e2: row 0 -> col 1 (+1), row 1 -> col 0 (-1)
            if (negative && bit == 1) sign = -sign;
            c[i] = i ^ (1 << (M - 1 - k));
            s[i] = (sbyte)sign;
        }
        return new SP(c, s);
    }

    /// <summary>Totally antisymmetric G_jab (product of three distinct generators), null if two indices coincide.</summary>
    public SP? G3(int j, int a, int b) => _g3[j, a, b];

    public bool CheckClifford()
    {
        var id = SP.Identity(Ns);
        for (int a = 0; a < Nv; a++)
        {
            if ((G[a] * G[a]).Compare(id) != Sig[a]) return false;
            for (int b = a + 1; b < Nv; b++)
                if ((G[a] * G[b]).Compare(G[b] * G[a]) != -1) return false;
        }
        return true;
    }

    public SP Mono(IEnumerable<int> idx)
    {
        var r = SP.Identity(Ns);
        foreach (var a in idx) r *= G[a];
        return r;
    }

    public SP MonoMask(int mask)
    {
        var r = SP.Identity(Ns);
        for (int a = 0; a < Nv; a++) if (((mask >> a) & 1) != 0) r *= G[a];
        return r;
    }

    public SP Volume() => Mono(Enumerable.Range(0, Nv));

    /// <summary>All 2^n monomials indexed by bit mask (generators in increasing order).</summary>
    public SP[] AllMonomials()
    {
        int tot = 1 << Nv;
        var res = new SP[tot];
        res[0] = SP.Identity(Ns);
        for (int mask = 1; mask < tot; mask++)
        {
            int hi = 31 - System.Numerics.BitOperations.LeadingZeroCount((uint)mask);
            res[mask] = res[mask ^ (1 << hi)] * G[hi];
        }
        return res;
    }

    /// <summary>Find C with C G_a = sign * G_a^T C for all a among the two candidate monomials.</summary>
    public (SP c, int[] idx)? FindC(int sign)
    {
        var sym = Enumerable.Range(0, Nv).Where(a => G[a].IsSymmetric()).ToArray();
        var asym = Enumerable.Range(0, Nv).Where(a => G[a].IsAntisymmetric()).ToArray();
        foreach (var cand in new[] { asym, sym })
        {
            var c = Mono(cand);
            bool ok = true;
            for (int a = 0; a < Nv && ok; a++)
                if ((c * G[a]).Compare(G[a].T() * c) != sign) ok = false;
            if (ok) return (c, cand);
        }
        return null;
    }
}

/// <summary>Dense rational matrix helpers (small sizes).</summary>
public static class QM
{
    public static Q[,] Zero(int r, int c) => new Q[r, c];

    public static Q[,] Identity(int n)
    {
        var m = new Q[n, n];
        for (int i = 0; i < n; i++) m[i, i] = Q.One;
        return m;
    }

    public static Q[,] From(SP p)
    {
        var m = new Q[p.N, p.N];
        for (int i = 0; i < p.N; i++) m[i, p.C[i]] = p.S[i];
        return m;
    }

    public static Q[,] Mul(Q[,] a, Q[,] b)
    {
        int r = a.GetLength(0), k = a.GetLength(1), c = b.GetLength(1);
        if (b.GetLength(0) != k) throw new ArgumentException("shape");
        var m = new Q[r, c];
        for (int i = 0; i < r; i++)
            for (int l = 0; l < k; l++)
            {
                var x = a[i, l];
                if (x.IsZero) continue;
                for (int j = 0; j < c; j++)
                {
                    var y = b[l, j];
                    if (!y.IsZero) m[i, j] = m[i, j] + x * y;
                }
            }
        return m;
    }

    public static Q[,] Add(Q[,] a, Q[,] b)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new Q[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = a[i, j] + b[i, j];
        return m;
    }

    public static Q[,] Sub(Q[,] a, Q[,] b)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new Q[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = a[i, j] - b[i, j];
        return m;
    }

    public static Q[,] Scale(Q[,] a, Q s)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new Q[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = a[i, j] * s;
        return m;
    }

    public static bool Eq(Q[,] a, Q[,] b)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        if (b.GetLength(0) != r || b.GetLength(1) != c) return false;
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) if (a[i, j] != b[i, j]) return false;
        return true;
    }

    public static bool IsZero(Q[,] a)
    {
        foreach (var x in a) if (!x.IsZero) return false;
        return true;
    }

    public static int NonZero(Q[,] a)
    {
        int k = 0;
        foreach (var x in a) if (!x.IsZero) k++;
        return k;
    }

    public static Q Trace(Q[,] a)
    {
        Q t = Q.Zero;
        for (int i = 0; i < a.GetLength(0); i++) t += a[i, i];
        return t;
    }

    public static void SetBlock(Q[,] dst, int r0, int c0, Q[,] blk)
    {
        for (int i = 0; i < blk.GetLength(0); i++)
            for (int j = 0; j < blk.GetLength(1); j++) dst[r0 + i, c0 + j] = blk[i, j];
    }

    public static Q[] Flatten(IEnumerable<Q[,]> ms)
    {
        var l = new List<Q>();
        foreach (var m in ms) foreach (var x in m) l.Add(x);
        return l.ToArray();
    }

    public static Q[][] Rows(Q[,] a)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new Q[r][];
        for (int i = 0; i < r; i++) { m[i] = new Q[c]; for (int j = 0; j < c; j++) m[i][j] = a[i, j]; }
        return m;
    }

    public static Q[,] Kron(Q[,] a, Q[,] b)
    {
        int ar = a.GetLength(0), ac = a.GetLength(1), br = b.GetLength(0), bc = b.GetLength(1);
        var m = new Q[ar * br, ac * bc];
        for (int i = 0; i < ar; i++)
            for (int j = 0; j < ac; j++)
            {
                if (a[i, j].IsZero) continue;
                for (int k = 0; k < br; k++)
                    for (int l = 0; l < bc; l++) m[i * br + k, j * bc + l] = a[i, j] * b[k, l];
            }
        return m;
    }
}
