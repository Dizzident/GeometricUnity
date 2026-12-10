using System.Numerics;
using Phase633;
using Phase643;

namespace Phase649;

/// <summary>32x32 integer matrices (dense), the Clifford algebra of R^10 in the phase643 Jordan-Wigner basis.</summary>
public static class L32
{
    public const int N = 32;
    public static long[,] Zero() => new long[N, N];
    public static long[,] Id() { var m = Zero(); for (int i = 0; i < N; i++) m[i, i] = 1; return m; }
    public static long[,] Mul(long[,] a, long[,] b)
    {
        var c = Zero();
        for (int i = 0; i < N; i++)
            for (int k = 0; k < N; k++)
            {
                long x = a[i, k];
                if (x == 0) continue;
                for (int j = 0; j < N; j++) if (b[k, j] != 0) c[i, j] = checked(c[i, j] + x * b[k, j]);
            }
        return c;
    }
    public static long[,] Mul(params long[][,] ms) { var r = ms[0]; for (int i = 1; i < ms.Length; i++) r = Mul(r, ms[i]); return r; }
    public static long[,] Lin(long ca, long[,] a, long cb, long[,] b)
    {
        var c = Zero();
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) c[i, j] = checked(ca * a[i, j] + cb * b[i, j]);
        return c;
    }
    public static long[,] Scale(long c, long[,] a) => Lin(c, a, 0, a);
    public static long[,] T(long[,] a) { var c = Zero(); for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) c[i, j] = a[j, i]; return c; }
    public static bool IsZero(long[,] a) { foreach (var x in a) if (x != 0) return false; return true; }
    public static bool Eq(long[,] a, long[,] b) { for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) if (a[i, j] != b[i, j]) return false; return true; }
    public static long[,] DivExact(long[,] a, long d)
    {
        var c = Zero();
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) { if (a[i, j] % d != 0) throw new InvalidOperationException("inexact division"); c[i, j] = a[i, j] / d; }
        return c;
    }
    /// <summary>Real matrix of a Gaussian-integer matrix that must be real.</summary>
    public static long[,] FromReal(Gi[,] g)
    {
        var c = Zero();
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) { if (g[i, j].Im != 0) throw new InvalidOperationException("matrix is not real in the weight basis"); c[i, j] = g[i, j].Re; }
        return c;
    }
}

/// <summary>Sparse bilinear form between two coordinate spaces.</summary>
public sealed class Ten
{
    public readonly int DA, DB;
    public readonly Dictionary<(int, int), Fr> E = new();
    public string Label = "";
    public Ten(int da, int db) { DA = da; DB = db; }
    public Fr this[int i, int j] => E.TryGetValue((i, j), out var v) ? v : Fr.Zero;
    public void Add(int i, int j, Fr v)
    {
        if (v.IsZero) return;
        var s = this[i, j] + v;
        if (s.IsZero) E.Remove((i, j)); else E[(i, j)] = s;
    }
    public bool IsZero => E.Count == 0;
    public Ten Transposed() { var t = new Ten(DB, DA) { Label = Label }; foreach (var (k, v) in E) t.E[(k.Item2, k.Item1)] = v; return t; }
    public static Ten Lin(Fr ca, Ten a, Fr cb, Ten b)
    {
        var t = new Ten(a.DA, a.DB);
        foreach (var (k, v) in a.E) t.Add(k.Item1, k.Item2, ca * v);
        foreach (var (k, v) in b.E) t.Add(k.Item1, k.Item2, cb * v);
        return t;
    }
    public Ten Symmetrised() => Lin(Fr.Of(1, 2), this, Fr.Of(1, 2), Transposed());
    public bool IsSymmetric() { foreach (var (k, v) in E) if (this[k.Item2, k.Item1] != v) return false; return true; }
}

/// <summary>A root vector A_j^s A_k^t of so(10,C) (j != k), weight s e_j + t e_k.</summary>
public readonly record struct Root(int J, int S, int K, int T)
{
    public int[] Shift2() { var a = new int[5]; a[J] += 2 * S; a[K] += 2 * T; return a; }
    public Root Neg() => new(K, -T, J, -S);
}

