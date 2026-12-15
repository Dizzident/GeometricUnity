// Phase683 - exact number types: rationals, Gaussian rationals, machine Gaussian integers (overflow checked),
// big Gaussian integers, polynomials over Q, small dense linear algebra over the Gaussian rationals.
// Own code; nothing copied from earlier phases.
using System.Numerics;

namespace Phase683;

public readonly struct Q : IEquatable<Q>, IComparable<Q>
{
    private readonly BigInteger n, d; // d == 0 encodes the default value 0/1
    public BigInteger Num => n;
    public BigInteger Den => d.IsZero ? BigInteger.One : d;

    public Q(BigInteger num, BigInteger den)
    {
        if (den.IsZero) throw new DivideByZeroException("Q: zero denominator");
        if (den.Sign < 0) { num = -num; den = -den; }
        var g = BigInteger.GreatestCommonDivisor(num, den);
        if (!g.IsOne) { num /= g; den /= g; }
        n = num; d = den;
    }

    public static readonly Q Zero = new(0, 1);
    public static readonly Q One = new(1, 1);
    public static implicit operator Q(long v) => new(v, 1);
    public static implicit operator Q(BigInteger v) => new(v, 1);
    public static Q F(long a, long b) => new(a, b);
    public static Q operator +(Q a, Q b) => new(a.n * b.Den + b.n * a.Den, a.Den * b.Den);
    public static Q operator -(Q a, Q b) => new(a.n * b.Den - b.n * a.Den, a.Den * b.Den);
    public static Q operator -(Q a) => new(-a.n, a.Den);
    public static Q operator *(Q a, Q b) => new(a.n * b.n, a.Den * b.Den);
    public static Q operator /(Q a, Q b) => new(a.n * b.Den, a.Den * b.n);
    public static bool operator ==(Q a, Q b) => a.n == b.n && a.Den == b.Den;
    public static bool operator !=(Q a, Q b) => !(a == b);
    public static bool operator <(Q a, Q b) => a.CompareTo(b) < 0;
    public static bool operator >(Q a, Q b) => a.CompareTo(b) > 0;
    public static bool operator <=(Q a, Q b) => a.CompareTo(b) <= 0;
    public static bool operator >=(Q a, Q b) => a.CompareTo(b) >= 0;
    public int Sign => n.Sign;
    public bool IsZero => n.IsZero;
    public bool IsInteger => Den.IsOne;
    public Q Abs() => n.Sign < 0 ? -this : this;
    public static Q Min(Q a, Q b) => a <= b ? a : b;
    public static Q Max(Q a, Q b) => a >= b ? a : b;
    public int CompareTo(Q o) => (n * o.Den).CompareTo(o.n * Den);
    public bool Equals(Q o) => this == o;
    public override bool Equals(object? o) => o is Q q && this == q;
    public override int GetHashCode() => HashCode.Combine(n, Den);
    public override string ToString() => Den.IsOne ? n.ToString() : $"{n}/{Den}";

    public double ToDouble()
    {
        if (n.IsZero) return 0.0;
        // scale so that the quotient keeps 80 significant bits
        int shift = 80 - (int)(BigInteger.Abs(n).GetBitLength() - Den.GetBitLength());
        BigInteger q = shift >= 0 ? (n << shift) / Den : n / (Den << -shift);
        return (double)q * Math.Pow(2.0, -shift);
    }

    /// <summary>decimal expansion with the given number of digits after the point (truncated towards zero)</summary>
    public string ToDecimal(int digits)
    {
        var scale = BigInteger.Pow(10, digits);
        var v = BigInteger.Abs(n) * scale / Den;
        string s = v.ToString().PadLeft(digits + 1, '0');
        return (n.Sign < 0 ? "-" : "") + s[..^digits] + "." + s[^digits..];
    }
}

