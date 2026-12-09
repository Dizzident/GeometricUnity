using System.Numerics;
using Phase633;

namespace Phase643;

/// <summary>Signed-monomial 32x32 matrix: column j has one entry i^Ph[j] in row Row[j].</summary>
public sealed class Mono
{
    public readonly int[] Row = new int[32];
    public readonly int[] Ph = new int[32];

    public static Mono Id()
    {
        var m = new Mono();
        for (int j = 0; j < 32; j++) m.Row[j] = j;
        return m;
    }

    public static Mono Mul(Mono a, Mono b)
    {
        var c = new Mono();
        for (int j = 0; j < 32; j++)
        {
            int mid = b.Row[j];
            c.Row[j] = a.Row[mid];
            c.Ph[j] = (a.Ph[mid] + b.Ph[j]) & 3;
        }
        return c;
    }

    public Mono T()
    {
        var t = new Mono();
        for (int j = 0; j < 32; j++) { t.Row[Row[j]] = j; t.Ph[Row[j]] = Ph[j]; }
        return t;
    }

    public Mono Phase(int p)
    {
        var t = new Mono();
        for (int j = 0; j < 32; j++) { t.Row[j] = Row[j]; t.Ph[j] = (Ph[j] + p) & 3; }
        return t;
    }

    public bool Same(Mono o)
    {
        for (int j = 0; j < 32; j++) if (Row[j] != o.Row[j] || Ph[j] != o.Ph[j]) return false;
        return true;
    }
}

public sealed record StateInfo(int State, string Name, string Sector, int Colour, Fr Q, Fr B, Fr L, Fr T3L, Fr Y, Fr BmL);

/// <summary>Euclidean Clifford algebra Cl(10) in Jordan-Wigner form (same convention as phase633 Spinor), monomial arithmetic.</summary>
public static class Cl
{
    public static int Eps2(int s, int k) => ((s >> (4 - k)) & 1) == 0 ? 1 : -1;

    public static readonly Mono[] Gamma = BuildGamma();
    public static readonly Mono[] GammaMask = BuildMasks();
    public static readonly Mono C = Mono.Mul(Gamma[1], Mono.Mul(Gamma[3], Mono.Mul(Gamma[5], Mono.Mul(Gamma[7], Gamma[9]))));
    public static readonly Mono[] CGammaMask = GammaMask.Select(g => Mono.Mul(C, g)).ToArray();
    public static readonly int[] Plus = Enumerable.Range(0, 32).Where(s => BitOperations.PopCount((uint)s) % 2 == 0).ToArray();
    public static readonly int[] PlusIndex = BuildPlusIndex();
    public static readonly StateInfo[] States = Plus.Select(Info).ToArray();

    private static Mono[] BuildGamma()
    {
        var g = new Mono[10];
        for (int a = 0; a < 10; a++)
        {
            int k = a / 2;
            var m = new Mono();
            for (int s = 0; s < 32; s++)
            {
                int sign = 1;
                for (int j = 0; j < k; j++) sign *= Eps2(s, j);
                int bit = (s >> (4 - k)) & 1;
                m.Row[s] = s ^ (1 << (4 - k));
                int ph = sign > 0 ? 0 : 2;
                if ((a & 1) == 1) ph += bit == 0 ? 1 : 3; // sigma_2: |0> -> i|1>, |1> -> -i|0>
                m.Ph[s] = ph & 3;
            }
            g[a] = m;
        }
        return g;
    }

    private static Mono[] BuildMasks()
    {
        var r = new Mono[1024];
        r[0] = Mono.Id();
        for (int mask = 1; mask < 1024; mask++)
        {
            int a = BitOperations.TrailingZeroCount(mask);
            r[mask] = Mono.Mul(Gamma[a], r[mask & (mask - 1)]);
        }
        return r;
    }

    private static int[] BuildPlusIndex()
    {
        var idx = Enumerable.Repeat(-1, 32).ToArray();
        for (int i = 0; i < Plus.Length; i++) idx[Plus[i]] = i;
        return idx;
    }

