using Phase633;
using Phase635;

namespace Phase653;

/// <summary>A linear map from the 15-component field to one spinor: sum of (component, signed permutation, weight).</summary>
public sealed class Probe
{
    public readonly List<(int Comp, SignedPerm P, long W)> Terms = new();
    public static Probe Of(int comp, SignedPerm p, long w = 1) { var r = new Probe(); r.Terms.Add((comp, p, w)); return r; }
    public Probe Left(SignedPerm g, long w = 1) { var r = new Probe(); foreach (var (c, p, x) in Terms) r.Terms.Add((c, g.Mul(p), checked(x * w))); return r; }
    public static Probe Sum(params Probe[] ps) { var r = new Probe(); foreach (var p in ps) r.Terms.AddRange(p.Terms); return r; }
    public Probe Scale(long w) => Left(SignedPerm.Identity(), w);
}

/// <summary>Quadratic form q(Psi) = Psi^T B(p) Psi on the 960 real field components; the kinetic matrix is K = B + B^T.</summary>
public sealed class Form
{
    public const int Comps = 15, N = SignedPerm.N;
    public readonly Dictionary<(int, int), long[,]> B = new();
    private long[,] Blk(int a, int b) { if (!B.TryGetValue((a, b), out var m)) { m = new long[N, N]; B[(a, b)] = m; } return m; }

    /// <summary>Adds coef * L1(Psi)^T Ker L2(Psi), Ker = sum of weighted signed permutations.</summary>
    public void Add(Probe l1, IEnumerable<(SignedPerm P, long W)> ker, Probe l2, long coef)
    {
        if (coef == 0) return;
        foreach (var (kp, kw) in ker)
        {
            if (kw == 0) continue;
            foreach (var (c1, p1, w1) in l1.Terms)
            {
                var left = p1.Transpose().Mul(kp);
                foreach (var (c2, p2, w2) in l2.Terms)
                    Dm.AddPerm(Blk(c1, c2), left.Mul(p2), checked(coef * kw * w1 * w2));
            }
        }
    }

    public long Entry(int c1, int s1, int c2, int s2)
    {
        long v = 0;
        if (B.TryGetValue((c1, c2), out var m)) v += m[s1, s2];
        if (B.TryGetValue((c2, c1), out var m2)) v += m2[s2, s1];
        return v;
    }

    private List<(int A, int I, long X)>[,]? _cols;

    /// <summary>K applied to a field vector (K = B + B^T), through a column index.</summary>
    public long[][] Apply(long[][] u)
    {
        if (_cols is null)
        {
            var cols = new List<(int, int, long)>[Comps, N];
            void Put(int a, int i, int b2, int j, long x) { (cols[b2, j] ??= new List<(int, int, long)>()).Add((a, i, x)); }
            foreach (var ((a, b2), m) in B)
                for (int i = 0; i < N; i++)
                    for (int j = 0; j < N; j++)
                        if (m[i, j] != 0) { Put(a, i, b2, j, m[i, j]); Put(b2, j, a, i, m[i, j]); }
            _cols = cols;
        }
        var r = RealModel.Zero();
        for (int b2 = 0; b2 < Comps; b2++)
            for (int j = 0; j < N; j++)
            {
                long v = u[b2][j];
                if (v == 0) continue;
                var l = _cols[b2, j];
                if (l is null) continue;
                foreach (var (a, i, x) in l) r[a][i] = checked(r[a][i] + x * v);
            }
        return r;
    }
}

public sealed record Inertia(int Dim, int GaugeGeneric, int KernelNull, int Pos, int Neg, int Zero)
{
    public bool Healthy => (Pos == 0 || Neg == 0) && Zero == GaugeGeneric;
    public override string ToString() => $"({Pos},{Neg},{Zero}) gauge {GaugeGeneric}";
}

public sealed class KineticModel
{
    public readonly RealModel M;
    public readonly int[] CompOfIndex, StateOfIndex;     // 960 field coordinates
    public readonly int[,] IndexOf = new int[15, 128];
    public readonly int[] BlockOf;                        // Z2^3 character of each coordinate
    public const int Blocks = 8;

    public KineticModel(RealModel m)
    {
        M = m;
        var ci = new List<int>(); var si = new List<int>(); var bl = new List<int>();
        for (int c = 0; c < 15; c++)
            for (int s = 0; s < 128; s++)
            {
                IndexOf[c, s] = -1;
                if (m.Even(s) != (c == 0)) continue;
                IndexOf[c, s] = ci.Count; ci.Add(c); si.Add(s);
                // character under D_0j = e_0 f_0 e_j f_j (j = 1, 2, 3): elements of Spin(6) x Spin(4), diagonal in the Fock basis
                int ch = 0;
                for (int j = 1; j <= 3; j++)
                {
                    int sign = ((s >> 0) & 1) ^ ((s >> j) & 1);
                    if (c > 0)
                    {
                        int a = c - 1;   // e_i = i, f_i = 7 + i
                        if (a == 0 || a == 7 || a == j || a == 7 + j) sign ^= 1;
                    }
                    ch |= sign << (j - 1);
                }
                bl.Add(ch);
            }
        CompOfIndex = ci.ToArray(); StateOfIndex = si.ToArray(); BlockOf = bl.ToArray();
    }

