using System.Numerics;
using System.Text.Json;

// Phase634: exact perturbative anomaly-polynomial data in D = 14 for the fermion content of the
// April 2021 draft, under several readings. Formal characteristic-class computation only.
// No physical prediction is made. promotedPhysicalMassClaimCount = 0.
//
// Conventions (see STUDY.md):
//   weight k  <->  2k-form; anomaly polynomial of a D-dimensional theory has weight (D+2)/2.
//   Ahat = prod (x/2)/sinh(x/2),  L = prod x/tanh(x),  p_j = e_j(x^2),  tr e^R = d + sum 2 cosh-type terms.
//   Factors of i/(2 pi) are absorbed into the curvatures; overall sign = chirality convention.

static class Program
{
    private static readonly string[] PGens = { "p1", "p2", "p3", "p4" };
    private static readonly string[] QGens = { "q1", "q2", "q3", "q4" };
    private static readonly List<Dictionary<string, object>> Checks = new();

    private static void Check(string id, bool passed, string detail)
    {
        Checks.Add(new Dictionary<string, object> { ["checkId"] = id, ["passed"] = passed, ["detail"] = detail });
        Console.WriteLine($"[{(passed ? "PASS" : "FAIL")}] {id}: {detail}");
    }

    // ---------- characteristic-class building blocks ----------

    /// <summary>Power sum P_k = sum_i x_i^(2k) via Newton identities in e_j = e_j(x^2) (generators of weight 2j).</summary>
    private static Poly PowerSum(string[] e, int k, int cut, Dictionary<int, Poly>? cache = null)
    {
        cache ??= new Dictionary<int, Poly>();
        if (cache.TryGetValue(k, out var hit)) return hit;
        var r = Poly.Zero();
        for (int j = 1; j < k; j++)
        {
            if (j > e.Length) break;
            var term = Poly.Gen(e[j - 1]).Mul(PowerSum(e, k - j, cut, cache), cut);
            r = r.Add(term.Scale(new Rat(j % 2 == 1 ? 1 : -1)));
        }
        if (k <= e.Length) r = r.Add(Poly.Gen(e[k - 1]).Scale(new Rat((k % 2 == 1 ? 1 : -1) * k)));
        r = r.Part(2 * k); // homogeneous by construction; also enforces the cut
        if (2 * k > cut) r = Poly.Zero();
        cache[k] = r;
        return r;
    }

    private static Poly GenusFromLog(Rat[] logCoefficients, string[] e, int cut)
    {
        var s = Poly.Zero();
        for (int k = 1; k < logCoefficients.Length && 2 * k <= cut; k++) s = s.Add(PowerSum(e, k, cut).Scale(logCoefficients[k]));
        return s.Exp(cut);
    }

    private static Poly Ahat(int cut) => GenusFromLog(Series.Neg(Series.Log(Series.SinhcHalf(cut / 2 + 1))), PGens, cut);

    private static Poly LGenus(int cut)
    {
        int k = cut / 2 + 1;
        return GenusFromLog(Series.Sub(Series.Log(Series.Cosh(k)), Series.Log(Series.Sinhc(k))), PGens, cut);
    }

    /// <summary>tr e^R over a rank-d real vector bundle: d + sum_k 2 P_k/(2k)!.</summary>
    private static Poly TrExpR(int d, int cut)
    {
        var r = Poly.Const(new Rat(d));
        for (int k = 1; 2 * k <= cut; k++) r = r.Add(PowerSum(PGens, k, cut).Scale(new Rat(2) / Rat.Factorial(2 * k)));
        return r;
    }

    private static Rat Binomial(int n, int k)
    {
        Rat r = Rat.One;
        for (int i = 1; i <= k; i++) r = r * new Rat(n - k + i) / new Rat(i);
        return r;
    }

    /// <summary>Polynomial in f equal to binom(n + (f - (n+1)/2) + shift, n).</summary>
    private static Poly BinomialInF(int n, int shift)
    {
        var r = Poly.Const(Rat.One);
        for (int j = 1; j <= n; j++)
        {
            var lin = Poly.Gen("f").Add(Poly.Const(new Rat(2 * (shift + j) - (n + 1), 2)));
            r = r.Mul(lin, Poly.NoCut).Scale(new Rat(1, j));
        }
        return r;
    }

    private static Dictionary<string, Poly> ProjectiveSpacePontryagin(int n)
    {
        var map = new Dictionary<string, Poly>();
        for (int k = 1; k <= 4; k++) map[PGens[k - 1]] = Poly.Const(k <= n + 1 ? Binomial(n + 1, k) : Rat.Zero);
        return map;
    }

    private static string Fmt(Rat[] v) => "(" + string.Join(", ", v.Select(x => x.ToString())) + ")";

    // ---------- main ----------

    private static int Main()
    {
        try { return Run(); }
        catch (Exception ex)
        {
            Console.Error.WriteLine("INTERNAL FAILURE: " + ex);
            return 2;
        }
    }

