// Phase684 - the section-induced fourth-order metric model (OUR construction, docs/OWN_COMPLETION_LINE.md):
// exact Ricci blocks of the total space at a section point, the contraction to the 4D Lagrangian coefficients,
// the fluctuation operators around a constant-curvature background, the critical point and the spectrum numbers,
// closed forms in the fibre parameter, the rigidity table, negative controls.
// Reads NO input file.  Writes output/section_induced_fourth_order_metric_model_audit.json and ..._summary.json only.
// No measured value appears anywhere; every number is a property of a model of ours that failed its own go criterion.
using System.Diagnostics;
using System.Text.Json;

namespace Phase684;

public sealed class Spec
{
    public readonly RatF Al, Be, Ga, De, Cw, C2;
    public readonly bool HasCriticalPoint;
    public readonly RatF K = 0, Geff = 0, M2 = 0, M0 = 0, Z0 = 0;
    public readonly bool HasSpinTwoPair, HasScalar;

    /// <summary>
    /// Lagrangian  al Ric^2 + be R^2 + ga R + de  (units 1/L, plus frame, L > 0).  The formulas are read off the operator
    /// identities checked in group C:
    ///   conformal first order:  ga e_ga + de e_de = 0, e_ga = 6 K e_de        =>  K = -de/(6 ga)
    ///   tensor:  (box - 2K)(al (box + 4K) + 24 be K + ga) h                   =>  second root box = 2K + M^2
    ///   conformal:  (box + 4K)((6 al + 18 be) box - 3 ga) psi                 =>  root box = m0^2
    /// </summary>
    public Spec(RatF al, RatF be, RatF ga, RatF de)
    {
        Al = al; Be = be; Ga = ga; De = de;
        Cw = al / 2; C2 = be + al / 3;
        HasCriticalPoint = !ga.IsZero;
        if (!HasCriticalPoint) return;
        K = -de / ((RatF)6 * ga);
        Geff = ga + (RatF)24 * C2 * K;
        HasSpinTwoPair = !al.IsZero;
        if (HasSpinTwoPair)
        {
            RatF root = -((RatF)4 * K * al + (RatF)24 * K * be + ga) / al;
            M2 = root - (RatF)2 * K;
            Z0 = Geff - (RatF)4 * Cw * K;
        }
        HasScalar = !((RatF)6 * al + (RatF)18 * be).IsZero;
        if (HasScalar) M0 = (RatF)3 * ga / ((RatF)6 * al + (RatF)18 * be);
    }
}

public static class Program
{
    static readonly List<(string id, bool passed, string detail)> Checks = new();
    static readonly Dictionary<string, object> Results = new();
    static readonly Stopwatch Clock = Stopwatch.StartNew();
    const string PhaseId = "phase684-section-induced-fourth-order-metric-model-audit";
    const string StatusPass = "section-induced-fourth-order-model-rigid-numbers-opposite-weight-spin-two-mode-no-go";
    const string StatusFail = "section-induced-fourth-order-model-audit-review-required";

    static void Check(string id, bool ok, string detail)
    {
        Checks.Add((id, ok, detail));
        Console.WriteLine($"[{(ok ? "PASS" : "FAIL")}] {id} ({Clock.Elapsed.TotalSeconds:F1}s): {detail}");
    }

    static readonly ParallelOptions Po = new() { MaxDegreeOfParallelism = 4 };
    static Q F(long a, long b) => Q.F(a, b);
    static RatF Rf(long a, long b = 1) => (RatF)Q.F(a, b);
    static string SigName(int[] s) => "(" + string.Join(",", s.Select(v => v > 0 ? "+" : "-")) + ")";

    // ---------------------------------------------------------------------------------------------- model algebra
    sealed class Legs
    {
        public RatF W = 0, C = 0, A = 0, B = 0;
    }

    /// <summary>block data in units 1/L: W = 1/(4 lam - 1), R_Y = R_4 + C, mixed Einstein shifts a (horizontal, trace) and b (nine)</summary>
    static Legs LegData()
    {
        RatF lam = RatF.Lam;
        var l = new Legs();
        l.W = (RatF)1 / ((RatF)4 * lam - 1);
        // R_Y = R_4 + 4 * W/4 + W/4 - 9 * 5/4  (four horizontal, one trace, nine remaining mixed Ricci values)
        l.C = (RatF)4 * l.W / 4 + l.W / 4 - (RatF)9 * Rf(5, 4);
        l.A = l.W / 4 - l.C / 2;
        l.B = Rf(-5, 4) - l.C / 2;
        return l;
    }

    /// <summary>
    /// sum over n legs of (rho_i + u + v R)^2 with sum rho_i = s R and sum rho_i^2 = q Ric^2, returned as the
    /// coefficients (Ric^2, R^2, R, 1)
    /// </summary>
    static RatF[] SumSquares(int n, int s, int q, RatF u, RatF v) =>
        new[] { (RatF)q, (RatF)(2 * s) * v + (RatF)n * v * v, (RatF)(2 * s) * u + (RatF)(2 * n) * u * v, (RatF)n * u * u };

    /// <summary>pull-back of the leg-weighted norm of the Einstein tensor of Y on the section (weights of the trace leg and of the nine legs)</summary>
    static Spec NormLagrangian(Legs l, RatF wt, RatF w9, RatF? wh = null)
    {
        RatF half = Rf(-1, 2);
        var h = SumSquares(4, 1, 1, l.A, half);
        var t = SumSquares(1, 0, 0, l.A, half);
        var n = SumSquares(9, 0, 0, l.B, half);
        RatF whh = wh ?? 1;
        var c = new RatF[4];
        for (int i = 0; i < 4; i++) c[i] = whh * h[i] + wt * t[i] + w9 * n[i];
        return new Spec(c[0], c[1], c[2], c[3]);
    }

    static Spec AtLam(Spec s, Q lam) => new(s.Al.At(lam), s.Be.At(lam), s.Ga.At(lam), s.De.At(lam));
    static Q Val(RatF r) => r.IsConstant ? r.At(Q.Zero) : throw new InvalidOperationException("not a constant");

    static string SpecLine(Spec s)
    {
        if (!s.HasCriticalPoint) return $"Lagrangian {Val(s.Al)} Ric^2 + {Val(s.Be)} R^2 + ({Val(s.Ga)}/L) R + {Val(s.De)}/L^2: no R term, no constant-curvature critical point";
        string t = $"K L = {Val(s.K)}, gamma_eff L = {Val(s.Geff)}";
        if (s.HasSpinTwoPair) t += $", M^2 L = {Val(s.M2)}";
        if (s.HasScalar) t += $", m0^2 L = {Val(s.M0)}";
        return t;
    }

    static string SignPattern(Spec s, int lSign)
    {
        Q ls = lSign;
        string t = $"K {Q.SignName(Val(s.K) * ls)}";
        if (s.HasSpinTwoPair) t += $", M^2 {Q.SignName(Val(s.M2) * ls)}, weights: massless {Q.SignName(Val(s.Z0) * ls)}, massive spin-two {Q.SignName(-Val(s.Z0) * ls)}";
        if (s.HasScalar) t += $", scalar {Q.SignName(Val(s.Geff) * ls)}, m0^2 {Q.SignName(Val(s.M0) * ls)}";
        return t;
    }

    // ---------------------------------------------------------------------------------------------- monomials
    static Q[,] Monomial(int i, int j)
    {
        var c = new Q[5, 5];
        c[i, j] = Q.One;
        return c;
    }

    static readonly (int i, int j)[] Monos = BuildMonos();
    static (int, int)[] BuildMonos()
    {
        var l = new List<(int, int)>();
        for (int d = 0; d <= 4; d++) for (int i = d; i >= 0; i--) l.Add((i, d - i));
        return l.ToArray();
    }

    sealed class FluctRow
    {
        public Q[] Second = Array.Empty<Q>(), First = Array.Empty<Q>();
        public Q Op1, Op2;
        public bool Aux = true;
        public Q[] ControlOps = Array.Empty<Q>();
    }

