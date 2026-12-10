namespace P665;

/// <summary>Multivariate polynomial over the rationals, at most 8 variables, exponents below 256 (packed key).
/// Variable 0 occupies the highest byte, so comparing keys is a lexicographic monomial order.</summary>
public sealed class Poly
{
    public readonly Dictionary<ulong, Q> T = new();
    public static int Shift(int v) => 8 * (7 - v);
    public static Poly Const(Q c) { var p = new Poly(); if (!c.IsZero) p.T[0] = c; return p; }
    public static Poly Var(int v) { var p = new Poly(); p.T[1UL << Shift(v)] = Q.One; return p; }
    public bool IsZero => T.Count == 0;
    private void AddTerm(ulong k, Q c)
    {
        if (c.IsZero) return;
        if (T.TryGetValue(k, out var u)) { var s = u + c; if (s.IsZero) T.Remove(k); else T[k] = s; }
        else T[k] = c;
    }
    public static Poly operator +(Poly a, Poly b) { var p = new Poly(); foreach (var (k, v) in a.T) p.T[k] = v; foreach (var (k, v) in b.T) p.AddTerm(k, v); return p; }
    public static Poly operator -(Poly a) { var p = new Poly(); foreach (var (k, v) in a.T) p.T[k] = -v; return p; }
    public static Poly operator -(Poly a, Poly b) => a + (-b);
    public static Poly operator *(Poly a, Poly b)
    {
        var p = new Poly();
        foreach (var (k1, v1) in a.T) foreach (var (k2, v2) in b.T) p.AddTerm(k1 + k2, v1 * v2);
        return p;
    }
    public static Poly operator *(Q c, Poly a) { var p = new Poly(); if (c.IsZero) return p; foreach (var (k, v) in a.T) p.T[k] = c * v; return p; }
    public static int Exp(ulong k, int v) => (int)((k >> Shift(v)) & 0xFF);
    public Poly Deriv(int v)
    {
        var p = new Poly();
        foreach (var (k, c) in T) { int e = Exp(k, v); if (e > 0) p.AddTerm(k - (1UL << Shift(v)), c * e); }
        return p;
    }
    public Poly Subs(int v, Q val)
    {
        var p = new Poly();
        foreach (var (k, c) in T) { int e = Exp(k, v); p.AddTerm(k - ((ulong)e << Shift(v)), c * val.Pow(e)); }
        return p;
    }
    public Poly Pow(int e) { var r = Const(Q.One); for (int i = 0; i < e; i++) r *= this; return r; }
    public Q Eval(Q[] vals)
    {
        var s = Q.Zero;
        foreach (var (k, c) in T) { var t = c; for (int v = 0; v < vals.Length; v++) { int e = Exp(k, v); if (e > 0) t *= vals[v].Pow(e); } s += t; }
        return s;
    }
    /// <summary>Exact quotient this / d, or null when d does not divide.</summary>
    public Poly? DivExact(Poly d)
    {
        var rem = new Poly(); foreach (var (k, v) in T) rem.T[k] = v;
        var quo = new Poly();
        ulong dk = d.T.Keys.Max(); var dc = d.T[dk];
        int guard = 0;
        while (!rem.IsZero)
        {
            if (++guard > 100000) return null;
            ulong rk = rem.T.Keys.Max();
            for (int v = 0; v < 8; v++) if (Exp(rk, v) < Exp(dk, v)) return null;
            ulong qk = rk - dk; var qc = rem.T[rk] / dc;
            quo.AddTerm(qk, qc);
            foreach (var (k, v) in d.T) rem.AddTerm(k + qk, -(qc * v));
        }
        return quo;
    }
    public string Str(string[] names)
    {
        if (IsZero) return "0";
        var parts = new List<string>();
        foreach (var (k, c) in T.OrderByDescending(x => x.Key))
        {
            var mono = new List<string>();
            for (int v = 0; v < names.Length; v++) { int e = Exp(k, v); if (e == 1) mono.Add(names[v]); else if (e > 1) mono.Add($"{names[v]}^{e}"); }
            string m = string.Join("*", mono);
            string cs = c == Q.One && m.Length > 0 ? "" : c == -Q.One && m.Length > 0 ? "-" : c.ToString() + (m.Length > 0 ? "*" : "");
            parts.Add(cs + m);
        }
        return string.Join(" + ", parts).Replace("+ -", "- ");
    }
}