    public static Gi IPow(int p) => (p & 3) switch { 0 => Gi.One, 1 => Gi.I, 2 => new Gi(-1, 0), _ => new Gi(0, -1) };

    private static StateInfo Info(int s)
    {
        int[] e = Enumerable.Range(0, 5).Select(k => Eps2(s, k)).ToArray();
        int sum3 = e[0] + e[1] + e[2];
        string sector; int colour = -1; Fr b = Fr.Zero, l = Fr.Zero;
        if (e[3] == e[4])
        {
            if (sum3 == 3) { sector = e[3] > 0 ? "nu" : "e"; l = 1; }
            else if (sum3 == -1) { sector = e[3] > 0 ? "u" : "d"; colour = Array.IndexOf(e, 1, 0, 3); b = Fr.Of(1, 3); }
            else throw new InvalidOperationException("unexpected weight in S+");
        }
        else
        {
            if (sum3 == -3) { sector = e[3] > 0 ? "ec" : "N"; l = -1; }
            else if (sum3 == 1) { sector = e[3] < 0 ? "uc" : "dc"; colour = Array.IndexOf(e, -1, 0, 3); b = Fr.Of(-1, 3); }
            else throw new InvalidOperationException("unexpected weight in S+");
        }
        Fr bml = Fr.Of(-sum3, 3);
        Fr t3l = Fr.Of(e[3] + e[4], 4), t3r = Fr.Of(e[3] - e[4], 4);
        Fr y = bml / (Fr)2 + t3r;
        string name = colour >= 0 ? $"{sector}[{colour}]" : sector;
        return new StateInfo(s, name, sector, colour, t3l + y, b, l, t3l, y, bml);
    }

    public static int StateIndex(string name)
    {
        for (int i = 0; i < States.Length; i++) if (States[i].Name == name) return i;
        throw new ArgumentException(name);
    }

    /// <summary>16x16 block (S+ rows, S+ columns) of C Gamma(form): the bilinear psi^T C Gamma(form) chi on the 16.</summary>
    public static Gi[,] PairBlock(Gi[] form)
    {
        var d = new Gi[16, 16];
        for (int mask = 0; mask < 1024; mask++)
        {
            if (form[mask].IsZero) continue;
            var m = CGammaMask[mask];
            foreach (int j in Plus)
            {
                int r = PlusIndex[m.Row[j]];
                if (r < 0) continue;
                d[r, PlusIndex[j]] += form[mask] * IPow(m.Ph[j]);
            }
        }
        return d;
    }

    /// <summary>16x16 block (S+ rows, S+ columns) of Gamma(form), for even-degree forms (generators / currents).</summary>
    public static Gi[,] EvenBlock(Gi[] form)
    {
        var d = new Gi[16, 16];
        for (int mask = 0; mask < 1024; mask++)
        {
            if (form[mask].IsZero) continue;
            var m = GammaMask[mask];
            foreach (int j in Plus)
            {
                int r = PlusIndex[m.Row[j]];
                if (r < 0) continue;
                d[r, PlusIndex[j]] += form[mask] * IPow(m.Ph[j]);
            }
        }
        return d;
    }

    /// <summary>Full 32x32 Gamma(form).</summary>
    public static Gi[,] Dense(Gi[] form)
    {
        var d = new Gi[32, 32];
        for (int mask = 0; mask < 1024; mask++)
        {
            if (form[mask].IsZero) continue;
            var m = GammaMask[mask];
            for (int j = 0; j < 32; j++) d[m.Row[j], j] += form[mask] * IPow(m.Ph[j]);
        }
        return d;
    }

    public static (Fr re, Fr im) Div(Gi a, Gi b)
    {
        long den = checked(b.Re * b.Re + b.Im * b.Im);
        var num = a * new Gi(b.Re, -b.Im);
        return (Fr.Of(num.Re, den), Fr.Of(num.Im, den));
    }

