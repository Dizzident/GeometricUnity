using System.Numerics;
using Phase633;
using Phase639;
using Phase643;

namespace Phase653;

/// <summary>Counting of K-invariant polynomials and of their parity under a reflection, by exact torus integration.</summary>
public static class InvariantCount
{
    public sealed record Eig(int Sign, int[] Exp);

    private static Eig X(int v, int e) { var x = new int[Lp.Vars]; x[v] = e; return new Eig(1, x); }
    private static Eig Const(int sign) => new(sign, new int[Lp.Vars]);

    /// <summary>Eigenvalues on R^10 = R^6 + R^4 of the class representative: 0 = torus of SO(6) x SO(4); 6 / 4 = reflection in the 6- / 4-block.</summary>
    public static List<Eig> Eigen(int cls)
    {
        var l = new List<Eig>();
        int n6 = cls == 6 ? 2 : 3, n4 = cls == 4 ? 1 : 2;
        for (int i = 0; i < n6; i++) { l.Add(X(i, 1)); l.Add(X(i, -1)); }
        if (cls == 6) { l.Add(Const(1)); l.Add(Const(-1)); }
        for (int i = 0; i < n4; i++) { l.Add(X(3 + i, 1)); l.Add(X(3 + i, -1)); }
        if (cls == 4) { l.Add(Const(1)); l.Add(Const(-1)); }
        return l;
    }

    private static Lp Shift(Lp p, Eig e, int power)
    {
        var r = new Lp();
        var ex = e.Exp.Select(x => x * power).ToArray();
        long dk = Lp.Key(ex) - Lp.ZeroKey;
        BigInteger s = (e.Sign < 0 && power % 2 != 0) ? BigInteger.MinusOne : BigInteger.One;
        foreach (var (k, v) in p.C) r.Add(k + dk, s * v);
        return r;
    }

    /// <summary>Character of Lambda^k(R^10) on g^power.</summary>
    public static Lp Exterior(List<Eig> eig, int k, int power)
    {
        var e = new Lp[k + 1];
        e[0] = Lp.One();
        for (int i = 1; i <= k; i++) e[i] = new Lp();
        foreach (var ev in eig)
            for (int j = k; j >= 1; j--) e[j] = e[j] + Shift(e[j - 1], ev, power);
        return e[k];
    }

    /// <summary>d! h_d for d = 0..4 from the power sums P_k = eps^k chi(g^k).</summary>
    public static Lp[] Complete(Func<int, Lp> chi, int eps)
    {
        Lp P(int k) => (eps < 0 && k % 2 != 0) ? BigInteger.MinusOne * chi(k) : chi(k);
        var p1 = P(1); var p2 = P(2); var p3 = P(3); var p4 = P(4);
        var p11 = p1 * p1;
        var h = new Lp[5];
        h[0] = Lp.One(); h[1] = p1; h[2] = p11 + p2;
        h[3] = p11 * p1 + new BigInteger(3) * (p1 * p2) + new BigInteger(2) * p3;
        h[4] = p11 * p11 + new BigInteger(6) * (p11 * p2) + new BigInteger(3) * (p2 * p2) + new BigInteger(8) * (p1 * p3) + new BigInteger(6) * p4;
        return h;
    }

    private static Lp OneMinus(int[] root) => Lp.One() + Lp.Mono(root, BigInteger.MinusOne);

    private static IEnumerable<int[]> RootsD(int[] vars)
    {
        for (int i = 0; i < vars.Length; i++)
            for (int j = i + 1; j < vars.Length; j++)
                foreach (int a in new[] { 1, -1 })
                    foreach (int b in new[] { 1, -1 })
                    { var r = new int[Lp.Vars]; r[vars[i]] = a; r[vars[j]] = b; yield return r; }
    }

    private static IEnumerable<int[]> RootsLong(int[] vars)
    {
        foreach (int v in vars) foreach (int a in new[] { 2, -2 }) { var r = new int[Lp.Vars]; r[v] = a; yield return r; }
    }

    /// <summary>Weyl measure (product over all roots of 1 - e^alpha) and the order of the Weyl group, per class.</summary>
    public static (Lp Delta, int Order) Measure(int cls)
    {
        var roots = new List<int[]>();
        int order;
        if (cls == 0) { roots.AddRange(RootsD(new[] { 0, 1, 2 })); roots.AddRange(RootsD(new[] { 3, 4 })); order = 24 * 4; }
        else if (cls == 6) { roots.AddRange(RootsD(new[] { 0, 1 })); roots.AddRange(RootsLong(new[] { 0, 1 })); roots.AddRange(RootsD(new[] { 3, 4 })); order = 8 * 4; }
        else { roots.AddRange(RootsD(new[] { 0, 1, 2 })); roots.AddRange(RootsLong(new[] { 3 })); order = 24 * 2; }
        var d = Lp.One();
        foreach (var r in roots) d = d * OneMinus(r);
        return (d, order);
    }

    private static readonly int[] Fact = { 1, 1, 2, 6, 24 };

    /// <summary>Integral over the class of the character of Sym^a(w) (x) Sym^b(phi1) (x) Sym^c(phi2).</summary>
    public static BigInteger Integral(Lp[] hw, Lp[] h1, Lp[] h2, (Lp Delta, int Order) meas, int a, int b, int c)
    {
        var rest = (b == 0 && c == 0) ? meas.Delta : (h1[b] * h2[c]) * meas.Delta;
        var ct = Lp.ConstantTermOfProduct(hw[a], rest);
        var den = new BigInteger(Fact[a] * Fact[b] * Fact[c]) * meas.Order;
        var q = BigInteger.DivRem(ct, den, out var rem);
        if (!rem.IsZero) throw new InvalidOperationException($"non-integral class integral at ({a},{b},{c})");
        return q;
    }
}

