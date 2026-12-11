using System.Numerics;
using Phase633;
using Phase654;
using W = System.Collections.Generic.Dictionary<(int A, int B), long>;

namespace Phase668;

/// <summary>Part 1a: characters of so(1,3)_C = sl2 + sl2, weights in doubled units (2 m1, 2 m2). Exact integer arithmetic.</summary>
public static class Chars
{
    public static W Irrep(int a, int b)
    {
        var w = new W();
        for (int x = -a; x <= a; x += 2) for (int y = -b; y <= b; y += 2) w[(x, y)] = 1;
        return w;
    }
    public static W Add(params W[] parts)
    {
        var r = new W();
        foreach (var p in parts) foreach (var (k, v) in p) r[k] = r.GetValueOrDefault(k) + v;
        return r;
    }
    public static W Mul(W a, W b)
    {
        var r = new W();
        foreach (var (ka, va) in a) foreach (var (kb, vb) in b) { var k = (ka.A + kb.A, ka.B + kb.B); r[k] = r.GetValueOrDefault(k) + va * vb; }
        return r;
    }
    public static long Dim(W a) => a.Values.Sum();

    /// <summary>Decomposition into irreducibles (2 j1, 2 j2) -> multiplicity; throws on a negative multiplicity.</summary>
    public static SortedDictionary<(int A, int B), long> Decompose(W chIn)
    {
        var ch = new W(chIn);
        var res = new SortedDictionary<(int, int), long>();
        while (true)
        {
            foreach (var k in ch.Where(kv => kv.Value == 0).Select(kv => kv.Key).ToList()) ch.Remove(k);
            if (ch.Count == 0) break;
            if (ch.Values.Any(v => v < 0)) throw new InvalidOperationException("negative multiplicity");
            var hw = ch.Keys.Max();
            long m = ch[hw]; res[hw] = m;
            foreach (var (k, v) in Irrep(hw.A, hw.B)) ch[k] = ch.GetValueOrDefault(k) - m * v;
        }
        return res;
    }

    /// <summary>Number of invariants: multiplicity of the trivial representation, from the weight multiplicities.</summary>
    public static long NInv(W ch) => ch.GetValueOrDefault((0, 0)) - ch.GetValueOrDefault((2, 0)) - ch.GetValueOrDefault((0, 2)) + ch.GetValueOrDefault((2, 2));

    /// <summary>The two half-spinor characters of so(V) restricted to the subalgebra with weight multiset V.</summary>
    public static (W Plus, W Minus) Spinor(W v)
    {
        var half = new List<(int A, int B)>();
        long nonzero = 0;
        foreach (var (k, m) in v)
        {
            if (k == (0, 0)) continue;
            nonzero += m;
            if (k.CompareTo((0, 0)) > 0) for (long i = 0; i < m; i++) half.Add(k);
        }
        if (half.Count * 2 != nonzero) throw new InvalidOperationException("weights not symmetric");
        long nz = v.GetValueOrDefault((0, 0));
        if (nz % 2 != 0) throw new InvalidOperationException("odd number of zero weights");
        int pairs = (int)(nz / 2);
        var plus = new W(); var minus = new W();
        for (int eps = 0; eps < 1 << half.Count; eps++)
        {
            int a = 0, b = 0, par = 0;
            for (int i = 0; i < half.Count; i++)
            {
                bool neg = (eps >> i & 1) != 0;
                a += neg ? -half[i].A : half[i].A; b += neg ? -half[i].B : half[i].B;
                if (neg) par ^= 1;
            }
            if (a % 2 != 0 || b % 2 != 0) throw new InvalidOperationException("half-integral doubled weight");
            for (int z = 0; z < 1 << pairs; z++)
            {
                var t = ((par + BitOperations.PopCount((uint)z)) & 1) == 0 ? plus : minus;
                t[(a / 2, b / 2)] = t.GetValueOrDefault((a / 2, b / 2)) + 1;
            }
        }
        return (plus, minus);
    }

