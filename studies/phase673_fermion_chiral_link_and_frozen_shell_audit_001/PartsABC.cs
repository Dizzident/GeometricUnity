using System.Numerics;
using P665;
using P666;
using P671;

namespace P673;

/// <summary>Parts A (background curvature), B (chirality blocks of the displacement solutions), C (the symbol).</summary>
public static class PartsABC
{
    public sealed record GeoRow(Q Lambda, Q U, Q RicFive, Q RicNine, Q Scalar, Q GFive, Q GNine, Q NablaRicSq, Q RicSq, bool SplitFiveNine, Q Ratio);

    static GeoRow Geometry(Q lambda, out Geom geo, out Q[] ricOverG)
    {
        geo = new Geom(lambda);
        var ric = geo.Ricci(out _);
        var rg = new Q[14]; bool diag = true;
        for (int a = 0; a < 14; a++) for (int b = 0; b < 14; b++) { if (a == b) rg[a] = ric[a, a] / (Q)geo.G[a]; else if (!ric[a, b].IsZero) diag = false; }
        Q scal = Q.Zero; foreach (var x in rg) scal += x;
        var five = Rep.Five.Select(a => rg[a]).Distinct().ToList(); var nine = Rep.Nine.Select(a => rg[a]).Distinct().ToList();
        bool split = diag && five.Count == 1 && nine.Count == 1;
        // nabla_z Ric as an endomorphism: [Lambda(e_z), Ric^#]; |nabla Ric|^2 = sum_z g^zz tr( (nabla_z Ric^#)^2 )
        Q nsq = Q.Zero, rsq = Q.Zero;
        foreach (var x in rg) rsq += x * x;
        for (int z = 0; z < 14; z++)
        {
            var d = new Q[14, 14];
            for (int c = 0; c < 14; c++) for (int b = 0; b < 14; b++) d[c, b] = geo.Lam[z][c, b] * (rg[b] - rg[c]);
            Q tr = Q.Zero; for (int c = 0; c < 14; c++) for (int b = 0; b < 14; b++) tr += d[c, b] * d[b, c];
            nsq += tr / (Q)geo.G[z];
        }
        Q half = Q.F(1, 2); Q gF = five[0] - half * scal, gN = nine[0] - half * scal;
        Q u = Q.One / ((Q)4 * lambda - Q.One);
        ricOverG = rg;
        return new GeoRow(lambda, u, five[0], nine[0], scal, gF, gN, nsq, rsq, split, ((Q)3 * gF + (Q)9 * gN) / ((Q)5 * gF + (Q)7 * gN));
    }

