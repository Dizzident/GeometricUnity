using System.Numerics;
using System.Text;
using P662;

namespace P664;

/// <summary>Multivariate polynomial with Gaussian-rational coefficients (variables are real symbols). Immutable.</summary>
public sealed class Poly
{
    public static readonly List<string> Names = new();
    public static int Var(string name)
    {
        lock (Names)
        {
            int i = Names.IndexOf(name);
            if (i >= 0) return i;
            if (Names.Count >= 16) throw new InvalidOperationException("too many variables");
            Names.Add(name);
            return Names.Count - 1;
        }
    }

    private readonly Dictionary<UInt128, GQ> _t;
    private Poly(Dictionary<UInt128, GQ> t) { _t = t; }
    public static readonly Poly Zero = new(new Dictionary<UInt128, GQ>());
    public static readonly Poly One = C(GQ.One);
    public static Poly C(GQ c) => c.IsZero ? Zero : new Poly(new Dictionary<UInt128, GQ> { [UInt128.Zero] = c });
    public static Poly X(int v, int pow = 1) => new(new Dictionary<UInt128, GQ> { [(UInt128)(uint)pow << (8 * v)] = GQ.One });
    public static implicit operator Poly(int v) => C(v);
    public static implicit operator Poly(Q v) => C(v);
    public static implicit operator Poly(GQ v) => C(v);
    public bool IsZero => _t.Count == 0;
    public int TermCount => _t.Count;
    public IEnumerable<KeyValuePair<UInt128, GQ>> Terms => _t;

    public static Poly operator +(Poly a, Poly b)
    {
        if (a.IsZero) return b;
        if (b.IsZero) return a;
        var d = new Dictionary<UInt128, GQ>(a._t);
        foreach (var (k, v) in b._t)
        {
            if (d.TryGetValue(k, out var o))
            {
                var s = o + v;
                if (s.IsZero) d.Remove(k); else d[k] = s;
            }
            else d[k] = v;
        }
        return new Poly(d);
    }
    public static Poly operator -(Poly a) => a.Scale(-GQ.One);
    public static Poly operator -(Poly a, Poly b) => a + (-b);
    public Poly Scale(GQ s)
    {
        if (s.IsZero || IsZero) return Zero;
        var d = new Dictionary<UInt128, GQ>(_t.Count);
        foreach (var (k, v) in _t) d[k] = v * s;
        return new Poly(d);
    }
    public static Poly operator *(Poly a, Poly b)
    {
        if (a.IsZero || b.IsZero) return Zero;
        var d = new Dictionary<UInt128, GQ>();
        foreach (var (ka, va) in a._t)
            foreach (var (kb, vb) in b._t)
            {
                var k = ka + kb;
                var p = va * vb;
                if (d.TryGetValue(k, out var o)) d[k] = o + p; else d[k] = p;
            }
        foreach (var k in d.Where(kv => kv.Value.IsZero).Select(kv => kv.Key).ToList()) d.Remove(k);
        return new Poly(d);
    }
    public Poly Pow(int n) { var r = One; for (int i = 0; i < n; i++) r *= this; return r; }
    public Poly Conj()
    {
        var d = new Dictionary<UInt128, GQ>(_t.Count);
        foreach (var (k, v) in _t) d[k] = v.Conj;
        return new Poly(d);
    }
    public static int Exp(UInt128 key, int v) => (int)((key >> (8 * v)) & 0xFF);
    public int Deg(int v) => IsZero ? -1 : _t.Keys.Max(k => Exp(k, v));
    public bool IsConst => _t.Count == 0 || (_t.Count == 1 && _t.ContainsKey(UInt128.Zero));
    public GQ ConstValue => _t.TryGetValue(UInt128.Zero, out var c) ? c : GQ.Zero;
    public bool IsRealCoeff => _t.Values.All(v => v.IsReal);

    /// <summary>Substitute a number for one variable.</summary>
    public Poly Subs(int v, GQ val)
    {
        if (IsZero) return this;
        var d = new Dictionary<UInt128, GQ>();
        UInt128 mask = (UInt128)0xFF << (8 * v);
        var pows = new List<GQ> { GQ.One };
        foreach (var (k, c) in _t)
        {
            int e = Exp(k, v);
            while (pows.Count <= e) pows.Add(pows[^1] * val);
            var nk = k & ~mask;
            var p = c * pows[e];
            if (d.TryGetValue(nk, out var o)) d[nk] = o + p; else d[nk] = p;
        }
        foreach (var k in d.Where(kv => kv.Value.IsZero).Select(kv => kv.Key).ToList()) d.Remove(k);
        return new Poly(d);
    }

