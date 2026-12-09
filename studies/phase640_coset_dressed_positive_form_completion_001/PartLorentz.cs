using Phase633;
using Phase639;

namespace Phase640;

/// <summary>
/// Item 4: the Lorentz question. Tied reading: the internal fibre is N = Sym^2(T*) with the trace-reversed form
/// (phase639 conventions: g = diag(+,-,-,-), coordinate basis h_{mu nu}, mu &lt;= nu, rational Gram matrix).
/// </summary>
public static class PartLorentz
{
    private static readonly (int A, int B)[] Pairs = BuildPairs();
    private static (int, int)[] BuildPairs()
    {
        var l = new List<(int, int)>();
        for (int a = 0; a < 4; a++) for (int b = a; b < 4; b++) l.Add((a, b));
        return l.ToArray();
    }

    private static Fr[,] ToSym(Fr[] h)
    {
        var m = Mx.Zero(4);
        for (int k = 0; k < 10; k++) { m[Pairs[k].A, Pairs[k].B] = h[k]; m[Pairs[k].B, Pairs[k].A] = h[k]; }
        return m;
    }

    private static Fr[] FromSym(Fr[,] m) => Pairs.Select(p => m[p.A, p.B]).ToArray();

    private static Fr[] Unit(int k)
    {
        var v = new Fr[10];
        for (int i = 0; i < 10; i++) v[i] = i == k ? Fr.One : Fr.Zero;
        return v;
    }

    /// <summary>Matrix on N of the linear map h -> f(h) on symmetric 4x4 matrices.</summary>
    private static Fr[,] Induced(Func<Fr[,], Fr[,]> f)
    {
        var m = Mx.Zero(10);
        for (int k = 0; k < 10; k++)
        {
            var img = FromSym(f(ToSym(Unit(k))));
            for (int i = 0; i < 10; i++) m[i, k] = img[i];
        }
        return m;
    }