/// <summary>A coordinate space: the 16 (spinor states), or the traceless part of 10 (x) 16-type (144 coordinates).</summary>
public sealed class Space
{
    public string Name = "";
    public int Dim;
    public int RawDim;
    public int[][] W = Array.Empty<int[]>();                     // doubled so(10) weights
    public (int Raw, long C)[][] Vec = Array.Empty<(int, long)[]>(); // coordinate basis vectors over raw states
    public int[] CoordOfRaw = Array.Empty<int>();                // raw -> coordinate, -1 for the eliminated reference states
    public bool IsVectorSpinor;
    public readonly Dictionary<Root, (int M, long C)[][]> OpCache = new();
    public Dictionary<long, List<int>> ByWeight = new();

    public static long WKey(int[] w) { long k = 0; for (int i = 0; i < 5; i++) k = k * 64 + (w[i] + 32); return k; }

    /// <summary>Hermitian Gram entry of two coordinate basis vectors (families: orthonormal; vector index: each complex direction has norm^2 1/2).</summary>
    public Fr Gram(int a, int b)
    {
        if (!IsVectorSpinor) return a == b ? Fr.One : Fr.Zero;
        long s = 0;
        foreach (var (ra, ca) in Vec[a]) foreach (var (rb, cb) in Vec[b]) if (ra == rb) s += ca * cb;
        return Fr.Of(s, 2);
    }

    /// <summary>Coordinates of a raw vector that lies in the space; throws when it does not.</summary>
    public (int M, long C)[] Coordinates(Dictionary<int, long> raw)
    {
        var res = new List<(int, long)>();
        var check = new Dictionary<int, long>(raw);
        foreach (var (r, c) in raw)
        {
            if (c == 0) continue;
            int m = CoordOfRaw[r];
            if (m < 0) continue;
            res.Add((m, c));
            foreach (var (rr, cc) in Vec[m]) check[rr] = check.GetValueOrDefault(rr) - c * cc;
        }
        foreach (var v in check.Values) if (v != 0) throw new InvalidOperationException($"vector leaves the space {Name}");
        return res.ToArray();
    }
}

/// <summary>
/// Explicit model in the weight basis. Spinors: the 32 Jordan-Wigner states. Vector index: the ten complex
/// directions A_k^+, A_k^- (raising / lowering Clifford elements), so that every state has a definite weight and
/// every tensor is real (the charge-conjugation matrix is used without its overall factor of i).
/// </summary>
public static class Ex
{
    public static readonly long[][,] Ap = new long[5][,], Am = new long[5][,];
    public static readonly long[,] Cp, G11, Om, Pg, PgInv;
    public static readonly int[][] W2 = new int[32][];
    public static readonly int[] SPlus = Cl.Plus, SMinus = Enumerable.Range(0, 32).Where(s => BitOperations.PopCount((uint)s) % 2 == 1).ToArray();
    public static readonly Space F, Zm, Zp;
    public static readonly int[] PVec = new int[10];   // P on the vector index: kappa -> kappa'
    public static readonly long[] PVecSign = new long[10];

    public static long[,] A(int kappa) => kappa % 2 == 0 ? Ap[kappa / 2] : Am[kappa / 2];
    public static int Kappa(int k, int eps) => 2 * k + (eps > 0 ? 0 : 1);

