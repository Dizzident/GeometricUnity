using Phase633;
using Phase639;

namespace Phase640;

/// <summary>Items 1, 2, 5 and 7 for one group so(p,q): dressed forms, transformation law, gauge sector.</summary>
public sealed record FormCounts(int Vector, int Adjoint, Dictionary<string, int> AdjointBlocks, int CosetTangent, int HalfSpinorRealSymmetric, string HalfSpinorDetail);

public static class PartGroup
{
    public const long F2 = 16;   // coset-kinetic coefficient in units where the gauge coupling is 1; mass^2 = 16
    public static readonly long[][] NullShells = [[1, 0, 0, 1], [5, 3, 0, 4], [9, 1, 4, 8]];
    public static readonly long[][] MassiveShells = [[4, 0, 0, 0], [5, 0, 0, 3], [6, 2, 4, 0], [9, 1, 0, 8]];
    public static readonly long[][] OffShell = [[2, 1, 0, 0], [1, 2, 0, 0], [7, 1, 2, 3]];
    public static readonly long[] KSpatial = [0, 2, 1, 2];

    private static readonly (long c, long s, long d)[] Rot = [(3, 4, 5), (5, 12, 13), (4, -3, 5), (8, 15, 17)];
    private static readonly (long c, long s, long d)[] Boost = [(5, 3, 4), (5, 4, 3), (13, -5, 12), (17, 8, 15)];

