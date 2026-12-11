using System.Numerics;
using P665;
using P666;

namespace P673;

/// <summary>Part E: the plain two-way link t_a gamma_a. Part F: the endomorphism spectrum. Part G: limits.</summary>
public static class PartE
{
    static long[] Sum(long[] a, long[] b) => a.Zip(b, (u, v) => u + v).ToArray();
    static readonly BigInteger CTot = BigInteger.Pow(144, 64);
    static BiPoly PP(int p, int q) => (BigInteger)Rep.Eta[p] * BiPoly.X * BiPoly.X + (BigInteger)Rep.Eta[q] * BiPoly.Y * BiPoly.Y;

    public sealed class Structure
    {
        public bool Uniform = true; public Dictionary<long, int> Exponent = new(); public BiPoly? Cofactor; public BigInteger ConstProduct = 1; public int CofactorDegree; public int Blocks, BlockDim;
    }
    /// <summary>Factor every block polynomial of a two-axis family as k * prod_mu (mu^2 - cs P.P)^e_mu * C(a, b) with C primitive
    /// (integer coefficients without common factor, positive coefficient of the top power of a = eta_p x^2); requires all blocks to give the same exponents and the same C (else Uniform = false).</summary>
    public static Structure Analyse(Family f, int p, int q, int cs, IEnumerable<long> mus)
    {
        var st = new Structure { Blocks = f.NBlocks, BlockDim = f.MaxBlock }; var pp = PP(p, q); bool first = true;
        foreach (var (pl, mult) in f.Distinct())
        {
            var cur = pl; var ex = new Dictionary<long, int>();
            foreach (long mu in mus.Distinct()) { var (e, rest) = cur.DivideOut((BigInteger)(mu * mu) - (BigInteger)cs * pp); ex[mu] = e; cur = rest; }
            int deg = cur.Deg; BiPoly? c = null; BigInteger k = 0;
            var sq = cur.ToSquares(Rep.Eta[p], Rep.Eta[q]);
            if (sq is not null && !sq.IsZero)
            {
                k = sq.Content(); if (sq.T.TryGetValue((deg / 2, 0), out var lead) && lead.Sign < 0) k = -k;
                c = sq.DivideExact(BiPoly.Const(k));
            }
            if (c is null) { st.Uniform = false; continue; }
            st.ConstProduct *= BigInteger.Pow(k, mult);
            if (first) { st.Exponent = ex; st.Cofactor = c; st.CofactorDegree = deg / 2; first = false; }
            else if (!c.Equals(st.Cofactor) || !ex.OrderBy(x => x.Key).SequenceEqual(st.Exponent.OrderBy(x => x.Key))) st.Uniform = false;
        }
        return st;
    }
    static Family Fam(Ctx ctx, int cs, int p, int q, long[] t, int eps, long cnorm = 1)
    {
        var ra = Ctx.Adapted(cs, Sum(Ctx.Axis(p), Ctx.Axis(q)));
        var f = new Family(Op.Symbol(ra, Ctx.Axis(p), cnorm), Op.Symbol(ra, Ctx.Axis(q), cnorm), Op.Zeroth(ra, ra.PlainLink(t), eps, cnorm)); f.ComputePolys(ctx.PO);
        return f;
    }
    /// <summary>z-polynomial of the cofactor along a direction with invariants (a0, b0): C(z a0/(a0+b0), z b0/(a0+b0)), monic.</summary>
    static UPoly Along(BiPoly c, long a0, long b0)
    {
        Q fa = Q.F(a0, a0 + b0), fb = Q.F(b0, a0 + b0); var co = new Q[c.Deg + 1];
        foreach (var (k, v) in c.T) co[k.i + k.j] += new Q(v, 1) * fa.Pow(k.i) * fb.Pow(k.j);
        return new UPoly(co);
    }
    static string PS(UPoly p, string v = "z")
    {
        var parts = new List<string>();
        for (int i = p.Deg; i >= 0; i--)
        {
            var c = p.C[i]; if (c.IsZero) continue;
            string mag = (c.Sign < 0 ? -c : c).ToString(); string mono = i == 0 ? "" : i == 1 ? v : $"{v}^{i}";
            string body = i == 0 ? mag : mag == "1" ? mono : $"{mag} {mono}";
            parts.Add((parts.Count == 0 ? (c.Sign < 0 ? "-" : "") : (c.Sign < 0 ? " - " : " + ")) + body);
        }
        return parts.Count == 0 ? "0" : string.Concat(parts);
    }

