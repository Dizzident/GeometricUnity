using System.Numerics;
using P665;
using P666;
using P671;

namespace P679;

public static partial class Parts
{
    // ================================================================ E: frozen pencil on the full fluctuation space
    public static void PartE(Report rep, Ctx x, Member[] mem, Action<string> log)
    {
        int n = x.N; var m0 = mem[0]; var fz = new Frozen(x); log($"full-space algebraic operator built ({fz.BNnz} entries)");
        // ---- validation of the full-space operators against the tables of the invariant sector (same frame)
        bool valB = true, valS = true; var pI = new int[NAX]; pI[13] = 1; var (sIr, sIv) = fz.Symbol(pI); var dq = m0.G.DQuad(m0.C);
        foreach (int i in new[] { 0, 3, 40, 101, 177, 215 })
        {
            var v = new Dictionary<int, Q>(); for (int a = 0; a < NAX; a++) foreach (var (K, c) in x.SA.Forms[i][a]) v[a * NM + K] = c;
            var e = new Q[n]; e[i] = Q.One;
            Dictionary<int, Q> Vec(Q[] coords, Q f) { var r = new Dictionary<int, Q>(); var form = x.Form(coords); for (int a = 0; a < NAX; a++) foreach (var (K, c) in form[a]) r[a * NM + K] = c * f; return r; }
            if (!Cliff<Q>.Same(Frozen.Apply(fz.BRows, fz.BVals, v), Vec(Mx.Apply(dq, e), (Q)(-216)))) valB = false;
            if (!Cliff<Q>.Same(Frozen.Apply(sIr, sIv, v), Vec(Mx.Apply(m0.AI, e), (Q)36))) valS = false;
        }
        sIr = Array.Empty<int[]>(); sIv = Array.Empty<long[]>();
        var dirs = new (string name, int[] p, bool inertia)[]
        {
            ("e0 (horizontal)", Cov((0, 1)), true), ("e1 (horizontal)", Cov((1, 1)), true), ("I (trace axis)", Cov((13, 1)), false), ("S01 (traceless fibre)", Cov((4, 1)), false), ("S12 (traceless fibre)", Cov((7, 1)), false),
            ("e0 + 2 S12 (mixed)", Cov((0, 1), (7, 2)), false), ("e0 + e1 (null)", Cov((0, 1), (1, 1)), false),
        };
        var kappas = new[] { (Q)100, (Q)20 }; var results = new List<Frozen.Result>();
        int di = 0;
        foreach (var (name, p, inertia) in dirs)
        {
            Q u = Q.Zero; for (int a = 0; a < NAX; a++) u += Q.F((long)p[a] * p[a], x.Geo.G[a]);
            bool shells = di++ < 5;
            // bracket for the shell variable v = g(p,p)/kappa^2 in (-13/50, -1/500): y = W^2 = -36 kappa^4 v / u
            var br = kappas.Select(k => { Q f = (Q)(-36) * k * k * k * k / (u.IsZero ? Q.One : u); Q y1 = f * Q.F(-13, 50), y2 = f * Q.F(-1, 500); return y1 < y2 ? (y1, y2) : (y2, y1); }).ToArray();
            var r = fz.Analyse(name, p, kappas, inertia, shells, shells ? br : null); results.Add(r);
            log($"frozen pencil, covector {name} done" + string.Join("", r.Shells.Select(sh => $"; kappa {sh.Kappa}: even {sh.AllEven}, deg=rank/2 {sh.DegreesEqualRank}, roots {sh.Roots} = {sh.Negative} neg + {sh.Positive} pos + {sh.NonReal} nonreal + {sh.Zero} zero, max mult in block {sh.MaxMultInBlock}, distinct polys {sh.DistinctPolynomials}, distinct y: {sh.DistinctNegative} neg / {sh.DistinctPositive} pos / {sh.DistinctNonReal} nonreal, inside bracket {sh.InsideBracket}")));
            GC.Collect();
        }
        string Line(Frozen.Result r) => $"p = {r.Name}, g(p,p) = {r.Norm}: {r.Blocks} blocks (largest {r.LargestBlock}); P sigma antisymmetric {r.PSymbolAntisymmetric}, P B symmetric {r.PBSymmetric}; rank sigma = {r.RankSymbolModP}, kernel {r.KernelVerified} (exact: {r.KernelsExact}); " + string.Join("; ", r.Compression.Select(c => $"kappa = {c.kappa}: compression rank {c.rankModP}, kernel {c.kernelVerified} (exact: {c.exact})" + (c.inertia != null ? $", exact inertia (+{c.inertia.Value.pos},-{c.inertia.Value.neg},0:{c.inertia.Value.zero})" : "")));
        var nonNull = results.Where(r => !r.Norm.IsZero).ToList(); var nul = results.Where(r => r.Norm.IsZero).ToList();
        bool sound = valB && valS && results.All(r => r.PSymbolAntisymmetric && r.PBSymmetric && r.KernelsExact && r.RankSymbolModP + r.KernelVerified == Frozen.DIM);
        rep.Check("E1-full-space-operators-validated-and-symbol-rank-122850-at-non-null-covectors", sound && nonNull.Count == 6 && nonNull.All(r => r.RankSymbolModP == 122850 && r.KernelVerified == 106526),
            $"LIMITATION, STATED FIRST: everything in part E is at the LEADING-ORDER background T = -c/kappa (exact, degree one), which is NOT a critical point (it differs from the certified one at relative order 1/kappa); member r = 0. Full fluctuation space V = m* (x) Cl, dimension 229376, sparse integer operators in the integral Gram frame. Validation against the tables of the invariant sector (same frame; the exploration could not do this): on 6 basis invariants the full-space algebraic operator equals 4 kappa (N1 + dmid) = -6 dQuad_G(c) of the table: {valB}, and the full-space symbol at theta^I equals the table A_I: {valS}. Exact integer identities block by block on all of V: P sigma antisymmetric, P B symmetric (all covectors: {results.All(r => r.PSymbolAntisymmetric && r.PBSymmetric)}). Rank of the symbol EXACT: per block, modular rank (lower bound) plus a verified integer kernel basis of complementary dimension (rational reconstruction, exact verification): " + string.Join(" | ", nonNull.Select(r => $"{r.Name} [g(p,p) = {r.Norm}]: rank {r.RankSymbolModP}, kernel {r.KernelVerified}, {r.Blocks} blocks")) + ". The exploration (other frame, modulo two primes): 122850 and 106526 at six non-null covectors");
        rep.Check("E2-compression-to-the-symbol-kernel-has-full-rank-no-hidden-constraint", sound && nonNull.All(r => r.Compression.All(c => c.rankModP == 106526 && c.kernelVerified == 0 && c.exact))
            && results[0].Compression.All(c => c.inertia == (53263L, 53263L, 0L)) && results[1].Compression.All(c => c.inertia == (53326L, 53200L, 0L)),
            "form P M_alg compressed to the kernel of the symbol (exact integer kernel bases; the compression matrices are exact integers): rank modulo 2147483629 equals the full dimension 106526 at every non-null covector and both kappa = 100 and 20; a full rank modulo a prime is a full rank, so this is EXACT (the exploration: modulo two primes): " + string.Join(" | ", nonNull.Select(Line)) + ". Every direction of the symbol kernel is auxiliary (algebraically determined): no hidden constraint, no extra invariance; index one. Exact inertia of the compression (fraction-free elimination per block) at e0 and e1 replaces the exploration's floating-point inertias (53263,53263) and (53326,53200)");
        bool nullOk = nul.Count == 1 && nul[0].RankSymbolModP == 122850 && nul[0].KernelVerified == 106526 && nul[0].Compression.All(c => c.rankModP == 49195 && c.kernelVerified == 57331 && c.exact);
        rep.Check("E3-null-covector-compression-rank-49195-kernel-57331", sound && nullOk,
            string.Join(" | ", nul.Select(Line)) + ". At the null covector the compression is degenerate: rank 49195, kernel 57331, EXACT here (modular rank as lower bound, verified integer kernel of the complementary dimension as upper bound; the exploration: modulo two primes). Direction-dependent constraint structure at null covectors; no spectrum is attached to it");
        // ---- E4 exact shell polynomials
        {
            // control: with the algebraic term reduced to kappa (displacement switched off) the 17 shells of phase672 must come out
            var ctl = fz.Analyse("e1 (control, displacement switched off)", Cov((1, 1)), new[] { (Q)100 }, false, true, null, true).Shells[0];
            long[] mu = new long[] { 1, 4, 9, 12, 16, 22, 25, 30, 36, 40, 42, 49, 64, 81, 100, 121, 144 }.Select(v => 4 * v).ToArray();
            var found = ctl.Atoms.Where(a => a.Deg == 1).Select(a => (Q)(-36) * (Q)100000000 / (-a.C[0] / a.C[1])).OrderBy(v => v).ToArray();       // mu = -36 kappa^4 / y on an axis of norm -1
            bool ctlOk = ctl.Atoms.Count == 17 && ctl.Atoms.All(a => a.Deg == 1) && found.Select(v => v.ToString()).SequenceEqual(mu.Select(v => v.ToString())) && ctl.Roots == 61425 && ctl.Negative == 61425;
            log("control with the displacement switched off done");
            var sh = results.Take(5).ToList(); bool ok = sh.All(r => r.Shells.Count == 2 && r.Shells.All(t => t.AllEven && t.DegreesEqualRank && t.Roots == 61425 && t.NonReal == 0 && t.Zero == 0 && (r.Norm.Sign > 0 ? t.Positive == 61425 && t.Negative == 0 : t.Negative == 61425 && t.Positive == 0)) && r.Shells[0].InsideBracket)
                && ctlOk && new[] { 0, 1, 2 }.All(i => sh[i].Shells.All(t => t.DistinctNegative + t.DistinctPositive == 166)) && new[] { 3, 4 }.All(i => sh[i].Shells.All(t => t.DistinctNegative + t.DistinctPositive == 182));
            string SL(Frozen.Result r) => $"p = {r.Name} [g(p,p) = {r.Norm}]: " + string.Join("; ", r.Shells.Select(t => $"kappa = {t.Kappa}: {t.Roots} roots y with multiplicity = {t.Negative} negative + {t.Positive} positive + {t.NonReal} non-real; {t.DistinctPolynomials} different block polynomials; distinct y: {t.DistinctNegative + t.DistinctPositive + t.DistinctNonReal}; largest multiplicity of a root inside one block polynomial {t.MaxMultInBlock}"));
            rep.Check("E4-exact-shell-polynomials-all-roots-real-and-on-one-side-of-the-cone", ok,
                $"CONTROL of the method against phase672 (exact there): with the displacement switched off (algebraic term kappa only) the block polynomials along e1 give exactly 17 distinct shells, all rational, sigma^2 eigenvalues mu = 4 x (1, 4, 9, 12, 16, 22, 25, 30, 36, 40, 42, 49, 64, 81, 100, 121, 144), 61425 roots: {ctlOk}. " + "UPGRADE of the exploration's floating-point shell statements (still at the LEADING-ORDER background only, r = 0). For p = s p^ the pencil i sigma(p) + M_alg is, block by block, W S + (216 kappa^2 + SB) with W = 6 kappa i s; its determinant is computed EXACTLY on every block (multi-modular, row-sum bound, interpolation), is even in W, of degree rank(S): q(y), y = W^2 = -36 kappa^2 s^2; exact Sturm counts on the different polynomials. " + string.Join(" | ", sh.Select(SL)) + ". EXACT: all 61425 values of y (122850 finite roots s) are real at kappa = 100 and 20; for directions with g(p^,p^) < 0 (e1, I, S01) all y are negative (s real: shells exist, at g(p,p) = g(p^,p^) s^2 < 0); for directions with g(p^,p^) > 0 (e0, S12) all y are positive (s imaginary: no real covector on any shell). So every shell lies on the side g(p,p) < 0 of the cone, in this Clifford convention. Shell variable v = g(p,p)/kappa^2 = -g(p^,p^) y / (36 kappa^4): at kappa = 100 all values lie in (-13/50, -1/500) (exact Sturm counts on the pairwise coprime factors; the exploration's floating-point range: [-0.2574, -0.0024]). DISAGREEMENT with a floating-point number of the exploration: the number of DISTINCT shell values is exactly " + $"{sh[1].Shells[0].DistinctNegative} along the horizontal and trace directions and {sh[3].Shells[0].DistinctNegative} along the traceless fibre directions, the same at kappa = 100 and at kappa = 20 ({sh[1].Shells[1].DistinctNegative}, {sh[3].Shells[1].DistinctNegative})" + "; the exploration counted floating-point eigenvalues rounded to 1e-6 and reports 144 / 158 at kappa = 100 and 182 / 199 at kappa = 20 (a counting artefact of rounding to a fixed absolute grid, not of the floating-point values: the exploration's own stored values at kappa = 20, clustered by relative gaps in a side check outside this program, give 166 and 182 for every tolerance between 1e-6 and 1e-11; see port_side_check_shell_clusters.py). Not determined here: whether the repeated roots inside a block are semisimple; the sign of the form on each shell (float side note below)");
        }
        rep.Table("frozenPencil", results.Select(r => new Dictionary<string, object>
        {
            ["covector"] = r.Name, ["normSquared"] = r.Norm.ToString(), ["blocks"] = r.Blocks, ["largestBlock"] = r.LargestBlock, ["symbolRank"] = r.RankSymbolModP, ["symbolKernel"] = r.KernelVerified, ["symbolRankExact"] = r.KernelsExact,
            ["compression"] = r.Compression.Select(c => new Dictionary<string, object> { ["kappa"] = c.kappa.ToString(), ["rank"] = c.rankModP, ["kernel"] = c.kernelVerified, ["exact"] = c.exact, ["inertia"] = c.inertia == null ? "not computed" : $"(+{c.inertia.Value.pos},-{c.inertia.Value.neg},0:{c.inertia.Value.zero})" }).ToList(),
            ["shells"] = r.Shells.Select(t => new Dictionary<string, object> { ["kappa"] = t.Kappa.ToString(), ["rootsWithMultiplicity"] = t.Roots, ["negative"] = t.Negative, ["positive"] = t.Positive, ["nonReal"] = t.NonReal, ["distinct"] = t.DistinctNegative + t.DistinctPositive + t.DistinctNonReal, ["differentBlockPolynomials"] = t.DistinctPolynomials, ["largestMultiplicityInsideABlock"] = t.MaxMultInBlock }).ToList(),
        }).ToList(), true);
        rep.Table("frozenPencilFloatSideNotes", new[]
        {
            "FLOAT SIDE NOTES OF THE EXPLORATION (floating-point generalised eigenvalues per block; NOT re-derived, NOT results of this phase; leading-order background only):",
            "both signs of the form occur on 138 of the 144 floating-point shells along e1 at kappa = 100 (the exact number of distinct shells is 166, check E4; the signs were not computed exactly)",
            "family (exploration, float): r = 1/2 at kappa = 100: shells on the same side, range [-0.3407, -0.0029]; r = 2 at kappa = 400: shells on the other side, range [0.00054, 0.0838], both signs on 70 of 82. The full-space operators for r != 0 were not built in this phase",
            "the floating-point spectrum at the null covector is meaningless (defective pencil) and was discarded by the exploration; only ranks are kept (exact here, check E3)",
            "superseded by check E4 (exact): 'all shells on one side of the cone'; the floating-point counts of distinct shells 144 / 158 (kappa = 100) and 182 / 199 (kappa = 20) are NOT confirmed: exact counts 166 / 182 at both values",
        }, true);
    }
    static int[] Cov(params (int a, int v)[] e) { var p = new int[NAX]; foreach (var (a, v) in e) p[a] = v; return p; }
}
