using System.Numerics;
using P665;
using P666;

namespace P673;

/// <summary>Part D: the chirally projected member with the link switched on.</summary>
public static class PartD
{
    public static readonly long[] TauDistinct = { 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37, 41, 43, 47 };
    static long[] Sum(long[] a, long[] b) => a.Zip(b, (u, v) => u + v).ToArray();
    static readonly BigInteger CTot = BigInteger.Pow(144, 64);

    /// <summary>k (P.P)^13 [ (P.P)^2 + 4 cs W ] on the family x e_p + y e_q, without the constant.</summary>
    static BiPoly Expected(long[] tau, int p, int q, int cs)
    {
        var X = BiPoly.X; var Y = BiPoly.Y;
        var A = (BigInteger)Rep.Eta[p] * X * X; var B = (BigInteger)Rep.Eta[q] * Y * Y; var pp = A + B;
        BigInteger st = 0; foreach (var t in tau) st += t * t;
        var w = (st - tau[p] * tau[p]) * A + (st - tau[q] * tau[q]) * B;
        return pp.Pow(13) * (pp * pp + (BigInteger)(4 * cs) * w);
    }
    public static BigInteger Closed(long[] tau, long[] p, int cs = 1)
    {
        BigInteger pp = Ctx.Dot(p);
        return CTot * BigInteger.Pow(pp, 832) * BigInteger.Pow(pp * pp + 4 * cs * Ctx.W(tau, p), 64);
    }

