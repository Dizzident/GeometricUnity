using System.Numerics;
using P665;

namespace P666;

/// <summary>Univariate polynomials over Q (coefficients ascending), with exact real-root counting.</summary>
public sealed class UPoly
{
    public readonly Q[] C;
    public UPoly(IEnumerable<Q> c) { var l = c.ToList(); while (l.Count > 0 && l[^1].IsZero) l.RemoveAt(l.Count - 1); C = l.ToArray(); }
    public static UPoly Const(Q c) => new(new[] { c });
    public static readonly UPoly X = new(new Q[] { 0, 1 });
    public static UPoly Linear(Q a0, Q a1) => new(new[] { a0, a1 });
    public int Deg => C.Length - 1;
    public bool IsZero => C.Length == 0;
    public Q Lead => C[^1];
    public static UPoly operator +(UPoly a, UPoly b) { var r = new Q[Math.Max(a.C.Length, b.C.Length)]; for (int i = 0; i < r.Length; i++) r[i] = (i < a.C.Length ? a.C[i] : Q.Zero) + (i < b.C.Length ? b.C[i] : Q.Zero); return new(r); }
    public static UPoly operator -(UPoly a) => new(a.C.Select(x => -x));
    public static UPoly operator -(UPoly a, UPoly b) => a + (-b);
    public static UPoly operator *(UPoly a, UPoly b)
    {
        if (a.IsZero || b.IsZero) return new(Array.Empty<Q>());
        var r = new Q[a.C.Length + b.C.Length - 1];
        for (int i = 0; i < a.C.Length; i++) { if (a.C[i].IsZero) continue; for (int j = 0; j < b.C.Length; j++) r[i + j] += a.C[i] * b.C[j]; }
        return new(r);
    }
    public static UPoly operator *(Q c, UPoly a) => new(a.C.Select(x => c * x));
    public Q Eval(Q x) { Q s = Q.Zero; for (int i = C.Length - 1; i >= 0; i--) s = s * x + C[i]; return s; }
    public UPoly Deriv() => new(C.Skip(1).Select((c, i) => c * (Q)(i + 1)));
    public bool Same(UPoly o) => (this - o).IsZero;
    public static (UPoly Quo, UPoly Rem) DivRem(UPoly a, UPoly b)
    {
        if (b.IsZero) throw new DivideByZeroException();
        var r = (Q[])a.C.Clone(); int db = b.Deg; var q = new Q[Math.Max(0, a.Deg - db + 1)];
        for (int d = a.Deg; d >= db; d--)
        {
            var f = r[d] / b.Lead; if (f.IsZero) continue;
            q[d - db] = f;
            for (int j = 0; j <= db; j++) r[d - db + j] -= f * b.C[j];
        }
        return (new(q), new(r));
    }
    public UPoly Monic() => IsZero ? this : (Q.One / Lead) * this;
    public static UPoly Gcd(UPoly a, UPoly b)
    {
        a = a.Primitive(); b = b.Primitive();
        while (!b.IsZero) { var r = DivRem(a, b).Rem.Primitive(); a = b; b = r; }
        return a.Monic();
    }
    /// <summary>Positive rational multiple with coprime integer coefficients.</summary>
    public UPoly Primitive()
    {
        if (IsZero) return this;
        BigInteger den = BigInteger.One; foreach (var q in C) den = den * q.D / BigInteger.GreatestCommonDivisor(den, q.D);
        BigInteger g = BigInteger.Zero; var v = C.Select(q => q.N * (den / q.D)).ToArray();
        foreach (var x in v) g = BigInteger.GreatestCommonDivisor(g, x);
        return new(v.Select(x => new Q(x / g, 1)));
    }
    public BigInteger[] IntCoeffs() => Primitive().C.Select(q => q.N).ToArray();

    /// <summary>Squarefree decomposition (Yun): this = const * prod_i F_i^i, F_i squarefree and pairwise coprime.</summary>
    public List<UPoly> SquareFree()
    {
        var res = new List<UPoly>(); var f = Monic();
        if (f.Deg <= 0) return res;
        var df = f.Deriv(); var g = Gcd(f, df);
        var w = DivRem(f, g).Quo; var y = DivRem(df, g).Quo;
        while (true)
        {
            var z = y - w.Deriv();
            if (w.Deg <= 0) break;
            var fi = Gcd(w, z); res.Add(fi);
            w = DivRem(w, fi).Quo; y = DivRem(z, fi).Quo;
            if (res.Count > f.Deg + 1) throw new InvalidOperationException("squarefree loop");
        }
        return res;
    }