/// <summary>Rational function num / (det^kd * s^ks) with det = a c - b^2 (n = 2 coordinates x1,x2,a,b,c; s; lambda).</summary>
public sealed class Rat
{
    public const int X1 = 0, X2 = 1, A = 2, B = 3, C = 4, S = 5, LAM = 6;
    public static readonly string[] Names = { "x1", "x2", "a", "b", "c", "s", "lam" };
    public static readonly Poly Det = Poly.Var(A) * Poly.Var(C) - Poly.Var(B) * Poly.Var(B);
    public static readonly Poly SVar = Poly.Var(S);
    public readonly Poly Num; public readonly int Kd, Ks;
    public Rat(Poly num, int kd = 0, int ks = 0) { Num = num; Kd = kd; Ks = ks; }
    public static Rat Const(Q c) => new(Poly.Const(c));
    public static Rat V(int v) => new(Poly.Var(v));
    public static readonly Rat Zero = Const(Q.Zero);
    public static readonly Rat One = Const(Q.One);
    public bool IsZero => Num.IsZero;
    private Poly Lift(int kd, int ks) => Num * Det.Pow(kd - Kd) * SVar.Pow(ks - Ks);
    public static Rat operator +(Rat a, Rat b)
    {
        if (a.IsZero) return b; if (b.IsZero) return a;
        int kd = System.Math.Max(a.Kd, b.Kd), ks = System.Math.Max(a.Ks, b.Ks);
        return new Rat(a.Lift(kd, ks) + b.Lift(kd, ks), kd, ks);
    }
    public static Rat operator -(Rat a) => new(-a.Num, a.Kd, a.Ks);
    public static Rat operator -(Rat a, Rat b) => a + (-b);
    public static Rat operator *(Rat a, Rat b) => a.IsZero || b.IsZero ? Zero : new Rat(a.Num * b.Num, a.Kd + b.Kd, a.Ks + b.Ks);
    public static Rat operator *(Q c, Rat a) => new(c * a.Num, a.Kd, a.Ks);
    public Rat InvDet() => new(Num, Kd + 1, Ks);
    public Rat InvS() => new(Num, Kd, Ks + 1);
    public Rat Deriv(int v)
    {
        if (IsZero) return Zero;
        // d(N / (det^kd s^ks)) = (N' det s - N (kd det' s + ks s' det)) / (det^(kd+1) s^(ks+1))
        var n = Num.Deriv(v) * Det * SVar - Num * (((Q)Kd) * (Det.Deriv(v) * SVar) + ((Q)Ks) * (SVar.Deriv(v) * Det));
        return new Rat(n, Kd + 1, Ks + 1).Reduced();
    }
    public Rat Reduced()
    {
        if (IsZero) return Zero;
        var n = Num; int kd = Kd, ks = Ks;
        while (kd > 0) { var q = n.DivExact(Det); if (q == null) break; n = q; kd--; }
        while (ks > 0) { var q = n.DivExact(SVar); if (q == null) break; n = q; ks--; }
        return new Rat(n, kd, ks);
    }
    public Rat SubsLam(Q val) => new(Num.Subs(LAM, val), Kd, Ks);
    public override string ToString()
    {
        var r = Reduced();
        string den = (r.Kd > 0 ? (r.Kd == 1 ? "a*c - b^2" : $"(a*c - b^2)^{r.Kd}") : "") + (r.Kd > 0 && r.Ks > 0 ? ")*(" : "") + (r.Ks > 0 ? (r.Ks == 1 ? "s" : $"s^{r.Ks}") : "");
        string num = r.Num.Str(Names);
        return den.Length == 0 ? num : $"({num})/({den})";
    }

    public static Rat[,] MatMul(Rat[,] a, Rat[,] b)
    {
        int r = a.GetLength(0), k = a.GetLength(1), c = b.GetLength(1);
        var m = new Rat[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++)
            {
                var s = Zero;
                for (int l = 0; l < k; l++) if (!a[i, l].IsZero && !b[l, j].IsZero) s += a[i, l] * b[l, j];
                m[i, j] = s.Reduced();
            }
        return m;
    }
    public static Rat[,] Transpose(Rat[,] a)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new Rat[c, r];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[j, i] = a[i, j];
        return m;
    }
    public static Rat Trace(Rat[,] a) { var s = Zero; for (int i = 0; i < a.GetLength(0); i++) s += a[i, i]; return s; }
}