    static Ex()
    {
        for (int k = 0; k < 5; k++)
        {
            var g0 = Cl.Dense(Single(1 << (2 * k)));
            var g1 = Cl.Dense(Single(1 << (2 * k + 1)));
            var p = new long[32, 32]; var m = new long[32, 32];
            for (int i = 0; i < 32; i++)
                for (int j = 0; j < 32; j++)
                {
                    var plus = g0[i, j] + Gi.I * g1[i, j];
                    var minus = g0[i, j] - Gi.I * g1[i, j];
                    if (plus.Im != 0 || minus.Im != 0 || plus.Re % 2 != 0 || minus.Re % 2 != 0) throw new InvalidOperationException("raising/lowering elements are not real integer matrices");
                    p[i, j] = plus.Re / 2; m[i, j] = minus.Re / 2;
                }
            Ap[k] = p; Am[k] = m;
        }
        var c = L32.Id();
        for (int k = 0; k < 5; k++) c = L32.Mul(c, L32.Lin(1, Ap[k], -1, Am[k]));
        Cp = c;
        G11 = L32.Zero();
        for (int s = 0; s < 32; s++) G11[s, s] = BitOperations.PopCount((uint)s) % 2 == 0 ? 1 : -1;
        Om = L32.FromReal(Cl.Dense(Single((1 << 6) | (1 << 7) | (1 << 8) | (1 << 9))));
        Pg = L32.FromReal(Cl.Dense(Single((1 << 5) | (1 << 9))));
        PgInv = L32.Scale(-1, Pg);
        if (!L32.Eq(L32.Mul(Pg, PgInv), L32.Id())) throw new InvalidOperationException("reflection element inverse");
        for (int s = 0; s < 32; s++)
        {
            W2[s] = new int[5];
            for (int k = 0; k < 5; k++)
            {
                long d = L32.Mul(Ap[k], Am[k])[s, s];
                if (d != 0 && d != 1) throw new InvalidOperationException("number operator");
                W2[s][k] = d == 1 ? 1 : -1;
            }
        }
        for (int kappa = 0; kappa < 10; kappa++)
        {
            var img = L32.Mul(Pg, A(kappa), PgInv);
            int found = -1; long sign = 0;
            for (int k2 = 0; k2 < 10; k2++)
                foreach (long sg in new long[] { 1, -1 })
                    if (L32.Eq(img, L32.Scale(sg, A(k2)))) { found = k2; sign = sg; }
            if (found < 0) throw new InvalidOperationException("reflection does not permute the vector basis");
            PVec[kappa] = found; PVecSign[kappa] = sign;
        }
        F = BuildSpinorSpace();
        Zm = BuildVectorSpinor("Z-", SMinus);
        Zp = BuildVectorSpinor("Z+", SPlus);
    }

    public static Gi[] Single(int mask) { var f = new Gi[1024]; f[mask] = Gi.One; return f; }

    private static Space BuildSpinorSpace()
    {
        var sp = new Space { Name = "16", Dim = 16, RawDim = 32, IsVectorSpinor = false };
        sp.W = SPlus.Select(s => (int[])W2[s].Clone()).ToArray();
        sp.Vec = SPlus.Select(s => new[] { (s, 1L) }).ToArray();
        sp.CoordOfRaw = Enumerable.Repeat(-1, 32).ToArray();
        for (int i = 0; i < 16; i++) sp.CoordOfRaw[SPlus[i]] = i;
        Index(sp);
        return sp;
    }

    private static void Index(Space sp)
    {
        for (int j = 0; j < sp.Dim; j++)
        {
            long key = Space.WKey(sp.W[j]);
            if (!sp.ByWeight.TryGetValue(key, out var l)) sp.ByWeight[key] = l = new List<int>();
            l.Add(j);
        }
    }