    /// <summary>Coefficient polynomials (ascending powers) with respect to one variable.</summary>
    public Poly[] CoeffsIn(int v)
    {
        int deg = System.Math.Max(Deg(v), 0);
        var ds = Enumerable.Range(0, deg + 1).Select(_ => new Dictionary<UInt128, GQ>()).ToArray();
        UInt128 mask = (UInt128)0xFF << (8 * v);
        foreach (var (k, c) in _t) ds[Exp(k, v)][k & ~mask] = c;
        return ds.Select(d => new Poly(d)).ToArray();
    }

    public GQ CoeffOf(UInt128 key) => _t.TryGetValue(key, out var c) ? c : GQ.Zero;
    public UInt128 MaxKey => _t.Keys.Max();
    /// <summary>Substitute a polynomial for one variable.</summary>
    public Poly Compose(int v, Poly p)
    {
        var cs = CoeffsIn(v);
        var r = Zero;
        for (int i = cs.Length - 1; i >= 0; i--) r = r * p + cs[i];
        return r;
    }
    public Poly Deriv(int v)
    {
        var d = new Dictionary<UInt128, GQ>();
        foreach (var (k, c) in _t)
        {
            int e = Exp(k, v);
            if (e == 0) continue;
            d[k - ((UInt128)1 << (8 * v))] = c * (GQ)e;
        }
        return new Poly(d);
    }
    /// <summary>Univariate real coefficient array (ascending) in the variable v; all other variables must be absent.</summary>
    public Q[] ToUni(int v)
    {
        var cs = CoeffsIn(v);
        var r = new Q[cs.Length];
        for (int i = 0; i < cs.Length; i++)
        {
            if (!cs[i].IsConst || !cs[i].ConstValue.IsReal) throw new InvalidOperationException("not a real univariate polynomial");
            r[i] = cs[i].ConstValue.Re;
        }
        return UP.Trim(r);
    }

    public bool Same(Poly o)
    {
        if (_t.Count != o._t.Count) return false;
        foreach (var (k, v) in _t) if (!o._t.TryGetValue(k, out var w) || w != v) return false;
        return true;
    }

    public override string ToString()
    {
        if (IsZero) return "0";
        var sb = new StringBuilder();
        foreach (var (k, c) in _t.OrderByDescending(kv => kv.Key))
        {
            var mono = new StringBuilder();
            for (int v = 0; v < Names.Count; v++)
            {
                int e = Exp(k, v);
                if (e == 0) continue;
                if (mono.Length > 0) mono.Append('*');
                mono.Append(Names[v]);
                if (e > 1) mono.Append('^').Append(e);
            }
            string cs = c.ToString();
            if (sb.Length > 0) sb.Append(" + ");
            if (mono.Length == 0) sb.Append(cs);
            else if (c == GQ.One) sb.Append(mono);
            else sb.Append(cs).Append('*').Append(mono);
        }
        return sb.ToString();
    }
}

/// <summary>Matrices of polynomials.</summary>
public static class PM
{
    public static Poly[,] Zero(int r, int c)
    {
        var m = new Poly[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = Poly.Zero;
        return m;
    }
    public static Poly[,] From(GQ[,] a)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new Poly[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = a[i, j];
        return m;
    }
    public static Poly[,] Mul(Poly[,] a, Poly[,] b)
    {
        int r = a.GetLength(0), n = a.GetLength(1), c = b.GetLength(1);
        if (b.GetLength(0) != n) throw new ArgumentException("shape");
        var m = Zero(r, c);
        for (int i = 0; i < r; i++)
            for (int k = 0; k < n; k++)
            {
                var x = a[i, k];
                if (x.IsZero) continue;
                for (int j = 0; j < c; j++) if (!b[k, j].IsZero) m[i, j] += x * b[k, j];
            }
        return m;
    }
    public static Poly[,] Add(Poly[,] a, Poly[,] b)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new Poly[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = a[i, j] + b[i, j];
        return m;
    }
    public static Poly[,] Scale(Poly[,] a, Poly s)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new Poly[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = a[i, j].IsZero ? Poly.Zero : a[i, j] * s;
        return m;
    }
    public static Poly[,] Sub(Poly[,] a, Poly[,] b) => Add(a, Scale(b, -1));
    public static Poly[,] Dagger(Poly[,] a)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new Poly[c, r];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[j, i] = a[i, j].Conj();
        return m;
    }
    public static bool IsZero(Poly[,] a)
    {
        foreach (var x in a) if (!x.IsZero) return false;
        return true;
    }
    public static bool Same(Poly[,] a, Poly[,] b) => IsZero(Sub(a, b));
    public static Poly[,] Map(Poly[,] a, Func<Poly, Poly> f)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new Poly[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = f(a[i, j]);
        return m;
    }

