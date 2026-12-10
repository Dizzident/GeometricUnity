using Phase633;
using Phase639;
using Phase640;

namespace Phase651;

/// <summary>
/// so(6,4) in a basis adapted to k + p: so(6) [0,15), su(2)_L [15,18), su(2)_R [18,21), p [21,45).
/// All elements are 10 x 10 rational matrices X with X^T eta + eta X = 0, eta = diag(+6,-4) (phase640 convention).
/// </summary>
public sealed class Adapted
{
    public const int N = 10, Dim = 45;
    public static readonly (string Name, int Start, int Count)[] Blocks =
    [
        ("so(6)", 0, 15), ("su(2)_L", 15, 3), ("su(2)_R", 18, 3), ("p", 21, 24),
    ];

    public readonly CosetModel Model;
    public readonly Fr[,] Eta;
    public readonly List<Fr[,]> Basis = [];
    public readonly List<Fr[,]> AdB = [];

    public static Fr[,] L(int a, int b) => Mx.E(N, a, b);

    public Adapted(CosetModel model)
    {
        Model = model;
        Eta = model.EtaM;
        for (int i = 0; i < 6; i++) for (int j = i + 1; j < 6; j++) Basis.Add(L(i, j));
        // self-dual (su(2)_L, commutes with J4 = L67 - L89) and anti-self-dual (su(2)_R) combinations
        Basis.Add(Mx.Add(L(6, 7), L(8, 9)));
        Basis.Add(Mx.Sub(L(6, 8), L(7, 9)));
        Basis.Add(Mx.Add(L(6, 9), L(7, 8)));
        Basis.Add(Mx.Sub(L(6, 7), L(8, 9)));
        Basis.Add(Mx.Add(L(6, 8), L(7, 9)));
        Basis.Add(Mx.Sub(L(6, 9), L(7, 8)));
        for (int i = 0; i < 6; i++) for (int j = 6; j < N; j++) Basis.Add(Mx.Mul(L(i, j), Eta));
        foreach (var x in Basis)
        {
            var ad = Mx.Zero(Dim);
            for (int b = 0; b < Dim; b++)
            {
                var c = Coords(Mx.Comm(x, Basis[b]));
                for (int a = 0; a < Dim; a++) ad[a, b] = c[a];
            }
            AdB.Add(ad);
        }
    }

    /// <summary>Coordinates of an algebra element in the adapted basis (closed formula; verified by reconstruction in the program).</summary>
    public Fr[] Coords(Fr[,] x)
    {
        var c = new Fr[Dim];
        int k = 0;
        var half = Fr.Of(1, 2);
        for (int i = 0; i < 6; i++) for (int j = i + 1; j < 6; j++) c[k++] = x[i, j];
        c[15] = (x[6, 7] + x[8, 9]) * half;
        c[16] = (x[6, 8] - x[7, 9]) * half;
        c[17] = (x[6, 9] + x[7, 8]) * half;
        c[18] = (x[6, 7] - x[8, 9]) * half;
        c[19] = (x[6, 8] + x[7, 9]) * half;
        c[20] = (x[6, 9] - x[7, 8]) * half;
        k = 21;
        for (int i = 0; i < 6; i++) for (int j = 6; j < N; j++) c[k++] = -x[i, j];
        return c;
    }

    public Fr[,] FromCoords(Fr[] c) => Mx.Combo(Basis, c);

    /// <summary>ad(X) in the adapted basis.</summary>
    public Fr[,] AdOf(Fr[,] x)
    {
        var c = Coords(x);
        var r = Mx.Zero(Dim);
        for (int a = 0; a < Dim; a++) if (!c[a].IsZero) r = Mx.Add(r, Mx.Scale(c[a], AdB[a]));
        return r;
    }

    public Fr[,] Gram(Func<Fr[,], Fr[,], Fr> form)
    {
        var g = Mx.Zero(Dim);
        for (int a = 0; a < Dim; a++)
            for (int b = 0; b < Dim; b++) g[a, b] = form(Basis[a], Basis[b]);
        return g;
    }

    public static Fr[,] BlockPart(Fr[,] gram, int block)
    {
        var (_, s, n) = Blocks[block];
        var r = Mx.Zero(Dim);
        for (int a = s; a < s + n; a++) for (int b = s; b < s + n; b++) r[a, b] = gram[a, b];
        return r;
    }

    public static Fr[,] Sub(Fr[,] m, int s1, int n1, int s2, int n2)
    {
        var r = new Fr[n1, n2];
        for (int a = 0; a < n1; a++) for (int b = 0; b < n2; b++) r[a, b] = m[s1 + a, s2 + b];
        return r;
    }