    private static Space BuildVectorSpinor(string name, int[] spinorStates)
    {
        var sp = new Space { Name = name, RawDim = 320, IsVectorSpinor = true };
        sp.CoordOfRaw = Enumerable.Repeat(-2, 320).ToArray();
        // group raw states by the image of the trace map sum_kappa A_kappa psi^kappa
        var byImage = new SortedDictionary<int, List<(int Raw, long C)>>();
        var free = new List<int>();
        foreach (int kappa in Enumerable.Range(0, 10))
            foreach (int s in spinorStates)
            {
                int raw = kappa * 32 + s;
                int t = -1; long cc = 0;
                for (int i = 0; i < 32; i++) if (A(kappa)[i, s] != 0) { t = i; cc = A(kappa)[i, s]; }
                if (t < 0) { free.Add(raw); continue; }
                if (cc != 1 && cc != -1) throw new InvalidOperationException("unexpected trace coefficient");
                if (!byImage.TryGetValue(t, out var l)) byImage[t] = l = new List<(int, long)>();
                l.Add((raw, cc));
            }
        var vecs = new List<(int, long)[]>();
        foreach (var (_, l) in byImage)
        {
            var (r0, c0) = l[0];
            sp.CoordOfRaw[r0] = -1;
            for (int i = 1; i < l.Count; i++)
            {
                sp.CoordOfRaw[l[i].Raw] = vecs.Count;
                vecs.Add(new[] { (l[i].Raw, 1L), (r0, -l[i].C * c0) });
            }
        }
        foreach (int raw in free) { sp.CoordOfRaw[raw] = vecs.Count; vecs.Add(new[] { (raw, 1L) }); }
        sp.Vec = vecs.ToArray();
        sp.Dim = vecs.Count;
        sp.W = sp.Vec.Select(v => RawWeight(v[0].Raw)).ToArray();
        foreach (var v in sp.Vec) foreach (var (r, _) in v) if (!RawWeight(r).SequenceEqual(RawWeight(v[0].Raw))) throw new InvalidOperationException("basis vector without a definite weight");
        Index(sp);
        return sp;
    }

    public static int[] RawWeight(int raw)
    {
        int kappa = raw / 32, s = raw % 32;
        var w = (int[])W2[s].Clone();
        w[kappa / 2] += kappa % 2 == 0 ? 2 : -2;
        return w;
    }

    private static readonly Dictionary<Root, long[,]> SpinCache = new();
    public static long[,] Spin(Root r)
    {
        lock (SpinCache)
        {
            if (!SpinCache.TryGetValue(r, out var m)) SpinCache[r] = m = L32.Mul(A(Kappa(r.J, r.S)), A(Kappa(r.K, r.T)));
            return m;
        }
    }

    /// <summary>Action of a root vector on a raw basis state (commutator on the vector index, left multiplication on the spinor).</summary>
    public static Dictionary<int, long> RawAction(Space sp, Root r, int raw)
    {
        var res = new Dictionary<int, long>();
        var x = Spin(r);
        if (!sp.IsVectorSpinor)
        {
            for (int i = 0; i < 32; i++) if (x[i, raw] != 0) res[i] = x[i, raw];
            return res;
        }
        int kappa = raw / 32, s = raw % 32, m = kappa / 2, rho = kappa % 2 == 0 ? 1 : -1;
        for (int i = 0; i < 32; i++) if (x[i, s] != 0) res[kappa * 32 + i] = x[i, s];
        // [A_j^s A_k^t, A_m^rho] = delta_{km} delta_{rho,-t} A_j^s - delta_{jm} delta_{rho,-s} A_k^t
        if (m == r.K && rho == -r.T) { int t = Kappa(r.J, r.S) * 32 + s; res[t] = res.GetValueOrDefault(t) + 1; }
        if (m == r.J && rho == -r.S) { int t = Kappa(r.K, r.T) * 32 + s; res[t] = res.GetValueOrDefault(t) - 1; }
        return res;
    }

    public static (int M, long C)[][] Op(Space sp, Root r)
    {
        lock (sp.OpCache)
        {
            if (sp.OpCache.TryGetValue(r, out var cached)) return cached;
            var cols = new (int, long)[sp.Dim][];
            for (int j = 0; j < sp.Dim; j++)
            {
                var acc = new Dictionary<int, long>();
                foreach (var (raw, c) in sp.Vec[j])
                    foreach (var (t, v) in RawAction(sp, r, raw)) acc[t] = acc.GetValueOrDefault(t) + c * v;
                cols[j] = sp.Coordinates(acc);
            }
            sp.OpCache[r] = cols;
            return cols;
        }
    }