    public static Dictionary<string, object?> Run(Report rep, CosetModel m, bool countForms, bool spinorChecks)
    {
        string t = m.Tag;
        var table = new Dictionary<string, object?> { ["group"] = t, ["dimG"] = m.DimG, ["dimK"] = m.CompactIdx.Length, ["dimCoset"] = m.NonCompactIdx.Length };
        var rng = new Rng((ulong)(1000 * m.P + m.Qn));
        int nc = m.CompactIdx.Length, nn = m.NonCompactIdx.Length;

        // ---------------------------------------------------------------- base point
        bool algOk = m.Basis.All(m.InAlgebra) && Mx.Rank(m.Basis) == m.DimG;
        bool thetaOk = true;
        for (int a = 0; a < m.DimG; a++)
        {
            var th = Q.Mul3(m.EtaM, m.Basis[a], m.EtaM);
            thetaOk &= Mx.Eq(th, Mx.Scale(m.Compact[a] ? Fr.One : -Fr.One, m.Basis[a]));
            thetaOk &= Mx.Eq(th, Mx.Scale(-Fr.One, Mx.T(m.Basis[a])));
        }
        rep.Check($"{t}/algebra-and-cartan-involution", algOk && thetaOk,
            $"{m.DimG} generators X_ij = E_ij eta in so({m.P},{m.Qn}); theta0(X) = eta X eta = -X^T is +1 on {nc} compact and -1 on {nn} non-compact generators");

        var inVec0 = Mx.Inertia(Mx.Id(m.N));
        var inEta = Mx.Inertia(m.EtaM);
        var inAd0 = Mx.Inertia(m.GramAd0);
        var inInv = Mx.Inertia(m.GramInv);
        rep.Check($"{t}/base-forms-positive", inVec0 == (m.N, 0, 0) && inAd0 == (m.DimG, 0, 0) && inEta == (m.P, m.Qn, 0) && inInv == (nc, nn, 0),
            $"vector: M0 {Q.I3(inVec0)}, invariant eta {Q.I3(inEta)}; adjoint: M0 = -tr(X theta0 Y) {Q.I3(inAd0)}, invariant -tr(XY) {Q.I3(inInv)}");
        table["baseInertia"] = new { vectorDressed = Q.I3(inVec0), vectorInvariant = Q.I3(inEta), adjointDressed = Q.I3(inAd0), adjointInvariant = Q.I3(inInv) };

        // K-invariance: the subalgebra preserving the base-point forms
        int rankVec = Mx.Rank(m.Basis.Select(x => Mx.Flat(Mx.Add(Mx.T(x), x))));
        int rankAd = Mx.Rank(m.Ad.Select(ad => Mx.Flat(Mx.Add(Mx.Mul(Mx.T(ad), m.GramAd0), Mx.Mul(m.GramAd0, ad)))));
        bool compactPreserve = m.CompactIdx.All(a => Mx.IsZero(Mx.Add(Mx.T(m.Basis[a]), m.Basis[a]))
            && Mx.IsZero(Mx.Add(Mx.Mul(Mx.T(m.Ad[a]), m.GramAd0), Mx.Mul(m.GramAd0, m.Ad[a]))));
        rep.Check($"{t}/base-forms-invariant-under-exactly-k", compactPreserve && rankVec == nn && rankAd == nn,
            $"the map X -> X.M0 has rank {rankVec} on the vector and {rankAd} on the adjoint: stabiliser algebra of dimension {m.DimG - rankVec} = k; all {nc} compact generators preserve both forms");

        // ---------------------------------------------------------------- sampled group elements
        var elements = new List<(string Name, Fr[,] G)>();
        for (int s = 0; s < 3; s++) elements.Add(($"cayley-generic-{s + 1}", SafeCayley(() => m.RandomAlgebra(rng, 2, 3))));
        elements.Add(("cayley-noncompact", SafeCayley(() => m.RandomAlgebra(rng, 2, 5, nonCompactOnly: true))));
        elements.Add(("cayley-single-boost", Q.Cayley(Mx.Scale(Q.F(1, 2), m.Basis[m.NonCompactIdx[0]]))));
        var spinElements = new List<(string Name, CM S, CM Sinv, Fr[,] G)>();
        bool coverOk = true;
        if (m.HasSpinor && spinorChecks)
        {
            foreach (var (name, len, boostsOnly) in new[] { ("spin-boost-product", 4, true), ("spin-mixed-product", 6, false) })
            {
                var s = CM.Id(m.Gam[0].N); var si = CM.Id(m.Gam[0].N);
                for (int k = 0; k < len; k++)
                {
                    int i, j;
                    do { i = rng.Next(0, m.N - 1); j = rng.Next(0, m.N - 1); }
                    while (i == j || (boostsOnly && m.Eta[i] == m.Eta[j]));
                    var tab = m.Eta[i] == m.Eta[j] ? Rot : Boost;
                    var (c, sv, d) = tab[rng.Next(0, tab.Length - 1)];
                    var (pe, pei) = m.PlaneElement(i, j, Q.F(c, d), Q.F(sv, d));
                    s = pe.Mul(s); si = si.Mul(pei);
                }
                coverOk &= s.Mul(si).Eq(CM.Id(s.N));
                var g = m.VectorImage(s, si);
                coverOk &= g != null && m.InGroup(g);
                if (g == null) continue;
                spinElements.Add((name, s, si, g));
                elements.Add((name, g));
            }
            rep.Check($"{t}/spin-elements-cover-rational-group-elements", coverOk,
                $"{spinElements.Count} products of rational plane rotations/boosts S satisfy S gamma_i S^-1 = sum_j g_ji gamma_j with g in SO({m.P},{m.Qn}) exactly");
        }

        bool groupOk = true, lawVec = true, posVec = true, lawAd = true, posAd = true, formOk = true, compLaw = true;
        var inertias = new List<object>();
        Fr[,]? prev = null;
        foreach (var (name, g) in elements)
        {
            groupOk &= m.InGroup(g);
            var gi = Lx.Inverse(g);
            var sigma = Q.Mul3(g, m.EtaM, gi);
            var mv = Mx.Mul(m.EtaM, sigma);
            lawVec &= Q.IsSymmetric(mv) && Mx.Eq(mv, Mx.Mul(Mx.T(gi), gi));
            var iv = Mx.Inertia(mv);
            posVec &= iv == (m.N, 0, 0);
            var gramAd = m.AdjointForm(sigma);
            var adg = m.AdOfGroup(g);
            var adgi = Lx.Inverse(adg);
            lawAd &= Mx.Eq(gramAd, Q.Mul3(Mx.T(adgi), m.GramAd0, adgi));
            var ia = Mx.Inertia(gramAd);
            posAd &= ia == (m.DimG, 0, 0);
            // the involution from the volume form of the negative plane (quadratic polynomial)
            var omega = m.OmegaAt(g);
            formOk &= Mx.Eq(m.SigmaFromForm(omega), sigma);
            if (prev != null)
            {
                // M(h g phi0) = h^-T M(g phi0) h^-1 with h = prev
                var hg = Mx.Mul(prev, g);
                var hgi = Lx.Inverse(hg);
                var hi = Lx.Inverse(prev);
                compLaw &= Mx.Eq(Mx.Mul(Mx.T(hgi), hgi), Q.Mul3(Mx.T(hi), mv, hi));
                compLaw &= Mx.Eq(Mx.Mul(m.EtaM, Q.Mul3(hg, m.EtaM, hgi)), Q.Mul3(Mx.T(hi), mv, hi));
            }
            prev = g;
            inertias.Add(new { element = name, vector = Q.I3(iv), adjoint = Q.I3(ia) });
        }
        rep.Check($"{t}/sampled-elements-in-group", groupOk, $"{elements.Count} exact rational elements (Cayley transforms incl. pure non-compact ones{(spinElements.Count > 0 ? ", and images of spin-group products" : "")}) satisfy g^T eta g = eta");
        rep.Check($"{t}/vector-form-transformation-law", lawVec && compLaw, $"M(g.phi0) = eta g eta g^-1 is symmetric and equals g^-T M0 g^-1; M(h g.phi0) = h^-T M(g.phi0) h^-1 on {elements.Count - 1} consecutive pairs (sampled, exact)");
        rep.Check($"{t}/vector-form-positive-at-sampled-points", posVec, $"inertia ({m.N},0,0) at all {elements.Count} sampled points");
        rep.Check($"{t}/adjoint-form-transformation-law", lawAd, $"-tr(X sigma Y sigma) at sigma = g eta g^-1 equals Ad(g)^-T M0 Ad(g)^-1 at all sampled points");
        rep.Check($"{t}/adjoint-form-positive-at-sampled-points", posAd, $"inertia ({m.DimG},0,0) at all {elements.Count} sampled points");
        rep.Check($"{t}/involution-is-quadratic-in-negative-plane-form", formOk, $"sigma_phi = 1 - 2 (-1)^q T(omega_phi), T^a_b = omega^(a J) omega_(b J), omega_phi = g.(e_{m.P} ^ ... ^ e_{m.N - 1}), at all sampled points");
        table["sampledInertia"] = inertias;

        // stabiliser of the negative-plane form
        var masks = new Dictionary<int, int>();
        var images = m.Basis.Select(x => Ext.Act(x, m.Omega0)).ToList();
        foreach (var im in images) foreach (int mask in im.Keys) if (!masks.ContainsKey(mask)) masks[mask] = masks.Count;
        var rows = images.Select(im =>
        {
            var row = new Fr[System.Math.Max(masks.Count, 1)];
            for (int i = 0; i < row.Length; i++) row[i] = Fr.Zero;
            foreach (var (mask, c) in im) row[masks[mask]] = c;
            return row;
        }).ToList();
        int orbitDim = Mx.Rank(rows);
        bool compactKill = m.CompactIdx.All(a => images[a].Count == 0);
        rep.Check($"{t}/negative-plane-form-stabiliser-is-k", orbitDim == nn && compactKill,
            $"X -> X.omega0 has rank {orbitDim} (orbit dimension = coset dimension {nn}); kernel = the {nc} compact generators exactly");
        table["negativePlaneForm"] = new { degree = m.Qn, components = Binomial(m.N, m.Qn), orbitDimension = orbitDim, stabiliserDimension = m.DimG - orbitDim };

        // ---------------------------------------------------------------- spinor forms
        if (m.HasSpinor && spinorChecks) table["spinor"] = SpinorChecks(rep, m, spinElements, rng);

        // ---------------------------------------------------------------- invariant-form counts
        if (countForms) table["kInvariantForms"] = CountForms(rep, m, spinorChecks);

        // ---------------------------------------------------------------- nonlinear gauge invariance at jets
        bool covF = true, covD = true, dL = true, glob = true, energy = true;
        int jetSamples = 0;
        foreach (var (name, g) in elements.Take(4))
        {
            var r = JetInvariance(m, rng, g, elements[(jetSamples + 1) % elements.Count].G);
            covF &= r.CovF; covD &= r.CovD; dL &= r.DeltaLZero; glob &= r.GlobalInvariant; energy &= r.MagneticPositive;
            jetSamples++;
        }
        rep.Check($"{t}/dressed-lagrangian-local-gauge-invariance", covF && covD && dL,
            $"at {jetSamples} random rational jets (A, dA, M, dM at non-base coset points; gauge parameter with first and second derivatives): delta F = [lambda,F], delta(DM) = -lambda^T DM - DM lambda, and delta L = 0 exactly for L = -1/4 M_ad(F,F) + (f^2/8) tr(M^-1 DM M^-1 DM)");
        rep.Check($"{t}/dressed-lagrangian-global-invariance-finite", glob, $"L(h.fields) = L(fields) exactly for finite rational h in the group, including non-compact h, at {jetSamples} jets");
        var frozenJet = JetInvariance(m, rng, elements[0].G, elements[1].G, freezeForm: true);
        rep.Check($"{t}/control-jet-test-detects-a-non-transforming-form", !frozenJet.DeltaLZero && !frozenJet.CovD && frozenJet.CovF,
            "same jet code with the form held fixed while A transforms: delta L != 0 and D M is not covariant (F still is). The invariance checks above can fail");
        rep.Check($"{t}/dressed-form-positive-on-field-strengths", energy, $"M_ad(F_mn, F_mn) > 0 for every nonzero component at the sampled non-base points");

        // ---------------------------------------------------------------- gauge sector
        table["gauge"] = GaugeSector(rep, m);
        return table;

        Fr[,] SafeCayley(Func<Fr[,]> gen)
        {
            for (int attempt = 0; attempt < 20; attempt++)
            {
                try { return Q.Cayley(gen()); } catch (InvalidOperationException) { }
            }
            throw new InvalidOperationException("no invertible Cayley sample");
        }
    }