public readonly struct GQ : IEquatable<GQ>
{
    public readonly Q Re, Im;
    public GQ(Q re, Q im) { Re = re; Im = im; }
    public static readonly GQ Zero = new(Q.Zero, Q.Zero);
    public static readonly GQ One = new(Q.One, Q.Zero);
    public static readonly GQ I = new(Q.Zero, Q.One);
    public static implicit operator GQ(long v) => new(v, Q.Zero);
    public static implicit operator GQ(Q v) => new(v, Q.Zero);
    public static GQ operator +(GQ a, GQ b) => new(a.Re + b.Re, a.Im + b.Im);
    public static GQ operator -(GQ a, GQ b) => new(a.Re - b.Re, a.Im - b.Im);
    public static GQ operator -(GQ a) => new(-a.Re, -a.Im);
    public static GQ operator *(GQ a, GQ b) => new(a.Re * b.Re - a.Im * b.Im, a.Re * b.Im + a.Im * b.Re);
    public static GQ operator /(GQ a, GQ b)
    {
        Q nn = b.Re * b.Re + b.Im * b.Im;
        return new((a.Re * b.Re + a.Im * b.Im) / nn, (a.Im * b.Re - a.Re * b.Im) / nn);
    }
    public static bool operator ==(GQ a, GQ b) => a.Re == b.Re && a.Im == b.Im;
    public static bool operator !=(GQ a, GQ b) => !(a == b);
    public GQ Conj() => new(Re, -Im);
    public bool IsZero => Re.IsZero && Im.IsZero;
    public bool IsReal => Im.IsZero;
    public bool Equals(GQ o) => this == o;
    public override bool Equals(object? o) => o is GQ g && this == g;
    public override int GetHashCode() => HashCode.Combine(Re, Im);
    public override string ToString()
    {
        if (Im.IsZero) return Re.ToString();
        if (Re.IsZero) return Im == Q.One ? "i" : Im == -Q.One ? "-i" : $"({Im})i";
        return $"{Re}{(Im.Sign > 0 ? "+" : "-")}({Im.Abs()})i";
    }
}

/// <summary>Gaussian integer in machine words; every operation is overflow checked (an overflow throws).</summary>
public readonly struct GZ : IEquatable<GZ>
{
    public readonly long Re, Im;
    public GZ(long re, long im) { Re = re; Im = im; }
    public static readonly GZ Zero = new(0, 0);
    public static readonly GZ One = new(1, 0);
    public static readonly GZ I = new(0, 1);
    public static GZ operator +(GZ a, GZ b) => checked(new GZ(a.Re + b.Re, a.Im + b.Im));
    public static GZ operator -(GZ a, GZ b) => checked(new GZ(a.Re - b.Re, a.Im - b.Im));
    public static GZ operator -(GZ a) => checked(new GZ(-a.Re, -a.Im));
    public static GZ operator *(GZ a, GZ b) => checked(new GZ(a.Re * b.Re - a.Im * b.Im, a.Re * b.Im + a.Im * b.Re));
    public static GZ operator *(long k, GZ a) => checked(new GZ(k * a.Re, k * a.Im));
    public static bool operator ==(GZ a, GZ b) => a.Re == b.Re && a.Im == b.Im;
    public static bool operator !=(GZ a, GZ b) => !(a == b);
    public GZ Conj() => checked(new GZ(Re, -Im));
    public bool IsZero => Re == 0 && Im == 0;
    public GQ ToGQ() => new(Re, Im);
    public bool Equals(GZ o) => this == o;
    public override bool Equals(object? o) => o is GZ g && this == g;
    public override int GetHashCode() => HashCode.Combine(Re, Im);
    public override string ToString() => ToGQ().ToString();

    public static GZ FromGQ(GQ v)
    {
        if (!v.Re.IsInteger || !v.Im.IsInteger) throw new InvalidOperationException($"GZ: {v} is not a Gaussian integer");
        return new GZ((long)v.Re.Num, (long)v.Im.Num);
    }
}