    /// <summary>The reflection P = r5 r9 on coordinates.</summary>
    public static (int M, long C)[][] POp(Space sp)
    {
        var cols = new (int, long)[sp.Dim][];
        for (int j = 0; j < sp.Dim; j++)
        {
            var acc = new Dictionary<int, long>();
            foreach (var (raw, c) in sp.Vec[j])
            {
                if (!sp.IsVectorSpinor)
                {
                    for (int i = 0; i < 32; i++) if (Pg[i, raw] != 0) acc[i] = acc.GetValueOrDefault(i) + c * Pg[i, raw];
                }
                else
                {
                    int kappa = raw / 32, s = raw % 32;
                    for (int i = 0; i < 32; i++)
                        if (Pg[i, s] != 0) { int t = PVec[kappa] * 32 + i; acc[t] = acc.GetValueOrDefault(t) + c * PVecSign[kappa] * Pg[i, s]; }
                }
            }
            cols[j] = sp.Coordinates(acc);
        }
        return cols;
    }

    public static Ten Transform(Ten t, (int M, long C)[][] opA, (int M, long C)[][] opB)
    {
        // t'(x,y) = t(Px, Py)
        var res = new Ten(t.DA, t.DB);
        for (int j = 0; j < t.DA; j++)
            for (int jp = 0; jp < t.DB; jp++)
            {
                Fr s = Fr.Zero;
                foreach (var (m, c) in opA[j]) foreach (var (mp, cp) in opB[jp]) { var v = t[m, mp]; if (!v.IsZero) s += (Fr)(int)(c * cp) * v; }
                res.Add(j, jp, s);
            }
        return res;
    }

    // ---- generator sets ---------------------------------------------------------------------------------
    private static Root[] WithNeg(params Root[] r) => r.Concat(r.Select(x => x.Neg())).ToArray();
    public static readonly Root[] GenSo10 = WithNeg(new Root(0, 1, 1, -1), new Root(1, 1, 2, -1), new Root(2, 1, 3, -1), new Root(3, 1, 4, -1), new Root(3, 1, 4, 1));
    public static readonly Root[] GenK = WithNeg(new Root(0, 1, 1, -1), new Root(1, 1, 2, -1), new Root(1, 1, 2, 1), new Root(3, 1, 4, -1), new Root(3, 1, 4, 1));
    public static readonly Root[] GenH = WithNeg(new Root(0, 1, 1, -1), new Root(1, 1, 2, -1), new Root(3, 1, 4, 1));
    // negative root vectors of k relative to lambda = (1,1,1,1,-1) that are not in h, and their opposites
    public static readonly Root[] KLowering = { new(0, -1, 1, -1), new(0, -1, 2, -1), new(1, -1, 2, -1), new(3, -1, 4, 1) };
    public static readonly Root[] KRaising = { new(0, 1, 1, 1), new(0, 1, 2, 1), new(1, 1, 2, 1), new(3, 1, 4, -1) };

