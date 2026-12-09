using System.Numerics;
using Phase633;
using Phase639;

namespace Phase641;

public sealed record Component(string Name, string Description, List<long[]> Basis, List<int[]> Weights);

public sealed record Block(string Su3, string SuL, Fr YAbs, List<Fr[]> Vectors)
{
    public string Label => $"({Su3},{SuL})|Y|={YAbs}";
}

/// <summary>Shared exact machinery and parts 1-3 (decomposition, fixed space, invariant counts).</summary>
public static partial class Study
{
    public static Fr Q(long n) => new(n, 1);
    public static Fr[] ToFr(long[] v) => v.Select(Q).ToArray();
    public static long[] ToLong(Fr[] v) => v.Select(x => x.D.IsOne ? (long)x.N : throw new InvalidOperationException("integer vector expected")).ToArray();

    public static Fr[] Zero(int n) { var r = new Fr[n]; for (int i = 0; i < n; i++) r[i] = Fr.Zero; return r; }

    // ---- so(10) generators and their action on Lambda^5 ----
    private static readonly (int r, int c, int s)[]?[,] LAct = BuildLAct();

    private static (int, int, int)[]?[,] BuildLAct()
    {
        var a = new (int, int, int)[]?[10, 10];
        for (int i = 0; i < 10; i++) for (int j = i + 1; j < 10; j++) a[i, j] = F5.L(i, j);
        return a;
    }

    public static Fr[,] LM(params (int a, int b, int c)[] terms)
    {
        var m = Mx.Zero(10);
        foreach (var (a, b, c) in terms) { m[a, b] += Q(c); m[b, a] -= Q(c); }
        return m;
    }

    /// <summary>Action of an antisymmetric 10x10 matrix on a five-form.</summary>
    public static Fr[] Apply(Fr[,] x, Fr[] v)
    {
        var r = Zero(F5.Dim);
        for (int a = 0; a < 10; a++)
            for (int b = a + 1; b < 10; b++)
            {
                var c = x[a, b];
                if (c.IsZero) continue;
                foreach (var (row, col, s) in LAct[a, b]!)
                {
                    if (v[col].IsZero) continue;
                    var t = c * v[col];
                    r[row] += s > 0 ? t : -t;
                }
            }
        return r;
    }

    public static long[] ApplyL(Fr[,] x, long[] v) => ToLong(Apply(x, ToFr(v)));

    public static Fr[,] Dense(Fr[,] x)
    {
        var m = Mx.Zero(F5.Dim);
        for (int col = 0; col < F5.Dim; col++)
        {
            var e = Zero(F5.Dim); e[col] = Fr.One;
            var img = Apply(x, e);
            for (int row = 0; row < F5.Dim; row++) m[row, col] = img[row];
        }
        return m;
    }

    public static Fr Dot(Fr[] a, Fr[] b) => Lx.Dot(a, b);

    public static int RankOf(IEnumerable<Fr[]> vs) { var l = vs.ToList(); return l.Count == 0 ? 0 : Mx.Rank(l); }

    public static Fr[] Combine(IReadOnlyList<Fr[]> vs, Fr[] c)
    {
        var r = Zero(vs[0].Length);
        for (int i = 0; i < vs.Count; i++)
            if (!c[i].IsZero)
                for (int e = 0; e < r.Length; e++)
                    if (!vs[i][e].IsZero) r[e] += c[i] * vs[i][e];
        return r;
    }

    /// <summary>Subspace of span(space) on which a linear map (given by its images) vanishes.</summary>
    public static List<Fr[]> KernelIn(IReadOnlyList<Fr[]> space, IReadOnlyList<Fr[]> images)
    {
        if (space.Count == 0) return new List<Fr[]>();
        int n = images[0].Length;
        var rows = new List<Fr[]>();
        for (int e = 0; e < n; e++)
        {
            var row = new Fr[space.Count];
            bool any = false;
            for (int i = 0; i < space.Count; i++) { row[i] = images[i][e]; any |= !row[i].IsZero; }
            if (any) rows.Add(row);
        }
        return Mx.NullSpace(rows, space.Count).Select(c => Combine(space, c)).ToList();
    }

