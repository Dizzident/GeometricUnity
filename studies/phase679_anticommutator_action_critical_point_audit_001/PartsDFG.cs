using System.Numerics;
using P665;
using P666;
using P671;

namespace P679;

public static partial class Parts
{
    static bool BlocksAre(Pt p, params (int neg, int pos, int non, int kp, int km)[] e)
        => p.Blocks.Length == 4 && Enumerable.Range(0, 4).All(i => p.Blocks[i].Neg == e[i].neg && p.Blocks[i].Pos == e[i].pos && p.Blocks[i].NonReal == e[i].non && p.Blocks[i].KreinPos == e[i].kp && p.Blocks[i].KreinNeg == e[i].km);
    static bool PencilSound(Pt p) => p.BlockDiag && p.HSymShift && p.Blocks.Length == 4 && p.Blocks.Select(b => b.Size).SequenceEqual(new[] { 45, 49, 59, 63 }) && p.Blocks.All(b => b.Even && b.Zero == 0 && b.MaxMult == 1 && b.InK.Zero == 0 && b.InZ.Zero == 0 && b.Exponents == b.RankA)
        && p.Blocks.Sum(b => b.Exponents) == 120 && p.Blocks.Select(b => b.RankA).SequenceEqual(new[] { 26, 28, 30, 36 });
    static string PencilText(Pt p) => $"{p.Label} (kappa = {p.Kappa}, |T| ~ {p.Pc?.NormT:F5}, certified radius {(p.Pc == null ? "-" : Sci(p.Pc.RhoS))}): " + string.Join(" | ", p.Blocks.Select(BlockLine))
        + $". TOTAL: {p.Blocks.Sum(b => b.Exponents)} exponents; z = sig~^2: {p.Blocks.Sum(b => b.Neg)} negative, {p.Blocks.Sum(b => b.Pos)} positive, {p.Blocks.Sum(b => b.NonReal)} non-real; index ({p.Blocks.Sum(b => b.KreinPos)},{p.Blocks.Sum(b => b.KreinNeg)}); mixed in every block: {p.Blocks.All(b => b.Mixed)}";