    // ---- bilinears from Clifford-valued coefficient objects ---------------------------------------------
    /// <summary>chi^T C' X chi' on the 16 x 16.</summary>
    public static Ten FF(long[,] x)
    {
        var m = L32.Mul(Cp, x);
        var t = new Ten(16, 16);
        for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++) t.Add(i, j, (Fr)(int)m[SPlus[i], SPlus[j]]);
        return t;
    }

    /// <summary>sum_kappa chi^T C' X^kappa psi^kappa, chi in the 16, psi in the vector-spinor space.</summary>
    public static Ten FZ(Space z, Func<int, long[,]?> x)
    {
        var t = new Ten(16, z.Dim);
        var mats = new long[10][,];
        for (int kappa = 0; kappa < 10; kappa++) { var xk = x(kappa); mats[kappa] = xk is null ? L32.Zero() : L32.Mul(Cp, xk); }
        for (int j = 0; j < z.Dim; j++)
            foreach (var (raw, c) in z.Vec[j])
            {
                var m = mats[raw / 32]; int s = raw % 32;
                for (int i = 0; i < 16; i++) if (m[SPlus[i], s] != 0) t.Add(i, j, (Fr)(int)(c * m[SPlus[i], s]));
            }
        return t;
    }

    /// <summary>sum psi^{kappa T} C' X^{kappa kappa'} psi'^{kappa'}.</summary>
    public static Ten ZZ(Space za, Space zb, Func<int, int, long[,]?> x)
    {
        var t = new Ten(za.Dim, zb.Dim);
        var mats = new long[10, 10][,];
        for (int a = 0; a < 10; a++) for (int b = 0; b < 10; b++) { var xab = x(a, b); if (xab is not null && !L32.IsZero(xab)) mats[a, b] = L32.Mul(Cp, xab); }
        for (int j = 0; j < za.Dim; j++)
            for (int jp = 0; jp < zb.Dim; jp++)
            {
                long s = 0;
                foreach (var (ra, ca) in za.Vec[j])
                    foreach (var (rb, cb) in zb.Vec[jp])
                    {
                        var m = mats[ra / 32, rb / 32];
                        if (m is null) continue;
                        s += ca * cb * m[ra % 32, rb % 32];
                    }
                if (s != 0) t.Add(j, jp, (Fr)(int)s);
            }
        return t;
    }

    /// <summary>Twice the Clifford image of the contraction of a degree-p form with the complex direction kappa: A_kappa G - (-1)^p G A_kappa.</summary>
    public static long[,] Contract2(int kappa, long[,] g, int degree) =>
        L32.Lin(1, L32.Mul(A(kappa), g), degree % 2 == 0 ? -1 : 1, L32.Mul(g, A(kappa)));

    /// <summary>Clifford image of a form given in the complex monomial basis of phase643 (must be real in the weight basis).</summary>
    public static long[,] FormMatrix(Dictionary<int, long> complexMonomials) => L32.FromReal(Cl.Dense(Cx.ToReal(complexMonomials)));

    public static int HKeyOf(int[] w, out int grade10)
    {
        int c1 = (w[0] - w[1]) / 2, c2 = (w[1] - w[2]) / 2, t = (w[3] + w[4]) / 2, y6 = -(w[0] + w[1] + w[2]) + 3 * (w[3] - w[4]) / 2;
        grade10 = w[0] + w[1] + w[2] + w[3] - w[4];
        return ((c1 + 8) * 17 + (c2 + 8)) * 4096 + (t + 8) * 128 + (y6 + 60);
    }
    public static int[] HKeyParts(int[] w) => new[] { (w[0] - w[1]) / 2, (w[1] - w[2]) / 2, (w[3] + w[4]) / 2, -(w[0] + w[1] + w[2]) + 3 * (w[3] - w[4]) / 2 };
}

