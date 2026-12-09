using Phase633;
using Phase639;

namespace Phase640;

/// <summary>Item 3: kinetic term psi^dagger (sigma-bar^mu (x) M_S(phi)) i d_mu psi on a left-handed (2,1; half-spinor) family.</summary>
public static class PartFermion
{
    public static CM[] SigmaBar()
    {
        var s = new CM[4];
        s[0] = CM.Id(2);
        var s1 = new CM(2); s1.Re[0, 1] = Fr.One; s1.Re[1, 0] = Fr.One;
        var s2 = new CM(2); s2.Im[0, 1] = -Fr.One; s2.Im[1, 0] = Fr.One;
        var s3 = new CM(2); s3.Re[0, 0] = Fr.One; s3.Re[1, 1] = -Fr.One;
        s[1] = s1.Scale(-Fr.One); s[2] = s2.Scale(-Fr.One); s[3] = s3.Scale(-Fr.One);
        return s;
    }

    /// <summary>The six generators of sl(2,C) on the left-handed Weyl spinor: J_i = -(i/2) sigma_i, K_i = -(1/2) sigma_i.</summary>
    public static (string Name, CM L)[] LorentzGenerators()
    {
        var sb = SigmaBar();
        var list = new List<(string, CM)>();
        for (int i = 1; i <= 3; i++) list.Add(($"J{i}", sb[i].Scale(Fr.Zero, Q.F(1, 2))));   // -(i/2) sigma_i = (i/2) sigma-bar_i
        for (int i = 1; i <= 3; i++) list.Add(($"K{i}", sb[i].Scale(Q.F(1, 2))));            // -(1/2) sigma_i
        return list.ToArray();
    }

    /// <summary>Coefficients h_nu of a Hermitian 2x2 matrix H = sum_nu h_nu sigma-bar^nu; null when H is not Hermitian.</summary>
    public static Fr[]? ExpandSigmaBar(CM h)
    {
        if (!h.IsHermitian()) return null;
        var sb = SigmaBar();
        var c = new Fr[4];
        c[0] = h.Tr().Re * Q.F(1, 2);
        for (int i = 1; i <= 3; i++) c[i] = h.Mul(sb[i]).Tr().Re * Q.F(1, 2);   // tr(H sigma-bar_i)/2 = -h.sigma_i/2 -> coefficient on sigma-bar_i
        var back = new CM(2);
        for (int nu = 0; nu < 4; nu++) back = back.Add(sb[nu].Scale(c[nu]));
        return back.Eq(h) ? c : null;
    }

