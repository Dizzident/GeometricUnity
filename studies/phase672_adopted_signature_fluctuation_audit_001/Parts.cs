using System.Numerics;
using P665;
using P666;
using P671;

namespace P672;

public static partial class Parts
{
    public const int NAX = Frame.NAX, NM = Frame.NM, DIM = Frame.DIM, FULL = Frame.FULL;
    public static string Qs(IEnumerable<Q> v) => string.Join(", ", v.Select(x => x.ToString()));

    /// <summary>Part B: background data at lambda = 1/2 and the other fibre parameters.</summary>
    public static void BackgroundChecks(Report rep, Background bg)
    {
        var geo = bg.Geo; var kappas = new[] { Q.F(3, 7), (Q)(-5), (Q)100 };
        int[] five = Enumerable.Range(0, NAX).Where(a => geo.FType[a] != 1).ToArray(), nine = Enumerable.Range(0, NAX).Where(a => geo.FType[a] == 1).ToArray();
        bool cOk = bg.PureDegreeOne && five.All(a => bg.Coef[a] == Q.F(-21, 4)) && nine.All(a => bg.Coef[a] == Q.F(-15, 4));
        int fbCount = bg.FB.Count(kv => kv.Value.Count != 0); bool fbDeg2 = bg.FB.Values.All(m => m.Keys.All(k => Frame.Pop(k) == 2));
        rep.Check("B1-operator-on-background-curvature", cOk && fbCount > 0 && fbDeg2 && geo.GramDiagonal && geo.BasisOk && geo.TorsionFree() && geo.MetricCompatible(),
            $"lambda = 1/2, Gram ({string.Join(",", geo.G)}); B = Levi-Civita spin connection (torsion-free, metric: {geo.TorsionFree() && geo.MetricCompatible()}); F_B: {fbCount} non-zero components, all of Clifford degree 2: {fbDeg2}; E3A(F_B)_j = c_j Gamma_j with nothing else: {bg.PureDegreeOne}; c = ({Qs(bg.Coef)}) on ({string.Join(",", geo.Names.Take(NAX))}): -21/4 on the four horizontal legs and the trace leg, -15/4 on the nine traceless fibre legs: {cOk}; O_s(F_B)_j = (1 + s Omega^) c_j Gamma_j");
        var md = new Background.MemberData[2];
        foreach (int s in new[] { 1, -1 })
        {
            var d = md[Mech.Si(s)] = bg.Member(s, kappas); string sg = s > 0 ? "plus" : "minus";
            rep.Check($"B2-solution-data-{sg}", d.ChargePure && d.Degrees == "1,13" && d.DbNonZero && d.DbCount == 21 && d.DbTypes == "hf" && d.DbChargePure && d.OsOfDbZero && d.WedgeZero && d.ProductsZero && d.Equivariant && d.AllSolutions && d.AllNilpotentShift && d.AllPairZero && d.AllActionZero,
                $"s = {s}: O_s(F_B) has Clifford degrees {{{d.Degrees}}} and pure charge {s}: {d.ChargePure}; isotropy-equivariant: {d.Equivariant}; d_B O_s(F_B): {d.DbCount} non-zero components, leg types {{{d.DbTypes}}} (h horizontal, f traceless fibre), degrees {{{d.DbDegrees}}}, pure charge {s}: {d.DbChargePure}; {d.Example}; O_s(d_B T) = 0: {d.OsOfDbZero}; T ^ T = 0: {d.WedgeZero}; every product T_a T_b = 0: {d.ProductsZero}. At kappa = 3/7, -5, 100 with T = -(1/kappa) O_s(F_B) and the full Wang curvature of B + T: Upsilon_s(T) = 0 exactly: {d.AllSolutions}; F_(B+T) = F_B + d_B T exactly (a shift by a charge-s piece all of whose products vanish): {d.AllNilpotentShift}; <T,T> = 0: {d.AllPairZero}; action functional S(T) = <T,O_s(F_B)> + (1/2)<T,O_s(d_B T)> + (1/3)<T,O_s(T^T)> + (kappa/2)<T,T>: every term 0, density 0: {d.AllActionZero}");
            rep.Check($"B3-stabiliser-{sg}", d.StabDim == 46 && d.StabIsBlocks && d.BlockGenerators == 46,
                $"s = {s}: stabiliser of T_s in so(7,7) (91 generators E_ab - (g_a/g_b) E_ba acting on the form leg and on the algebra): dimension 91 - rank = {d.StabDim}; the {d.BlockGenerators} generators that preserve the splitting 5 + 9 all annihilate T_s and no other generator does: {d.StabIsBlocks}; metric signature {d.BlockSignatures}: the stabiliser is so(1,4) + so(6,3)");
        }
        // other fibre parameters
        var rows = new List<Dictionary<string, object>>(); bool otherOk = true;
        foreach (var (lam, e5, e9) in new[] { (Q.F(5, 16), Q.F(-33, 8), Q.F(-15, 8)), (Q.F(5, 4), Q.F(-177, 32), Q.F(-135, 32)) })
        {
            var b2 = new Background(lam); bool ok = b2.Root != null && b2.Anticommutes && b2.PureDegreeOne && b2.Geo.Pos == 7 && b2.Geo.Neg == 7 && five.All(a => b2.Coef[a] == e5) && nine.All(a => b2.Coef[a] == e9);
            var stab = new List<int>();
            if (b2.Root != null)
                foreach (int s in new[] { 1, -1 })
                {
                    var d = b2.Member(s, new[] { Q.F(3, 7) });
                    ok &= d.ChargePure && d.DbNonZero && d.DbChargePure && d.OsOfDbZero && d.WedgeZero && d.ProductsZero && d.AllSolutions && d.AllNilpotentShift && d.AllPairZero && d.AllActionZero && d.StabDim == 46 && d.StabIsBlocks;
                    stab.Add(d.StabDim);
                }
            otherOk &= ok;
            rows.Add(new() { ["lambda"] = lam.ToString(), ["gram"] = string.Join(",", b2.Geo.G), ["omegaSquared"] = b2.Om2.ToString(), ["coefficientFiveLegs"] = b2.Coef[0].ToString(), ["coefficientNineLegs"] = b2.Coef[4].ToString(), ["stabiliserDimensions"] = stab, ["sameStructure"] = ok });
        }
        rep.Check("B4-other-fibre-parameters-same-signature", otherOk,
            "lambda = 5/16 and 5/4 (signature (7,7)): " + string.Join("; ", rows.Select(r => $"lambda {r["lambda"]}: Omega^2 = {r["omegaSquared"]}, c = ({r["coefficientFiveLegs"]}, {r["coefficientNineLegs"]}), same structure (pure charge, d_B T != 0, T^T = 0, exact solution, zero pairing and action, stabiliser 46 = blocks) for both signs: {r["sameStructure"]}")));
        var b3 = new Background(Q.F(1, 5));
        rep.Check("B5-fibre-parameter-one-fifth-no-real-projector", b3.Om2 == (Q)(-11520) && b3.Root == null && b3.Geo.Pos == 8 && b3.Geo.Neg == 6 && b3.Anticommutes,
            $"lambda = 1/5: Gram ({string.Join(",", b3.Geo.G)}), signature ({b3.Geo.Pos},{b3.Geo.Neg}); Omega^2 = {b3.Om2} < 0: Omega has no real square root of unity multiple, (1 + s Omega^) is not a real projector and the charge grading has no real eigenspaces of charge +-1");
        rep.Table("backgroundOtherFibreParameters", rows, true);
        rep.Table("backgroundCoefficients", new Dictionary<string, object> { ["legs"] = geo.Names.Take(NAX).ToArray(), ["coefficients"] = bg.Coef.Select(x => x.ToString()).ToArray() }, true);
    }
}
