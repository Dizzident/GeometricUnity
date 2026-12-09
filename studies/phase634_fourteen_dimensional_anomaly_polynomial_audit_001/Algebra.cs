using System.Numerics;
using System.Text;

/// <summary>Exact rational number (BigInteger numerator / positive BigInteger denominator, reduced).</summary>
readonly struct Rat : IEquatable<Rat>
{
    public BigInteger N { get; }
    private readonly BigInteger _d;
    public BigInteger D => _d.IsZero ? BigInteger.One : _d;

    public Rat(BigInteger n, BigInteger d)
    {
        if (d.IsZero) throw new DivideByZeroException("Rat with zero denominator");
        if (d.Sign < 0) { n = -n; d = -d; }
        var g = BigInteger.GreatestCommonDivisor(BigInteger.Abs(n), d);
        if (!g.IsOne) { n /= g; d /= g; }
        N = n; _d = d;
    }
    public Rat(long n) : this(new BigInteger(n), BigInteger.One) { }
    public Rat(long n, long d) : this(new BigInteger(n), new BigInteger(d)) { }

    public static readonly Rat Zero = new(0);
    public static readonly Rat One = new(1);
    public bool IsZero => N.IsZero;
    public int Sign => N.Sign;

    public static Rat operator +(Rat a, Rat b) => new(a.N * b.D + b.N * a.D, a.D * b.D);
    public static Rat operator -(Rat a, Rat b) => new(a.N * b.D - b.N * a.D, a.D * b.D);
    public static Rat operator -(Rat a) => new(-a.N, a.D);
    public static Rat operator *(Rat a, Rat b) => new(a.N * b.N, a.D * b.D);
    public static Rat operator /(Rat a, Rat b) => new(a.N * b.D, a.D * b.N);
    public static implicit operator Rat(long v) => new(v);
    public static bool operator ==(Rat a, Rat b) => a.Equals(b);
    public static bool operator !=(Rat a, Rat b) => !a.Equals(b);
    public bool Equals(Rat o) => N == o.N && D == o.D;
    public override bool Equals(object? obj) => obj is Rat r && Equals(r);
    public override int GetHashCode() => HashCode.Combine(N, D);
    public override string ToString() => D.IsOne ? N.ToString() : $"{N}/{D}";

    public static Rat Factorial(int n)
    {
        BigInteger f = BigInteger.One;
        for (int i = 2; i <= n; i++) f *= i;
        return new Rat(f, BigInteger.One);
    }

    public Rat Pow(int e)
    {
        Rat r = One;
        for (int i = 0; i < e; i++) r *= this;
        return r;
    }

    /// <summary>True when the rational is the square of a rational.</summary>
    public bool IsRationalSquare()
    {
        if (N.Sign < 0) return false;
        return IsSquare(N) && IsSquare(D);
    }

    private static bool IsSquare(BigInteger v)
    {
        if (v.Sign < 0) return false;
        if (v.IsZero) return true;
        // integer Newton square root
        BigInteger x = BigInteger.One << (int)((v.GetBitLength() + 1) / 2);
        while (true)
        {
            BigInteger y = (x + v / x) >> 1;
            if (y >= x) break;
            x = y;
        }
        return x * x == v;
    }
}

/// <summary>
/// The fixed table of formal generators (characteristic classes) with their weights.
/// Weight = degree in curvature (a 2k-form has weight k).
/// </summary>
static class Gens
{
    public static readonly (string Name, int Weight)[] Table =
    {
        // Pontryagin classes of the tangent bundle (gravitational)
        ("p1", 2), ("p2", 4), ("p3", 6), ("p4", 8),
        // chirality-symmetric part of the gauge Chern character, a_k = (ch_k(r+) + ch_k(r-))/2
        ("a1", 1), ("a2", 2), ("a3", 3), ("a4", 4), ("a5", 5), ("a6", 6), ("a7", 7), ("a8", 8),
        // chirality-antisymmetric part, d_k = (ch_k(r+) - ch_k(r-))/2
        ("d1", 1), ("d2", 2), ("d3", 3), ("d4", 4), ("d5", 5), ("d6", 6), ("d7", 7), ("d8", 8),
        // abelian classes: f = compact central U(1) root, g = formal root of the non-compact centre
        ("f", 1), ("g", 1),
        // decoupled internal so(14): Pontryagin classes q_j of the gauge bundle and its Pfaffian E
        ("q1", 2), ("q2", 4), ("q3", 6), ("q4", 8), ("E", 7),
    };