    public static List<(Fr val, List<Fr[]> sub)> Split(IReadOnlyList<Fr[]> space, Func<Fr[], Fr[]> op, IEnumerable<Fr> candidates)
    {
        var result = new List<(Fr, List<Fr[]>)>();
        if (space.Count == 0) return result;
        var img = space.Select(op).ToList();
        int total = 0;
        foreach (var lam in candidates)
        {
            var shifted = img.Select((w, i) => w.Select((x, e) => x - lam * space[i][e]).ToArray()).ToList();
            var sub = KernelIn(space, shifted);
            if (sub.Count > 0) { result.Add((lam, sub)); total += sub.Count; }
        }
        if (total != space.Count) throw new InvalidOperationException($"eigen-split incomplete: {total} of {space.Count}");
        return result;
    }

    // ---- shared state ----
    public static List<(string Name, Fr[,] M)> KBasis = new();
    public static List<Component> Components = new();
    public static Component W => Components.Single(c => c.Name == "W");
    public static long[] V0 = Array.Empty<long>(), ImOmega = Array.Empty<long>();
    public static Fr[,] J10 = Mx.Zero(10), J6 = Mx.Zero(10), J4 = Mx.Zero(10), Y10 = Mx.Zero(10);
    public static List<Fr[,]> Stab = new(), Su3 = new(), SuL = new(), SuR = new();
    public static List<Fr[]> OrbitV0 = new();
    public static WeylCounter KCounter = null!, HCounter = null!;
    public static Fr Kappa3 = Fr.Zero, KappaL = Fr.Zero;

    private static IEnumerable<int[]> Subsets(int[] items, int k)
    {
        if (k == 0) { yield return Array.Empty<int>(); yield break; }
        for (int i = 0; i <= items.Length - k; i++)
            foreach (var rest in Subsets(items[(i + 1)..], k - 1))
                yield return new[] { items[i] }.Concat(rest).ToArray();
    }

    private static List<int[]> WedgeWeights(int firstPair, int pairCount, int degree)
    {
        // weights of Lambda^degree of the complexified R^(2 pairCount): subsets of the vectors z_k^+-.
        var items = Enumerable.Range(0, 2 * pairCount).ToArray();
        var list = new List<int[]>();
        foreach (var s in Subsets(items, degree))
        {
            var w = new int[5];
            foreach (int it in s) w[firstPair + it / 2] += it % 2 == 0 ? 1 : -1;
            list.Add(w);
        }
        return list;
    }

    private static List<int[]> Sum(List<int[]> a, List<int[]> b) =>
        a.SelectMany(x => b.Select(y => x.Zip(y, (p, q) => p + q).ToArray())).ToList();

    private static long[] Lin(params (long c, long[] v)[] terms)
    {
        var r = new long[F5.Dim];
        foreach (var (c, v) in terms) for (int i = 0; i < r.Length; i++) r[i] += c * v[i];
        return r;
    }

    public static Fr Norm2(long[] v) => Q(F5.Dot(v, v));

    /// <summary>Squared length of the orthogonal projection onto a component.</summary>
    public static Fr ProjNorm(Component c, Fr[] v)
    {
        var t = Fr.Zero;
        foreach (var b in c.Basis)
        {
            var d = Dot(ToFr(b), v);
            t += d * d / Norm2(b);
        }
        return t;
    }

    public static Fr[] ProjectOnto(Component c, Fr[] v)
    {
        var r = Zero(F5.Dim);
        foreach (var b in c.Basis)
        {
            var d = Dot(ToFr(b), v) / Norm2(b);
            if (d.IsZero) continue;
            for (int i = 0; i < r.Length; i++) if (b[i] != 0) r[i] += d * Q(b[i]);
        }
        return r;
    }

    public static string Su4Label(int[] hw) => $"[{hw[1] - hw[2]},{hw[0] - hw[1]},{hw[1] + hw[2]}]";