/// <summary>Gaussian integer with unbounded components (fraction-free elimination).</summary>
public readonly struct GB
{
    public readonly BigInteger Re, Im;
    public GB(BigInteger re, BigInteger im) { Re = re; Im = im; }
    public static GB operator +(GB a, GB b) => new(a.Re + b.Re, a.Im + b.Im);
    public static GB operator -(GB a, GB b) => new(a.Re - b.Re, a.Im - b.Im);
    public static GB operator -(GB a) => new(-a.Re, -a.Im);
    public static GB operator *(GB a, GB b) => new(a.Re * b.Re - a.Im * b.Im, a.Re * b.Im + a.Im * b.Re);
    public bool IsZero => Re.IsZero && Im.IsZero;

    /// <summary>exact quotient; throws when the division leaves a remainder</summary>
    public static GB DivExact(GB a, GB b)
    {
        BigInteger nn = b.Re * b.Re + b.Im * b.Im;
        BigInteger re = a.Re * b.Re + a.Im * b.Im, im = a.Im * b.Re - a.Re * b.Im;
        var qr = BigInteger.DivRem(re, nn, out var r1);
        var qi = BigInteger.DivRem(im, nn, out var r2);
        if (!r1.IsZero || !r2.IsZero) throw new InvalidOperationException("GB: inexact division");
        return new GB(qr, qi);
    }
    public GQ ToGQ() => new(new Q(Re, 1), new Q(Im, 1));
}

/// <summary>polynomial in one variable over Q, coefficients in ascending order</summary>
public sealed class PolyQ
{
    public readonly Q[] C;
    public PolyQ(params Q[] c)
    {
        int n = c.Length;
        while (n > 0 && c[n - 1].IsZero) n--;
        C = c[..n];
    }
    public int Deg => C.Length - 1;
    public bool IsZero => C.Length == 0;
    public static readonly PolyQ Zero = new();
    public static PolyQ Const(Q c) => new(c);
    public static readonly PolyQ X = new(Q.Zero, Q.One);
    public Q this[int i] => i < C.Length ? C[i] : Q.Zero;
    public static PolyQ operator +(PolyQ a, PolyQ b)
    {
        var r = new Q[Math.Max(a.C.Length, b.C.Length)];
        for (int i = 0; i < r.Length; i++) r[i] = a[i] + b[i];
        return new PolyQ(r);
    }
    public static PolyQ operator -(PolyQ a) { var r = new Q[a.C.Length]; for (int i = 0; i < r.Length; i++) r[i] = -a.C[i]; return new PolyQ(r); }
    public static PolyQ operator -(PolyQ a, PolyQ b) => a + (-b);
    public static PolyQ operator *(PolyQ a, PolyQ b)
    {
        if (a.IsZero || b.IsZero) return Zero;
        var r = new Q[a.C.Length + b.C.Length - 1];
        for (int i = 0; i < r.Length; i++) r[i] = Q.Zero;
        for (int i = 0; i < a.C.Length; i++)
            for (int j = 0; j < b.C.Length; j++) r[i + j] += a.C[i] * b.C[j];
        return new PolyQ(r);
    }
    public static PolyQ operator *(Q k, PolyQ a) => Const(k) * a;
    public Q At(Q x) { Q r = Q.Zero; for (int i = C.Length - 1; i >= 0; i--) r = r * x + C[i]; return r; }
    public bool Same(PolyQ o) { if (C.Length != o.C.Length) return false; for (int i = 0; i < C.Length; i++) if (C[i] != o.C[i]) return false; return true; }
    public PolyQ Derivative()
    {
        if (C.Length <= 1) return Zero;
        var r = new Q[C.Length - 1];
        for (int i = 1; i < C.Length; i++) r[i - 1] = C[i] * i;
        return new PolyQ(r);
    }
    public static (PolyQ quot, PolyQ rem) DivRem(PolyQ a, PolyQ b)
    {
        if (b.IsZero) throw new DivideByZeroException();
        var r = (Q[])a.C.Clone();
        int db = b.Deg;
        if (a.Deg < db) return (Zero, a);
        var q = new Q[a.Deg - db + 1];
        for (int i = a.Deg; i >= db; i--)
        {
            Q f = r[i] / b.C[db];
            q[i - db] = f;
            if (f.IsZero) continue;
            for (int j = 0; j <= db; j++) r[i - db + j] -= f * b.C[j];
        }
        return (new PolyQ(q), new PolyQ(r));
    }
    public static PolyQ Gcd(PolyQ a, PolyQ b)
    {
        while (!b.IsZero) { var (_, r) = DivRem(a, b); a = b; b = r; }
        return a.IsZero ? a : (Q.One / a.C[a.Deg]) * a;
    }
    public override string ToString()
    {
        if (IsZero) return "0";
        var parts = new List<string>();
        for (int i = C.Length - 1; i >= 0; i--)
        {
            if (C[i].IsZero) continue;
            string co = C[i].ToString();
            parts.Add(i == 0 ? co : i == 1 ? $"({co}) x" : $"({co}) x^{i}");
        }
        return string.Join(" + ", parts);
    }
}