    /// <summary>Exact determinant by Laplace expansion over column subsets (no division).</summary>
    public static Poly Det(Poly[,] m)
    {
        int n = m.GetLength(0);
        if (n == 0) return Poly.One;
        var prev = new Dictionary<int, Poly> { [0] = Poly.One };
        for (int row = 0; row < n; row++)
        {
            var cur = new Dictionary<int, Poly>();
            foreach (var (mask, d) in prev)
            {
                if (d.IsZero) continue;
                for (int j = 0; j < n; j++)
                {
                    if ((mask & (1 << j)) != 0 || m[row, j].IsZero) continue;
                    // column j is inserted into the sorted set; sign = (-1)^(number of chosen columns larger than j)
                    int larger = BitOperations.PopCount((uint)(mask >> (j + 1)));
                    var term = m[row, j] * d;
                    if ((larger & 1) == 1) term = -term;
                    int nm = mask | (1 << j);
                    cur[nm] = cur.TryGetValue(nm, out var o) ? o + term : term;
                }
            }
            prev = cur;
        }
        return prev.TryGetValue((1 << n) - 1, out var res) ? res : Poly.Zero;
    }

    public static GQ[,] ToGQ(Poly[,] a)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new GQ[r, c];
        for (int i = 0; i < r; i++)
            for (int j = 0; j < c; j++)
            {
                if (!a[i, j].IsConst) throw new InvalidOperationException("not constant");
                m[i, j] = a[i, j].ConstValue;
            }
        return m;
    }
}

