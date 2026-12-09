using Phase633;
using Phase639;

namespace Phase642;

/// <summary>
/// Sym^2 of the dual of a metric vector space (R^n, g diagonal +-1), with the form
/// &lt;h,k&gt; = tr(g^-1 h g^-1 k) - c tr(g^-1 h) tr(g^-1 k) in the coordinate basis h_{ab}, a &lt;= b.
/// </summary>
public sealed class SymSq
{
    public int N { get; }
    public int Dim { get; }
    public Fr[,] G { get; }
    public (int A, int B)[] Pairs { get; }
    public Fr[,] Gram { get; }
    public Fr[,] GramInv { get; }
    public List<Fr[,]> Units { get; }

    public SymSq(int[] signature, Fr traceCoefficient, bool requireNonDegenerate = true)
    {
        N = signature.Length;
        G = Mx.Diag(signature);
        var l = new List<(int, int)>();
        for (int a = 0; a < N; a++) for (int b = a; b < N; b++) l.Add((a, b));
        Pairs = l.ToArray();
        Dim = Pairs.Length;
        Units = Enumerable.Range(0, Dim).Select(k => ToSym(Unit(k))).ToList();
        Gram = Mx.Zero(Dim);
        for (int i = 0; i < Dim; i++)
            for (int j = 0; j < Dim; j++)
            {
                var a = Mx.Mul(G, Units[i]); var b = Mx.Mul(G, Units[j]);
                Gram[i, j] = Lx.TrMul(a, b) - traceCoefficient * Mx.Tr(a) * Mx.Tr(b);
            }
        GramInv = requireNonDegenerate ? Lx.Inverse(Gram) : Mx.Zero(Dim);
    }

    public Fr[] Unit(int k)
    {
        var v = new Fr[Dim];
        for (int i = 0; i < Dim; i++) v[i] = i == k ? Fr.One : Fr.Zero;
        return v;
    }

    public Fr[,] ToSym(Fr[] h)
    {
        var m = Mx.Zero(N);
        for (int k = 0; k < Dim; k++) { m[Pairs[k].A, Pairs[k].B] = h[k]; m[Pairs[k].B, Pairs[k].A] = h[k]; }
        return m;
    }

    public Fr[] FromSym(Fr[,] m) => Pairs.Select(p => m[p.A, p.B]).ToArray();

    /// <summary>Matrix on Sym^2 of a linear map of symmetric matrices.</summary>
    public Fr[,] Induced(Func<Fr[,], Fr[,]> f)
    {
        var m = Mx.Zero(Dim);
        for (int k = 0; k < Dim; k++)
        {
            var img = FromSym(f(Units[k]));
            for (int i = 0; i < Dim; i++) m[i, k] = img[i];
        }
        return m;
    }

    /// <summary>iota(L) h = -(L^T h + h L): the action on bilinear forms induced by L acting on vectors.</summary>
    public Fr[,] Iota(Fr[,] l) => Induced(h => Mx.Scale(-Fr.One, Mx.Add(Mx.Mul(Mx.T(l), h), Mx.Mul(h, l))));

    /// <summary>Basis of so(g): L = E_ab g.</summary>
    public List<(string Name, Fr[,] L, bool Compact)> LorentzBasis()
    {
        var r = new List<(string, Fr[,], bool)>();
        for (int a = 0; a < N; a++)
            for (int b = a + 1; b < N; b++)
                r.Add(($"L{a}{b}", Mx.Mul(Mx.E(N, a, b), G), G[a, a] == G[b, b]));
        return r;
    }

    /// <summary>Basis of so(Sym^2, Gram): X = Gram^-1 A, A antisymmetric.</summary>
    public List<Fr[,]> SoBasis()
    {
        var r = new List<Fr[,]>();
        for (int i = 0; i < Dim; i++) for (int j = i + 1; j < Dim; j++) r.Add(Mx.Mul(GramInv, Mx.E(Dim, i, j)));
        return r;
    }

    public Fr[] TraceVector => FromSym(G);

    public Fr[] TraceCovector => Enumerable.Range(0, Dim).Select(k => Mx.Tr(Mx.Mul(G, Units[k]))).ToArray();
}

public static class Alg
{
    public static Fr F(long n, long d = 1) => Fr.Of(n, d);