    /// <summary>Characters of the exterior powers Lambda^d(V), d = 0..dim V.</summary>
    public static List<W> Ext(W v)
    {
        var l = new List<W> { new() { [(0, 0)] = 1 } };
        foreach (var (w, mult) in v)
            for (long rep = 0; rep < mult; rep++)
            {
                var next = new List<W>();
                for (int d = 0; d <= l.Count; d++) next.Add(new W());
                for (int d = 0; d < l.Count; d++)
                    foreach (var (k, c) in l[d])
                    {
                        next[d][k] = next[d].GetValueOrDefault(k) + c;
                        var k2 = (k.A + w.A, k.B + w.B);
                        next[d + 1][k2] = next[d + 1].GetValueOrDefault(k2) + c;
                    }
                l = next;
            }
        return l;
    }

    public static string Fmt(SortedDictionary<(int A, int B), long> d) =>
        string.Join(" + ", d.Reverse().Select(kv => $"{kv.Value} x ({kv.Key.A}/2,{kv.Key.B}/2)[dim {(kv.Key.A + 1) * (kv.Key.B + 1)}]"));

    public static object Table(string name, W ch)
    {
        var d = Decompose(ch);
        var ms = d.Values.OrderByDescending(x => x).ToArray();
        return new
        {
            space = name, dimension = Dim(ch), distinctIrreducibles = d.Count, maxMultiplicity = ms[0], sumOfSquaredMultiplicities = ms.Sum(m => m * m),
            irreduciblesWithMultiplicityAtLeast3 = ms.Count(m => m >= 3), trivialMultiplicity = d.GetValueOrDefault((0, 0)),
            decomposition = d.Reverse().Select(kv => new { twoJ1 = kv.Key.A, twoJ2 = kv.Key.B, multiplicity = kv.Value }).ToArray(),
        };
    }
}

/// <summary>Part 1b: the diagonal so(1,3) inside so(tangent + Sym^2), its spin lift, and its commutant in the Clifford algebra.</summary>
public sealed class Commutant
{
    public static readonly int[] Eta = [1, -1, -1, -1];
    public static readonly string[] FibNames = ["h01", "h02", "h03", "h12", "h13", "h23", "d1", "d2", "d3", "eta"];
    public readonly long[][,] Fib = new long[10][,];
    public readonly List<((int R, int S) Key, long[,] A)> Gens4 = [];
    public bool GLambdaInvariant, BasisOrthogonalForAllLambda, PreservesFormForAllLambda, Closes, SpinLiftOk;
    public (long G0, long G1)[] FibNorm = new (long, long)[10];
    public Fr[][,] Gens14 = [];           // lambda-independent: basis (e0..e3, fib...) unscaled
    public long[] Q = [];
    public long EtaScale = 1;
    public Cl Cl = null!;
    public long AdDen = 1;
    public List<(int Mask, long Coef)>[] AdS = [];   // AdDen x spin lift, per generator
    public readonly List<Inv> X = [];
    public int[] CountByDegreeModP = new int[15], CountByDegreeExact = new int[15];
    public Fr[][][] Struct = [];           // Struct[i][j] = coordinates of x_i x_j
    public Fr[,] Trace = new Fr[0, 0];
    public Fr[][,] Adm = [];
    public bool Closed = true;

    public sealed class Inv
    {
        public int Degree, PivotMask; public long PivotVal;
        public int[] Masks = []; public long[] Vals = [];
    }

    private static long[,] Sym(int i, int j) { var h = new long[4, 4]; h[i, j] += 1; h[j, i] += 1; return h; }
    private static long[,] Diag(params long[] d) { var h = new long[4, 4]; for (int i = 0; i < 4; i++) h[i, i] = d[i]; return h; }

