using System.Numerics;

namespace Phase633;

/// <summary>Exact rational number (normalized, positive denominator).</summary>
public readonly record struct Fr(BigInteger N, BigInteger D)
{
    public static readonly Fr Zero = new(0, 1);
    public static readonly Fr One = new(1, 1);

    public static Fr Of(BigInteger n, BigInteger d)
    {
        if (d.IsZero) throw new DivideByZeroException();
        if (d.Sign < 0) { n = -n; d = -d; }
        var g = BigInteger.GreatestCommonDivisor(BigInteger.Abs(n), d);
        if (!g.IsOne && !g.IsZero) { n /= g; d /= g; }
        if (n.IsZero) d = 1;
        return new Fr(n, d);
    }

    public static implicit operator Fr(int v) => new(v, 1);
    public bool IsZero => N.IsZero;
    public int Sign => N.Sign;
    public static Fr operator +(Fr a, Fr b) => Of(a.N * b.D + b.N * a.D, a.D * b.D);
    public static Fr operator -(Fr a, Fr b) => Of(a.N * b.D - b.N * a.D, a.D * b.D);
    public static Fr operator -(Fr a) => new(-a.N, a.D);
    public static Fr operator *(Fr a, Fr b) => Of(a.N * b.N, a.D * b.D);
    public static Fr operator /(Fr a, Fr b) => Of(a.N * b.D, a.D * b.N);
    public override string ToString() => D.IsOne ? N.ToString() : $"{N}/{D}";

    /// <summary>Fractional part in [0,1): the phase exp(2 pi i x) only depends on this.</summary>
    public Fr Mod1()
    {
        var r = BigInteger.Remainder(N, D);
        if (r.Sign < 0) r += D;
        return Of(r, D);
    }
}