    public static string Str((Fr re, Fr im) z) => z.im.IsZero ? z.re.ToString() : z.re.IsZero ? $"({z.im})i" : $"{z.re}+({z.im})i";
    public static string Str(Gi z) => Str((Fr.Of(z.Re, 1), Fr.Of(z.Im, 1)));
    public static long Abs2(Gi z) => checked(z.Re * z.Re + z.Im * z.Im);
}

/// <summary>Real forms on R^10 indexed by bit mask (bit a = e_a), any degree.</summary>
public static class Rf
{
    public static readonly int[] Masks5 = Enumerable.Range(0, 1024).Where(m => BitOperations.PopCount((uint)m) == 5).ToArray();
    public static readonly int[] Index5 = BuildIndex();

    private static int[] BuildIndex()
    {
        var idx = Enumerable.Repeat(-1, 1024).ToArray();
        for (int i = 0; i < Masks5.Length; i++) idx[Masks5[i]] = i;
        return idx;
    }

    public static int Between(int mask, int a, int b)
    {
        int lo = Math.Min(a, b), hi = Math.Max(a, b);
        int range = ((1 << hi) - 1) & ~((1 << (lo + 1)) - 1);
        return BitOperations.PopCount((uint)(mask & range));
    }

    /// <summary>L_ab e_I with L_ab = E_ab - E_ba (L e_b = e_a, L e_a = -e_b), as a derivation. Returns sign 0 if zero.</summary>
    public static (int mask, int sign) L(int a, int b, int mask)
    {
        bool ha = ((mask >> a) & 1) != 0, hb = ((mask >> b) & 1) != 0;
        if (ha == hb) return (0, 0);
        int nm = mask ^ (1 << a) ^ (1 << b);
        int s = Between(mask, a, b) % 2 == 0 ? 1 : -1;
        return (nm, ha ? -s : s);
    }

    /// <summary>Action of an antisymmetric 10x10 matrix on a five-form (coordinates over Masks5).</summary>
    public static Fr[] Act5(Fr[,] x, Fr[] v)
    {
        var r = Zero(252);
        for (int a = 0; a < 10; a++)
            for (int b = a + 1; b < 10; b++)
            {
                var c = x[a, b];
                if (c.IsZero) continue;
                for (int i = 0; i < 252; i++)
                {
                    if (v[i].IsZero) continue;
                    var (nm, s) = L(a, b, Masks5[i]);
                    if (s == 0) continue;
                    r[Index5[nm]] += s > 0 ? c * v[i] : -(c * v[i]);
                }
            }
        return r;
    }

    public static Fr[] Zero(int n) { var r = new Fr[n]; for (int i = 0; i < n; i++) r[i] = Fr.Zero; return r; }

    public static Fr[] MatVec(Fr[,] x, Fr[] v)
    {
        int n = v.Length;
        var r = Zero(n);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (!x[i, j].IsZero && !v[j].IsZero) r[i] += x[i, j] * v[j];
        return r;
    }

    /// <summary>Contraction i_v of a form (dictionary mask -> coefficient).</summary>
    public static Dictionary<int, Fr> Contract(Fr[] v, Dictionary<int, Fr> form)
    {
        var r = new Dictionary<int, Fr>();
        foreach (var (mask, c) in form)
            for (int a = 0; a < 10; a++)
            {
                if (v[a].IsZero || ((mask >> a) & 1) == 0) continue;
                int s = BitOperations.PopCount((uint)(mask & ((1 << a) - 1))) % 2 == 0 ? 1 : -1;
                int nm = mask ^ (1 << a);
                var t = (s > 0 ? c : -c) * v[a];
                r[nm] = r.TryGetValue(nm, out var old) ? old + t : t;
            }
        foreach (var k in r.Where(kv => kv.Value.IsZero).Select(kv => kv.Key).ToList()) r.Remove(k);
        return r;
    }

    public static Fr Dot(Dictionary<int, Fr> a, Dictionary<int, Fr> b)
    {
        var t = Fr.Zero;
        foreach (var (k, v) in a) if (b.TryGetValue(k, out var w)) t += v * w;
        return t;
    }