    // ---------------- Sturm chains over the integers (subresultant sizes, signs tracked)
    public sealed class Sturm
    {
        readonly List<BigInteger[]> _seq = new();
        public Sturm(UPoly p)
        {
            var a = p.IntCoeffs(); var b = p.Deriv().IsZero ? Array.Empty<BigInteger>() : Mul(p.Deriv().Primitive().C.Select(q => q.N).ToArray(), BigInteger.One);
            _seq.Add(a); if (b.Length == 0) return; _seq.Add(b);
            BigInteger g = BigInteger.One, h = BigInteger.One;
            while (true)
            {
                int da = a.Length - 1, db = b.Length - 1, delta = da - db;
                var lb = b[^1];
                var r = PRem(a, b);
                if (r.Length == 0) break;
                var div = g * BigInteger.Pow(h, delta);
                int sgn = (delta + 1) % 2 == 1 && lb.Sign < 0 ? 1 : -1; // next = -rem(a,b) up to a positive factor
                var c = new BigInteger[r.Length];
                for (int i = 0; i < r.Length; i++)
                {
                    var q = BigInteger.DivRem(r[i], div, out var rem);
                    if (!rem.IsZero) throw new InvalidOperationException("subresultant division not exact");
                    c[i] = sgn * q;
                }
                a = b; b = c; _seq.Add(c);
                g = BigInteger.Abs(a[^1]);
                h = delta == 0 ? h : delta == 1 ? g : BigInteger.Pow(g, delta) / BigInteger.Pow(h, delta - 1);
            }
        }
        static BigInteger[] Mul(BigInteger[] a, BigInteger c) => a.Select(x => x * c).ToArray();
        static BigInteger[] PRem(BigInteger[] a, BigInteger[] b)
        {
            var r = (BigInteger[])a.Clone(); int db = b.Length - 1; var lb = b[^1];
            for (int d = a.Length - 1; d >= db; d--)
            {
                var f = r[d];
                for (int i = 0; i < d; i++) r[i] *= lb;
                if (!f.IsZero) for (int j = 0; j < db; j++) r[d - db + j] -= f * b[j];
                r[d] = BigInteger.Zero;
            }
            int n = db; while (n > 0 && r[n - 1].IsZero) n--;
            return r.Take(n).ToArray();
        }
        static int SignAt(BigInteger[] p, Q x)
        {
            BigInteger s = BigInteger.Zero, num = x.N, den = x.D; int n = p.Length - 1;
            // sum p_i num^i den^(n-i), den > 0
            BigInteger dp = BigInteger.One; var acc = BigInteger.Zero;
            for (int i = n; i >= 0; i--) { acc = acc * num + p[i] * dp; dp *= den; }
            s = acc; return s.Sign;
        }
        int Var(Func<BigInteger[], int> sg) { int v = 0, last = 0; foreach (var p in _seq) { int s = sg(p); if (s == 0) continue; if (last != 0 && s != last) v++; last = s; } return v; }
        public int VarAt(Q x) => Var(p => SignAt(p, x));
        public int VarPlusInf() => Var(p => p[^1].Sign);
        public int VarMinusInf() => Var(p => p[^1].Sign * ((p.Length - 1) % 2 == 0 ? 1 : -1));
        /// <summary>Number of distinct real roots in (a, b]; endpoints must not be roots.</summary>
        public int Count(Q a, Q b) => VarAt(a) - VarAt(b);
        public int CountAbove(Q a) => VarAt(a) - VarPlusInf();
        public int CountBelow(Q b) => VarMinusInf() - VarAt(b);
    }

    /// <summary>Roots counted with multiplicity: (negative real, positive real, zero, non-real).</summary>
    public (int Neg, int Pos, int Zero, int NonReal, int MaxMult) RootCounts()
    {
        int z = 0; while (z < C.Length && C[z].IsZero) z++;
        var p = new UPoly(C.Skip(z));
        int neg = 0, pos = 0, maxm = z > 0 ? z : 1; var sf = p.SquareFree();
        for (int i = 0; i < sf.Count; i++)
        {
            if (sf[i].Deg <= 0) continue;
            var st = new Sturm(sf[i]);
            neg += (i + 1) * st.CountBelow(Q.Zero); pos += (i + 1) * st.CountAbove(Q.Zero); maxm = Math.Max(maxm, i + 1);
        }
        return (neg, pos, z, Deg - neg - pos - z, maxm);
    }

    public static UPoly Interpolate(IReadOnlyList<Q> xs, IReadOnlyList<Q> ys)
    {
        int m = xs.Count; var c = ys.ToArray();
        for (int j = 1; j < m; j++) for (int i = m - 1; i >= j; i--) c[i] = (c[i] - c[i - 1]) / (xs[i] - xs[i - j]);
        var poly = new UPoly(Array.Empty<Q>());
        for (int i = m - 1; i >= 0; i--) poly = poly * Linear(-xs[i], 1) + Const(c[i]);
        return poly;
    }
    public string Str(string v = "c")
    {
        if (IsZero) return "0";
        var parts = new List<string>();
        for (int i = Deg; i >= 0; i--) if (!C[i].IsZero) parts.Add(i == 0 ? $"({C[i]})" : i == 1 ? $"({C[i]})*{v}" : $"({C[i]})*{v}^{i}");
        return string.Join(" + ", parts);
    }
}