    private static long Binomial(int n, int k)
    {
        long r = 1;
        for (int i = 1; i <= k; i++) r = r * (n - k + i) / i;
        return r;
    }

    // ------------------------------------------------------------------------------------------------ spinor

    private static object SpinorChecks(Report rep, CosetModel m, List<(string Name, CM S, CM Sinv, Fr[,] G)> spinElements, Rng rng)
    {
        string t = m.Tag;
        int half = m.PlusIdx.Length;
        var bs = m.BS!;
        var id = CM.Id(bs.N);
        bool bsOk = bs.IsHermitian() && bs.Mul(bs).Eq(id) && bs.Preserves(m.PlusIdx);
        var rho = m.Basis.Select(m.Rho).ToArray();
        bool repOk = true;
        // representation property on a sample of commutators, and Clifford covariance [rho(X), gamma(v)] = gamma(X v)
        for (int s = 0; s < 12; s++)
        {
            int a = rng.Next(0, m.DimG - 1), b = rng.Next(0, m.DimG - 1);
            var lhs = rho[a].Mul(rho[b]).Sub(rho[b].Mul(rho[a]));
            repOk &= lhs.Eq(m.Rho(Mx.Comm(m.Basis[a], m.Basis[b])));
        }
        bool invOk = true, chiralOk = true;
        int frozenInvariant = 0;
        for (int a = 0; a < m.DimG; a++)
        {
            invOk &= rho[a].Dagger().Mul(bs).Add(bs.Mul(rho[a])).IsZero();
            chiralOk &= rho[a].Preserves(m.PlusIdx);
            if (rho[a].Dagger().Add(rho[a]).IsZero()) frozenInvariant++;
        }
        var bsPlus = bs.Restrict(m.PlusIdx);
        var inB = bsPlus.Inertia();
        var inB638 = Phase638.Inertia.OfHermitian(bsPlus.ToGMat());
        var theta0 = m.ThetaFromForm(m.Omega0);
        var m0 = m.SpinorFormFromForm(m.Omega0);
        bool baseOk = theta0.Eq(bs) && m0.Eq(id);
        var in0 = m0.Restrict(m.PlusIdx).Inertia();
        var in0b = Phase638.Inertia.OfHermitian(m0.Restrict(m.PlusIdx).ToGMat());
        rep.Check($"{t}/spinor-invariant-form", bsOk && repOk && invOk && chiralOk && inB == (half / 2, half / 2, 0) && inB638 == (half / 2, half / 2, 0),
            $"B_S = {(m.PhaseIsI ? "i " : "")}gamma_{m.P}...gamma_{m.N - 1} is Hermitian, squares to 1, is preserved by all {m.DimG} generators, preserves chirality; inertia on the half-spinor {Q.I3(inB)} (phase638 routine: ({inB638.Pos},{inB638.Neg},{inB638.Zero}))");
        rep.Check($"{t}/spinor-dressed-form-base-point", baseOk && in0 == (half, 0, 0) && in0b == (half, 0, 0) && frozenInvariant == m.CompactIdx.Length,
            $"Theta0 = Clifford image of the negative-plane form = B_S; M_S0 = B_S Theta0 = 1, inertia {Q.I3(in0)} on the half-spinor; preserved by exactly {frozenInvariant} generators (the compact ones)");