    public int Dim => CompOfIndex.Length;

    // ---- kernels and probes -------------------------------------------------------------------------------
    /// <summary>beta p-slash = sum_mu eta_mu p_mu beta gamma_mu (p covariant components, order time, x, y, z).</summary>
    public List<(SignedPerm, long)> BetaSlash(long[] p) => M.Tangent.Select((a, i) => (M.Beta.Mul(M.G[a]), M.Eta[a] * p[i])).ToList();
    public List<(SignedPerm, long)> BetaOnly() => new() { (M.Beta, 1) };
    public List<(SignedPerm, long)> CSlash(long[] p) => M.Tangent.Select((a, i) => (M.C.Mul(M.G[a]), M.Eta[a] * p[i])).ToList();
    public List<(SignedPerm, long)> COnly() => new() { (M.C, 1) };

    public Probe Nu => Probe.Of(0, M.Id);
    public Probe Z(int a) => Probe.Of(a + 1, M.Id);
    public Probe TraceOf(int[] dirs) => Probe.Sum(dirs.Select(a => Probe.Of(a + 1, M.G[a], M.Eta[a])).ToArray());
    public Probe TraceOf(Func<int, Probe> psi, int[] dirs) => Probe.Sum(dirs.Select(a => psi(a).Left(M.G[a], M.Eta[a])).ToArray());
    public Probe PDot(Func<int, Probe> psi, long[] p) => Probe.Sum(M.Tangent.Select((a, i) => psi(a).Scale(M.Eta[a] * p[i])).ToArray());

    /// <summary>psi_mu p-slash psi^mu + 2x (p.psi) (gamma.psi) + y (gamma.psi) p-slash (gamma.psi), with weights (num over a common scale).</summary>
    public void AddVectorSpinor(Form f, Func<int, Probe> psi, long[] p, long cDiag, long cCross2, long cTrace)
    {
        var bs = BetaSlash(p);
        foreach (int a in M.Tangent) f.Add(psi(a), bs, psi(a), cDiag * M.Eta[a]);
        var tr = TraceOf(psi, M.Tangent);
        f.Add(PDot(psi, p), BetaOnly(), tr, cCross2);
        f.Add(tr, bs, tr, cTrace);
    }

    public void AddDirac(Form f, Probe chi, long[] p, long c) => f.Add(chi, BetaSlash(p), chi, c);

    // ---- analysis -----------------------------------------------------------------------------------------
    public bool RespectsBlocks(Form f)
    {
        foreach (var ((a, b), m) in f.B)
            for (int i = 0; i < 128; i++)
                for (int j = 0; j < 128; j++)
                {
                    if (m[i, j] == 0) continue;
                    int x = IndexOf[a, i], y = IndexOf[b, j];
                    if (x < 0 || y < 0) continue;   // states outside the half-spinor of the component: not field coordinates
                    if (BlockOf[x] != BlockOf[y] && f.Entry(a, i, b, j) != 0) return false;
                }
        return true;
    }

    private Fr[][] BlockMatrix(Form f, int[] idx)
    {
        int n = idx.Length;
        var a = new Fr[n][];
        for (int i = 0; i < n; i++)
        {
            a[i] = new Fr[n];
            for (int j = 0; j < n; j++) a[i][j] = Fr.Of(f.Entry(CompOfIndex[idx[i]], StateOfIndex[idx[i]], CompOfIndex[idx[j]], StateOfIndex[idx[j]]), 1);
        }
        return a;
    }