    public static void PartCD(Report rep, Ctx x, Member[] mem, Zeros z, Dictionary<string, Pt> pts)
    {
        var acts = new[] { pts["X100"], pts["X20"], pts["X8"], pts["M100"] };
        // ---- C6 on-shell action density
        {
            bool ok = acts.Take(3).All(p => p.Pc != null && p.ActionBound < new Q(1, BigInteger.Pow(10, 12)));
            string Enc(Pt p) => $"{p.Label}: I = {Dec(p.ActionCentre, 12)} +- {Sci(p.ActionBound)} (kappa I = {Dec(p.ActionCentre * p.Kappa, 6)}; leading term 2115/(16 kappa) = {Dec(Q.F(2115, 16) / p.Kappa, 6)})";
            rep.Check("C6-on-shell-action-density-certified-enclosures", ok,
                "r = 0, action density at certified critical points: exact value at the dyadic centre and an exact bound of its change over the certified ball (mean-value bound with the exact gradient table): " + string.Join("; ", acts.Select(Enc)) + ". The exploration's floating-point values: 1.226199552, 3.432390371, 5.101845746 at kappa = 100, 20, 8. Pure numbers of the stated setting");
            rep.Table("onShellAction", acts.Select(p => new Dictionary<string, object> { ["point"] = p.Label, ["kappa"] = p.Kappa.ToString(), ["value"] = Dec(p.ActionCentre, 12), ["bound"] = Sci(p.ActionBound) }).ToList(), true);
        }
        // ---- C7 stabiliser, and the critical points do not solve the printed equation
        {
            bool ok = acts.All(p => p.Pc != null && p.StabOk && p.NotSolutionOfOther && p.ResidualOk) && pts["X100"].InBox;
            rep.Check("C7-stabiliser-exactly-so-1-3-and-critical-points-do-not-solve-the-printed-equation", ok,
                "r = 0, certified points X(100) (the box zero: its certified ball lies inside the box of C1: " + pts["X100"].InBox + "), X(20), X(8) (on chain X), M(100) (the exploration's zero no. 0 at kappa = 100, non-perturbative): " + string.Join(" || ", acts.Select(p => $"{p.Label}: {p.Detail}; printed equation at the true critical point: one component of Upsilon is certified non-zero ({p.NotSolutionOfOther}: |Upsilon_k| = {Sci(p.MaxOther)} at the centre, change over the ball at most {Sci(p.OtherBound)})")) + ". The stabiliser is exactly so(1,3), dimension 6 (the exploration had this from a floating-point singular value decomposition); T_AC is not a solution of the printed equation");
        }
        // ---- D1 no zero mode, gauge-type directions
        {
            bool ok = acts.All(p => p.HInvertible && p.HSymShift && p.GaugeOk);
            rep.Check("D1-hessian-invertible-at-the-true-critical-points-no-zero-mode", ok,
                "weight-zero invariant sector (216), H = dG(T): certified invertible at the TRUE critical point (exact minor certificate over the certified ball) at " + string.Join(", ", acts.Select(p => $"{p.Label}: {p.HInvertible}")) + "; exactly at each centre P H - (P H)^t = -P A_I: " + string.Join(", ", acts.Select(p => p.HSymShift)) + ". Gauge-type directions [B + T, eps] and [T, eps], eps in the 32 Lorentz-invariant Clifford constants: spans of exact rank " + string.Join(", ", acts.Select(p => $"{p.Gauge1} and {p.Gauge2}")) + " at the centres (at most 31 always: eps = 1 gives zero); since H is invertible at the true point, NO non-zero direction lies in its kernel, in particular none of these (the exploration had a floating-point singular value for this). The kappa term removes the inhomogeneous shift");
        }
        // ---- D2..D4 dilation pencil
        var e100 = new[] { (13, 0, 0, 8, 18), (14, 0, 0, 22, 6), (15, 0, 0, 6, 24), (18, 0, 0, 28, 8) };
        {
            var p = pts["X100"]; bool ok = PencilSound(p) && BlocksAre(p, e100) && p.Blocks.All(b => b.Mixed);
            rep.Check("D2-dilation-pencil-at-the-perturbative-point-kappa-100-all-oscillatory-index-mixed", ok,
                "pencil L(sig~) = sig~ P A_I + K0, K0 = P (H + A_I/2), on the four blocks closed under it (H is block diagonal in (k/p, P) for every T in the stable subspace: exact pattern); exact at the dyadic centre: determinant polynomial by multi-modular determinants with a row-sum bound and interpolation, even in sig~, Sturm counts of q(z); exact inertias; K0 non-degenerate on ker A_I (index one: as many exponents as the rank of A_I). " + PencilText(p) + ". Expected from the exploration: 60 / 0 / 0 and (8,18), (22,6), (6,24), (28,8), total (64,56)");
        }
        {
            var p20 = pts["X20"]; var p8 = pts["X8"];
            bool ok = PencilSound(p20) && PencilSound(p8) && p20.Blocks.Sum(b => b.Neg) == 58 && p20.Blocks.Sum(b => b.NonReal) == 2 && p20.Blocks.Sum(b => b.Pos) == 0 && p8.Blocks.Sum(b => b.Neg) == 50 && p8.Blocks.Sum(b => b.NonReal) == 10 && p8.Blocks.Sum(b => b.Pos) == 0
                && new[] { p20, p8 }.All(p => p.Blocks.Sum(b => b.KreinPos) == 64 && p.Blocks.Sum(b => b.KreinNeg) == 56 && p.Blocks.All(b => b.Mixed));
            rep.Check("D3-dilation-pencil-at-kappa-20-and-8-non-real-exponents-appear-index-mixed", ok, PencilText(p20) + " || " + PencilText(p8) + ". Expected from the exploration: 58 / 0 / 2 and 50 / 0 / 10, index (64,56) at both");
        }
        {
            var p = pts["M100"]; bool ok = PencilSound(p) && p.Blocks.Sum(b => b.Neg) == 17 && p.Blocks.Sum(b => b.Pos) == 13 && p.Blocks.Sum(b => b.NonReal) == 30 && p.Blocks.Sum(b => b.KreinPos) == 61 && p.Blocks.Sum(b => b.KreinNeg) == 59 && p.Blocks.All(b => b.Mixed);
            rep.Check("D4-dilation-pencil-at-a-non-perturbative-point-kappa-100", ok, PencilText(p) + ". Expected from the exploration: 17 / 13 / 30, index (61,59)");
        }
        {
            var more = new[] { (pts["M20"], 10, 12, 38, 58, 62), (pts["M1"], 11, 13, 36, 57, 63), (pts["M0"], 6, 18, 36, 58, 62) };
            bool ok = more.All(t => t.Item1.Pc != null && t.Item1.HInvertible && t.Item1.StabOk && PencilSound(t.Item1) && t.Item1.Blocks.Sum(b => b.Neg) == t.Item2 && t.Item1.Blocks.Sum(b => b.Pos) == t.Item3 && t.Item1.Blocks.Sum(b => b.NonReal) == t.Item4
                && t.Item1.Blocks.Sum(b => b.KreinPos) == t.Item5 && t.Item1.Blocks.Sum(b => b.KreinNeg) == t.Item6 && t.Item1.Blocks.All(b => b.Mixed && b.CertK && b.CertZ));
            rep.Check("D6-further-non-perturbative-points-kappa-20-1-0", ok,
                "the exploration's zero no. 0 at kappa = 20, 1 and 0 (certified here; H invertible at the true point: " + string.Join(", ", more.Select(t => t.Item1.HInvertible)) + "; stabiliser exactly 6: " + string.Join(", ", more.Select(t => t.Item1.StabOk)) + "): " + string.Join(" || ", more.Select(t => PencilText(t.Item1))) + ". Expected from the exploration: 10/12/38 with (58,62); 11/13/36 with (57,63); 6/18/36 with (58,62). Index mixed in every block and certified at the true points: " + more.All(t => t.Item1.Blocks.All(b => b.Mixed && b.CertK && b.CertZ)) + ". At kappa = 0 the Hessian is still invertible on the invariants at this critical point (unlike the printed equation, whose linearisation at kappa = 0 has corank 5, phase671)");
            rep.Table("dilationPencilFurtherPoints", more.Select(t => PtRow(t.Item1)).ToList(), true);
        }
        // ---- D5 the perturbation argument
        {
            bool inert = acts.All(p => p.Blocks.Length == 4 && p.Blocks.All(b => b.CertK && b.CertZ));
            bool rootsX100 = pts["X100"].Blocks.Length == 4 && pts["X100"].Blocks.All(b => b.RootsCertifiedAtTruePoint);
            string Lower(Pt p) => $"{p.Label}: at least {p.Blocks.Sum(b => b.CertNegLower)} negative and {p.Blocks.Sum(b => b.CertPosLower)} positive simple real z at the true point (centre: {p.Blocks.Sum(b => b.Neg)} / {p.Blocks.Sum(b => b.Pos)} / {p.Blocks.Sum(b => b.NonReal)} non-real)";
            bool lowers = acts.All(p => p.Blocks.Length == 4 && p.Blocks.Sum(b => b.CertNegLower) == p.Blocks.Sum(b => b.Neg) && p.Blocks.Sum(b => b.CertPosLower) == p.Blocks.Sum(b => b.Pos));
            rep.Check("D5-perturbation-argument-from-the-dyadic-centres-to-the-true-critical-points", inert && rootsX100 && lowers,
                "SUPPLIED HERE (the exploration had none). Over the certified ball |K0(T) - K0(centre)| <= EK entrywise (exact bound from the tables and the certified radius). (i) Inertias: K0 on each block and its compression to ker A_I (A_I does not depend on T) are certified invertible along the whole segment from the centre to the true point (minor certificates), so their inertias, hence the indices of the dynamical part, are those of the centre AT THE TRUE CRITICAL POINT: " + inert + " (all four points, all blocks). (ii) Roots: between consecutive real roots of q at the centre rational test values of sig~ are chosen (exact Sturm isolation); at each, L(sig~) is certified invertible along the segment (for z < 0 as a real symmetric matrix of twice the size), so det L keeps its sign and q at the true point changes sign as at the centre; deg q <= rank(A_I)/2 always. X(100): 60 certified sign changes for a polynomial of degree at most 60: at the TRUE critical point all 60 z are real, negative and simple: " + rootsX100 + ". Where non-real roots occur at the centre the statement at the true point is one-sided (stated before the run): " + string.Join("; ", acts.Skip(1).Select(Lower)) + "; the number of non-real z at the true point is at most the centre's number and is exact only at the centre");
            rep.Table("dilationPencil", acts.Select(PtRow).ToList(), true);
        }
    }

