using System.Numerics;
using Phase635;

namespace Phase638;

/// <summary>Dense square matrix over the Gaussian integers (exact, overflow-checked 64-bit parts).</summary>
public sealed class GMat
{
    public readonly int N;
    public readonly long[,] Re;
    public readonly long[,] Im;

    public GMat(int n) { N = n; Re = new long[n, n]; Im = new long[n, n]; }

    public static GMat Identity(int n)
    {
        var m = new GMat(n);
        for (int i = 0; i < n; i++) m.Re[i, i] = 1;
        return m;
    }

    /// <summary>(cre + i cim) * P for a signed permutation P (P e_j = S[j] e_{T[j]}).</summary>
    public static GMat FromPerm(SignedPerm p, long cre = 1, long cim = 0)
    {
        var m = new GMat(SignedPerm.N);
        for (int j = 0; j < SignedPerm.N; j++) { m.Re[p.T[j], j] = cre * p.S[j]; m.Im[p.T[j], j] = cim * p.S[j]; }
        return m;
    }

    public GMat Add(GMat b)
    {
        var m = new GMat(N);
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++) { m.Re[i, j] = checked(Re[i, j] + b.Re[i, j]); m.Im[i, j] = checked(Im[i, j] + b.Im[i, j]); }
        return m;
    }

    public GMat Mul(GMat b)
    {
        var m = new GMat(N);
        for (int i = 0; i < N; i++)
            for (int k = 0; k < N; k++)
            {
                long ar = Re[i, k], ai = Im[i, k];
                if (ar == 0 && ai == 0) continue;
                for (int j = 0; j < N; j++)
                {
                    long br = b.Re[k, j], bi = b.Im[k, j];
                    if (br == 0 && bi == 0) continue;
                    m.Re[i, j] = checked(m.Re[i, j] + ar * br - ai * bi);
                    m.Im[i, j] = checked(m.Im[i, j] + ar * bi + ai * br);
                }
            }
        return m;
    }

    public GMat Dagger()
    {
        var m = new GMat(N);
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++) { m.Re[j, i] = Re[i, j]; m.Im[j, i] = -Im[i, j]; }
        return m;
    }

    public GMat Restrict(int[] idx)
    {
        var m = new GMat(idx.Length);
        for (int i = 0; i < idx.Length; i++)
            for (int j = 0; j < idx.Length; j++) { m.Re[i, j] = Re[idx[i], idx[j]]; m.Im[i, j] = Im[idx[i], idx[j]]; }
        return m;
    }

    public bool IsZero()
    {
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++) if (Re[i, j] != 0 || Im[i, j] != 0) return false;
        return true;
    }

    public bool IsHermitian()
    {
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++) if (Re[i, j] != Re[j, i] || Im[i, j] != -Im[j, i]) return false;
        return true;
    }

    public bool IsReal()
    {
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++) if (Im[i, j] != 0) return false;
        return true;
    }

    /// <summary>True when no entry connects an index of idx with an index outside idx (block-diagonal with respect to idx).</summary>
    public bool Preserves(bool[] inSet)
    {
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
                if (inSet[i] != inSet[j] && (Re[i, j] != 0 || Im[i, j] != 0)) return false;
        return true;
    }
}

/// <summary>Exact rational number (normalised, positive denominator).</summary>
public readonly struct Frac
{
    public readonly BigInteger Num;
    public readonly BigInteger Den;
    public Frac(BigInteger n, BigInteger d)
    {
        if (d.IsZero) throw new DivideByZeroException();
        if (d.Sign < 0) { n = -n; d = -d; }
        var g = BigInteger.GreatestCommonDivisor(BigInteger.Abs(n), d);
        if (!g.IsOne) { n /= g; d /= g; }
        Num = n; Den = d;
    }
    public static Frac Of(long n) => new(n, 1);
    public bool IsZero => Num.IsZero;
    public int Sign => Num.Sign;
    public static Frac operator +(Frac a, Frac b) => new(a.Num * b.Den + b.Num * a.Den, a.Den * b.Den);
    public static Frac operator -(Frac a, Frac b) => new(a.Num * b.Den - b.Num * a.Den, a.Den * b.Den);
    public static Frac operator *(Frac a, Frac b) => new(a.Num * b.Num, a.Den * b.Den);
    public static Frac operator /(Frac a, Frac b) => new(a.Num * b.Den, a.Den * b.Num);
    public override string ToString() => Den.IsOne ? Num.ToString() : $"{Num}/{Den}";
}

public static class Inertia
{
    /// <summary>
    /// Exact inertia (positive, negative, zero) of a Hermitian Gaussian-integer matrix. The matrix H = A + iB is
    /// realised as the real symmetric matrix [[A,-B],[B,A]] (whose inertia is exactly twice that of H) and reduced
    /// by exact rational symmetric congruence.
    /// </summary>
    public static (int Pos, int Neg, int Zero) OfHermitian(GMat h)
    {
        if (!h.IsHermitian()) throw new InvalidOperationException("inertia requested for a non-Hermitian matrix");
        int n = h.N, m = 2 * n;
        var a = new Frac[m, m];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                a[i, j] = Frac.Of(h.Re[i, j]);
                a[n + i, n + j] = Frac.Of(h.Re[i, j]);
                a[i, n + j] = Frac.Of(-h.Im[i, j]);
                a[n + i, j] = Frac.Of(h.Im[i, j]);
            }
        var (p, q, z) = OfRealSymmetric(a, m);
        if (p % 2 != 0 || q % 2 != 0 || z % 2 != 0) throw new InvalidOperationException("realified inertia not even");
        return (p / 2, q / 2, z / 2);
    }

    public static (int Pos, int Neg, int Zero) OfRealSymmetric(Frac[,] a, int m)
    {
        for (int i = 0; i < m; i++)
            for (int j = 0; j < i; j++)
                if (!(a[i, j] - a[j, i]).IsZero) throw new InvalidOperationException("matrix not symmetric");
        var active = Enumerable.Range(0, m).ToList();
        int pos = 0, neg = 0, zero = 0;
        while (active.Count > 0)
        {
            int piv = -1;
            foreach (var i in active) if (!a[i, i].IsZero) { piv = i; break; }
            if (piv < 0)
            {
                int pi = -1, pj = -1;
                foreach (var i in active)
                {
                    foreach (var j in active) if (i != j && !a[i, j].IsZero) { pi = i; pj = j; break; }
                    if (pi >= 0) break;
                }
                if (pi < 0) { zero += active.Count; break; }
                // congruence e_pi -> e_pi + e_pj: the new diagonal entry is 2 a[pi,pj] != 0 (both diagonals are zero)
                foreach (var l in active) a[pi, l] = a[pi, l] + a[pj, l];
                foreach (var l in active) a[l, pi] = a[l, pi] + a[l, pj];
                piv = pi;
            }
            var d = a[piv, piv];
            if (d.Sign > 0) pos++; else neg++;
            var rest = active.Where(i => i != piv).ToList();
            var touched = rest.Where(k => !a[k, piv].IsZero).ToList();
            foreach (var k in touched)
            {
                var f = a[k, piv] / d;
                foreach (var l in touched) a[k, l] = a[k, l] - f * a[piv, l];
            }
            foreach (var k in rest) { a[k, piv] = Frac.Of(0); a[piv, k] = Frac.Of(0); }
            active = rest;
        }
        return (pos, neg, zero);
    }
}
