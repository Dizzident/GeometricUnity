using P662;

namespace P663;

/// <summary>Four-dimensional gamma algebra, chiral basis, metric (+,-,-,-), exact Gaussian rationals.</summary>
public static class G4
{
    public static readonly int[] Eta = { 1, -1, -1, -1 };
    public static readonly GQ[][,] Gam = new GQ[4][,];   // upper index
    public static readonly GQ[,] G5, PR, PL, C, One4;
    public static readonly int[] RIdx;                    // spinor components with gamma5 = +1

    static G4()
    {
        var z = GQ.Zero; var o = GQ.One; var i = GQ.I;
        var s0 = new GQ[,] { { o, z }, { z, o } };
        var s1 = new GQ[,] { { z, o }, { o, z } };
        var s2 = new GQ[,] { { z, -i }, { i, z } };
        var s3 = new GQ[,] { { o, z }, { z, -o } };
        var offP = new GQ[,] { { z, o }, { o, z } };      // [[0,1],[1,0]]
        var offM = new GQ[,] { { z, o }, { -o, z } };     // [[0,1],[-1,0]]
        Gam[0] = Kron(offP, s0);
        Gam[1] = Kron(offM, s1);
        Gam[2] = Kron(offM, s2);
        Gam[3] = Kron(offM, s3);
        One4 = LA.Id(4);
        G5 = LA.Scale(LA.Mul(LA.Mul(Gam[0], Gam[1]), LA.Mul(Gam[2], Gam[3])), i);
        PR = LA.Scale(LA.Add(One4, G5), new GQ(new Q(1, 2), Q.Zero));
        PL = LA.Scale(LA.Sub(One4, G5), new GQ(new Q(1, 2), Q.Zero));
        C = LA.Scale(LA.Mul(Gam[2], Gam[0]), i);
        RIdx = Enumerable.Range(0, 4).Where(a => PR[a, a] == GQ.One).ToArray();
    }

    public static GQ[,] Kron(GQ[,] a, GQ[,] b)
    {
        int ar = a.GetLength(0), ac = a.GetLength(1), br = b.GetLength(0), bc = b.GetLength(1);
        var m = LA.Zero(ar * br, ac * bc);
        for (int i = 0; i < ar; i++)
            for (int j = 0; j < ac; j++)
            {
                if (a[i, j].IsZero) continue;
                for (int k = 0; k < br; k++)
                    for (int l = 0; l < bc; l++)
                        m[i * br + k, j * bc + l] = a[i, j] * b[k, l];
            }
        return m;
    }

    public static GQ[,] Transpose(GQ[,] a)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = LA.Zero(c, r);
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[j, i] = a[i, j];
        return m;
    }

    public static GQ[,] Low(int s) => LA.Scale(Gam[s], Eta[s]);

    /// <summary>eps^{abcd} with eps^{0123} = +1.</summary>
    public static int Eps(int a, int b, int c, int d)
    {
        var p = new[] { a, b, c, d };
        if (p.Distinct().Count() < 4) return 0;
        int sign = 1;
        for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) if (p[i] > p[j]) sign = -sign;
        return sign;
    }

    /// <summary>Totally antisymmetrised product gamma^{m n r} (weight 1/6).</summary>
    public static GQ[,] Gam3(int m, int n, int r)
    {
        var idx = new[] { m, n, r };
        var perms = new (int[] P, int S)[]
        {
            (new[] { 0, 1, 2 }, 1), (new[] { 1, 2, 0 }, 1), (new[] { 2, 0, 1 }, 1),
            (new[] { 1, 0, 2 }, -1), (new[] { 0, 2, 1 }, -1), (new[] { 2, 1, 0 }, -1),
        };
        var acc = LA.Zero(4, 4);
        foreach (var (p, s) in perms)
            acc = LA.Add(acc, LA.Scale(LA.Mul(LA.Mul(Gam[idx[p[0]]], Gam[idx[p[1]]]), Gam[idx[p[2]]]), s));
        return LA.Scale(acc, new GQ(new Q(1, 6), Q.Zero));
    }

    public static GQ[,] Gam2(int m, int n) =>
        LA.Scale(LA.Sub(LA.Mul(Gam[m], Gam[n]), LA.Mul(Gam[n], Gam[m])), new GQ(new Q(1, 2), Q.Zero));

    public static GQ[,] Sub(GQ[,] m, int[] rows, int[] cols)
    {
        var r = LA.Zero(rows.Length, cols.Length);
        for (int i = 0; i < rows.Length; i++) for (int j = 0; j < cols.Length; j++) r[i, j] = m[rows[i], cols[j]];
        return r;
    }
}
