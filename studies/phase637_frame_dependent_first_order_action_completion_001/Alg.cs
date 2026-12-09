using System.Numerics;
using Phase632;

namespace Phase637;

/// <summary>A Clifford monomial i^Ph e_B.</summary>
public readonly record struct Mono(int B, int Ph);

/// <summary>
/// Cl(p,q) (x) C with the Phase590-632 conventions (e_a^2 = +1 for a &lt; p, -1 otherwise; increasing-order blades;
/// f_J = phase(|J|) e_J the real basis of the H-anti-self-adjoint elements) plus a chosen (1,3) tangent subspace.
/// tr is normalised to tr(1) = 1.
/// </summary>
public sealed class Alg
{
    public readonly Geo G;
    public readonly int N, Dim, Full, TMask, NMask;
    public readonly int[] TAx, NAx, TBit;
    private readonly int[] _pref;
    public readonly string Name;

    public Alg(int p, int q, int[] tangentAxes)
    {
        G = new Geo(p, q); N = p + q; Dim = 1 << N; Full = Dim - 1; Name = $"Cl({p},{q})";
        TAx = tangentAxes; TBit = tangentAxes.Select(a => 1 << a).ToArray();
        TMask = TBit.Aggregate(0, (x, y) => x | y); NMask = Full & ~TMask;
        NAx = Enumerable.Range(0, N).Where(a => (TMask & (1 << a)) == 0).ToArray();
        if (TAx.Length != 4 || G.Sigma(TAx[0]) != 1 || TAx.Skip(1).Any(a => G.Sigma(a) != -1)) throw new InvalidOperationException("tangent axes must have signature (+,-,-,-)");
        _pref = new int[Dim];
        for (int a = 0; a < Dim; a++)
        {
            int t = 0, above = 0;
            for (int j = N - 1; j >= 0; j--) { if ((above & 1) != 0) t |= 1 << j; if ((a & (1 << j)) != 0) above++; }
            _pref[a] = t;
        }
    }

    public static int Deg(int m) => BitOperations.PopCount((uint)m);
    /// <summary>s with e_a e_b = s e_(a xor b).</summary>
    public int Sign(int a, int b) => ((BitOperations.PopCount((uint)(_pref[a] & b)) + BitOperations.PopCount((uint)(a & b & G.NegMask))) & 1) == 0 ? 1 : -1;
    public Mono Mul(Mono x, Mono y) => new(x.B ^ y.B, (x.Ph + y.Ph + (Sign(x.B, y.B) < 0 ? 2 : 0)) & 3);
    public Mono F(int blade) => new(blade, Geo.PhaseIsI(Deg(blade)) ? 1 : 0);
    public static Mono E(int blade) => new(blade, 0);
    public static bool Commute(int a, int b) => ((Deg(a) * Deg(b) - Deg(a & b)) & 1) == 0;
    public static Gi Unit(int ph) => (ph & 3) switch { 0 => new Gi(1, 0), 1 => new Gi(0, 1), 2 => new Gi(-1, 0), _ => new Gi(0, -1) };
    public int TCount(int blade) => Deg(blade & TMask);
    public int EtaT(int mu) => G.Sigma(TAx[mu]);

    public string AType(int blade)
    {
        if (Deg(blade) != 2) return "X";
        return TCount(blade) switch { 2 => "TT", 1 => "TN", _ => "NN" };
    }
    public string HType(int blade)
    {
        if (Deg(blade) == 1) return TCount(blade) == 1 ? "hT" : "hN";
        return NMask != 0 && (blade & NMask) == NMask && TCount(blade) == 1 ? "hD" : "hX";
    }

    /// <summary>Monomial equal to phase(f) * Gamma_N * gamma_mu: a real multiple (+-1) of f_(N u mu), uniform in mu.</summary>
    public Mono DualFrame(int mu)
    {
        int b = NMask | TBit[mu];
        return new Mono(b, (F(b).Ph + (Sign(NMask, TBit[mu]) < 0 ? 2 : 0)) & 3);
    }

    public int[] Blades(Func<int, bool> pred) => Enumerable.Range(0, Dim).Where(pred).ToArray();
}