/// <summary>Univariate polynomials over Q (ascending coefficient arrays, trimmed) with exact real-root counting.</summary>
public static class UP
{
    public static Q[] Trim(Q[] a)
    {
        int d = a.Length - 1;
        while (d >= 0 && a[d].IsZero) d--;
        return d == a.Length - 1 ? a : a[..(d + 1)];
    }
    public static int Deg(Q[] a) => Trim(a).Length - 1;
    public static Q[] Add(Q[] a, Q[] b)
    {
        var r = new Q[System.Math.Max(a.Length, b.Length)];
        for (int i = 0; i < r.Length; i++) r[i] = (i < a.Length ? a[i] : Q.Zero) + (i < b.Length ? b[i] : Q.Zero);
        return Trim(r);
    }
    public static Q[] Scale(Q[] a, Q s) => Trim(a.Select(x => x * s).ToArray());
    public static Q[] Sub(Q[] a, Q[] b) => Add(a, Scale(b, -Q.One));
    public static Q[] Mul(Q[] a, Q[] b)
    {
        a = Trim(a); b = Trim(b);
        if (a.Length == 0 || b.Length == 0) return Array.Empty<Q>();
        var r = new Q[a.Length + b.Length - 1];
        for (int i = 0; i < r.Length; i++) r[i] = Q.Zero;
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i].IsZero) continue;
            for (int j = 0; j < b.Length; j++) r[i + j] += a[i] * b[j];
        }
        return Trim(r);
    }
    public static Q[] Pow(Q[] a, int n) { Q[] r = { Q.One }; for (int i = 0; i < n; i++) r = Mul(r, a); return r; }
    public static (Q[] Quo, Q[] Rem) DivRem(Q[] a, Q[] b)
    {
        a = Trim(a); b = Trim(b);
        if (b.Length == 0) throw new DivideByZeroException();
        if (a.Length < b.Length) return (Array.Empty<Q>(), a);
        var rem = (Q[])a.Clone();
        var quo = new Q[a.Length - b.Length + 1];
        var lb = b[^1];
        for (int i = quo.Length - 1; i >= 0; i--)
        {
            var c = rem[i + b.Length - 1] / lb;
            quo[i] = c;
            if (c.IsZero) continue;
            for (int j = 0; j < b.Length; j++) rem[i + j] -= c * b[j];
        }
        return (Trim(quo), Trim(rem));
    }
    public static Q[] Monic(Q[] a) { a = Trim(a); return a.Length == 0 ? a : Scale(a, Q.One / a[^1]); }
    public static Q[] Gcd(Q[] a, Q[] b)
    {
        a = Trim(a); b = Trim(b);
        while (b.Length > 0) { var r = DivRem(a, b).Rem; a = b; b = Monic(r); }
        return Monic(a);
    }
    public static Q[] Deriv(Q[] a)
    {
        a = Trim(a);
        if (a.Length <= 1) return Array.Empty<Q>();
        var r = new Q[a.Length - 1];
        for (int i = 1; i < a.Length; i++) r[i - 1] = a[i] * i;
        return Trim(r);
    }
    public static Q Eval(Q[] a, Q x)
    {
        Q s = Q.Zero;
        for (int i = a.Length - 1; i >= 0; i--) s = s * x + a[i];
        return s;
    }
    /// <summary>Multiplicity of the root x.</summary>
    public static int Mult(Q[] a, Q x)
    {
        a = Trim(a);
        int m = 0;
        Q[] lin = { -x, Q.One };
        while (a.Length > 1 && Eval(a, x).IsZero) { a = DivRem(a, lin).Quo; m++; }
        return m;
    }
    /// <summary>Signed remainder sequence p0, p1, p2 = -rem(p0,p1), ... (each rescaled by a positive number).</summary>
    public static List<Q[]> SignedRemainders(Q[] p0, Q[] p1)
    {
        var seq = new List<Q[]> { Trim(p0) };
        var cur = Trim(p1);
        while (cur.Length > 0)
        {
            var lead = cur[^1];
            cur = Scale(cur, Q.One / (lead.Sign > 0 ? lead : -lead));
            seq.Add(cur);
            var r = DivRem(seq[^2], cur).Rem;
            cur = Scale(r, -Q.One);
        }
        return seq;
    }
    private static int Var(IEnumerable<int> signs)
    {
        int v = 0, last = 0;
        foreach (var s in signs)
        {
            if (s == 0) continue;
            if (last != 0 && s != last) v++;
            last = s;
        }
        return v;
    }
    public static int VarAt(List<Q[]> seq, Q x) => Var(seq.Select(p => Eval(p, x).Sign));
    public static int VarAtInf(List<Q[]> seq, bool plus) => Var(seq.Select(p => p.Length == 0 ? 0 : (plus || (p.Length - 1) % 2 == 0 ? p[^1].Sign : -p[^1].Sign)));
    /// <summary>Number of distinct real roots.</summary>
    public static int RealRoots(Q[] f)
    {
        f = Trim(f);
        if (f.Length <= 1) return 0;
        var seq = SignedRemainders(f, Deriv(f));
        return VarAtInf(seq, false) - VarAtInf(seq, true);
    }
    /// <summary>Number of distinct real roots in the open interval (a,b); a and b must not be roots.</summary>
    public static int RealRootsIn(Q[] f, Q a, Q b)
    {
        f = Trim(f);
        if (f.Length <= 1) return 0;
        if (Eval(f, a).IsZero || Eval(f, b).IsZero) throw new InvalidOperationException("endpoint is a root");
        var seq = SignedRemainders(f, Deriv(f));
        return VarAt(seq, a) - VarAt(seq, b);
    }
    /// <summary>Tarski query: sum over the distinct real roots of f of sign(s(root)).</summary>
    public static int Tarski(Q[] f, Q[] s)
    {
        f = Trim(f);
        if (f.Length <= 1) return 0;
        var p1 = DivRem(Mul(Deriv(f), s), f).Rem;
        var seq = SignedRemainders(f, p1);
        return VarAtInf(seq, false) - VarAtInf(seq, true);
    }
    /// <summary>Squarefree decomposition f = c * prod f_i^i (monic f_i, pairwise coprime).</summary>
    public static List<(Q[] F, int M)> Yun(Q[] f)
    {
        var res = new List<(Q[], int)>();
        f = Monic(f);
        if (f.Length <= 1) return res;
        var df = Deriv(f);
        var a = Gcd(f, df);
        var b = DivRem(f, a).Quo;
        var c = DivRem(df, a).Quo;
        var d = Sub(c, Deriv(b));
        int i = 1;
        while (b.Length > 1)
        {
            a = d.Length == 0 ? Monic(b) : Gcd(b, d);
            if (a.Length > 1) res.Add((a, i));
            b = DivRem(b, a).Quo;
            if (b.Length <= 1) break;
            c = DivRem(d, a).Quo;
            d = Sub(c, Deriv(b));
            i++;
        }
        return res;
    }
    public static string Str(Q[] a, string v = "E")
    {
        a = Trim(a);
        if (a.Length == 0) return "0";
        var parts = new List<string>();
        for (int i = a.Length - 1; i >= 0; i--)
        {
            if (a[i].IsZero) continue;
            parts.Add(i == 0 ? a[i].ToString() : $"({a[i]})*{v}" + (i > 1 ? $"^{i}" : ""));
        }
        return string.Join(" + ", parts);
    }
}