    /// <summary>G_lambda(h,k) = tr(eta h eta k) - lambda tr(eta h) tr(eta k) as the pair (G0, G1), value G0 - lambda G1.</summary>
    public static (long G0, long G1) G(long[,] h, long[,] k)
    {
        long s = 0, th = 0, tk = 0;
        for (int a = 0; a < 4; a++)
        {
            th += Eta[a] * h[a, a]; tk += Eta[a] * k[a, a];
            for (int b = 0; b < 4; b++) s += Eta[a] * Eta[b] * h[a, b] * k[b, a];
        }
        return (s, th * tk);
    }

    /// <summary>delta h = -(A^T h + h A).</summary>
    public static long[,] Act(long[,] a, long[,] h)
    {
        var r = new long[4, 4];
        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++)
            {
                long s = 0;
                for (int k = 0; k < 4; k++) s += a[k, i] * h[k, j] + h[i, k] * a[k, j];
                r[i, j] = -s;
            }
        return r;
    }

    public Commutant()
    {
        Fib[0] = Sym(0, 1); Fib[1] = Sym(0, 2); Fib[2] = Sym(0, 3); Fib[3] = Sym(1, 2); Fib[4] = Sym(1, 3); Fib[5] = Sym(2, 3);
        Fib[6] = Diag(0, 1, -1, 0); Fib[7] = Diag(0, 1, 1, -2); Fib[8] = Diag(3, 1, 1, 1); Fib[9] = Diag(1, -1, -1, -1);
        for (int r = 0; r < 4; r++) for (int s = r + 1; s < 4; s++)
            {
                var a = new long[4, 4];
                a[r, s] += Eta[s]; a[s, r] -= Eta[r];
                Gens4.Add(((r, s), a));
            }
        // (a) invariance of G_lambda for symbolic lambda, on the standard basis of Sym^2
        var std = new List<long[,]>();
        for (int i = 0; i < 4; i++) for (int j = i; j < 4; j++) { var h = new long[4, 4]; h[i, j] = 1; h[j, i] = 1; std.Add(h); }
        GLambdaInvariant = true;
        foreach (var (_, a) in Gens4)
        {
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++)
                {
                    long s = 0; for (int k = 0; k < 4; k++) s += a[k, i] * Eta[k] * (k == j ? 1 : 0) + Eta[i] * (i == k ? 1 : 0) * a[k, j];
                    if (s != 0) GLambdaInvariant = false;       // A^T eta + eta A = 0
                }
            foreach (var h in std) foreach (var k in std)
                {
                    var (x0, x1) = G(Act(a, h), k); var (y0, y1) = G(h, Act(a, k));
                    if (x0 + y0 != 0 || x1 + y1 != 0) GLambdaInvariant = false;
                }
        }
        BasisOrthogonalForAllLambda = true;
        for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++)
            {
                var g = G(Fib[i], Fib[j]);
                if (i == j) FibNorm[i] = g; else if (g != (0, 0)) BasisOrthogonalForAllLambda = false;
            }
        // 14 x 14 matrices; coordinates of delta h in the fibre basis by the lambda = 0 form, then verified by reconstruction
        Gens14 = new Fr[6][,];
        for (int g = 0; g < 6; g++)
        {
            var a = Gens4[g].A;
            var m = Mx.Zero(14);
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) m[i, j] = (Fr)(int)a[i, j];
            for (int c = 0; c < 10; c++)
            {
                var dh = Act(a, Fib[c]);
                var co = new Fr[10];
                for (int r = 0; r < 10; r++) co[r] = Fr.Of(G(dh, Fib[r]).G0, FibNorm[r].G0);
                for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++)
                    {
                        Fr s = Fr.Zero; for (int r = 0; r < 10; r++) s += co[r] * (Fr)(int)Fib[r][i, j];
                        if (!(s - (Fr)(int)dh[i, j]).IsZero) throw new InvalidOperationException("fibre coordinates do not reconstruct");
                    }
                for (int r = 0; r < 10; r++) m[4 + r, 4 + c] = co[r];
            }
            Gens14[g] = m;
        }
        // M^T Q + Q M = 0 with Q = Q0 - lambda Q1
        PreservesFormForAllLambda = true;
        var q0 = new long[14]; var q1 = new long[14];
        for (int i = 0; i < 4; i++) q0[i] = Eta[i];
        for (int i = 0; i < 10; i++) { q0[4 + i] = FibNorm[i].G0; q1[4 + i] = FibNorm[i].G1; }
        foreach (var m in Gens14)
            for (int i = 0; i < 14; i++) for (int j = 0; j < 14; j++)
                {
                    if (!(m[j, i] * Fr.Of(q0[j], 1) + Fr.Of(q0[i], 1) * m[i, j]).IsZero) PreservesFormForAllLambda = false;
                    if (!(m[j, i] * Fr.Of(q1[j], 1) + Fr.Of(q1[i], 1) * m[i, j]).IsZero) PreservesFormForAllLambda = false;
                }
        // closure with the structure constants of the 4 x 4 matrices
        Closes = true;
        for (int x = 0; x < 6; x++) for (int y = 0; y < 6; y++)
            {
                var c14 = Mx.Comm(Gens14[x], Gens14[y]);
                var a = Gens4[x].A; var b = Gens4[y].A;
                var rec = Mx.Zero(14);
                for (int k = 0; k < 6; k++)
                {
                    var (r, s) = Gens4[k].Key;
                    long c4 = 0; for (int t = 0; t < 4; t++) c4 += a[r, t] * b[t, s] - b[r, t] * a[t, s];
                    var coef = Fr.Of(c4, Gens4[k].A[r, s]);
                    if (!coef.IsZero) rec = Mx.Add(rec, Mx.Scale(coef, Gens14[k]));
                }
                if (!Mx.Eq(c14, rec)) Closes = false;
            }
    }

    /// <summary>Fix lambda, build the Clifford algebra and the spin lift S(M) = (1/4) M^r_c gamma_r gamma^c.</summary>
    public void SetLambda(Fr lam)
    {
        var q = new Fr[14];
        for (int i = 0; i < 4; i++) q[i] = (Fr)Eta[i];
        for (int i = 0; i < 10; i++) q[4 + i] = Fr.Of(FibNorm[i].G0, 1) - lam * Fr.Of(FibNorm[i].G1, 1);
        EtaScale = (long)q[13].D;
        q[13] = q[13] * Fr.Of(EtaScale * EtaScale, 1);
        if (q.Any(x => !x.D.IsOne || x.IsZero)) throw new InvalidOperationException("non-integral or degenerate Clifford norm");
        Q = q.Select(x => (long)x.N).ToArray();
        Cl = new Cl(Q);
        var lifts = new List<Dictionary<int, Fr>>();
        foreach (var m0 in Gens14)
        {
            var m = (Fr[,])m0.Clone();
            for (int k = 0; k < 14; k++) { m[13, k] = m[13, k] / Fr.Of(EtaScale, 1); }
            for (int k = 0; k < 14; k++) { m[k, 13] = m[k, 13] * Fr.Of(EtaScale, 1); }
            var s = new Dictionary<int, Fr>();
            for (int r = 0; r < 14; r++) for (int c = 0; c < 14; c++)
                {
                    if (r == c || m[r, c].IsZero) continue;
                    var coef = m[r, c] / Fr.Of(Q[c] * 4, 1);
                    int mask = (1 << r) | (1 << c);
                    var cur = s.GetValueOrDefault(mask, Fr.Zero) + (r < c ? coef : -coef);
                    s[mask] = cur;
                }
            foreach (var k in s.Where(kv => kv.Value.IsZero).Select(kv => kv.Key).ToList()) s.Remove(k);
            lifts.Add(s);
            // derivation property [S, gamma_c] = sum_r M^r_c gamma_r
            for (int c = 0; c < 14; c++)
            {
                var got = new Fr[14]; for (int r = 0; r < 14; r++) got[r] = Fr.Zero;
                bool other = false;
                foreach (var (mask, v) in s)
                {
                    long d = Cl.Sign(mask, 1 << c) - Cl.Sign(1 << c, mask);
                    if (d == 0) continue;
                    int o = mask ^ (1 << c);
                    if (Cl.Deg(o) != 1) { other = true; continue; }
                    got[BitOperations.TrailingZeroCount(o)] += v * Fr.Of(d, 1);
                }
                SpinLiftOk = !other;
                for (int r = 0; r < 14; r++) if (!(got[r] - m[r, c]).IsZero) other = true;
                if (other) { SpinLiftOk = false; throw new InvalidOperationException("spin lift is not a derivation lift"); }
            }
        }
        BigInteger den = 1;
        foreach (var s in lifts) foreach (var v in s.Values) den = den * v.D / BigInteger.GreatestCommonDivisor(den, v.D);
        AdDen = (long)den;
        AdS = lifts.Select(s => s.Select(kv => (kv.Key, (long)(kv.Value.N * (den / kv.Value.D)))).ToList()).ToArray();
        SpinLiftOk = true;
    }

    /// <summary>Common kernel of the six ad(S) on the degree-d monomials: mod-p elimination, rational lift, exact verification.</summary>
    public List<Inv> InvariantsOfDegree(int d, long p, out int kernelModP)
    {
        var idx = Enumerable.Range(0, Cl.Dim).Where(j => Cl.Deg(j) == d).ToArray();
        int c = idx.Length;
        var loc = new Dictionary<int, int>();
        for (int i = 0; i < c; i++) loc[idx[i]] = i;
        // sparse columns per generator
        var cols = new List<(int Row, long Coef)>[6][];
        for (int g = 0; g < 6; g++)
        {
            cols[g] = new List<(int, long)>[c];
            for (int i = 0; i < c; i++)
            {
                var l = new List<(int, long)>();
                foreach (var (mask, coef) in AdS[g])
                {
                    long dd = Cl.Sign(mask, idx[i]) - Cl.Sign(idx[i], mask);
                    if (dd != 0) l.Add((loc[idx[i] ^ mask], coef * dd));
                }
                cols[g][i] = l;
            }
        }
        long[] Apply(int g, long[] v)
        {
            var r = new long[c];
            for (int i = 0; i < c; i++)
            {
                long x = v[i]; if (x == 0) continue;
                foreach (var (row, coef) in cols[g][i]) r[row] = La.Mod(r[row] + La.Mod(coef, p) * x, p);
            }
            return r;
        }
        // first generator: the sparsest one, by connected components
        int g0 = Enumerable.Range(0, 6).OrderBy(g => AdS[g].Count).First();
        var parent = Enumerable.Range(0, c).ToArray();
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        for (int i = 0; i < c; i++) foreach (var (row, _) in cols[g0][i]) { int a = Find(i), b = Find(row); if (a != b) parent[a] = b; }
        var comps = new Dictionary<int, List<int>>();
        for (int i = 0; i < c; i++) { int r = Find(i); if (!comps.TryGetValue(r, out var l)) comps[r] = l = []; l.Add(i); }
        var basis = new List<long[]>();
        foreach (var comp in comps.Values)
        {
            int m = comp.Count;
            var pos = new Dictionary<int, int>(); for (int i = 0; i < m; i++) pos[comp[i]] = i;
            // images of the unit vectors of the component
            var images = new List<long[]>();
            for (int i = 0; i < m; i++)
            {
                var img = new long[m];
                foreach (var (row, coef) in cols[g0][comp[i]]) img[pos[row]] = La.Mod(img[pos[row]] + coef, p);
                images.Add(img);
            }
            foreach (var comb in La.KernelOfImagesMod(images, m, p))
            {
                var v = new long[c];
                for (int i = 0; i < m; i++) v[comp[i]] = comb[i];
                basis.Add(v);
            }
        }
        for (int g = 0; g < 6; g++)
        {
            if (g == g0 || basis.Count == 0) continue;
            var images = basis.Select(v => Apply(g, v)).ToList();
            var ker = La.KernelOfImagesMod(images, c, p);
            var next = new List<long[]>();
            foreach (var comb in ker)
            {
                var v = new long[c];
                for (int t = 0; t < basis.Count; t++)
                {
                    long f = comb[t]; if (f == 0) continue;
                    var b = basis[t];
                    for (int i = 0; i < c; i++) if (b[i] != 0) v[i] = (v[i] + f * b[i]) % p;
                }
                next.Add(v);
            }
            basis = next;
        }
        kernelModP = basis.Count;
        var res = new List<Inv>();
        if (basis.Count == 0) return res;
        var piv = La.RrefMod(basis, c, p);
        long bound = (long)Math.Sqrt(p / 2.0) - 1;
        for (int k = 0; k < basis.Count; k++)
        {
            var fr = new Fr[c]; BigInteger l = 1;
            for (int i = 0; i < c; i++)
            {
                fr[i] = basis[k][i] == 0 ? Fr.Zero : La.Reconstruct(basis[k][i], p, bound) ?? throw new InvalidOperationException("rational reconstruction failed");
                l = l * fr[i].D / BigInteger.GreatestCommonDivisor(l, fr[i].D);
            }
            var x = new long[c];
            for (int i = 0; i < c; i++) x[i] = (long)(fr[i].N * (l / fr[i].D));
            // exact invariance under all six generators
            for (int g = 0; g < 6; g++)
            {
                var y = new BigInteger[c];
                for (int i = 0; i < c; i++) if (x[i] != 0) foreach (var (row, coef) in cols[g][i]) y[row] += (BigInteger)coef * x[i];
                if (y.Any(v => !v.IsZero)) throw new InvalidOperationException("lifted vector is not exactly invariant");
            }
            var nz = Enumerable.Range(0, c).Where(i => x[i] != 0).ToArray();
            res.Add(new Inv { Degree = d, PivotMask = idx[piv[k]], PivotVal = x[piv[k]], Masks = nz.Select(i => idx[i]).ToArray(), Vals = nz.Select(i => x[i]).ToArray() });
        }
        return res;
    }

    public Dictionary<int, BigInteger> Product(Inv a, Inv b)
    {
        var r = new Dictionary<int, BigInteger>();
        for (int i = 0; i < a.Masks.Length; i++)
            for (int j = 0; j < b.Masks.Length; j++)
            {
                int k = a.Masks[i] ^ b.Masks[j];
                var v = (BigInteger)a.Vals[i] * b.Vals[j] * Cl.Sign(a.Masks[i], b.Masks[j]);
                r[k] = r.GetValueOrDefault(k) + v;
            }
        foreach (var k in r.Where(kv => kv.Value.IsZero).Select(kv => kv.Key).ToList()) r.Remove(k);
        return r;
    }

    public Dictionary<int, BigInteger> MulMono(Inv a, int mono, bool monoOnLeft)
    {
        var r = new Dictionary<int, BigInteger>();
        for (int i = 0; i < a.Masks.Length; i++)
        {
            int k = a.Masks[i] ^ mono;
            r[k] = r.GetValueOrDefault(k) + (BigInteger)a.Vals[i] * (monoOnLeft ? Cl.Sign(mono, a.Masks[i]) : Cl.Sign(a.Masks[i], mono));
        }
        return r;
    }

    /// <summary>Coordinates of an element of the invariant algebra in the basis X, read off at the pivots and verified by exact reconstruction.</summary>
    public Fr[]? Coordinates(Dictionary<int, BigInteger> v)
    {
        int m = X.Count;
        var c = new Fr[m];
        var rest = new Dictionary<int, Fr>();
        foreach (var (k, val) in v) rest[k] = Fr.Of(val, 1);
        for (int i = 0; i < m; i++)
        {
            c[i] = v.TryGetValue(X[i].PivotMask, out var pv) ? Fr.Of(pv, X[i].PivotVal) : Fr.Zero;
            if (c[i].IsZero) continue;
            for (int t = 0; t < X[i].Masks.Length; t++)
            {
                var cur = rest.GetValueOrDefault(X[i].Masks[t], Fr.Zero) - c[i] * Fr.Of(X[i].Vals[t], 1);
                rest[X[i].Masks[t]] = cur;
            }
        }
        return rest.Values.All(x => x.IsZero) ? c : null;
    }

    public void BuildAlgebra()
    {
        int m = X.Count;
        Struct = new Fr[m][][];
        Trace = new Fr[m, m];
        for (int i = 0; i < m; i++)
        {
            Struct[i] = new Fr[m][];
            for (int j = 0; j < m; j++)
            {
                var pr = Product(X[i], X[j]);
                Trace[i, j] = pr.TryGetValue(0, out var sc) ? Fr.Of(sc, 1) : Fr.Zero;
                var co = Coordinates(pr);
                if (co is null) { Closed = false; co = Enumerable.Repeat(Fr.Zero, m).ToArray(); }
                Struct[i][j] = co;
            }
        }
        Adm = new Fr[m][,];
        for (int i = 0; i < m; i++)
        {
            Adm[i] = new Fr[m, m];
            for (int j = 0; j < m; j++) for (int k = 0; k < m; k++) Adm[i][k, j] = Struct[i][j][k] - Struct[j][i][k];
        }
    }

    public List<Fr[]> Centre()
    {
        int m = X.Count;
        var rs = new La.RowSpaceQ(m);
        for (int j = 0; j < m; j++) for (int k = 0; k < m; k++)
            {
                var row = new Fr[m]; bool nz = false;
                for (int i = 0; i < m; i++) { row[i] = Adm[i][k, j]; nz |= !row[i].IsZero; }
                if (nz) rs.Add(row);
            }
        return rs.NullSpace();
    }

    /// <summary>Basis (coordinate vectors) of the span of all commutators of the given elements.</summary>
    public List<Fr[]> DerivedOf(List<Fr[]> elems)
    {
        int m = X.Count;
        var rs = new La.RowSpaceQ(m);
        var ads = elems.Select(v => { var a = Mx.Zero(m); for (int i = 0; i < m; i++) if (!v[i].IsZero) a = Mx.Add(a, Mx.Scale(v[i], Adm[i])); return a; }).ToList();
        for (int i = 0; i < elems.Count; i++) for (int j = i + 1; j < elems.Count; j++)
            {
                var w = new Fr[m];
                for (int k = 0; k < m; k++) { Fr s = Fr.Zero; for (int t = 0; t < m; t++) if (!ads[i][k, t].IsZero && !elems[j][t].IsZero) s += ads[i][k, t] * elems[j][t]; w[k] = s; }
                rs.Add(w);
            }
        return rs.Rows;
    }

    public Fr[,] Killing()
    {
        int m = X.Count;
        var k = new Fr[m, m];
        for (int i = 0; i < m; i++) for (int j = i; j < m; j++) { var t = Mx.Tr(Mx.Mul(Adm[i], Adm[j])); k[i, j] = t; k[j, i] = t; }
        return k;
    }

    /// <summary>Elements of the invariant algebra commuting with gamma_a for all listed axes.</summary>
    public List<Fr[]> CommutingWithGammas(IEnumerable<int> axes)
    {
        int m = X.Count;
        var rs = new La.RowSpaceQ(m);
        foreach (int a in axes)
        {
            var rows = new Dictionary<int, Fr[]>();
            for (int i = 0; i < m; i++)
            {
                var l = MulMono(X[i], 1 << a, false); var r = MulMono(X[i], 1 << a, true);
                foreach (int k in l.Keys.Union(r.Keys))
                {
                    var d = l.GetValueOrDefault(k) - r.GetValueOrDefault(k);
                    if (d.IsZero) continue;
                    if (!rows.TryGetValue(k, out var row)) { row = Enumerable.Repeat(Fr.Zero, m).ToArray(); rows[k] = row; }
                    row[i] = Fr.Of(d, 1);
                }
            }
            foreach (var row in rows.Values) rs.Add(row);
        }
        return rs.NullSpace();
    }
}