    /// <summary>
    /// build(p) gives the form at covariant momentum p. Gauge kernel = corank at a generic momentum; on-shell space =
    /// kernel at the null momentum; residue form = K(n), n = (1,0,0,0), restricted to it. Coordinates restricted to `active`.
    /// </summary>
    public Inertia Analyse(Func<long[], Form> build, long[] pNull, long[] pGeneric, bool[]? active = null, List<long[][]>[]? kernelOut = null)
    {
        var fn = build(pNull); var fg = build(pGeneric); var f0 = build(new long[] { 1, 0, 0, 0 });
        if (!RespectsBlocks(fn) || !RespectsBlocks(fg) || !RespectsBlocks(f0)) throw new InvalidOperationException("form does not respect the block structure");
        int dim = 0, gauge = 0, ker = 0, pos = 0, neg = 0, zero = 0;
        var results = new (int dim, int gauge, int ker, (int, int, int) inr, List<long[][]> kv)[Blocks];
        Parallel.For(0, Blocks, new ParallelOptions { MaxDegreeOfParallelism = 4 }, b =>
        {
            var idx = Enumerable.Range(0, Dim).Where(i => BlockOf[i] == b && (active is null || active[i])).ToArray();
            int n = idx.Length;
            if (n == 0) { results[b] = (0, 0, 0, (0, 0, 0), new List<long[][]>()); return; }
            int rg = Ker.Rank(BlockMatrix(fg, idx), n);
            var (_, nullBasis) = Ker.Solve(BlockMatrix(fn, idx), n);
            int k = nullBasis.Count;
            var k0 = BlockMatrix(f0, idx);
            var res = Mx.Zero(k);
            var kn = new Fr[k][];
            for (int x = 0; x < k; x++)
            {
                kn[x] = new Fr[n];
                for (int i = 0; i < n; i++)
                {
                    Fr s = Fr.Zero;
                    for (int j = 0; j < n; j++) if (!k0[i][j].IsZero && !nullBasis[x][j].IsZero) s += k0[i][j] * nullBasis[x][j];
                    kn[x][i] = s;
                }
            }
            for (int x = 0; x < k; x++)
                for (int y = x; y < k; y++)
                {
                    Fr s = Fr.Zero;
                    for (int i = 0; i < n; i++) if (!nullBasis[y][i].IsZero && !kn[x][i].IsZero) s += nullBasis[y][i] * kn[x][i];
                    res[x, y] = s; res[y, x] = s;
                }
            var kv = new List<long[][]>();
            if (kernelOut is not null)
                foreach (var nb in nullBasis)
                {
                    System.Numerics.BigInteger l = 1;
                    foreach (var q in nb) if (!q.IsZero) l = l * q.D / System.Numerics.BigInteger.GreatestCommonDivisor(l, q.D);
                    var vec = RealModel.Zero();
                    for (int i = 0; i < n; i++) if (!nb[i].IsZero) vec[CompOfIndex[idx[i]]][StateOfIndex[idx[i]]] = (long)(nb[i].N * (l / nb[i].D));
                    kv.Add(vec);
                }
            results[b] = (n, n - rg, k, Mx.Inertia(res), kv);
        });
        foreach (var r in results)
        {
            dim += r.dim; gauge += r.gauge; ker += r.ker; pos += r.inr.Item1; neg += r.inr.Item2; zero += r.inr.Item3;
        }
        if (kernelOut is not null) for (int b = 0; b < Blocks; b++) kernelOut[b] = results[b].kv;
        return new Inertia(dim, gauge, ker, pos, neg, zero);
    }

    /// <summary>Number of on-shell solutions lying entirely in a sector: dim(ker) - rank(complement(v)) over the kernel basis, block by block.</summary>
    public int PureSectorModes(List<long[][]>[] kernel, Func<long[][], long[][]> complement)
    {
        int total = 0;
        for (int b = 0; b < Blocks; b++)
        {
            if (kernel[b].Count == 0) continue;
            var idx = Enumerable.Range(0, Dim).Where(i => BlockOf[i] == b).ToArray();
            var rows = kernel[b].Select(v => { var c = complement(v); return idx.Select(i => Fr.Of(c[CompOfIndex[i]][StateOfIndex[i]], 1)).ToArray(); }).ToArray();
            total += kernel[b].Count - Ker.Rank(rows, idx.Length);
        }
        return total;
    }

    public bool[] ActiveComps(params int[] comps) { var set = comps.ToHashSet(); return CompOfIndex.Select(c => set.Contains(c)).ToArray(); }

    /// <summary>Inertia of the time density K(n) restricted to a subspace given by spanning integer vectors.</summary>
    public (int, int, int) TimeDensityOn(Form f0, List<long[][]> span)
    {
        // independent subset
        var rows = span.Select(v => Enumerable.Range(0, Dim).Select(i => Fr.Of(v[CompOfIndex[i]][StateOfIndex[i]], 1)).ToArray()).ToArray();
        var red = rows.Select(r => (Fr[])r.Clone()).ToArray();
        var piv = Ker.Rref(red, Dim);
        var basis = red.Take(piv.Count).ToArray();
        int k = basis.Length;
        var kb = new Fr[k][];
        for (int x = 0; x < k; x++)
        {
            var u = RealModel.Zero();
            // clear denominators
            System.Numerics.BigInteger l = 1;
            foreach (var q in basis[x]) if (!q.IsZero) l = l * q.D / System.Numerics.BigInteger.GreatestCommonDivisor(l, q.D);
            for (int i = 0; i < Dim; i++) if (!basis[x][i].IsZero) u[CompOfIndex[i]][StateOfIndex[i]] = (long)(basis[x][i].N * (l / basis[x][i].D));
            var ku = f0.Apply(u);
            kb[x] = new Fr[Dim];
            for (int i = 0; i < Dim; i++) { kb[x][i] = Fr.Of(ku[CompOfIndex[i]][StateOfIndex[i]], 1); basis[x][i] = Fr.Of(u[CompOfIndex[i]][StateOfIndex[i]], 1); }
        }
        var g = Mx.Zero(k);
        for (int x = 0; x < k; x++)
            for (int y = x; y < k; y++)
            {
                Fr s = Fr.Zero;
                for (int i = 0; i < Dim; i++) if (!basis[y][i].IsZero && !kb[x][i].IsZero) s += basis[y][i] * kb[x][i];
                g[x, y] = s; g[y, x] = s;
            }
        return Mx.Inertia(g);
    }
}