public static class Part3
{
    private static Fr Q(long n, long d = 1) => Fr.Of(n, d);

    public static void Run(Log log, RealModel m, KineticModel km)
    {
        GaugeForms(log);
        Counting(log);
        Vacuum(log);
        Fermions(log, m, km);
    }

    // ------------------------------------------------------------------------------------------- gauge kinetic forms
    private static void GaugeForms(Log log)
    {
        var pairs = new List<(int, int)>();
        for (int a = 0; a < 10; a++) for (int b = a + 1; b < 10; b++) pairs.Add((a, b));
        int Idx(int a, int b) => pairs.IndexOf(a < b ? (a, b) : (b, a));
        // four quadratic forms on the adjoint (coordinates x_ab, a < b)
        var forms = new Fr[4][,];
        for (int k = 0; k < 4; k++) forms[k] = Mx.Zero(45);
        foreach (var (a, b) in pairs)
        {
            int i = Idx(a, b);
            if (b < 6) forms[0][i, i] = Fr.One;
            else if (a < 6) forms[3][i, i] = Fr.One;
        }
        var duals = new[] { ((6, 7), (8, 9), 1), ((6, 8), (7, 9), -1), ((6, 9), (7, 8), 1) };
        foreach (var ((a, b), (c, d), s) in duals)
        {
            int i = Idx(a, b), j = Idx(c, d);
            foreach (int sg in new[] { 1, -1 })
            {
                var f = forms[sg > 0 ? 1 : 2];
                f[i, i] += Q(1, 2); f[j, j] += Q(1, 2); f[i, j] += Q(sg * s, 2); f[j, i] += Q(sg * s, 2);
            }
        }
        // K-invariance: Q([k, X], Y) + Q(X, [k, Y]) = 0
        Fr[,] Ad(int c, int d)
        {
            var ad = Mx.Zero(45);
            var l = Mx.Zero(10); l[c, d] = Fr.One; l[d, c] = -Fr.One;
            for (int col = 0; col < 45; col++)
            {
                var x = Mx.Zero(10); var (a, b) = pairs[col]; x[a, b] = Fr.One; x[b, a] = -Fr.One;
                var comm = Mx.Comm(l, x);
                for (int row = 0; row < 45; row++) { var (p, q) = pairs[row]; ad[row, col] = comm[p, q]; }
            }
            return ad;
        }
        bool inv = true;
        var kGens = new List<(int, int)>();
        for (int a = 0; a < 6; a++) for (int b = a + 1; b < 6; b++) kGens.Add((a, b));
        for (int a = 6; a < 10; a++) for (int b = a + 1; b < 10; b++) kGens.Add((a, b));
        foreach (var (c, d) in kGens)
        {
            var ad = Ad(c, d);
            foreach (var f in forms) inv &= Mx.IsZero(Mx.Add(Mx.Mul(Mx.T(ad), f), Mx.Mul(f, ad)));
        }
        (int Even, int Odd) Parity(int reflected)
        {
            var even = new List<Fr[,]>(); var odd = new List<Fr[,]>();
            foreach (var f in forms)
            {
                var g = Mx.Zero(45);
                for (int i = 0; i < 45; i++)
                    for (int j = 0; j < 45; j++)
                    {
                        int si = (pairs[i].Item1 == reflected || pairs[i].Item2 == reflected) ? -1 : 1;
                        int sj = (pairs[j].Item1 == reflected || pairs[j].Item2 == reflected) ? -1 : 1;
                        g[i, j] = si * sj > 0 ? f[i, j] : -f[i, j];
                    }
                even.Add(Mx.Add(f, g)); odd.Add(Mx.Sub(f, g));
            }
            return (Mx.Rank(even), Mx.Rank(odd));
        }
        var r6 = Parity(0); var r4 = Parity(9);
        bool ok = inv && Mx.Rank(forms) == 4 && r6 == (4, 0) && r4 == (3, 1);
        log.Tables["gaugeKineticForms"] = new Dictionary<string, object>
        {
            ["forms"] = "the four K-invariant quadratic forms on the adjoint of phase640/651: so(6), self-dual and anti-self-dual halves of so(4), non-compact part p",
            ["kInvariant"] = inv, ["underR6_even_odd"] = new[] { r6.Even, r6.Odd }, ["underR4_even_odd"] = new[] { r4.Even, r4.Odd },
            ["thetaTypeTerms"] = "recalled, not computed: each of the four forms also defines a term with the 4D epsilon tensor (F wedge F); these are odd under any R (tangent reflection), locally total derivatives",
            ["dressingFieldKineticTerm"] = "one term (p is K-irreducible: phase640), built from the Lorentz metric and the invariant form only: even under R6 and R4 (proved from the form being reflection invariant, which the p entry above shows)",
        };
        log.Check("gauge-kinetic-forms-reflection-parity", "computed", ok,
            $"the four dressed gauge kinetic forms are K-invariant ({inv}). Under an internal reflection in the 6-block: {r6.Even} even, {r6.Odd} odd. Under a reflection in the 4-block: {r4.Even} even, {r4.Odd} odd (the two su(2) halves are exchanged: R4 would force their coefficients equal). The epsilon-tensor partners of the four forms are R-odd in either case (recalled)");
        log.Predict("P11", "gauge forms: 4 even under R6; 3 even + 1 odd under R4", ok ? "held" : "refuted", $"R6 {r6.Even}+{r6.Odd}; R4 {r4.Even}+{r4.Odd}");
    }