/// <summary>dense matrices over the Gaussian rationals (small sizes only)</summary>
public static class LA
{
    public static GQ[,] Zero(int r, int c)
    {
        var m = new GQ[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = GQ.Zero;
        return m;
    }
    public static GQ[,] Id(int n) { var m = Zero(n, n); for (int i = 0; i < n; i++) m[i, i] = GQ.One; return m; }
    public static GQ[,] Mul(GQ[,] a, GQ[,] b)
    {
        int r = a.GetLength(0), k = a.GetLength(1), c = b.GetLength(1);
        var m = Zero(r, c);
        for (int i = 0; i < r; i++)
            for (int l = 0; l < k; l++)
            {
                GQ x = a[i, l];
                if (x.IsZero) continue;
                for (int j = 0; j < c; j++) if (!b[l, j].IsZero) m[i, j] += x * b[l, j];
            }
        return m;
    }
    public static GQ[,] Add(GQ[,] a, GQ[,] b, GQ? scaleB = null)
    {
        GQ s = scaleB ?? GQ.One;
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new GQ[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = a[i, j] + s * b[i, j];
        return m;
    }
    public static GQ[,] Scale(GQ[,] a, GQ s)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new GQ[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = s * a[i, j];
        return m;
    }
    public static GQ[,] Comm(GQ[,] a, GQ[,] b) => Add(Mul(a, b), Mul(b, a), -GQ.One);
    public static bool IsZeroM(GQ[,] a) { foreach (var x in a) if (!x.IsZero) return false; return true; }
    public static bool Same(GQ[,] a, GQ[,] b) => IsZeroM(Add(a, b, -GQ.One));
    public static GQ[,] ConjT(GQ[,] a)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new GQ[c, r];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[j, i] = a[i, j].Conj();
        return m;
    }
    public static GQ[] MulVec(GQ[,] a, GQ[] v)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var o = new GQ[r];
        for (int i = 0; i < r; i++) { GQ s = GQ.Zero; for (int j = 0; j < c; j++) if (!a[i, j].IsZero && !v[j].IsZero) s += a[i, j] * v[j]; o[i] = s; }
        return o;
    }