    public static readonly int Count = Table.Length;
    private static readonly Dictionary<string, int> Index = Table.Select((g, i) => (g.Name, i)).ToDictionary(t => t.Name, t => t.i);
    public static int Idx(string name) => Index[name];
    public static readonly string UnitKey = new('0', Count);

    public static int WeightOfKey(string key)
    {
        int w = 0;
        for (int i = 0; i < key.Length; i++) w += (key[i] - '0') * Table[i].Weight;
        return w;
    }

    public static string MulKeys(string a, string b)
    {
        var c = new char[Count];
        for (int i = 0; i < Count; i++) c[i] = (char)(a[i] + b[i] - '0');
        return new string(c);
    }

    public static string KeyToString(string key)
    {
        var parts = new List<string>();
        for (int i = 0; i < Count; i++)
        {
            int e = key[i] - '0';
            if (e == 1) parts.Add(Table[i].Name);
            else if (e > 1) parts.Add($"{Table[i].Name}^{e}");
        }
        return parts.Count == 0 ? "1" : string.Join(" ", parts);
    }

    /// <summary>Parse "p1^2 p2" into a key.</summary>
    public static string ParseKey(string mono)
    {
        var c = UnitKey.ToCharArray();
        foreach (var tok in mono.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (tok == "1") continue;
            var bits = tok.Split('^');
            int e = bits.Length == 2 ? int.Parse(bits[1]) : 1;
            c[Idx(bits[0])] = (char)(c[Idx(bits[0])] + e);
        }
        return new string(c);
    }
}

/// <summary>Sparse multivariate polynomial over Q in the fixed generator table, exact arithmetic.</summary>
sealed class Poly
{
    public const int NoCut = int.MaxValue;
    public Dictionary<string, Rat> Terms { get; } = new(StringComparer.Ordinal);

    public static Poly Zero() => new();
    public static Poly Const(Rat c) { var p = new Poly(); p.AddTerm(Gens.UnitKey, c); return p; }
    public static Poly Gen(string name) { var p = new Poly(); p.AddTerm(Gens.ParseKey(name), Rat.One); return p; }
    public static Poly Mono(Rat c, string mono) { var p = new Poly(); p.AddTerm(Gens.ParseKey(mono), c); return p; }

    public bool IsZero => Terms.Count == 0;

    public void AddTerm(string key, Rat c)
    {
        if (c.IsZero) return;
        if (Terms.TryGetValue(key, out var old))
        {
            var s = old + c;
            if (s.IsZero) Terms.Remove(key); else Terms[key] = s;
        }
        else Terms[key] = c;
    }

    public Poly Add(Poly o) { var r = new Poly(); foreach (var kv in Terms) r.AddTerm(kv.Key, kv.Value); foreach (var kv in o.Terms) r.AddTerm(kv.Key, kv.Value); return r; }
    public Poly Sub(Poly o) => Add(o.Scale(new Rat(-1)));
    public Poly Scale(Rat c) { var r = new Poly(); foreach (var kv in Terms) r.AddTerm(kv.Key, kv.Value * c); return r; }

    /// <summary>Product, dropping every monomial of weight above <paramref name="cut"/>.</summary>
    public Poly Mul(Poly o, int cut)
    {
        var r = new Poly();
        foreach (var a in Terms)
        {
            int wa = Gens.WeightOfKey(a.Key);
            foreach (var b in o.Terms)
            {
                if (cut != NoCut && wa + Gens.WeightOfKey(b.Key) > cut) continue;
                r.AddTerm(Gens.MulKeys(a.Key, b.Key), a.Value * b.Value);
            }
        }
        return r;
    }