    private static int Run()
    {
        const int W = 8;
        var ahat8 = Ahat(W);
        var l8 = LGenus(W);

        // ================= CONTROLS =================

        // K01: literature Ahat components.
        {
            var lit = new Dictionary<int, Poly>
            {
                [2] = Poly.Mono(new Rat(-1, 24), "p1"),
                [4] = Poly.Mono(new Rat(7, 5760), "p1^2").Add(Poly.Mono(new Rat(-4, 5760), "p2")),
                [6] = Poly.Mono(new Rat(-31, 967680), "p1^3").Add(Poly.Mono(new Rat(44, 967680), "p1 p2")).Add(Poly.Mono(new Rat(-16, 967680), "p3")),
                [8] = Poly.Mono(new Rat(381, 464486400), "p1^4").Add(Poly.Mono(new Rat(-904, 464486400), "p1^2 p2")).Add(Poly.Mono(new Rat(208, 464486400), "p2^2"))
                        .Add(Poly.Mono(new Rat(512, 464486400), "p1 p3")).Add(Poly.Mono(new Rat(-192, 464486400), "p4")),
            };
            bool ok = lit.All(kv => ahat8.Part(kv.Key).EqualsPoly(kv.Value)) && ahat8.Part(0).EqualsPoly(Poly.Const(Rat.One));
            Check("K01-ahat-genus-matches-recalled-table-to-degree-16", ok,
                "Ahat_1..Ahat_4 generated from log((x/2)/sinh(x/2)) and Newton identities equal the recalled closed forms (-p1/24, (7p1^2-4p2)/5760, (-31p1^3+44p1p2-16p3)/967680, (381p1^4-904p1^2p2+208p2^2+512p1p3-192p4)/464486400).");
        }

        // K02: literature L-genus components.
        {
            var lit = new Dictionary<int, Poly>
            {
                [2] = Poly.Mono(new Rat(1, 3), "p1"),
                [4] = Poly.Mono(new Rat(7, 45), "p2").Add(Poly.Mono(new Rat(-1, 45), "p1^2")),
                [6] = Poly.Mono(new Rat(62, 945), "p3").Add(Poly.Mono(new Rat(-13, 945), "p1 p2")).Add(Poly.Mono(new Rat(2, 945), "p1^3")),
                [8] = Poly.Mono(new Rat(381, 14175), "p4").Add(Poly.Mono(new Rat(-71, 14175), "p1 p3")).Add(Poly.Mono(new Rat(-19, 14175), "p2^2"))
                        .Add(Poly.Mono(new Rat(22, 14175), "p1^2 p2")).Add(Poly.Mono(new Rat(-3, 14175), "p1^4")),
            };
            bool ok = lit.All(kv => l8.Part(kv.Key).EqualsPoly(kv.Value));
            Check("K02-l-genus-matches-recalled-table-to-degree-16", ok,
                "L_1..L_4 generated from log(x/tanh x) equal the recalled closed forms (p1/3, (7p2-p1^2)/45, (62p3-13p1p2+2p1^3)/945, (381p4-71p1p3-19p2^2+22p1^2p2-3p1^4)/14175).");
        }

        // K03: complex projective spaces: signature and Ahat numbers (theorem-level known answers).
        {
            bool ok = true; var notes = new List<string>();
            for (int n = 1; n <= 8; n++)
            {
                var pv = ProjectiveSpacePontryagin(n);
                if (n % 2 == 0)
                {
                    var sig = LGenus(n).Part(n).Substitute(pv, Poly.NoCut);
                    ok &= sig.EqualsPoly(Poly.Const(Rat.One));
                }
                var an = Ahat(n).Part(n).Substitute(pv, Poly.NoCut);
                Rat expect = Rat.One;
                for (int j = 1; j <= n; j++) expect = expect * new Rat(2 * j - (n + 1), 2) / new Rat(j);
                ok &= an.EqualsPoly(Poly.Const(expect));
                if (n % 2 == 0) notes.Add($"Ahat[CP^{n}]={expect}");
            }
            Check("K03-projective-space-signature-and-ahat-numbers", ok,
                "For CP^n with p = (1+h^2)^(n+1): L-genus gives signature 1 for n = 2,4,6,8 and Ahat[CP^n] = binom(n-(n+1)/2, n) for n = 1..8 (" + string.Join(", ", notes) + "). Independent of any physics recollection.");
        }

        // K04 / K05: Riemann-Roch controls on CP^n for [Ahat ch]_n and [Ahat tr e^R ch]_n, mixed terms included.
        {
            bool okLine = true, okTangent = true;
            for (int n = 1; n <= 8; n++)
            {
                var pv = ProjectiveSpacePontryagin(n);
                var ef = Poly.Gen("f").Exp(n);
                var a = Ahat(n);
                var line = a.Mul(ef, n).Part(n).Substitute(pv, Poly.NoCut);
                okLine &= line.EqualsPoly(BinomialInF(n, 0));
                var tangent = a.Mul(TrExpR(2 * n, n), n).Mul(ef, n).Part(n).Substitute(pv, Poly.NoCut);
                var expect = BinomialInF(n, 1).Add(BinomialInF(n, -1)).Scale(new Rat(n + 1)).Sub(BinomialInF(n, 0).Scale(new Rat(2)));
                okTangent &= tangent.EqualsPoly(expect);
            }
            Check("K04-riemann-roch-line-bundle-control-spin-half-with-abelian-twist", okLine,
                "[Ahat e^f]_n evaluated on CP^n equals binom(n + f - (n+1)/2, n) identically in f for n = 1..8 (n = 8 is the degree-16 path used for D = 14). Validates every mixed gravitational-abelian coefficient of the spin-1/2 polynomial.");
            Check("K05-riemann-roch-tangent-twist-control-vector-spinor-with-abelian-twist", okTangent,
                "[Ahat tr(e^R) e^f]_n on CP^n (rank-2n real tangent bundle) equals (n+1)[binom(n+k+1,n)+binom(n+k-1,n)] - 2 binom(n+k,n), k = f-(n+1)/2, from the Euler sequence, identically in f for n = 1..8. Validates the tangent-twisted (vector-spinor) code path including mixed terms.");
        }

        // K06: D = 2 abelian.
        {
            var gen = ahat8.Mul(Poly.Const(Rat.One).Add(Poly.Gen("a1")).Add(Poly.Gen("a2")), 2).Part(2);
            bool form = gen.EqualsPoly(Poly.Gen("a2").Add(Poly.Mono(new Rat(-1, 24), "p1")));
            Poly Weyl(long q) => ahat8.Mul(Poly.Gen("f").Scale(new Rat(q)).Exp(2), 2).Part(2);
            var single = Weyl(1);
            var set = Weyl(3).Add(Weyl(4)).Sub(Weyl(5));
            bool ok = form && single.Coefficient("f^2") == new Rat(1, 2) && single.Coefficient("p1") == new Rat(-1, 24)
                      && set.Coefficient("f^2").IsZero && set.Coefficient("p1") == new Rat(-1, 24);
            Check("K06-d2-abelian-weyl-control", ok,
                "D = 2: I_4 = ch_2 - p1/24; a charge-q Weyl fermion gives (q^2/2) f^2 - p1/24. Left charges {3,4} with right charge {5}: gauge coefficient 0 (9+16-25), gravitational coefficient -1/24 (2-1 fermions) as expected.");
        }

        // K07: D = 4 abelian, one Standard Model generation hypercharge.
        {
            var gen = ahat8.Mul(Poly.Const(Rat.One).Add(Poly.Gen("a1")).Add(Poly.Gen("a2")).Add(Poly.Gen("a3")), 3).Part(3);
            bool form = gen.EqualsPoly(Poly.Gen("a3").Add(Poly.Mono(new Rat(-1, 24), "p1 a1")));
            Poly Weyl(Rat q) => ahat8.Mul(Poly.Gen("f").Scale(q).Exp(3), 3).Part(3);
            var content = new (int mult, Rat y)[] { (6, new Rat(1, 6)), (3, new Rat(-2, 3)), (3, new Rat(1, 3)), (2, new Rat(-1, 2)), (1, new Rat(1)) };
            var total = Poly.Zero();
            foreach (var (mult, y) in content) total = total.Add(Weyl(y).Scale(new Rat(mult)));
            var unitCharge = Weyl(new Rat(1));
            bool ok = form && total.IsZero && unitCharge.Coefficient("f^3") == new Rat(1, 6) && unitCharge.Coefficient("p1 f") == new Rat(-1, 24);
            Check("K07-d4-abelian-weyl-control-hypercharge-cancellation", ok,
                "D = 4: I_6 = ch_3 - p1 ch_1/24; unit charge gives f^3/6 - p1 f/24. One generation of left-handed Weyl fields with hypercharges 6x(1/6), 3x(-2/3), 3x(1/3), 2x(-1/2), 1x(1): both the cubic and the mixed gravitational coefficient vanish exactly.");
        }

        // K08 / K09: D = 10.
        {
            var a = Ahat(6);
            var i12 = a.Part(6);
            var i32 = a.Mul(TrExpR(10, 6).Sub(Poly.Const(Rat.One)), 6).Part(6);
            var ia = LGenus(6).Part(6).Scale(new Rat(-1, 8));
            // I_3/2 - I_1/2 + n I_1/2 : coefficient of p3 vanishes iff n = nStar
            Rat nStar = Rat.One - i32.Coefficient("p3") / i12.Coefficient("p3");
            Check("K08-d10-irreducible-gravitational-term-requires-496-spin-half-fields", nStar == new Rat(496),
                $"D = 10: with I_3/2 = [Ahat (tr e^R - 1)]_12 (tr 1 = 10) the p3 (irreducible tr R^6) coefficient of I_3/2 - I_1/2 + n I_1/2 vanishes iff n = {nStar}. Ratio p3[I_3/2]/p3[I_1/2] = {i32.Coefficient("p3") / i12.Coefficient("p3")}.");
            var iib = i32.Sub(i12).Add(ia);
            Check("K09-d10-chiral-n2-content-cancels-all-three-gravitational-coefficients", iib.IsZero,
                $"D = 10: I_3/2 - I_1/2 + I_A with I_A = -L/8 vanishes identically (p1^3, p1 p2, p3 all cancel). I_1/2 = {i12}; I_3/2 = {i32}; I_A = {ia}.");

            var ns = Lin.NullSpace(new[] { "p1^3", "p1 p2", "p3" }.Select(m => new[] { i12.Coefficient(m), i32.Coefficient(m), ia.Coefficient(m) }).ToArray(), 3);
            bool okNs = ns.Count == 1 && Fmt(Lin.ClearDenominators(ns[0])) is "(-1, 1, 1)" or "(1, -1, -1)";
            Check("K10-d10-gravitational-null-space-is-one-dimensional", okNs,
                $"D = 10: the space of (n_1/2, n_3/2, n_A) with vanishing pure gravitational polynomial is {ns.Count}-dimensional, spanned by {(ns.Count > 0 ? Fmt(Lin.ClearDenominators(ns[0])) : "-")}.");
        }

        // K11 / K12 / K13: D = 6.
        {
            var a = Ahat(4);
            var i12 = a.Part(4);
            var i32 = a.Mul(TrExpR(6, 4).Sub(Poly.Const(Rat.One)), 4).Part(4);
            var ia = LGenus(4).Part(4).Scale(new Rat(-1, 8));
            Rat c12 = i12.Coefficient("p2"), c32 = i32.Coefficient("p2"), cA = ia.Coefficient("p2");
            Rat gravityMultiplet = (c32 + cA) / c12;      // expect 273
            Rat tensorMultiplet = (cA + c12) / c12;       // expect 29
            Check("K11-d6-irreducible-condition-nh-minus-nv-plus-29-nt-equals-273", gravityMultiplet == new Rat(273) && tensorMultiplet == new Rat(29),
                $"D = 6: p2 (irreducible tr R^4) coefficients in units of the spin-1/2 one: gravitino {c32 / c12}, self-dual tensor {cA / c12}; gravity multiplet {gravityMultiplet}, tensor multiplet {tensorMultiplet}, so the condition reads n_H - n_V + 29 n_T = 273.");

            Poly Total(long nT)
            {
                // I_3/2 + (1 - nT) I_A + m I_1/2 with m = n_V - n_H - n_T fixed by the irreducible condition
                Rat m = new Rat(28 * nT - 273);
                return i32.Add(ia.Scale(new Rat(1 - nT))).Add(i12.Scale(m));
            }
            bool ok9 = Total(9).IsZero && Enumerable.Range(0, 30).Where(t => t != 9).All(t => !Total(t).IsZero && Total(t).Coefficient("p2").IsZero);
            Rat slope = Total(0).Coefficient("p1^2") / new Rat(9);
            bool linear = Enumerable.Range(0, 30).All(t => Total(t).Coefficient("p1^2") == slope * new Rat(9 - t));
            Check("K12-d6-reducible-remainder-proportional-to-nine-minus-nt", ok9 && linear,
                $"D = 6: after imposing the irreducible condition the remaining polynomial is ({slope}) (9 - n_T) p1^2; it vanishes identically iff n_T = 9, the recalled known answer.");

            var ns = Lin.NullSpace(new[] { "p1^2", "p2" }.Select(m => new[] { i12.Coefficient(m), i32.Coefficient(m), ia.Coefficient(m) }).ToArray(), 3);
            string v = ns.Count == 1 ? Fmt(Lin.ClearDenominators(ns[0])) : "-";
            Check("K13-d6-null-space-reproduces-21-tensor-multiplet-chiral-n2-solution", ns.Count == 1 && (v == "(-21, 1, -8)" || v == "(21, -1, 8)"),
                $"D = 6: null space of the pure gravitational polynomial in (n_1/2, n_3/2, n_A) is spanned by {v}; twice it is 2 gravitinos, 42 opposite-chirality spin-1/2 fields and a net 16 anti-self-dual tensors (5 - 21), the recalled chiral N=2 solution.");
        }

        // K14: so(14) half-spinor characters, generating function vs brute-force weight sum.
        Poly soSym, soAnti;
        {
            var lc = Series.Log(Series.CoshHalf(5));
            soSym = GenusFromLog(lc, QGens, W).Scale(new Rat(64));
            soAnti = Poly.Gen("E").Scale(new Rat(1, 2));
            bool ok = true;
            foreach (var y in new[] { new long[] { 1, 2, 3, 5, 7, 11, 13 }, new long[] { 2, -3, 4, 1, 9, -5, 6 } })
            {
                var vals = new Dictionary<string, Rat>();
                // elementary symmetric polynomials of y^2
                var e = new Rat[8]; e[0] = Rat.One; for (int i = 1; i < 8; i++) e[i] = Rat.Zero;
                foreach (var yi in y) for (int j = 7; j >= 1; j--) e[j] += e[j - 1] * new Rat(yi * yi);
                for (int j = 1; j <= 4; j++) vals[QGens[j - 1]] = e[j];
                Rat pf = Rat.One; foreach (var yi in y) pf *= new Rat(yi);
                vals["E"] = pf;
                for (int k = 0; k <= W; k++)
                {
                    Rat plus = Rat.Zero, minus = Rat.Zero;
                    for (int mask = 0; mask < 128; mask++)
                    {
                        long twiceWy = 0; int minusCount = 0;
                        for (int i = 0; i < 7; i++) { if ((mask >> i & 1) == 1) { twiceWy -= y[i]; minusCount++; } else twiceWy += y[i]; }
                        Rat term = new Rat(twiceWy, 2).Pow(k) / Rat.Factorial(k);
                        if (minusCount % 2 == 0) plus += term; else minus += term;
                    }
                    Rat symEval = soSym.Part(k).IsZero ? Rat.Zero : soSym.Part(k).Evaluate(vals);
                    Rat antiEval = soAnti.Part(k).IsZero ? Rat.Zero : soAnti.Part(k).Evaluate(vals);
                    ok &= plus == symEval + antiEval && minus == symEval - antiEval;
                }
            }
            Check("K14-so14-half-spinor-characters-brute-force", ok,
                "ch_k(S+-) for k = 0..8 from the 64+64 explicit weights (+-1/2)^7 at two rational root vectors equal 64 exp(sum log cosh) +- E/2: the two half-spinor characters agree through degree 8 except for the Pfaffian term E at degree 7.");
        }

        // K15: phase631 abelian control reproduced through this code path.
        {
            var fg = Poly.Gen("f").Add(Poly.Gen("g")).Exp(W).Part(W);
            var fmg = Poly.Gen("f").Sub(Poly.Gen("g")).Exp(W).Part(W);
            var diff = fg.Sub(fmg).Scale(Rat.Factorial(8));
            var expect = Poly.Mono(16, "f^7 g").Add(Poly.Mono(112, "f^5 g^3")).Add(Poly.Mono(112, "f^3 g^5")).Add(Poly.Mono(16, "f g^7"));
            Check("K15-phase631-abelian-degree-eight-control-reproduced", diff.EqualsPoly(expect),
                "8! [ch_8(f+g) - ch_8(f-g)] = 16 f^7 g + 112 f^5 g^3 + 112 f^3 g^5 + 16 f g^7, the degree-8 abelian control of the phase631 audit.");
        }

        // K16: dimension count for the position of the vector in the tensor square of a half-spinor.
        {
            BigInteger C(int n, int k) { BigInteger r = 1; for (int i = 1; i <= k; i++) r = r * (n - k + i) / i; return r; }
            // so(14): S+ x S+ = L1 + L3 + L5 + L7(half)
            var dims14 = new[] { C(14, 1), C(14, 3), C(14, 5), C(14, 7) / 2 };
            BigInteger sym14 = 64 * 65 / 2, alt14 = 64 * 63 / 2;
            int altHits14 = 0, vectorInAlt14 = 0;
            for (int mask = 0; mask < 16; mask++)
            {
                BigInteger s = 0; for (int i = 0; i < 4; i++) if ((mask >> i & 1) == 1) s += dims14[i];
                if (s == alt14) { altHits14++; if ((mask & 1) == 1) vectorInAlt14++; }
            }
            // so(10) analogue as known-answer: 16 x 16 = 10 + 120 + 126, vector in the symmetric square
            var dims10 = new[] { C(10, 1), C(10, 3), C(10, 5) / 2 };
            BigInteger alt10 = 16 * 15 / 2;
            int altHits10 = 0, vectorInAlt10 = 0;
            for (int mask = 0; mask < 8; mask++)
            {
                BigInteger s = 0; for (int i = 0; i < 3; i++) if ((mask >> i & 1) == 1) s += dims10[i];
                if (s == alt10) { altHits10++; if ((mask & 1) == 1) vectorInAlt10++; }
            }
            bool ok = dims14.Aggregate(BigInteger.Zero, (x, y) => x + y) == 4096 && sym14 + alt14 == 4096
                      && altHits14 == 1 && vectorInAlt14 == 1 && altHits10 == 1 && vectorInAlt10 == 0;
            Check("K16-vector-lies-in-antisymmetric-square-of-half-spinor-in-fourteen-dimensions", ok,
                "Given S+ x S+ = L^1 + L^3 + L^5 + L^7_+ (14 + 364 + 2002 + 1716 = 4096; recalled), the only sub-sum equal to dim Alt^2 = 2016 is 14 + 2002, so the vector sits in the ANTISYMMETRIC square. The same count for so(10) puts the 10 in the symmetric square of the 16 (known answer). Consequence: a single real half-spinor Grassmann field has no first-order kinetic term in 14 dimensions.");
        }

        int controlCount = Checks.Count;
        bool controlsPassed = Checks.All(c => (bool)c["passed"]);
        int spinThreeHalvesControls = Checks.Count(c => (bool)c["passed"] && new[] { "K05", "K08", "K09", "K10", "K11", "K12", "K13" }.Any(p => ((string)c["checkId"]).StartsWith(p, StringComparison.Ordinal)));

        // ================= D = 14 =================

        var tr14 = TrExpR(14, W);
        var i1 = ahat8.Part(W);                                   // one Weyl spin-1/2
        var iT = ahat8.Mul(tr14, W).Part(W);                      // full vector-spinor (index density of the tangent-twisted operator)
        var iGauge = iT.Sub(i1);                                  // gauge-fixed spin-3/2: tr e^R - 1
        var iTraceless = iT.Add(i1);                              // gamma-traceless irreducible part: tr e^R + 1
        var iA = l8.Part(W).Scale(new Rat(-1, 8));                // self-dual 7-form field strength
        string[] gravMonos = { "p1^4", "p1^2 p2", "p2^2", "p1 p3", "p4" };

        Dictionary<string, string> GravTable(Poly p) => gravMonos.ToDictionary(m => m, m => p.Coefficient(m).ToString());

        Rat unit = i1.Coefficient("p4");
        var irreducibleUnits = new Dictionary<string, string>
        {
            ["spinHalf"] = (i1.Coefficient("p4") / unit).ToString(),
            ["vectorSpinorFull"] = (iT.Coefficient("p4") / unit).ToString(),
            ["spinThreeHalvesGaugeFixed"] = (iGauge.Coefficient("p4") / unit).ToString(),
            ["spinThreeHalvesGammaTraceless"] = (iTraceless.Coefficient("p4") / unit).ToString(),
            ["selfDualSevenForm"] = (iA.Coefficient("p4") / unit).ToString(),
        };

        // identity check: full = gamma-traceless part (chirality s) + trace part (spin-1/2 of chirality -s)
        Check("R01-vector-spinor-decomposition-identity", iT.EqualsPoly(iTraceless.Sub(i1)) && iT.EqualsPoly(iGauge.Add(i1)),
            "I_full = I_gamma-traceless - I_1/2 (trace part has opposite chirality) and I_full = I_gauge-fixed + I_1/2; the three spin-3/2 conventions differ only by multiples of the spin-1/2 polynomial.");

        // Could any multiplicities cancel the pure gravitational polynomial?
        var matrix = gravMonos.Select(m => new[] { i1.Coefficient(m), iT.Coefficient(m), iA.Coefficient(m) }).ToArray();
        var fullNull = Lin.NullSpace(matrix, 3);
        Check("R02-d14-pure-gravitational-polynomials-linearly-independent", fullNull.Count == 0,
            $"D = 14: the 5x3 coefficient matrix of (I_1/2, I_vector-spinor, I_A) on (p1^4, p1^2 p2, p2^2, p1 p3, p4) has null space of dimension {fullNull.Count}: no non-zero multiplicities (n_1/2, n_3/2, n_A), integer or rational, of any chirality signs, cancel the pure gravitational polynomial.");

        // Factorizable families: need p4 coefficient zero, and then either p2^2 coefficient zero (p1 divides) or p1 p3 coefficient zero (quadratic form in p1^2, p2).
        Rat[] Row(string m) => new[] { i1.Coefficient(m), iT.Coefficient(m), iA.Coefficient(m) };
        Poly Combine(Rat[] v) => i1.Scale(v[0]).Add(iT.Scale(v[1])).Add(iA.Scale(v[2]));
        var famA = Lin.NullSpace(new[] { Row("p4"), Row("p2^2") }, 3);
        var famB = Lin.NullSpace(new[] { Row("p4"), Row("p1 p3") }, 3);
        var families = new List<Dictionary<string, object>>();
        if (famA.Count == 1)
        {
            var v = Lin.ClearDenominators(famA[0]); var poly = Combine(v);
            families.Add(new Dictionary<string, object>
            {
                ["type"] = "p1 times weight-6 class (X_4 wedge X_12)",
                ["multiplicitiesSpinHalfVectorSpinorSelfDualForm"] = Fmt(v),
                ["multiplicitiesInGaugeFixedBasis"] = Fmt(new[] { v[0] + v[1], v[1], v[2] }),
                ["polynomial"] = poly.ToString(),
                ["factorizable"] = poly.DivisibleByGenerator("p1"),
            });
        }
        if (famB.Count == 1)
        {
            var v = Lin.ClearDenominators(famB[0]); var poly = Combine(v);
            Rat a = poly.Coefficient("p1^4"), b = poly.Coefficient("p1^2 p2"), c = poly.Coefficient("p2^2");
            Rat disc = b * b - new Rat(4) * a * c;
            families.Add(new Dictionary<string, object>
            {
                ["type"] = "product of two weight-4 classes (X_8 wedge X_8)",
                ["multiplicitiesSpinHalfVectorSpinorSelfDualForm"] = Fmt(v),
                ["multiplicitiesInGaugeFixedBasis"] = Fmt(new[] { v[0] + v[1], v[1], v[2] }),
                ["polynomial"] = poly.ToString(),
                ["discriminant"] = disc.ToString(),
                ["factorizableOverReals"] = disc.Sign >= 0,
                ["factorizableOverRationals"] = disc.IsRationalSquare(),
            });
        }
        Check("R03-d14-factorizable-multiplicity-rays-enumerated", famA.Count == 1 && famB.Count == 1,
            "With the p4 coefficient cancelled, a weight-8 class in p1,p2,p3 factorizes iff the p2^2 coefficient vanishes (then p1 divides it) or the p1 p3 coefficient vanishes (then it is a binary quadratic form in p1^2, p2). Each condition cuts out one ray of multiplicities; see factorizableMultiplicityRays. None of the readings R2/R3 lies on either ray.");

        // ---------- gauge cases ----------
        var one = Poly.Const(Rat.One);
        var ef8 = Poly.Gen("f").Exp(W);
        var efg = Poly.Gen("f").Add(Poly.Gen("g")).Exp(W);
        int gIdx = Gens.Idx("g");
        Poly efgEven = Poly.Zero(), efgOdd = Poly.Zero();
        foreach (var kv in efg.Terms) { if ((kv.Key[gIdx] - '0') % 2 == 0) efgEven.AddTerm(kv.Key, kv.Value); else efgOdd.AddTerm(kv.Key, kv.Value); }
        var glSym = Poly.Const(new Rat(64)); var glAnti = Poly.Zero();
        for (int k = 1; k <= 8; k++) { glSym = glSym.Add(Poly.Gen($"a{k}")); glAnti = glAnti.Add(Poly.Gen($"d{k}")); }

        var gaugeCases = new (string Id, string Treatment, string Description, Poly Sym, Poly Anti)[]
        {
            ("i-trivial", "single-spinor-bundle",
                "No gauge field. One Weyl spinor per half (S itself is the spinor bundle; multiplicity 1).", one, Poly.Zero()),
            ("ii-central-compact-u1", "single-spinor-bundle",
                "Compact centre of U(64,64): acts by the same phase on S+ and S-; a genuine line-bundle twist of the spinor bundle. Root f, charge 1.", ef8, Poly.Zero()),
            ("ii-central-gl1c", "single-spinor-bundle-formal-noncompact",
                "Full centre of GL(64,C): compact root f plus non-compact rescaling exp(s Gamma) with formal root g = -i s (S+ root f+g, S- root f-g). The g-direction is non-compact: formal only.", efgEven, efgOdd),
            ("iii-spin-identified-with-spacetime", "single-spinor-bundle",
                "Spin(7,7) acting on S IS the spacetime spin group (chimeric identification): its curvature is the gravitational curvature already contained in Ahat(R) and tr e^R. Identical to case i.", one, Poly.Zero()),
            ("iii-so14-decoupled-internal", "counterfactual-internal-multiplet",
                "Counterfactual: treat the spin group as an independent internal so(14) with the fermions in (spacetime spinor) x (internal half-spinor 64). Classes q_j, Pfaffian E. This is 64 times the draft's field content.", soSym, soAnti),
            ("iii-so14-decoupled-internal-times-central-u1", "counterfactual-internal-multiplet",
                "As the previous case with the compact central U(1) (root f) added.", soSym.Mul(ef8, W), soAnti.Mul(ef8, W)),
            ("iv-gl64c-cartan", "counterfactual-internal-multiplet",
                "gl(64,C) Cartan element diag(i t_j + s_j) on S+, minus-conjugate-transpose on S- (phase631 convention): S+ roots rho_j = t_j - i s_j, S- roots conj(rho_j). a_k = Re sum rho^k/k!, d_k = i Im sum rho^k/k!. Counterfactual multiplet reading (64 spacetime Weyl spinors per half); d_k = 0 on the compact u(64).", glSym, glAnti),
        };

        var conventions = new (string Id, int Delta, string Description)[]
        {
            ("full-vector-spinor", 0, "zeta is the whole of Omega^1 x S with no gauge invariance: Ahat tr(e^R) ch"),
            ("gauge-fixed-spin-three-halves", -1, "zeta has a local fermionic gauge invariance, ghosts subtracted: Ahat (tr(e^R) - 1) ch"),
            ("gamma-traceless-part-only", 1, "only the irreducible gamma-traceless part of zeta is kept (its gamma-trace, a spin-1/2 field of opposite chirality, is dropped): Ahat (tr(e^R) + 1) ch"),
        };

        var readingRows = new List<Dictionary<string, object>>();
        var verdictSummary = new Dictionary<string, Dictionary<string, string>>();
        bool r1SingleBundleAllZero = true, r2r3AllIrreducible = true, anyUndetermined = false;

        foreach (var gc in gaugeCases)
        {
            foreach (var cv in conventions)
            {
                var gFactor = tr14.Add(Poly.Const(new Rat(cv.Delta)));          // spin-3/2 factor
                var onePlus = ahat8.Mul(one.Add(gFactor), W);                    // Ahat (1 + G)
                var oneMinus = ahat8.Mul(one.Sub(gFactor), W);                   // Ahat (1 - G)
                var readings = new (string Id, Poly P)[]
                {
                    ("R1-non-chiral-dirac-nu-and-zeta", onePlus.Mul(gc.Anti, W).Scale(new Rat(2)).Part(W)),
                    ("R2-nu-in-S-plus-zeta-in-S-minus", oneMinus.Mul(gc.Sym, W).Add(onePlus.Mul(gc.Anti, W)).Part(W)),
                    ("R3-nu-and-zeta-both-in-S-plus", onePlus.Mul(gc.Sym.Add(gc.Anti), W).Part(W)),
                };
                foreach (var (rid, poly) in readings)
                {
                    var (verdict, reason) = Verdict(poly);
                    if (verdict == "undetermined") anyUndetermined = true;
                    if (rid.StartsWith("R1", StringComparison.Ordinal) && gc.Treatment == "single-spinor-bundle" && !poly.IsZero) r1SingleBundleAllZero = false;
                    if (!rid.StartsWith("R1", StringComparison.Ordinal) && verdict != "non-zero, not factorizable") r2r3AllIrreducible = false;
                    var pureGrav = poly.Sector((g, o) => o == 0);
                    var mixed = poly.Sector((g, o) => g > 0 && o > 0);
                    var pureGauge = poly.Sector((g, o) => g == 0);
                    readingRows.Add(new Dictionary<string, object>
                    {
                        ["reading"] = rid,
                        ["gaugeCase"] = gc.Id,
                        ["treatment"] = gc.Treatment,
                        ["spinThreeHalvesConvention"] = cv.Id,
                        ["verdict"] = verdict,
                        ["reason"] = reason,
                        ["pureGravitational"] = pureGrav.ToTable(),
                        ["mixed"] = mixed.ToTable(),
                        ["pureGauge"] = pureGauge.ToTable(),
                    });
                    string key = $"{rid}|{gc.Id}";
                    if (!verdictSummary.TryGetValue(key, out var d)) verdictSummary[key] = d = new Dictionary<string, string>();
                    d[cv.Id] = verdict;
                }
            }
        }

        Check("R04-non-chiral-reading-vanishes-identically-on-single-spinor-bundle", r1SingleBundleAllZero,
            "R1 (Dirac nu and Dirac zeta) gives the zero polynomial for trivial gauge field, compact central U(1) and spin group identified with spacetime, under all three spin-3/2 conventions: the two chiralities carry the same twist and cancel term by term.");
        Check("R05-chiral-readings-nonzero-and-not-factorizable-in-every-case", r2r3AllIrreducible,
            "R2 and R3 are non-zero with non-zero p4 coefficient in all 7 gauge cases x 3 spin-3/2 conventions. p4 has weight 8 and cannot occur in a product of two positive-weight classes, so none is of the form X_k wedge X_(16-k).");
        Check("R06-every-polynomial-classified", !anyUndetermined, "Every computed polynomial received a definite verdict from the implemented exact tests (no case fell through to 'undetermined').");

        // R1 on gl(64,C): pure gauge part equals 2 (15 + delta) d8, i.e. (15+delta) * 2 i Im ch_8 -- the phase631 structure.
        {
            bool ok = true;
            foreach (var cv in conventions)
            {
                var row = readingRows.First(r => (string)r["reading"] == "R1-non-chiral-dirac-nu-and-zeta" && (string)r["gaugeCase"] == "iv-gl64c-cartan" && (string)r["spinThreeHalvesConvention"] == cv.Id);
                var pg = (SortedDictionary<string, string>)row["pureGauge"];
                ok &= pg.Count == 1 && pg.TryGetValue("d8", out var c) && c == (2 * (15 + cv.Delta)).ToString();
            }
            Check("R07-non-chiral-reading-on-gl64c-reproduces-phase631-structure", ok,
                "R1 on the gl(64,C) Cartan (counterfactual multiplet reading): pure gauge part = 2 (15 + delta) d_8 = (15 + delta) * 2i Im ch_8(S+), the phase631 invariant times the component count 1 + 14 + delta; it vanishes on the compact u(64) (d_k = 0) and is not factorizable (d_8 is an independent generator).");
        }

        // ================= signature statement =================
        var signature = new Dictionary<string, object>
        {
            ["lorentzian113"] = "s - t = 12 = 4 mod 8. Weyl spinors exist (64 complex components each); complex conjugation preserves chirality (D = 2 mod 4), so a single-chirality theory is possible and the degree-16 anomaly polynomial is the standard object. The half-spinors are quaternionic (pseudo-real): no Majorana and no Majorana-Weyl condition, only symplectic (pair) reality conditions. A self-dual 7-form field strength exists. (L, high confidence)",
            ["split77"] = "s - t = 0 mod 8. Gamma^2 = +1 with real Gamma; S+ and S- are REAL 64-dimensional representations (Majorana-Weyl exists), mutually dual, each null for the invariant (64,64) form. A single real half-spinor Grassmann field has no first-order kinetic term (the vector lies in the antisymmetric square, check K16); a complex half-spinor does, via the form pairing S+ with S-. (L for the classification, C for the dimension count)",
            ["anomalyNotionInSplitSignature"] = "The standard derivation (Wick rotation to a Euclidean elliptic chiral operator, family index, descent from a (D+2)-form) has no established analogue for signature (7,7): seven time directions, ultrahyperbolic operator, no Hamiltonian or unitarity statement to protect, no index. What survives is algebra: invariant polynomials of so(7,7) and of so(14) coincide after complexification and the descent/consistency construction is signature-blind, so the polynomials below are well-defined FORMAL characteristic-class obstructions (candidate cocycles). Whether a quantisation of a (7,7) theory would generate them, and with what reality properties, is unresolved. (I, U)",
            ["consequenceForVerdicts"] = "Verdicts are stated for the formal polynomial. Read physically they apply to a hypothetical (1,13) or Euclidean theory with the same field representations; for the draft's (7,7) base they are 'formal obstruction present/absent', not 'anomalous/anomaly-free'.",
        };

        // ================= output =================
        int passed = Checks.Count(c => (bool)c["passed"]);
        bool allPassed = passed == Checks.Count;
        string terminalStatus =
            !controlsPassed ? "anomaly-polynomial-audit-completed-controls-failed-results-conditional"
            : !allPassed ? "anomaly-polynomial-audit-completed-result-consistency-check-failed-review-required"
            : "anomaly-polynomial-audit-completed-non-chiral-reading-vanishes-chiral-readings-non-zero-not-factorizable-split-signature-formal-only";

        var verdictRows = verdictSummary.Select(kv => new Dictionary<string, object>
        {
            ["reading"] = kv.Key.Split('|')[0],
            ["gaugeCase"] = kv.Key.Split('|')[1],
            ["verdictBySpinThreeHalvesConvention"] = kv.Value,
        }).ToList();

        var keyCoefficients = new Dictionary<string, object>
        {
            ["basis"] = gravMonos,
            ["spinHalf"] = GravTable(i1),
            ["vectorSpinorFull"] = GravTable(iT),
            ["spinThreeHalvesGaugeFixed"] = GravTable(iGauge),
            ["spinThreeHalvesGammaTraceless"] = GravTable(iTraceless),
            ["selfDualSevenForm"] = GravTable(iA),
            ["p4CoefficientInUnitsOfSpinHalf"] = irreducibleUnits,
            ["readingR2PureGravitationalFullVectorSpinor"] = GravTable(i1.Sub(iT)),
            ["readingR3PureGravitationalFullVectorSpinor"] = GravTable(i1.Add(iT)),
            ["readingR2PureGravitationalGaugeFixed"] = GravTable(i1.Sub(iGauge)),
            ["readingR3PureGravitationalGaugeFixed"] = GravTable(i1.Add(iGauge)),
            ["readingR2PureGravitationalGammaTraceless"] = GravTable(i1.Sub(iTraceless)),
            ["readingR3PureGravitationalGammaTraceless"] = GravTable(i1.Add(iTraceless)),
        };

        var conventionsOut = new Dictionary<string, object>
        {
            ["weight"] = "weight k = 2k-form; anomaly polynomial of a D-dimensional theory = weight (D+2)/2 part; D = 14 -> weight 8 (16-form)",
            ["normalisation"] = "factors of i/(2 pi) absorbed into curvatures; overall sign is the chirality convention (positive chirality = +)",
            ["ahat"] = "Ahat = prod (x_i/2)/sinh(x_i/2), p_j = e_j(x^2)",
            ["lGenus"] = "L = prod x_i/tanh(x_i) (same roots); self-dual form: I_A = -L/8",
            ["spinHalf"] = "I_1/2 = [Ahat(R) ch_r(F)]",
            ["spinThreeHalves"] = "I_3/2 = [Ahat(R) (tr e^R + delta) ch_r(F)], tr over the rank-D tangent bundle (tr 1 = D); delta = 0 full vector-spinor, -1 gauge-fixed (ghost subtraction), +1 gamma-traceless irreducible part",
            ["gaugeCharacter"] = "ch(r+) = A + Dd, ch(r-) = A - Dd; A = n + sum a_k, Dd = sum d_k",
            ["readings"] = "R1 = 2 Ahat (1+G) Dd; R2 = Ahat (1-G) A + Ahat (1+G) Dd; R3 = Ahat (1+G)(A + Dd); G = tr e^R + delta",
        };

        var full = new Dictionary<string, object>
        {
            ["phaseId"] = "phase634-fourteen-dimensional-anomaly-polynomial-audit",
            ["terminalStatus"] = terminalStatus,
            ["auditCompleted"] = true,
            ["promotedPhysicalMassClaimCount"] = 0,
            ["checkCount"] = Checks.Count,
            ["passedCheckCount"] = passed,
            ["controlCount"] = controlCount,
            ["passedControlsInvolvingSpinThreeHalvesPolynomial"] = spinThreeHalvesControls,
            ["checks"] = Checks,
            ["conventions"] = conventionsOut,
            ["gravitationalBuildingBlocksD14"] = keyCoefficients,
            ["pureGravitationalNullSpaceDimensionD14"] = fullNull.Count,
            ["factorizableMultiplicityRays"] = families,
            ["gaugeCases"] = gaugeCases.Select(g => new Dictionary<string, object> { ["id"] = g.Id, ["treatment"] = g.Treatment, ["description"] = g.Description, ["chSymmetricPart"] = g.Sym.ToString(), ["chAntisymmetricPart"] = g.Anti.ToString() }).ToList(),
            ["spinThreeHalvesConventions"] = conventions.Select(c => new Dictionary<string, object> { ["id"] = c.Id, ["delta"] = c.Delta, ["description"] = c.Description }).ToList(),
            ["verdicts"] = verdictRows,
            ["readings"] = readingRows,
            ["signatureStatement"] = signature,
            ["limitations"] = new[]
            {
                "Formal characteristic-class computation; not a statement about a quantised theory. The draft supplies no quantisation.",
                "The anomaly notion has no established meaning in signature (7,7); see signatureStatement.",
                "Only local (perturbative) polynomial data; no global anomalies, no eta-invariant or bordism analysis.",
                "The gamma-traceless convention (delta = +1) is a character identity; that a first-order operator on the gamma-traceless field has exactly this polynomial is an inference.",
                "Gauge cases iii-decoupled and iv are counterfactual multiplet readings: in the draft the group acts on the spinor index itself and a general gl(64,C) connection is not a Clifford connection, so no index theorem applies to it.",
                "Factorizability is decided as an algebraic question in the polynomial ring of independent invariant generators; no cancellation mechanism is proposed or assumed, and the draft gives none.",
            },
        };

        var summary = new Dictionary<string, object>
        {
            ["phaseId"] = full["phaseId"],
            ["terminalStatus"] = terminalStatus,
            ["auditCompleted"] = true,
            ["promotedPhysicalMassClaimCount"] = 0,
            ["checkCount"] = Checks.Count,
            ["passedCheckCount"] = passed,
            ["controlCount"] = controlCount,
            ["passedControlsInvolvingSpinThreeHalvesPolynomial"] = spinThreeHalvesControls,
            ["checks"] = Checks,
            ["gravitationalBuildingBlocksD14"] = keyCoefficients,
            ["pureGravitationalNullSpaceDimensionD14"] = fullNull.Count,
            ["factorizableMultiplicityRays"] = families,
            ["verdicts"] = verdictRows,
            ["signatureStatement"] = signature,
        };

        string outDir = Path.Combine(FindStudyDir(), "output");
        Directory.CreateDirectory(outDir);
        var opts = new JsonSerializerOptions { WriteIndented = true };
        File.WriteAllText(Path.Combine(outDir, "fourteen_dimensional_anomaly_polynomial_audit.json"), JsonSerializer.Serialize(full, opts) + "\n");
        File.WriteAllText(Path.Combine(outDir, "fourteen_dimensional_anomaly_polynomial_audit_summary.json"), JsonSerializer.Serialize(summary, opts) + "\n");

        Console.WriteLine();
        Console.WriteLine("D = 14 pure gravitational coefficients on (p1^4, p1^2 p2, p2^2, p1 p3, p4):");
        Console.WriteLine($"  I_1/2            = {i1}");
        Console.WriteLine($"  I_vector-spinor  = {iT}");
        Console.WriteLine($"  I_A (-L/8)       = {iA}");
        Console.WriteLine($"  p4 units (spin-1/2 = 1): full {irreducibleUnits["vectorSpinorFull"]}, gauge-fixed {irreducibleUnits["spinThreeHalvesGaugeFixed"]}, gamma-traceless {irreducibleUnits["spinThreeHalvesGammaTraceless"]}, self-dual form {irreducibleUnits["selfDualSevenForm"]}");
        Console.WriteLine($"  R2 (full vector-spinor) = {i1.Sub(iT)}");
        Console.WriteLine($"  R3 (full vector-spinor) = {i1.Add(iT)}");
        foreach (var fam in families) Console.WriteLine($"  factorizable ray [{fam["type"]}]: {fam["multiplicitiesSpinHalfVectorSpinorSelfDualForm"]}");
        Console.WriteLine();
        foreach (var v in verdictRows)
        {
            var d = (Dictionary<string, string>)v["verdictBySpinThreeHalvesConvention"];
            string text = d.Values.Distinct().Count() == 1 ? d.Values.First() : string.Join("; ", d.Select(kv => $"{kv.Key}: {kv.Value}"));
            Console.WriteLine($"  {v["reading"],-36} {v["gaugeCase"],-46} {text}");
        }
        Console.WriteLine();
        Console.WriteLine($"terminalStatus: {terminalStatus}");
        Console.WriteLine($"checks: {passed}/{Checks.Count}");
        Console.WriteLine("promotedPhysicalMassClaimCount: 0");
        return 0;
    }

