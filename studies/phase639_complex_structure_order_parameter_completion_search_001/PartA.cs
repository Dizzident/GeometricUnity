using Phase633;
using static Phase639.Lx;

namespace Phase639;

/// <summary>
/// Part A: canonical-geometry candidates on N = Sym^2(T*X) at a point, with
/// g = diag(+,-,-,-) and the trace-reversed form
/// &lt;h,k&gt; = tr(g^-1 h g^-1 k) - (1/2) tr(g^-1 h) tr(g^-1 k).
/// Everything is done in the coordinate basis of N with its rational Gram
/// matrix G; so(N,G) = {X : X^T G + G X = 0}.  No orthonormalisation is used
/// (it would need sqrt 2).
/// </summary>
public static class PartA
{
    private static readonly int[] Gd = { 1, -1, -1, -1 };
    private static readonly (int a, int b)[] Pairs =
        { (0, 0), (1, 1), (2, 2), (3, 3), (0, 1), (0, 2), (0, 3), (1, 2), (1, 3), (2, 3) };

    private static Fr[,] SymUnit(int k)
    {
        var m = Mx.Zero(4);
        var (a, b) = Pairs[k];
        m[a, b] = Fr.One; m[b, a] = Fr.One;
        return m;
    }

    private static Fr[] Coords(Fr[,] h) => Pairs.Select(p => h[p.a, p.b]).ToArray();

    private static Fr[,] Lor(int a, int b)
    {
        var m = Mx.Zero(4);
        m[a, b] = Gd[b]; m[b, a] = -Gd[a];
        return m;
    }

    private static Fr[,] RhoN(Fr[,] a)
    {
        var r = Mx.Zero(10);
        var at = Mx.T(a);
        for (int k = 0; k < 10; k++)
        {
            var s = SymUnit(k);
            var img = Coords(Mx.Scale(-Fr.One, Mx.Add(Mx.Mul(at, s), Mx.Mul(s, a))));
            for (int i = 0; i < 10; i++) r[i, k] = img[i];
        }
        return r;
    }

    private static Fr Form(Fr[,] h, Fr[,] k)
    {
        var g = Mx.Diag(Gd);
        var gh = Mx.Mul(g, h); var gk = Mx.Mul(g, k);
        return TrMul(gh, gk) - F(1, 2) * Mx.Tr(gh) * Mx.Tr(gk);
    }

