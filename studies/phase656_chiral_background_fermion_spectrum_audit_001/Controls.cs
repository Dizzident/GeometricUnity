using Phase635;

namespace Phase656;

/// <summary>
/// Four-dimensional controls through the same block projection, kernel classification and rest-frame determinant code.
/// A "4D spinor field" is one component of the 15-component field (128 real components = 16 internal copies of an 8-component real
/// Dirac spinor of Cl(1,3)); the u(1) charge is q = e0 e1 (one of the block symmetry elements), gamma5 = (4D volume element) q.
/// </summary>
public static class Controls
{
    public sealed record Outcome(string Id, bool Passed, string Detail, Dictionary<string, object> Table);

    public static List<Outcome> Run(Fm fm, Study st, Blocks bl)
    {
        var res = new List<Outcome>();
        var q = fm.Sym[0].Spin;
        var g5 = fm.Vol4.Mul(q);
        var bq = fm.Beta.Mul(q);
        var bg5 = fm.Beta.Mul(g5);
        bool g5ok = g5.Mul(g5).Cmp(fm.Id) == 1 && g5.Transpose().Cmp(g5) == 1 && fm.Tangent.All(a => g5.Mul(fm.G[a]).Cmp(fm.G[a].Mul(g5)) == -1)
            && bq.Transpose().Cmp(bq) == -1 && bg5.Transpose().Cmp(bg5) == -1;
        string ClassQ(int b) => $"q={(bl.SigmaOf(b, 0) > 0 ? "+" : "-")}";
        string ConjQ(string key)
        {
            var p = key.Split('|');
            string c = p[0] == "q=+" ? "q=-" : "q=+";
            string h = p[1].Replace("2h=+", "2h=#").Replace("2h=-", "2h=+").Replace("2h=#", "2h=-");
            return c + "|" + h;
        }
        long[] pt = { 1, 0, 0, 0 }, pz = { 0, 0, 0, 1 };
        var k0t = fm.DiracOn(new[] { 0 }, pt); var k0z = fm.DiracOn(new[] { 0 }, pz);
        var only0 = fm.SpinorOp(new[] { (0, fm.Id, 1L) });

        // 1. Dirac mass
        var d1 = st.Analyse("control: Dirac mass 3", "Dirac", k0t, k0z, fm.SpinorOp(new[] { (0, bq, 3L) }), true, true, only0, ClassQ, ConjQ);
        var d0 = st.Analyse("control: free Dirac", "Dirac", k0t, k0z, null, true, false, only0, ClassQ, ConjQ);
        bool ok1 = g5ok && d0.NullKernel == 64 && d0.Residue == "(64,0,0)" && !d0.NetChiral && d1.NullKernel == 0 && d1.GaugeCorankSpacelike == 0 && !d1.NetChiral
            && d1.Rest!.MassSquared.Count == 1 && d1.Rest.MassSquared[0].X == Phase633.Fr.Of(9, 1) && d1.Rest.MassSquared[0].ModesPerSign == 64
            && d1.Rest.MassSquared[0].Pos == 128 && d1.Rest.MassSquared[0].Neg == 0 && d1.Rest.MassSquared[0].Zero == 0 && d1.Rest.ZeroRoots == 0 && d1.Rest.AllReal;
        res.Add(new Outcome("control-dirac-mass", ok1,
            $"16 internal copies of a 4D Dirac fermion (128 real components), form 3 psi^T beta q psi (the real form of m psibar psi; antisymmetric, u(1)-invariant): free: {d0.Line()}; massive: {d1.Line()}. One value E^2 = 9, 64 complex modes per sign of E (4 per Dirac fermion), positive time form, nothing massless, no net index",
            new Dictionary<string, object> { ["free"] = d0.ToJson(), ["massive"] = d1.ToJson() }));

        // 1b. mass with a phase: 3 psibar psi + 4 psibar i gamma5 psi
        var d2 = st.Analyse("control: Dirac mass 3 + 4 (pseudoscalar)", "Dirac", k0t, k0z, fm.SpinorOp(new[] { (0, bq, 3L), (0, bg5, 4L) }), true, true, only0, ClassQ, ConjQ);
        bool ok1b = d2.NullKernel == 0 && d2.Rest!.MassSquared.Count == 1 && d2.Rest.MassSquared[0].X == Phase633.Fr.Of(25, 1) && d2.Rest.MassSquared[0].ModesPerSign == 64 && d2.Rest.MassSquared[0].Neg == 0 && !d2.NetChiral;
        res.Add(new Outcome("control-dirac-mass-with-phase", ok1b,
            $"forms 3 beta q + 4 beta gamma5 (scalar and pseudoscalar mass): {d2.Line()}. One value E^2 = 25 = 3^2 + 4^2: a mass with a phase is an ordinary mass",
            new Dictionary<string, object> { ["massive"] = d2.ToJson() }));

        // 2. chirally projected term 3 psibar (1 + gamma5) psi
        var proj = fm.SpinorOp(new[] { (0, bq, 3L), (0, bq.Mul(g5), 3L) });
        var c2o = st.Analyse("control: projected term, operator reading", "Dirac", k0t, k0z, proj, false, true, only0, ClassQ, ConjQ);
        var c2h = st.Analyse("control: projected term, Hermitian reading", "Dirac", k0t, k0z, proj, true, true, only0, ClassQ, ConjQ);
        bool ok2 = c2o.Rest!.Reliable && c2o.Rest.NonzeroRoots == 0 && c2o.Rest.ZeroRoots == 128 && c2o.NullKernel == 64
            && c2h.NullKernel == 0 && c2h.Rest!.MassSquared.Count == 1 && c2h.Rest.MassSquared[0].X == Phase633.Fr.Of(9, 1) && c2h.Rest.MassSquared[0].ModesPerSign == 64 && c2h.Rest.MassSquared[0].Neg == 0 && !c2h.NetChiral && !c2o.NetChiral;
        res.Add(new Outcome("control-chirally-projected-term", ok2,
            $"form 3 beta q (1 + gamma5). Operator reading (not symmetrised, the barred field independent): {c2o.Line()}: the rest-frame determinant is a pure power of E (128 roots at E = 0, none elsewhere) and the null kernel is the free one: the projected term alone gives NO mass (the mass squared is the product of the two chirality coefficients, one of which is zero). Hermitian reading (the term plus its transpose): {c2h.Line()}: one massive Dirac fermion per copy, E^2 = 9, no net chirality. The machinery symmetrises correctly",
            new Dictionary<string, object> { ["operatorReading"] = c2o.ToJson(), ["hermitianReading"] = c2h.ToJson() }));

        // 3. Weyl fermion with a Majorana mass (the Majorana form is charged under q: blocks without the first two symmetry elements)
        var bl4 = new Blocks(fm, new[] { 2, 3, 4, 5 });
        var weyl = fm.SpinorOp(new[] { (0, fm.Id, 1L), (0, g5, 1L) });
        var maj = fm.Beta.Mul(fm.G[0]).Mul(fm.G[2]);
        bool majOk = maj.Transpose().Cmp(maj) == -1 && maj.Mul(g5).Cmp(g5.Mul(maj)) == 1 && maj.Mul(q).Cmp(q.Mul(maj)) == -1;
        var w0 = st.Analyse("control: free Weyl", "Dirac", k0t, k0z, null, true, false, weyl, _ => "all", k => k, bl4);
        var w1 = st.Analyse("control: Weyl with Majorana mass 3", "Dirac", k0t, k0z, fm.SpinorOp(new[] { (0, maj, 3L) }), true, true, weyl, _ => "all", k => k, bl4);
        bool ok3 = majOk && w0.Dim == 64 && w0.NullKernel == 32 && w0.Residue == "(32,0,0)" && w1.NullKernel == 0 && w1.Rest!.MassSquared.Count == 1
            && w1.Rest.MassSquared[0].X == Phase633.Fr.Of(9, 1) && w1.Rest.MassSquared[0].ModesPerSign == 32 && w1.Rest.MassSquared[0].Pos == 64 && w1.Rest.MassSquared[0].Neg == 0 && w1.Rest.ZeroRoots == 0;
        res.Add(new Outcome("control-weyl-majorana-mass", ok3,
            $"the gamma5 = +1 half (64 real components = 16 copies of a Weyl fermion), form 3 beta e0 e2 (antisymmetric, commutes with gamma5, anticommutes with the charge: a Majorana mass): free: {w0.Line()}; massive: {w1.Line()}. All 32 complex modes massive at E^2 = 9, nothing massless",
            new Dictionary<string, object> { ["free"] = w0.ToJson(), ["massive"] = w1.ToJson() }));

        // 4. index invariance with a u(1): left-handed charges (+1, +1, -1)
        int[] comps = { 0, 7, 14 };
        var kt = fm.DiracOn(comps, pt); var kz = fm.DiracOn(comps, pz);
        var sub = fm.SpinorOp(new[] { (0, fm.Id, 1L), (0, g5, 1L), (7, fm.Id, 1L), (7, g5, 1L), (14, fm.Id, 1L), (14, g5, -1L) });
        var t0 = st.Analyse("control: toy free", "Dirac", kt, kz, null, true, false, sub, ClassQ, ConjQ);
        int Index(MemberResult r) => r.HalfIndex.GetValueOrDefault("q=+");
        var rows = new List<Dictionary<string, object>>();
        bool ok4 = t0.Dim == 192 && t0.NullKernel == 96 && Math.Abs(Index(t0)) == 16 && t0.NetChiral;
        var lines = new List<string>();
        foreach (var (a, b) in new[] { (1L, 0L), (2L, 3L), (-1L, 4L), (5L, -2L), (3L, 7L) })
        {
            var m = new Op(); m.AddBlock(0, 14, bq, a); m.AddBlock(7, 14, bq, b);
            var t = st.Analyse($"control: toy mass ({a},{b})", "Dirac", kt, kz, m, true, true, sub, ClassQ, ConjQ);
            ok4 &= t.NullKernel == 32 && Index(t) == Index(t0) && t.NetChiral && t.Rest!.MassSquared.Count == 1 && t.Rest.MassSquared[0].X == Phase633.Fr.Of(a * a + b * b, 4) && t.Rest.MassSquared[0].ModesPerSign == 64 && t.Rest.MassSquared[0].Pos == 128 && t.Rest.MassSquared[0].Neg == 0;
            lines.Add($"({a},{b}): massless {t.NullKernel}, index {Index(t)}, E^2 = {string.Join(",", t.Rest!.MassSquared.Select(x => x.X.ToString()))}");
            rows.Add(t.ToJson());
        }
        res.Add(new Outcome("control-index-invariance-with-a-charge", ok4,
            $"three Weyl fields with left-handed charges (+1, +1, -1) (192 real components, 16 copies each): free: massless {t0.NullKernel}, index (charge +, helicity difference) {Index(t0)} = 16 x (2 - 1), flagged net chiral by K1 as it must be. With the general invariant mass a psi_1 psi_3 + b psi_2 psi_3 at 5 integer points: {string.Join("; ", lines)}: exactly one left-handed +1 field stays massless (32 = 16 modes + 16 conjugate modes), the other two fields form 16 massive Dirac fermions (64 complex modes per sign of E, positive time form), the index is unchanged, E^2 = (a^2 + b^2)/4 in the normalisation K = B + B^T",
            new Dictionary<string, object> { ["free"] = t0.ToJson(), ["members"] = rows }));
        return res;
    }
}