    /// <summary>row reduction; returns the reduced matrix and the pivot columns</summary>
    public static (GQ[,] rref, List<int> piv) Rref(GQ[,] a0)
    {
        int r = a0.GetLength(0), c = a0.GetLength(1);
        var a = (GQ[,])a0.Clone();
        var piv = new List<int>();
        int row = 0;
        for (int col = 0; col < c && row < r; col++)
        {
            int p = -1;
            for (int i = row; i < r; i++) if (!a[i, col].IsZero) { p = i; break; }
            if (p < 0) continue;
            if (p != row) for (int j = 0; j < c; j++) (a[p, j], a[row, j]) = (a[row, j], a[p, j]);
            GQ inv = GQ.One / a[row, col];
            for (int j = 0; j < c; j++) a[row, j] *= inv;
            for (int i = 0; i < r; i++)
            {
                if (i == row || a[i, col].IsZero) continue;
                GQ f = a[i, col];
                for (int j = 0; j < c; j++) if (!a[row, j].IsZero) a[i, j] -= f * a[row, j];
            }
            piv.Add(col); row++;
        }
        return (a, piv);
    }
    public static int Rank(GQ[,] a) => Rref(a).piv.Count;
    public static List<GQ[]> NullSpace(GQ[,] a)
    {
        int c = a.GetLength(1);
        var (rr, piv) = Rref(a);
        var res = new List<GQ[]>();
        var isPiv = new bool[c];
        foreach (int p in piv) isPiv[p] = true;
        for (int f = 0; f < c; f++)
        {
            if (isPiv[f]) continue;
            var x = new GQ[c];
            for (int j = 0; j < c; j++) x[j] = GQ.Zero;
            x[f] = GQ.One;
            for (int k = 0; k < piv.Count; k++) x[piv[k]] = -rr[k, f];
            res.Add(x);
        }
        return res;
    }
    /// <summary>X with A X = B (A square, invertible)</summary>
    public static GQ[,] Solve(GQ[,] a, GQ[,] b)
    {
        int n = a.GetLength(0), m = b.GetLength(1);
        var aug = new GQ[n, n + m];
        for (int i = 0; i < n; i++) { for (int j = 0; j < n; j++) aug[i, j] = a[i, j]; for (int j = 0; j < m; j++) aug[i, n + j] = b[i, j]; }
        var (rr, piv) = Rref(aug);
        if (piv.Count != n) throw new InvalidOperationException("LA.Solve: singular");
        for (int i = 0; i < n; i++) if (piv[i] != i) throw new InvalidOperationException("LA.Solve: singular");
        var x = new GQ[n, m];
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) x[i, j] = rr[i, n + j];
        return x;
    }
    /// <summary>characteristic polynomial det(x - A), ascending coefficients (Faddeev-LeVerrier)</summary>
    public static GQ[] CharPoly(GQ[,] a)
    {
        int n = a.GetLength(0);
        var c = new GQ[n + 1];
        c[n] = GQ.One;
        var m = Id(n);
        for (int k = 1; k <= n; k++)
        {
            var am = Mul(a, m);
            GQ tr = GQ.Zero;
            for (int i = 0; i < n; i++) tr += am[i, i];
            c[n - k] = -tr / (GQ)(long)k;
            m = am;
            for (int i = 0; i < n; i++) m[i, i] += c[n - k];
        }
        return c;
    }
    public static string Show(GQ[,] a)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var rows = new List<string>();
        for (int i = 0; i < r; i++) { var e = new List<string>(); for (int j = 0; j < c; j++) e.Add(a[i, j].ToString()); rows.Add("[" + string.Join(", ", e) + "]"); }
        return "[" + string.Join(", ", rows) + "]";
    }
}

/// <summary>a + b sqrt(3) with Gaussian rational a, b (used only to display the real 3x3 form)</summary>
public readonly struct R3
{
    public readonly GQ A, B;
    public R3(GQ a, GQ b) { A = a; B = b; }
    public static implicit operator R3(GQ a) => new(a, GQ.Zero);
    public static readonly R3 Sqrt3 = new(GQ.Zero, GQ.One);
    public static R3 operator +(R3 x, R3 y) => new(x.A + y.A, x.B + y.B);
    public static R3 operator -(R3 x, R3 y) => new(x.A - y.A, x.B - y.B);
    public static R3 operator *(R3 x, R3 y) => new(x.A * y.A + (GQ)3 * x.B * y.B, x.A * y.B + x.B * y.A);
    public R3 Inv() { GQ nn = A * A - (GQ)3 * B * B; return new R3(A / nn, -B / nn); }
    public static bool operator ==(R3 x, R3 y) => x.A == y.A && x.B == y.B;
    public static bool operator !=(R3 x, R3 y) => !(x == y);
    public override bool Equals(object? o) => o is R3 r && this == r;
    public override int GetHashCode() => HashCode.Combine(A, B);
    public override string ToString() => B.IsZero ? A.ToString() : A.IsZero ? $"({B}) sqrt3" : $"{A} + ({B}) sqrt3";
}
