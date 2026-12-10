using System.Numerics;
using Phase633;
using Phase635;

namespace Phase653;

/// <summary>Checks, predictions and tables of the run.</summary>
public sealed class Log
{
    public readonly List<Dictionary<string, object>> Checks = new();
    public readonly List<Dictionary<string, object>> Predictions = new();
    public readonly Dictionary<string, object> Tables = new();
    private readonly object _gate = new();

    public void Check(string id, string kind, bool passed, string detail)
    {
        lock (_gate)
        {
            Checks.Add(new Dictionary<string, object> { ["checkId"] = id, ["kind"] = kind, ["passed"] = passed, ["detail"] = detail });
            Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
        }
    }

    public void Predict(string id, string statement, string outcome, string observed)
    {
        lock (_gate)
        {
            Predictions.Add(new Dictionary<string, object> { ["predictionId"] = id, ["statement"] = statement, ["outcome"] = outcome, ["observed"] = observed });
            Console.WriteLine($"[prediction {id}] {outcome.ToUpperInvariant()}: {statement} | observed: {observed}");
        }
    }
}

/// <summary>Exact rational elimination with zero skipping.</summary>
public static class Ker
{
    /// <summary>Reduced row echelon form in place; returns the pivot columns.</summary>
    public static List<int> Rref(Fr[][] a, int cols)
    {
        var piv = new List<int>();
        int r = 0, rows = a.Length;
        for (int c = 0; c < cols && r < rows; c++)
        {
            int p = -1;
            for (int i = r; i < rows; i++) if (!a[i][c].IsZero) { p = i; break; }
            if (p < 0) continue;
            (a[r], a[p]) = (a[p], a[r]);
            var pr = a[r];
            var inv = Fr.One / pr[c];
            var nz = new List<int>();
            for (int j = c; j < cols; j++) if (!pr[j].IsZero) { pr[j] = pr[j] * inv; nz.Add(j); }
            for (int i = 0; i < rows; i++)
            {
                if (i == r) continue;
                var f = a[i][c];
                if (f.IsZero) continue;
                var row = a[i];
                foreach (int j in nz) row[j] = row[j] - f * pr[j];
            }
            piv.Add(c); r++;
        }
        return piv;
    }

    public static (int Rank, List<Fr[]> Null) Solve(Fr[][] rows, int cols)
    {
        var a = rows.Select(x => (Fr[])x.Clone()).ToArray();
        var piv = Rref(a, cols);
        var isPiv = new bool[cols];
        foreach (int c in piv) isPiv[c] = true;
        var basis = new List<Fr[]>();
        for (int f = 0; f < cols; f++)
        {
            if (isPiv[f]) continue;
            var v = new Fr[cols];
            for (int j = 0; j < cols; j++) v[j] = Fr.Zero;
            v[f] = Fr.One;
            for (int i = 0; i < piv.Count; i++) v[piv[i]] = -a[i][f];
            basis.Add(v);
        }
        return (piv.Count, basis);
    }

    public static int Rank(IEnumerable<Fr[]> rows, int cols)
    {
        var a = rows.Select(x => (Fr[])x.Clone()).ToArray();
        return a.Length == 0 ? 0 : Rref(a, cols).Count;
    }

    public static Fr[] Row(IEnumerable<long> v) => v.Select(x => Fr.Of(x, 1)).ToArray();
}

/// <summary>Dense integer 128 x 128 helpers for sums of signed permutations.</summary>
public static class Dm
{
    public const int N = SignedPerm.N;
    public static long[,] New() => new long[N, N];

    public static void AddPerm(long[,] a, SignedPerm p, long c)
    {
        if (c == 0) return;
        for (int j = 0; j < N; j++) a[p.T[j], j] = checked(a[p.T[j], j] + c * p.S[j]);
    }

    /// <summary>a + c * (b . p), p acting on the right.</summary>
    public static void AddMulRight(long[,] a, long[,] b, SignedPerm p, long c)
    {
        for (int j = 0; j < N; j++)
        {
            int k = p.T[j]; long s = c * p.S[j];
            for (int i = 0; i < N; i++) if (b[i, k] != 0) a[i, j] = checked(a[i, j] + s * b[i, k]);
        }
    }

    public static void AddScaled(long[,] a, long[,] b, long c)
    {
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) if (b[i, j] != 0) a[i, j] = checked(a[i, j] + c * b[i, j]);
    }

    public static bool IsZero(long[,] a)
    {
        foreach (var x in a) if (x != 0) return false;
        return true;
    }

    /// <summary>c with a = c * p exactly, or null.</summary>
    public static long? Ratio(long[,] a, SignedPerm p)
    {
        long? c = null;
        for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
            {
                if (i == p.T[j]) { long v = a[i, j] * p.S[j]; if (c == null) c = v; else if (c != v) return null; }
                else if (a[i, j] != 0) return null;
            }
        return c;
    }
}

/// <summary>Deterministic small integers.</summary>
public sealed class Lcg
{
    private ulong _s;
    public Lcg(ulong seed) { _s = seed * 6364136223846793005UL + 1442695040888963407UL; Next(); Next(); }
    public ulong Next() { _s = _s * 6364136223846793005UL + 1442695040888963407UL; return _s >> 33; }
    public long Small(int bound) => (long)(Next() % (ulong)(2 * bound + 1)) - bound;
}

/// <summary>Laurent polynomials in up to 5 variables with integer coefficients (exponents in [-31, 31]).</summary>
public sealed class Lp
{
    public readonly Dictionary<long, BigInteger> C = new();
    public const int Vars = 5;

    public static long Key(int[] e)
    {
        long k = 0;
        for (int i = 0; i < Vars; i++)
        {
            if (e[i] < -31 || e[i] > 31) throw new InvalidOperationException("exponent out of range");
            k = k * 64 + (e[i] + 32);
        }
        return k;
    }

    public static readonly long ZeroKey = Key(new int[Vars]);
    private const long Bias = 32L * (1 + 64 + 64 * 64 + 64 * 64 * 64 + 64L * 64 * 64 * 64);

    public static Lp One() { var p = new Lp(); p.C[ZeroKey] = BigInteger.One; return p; }
    public static Lp Mono(int[] e, BigInteger c) { var p = new Lp(); if (!c.IsZero) p.C[Key(e)] = c; return p; }

    public void Add(long key, BigInteger c)
    {
        if (c.IsZero) return;
        if (C.TryGetValue(key, out var o)) { var n = o + c; if (n.IsZero) C.Remove(key); else C[key] = n; }
        else C[key] = c;
    }

    public static Lp operator +(Lp a, Lp b) { var r = new Lp(); foreach (var (k, v) in a.C) r.Add(k, v); foreach (var (k, v) in b.C) r.Add(k, v); return r; }
    public static Lp operator *(BigInteger c, Lp a) { var r = new Lp(); foreach (var (k, v) in a.C) r.Add(k, c * v); return r; }

    public static Lp operator *(Lp a, Lp b)
    {
        var r = new Lp();
        foreach (var (ka, va) in a.C)
            foreach (var (kb, vb) in b.C)
                r.Add(ka + kb - Bias, va * vb);
        return r;
    }

    /// <summary>Constant term of a * b without forming the product.</summary>
    public static BigInteger ConstantTermOfProduct(Lp a, Lp b)
    {
        var (s, l) = a.C.Count <= b.C.Count ? (a, b) : (b, a);
        BigInteger t = BigInteger.Zero;
        foreach (var (k, v) in s.C)
            if (l.C.TryGetValue(2 * Bias - k, out var w)) t += v * w;
        return t;
    }
}