    public static bool BlockStable(Fr[,] ad, int s, int n)
    {
        for (int a = 0; a < Dim; a++)
            for (int b = s; b < s + n; b++)
                if ((a < s || a >= s + n) && !ad[a, b].IsZero) return false;
        return true;
    }

    public static Fr Bil(Fr[,] g, Fr[] u, Fr[] v) => Lx.Dot(u, Lx.MulVec(g, v));
}

/// <summary>The four explicit so(6,4)-covariant quadratic expressions in an algebra element, built from the coset data.</summary>
public static class Forms
{
    /// <summary>I1 = -tr(X sigma Y sigma): phase640's dressed adjoint form.</summary>
    public static Fr I1(Fr[,] sigma, Fr[,] x, Fr[,] y) => -Lx.TrMul(Mx.Mul(x, sigma), Mx.Mul(y, sigma));

    /// <summary>I2 = -tr(X Y): the undressed invariant form.</summary>
    public static Fr I2(Fr[,] x, Fr[,] y) => -Lx.TrMul(x, y);

    /// <summary>I3 = -tr(X sigma Y): linear in the involution.</summary>
    public static Fr I3(Fr[,] sigma, Fr[,] x, Fr[,] y) => -Lx.TrMul(Mx.Mul(x, sigma), y);

    /// <summary>I4 = Omega^{abcd} (eta X)_{ab} (eta Y)_{cd} (polarised), Omega the unit four-vector of the negative plane.</summary>
    public static Fr I4(Dictionary<int, Fr> omega, Fr[,] eta, Fr[,] x, Fr[,] y)
    {
        var a = Mx.Mul(eta, x);
        var b = Mx.Mul(eta, y);
        var t = Fr.Zero;
        foreach (var (mask, w) in omega)
        {
            var idx = Enumerable.Range(0, 10).Where(i => (mask & (1 << i)) != 0).ToArray();
            if (idx.Length != 4) throw new InvalidOperationException("four-form expected");
            int p = idx[0], q = idx[1], r = idx[2], s = idx[3];
            t += w * (a[p, q] * b[r, s] - a[p, r] * b[q, s] + a[p, s] * b[q, r]
                    + a[q, r] * b[p, s] - a[q, s] * b[p, r] + a[r, s] * b[p, q]);
        }
        return t;
    }
}

public static class Rep
{
    /// <summary>Matrices of ad(gen) on a subalgebra/submodule spanned by the given (independent) matrices.</summary>
    public static List<Fr[,]> On(IReadOnlyList<Fr[,]> gens, IReadOnlyList<Fr[,]> space)
    {
        var flat = space.Select(Mx.Flat).ToList();
        var result = new List<Fr[,]>();
        foreach (var g in gens)
        {
            var m = Mx.Zero(space.Count);
            for (int b = 0; b < space.Count; b++)
            {
                var c = Q.Coords(flat, Mx.Flat(Mx.Comm(g, space[b]))) ?? throw new InvalidOperationException("space not stable");
                for (int a = 0; a < space.Count; a++) m[a, b] = c[a];
            }
            result.Add(m);
        }
        return result;
    }

    public static int SymmetricForms(IReadOnlyList<Fr[,]> rep) => Q.SymmetricCount(Q.InvariantPairings(rep, rep));

    /// <summary>Counts of invariant pairings between the four adapted blocks under the given generators.</summary>
    public static (int[,] Table, int SymmetricTotal) BlockTable(Adapted ad, IReadOnlyList<Fr[,]> gens)
    {
        var ads = gens.Select(ad.AdOf).ToList();
        int nb = Adapted.Blocks.Length;
        var table = new int[nb, nb];
        int total = 0;
        var cells = new List<(int u, int v)>();
        for (int u = 0; u < nb; u++) for (int v = u; v < nb; v++) cells.Add((u, v));
        var counts = new int[cells.Count];
        Parallel.For(0, cells.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var (u, v) = cells[i];
            var (_, su, nu) = Adapted.Blocks[u];
            var (_, sv, nv) = Adapted.Blocks[v];
            var ru = ads.Select(a => Adapted.Sub(a, su, nu, su, nu)).ToList();
            var rv = ads.Select(a => Adapted.Sub(a, sv, nv, sv, nv)).ToList();
            var sol = Q.InvariantPairings(ru, rv);
            counts[i] = u == v ? Q.SymmetricCount(sol) : sol.Count;
        });
        for (int i = 0; i < cells.Count; i++)
        {
            var (u, v) = cells[i];
            table[u, v] = counts[i]; table[v, u] = counts[i];
            total += counts[i];
        }
        return (table, total);
    }
}
