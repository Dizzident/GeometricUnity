using System.Numerics;
using Phase633;

namespace Phase656;

/// <summary>One symmetry block of a first-order system: H(E, k) = E St + k Sz + Mm as sesquilinear forms in a (possibly non-orthonormal) basis.</summary>
public sealed class Blk
{
    public int N;
    public Gz[,] St = new Gz[0, 0], Sz = new Gz[0, 0], Mm = new Gz[0, 0], Gram = new Gz[0, 0], J = new Gz[0, 0];
    public int Sigma6;
    public string Class = "";
    public int[]? Comp;      // field component of each basis vector (only without a subspace)
    public bool[]? Even;     // Fock parity of each basis vector

    public Gz[,] H(long e, long k)
    {
        var h = new Gz[N, N];
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) h[i, j] = (BigInteger)e * St[i, j] + (BigInteger)k * Sz[i, j] + Mm[i, j];
        return h;
    }
}

public sealed record KernelResult(int Dim, int Kernel, SortedDictionary<string, int> ByClass, int Pos, int Neg, int Zero)
{
    public int Rank => Dim - Kernel;
    public string Residue => $"({Pos},{Neg},{Zero})";
}

public sealed class MassResult
{
    public int Dim, SingularBlocks, ZeroRoots, NonzeroRoots, InfiniteRoots, DistinctNonzero, DistinctReal;
    public bool AllReal, Even, Reliable = true;
    public string SquareFreePolynomial = "";
    public List<(Fr Root, int Mult, int Pos, int Neg, int Zero)> Rational = new();
    public List<double> Approx = new();
    public int RationalSquares, DistinctSquares;
    /// <summary>Rational values of E^2: modes per sign of E, and the summed inertia of the time form on the two kernels (+E and -E).</summary>
    public List<(Fr X, int ModesPerSign, int Pos, int Neg, int Zero)> MassSquared = new();
    public List<string> MassSquaredRatiosToSmallest = new();
    public Dictionary<string, object> ToJson() => new()
    {
        ["fieldComponents"] = Dim, ["blocksWithIdenticallyVanishingDeterminant"] = SingularBlocks, ["rootsAtZeroEnergy"] = ZeroRoots,
        ["nonzeroRootsWithMultiplicity"] = NonzeroRoots, ["rootsAtInfinity_constraints"] = InfiniteRoots,
        ["distinctNonzeroRoots"] = DistinctNonzero, ["distinctRealNonzeroRoots"] = DistinctReal, ["allRootsReal"] = AllReal, ["spectrumSymmetricUnderEnergySign"] = Even,
        ["squareFreePolynomialOfNonzeroRoots"] = SquareFreePolynomial,
        ["rationalRoots"] = Rational.Select(r => new Dictionary<string, object> { ["restEnergy"] = r.Root.ToString(), ["complexMultiplicity"] = r.Mult, ["timeFormInertiaOnKernel_pos_neg_zero"] = $"({r.Pos},{r.Neg},{r.Zero})" }).ToList(),
        ["realRootsDecimalDisplayOnly"] = Approx.Select(x => Math.Round(x, 9)).ToList(),
        ["distinctValuesOfEnergySquared"] = DistinctSquares, ["rationalValuesOfEnergySquared"] = RationalSquares,
        ["rationalEnergySquared"] = MassSquared.Select(m => new Dictionary<string, object> { ["energySquared"] = m.X.ToString(), ["complexModesPerEnergySign"] = m.ModesPerSign, ["timeFormInertiaSummedOverBothSigns_pos_neg_zero"] = $"({m.Pos},{m.Neg},{m.Zero})" }).ToList(),
        ["energySquaredRatiosToSmallestPositiveRationalOne"] = MassSquaredRatiosToSmallest,
        ["exhaustive"] = Reliable,
    };
}

public sealed class Sys
{
    public readonly List<Blk> B = new();
    public string Name = "";
    public bool Hermitian = true;
    public int Dim => B.Sum(b => b.N);