    /// <summary>Returns the sign e with E3A(F_B)_j = e * (Ric - R/2 g)_j^k Gamma_k for the Clifford sign -1 (it is -1 for +1).</summary>
    public static int RunA(Ctx ctx, Dictionary<string, object> tables)
    {
        var rep = ctx.Rep;
        var row = Geometry(Q.F(1, 2), out var geo, out var ricOverG);
        var gram = geo.G; int pos = gram.Count(x => x > 0), neg = gram.Count(x => x < 0);
        bool frameSigns = Enumerable.Range(0, 14).All(a => Math.Sign(gram[a]) == Rep.Eta[a]);
        bool fiveIs = Rep.Five.All(a => geo.FType[a] != 1) && Rep.Nine.All(a => geo.FType[a] == 1);
        rep.Check("A1-ricci-and-einstein-eigenvalues-split-five-nine",
            row.SplitFiveNine && frameSigns && fiveIs && pos == 7 && neg == 7 && row.RicFive == Q.F(1, 4) && row.RicNine == Q.F(-5, 4) && row.Scalar == (Q)(-10) && row.GFive == Q.F(21, 4) && row.GNine == Q.F(15, 4)
            && geo.TorsionFree() && geo.MetricCompatible(),
            $"EXACT (own run of the Nomizu construction linked from phase671, fibre parameter 1/2, L = 1): Gram of the frame ({string.Join(",", gram)}), signature ({pos},{neg}), signs equal to the eta of the orthonormal frame used below: {frameSigns}; connection torsion-free and metric: {geo.TorsionFree() && geo.MetricCompatible()}; Ricci diagonal with Ric/g = {row.RicFive} on the FIVE legs (e0..e3 and the fibre trace I) and {row.RicNine} on the NINE traceless fibre legs; R = {row.Scalar}; Einstein-tensor eigenvalues G = Ric/g - R/2 = {row.GFive} and {row.GNine}. The split is 5 | 9 (four horizontal legs TOGETHER WITH the fibre trace | nine traceless fibre legs), not 4 | 10.");

        // E3A and E3C of the background curvature, both Clifford signs
        int signMinus = 0; var det = new List<string>(); bool okA2 = true, e3cBoth = true;
        foreach (int eps in new[] { 1, -1 })
        {
            var cl = new ClAlg(gram.Select(g => (Q)g).ToArray(), eps);
            var F = new ClE?[14, 14];
            for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++) F[a, b] = cl.Sigma(geo.Rmat(a, b));
            var e3 = cl.E3A(F); var co = cl.DiagToGamma(e3);
            var up = cl.Up; bool e3cZero = true;
            for (int j = 0; j < 14; j++)
            {
                var acc = new ClE();
                for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++) { var w = F[a, b]; if (w is null || w.IsZero || a == j || b == j) continue; acc = acc + (up[a] * up[b]) * cl.Comm(cl.G3(j, a, b), w); }
                if (!acc.IsZero) e3cZero = false;
            }
            int sign = 0;
            if (co != null)
            {
                bool minus = Enumerable.Range(0, 14).All(j => co[j] == -(ricOverG[j] - Q.F(1, 2) * row.Scalar));
                bool plus = Enumerable.Range(0, 14).All(j => co[j] == ricOverG[j] - Q.F(1, 2) * row.Scalar);
                sign = minus ? -1 : plus ? 1 : 0;
            }
            if (eps == 1) okA2 &= sign == -1; else { signMinus = sign; okA2 &= sign != 0; }
            okA2 &= e3cZero; e3cBoth &= e3cZero;
            det.Add($"Clifford sign {(eps > 0 ? "+1" : "-1")}: E3A(F_B)_j = {(sign < 0 ? "-" : sign > 0 ? "+" : "?")}(Ric - R/2 g)_j^k Gamma_k, coefficients ({(co is null ? "not diagonal" : string.Join(",", co.Distinct()))}); E3C(F_B) = 0: {e3cZero}");
        }
        rep.Check("A2-e3a-of-background-curvature-is-minus-einstein-tensor", okA2,
            "EXACT on the actual curvature of the background (non-normalised orthogonal frame, no square roots; F_ab = (1/(4 eps)) R^d_e,ab Gamma_d Gamma^e, E3A(w)_j = -sum_(a<b) {Gamma_jab, w^ab}, E3C(w)_j = sum_(a<b) [Gamma_jab, w^ab]): " + string.Join(" | ", det)
            + ". So for the anticommutator-type and chirally projected members the leading displacement is T_j = -(n_E/kappa) E3A(F_B)_j = +(n_E/kappa) G_j Gamma_j (Clifford sign +1): in the ORTHONORMAL frame T(e^_a) = (n_E/kappa) G_a gamma_a times (1 + s Omega^) for the chiral members (exact solution for every kappa, phase671/672, recalled), and the commutator-type member has T = 0 (no zeroth-order term at all).");

        rep.Check("B3-commutator-type-member-has-no-link", e3cBoth,
            "EXACT on the actual curvature of the background, both Clifford signs: E3C(F_B)_j = sum_(a<b) [Gamma_jab, F_B^ab] = 0 for all 14 legs, so T = 0 solves the commutator-type member for every kappa (phase671 proved E3C(F) = 0 on a spanning set of curvature tensors; recomputed here on the background only) and that member has NO zeroth-order term in the fermionic operator: no link at all.");
        var r5 = Geometry(Q.F(1, 5), out _, out _);
        rep.Check("A3-ricci-tensor-is-not-parallel-at-one-half", row.NablaRicSq == Q.F(81, 8) && row.RicSq == Q.F(115, 8) && r5.NablaRicSq.IsZero && r5.RicSq == Q.F(175, 8),
            $"EXACT: (nabla_Z Ric)^# = [Lambda(Z), Ric^#] for the invariant tensor; contraction with the metric of signature (7,7) (indefinite, so this is not a norm): |nabla Ric|^2 = {row.NablaRicSq} against Ric_ab Ric^ab = {row.RicSq} at fibre parameter 1/2; at 1/5 (Einstein point of phase665): {r5.NablaRicSq} against {r5.RicSq}. The curvature of the background is NOT covariantly constant at 1/2 with derivative of the same order as the curvature itself: this is what limits the frozen-coefficient approximation used in parts C-F.");

        var lambdas = new[] { Q.F(1, 2), Q.F(1, 3), (Q)1, Q.F(1, 5), Q.F(2, 5), Q.F(3, 4), (Q)2 };
        var rows = lambdas.Select(l => Geometry(l, out _, out _)).ToList();
        bool closed = rows.All(g => g.SplitFiveNine && g.RicFive == g.U / 4 && g.RicNine == Q.F(-5, 4) && g.GFive == ((Q)45 - (Q)3 * g.U) / 8 && g.GNine == ((Q)35 - (Q)5 * g.U) / 8
            && g.Ratio == ((Q)27 * g.U - (Q)225) / ((Q)25 * g.U - (Q)235));
        bool vals = rows[0].Ratio == Q.F(33, 35) && rows[1].Ratio == Q.F(9, 10) && rows[2].Ratio == Q.F(81, 85) && rows[3].Ratio == Q.One;
        rep.Check("A4-fibre-parameter-dependence-of-the-two-eigenvalues", closed && vals,
            "EXACT at each listed fibre parameter (own Nomizu runs), closed form between them INFERRED from these seven values: with u = 1/(4 lambda - 1): Ric/g = u/4 on the five legs, -5/4 on the nine, G_h = (45 - 3u)/8, G_f = (35 - 5u)/8, and (3 G_h + 9 G_f)/(5 G_h + 7 G_f) = (27u - 225)/(25u - 235). "
            + string.Join("; ", rows.Select(g => $"lambda {g.Lambda}: G = ({g.GFive}, {g.GNine}), ratio {g.Ratio}")));
        tables["geometryByFibreParameter"] = rows.Select(g => new Dictionary<string, object> { ["lambda"] = g.Lambda.ToString(), ["u"] = g.U.ToString(), ["ricOverGFive"] = g.RicFive.ToString(), ["ricOverGNine"] = g.RicNine.ToString(), ["scalarCurvature"] = g.Scalar.ToString(), ["einsteinFive"] = g.GFive.ToString(), ["einsteinNine"] = g.GNine.ToString(), ["nablaRicSquared"] = g.NablaRicSq.ToString(), ["ricSquared"] = g.RicSq.ToString(), ["shellRatioOfTheConstruction"] = g.Ratio.ToString() }).ToList();
        return signMinus;
    }

    public static void RunB(Ctx ctx)
    {
        var rep = ctx.Rep; var r = Ctx.Default();
        var om = Dense.FromMono(r.Om); var one = Rep.Scalar(1);
        bool omOk = Dense.Mul(om, om).Same(one) && r.Om.Trace() == 0 && Enumerable.Range(0, 14).All(a => (r.Om * r.G[a]).Same((r.G[a] * r.Om).Scaled(-1)));
        bool okB1 = omOk; var info = new List<string>();
        foreach (int s in new[] { 1, -1 })
        {
            var T = r.ChiralLink(Ctx.Tau, s);
            bool left = T.All(t => Dense.Mul(om, t).SameScaled(t, s));           // P_s T = T
            bool right = T.All(t => Dense.Mul(t, om).SameScaled(t, -s));         // T P_-s = T
            bool prod = true; for (int a = 0; a < 14; a++) for (int b = 0; b < 14; b++) if (!Dense.Mul(T[a], T[b]).IsZero) prod = false;
            // rank: (1 + s Om) is diagonal with entries 0 or 2 and G_a is a signed permutation
            var ranks = T.Select(t => Enumerable.Range(0, 128).Count(i => Enumerable.Range(0, 128).Any(c => t.V[i * 128 + c] != 0))).Distinct().ToList();
            bool rowsOne = T.All(t => Enumerable.Range(0, 128).All(i => Enumerable.Range(0, 128).Count(c => t.V[i * 128 + c] != 0) <= 1) && Enumerable.Range(0, 128).All(c => Enumerable.Range(0, 128).Count(i => t.V[i * 128 + c] != 0) <= 1));
            okB1 &= left && right && prod && ranks.Count == 1 && ranks[0] == 64 && rowsOne;
            info.Add($"s = {s:+0;-0}: Omega^ T_a = s T_a and T_a Omega^ = -s T_a for all 14 legs (so T_a = P_s T_a P_-s: it maps S_-s to S_s and kills S_s): {left && right}; rank of every T_a: {string.Join("/", ranks)} (each row and column has at most one entry: {rowsOne}); all 196 products T_a T_b vanish: {prod}");
        }
        rep.Check("B1-chiral-member-link-is-a-one-way-map", okB1,
            $"EXACT (128-dimensional real representation, Omega^ = gamma_0...gamma_13, Omega^2 = 1, trace 0, anticommuting with every gamma_a: {omOk}). T(e^_a) = (n_E/kappa) G_a (1 + s Omega^) gamma_a = m tau_a (1 + s Omega^) gamma_a with m = n_E/(4 kappa), tau = 4G = 21 (five legs), 15 (nine legs). " + string.Join(" | ", info) + ". Of the four chirality blocks only ONE is non-zero: a one-way map, nilpotent as an endomorphism of S.");
        var Tp = r.PlainLink(Ctx.Tau);
        bool anti = Tp.All(t => Dense.Mul(om, t).SameScaled(Dense.Mul(t, om), -1));
        // P_+ T P_- and P_- T P_+ both non-zero with the same number of entries; P_+ T P_+ = P_- T P_- = 0
        var cnt = new long[2, 2];
        foreach (var t in Tp) for (int i = 0; i < 128; i++) for (int c = 0; c < 128; c++) if (t.V[i * 128 + c] != 0) cnt[r.Chi[i] > 0 ? 0 : 1, r.Chi[c] > 0 ? 0 : 1] += t.V[i * 128 + c] * t.V[i * 128 + c];
        rep.Check("B2-plain-link-is-two-way", anti && cnt[0, 0] == 0 && cnt[1, 1] == 0 && cnt[0, 1] == cnt[1, 0] && cnt[0, 1] > 0,
            $"EXACT: the plain link t_a gamma_a (t_a = G_a n_E/kappa: the leading structure, as kappa -> infinity, of the small-displacement root of the anticommutator-type member, by A2; the true root has further parts of order 1/kappa^2, float only in the exploration) anticommutes with Omega^: {anti}; sums of squared entries of the chirality blocks (to,from), all legs, units m^2: (+,-) {cnt[0, 1]}, (-,+) {cnt[1, 0]}, (+,+) {cnt[0, 0]}, (-,-) {cnt[1, 1]}: both off-diagonal blocks present with equal weight (two-way), no chirality-preserving part.");
    }

    public static void RunC(Ctx ctx, Dictionary<string, object> tables)
    {
        var rep = ctx.Rep; var r = Ctx.Default();
        var sig = Enumerable.Range(0, 14).Select(c => Op.Symbol(r, Ctx.Axis(c))).ToArray();
        // C1 covariance of the symbol under so(7,7)
        var all = Ctx.Pairs(Enumerable.Range(0, 14).ToArray());
        bool cov = ctx.Covariant(r, sig, Array.Empty<long[]>(), all);
        bool control = !ctx.Covariant(r, sig, Array.Empty<long[]>(), new[] { (0, 1), (4, 7), (2, 13) }, -1);
        rep.Check("C1-symbol-is-covariant-under-so-7-7", cov && control,
            $"EXACT on the 1920-dimensional space: for each of the {all.Length} generators of so(7,7) and each of the 14 basis momenta, sigma(e_c)(2u) - (2u)sigma(e_c) = 2 sigma(l e_c), u = (1/2) gamma_a gamma_b on the spinor index minus the rotation l on the leg index: {cov} (negative control: with the sign of l reversed the identity fails: {control}). The symbol is linear in P, so sigma(P) u - u sigma(P) = sigma(l P) for all P; hence det sigma(P) is invariant under the identity component of SO(7,7) and, being a polynomial, is a polynomial in P.P (first fundamental theorem for the orthogonal group); it is homogeneous of degree 1920, so det sigma(P) = c (P.P)^960 for ALL P, with c fixed by one momentum.");

        // C2 the symbol on the canonical family and directly
        var X = BiPoly.X; var Y = BiPoly.Y; bool okC2 = true; var det2 = new List<string>(); BigInteger cTot = BigInteger.Pow(144, 64);
        foreach (var (p, q) in new[] { (0, 4), (1, 7) })
        {
            var ra = Ctx.Adapted(1, Ctx.Axis(p).Zip(Ctx.Axis(q), (u, v) => u + v).ToArray());
            var f = new Family(Op.Symbol(ra, Ctx.Axis(p)), Op.Symbol(ra, Ctx.Axis(q)), null); f.ComputePolys(ctx.PO);
            var pp = (BigInteger)Rep.Eta[p] * X * X + (BigInteger)Rep.Eta[q] * Y * Y;
            bool m = Match(f, pp.Pow(15), out var cp, out var cs);
            okC2 &= m && f.NBlocks == 64 && f.MinBlock == 30 && f.MaxBlock == 30 && cp == cTot;
            det2.Add($"P = x {Rep.Names[p]} + y {Rep.Names[q]}: {f.NBlocks} blocks of dimension {f.MinBlock}..{f.MaxBlock}, every block determinant = k (P.P)^15 as a polynomial in (x,y): {m} (k in {{{cs}}}), product of the constants = 144^64: {cp == cTot}");
        }
        var direct = new (string type, long[] p)[]
        {
            ("horizontal, P.P > 0", Ctx.Axis(0)), ("horizontal, P.P < 0", Ctx.Axis(1)), ("trace leg", Ctx.Axis(13)), ("nine legs, P.P < 0", Ctx.Axis(4)), ("nine legs, P.P > 0", Ctx.Axis(7)),
            ("mixed, support (2,2)", new long[] { 2, 1, 0, 0, 1, 0, 0, 3, 0, 0, 0, 0, 0, 0 }), ("mixed, support (3,3)", new long[] { 2, 0, -1, 0, 3, 0, 0, 1, 0, 0, 0, 2, 0, -1 }),
            ("null horizontal", new long[] { 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }), ("null mixed", new long[] { 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0 }), ("null mixed, three axes", new long[] { 5, 3, 0, 0, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0 }),
        };
        var rowsOut = new List<object>();
        foreach (var (type, p) in direct)
        {
            var ra = Ctx.Adapted(1, p); var f = new Family(Op.Symbol(ra, p), null, null);
            var d = f.Det(1, 0, 0, ctx.PO); var pp = Ctx.Dot(p); var claim = cTot * BigInteger.Pow(pp, 960);
            okC2 &= d == claim && (pp != 0 || d.IsZero);
            rowsOut.Add(new Dictionary<string, object> { ["momentum"] = Ctx.MomStr(p), ["type"] = type, ["pDotP"] = pp, ["blocks"] = $"{f.NBlocks} x {f.MaxBlock}", ["detEqualsClosedForm"] = d == claim, ["detIsZero"] = d.IsZero });
        }
        tables["symbolDirectDeterminants"] = rowsOut;
        rep.Check("C2-symbol-determinant-is-c-times-norm-to-the-960", okC2,
            "EXACT: " + string.Join(" | ", det2) + $". Direct exact determinants (product of exact block determinants, representation adapted to the support) at {direct.Length} integer momenta of different types, including supports (2,2) and (3,3) and three null momenta: every one equals 144^64 (P.P)^960 (zero exactly at the null ones). With C1 this is PROVED for all P: det sigma(P) = 144^64 (P.P)^960. In particular sigma(P) is invertible if and only if P.P is non-zero (limit G1).");

        // C3 the two halves
        bool halves = true; int inI = 0, outI = 0;
        for (int k = 0; k < Op.NV; k++) { if (Ctx.InHalf(r, k) > 0) inI++; if (Ctx.OutHalf(r, k) > 0) outI++; }
        var pats = sig.Select(s => Ctx.HalfPattern(r, s)).Distinct().ToList();
        halves = pats.Count == 1 && pats[0] == "I->I',II->II'" && inI == 960 && outI == 960;
        // pairing of the labels printed in eq. 9.16: inputs grouped by their own chirality, {zeta_-, nu_-} and {zeta_+, nu_+}
        int mixingRows = 0;
        for (int i = 0; i < 14 * 128; i++)
        {
            bool plus = false, minus = false; long o = (long)i * Op.NV;
            foreach (var s in sig) for (int k = 0; k < Op.NV; k++) if (s[o + k] != 0) { if (r.Chi[k % 128] > 0) plus = true; else minus = true; }
            if (plus && minus) mixingRows++;
        }
        bool printedSplits = mixingRows == 0;
        rep.Check("C3-link-off-two-decoupled-halves", halves && !printedSplits,
            $"EXACT pattern for all 14 basis momenta (hence all P): with the inputs split as I = {{zeta_+, nu_-}}, II = {{zeta_-, nu_+}} and the outputs as I' = {{E_zeta,-, E_nu,+}}, II' = {{E_zeta,+, E_nu,-}} (signs = Omega^-chirality), sigma(P) has entries only in I->I' and II->II' (pattern found: {string.Join(" / ", pats)}); each half has 960 inputs and 960 outputs ({inI}, {outI}), so sigma = sigma_I + sigma_II with det sigma = +-det sigma_I det sigma_II, and by C2 both halves are invertible exactly off the null cone: two first-order operators whose characteristic set is the null cone of the (7,7) metric ('Dirac-like' in that sense only). Reason: the derivative flips chirality in the zeta-zeta block (three gammas) and preserves it in the zeta-nu and nu-zeta blocks (no gamma). The pairing of the LABELS printed in eq. 9.16 (zeta_- with nu_-, zeta_+ with nu_+: d_0 stands in the same column in the one-form and zero-form blocks of each printed row; see the quote check Q2 and the transcription recorded in phase669) is NOT this pairing: grouping the inputs by their own chirality does not split the literal symbol ({mixingRows} of the 1792 zeta-output rows receive from inputs of BOTH chiralities).");
    }

    /// <summary>Every block polynomial of the family equals (integer constant) * expected; returns the product of the constants.</summary>
    public static bool Match(Family f, BiPoly expected, out BigInteger constProduct, out string constants)
    {
        constProduct = 1; var cs = new SortedSet<BigInteger>(); bool ok = true;
        foreach (var (pl, mult) in f.Distinct())
        {
            var q = pl.DivideExact(expected);
            if (q is null || q.Deg != 0) { ok = false; continue; }
            var c = q.T[(0, 0)]; cs.Add(c); constProduct *= BigInteger.Pow(c, mult);
        }
        constants = string.Join(",", cs);
        return ok;
    }
}