    public static int Main()
    {
        string studyDir = FindStudyDir();
        Console.WriteLine("Phase684: section-induced fourth-order metric model, exact audit (a model of ours; no measured value is used)");

        // =========================================================================================== A. total space
        int[] eu = { 1, 1, 1, 1 }, lo = { 1, -1, -1, -1 }, lp = { -1, 1, 1, 1 }, nn = { 1, 1, -1, -1 };
        var cases = new (int[] sig, Q lam, Q l)[]
        {
            (eu, F(1, 2), 1), (lo, F(1, 2), 1), (eu, F(1, 2), F(-5, 3)), (lp, F(1, 2), F(2, 3)),
            (eu, 0, 1), (lo, F(1, 3), F(7, 2)), (eu, 2, 1), (lo, F(3, 7), -1),
            (lo, F(1, 2), -1), (lp, F(1, 2), F(-3, 2)), (lo, F(1, 2), F(3, 5)), (eu, F(4, 15), 1),
            (nn, F(1, 2), 1), (lo, F(2, 7), 1), (eu, F(1, 2), F(9, 4)), (lo, F(3, 5), F(5, 7)),
            (eu, -1, F(-1, 3)), (lp, 0, F(2, 3)), (lo, F(1, 2), 1), (eu, F(1, 2), -1),
        };
        int nc = cases.Length;
        var jets = new SectionJet[nc];
        for (int i = 0; i < nc; i++) jets[i] = SectionJet.Random(684001UL + (ulong)i, cases[i].sig);
        // work list: the cases, two sign-frame pairs (reference and flipped), six mutated runs
        var work = new List<(string tag, SectionJet jet, Q lam, Q l, Mutation mut)>();
        for (int i = 0; i < nc; i++) work.Add(($"case{i}", jets[i], cases[i].lam, cases[i].l, Mutation.None));
        var jEu = jets[0];
        var jLp = SectionJet.Random(684101UL, lp);
        work.Add(("refEu", jEu, F(1, 2), -1, Mutation.None));
        work.Add(("flipEu", jEu.Negated(), F(1, 2), 1, Mutation.None));
        work.Add(("refLp", jLp, F(1, 2), -1, Mutation.None));
        work.Add(("flipLp", jLp.Negated(), F(1, 2), 1, Mutation.None));
        foreach (var mut in new[] { Mutation.DoubledConnection, Mutation.FrozenConnection, Mutation.WrongTraceTerm })
        {
            work.Add(($"mut{mut}0", jets[0], cases[0].lam, cases[0].l, mut));
            work.Add(($"mut{mut}1", jets[1], cases[1].lam, cases[1].l, mut));
        }
        var reps = new TotalReport[work.Count];
        Parallel.For(0, work.Count, Po, i => reps[i] = Total.Compute(work[i].jet, work[i].lam, work[i].l, work[i].mut));
        TotalReport Rep(string tag) => reps[work.FindIndex(x => x.tag == tag)];
        Console.WriteLine($"total-space runs finished ({work.Count} exact 2-jets of the 14 x 14 metric) at {Clock.Elapsed.TotalSeconds:F1}s");

        {
            int ok = 0, okFrame = 0, okSym = 0, okH = 0, okMix = 0, okV = 0, okTr = 0, okS = 0;
            var perCase = new List<object>();
            for (int i = 0; i < nc; i++)
            {
                var r = reps[i];
                if (r.AllBlocks) ok++;
                if (r.FrameBlockDiagonal) okFrame++;
                if (r.RicciSymmetric) okSym++;
                if (r.Horizontal) okH++;
                if (r.Mixed) okMix++;
                if (r.Vertical) okV++;
                if (r.TraceLegNorm) okTr++;
                if (r.Scalar) okS++;
                perCase.Add(new Dictionary<string, object>
                {
                    ["seed"] = 684001 + i, ["baseSignature"] = SigName(cases[i].sig), ["lam"] = cases[i].lam.ToString(), ["L"] = cases[i].l.ToString(),
                    ["allBlockStatements"] = r.AllBlocks, ["R4"] = r.R4.ToString(), ["RY"] = r.RY.ToString(), ["normOfEinsteinTensor"] = r.Norm.ToString(),
                    ["totalSignature"] = $"({r.Inertia.pos},{r.Inertia.neg})",
                });
            }
            Results["totalSpaceCases"] = perCase;
            Check("A1-ricci-blocks-of-total-space-on-the-section", ok == nc,
                $"[exact, sampled at {nc} rational jets of the section: generic value, first, second and third derivatives; base signatures (+,+,+,+), (+,-,-,-), (-,+,+,+), (+,+,-,-); " +
                $"lam in {{1/2, 0, 1/3, 2, 3/7, 4/15, 2/7, 3/5, -1}}; both signs of L] in the adapted frame (horizontal lifts, vertical): metric block diagonal with horizontal block g {okFrame}/{nc}; " +
                $"Ricci symmetric {okSym}/{nc}; Ric_Y(H,H) = Ric_4 + W g/(4L), W = 1/(4 lam - 1): {okH}/{nc}; Ric_Y(H,V) = 0: {okMix}/{nc}; " +
                $"Ric_Y(V,V) = -(5/(4L)) G_VV + ((W+5)/(4L)) G_VV.Pi_trace (mixed values W/(4L) on the trace leg, -5/(4L) on the nine others): {okV}/{nc}; " +
                $"G(trace,trace) = -4L(4 lam - 1): {okTr}/{nc}; R_Y = R_4 + (5W - 45)/(4L): {okS}/{nc}. Not a symbolic identity in the jet, L, lam: sampled exactly.");

            int generic = 0, third = 0, two = 0;
            for (int i = 0; i < nc; i++) { if (reps[i].BaseNotEinstein) generic++; if (reps[i].ThirdDerivativesEnter) third++; if (reps[i].Ricci4TwoWays) two++; }
            Check("A2-jets-are-generic-and-third-derivatives-enter", generic == nc && third == nc,
                $"[exact] the base is not Einstein at the point in {generic}/{nc} jets, and the second-order part of the section's Christoffel symbols (third derivatives of the section) is nonzero and enters the 2-jet of the metric of Y in {third}/{nc}: the vanishing mixed block is tested against gradient-of-curvature terms");
            Check("A3-four-dimensional-ricci-two-ways", two == nc,
                $"[exact] the Ricci tensor of the section at the point from the series ring (Christoffel symbols by differentiation, degree 3) equals the one from the pointwise 2-jet formula in {two}/{nc} jets; the same pointwise routine is the one applied to the 14 x 14 metric");

            int okN = 0, half = 0, okHalf = 0;
            for (int i = 0; i < nc; i++)
            {
                var r = reps[i];
                if (r.NormGeneral) okN++;
                if (cases[i].lam == F(1, 2))
                {
                    half++;
                    Q l = cases[i].l;
                    if (r.Norm == r.Ric2 + F(5, 2) * r.R4 * r.R4 - F(99, 2) * r.R4 / l + F(2115, 8) / (l * l) && r.RY == r.R4 - (Q)10 / l) okHalf++;
                }
            }
            Check("A4-norm-of-einstein-tensor-natural-contraction-general-lam", okN == nc,
                $"[exact, same {nc} jets] G_AB G^AB = tr((G^-1 G_E)^2) with the full inverse 14 x 14 metric equals Ric_4^2 + (5/2) R^2 - (3a + 9b) R/L + (5a^2 + 9b^2)/L^2, a = W/4 - C/2, b = -5/4 - C/2, C = (5W - 45)/4: {okN}/{nc}. No leg signs enter in any signature.");
            Check("A5-norm-of-einstein-tensor-at-lam-one-half", okHalf == half && half >= 8,
                $"[exact] at the {half} jets with lam = 1/2: G_AB G^AB = Ric^2 + (5/2) R^2 - (99/(2L)) R + 2115/(8 L^2) and R_Y = R_4 - 10/L: {okHalf}/{half}");

            // sign-frame map
            var refEu = Rep("refEu"); var flEu = Rep("flipEu"); var refLp = Rep("refLp"); var flLp = Rep("flipLp");
            bool SameRicci(TotalReport fl, TotalReport rf)
            {
                for (int a = 0; a < Total.N; a++) for (int b = 0; b < Total.N; b++)
                    if (fl.Ric[a, b] != (Q)((a < 4 ? 1 : -1) * (b < 4 ? 1 : -1)) * rf.Ric[a, b]) return false;
                return true;
            }
            bool m1 = Total.FlippedJetIsMinus(flEu, refEu), m2 = Total.FlippedJetIsMinus(flLp, refLp);
            bool r1 = SameRicci(flEu, refEu) && flEu.RY == -refEu.RY && flEu.Norm == refEu.Norm && flEu.R4 == -refEu.R4 && Lin.Same(flEu.Ric4, refEu.Ric4);
            bool r2 = SameRicci(flLp, refLp) && flLp.RY == -refLp.RY && flLp.Norm == refLp.Norm && flLp.R4 == -refLp.R4 && Lin.Same(flLp.Ric4, refLp.Ric4);
            bool blocksBoth = refEu.AllBlocks && flEu.AllBlocks && refLp.AllBlocks && flLp.AllBlocks;
            Check("A6-sign-frame-map-is-exact", m1 && m2 && r1 && r2 && blocksBoth && flLp.Inertia == (7, 7, 0) && refLp.Inertia == (7, 7, 0),
                $"[exact, two jets] G(-g; L) = -G(g; -L): with y -> -y the 2-jet (value, first and second derivatives) of the 14 x 14 metric built from the negated section and L equals minus the one built from the section and -L " +
                $"(positive definite base: {m1}; base (-,+,+,+): {m2}); Ric_AB equal, R_Y opposite, G_AB G^AB equal, Ric_4 equal, R_4 opposite ({r1}, {r2}). " +
                $"So base (+,-,-,-) with L > 0 (the repo's convention, total signature ({flLp.Inertia.pos},{flLp.Inertia.neg})) is the plus frame (base (-,+,+,+)) with L -> -L.");

            // signatures
            int okI = 0;
            var named = new List<string>();
            for (int i = 0; i < nc; i++)
            {
                int p = cases[i].sig.Count(v => v > 0), q = 4 - p;
                int fp = p * (p + 1) / 2 + q * (q + 1) / 2, fn = p * q;
                if (cases[i].lam > F(1, 4)) { fp--; fn++; }
                if (cases[i].l.Sign < 0) (fp, fn) = (fn, fp);
                if (reps[i].Inertia == (p + fp, q + fn, 0)) okI++;
                if (cases[i].lam == F(1, 2)) named.Add($"{SigName(cases[i].sig)} L {(cases[i].l.Sign > 0 ? ">" : "<")} 0: ({reps[i].Inertia.pos},{reps[i].Inertia.neg})");
            }
            bool four = reps[0].Inertia == (13, 1, 0) && reps[2].Inertia == (5, 9, 0) && reps[3].Inertia == (9, 5, 0) && reps[1].Inertia == (7, 7, 0);
            Check("A7-total-signatures-by-exact-inertia", okI == nc && four,
                $"[exact] inertia of the 14 x 14 metric at the point agrees with the count (base (p,q); fibre p(p+1)/2 + q(q+1)/2 against pq, the trace leg changing side for lam > 1/4, all fibre signs reversed for L < 0) in {okI}/{nc} cases; at lam = 1/2: " + string.Join("; ", named.Distinct()));
        }

        // =========================================================================================== B. contraction
        var legs = LegData();
        var v1 = NormLagrangian(legs, 1, 1);
        Q half1 = F(1, 2);
        {
            RatF lam = RatF.Lam;
            RatF four = (RatF)4 * lam - 1, tw = (RatF)25 * lam - 7;
            RatF n1 = new PolyQ(18, -130, 235);
            RatF gaClosed = Rf(-9) * tw / four;
            RatF deClosed = Rf(45, 2) * n1 / (four * four);
            bool cOk = legs.C.Same(((RatF)5 * legs.W - 45) / 4);
            bool coefOk = v1.Al.Same(1) && v1.Be.Same(Rf(5, 2)) && v1.Ga.Same(-((RatF)3 * legs.A + (RatF)9 * legs.B)) && v1.De.Same((RatF)5 * legs.A * legs.A + (RatF)9 * legs.B * legs.B);
            bool closed = v1.Ga.Same(gaClosed) && v1.De.Same(deClosed);
            Check("B1-contraction-to-four-dimensional-coefficients-general-lam", cOk && coefOk && closed,
                $"[exact, rational functions of lam, units 1/L; input: the block statements of A1] mixed Einstein values on the section: rho_i + a/L - R/2 (four horizontal, rho_i the mixed 4D Ricci values), a/L - R/2 (trace leg), b/L - R/2 (nine legs); " +
                $"sum of squares = Ric^2 + (5/2) R^2 + gamma R + delta with gamma L = {v1.Ga} = -9(25 lam - 7)/(4 lam - 1) and delta L^2 = {v1.De} = 45(235 lam^2 - 130 lam + 18)/(2 (4 lam - 1)^2); R_Y - R_4 = (5W - 45)/(4L): {cOk}. " +
                "The scaling with L is by counting dimensions [hand] and is sampled through the jets of A4.");
            var s = AtLam(v1, half1);
            bool num = Val(s.Al) == Q.One && Val(s.Be) == F(5, 2) && Val(s.Ga) == F(-99, 2) && Val(s.De) == F(2115, 8) && legs.A.At(half1) == F(21, 4) && legs.B.At(half1) == F(15, 4) && legs.C.At(half1) == (Q)(-10);
            // Ric^2 = (1/2) Weyl^2 + (1/3) R^2 - (1/2) Euler, in the basis (Riem^2, Ric^2, R^2): Weyl^2 = (1,-2,1/3), Euler = (1,-4,1)
            Q[] weyl = { 1, -2, F(1, 3) }, euler = { 1, -4, 1 };
            bool id = true;
            Q[] want = { 0, 1, 0 };
            Q[] r2 = { 0, 0, 1 };
            for (int i = 0; i < 3; i++) if (F(1, 2) * weyl[i] + F(1, 3) * r2[i] - F(1, 2) * euler[i] != want[i]) id = false;
            bool weylForm = v1.Cw.Same(Rf(1, 2)) && v1.C2.Same(Rf(17, 6));
            Check("B2-coefficients-at-lam-one-half-and-weyl-form", num && id && weylForm,
                $"[exact] lam = 1/2: a = 21/4, b = 15/4, C = -10; Lagrangian Ric^2 + (5/2) R^2 - (99/(2L)) R + 2115/(8 L^2). With Weyl^2 = Riem^2 - 2 Ric^2 + R^2/3 and the Euler density Riem^2 - 4 Ric^2 + R^2 (4D definitions, typed in): " +
                $"Ric^2 = Weyl^2/2 + R^2/3 - Euler/2 ({id}), so the Lagrangian is (1/2) Weyl^2 + (17/6) R^2 - (99/(2L)) R + 2115/(8 L^2) up to the Euler density; the coefficients 1/2 and 17/6 do not depend on lam ({weylForm}). " +
                "That the Euler density drops out of the fluctuation operators is checked, not assumed, in C3 and C5 (alpha enters only through alpha/2 and beta + alpha/3).");
        }

        // =========================================================================================== C. fluctuation operators
        var fcases = new[]
        {
            new FluctCase(1, 1, 1, 1, 1, 1, "positive definite"),
            new FluctCase(-1, 1, 1, 1, F(2, 3), F(3, 2), "mostly-plus, z timelike"),
            new FluctCase(1, 1, 1, -1, F(3, 2), F(1, 2), "mostly-plus, w timelike"),
            new FluctCase(-1, 1, 1, -1, F(1, 2), 2, "signature (2,2)"),
            new FluctCase(1, -1, -1, -1, F(5, 4), 1, "mostly-minus, z timelike"),
            new FluctCase(-1, -1, -1, 1, 1, F(4, 3), "mostly-minus, w timelike"),
        };
        var spot = new[]
        {
            new FluctCase(1, 1, 1, -1, F(7, 5), F(5, 3), "mostly-plus, random quartic"),
            new FluctCase(-1, -1, -1, 1, F(3, 4), F(2, 5), "mostly-minus, random quartic"),
        };
        {
            // self-test of the Euler-Lagrange extraction on random coefficient functions
            var rng = new Rng(684500UL);
            bool st = true;
            var tests = new (int i, int j, Q c)[] { (0, 0, Q.One), (1, 0, Q.One), (0, 1, Q.One), (2, 0, F(1, 2)), (1, 1, Q.One), (0, 2, F(1, 2)) };
            for (int trial = 0; trial < 5; trial++)
            {
                var p = new Q[6][];
                for (int jj = 0; jj < 6; jj++)
                {
                    var c = new Q[5, 5];
                    for (int i = 0; i <= 2; i++) for (int j = 0; i + j <= 2; j++) c[i, j] = rng.Frac(5, 3);
                    p[jj] = Fluct.Poly(c, 0, 0);
                }
                var r = Fluct.R;
                // derivative orders J in the order (0,0), (1,0), (0,1), (2,0), (1,1), (0,2)
                (int a, int b)[] ders = { (0, 0), (1, 0), (0, 1), (2, 0), (1, 1), (0, 2) };
                var bm = new Q[6][];
                for (int m = 0; m < 6; m++)
                {
                    var g = Fluct.Poly(Scaled(Monomial(tests[m].i, tests[m].j), tests[m].c), 0, 0);
                    var acc = r.Zero();
                    for (int jj = 0; jj < 6; jj++)
                    {
                        var dg = g;
                        for (int k = 0; k < ders[jj].a; k++) dg = r.D(dg, 0);
                        for (int k = 0; k < ders[jj].b; k++) dg = r.D(dg, 1);
                        r.MulInto(acc, p[jj], dg);
                    }
                    bm[m] = acc;
                }
                Q expect = Q.Zero;
                for (int jj = 0; jj < 6; jj++)
                {
                    var d = p[jj];
                    for (int k = 0; k < ders[jj].a; k++) d = r.D(d, 0);
                    for (int k = 0; k < ders[jj].b; k++) d = r.D(d, 1);
                    expect += ((ders[jj].a + ders[jj].b) % 2 == 0 ? Q.One : -Q.One) * d[0];
                }
                if (Fluct.EulerLagrangeAtPoint(bm) != expect) st = false;
            }
            Check("C0-euler-lagrange-extraction-self-test", st,
                "[exact] for five random sets of coefficient polynomials P_J (J over derivatives of order <= 2), the pairings sum_J P_J d^J G_m with the six test monomials return sum_J (-1)^|J| d^J P_J at the point");
        }

        var flucts = fcases.Select(c => new Fluct(c)).ToArray();
        var spots = spot.Select(c => new Fluct(c)).ToArray();
        {
            bool bg = flucts.All(f => f.BackgroundIsConstantCurvature()) && spots.All(f => f.BackgroundIsConstantCurvature());
            Check("C1-backgrounds-have-constant-curvature", bg,
                "[exact, to second order around the point] gbar = (1/(k z^2)) diag(sz, s1, s2, sw) has Ric = 3 K g, R = 12 K with K = -sz k: " +
                string.Join("; ", fcases.Concat(spot).Select(c => $"{c.Label} ({(c.Sz > 0 ? "+" : "-")}{(c.S1 > 0 ? "+" : "-")}{(c.S2 > 0 ? "+" : "-")}{(c.Sw > 0 ? "+" : "-")}), k = {c.K0}, z0 = {c.Z0}: K = {-(Q)c.Sz * c.K0}")) +
                ". A background with K > 0 and a positive definite metric is not in this chart [not done].");
        }

        // work list: (fluct, family, perturbation); the fifteen monomials for each of the six cases, one random quartic for each spot case
        var fwork = new List<(Fluct fl, Family fam, Q[,] f, bool controls, bool top)>();
        for (int ci = 0; ci < flucts.Length; ci++)
            foreach (var fam in new[] { Family.TransverseTraceless, Family.Conformal })
                foreach (var (i, j) in Monos) fwork.Add((flucts[ci], fam, Monomial(i, j), ci == 0, i + j == 4 && j % 2 == 0));
        {
            var rng = new Rng(684600UL);
            for (int si = 0; si < spots.Length; si++)
                foreach (var fam in new[] { Family.TransverseTraceless, Family.Conformal })
                {
                    var c = new Q[5, 5];
                    for (int i = 0; i <= 4; i++) for (int j = 0; i + j <= 4; j++) c[i, j] = rng.Frac(4, 3);
                    fwork.Add((spots[si], fam, c, false, true));
                }
        }
        var rows = new FluctRow[fwork.Count];
        var fluctClock = Stopwatch.StartNew();
        Parallel.For(0, fwork.Count, Po, i =>
        {
            var (fl, fam, f, controls, _) = fwork[i];
            var row = new FluctRow();
            (row.Second, row.First) = fl.EulerLagrange(fam, f);
            if (fam == Family.TransverseTraceless)
            {
                var (o1, o2, only) = fl.TensorOperators(f, 4);
                row.Op1 = o1; row.Op2 = o2;
                row.Aux = only && fl.FamilyIsTransverseTraceless(f);
                if (controls) row.ControlOps = new[] { fl.TensorOperators(f, 0).second, fl.TensorOperators(f, 5).second, fl.TensorOperators(f, 2).second };
            }
            else
            {
                (row.Op1, row.Op2) = fl.ScalarOperators(f);
            }
            rows[i] = row;
        });
        fluctClock.Stop();
        Console.WriteLine($"fluctuation runs finished ({fwork.Count} perturbations, six pairings each) in {fluctClock.Elapsed.TotalSeconds:F2}s, at {Clock.Elapsed.TotalSeconds:F1}s");

        int ttAl = 0, ttBe = 0, ttGa = 0, ttFirst = 0, ttAux = 0, ttN = 0, ttNonzero = 0, ttTop = 0, topN = 0;
        int cfAl = 0, cfBe = 0, cfGa = 0, cfFirstAB = 0, cfCrit = 0, cfDeNonzero = 0, cfN = 0, cfNonzero = 0, cfTop = 0;
        int ctlWeyl = 0, ctlShift = 0, ctlC2 = 0, ctlConf = 0, ctlN = 0;
        Q firstDeRatio = Q.Zero;
        for (int i = 0; i < fwork.Count; i++)
        {
            var (fl, fam, _, controls, top) = fwork[i];
            var row = rows[i];
            Q k = fl.K;
            if (fam == Family.TransverseTraceless)
            {
                ttN++;
                Q fct = fl.VolumeAtPoint * fl.InverseMetricAtPoint(1) * fl.InverseMetricAtPoint(2);
                if (row.Second[0] == fct * row.Op2) ttAl++;
                if (row.Second[1] == fct * (Q)24 * k * row.Op1) ttBe++;
                if (row.Second[2] - (Q)6 * k * row.Second[3] == fct * row.Op1) ttGa++;
                if (row.First.All(v => v.IsZero)) ttFirst++;
                if (row.Aux) ttAux++;
                if (!row.Second[0].IsZero) ttNonzero++;
                if (top) { topN++; if (!row.Second[0].IsZero) ttTop++; }
                if (controls)
                {
                    ctlN++;
                    if (row.Second[0] != fct * (Q)2 * row.ControlOps[0]) ctlWeyl++;
                    if (row.Second[0] != fct * row.ControlOps[1]) ctlShift++;
                    if (row.Second[0] != fct * row.ControlOps[2]) ctlC2++;
                }
            }
            else
            {
                cfN++;
                Q fv = fl.VolumeAtPoint;
                if (row.Second[0] == (Q)6 * fv * row.Op2) cfAl++;
                if (row.Second[1] == (Q)18 * fv * row.Op2) cfBe++;
                if (row.Second[2] - (Q)6 * k * row.Second[3] == -(Q)3 * fv * row.Op1) cfGa++;
                if (row.First[0].IsZero && row.First[1].IsZero) cfFirstAB++;
                if (row.First[2] == (Q)6 * k * row.First[3]) cfCrit++;
                if (row.First[3] == (Q)2 * fv) cfDeNonzero++;
                if (!row.Second[0].IsZero) cfNonzero++;
                if (top && !row.Second[0].IsZero && !row.Second[1].IsZero) cfTop++;
                if (controls && row.Second[0] != F(9, 2) * fv * row.Op2) ctlConf++;
                firstDeRatio = row.First[3] / fv;
            }
        }
        {
            // a record of raw values: the perturbation t^2 w^2 in each sign case
            var samples = new List<object>();
            for (int i = 0; i < fwork.Count; i++)
            {
                var (fl, fam, f, _, _) = fwork[i];
                if (f[2, 2] != Q.One || !f[4, 0].IsZero) continue;
                samples.Add(new Dictionary<string, object>
                {
                    ["case"] = fl.Case.Label, ["K"] = fl.K.ToString(), ["family"] = fam == Family.TransverseTraceless ? "tensor" : "conformal", ["perturbation"] = "t^2 w^2",
                    ["eulerLagrangeOfRicSquared"] = rows[i].Second[0].ToString(), ["eulerLagrangeOfRSquared"] = rows[i].Second[1].ToString(),
                    ["eulerLagrangeOfR"] = rows[i].Second[2].ToString(), ["eulerLagrangeOfVolume"] = rows[i].Second[3].ToString(),
                    ["firstOperatorAtPoint"] = rows[i].Op1.ToString(), ["secondOperatorAtPoint"] = rows[i].Op2.ToString(),
                });
            }
            Results["fluctuationSamples"] = samples;
            Results["fluctuationSeconds"] = Math.Round(fluctClock.Elapsed.TotalSeconds, 2);
        }
        string sampleText = $"{fcases.Length} sign cases x the 15 monomials t^i w^j of degree <= 4 (the complete 4-jet of the perturbation at the point) plus {spot.Length} random quartics at other points";
        Check("C2-tensor-family-is-transverse-traceless-and-first-order-part-drops", ttAux == ttN && ttFirst == ttN,
            $"[exact; {sampleText}] h = F(z,w)(dx1 dx2 + dx2 dx1): trace zero, divergence zero to third order around the point, the candidate operators have no other component: {ttAux}/{ttN}; " +
            $"the Euler-Lagrange expression of the first-order part of each of the four densities (Ric^2, R^2, R, 1) vanishes: {ttFirst}/{ttN}");
        Check("C3-tensor-operator-identity", ttAl == ttN && ttBe == ttN && ttGa == ttN && ttTop == topN && topN == 20,
            $"[exact; {sampleText}; from the definition of curvature, no field equation used] Euler-Lagrange expression of the second-order Lagrangian of sqrt|g| (alpha Ric^2 + beta R^2 + gamma (R - 6K)) at the point = sqrt|g| g^11 g^22 times " +
            $"alpha (box - 2K)(box + 4K) h: {ttAl}/{ttN}; beta 24 K (box - 2K) h: {ttBe}/{ttN}; gamma (box - 2K) h: {ttGa}/{ttN} (not vacuous: the alpha part is nonzero in {ttNonzero} of them, among them all {ttTop}/{topN} perturbations that carry the fourth-order part: t^4, t^2 w^2, w^4 in each sign case and the random quartics; monomials odd in w and of low degree are annihilated at the point by both sides). " +
            "Equivalently (box - 2K)(gamma_eff + 2 cw (box - 4K)) h with cw = alpha/2, c2 = beta + alpha/3, gamma_eff = gamma + 24 c2 K.");
        Check("C4-criticality-in-the-conformal-direction-for-general-constant-term", cfFirstAB == cfN && cfCrit == cfN && cfDeNonzero == cfN,
            $"[exact] g = gbar (1 + eps psi): the first-order Euler-Lagrange expression is alpha * 0 + beta * 0 ({cfFirstAB}/{cfN}) + gamma e_R + delta e_1 with e_R = 6 K e_1 ({cfCrit}/{cfN}) and e_1 = {firstDeRatio} sqrt|g| != 0 ({cfDeNonzero}/{cfN}): " +
            "it vanishes if and only if delta = -6 gamma K, i.e. K = -delta/(6 gamma). (That every direction is critical then follows from the symmetry of the background [hand]; the tensor direction is C2.)");
        Check("C5-conformal-operator-identity", cfAl == cfN && cfBe == cfN && cfGa == cfN && cfTop == topN,
            $"[exact; {sampleText}] Euler-Lagrange expression of the second-order Lagrangian at the point = sqrt|g| times alpha 6 box (box + 4K) psi: {cfAl}/{cfN}; beta 18 box (box + 4K) psi: {cfBe}/{cfN}; gamma (-3)(box + 4K) psi: {cfGa}/{cfN} (not vacuous: the alpha part is nonzero in {cfNonzero} of them, among them all {cfTop}/{topN} that carry the fourth-order part). " +
            "Equivalently -3 sqrt|g| (gamma - 6 c2 box)(box + 4K) psi.");

        // =========================================================================================== D. spectrum at lam = 1/2
        var sHalf = AtLam(v1, half1);
        {
            Q k = Val(sHalf.K), ge = Val(sHalf.Geff), m2 = Val(sHalf.M2), m0 = Val(sHalf.M0), z0 = Val(sHalf.Z0);
            bool ok = k == F(235, 264) && ge == F(364, 33) && m2 == F(-37, 4) && m0 == F(-99, 34) && m0 / m2 == F(198, 629) && m2 / k == F(-2442, 235) && m0 / k == F(-13068, 3995) && (Q)12 * k == F(235, 22);
            bool forms = m2 == (Q)2 * k - ge / ((Q)2 * Val(sHalf.Cw)) && m0 == Val(sHalf.Ga) / ((Q)6 * Val(sHalf.C2)) && z0 == -(Q)2 * Val(sHalf.Cw) * m2;
            Check("D1-critical-point-and-spectrum-numbers-at-lam-one-half", ok && forms,
                $"[exact arithmetic on the operators of C3-C5] constant-curvature critical point K L = {k} (R L = {(Q)12 * k}); gamma_eff L = {ge}; spin two: (box - 2K)(box - 2K - M^2) with M^2 L = {m2}; scalar: (box - m0^2) with m0^2 L = {m0}; " +
                $"m0^2/M^2 = {m0 / m2}; M^2/K = {m2 / k}; m0^2/K = {m0 / k}. M^2 = 2K - gamma_eff/(2 cw), m0^2 = gamma/(6 c2), massless factor coefficient gamma_eff - 4 cw K = -2 cw M^2 = {z0}/L: {forms}. Plus frame, signed L.");
            Results["spectrumAtLamOneHalf"] = new Dictionary<string, object>
            {
                ["frame"] = "plus frame (base positive definite or (-,+,+,+)), signed L; the repo's convention (+,-,-,-), L > 0 is this with L -> -L",
                ["KTimesL"] = k.ToString(), ["RTimesL"] = ((Q)12 * k).ToString(), ["gammaEffTimesL"] = ge.ToString(), ["spinTwoSquareTimesL"] = m2.ToString(), ["scalarSquareTimesL"] = m0.ToString(),
                ["scalarSquareOverSpinTwoSquare"] = (m0 / m2).ToString(), ["spinTwoSquareOverK"] = (m2 / k).ToString(), ["scalarSquareOverK"] = (m0 / k).ToString(),
            };
        }
        // weights
        var lamSamples = new Q[] { 0, F(1, 5), F(13, 50), F(4, 15), F(27, 100), F(2, 7), F(1, 3), F(1, 2), 1, 2, -1, 5, F(6, 25), F(251, 1000), F(279, 1000), F(561, 2000) };
        {
            bool pf = true, sc = true;
            Q[] boxes = { F(3, 7), -2, F(11, 5), 9 };
            foreach (var lam in lamSamples)
            {
                var s = AtLam(v1, lam);
                Q k = Val(s.K), m2 = Val(s.M2), m0 = Val(s.M0), al = Val(s.Al);
                Q wMassive = Q.One / (al * m2), wMassless = -Q.One / (al * m2);
                foreach (var bx in boxes)
                {
                    Q b = bx - (Q)2 * k;
                    if (b.IsZero || (b - m2).IsZero) continue;
                    if (Q.One / (al * b * (b - m2)) != wMassive / (b - m2) + wMassless / b) pf = false;
                }
                if (!(wMassive + wMassless).IsZero || wMassive.IsZero) pf = false;
                if ((m0 + (Q)4 * k) * (Q)6 * Val(s.C2) != Val(s.Geff)) sc = false;
            }
            Check("D2-spin-two-weights-are-opposite", pf && sc,
                $"[exact algebra at {lamSamples.Length} values of lam; the reading as weights is a hand step] 1/(alpha B (B - M^2)) = (1/(alpha M^2)) (1/(B - M^2) - 1/B), B = box - 2K: the two spin-two factors enter with coefficients +1/(alpha M^2) and -1/(alpha M^2), " +
                "exactly opposite whenever alpha != 0 and M^2 != 0. Scalar: the residue of 1/((B' + 4K)(6 c2 B' - gamma)) at B' = m0^2 is 1/gamma_eff [exact]; that the scalar therefore carries the sign of gamma_eff, and that the factor (box + 4K) is not a propagating mode, " +
                "are imported from the exploration and its verification as hand arguments, not re-derived here.");
        }
        {
            string plus = SignPattern(sHalf, 1), repo = SignPattern(sHalf, -1);
            Q m2Repo = -Val(sHalf.M2), m0Repo = -Val(sHalf.M0), kRepo = -Val(sHalf.K);
            bool ok = Val(sHalf.K).Sign > 0 && Val(sHalf.M2).Sign < 0 && Val(sHalf.M0).Sign < 0 && Val(sHalf.Z0).Sign > 0 && Val(sHalf.Geff).Sign > 0
                      && m2Repo == F(37, 4) && m0Repo == F(99, 34) && kRepo == F(-235, 264);
            Check("D3-sign-frames-squares-are-frame-dependent-opposite-weight-is-not", ok,
                $"[exact arithmetic + the map of A6; the sign convention for a weight is a hand choice] plus frame, L > 0 (positive definite base, total (13,1); or base (-,+,+,+), total (9,5)): {plus}. " +
                $"Repo convention (base (+,-,-,-), L > 0, total (7,7)) = plus frame with L < 0: {repo}; there M^2 = 37/(4|L|) and m0^2 = 99/(34|L|) are both positive and K L = -235/264. " +
                "In both frames exactly one of the three modes has the opposite weight: the massive spin-two mode. The earlier scout's \"both squares negative\" is a statement about the plus frame with L > 0 only.");
            Results["signFrames"] = new Dictionary<string, object> { ["plusFrameLPositive"] = plus, ["repoConvention"] = repo };
        }
        {
            // Euclidean reading on the sphere (plus frame, L > 0): form (X + 2K)(X + 4K - gamma_eff), X = (l(l+3) - 2) K
            Q k = Val(sHalf.K), ge = Val(sHalf.Geff);
            var vals = new List<string>();
            bool ok = true;
            for (int l = 2; l <= 8; l++)
            {
                Q x = (Q)(l * (l + 3) - 2) * k;
                Q form = (x + (Q)2 * k) * (x + (Q)4 * k - ge);
                vals.Add($"l={l}: {Q.SignName(form)}");
                if (l == 2 ? form.Sign >= 0 : form.Sign <= 0) ok = false;
            }
            Check("D4-positive-definite-reading-on-the-sphere", ok,
                "[arithmetic on a spectrum formula that is imported from the exploration, not re-derived here: transverse traceless levels -box = (l(l+3) - 2) K on the four-sphere] with L > 0 the form (X + 2K)(X + 4K - gamma_eff) is negative on the lowest level only: " +
                string.Join(", ", vals) + ". A positive form in the positive definite reading would not remove the opposite Lorentzian weights.");
        }

        // =========================================================================================== E. general lam
        RatF lamF = RatF.Lam;
        RatF fourF = (RatF)4 * lamF - 1, twF = (RatF)25 * lamF - 7;
        var pK = new PolyQ(18, -130, 235);
        var pM = new PolyQ(108, -850, 1675);
        var pG = new PolyQ(207, -1600, 3100);
        {
            RatF kC = Rf(5, 12) * (RatF)pK / (fourF * twF);
            RatF mC = Rf(-1, 2) * (RatF)pM / (fourF * twF);
            RatF m0C = Rf(-9, 17) * twF / fourF;
            RatF gC = Rf(1, 3) * (RatF)pG / (fourF * twF);
            bool ok = v1.K.Same(kC) && v1.M2.Same(mC) && v1.M0.Same(m0C) && v1.Geff.Same(gC) && v1.Z0.Same(-(RatF)2 * v1.Cw * v1.M2);
            RatF rMm = v1.M2 / v1.M0, rMk = v1.M2 / v1.K, r0k = v1.M0 / v1.K;
            bool ratios = rMm.Same(Rf(17, 18) * (RatF)pM / (twF * twF)) && rMk.Same(Rf(-6, 5) * (RatF)pM / (RatF)pK) && r0k.Same(Rf(-108, 85) * twF * twF / (RatF)pK);
            Check("E1-closed-forms-in-lam", ok && ratios,
                "[exact, rational functions] K L = 5(235 lam^2 - 130 lam + 18)/(12 (4 lam - 1)(25 lam - 7)); M^2 L = -(1675 lam^2 - 850 lam + 108)/(2 (4 lam - 1)(25 lam - 7)); m0^2 L = -9(25 lam - 7)/(17 (4 lam - 1)); " +
                "gamma_eff L = (3100 lam^2 - 1600 lam + 207)/(3 (4 lam - 1)(25 lam - 7)); M^2/m0^2 = 17(1675 lam^2 - 850 lam + 108)/(18 (25 lam - 7)^2); M^2/K = -6(1675 lam^2 - 850 lam + 108)/(5(235 lam^2 - 130 lam + 18)); m0^2/K = -108(25 lam - 7)^2/(85(235 lam^2 - 130 lam + 18))");
            Results["closedFormsInLam"] = new Dictionary<string, object>
            {
                ["gammaTimesL"] = v1.Ga.ToString(), ["deltaTimesLSquared"] = v1.De.ToString(), ["KTimesL"] = v1.K.ToString(), ["spinTwoSquareTimesL"] = v1.M2.ToString(),
                ["scalarSquareTimesL"] = v1.M0.ToString(), ["gammaEffTimesL"] = v1.Geff.ToString(),
            };
        }
        {
            Q dK = pK.Discriminant(), dM = pM.Discriminant(), dG = pG.Discriminant();
            bool disc = dK == (Q)(-20) && dM == (Q)(-1100) && dG == (Q)(-6800) && pK.Lead.Sign > 0 && pM.Lead.Sign > 0 && pG.Lead.Sign > 0;
            // the reduced numerators of the computed functions are these quadratics up to a constant
            bool nums = v1.K.N.Degree == 2 && v1.K.N.Discriminant().Sign < 0 && v1.M2.N.Degree == 2 && v1.M2.N.Discriminant().Sign < 0 && v1.Geff.N.Degree == 2 && v1.Geff.N.Discriminant().Sign < 0
                        && v1.Z0.N.Degree == 2 && v1.Z0.N.Discriminant().Sign < 0;
            // products: K M^2 < 0, M^2 m0^2 > 0, K gamma_eff > 0 wherever defined
            RatF den2 = fourF * fourF * twF * twF;
            bool prod = (v1.K * v1.M2).Same(Rf(-5, 24) * (RatF)pK * (RatF)pM / den2) && (v1.M2 * v1.M0).Same(Rf(9, 34) * (RatF)pM / (fourF * fourF))
                        && (v1.K * v1.Geff).Same(Rf(5, 36) * (RatF)pK * (RatF)pG / den2);
            Check("E2-discriminants-no-real-lam-makes-the-numerators-vanish", disc && nums && prod,
                $"[exact] discriminants of 235 lam^2 - 130 lam + 18, 1675 lam^2 - 850 lam + 108, 3100 lam^2 - 1600 lam + 207: {dK}, {dM}, {dG}, all negative with positive leading coefficients: K, M^2, gamma_eff and gamma_eff - 4 cw K vanish for no real lam. " +
                "K M^2 = -(5/24) N_K N_M/((4 lam - 1)(25 lam - 7))^2 < 0, M^2 m0^2 = (9/34) N_M/(4 lam - 1)^2 > 0, K gamma_eff = (5/36) N_K N_G/((4 lam - 1)(25 lam - 7))^2 > 0: for every real lam other than 1/4 and 7/25, sign(M^2) = sign(m0^2) = -sign(K) and the pattern of weights is (s, s | -s).");
        }
        {
            // the two quadratic forms in (a, b): gamma = -(3a + 9b), delta = 5a^2 + 9b^2 (coefficients of a^2, ab, b^2)
            Q[] ga2 = { 9, 54, 81 }, de = { 5, 0, 9 };
            Q[] q1 = new Q[3], q2 = new Q[3];
            for (int i = 0; i < 3; i++) { q1[i] = ga2[i] - (Q)11 * de[i]; q2[i] = ga2[i] - F(34, 3) * de[i]; }
            Q d1 = q1[1] * q1[1] - (Q)4 * q1[0] * q1[2], d2 = q2[1] * q2[1] - (Q)4 * q2[0] * q2[2];
            bool ok = q1[0] == (Q)(-46) && q1[1] == (Q)54 && q1[2] == (Q)(-18) && d1 == (Q)(-396) && q2[0] == F(-143, 3) && q2[2] == (Q)(-21) && d2 == (Q)(-1088);
            // these are the numerators: M^2 gamma = -(gamma^2 - 11 delta), gamma_eff gamma = gamma^2 - (34/3) delta  (cw = 1/2, c2 = 17/6)
            bool link = (v1.M2 * v1.Ga).Same(-(v1.Ga * v1.Ga - (RatF)11 * v1.De)) && (v1.Geff * v1.Ga).Same(v1.Ga * v1.Ga - Rf(34, 3) * v1.De);
            bool notBothZero = ((RatF)5 * legs.A - (RatF)3 * legs.B).Same(15);
            Check("E3-sign-theorem-two-negative-definite-forms", ok && link && notBothZero,
                $"[exact] gamma^2 - 11 delta = -46 a^2 + 54 ab - 18 b^2 (discriminant {d1}) and gamma^2 - (34/3) delta = -(143/3) a^2 + 54 ab - 21 b^2 (discriminant {d2}) are negative definite in (a, b); 5a - 3b = 15 identically, so (a, b) != (0, 0); " +
                "M^2 gamma = -(gamma^2 - 11 delta) > 0 and gamma_eff gamma = gamma^2 - (34/3) delta < 0. Hence sign(M^2) = sign(m0^2) = sign(gamma) = -sign(K) and sign(gamma_eff) = sign(K) for every value of (a, b), not only for those reached by a real lam.");
        }
        {
            Q l725 = F(7, 25);
            var s = AtLam(v1, l725);
            bool ok = !s.HasCriticalPoint && Val(s.Ga).IsZero && Val(s.De) == F(75, 2) && !v1.K.DefinedAt(l725) && !legs.W.DefinedAt(F(1, 4));
            Check("E4-no-critical-point-at-lam-seven-twenty-fifths", ok,
                $"[exact] at lam = 7/25 the coefficient of R vanishes while the constant term is {Val(s.De)}/L^2 != 0: there is no constant-curvature critical point. lam = 1/4 is excluded (the fibre metric is degenerate, W has a pole).");
        }
        {
            // table of sampled lam: K L, gamma_eff L, M^2 L, m0^2 L as printed by the exploration (s3_table.log)
            var table = new (Q lam, Q k, Q ge, Q m2, Q m0)[]
            {
                (0, F(15, 14), F(69, 7), F(-54, 7), F(-63, 17)),
                (F(1, 5), F(35, 24), F(55, 6), F(-25, 4), F(-90, 17)),
                (F(13, 50), F(-43, 24), F(-28, 3), F(23, 4), F(225, 34)),
                (F(4, 15), F(-5, 6), F(-35, 3), 10, F(45, 17)),
                (F(27, 100), F(-21, 32), F(-33, 2), F(243, 16), F(225, 136)),
                (F(2, 7), F(5, 6), F(143, 3), -46, F(-9, 17)),
                (F(1, 3), F(35, 48), F(163, 12), F(-97, 8), F(-36, 17)),
                (F(1, 2), F(235, 264), F(364, 33), F(-37, 4), F(-99, 34)),
                (1, F(205, 216), F(569, 54), F(-311, 36), F(-54, 17)),
                (2, F(1745, 1806), F(9407, 903), F(-2554, 301), F(-387, 119)),
            };
            int ok = 0;
            var lines = new List<object>();
            foreach (var row in table)
            {
                var s = AtLam(v1, row.lam);
                if (Val(s.K) == row.k && Val(s.Geff) == row.ge && Val(s.M2) == row.m2 && Val(s.M0) == row.m0) ok++;
                lines.Add(new Dictionary<string, object> { ["lam"] = row.lam.ToString(), ["values"] = SpecLine(s), ["plusFrameLPositive"] = SignPattern(s, 1), ["repoConvention"] = SignPattern(s, -1) });
            }
            int pattern = 0;
            foreach (var lam in lamSamples)
            {
                var s = AtLam(v1, lam);
                int sk = Val(s.K).Sign;
                if (Val(s.M2).Sign == -sk && Val(s.M0).Sign == -sk && Val(s.Z0).Sign == sk && Val(s.Geff).Sign == sk && Val(s.Cw) == F(1, 2) && Val(s.C2) == F(17, 6)) pattern++;
            }
            bool swap = Val(AtLam(v1, F(13, 50)).K).Sign < 0 && Val(AtLam(v1, F(1, 5)).K).Sign > 0 && Val(AtLam(v1, F(2, 7)).K).Sign > 0;
            Results["tableOfSampledLam"] = lines;
            Check("E5-table-of-sampled-lam-agrees-with-the-exploration", ok == table.Length && pattern == lamSamples.Length && swap,
                $"[exact] K L, gamma_eff L, M^2 L, m0^2 L at lam = 0, 1/5, 13/50, 4/15, 27/100, 2/7, 1/3, 1/2, 1, 2 equal the exploration's printed values: {ok}/{table.Length}; at {lamSamples.Length} sampled lam (including 6/25, 251/1000, 279/1000, 561/2000 next to the two excluded values) " +
                $"sign(M^2) = sign(m0^2) = -sign(K), sign(gamma_eff) = sign(massless coefficient) = sign(K), cw = 1/2, c2 = 17/6: {pattern}/{lamSamples.Length}; for 1/4 < lam < 7/25 the two signs of L exchange roles ({swap}).");
        }

        // =========================================================================================== F. rigidity table
        {
            var a = AtLam(NormLagrangian(legs, -1, 1), half1);
            var b = AtLam(NormLagrangian(legs, 1, -1), half1);
            var c = AtLam(NormLagrangian(legs, -1, -1), half1);
            bool ok = Val(a.K) == F(93, 104) && Val(a.M2) == F(-483, 52) && Val(a.M0) == F(-39, 14)
                      && Val(b.K) == F(-5, 48) && Val(b.M2) == F(-179, 8) && Val(b.M0) == F(-9, 5)
                      && Val(c.K) == F(39, 152) && Val(c.M2) == F(-1113, 76) && Val(c.M0) == F(-57, 26);
            bool opp = new[] { a, b, c }.All(s => !Val(s.M2).IsZero && Val(s.Cw) == F(1, 2));
            Check("F1-leg-weighted-variants", ok && opp,
                $"[exact arithmetic, lam = 1/2; these norms are not covariant on a Lorentzian base and are listed for completeness] trace leg entered with a minus sign: {SpecLine(a)}; nine legs with a minus sign: {SpecLine(b)}; all vertical legs with a minus sign: {SpecLine(c)}. " +
                "cw = 1/2 and M^2 != 0 in each: the two spin-two factors keep opposite weights.");
            Results["legWeightedVariants"] = new Dictionary<string, object> { ["traceLegMinus"] = SpecLine(a), ["nineLegsMinus"] = SpecLine(b), ["allVerticalMinus"] = SpecLine(c) };
        }
        {
            var d = AtLam(NormLagrangian(legs, 0, 0), half1);
            bool ok = Val(d.K) == F(7, 4) && Val(d.M2).IsZero && Val(d.M0) == F(-21, 4) && Val(d.M0) == -(Q)3 * Val(d.K) && Val(d.Z0).IsZero
                      && Val(d.Al) == Q.One && Val(d.Be).IsZero && Val(d.Ga) == F(-21, 2) && Val(d.De) == F(441, 4);
            Check("F2-horizontal-legs-only-is-a-perfect-square", ok,
                $"[exact arithmetic, lam = 1/2] |G_H|^2 = Ric^2 - (21/(2L)) R + 441/(4 L^2): {SpecLine(d)}; M^2 = 0 exactly (a double spin-two factor (box - 2K)^2, zero coefficient of the massless factor), m0^2 = -3K. Degenerate, not one-signed.");
        }
        {
            var s3 = new Spec(0, 0, 1, legs.C);
            RatF kC = Rf(5, 12) * ((RatF)18 * lamF - 5) / fourF;
            bool ok = s3.K.Same(kC) && s3.K.At(half1) == F(5, 3) && !s3.HasSpinTwoPair && !s3.HasScalar && legs.C.At(half1) == (Q)(-10);
            Check("F3-scalar-curvature-of-the-total-space-alone", ok,
                "[exact arithmetic] pull-back of R_Y alone: R_4 + C/L, a second-order Lagrangian with the massless mode only; K L = -C/6 = 5(18 lam - 5)/(12 (4 lam - 1)), = 5/3 (R L = 20) at lam = 1/2; no further number");
        }
        {
            Q a = legs.A.At(half1), b = legs.B.At(half1);
            bool ident = ((RatF)5 * legs.A - (RatF)3 * legs.B).Same(15);
            bool ok = (Q)4 * a == (Q)21 && (Q)2 * a == F(21, 2) && (Q)2 * b == F(15, 2) && a / (Q)3 == F(7, 4) && ident;
            Check("F4-equation-variant-has-incompatible-legs", ok,
                "[exact arithmetic] the leading-order equation G_Y = 0 pulled back instead of an action: horizontal legs G_4 + (a/L) g = 0 give R L = 4a (= 21, K L = 7/4 at lam = 1/2; second order, massless mode only); the trace leg wants R L = 2a (= 21/2), the nine legs R L = 2b (= 15/2). " +
                $"4a = 2a = 2b would need a = b = 0, excluded by 5a - 3b = 15 for every lam ({ident}): no section of constant scalar curvature solves all legs.");
        }

        // =========================================================================================== G. negative controls
        {
            var d0 = Rep($"mut{Mutation.DoubledConnection}0"); var d1 = Rep($"mut{Mutation.DoubledConnection}1");
            Check("G1-control-doubled-connection-fails", !d0.AllBlocks && !d1.AllBlocks,
                $"[exact] with twice the section's Christoffel symbols in Dg the block statements of A1 fail on both jets tried (horizontal {d0.Horizontal}/{d1.Horizontal}, mixed {d0.Mixed}/{d1.Mixed}, vertical {d0.Vertical}/{d1.Vertical}, scalar {d0.Scalar}/{d1.Scalar}, frame {d0.FrameBlockDiagonal}/{d1.FrameBlockDiagonal})");
            var f0 = Rep($"mut{Mutation.FrozenConnection}0"); var f1 = Rep($"mut{Mutation.FrozenConnection}1");
            Check("G2-control-connection-frozen-at-the-point-fails", !f0.AllBlocks && !f1.AllBlocks && f0.FrameBlockDiagonal && f1.FrameBlockDiagonal,
                $"[exact] with the Christoffel symbols frozen at their point value (the metric of Y at the point unchanged, only its derivatives changed) the block statements fail on both jets (horizontal {f0.Horizontal}/{f1.Horizontal}, mixed {f0.Mixed}/{f1.Mixed}, vertical {f0.Vertical}/{f1.Vertical}, scalar {f0.Scalar}/{f1.Scalar}); the frame check still holds, as it must");
            var t0 = Rep($"mut{Mutation.WrongTraceTerm}0"); var t1 = Rep($"mut{Mutation.WrongTraceTerm}1");
            Check("G3-control-wrong-trace-term-fails", !t0.AllBlocks && !t1.AllBlocks && !t0.NormGeneral && !t1.NormGeneral,
                $"[exact] with lam + 1/10 in the metric and lam in the expected blocks the statements fail on both jets (horizontal {t0.Horizontal}/{t1.Horizontal}, vertical {t0.Vertical}/{t1.Vertical}, trace-leg norm {t0.TraceLegNorm}/{t1.TraceLegNorm}, scalar {t0.Scalar}/{t1.Scalar}) and the norm formula fails");
        }
        Check("G4-control-wrong-operator-coefficients-fail", ctlN == 15 && ctlWeyl >= 1 && ctlShift >= 1 && ctlC2 >= 1 && ctlConf >= 1,
            $"[exact, the 15 monomials of the first sign case] the alpha part of the tensor identity fails with cw = alpha instead of alpha/2 on {ctlWeyl}/15 monomials, with (box - 3K) instead of (box - 4K) on {ctlShift}/15, with c2 = beta + alpha/4 on {ctlC2}/15; " +
            $"the alpha part of the conformal identity fails with c2 = beta + alpha/4 on {ctlConf}/15. One failing monomial refutes a wrong identity; the others are annihilated at the point by the difference of the two operators (for the wrong shift and the wrong c2 that difference is a multiple of K (box - 2K) h, which sees only 1, t, t^2, w^2).");
        {
            var w1 = new Spec(1, Rf(5, 2), Rf(-100, 2), Rf(2115, 8));
            var w2 = new Spec(1, Rf(5, 2), Rf(-99, 2), Rf(2116, 8));
            var w3 = new Spec(1, Rf(3, 1), Rf(-99, 2), Rf(2115, 8));
            bool ok = Val(w1.K) != F(235, 264) && Val(w1.M2) != F(-37, 4) && Val(w1.M0) != F(-99, 34)
                      && Val(w2.K) != F(235, 264) && Val(w2.M2) != F(-37, 4)
                      && Val(w3.M2) != F(-37, 4) && Val(w3.M0) != F(-99, 34);
            Check("G5-control-wrong-lagrangian-coefficient-changes-the-numbers", ok,
                $"[exact] with 100 for 99: {SpecLine(w1)}; with 2116 for 2115: {SpecLine(w2)}; with 3 for 5/2: {SpecLine(w3)}: none reproduces 235/264, -37/4, -99/34");
        }

        // =========================================================================================== verdict and output
        int passed = Checks.Count(c => c.passed), total = Checks.Count;
        string status = passed == total ? StatusPass : StatusFail;
        string verdict =
            "A model of OURS (docs/OWN_COMPLETION_LINE.md), not anyone else's theory: the norm of the Einstein tensor of the total space of metrics over a four-dimensional base, restricted to a section whose own Levi-Civita connection defines the horizontal distribution, read as a Lagrangian for the section. " +
            "(1) On the section the Ricci tensor of the total space is Ric_4 + W g/(4L) (horizontal), 0 (mixed), W/(4L) and -5/(4L) (vertical): exact at every sampled jet, signature, lam and sign of L. " +
            "(2) The restricted density at lam = 1/2 is Ric^2 + (5/2) R^2 - (99/(2L)) R + 2115/(8 L^2) = (1/2) Weyl^2 + (17/6) R^2 - ... up to the Euler density; the two quadratic coefficients do not depend on lam, L or signature. " +
            "(3) Constant-curvature critical point K L = 235/264; M^2 L = -37/4, m0^2 L = -99/34, ratio 198/629 in the plus frame; in the repo's convention (base (+,-,-,-), L > 0) both squares are positive and K is negative: the sign of the squares is frame dependent. " +
            "(4) In every frame, for every lam and in every variant that contains the Ric^2 term, the massive spin-two mode enters with the weight opposite to the massless one. " +
            "VERDICT: NO-GO. The numbers are rigid at leading order in 1/kappa, but the model fails its own go criterion (one sign of weight on everything that propagates). " +
            "Assumptions of ours on which every number rests: restricting the density to the section, varying the metric at all, leading order in 1/kappa, the off-section rule of phase652, and the overall factor (1 - r^2) as a hand step. " +
            "Nothing here is compared with any measurement; no physical claim is made. promotedPhysicalMassClaimCount = 0.";
        var proc = Process.GetCurrentProcess();
        double peakGiB = proc.PeakWorkingSet64 / (1024.0 * 1024.0 * 1024.0);
        Results["runSeconds"] = Math.Round(Clock.Elapsed.TotalSeconds, 1);
        Results["peakWorkingSetGiB"] = Math.Round(peakGiB, 2);
        Results["labels"] = new Dictionary<string, object>
        {
            ["exact"] = "A1-A7, B1-B2, C0-C5, D1, E1-E5, F1-F4, G1-G5 (sampled where the detail says so)",
            ["imported"] = "the reading of the two spin-two coefficients and of the scalar residue as weights (D2), the sign convention of a weight (D3), the sphere spectrum formula (D4)",
            ["hand"] = "the overall factor (1 - r^2)/(2 kappa); restriction of the density to the section; the scaling with L; criticality in directions other than the conformal and the tensor one",
        };
        Directory.CreateDirectory(Path.Combine(studyDir, "output"));
        WriteJson(Path.Combine(studyDir, "output", "section_induced_fourth_order_metric_model_audit.json"), status, verdict, passed, total, full: true);
        WriteJson(Path.Combine(studyDir, "output", "section_induced_fourth_order_metric_model_audit_summary.json"), status, verdict, passed, total, full: false);
        Console.WriteLine($"run time {Clock.Elapsed.TotalSeconds:F1} s, peak working set {peakGiB:F2} GiB");
        Console.WriteLine($"terminalStatus: {status}");
        Console.WriteLine($"checks: {passed}/{total}");
        return passed == total ? 0 : 1;
    }