    public static Dictionary<int, Fr> FromVec5(Fr[] v)
    {
        var d = new Dictionary<int, Fr>();
        for (int i = 0; i < 252; i++) if (!v[i].IsZero) d[Masks5[i]] = v[i];
        return d;
    }

    /// <summary>Inertia of a rational symmetric matrix by exact symmetric elimination, exploiting sparsity.</summary>
    public static (int pos, int neg, int zero) Inertia(Fr[,] sym)
    {
        int n = sym.GetLength(0);
        var a = (Fr[,])sym.Clone();
        int pos = 0, neg = 0, zero = 0;
        var done = new bool[n];
        int remaining = n;
        while (remaining > 0)
        {
            int p = -1;
            for (int i = 0; i < n; i++) if (!done[i] && !a[i, i].IsZero) { p = i; break; }
            if (p < 0)
            {
                int pi = -1, pj = -1;
                for (int i = 0; i < n && pi < 0; i++)
                {
                    if (done[i]) continue;
                    for (int j = 0; j < n; j++)
                        if (!done[j] && i != j && !a[i, j].IsZero) { pi = i; pj = j; break; }
                }
                if (pi < 0) { zero += remaining; break; }
                for (int c = 0; c < n; c++) a[pi, c] += a[pj, c];
                for (int r = 0; r < n; r++) a[r, pi] += a[r, pj];
                continue;
            }
            var d = a[p, p];
            if (d.Sign > 0) pos++; else neg++;
            done[p] = true;
            remaining--;
            var cols = new List<int>();
            for (int c = 0; c < n; c++) if (!done[c] && !a[p, c].IsZero) cols.Add(c);
            var prow = cols.Select(c => a[p, c]).ToArray();
            for (int ii = 0; ii < cols.Count; ii++)
            {
                var f = prow[ii] / d;
                int i = cols[ii];
                for (int jj = 0; jj < cols.Count; jj++) a[i, cols[jj]] -= f * prow[jj];
            }
        }
        return (pos, neg, zero);
    }
}

/// <summary>Forms in the complex basis: symbol c = 2k is z_k = e_{2k} + i e_{2k+1}, c = 2k+1 is its conjugate. Monomial = wedge in increasing symbol order.</summary>
public static class Cx
{
    public static int[] Weight(int smask)
    {
        var w = new int[5];
        for (int c = 0; c < 10; c++) if (((smask >> c) & 1) != 0) w[c / 2] += (c & 1) == 0 ? 1 : -1;
        return w;
    }

    public static IEnumerable<int> Monomials(int p, int q)
    {
        for (int m = 0; m < 1024; m++)
            if (BitOperations.PopCount((uint)(m & 63)) == p && BitOperations.PopCount((uint)(m >> 6)) == q) yield return m;
    }

    private static readonly Dictionary<int, Gi[]> RealCache = new();

    /// <summary>Expansion of a complex monomial in the real monomial basis.</summary>
    public static Gi[] ToReal(int smask)
    {
        if (RealCache.TryGetValue(smask, out var cached)) return cached;
        var res = new Gi[1024];
        var syms = Enumerable.Range(0, 10).Where(c => ((smask >> c) & 1) != 0).ToArray();
        var seq = new int[syms.Length];
        void Rec(int pos, Gi coef)
        {
            if (pos == syms.Length)
            {
                int mask = 0;
                foreach (int a in seq) { if (((mask >> a) & 1) != 0) return; mask |= 1 << a; }
                int inv = 0;
                for (int i = 0; i < seq.Length; i++) for (int j = i + 1; j < seq.Length; j++) if (seq[i] > seq[j]) inv++;
                res[mask] += inv % 2 == 0 ? coef : new Gi(-coef.Re, -coef.Im);
                return;
            }
            int c = syms[pos], k = c / 2;
            seq[pos] = 2 * k; Rec(pos + 1, coef);
            seq[pos] = 2 * k + 1; Rec(pos + 1, coef * ((c & 1) == 0 ? Gi.I : new Gi(0, -1)));
        }
        Rec(0, Gi.One);
        RealCache[smask] = res;
        return res;
    }