    /// <summary>
    /// Exact verdict for a weight-8 polynomial in the generator ring. All generators are treated as
    /// algebraically independent, which holds for the groups in question at weight 8.
    /// </summary>
    private static (string Verdict, string Reason) Verdict(Poly p)
    {
        if (p.IsZero) return ("vanishes identically", "zero polynomial");
        foreach (var top in new[] { "p4", "a8", "d8", "q4" })
        {
            var c = p.Coefficient(top);
            if (!c.IsZero)
                return ("non-zero, not factorizable", $"coefficient of the weight-8 generator {top} is {c}; a weight-8 generator cannot appear in a product of two positive-weight classes");
        }
        foreach (var lin in new[] { "f", "g", "E", "p1" })
        {
            if (p.DivisibleByGenerator(lin))
                return ("non-zero, factorizable", $"every monomial contains {lin}: polynomial = {lin} times a class of weight {8 - Gens.Table[Gens.Idx(lin)].Weight}");
        }
        return ("undetermined", "no implemented exact test decided this case");
    }

    private static string FindStudyDir()
    {
        const string name = "phase634_fourteen_dimensional_anomaly_polynomial_audit_001";
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir != null)
        {
            if (dir.Name == name) return dir.FullName;
            string candidate = Path.Combine(dir.FullName, "studies", name);
            if (Directory.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (dir.Name == name) return dir.FullName;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("cannot locate study directory");
    }
}