    public static void Part1(Report rep)
    {
        // generators of k = so(6) + so(4), adapted to so(4) = su(2)_L + su(2)_R
        for (int a = 0; a < 6; a++) for (int b = a + 1; b < 6; b++) KBasis.Add(($"L{a}{b}", LM((a, b, 1))));
        var sd = new[] { LM((6, 7, 1), (8, 9, 1)), LM((6, 8, 1), (7, 9, -1)), LM((6, 9, 1), (7, 8, 1)) };
        var asd = new[] { LM((6, 7, 1), (8, 9, -1)), LM((6, 8, 1), (7, 9, 1)), LM((6, 9, 1), (7, 8, -1)) };
        for (int i = 0; i < 3; i++) KBasis.Add(($"SD{i}", sd[i]));
        for (int i = 0; i < 3; i++) KBasis.Add(($"ASD{i}", asd[i]));
        SuL = sd.ToList();
        SuR = asd.ToList();

        // representation property on a deterministic integer vector
        var rng = new Lcg(11);
        var probe = ToFr(rng.Vector(F5.Dim, -2, 2));
        bool repOk = true;
        for (int i = 0; i < KBasis.Count; i += 3)
            for (int j = i + 1; j < KBasis.Count; j += 4)
            {
                var lhs = Apply(Mx.Comm(KBasis[i].M, KBasis[j].M), probe);
                var x = Apply(KBasis[i].M, Apply(KBasis[j].M, probe));
                var y = Apply(KBasis[j].M, Apply(KBasis[i].M, probe));
                for (int e = 0; e < F5.Dim; e++) repOk &= (lhs[e] - x[e] + y[e]).IsZero;
            }
        rep.Check("lambda5-action-is-a-lie-algebra-representation", repOk, "rho([X,Y]) = [rho(X),rho(Y)] on Lambda^5(R^10) for a sample of generator pairs of so(6)+so(4), exact");

        // components
        int[] r6 = { 0, 1, 2, 3, 4, 5 }, r4 = { 6, 7, 8, 9 };
        var l1 = WedgeWeights(0, 3, 1); var l2 = WedgeWeights(0, 3, 2); var l3 = WedgeWeights(0, 3, 3); var l4 = WedgeWeights(0, 3, 4); var l5 = WedgeWeights(0, 3, 5);
        var m0 = new List<int[]> { new int[5] }; var m1 = WedgeWeights(3, 2, 1); var m3 = WedgeWeights(3, 2, 3); var m4 = WedgeWeights(3, 2, 4);
        var m2L = new List<int[]> { new[] { 0, 0, 0, 1, 1 }, new[] { 0, 0, 0, -1, -1 }, new int[5] };
        var m2R = new List<int[]> { new[] { 0, 0, 0, 1, -1 }, new[] { 0, 0, 0, -1, 1 }, new int[5] };
        List<long[]> Three(int[] signs)
        {
            var list = new List<long[]>();
            foreach (var a in Subsets(r6, 3))
            {
                list.Add(Lin((1, F5.Wedge(a[0], a[1], a[2], 6, 7)), (signs[0], F5.Wedge(a[0], a[1], a[2], 8, 9))));
                list.Add(Lin((1, F5.Wedge(a[0], a[1], a[2], 6, 8)), (signs[1], F5.Wedge(a[0], a[1], a[2], 7, 9))));
                list.Add(Lin((1, F5.Wedge(a[0], a[1], a[2], 6, 9)), (signs[2], F5.Wedge(a[0], a[1], a[2], 7, 8))));
            }
            return list;
        }
        Components = new List<Component>
        {
            new("A1", "Lambda^1(R^6) (x) Lambda^4(R^4)", Subsets(r6, 1).Select(a => F5.Wedge(a[0], 6, 7, 8, 9)).ToList(), Sum(l1, m4)),
            new("A5", "Lambda^5(R^6) (x) Lambda^0(R^4)", Subsets(r6, 5).Select(a => F5.Wedge(a)).ToList(), Sum(l5, m0)),
            new("B2", "Lambda^2(R^6) (x) Lambda^3(R^4)", Subsets(r6, 2).SelectMany(a => Subsets(r4, 3).Select(b => F5.Wedge(a.Concat(b).ToArray()))).ToList(), Sum(l2, m3)),
            new("B4", "Lambda^4(R^6) (x) Lambda^1(R^4)", Subsets(r6, 4).SelectMany(a => Subsets(r4, 1).Select(b => F5.Wedge(a.Concat(b).ToArray()))).ToList(), Sum(l4, m1)),
            new("CL", "Lambda^3(R^6) (x) Lambda^2_sd(R^4) (su(2)_L triplet)", Three(new[] { 1, -1, 1 }), Sum(l3, m2L)),
            new("W", "Lambda^3(R^6) (x) Lambda^2_asd(R^4) (su(2)_R triplet, su(2)_L singlet)", Three(new[] { -1, 1, -1 }), Sum(l3, m2R)),
        };
        var all = Components.SelectMany(c => c.Basis).ToList();
        bool orth = all.Count == 252;
        for (int i = 0; i < all.Count && orth; i++)
            for (int j = 0; j < i; j++) if (F5.Dot(all[i], all[j]) != 0) { orth = false; break; }
        bool invariant = true;
        foreach (var c in Components)
        {
            var others = Components.Where(o => o != c).SelectMany(o => o.Basis).ToList();
            foreach (var (_, m) in KBasis)
                foreach (var b in c.Basis)
                {
                    var img = ApplyL(m, b);
                    foreach (var o in others) if (F5.Dot(img, o) != 0) { invariant = false; break; }
                }
        }
        bool lTrivialOnW = W.Basis.All(b => SuL.All(x => ApplyL(x, b).All(t => t == 0)));
        bool rTrivialOnCL = Components[4].Basis.All(b => SuR.All(x => ApplyL(x, b).All(t => t == 0)));

        KCounter = new WeylCounter(5, new[] { new[] { 1, -1, 0, 0, 0 }, new[] { 0, 1, -1, 0, 0 }, new[] { 0, 1, 1, 0, 0 }, new[] { 0, 0, 0, 1, -1 }, new[] { 0, 0, 0, 1, 1 } });
        var allWeights = WedgeWeightsAll();
        var msAll = KCounter.Multiset(allWeights);
        var msComp = KCounter.Multiset(Components.SelectMany(c => c.Weights));
        bool weightsMatch = msAll.Count == msComp.Count && msAll.All(kv => msComp.TryGetValue(kv.Key, out long v) && v == kv.Value);

        var table = new List<object>();
        bool irreducible = true;
        long commutantTotal = 0;
        foreach (var c in Components)
        {
            var ms = KCounter.Multiset(c.Weights);
            long end = KCounter.CountInvariants(WeylCounter.Tensor(ms, ms));
            var irreps = new List<object>();
            BigInteger dimSum = 0;
            foreach (var hw in c.Weights.GroupBy(w => string.Join(",", w)).Select(g => g.First()).Where(KCounter.IsDominant))
            {
                long mult = KCounter.Multiplicity(ms, hw);
                if (mult == 0) continue;
                var d = KCounter.WeylDimension(hw);
                dimSum += mult * d;
                irreps.Add(new { highestWeight = string.Join(",", hw), su4Dynkin = Su4Label(hw), su2LDimension = hw[3] + hw[4] + 1, su2RDimension = hw[3] - hw[4] + 1, complexDimension = d.ToString(), multiplicity = mult });
            }
            string type = end == 1 ? "real type (absolutely irreducible)" : end == 2 ? "complex type (irreducible over R, V+conj(V) over C)" : "REDUCIBLE";
            irreducible &= (end == 1 && irreps.Count == 1 || end == 2 && irreps.Count == 2) && dimSum == c.Basis.Count;
            commutantTotal += end;
            table.Add(new { component = c.Name, description = c.Description, realDimension = c.Basis.Count, commutantDimension = end, type, complexIrreducibles = irreps });
        }
        var sym = KCounter.SymPowers(allWeights, 2);
        long n2 = KCounter.CountInvariants(sym[2]);
        long endAll = KCounter.CountInvariants(WeylCounter.Tensor(msAll, msAll));
        rep.Check("decomposition-six-real-irreducible-components-total-252",
            orth && invariant && weightsMatch && irreducible && Components.Select(c => c.Basis.Count).SequenceEqual(new[] { 6, 6, 60, 60, 60, 60 }) && endAll == 12 && n2 == 8 && lTrivialOnW && rTrivialOnCL,
            $"Lambda^5(R^10) = A1(6)+A5(6)+B2(60)+B4(60)+CL(60)+W(60) = 252: mutually orthogonal integer bases ({orth}), each k-invariant ({invariant}), weight multisets add up ({weightsMatch}); per-component commutant dimensions 1,1,1,1,2,2 (irreducible over R: {irreducible}); End_k(Lambda^5) has dimension {endAll} (A1~A5 and B2~B4 are isomorphic pairs: 4+4+2+2), K-invariant quadratic forms: {n2}; su(2)_L trivial on W: {lTrivialOnW}, su(2)_R trivial on CL: {rTrivialOnCL}");
        rep.Tables["decomposition"] = table;

        // v0 = Re Omega_J, J = L01+L23+L45+L67-L89
        (V0, ImOmega) = F5.ComplexProduct(new[] { F5.Z(0, 1), F5.Z(1, 1), F5.Z(2, 1), F5.Z(3, 1), F5.Z(4, -1) });
        J6 = LM((0, 1, 1), (2, 3, 1), (4, 5, 1));
        J4 = LM((6, 7, 1), (8, 9, -1));
        J10 = Mx.Add(J6, J4);
        Y10 = Mx.Sub(Mx.Scale(Q(2), J6), Mx.Scale(Q(3), J4));
        var jv = ApplyL(J10, V0);
        bool jOk = jv.Zip(ImOmega, (a, b) => a == -5 * b).All(t => t);
        var v0f = ToFr(V0);
        var norms = Components.ToDictionary(c => c.Name, c => ProjNorm(c, v0f));
        bool inW = norms["W"] == Norm2(V0) && norms.Where(kv => kv.Key != "W").All(kv => kv.Value.IsZero);
        rep.Check("v0-lies-in-the-single-component-w", inW && jOk && Norm2(V0) == Q(16),
            $"v0 = Re Omega_J has 16 unit coefficients (|v0|^2 = {Norm2(V0)}); squared projections: {string.Join(", ", norms.Select(kv => kv.Key + "=" + kv.Value))}; J.v0 = -5 Im Omega: {jOk}. v0 lies entirely in W = [(10;1,3)]_R");

        // stabiliser
        OrbitV0 = KBasis.Select(g => Apply(g.M, v0f)).ToList();
        var coeffs = KernelCoefficients(OrbitV0);
        Stab = coeffs.Select(c => Mx.Combo(KBasis.Select(g => g.M).ToList(), c)).ToList();
        var cent = Mx.Centralizer(KBasis.Select(g => g.M).ToList(), new[] { J10 });
        var sm = Mx.Where(cent, x => new[] { Mx.Tr(Mx.Mul(x, J10)) });
        int orbitDim = RankOf(OrbitV0);
        bool yIn = Mx.Contains(Stab, Y10) && Stab.All(s => Mx.IsZero(Mx.Comm(s, Y10)));
        bool lIn = SuL.All(x => Mx.Contains(Stab, x));
        Su3 = Mx.Where(Stab, x =>
        {
            var conds = new List<Fr> { Mx.Tr(Mx.Mul(x, J6)) };
            for (int a = 6; a < 10; a++) for (int b = 6; b < 10; b++) conds.Add(x[a, b]);
            return conds.ToArray();
        });
        var derived = Mx.Derived(Stab);
        var centre = Mx.Centralizer(Stab, Stab);
        bool stabOk = Stab.Count == 12 && cent.Count == 13 && sm.Count == 12 && Mx.SameSpan(Stab, sm) && orbitDim == 9 && yIn && lIn && Su3.Count == 8 && derived.Count == 11 && centre.Count == 1 && Mx.Contains(centre, Y10);
        rep.Check("stabiliser-of-v0-is-su3-su2-u1y-dimension-12-orbit-dimension-9", stabOk,
            $"stabiliser of v0 in k = so(6)+so(4) (dim 21): dimension {Stab.Count}; equals the independently defined (centraliser of J in k, dim {cent.Count}) with tr(XJ)=0 (dim {sm.Count}): {Mx.SameSpan(Stab, sm)}; derived algebra {derived.Count} = su(3)({Su3.Count}) + su(2)_L(3); centre {centre.Count} spanned by Y = 2 J6 - 3 J4: {Mx.Contains(centre, Y10)}; orbit dimension = rank of k.v0 = {orbitDim} = 21 - 12. NOTE: the task statement's '45 - 12 = 33' used dim so(10); dim k is 21, so there are 9 orbit (Goldstone) directions and 243 others");
        rep.Tables["stabiliser"] = new { dimK = 21, stabiliserDimension = Stab.Count, orbitDimension = orbitDim, nonOrbitDirections = 252 - orbitDim, su3Dimension = Su3.Count, su2LDimension = 3, centreDimension = centre.Count, agreesWithPhase639 = "phase639 check b3 reported: inside so(6)+so(4) the stabiliser of the five-form singlet has dimension 12 and equals su(3)+su(2)+u(1)_Y; reproduced here independently with the compact Euclidean realisation" };
    }