    /// <summary>Homogeneous part of the given weight.</summary>
    public Poly Part(int weight)
    {
        var r = new Poly();
        foreach (var kv in Terms) if (Gens.WeightOfKey(kv.Key) == weight) r.AddTerm(kv.Key, kv.Value);
        return r;
    }

    public Rat Coefficient(string mono) => Terms.TryGetValue(Gens.ParseKey(mono), out var v) ? v : Rat.Zero;

    /// <summary>exp of a polynomial without constant term, truncated at weight <paramref name="cut"/>.</summary>
    public Poly Exp(int cut)
    {
        if (Terms.ContainsKey(Gens.UnitKey)) throw new InvalidOperationException("Exp needs zero constant term");
        var result = Const(Rat.One);
        var power = Const(Rat.One);
        for (int n = 1; n <= cut; n++)
        {
            power = power.Mul(this, cut);
            if (power.IsZero) break;
            result = result.Add(power.Scale(Rat.One / Rat.Factorial(n)));
        }
        return result;
    }

    /// <summary>Substitute polynomials for selected generators; other generators are kept.</summary>
    public Poly Substitute(Dictionary<string, Poly> map, int cut)
    {
        var byIdx = map.ToDictionary(kv => Gens.Idx(kv.Key), kv => kv.Value);
        var r = new Poly();
        foreach (var kv in Terms)
        {
            var term = Const(kv.Value);
            for (int i = 0; i < Gens.Count; i++)
            {
                int e = kv.Key[i] - '0';
                if (e == 0) continue;
                var factor = byIdx.TryGetValue(i, out var sub) ? sub : Gen(Gens.Table[i].Name);
                for (int j = 0; j < e; j++) term = term.Mul(factor, cut);
            }
            r = r.Add(term);
        }
        return r;
    }

    public Rat Evaluate(Dictionary<string, Rat> values)
    {
        var sub = Substitute(values.ToDictionary(kv => kv.Key, kv => Const(kv.Value)), NoCut);
        if (sub.IsZero) return Rat.Zero;
        if (sub.Terms.Count != 1 || !sub.Terms.ContainsKey(Gens.UnitKey)) throw new InvalidOperationException("Evaluate left free generators");
        return sub.Terms[Gens.UnitKey];
    }

    public bool EqualsPoly(Poly o) => Sub(o).IsZero;

    /// <summary>True when every monomial contains the named generator.</summary>
    public bool DivisibleByGenerator(string name)
    {
        int i = Gens.Idx(name);
        return !IsZero && Terms.Keys.All(k => k[i] > '0');
    }

    public bool Involves(string name)
    {
        int i = Gens.Idx(name);
        return Terms.Keys.Any(k => k[i] > '0');
    }

    /// <summary>Terms whose monomial satisfies the predicate on (gravitational weight, non-gravitational weight).</summary>
    public Poly Sector(Func<int, int, bool> keep)
    {
        var r = new Poly();
        foreach (var kv in Terms)
        {
            int grav = 0, other = 0;
            for (int i = 0; i < Gens.Count; i++)
            {
                int w = (kv.Key[i] - '0') * Gens.Table[i].Weight;
                if (i < 4) grav += w; else other += w;
            }
            if (keep(grav, other)) r.AddTerm(kv.Key, kv.Value);
        }
        return r;
    }

    public SortedDictionary<string, string> ToTable()
    {
        var d = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var kv in Terms.OrderByDescending(k => k.Key, StringComparer.Ordinal)) d[Gens.KeyToString(kv.Key)] = kv.Value.ToString();
        return d;
    }

    public override string ToString()
    {
        if (IsZero) return "0";
        var sb = new StringBuilder();
        foreach (var kv in Terms.OrderByDescending(k => k.Key, StringComparer.Ordinal))
        {
            if (sb.Length > 0) sb.Append(" + ");
            sb.Append('(').Append(kv.Value).Append(") ").Append(Gens.KeyToString(kv.Key));
        }
        return sb.ToString();
    }
}