    static Q[,] Scaled(Q[,] c, Q k)
    {
        var r = new Q[c.GetLength(0), c.GetLength(1)];
        for (int i = 0; i < c.GetLength(0); i++) for (int j = 0; j < c.GetLength(1); j++) r[i, j] = c[i, j] * k;
        return r;
    }

    static string FindStudyDir()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "Phase684SectionInducedFourthOrderMetricModelAudit.csproj"))) d = d.Parent;
        if (d == null) throw new InvalidOperationException("study directory not found");
        return d.FullName;
    }

    static void WriteJson(string path, string status, string verdict, int passed, int total, bool full)
    {
        using var fs = File.Create(path);
        using var w = new Utf8JsonWriter(fs, new JsonWriterOptions { Indented = true });
        w.WriteStartObject();
        w.WriteString("phaseId", PhaseId);
        w.WriteString("terminalStatus", status);
        w.WriteNumber("checksPassed", passed);
        w.WriteNumber("checksTotal", total);
        w.WriteNumber("promotedPhysicalMassClaimCount", 0);
        w.WriteString("verdict", verdict);
        w.WriteString("scope", "properties of a model of ours that failed its own go criterion; pure mathematics of the stated setting; reads no input file");
        w.WritePropertyName("checks");
        w.WriteStartArray();
        foreach (var (id, ok, detail) in Checks)
        {
            w.WriteStartObject();
            w.WriteString("id", id);
            w.WriteBoolean("passed", ok);
            w.WriteString("detail", full || detail.Length <= 400 ? detail : detail[..400] + " ...");
            w.WriteEndObject();
        }
        w.WriteEndArray();
        if (full)
        {
            w.WritePropertyName("results");
            JsonSerializer.Serialize(w, Results);
        }
        w.WriteEndObject();
    }
}
