namespace P662;

/// <summary>Formal characters: Laurent polynomials in doubled weight coordinates (7 coordinates:
/// 2 base, 5 fibre). Decomposition by the Weyl character formula (multiply by the Weyl denominator and
/// read the strictly dominant terms).</summary>
public sealed class Grp
{
    public const int Dim = 7;
    public readonly List<(int Start, int N)> Factors;
    public readonly List<int[]> HalfRoots = new(); // positive roots / 2 in doubled coordinates (entries +-1)
    public readonly int[] Rho2 = new int[Dim];      // doubled rho

    public Grp(params (int Start, int N)[] factors)
    {
        Factors = factors.ToList();
        foreach (var (s, n) in factors)
        {
            for (int i = 0; i < n; i++)
            {
                Rho2[s + i] = 2 * (n - 1 - i);
                for (int j = i + 1; j < n; j++)
                {
                    var a = new int[Dim]; a[s + i] = 1; a[s + j] = -1; HalfRoots.Add(a);
                    var b = new int[Dim]; b[s + i] = 1; b[s + j] = 1; HalfRoots.Add(b);
                }
            }
        }
    }

    public bool StrictlyDominant(int[] mu)
    {
        foreach (var (s, n) in Factors)
        {
            for (int i = 0; i < n - 2; i++) if (mu[s + i] <= mu[s + i + 1]) return false;
            if (mu[s + n - 2] <= System.Math.Abs(mu[s + n - 1])) return false;
        }
        return true;
    }

    public long WeylDim(int[] lam2)
    {
        System.Numerics.BigInteger num = 1, den = 1;
        foreach (var (s, n) in Factors)
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                {
                    long li = lam2[s + i] + Rho2[s + i], lj = lam2[s + j] + Rho2[s + j];
                    long ri = Rho2[s + i], rj = Rho2[s + j];
                    num *= (li - lj) * (li + lj);
                    den *= (ri - rj) * (ri + rj);
                }
        return (long)(num / den);
    }
}

public sealed class Poly
{
    public readonly Dictionary<long, long> T = new();
    private const int Off = 64;

    public static long Key(int[] w)
    {
        long k = 0;
        for (int i = 0; i < Grp.Dim; i++) k = k * 128 + (w[i] + Off);
        return k;
    }

    public static int[] Unkey(long k)
    {
        var w = new int[Grp.Dim];
        for (int i = Grp.Dim - 1; i >= 0; i--) { w[i] = (int)(k % 128) - Off; k /= 128; }
        return w;
    }

    public void AddTerm(int[] w, long c)
    {
        long k = Key(w);
        T.TryGetValue(k, out long v);
        v += c;
        if (v == 0) T.Remove(k); else T[k] = v;
    }

    public static Poly From(IEnumerable<int[]> ws)
    {
        var p = new Poly();
        foreach (var w in ws) p.AddTerm(w, 1);
        return p;
    }

    public long Count => T.Values.Sum();

    public static Poly operator +(Poly a, Poly b)
    {
        var p = new Poly();
        foreach (var (k, v) in a.T) p.AddTerm(Unkey(k), v);
        foreach (var (k, v) in b.T) p.AddTerm(Unkey(k), v);
        return p;
    }

    public static Poly operator -(Poly a, Poly b)
    {
        var p = new Poly();
        foreach (var (k, v) in a.T) p.AddTerm(Unkey(k), v);
        foreach (var (k, v) in b.T) p.AddTerm(Unkey(k), -v);
        return p;
    }

    public static Poly operator *(Poly a, Poly b)
    {
        var p = new Poly();
        foreach (var (ka, va) in a.T)
        {
            var wa = Unkey(ka);
            foreach (var (kb, vb) in b.T)
            {
                var wb = Unkey(kb);
                var w = new int[Grp.Dim];
                for (int i = 0; i < Grp.Dim; i++) w[i] = wa[i] + wb[i];
                p.AddTerm(w, va * vb);
            }
        }
        return p;
    }

    /// <summary>Complex conjugate representation: base (b1,b2) -> (b1,-b2); compact fibre weights negated.</summary>
    public Poly Conj()
    {
        var p = new Poly();
        foreach (var (k, v) in T)
        {
            var w = Unkey(k);
            w[1] = -w[1];
            for (int i = 2; i < Grp.Dim; i++) w[i] = -w[i];
            p.AddTerm(w, v);
        }
        return p;
    }

    private Poly TimesWeylDenominator(Grp g)
    {
        var cur = this;
        foreach (var a in g.HalfRoots)
        {
            var nx = new Poly();
            foreach (var (k, v) in cur.T)
            {
                var w = Unkey(k);
                var up = new int[Grp.Dim]; var dn = new int[Grp.Dim];
                for (int i = 0; i < Grp.Dim; i++) { up[i] = w[i] + a[i]; dn[i] = w[i] - a[i]; }
                nx.AddTerm(up, v);
                nx.AddTerm(dn, -v);
            }
            cur = nx;
        }
        return cur;
    }

