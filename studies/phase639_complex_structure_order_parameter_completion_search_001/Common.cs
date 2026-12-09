using System.Numerics;
using Phase633;

namespace Phase639;

public sealed class Report
{
    public List<(string Id, bool Passed, string Detail)> Checks { get; } = new();
    public Dictionary<string, object?> Tables { get; } = new();
    public Dictionary<string, (bool Held, string Observed)> Predictions { get; } = new();

    public void Check(string id, bool passed, string detail)
    {
        Checks.Add((id, passed, detail));
        Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
    }

    public void Predict(string id, bool held, string observed)
    {
        Predictions[id] = (held, observed);
        Console.WriteLine($"prediction {id}: {(held ? "HELD" : "REFUTED")} - {observed}");
    }
}

/// <summary>Small exact helpers on top of the linked phase633 Mx/Fr.</summary>
public static class Lx
{
    public static Fr F(long n, long d = 1) => Fr.Of(n, d);

    public static Fr[] MulVec(Fr[,] m, Fr[] v)
    {
        int rows = m.GetLength(0), cols = m.GetLength(1);
        var r = new Fr[rows];
        for (int i = 0; i < rows; i++)
        {
            var t = Fr.Zero;
            for (int j = 0; j < cols; j++)
                if (!m[i, j].IsZero && !v[j].IsZero) t += m[i, j] * v[j];
            r[i] = t;
        }
        return r;
    }

    public static Fr TrMul(Fr[,] a, Fr[,] b)
    {
        int n = a.GetLength(0);
        var t = Fr.Zero;
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                if (!a[i, j].IsZero && !b[j, i].IsZero) t += a[i, j] * b[j, i];
        return t;
    }

    public static Fr Dot(Fr[] a, Fr[] b)
    {
        var t = Fr.Zero;
        for (int i = 0; i < a.Length; i++) if (!a[i].IsZero && !b[i].IsZero) t += a[i] * b[i];
        return t;
    }

    public static Fr[,] Inverse(Fr[,] a)
    {
        int n = a.GetLength(0);
        var rows = new List<Fr[]>();
        for (int i = 0; i < n; i++)
        {
            var row = new Fr[2 * n];
            for (int j = 0; j < n; j++) { row[j] = a[i, j]; row[n + j] = i == j ? Fr.One : Fr.Zero; }
            rows.Add(row);
        }
        var (red, piv) = Mx.Rref(rows, 2 * n);
        if (red.Count != n || piv.Any(c => c >= n)) throw new InvalidOperationException("singular matrix");
        var inv = Mx.Zero(n);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) inv[piv[i], j] = red[i][n + j];
        return inv;
    }

    /// <summary>Common kernel of a set of (dim x dim) matrices.</summary>
    public static List<Fr[]> Kernel(IEnumerable<Fr[,]> ms, int dim)
    {
        var rows = new List<Fr[]>();
        foreach (var m in ms)
            for (int i = 0; i < m.GetLength(0); i++)
            {
                var row = new Fr[dim];
                for (int j = 0; j < dim; j++) row[j] = m[i, j];
                rows.Add(row);
            }
        return Mx.NullSpace(rows, dim);
    }

    /// <summary>Incremental joint kernel (invariant vectors) of a list of matrices.</summary>
    public static List<Fr[]> Invariants(IEnumerable<Fr[,]> ms, int dim)
    {
        List<Fr[]>? basis = null;
        foreach (var m in ms)
        {
            if (basis == null) { basis = Kernel(new[] { m }, dim); continue; }
            if (basis.Count == 0) break;
            var images = basis.Select(b => MulVec(m, b)).ToArray();
            var rows = new List<Fr[]>();
            for (int e = 0; e < dim; e++)
            {
                var row = new Fr[basis.Count];
                bool any = false;
                for (int b = 0; b < basis.Count; b++) { row[b] = images[b][e]; any |= !row[b].IsZero; }
                if (any) rows.Add(row);
            }
            var coeffs = Mx.NullSpace(rows, basis.Count);
            var next = new List<Fr[]>();
            foreach (var c in coeffs)
            {
                var v = new Fr[dim];
                for (int e = 0; e < dim; e++) v[e] = Fr.Zero;
                for (int b = 0; b < basis.Count; b++)
                    if (!c[b].IsZero)
                        for (int e = 0; e < dim; e++)
                            if (!basis[b][e].IsZero) v[e] += c[b] * basis[b][e];
                next.Add(v);
            }
            basis = next;
        }
        return basis ?? new List<Fr[]>();
    }

    /// <summary>B^T S B for a list of column vectors B.</summary>
    public static Fr[,] Restrict(Fr[,] sym, IReadOnlyList<Fr[]> vectors)
    {
        int m = vectors.Count;
        var sv = vectors.Select(v => MulVec(sym, v)).ToArray();
        var r = Mx.Zero(m);
        for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) r[i, j] = Dot(vectors[i], sv[j]);
        return r;
    }

    public static Fr[,] Outer(Fr[] a, Fr[] b)
    {
        var m = new Fr[a.Length, b.Length];
        for (int i = 0; i < a.Length; i++) for (int j = 0; j < b.Length; j++) m[i, j] = a[i] * b[j];
        return m;
    }

    public static BigInteger ISqrt(BigInteger n)
    {
        if (n < 0) throw new ArgumentException("negative");
        if (n < 2) return n;
        BigInteger x = (BigInteger)Math.Sqrt((double)n);
        while (x * x > n) x--;
        while ((x + 1) * (x + 1) <= n) x++;
        return x;
    }

    /// <summary>sqrt(1/c) as (rational, coefficient of sqrt2); c &gt; 0 with c or 2c a rational square.</summary>
    public static (Fr Rat, Fr Root2) InvSqrtInQ2(Fr c)
    {
        if (c.Sign <= 0) throw new ArgumentException("positive value required");
        BigInteger p = c.D, q = c.N; // 1/c = p/q
        var pq = p * q;
        var r = ISqrt(pq);
        if (r * r == pq) return (Fr.Of(r, q), Fr.Zero);
        var r2 = ISqrt(2 * pq);
        if (r2 * r2 == 2 * pq) return (Fr.Zero, Fr.Of(r2, 2 * q));
        throw new InvalidOperationException($"1/{c} has no square root in Q(sqrt2)");
    }

    public static string I3((int pos, int neg, int zero) t) => $"({t.pos},{t.neg},{t.zero})";

    public static Fr[,] IntegerMultiple(Fr[,] x, out BigInteger scale)
    {
        scale = BigInteger.One;
        foreach (var v in x) scale = scale * v.D / BigInteger.GreatestCommonDivisor(scale, v.D);
        return Mx.Scale(new Fr(scale, 1), x);
    }
}