    // ------------------------------------------------------------------------------------------- invariant counting
    private static void Counting(Log log)
    {
        var res = new Dictionary<(int Cls, int E1, int E2), Dictionary<(int, int, int), BigInteger>>();
        var degs = new List<(int, int, int)>();
        for (int a = 0; a <= 4; a++) for (int b = 0; a + b <= 4; b++) for (int c = 0; a + b + c <= 4; c++) if (a + b + c is 2 or 3 or 4) degs.Add((a, b, c));
        var jobs = new List<(int Cls, int E1, int E2)> { (0, 1, 1) };
        foreach (int cls in new[] { 6, 4 }) foreach (var (e1, e2) in new[] { (1, 1), (-1, -1), (1, -1) }) jobs.Add((cls, e1, e2));
        var hwCache = new Dictionary<int, Lp[]>();
        foreach (int cls in new[] { 0, 6, 4 })
        {
            var eig = InvariantCount.Eigen(cls);
            hwCache[cls] = InvariantCount.Complete(k => InvariantCount.Exterior(eig, 5, k), 1);
        }
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, job =>
        {
            var eig = InvariantCount.Eigen(job.Cls);
            var h1 = InvariantCount.Complete(k => InvariantCount.Exterior(eig, 1, k), job.E1);
            var h2 = InvariantCount.Complete(k => InvariantCount.Exterior(eig, 1, k), job.E2);
            var meas = InvariantCount.Measure(job.Cls);
            var d = new Dictionary<(int, int, int), BigInteger>();
            foreach (var (a, b, c) in degs) d[(a, b, c)] = InvariantCount.Integral(hwCache[job.Cls], h1, h2, meas, a, b, c);
            lock (res) res[job] = d;
        });
        var idc = res[(0, 1, 1)];
        BigInteger NK(Func<(int, int, int), bool> sel) => degs.Where(sel).Aggregate(BigInteger.Zero, (s, x) => s + idc[x]);
        BigInteger NOdd(int cls, int e1, int e2, Func<(int, int, int), bool> sel) => degs.Where(sel).Aggregate(BigInteger.Zero, (s, x) => s + (idc[x] - res[(cls, e1, e2)][x]) / 2);
        bool integral = degs.All(x => res.Where(kv => kv.Key.Cls != 0).All(kv => ((idc[x] - kv.Value[x]) % 2).IsZero));
        Func<(int, int, int), bool> Only5(int d) => x => x.Item1 == d && x.Item2 == 0 && x.Item3 == 0;
        Func<(int, int, int), bool> OneVec(int d) => x => x.Item1 + x.Item2 == d && x.Item3 == 0;
        Func<(int, int, int), bool> TwoVec(int d) => x => x.Item1 + x.Item2 + x.Item3 == d;
        var rows = new List<Dictionary<string, object>>();
        foreach (var (name, sel) in new (string, Func<int, Func<(int, int, int), bool>>)[] { ("five-form alone", Only5), ("five-form + one real vector", OneVec), ("five-form + two real vectors", TwoVec) })
            foreach (int d in new[] { 2, 3, 4 })
            {
                var row = new Dictionary<string, object> { ["fields"] = name, ["degree"] = d, ["kInvariants"] = NK(sel(d)).ToString() };
                foreach (int cls in new[] { 6, 4 })
                    foreach (var (e1, e2, tn) in new[] { (1, 1, "vectorsOfTheSameTypeAsTheFiveForm"), (-1, -1, "vectorsOfTheOppositeType"), (1, -1, "twoVectorsOfOppositeTypes") })
                    {
                        if (name != "five-form + two real vectors" && e1 != e2) continue;
                        if (name == "five-form alone" && e1 < 0) continue;
                        row[$"oddUnderR{cls}_{tn}"] = NOdd(cls, e1, e2, sel(d)).ToString();
                    }
                rows.Add(row);
            }
        var byDegree = degs.Where(x => x.Item3 == 0 || x.Item1 + x.Item2 + x.Item3 == 2).Select(x => new Dictionary<string, object>
        {
            ["degree_fiveForm_vector1_vector2"] = $"({x.Item1},{x.Item2},{x.Item3})", ["kInvariants"] = idc[x].ToString(),
            ["oddUnderR6_sameType"] = ((idc[x] - res[(6, 1, 1)][x]) / 2).ToString(), ["oddUnderR6_oppositeType"] = ((idc[x] - res[(6, x.Item3 > 0 ? 1 : -1, -1)][x]) / 2).ToString(),
            ["oddUnderR4_sameType"] = ((idc[x] - res[(4, 1, 1)][x]) / 2).ToString(),
        }).ToList();
        log.Tables["bosonicInvariantsByReflectionParity"] = new Dictionary<string, object>
        {
            ["method"] = "number of invariants of the connected group SO(6) x SO(4) = constant term of (character) x (Weyl measure) / |W|; the trace of the reflection on them = the same integral over the other component of O(6) x SO(4) (resp. SO(6) x O(4)), whose class functions are integrated with the measure of the symplectic group of rank one less (recalled); odd = (N_K - N_twisted)/2. Kinetic terms of the form fields are counted by the quadratic rows",
            ["totals"] = rows, ["byMultidegree"] = byDegree,
            ["notCovered"] = "three-form order parameter; invariants containing the coset field or field strengths beyond the four gauge forms; derivative couplings",
        };
        BigInteger q5 = NK(Only5(2)), c5 = NK(Only5(3)), f5 = NK(Only5(4));
        BigInteger o6q = NOdd(6, 1, 1, Only5(2)), o4q = NOdd(4, 1, 1, Only5(2)), o6f = NOdd(6, 1, 1, Only5(4)), o4f = NOdd(4, 1, 1, Only5(4));
        BigInteger q1 = NK(OneVec(2)), o6q1 = NOdd(6, 1, 1, OneVec(2)), o6q1b = NOdd(6, -1, -1, OneVec(2)), f1 = NK(OneVec(4)), o6f1 = NOdd(6, 1, 1, OneVec(4)), o6f1b = NOdd(6, -1, -1, OneVec(4));
        BigInteger q2 = NK(TwoVec(2)), f2 = NK(TwoVec(4)), o6q2 = NOdd(6, 1, 1, TwoVec(2)), o6q2m = NOdd(6, 1, -1, TwoVec(2)), o6f2 = NOdd(6, 1, 1, TwoVec(4)), o6f2m = NOdd(6, 1, -1, TwoVec(4));
        bool ctl = q5 == 8 && c5 == 0 && f5 == 253 && integral && NK(TwoVec(3)) == 0;
        log.Check("control-phase641-invariant-counts-by-torus-integration", "control", ctl,
            $"K-invariants on the five-form by this study's constant-term integration: degree 2: {q5}, degree 3: {c5}, degree 4: {f5} (phase641: 8, 0, 253); all odd-degree counts with vectors vanish ({NK(TwoVec(3))}); every (N_K - N_twisted) is even ({integral})");
        bool exist = o6q > 0 && o6f > 0;
        log.Check("reflection-odd-bosonic-invariants-exist", "computed", exist,
            $"R-odd K-invariant polynomials (R6 = reflection in the positive 6-block; R4 in the negative 4-block). Five-form alone: quadratic {o6q} of {q5} odd under R6 ({o4q} under R4), quartic {o6f} of {f5} ({o4f} under R4). With one real vector: quadratic {o6q1} (same type) or {o6q1b} (opposite type) of {q1}; quartic {o6f1} or {o6f1b} of {f1}. With two real vectors: quadratic {o6q2} (equal types) or {o6q2m} (opposite types) of {q2}; quartic {o6f2} or {o6f2m} of {f2}. Cubic: none exists at all (-1 is in K). The quadratic rows also count the kinetic terms of the form fields. Imposing R on the fermion couplings is therefore one assumption with many bosonic consequences: every one of these coefficients must vanish as well");
        log.Predict("P12", "five-form: 8 / 0 / 253; R6-odd quadratic 2, R4-odd 3; quartic R6-odd between 60 and 126; with one vector 12 quadratic, 3 odd under R6",
            ctl && o6q == 2 && o4q == 3 && o6f >= 60 && o6f <= 126 && q1 == 12 && o6q1 == 3 && o6q1b == 3 ? "held" : "refuted in part",
            $"quadratic odd R6 {o6q}, R4 {o4q}; quartic odd R6 {o6f} of {f5}; one vector: {q1} quadratic, odd {o6q1} / {o6q1b}");
        log.Tables["reflectionOddCounts"] = new Dictionary<string, object>
        {
            ["fiveFormQuadratic_R6"] = o6q.ToString(), ["fiveFormQuartic_R6"] = o6f.ToString(), ["fiveFormQuadratic_R4"] = o4q.ToString(), ["fiveFormQuartic_R4"] = o4f.ToString(),
            ["withOneVector_quadratic_R6_sameType_oppositeType"] = $"{o6q1} / {o6q1b} of {q1}", ["withOneVector_quartic_R6_sameType_oppositeType"] = $"{o6f1} / {o6f1b} of {f1}",
            ["withTwoVectors_quadratic_R6_equalTypes_oppositeTypes"] = $"{o6q2} / {o6q2m} of {q2}", ["withTwoVectors_quartic_R6_equalTypes_oppositeTypes"] = $"{o6f2} / {o6f2m} of {f2}",
        };
    }

    // ------------------------------------------------------------------------------------------- vacua
    private static int SignOf(int mask, int[] s) { int r = 1; for (int a = 0; a < 10; a++) if (((mask >> a) & 1) == 1) r *= s[a]; return r; }

    private static Fr[] Star(Fr[] w)
    {
        var r = Rf.Zero(252);
        for (int i = 0; i < 252; i++)
        {
            if (w[i].IsZero) continue;
            int mask = Rf.Masks5[i], comp = 1023 ^ mask;
            int inv = 0;
            for (int a = 0; a < 10; a++) if (((mask >> a) & 1) == 1) inv += BitOperations.PopCount((uint)(comp & ((1 << a) - 1)));
            r[Rf.Index5[comp]] = inv % 2 == 0 ? w[i] : -w[i];
        }
        return r;
    }

    /// <summary>A_w(a, b) = <i_a w, i_b *w> - <i_b w, i_a *w>.</summary>
    private static Fr Kaehler(Fr[] w, Fr[] w2, Fr[] a, Fr[] b)
    {
        var f = Rf.FromVec5(w); var sf = Rf.FromVec5(Star(w2));
        return Rf.Dot(Rf.Contract(a, f), Rf.Contract(b, sf)) - Rf.Dot(Rf.Contract(b, f), Rf.Contract(a, sf));
    }

    private static Fr[,] Hessian(Fr[][] phis, Fr tau, out bool gZero)
    {
        int nPhi = phis.Length;
        Fr lam = 1, kappa = Q(1, 2), m6 = 1;
        int n = 252 + 10 * nPhi;
        var h = Mx.Zero(n);
        var v0 = Study.V0;
        for (int i = 0; i < 252; i++) for (int j = 0; j < 252; j++) h[i, j] = Study.H641[i, j];
        Fr[] Embed(int slot, Fr[] v) { var r = Rf.Zero(n); for (int a = 0; a < 10; a++) r[252 + 10 * slot + a] = v[a]; return r; }
        void AddOuter(Fr c, Fr[] u, Fr[] v)
        {
            for (int i = 0; i < n; i++)
            {
                if (u[i].IsZero) continue;
                for (int j = 0; j < n; j++) if (!v[j].IsZero) h[i, j] += c * u[i] * v[j];
            }
        }
        for (int s = 0; s < nPhi; s++) for (int a = 0; a < 6; a++) h[252 + 10 * s + a, 252 + 10 * s + a] += Q(2) * m6;
        var g = phis.Select((p, s) => Embed(s, p.Select(z => Q(2) * z).ToArray())).ToList();
        foreach (var gi in g) AddOuter(Q(2) * lam, gi, gi);
        if (nPhi == 2)
        {
            var g3 = Embed(0, phis[1]); var e = Embed(1, phis[0]);
            for (int i = 0; i < n; i++) g3[i] += e[i];
            AddOuter(Q(4) * lam, g3, g3);
        }
        var gq = Rf.Zero(n);
        for (int i = 0; i < 252; i++) gq[i] = Q(2) * v0[i];
        var gs = Rf.Zero(n);
        foreach (var gi in g) for (int i = 0; i < n; i++) gs[i] += gi[i];
        AddOuter(kappa, gq, gs); AddOuter(kappa, gs, gq);
        gZero = true;
        if (nPhi == 2 && !tau.IsZero)
        {
            var v0d = Rf.FromVec5(v0);
            gZero = Rf.Contract(phis[0], Rf.Contract(phis[1], v0d)).Count == 0;
            var cols = new Dictionary<int, Fr>[n];
            var c2v = Rf.Contract(phis[1], v0d);
            for (int i = 0; i < 252; i++) cols[i] = Rf.Contract(phis[0], Rf.Contract(phis[1], new Dictionary<int, Fr> { [Rf.Masks5[i]] = Fr.One }));
            for (int a = 0; a < 10; a++)
            {
                var ea = Rf.Zero(10); ea[a] = Fr.One;
                cols[252 + a] = Rf.Contract(ea, c2v);
                cols[262 + a] = Rf.Contract(phis[0], Rf.Contract(ea, v0d));
            }
            var nzc = Enumerable.Range(0, n).Where(i => cols[i].Count > 0).ToArray();
            foreach (int i in nzc) foreach (int j in nzc) h[i, j] += Q(2) * tau * Rf.Dot(cols[i], cols[j]);
        }
        return h;
    }

    private static List<Fr[]> Orbit(Fr[][] phis)
    {
        int n = 252 + 10 * phis.Length;
        return Study.KBasis.Select(k =>
        {
            var r = Rf.Zero(n);
            var w = Rf.Act5(k, Study.V0);
            for (int i = 0; i < 252; i++) r[i] = w[i];
            for (int s = 0; s < phis.Length; s++) { var pv = Rf.MatVec(k, phis[s]); for (int a = 0; a < 10; a++) r[252 + 10 * s + a] = pv[a]; }
            return r;
        }).ToList();
    }

    private static void Vacuum(Log log)
    {
        var rep = new Report();
        var saved = Console.Out;
        Console.SetOut(TextWriter.Null);
        try { Study.Part0(rep); Study.Part1(rep); Study.Part2a(rep); Study.Part2b(rep); }
        finally { Console.SetOut(saved); }
        var v0 = Study.V0;
        bool linkedOk = rep.Checks.All(c => c.Passed);

        // sign matrices in the two reflection cosets
        var all = Enumerable.Range(0, 1024).Select(bits => Enumerable.Range(0, 10).Select(a => ((bits >> a) & 1) == 1 ? -1 : 1).ToArray()).ToList();
        int Det6(int[] s) => s.Take(6).Aggregate(1, (x, y) => x * y);
        int Det4(int[] s) => s.Skip(6).Aggregate(1, (x, y) => x * y);
        var r6 = all.Where(s => Det6(s) == -1 && Det4(s) == 1).ToList();
        var r4 = all.Where(s => Det6(s) == 1 && Det4(s) == -1).ToList();
        int V0Sign(int[] s)
        {
            int sign = 0;
            for (int i = 0; i < 252; i++)
            {
                if (v0[i].IsZero) continue;
                int x = SignOf(Rf.Masks5[i], s);
                if (sign == 0) sign = x; else if (sign != x) return 0;
            }
            return sign;
        }
        int VecSign(int[] s, Fr[] phi)
        {
            int sign = 0;
            for (int a = 0; a < 10; a++) { if (phi[a].IsZero) continue; if (sign == 0) sign = s[a]; else if (sign != s[a]) return 0; }
            return sign;
        }
        var fix6 = r6.Where(s => V0Sign(s) != 0).ToList(); var fix4 = r4.Where(s => V0Sign(s) != 0).ToList();
        // W-projection: q_W of a five-form (anti-self-dual two-forms of the 4-block)
        Fr QW(Fr[] w)
        {
            Fr t = Fr.Zero;
            var asd = new[] { ((6, 7), (8, 9), -1), ((6, 8), (7, 9), 1), ((6, 9), (7, 8), -1) };
            for (int tm = 0; tm < 64; tm++)
            {
                if (BitOperations.PopCount((uint)tm) != 3) continue;
                foreach (var ((a, b), (c, d), sg) in asd)
                {
                    var x = w[Rf.Index5[tm | (1 << a) | (1 << b)]] + Q(sg) * w[Rf.Index5[tm | (1 << c) | (1 << d)]];
                    t += x * x * Q(1, 2);
                }
            }
            return t;
        }
        Fr[] ActSign(int[] s, Fr[] w) => w.Select((c, i) => SignOf(Rf.Masks5[i], s) > 0 ? c : -c).ToArray();
        Fr q0 = Rf.MatVec(Mx.Id(252), v0).Aggregate(Fr.Zero, (t, c) => t + c * c);
        bool r6KeepsW = r6.Take(8).All(s => QW(ActSign(s, v0)) == q0), r4MovesOut = r4.All(s => QW(ActSign(s, v0)).IsZero);

        // the Kaehler-type pairing: K-invariance and reflection oddness at rational points
        var rng = new Lcg(6531);
        Fr[] RandW() { var w = Rf.Zero(252); for (int k = 0; k < 40; k++) w[(int)(rng.Next() % 252)] = Q(rng.Small(3)); return w; }
        Fr[] RandV() => Enumerable.Range(0, 10).Select(_ => Q(rng.Small(3))).ToArray();
        bool kInv = true, odd = true, nonTrivial = false;
        for (int trial = 0; trial < 2; trial++)
        {
            var w = RandW(); var a = RandV(); var b = RandV();
            var val = Kaehler(w, w, a, b);
            nonTrivial |= !val.IsZero;
            foreach (var k in Study.KBasis)
            {
                var kw = Rf.Act5(k, w);
                var dv = Kaehler(kw, w, a, b) + Kaehler(w, kw, a, b) + Kaehler(w, w, Rf.MatVec(k, a), b) + Kaehler(w, w, a, Rf.MatVec(k, b));
                kInv &= dv.IsZero;
            }
            foreach (var s in r6.Take(3).Concat(r4.Take(3)))
            {
                var sv = Kaehler(ActSign(s, w), ActSign(s, w), a.Select((c, i) => s[i] > 0 ? c : -c).ToArray(), b.Select((c, i) => s[i] > 0 ? c : -c).ToArray());
                odd &= sv == -val;
            }
        }

        Fr[] V(params (int, long)[] e) { var v = Rf.Zero(10); foreach (var (i, x) in e) v[i] = Q(x); return v; }
        Fr Dot(Fr[] a, Fr[] b) => a.Zip(b, (x, y) => x * y).Aggregate(Fr.Zero, (s, x) => s + x);
        var points = new (string Id, string Label, Fr[][] Phis, Fr Tau)[]
        {
            ("five-form-only", "v0 alone (phase641)", Array.Empty<Fr[]>(), Fr.Zero),
            ("one-vector", "v0 + one real vector 2 e8 (phase643)", new[] { V((8, 2)) }, Fr.Zero),
            ("two-vectors-phase643", "v0 + phi1 = 2 e8, phi2 = e8 + e9 (phase643 point, c0 = 2)", new[] { V((8, 2)), V((8, 1), (9, 1)) }, Fr.One),
            ("two-vectors-perpendicular", "v0 + phi1 = 2 e8, phi2 = e9 (member c0 = 0 of the phase643 family)", new[] { V((8, 2)), V((9, 1)) }, Fr.One),
            ("two-vectors-collinear", "v0 + phi1 = 2 e8, phi2 = e8 (member c0^2 = a0 b0)", new[] { V((8, 2)), V((8, 1)) }, Fr.One),
        };
        var rows = new List<Dictionary<string, object>>();
        var summary = new Dictionary<string, (bool Preserved, string Inertia, string OddBlock, int OddOrbit, bool Commutes)>();
        foreach (var (id, label, phis, tau) in points)
        {
            // which type assignments admit a diagonal R6 element fixing the vacuum
            var good = fix6.Where(s => phis.All(p => VecSign(s, p) != 0)).ToList();
            var types = good.Select(s => $"five-form {(V0Sign(s) > 0 ? "+" : "-")}" + string.Concat(phis.Select((p, i) => $", vector{i + 1} {(VecSign(s, p) > 0 ? "+" : "-")}"))).Distinct().OrderBy(x => x).ToList();
            Fr dot = phis.Length == 2 ? Dot(phis[0], phis[1]) : Fr.Zero;
            Fr ka = phis.Length == 2 ? Kaehler(v0, v0, phis[0], phis[1]) : Fr.Zero;
            bool obstruction = phis.Length == 2 && !dot.IsZero && !ka.IsZero;
            var h = Hessian(phis, tau, out bool gZero);
            int n = h.GetLength(0);
            var inertia = Rf.Inertia(h);
            var orbit = Orbit(phis);
            int orbRank = Mx.Rank(orbit);
            bool annih = orbit.All(o => Rf.MatVec(h, o).All(z => z.IsZero));
            string oddText = "-"; int oddOrbit = 0; bool commutes = false; (int, int, int) oddIn = (0, 0, 0);
            if (good.Count > 0)
            {
                var s = good[0];
                var rho = new int[n];
                int e5 = V0Sign(s);
                for (int i = 0; i < 252; i++) rho[i] = e5 * SignOf(Rf.Masks5[i], s);
                for (int k = 0; k < phis.Length; k++) { int ek = VecSign(s, phis[k]); for (int a = 0; a < 10; a++) rho[252 + 10 * k + a] = ek * s[a]; }
                commutes = true;
                for (int i = 0; i < n && commutes; i++) for (int j = 0; j < n; j++) if (rho[i] != rho[j] && !h[i, j].IsZero) { commutes = false; break; }
                var oi = Enumerable.Range(0, n).Where(i => rho[i] < 0).ToArray();
                var blk = Mx.Zero(oi.Length);
                for (int i = 0; i < oi.Length; i++) for (int j = 0; j < oi.Length; j++) blk[i, j] = h[oi[i], oi[j]];
                oddIn = Rf.Inertia(blk);
                oddOrbit = Mx.Rank(orbit.Select(o => oi.Select(i => o[i]).ToArray()));
                oddText = $"({oddIn.Item1},{oddIn.Item2},{oddIn.Item3}) on {oi.Length} R-odd directions, of which {oddOrbit} are orbit directions";
            }
            bool preserved = good.Count > 0;
            summary[id] = (preserved, Lx.I3(inertia), oddText, oddOrbit, commutes);
            rows.Add(new Dictionary<string, object>
            {
                ["point"] = id, ["label"] = label, ["hessianInertia"] = Lx.I3(inertia), ["orbitRank"] = orbRank, ["hessianAnnihilatesOrbit"] = annih, ["alignmentTermVanishesAtThePoint"] = gZero,
                ["reflectionR6PreservedByTheVacuum"] = preserved, ["typeAssignmentsThatWork"] = types,
                ["phi1DotPhi2"] = dot.ToString(), ["kaehlerPairingOfPhi1Phi2"] = ka.ToString(),
                ["obstructionBothInvariantsNonzero"] = obstruction,
                ["hessianCommutesWithTheReflection"] = commutes, ["hessianOnROddDirections"] = oddText,
                ["rOddDirectionsFlatOrUnstableBeyondTheOrbit"] = preserved ? oddIn.Item2 + oddIn.Item3 - oddOrbit : -1,
            });
        }
        log.Tables["vacuumReflectionParity"] = new Dictionary<string, object>
        {
            ["potential"] = "phase641/643 family at the phase643 coupling point (V641 at mu2 = 32, l1 = 2, l2 = 1, m2 = 64; m6 = 1, lam = 1, kappa = 1/2, tau = 1), with (a0, b0, c0) set by the vacuum values so that every member is critical there",
            ["reflection"] = "R6: internal reflection of one direction of the 6-block times an element of K (diagonal sign matrices searched: 256 in the coset), acting on each form field with its own type sign",
            ["r6SignMatricesFixingV0UpToSign"] = fix6.Count, ["r4SignMatricesFixingV0UpToSign"] = fix4.Count,
            ["r4MapsV0OutOfItsKIrreducible_qW"] = r4MovesOut,
            ["kaehlerPairing"] = "A_w(a,b) = <i_a w, i_b *w> - <i_b w, i_a *w>: quartic K-invariant (w^2 a b), odd under every reflection when all fields are tensors; with types eps1, eps2 it has R-parity -eps1 eps2 while a.b has parity +eps1 eps2",
            ["points"] = rows,
        };
        var s0 = summary["five-form-only"]; var s1 = summary["one-vector"]; var s2 = summary["two-vectors-phase643"]; var sp = summary["two-vectors-perpendicular"]; var sc = summary["two-vectors-collinear"];
        var r2 = rows[2];
        bool okV = linkedOk && fix6.Count > 0 && fix4.Count == 0 && r6KeepsW && r4MovesOut && kInv && odd && nonTrivial
            && s0.Preserved && s1.Preserved && !s2.Preserved && (bool)r2["obstructionBothInvariantsNonzero"] && sp.Preserved && sc.Preserved
            && s2.Inertia == Lx.I3(Study.Inertias["complex-10-tau-positive"]) && s1.Inertia == Lx.I3(Study.Inertias["real-10"])
            && s0.Commutes && s1.Commutes && sp.Commutes && sc.Commutes
            && new[] { "five-form-only", "one-vector", "two-vectors-perpendicular" }.All(id => (int)rows.Single(r => (string)r["point"] == id)["rOddDirectionsFlatOrUnstableBeyondTheOrbit"] == 0);
        log.Check("vacuum-reflection-parity", "computed", okV,
            $"linked phase643 parts 0-2b reproduced ({linkedOk}). R6: {fix6.Count} diagonal elements of the coset fix v0 up to sign; R4: {fix4.Count}, and every R4 element maps v0 out of its K-irreducible W (q_W = 0: {r4MovesOut}; R6 keeps it in W: {r6KeepsW}), so no R4-type reflection is preserved (proved from K-invariance of W). The Kaehler-type pairing is K-invariant ({kInv}) and reflection-odd ({odd}). v0 alone: preserved, Hessian {s0.Inertia}, R-odd block {s0.OddBlock}. One real vector: preserved, {s1.Inertia}, {s1.OddBlock}. phase643 two-vector point (c0 = 2): phi1.phi2 = {r2["phi1DotPhi2"]} and Kaehler pairing = {r2["kaehlerPairingOfPhi1Phi2"]} are both nonzero, and they have opposite R-parity for every choice of types: R is spontaneously broken there (no element of the coset can fix the vacuum: proved). Member c0 = 0 (perpendicular one-forms of opposite type): preserved, Hessian {sp.Inertia}, R-odd block {sp.OddBlock}: no R-odd flat or unstable direction beyond the orbit. Collinear member: preserved, Hessian {sc.Inertia}, R-odd block {sc.OddBlock}");
        log.Predict("P13", "v0 preserved by an R6-type element, by no R4-type one; one vector preserved; phase643 two-vector point broken; c0 = 0 member preserved with Hessian (260,0,12), positive on R-odd directions outside the orbit",
            okV && sp.Inertia == "(260,0,12)" ? "held" : "refuted in part", $"v0 {s0.Preserved}; one vector {s1.Preserved}; phase643 point {s2.Preserved}; c0 = 0: {sp.Preserved}, {sp.Inertia}, odd block {sp.OddBlock}; collinear: {sc.Inertia}, {sc.OddBlock}");
    }

    // ------------------------------------------------------------------------------------------- fermion side
    private static void Fermions(Log log, RealModel m, KineticModel km)
    {
        var rng = new Lcg(6532);
        var vecs = Enumerable.Range(0, 2).Select(_ => m.Random(rng)).ToArray();
        int antiJ = 0, commE = 0, commZ = 0, commQ = 0, sqPlus = 0;
        var kinSigns = new Dictionary<string, HashSet<string>>();
        var p = Part2.Generic;
        Func<int, Probe> zeta = km.Z;
        Probe tauT = km.TraceOf(m.Tangent), tr6 = km.TraceOf(m.Normal6), tr4 = km.TraceOf(m.Normal4);
        Probe tauZf = Probe.Sum(tr6.Scale(2), tr4.Scale(-3));
        Func<int, Probe> psiZf = a => Probe.Sum(km.Z(a).Scale(4), tauT.Left(m.G[a], -1), tauZf.Left(m.G[a], 1));
        var builders = new (string Id, Func<long[], Form> B)[]
        {
            ("M-std", q => { var f = new Form(); km.AddDirac(f, km.Nu, q, 1); km.AddVectorSpinor(f, zeta, q, -1, 2, -1); foreach (int a in m.Normal) km.AddDirac(f, km.Z(a), q, 1); return f; }),
            ("M-zf-comp", q => { var f = new Form(); km.AddVectorSpinor(f, psiZf, q, -1, 2, -1); km.AddDirac(f, km.Nu, q, 1); km.AddDirac(f, tauT, q, 1); foreach (int a in m.Normal) km.AddDirac(f, km.Z(a), q, 60); km.AddDirac(f, tauZf, q, -1); return f; }),
        };
        var unit = new List<long[][]>();
        var pick = new Lcg(99);
        for (int k = 0; k < 40; k++) { var u = RealModel.Zero(); int c = (int)(pick.Next() % 15); int s; do { s = (int)(pick.Next() % 128); } while (m.Even(s) != (c == 0)); u[c][s] = 1; unit.Add(u); }
        unit.AddRange(vecs);
        foreach (int t in m.Tangent)
            foreach (int n in m.Normal)
            {
                var rs = m.G[t].Mul(m.G[n]); var rst = rs.Transpose();
                if (rs.Mul(m.J).Cmp(m.J.Mul(rs)) == -1) antiJ++;
                if (rs.Mul(rs).Cmp(m.Id) == 1) sqPlus++;
                long[][] R(long[][] v, Phase635.SignedPerm g) { var r = RealModel.Zero(); for (int c = 0; c < 15; c++) { r[c] = RealModel.Apply(g, v[c]); if (c == t + 1 || c == n + 1) for (int j = 0; j < 128; j++) r[c][j] = -r[c][j]; } return r; }
                bool e = true, z = true, qq = true;
                foreach (var v in vecs)
                {
                    e &= RealModel.IsZero(RealModel.Lin(1, m.E40(R(v, rs)), -1, R(m.E40(v), rs)));
                    z &= RealModel.IsZero(RealModel.Lin(1, m.EZ10(R(v, rs)), -1, R(m.EZ10(v), rs)));
                    qq &= RealModel.IsZero(RealModel.Lin(1, m.EQ4(R(v, rs)), -1, R(m.EQ4(v), rs)));
                }
                if (e) commE++; if (z) commZ++; if (qq) commQ++;
                // kinetic members: R^T K(r p) R = c K(p) ?
                if ((t == 6 || t == 11) && (n == 0 || n == 7))
                {
                    var pr = (long[])p.Clone(); pr[Array.IndexOf(m.Tangent, t)] *= -1;
                    foreach (var (id, b) in builders)
                    {
                        var k1 = b(p); var k2 = b(pr);
                        bool plus = true, minus = true;
                        foreach (var u in unit)
                        {
                            var lhs = R(k2.Apply(R(u, rs)), rst); var rhs = k1.Apply(u);
                            plus &= RealModel.IsZero(RealModel.Lin(1, lhs, -1, rhs));
                            minus &= RealModel.IsZero(RealModel.Lin(1, lhs, 1, rhs));
                        }
                        string key = $"{id}: tangent {(t == 6 ? "time" : "space")}, normal {(n == 0 ? "6-block" : "4-block")}";
                        if (!kinSigns.ContainsKey(key)) kinSigns[key] = new HashSet<string>();
                        kinSigns[key].Add(plus ? "invariant (+1)" : minus ? "sign reversed (-1)" : "not covariant");
                    }
                }
            }
        bool ok = antiJ == 40 && commE == 40 && commZ == 40 && commQ == 40;
        log.Tables["reflectionOnFermions"] = new Dictionary<string, object>
        {
            ["reflections"] = 40, ["anticommuteWithJ"] = antiJ, ["squareToPlusOne"] = sqPlus,
            ["commuteWithExoticProjector"] = commE, ["commuteWithZProjector"] = commZ, ["commuteWithQProjector"] = commQ,
            ["kineticMembersUnderR"] = kinSigns.ToDictionary(kv => kv.Key, kv => (object)string.Join(", ", kv.Value)),
            ["groupStructure"] = "R commutes with the sector projectors and anticommutes with J, so R X R^-1 = -X for every exotic-number generator X = J P: R normalises each U(1) (R exp(tX) R^-1 = exp(-tX)); the parities (-1)^P commute with R. The two symmetries are compatible and do not commute (semidirect product), exactly like a charge and a CP-type map",
            ["evidence"] = "exact: signed-permutation identities for J; projector commutators on 2 integer vectors per reflection; kinetic covariance on 42 vectors per case",
        };
        log.Check("reflection-and-exotic-number-are-compatible", "computed", ok,
            $"all 40 reflections R = G_t G_n: anticommute with J ({antiJ}/40), commute with the exotic projector ({commE}/40), with the Z projector ({commZ}/40) and with the Q projector ({commQ}/40); {sqPlus} square to +1. Hence R inverts the exotic-number rotation and commutes with the exotic parity: the two symmetries close into a semidirect product, neither breaks the other. No vacuum value carries exotic number (all order parameters are bosons of charge 0), so no combination of R with an exotic-number rotation is broken unless R itself is. Kinetic members under R (momentum reflected): " + string.Join("; ", kinSigns.Select(kv => $"{kv.Key}: {string.Join(", ", kv.Value)}")));
        log.Predict("P14", "R commutes with E, E_Z and the parities, anticommutes with the generator J E", ok ? "held" : "refuted", $"anticommute with J {antiJ}/40; commute with projectors {commE}/{commZ}/{commQ}");
    }
}