    public static Fr[,] Mul3(Fr[,] a, Fr[,] b, Fr[,] c) => Mx.Mul(a, Mx.Mul(b, c));

    public static Fr[,] Rect(int rows, int cols)
    {
        var m = new Fr[rows, cols];
        for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++) m[i, j] = Fr.Zero;
        return m;
    }

    public static Fr[,] MulR(Fr[,] a, Fr[,] b)
    {
        int n = a.GetLength(0), k = a.GetLength(1), m = b.GetLength(1);
        var r = Rect(n, m);
        for (int i = 0; i < n; i++)
            for (int l = 0; l < k; l++)
            {
                if (a[i, l].IsZero) continue;
                for (int j = 0; j < m; j++) if (!b[l, j].IsZero) r[i, j] += a[i, l] * b[l, j];
            }
        return r;
    }

    public static Fr[] FlatR(Fr[,] a)
    {
        int n = a.GetLength(0), m = a.GetLength(1);
        var v = new Fr[n * m];
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) v[i * m + j] = a[i, j];
        return v;
    }

    public static Fr[,] BlockDiag(Fr[,] a, Fr[,] b)
    {
        int n = a.GetLength(0), m = b.GetLength(0);
        var r = Mx.Zero(n + m);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) r[i, j] = a[i, j];
        for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) r[n + i, n + j] = b[i, j];
        return r;
    }

    /// <summary>Dimension of the joint kernel of generator -> image (stabiliser dimension).</summary>
    public static int StabDim(IReadOnlyList<Fr[]> images) => images.Count - Mx.Rank(images);

    /// <summary>Coefficient vectors (over the generator list) of the stabiliser.</summary>
    public static List<Fr[]> StabCoeffs(IReadOnlyList<Fr[]> images)
    {
        int m = images[0].Length;
        var rows = new List<Fr[]>();
        for (int e = 0; e < m; e++)
        {
            var row = new Fr[images.Count];
            bool any = false;
            for (int b = 0; b < images.Count; b++) { row[b] = images[b][e]; any |= !row[b].IsZero; }
            if (any) rows.Add(row);
        }
        return Mx.NullSpace(rows, images.Count);
    }

    /// <summary>Coordinates of X in so(Gram) w.r.t. the basis Gram^-1 E_ij (i &lt; j): the upper triangle of Gram X.</summary>
    public static Fr[] SoCoords(Fr[,] gram, Fr[,] x)
    {
        int n = gram.GetLength(0);
        var a = Mx.Mul(gram, x);
        var v = new Fr[n * (n - 1) / 2];
        int c = 0;
        for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) v[c++] = a[i, j];
        return v;
    }

    public static bool InSo(Fr[,] gram, Fr[,] x) => Mx.IsZero(Mx.Add(Mx.Mul(Mx.T(x), gram), Mx.Mul(gram, x)));

    /// <summary>Matrix of ad(x) on so(Gram) in the basis Gram^-1 E_ij.</summary>
    public static Fr[,] AdOnSo(Fr[,] gram, IReadOnlyList<Fr[,]> soBasis, Fr[,] x)
    {
        int d = soBasis.Count;
        var m = Mx.Zero(d);
        for (int b = 0; b < d; b++)
        {
            var c = SoCoords(gram, Mx.Comm(x, soBasis[b]));
            for (int a = 0; a < d; a++) m[a, b] = c[a];
        }
        return m;
    }

    public static int Nullity(Fr[,] m)
    {
        int n = m.GetLength(0);
        return n - Mx.Rank(Enumerable.Range(0, n).Select(r => Enumerable.Range(0, n).Select(c => m[r, c]).ToArray()));
    }

    /// <summary>dim of (kernel of m) intersected with span(vectors), assuming span(vectors) is m-invariant.</summary>
    public static int NullityOn(Fr[,] m, IReadOnlyList<Fr[]> vectors) => vectors.Count - Mx.Rank(vectors.Select(v => Lx.MulVec(m, v)));

    /// <summary>Lie algebra generated by a set of elements of so(Gram); returned as a list of matrices (a basis).</summary>
    public static List<Fr[,]> Generate(Fr[,] gram, IReadOnlyList<Fr[,]> gens)
    {
        var basis = new List<Fr[,]>();
        var echelon = new List<(Fr[] Row, int Pivot)>();
        var queue = new Queue<Fr[,]>();
        bool TryAdd(Fr[,] x)
        {
            var v = SoCoords(gram, x);
            foreach (var (row, pivot) in echelon)
            {
                var f = v[pivot];
                if (f.IsZero) continue;
                for (int c = 0; c < v.Length; c++) if (!row[c].IsZero) v[c] -= f * row[c];
            }
            int p = Array.FindIndex(v, t => !t.IsZero);
            if (p < 0) return false;
            var inv = Fr.One / v[p];
            for (int c = 0; c < v.Length; c++) v[c] *= inv;
            echelon.Add((v, p));
            basis.Add(x);
            queue.Enqueue(x);
            return true;
        }
        foreach (var g in gens) TryAdd(g);
        while (queue.Count > 0)
        {
            var x = queue.Dequeue();
            foreach (var b in basis.ToArray()) TryAdd(Mx.Comm(x, b));
        }
        return basis;
    }
}