/// <summary>Exact rational square matrices and Lie-algebra linear algebra.</summary>
public static class Mx
{
    public static Fr[,] Zero(int n)
    {
        var m = new Fr[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = Fr.Zero;
        return m;
    }

    public static Fr[,] Id(int n)
    {
        var m = Zero(n);
        for (int i = 0; i < n; i++) m[i, i] = Fr.One;
        return m;
    }

    public static Fr[,] Diag(params int[] d)
    {
        var m = Zero(d.Length);
        for (int i = 0; i < d.Length; i++) m[i, i] = d[i];
        return m;
    }

    /// <summary>Elementary rotation generator: +1 at (i,j), -1 at (j,i).</summary>
    public static Fr[,] E(int n, int i, int j)
    {
        var m = Zero(n);
        m[i, j] = Fr.One;
        m[j, i] = -Fr.One;
        return m;
    }

    public static Fr[,] Unit(int n, int i, int j)
    {
        var m = Zero(n);
        m[i, j] = Fr.One;
        return m;
    }

    public static Fr[,] Mul(Fr[,] a, Fr[,] b)
    {
        int n = a.GetLength(0);
        var m = Zero(n);
        for (int i = 0; i < n; i++)
            for (int k = 0; k < n; k++)
            {
                var aik = a[i, k];
                if (aik.IsZero) continue;
                for (int j = 0; j < n; j++)
                    if (!b[k, j].IsZero) m[i, j] += aik * b[k, j];
            }
        return m;
    }

    public static Fr[,] Lin(params (Fr c, Fr[,] m)[] terms)
    {
        int n = terms[0].m.GetLength(0);
        var r = Zero(n);
        foreach (var (c, m) in terms)
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    if (!m[i, j].IsZero) r[i, j] += c * m[i, j];
        return r;
    }

    public static Fr[,] Add(Fr[,] a, Fr[,] b) => Lin((Fr.One, a), (Fr.One, b));
    public static Fr[,] Sub(Fr[,] a, Fr[,] b) => Lin((Fr.One, a), (-Fr.One, b));
    public static Fr[,] Scale(Fr c, Fr[,] a) => Lin((c, a));
    public static Fr[,] Comm(Fr[,] a, Fr[,] b) => Sub(Mul(a, b), Mul(b, a));

    public static Fr[,] T(Fr[,] a)
    {
        int n = a.GetLength(0);
        var m = Zero(n);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = a[j, i];
        return m;
    }

    public static Fr Tr(Fr[,] a)
    {
        var t = Fr.Zero;
        for (int i = 0; i < a.GetLength(0); i++) t += a[i, i];
        return t;
    }

    public static bool IsZero(Fr[,] a)
    {
        foreach (var v in a) if (!v.IsZero) return false;
        return true;
    }

    public static bool Eq(Fr[,] a, Fr[,] b) => IsZero(Sub(a, b));

    public static Fr[] Flat(Fr[,] a)
    {
        int n = a.GetLength(0), k = 0;
        var v = new Fr[n * n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) v[k++] = a[i, j];
        return v;
    }

    public static Fr[,] Combo(IReadOnlyList<Fr[,]> basis, Fr[] coeff)
    {
        var r = Zero(basis[0].GetLength(0));
        for (int b = 0; b < basis.Count; b++)
            if (!coeff[b].IsZero) r = Add(r, Scale(coeff[b], basis[b]));
        return r;
    }

    /// <summary>Reduced row echelon form; returns the nonzero rows and their pivot columns.</summary>
    public static (List<Fr[]> rows, List<int> pivots) Rref(IEnumerable<Fr[]> input, int ncols)
    {
        var rows = input.Where(r => r.Any(v => !v.IsZero)).Select(r => (Fr[])r.Clone()).ToList();
        var pivots = new List<int>();
        int rank = 0;
        for (int col = 0; col < ncols && rank < rows.Count; col++)
        {
            int p = -1;
            for (int r = rank; r < rows.Count; r++) if (!rows[r][col].IsZero) { p = r; break; }
            if (p < 0) continue;
            (rows[rank], rows[p]) = (rows[p], rows[rank]);
            var inv = Fr.One / rows[rank][col];
            for (int c = col; c < ncols; c++) rows[rank][c] *= inv;
            for (int r = 0; r < rows.Count; r++)
            {
                if (r == rank) continue;
                var f = rows[r][col];
                if (f.IsZero) continue;
                for (int c = col; c < ncols; c++)
                    if (!rows[rank][c].IsZero) rows[r][c] -= f * rows[rank][c];
            }
            pivots.Add(col);
            rank++;
        }
        return (rows.Take(rank).ToList(), pivots);
    }

    public static int Rank(IEnumerable<Fr[]> rows)
    {
        var list = rows.ToList();
        if (list.Count == 0) return 0;
        return Rref(list, list[0].Length).rows.Count;
    }

    public static int Rank(IEnumerable<Fr[,]> ms) => Rank(ms.Select(Flat));

    public static List<Fr[]> NullSpace(IEnumerable<Fr[]> rows, int ncols)
    {
        var (red, pivots) = Rref(rows, ncols);
        var free = Enumerable.Range(0, ncols).Where(c => !pivots.Contains(c)).ToList();
        var result = new List<Fr[]>();
        foreach (int f in free)
        {
            var v = new Fr[ncols];
            for (int c = 0; c < ncols; c++) v[c] = Fr.Zero;
            v[f] = Fr.One;
            for (int r = 0; r < red.Count; r++) v[pivots[r]] = -red[r][f];
            result.Add(v);
        }
        return result;
    }

    /// <summary>Subspace of span(basis) annihilated by a linear map.</summary>
    public static List<Fr[,]> Where(IReadOnlyList<Fr[,]> basis, Func<Fr[,], Fr[]> linearMap)
    {
        if (basis.Count == 0) return new List<Fr[,]>();
        var images = basis.Select(linearMap).ToArray();
        int m = images[0].Length;
        var rows = new List<Fr[]>();
        for (int e = 0; e < m; e++)
        {
            var row = new Fr[basis.Count];
            bool any = false;
            for (int b = 0; b < basis.Count; b++) { row[b] = images[b][e]; any |= !row[b].IsZero; }
            if (any) rows.Add(row);
        }
        return NullSpace(rows, basis.Count).Select(c => Combo(basis, c)).ToList();
    }

    public static List<Fr[,]> Centralizer(IReadOnlyList<Fr[,]> basis, IReadOnlyList<Fr[,]> gens) =>
        Where(basis, x => gens.SelectMany(g => Flat(Comm(x, g))).ToArray());

    /// <summary>Canonical (RREF) basis of the span, as matrices.</summary>
    public static List<Fr[,]> SpanBasis(IEnumerable<Fr[,]> ms)
    {
        var list = ms.ToList();
        if (list.Count == 0) return list;
        int n = list[0].GetLength(0);
        var (rows, _) = Rref(list.Select(Flat), n * n);
        return rows.Select(r =>
        {
            var m = Zero(n);
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = r[i * n + j];
            return m;
        }).ToList();
    }

    public static List<Fr[,]> Derived(IReadOnlyList<Fr[,]> basis)
    {
        var comms = new List<Fr[,]>();
        for (int a = 0; a < basis.Count; a++)
            for (int b = a + 1; b < basis.Count; b++) comms.Add(Comm(basis[a], basis[b]));
        return SpanBasis(comms);
    }

    public static bool SameSpan(IReadOnlyList<Fr[,]> a, IReadOnlyList<Fr[,]> b)
    {
        int ra = Rank(a), rb = Rank(b);
        return ra == rb && Rank(a.Concat(b)) == ra;
    }

    public static bool Contains(IReadOnlyList<Fr[,]> space, Fr[,] x) => Rank(space.Append(x)) == Rank(space);

    public static string Key(IReadOnlyList<Fr[,]> space) =>
        string.Join("|", SpanBasis(space).Select(m => string.Join(",", Flat(m).Select(v => v.ToString()))));

    /// <summary>Pfaffian of an antisymmetric matrix restricted to the given index set.</summary>
    public static Fr Pf(Fr[,] a, int[] idx)
    {
        if (idx.Length == 0) return Fr.One;
        var total = Fr.Zero;
        int first = idx[0];
        for (int k = 1; k < idx.Length; k++)
        {
            var v = a[first, idx[k]];
            if (v.IsZero) continue;
            var rest = idx.Where((_, p) => p != 0 && p != k).ToArray();
            var term = v * Pf(a, rest);
            total += (k % 2 == 1) ? term : -term;
        }
        return total;
    }

    /// <summary>Inertia (positive, negative, zero) of a rational symmetric matrix by exact congruence.</summary>
    public static (int pos, int neg, int zero) Inertia(Fr[,] sym)
    {
        int n = sym.GetLength(0);
        var a = (Fr[,])sym.Clone();
        int pos = 0, neg = 0, zero = 0;
        var done = new bool[n];
        for (int step = 0; step < n; step++)
        {
            int p = -1;
            for (int i = 0; i < n; i++) if (!done[i] && !a[i, i].IsZero) { p = i; break; }
            if (p < 0)
            {
                // No nonzero diagonal left: create one from an off-diagonal entry, or finish.
                int pi = -1, pj = -1;
                for (int i = 0; i < n && pi < 0; i++)
                    for (int j = 0; j < n; j++)
                        if (!done[i] && !done[j] && i != j && !a[i, j].IsZero) { pi = i; pj = j; break; }
                if (pi < 0) { zero += done.Count(d => !d); break; }
                // Congruence: row/col pi += row/col pj.
                for (int c = 0; c < n; c++) a[pi, c] += a[pj, c];
                for (int r = 0; r < n; r++) a[r, pi] += a[r, pj];
                step--;
                continue;
            }
            var d = a[p, p];
            if (d.Sign > 0) pos++; else neg++;
            done[p] = true;
            for (int i = 0; i < n; i++)
            {
                if (done[i]) continue;
                var f = a[i, p] / d;
                if (f.IsZero) continue;
                for (int c = 0; c < n; c++) a[i, c] -= f * a[p, c];
                for (int r = 0; r < n; r++) a[r, i] -= f * a[r, p];
            }
        }
        return (pos, neg, zero);
    }
}

/// <summary>Gaussian integer with overflow-checked arithmetic.</summary>
public readonly record struct Gi(long Re, long Im)
{
    public static readonly Gi Zero = new(0, 0);
    public static readonly Gi One = new(1, 0);
    public static readonly Gi I = new(0, 1);
    public bool IsZero => Re == 0 && Im == 0;
    public static Gi operator +(Gi a, Gi b) => checked(new Gi(a.Re + b.Re, a.Im + b.Im));
    public static Gi operator -(Gi a, Gi b) => checked(new Gi(a.Re - b.Re, a.Im - b.Im));
    public static Gi operator *(Gi a, Gi b) => checked(new Gi(a.Re * b.Re - a.Im * b.Im, a.Re * b.Im + a.Im * b.Re));
    public static Gi operator *(long k, Gi a) => checked(new Gi(k * a.Re, k * a.Im));
}

/// <summary>Gaussian-integer matrices for the Clifford/spinor representation.</summary>
public static class Gm
{
    public static Gi[,] Zero(int n) => new Gi[n, n];