    private static List<Fr[,]> UnitBasis(int n)
    {
        var l = new List<Fr[,]>();
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) l.Add(Mx.Unit(n, i, j));
        return l;
    }

    private static Fr[,] PlaneGen(Fr[,] gram, Fr[] a, Fr[] b)
    {
        // R v = b <a,v> - a <b,v>; G-skew for any a, b.
        var ga = MulVec(gram, a); var gb = MulVec(gram, b);
        return Mx.Sub(Outer(b, ga), Outer(a, gb));
    }

    private static Fr[] Vec(params int[] diagAndOff)
    {
        var v = new Fr[10];
        for (int i = 0; i < 10; i++) v[i] = diagAndOff[i];
        return v;
    }

    public static void Run(Report rep)
    {
        var gram = Mx.Zero(10);
        for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) gram[i, j] = Form(SymUnit(i), SymUnit(j));
        var inertia = Mx.Inertia(gram);
        var rot = new[] { Lor(1, 2), Lor(1, 3), Lor(2, 3) };
        var boost = new[] { Lor(0, 1), Lor(0, 2), Lor(0, 3) };
        var lorentz = rot.Concat(boost).ToList();
        var rhoRot = rot.Select(RhoN).ToList();
        var rhoBoost = boost.Select(RhoN).ToList();
        var rhoAll = rhoRot.Concat(rhoBoost).ToList();

        bool hom = true, skew = true;
        for (int i = 0; i < 6; i++)
        {
            skew &= Mx.IsZero(Mx.Add(Mx.Mul(Mx.T(rhoAll[i]), gram), Mx.Mul(gram, rhoAll[i])));
            for (int j = i + 1; j < 6; j++)
                hom &= Mx.Eq(Mx.Comm(rhoAll[i], rhoAll[j]), RhoN(Mx.Comm(lorentz[i], lorentz[j])));
        }
        rep.Check("a1-fibre-form-and-lorentz-action", inertia == (6, 4, 0) && hom && skew,
            $"trace-reversed form on Sym^2(R^(1,3)) has inertia {I3(inertia)}; induced so(1,3) action is a Lie homomorphism: {hom}; preserves the form: {skew}");

        // so(N,G)
        var ginv = Inverse(gram);
        var soN = new List<Fr[,]>();
        for (int i = 0; i < 10; i++) for (int j = i + 1; j < 10; j++) soN.Add(Mx.Mul(ginv, Mx.E(10, i, j)));
        bool soOk = soN.All(x => Mx.IsZero(Mx.Add(Mx.Mul(Mx.T(x), gram), Mx.Mul(gram, x)))) && Mx.Rank(soN) == 45;

        // u-adapted vectors (u = e0, axis = e3).
        var gvec = Vec(1, -1, -1, -1, 0, 0, 0, 0, 0, 0);
        var sVec = new Fr[] { F(3, 4), F(1, 4), F(1, 4), F(1, 4), 0, 0, 0, 0, 0, 0 };
        var q0 = Vec(0, -1, -1, 2, 0, 0, 0, 0, 0, 0);
        var ux = Vec(0, 0, 0, 0, 1, 0, 0, 0, 0, 0);
        var uy = Vec(0, 0, 0, 0, 0, 1, 0, 0, 0, 0);
        var uz = Vec(0, 0, 0, 0, 0, 0, 1, 0, 0, 0);
        var xy = Vec(0, 0, 0, 0, 0, 0, 0, 1, 0, 0);
        var xz = Vec(0, 0, 0, 0, 0, 0, 0, 0, 1, 0);
        var yz = Vec(0, 0, 0, 0, 0, 0, 0, 0, 0, 1);
        var dd = Vec(0, 1, -1, 0, 0, 0, 0, 0, 0, 0);
        var adapted = new[] { gvec, uz, sVec, q0, ux, uy, xz, yz, dd, xy };
        var names = new[] { "g", "u.z", "s", "q0", "u.x", "u.y", "x.z", "y.z", "xx-yy", "x.y" };
        var adaptedGram = Restrict(gram, adapted);
        bool orth = true;
        for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) if (i != j) orth &= adaptedGram[i, j].IsZero;
        var norms = Enumerable.Range(0, 10).Select(i => adaptedGram[i, i]).ToArray();
        var negIdx = new[] { 0, 1, 4, 5 };
        bool signs = Enumerable.Range(0, 10).All(i => negIdx.Contains(i) ? norms[i].Sign < 0 : norms[i].Sign > 0);
        rep.Check("a1-u-adapted-orthogonal-basis", soOk && orth && signs,
            $"so(N,G) has 45 generators: {soOk}; adapted basis {string.Join(", ", names.Select((n, i) => $"{n}:{norms[i]}"))} is G-orthogonal: {orth}; negative 4 = span(g, u.x, u.y, u.z), positive 6 = span(s, q0, x.z, y.z, xx-yy, x.y): {signs}");

        // Cartan involution from (trace line, u).
        var theta = Mx.Id(10);
        foreach (int i in negIdx)
            theta = Mx.Sub(theta, Mx.Scale(F(2) / norms[i], Outer(adapted[i], MulVec(gram, adapted[i]))));
        bool thetaIso = Mx.Eq(Mx.Mul(Mx.T(theta), Mx.Mul(gram, theta)), gram);
        var gTheta = Mx.Inertia(Mx.Mul(gram, theta));
        bool thetaRot = rhoRot.All(r => Mx.IsZero(Mx.Comm(r, theta)));
        bool thetaBoost = rhoBoost.All(r => !Mx.IsZero(Mx.Comm(r, theta)));
        var compactN = Mx.Centralizer(soN, new[] { theta });
        rep.Check("a1-compact-reduction-from-trace-line-and-u", thetaIso && gTheta == (10, 0, 0) && thetaRot && thetaBoost && compactN.Count == 21,
            $"theta_u = +1 on positive 6, -1 on span(g, u.e_i): isometry {thetaIso}, G*theta inertia {I3(gTheta)} (Cartan involution), commutes with so(3)_u: {thetaRot}, moved by every boost: {thetaBoost}; fixed subalgebra dimension {compactN.Count} (so(6)+so(4))");

        // ---- invariance obstructions ----
        var unit = UnitBasis(10);
        var kTable = new List<object>();
        var id10 = Mx.Id(10);

        // so(3)_u
        var cas3 = rhoRot.Select(r => Mx.Mul(r, r)).Aggregate(Mx.Add);
        var casDims = new[] { 0, -2, -6 }.Select(c => Kernel(new[] { Mx.Sub(cas3, Mx.Scale(F(c), id10)) }, 10).Count).ToArray();
        var scalarPlane = Kernel(new[] { cas3 }, 10);
        var scalarInertia = Mx.Inertia(Restrict(gram, scalarPlane));
        int comm3 = Mx.Centralizer(unit, rhoRot).Count;
        var z3 = Mx.Centralizer(soN, rhoRot);
        bool so3None = casDims.SequenceEqual(new[] { 2, 3, 5 });
        rep.Check("a1-so3-no-invariant-complex-structure", so3None && comm3 == 6 && z3.Count == 1 && scalarInertia == (1, 1, 0),
            $"so(3)_u Casimir eigenspaces have dimensions {string.Join(",", casDims)} (l=0,1,2); any commuting J preserves the odd-dimensional ones, so J^2=-1 is impossible; commutant dimension {comm3}; so(3)-scalars form a plane of inertia {I3(scalarInertia)}; centraliser of so(3)_u in so(N) has dimension {z3.Count}");
        kTable.Add(new { subgroup = "so(3)_u (unit timelike u)", commutantDimension = comm3, centraliserInSoN = z3.Count, invariantCompatibleJ = "none", reason = "Casimir eigenspaces of odd dimension 3 and 5", finiteCanonicalSet = false, evidence = "proved (odd-dimension obstruction) from computed dimensions" });

        // so(1,3)
        var cas13 = Mx.Sub(cas3, rhoBoost.Select(r => Mx.Mul(r, r)).Aggregate(Mx.Add));
        int kerCas13 = Kernel(new[] { cas13 }, 10).Count;
        int comm13 = Mx.Centralizer(unit, rhoAll).Count;
        int z13 = Mx.Centralizer(soN, rhoAll).Count;
        rep.Check("a1-so13-no-invariant-complex-structure", kerCas13 == 1 && comm13 == 2 && z13 == 0,
            $"so(1,3) Casimir has a 1-dimensional kernel (the trace line); commutant dimension {comm13} = span(1, trace projector); centraliser in so(N) has dimension {z13}");
        kTable.Add(new { subgroup = "so(1,3)", commutantDimension = comm13, centraliserInSoN = z13, invariantCompatibleJ = "none", reason = "trace line is an invariant line", finiteCanonicalSet = false, evidence = "proved from computed dimensions (reproduces phase633 result 12)" });

        // maximal torus: rotation about z and boost along z
        var rz = RhoN(Lor(1, 2)); var bz = RhoN(Lor(0, 3));
        var torus = new[] { rz, bz };
        int bzEig = Kernel(new[] { Mx.Sub(bz, Mx.Scale(F(2), id10)) }, 10).Count;
        int bzEigM = Kernel(new[] { Mx.Add(bz, Mx.Scale(F(2), id10)) }, 10).Count;
        int commT = Mx.Centralizer(unit, torus).Count;
        int zT = Mx.Centralizer(soN, torus).Count;
        bool torusCommute = Mx.IsZero(Mx.Comm(rz, bz));
        rep.Check("a1-maximal-torus-no-invariant-complex-structure", torusCommute && bzEig == 1 && bzEigM == 1,
            $"boost along the axis has real eigenvalues +2 and -2 with eigenspaces of dimension {bzEig} and {bzEigM} (the squares of the two null covectors); a commuting J would preserve a real line; commutant dimension {commT}, centraliser in so(N) {zT}");
        kTable.Add(new { subgroup = "maximal torus of so(1,3) (rotation + boost; stabiliser of a non-null two-form or of a 2-plane)", commutantDimension = commT, centraliserInSoN = zT, invariantCompatibleJ = "none", reason = "boost eigenvalue 2 has a 1-dimensional real eigenspace", finiteCanonicalSet = false, evidence = "proved from computed dimensions" });

        // null vector / null line stabilisers
        var nullVec = new Fr[] { 1, 0, 0, 1 };
        var isoGens = Mx.Where(lorentz, a => MulVec(a, nullVec));
        var simGens = Mx.Where(lorentz, a =>
        {
            var w = MulVec(a, nullVec);
            return new[] { w[1], w[2], w[0] - w[3] };
        });
        var rhoIso = isoGens.Select(RhoN).ToList();
        var rhoSim = simGens.Select(RhoN).ToList();
        var fixIso = Kernel(rhoIso, 10);
        var fixIsoInertia = Mx.Inertia(Restrict(gram, fixIso));
        var fixSim = Kernel(rhoSim, 10);
        int commIso = Mx.Centralizer(unit, rhoIso).Count, zIso = Mx.Centralizer(soN, rhoIso).Count;
        int commSim = Mx.Centralizer(unit, rhoSim).Count, zSim = Mx.Centralizer(soN, rhoSim).Count;
        rep.Check("a1-null-stabilisers-no-invariant-complex-structure",
            isoGens.Count == 3 && simGens.Count == 4 && fixIso.Count == 2 && fixIsoInertia == (0, 1, 1) && fixSim.Count == 1,
            $"stabiliser of a null vector: dimension {isoGens.Count}, invariant vectors in N: {fixIso.Count} (span of g and l.l) with form inertia {I3(fixIsoInertia)}: the radical is a line preserved by any orthogonal commuting J; stabiliser of a null line: dimension {simGens.Count}, invariant vectors: {fixSim.Count} (odd)");
        kTable.Add(new { subgroup = "stabiliser of a null vector (iso(2)-type)", commutantDimension = commIso, centraliserInSoN = zIso, invariantCompatibleJ = "none", reason = "invariant plane span(g, l.l) has a 1-dimensional radical", finiteCanonicalSet = false, evidence = "proved from computed dimensions" });
        kTable.Add(new { subgroup = "stabiliser of a null line (sim(2)-type)", commutantDimension = commSim, centraliserInSoN = zSim, invariantCompatibleJ = "none", reason = "invariant vectors form a line", finiteCanonicalSet = false, evidence = "proved from computed dimensions" });

        // ---- so(2): rotation about the axis ----
        var kso2 = new[] { rz };
        int comm2 = Mx.Centralizer(unit, kso2).Count;
        var z2 = Mx.Centralizer(soN, kso2);
        var tSplit = Mx.Centralizer(z2, new[] { theta });
        var planes = new[] { (adapted[0], adapted[1]), (adapted[2], adapted[3]), (adapted[4], adapted[5]), (adapted[6], adapted[7]), (adapted[8], adapted[9]) };
        var planeGens = planes.Select(p => PlaneGen(gram, p.Item1, p.Item2)).ToList();
        var cs = Enumerable.Range(0, 5).Select(i => adaptedGram[2 * i, 2 * i] * adaptedGram[2 * i + 1, 2 * i + 1]).ToArray();
        bool planeOk = planeGens.All(r => Mx.IsZero(Mx.Add(Mx.Mul(Mx.T(r), gram), Mx.Mul(gram, r))) && Mx.IsZero(Mx.Comm(r, rz)) && Mx.IsZero(Mx.Comm(r, theta)));
        var sumProj = Mx.Zero(10);
        for (int i = 0; i < 5; i++)
        {
            var sq = Mx.Mul(planeGens[i], planeGens[i]);
            planeOk &= Mx.Eq(Mx.Mul(sq, planeGens[i]), Mx.Scale(-cs[i], planeGens[i]));
            sumProj = Mx.Add(sumProj, Mx.Scale(-Fr.One / cs[i], sq));
            for (int j = 0; j < 5; j++) if (i != j) planeOk &= Mx.IsZero(Mx.Mul(planeGens[i], planeGens[j]));
        }
        planeOk &= Mx.Eq(sumProj, id10) && cs.All(c => c.Sign > 0);
        bool torusIsPlanes = tSplit.Count == 5 && Mx.SameSpan(tSplit, planeGens);
        bool rzInT = Mx.Contains(planeGens, rz);
        var roots = cs.Select(InvSqrtInQ2).ToArray();
        int irrational = roots.Count(r => !r.Root2.IsZero);
        rep.Check("a1-so2-split-torus",
            comm2 == 26 && z2.Count == 11 && planeOk && torusIsPlanes && rzInT,
            $"K = so(2) about the axis: commutant dimension {comm2} (gl(4,R)+gl(2,C)+gl(1,C)), centraliser in so(N) {z2.Count} (so(2,2)+u(1,1)+u(1)); elements also commuting with theta_u form a 5-dimensional abelian algebra spanned by plane rotations R_i with R_i^2 = -c_i P_i, c = ({string.Join(", ", cs)}), sum P_i = 1: {planeOk && torusIsPlanes}; rho(R_z) lies in it: {rzInT}");

        // the 32 split J = sum_i sign_i R_i / sqrt(c_i), entries in Q(sqrt 2)
        var dimsHist = new SortedDictionary<int, int>();
        bool allJ = true, dimsConsistent = true;
        for (int mask = 0; mask < 32; mask++)
        {
            var ja = Mx.Zero(10); var jb = Mx.Zero(10);
            for (int i = 0; i < 5; i++)
            {
                Fr sgn = ((mask >> i) & 1) == 0 ? 1 : -1;
                ja = Mx.Add(ja, Mx.Scale(sgn * roots[i].Rat, planeGens[i]));
                jb = Mx.Add(jb, Mx.Scale(sgn * roots[i].Root2, planeGens[i]));
            }
            // (ja + sqrt2 jb)^2 = -1
            bool sq = Mx.Eq(Mx.Add(Mx.Mul(ja, ja), Mx.Scale(F(2), Mx.Mul(jb, jb))), Mx.Scale(-Fr.One, id10))
                      && Mx.IsZero(Mx.Add(Mx.Mul(ja, jb), Mx.Mul(jb, ja)));
            allJ &= sq;
            int commDim = Q2SolutionDim(z2, ja, jb, anti: false);
            int antiDim = Q2SolutionDim(z2, ja, jb, anti: true);
            dimsConsistent &= commDim + antiDim == z2.Count;
            dimsHist[antiDim] = dimsHist.GetValueOrDefault(antiDim) + 1;
        }
        bool histOk = dimsHist.Count == 2 && dimsHist.GetValueOrDefault(2) == 16 && dimsHist.GetValueOrDefault(4) == 16;
        rep.Check("a1-so2-invariant-complex-structures",
            allJ && dimsConsistent && irrational == 2,
            $"the theta_u-split, so(2)-invariant compatible J are exactly J = sum_i (+/-) R_i/sqrt(c_i): 2^5 = 32 (16 up to sign), exact in Q(sqrt 2) ({irrational} of the 5 coefficients are irrational); all satisfy J^2 = -1: {allJ}; dropping the split condition, the family through each has dimension dim z(K) - dim z(K) cap u(J) = Zariski tangent dimension: histogram {string.Join(", ", dimsHist.Select(kv => $"dim {kv.Key}: {kv.Value}"))}");
        rep.Predict("P1", so3None && kerCas13 == 1 && bzEig == 1 && fixIsoInertia == (0, 1, 1) && fixSim.Count == 1, "no invariant compatible J for so(3)_u, so(1,3), maximal torus, null-vector stabiliser, null-line stabiliser");
        rep.Predict("P2", allJ && histOk, $"32 split J in Q(sqrt2); family dimensions {string.Join(", ", dimsHist.Select(kv => $"{kv.Key}:{kv.Value}"))}");
        kTable.Add(new
        {
            subgroup = "so(2) (u and a spatial axis)", commutantDimension = comm2, centraliserInSoN = z2.Count,
            invariantCompatibleJ = "continuous: 32 components (16 of dimension 2, 16 of dimension 4), each containing exactly one theta_u-split J",
            reason = "weights 0 (R^(2,2)), +-1 (C^(1,1)), +-2 (C^1); the weight-0 block alone carries O(2,2)/U(1,1)",
            finiteCanonicalSet = false,
            evidence = "dimensions computed; component count and one-split-representative-per-component proved by block structure (not coded)",
        });
        kTable.Add(new
        {
            subgroup = "so(2) plus the u-split (J commutes with theta_u)", commutantDimension = comm2, centraliserInSoN = tSplit.Count,
            invariantCompatibleJ = "finite: 32 (16 up to overall sign), entries in Q(sqrt 2)",
            reason = "N splits into five definite 2-planes, each with exactly two orthogonal complex structures",
            finiteCanonicalSet = true,
            evidence = "computed (exact polynomial identities) + proved",
        });
        rep.Tables["a1InvarianceLadder"] = kTable;
        rep.Tables["a1Interpretation"] = new
        {
            split = "positive 6 = span(s, five spatial traceless) ; negative 4 = span(g, u.e_i); it depends on u (every boost moves it) and, among so(3)_u-invariant splits, on the choice of the negative line in the (1,1) scalar plane: the trace line is the so(1,3)-invariant choice",
            datumThatWouldDetermineJ = "none of: a null direction, a null vector, a 2-plane, a (self-dual) two-form, u alone. u plus a spatial axis gives a finite set of 32 split J (five independent signs); no single J is selected without five further orientation conventions",
            unique = false,
        };

        // ---- A2: canonical one-parameter generators from (g, u) ----
        var boostGen = PlaneGen(gram, gvec, sVec);
        bool boostInZ3 = z3.Count == 1 && Mx.Contains(z3, boostGen);
        var trB2 = TrMul(boostGen, boostGen);
        bool boostOdd = Mx.IsZero(Mx.Add(Mx.Mul(theta, boostGen), Mx.Mul(boostGen, theta)));
        var zB = Mx.Centralizer(soN, new[] { boostGen });
        var zBk = Mx.Centralizer(zB, new[] { theta });
        int rankBound = int.MaxValue;
        for (int trial = 1; trial <= 4; trial++)
        {
            var coeff = Enumerable.Range(0, zBk.Count).Select(i => (Fr)((i + 1) * (i + trial) % 17 + trial)).ToArray();
            var elem = Mx.Combo(zBk, coeff);
            rankBound = Math.Min(rankBound, Mx.Centralizer(zBk, new[] { elem }).Count);
        }
        int zRz = Mx.Centralizer(soN, new[] { rz }).Count;
        rep.Check("a2-unique-canonical-generator-is-a-boost",
            boostInZ3 && trB2.Sign > 0 && boostOdd && zB.Count == 29 && zBk.Count == 13 && rankBound == 3,
            $"the centraliser of so(3)_u in so(N) is 1-dimensional and spanned by the generator of the (g, s) plane, s = u.u - g/4: {boostInZ3}; tr(G^2) = {trB2} > 0 and theta_u(G) = -G (hyperbolic, a boost, not a rotation); its centraliser in so(N) has dimension {zB.Count} (so(5,3)+so(1,1)) with theta-fixed part {zBk.Count} (so(5)+so(3)) of rank <= {rankBound} < 4: it cannot contain su(3)+su(2)+u(1) (rank 4, dimension 12); for comparison rho(R_z) has centraliser dimension {zRz} < 12");
        rep.Predict("P3", boostInZ3 && trB2.Sign > 0 && zB.Count == 29 && zBk.Count == 13 && rankBound == 3, $"unique so(3)_u-invariant generator is a boost; centraliser {zB.Count}, compact part {zBk.Count}, rank bound {rankBound}");
        rep.Tables["a2CanonicalGenerators"] = new object[]
        {
            new { generator = "none from g alone", invariantUnder = "so(1,3)", type = "-", centraliserDimension = 45, containsStandardModelAlgebra = "n/a (zero generator)" },
            new { generator = "G = rotation-like generator of the plane span(trace g, u.u)", invariantUnder = "so(3)_u", type = "hyperbolic (boost): tr G^2 > 0, theta-odd", centraliserDimension = zB.Count, containsStandardModelAlgebra = "no: maximal compact so(5)+so(3), rank 3" },
            new { generator = "rho(R_z) (needs an axis)", invariantUnder = "so(2)", type = "elliptic, weights 0,0,0,0,+-1,+-1,+-2", centraliserDimension = zRz, containsStandardModelAlgebra = "no: dimension 11 < 12" },
        };
        rep.Tables["a2Conclusion"] = "The trace line and u single out a (1,1) plane, not a definite plane: the only canonical generator is a boost exchanging the trace direction with s. The phase633 hypercharge generator is elliptic (tr Y^2 < 0) and J is elliptic with centraliser u(3,2); G is hyperbolic with centraliser so(5,3)+so(1,1). The author's hint, read literally on this fibre, supplies the compact reduction (together with u) but not J and not a u(1).";

        // ---- A3: Hodge star ----
        var pairs2 = new (int a, int b)[] { (0, 1), (0, 2), (0, 3), (1, 2), (1, 3), (2, 3) };
        Fr[,] Rho2(Fr[,] a)
        {
            var r = Mx.Zero(6);
            var at = Mx.T(a);
            for (int k = 0; k < 6; k++)
            {
                var w = Mx.E(4, pairs2[k].a, pairs2[k].b);
                var img = Mx.Scale(-Fr.One, Mx.Add(Mx.Mul(at, w), Mx.Mul(w, a)));
                for (int i = 0; i < 6; i++) r[i, k] = img[pairs2[i].a, pairs2[i].b];
            }
            return r;
        }
        int Eps(int a, int b, int c, int d)
        {
            var p = new[] { a, b, c, d };
            if (p.Distinct().Count() < 4) return 0;
            int inv = 0;
            for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) if (p[i] > p[j]) inv++;
            return inv % 2 == 0 ? 1 : -1;
        }
        var star = Mx.Zero(6);
        for (int k = 0; k < 6; k++)
            for (int i = 0; i < 6; i++)
            {
                var (c, d) = pairs2[k];
                var (a, b) = pairs2[i];
                star[i, k] = Eps(a, b, c, d) * Gd[c] * Gd[d];
            }
        var q2 = Mx.Zero(6);
        for (int k = 0; k < 6; k++) q2[k, k] = Gd[pairs2[k].a] * Gd[pairs2[k].b];
        var rho2 = lorentz.Select(Rho2).ToList();
        bool starSq = Mx.Eq(Mx.Mul(star, star), Mx.Scale(-Fr.One, Mx.Id(6)));
        bool starComm = rho2.All(r => Mx.IsZero(Mx.Comm(r, star)));
        bool starAnti = Mx.Eq(Mx.Mul(Mx.T(star), Mx.Mul(q2, star)), Mx.Scale(-Fr.One, q2));
        var q2Inertia = Mx.Inertia(q2);
        var rho1 = lorentz.Select(a => Mx.Scale(-Fr.One, Mx.T(a))).ToList();
        int HomDim(List<Fr[,]> src, int ds, List<Fr[,]> dst, int dt)
        {
            // T (dt x ds) with dst(A) T - T src(A) = 0 for all A.
            var rows = new List<Fr[]>();
            for (int g = 0; g < src.Count; g++)
                for (int i = 0; i < dt; i++)
                    for (int j = 0; j < ds; j++)
                    {
                        var row = new Fr[dt * ds];
                        for (int e = 0; e < row.Length; e++) row[e] = Fr.Zero;
                        for (int k = 0; k < dt; k++) row[k * ds + j] += dst[g][i, k];
                        for (int k = 0; k < ds; k++) row[i * ds + k] -= src[g][k, j];
                        rows.Add(row);
                    }
            return Mx.NullSpace(rows, dt * ds).Count;
        }
        int hom2N = HomDim(rho2, 6, rhoAll, 10), homN2 = HomDim(rhoAll, 10, rho2, 6);
        int hom1N = HomDim(rho1, 4, rhoAll, 10);
        int end1 = HomDim(rho1, 4, rho1, 4), end2 = HomDim(rho2, 6, rho2, 6);
        int hom0N = Kernel(rhoAll, 10).Count;
        bool a3 = starSq && starComm && starAnti && q2Inertia == (3, 3, 0) && hom2N == 0 && homN2 == 0 && hom1N == 0 && end1 == 1 && end2 == 2 && hom0N == 1;
        rep.Check("a3-hodge-star-induces-nothing-on-the-fibre", a3,
            $"on Lambda^2 in signature (1,3): star^2 = -1: {starSq}, commutes with so(1,3): {starComm}, natural form inertia {I3(q2Inertia)} and star is an ANTI-isometry of it: {starAnti}; Hom_so(1,3)(Lambda^2, N) = {hom2N}, Hom(N, Lambda^2) = {homN2}, Hom(T*, N) = {hom1N}, Hom(Lambda^0, N) = {hom0N} (trace line only); End(T*) = {end1} (real type: no J on the 4), End(Lambda^2) = {end2} (span of 1 and star)");
        rep.Predict("P4", a3, "no equivariant map carries the Hodge star to N; star is an anti-isometry on Lambda^2");
        rep.Tables["a3HodgeStar"] = new
        {
            starSquaredMinusOne = starSq, starCommutesWithLorentz = starComm, lambda2FormInertia = I3(q2Inertia), starIsAntiIsometry = starAnti,
            homLambda2ToN = hom2N, homNToLambda2 = homN2, homCovectorsToN = hom1N, homScalarsToN = hom0N,
            reason = "Lambda^2 (x) C = (1,0)+(0,1), T* = (1/2,1/2), N = (0,0)+(1,1): no common constituent except scalars, so every equivariant map from Lambda^2 + T* (dimension 10) or Lambda^2 + Lambda^0 + Lambda^3 (dimension 11) to N is zero or lands in the trace line; and the star is not even orthogonal for the (3,3) form on Lambda^2",
            verdict = "no",
            ifInternalGroupIndependent = "If Spin(6,4) acts on an internal 10 that is not tied to the tangent frame (as in the draft's Spin(1,3) x Spin(6,4)), no tensor built from the spacetime metric, u, a null direction or a two-form transforms under so(6,4) at all, so none can select J: only a field valued in an so(6,4) representation (an internal order parameter) can.",
        };
    }

    /// <summary>
    /// dim over Q(sqrt2) of {X in span(basis) (x) Q(sqrt2) : X J -/+ J X = 0}, J = ja + sqrt2 jb.
    /// </summary>
    private static int Q2SolutionDim(IReadOnlyList<Fr[,]> basis, Fr[,] ja, Fr[,] jb, bool anti)
    {
        int m = basis.Count, n = ja.GetLength(0);
        Fr[,] Br(Fr[,] x, Fr[,] j) => anti ? Mx.Add(Mx.Mul(x, j), Mx.Mul(j, x)) : Mx.Comm(x, j);
        var ca = basis.Select(x => Br(x, ja)).ToArray();
        var cb = basis.Select(x => Br(x, jb)).ToArray();
        var rows = new List<Fr[]>();
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                var r1 = new Fr[2 * m]; var r2 = new Fr[2 * m];
                for (int b = 0; b < m; b++)
                {
                    r1[b] = ca[b][i, j]; r1[m + b] = F(2) * cb[b][i, j];
                    r2[b] = cb[b][i, j]; r2[m + b] = ca[b][i, j];
                }
                rows.Add(r1); rows.Add(r2);
            }
        int nullity = Mx.NullSpace(rows, 2 * m).Count;
        if (nullity % 2 != 0) throw new InvalidOperationException("odd rational nullity over Q(sqrt2)");
        return nullity / 2;
    }
}
