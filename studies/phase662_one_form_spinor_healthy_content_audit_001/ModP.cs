namespace P662;

/// <summary>Rank over the field F_p[i], p = 2^31 - 1 (p = 3 mod 4, so i is not in F_p and conjugation is the
/// Frobenius map). A rank found here is a lower bound for the rank over the Gaussian rationals.</summary>
public static class ModP
{
    public const long P = 2147483647L;

    private static long Pow(long a, long e)
    {
        long r = 1; a %= P; if (a < 0) a += P;
        while (e > 0) { if ((e & 1) == 1) r = r * a % P; a = a * a % P; e >>= 1; }
        return r;
    }

    private static long FromQ(Q q)
    {
        long n = (long)(((q.N % P) + P) % P);
        long d = (long)(q.D % P);
        return n * Pow(d, P - 2) % P;
    }

    public static (long Re, long Im) From(GQ x) => (FromQ(x.Re), FromQ(x.Im));

    public static int Rank(long[,] re, long[,] im)
    {
        int rows = re.GetLength(0), cols = re.GetLength(1);
        int rank = 0;
        for (int col = 0; col < cols && rank < rows; col++)
        {
            int p = -1;
            for (int i = rank; i < rows; i++) if (re[i, col] != 0 || im[i, col] != 0) { p = i; break; }
            if (p < 0) continue;
            if (p != rank)
                for (int j = col; j < cols; j++)
                {
                    (re[p, j], re[rank, j]) = (re[rank, j], re[p, j]);
                    (im[p, j], im[rank, j]) = (im[rank, j], im[p, j]);
                }
            long a = re[rank, col], b = im[rank, col];
            long nrm = (a * a % P + b * b % P) % P;
            long ni = Pow(nrm, P - 2);
            long ia = a * ni % P, ib = (P - b) % P * ni % P; // inverse = conj / norm
            for (int j = col; j < cols; j++)
            {
                long x = re[rank, j], y = im[rank, j];
                if (x == 0 && y == 0) continue;
                re[rank, j] = ((x * ia - y * ib) % P + P) % P;
                im[rank, j] = (x * ib + y * ia) % P;
            }
            for (int i = rank + 1; i < rows; i++)
            {
                long fa = re[i, col], fb = im[i, col];
                if (fa == 0 && fb == 0) continue;
                for (int j = col; j < cols; j++)
                {
                    long x = re[rank, j], y = im[rank, j];
                    if (x == 0 && y == 0) continue;
                    long tr = ((fa * x - fb * y) % P + P) % P;
                    long ti = (fa * y + fb * x) % P;
                    re[i, j] = (re[i, j] - tr + P) % P;
                    im[i, j] = (im[i, j] - ti + P) % P;
                }
            }
            rank++;
        }
        return rank;
    }

    /// <summary>Dimension of the space of Lorentz-covariant sesquilinear symbols of the given order (0 or 1).
    /// Returns (unknowns, rank mod p).</summary>
    public static (int Unknowns, int Rank) InvariantSymbolRank(Fields f, int order, int vecSign)
    {
        int n = f.N, n2 = n * n;
        int comps = order == 1 ? 4 : 1;
        int unk = comps * n2;
        var gens = new[] { (0, 1), (1, 2), (2, 3) }; // these three generate the Lorentz algebra
        var re = new long[gens.Length * unk, unk];
        var im = new long[gens.Length * unk, unk];
        int row = 0;
        foreach (var (r, s) in gens)
        {
            var (d, mv) = f.Generator(r, s, vecSign);
            var dm = new (long, long)[n, n];
            var dc = new (long, long)[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { dm[i, j] = From(d[i, j]); dc[i, j] = From(d[i, j].Conj); }
            for (int nu = 0; nu < comps; nu++)
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                    {
                        void Acc(int col, (long, long) v)
                        {
                            re[row, col] = (re[row, col] + v.Item1) % P;
                            im[row, col] = (im[row, col] + v.Item2) % P;
                        }
                        for (int k = 0; k < n; k++)
                        {
                            Acc(nu * n2 + k * n + j, dc[k, i]); // (D^dagger K)_{ij}
                            Acc(nu * n2 + i * n + k, dm[k, j]); // (K D)_{ij}
                        }
                        if (order == 1)
                            for (int mu = 0; mu < 4; mu++)
                                if (!mv[mu, nu].IsZero) Acc(mu * n2 + i * n + j, From(new GQ(mv[mu, nu], Q.Zero)));
                        row++;
                    }
        }
        return (unk, Rank(re, im));
    }
}