        bool law = true, pos = true, inf = true, epsLaw = true, leftK = true, leftBoostChanges = true;
        var list = new List<object>();
        // an exact compact spin element for the left-multiplication test
        int ci = m.Labels[m.CompactIdx[0]].I, cj = m.Labels[m.CompactIdx[0]].J;
        var (kEl, _) = m.PlaneElement(ci, cj, Q.F(3, 5), Q.F(4, 5));
        int bi = m.Labels[m.NonCompactIdx[0]].I, bj = m.Labels[m.NonCompactIdx[0]].J;
        var (bEl, _) = m.PlaneElement(bi, bj, Q.F(5, 4), Q.F(3, 4));
        foreach (var (name, s, si, g) in spinElements)
        {
            var omega = m.OmegaAt(g);
            var theta = m.ThetaFromForm(omega);
            var ms = bs.Mul(theta);
            // transformation law: Theta_phi = S Theta0 S^-1 and M_S = S^-dagger M_S0 S^-1
            law &= theta.Eq(s.Mul(theta0).Mul(si));
            law &= ms.Eq(si.Dagger().Mul(si));
            var inn = ms.Restrict(m.PlusIdx).Inertia();
            pos &= ms.IsHermitian() && inn == (half, 0, 0);
            list.Add(new { element = name, halfSpinorInertia = Q.I3(inn) });
            // infinitesimal law with the form transforming: rho^dagger M + M rho + delta_X M = 0, delta_X M = B_S Theta(X.omega)
            for (int a = 0; a < m.DimG; a++)
            {
                var dM = bs.Mul(m.ThetaFromForm(Ext.Act(m.Basis[a], omega)));
                inf &= rho[a].Dagger().Mul(ms).Add(ms.Mul(rho[a])).Add(dM).IsZero();
            }
            // the draft-style group-valued field: eps = S^-1 (so that right multiplication eps -> eps h is the gauge action)
            // M(eps) = eps^dagger P eps with P = M_S0 = 1; equals B_S (eps^-1 Theta0 eps)
            var eps = si; var epsInv = s;
            var mEps = eps.Dagger().Mul(eps);
            epsLaw &= mEps.Eq(ms) && mEps.Eq(bs.Mul(epsInv.Mul(theta0).Mul(eps)));
            // right multiplication by h: M -> h^dagger M h
            var h = bEl.Mul(kEl);
            var epsH = eps.Mul(h);
            epsLaw &= epsH.Dagger().Mul(epsH).Eq(h.Dagger().Mul(mEps).Mul(h));
            // left multiplication by K leaves M unchanged, by a boost changes it
            var kEps = kEl.Mul(eps);
            leftK &= kEps.Dagger().Mul(kEps).Eq(mEps);
            var bEps = bEl.Mul(eps);
            leftBoostChanges &= !bEps.Dagger().Mul(bEps).Eq(mEps);
        }
        rep.Check($"{t}/spinor-form-transformation-law", law, $"Theta_phi (linear in the negative-plane form) = S Theta0 S^-1 and M_S(phi) = B_S Theta_phi = S^-dagger S^-1 at {spinElements.Count} sampled spin elements");
        rep.Check($"{t}/spinor-form-positive-at-sampled-points", pos, $"Hermitian with inertia ({half},0,0) on the half-spinor at every sampled point");
        rep.Check($"{t}/spinor-form-infinitesimal-covariance", inf, $"rho(X)^dagger M_S + M_S rho(X) + B_S Theta(X.omega) = 0 for all {m.DimG} generators at {spinElements.Count} non-base points (the form transforms with the coset field)");
        rep.Check($"{t}/group-valued-field-gives-the-dressed-form", epsLaw && leftK && leftBoostChanges,
            "M(eps) = eps^dagger P eps = B_S (eps^-1 Theta0 eps); eps -> eps h gives h^dagger M h; eps -> k eps (k compact) leaves M unchanged; eps -> b eps (b a boost) changes M");
        // differential of eps -> eps^dagger eps at the identity
        int rankD = Mx.Rank(rho.Select(r => Flatten(r.Dagger().Add(r))));
        rep.Check($"{t}/group-valued-field-modulo-k-is-the-coset-field", rankD == m.NonCompactIdx.Length,
            $"d(eps^dagger P eps) at eps = 1 has rank {rankD} on the {m.DimG} internal directions; its kernel is k ({m.DimG - rankD})");
        return new { halfSpinorDim = half, invariantFormInertia = Q.I3(inB), dressedBaseInertia = Q.I3(in0), sampled = list, differentialRank = rankD };
    }

    private static Fr[] Flatten(CM c) => Mx.Flat(c.Re).Concat(Mx.Flat(c.Im)).ToArray();

    // ------------------------------------------------------------------------------------------------ form counts