/// <summary>Even power series in one variable, c[k] = coefficient of x^(2k), exact.</summary>
static class Series
{
    public static Rat[] SinhcHalf(int kMax) // sinh(x/2)/(x/2)
        => Enumerable.Range(0, kMax + 1).Select(k => Rat.One / (new Rat(4).Pow(k) * Rat.Factorial(2 * k + 1))).ToArray();
    public static Rat[] Sinhc(int kMax) // sinh(x)/x
        => Enumerable.Range(0, kMax + 1).Select(k => Rat.One / Rat.Factorial(2 * k + 1)).ToArray();
    public static Rat[] Cosh(int kMax) // cosh(x)
        => Enumerable.Range(0, kMax + 1).Select(k => Rat.One / Rat.Factorial(2 * k)).ToArray();
    public static Rat[] CoshHalf(int kMax) // cosh(x/2)
        => Enumerable.Range(0, kMax + 1).Select(k => Rat.One / (new Rat(4).Pow(k) * Rat.Factorial(2 * k))).ToArray();

    /// <summary>log of a series with constant term 1; result[0] = 0.</summary>
    public static Rat[] Log(Rat[] c)
    {
        if (c[0] != Rat.One) throw new InvalidOperationException("Log needs constant term 1");
        var l = new Rat[c.Length];
        l[0] = Rat.Zero;
        for (int k = 1; k < c.Length; k++)
        {
            Rat s = Rat.Zero;
            for (int j = 1; j < k; j++) s += new Rat(j) * l[j] * c[k - j];
            l[k] = c[k] - s / new Rat(k);
        }
        return l;
    }

    public static Rat[] Neg(Rat[] a) => a.Select(v => -v).ToArray();
    public static Rat[] Sub(Rat[] a, Rat[] b) => a.Zip(b, (x, y) => x - y).ToArray();
}

/// <summary>Small exact linear algebra over Q.</summary>
static class Lin
{
    /// <summary>Basis of the null space of the matrix (rows x cols).</summary>
    public static List<Rat[]> NullSpace(Rat[][] rowsIn, int cols)
    {
        var m = rowsIn.Select(r => (Rat[])r.Clone()).ToList();
        var pivotCols = new List<int>();
        int row = 0;
        for (int c = 0; c < cols && row < m.Count; c++)
        {
            int piv = -1;
            for (int r = row; r < m.Count; r++) if (!m[r][c].IsZero) { piv = r; break; }
            if (piv < 0) continue;
            (m[row], m[piv]) = (m[piv], m[row]);
            var inv = Rat.One / m[row][c];
            for (int j = 0; j < cols; j++) m[row][j] *= inv;
            for (int r = 0; r < m.Count; r++)
            {
                if (r == row || m[r][c].IsZero) continue;
                var fct = m[r][c];
                for (int j = 0; j < cols; j++) m[r][j] -= fct * m[row][j];
            }
            pivotCols.Add(c);
            row++;
        }
        var basis = new List<Rat[]>();
        for (int free = 0; free < cols; free++)
        {
            if (pivotCols.Contains(free)) continue;
            var v = Enumerable.Repeat(Rat.Zero, cols).ToArray();
            v[free] = Rat.One;
            for (int i = 0; i < pivotCols.Count; i++) v[pivotCols[i]] = -m[i][free];
            basis.Add(v);
        }
        return basis;
    }

    /// <summary>Scale a rational vector to coprime integers.</summary>
    public static Rat[] ClearDenominators(Rat[] v)
    {
        BigInteger lcm = BigInteger.One;
        foreach (var x in v) lcm = lcm * x.D / BigInteger.GreatestCommonDivisor(lcm, x.D);
        var ints = v.Select(x => x.N * (lcm / x.D)).ToArray();
        BigInteger g = BigInteger.Zero;
        foreach (var x in ints) g = BigInteger.GreatestCommonDivisor(g, BigInteger.Abs(x));
        if (g.IsZero) g = BigInteger.One;
        return ints.Select(x => new Rat(x / g, BigInteger.One)).ToArray();
    }
}