    public static Dictionary<string, object?> Run(Report rep)
    {
        var table = new Dictionary<string, object?>();
        var g4 = Mx.Diag(1, -1, -1, -1);

        // Gram matrix of <h,k> = tr(g^-1 h g^-1 k) - (1/2) tr(g^-1 h) tr(g^-1 k)
        var gram = Mx.Zero(10);
        for (int i = 0; i < 10; i++)
            for (int j = 0; j < 10; j++)
            {
                var a = Mx.Mul(g4, ToSym(Unit(i))); var b = Mx.Mul(g4, ToSym(Unit(j)));
                gram[i, j] = Lx.TrMul(a, b) - Q.F(1, 2) * Mx.Tr(a) * Mx.Tr(b);
            }
        var inGram = Mx.Inertia(gram);
        var gramInv = Lx.Inverse(gram);

        // so(1,3): rotations R_i (in the spatial planes) and boosts B_i, acting on vectors; induced action on N: h -> -(L^T h + h L)
        var lor = new List<(string Name, Fr[,] L)>();
        (int, int)[] rotPlanes = [(2, 3), (3, 1), (1, 2)];
        for (int i = 0; i < 3; i++) lor.Add(($"R{i + 1}", Mx.Mul(Mx.E(4, rotPlanes[i].Item1, rotPlanes[i].Item2), g4)));
        for (int i = 1; i <= 3; i++) lor.Add(($"B{i}", Mx.Mul(Mx.E(4, 0, i), g4)));
        var ind = lor.Select(l => Induced(h => Mx.Scale(-Fr.One, Mx.Add(Mx.Mul(Mx.T(l.L), h), Mx.Mul(h, l.L))))).ToList();
        bool inSoN = ind.All(x => Mx.IsZero(Mx.Add(Mx.Mul(Mx.T(x), gram), Mx.Mul(gram, x))));
        bool hom = true;
        for (int a = 0; a < 6; a++)
            for (int b = 0; b < 6; b++)
            {
                var lc = Mx.Comm(lor[a].L, lor[b].L);
                var expected = Induced(h => Mx.Scale(-Fr.One, Mx.Add(Mx.Mul(Mx.T(lc), h), Mx.Mul(h, lc))));
                hom &= Mx.Eq(Mx.Comm(ind[a], ind[b]), expected);
            }
        int indRank = Mx.Rank(ind);
        rep.Check("tied/induced-embedding", inGram == (6, 4, 0) && inSoN && hom && indRank == 6,
            $"N = Sym^2(T*) with the trace-reversed form has inertia {Q.I3(inGram)}; so(1,3) -> so(N) = so(6,4), h -> -(L^T h + h L), is an injective Lie-algebra homomorphism (rank {indRank}). Consequently the stabiliser of the soldering Sym^2(T*) = N in so(1,3) + so(6,4) is the diagonal so(1,3)");

        // so(N) basis: X = gram^-1 A, A antisymmetric
        var soN = new List<Fr[,]>();
        for (int i = 0; i < 10; i++) for (int j = i + 1; j < 10; j++) soN.Add(Mx.Mul(gramInv, Mx.E(10, i, j)));

        // observer u = dt: negative 4 = span(g, u.e_i), positive 6 = span(s, five spatial traceless)
        var vectors = new List<Fr[]>();
        var s = Mx.Zero(4); s[0, 0] = Fr.One; s = Mx.Sub(s, Mx.Scale(Q.F(1, 4), g4));
        vectors.Add(FromSym(s));
        foreach (var (a, b) in new[] { (1, 2), (1, 3), (2, 3) }) { var h = Mx.Zero(4); h[a, b] = Fr.One; h[b, a] = Fr.One; vectors.Add(FromSym(h)); }
        { var h = Mx.Zero(4); h[1, 1] = Fr.One; h[2, 2] = -Fr.One; vectors.Add(FromSym(h)); }
        { var h = Mx.Zero(4); h[1, 1] = Fr.One; h[2, 2] = Fr.One; h[3, 3] = Q.F(-2); vectors.Add(FromSym(h)); }
        vectors.Add(FromSym(g4));
        for (int i = 1; i <= 3; i++) { var h = Mx.Zero(4); h[0, i] = Fr.One; h[i, 0] = Fr.One; vectors.Add(FromSym(h)); }
        var bm = Mx.Zero(10);
        for (int c = 0; c < 10; c++) for (int r = 0; r < 10; r++) bm[r, c] = vectors[c][r];
        var d = Mx.Diag(1, 1, 1, 1, 1, 1, -1, -1, -1, -1);
        var sigmaU = Q.Mul3(bm, d, Lx.Inverse(bm));
        var mU = Mx.Mul(gram, sigmaU);
        var inPos = Mx.Inertia(Lx.Restrict(gram, vectors.Take(6).ToList()));
        var inNeg = Mx.Inertia(Lx.Restrict(gram, vectors.Skip(6).ToList()));
        bool sigOk = Mx.Eq(Mx.Mul(sigmaU, sigmaU), Mx.Id(10)) && Mx.Eq(Q.Mul3(Mx.T(sigmaU), gram, sigmaU), gram)
            && Q.IsSymmetric(mU) && Mx.Inertia(mU) == (10, 0, 0) && inPos == (6, 0, 0) && inNeg == (0, 4, 0);
        rep.Check("tied/observer-cartan-involution", sigOk,
            "sigma_u = +1 on span(s, five spatial traceless), -1 on span(g, u.e_i) is an isometric involution; M_u = G sigma_u is positive-definite (10,0,0): the base point of the coset selected by the observer u and the trace line (phase639 A1)");

        var kBasis = Mx.Where(soN, x => Mx.Flat(Mx.Sub(Q.Mul3(sigmaU, x, sigmaU), x)));
        var pBasis = Mx.Where(soN, x => Mx.Flat(Mx.Add(Q.Mul3(sigmaU, x, sigmaU), x)));
        bool rotInK = Enumerable.Range(0, 3).All(i => Mx.Eq(Q.Mul3(sigmaU, ind[i], sigmaU), ind[i]));
        bool boostInP = Enumerable.Range(3, 3).All(i => Mx.Eq(Q.Mul3(sigmaU, ind[i], sigmaU), Mx.Scale(-Fr.One, ind[i])));
        var trSq = ind.Select(x => Lx.TrMul(x, x)).ToArray();
        bool hyper = trSq.Take(3).All(v => v.Sign < 0) && trSq.Skip(3).All(v => v.Sign > 0);
        rep.Check("tied/induced-boosts-lie-in-p", kBasis.Count == 21 && pBasis.Count == 24 && rotInK && boostInP && hyper,
            $"dim k_u = {kBasis.Count}, dim p_u = {pBasis.Count}; the three induced rotations commute with sigma_u (in k_u), the three induced boosts anticommute with it (in p_u); tr X^2 = {string.Join(",", trSq.Select(v => v.ToString()))}: boosts are hyperbolic (tr X^2 > 0) and cannot lie in any compact subalgebra");

        // decomposition of p_u under so(3)_u (Casimir of the adjoint action restricted to p_u)
        var pFlat = pBasis.Select(Mx.Flat).ToList();
        Fr[,] AdOnP(Fr[,] x)
        {
            var m = Mx.Zero(pBasis.Count);
            for (int b = 0; b < pBasis.Count; b++)
            {
                var c = Q.Coords(pFlat, Mx.Flat(Mx.Comm(x, pBasis[b]))) ?? throw new InvalidOperationException("ad(k) does not preserve p");
                for (int a = 0; a < pBasis.Count; a++) m[a, b] = c[a];
            }
            return m;
        }
        var casP = Mx.Zero(pBasis.Count);
        for (int i = 0; i < 3; i++) { var a = AdOnP(ind[i]); casP = Mx.Add(casP, Mx.Mul(a, a)); }
        var mult = new Dictionary<int, int>();
        foreach (int j in new[] { 0, 1, 2, 3, 4 })
        {
            var shifted = Mx.Add(casP, Mx.Scale(Q.F(j * (j + 1)), Mx.Id(pBasis.Count)));
            int nullity = pBasis.Count - Mx.Rank(Enumerable.Range(0, pBasis.Count).Select(r => Enumerable.Range(0, pBasis.Count).Select(c => shifted[r, c]).ToArray()));
            mult[j] = nullity;
        }
        bool so3Ok = mult[0] == 1 && mult[1] == 6 && mult[2] == 10 && mult[3] == 7 && mult[4] == 0;
        bool boostsNotPreserveP = Enumerable.Range(3, 3).All(i => pBasis.Any(x => Q.Coords(pFlat, Mx.Flat(Mx.Comm(ind[i], x))) == null));
        rep.Check("tied/coset-tangent-space-under-observer-rotations", so3Ok && boostsNotPreserveP,
            $"Casimir multiplicities on p_u: spin 0: {mult[0]}, spin 1: {mult[1]}, spin 2: {mult[2]}, spin 3: {mult[3]} dimensions, i.e. p_u = 1 + 3 + 3 + 5 + 5 + 7 under so(3)_u (24 = 1+6+10+7). p_u is NOT a representation of the induced so(1,3): the induced boosts map p_u out of itself (they lie in p_u, and [p,p] is in k)");

        // decomposition of the 45 under the induced so(1,3)
        var soFlat = soN.Select(Mx.Flat).ToList();
        Fr[,] AdOn45(Fr[,] x)
        {
            var m = Mx.Zero(45);
            for (int b = 0; b < 45; b++)
            {
                var c = Q.Coords(soFlat, Mx.Flat(Mx.Comm(x, soN[b]))) ?? throw new InvalidOperationException("not closed");
                for (int a = 0; a < 45; a++) m[a, b] = c[a];
            }
            return m;
        }
        var ad45 = ind.Select(AdOn45).ToList();
        var cas45 = Mx.Zero(45);
        for (int i = 0; i < 3; i++) cas45 = Mx.Add(cas45, Mx.Mul(ad45[i], ad45[i]));
        for (int i = 3; i < 6; i++) cas45 = Mx.Sub(cas45, Mx.Mul(ad45[i], ad45[i]));
        var mult45 = new Dictionary<int, int>();
        foreach (int c in new[] { 0, 4, 8, 16 })
        {
            var shifted = Mx.Add(cas45, Mx.Scale(Q.F(c), Mx.Id(45)));
            mult45[c] = 45 - Mx.Rank(Enumerable.Range(0, 45).Select(r => Enumerable.Range(0, 45).Select(k => shifted[r, k]).ToArray()));
        }
        int centralizer = Mx.Centralizer(soN, ind).Count;
        rep.Check("tied/adjoint-under-induced-lorentz", mult45[0] == 0 && mult45[4] == 6 && mult45[8] == 9 && mult45[16] == 30 && centralizer == 0,
            $"quadratic Casimir (R^2 - B^2) eigenspaces on so(N): value -4: {mult45[4]} [(1,0)+(0,1)], -8: {mult45[8]} [(1,1)], -16: {mult45[16]} [(2,1)+(1,2)], 0: {mult45[0]}; the centraliser of the induced so(1,3) in so(6,4) has dimension {centralizer}");

        // invariant symmetric forms on N under the induced so(1,3)
        var invForms = Q.InvariantPairings(ind, ind);
        int invSym = Q.SymmetricCount(invForms);
        var trace = new Fr[10];
        for (int k = 0; k < 10; k++) trace[k] = Mx.Tr(Mx.Mul(g4, ToSym(Unit(k))));
        var tt = Lx.Outer(trace, trace);
        bool spanOk = Mx.Rank(invForms.Select(y => Mx.Flat(Mx.Add(y, Mx.T(y)))).Append(Mx.Flat(gram)).Append(Mx.Flat(tt))) == 2 && Mx.Rank(new[] { Mx.Flat(gram), Mx.Flat(tt) }) == 2;
        var traceless = Mx.NullSpace(new[] { trace }, 10);
        var inTraceless = Mx.Inertia(Lx.Restrict(gram, traceless));
        var ttOnTraceless = Lx.Restrict(tt, traceless);
        rep.Check("tied/no-lorentz-invariant-coset-point", invSym == 2 && spanOk && inTraceless == (6, 3, 0) && Mx.IsZero(ttOnTraceless),
            $"so(1,3)-invariant symmetric forms on N: dimension {invSym}, spanned by the form itself and trace (x) trace; on the 9-dimensional traceless subspace every one of them is a multiple of a form of inertia {Q.I3(inTraceless)}. None is positive-definite, so NO point of SO(6,4)/(SO(6)xSO(4)) is invariant under the induced Lorentz algebra (a coset point is a positive form M with M G^-1 M = G)");

        // stabilisers in the induced so(1,3)
        int StabDim(Fr[,] mForm) => 6 - Mx.Rank(ind.Select(x => Mx.Flat(Mx.Add(Mx.Mul(Mx.T(x), mForm), Mx.Mul(mForm, x)))));
        int stabBase = StabDim(mU);
        int rankBoosts = Mx.Rank(ind.Skip(3).Select(x => Mx.Flat(Mx.Add(Mx.Mul(Mx.T(x), mU), Mx.Mul(mU, x)))));
        // boosted observer: rational boost Lambda in SO(1,3)
        var lam = Mx.Id(4); lam[0, 0] = Q.F(5, 4); lam[0, 1] = Q.F(3, 4); lam[1, 0] = Q.F(3, 4); lam[1, 1] = Q.F(5, 4);
        var lamInv = Lx.Inverse(lam);
        var gBoost = Induced(h => Q.Mul3(Mx.T(lamInv), h, lamInv));
        bool boostIsometry = Mx.Eq(Q.Mul3(Mx.T(gBoost), gram, gBoost), gram);
        var gBoostInv = Lx.Inverse(gBoost);
        var mBoosted = Q.Mul3(Mx.T(gBoostInv), mU, gBoostInv);
        int stabBoosted = StabDim(mBoosted);
        // generic coset points
        var rng = new Rng(640);
        var stabGeneric = new List<int>();
        bool genericPositive = true;
        for (int sIdx = 0; sIdx < 3; sIdx++)
        {
            var c = new Fr[45];
            for (int a = 0; a < 45; a++) c[a] = Q.F(rng.Next(-2, 2), 7);
            var gg = Q.Cayley(Mx.Combo(soN, c));
            var ggi = Lx.Inverse(gg);
            var mg = Q.Mul3(Mx.T(ggi), mU, ggi);
            genericPositive &= Mx.Inertia(mg) == (10, 0, 0) && Mx.Eq(Q.Mul3(Mx.T(gg), gram, gg), gram);
            stabGeneric.Add(StabDim(mg));
        }
        rep.Check("tied/unbroken-subalgebra-is-observer-rotations", stabBase == 3 && rankBoosts == 3 && boostIsometry && stabBoosted == 3 && genericPositive && stabGeneric.All(v => v <= 3),
            $"stabiliser of the base point M_u in the induced so(1,3): dimension {stabBase} (= so(3)_u); all 3 boosts broken (rank {rankBoosts}); at the boosted observer's point: {stabBoosted} (the conjugate so(3)); at 3 generic coset points: {string.Join(",", stabGeneric)}. The largest possible unbroken subalgebra is a rotation algebra so(3)");
        table["tied"] = new
        {
            normalFibreInertia = Q.I3(inGram), dimK = kBasis.Count, dimP = pBasis.Count,
            cosetTangentUnderSo3 = new { spin0 = mult[0], spin1 = mult[1], spin2 = mult[2], spin3 = mult[3] },
            adjointUnderInducedLorentz = new { casimirMinus4 = mult45[4], casimirMinus8 = mult45[8], casimirMinus16 = mult45[16] },
            invariantSymmetricFormsOnN = invSym, tracelessInertia = Q.I3(inTraceless),
            stabiliserAtBasePoint = stabBase, brokenBoosts = rankBoosts, stabiliserAtBoostedPoint = stabBoosted, stabiliserAtGenericPoints = stabGeneric,
        };

        // ---------------------------------------------------------------- the chimeric 14: T (1,3) + N (6,4)
        // (a) Lorentz acting on the tangent 4 only (N inert); (b) Lorentz acting diagonally on T + Sym^2 T*.
        var zero10 = Mx.Zero(10);
        var genA = lor.Select(l => Q.BlockDiag(l.L, zero10)).ToList();
        var genB = lor.Select((l, i) => Q.BlockDiag(l.L, ind[i])).ToList();
        var gram14 = Q.BlockDiag(g4, gram);
        var formsA = Q.InvariantPairings(genA, genA);
        var formsB = Q.InvariantPairings(genB, genB);
        int symA = Q.SymmetricCount(formsA), symB = Q.SymmetricCount(formsB);
        bool TBlockMultiple(List<Fr[,]> forms) => forms.All(y =>
        {
            var sy = Mx.Add(y, Mx.T(y));
            var blk = Mx.Zero(4);
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) blk[i, j] = sy[i, j];
            return Mx.Rank(new[] { Mx.Flat(blk), Mx.Flat(g4) }) <= 1;
        });
        bool CrossZero(List<Fr[,]> forms) => forms.All(y =>
        {
            var sy = Mx.Add(y, Mx.T(y));
            for (int i = 0; i < 4; i++) for (int j = 4; j < 14; j++) if (!sy[i, j].IsZero) return false;
            return true;
        });
        bool in14 = Mx.Inertia(gram14) == (7, 7, 0);
        rep.Check("chimeric/no-lorentz-invariant-compact-reduction-of-so(7,7)", in14 && symA == 56 && symB == 3 && TBlockMultiple(formsA) && TBlockMultiple(formsB) && CrossZero(formsA) && CrossZero(formsB),
            $"R^(7,7) = T(1,3) + N(6,4). Lorentz-invariant symmetric forms: {symA} when Lorentz acts on T only (1 + 55), {symB} when it acts on T + Sym^2(T*); in every one the T block is a multiple of the indefinite metric and the T-N block vanishes. No positive-definite invariant form: every point of SO(7,7)/(SO(7)xSO(7)) breaks boosts whenever the tangent 4 of the 14 is the tangent space");
        table["chimeric"] = new { invariantFormsLorentzOnTangentOnly = symA, invariantFormsTied = symB, positiveInvariantFormExists = false };
        table["unitaryCoset"] = new
        {
            group = "U(64,64)/(U(64)xU(64))", realDimension = 2 * 64 * 64,
            note = "proved from the Dirac-spinor check: a Lorentz-invariant Hermitian form on a spinor space containing Spin(1,3) spinors has signature (n,n), so no point of this coset is Lorentz invariant; the dressing must be restricted to directions commuting with Spin(1,3)",
        };
        return table;
    }
}