    public static Gi[] ToReal(Dictionary<int, long> v)
    {
        var res = new Gi[1024];
        foreach (var (smask, c) in v)
        {
            var r = ToReal(smask);
            for (int m = 0; m < 1024; m++) if (!r[m].IsZero) res[m] += c * r[m];
        }
        return res;
    }

    public static Gi[] Conj(Gi[] f) => f.Select(z => new Gi(z.Re, -z.Im)).ToArray();

    /// <summary>Derivation generated by symbol substitutions a -> s * b.</summary>
    public static Dictionary<int, Fr> Derive((int a, int b, int s)[] op, Dictionary<int, Fr> v)
    {
        var r = new Dictionary<int, Fr>();
        foreach (var (mask, c) in v)
            foreach (var (a, b, s) in op)
            {
                if (((mask >> a) & 1) == 0 || ((mask >> b) & 1) != 0) continue;
                int nm = mask ^ (1 << a) ^ (1 << b);
                int sg = (Rf.Between(mask, a, b) % 2 == 0 ? 1 : -1) * s;
                var t = sg > 0 ? c : -c;
                r[nm] = r.TryGetValue(nm, out var old) ? old + t : t;
            }
        return r;
    }

    /// <summary>E_ij of u(3) in so(6): z_j -> z_i, zbar_i -> -zbar_j. Weight shift +e_i - e_j.</summary>
    public static (int, int, int)[] E(int i, int j) => new[] { (2 * j, 2 * i, 1), (2 * i + 1, 2 * j + 1, -1) };

    /// <summary>su(2)_L raising: zbar_4 -> z_3, zbar_3 -> -z_4. Weight shift +e_3 + e_4.</summary>
    public static readonly (int, int, int)[] TLPlus = { (9, 6, 1), (7, 8, -1) };
    public static readonly (int, int, int)[] TLMinus = { (6, 9, 1), (8, 7, -1) };

    /// <summary>Vectors in span(monomials) annihilated by all ops; integer coefficients.</summary>
    public static List<Dictionary<int, long>> Annihilated(IReadOnlyList<int> monomials, IEnumerable<(int, int, int)[]> ops)
    {
        int n = monomials.Count;
        if (n == 0) return new();
        var rows = new Dictionary<(int op, int mask), Fr[]>();
        int opIndex = 0;
        foreach (var op in ops)
        {
            for (int col = 0; col < n; col++)
            {
                var img = Derive(op, new Dictionary<int, Fr> { [monomials[col]] = Fr.One });
                foreach (var (mask, c) in img)
                {
                    if (!rows.TryGetValue((opIndex, mask), out var row)) { row = Rf.Zero(n); rows[(opIndex, mask)] = row; }
                    row[col] += c;
                }
            }
            opIndex++;
        }
        var ns = rows.Count == 0
            ? Enumerable.Range(0, n).Select(i => { var v = Rf.Zero(n); v[i] = Fr.One; return v; }).ToList()
            : Mx.NullSpace(rows.Values, n);
        var result = new List<Dictionary<int, long>>();
        foreach (var v in ns)
        {
            BigInteger lcm = BigInteger.One;
            foreach (var x in v) lcm = lcm * x.D / BigInteger.GreatestCommonDivisor(lcm, x.D);
            var d = new Dictionary<int, long>();
            for (int i = 0; i < n; i++) if (!v[i].IsZero) d[monomials[i]] = (long)(v[i].N * lcm / v[i].D);
            result.Add(d);
        }
        return result;
    }

    public static string Show(Dictionary<int, long> v)
    {
        string Mon(int m) => string.Join("^", Enumerable.Range(0, 10).Where(c => ((m >> c) & 1) != 0).Select(c => (c & 1) == 0 ? $"z{c / 2}" : $"zb{c / 2}"));
        return string.Join(" ", v.OrderBy(kv => kv.Key).Select(kv => (kv.Value >= 0 ? "+" : "") + kv.Value + " " + Mon(kv.Key)));
    }
}
