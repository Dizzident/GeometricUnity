namespace P662;

/// <summary>Real 32-dimensional module of Cl(6,4) (the realification of the complex 16) and the forms on the
/// fibre-index one-form spinor. Integer arithmetic only.</summary>
public static class Internal
{
    public static long[,] Kron(long[,] a, long[,] b)
    {
        int ra = a.GetLength(0), rb = b.GetLength(0);
        var m = new long[ra * rb, ra * rb];
        for (int i = 0; i < ra; i++) for (int j = 0; j < ra; j++)
        {
            if (a[i, j] == 0) continue;
            for (int k = 0; k < rb; k++) for (int l = 0; l < rb; l++) m[i * rb + k, j * rb + l] = a[i, j] * b[k, l];
        }
        return m;
    }

    public static long[,] Mul(long[,] a, long[,] b)
    {
        int n = a.GetLength(0);
        var m = new long[n, n];
        for (int i = 0; i < n; i++)
            for (int k = 0; k < n; k++)
            {
                long x = a[i, k];
                if (x == 0) continue;
                for (int j = 0; j < n; j++) m[i, j] += x * b[k, j];
            }
        return m;
    }

    public static long[,] Lin(long ca, long[,] a, long cb, long[,] b)
    {
        int n = a.GetLength(0);
        var m = new long[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = ca * a[i, j] + cb * b[i, j];
        return m;
    }

    public static long[,] T(long[,] a)
    {
        int n = a.GetLength(0);
        var m = new long[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[j, i] = a[i, j];
        return m;
    }

    public static bool Eq(long[,] a, long[,] b)
    {
        int n = a.GetLength(0);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (a[i, j] != b[i, j]) return false;
        return true;
    }

    public static bool IsZero(long[,] a)
    {
        foreach (var x in a) if (x != 0) return false;
        return true;
    }

    public static long Trace(long[,] a)
    {
        long t = 0;
        for (int i = 0; i < a.GetLength(0); i++) t += a[i, i];
        return t;
    }

    public static long[,] Id(int n)
    {
        var m = new long[n, n];
        for (int i = 0; i < n; i++) m[i, i] = 1;
        return m;
    }

    /// <summary>Generators: the first six square to +1 (symmetric), the last four to -1 (antisymmetric).</summary>
    public static List<long[,]> Gammas()
    {
        var s1 = new long[,] { { 0, 1 }, { 1, 0 } };
        var s3 = new long[,] { { 1, 0 }, { 0, -1 } };
        var ep = new long[,] { { 0, 1 }, { -1, 0 } };
        var plus = new List<long[,]> { s1, s3 };
        var minus = new List<long[,]>();
        int dim = 2;
        for (int step = 0; step < 4; step++)
        {
            var np = plus.Select(g => Kron(g, s3)).ToList();
            var nm = minus.Select(g => Kron(g, s3)).ToList();
            np.Add(Kron(Id(dim), s1));
            nm.Add(Kron(Id(dim), ep));
            plus = np; minus = nm; dim *= 2;
        }
        return plus.Concat(minus).ToList();
    }

    /// <summary>Block matrix on R^10 (x) R^32 with blocks c * Gamma_A Gamma_B^T for A,B in the index set.</summary>
    public static long[,] TraceBlock(List<long[,]> g, Func<int, bool> inSet)
    {
        var m = new long[320, 320];
        for (int a = 0; a < 10; a++)
        {
            if (!inSet(a)) continue;
            for (int b = 0; b < 10; b++)
            {
                if (!inSet(b)) continue;
                var blk = Mul(g[a], T(g[b]));
                for (int i = 0; i < 32; i++) for (int j = 0; j < 32; j++) m[a * 32 + i, b * 32 + j] = blk[i, j];
            }
        }
        return m;
    }

    public static long[,] IndexProjector(Func<int, bool> inSet)
    {
        var m = new long[320, 320];
        for (int a = 0; a < 10; a++) if (inSet(a)) for (int i = 0; i < 32; i++) m[a * 32 + i, a * 32 + i] = 1;
        return m;
    }
}