    public static List<Fr[]> KernelCoefficients(IReadOnlyList<Fr[]> images)
    {
        int n = images[0].Length;
        var rows = new List<Fr[]>();
        for (int e = 0; e < n; e++)
        {
            var row = images.Select(v => v[e]).ToArray();
            if (row.Any(x => !x.IsZero)) rows.Add(row);
        }
        return Mx.NullSpace(rows, images.Count);
    }

    public static List<int[]> WedgeWeightsAll()
    {
        var items = Enumerable.Range(0, 10).ToArray();
        var list = new List<int[]>();
        foreach (var s in Subsets(items, 5))
        {
            var w = new int[5];
            foreach (int it in s) w[it / 2] += it % 2 == 0 ? 1 : -1;
            list.Add(w);
        }
        return list;
    }

    public static List<Fr[]> FixedH = new();

    public static void Part2(Report rep)
    {
        FixedH = Lx.Invariants(Stab.Select(Dense), F5.Dim);
        var v0f = ToFr(V0); var imf = ToFr(ImOmega);
        int rk = RankOf(FixedH.Append(v0f).Append(imf));
        int inOrbit = FixedH.Count + RankOf(OrbitV0) - RankOf(FixedH.Concat(OrbitV0));
        bool ok = FixedH.Count == 2 && rk == 2 && inOrbit == 1;
        rep.Check("h-fixed-subspace-is-two-dimensional-and-slice-fixed-space-is-the-line-of-v0", ok,
            $"vectors of Lambda^5 fixed by h = su(3)+su(2)+u(1)_Y: dimension d_h = {FixedH.Count} = span(v0, Im Omega) ({rk == 2}); Im Omega = -J.v0/5 is an orbit direction (dim of fixed space inside k.v0 = {inOrbit}); so the h-fixed part of the slice is the line R.v0. PROVED consequence (symmetric criticality): the gradient at v0 of every K-invariant function is h-fixed and orthogonal to the orbit, hence radial; v0 is a critical direction of every K-invariant function on the sphere, and criticality of a potential reduces to one radial equation");
        rep.Tables["fixedSpace"] = new
        {
            dH = FixedH.Count,
            spannedBy = "Re Omega (= v0) and Im Omega",
            normaliserAction = "J commutes with h, so exp(tJ) normalises H and rotates the fixed plane (J-charge 5); the fixed plane is one orbit of this U(1) times scale",
            sliceFixedDimension = FixedH.Count - inOrbit,
            automaticallyCritical = FixedH.Count - inOrbit == 1,
            evidence = "computed (dimensions) + proved (symmetric criticality argument)",
        };
    }