    /// <summary>
    /// Builds the 64 blocks from sparse real operators. massForm is the bilinear form matrix B of Psi^T B Psi (or of Psibar^T B Psi):
    /// Hermitian reading Mm = i (B - B^T); operator reading Mm = 2 i B. subspace: optional real projector-like operator whose image is the field space.
    /// </summary>
    public static Sys Build(string name, Blocks bl, Op st, Op sz, Op? massForm, bool hermitian, Op twoJ, Op? subspace, Func<int, string> classOf)
    {
        var sys = new Sys { Name = name, Hermitian = hermitian };
        var cst = st.Columns(); var csz = sz.Columns(); var cj = twoJ.Columns();
        Op? mass = massForm is null ? null : hermitian ? Op.Lin((1, massForm), (-1, massForm.Transpose())) : Op.Lin((2, massForm));
        var cm = mass?.Columns(); var cs = subspace?.Columns();
        var res = new Blk[bl.Count];
        Parallel.For(0, bl.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, blk =>
        {
            int n = bl.Size(blk);
            var b = new Blk { N = n, Sigma6 = bl.SigmaOf(blk, 5), Class = classOf(blk) };
            b.St = bl.Project(cst, blk); b.Sz = bl.Project(csz, blk); b.J = bl.Project(cj, blk);
            b.Mm = new Gz[n, n];
            if (cm is not null) { var a = bl.Project(cm, blk); for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) b.Mm[i, j] = Gz.I * a[i, j]; }
            b.Gram = new Gz[n, n];
            for (int i = 0; i < n; i++) b.Gram[i, i] = new Gz(bl.Gram, 0);
            b.Comp = Enumerable.Range(0, n).Select(k => bl.CompOf(blk, k)).ToArray();
            b.Even = Enumerable.Range(0, n).Select(k => System.Numerics.BitOperations.PopCount((uint)bl.StateOf(blk, k)) % 2 == 0).ToArray();
            if (cs is not null)
            {
                var p = bl.Project(cs, blk);
                var red = Lin.Rows(p);
                var piv = Lin.Reduce(red, n);
                var w = piv.Select(c => Enumerable.Range(0, n).Select(i => p[i, c]).ToArray()).ToList();
                b = Compress(b, w);
            }
            res[blk] = b;
        });
        sys.B.AddRange(res);
        return sys;
    }

    private static Gz[,] Sandwich(List<Gz[]> w, Gz[,] x)
    {
        int r = w.Count;
        var xw = w.Select(v => Lin.Apply(x, v)).ToArray();
        var m = new Gz[r, r];
        for (int a = 0; a < r; a++)
            for (int c = 0; c < r; c++)
            {
                Gz s = Gz.Zero;
                for (int i = 0; i < w[a].Length; i++) if (!w[a][i].IsZero && !xw[c][i].IsZero) s += w[a][i].Conj() * xw[c][i];
                m[a, c] = s;
            }
        return m;
    }

    public static Blk Compress(Blk b, List<Gz[]> w) => new()
    {
        N = w.Count, Sigma6 = b.Sigma6, Class = b.Class,
        St = Sandwich(w, b.St), Sz = Sandwich(w, b.Sz), Mm = Sandwich(w, b.Mm), J = Sandwich(w, b.J), Gram = Sandwich(w, b.Gram),
    };

    /// <summary>Divides St, Sz, Mm of all blocks by their common integer content (roots, ranks, kernels and inertia signs are unchanged).</summary>
    public void RemoveContent()
    {
        BigInteger g = BigInteger.Zero;
        foreach (var b in B)
            foreach (var m in new[] { b.St, b.Sz, b.Mm })
                foreach (var x in m) { g = BigInteger.GreatestCommonDivisor(g, x.Re); g = BigInteger.GreatestCommonDivisor(g, x.Im); }
        if (g.IsZero || g.IsOne) return;
        foreach (var b in B)
            foreach (var m in new[] { b.St, b.Sz, b.Mm })
                for (int i = 0; i < b.N; i++) for (int j = 0; j < b.N; j++) m[i, j] = new Gz(m[i, j].Re / g, m[i, j].Im / g);
    }

    public int Rank(long e, long k)
    {
        var r = new int[B.Count];
        Parallel.For(0, B.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => { r[i] = B[i].N == 0 ? 0 : Lin.Rank(Lin.Rows(B[i].H(e, k)), B[i].N); });
        return r.Sum();
    }

    /// <summary>Kernel of H(e, k), split by block class and by the eigenvalue i*lambda of 2J (lambda = twice the spin along the momentum axis); residue = time form on the kernel.</summary>
    public KernelResult Kernel(long e, long k, bool withResidue = true)
    {
        var parts = new (int Ker, List<(string, int)> Cls, (int, int, int) In)[B.Count];
        Parallel.For(0, B.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var b = B[i];
            if (b.N == 0) { parts[i] = (0, new List<(string, int)>(), (0, 0, 0)); return; }
            var (_, nul) = Lin.Solve(Lin.Rows(b.H(e, k)), b.N);
            var cls = new List<(string, int)>();
            int found = 0;
            foreach (int lam in new[] { b.Sigma6, -3 * b.Sigma6 })
            {
                var sub = Lin.Eigen(nul, b.J, b.Gram, new Gz(0, lam));
                if (sub.Count > 0) cls.Add(($"{b.Class}|2h={(lam > 0 ? "+" : "")}{lam}", sub.Count));
                found += sub.Count;
            }
            if (found != nul.Count) throw new InvalidOperationException($"kernel of block {i} is not spanned by the expected helicities ({found} of {nul.Count})");
            parts[i] = (nul.Count, cls, withResidue && Hermitian ? Lin.HermitianInertia(nul, b.St) : (0, 0, 0));
        });
        var by = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var p in parts) foreach (var (c, n) in p.Cls) by[c] = by.GetValueOrDefault(c) + n;
        return new KernelResult(Dim, parts.Sum(p => p.Ker), by, parts.Sum(p => p.In.Item1), parts.Sum(p => p.In.Item2), parts.Sum(p => p.In.Item3));
    }

    /// <summary>Dimension of the subspace of ker H(e, k) supported on the basis vectors selected by inSet(component, evenParity).</summary>
    public int KernelSupportedOn(long e, long k, Func<int, bool, bool> inSet)
    {
        var r = new int[B.Count];
        Parallel.For(0, B.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var b = B[i];
            if (b.N == 0 || b.Comp is null || b.Even is null) return;
            var (_, nul) = Lin.Solve(Lin.Rows(b.H(e, k)), b.N);
            if (nul.Count == 0) return;
            var outside = Enumerable.Range(0, b.N).Where(x => !inSet(b.Comp[x], b.Even[x])).ToArray();
            // unknown coefficients c (one per kernel vector): sum_l c_l nul[l][x] = 0 for x outside
            var rows = outside.Select(x => nul.Select(v => v[x]).ToArray()).ToArray();
            r[i] = nul.Count - Lin.Rank(rows, nul.Count);
        });
        return r.Sum();
    }

    /// <summary>Inertia of the time form on the whole field space.</summary>
    public (int Pos, int Neg, int Zero) TimeFormInertia()
    {
        var r = new (int, int, int)[B.Count];
        Parallel.For(0, B.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var b = B[i];
            if (b.N == 0) return;
            var unit = Enumerable.Range(0, b.N).Select(x => { var v = new Gz[b.N]; v[x] = Gz.One; return v; }).ToList();
            r[i] = Lin.HermitianInertia(unit, b.St);
        });
        return (r.Sum(x => x.Item1), r.Sum(x => x.Item2), r.Sum(x => x.Item3));
    }

    /// <summary>
    /// Algebraic multiplicity of the null momentum (1; 0,0,1) as a root in k of det(k Sz + St + Mm), per block; null when some block determinant vanishes identically.
    /// Keyed by class and sign of the rotation label.
    /// </summary>
    public SortedDictionary<string, int>? AlgebraicNullMultiplicity()
    {
        var mult = new int[B.Count]; bool bad = false;
        Parallel.For(0, B.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var b = B[i];
            if (b.N == 0) return;
            var m = new Gz[b.N, b.N];
            for (int x = 0; x < b.N; x++) for (int y = 0; y < b.N; y++) m[x, y] = b.St[x, y] + b.Mm[x, y];
            var (re, im) = DetPoly.Compute(b.Sz, m);
            var p = Poly.FromInts(re);
            if (p.IsZero || im.Any(z => !z.IsZero)) { bad = true; return; }
            mult[i] = p.Multiplicity(Fr.One);
        });
        if (bad) return null;
        var d = new SortedDictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < B.Count; i++) { string key = $"{B[i].Class}|rotationLabel={(B[i].Sigma6 > 0 ? "+" : "-")}"; d[key] = d.GetValueOrDefault(key) + mult[i]; }
        return d;
    }

    public static double ToDouble(Fr x) => x.IsZero ? 0 : x.Sign * Math.Exp(BigInteger.Log(BigInteger.Abs(x.N)) - BigInteger.Log(x.D));

    /// <summary>Rest-frame spectrum: roots of det(E St + Mm) block by block.</summary>
    public MassResult RestSpectrum()
    {
        var res = new MassResult { Dim = Dim };
        var polys = new Poly?[B.Count];
        var complexFlag = new bool[B.Count];
        var minorUsed = new bool[B.Count];
        Parallel.For(0, B.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var b = B[i];
            if (b.N == 0) { polys[i] = Poly.One; return; }
            var (re, im) = DetPoly.Compute(b.St, b.Mm);
            if (im.Any(x => !x.IsZero)) complexFlag[i] = true;
            var p = Poly.FromInts(re);
            if (p.IsZero && !complexFlag[i] && Hermitian)
            {
                // singular pencil: principal minor on the pivot columns at a generic rest energy (contains every rank-drop point)
                var red = Lin.Rows(b.H(7, 0));
                var piv = Lin.Reduce(red, b.N);
                int r = piv.Count;
                var s2 = new Gz[r, r]; var m2 = new Gz[r, r];
                for (int x = 0; x < r; x++) for (int y = 0; y < r; y++) { s2[x, y] = b.St[piv[x], piv[y]]; m2[x, y] = b.Mm[piv[x], piv[y]]; }
                var (re2, _) = DetPoly.Compute(s2, m2);
                p = Poly.FromInts(re2); minorUsed[i] = true;
            }
            polys[i] = p;
        });
        if (complexFlag.Any(x => x)) { res.Reliable = false; res.SquareFreePolynomial = "complex determinant polynomial (non-Hermitian system)"; return res; }
        res.SingularBlocks = minorUsed.Count(x => x);
        if (res.SingularBlocks > 0) res.Reliable = false;   // roots of the minors are candidates; only rational ones are confirmed by rank
        Poly all = Poly.One;
        var stripped = new Poly[B.Count];
        for (int i = 0; i < B.Count; i++)
        {
            var p = polys[i]!;
            if (p.IsZero) { stripped[i] = Poly.One; continue; }
            var (k, rest) = p.StripZeroRoot();
            stripped[i] = rest;
            if (!minorUsed[i]) { res.ZeroRoots += k; res.NonzeroRoots += rest.Deg; res.InfiniteRoots += B[i].N - p.Deg; }
            if (rest.Deg > 0)
            {
                var sf = rest.SquareFree();
                var g = Poly.Gcd(all, sf);
                all = (all * Poly.DivRem(sf, g).Q).Monic();
            }
        }
        res.DistinctNonzero = all.Deg;
        res.SquareFreePolynomial = all.ToString();
        res.DistinctReal = all.RealRootCount();
        res.AllReal = res.DistinctReal == res.DistinctNonzero;
        res.Even = Enumerable.Range(0, all.Deg + 1).All(i => (all.Deg - i) % 2 == 0 || all.C[i].IsZero);
        var width = Fr.Of(1, BigInteger.Pow(10, 12));
        var intervals = all.IsolateRealRoots(width);
        var rational = new List<Fr>();
        foreach (var (lo, hi) in intervals)
        {
            var cand = Poly.Simplest(lo, hi);
            if (all.Eval(cand).IsZero) rational.Add(cand);
            res.Approx.Add((ToDouble(lo) + ToDouble(hi)) / 2);
        }
        foreach (var m in rational)
        {
            // exact kernel of H at rest energy m = num/den: den * H = num St + den Mm
            if (m.N > long.MaxValue / 4 || m.D > long.MaxValue / 4 || -m.N > long.MaxValue / 4) continue;
            long num = (long)m.N, den = (long)m.D;
            int mult = 0, pos = 0, neg = 0, zero = 0;
            var parts = new (int, int, int, int)[B.Count];
            Parallel.For(0, B.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
            {
                var b = B[i];
                if (b.N == 0) return;
                var h = new Gz[b.N, b.N];
                for (int x = 0; x < b.N; x++) for (int y = 0; y < b.N; y++) h[x, y] = (BigInteger)num * b.St[x, y] + (BigInteger)den * b.Mm[x, y];
                var (_, nul) = Lin.Solve(Lin.Rows(h), b.N);
                int gauge = minorUsed[i] ? b.N - Lin.Rank(Lin.Rows(b.H(7, 0)), b.N) : 0;
                var inr = Hermitian ? Lin.HermitianInertia(nul, b.St) : (0, 0, 0);
                parts[i] = (nul.Count - gauge, inr.Item1, inr.Item2, inr.Item3 - gauge);
            });
            foreach (var p in parts) { mult += p.Item1; pos += p.Item2; neg += p.Item3; zero += p.Item4; }
            if (mult > 0) res.Rational.Add((m, mult, pos, neg, zero));
        }
        // rational roots in x = E^2 (covers E = +-sqrt(x) with irrational sqrt): kernels of the pair through the doubled rational system
        //   Mm a + x St b = 0,  St a + Mm b = 0   (v = a + sqrt(x) b);  the form a^dagger St a + x b^dagger St b is the sum of the time forms on the two kernels
        if (res.Even && all.Deg > 0)
        {
            var rx = new Poly(Enumerable.Range(0, all.Deg / 2 + 1).Select(i => all.C[2 * i]));
            var xs = new List<Fr>();
            foreach (var (lo, hi) in rx.IsolateRealRoots(width))
            {
                var cand = Poly.Simplest(lo, hi);
                if (rx.Eval(cand).IsZero) xs.Add(cand);
            }
            res.RationalSquares = xs.Count; res.DistinctSquares = rx.Deg;
            foreach (var x in xs)
            {
                if (BigInteger.Abs(x.N) > long.MaxValue / 4 || x.D > long.MaxValue / 4) continue;
                BigInteger num = x.N, den = x.D;
                var parts = new (int, int, int, int)[B.Count];
                Parallel.For(0, B.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
                {
                    var b = B[i]; int n = b.N;
                    if (n == 0) return;
                    var rows = new Gz[2 * n][]; var form = new Gz[2 * n, 2 * n];
                    for (int u = 0; u < n; u++)
                    {
                        rows[u] = new Gz[2 * n]; rows[n + u] = new Gz[2 * n];
                        for (int v = 0; v < n; v++)
                        {
                            rows[u][v] = den * b.Mm[u, v]; rows[u][n + v] = num * b.St[u, v];
                            rows[n + u][v] = b.St[u, v]; rows[n + u][n + v] = b.Mm[u, v];
                            form[u, v] = den * b.St[u, v]; form[n + u, n + v] = num * b.St[u, v];
                        }
                    }
                    var (_, nul) = Lin.Solve(rows, 2 * n);
                    int gauge = minorUsed[i] ? 2 * (n - Lin.Rank(Lin.Rows(b.H(7, 0)), n)) : 0;
                    var inr = Hermitian && x.Sign > 0 ? Lin.HermitianInertia(nul, form) : (0, 0, 0);
                    parts[i] = (nul.Count - gauge, inr.Item1, inr.Item2, Math.Max(inr.Item3 - gauge, 0));
                });
                int dim = parts.Sum(q => q.Item1);
                if (dim > 0) res.MassSquared.Add((x, dim / 2, parts.Sum(q => q.Item2), parts.Sum(q => q.Item3), parts.Sum(q => q.Item4)));
            }
            var posX = res.MassSquared.Where(m => m.X.Sign > 0).OrderBy(m => ToDouble(m.X)).ToList();
            if (posX.Count > 0) foreach (var m in posX) res.MassSquaredRatiosToSmallest.Add((m.X / posX[0].X).ToString());
        }
        return res;
    }
}