    /// <summary>Irreducible content: (doubled highest weight, multiplicity).</summary>
    public List<(int[] Lam2, long Mult)> Decompose(Grp g)
    {
        var d = TimesWeylDenominator(g);
        var res = new List<(int[], long)>();
        foreach (var (k, v) in d.T)
        {
            var mu = Unkey(k);
            if (!g.StrictlyDominant(mu)) continue;
            var lam = new int[Grp.Dim];
            for (int i = 0; i < Grp.Dim; i++) lam[i] = mu[i] - g.Rho2[i];
            res.Add((lam, v));
        }
        return res.OrderBy(x => Key(x.Item1)).ToList();
    }

    public long Singlets(Grp g) => Decompose(g).Where(x => x.Lam2.All(c => c == 0)).Sum(x => x.Mult);
}

public static class Reps
{
    public static readonly Grp Residual = new((0, 2), (2, 3), (5, 2)); // base Lorentz (complexified) + so(6) + so(4)
    public static readonly Grp Label = new((0, 2), (2, 5));            // base Lorentz (complexified) + so(10) label

    private static int[] W(int b1, int b2, params int[] f)
    {
        var w = new int[Grp.Dim];
        w[0] = b1; w[1] = b2;
        for (int i = 0; i < f.Length; i++) w[2 + i] = f[i];
        return w;
    }

    public static Poly BaseL => Poly.From(new[] { W(1, 1), W(-1, -1) });
    public static Poly BaseR => Poly.From(new[] { W(1, -1), W(-1, 1) });
    public static Poly BaseV => Poly.From(new[] { W(2, 0), W(-2, 0), W(0, 2), W(0, -2) });
    public static Poly One => Poly.From(new[] { W(0, 0) });

    public static Poly Fib16(bool bar)
    {
        var l = new List<int[]>();
        for (int m = 0; m < 32; m++)
        {
            int minus = System.Numerics.BitOperations.PopCount((uint)m);
            if ((minus % 2 == 1) != bar) continue;
            var f = new int[5];
            for (int i = 0; i < 5; i++) f[i] = ((m >> i) & 1) == 1 ? -1 : 1;
            l.Add(W(0, 0, f));
        }
        return Poly.From(l);
    }

    public static Poly Fib10
    {
        get
        {
            var l = new List<int[]>();
            for (int i = 0; i < 5; i++)
                foreach (int s in new[] { 2, -2 })
                {
                    var f = new int[5]; f[i] = s; l.Add(W(0, 0, f));
                }
            return Poly.From(l);
        }
    }

    private static string Half(int twice) => twice % 2 == 0 ? (twice / 2).ToString() : $"{twice}/2";

    public static string Name(Grp g, int[] lam2)
    {
        string bs = $"({Half((lam2[0] + lam2[1]) / 2)},{Half((lam2[0] - lam2[1]) / 2)})";
        if (g.Factors.Count == 2)
        {
            var only = new int[Grp.Dim];
            for (int i = 2; i < 7; i++) only[i] = lam2[i];
            long d = new Grp((2, 5)).WeylDim(only);
            return $"{bs};{d}{(lam2[6] < 0 ? "bar" : "")}";
        }
        return $"{bs};{InternalName(lam2)}";
    }

    public static string InternalName(int[] lam2)
    {
        var o6 = new int[Grp.Dim];
        for (int i = 2; i < 5; i++) o6[i] = lam2[i];
        long d6 = new Grp((2, 3)).WeylDim(o6);
        int da = (lam2[5] + lam2[6]) / 2 + 1, db = (lam2[5] - lam2[6]) / 2 + 1;
        return $"({d6}{(lam2[4] < 0 ? "bar" : "")},{da},{db})";
    }

    public static string Content(Grp g, Poly p) =>
        string.Join(" + ", p.Decompose(g).Select(x => (x.Mult == 1 ? "" : x.Mult + "x") + "[" + Name(g, x.Lam2) + "]"));

    /// <summary>Sum over weights of (w1+w2+w3 of so(6), doubled)^3, divided by the value 24 of the 4.</summary>
    public static Q CubicSu4(Poly internalOnly)
    {
        System.Numerics.BigInteger s = 0;
        foreach (var (k, v) in internalOnly.T)
        {
            var w = Poly.Unkey(k);
            long l = w[2] + w[3] + w[4];
            s += v * l * l * l;
        }
        return new Q(s, 24);
    }
}