    public static long N4W, N4All;
    public static Func<int[], int[]> HProj = v => v;

    public static void Part3(Report rep)
    {
        // controls for the counting method
        var so3 = new WeylCounter(1, new[] { new[] { 2 } });
        var five = new[] { -4, -2, 0, 2, 4 }.Select(x => new[] { x }).ToList();
        var s5 = so3.SymPowers(five, 6);
        var so3Counts = Enumerable.Range(1, 6).Select(d => so3.CountInvariants(s5[d])).ToArray();
        var so4 = new WeylCounter(2, new[] { new[] { 1, -1 }, new[] { 1, 1 } });
        var vec4 = new List<int[]> { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
        var s4 = so4.SymPowers(vec4, 4);
        var so4Counts = Enumerable.Range(1, 4).Select(d => so4.CountInvariants(s4[d])).ToArray();
        var allWeights = WedgeWeightsAll();
        var so10 = new WeylCounter(5, new[] { new[] { 1, -1, 0, 0, 0 }, new[] { 0, 1, -1, 0, 0 }, new[] { 0, 0, 1, -1, 0 }, new[] { 0, 0, 0, 1, -1 }, new[] { 0, 0, 0, 1, 1 } });
        var s10 = so10.SymPowers(allWeights, 4);
        var so10Counts = Enumerable.Range(1, 4).Select(d => so10.CountInvariants(s10[d])).ToArray();
        var ms10 = so10.Multiset(allWeights);
        long end10 = so10.CountInvariants(WeylCounter.Tensor(ms10, ms10));
        bool ctl = so3Counts.SequenceEqual(new long[] { 0, 1, 1, 1, 1, 2 }) && so4Counts.SequenceEqual(new long[] { 0, 1, 0, 1 })
                   && so10.GroupOrder == 1920 && KCounter.GroupOrder == 96 && so10Counts[0] == 0 && so10Counts[1] == 1 && so10Counts[2] == 0 && end10 == 2;
        rep.Check("control-invariant-counting-method-reproduces-known-cases", ctl,
            $"Weyl-character counting (mult of the trivial rep = sum_w sgn(w) m(rho - w rho)): SO(3) on the 5 gives degrees 1..6 = {string.Join(",", so3Counts)} (known: Molien series 1/((1-t^2)(1-t^3)) = 0,1,1,1,1,2); SO(4) on R^4 gives degrees 1..4 = {string.Join(",", so4Counts)} (known 0,1,0,1); so(10) on Lambda^5 gives degrees 1..4 = {string.Join(",", so10Counts)} with commutant {end10} (one invariant norm, complex type); Weyl group orders {so10.GroupOrder} (D5) and {KCounter.GroupOrder} (D3 x D2)");

        var symAll = KCounter.SymPowers(allWeights, 4);
        var nAll = Enumerable.Range(1, 4).Select(d => KCounter.CountInvariants(symAll[d])).ToArray();
        N4All = nAll[3];
        var perComp = new List<object>();
        var symC = new Dictionary<string, Dictionary<long, long>[]>();
        foreach (var c in Components)
        {
            symC[c.Name] = KCounter.SymPowers(c.Weights, 4);
            perComp.Add(new { component = c.Name, degree2 = KCounter.CountInvariants(symC[c.Name][2]), degree3 = KCounter.CountInvariants(symC[c.Name][3]), degree4 = KCounter.CountInvariants(symC[c.Name][4]) });
        }
        N4W = KCounter.CountInvariants(symC["W"][4]);
        // phase-graded count on W: extra coordinate = charge under the invariant complex structure
        var k6 = new WeylCounter(6, KCounter.Simple.Select(a => a.Append(0).ToArray()).ToArray());
        var graded = new List<int[]>();
        foreach (var w in W.Weights)
        {
            // the R^6 part: (s1,s2,s3) with product +1, or +-e_k, belongs to one conjugate half; multiplicity-2 weights +-e_k occur once in each half
            graded.Add(w.Append(0).ToArray());
        }
        // assign halves: weights (s1,s2,s3) all nonzero: charge = product of signs; weights +-e_k (each appearing twice per so(4) weight): one of each charge
        var seen = new Dictionary<string, int>();
        foreach (var g in graded)
        {
            int nz = g.Take(3).Count(x => x != 0);
            if (nz == 3) g[5] = g[0] * g[1] * g[2];
            else
            {
                string key = string.Join(",", g.Take(5));
                seen.TryGetValue(key, out int n);
                g[5] = n == 0 ? 1 : -1;
                seen[key] = n + 1;
            }
        }
        var symG = k6.SymPowers(graded, 4);
        long n4Phase = k6.CountInvariants(symG[4]);
        bool gradedOk = graded.Count(g => g[5] == 1) == 30 && graded.Count(g => g[5] == -1) == 30 && seen.Values.All(v => v == 2);

        // portal-type counts: invariants of degree 2 in W and degree 2 in the other components; degree 3 in W times X
        var portal = new List<object>();
        long portalTotal = 0, w3x = 0;
        var w3xList = new List<object>();
        var others = Components.Where(c => c.Name != "W").ToList();
        var mult1 = Components.ToDictionary(c => c.Name, c => KCounter.Multiset(c.Weights));
        for (int i = 0; i < others.Count; i++)
        {
            long c3 = KCounter.CountInvariants(WeylCounter.Tensor(symC["W"][3], mult1[others[i].Name]));
            w3x += c3;
            w3xList.Add(new { x = others[i].Name, invariantsOfTypeW3X = c3 });
            for (int j = i; j < others.Count; j++)
            {
                var xy = i == j ? symC[others[i].Name][2] : WeylCounter.Tensor(mult1[others[i].Name], mult1[others[j].Name]);
                long cnt = KCounter.CountInvariants(WeylCounter.Tensor(symC["W"][2], xy));
                portalTotal += cnt;
                portal.Add(new { x = others[i].Name, y = others[j].Name, invariantsOfTypeW2XY = cnt });
            }
        }
        bool ok = nAll[0] == 0 && nAll[1] == 8 && nAll[2] == 0 && gradedOk;
        rep.Check("invariant-counts-degree-2-3-4", ok,
            $"K-invariant polynomials on Lambda^5 by exact weight counting: degree 1: {nAll[0]}, degree 2: {nAll[1]}, degree 3: {nAll[2]} (so the general quartic potential has no cubic term), degree 4: {nAll[3]}. On W alone: degree 4: {N4W}, of which {n4Phase} are invariant under the phase rotation of W. Quartic invariants of type W^3 X (X another component): {w3x}; of type W^2 X Y: {portalTotal}");
        rep.Tables["invariantCounts"] = new
        {
            method = "multiplicity of the trivial representation in Sym^d from the weight multiset by the Weyl formula sum_w sgn(w) m(rho - w rho); exact integers",
            lambda5 = new { degree1 = nAll[0], degree2 = nAll[1], degree3 = nAll[2], degree4 = nAll[3] },
            perComponent = perComp,
            wDegree4 = N4W,
            wDegree4PhaseInvariant = n4Phase,
            wDegree4HolomorphicType = N4W - n4Phase,
            typeW3X = w3x,
            typeW3XPerComponent = w3xList,
            mixedTypeNote = "W^3 X invariants give W-X off-diagonal Hessian blocks at v0 (between h-isomorphic blocks); W^2 X Y invariants give the X-Y blocks. These mixed invariants are COUNTED here but not enumerated; only the products q_W q_X are used explicitly.",
            typeW2XY = portal,
            typeW2XYTotal = portalTotal,
            controls = new { so3OnFive = so3Counts, so4OnVector = so4Counts, so10OnLambda5 = so10Counts },
            boundedBelowCondition = "V = sum (quadratic invariants) + sum l_a Q_a is bounded below iff the quartic part Q4 = sum l_a Q_a is >= 0 on the unit sphere and the quadratic part is >= 0 on the zero set of Q4; Q4 > 0 on the unit sphere is sufficient and is an open condition on the couplings (the sphere is compact because the invariant quadratic forms of compact K are positive definite). With no cubic invariants the potential is even.",
        };
        N4Phase = n4Phase;

        // H-invariant quadratic forms on the slice (the freedom allowed by symmetry for any invariant function)
        int[] jdir = { 1, 1, 1, 1, -1 };
        HProj = v => { int d = v.Zip(jdir, (a, b) => a * b).Sum(); return v.Select((x, i) => 5 * x - d * jdir[i]).ToArray(); };
        HCounter = new WeylCounter(5, new[] { new[] { 1, -1, 0, 0, 0 }, new[] { 0, 1, -1, 0, 0 }, new[] { 0, 0, 0, 1, 1 } }, HProj);
        var hRoots = new HashSet<string>(HCounter.PositiveRoots.SelectMany(r => new[] { string.Join(",", r), string.Join(",", r.Select(x => -x)) }));
        var broken = KCounter.PositiveRoots.SelectMany(r => new[] { r, r.Select(x => -x).ToArray() }).Where(r => !hRoots.Contains(string.Join(",", r))).ToList();
        broken.Add(new int[5]);
        List<int[]> Remove(List<int[]> from)
        {
            var list = from.ToList();
            foreach (var b in broken)
            {
                long key = HCounter.Enc(b);
                int idx = list.FindIndex(w => HCounter.Enc(w) == key);
                if (idx < 0) throw new InvalidOperationException("orbit weight not found");
                list.RemoveAt(idx);
            }
            return list;
        }
        long fixedCount = HCounter.CountInvariants(HCounter.Multiset(allWeights));
        long symHAll = HCounter.CountInvariants(HCounter.SymPowers(allWeights, 2)[2]);
        var sliceAll = Remove(allWeights);
        var sliceW = Remove(W.Weights);
        long symHSlice = HCounter.CountInvariants(HCounter.SymPowers(sliceAll, 2)[2]);
        long symHSliceW = HCounter.CountInvariants(HCounter.SymPowers(sliceW, 2)[2]);
        rep.Check("h-invariant-forms-on-the-slice-counted", broken.Count == 9 && fixedCount == 2 && sliceAll.Count == 243 && sliceW.Count == 51,
            $"by weight counting for h: fixed vectors in Lambda^5 = {fixedCount} (agrees with the explicit computation); h-invariant quadratic forms on Lambda^5: {symHAll}; on the 243-dimensional slice: {symHSlice}; on the 51-dimensional slice inside W: {symHSliceW}. These are the numbers of independent curvature parameters that symmetry allows at v0");
        rep.Tables["sliceForms"] = new { brokenWeights = broken.Count, hInvariantQuadraticFormsOnLambda5 = symHAll, onSlice243 = symHSlice, onSliceInsideW51 = symHSliceW };
        SymHSliceW = symHSliceW;
    }

    public static long N4Phase, SymHSliceW;
}