    // ================================================================ F: equation-first comparison
    public static void PartF(Report rep, Ctx x, Member[] mem, Zeros z, Dictionary<string, Pt> pts)
    {
        var XU = z.XU; Q lo = new Q(8224, 1024), hi = (Q)76; var cov = XU.Covers(lo, hi); var bw = z.BoxUW; var bf = z.BoxUFull;
        var inside = new List<string>(); bool allInside = true;
        foreach (double kd in new[] { 75.375, 75.75, 76.0 })
        {
            var pc = XU.PointOn(kd); bool ins = pc != null && bw.W.Length == 55 && Enumerable.Range(0, 55).All(k => !(Mx.Abs(pc.Centre(k, pc.K0)) + pc.RhoS * pc.Weight(k) > bw.W[k]));
            allInside &= ins; inside.Add($"{kd}: {ins}");
        }
        rep.Check("F1-control-printed-equation-box-603-over-8-and-certified-chain", bw.SelfMap && bw.Contraction && bf.SelfMap && bf.Contraction && cov.ok && XU.OneCurve && XU.RadiiOk && allInside,
            $"CONTROL against phase671 with the tables of this phase: printed equation, r = 0, its 55 coordinates: box at 603/8: self-map {bw.SelfMap}, contraction {bw.Contraction} (full 216: {bf.SelfMap}, {bf.Contraction}); chain of {XU.Iv.Count} interval certificates on [8224/1024 = 8.03125, 76] (exact cover {cov.ok}), one curve ({XU.Junctions} junctions: {XU.Direct} direct, {XU.Bridged} bridged, {XU.Failed} not shown), tied to the box ({string.Join(", ", inside)}). phase671: 125 intervals on the same range. The exploration continued its own chain down to 8.025159 (160 intervals); the part [8.025159, 8.03125) is NOT re-certified here (phase671 records a floating-point turning value 8.025159 there)");
        var eq = new[] { pts["EQ100"], pts["EQ20"] };
        bool ok = eq.All(p => p.Pc != null && p.HInvertible && !p.HSymShift && p.DefectCertified && p.NotSolutionOfOther) && pts["EQ100"].InBox;
        rep.Check("F2-linearised-printed-equation-invertible-and-not-symmetric-at-any-weight", ok,
            "Lambda = dUpsilon at the certified solutions EQ(100) (the box zero) and EQ(20) (on the chain): invertible at the TRUE solution: " + string.Join(", ", eq.Select(p => p.HInvertible)) + "; P Lambda(sig) = sig P A_I + P Lambda is symmetric for some weight sig only if X = P Lambda - (P Lambda)^t is a multiple of P A_I; exactly at the centres X + P A_I has " + string.Join(" and ", eq.Select(p => p.DefectEntries)) + " non-zero entries (the exploration: 8164 and 10140; the count depends on which tiny coordinates of the dyadic centre are exactly zero: with my centres rounded to 60 fractional bits, the exploration's precision, the counts are " + string.Join(" and ", eq.Select(p => p.DefectEntries60)) + ", non-zero coordinates of the centre " + string.Join(" and ", eq.Select(p => $"{p.NonZero60} instead of {p.NonZero100}")) + "), and at the TRUE solution an entry of X is certified non-zero where P A_I vanishes: " + string.Join(" | ", eq.Select(p => $"{p.Label}: {p.DefectNote}")) + ". So the linearised printed equation is not a symmetric operator for the pairing at any weight; the criteria fixed for symmetric pencils do not apply to it. The action's gradient does not vanish at these solutions (certified: " + string.Join(", ", eq.Select(p => p.NotSolutionOfOther)) + ")");
        rep.Table("equationFirstSideNotes", new[]
        {
            "FLOAT SIDE NOTE of the exploration, not re-derived, not a result of this phase: for the linearised printed equation it reports 120 dilation exponents, none on the unitary axis (at kappa = 100 real parts up to 1.1e-6 against 3e-13 for the same computation with the symmetric operator; at kappa = 20: 116 on one side, 4 on the other, real parts up to 2.5e-2), no reflection symmetry.",
            "FLOAT SIDE NOTE of the exploration: eigenvalues of H and of Lambda on the 216 (not symmetric operators): at kappa = 100, 54 real and 162 complex in both cases.",
            "INFERRED by the exploration, not computed: for the norm-square reading det(Lambda^dag Lambda) = det(Lambda)^2, every root doubled.",
        }, true);
    }