/// <summary>Sparse element of Cl (x) C with Gaussian-integer coefficients in the e-basis.</summary>
public sealed class Cl
{
    public readonly Dictionary<int, Gi> C = new();
    public static Cl Zero() => new();
    public static Cl Of(Mono m, long scale = 1)
    {
        var r = new Cl();
        if (scale != 0) r.C[m.B] = Alg.Unit(m.Ph) * scale;
        return r;
    }
    public void AddTo(int blade, Gi v)
    {
        if (v.IsZero) return;
        if (C.TryGetValue(blade, out var cur)) { var s = cur + v; if (s.IsZero) C.Remove(blade); else C[blade] = s; }
        else C[blade] = v;
    }
    public Cl Add(Cl o, long scale = 1)
    {
        var r = new Cl();
        foreach (var kv in C) r.C[kv.Key] = kv.Value;
        foreach (var kv in o.C) r.AddTo(kv.Key, kv.Value * scale);
        return r;
    }
    public Cl Scale(Gi s)
    {
        var r = new Cl();
        if (s.IsZero) return r;
        foreach (var kv in C) r.C[kv.Key] = kv.Value * s;
        return r;
    }
    public Cl Mul(Alg alg, Cl o)
    {
        var r = new Cl();
        foreach (var a in C)
            foreach (var b in o.C)
                r.AddTo(a.Key ^ b.Key, a.Value * b.Value * alg.Sign(a.Key, b.Key));
        return r;
    }
    public Cl MulBlade(Alg alg, int blade, bool bladeOnLeft)
    {
        if (blade == 0) return this;
        var r = new Cl();
        foreach (var a in C) r.C[a.Key ^ blade] = a.Value * (bladeOnLeft ? alg.Sign(blade, a.Key) : alg.Sign(a.Key, blade));
        return r;
    }
    public Cl Comm(Alg alg, Cl o) => Mul(alg, o).Add(o.Mul(alg, this), -1);
    public bool IsZero => C.Count == 0;
    /// <summary>Re( coef * tr(f_K * this) ).</summary>
    public long ReTraceWithF(Alg alg, int k)
    {
        if (!C.TryGetValue(k, out var x)) return 0;
        var v = Alg.Unit(alg.F(k).Ph) * x * alg.Sign(k, k);
        return v.Re;
    }
}

/// <summary>Exact rational number.</summary>
public readonly struct Frac : IEquatable<Frac>
{
    public readonly BigInteger Num, Den;
    public Frac(BigInteger n, BigInteger d)
    {
        if (d.IsZero) throw new DivideByZeroException();
        if (d.Sign < 0) { n = -n; d = -d; }
        var g = BigInteger.GreatestCommonDivisor(n, d);
        if (!g.IsOne && !g.IsZero) { n /= g; d /= g; }
        Num = n; Den = n.IsZero ? BigInteger.One : d;
    }
    public static implicit operator Frac(long v) => new(v, 1);
    public bool IsZero => Num.IsZero;
    public static Frac operator +(Frac a, Frac b) => new(a.Num * b.Den + b.Num * a.Den, a.Den * b.Den);
    public static Frac operator -(Frac a, Frac b) => new(a.Num * b.Den - b.Num * a.Den, a.Den * b.Den);
    public static Frac operator -(Frac a) => new(-a.Num, a.Den);
    public static Frac operator *(Frac a, Frac b) => new(a.Num * b.Num, a.Den * b.Den);
    public static Frac operator /(Frac a, Frac b) => new(a.Num * b.Den, a.Den * b.Num);
    public bool Equals(Frac o) => Num == o.Num && Den == o.Den;
    public override bool Equals(object? o) => o is Frac f && Equals(f);
    public override int GetHashCode() => HashCode.Combine(Num, Den);
    public static bool operator ==(Frac a, Frac b) => a.Equals(b);
    public static bool operator !=(Frac a, Frac b) => !a.Equals(b);
    public override string ToString() => Den.IsOne ? Num.ToString() : $"{Num}/{Den}";

    /// <summary>Solve A X = B for a square invertible A (Gauss-Jordan). Returns null if A is singular.</summary>
    public static Frac[,]? Solve(Frac[,] a, Frac[,] b)
    {
        int n = a.GetLength(0), m = b.GetLength(1);
        a = (Frac[,])a.Clone(); b = (Frac[,])b.Clone();
        for (int c = 0; c < n; c++)
        {
            int piv = -1;
            for (int r = c; r < n; r++) if (!a[r, c].IsZero) { piv = r; break; }
            if (piv < 0) return null;
            if (piv != c)
            {
                for (int k = 0; k < n; k++) (a[piv, k], a[c, k]) = (a[c, k], a[piv, k]);
                for (int k = 0; k < m; k++) (b[piv, k], b[c, k]) = (b[c, k], b[piv, k]);
            }
            var inv = (Frac)1 / a[c, c];
            for (int k = 0; k < n; k++) a[c, k] *= inv;
            for (int k = 0; k < m; k++) b[c, k] *= inv;
            for (int r = 0; r < n; r++)
            {
                if (r == c || a[r, c].IsZero) continue;
                var f = a[r, c];
                for (int k = 0; k < n; k++) if (!a[c, k].IsZero) a[r, k] -= f * a[c, k];
                for (int k = 0; k < m; k++) if (!b[c, k].IsZero) b[r, k] -= f * b[c, k];
            }
        }
        return b;
    }

    public static Frac Det(Frac[,] a)
    {
        int n = a.GetLength(0);
        a = (Frac[,])a.Clone();
        Frac det = 1;
        for (int c = 0; c < n; c++)
        {
            int piv = -1;
            for (int r = c; r < n; r++) if (!a[r, c].IsZero) { piv = r; break; }
            if (piv < 0) return 0;
            if (piv != c) { for (int k = 0; k < n; k++) (a[piv, k], a[c, k]) = (a[c, k], a[piv, k]); det = -det; }
            det *= a[c, c];
            for (int r = c + 1; r < n; r++)
            {
                if (a[r, c].IsZero) continue;
                var f = a[r, c] / a[c, c];
                for (int k = c; k < n; k++) a[r, k] -= f * a[c, k];
            }
        }
        return det;
    }
}