/// <summary>Exterior power Lambda^5 of a 10-dimensional space, monomial basis indexed by bit masks.</summary>
public static class Ext5
{
    public const int N = 10;
    public static readonly int[] Masks = Enumerable.Range(0, 1 << N).Where(m => System.Numerics.BitOperations.PopCount((uint)m) == 5).ToArray();
    public static readonly Dictionary<int, int> Index = Masks.Select((m, i) => (m, i)).ToDictionary(t => t.m, t => t.i);
    public static int Dim => Masks.Length;

    /// <summary>Derivation action of a 10x10 matrix X (acting on vectors, X e_j = sum_r X[r,j] e_r) on a five-vector.</summary>
    public static Fr[] Act(Fr[,] x, Fr[] w)
    {
        var r = new Fr[Dim];
        for (int i = 0; i < Dim; i++) r[i] = Fr.Zero;
        for (int i = 0; i < Dim; i++)
        {
            if (w[i].IsZero) continue;
            int mask = Masks[i];
            for (int j = 0; j < N; j++)
            {
                if ((mask & (1 << j)) == 0) continue;
                int rest = mask & ~(1 << j);
                for (int t = 0; t < N; t++)
                {
                    if (x[t, j].IsZero) continue;
                    if ((rest & (1 << t)) != 0) continue;
                    int lo = System.Math.Min(j, t), hi = System.Math.Max(j, t);
                    int between = 0;
                    for (int q = lo + 1; q < hi; q++) if ((rest & (1 << q)) != 0) between++;
                    var c = w[i] * x[t, j];
                    int target = Index[rest | (1 << t)];
                    r[target] += (between & 1) == 0 ? c : -c;
                }
            }
        }
        return r;
    }

    public static Fr[,] Matrix(Fr[,] x)
    {
        var m = Mx.Zero(Dim);
        for (int k = 0; k < Dim; k++)
        {
            var e = new Fr[Dim];
            for (int i = 0; i < Dim; i++) e[i] = i == k ? Fr.One : Fr.Zero;
            var img = Act(x, e);
            for (int i = 0; i < Dim; i++) m[i, k] = img[i];
        }
        return m;
    }

    /// <summary>Real part of the wedge of five complex vectors e_a + i s e_b.</summary>
    public static Fr[] RealPartOfComplexVolume((int A, int B, int S)[] factors)
    {
        var acc = new List<(int[] Order, long Re, long Im)> { (Array.Empty<int>(), 1, 0) };
        foreach (var (a, b, s) in factors)
        {
            var next = new List<(int[] Order, long Re, long Im)>();
            foreach (var (order, re, im) in acc)
            {
                next.Add((order.Append(a).ToArray(), re, im));
                next.Add((order.Append(b).ToArray(), -s * im, s * re));
            }
            acc = next;
        }
        var v = new Fr[Dim];
        for (int i = 0; i < Dim; i++) v[i] = Fr.Zero;
        foreach (var (order, re, _) in acc)
        {
            int inv = 0, mask = 0;
            for (int i = 0; i < order.Length; i++)
            {
                mask |= 1 << order[i];
                for (int j = i + 1; j < order.Length; j++) if (order[i] > order[j]) inv++;
            }
            v[Index[mask]] += Alg.F((inv & 1) == 0 ? re : -re);
        }
        return v;
    }
}