    // ================================================================ G: family dependence
    public static void PartG(Report rep, Ctx x, Member[] mem, Zeros z, Dictionary<string, Pt> pts)
    {
        int n = x.N; var deg = x.Deg; string[] kn = { "607/8", "679/8", "679/4" }; double[][] tie = { new[] { 75.875, 76.0, 76.375 }, new[] { 84.875, 85.0, 85.375 }, new[] { 169.75, 170.0, 170.25 } };
        double[] lows = { XLow0, XLowHalf, XLowTwo }; double[] highs = { 76.375, 85.375, 170.25 }; Q[] expectDiff = { Q.F(61, 4), Q.F(549, 64), Q.F(549, 4) };
        for (int mi = 1; mi < 3; mi++)
        {
            var m = mem[mi]; var X = z.X[mi]; var bw = z.BoxW[mi]; var bf = z.BoxFull[mi]; var cov = X.Covers(Fl.Exact(lows[mi]), Fl.Exact(highs[mi]));
            bool allInside = true; foreach (double kd in tie[mi]) { var pc = X.PointOn(kd); allInside &= pc != null && Enumerable.Range(0, 59).All(k => !(Mx.Abs(pc.Centre(k, pc.K0)) + pc.RhoS * pc.Weight(k) > bw.W[k])); }
            var aU = Series(m.U, 4); var aG = Series(m.G, 4); bool same3 = Enumerable.Range(1, 3).All(o => Enumerable.Range(0, n).All(k => aG[o][k] == aU[o][k]));
            var diff = Enumerable.Range(0, n).Where(k => aG[4][k] != aU[4][k]).ToArray(); bool d4 = diff.Length == 1 && deg[diff[0]] == 2 && aG[4][diff[0]] - aU[4][diff[0]] == expectDiff[mi];
            bool ok = bw.SelfMap && bw.Contraction && bf.SelfMap && bf.Contraction && cov.ok && X.OneCurve && X.RadiiOk && allInside && same3 && d4;
            rep.Check(mi == 1 ? "G1-member-r-one-half-box-chain-and-separation-at-order-four" : "G2-member-r-two-box-chain-and-separation-at-order-four", ok,
                $"r = {RName(m.R)}: box at kappa* = {kn[mi]}: self-map {bw.SelfMap}, contraction {bw.Contraction} on the 59 (full 216: {bf.SelfMap}, {bf.Contraction}); chain X: {X.Iv.Count} interval certificates cover [{lows[mi]}, {highs[mi]}] (exact: {cov.ok}), one curve ({X.Junctions} junctions: {X.Direct} direct, {X.Bridged} bridged, {X.Failed} not shown), tied to the box: {allInside}; series: a_1..a_3 of G and Upsilon coincide ({same3}), a_4 differs on one degree-two coordinate by {(diff.Length == 1 ? (aG[4][diff[0]] - aU[4][diff[0]]).ToString() : "?")} (expected {expectDiff[mi]}): {d4}. The exploration: " + (mi == 1 ? "205 intervals on [6.853098, 85.375]" : "41 intervals on [126.644945, 170.25]; a floating-point turning value near 126.642 (float side note, not certified, not re-derived)") + ". Nothing is certified here below the low end; existence at smaller kappa for this member is NOT established by this phase");
        }
        var e100 = new[] { (13, 0, 0, 8, 18), (14, 0, 0, 22, 6), (15, 0, 0, 6, 24), (18, 0, 0, 28, 8) }; var e2 = new[] { (0, 13, 0, 13, 13), (0, 14, 0, 14, 14), (0, 15, 0, 15, 15), (0, 18, 0, 18, 18) };
        {
            var p = pts["H100"]; bool ok = p.Pc != null && p.InBox && p.HInvertible && p.StabOk && PencilSound(p) && BlocksAre(p, e100) && p.Blocks.All(b => b.CertK && b.CertZ && b.RootsCertifiedAtTruePoint);
            rep.Check("G3-member-r-one-half-same-index-pattern-as-r-zero", ok, "r = 1/2, the box zero at kappa = 100 (inside the box: " + p.InBox + "; H invertible at the true point: " + p.HInvertible + "; stabiliser exactly 6: " + p.StabOk + "). " + PencilText(p) + ". Block by block the pattern of r = 0: (8,18), (22,6), (6,24), (28,8), total (64,56), all 60 z negative; inertias and all 60 roots certified at the TRUE critical point: " + p.Blocks.All(b => b.CertK && b.CertZ && b.RootsCertifiedAtTruePoint));
        }
        {
            var ps = new[] { pts["T400"], pts["T200"] };
            bool ok = ps.All(p => p.Pc != null && p.InBox && p.HInvertible && p.StabOk && PencilSound(p) && BlocksAre(p, e2) && p.Blocks.All(b => b.CertK && b.CertZ && b.RootsCertifiedAtTruePoint));
            rep.Check("G4-member-r-two-all-exponents-real-index-60-60", ok, "r = 2, the box zeros at kappa = 400 and 200 (the exploration's redefined representative values: 100 and 20 do not lie on the perturbative curve of this member). " + string.Join(" || ", ps.Select(PencilText)) + ". All 60 z positive (120 real exponents, no oscillatory one), index (13,13), (14,14), (15,15), (18,18), total (60,60); certified at the TRUE critical points (inertias and all 60 roots): " + ps.All(p => p.Blocks.All(b => b.CertK && b.CertZ && b.RootsCertifiedAtTruePoint)));
        }
        {
            var p = pts["H20"]; bool ok = p.Pc != null && p.HInvertible && p.StabOk && PencilSound(p) && p.Blocks.Sum(b => b.Neg) == 58 && p.Blocks.Sum(b => b.NonReal) == 2 && p.Blocks.Sum(b => b.Pos) == 0 && p.Blocks.Sum(b => b.KreinPos) == 64 && p.Blocks.Sum(b => b.KreinNeg) == 56 && p.Blocks.All(b => b.Mixed && b.CertK && b.CertZ);
            rep.Check("G5-member-r-one-half-at-kappa-20", ok, "r = 1/2, the point of its chain X at kappa = 20: " + PencilText(p) + ". Expected from the exploration: 58 / 0 / 2, index (64,56); indices certified at the true point: " + p.Blocks.All(b => b.CertK && b.CertZ));
        }
        rep.Table("familyPencil", new[] { pts["H100"], pts["H20"], pts["T400"], pts["T200"] }.Select(PtRow).ToList(), true);
        rep.Table("familyInference", new Dictionary<string, object>
        {
            ["status"] = "INFERRED from two sampled values of the proportion (r = 1/2 and r = 2) plus the wall members of phase672; not a theorem, not computed for general r",
            ["statement"] = "the sign of 1 - r^2 decides whether the dilation exponents at the perturbative critical point are oscillatory (|r| < 1: all z negative at kappa = 100) or real (|r| > 1: all z positive), and, in the exploration's floating-point frozen pencil, on which side of the cone the shells lie; the chirally projected members |r| = 1 (phase672: nothing propagates) are the wall between the two regimes",
            ["convention"] = "the side of the cone is tied to the Clifford sign convention {G_a,G_b} = +2 g_ab used here; phase672 records that the opposite convention flips it",
            ["exactSupportInThisPhase"] = "trace-symbol on the source: A_I c = (1 - r^2) x (99, -17) on the same two degree-two coordinates for r = 0, 1/2, 2 (table traceSymbolOnSource); the dilation counts of checks D2, G3, G4",
            ["selection"] = "no member passes the pre-fixed criteria: the index is mixed in every block for r = 0, 1/2 and 2; existence of the perturbative critical point holds for all three; neither existence nor health selects a proportion",
        }, true);
    }
}