    private static FormCounts CountForms(Report rep, CosetModel m, bool spinor)
    {
        string t = m.Tag;
        var kGens = m.CompactIdx;
        // vector
        var vecRep = kGens.Select(a => m.Basis[a]).ToList();
        int vecCount = vecRep.Count == 0 ? m.N * (m.N + 1) / 2 : Q.SymmetricCount(Q.InvariantPairings(vecRep, vecRep));
        // adjoint, block by block over the K-invariant subspaces so(p), so(q), p
        var blocks = new List<(string Name, int[] Idx)>
        {
            ("so(p)", Enumerable.Range(0, m.DimG).Where(a => m.Labels[a].J < m.P).ToArray()),
            ("so(q)", Enumerable.Range(0, m.DimG).Where(a => m.Labels[a].I >= m.P).ToArray()),
            ("p", m.NonCompactIdx),
        };
        blocks = blocks.Where(b => b.Idx.Length > 0).ToList();
        bool blockInvariant = true;
        foreach (int a in kGens)
            foreach (var b in blocks)
            {
                var inSet = new bool[m.DimG];
                foreach (int i in b.Idx) inSet[i] = true;
                for (int i = 0; i < m.DimG; i++) for (int j = 0; j < m.DimG; j++) if (inSet[i] != inSet[j] && !m.Ad[a][i, j].IsZero) blockInvariant = false;
            }
        var adCounts = new Dictionary<string, int>();
        int adTotal = 0, pCount = 0;
        for (int u = 0; u < blocks.Count; u++)
            for (int v = u; v < blocks.Count; v++)
            {
                var ru = kGens.Select(a => Sub(m.Ad[a], blocks[u].Idx)).ToList();
                var rv = kGens.Select(a => Sub(m.Ad[a], blocks[v].Idx)).ToList();
                int count;
                if (ru.Count == 0) count = u == v ? blocks[u].Idx.Length * (blocks[u].Idx.Length + 1) / 2 : blocks[u].Idx.Length * blocks[v].Idx.Length;
                else
                {
                    var sol = Q.InvariantPairings(ru, rv);
                    count = u == v ? Q.SymmetricCount(sol) : sol.Count;
                }
                adCounts[$"{blocks[u].Name} x {blocks[v].Name}"] = count;
                adTotal += count;
                if (u == v && blocks[u].Name == "p") pCount = count;
            }
        int spinCount = -1;
        string spinDetail = "not computed";
        if (spinor && m.HasSpinor)
        {
            var bsPlus = m.BS!.Restrict(m.PlusIdx);
            bool diag = true;
            for (int i = 0; i < bsPlus.N; i++) for (int j = 0; j < bsPlus.N; j++) if (i != j && (!bsPlus.Re[i, j].IsZero || !bsPlus.Im[i, j].IsZero)) diag = false;
            if (diag)
            {
                var posIdx = Enumerable.Range(0, bsPlus.N).Where(i => bsPlus.Re[i, i].Sign > 0).ToArray();
                var negIdx = Enumerable.Range(0, bsPlus.N).Where(i => bsPlus.Re[i, i].Sign < 0).ToArray();
                var rhoPlus = kGens.Select(a => m.Rho(m.Basis[a]).Restrict(m.PlusIdx)).ToList();
                bool pres = rhoPlus.All(r => r.Preserves(posIdx));
                var rp = rhoPlus.Select(r => r.Restrict(posIdx).Realify()).ToList();
                var rn = rhoPlus.Select(r => r.Restrict(negIdx).Realify()).ToList();
                int cpp = Q.SymmetricCount(Q.InvariantPairings(rp, rp));
                int cnn = Q.SymmetricCount(Q.InvariantPairings(rn, rn));
                int cpn = Q.InvariantPairings(rp, rn).Count;
                spinCount = cpp + cnn + cpn;
                spinDetail = $"B_S-positive block ({posIdx.Length} complex): {cpp}; B_S-negative block ({negIdx.Length} complex): {cnn}; cross: {cpn}; blocks K-invariant: {pres}";
                blockInvariant &= pres;
            }
        }
        rep.Check($"{t}/k-invariant-form-counts", blockInvariant,
            $"K-invariant symmetric forms: vector {vecCount}; adjoint {adTotal} ({string.Join(", ", adCounts.Select(kv => kv.Key + ": " + kv.Value))}); coset tangent space p: {pCount}; half-spinor (real symmetric on the realification): {spinCount} ({spinDetail})");
        return new FormCounts(vecCount, adTotal, adCounts, pCount, spinCount, spinDetail);
    }

    private static Fr[,] Sub(Fr[,] a, int[] idx)
    {
        var r = Mx.Zero(idx.Length);
        for (int i = 0; i < idx.Length; i++) for (int j = 0; j < idx.Length; j++) r[i, j] = a[idx[i], idx[j]];
        return r;
    }

    // ------------------------------------------------------------------------------------------------ jets

    private sealed record JetResult(bool CovF, bool CovD, bool DeltaLZero, bool GlobalInvariant, bool MagneticPositive);