    public static Gi[,] Id(int n)
    {
        var m = Zero(n);
        for (int i = 0; i < n; i++) m[i, i] = Gi.One;
        return m;
    }

    public static Gi[,] Mul(Gi[,] a, Gi[,] b)
    {
        int n = a.GetLength(0);
        var m = Zero(n);
        for (int i = 0; i < n; i++)
            for (int k = 0; k < n; k++)
            {
                var aik = a[i, k];
                if (aik.IsZero) continue;
                for (int j = 0; j < n; j++)
                    if (!b[k, j].IsZero) m[i, j] += aik * b[k, j];
            }
        return m;
    }

    public static Gi[,] Add(Gi[,] a, Gi[,] b)
    {
        int n = a.GetLength(0);
        var m = Zero(n);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = a[i, j] + b[i, j];
        return m;
    }

    public static Gi[,] Scale(Gi c, Gi[,] a)
    {
        int n = a.GetLength(0);
        var m = Zero(n);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = c * a[i, j];
        return m;
    }

    public static Gi[,] Sub(Gi[,] a, Gi[,] b) => Add(a, Scale(new Gi(-1, 0), b));
    public static Gi[,] Comm(Gi[,] a, Gi[,] b) => Sub(Mul(a, b), Mul(b, a));

    public static bool IsZero(Gi[,] a)
    {
        foreach (var v in a) if (!v.IsZero) return false;
        return true;
    }