    public static void Run(Ctx ctx, Dictionary<string, object> tables)
    {
        var rep = ctx.Rep; var r0 = Ctx.Default();
        // ---- D1 pattern and ranks of the zeroth-order operator
        bool okD1 = true; var d1 = new List<string>();
        foreach (var (s, eps) in new[] { (1, 1), (-1, -1) })
        {
            var T = r0.ChiralLink(Ctx.Tau, s);
            var zz = Op.Zeroth(r0, T, eps, 1, true, false, false); var zn = Op.Zeroth(r0, T, eps, 1, false, true, false); var nz = Op.Zeroth(r0, T, eps, 1, false, false, true);
            var full = Op.Zeroth(r0, T, eps);
            string pz = Ctx.HalfPattern(r0, zz), pn = Ctx.HalfPattern(r0, zn), pv = Ctx.HalfPattern(r0, nz);
            int rz = Ctx.RankV(zz), rn = Ctx.RankV(zn), rv = Ctx.RankV(nz), rf = Ctx.RankV(full);
            int zeroCols = 0; bool zeroAreS = true;
            for (int k = 0; k < Op.NV; k++)
            {
                bool zero = true; for (int i = 0; i < Op.NV && zero; i++) if (full[(long)i * Op.NV + k] != 0) zero = false;
                if (zero) { zeroCols++; if (r0.Chi[k % 128] != s) zeroAreS = false; }
            }
            string want1 = s > 0 ? "II->I'" : "I->II'", want2 = s > 0 ? "I->II'" : "II->I'";
            okD1 &= pz == want1 && pv == want1 && pn == want2 && rz == 896 && rn == 64 && rv == 64 && rf == 960 && zeroCols == 960 && zeroAreS;
            d1.Add($"s = {s:+0;-0}, eps_C = {eps:+0;-0}: zeta-zeta block {pz} (rank {rz}), zeta-nu block {pn} (rank {rn}), nu-zeta block {pv} (rank {rv}); whole M^ rank {rf}; {zeroCols} zero columns, all of input chirality s: {zeroAreS} (kernel = all chirality-s inputs zeta_s, nu_s, dimension 960)");
        }
        rep.Check("D1-chiral-zeroth-order-operator-pattern-and-ranks", okD1,
            "EXACT (ranks: sum of exact fraction-free ranks over the blocks of the zero pattern; the exploration and the verifier had them modulo a prime). M^ = M/m for T_a = m tau_a (1 + s Omega^) gamma_a, reading 9.18-literal: E_j += gamma_j^{ab} T_a zeta_b + T_j nu, E_nu += -eps_C T^a zeta_a. " + string.Join(" | ", d1)
            + ". Relative to the halves of the link-off operator the zeta-zeta and nu-zeta blocks point one way and the zeta-nu block the OTHER way: T_s is one-way on S, but M is NOT one-way on the halves.");

        // ---- D2 the determinant identity on the canonical families
        bool okD2 = true; var d2 = new List<string>();
        var cases = new (int p, int q, int s, int eps)[] { (0, 4, 1, 1), (0, 4, 1, -1), (0, 4, -1, 1), (0, 4, -1, -1), (1, 7, 1, 1), (1, 7, -1, -1), (13, 7, 1, 1) };
        foreach (var (p, q, s, eps) in cases)
        {
            var ra = Ctx.Adapted(1, Sum(Ctx.Axis(p), Ctx.Axis(q)));
            var f = new Family(Op.Symbol(ra, Ctx.Axis(p)), Op.Symbol(ra, Ctx.Axis(q)), Op.Zeroth(ra, ra.ChiralLink(Ctx.Tau, s), eps)); f.ComputePolys(ctx.PO);
            bool m = PartsABC.Match(f, Expected(Ctx.Tau, p, q, 1), out var cp, out var cs);
            okD2 &= m && f.NBlocks == 64 && f.MaxBlock == 30 && cp == CTot;
            d2.Add($"x {Rep.Names[p]} + y {Rep.Names[q]}, s = {s:+0;-0}, eps_C = {eps:+0;-0}: {f.NBlocks} blocks of {f.MaxBlock}, each = k (P.P)^13 [(P.P)^2 + 4 W] with k in {{{cs}}}: {m}, product of constants 144^64: {cp == CTot}");
        }
        rep.Check("D2-chiral-determinant-identity-on-canonical-families", okD2,
            "EXACT polynomial identities in (x, y) (each block determinant recovered from its exact values at the 496 integer nodes i + j <= 30; m = 1): with W(P) = 3789 P_h.P_h + 4005 P_f.P_f (P_h on the five legs, P_f on the nine; 3789 = 4*21^2 + 9*15^2, 4005 = 5*21^2 + 8*15^2), EVERY one of the 64 blocks carries (P.P)^13 and ONE quartic factor: " + string.Join(" | ", d2)
            + ". By homogeneity (P -> P/m): det(sigma(P) + m M^) = 144^64 (P.P)^832 [(P.P)^2 + 4 m^2 W(P)]^64 on these families, for both s and both eps_C.");

        // ---- D3 covariance of M under so(1,4) + so(6,3)
        var gens = Ctx.Pairs(Rep.Five).Concat(Ctx.Pairs(Rep.Nine)).ToArray();
        var ms = new List<long[]>();
        foreach (int s in new[] { 1, -1 }) foreach (int eps in new[] { 1, -1 }) ms.Add(Op.Zeroth(r0, r0.ChiralLink(Ctx.Tau, s), eps));
        bool cov = ctx.Covariant(r0, null, ms.ToArray(), gens);
        bool mixedFails = !ctx.Covariant(r0, null, new[] { ms[0] }, new[] { (0, 4) });
        rep.Check("D3-chiral-identity-holds-for-all-momenta", cov && mixedFails && okD2,
            $"EXACT on the 1920-dimensional space: M^ (both s, both eps_C) commutes with all {gens.Length} generators of so(1,4) + so(6,3) (rotations among the five legs and among the nine): {cov}; it does NOT commute with the rotation in the mixed plane (e0, S01): {mixedFails}. With C1, det(sigma(P) + m M^) is invariant under the identity component of SO(1,4) x SO(6,3), hence a polynomial in (P_h.P_h, P_f.P_f, m); the families of D2 cover a Zariski-dense set of values of the two invariants, so the identity of D2 is PROVED for ALL momenta P.");

        // ---- D4 direct exact determinants
        var direct = new (string type, long[] p, int s, int eps)[]
        {
            ("horizontal, P.P > 0", Ctx.Axis(0), 1, 1), ("horizontal, P.P < 0", Ctx.Axis(1), 1, 1), ("trace leg", Ctx.Axis(13, 2), 1, 1), ("nine legs, P.P < 0", Ctx.Axis(4), 1, 1), ("nine legs, P.P > 0", Ctx.Axis(7, 3), 1, 1),
            ("horizontal mixed, support (1,2)", new long[] { 3, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, -2 }, 1, 1),
            ("mixed, support (2,2)", new long[] { 2, 1, 0, 0, 1, 0, 0, 3, 0, 0, 0, 0, 0, 0 }, 1, -1),
            ("mixed, support (3,3)", new long[] { 2, 0, -1, 0, 3, 0, 0, 1, 0, 0, 0, 2, 0, -1 }, -1, 1),
            ("mixed, support (4,4)", new long[] { 1, -2, 0, 1, 0, 4, 0, -1, 2, 0, 1, 0, 0, 2 }, 1, 1),
            ("mixed, support (4,5) [the verifier's 'mixed1']", new long[] { 2, 1, 0, -1, 1, 0, 2, 1, 0, 1, 3, 0, 0, 1 }, 1, 1),
            ("null horizontal", new long[] { 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, 1, 1), ("null mixed", new long[] { 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, 1, 1), ("null mixed, three axes", new long[] { 5, 3, 0, 0, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, -1, -1),
        };
        bool okD4 = true; var rowsOut = new List<object>(); int nonNull = 0, nulls = 0;
        foreach (var (type, p, s, eps) in direct)
        {
            var ra = Ctx.Adapted(1, p);
            var f = new Family(Op.Symbol(ra, p), null, Op.Zeroth(ra, ra.ChiralLink(Ctx.Tau, s), eps));
            var d = f.Det(1, 0, 1, ctx.PO); var claim = Closed(Ctx.Tau, p); long pp = Ctx.Dot(p);
            okD4 &= d == claim && (pp != 0 || d.IsZero); if (pp == 0) nulls++; else nonNull++;
            rowsOut.Add(new Dictionary<string, object> { ["momentum"] = Ctx.MomStr(p), ["type"] = type, ["s"] = s, ["epsC"] = eps, ["pDotP"] = pp, ["pHorizontalSquared"] = Ctx.DotFive(p), ["pFibreSquared"] = Ctx.DotNine(p), ["W"] = Ctx.W(Ctx.Tau, p).ToString(), ["blocks"] = $"{f.NBlocks} x {f.MaxBlock}", ["detEqualsClosedForm"] = d == claim, ["detIsZero"] = d.IsZero, ["decimalDigitsOfDet"] = d.IsZero ? 0 : BigInteger.Abs(d).ToString().Length });
        }
        tables["chiralDirectDeterminants"] = rowsOut;
        rep.Check("D4-chiral-determinant-identity-direct-at-momenta-of-larger-support", okD4,
            $"EXACT, independent of the invariance argument of D3: the determinant of the 1920-dimensional integer matrix sigma(P) + M^ (m = 1) computed as the product of exact block determinants (Chinese remaindering under the Hadamard bound of each block; blocks of dimension 30, 60, 120, 240 and 480) equals 144^64 (P.P)^832 [(P.P)^2 + 4 W(P)]^64 at {nonNull} non-null integer momenta of different types (up to nine non-zero components) and vanishes at {nulls} null momenta.");

        // ---- D5 fourteen distinct coefficients
        bool okD5 = true; var d5 = new List<string>();
        var pairs = new[] { (0, 1), (7, 2), (8, 3), (9, 4), (10, 5), (11, 6), (12, 13) };
        foreach (var (p, q) in pairs)
        {
            var ra = Ctx.Adapted(1, Sum(Ctx.Axis(p), Ctx.Axis(q)));
            var f = new Family(Op.Symbol(ra, Ctx.Axis(p)), Op.Symbol(ra, Ctx.Axis(q)), Op.Zeroth(ra, ra.ChiralLink(TauDistinct, 1), 1)); f.ComputePolys(ctx.PO);
            bool m = PartsABC.Match(f, Expected(TauDistinct, p, q, 1), out var cp, out _);
            okD5 &= m && cp == CTot; d5.Add($"({Rep.Names[p]},{Rep.Names[q]}): {m}");
        }
        var pg = new long[] { 2, 0, -1, 0, 3, 0, 0, 1, 0, 0, 0, 2, 0, -1 };
        {
            var ra = Ctx.Adapted(1, pg); var f = new Family(Op.Symbol(ra, pg), null, Op.Zeroth(ra, ra.ChiralLink(TauDistinct, -1), -1));
            var d = f.Det(1, 0, 1, ctx.PO); okD5 &= d == Closed(TauDistinct, pg);
            d5.Add($"direct at {Ctx.MomStr(pg)} (support (3,3), s = -1, eps_C = -1): {d == Closed(TauDistinct, pg)}");
        }
        rep.Check("D5-general-coefficients-closed-form-of-w", okD5,
            "EXACT on samples (no rotation symmetry is left, so this is NOT proved for all momenta): with fourteen distinct integer coefficients tau = (" + string.Join(",", TauDistinct) + ") the block determinants are k (P.P)^13 [(P.P)^2 + 4 W], W(P) = sum_j (sum_{a != j} tau_a^2) eta_j P_j^2, as polynomials in (x, y) on seven two-axis families covering all fourteen legs: " + string.Join(", ", d5)
            + ". Covariantly, with tau = 4G: (P.P)^2 + 4 m^2 W = (P.P)^2 + (n_E/kappa)^2 4 [tr(G^2) P.P - P.G^2.P], G the Einstein tensor of the background.");

        // ---- D6 what moves, and its direction dependence
        var dA = Closed(Ctx.Tau, Ctx.Axis(0)); var dB = Closed(Ctx.Tau, Ctx.Axis(7));
        bool okD6 = okD2 && dA != dB && Ctx.Dot(Ctx.Axis(0)) == Ctx.Dot(Ctx.Axis(7)) && 4 * 3789 == 15156 && 4 * 4005 == 16020 && 4 * 21 * 21 + 9 * 15 * 15 == 3789 && 5 * 21 * 21 + 8 * 15 * 15 == 4005;
        rep.Check("D6-sixty-four-factors-move-and-the-moved-factor-depends-on-direction", okD6,
            "From D2/D3 (exact). Link off: (P.P)^960. Link on: (P.P)^832 times 64 copies of the quartic Q = (P.P)^2 + 4 m^2 W(P), one per block. For momentum in a single class Q = (P.P)(P.P + 4 alpha m^2) with alpha = 3789 (five legs) or 4005 (nine legs): 4 alpha = 15156 or 16020, so 896 of the 960 light-cone factors stay null and 64 are moved. As a polynomial in the two invariants Q is irreducible (its quadratic part is the square (a + b)^2 and its linear part 4 m^2 (3789 a + 4005 b) is not a multiple of a + b because 3789 != 4005), so for mixed momenta the moved factor cannot be separated from a null one; along any fixed ray P = n p it is n^2 [n^2 (p.p)^2 + 4 m^2 W(p)], i.e. the pencil has the root n = 0 with multiplicity 1792 and 128 roots n^2 = -4 m^2 W(p)/(p.p)^2 (the exploration's characteristic polynomial x^1792 (x^2 + 4W/(p.p)^2)^64). It is NOT a pairing of two null factors into one squared shell: per block one of two null roots moves, the other stays. The moved factor is NOT invariant under the orthogonal group of the (7,7) metric: its shell value depends on the direction of P between the 3789-type and the 4005-type values (e0 and S12 both have P.P = 1 and different determinants: "
            + $"{dA != dB}). Sign: the moved factor vanishes at P.P = -15156 m^2 (horizontal) for formal real momentum with Clifford sign +1, the opposite sign to the plain-link shells of part E; the sign flips with the Clifford sign (D8).");

        // ---- D7 which blocks are needed
        bool okD7 = true; var d7 = new List<object>(); var X = BiPoly.X; var Y = BiPoly.Y;
        foreach (var (s, eps) in new[] { (1, 1), (-1, -1) })
        {
            var ra = Ctx.Adapted(1, Sum(Ctx.Axis(0), Ctx.Axis(4)));
            var s1 = Op.Symbol(ra, Ctx.Axis(0)); var s2 = Op.Symbol(ra, Ctx.Axis(4));
            var T = ra.ChiralLink(Ctx.Tau, s); var To = ra.ChiralLink(Ctx.Tau, -s);
            long[] B(Dense[] t, bool zz, bool zn, bool nz) => Op.Zeroth(ra, t, eps, 1, zz, zn, nz);
            var variants = new (string name, long[] m, bool shell)[]
            {
                ("zeta-zeta alone", B(T, true, false, false), false), ("zeta-nu alone", B(T, false, true, false), false), ("nu-zeta alone", B(T, false, false, true), false),
                ("zeta-zeta + nu-zeta", B(T, true, false, true), false), ("zeta-nu + nu-zeta", B(T, false, true, true), false), ("zeta-zeta + zeta-nu", B(T, true, true, false), true),
                ("all three (9.18 literal)", B(T, true, true, true), true),
                ("pattern of the labels of 9.16, emulation 1 (zeta-nu block taken from the member -s)", Op.Add(B(T, true, false, true), B(To, false, true, false)), false),
                ("pattern of the labels of 9.16, emulation 2 (zeta-zeta and nu-zeta blocks taken from the member -s)", Op.Add(B(To, true, false, true), B(T, false, true, false)), false),
            };
            var pp = X * X - Y * Y; var noShell = pp.Pow(15); var shell = Expected(Ctx.Tau, 0, 4, 1);
            foreach (var (name, m, wantShell) in variants)
            {
                var f = new Family(s1, s2, m); f.ComputePolys(ctx.PO);
                bool isNo = PartsABC.Match(f, noShell, out var c1, out _) && c1 == CTot;
                bool isShell = PartsABC.Match(f, shell, out var c2, out _) && c2 == CTot;
                string pat = Ctx.HalfPattern(ra, m);
                okD7 &= wantShell ? isShell && !isNo : isNo && !isShell;
                if (name.StartsWith("pattern")) okD7 &= pat == "II->I'" || pat == "I->II'";
                d7.Add(new Dictionary<string, object> { ["s"] = s, ["epsC"] = eps, ["zerothOrderBlocksKept"] = name, ["halfPattern"] = pat, ["determinant"] = isShell ? "144^64 (P.P)^832 [(P.P)^2 + 4 W]^64 (moved factor present)" : isNo ? "144^64 (P.P)^960 (no moved factor)" : "OTHER" });
            }
        }
        tables["chiralWhichBlocksAreNeeded"] = d7;
        rep.Check("D7-moved-factor-needs-the-product-of-two-blocks-and-depends-on-the-reading", okD7,
            "EXACT polynomial identities on the family x e0 + y S01 (hence, by the invariance of each block separately, for all momenta), for (s, eps_C) = (+1,+1) and (-1,-1): keeping the zeta-zeta block alone, the zeta-nu block alone, the nu-zeta block alone, zeta-zeta + nu-zeta, or zeta-nu + nu-zeta gives det = 144^64 (P.P)^960 (nothing moves); zeta-zeta + zeta-nu gives the full moved factor, the same as all three. So the moved factor comes ONLY from the product of the zeta-zeta and zeta-nu blocks (through nu). With all three T-blocks oriented the same way on the halves, as the block pattern of the labels printed in eq. 9.16 suggests (two emulations), det = 144^64 (P.P)^960: no moved factor. As the verifier remarked this last statement is trivial: M then maps one input half into the matching output half only, sigma^-1 M maps half II to half I and kills half I, its square vanishes, and det(sigma + M) = det sigma. Whether the chiral member moves anything therefore depends on the reading of the zeta-nu slot: eq. 9.18 literal -> moved factor; block pattern of eq. 9.16 -> none (limit G4).");

        // ---- D8 conventions: Clifford sign, contraction normalisation
        bool okD8 = true; var d8 = new List<string>();
        {
            var pq = Sum(Ctx.Axis(0), Ctx.Axis(4));
            var rm = Ctx.Adapted(-1, pq);
            var f = new Family(Op.Symbol(rm, Ctx.Axis(0)), Op.Symbol(rm, Ctx.Axis(4)), Op.Zeroth(rm, rm.ChiralLink(Ctx.Tau, 1), 1)); f.ComputePolys(ctx.PO);
            bool m = PartsABC.Match(f, Expected(Ctx.Tau, 0, 4, -1), out var cp, out var cs);
            okD8 &= m; d8.Add($"Clifford sign -1 (same coefficients; W is quadratic in them, so their sign is immaterial): blocks = k (P.P)^13 [(P.P)^2 - 4 W]: {m} (k in {{{cs}}}) - the sign of the moved shell value FLIPS");
            var rp = Ctx.Adapted(1, pq);
            foreach (long cn in new long[] { 2, -3 })
            {
                var g = new Family(Op.Symbol(rp, Ctx.Axis(0), cn), Op.Symbol(rp, Ctx.Axis(4), cn), Op.Zeroth(rp, rp.ChiralLink(Ctx.Tau, 1), 1, cn)); g.ComputePolys(ctx.PO);
                bool m2 = PartsABC.Match(g, Expected(Ctx.Tau, 0, 4, 1), out _, out var cs2);
                okD8 &= m2; d8.Add($"contraction normalisation {cn} (the zeta-zeta block of symbol and link multiplied by {cn}): same polynomial up to the constant: {m2} (k in {{{cs2}}})");
            }
        }
        rep.Check("D8-chiral-moved-factor-conventions", okD8,
            "EXACT polynomial identities on x e0 + y S01: " + string.Join(" | ", d8) + ". The moved factor does not depend on s, on eps_C (D2) or on the normalisation of the contraction; its sign depends on the Clifford sign convention.");
    }
}