    private static JetResult JetInvariance(CosetModel m, Rng rng, Fr[,] g, Fr[,] h, bool freezeForm = false)
    {
        var eta = m.EtaM;
        var gi = Lx.Inverse(g);
        var mm = Mx.Mul(Mx.T(gi), gi);
        var a = new Fr[4][,]; var da = new Fr[4][][,]; var dm = new Fr[4][,];
        var dl = new Fr[4][,]; var ddl = new Fr[4][][,];
        var lam = m.RandomAlgebra(rng, 3, 2);
        for (int mu = 0; mu < 4; mu++)
        {
            a[mu] = m.RandomAlgebra(rng, 2, 3);
            da[mu] = new Fr[4][,];
            for (int nu = 0; nu < 4; nu++) da[mu][nu] = m.RandomAlgebra(rng, 2, 2);
            var y = m.RandomAlgebra(rng, 2, 3);
            dm[mu] = Mx.Scale(-Fr.One, Mx.Add(Mx.Mul(Mx.T(y), mm), Mx.Mul(mm, y)));
            dl[mu] = m.RandomAlgebra(rng, 2, 2);
            ddl[mu] = new Fr[4][,];
        }
        for (int mu = 0; mu < 4; mu++)
            for (int nu = mu; nu < 4; nu++) { ddl[mu][nu] = m.RandomAlgebra(rng, 2, 3); ddl[nu][mu] = ddl[mu][nu]; }

        var l0 = Lagrangian(m, a, da, mm, dm, out var f, out var dM, out bool positive);

        // infinitesimal local variation
        var dA = new Fr[4][,]; var ddA = new Fr[4][][,]; var ddM = new Fr[4][,];
        var dMm = freezeForm ? Mx.Zero(m.N) : Mx.Scale(-Fr.One, Mx.Add(Mx.Mul(Mx.T(lam), mm), Mx.Mul(mm, lam)));
        for (int nu = 0; nu < 4; nu++) dA[nu] = Mx.Add(Mx.Scale(-Fr.One, dl[nu]), Mx.Comm(lam, a[nu]));
        for (int mu = 0; mu < 4; mu++)
        {
            ddA[mu] = new Fr[4][,];
            for (int nu = 0; nu < 4; nu++)
                ddA[mu][nu] = Mx.Lin((-Fr.One, ddl[mu][nu]), (Fr.One, Mx.Comm(dl[mu], a[nu])), (Fr.One, Mx.Comm(lam, da[mu][nu])));
            ddM[mu] = freezeForm ? Mx.Zero(m.N) : Mx.Scale(-Fr.One, Mx.Lin(
                (Fr.One, Mx.Mul(Mx.T(dl[mu]), mm)), (Fr.One, Mx.Mul(Mx.T(lam), dm[mu])),
                (Fr.One, Mx.Mul(dm[mu], lam)), (Fr.One, Mx.Mul(mm, dl[mu]))));
        }
        bool covF = true, covD = true;
        var varF = new Fr[4][][,]; var varD = new Fr[4][,];
        for (int mu = 0; mu < 4; mu++)
        {
            varF[mu] = new Fr[4][,];
            for (int nu = 0; nu < 4; nu++)
            {
                varF[mu][nu] = Mx.Lin((Fr.One, ddA[mu][nu]), (-Fr.One, ddA[nu][mu]), (Fr.One, Mx.Comm(dA[mu], a[nu])), (Fr.One, Mx.Comm(a[mu], dA[nu])));
                covF &= Mx.Eq(varF[mu][nu], Mx.Comm(lam, f[mu][nu]));
            }
            varD[mu] = Mx.Lin((Fr.One, ddM[mu]),
                (-Fr.One, Mx.Mul(Mx.T(dA[mu]), mm)), (-Fr.One, Mx.Mul(Mx.T(a[mu]), dMm)),
                (-Fr.One, Mx.Mul(dMm, a[mu])), (-Fr.One, Mx.Mul(mm, dA[mu])));
            covD &= Mx.Eq(varD[mu], Mx.Scale(-Fr.One, Mx.Add(Mx.Mul(Mx.T(lam), dM[mu]), Mx.Mul(dM[mu], lam))));
        }
        var sigma = Mx.Mul(eta, mm);
        var dSigma = Mx.Mul(eta, dMm);
        var minv = Lx.Inverse(mm);
        var dMinv = Mx.Scale(-Fr.One, Q.Mul3(minv, dMm, minv));
        var deltaL = Fr.Zero;
        for (int mu = 0; mu < 4; mu++)
        {
            for (int nu = 0; nu < 4; nu++)
            {
                var gg = (Fr)(Gauge.Metric[mu] * Gauge.Metric[nu]);
                var fs = Mx.Mul(f[mu][nu], sigma);
                var t1 = Lx.TrMul(Mx.Mul(varF[mu][nu], sigma), fs);
                var t2 = Lx.TrMul(Mx.Mul(f[mu][nu], dSigma), fs);
                // -1/4 * ( -tr(F s F s) ) -> variation +1/4 * 2 (t1 + t2)
                deltaL += gg * Q.F(1, 2) * (t1 + t2);
            }
            var md = Mx.Mul(minv, dM[mu]);
            var u1 = Lx.TrMul(Mx.Mul(dMinv, dM[mu]), md);
            var u2 = Lx.TrMul(Mx.Mul(minv, varD[mu]), md);
            deltaL += (Fr)Gauge.Metric[mu] * Q.F(F2, 8) * Q.F(2) * (u1 + u2);
        }

        // finite global transformation by h
        var hi = Lx.Inverse(h);
        var hit = Mx.T(hi);
        var a2 = a.Select(x => Q.Mul3(h, x, hi)).ToArray();
        var da2 = da.Select(row => row.Select(x => Q.Mul3(h, x, hi)).ToArray()).ToArray();
        var m2 = Q.Mul3(hit, mm, hi);
        var dm2 = dm.Select(x => Q.Mul3(hit, x, hi)).ToArray();
        var l1 = Lagrangian(m, a2, da2, m2, dm2, out _, out _, out bool positive2);
        return new JetResult(covF, covD, deltaL.IsZero, (l0 - l1).IsZero, positive && positive2);
    }

    private static Fr Lagrangian(CosetModel m, Fr[][,] a, Fr[][][,] da, Fr[,] mm, Fr[][,] dm, out Fr[][][,] f, out Fr[][,] dM, out bool positive)
    {
        var sigma = Mx.Mul(m.EtaM, mm);
        var minv = Lx.Inverse(mm);
        f = new Fr[4][][,]; dM = new Fr[4][,];
        var l = Fr.Zero;
        positive = true;
        for (int mu = 0; mu < 4; mu++)
        {
            f[mu] = new Fr[4][,];
            for (int nu = 0; nu < 4; nu++)
            {
                f[mu][nu] = Mx.Lin((Fr.One, da[mu][nu]), (-Fr.One, da[nu][mu]), (Fr.One, Mx.Comm(a[mu], a[nu])));
                var fs = Mx.Mul(f[mu][nu], sigma);
                var norm = -Lx.TrMul(fs, fs);
                if (mu != nu && norm.Sign <= 0) positive = false;
                l += (Fr)(Gauge.Metric[mu] * Gauge.Metric[nu]) * Q.F(-1, 4) * norm;
            }
            dM[mu] = Mx.Lin((Fr.One, dm[mu]), (-Fr.One, Mx.Mul(Mx.T(a[mu]), mm)), (-Fr.One, Mx.Mul(mm, a[mu])));
            var md = Mx.Mul(minv, dM[mu]);
            l += (Fr)Gauge.Metric[mu] * Q.F(F2, 8) * Lx.TrMul(md, md);
        }
        return l;
    }

    // ------------------------------------------------------------------------------------------------ gauge sector

    public static GaugeSpec DressedSpec(CosetModel m, long f2, string name)
    {
        int dp = m.NonCompactIdx.Length;
        var c = new long[m.DimG, dp];
        for (int a = 0; a < m.DimG; a++)
        {
            // D M at the base point for the field A = X_a: -(X^T + X) = -2 sum_i C[a,i] pi_i
            var sym = Mx.Scale(Q.F(1, 2), Mx.Add(Mx.T(m.Basis[a]), m.Basis[a]));
            var co = m.CoordsOf(sym);
            if (!Mx.Eq(Mx.Combo(m.Basis, co), sym)) throw new InvalidOperationException("symmetric part not in the algebra");
            for (int i = 0; i < m.DimG; i++)
            {
                int pi = Array.IndexOf(m.NonCompactIdx, i);
                if (pi < 0) { if (!co[i].IsZero) throw new InvalidOperationException("compact component in a symmetric part"); continue; }
                if (!co[i].D.IsOne) throw new InvalidOperationException("non-integer coupling");
                c[a, pi] = (long)co[i].N;
            }
        }
        var gp = new long[dp, dp];
        for (int i = 0; i < dp; i++)
            for (int j = 0; j < dp; j++)
            {
                var v = Lx.TrMul(m.Basis[m.NonCompactIdx[i]], m.Basis[m.NonCompactIdx[j]]);
                gp[i, j] = (long)v.N;
            }
        return new GaugeSpec { Name = name, DG = m.DimG, DP = dp, GramA = Q.ToLong(m.GramAd0), GramP = gp, C = c, F2 = f2 };
    }