    public static void Run(Ctx ctx, Dictionary<string, object> tables, int linkSignAtCliffordMinus)
    {
        var rep = ctx.Rep; long[] tau = Ctx.Tau; const long M5 = 198, M9 = 210;
        // ---- E1 the leg-by-leg reduction as an exact identity
        bool okE1 = true; int n1 = 0;
        foreach (var (cs, cn, eps) in new[] { (1, 1L, 1), (1, 1L, -1), (-1, 1L, 1), (1, 2L, 1), (1, -3L, -1) })
        {
            var r = Ctx.Default(cs);
            for (int c = 0; c < 14; c++)
            {
                var a1 = Op.Symbol(r, Ctx.Axis(c), cn); okE1 &= Op.Same(a1, Ctx.Reduced(r, Ctx.Axis(c), new long[14], eps, cn));
                var a2 = Op.Zeroth(r, r.PlainLink(Ctx.Axis(c)), eps, cn); okE1 &= Op.Same(a2, Ctx.Reduced(r, new long[14], Ctx.Axis(c), eps, cn)); n1 += 2;
            }
        }
        // Pslash^2 = cs P.P, hence (Pslash + mu)(Pslash - mu) = cs P.P - mu^2 and det_S(Pslash + mu) = (mu^2 - cs P.P)^64
        bool okSlash = true; var dets = new List<string>();
        foreach (int cs in new[] { 1, -1 })
        {
            var r = Ctx.Default(cs);
            for (int a = 0; a < 14; a++) for (int b = a; b < 14; b++) { var x = r.Up[a] * r.Up[b]; var y = r.Up[b] * r.Up[a]; okSlash &= a == b ? x.IsScalar(cs * Rep.Eta[a]) : x.Same(y.Scaled(-1)); }
            var p = new long[] { 2, 1, 0, -1, 1, 0, 2, 1, 0, 1, 3, 0, 0, 1 }; long mu = 5;
            var ps = new Dense(); for (int a = 0; a < 14; a++) if (p[a] != 0) ps.AddMono(r.Up[a], p[a]);
            ps.AddScaled(Rep.Scalar(1), mu);
            var m = new long[128, 128]; for (int i = 0; i < 128; i++) for (int k = 0; k < 128; k++) m[i, k] = ps.V[i * 128 + k];
            var d = Mod.DetExact(m, 1); var claim = BigInteger.Pow(mu * mu - cs * Ctx.Dot(p), 64);
            okSlash &= d == claim; dets.Add($"Clifford sign {cs:+0;-0}: det_S(Pslash + 5) at P.P = {Ctx.Dot(p)} equals (25 - cs P.P)^64: {d == claim}");
        }
        rep.Check("E1-plain-link-leg-by-leg-reduction", okE1 && okSlash,
            $"EXACT identity of 1920-dimensional integer matrices, checked on a basis of the momenta and of the coefficients ({n1} matrix comparisons over 5 combinations of Clifford sign, contraction normalisation and eps_C; the operator is linear in (P, t), so this is a PROOF for all P and all t): with c1 = sum_b gamma^b zeta_b, c2 = sum_b t_b gamma^b zeta_b, c3 = P.zeta, Pslash = P_a gamma^a, s1 = sum_a t_a, mu_j = s1 - 2 t_j,  E_j = cnorm[(Pslash + mu_j) zeta_j + (gamma_j Pslash - P_j - (s1 - t_j) gamma_j) c1 + gamma_j c2 - cs gamma_j c3] + (P_j + t_j gamma_j) nu,  E_nu = c3 - eps_C cs c2: {okE1}. Hence on the subspace nu = 0, gamma^b zeta_b = 0, sum t_b gamma^b zeta_b = 0, P.zeta = 0 the operator is (Pslash + mu_j) zeta_j leg by leg. (gamma^a)^2 = cs eta_a and anticommutation: {okSlash}, so (Pslash + mu)(Pslash - mu) = cs P.P - mu^2 and det_S(Pslash + mu) = (mu^2 - cs P.P)^64 ({string.Join("; ", dets)}). When t takes one value on a class of legs, zeta supported on that class with gamma^b zeta_b = 0 and P.zeta = 0 makes c2 vanish too, and (Pslash + mu_class) zeta_j = 0 has solutions exactly on cs P.P = mu_class^2: momentum-independent shell values mu_5 = sum tau - 2 tau_h = 198 and mu_9 = sum tau - 2 tau_f = 210 (units m).");

        // ---- E2 block polynomials on canonical families
        var fams = new Dictionary<(int p, int q, int eps), Structure>(); bool okE2 = true; var e2 = new List<string>();
        foreach (var (p, q) in new[] { (0, 4), (1, 7), (13, 7) })
            foreach (int eps in new[] { 1, -1 })
            {
                var st = Analyse(Fam(ctx, 1, p, q, tau, eps), p, q, 1, new[] { M5, M9 }); fams[(p, q, eps)] = st;
                bool good = st.Uniform && st.Blocks == 64 && st.BlockDim == 30 && st.Exponent[M5] == 3 && st.Exponent[M9] == 7 && st.CofactorDegree == 5 && st.ConstProduct == CTot;
                okE2 &= good; e2.Add($"x {Rep.Names[p]} + y {Rep.Names[q]}, eps_C = {eps:+0;-0}: {good}");
            }
        var Cp = fams[(0, 4, 1)].Cofactor!; var Cm = fams[(0, 4, -1)].Cofactor!;
        bool same = Cp.Equals(fams[(1, 7, 1)].Cofactor) && Cm.Equals(fams[(1, 7, -1)].Cofactor) && Cp.Equals(fams[(13, 7, 1)].Cofactor) && Cm.Equals(fams[(13, 7, -1)].Cofactor);
        var r0 = Ctx.Default();
        var gens = Ctx.Pairs(Rep.Five).Concat(Ctx.Pairs(Rep.Nine)).ToArray();
        bool cov = ctx.Covariant(r0, null, new[] { Op.Zeroth(r0, r0.PlainLink(tau), 1), Op.Zeroth(r0, r0.PlainLink(tau), -1) }, gens);
        tables["plainLinkCofactor"] = new Dictionary<string, object>
        {
            ["meaning"] = "det(sigma(P) + m M^) = 144^64 [ (198^2 m^2 - P.P)^3 (210^2 m^2 - P.P)^7 C(a, b) ]^64 at m = 1, a = P_h.P_h (five legs), b = P_f.P_f (nine legs), Clifford sign +1; C is homogeneous of degree 5 when m^2 is given weight 1",
            ["epsCPlus"] = Cp.Str("a", "b"), ["epsCMinus"] = Cm.Str("a", "b"),
        };
        rep.Check("E2-plain-link-determinant-in-closed-form", okE2 && same && cov,
            $"EXACT polynomial identities in (x, y) on three two-axis families and both eps_C: each of the 64 blocks of dimension 30 equals k (198^2 - P.P)^3 (210^2 - P.P)^7 C(a, b) with a polynomial C of degree 5 in (a, b) = (P_h.P_h, P_f.P_f), monic in a, and the constants multiply to 144^64: " + string.Join(" | ", e2) + $". The cofactor C found on the three families is the SAME polynomial in (a, b) for each eps_C: {same} (C_+ has {Cp.T.Count} terms, C_- {Cm.T.Count}; both are recorded in the output). M^ commutes with all {gens.Length} generators of so(1,4) + so(6,3) on the 1920-dimensional space: {cov}; so, as in D3, PROVED for all momenta: det(sigma(P) + m M^) = 144^64 [(198^2 m^2 - P.P)^3 (210^2 m^2 - P.P)^7 C(P_h.P_h, P_f.P_f; m)]^64. The two shell factors do not depend on eps_C; the cofactor does.");

        // ---- E3 multiplicities
        var va = BiPoly.X; var vb = BiPoly.Y; bool okE3 = true; var e3 = new List<string>(); var rowsMult = new List<object>();
        foreach (var (eps, C) in new[] { (1, Cp), (-1, Cm) })
        {
            bool notDiv = C.DivideExact((BigInteger)(M5 * M5) - (va + vb)) is null && C.DivideExact((BigInteger)(M9 * M9) - (va + vb)) is null;
            var ca0 = C.Compose(va, BiPoly.Const(0)).AsUnivariateInFirst()!; var c0b = C.Compose(BiPoly.Const(0), vb).AsUnivariateInSecond()!;
            var d9 = UPoly.DivRem(ca0, Ctx.U(-M9 * M9, 1)); var d5 = UPoly.DivRem(c0b, Ctx.U(-M5 * M5, 1));
            bool once9 = d9.Rem.IsZero && !d9.Quo.Eval((Q)(M9 * M9)).IsZero && !ca0.Eval((Q)(M5 * M5)).IsZero;
            bool once5 = d5.Rem.IsZero && !d5.Quo.Eval((Q)(M5 * M5)).IsZero && !c0b.Eval((Q)(M9 * M9)).IsZero;
            // restriction of the cofactor to the two shells
            var r9 = C.Compose((BigInteger)(M9 * M9) - vb, vb).AsUnivariateInSecond()!;       // C on P.P = 210^2 as a function of b
            var r5 = C.Compose(va, (BigInteger)(M5 * M5) - va).AsUnivariateInFirst()!;        // C on P.P = 198^2 as a function of a
            int z9 = 0; while (z9 <= r9.Deg && r9.C[z9].IsZero) z9++; int z5 = 0; while (z5 <= r5.Deg && r5.C[z5].IsZero) z5++;
            var rest9 = new UPoly(r9.C.Skip(z9)); var rest5 = new UPoly(r5.C.Skip(z5));
            var rc9 = rest9.RootCounts(); var rc5 = rest5.RootCounts();
            okE3 &= notDiv && once9 && once5 && z9 == 1 && z5 == 1 && (eps > 0 ? rest9.Deg == 0 && rest5.Deg == 0 : rest9.Deg == 1 && rest5.Deg == 1);
            string extra9 = rest9.Deg == 1 ? $" (root b = {-rest9.C[0] / rest9.C[1]}, i.e. P_h.P_h = {(Q)(M9 * M9) + rest9.C[0] / rest9.C[1]})" : "", extra5 = rest5.Deg == 1 ? $" (root a = {-rest5.C[0] / rest5.C[1]}, i.e. P_f.P_f = {(Q)(M5 * M5) + rest5.C[0] / rest5.C[1]})" : "";
            e3.Add($"eps_C = {eps:+0;-0}: C not divisible by either shell factor: {notDiv}; C(a, 0) = (a - 210^2) Q_h(a) exactly once: {once9}; C(0, b) = (b - 198^2) Q_f(b) exactly once: {once5}; restricted to the shell P.P = 210^2 the cofactor is b^{z9} times a polynomial of degree {rest9.Deg} with {rc9.Pos + rc9.Neg} further real roots in b{extra9}; restricted to P.P = 198^2 it is a^{z5} times a polynomial of degree {rest5.Deg} with {rc5.Pos + rc5.Neg} further real roots in a{extra5}");
            rowsMult.Add(new Dictionary<string, object> { ["epsC"] = eps, ["cofactorOn210ShellAsPolynomialInB"] = PS(r9, "b"), ["cofactorOn198ShellAsPolynomialInA"] = PS(r5, "a"), ["furtherRealRootsOn210Shell"] = rc9.Pos + rc9.Neg, ["furtherRealRootsOn198Shell"] = rc5.Pos + rc5.Neg });
        }
        tables["plainLinkShellMultiplicityLoci"] = rowsMult;
        rep.Check("E3-plain-link-shell-multiplicities", okE3 && okE2,
            "EXACT, from the closed form of E2 (roots counted in the pencil parameter n of det(n sigma(p) - M^), i.e. z = n^2 p.p; each power of a shell factor is two roots; 64 blocks): at generic momentum (both invariants non-zero) the shell z = 198^2 has 2*3*64 = 384 roots and z = 210^2 has 2*7*64 = 896, together 1280 of 1920; when P_f.P_f = 0 the cofactor supplies one more factor of the 210-shell (1024, total 1408) and when P_h.P_h = 0 one more of the 198-shell (512 + 896 = 1408). " + string.Join(" | ", e3)
            + ". The exploration's '1408' therefore belongs to single-class (or class-null) momenta only; the verifier's correction (1280 at generic mixed momentum) is confirmed. REFINEMENT found by this port: for eps_C = +1 the two loci P_f.P_f = 0 and P_h.P_h = 0 are the ONLY ones where a shell gains multiplicity; for eps_C = -1 there is on each shell exactly ONE further value of the invariants (listed above, both invariants non-zero, real momenta of the (7,7) metric exist for it) where the cofactor vanishes on the shell and the multiplicity also rises by 128. Neither source reported this.");

        // ---- E4 the cofactor: horizontal and fibre quartics, mixed quintics, exact root types
        bool okE4 = true; var rowsCo = new List<object>();
        var expectH = new Dictionary<int, UPoly> { [1] = Ctx.UBig(BigInteger.Parse("61478144640000"), BigInteger.Parse("646386731100"), 1733961249, -83970, 1), [-1] = Ctx.UBig(BigInteger.Parse("61478144640000"), BigInteger.Parse("-565816630500"), 1216937601, -68814, 1) };
        var expectF = new Dictionary<int, UPoly> { [1] = Ctx.UBig(BigInteger.Parse("69155856000000"), BigInteger.Parse("689008477500"), 1713674025, -83514, 1), [-1] = Ctx.UBig(BigInteger.Parse("69155856000000"), BigInteger.Parse("-720304042500"), 1173285225, -67494, 1) };
        var summary = new List<string>(); var negPairs = new List<string>();
        foreach (var (eps, C) in new[] { (1, Cp), (-1, Cm) })
        {
            var qh = UPoly.DivRem(C.Compose(va, BiPoly.Const(0)).AsUnivariateInFirst()!, Ctx.U(-M9 * M9, 1)).Quo;
            var qf = UPoly.DivRem(C.Compose(BiPoly.Const(0), vb).AsUnivariateInSecond()!, Ctx.U(-M5 * M5, 1)).Quo;
            okE4 &= qh.Same(expectH[eps]) && qf.Same(expectF[eps]);
            var ch = qh.RootCounts(); var cf = qf.RootCounts();
            okE4 &= ch.NonReal == 2 && cf.NonReal == 2 && ch.MaxMult == 1 && cf.MaxMult == 1;
            rowsCo.Add(new Dictionary<string, object> { ["epsC"] = eps, ["direction"] = "horizontal or trace leg (P_f.P_f = 0)", ["polynomialInZ"] = PS(qh), ["degree"] = 4, ["roots"] = Ctx.RootStr(qh) });
            rowsCo.Add(new Dictionary<string, object> { ["epsC"] = eps, ["direction"] = "nine legs (P_h.P_h = 0)", ["polynomialInZ"] = PS(qf), ["degree"] = 4, ["roots"] = Ctx.RootStr(qf) });
            summary.Add($"eps_C = {eps:+0;-0}: horizontal quartic {PS(qh)}: {Ctx.RootStr(qh)}; nine-leg quartic {PS(qf)}: {Ctx.RootStr(qf)}");
            foreach (var (a0, b0, name) in new[] { (1L, 6L, "the verifier's 'mixed1' (a, b) = (1, 6)"), (-17L, -1L, "the verifier's 'mixed2' (a, b) = (-17, -1)"), (1L, -4L, "e0 + 2 S01"), (-1L, 4L, "e1 + 2 S12"), (4L, 1L, "2 e0 + S12") })
            {
                var cz = Along(C, a0, b0); var rc = cz.RootCounts();
                okE4 &= cz.Deg == 5 && cz.Lead == Q.One && rc.Pos == 3 && rc.NonReal + rc.Neg == 2 && rc.MaxMult == 1; if (rc.Neg == 2) negPairs.Add($"{name}, eps_C = {eps:+0;-0}");
                rowsCo.Add(new Dictionary<string, object> { ["epsC"] = eps, ["direction"] = name, ["polynomialInZ"] = PS(cz), ["degree"] = 5, ["roots"] = Ctx.RootStr(cz) });
            }
        }
        // comparison with the verifier's reconstructed quintic at 'mixed1', eps_C = +1
        var vq = new UPoly(new[] { new Q(BigInteger.Parse("-2711186178624000000"), 1), new Q(BigInteger.Parse("-190100571672330000"), 7), new Q(BigInteger.Parse("-474784512341400"), 7), new Q(BigInteger.Parse("35363579535"), 7), Q.F(-864378, 7), Q.One });
        bool agreeV = Along(Cp, 1, 6).Same(vq);
        tables["plainLinkCofactorByDirection"] = rowsCo;
        rep.Check("E4-plain-link-cofactor-polynomials-and-root-types", okE4 && agreeV,
            "EXACT (z = n^2 p.p; real roots counted by Sturm sequences): " + string.Join(" | ", summary) + $". Both quartics equal the polynomials reported by exploration and verifier digit for digit. At mixed directions the cofactor is a quintic in z (five directions per eps_C in the output table): three simple positive real roots and EITHER a non-real pair OR two negative real roots (negative pair at: " + (negPairs.Count == 0 ? "none of the sampled directions" : string.Join("; ", negPairs)) + $"). At the verifier's direction 'mixed1' the exact quintic equals the one the verifier obtained by rational reconstruction from four primes (flagged there as uncertain): {agreeV}. Consequence (limit G6), exact counts: at single-class momentum 512 of the 1920 roots (4/15) belong to the cofactor and 256 (2/15) are non-real; at generic mixed momentum 640 (1/3) belong to the cofactor and 256 (2/15) are non-real or of the opposite sign. The summary phrase 'a quarter of the roots are complex or of opposite sign' is recorded as a WORDING correction: the exact share of non-real or opposite-sign roots is 2/15 at every direction examined; about a quarter (4/15) is the share of the cofactor as a whole at single-class momentum.");

        // ---- E5 direct determinants
        BigInteger Closed(BiPoly C, long[] p) { BigInteger pp = Ctx.Dot(p); return CTot * BigInteger.Pow(BigInteger.Pow(M5 * M5 - pp, 3) * BigInteger.Pow(M9 * M9 - pp, 7) * C.Eval(Ctx.DotFive(p), Ctx.DotNine(p)), 64); }
        var direct = new (string type, long[] p, int eps)[]
        {
            ("horizontal", Ctx.Axis(0), 1), ("horizontal", Ctx.Axis(1), -1), ("trace leg", Ctx.Axis(13), 1), ("nine legs", Ctx.Axis(4), 1), ("nine legs", Ctx.Axis(7), -1),
            ("horizontal mixed, support (1,2)", new long[] { 3, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, -2 }, 1),
            ("fibre part null, non-zero [the verifier's 'mixed3']", new long[] { 1, 0, 0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0 }, 1),
            ("mixed, support (2,2)", new long[] { 2, 1, 0, 0, 1, 0, 0, 3, 0, 0, 0, 0, 0, 0 }, -1),
            ("mixed, support (3,3)", new long[] { 2, 0, -1, 0, 3, 0, 0, 1, 0, 0, 0, 2, 0, -1 }, 1),
            ("mixed, support (4,5) [the verifier's 'mixed1']", new long[] { 2, 1, 0, -1, 1, 0, 2, 1, 0, 1, 3, 0, 0, 1 }, 1),
            ("on the 198-shell: 198 e0", Ctx.Axis(0, 198), 1), ("on the 210-shell: 210 S12", Ctx.Axis(7, 210), 1), ("null", new long[] { 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, 1),
        };
        bool okE5 = true; var rowsD = new List<object>();
        foreach (var (type, p, eps) in direct)
        {
            var ra = Ctx.Adapted(1, p); var f = new Family(Op.Symbol(ra, p), null, Op.Zeroth(ra, ra.PlainLink(tau), eps));
            var d = f.Det(1, 0, 1, ctx.PO); var claim = Closed(eps > 0 ? Cp : Cm, p);
            okE5 &= d == claim;
            rowsD.Add(new Dictionary<string, object> { ["momentum"] = Ctx.MomStr(p), ["type"] = type, ["epsC"] = eps, ["pDotP"] = Ctx.Dot(p), ["pHorizontalSquared"] = Ctx.DotFive(p), ["pFibreSquared"] = Ctx.DotNine(p), ["blocks"] = $"{f.NBlocks} x {f.MaxBlock}", ["detEqualsClosedForm"] = d == claim, ["detIsZero"] = d.IsZero });
        }
        var mZero = Closed(Cp, new long[14]);
        okE5 &= !mZero.IsZero && !Closed(Cm, new long[14]).IsZero && !Closed(Cp, new long[] { 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0 }).IsZero;
        tables["plainLinkDirectDeterminants"] = rowsD;
        rep.Check("E5-plain-link-direct-determinants-and-invertibility", okE5,
            $"EXACT, independent of the invariance argument: the determinant of the 1920-dimensional integer matrix sigma(P) + M^ equals the closed form of E2 at {direct.Length} integer momenta (single axes, supports up to (4,5), a momentum whose fibre part is null but non-zero, two momenta on the shells where it vanishes, and a null momentum where it does NOT vanish). det M^ = closed form at P = 0 is non-zero for both eps_C, so M^ is invertible and, with C2, sigma^-1 M^ is invertible at every non-null momentum: all 1920 roots of the pencil are non-zero (nothing stays on the null cone, unlike the chiral member).");

        // ---- E6 invariance table
        bool okE6 = true; var inv = new List<object>();
        void Row(string what, bool survives, string detail, bool passed) { okE6 &= passed; inv.Add(new Dictionary<string, object> { ["change"] = what, ["shellRatio33To35Survives"] = survives, ["found"] = detail, ["checkPassed"] = passed }); }
        {
            // Clifford sign: link coefficient sign recomputed in A2
            var tm = tau.Select(v => -linkSignAtCliffordMinus * v).ToArray();     // T_j = -(n_E/kappa) E3A(F_B)_j
            foreach (int eps in new[] { 1, -1 })
            {
                var st = Analyse(Fam(ctx, -1, 0, 4, tm, eps), 0, 4, -1, new[] { M5, M9 });
                var flipP = Cp.Compose(-va, -vb); var flipM = Cm.Compose(-va, -vb);
                bool isP = st.Cofactor is not null && (-st.Cofactor).Equals(flipP), isM = st.Cofactor is not null && (-st.Cofactor).Equals(flipM);
                bool good = st.Uniform && st.Exponent[M5] == 3 && st.Exponent[M9] == 7 && (isP || isM);
                Row($"Clifford sign -1, eps_C = {eps:+0;-0}", true, $"shell factors (198^2 + P.P)^3 (210^2 + P.P)^7: every shell value changes sign, the ratio is unchanged; cofactor = C_{(isP ? "+" : isM ? "-" : "?")}(-a, -b) up to sign; link coefficients recomputed for this sign in A2: T_j = {(linkSignAtCliffordMinus > 0 ? "-" : "+")}(n_E/kappa) G_j Gamma_j", good);
            }
            var s2 = Analyse(Fam(ctx, 1, 0, 4, tau, 1, 2), 0, 4, 1, new[] { M5, M9 });
            Row("contraction normalisation 2 (zeta-zeta block of symbol and link doubled), eps_C = +1", true, $"same shell exponents (3, 7) and the same cofactor C_+: {s2.Cofactor?.Equals(Cp)}", s2.Uniform && s2.Exponent[M5] == 3 && s2.Exponent[M9] == 7 && s2.Cofactor!.Equals(Cp));
            var s3 = Analyse(Fam(ctx, 1, 0, 4, tau, -1, -3), 0, 4, 1, new[] { M5, M9 });
            Row("contraction normalisation -3, eps_C = -1", true, $"same shell exponents (3, 7) and the same cofactor C_-: {s3.Cofactor?.Equals(Cm)}", s3.Uniform && s3.Exponent[M5] == 3 && s3.Exponent[M9] == 7 && s3.Cofactor!.Equals(Cm));
            Row("eps_C", true, "E2: the shell factors are the same for eps_C = +1 and -1; only the cofactor changes", okE2);
            Row("L (fibre scale)", true, "PROVED by homogeneity, not computed at another L: all curvatures, hence all t_a, scale by the same power of L, and mu_5, mu_9 are linear in t (E1), so mu_5/mu_9 is unchanged", true);
            foreach (var (lam, th, tf) in new[] { ("1/3", 18L, 10L), ("1", 33L, 25L), ("1/5", 30L, 30L) })
            {
                var t = Enumerable.Range(0, 14).Select(x => Rep.Five.Contains(x) ? th : tf).ToArray(); long m5 = 3 * th + 9 * tf, m9 = 5 * th + 7 * tf;
                var st = Analyse(Fam(ctx, 1, 0, 4, t, 1), 0, 4, 1, new[] { m5, m9 });
                bool good = th == tf ? st.Uniform && st.Exponent[m5] == 12 : st.Uniform && st.Exponent[m5] == 3 && st.Exponent[m9] == 7;
                Row($"fibre parameter {lam} (coefficients proportional to ({th}, {tf}) by A4)", false, th == tf ? $"one shell only, (mu^2 - P.P)^{st.Exponent[m5]} per block with mu = {m5}: ratio 1" : $"shells at {m5}^2 and {m9}^2 with exponents ({st.Exponent[m5]}, {st.Exponent[m9]}): ratio {Q.F(m5, m9)} instead of 33/35", good);
            }
        }
        tables["plainLinkInvarianceTable"] = inv;
        rep.Check("E6-shell-ratio-invariance-table", okE6,
            "EXACT polynomial identities on the family x e0 + y S01 for each row (table in the output): the shell ratio of the construction 198 : 210 = 33 : 35 = (3 G_h + 9 G_f)/(5 G_h + 7 G_f) survives the Clifford sign convention (all shell values flip sign together), eps_C, the normalisation of the contraction and L; it does NOT survive a change of the fibre parameter (9/10 at 1/3, 81/85 at 1, a single shell at 1/5), and not finite kappa (E7).");

        // ---- E7 dependence on the degeneracy of the coefficients
        bool okE7 = true; var deg = new List<object>();
        {
            var t3 = Enumerable.Range(0, 14).Select(x => x == 13 ? 23L : x < 4 ? 19L : 13L).ToArray();          // horizontal 19, trace 23, traceless 13
            long s1 = t3.Sum(); long mh = s1 - 38, mt = s1 - 46, mf = s1 - 26;
            foreach (var (p, q) in new[] { (0, 4), (13, 7) })
            {
                var st = Analyse(Fam(ctx, 1, p, q, t3, 1), p, q, 1, new[] { mh, mt, mf });
                bool good = st.Uniform && st.Exponent[mt] == 0 && st.Exponent[mf] == 7 && st.Exponent[mh] == (p == 0 ? 2 : 3);
                okE7 &= good;
                deg.Add(new Dictionary<string, object> { ["coefficients"] = "three values: horizontal 19, trace 23, traceless fibre 13", ["family"] = $"x {Rep.Names[p]} + y {Rep.Names[q]}", ["shellExponentsPerBlock"] = $"horizontal mu = {mh}: {st.Exponent[mh]}; trace mu = {mt}: {st.Exponent[mt]}; traceless mu = {mf}: {st.Exponent[mf]}", ["cofactorDegreeInTheInvariants"] = st.CofactorDegree, ["checkPassed"] = good });
            }
            var tg = PartD.TauDistinct; long sg = tg.Sum();
            var sd = Analyse(Fam(ctx, 1, 0, 4, tg, 1), 0, 4, 1, tg.Select(v => sg - 2 * v));
            bool none = sd.Exponent.Values.All(e => e == 0) && sd.CofactorDegree == 15; okE7 &= none;
            deg.Add(new Dictionary<string, object> { ["coefficients"] = "fourteen distinct values (" + string.Join(",", tg) + ")", ["family"] = "x e0 + y S01", ["shellExponentsPerBlock"] = "0 for each of the fourteen candidates mu_j = sum t - 2 t_j", ["cofactorDegreeInTheInvariants"] = sd.CofactorDegree, ["checkPassed"] = none });
            var tu = Enumerable.Repeat(7L, 14).ToArray();
            var su = Analyse(Fam(ctx, 1, 0, 4, tu, 1), 0, 4, 1, new[] { 84L });
            bool one = su.Uniform && su.Exponent[84] == 12 && su.CofactorDegree == 3; okE7 &= one;
            deg.Add(new Dictionary<string, object> { ["coefficients"] = "uniform value 7", ["family"] = "x e0 + y S01", ["shellExponentsPerBlock"] = $"mu = 84: {su.Exponent[84]}", ["cofactorDegreeInTheInvariants"] = su.CofactorDegree, ["checkPassed"] = one });
        }
        tables["plainLinkDegeneracyTable"] = deg;
        rep.Check("E7-exact-shells-need-degenerate-coefficients", okE7,
            "EXACT polynomial identities (table in the output): with THREE distinct coefficients (horizontal, trace, traceless: the situation of the true root at finite kappa, limit G5) the shell of the trace leg is absent, the horizontal shell keeps exponent 2 per block instead of 3 at momentum with a horizontal component (3 when the horizontal part vanishes), the traceless one keeps 7; with fourteen distinct coefficients NO factor (mu_j^2 - P.P) divides the determinant (no exact momentum-independent shell at all; the cofactor is then the whole block determinant, of degree 15 in the two invariants of that family, not factored here); with a uniform coefficient there is one shell with exponent 12. The two exact shells of E2 are a consequence of the two-valued degeneracy of the leading-order coefficients, which holds at leading order in 1/kappa only.");
    }

    public static void RunF(Ctx ctx, Dictionary<string, object> tables)
    {
        var rep = ctx.Rep; var r0 = Ctx.Default(); var id = new long[(long)Op.NV * Op.NV]; for (int i = 0; i < Op.NV; i++) id[(long)i * Op.NV + i] = 1;
        var x = BiPoly.X;
        (Dictionary<string, int> mult, bool clean) Spectrum(long[] m, long scale)
        {
            var neg = new long[m.Length]; for (int i = 0; i < m.Length; i++) neg[i] = -m[i];
            var f = new Family(id, null, neg); f.ComputePolys(ctx.PO);        // det(x - M) blockwise
            var factors = new (string name, BiPoly p)[] { ("x", x), ($"x - {396 * scale}", x - (BigInteger)(396 * scale)), ($"x - {420 * scale}", x - (BigInteger)(420 * scale)), ($"x^2 + {4944 * scale} x - {2168640 * scale * scale}", x * x + (BigInteger)(4944 * scale) * x - (BigInteger)(2168640 * scale * scale)) };
            var mult = factors.ToDictionary(t => t.name, _ => 0); bool clean = true;
            foreach (var (pl, mu) in f.Distinct())
            {
                var cur = pl;
                foreach (var (name, fp) in factors) { var (e, rest) = cur.DivideOut(fp); mult[name] += e * mu; cur = rest; }
                if (!(cur.Deg == 0 && cur.T[(0, 0)].IsOne)) clean = false;
            }
            return (mult, clean);
        }
        bool ok = true; var rows = new List<object>(); var want = new[] { 1024, 256, 512, 64 };
        foreach (var (s, eps, cn) in new[] { (1, 1, 1L), (1, -1, 1L), (-1, 1, 1L), (-1, -1, 1L), (1, 1, 2L) })
        {
            var T = r0.ChiralLink(Ctx.Tau, s);
            var (mult, clean) = Spectrum(Op.Zeroth(r0, T, eps, cn), cn);
            var (multZ, cleanZ) = Spectrum(Op.Zeroth(r0, T, eps, cn, true, false, false), cn);
            bool good = clean && cleanZ && mult.Values.SequenceEqual(want) && multZ.Values.SequenceEqual(want);
            ok &= good;
            rows.Add(new Dictionary<string, object> { ["s"] = s, ["epsC"] = eps, ["contractionNormalisation"] = cn, ["characteristicPolynomialOfMHat"] = string.Join(" ", mult.Select(kv => $"({kv.Key})^{kv.Value}")), ["sameForTheZetaZetaBlockAlone"] = cleanZ && multZ.Values.SequenceEqual(mult.Values), ["checkPassed"] = good });
        }
        var q = Ctx.U(-2168640, 4944, 1);
        tables["endomorphismSpectrum"] = rows;
        rep.Check("F1-endomorphism-spectrum-of-the-zeroth-order-operator", ok,
            $"EXACT characteristic polynomial (product of exact block polynomials, 128 blocks of dimension 15; the two sources had it modulo a prime or by Chinese remaindering): identifying the output E_j with zeta_j, M^ (chiral member, units m = n_E/(4 kappa)) has characteristic polynomial x^1024 (x - 396)^256 (x - 420)^512 (x^2 + 4944 x - 2168640)^64 for both s and both eps_C; the quadratic has {Ctx.RootStr(q)}. The verifier's points are confirmed: (1) it is the spectrum of the zeta-zeta block ALONE (the same polynomial is obtained with the zeta-nu and nu-zeta blocks deleted: the nu row and column contribute only zeros); (2) it depends on the identification of outputs with inputs and on the normalisation of the contraction (with the contraction doubled every root doubles: (x - 792)^256 (x - 840)^512 (x^2 + 9888 x - 8674560)^64); (3) it is NOT a statement about shells: no momentum enters. Only det(sigma(P) + M) is independent of the choice of bases for inputs and outputs. Note 396 = 2*198, 420 = 2*210.");
    }

    public static void RunG(Ctx ctx, Dictionary<string, object> tables, string studyDir)
    {
        var rep = ctx.Rep;
        // exact comparisons, units n_E = L = 1
        Q shell5 = Q.F(198, 4), shell9 = Q.F(210, 4);                      // mu m = (mu/4) n_E/kappa
        Q s5sq = shell5 * shell5, s9sq = shell9 * shell9;                    // 9801/4 = 2450.25, 11025/4 = 2756.25
        Q kCert = Q.F(603, 8);
        Q atCert = s5sq / (kCert * kCert);
        Q ricSq = Q.F(115, 8);
        // kappa^2 below which the smaller shell value squared exceeds |R| = 10, |Ric|^2 = 115/8 (compared as squares), largest |Ric/g| = 5/4
        Q kR = s5sq / (Q)10, kEig = s5sq / Q.F(5, 4);
        bool ok = s5sq == Q.F(9801, 4) && s9sq == Q.F(11025, 4) && atCert == Q.F(1936, 4489) && atCert < Q.One && atCert < Q.F(5, 4)
            && kR > (Q)(15 * 15) && kR < (Q)(16 * 16) && kEig < (Q)(45 * 45) && kEig > (Q)(44 * 44) && kR < kCert * kCert && kEig < kCert * kCert;
        rep.Check("G2-frozen-approximation-is-not-controlled-where-the-plain-link-applies", ok,
            $"EXACT comparisons (n_E = L = 1): the plain-link shell values squared are (198/4)^2 = {s5sq} and (210/4)^2 = {s9sq} times (n_E/kappa)^2, about 2450 and 2756; the background curvature is R = -10, Ric/g in {{1/4, -5/4}}, Ric_ab Ric^ab = {ricSq}, and it is not covariantly constant (A3). The shell value squared exceeds |R| = 10 only for kappa^2 < {kR} (kappa below about 15.7) and exceeds the largest |Ric/g| = 5/4 only for kappa^2 < {kEig} (kappa below about 44.3): 'roughly 15 to 30' in the units kappa sqrt(L)/n_E. The small-displacement root, whose leading structure the plain link is, is certified only for kappa >= 603/8 (phase671, recalled, not recomputed here); there the shell value squared is at most {atCert} = (44/67)^2, below every curvature scale just listed. So the frozen-coefficient analysis of part E is NOT controlled in the regime where its input is known to exist. The chirally projected solution is exact for every kappa (phase671/672, recalled) and can be placed at small kappa, but its moved factor is direction dependent (D6) and exists only under one reading (D7).");

        // float-only record of the exploration (enters no verdict)
        string path = Path.Combine(studyDir, "exploration_float_coefficients_kappa100.json");
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
        var c = doc.RootElement.GetProperty("fourKappaTimesDegreeOneCoefficient");
        double th = c.GetProperty("horizontal").GetDouble(), tt = c.GetProperty("trace").GetDouble(), tf = c.GetProperty("tracelessFibre").GetDouble();
        double s1 = 4 * th + tt + 9 * tf; double mh = s1 - 2 * th, mf = s1 - 2 * tf, mt = s1 - 2 * tt;
        tables["floatOnlyFiniteKappa"] = new Dictionary<string, object>
        {
            ["label"] = "FLOAT ONLY, from the exploration's Newton solution at kappa = 100 (input file exploration_float_coefficients_kappa100.json); enters no check",
            ["fourKappaT"] = new Dictionary<string, object> { ["horizontal"] = th, ["trace"] = tt, ["tracelessFibre"] = tf },
            ["muHorizontal"] = Math.Round(mh, 4), ["muTrace"] = Math.Round(mt, 4), ["muTracelessFibre"] = Math.Round(mf, 4),
            ["ratioHorizontalToTraceless"] = Math.Round(mh / mf, 4), ["leadingOrderRatio"] = "33/35 = 0.942857...",
            ["remark"] = "horizontal and trace coefficients differ at finite kappa, so by E7 the trace leg drops out of the 198-type shell and the ratio drifts",
        };
    }
}