/// <summary>Exact sparse solver for the space of bilinears annihilated by a set of root vectors, at a given grade.</summary>
public static class Solver
{
    public static List<Ten> Invariants(Space a, Space b, bool symmetric, int grade, IEnumerable<Root> gens)
    {
        var target = Rep.Lam2.Select(x => grade * x).ToArray();
        var unknown = new Dictionary<(int, int), int>();
        var list = new List<(int, int)>();
        var tmp = new int[5];
        for (int j = 0; j < a.Dim; j++)
        {
            for (int i = 0; i < 5; i++) tmp[i] = target[i] - a.W[j][i];
            if (!b.ByWeight.TryGetValue(Space.WKey(tmp), out var partners)) continue;
            foreach (int jp in partners)
            {
                if (symmetric && jp < j) continue;
                unknown[(j, jp)] = list.Count; list.Add((j, jp));
            }
        }
        int n = list.Count;
        if (n == 0) return new List<Ten>();
        int U(int j, int jp) => symmetric && jp < j ? unknown[(jp, j)] : unknown[(j, jp)];

        var pivots = new Dictionary<int, Dictionary<int, Fr>>();
        void AddRow(Dictionary<int, Fr> row)
        {
            while (true)
            {
                foreach (var key in row.Where(kv => kv.Value.IsZero).Select(kv => kv.Key).ToList()) row.Remove(key);
                if (row.Count == 0) return;
                int c = row.Keys.Min();
                if (pivots.TryGetValue(c, out var p))
                {
                    var f = row[c];
                    foreach (var (k, v) in p) row[k] = (row.TryGetValue(k, out var old) ? old : Fr.Zero) - f * v;
                }
                else
                {
                    var inv = Fr.One / row[c];
                    foreach (var k in row.Keys.ToList()) row[k] = row[k] * inv;
                    pivots[c] = row;
                    return;
                }
            }
        }
        foreach (var g in gens)
        {
            var sh = g.Shift2();
            var opA = Ex.Op(a, g); var opB = Ex.Op(b, g);
            for (int j = 0; j < a.Dim; j++)
            {
                for (int i = 0; i < 5; i++) tmp[i] = target[i] - a.W[j][i] - sh[i];
                if (!b.ByWeight.TryGetValue(Space.WKey(tmp), out var partners)) continue;
                foreach (int jp in partners)
                {
                    var row = new Dictionary<int, Fr>();
                    foreach (var (m, c) in opA[j]) { int u = U(m, jp); row[u] = (row.TryGetValue(u, out var o) ? o : Fr.Zero) + (Fr)(int)c; }
                    foreach (var (mp, c) in opB[jp]) { int u = U(j, mp); row[u] = (row.TryGetValue(u, out var o) ? o : Fr.Zero) + (Fr)(int)c; }
                    AddRow(row);
                }
            }
        }
        // null space by back-substitution
        var free = Enumerable.Range(0, n).Where(c => !pivots.ContainsKey(c)).ToList();
        var result = new List<Ten>();
        var pivotCols = pivots.Keys.OrderByDescending(c => c).ToList();
        foreach (int f in free)
        {
            var x = new Fr[n];
            for (int i = 0; i < n; i++) x[i] = Fr.Zero;
            x[f] = Fr.One;
            foreach (int pc in pivotCols)
            {
                Fr s = Fr.Zero;
                foreach (var (k, v) in pivots[pc]) if (k != pc && !x[k].IsZero) s += v * x[k];
                x[pc] = -s;
            }
            BigInteger lcm = BigInteger.One;
            foreach (var v in x) if (!v.IsZero) lcm = lcm / BigInteger.GreatestCommonDivisor(lcm, v.D) * v.D;
            var t = new Ten(a.Dim, b.Dim);
            for (int i = 0; i < n; i++)
            {
                if (x[i].IsZero) continue;
                var val = x[i] * Fr.Of(lcm, 1);
                var (j, jp) = list[i];
                t.Add(j, jp, val);
                if (symmetric && j != jp) t.Add(jp, j, val);
            }
            result.Add(t);
        }
        return result;
    }

    /// <summary>Residual of the invariance equations for a given tensor (control).</summary>
    public static bool IsAnnihilated(Space a, Space b, Ten t, IEnumerable<Root> gens)
    {
        foreach (var g in gens)
        {
            var opA = Ex.Op(a, g); var opB = Ex.Op(b, g);
            for (int j = 0; j < a.Dim; j++)
                for (int jp = 0; jp < b.Dim; jp++)
                {
                    Fr s = Fr.Zero;
                    foreach (var (m, c) in opA[j]) { var v = t[m, jp]; if (!v.IsZero) s += (Fr)(int)c * v; }
                    foreach (var (mp, c) in opB[jp]) { var v = t[j, mp]; if (!v.IsZero) s += (Fr)(int)c * v; }
                    if (!s.IsZero) return false;
                }
        }
        return true;
    }

    public static Fr[] Flatten(Ten t, List<(int, int)> support) => support.Select(k => t[k.Item1, k.Item2]).ToArray();

    public static int Rank(IReadOnlyList<Ten> ts)
    {
        if (ts.Count == 0) return 0;
        var support = ts.SelectMany(t => t.E.Keys).Distinct().ToList();
        if (support.Count == 0) return 0;
        return Phase647.Lin.Rank(ts.Select(t => Flatten(t, support)));
    }

    /// <summary>A maximal independent subset, in order.</summary>
    public static List<Ten> Independent(IReadOnlyList<Ten> ts)
    {
        var res = new List<Ten>();
        int r = 0;
        foreach (var t in ts)
        {
            if (t.IsZero) continue;
            res.Add(t);
            int nr = Rank(res);
            if (nr == r) res.RemoveAt(res.Count - 1); else r = nr;
        }
        return res;
    }

    public static bool InSpan(IReadOnlyList<Ten> basis, Ten t) => Rank(basis.Append(t).ToList()) == Rank(basis);
}