    public static GaugeSpec UndressedSpec(CosetModel m) =>
        new() { Name = $"{m.Tag} undressed invariant form", DG = m.DimG, DP = 0, GramA = Q.ToLong(m.GramInv), GramP = new long[0, 0], C = new long[m.DimG, 0], F2 = 0 };

    public static object ShellRow(ShellResult r) => new
    {
        xi = r.Xi, xiSquared = r.XiSquared, positive = r.Pos, negative = r.Neg, zero = r.Zero, kernelDimension = r.KernelDim,
        gaugeDimension = r.GaugeDim, gaugeVectorsInKernel = r.GaugeInKernel, nonSimpleRoots = r.NonSimple,
    };

    private static object GaugeSector(Report rep, CosetModel m)
    {
        string t = m.Tag;
        int nc = m.CompactIdx.Length, nn = m.NonCompactIdx.Length;
        var dressed = DressedSpec(m, F2, $"{t} dressed");
        var undressed = UndressedSpec(m);

        // structure of the quadratic form
        bool gramDiag = true, massOk = true;
        for (int a = 0; a < m.DimG; a++) for (int b = 0; b < m.DimG; b++) if (a != b && dressed.GramA[a, b] != 0) gramDiag = false;
        var massSquares = new HashSet<Fr>();
        for (int i = 0; i < nn; i++)
        {
            int a = m.NonCompactIdx[i];
            for (int j = 0; j < nn; j++) if ((dressed.C[a, j] != 0) != (i == j)) massOk = false;
            massSquares.Add(Fr.Of(F2 * dressed.GramP[i, i] * dressed.C[a, i] * dressed.C[a, i], dressed.GramA[a, a]));
        }
        foreach (int a in m.CompactIdx) for (int j = 0; j < nn; j++) if (dressed.C[a, j] != 0) massOk = false;
        rep.Check($"{t}/quadratic-form-structure", gramDiag && massOk && massSquares.Count == 1 && massSquares.First().Sign > 0,
            $"at the base point the dressed gauge form is diagonal and positive on all {m.DimG} generators; D M = -2 (A_p + d pi): the {nc} compact components have no non-derivative term, the {nn} non-compact ones have one of a single common mass^2 = {string.Join(",", massSquares)} (f^2 = {F2}, unit gauge coupling), entering only through (A_p + d pi)");

        // gauge invariance of the quadratic form and off-shell rank
        bool gaugeOk = true;
        var offRows = new List<object>();
        foreach (var xi in OffShell)
        {
            var q = Gauge.Symbol(dressed, xi);
            gaugeOk &= Gauge.GaugeVectorsInKernel(dressed, xi, q);
            var (p, n, z) = Gauge.OffShellInertia(dressed, xi);
            gaugeOk &= z == m.DimG;
            offRows.Add(new { xi, xiSquared = Gauge.Sq(xi), inertia = $"({p},{n},{z})" });
        }
        rep.Check($"{t}/quadratic-form-gauge-invariance", gaugeOk,
            $"all {m.DimG} linearised gauge directions (delta A = xi lambda, delta pi = -lambda_p: the coset scalars are pure gauge under the non-compact transformations) are in the kernel at generic covectors, and the kernel is exactly {m.DimG}-dimensional off shell");

        var nullRows = NullShells.Select(xi => Gauge.Residue(dressed, xi)).ToList();
        var massRows = MassiveShells.Select(xi => Gauge.Residue(dressed, xi)).ToList();
        bool nullOk = nullRows.All(r => r.Pos == 2 * nc && r.Neg == 0 && r.NonSimple == 0 && r.GaugeInKernel);
        bool massiveOk = massRows.All(r => r.Pos == 3 * nn && r.Neg == 0 && r.NonSimple == 0 && r.GaugeInKernel);
        rep.Check($"{t}/dressed-null-cone-residue", nullOk,
            $"residue inertia at {nullRows.Count} null covectors: ({nullRows[0].Pos},{nullRows[0].Neg}) with {nullRows[0].Zero} zeros = gauge radical {nullRows[0].GaugeDim}: {2 * nc} = 2 x {nc} healthy massless polarisations, no wrong-sign and no non-simple roots");
        rep.Check($"{t}/dressed-massive-shell-residue", massiveOk,
            $"residue inertia at {massRows.Count} covectors with xi^2 = {F2} (incl. the rest frame): ({massRows[0].Pos},{massRows[0].Neg}) with {massRows[0].Zero} zeros = gauge radical {massRows[0].GaugeDim}: {3 * nn} = 3 x {nn} healthy massive polarisations, no wrong-sign and no non-simple roots");

        var comp = Gauge.ShellCompleteness(dressed, KSpatial, massSquares.ToList());
        long expectNull = 2L * nc, expectMass = 3L * nn;
        rep.Check($"{t}/dressed-shell-list-complete", comp.Complete && comp.NullExponent == expectNull && comp.MassiveExponent == expectMass,
            $"gauge-reduced determinant in omega at k = ({KSpatial[1]},{KSpatial[2]},{KSpatial[3]}), {comp.Blocks} blocks: {comp.Summary}; total exponents null {comp.NullExponent}, massive {comp.MassiveExponent}: no other characteristic roots (in particular none at spacelike xi)");

        var undRows = NullShells.Select(xi => Gauge.Residue(undressed, xi)).ToList();
        bool undOk = undRows.All(r => r.Pos == 2 * nc && r.Neg == 2 * nn && r.NonSimple == 0);
        rep.Check($"{t}/control-undressed-invariant-form-has-wrong-sign-modes", undOk,
            $"same code, fixed invariant form -tr(XY), no coset field: residue ({undRows[0].Pos},{undRows[0].Neg}) at the null cone: {System.Math.Min(2 * nc, 2 * nn)} wrong-sign polarisations whichever overall sign is chosen");