    public static Dictionary<string, object?> RunLorentzSpinor(Report rep)
    {
        var sb = SigmaBar();
        var gens = LorentzGenerators();
        var eta = Mx.Diag(1, -1, -1, -1);
        bool expandOk = true, inSo13 = true;
        var cs = new List<Fr[,]>();
        foreach (var (_, l) in gens)
        {
            var c = Mx.Zero(4);
            for (int mu = 0; mu < 4; mu++)
            {
                var h = ExpandSigmaBar(l.Dagger().Mul(sb[mu]).Add(sb[mu].Mul(l)));
                if (h == null) { expandOk = false; continue; }
                for (int nu = 0; nu < 4; nu++) c[mu, nu] = h[nu];
            }
            // delta V^mu = c^mu_nu V^nu is an infinitesimal Lorentz transformation iff eta c is antisymmetric
            var ec = Mx.Mul(eta, c);
            inSo13 &= Mx.IsZero(Mx.Add(ec, Mx.T(ec)));
            cs.Add(c);
        }
        int rank = Mx.Rank(cs);
        // Hermitian forms H = h_mu sigma-bar^mu invariant under all six generators: h c = 0 for every c
        var rows = new List<Fr[]>();
        foreach (var c in cs)
            for (int nu = 0; nu < 4; nu++)
            {
                var row = new Fr[4];
                for (int mu = 0; mu < 4; mu++) row[mu] = c[mu, nu];
                rows.Add(row);
            }
        int invariantHermitian = Mx.NullSpace(rows, 4).Count;
        rep.Check("lorentz/weyl-bilinear-is-a-four-vector", expandOk && inSo13 && rank == 6,
            $"L^dagger sigma-bar^mu + sigma-bar^mu L = c^mu_nu sigma-bar^nu with eta c antisymmetric for the 6 generators of sl(2,C); the six c are independent (rank {rank})");
        rep.Check("lorentz/no-invariant-hermitian-form-on-weyl-spinor", invariantHermitian == 0,
            $"Hermitian forms on the 4D Weyl spinor invariant under Spin(1,3): dimension {invariantHermitian}. psi^dagger psi is the time component of a vector; a positive form on the spacetime spinor factor cannot be Lorentz invariant");

        // Dirac spinor L + R: invariant Hermitian forms are off-diagonal, hence of split signature
        var dgens = gens.Select(g => Direct(g.L, g.L.Dagger().Scale(-Fr.One))).ToList();
        var basis = new List<CM>();
        for (int i = 0; i < 4; i++)
            for (int j = 0; j < 4; j++)
            {
                var e = new CM(4); e.Re[i, j] = Fr.One; basis.Add(e);
                var f = new CM(4); f.Im[i, j] = Fr.One; basis.Add(f);
            }
        var images = basis.Select(h => dgens.SelectMany(d => Flat(d.Dagger().Mul(h).Add(h.Mul(d)))).ToArray()).ToArray();
        var sysRows = new List<Fr[]>();
        for (int e = 0; e < images[0].Length; e++)
        {
            var row = new Fr[basis.Count];
            bool any = false;
            for (int b = 0; b < basis.Count; b++) { row[b] = images[b][e]; any |= !row[b].IsZero; }
            if (any) sysRows.Add(row);
        }
        var sols = Mx.NullSpace(sysRows, basis.Count).Select(v =>
        {
            var h = new CM(4);
            for (int b = 0; b < basis.Count; b++) if (!v[b].IsZero) h = h.Add(basis[b].Scale(v[b]));
            return h;
        }).ToList();
        var herm = new List<CM>();
        foreach (var h in sols) { herm.Add(h.Add(h.Dagger())); herm.Add(h.Sub(h.Dagger()).Scale(Fr.Zero, Fr.One)); }
        int hermDim = herm.Count == 0 ? 0 : Mx.Rank(herm.Select(Flat));
        bool offDiagonal = herm.All(h =>
        {
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++)
                if ((i < 2) == (j < 2) && (!h.Re[i, j].IsZero || !h.Im[i, j].IsZero)) return false;
            return true;
        });
        var inertias = herm.Where(h => !h.IsZero()).Select(h => Q.I3(h.Inertia())).Distinct().ToArray();
        rep.Check("lorentz/dirac-invariant-forms-are-split", hermDim == 2 && offDiagonal && inertias.All(s => s == "(2,2,0)"),
            $"Spin(1,3)-invariant Hermitian forms on the Dirac spinor (2,1)+(1,2): dimension {hermDim}, all with vanishing diagonal blocks, inertia {string.Join("/", inertias)}. Hence every Lorentz-invariant Hermitian form on a spinor of any group containing Spin(1,3) has signature (n,n): no positive one exists");
        return new Dictionary<string, object?>
        {
            ["weylInvariantHermitianForms"] = invariantHermitian,
            ["diracInvariantHermitianForms"] = hermDim,
            ["diracInvariantFormInertias"] = inertias,
            ["vectorGeneratorRank"] = rank,
        };
    }

    private static CM Direct(CM a, CM b) => new(Q.BlockDiag(a.Re, b.Re), Q.BlockDiag(a.Im, b.Im));
    private static Fr[] Flat(CM c) => Mx.Flat(c.Re).Concat(Mx.Flat(c.Im)).ToArray();

    public static Dictionary<string, object?> Run(Report rep, CosetModel m)
    {
        string t = m.Tag;
        int half = m.PlusIdx.Length;
        var sb = SigmaBar();
        var gens = LorentzGenerators();
        var bs = m.BS!;
        var rho = m.Basis.Select(x => m.Rho(x).Restrict(m.PlusIdx)).ToArray();

        // points: base point and one non-base point (product of two boosts and a rotation)
        var (b1, b1i) = m.PlaneElement(m.Labels[m.NonCompactIdx[0]].I, m.Labels[m.NonCompactIdx[0]].J, Q.F(5, 4), Q.F(3, 4));
        var (b2, b2i) = m.PlaneElement(m.Labels[m.NonCompactIdx[^1]].I, m.Labels[m.NonCompactIdx[^1]].J, Q.F(5, 3), Q.F(-4, 3));
        var (r1, r1i) = m.PlaneElement(m.Labels[m.CompactIdx[0]].I, m.Labels[m.CompactIdx[0]].J, Q.F(3, 5), Q.F(4, 5));
        var s = b2.Mul(r1).Mul(b1); var si = b1i.Mul(r1i).Mul(b2i);
        var g = m.VectorImage(s, si) ?? throw new InvalidOperationException("spin element has no vector image");
        var points = new (string Name, Dictionary<int, Fr> Omega)[] { ("base point", m.Omega0), ("boosted point", m.OmegaAt(g)) };

        // densities
        var undressed = CM.Kron(sb[0], bs.Restrict(m.PlusIdx));
        var inUnd = Phase638.Inertia.OfHermitian(undressed.ToGMat());
        bool densityOk = true, lorentzOk = true, internalOk = true, hermitian = true;
        var rows = new List<object>();
        // c^mu_nu for the Lorentz generators
        var cs = gens.Select(gn =>
        {
            var c = Mx.Zero(4);
            for (int mu = 0; mu < 4; mu++)
            {
                var h = ExpandSigmaBar(gn.L.Dagger().Mul(sb[mu]).Add(sb[mu].Mul(gn.L))) ?? throw new InvalidOperationException("not Hermitian");
                for (int nu = 0; nu < 4; nu++) c[mu, nu] = h[nu];
            }
            return c;
        }).ToArray();
        int internalTests = 0;
        foreach (var (name, omega) in points)
        {
            var ms = m.SpinorFormFromForm(omega).Restrict(m.PlusIdx);
            var kin = sb.Select(x => CM.Kron(x, ms)).ToArray();
            hermitian &= kin.All(k => k.IsHermitian());
            var inD = Phase638.Inertia.OfHermitian(kin[0].ToGMat());
            densityOk &= inD == (2 * half, 0, 0);
            rows.Add(new { point = name, timeDensityInertia = $"({inD.Pos},{inD.Neg},{inD.Zero})" });
            var one = CM.Id(half);
            for (int a = 0; a < gens.Length; a++)
            {
                var big = CM.Kron(gens[a].L, one);
                for (int mu = 0; mu < 4; mu++)
                {
                    var lhs = big.Dagger().Mul(kin[mu]).Add(kin[mu].Mul(big));
                    for (int nu = 0; nu < 4; nu++) if (!cs[a][mu, nu].IsZero) lhs = lhs.Sub(kin[nu].Scale(cs[a][mu, nu]));
                    lorentzOk &= lhs.IsZero();
                }
            }
            var id2 = CM.Id(2);
            for (int a = 0; a < m.DimG; a++)
            {
                var dM = bs.Mul(m.ThetaFromForm(Ext.Act(m.Basis[a], omega))).Restrict(m.PlusIdx);
                var big = CM.Kron(id2, rho[a]);
                for (int mu = 0; mu < 4; mu++)
                {
                    var lhs = big.Dagger().Mul(kin[mu]).Add(kin[mu].Mul(big)).Add(CM.Kron(sb[mu], dM));
                    internalOk &= lhs.IsZero();
                    internalTests++;
                }
                // Lorentz and internal generators commute
                if (a < 3) internalOk &= CM.Kron(gens[a].L, one).Mul(big).Eq(big.Mul(CM.Kron(gens[a].L, one)));
            }
        }
        // frozen form: which internal generators preserve the base-point kinetic form without moving phi
        int frozen = Enumerable.Range(0, m.DimG).Count(a => rho[a].Dagger().Add(rho[a]).IsZero());
        rep.Check($"{t}/fermion-undressed-density-indefinite", inUnd == (half, half, 0),
            $"psi^dagger (1 (x) B_S) psi on (2,1; {half}): inertia ({inUnd.Pos},{inUnd.Neg},{inUnd.Zero}) (phase638: (8,8) per spin state for so(6,4))");
        rep.Check($"{t}/fermion-dressed-density-positive", densityOk && hermitian,
            $"psi^dagger (sigma-bar^0 (x) M_S(phi)) psi has inertia ({2 * half},0,0) at the base point and at a boosted coset point; all four sigma-bar^mu (x) M_S are Hermitian");
        rep.Check($"{t}/fermion-dressed-term-lorentz-invariant", lorentzOk,
            $"(L (x) 1)^dagger K^mu + K^mu (L (x) 1) = c^mu_nu K^nu for the 6 Lorentz generators at both points: the dressing sits on the internal factor only and the 4D bilinear is the undressed Lorentz vector");
        rep.Check($"{t}/fermion-dressed-term-internal-invariant-with-phi-transforming", internalOk,
            $"(1 (x) rho(X))^dagger K^mu + K^mu (1 (x) rho(X)) + sigma-bar^mu (x) delta_X M_S = 0 for all {m.DimG} internal generators and mu = 0..3 at both points ({internalTests} identities); internal and Lorentz generators commute");
        rep.Check($"{t}/fermion-frozen-form-keeps-only-k", frozen == m.CompactIdx.Length,
            $"with phi frozen at the base point only {frozen} of {m.DimG} internal generators preserve the term (phase638 item 5): the non-compact invariance exists only because phi transforms");
        return new Dictionary<string, object?>
        {
            ["family"] = $"(2,1; {half})",
            ["undressedDensityInertia"] = $"({inUnd.Pos},{inUnd.Neg},{inUnd.Zero})",
            ["dressedDensity"] = rows,
            ["lorentzGeneratorsPreserving"] = lorentzOk ? 6 : -1,
            ["internalGeneratorsPreservingWithPhi"] = internalOk ? m.DimG : -1,
            ["internalGeneratorsPreservingFrozen"] = frozen,
        };
    }
}