    public static bool Eq(Gi[,] a, Gi[,] b) => IsZero(Sub(a, b));

    public static bool IsDiagonal(Gi[,] a)
    {
        int n = a.GetLength(0);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (i != j && !a[i, j].IsZero) return false;
        return true;
    }

    public static Gi[,] Kron(Gi[,] a, Gi[,] b)
    {
        int n = a.GetLength(0), m = b.GetLength(0);
        var r = Zero(n * m);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            for (int k = 0; k < m; k++) for (int l = 0; l < m; l++)
                r[i * m + k, j * m + l] = a[i, j] * b[k, l];
        return r;
    }
}

/// <summary>
/// Clifford algebra Cl(eta) on 2^slots dimensions (Jordan-Wigner form) and the
/// induced spinor representation of so(eta).  Stores FOUR TIMES rho(X) so that
/// integer X gives Gaussian-integer matrices.
/// </summary>
public sealed class Spinor
{
    public int Slots { get; }
    public int Dim { get; }
    public int[] Eta { get; }
    public Gi[][,] Gamma { get; }
    private readonly Gi[,][,] _pairProducts;

    public Spinor(int[] eta)
    {
        if (eta.Length % 2 != 0) throw new ArgumentException("even dimension required");
        Eta = eta;
        Slots = eta.Length / 2;
        Dim = 1 << Slots;
        var s1 = new Gi[2, 2]; s1[0, 1] = Gi.One; s1[1, 0] = Gi.One;
        var s2 = new Gi[2, 2]; s2[0, 1] = new Gi(0, -1); s2[1, 0] = Gi.I;
        var s3 = new Gi[2, 2]; s3[0, 0] = Gi.One; s3[1, 1] = new Gi(-1, 0);
        var one = Gm.Id(2);
        Gamma = new Gi[eta.Length][,];
        for (int k = 0; k < Slots; k++)
            for (int which = 0; which < 2; which++)
            {
                Gi[,] m = new Gi[1, 1];
                m[0, 0] = Gi.One;
                for (int slot = 0; slot < Slots; slot++)
                    m = Gm.Kron(m, slot < k ? s3 : slot == k ? (which == 0 ? s1 : s2) : one);
                int index = 2 * k + which;
                // Timelike directions square to -1.
                Gamma[index] = eta[index] > 0 ? m : Gm.Scale(Gi.I, m);
            }
        _pairProducts = new Gi[eta.Length, eta.Length][,];
        for (int i = 0; i < eta.Length; i++)
            for (int j = 0; j < eta.Length; j++)
                _pairProducts[i, j] = Gm.Mul(Gamma[i], Gamma[j]);
    }

    /// <summary>half-integer weight component: +1 (meaning +1/2) or -1 for slot k of basis state b.</summary>
    public int TwiceEps(int state, int slot) => ((state >> (Slots - 1 - slot)) & 1) == 0 ? 1 : -1;

    public int Chirality(int state)
    {
        int c = 1;
        for (int k = 0; k < Slots; k++) c *= TwiceEps(state, k);
        return c;
    }

    /// <summary>4 rho(X) = sum_ij (X eta)_ij gamma_i gamma_j, for integer X in so(eta).</summary>
    public Gi[,] Rho4(Fr[,] x)
    {
        int n = Eta.Length;
        var r = Gm.Zero(Dim);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                var v = x[i, j] * (Fr)Eta[j];
                if (v.IsZero) continue;
                if (!v.D.IsOne) throw new InvalidOperationException("Rho4 requires an integer matrix");
                r = Gm.Add(r, Gm.Scale(new Gi((long)v.N, 0), _pairProducts[i, j]));
            }
        return r;
    }
}