        // wrong sign of the coset coefficient
        var wrong = DressedSpec(m, -F2, $"{t} dressed, negative coset coefficient");
        var wrongTimelike = MassiveShells.Select(xi => Gauge.Residue(wrong, xi)).ToList();
        var wrongSpacelike = new long[][] { [3, 5, 0, 0], [0, 4, 0, 0], [8, 4, 8, 0] }.Select(xi => Gauge.Residue(wrong, xi)).ToList();
        bool wrongOk = wrongTimelike.All(r => r.Pos == 0 && r.Neg == 0 && r.NonSimple == 0) && wrongSpacelike.All(r => r.Pos + r.Neg + r.NonSimple == 3 * nn);
        rep.Check($"{t}/negative-coset-coefficient-is-tachyonic", wrongOk,
            $"with f^2 -> -{F2} there is no root at xi^2 = +{F2}; the {3 * nn} massive roots sit at spacelike xi^2 = -{F2} (residue split there ({wrongSpacelike[0].Pos},{wrongSpacelike[0].Neg},{wrongSpacelike[0].NonSimple} non-simple) at xi = (3,5,0,0)): exponential growth at small spatial momentum. The coset coefficient must be positive");

        // the dressed gauge form is a family: independent positive coefficients on so(p), so(q), p
        object? family = null;
        if (m.P == 6 && m.Qn == 4)
        {
            GaugeSpec Fam(long aP, long aQ, long aNc, string name)
            {
                var sp = DressedSpec(m, F2, name);
                for (int a = 0; a < m.DimG; a++)
                    sp.GramA[a, a] *= !m.Compact[a] ? aNc : m.Labels[a].J < m.P ? aP : aQ;
                return sp;
            }
            var fam = Fam(2, 3, 4, $"{t} dressed, coefficients (2,3,4)");
            long[][] shell4 = [[2, 0, 0, 0], [5, 4, 2, 1], [3, 1, 2, 0]];
            var famNull = NullShells.Select(xi => Gauge.Residue(fam, xi)).ToList();
            var famMass = shell4.Select(xi => Gauge.Residue(fam, xi)).ToList();
            var famOld = MassiveShells.Select(xi => Gauge.Residue(fam, xi)).ToList();
            var famComp = Gauge.ShellCompleteness(fam, KSpatial, [Q.F(4)]);
            var bad = Fam(2, 3, -1, $"{t} dressed, non-compact coefficient negative");
            var badNull = NullShells.Select(xi => Gauge.Residue(bad, xi)).ToList();
            var badTime = MassiveShells.Concat(shell4).Select(xi => Gauge.Residue(bad, xi)).ToList();
            var badSpace = new long[][] { [3, 5, 0, 0], [8, 4, 8, 0] }.Select(xi => Gauge.Residue(bad, xi)).ToList();
            var badComp = Gauge.ShellCompleteness(bad, KSpatial, [Q.F(-16)]);
            bool famOk = famNull.All(r => r.Pos == 2 * nc && r.Neg == 0 && r.NonSimple == 0) && famMass.All(r => r.Pos == 3 * nn && r.Neg == 0 && r.NonSimple == 0)
                && famOld.All(r => r.Pos + r.Neg + r.NonSimple == 0) && famComp.Complete && famComp.MassiveExponent == 3 * nn;
            bool badOk = badNull.All(r => r.Pos == 2 * nc && r.Neg == 0) && badTime.All(r => r.Pos + r.Neg + r.NonSimple == 0)
                && badSpace.All(r => r.Pos + r.Neg == 3 * nn) && badComp.Complete && badComp.MassiveExponent == 3 * nn;
            rep.Check($"{t}/dressed-form-family-positive-cone", famOk && badOk,
                $"independent coefficients (so(6), so(4), p) = (2,3,4): still (42,0) massless and (72,0) massive, now at xi^2 = f^2/a_p = 4; with the p coefficient negative (2,3,-1), which is the sign pattern of the undressed invariant form: no timelike massive shell, the {3 * nn} roots sit at spacelike xi^2 = -16 with residue split ({badSpace[0].Pos},{badSpace[0].Neg}). The gauge coefficients must each be positive; they are not tied to each other or to the coset coefficient");
            family = new
            {
                coefficients = new[] { 2, 3, 4 }, nullCone = famNull.Select(ShellRow).ToList(), massiveShellXiSquared4 = famMass.Select(ShellRow).ToList(),
                negativeNonCompactCoefficient = new { nullCone = badNull.Select(ShellRow).ToList(), spacelikeShell = badSpace.Select(ShellRow).ToList() },
            };
        }

        return new
        {
            dressedFormFamily = family,
            conventions = "signature (+,-,-,-); L2 = 1/2 v^T Q(xi) v; healthy = positive residue of dQ/d omega on ker Q at a future-directed root",
            cosetCoefficient = F2,
            massSquared = massSquares.Select(x => x.ToString()).ToArray(),
            fieldComponents = dressed.Dim,
            offShell = offRows,
            nullCone = nullRows.Select(ShellRow).ToList(),
            massiveShell = massRows.Select(ShellRow).ToList(),
            shellCompleteness = new { complete = comp.Complete, comp.Summary, nullExponent = comp.NullExponent, massiveExponent = comp.MassiveExponent },
            propagatingModes = new { masslessHealthy = nullRows[0].Pos, massiveHealthy = massRows[0].Pos, wrongSign = nullRows[0].Neg + massRows[0].Neg, total = nullRows[0].Pos + massRows[0].Pos },
            undressedNullCone = undRows.Select(ShellRow).ToList(),
            negativeCosetCoefficient = new { timelikeShell = wrongTimelike.Select(ShellRow).ToList(), spacelikeShell = wrongSpacelike.Select(ShellRow).ToList() },
        };
    }
}
