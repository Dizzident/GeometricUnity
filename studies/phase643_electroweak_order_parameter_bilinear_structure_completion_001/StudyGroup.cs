using System.Numerics;
using Phase633;
using Phase639;

namespace Phase643;

/// <summary>Parts 0-2: Clifford controls, doublet inventory, electroweak vacuum.</summary>
public static partial class Study
{
    public static Fr Q(long n, long d = 1) => Fr.Of(n, d);

    // ---------------------------------------------------------------- Part 0
    public static bool ChargesOk, CliffordOk;

    public static void Part0(Report rep)
    {
        bool cliff = true;
        for (int a = 0; a < 10; a++)
            for (int b = a; b < 10; b++)
            {
                var ab = Mono.Mul(Cl.Gamma[a], Cl.Gamma[b]);
                var ba = Mono.Mul(Cl.Gamma[b], Cl.Gamma[a]);
                cliff &= a == b ? ab.Same(Mono.Id()) : ab.Same(ba.Phase(2));
            }
        bool cOk = true;
        for (int a = 0; a < 10; a++) cOk &= Mono.Mul(Cl.C, Cl.Gamma[a]).Same(Mono.Mul(Cl.Gamma[a].T(), Cl.C).Phase(2));
        // [ (1/2) g_a g_b , Gamma_I ] = Gamma(L_ab e_I) for all 45 generators and all odd-degree monomials up to 5
        bool equi = true; int nEqui = 0;
        for (int mask = 1; mask < 1024; mask++)
        {
            int deg = BitOperations.PopCount((uint)mask);
            if (deg != 1 && deg != 3 && deg != 5) continue;
            for (int a = 0; a < 10; a++)
                for (int b = a + 1; b < 10; b++)
                {
                    var gab = Mono.Mul(Cl.Gamma[a], Cl.Gamma[b]);
                    var left = Mono.Mul(gab, Cl.GammaMask[mask]);
                    var right = Mono.Mul(Cl.GammaMask[mask], gab);
                    var (nm, s) = Rf.L(a, b, mask);
                    nEqui++;
                    if (s == 0) { equi &= left.Same(right); continue; }
                    // commutator = left - right must equal 2 * s * Gamma_nm, i.e. left = -right = s Gamma_nm
                    equi &= left.Same(right.Phase(2)) && left.Same(s > 0 ? Cl.GammaMask[nm] : Cl.GammaMask[nm].Phase(2));
                }
        }
        // weights: (g_{2k} g_{2k+1}) = 2 i eps_k on basis states
        bool wOk = true;
        for (int k = 0; k < 5; k++)
        {
            var m = Mono.Mul(Cl.Gamma[2 * k], Cl.Gamma[2 * k + 1]);
            for (int s = 0; s < 32; s++) wOk &= m.Row[s] == s && m.Ph[s] == (Cl.Eps2(s, k) > 0 ? 1 : 3);
        }
        CliffordOk = cliff && cOk && equi && wOk;
        rep.Check("clifford-algebra-charge-conjugation-and-form-equivariance", CliffordOk,
            $"Cl(10) Euclidean, 32x32 monomial matrices: {{g_a,g_b}} = 2 delta ({cliff}); C = g1 g3 g5 g7 g9 satisfies C g_a = -g_a^T C for all a ({cOk}), hence rho(X)^T C + C rho(X) = 0; [(1/2) g_a g_b, Gamma_I] = Gamma(L_ab e_I) for all 45 generators and all monomials of degree 1, 3, 5 ({nEqui} cases: {equi}); basis states are weight vectors ({wOk}). Together: psi^T C Gamma(phi) chi is so(10)-invariant (COMPUTED)");

        // charges of the 16
        var expected = new Dictionary<string, (Fr q, int count)>
        {
            ["u"] = (Q(2, 3), 3), ["d"] = (Q(-1, 3), 3), ["nu"] = (Fr.Zero, 1), ["e"] = (Q(-1), 1),
            ["uc"] = (Q(-2, 3), 3), ["dc"] = (Q(1, 3), 3), ["ec"] = (Q(1), 1), ["N"] = (Fr.Zero, 1),
        };
        var expectedY = new Dictionary<string, Fr>
        {
            ["u"] = Q(1, 6), ["d"] = Q(1, 6), ["nu"] = Q(-1, 2), ["e"] = Q(-1, 2), ["uc"] = Q(-2, 3), ["dc"] = Q(1, 3), ["ec"] = Q(1), ["N"] = Fr.Zero,
        };
        bool ch = Cl.States.Length == 16;
        foreach (var grp in Cl.States.GroupBy(s => s.Sector))
        {
            ch &= expected.TryGetValue(grp.Key, out var ex) && grp.Count() == ex.count && grp.All(s => s.Q == ex.q) && grp.All(s => s.Y == expectedY[grp.Key]);
            ch &= grp.All(s => s.B - s.L == s.BmL);
        }
        ch &= Cl.States.Select(s => s.Sector).Distinct().Count() == 8;
        ChargesOk = ch;
        rep.Check("control-electric-charges-of-the-sixteen", ch,
            "the 16 weight states of S+ with B-L = -(2/3)(w0+w1+w2), T3L = (w3+w4)/2, T3R = (w3-w4)/2, Y = (B-L)/2 + T3R, Q = T3L + Y: u 2/3 (x3), d -1/3 (x3), nu 0, e -1, u^c -2/3 (x3), d^c 1/3 (x3), e^c 1, N 0; hypercharges 1/6, -1/2, -2/3, 1/3, 1, 0; B - L of the sector labels equals the group generator on every state (all left-handed fields; conjugates listed as such)");
        rep.Tables["states"] = Cl.States.Select(s => new
        {
            name = s.Name,
            weights = string.Join(",", Enumerable.Range(0, 5).Select(k => Cl.Eps2(s.State, k) > 0 ? "+1/2" : "-1/2")),
            q = s.Q.ToString(), y = s.Y.ToString(), t3L = s.T3L.ToString(), b = s.B.ToString(), l = s.L.ToString(),
        }).ToList();
    }

    // ---------------------------------------------------------------- Part 1
    public sealed record Irrep(int A, int B, int M, int Y6, long Mult)
    {
        public int ColourDim => (A + 1) * (B + 1) * (A + B + 2) / 2;
        public string Colour => ColourDim == 1 ? "1" : A == B ? ColourDim.ToString() : A > B ? ColourDim.ToString() : ColourDim + "bar";
        public Fr Y => Fr.Of(Y6, 6);
        public int Dim => ColourDim * (M + 1);
        public string Label => $"({Colour},{M + 1},{Y})";
    }

    private static readonly (int da, int db, int sign)[] Su3Shifts = { (0, 0, 1), (2, -1, -1), (-1, 2, -1), (3, 0, 1), (0, 3, 1), (2, 2, -1) };

    /// <summary>Decomposition under h = su(3)+su(2)_L+u(1)_Y of a weight multiset (so(10) weights).</summary>
    public static List<Irrep> DecomposeH(IEnumerable<int[]> weights)
    {
        var mult = new Dictionary<(int, int, int, int), long>();
        foreach (var w in weights)
        {
            var key = (w[0] - w[1], w[1] - w[2], w[3] + w[4], -2 * (w[0] + w[1] + w[2]) + 3 * (w[3] - w[4]));
            mult[key] = mult.GetValueOrDefault(key) + 1;
        }
        var res = new List<Irrep>();
        foreach (var key in mult.Keys.Where(k => k.Item1 >= 0 && k.Item2 >= 0 && k.Item3 >= 0))
        {
            long m = 0;
            foreach (var (da, db, sg) in Su3Shifts)
                for (int t = 0; t < 2; t++)
                    m += sg * (t == 0 ? 1 : -1) * mult.GetValueOrDefault((key.Item1 + da, key.Item2 + db, key.Item3 + 2 * t, key.Item4));
            if (m < 0) throw new InvalidOperationException("negative multiplicity");
            if (m > 0) res.Add(new Irrep(key.Item1, key.Item2, key.Item3, key.Item4, m));
        }
        return res.OrderBy(r => r.ColourDim).ThenBy(r => r.M).ThenBy(r => r.Y6).ThenBy(r => r.A).ToList();
    }

    private static readonly Dictionary<(int, int), string> PieceName = new()
    {
        [(0, 0)] = "(1;1,1)", [(1, 0)] = "(6;1,1)", [(0, 1)] = "(1;2,2)", [(2, 0)] = "(15;1,1)", [(1, 1)] = "(6;2,2)", [(0, 2)] = "(1;3,1)+(1;1,3)",
        [(3, 0)] = "(10;1,1)+conj", [(2, 1)] = "(15;2,2)", [(1, 2)] = "(6;3,1)+(6;1,3)", [(0, 3)] = "(1;2,2)",
        [(4, 0)] = "(15;1,1)", [(3, 1)] = "(10;2,2)+conj", [(2, 2)] = "(15;3,1)+(15;1,3)", [(1, 3)] = "(6;2,2)", [(0, 4)] = "(1;1,1)",
        [(5, 0)] = "(6;1,1) [A5]", [(4, 1)] = "(15;2,2) [B4]", [(3, 2)] = "(10;3,1)+conj [CL] and (10;1,3)+conj [W]", [(2, 3)] = "(15;2,2) [B2]", [(1, 4)] = "(6;1,1) [A1]",
    };

    public static int[] DoubletCounts = new int[6];

    public static void Part1(Report rep)
    {
        var table = new List<object>();
        bool dimsOk = true, conjOk = true;
        var where = new List<string>();
        for (int k = 0; k <= 5; k++)
        {
            int total = 0;
            for (int p = 0; p <= Math.Min(k, 6); p++)
            {
                int q = k - p;
                if (q > 4) continue;
                var irreps = DecomposeH(Cx.Monomials(p, q).Select(Cx.Weight));
                long dim = irreps.Sum(r => r.Dim * r.Mult);
                long expectDim = (long)Binom(6, p) * Binom(4, q);
                dimsOk &= dim == expectDim;
                long up = irreps.Where(r => r.ColourDim == 1 && r.M == 1 && r.Y6 == 3).Sum(r => r.Mult);
                long down = irreps.Where(r => r.ColourDim == 1 && r.M == 1 && r.Y6 == -3).Sum(r => r.Mult);
                conjOk &= up == down;
                total += (int)up;
                if (up > 0) where.Add($"Lambda^{k}: {up} in Lambda^{p}(R^6)xLambda^{q}(R^4) = {PieceName[(p, q)]}");
                table.Add(new
                {
                    degree = k, p, q, piece = PieceName[(p, q)], realDimension = expectDim,
                    doubletsYPlusHalf = up, doubletsYMinusHalf = down,
                    colourTriplets = irreps.Where(r => r.ColourDim == 3).Select(r => new { irrep = r.Label, multiplicity = r.Mult }).ToList(),
                    hDecomposition = string.Join(" + ", irreps.Select(r => (r.Mult > 1 ? r.Mult + "x" : "") + r.Label)),
                });
            }
            DoubletCounts[k] = total;
        }
        rep.Tables["doubletInventory"] = new
        {
            counting = "numbers of irreducible (1,2,+1/2) [equal to the number of (1,2,-1/2)] in the complexification of each piece; a REAL form field of that piece carries that many independent complex doublets (4 real dimensions each). Lambda^(10-k) is isomorphic to Lambda^k as a k-representation (Hodge star).",
            perDegree = Enumerable.Range(0, 6).Select(k => new { degree = k, complexDoubletsPerRealField = DoubletCounts[k] }).ToList(),
            pieces = table,
            evidence = "computed (Weyl character multiplicities for su(3)+su(2)_L with the u(1)_Y label)",
        };
        bool expected = DoubletCounts.SequenceEqual(new[] { 0, 1, 0, 2, 1, 2 });
        rep.Check("doublet-inventory-under-h", dimsOk && conjOk && expected,
            $"colour-singlet su(2)_L doublets with |Y| = 1/2 per form degree k = 0..5 (complex doublets carried by one REAL form field): {string.Join(",", DoubletCounts)}; dimension sums of the h-decompositions match binomials ({dimsOk}); Y = +1/2 and -1/2 counts agree ({conjOk}). Locations: {string.Join("; ", where)}. Known totals: a real 10 holds ONE complex doublet (its (1;2,2) is 4 real dimensions; the complexified 10 has one of each sign of Y, i.e. 'two doublets' only for a complex 10); the 120 has 2 (one in (1;2,2), one in (15;2,2)); Lambda^5 = 126 + conj has 2 as a real field, i.e. the complex 126 has one of each sign, in (15;2,2)");
    }

    public static int Binom(int n, int k) { long r = 1; for (int i = 0; i < k; i++) r = r * (n - i) / (i + 1); return (int)r; }

    // ---------------------------------------------------------------- Part 2
    public static Fr[,] Lm(params (int a, int b, int c)[] terms)
    {
        var m = Mx.Zero(10);
        foreach (var (a, b, c) in terms) { m[a, b] += Q(c); m[b, a] -= Q(c); }
        return m;
    }

    public static readonly List<Fr[,]> KBasis = BuildK();
    public static readonly Fr[,] J10 = Lm((0, 1, 1), (2, 3, 1), (4, 5, 1), (6, 7, 1), (8, 9, -1));
    // Q = T3L + Y = -(1/3) J6 + L67 ; Y = -(1/3) J6 + (L67 - L89)/2 ; T3L = (L67 + L89)/2  (eigenvalue i * charge)
    public static readonly Fr[,] Q10 = Mx.Lin((Q(-1, 3), Lm((0, 1, 1), (2, 3, 1), (4, 5, 1))), (Fr.One, Lm((6, 7, 1))));
    public static readonly Fr[,] Y10 = Mx.Lin((Q(-1, 3), Lm((0, 1, 1), (2, 3, 1), (4, 5, 1))), (Q(1, 2), Lm((6, 7, 1), (8, 9, -1))));
    public static readonly Fr[,] T3L10 = Mx.Scale(Q(1, 2), Lm((6, 7, 1), (8, 9, 1)));

    private static List<Fr[,]> BuildK()
    {
        var l = new List<Fr[,]>();
        for (int a = 0; a < 6; a++) for (int b = a + 1; b < 6; b++) l.Add(Lm((a, b, 1)));
        for (int a = 6; a < 10; a++) for (int b = a + 1; b < 10; b++) l.Add(Lm((a, b, 1)));
        return l;
    }

    public static Fr[] V0 = Array.Empty<Fr>();       // Re Omega over Masks5
    public static List<Fr[,]> HBasis = new();        // stabiliser of v0 in k
    public static Fr[] Vec(params (int idx, long val)[] e) { var v = Rf.Zero(10); foreach (var (i, x) in e) v[i] = Q(x); return v; }

    public static (Fr re, Fr im) Omega(Fr[] a, Fr[] b)
    {
        // omega = z3 ^ zbar4 evaluated on (a,b): (a6 + i a7)(b8 - i b9) - (b6 + i b7)(a8 - i a9)
        Fr re = a[6] * b[8] + a[7] * b[9] - b[6] * a[8] - b[7] * a[9];
        Fr im = a[7] * b[8] - a[6] * b[9] - b[7] * a[8] + b[6] * a[9];
        return (re, im);
    }

    public static Fr GValue(Fr[] w, Fr[] p1, Fr[] p2)
    {
        var f = Rf.Contract(p1, Rf.Contract(p2, Rf.FromVec5(w)));
        return Rf.Dot(f, f);
    }

    public static void Part2a(Report rep)
    {
        // v0 = Re(z0 z1 z2 z3 zbar4)
        var omega = Cx.ToReal((1 << 0) | (1 << 2) | (1 << 4) | (1 << 6) | (1 << 9));
        V0 = Rf.Masks5.Select(m => Q(omega[m].Re)).ToArray();
        var v0n = Lx.Dot(V0, V0);
        HBasis = Mx.Where(KBasis, x => Rf.Act5(x, V0));
        var cent = Mx.Centralizer(KBasis, new[] { J10 });
        var alt = Mx.Where(cent, x => new[] { Mx.Tr(Mx.Mul(x, J10)) });
        bool hOk = HBasis.Count == 12 && Mx.SameSpan(HBasis, alt) && Mx.Contains(HBasis, Y10) && Mx.Contains(HBasis, T3L10) && Mx.Contains(HBasis, Q10)
                   && Mx.Derived(HBasis).Count == 11 && v0n == Q(16);
        rep.Check("control-phase641-stabiliser-of-the-five-form-vacuum", hOk,
            $"v0 = Re(z0 z1 z2 z3 zbar4), |v0|^2 = {v0n}; stabiliser in k = so(6)+so(4): dimension {HBasis.Count}, equal to {{X: [X,J]=0, tr(XJ)=0}} ({Mx.SameSpan(HBasis, alt)}), derived algebra {Mx.Derived(HBasis).Count} = su(3)+su(2)_L, contains Y, T3L and Q = T3L + Y as explicit 10x10 generators (phase641 reproduced)");

        var rows = new List<object>();
        bool allOk = true;
        (int dim, bool hasQ, int derived, bool centreQ) Stab(params Fr[][] phis)
        {
            var st = Mx.Where(HBasis, x => phis.SelectMany(p => Rf.MatVec(x, p)).ToArray());
            int der = st.Count == 0 ? 0 : Mx.Derived(st).Count;
            bool hasQ = st.Count > 0 && Mx.Contains(st, Q10);
            return (st.Count, hasQ, der, hasQ && st.Count == der + 1);
        }
        void Row(string field, string label, int expectDim, bool expectQ, params Fr[][] phis)
        {
            var (dim, hasQ, der, centreQ) = Stab(phis);
            string omegaStr = "n/a";
            bool omegaZero = true;
            if (phis.Length == 2)
            {
                var om = Omega(phis[0], phis[1]);
                omegaZero = om.re.IsZero && om.im.IsZero;
                omegaStr = Cl.Str(om);
            }
            bool ok = dim == expectDim && hasQ == expectQ && der == 8 && (phis.Length != 2 || omegaZero == (dim == 9));
            allOk &= ok;
            rows.Add(new { field, value = label, stabiliserDimension = dim, derivedDimension = der, containsQ = hasQ, omegaOfPair = omegaStr, asExpected = ok });
        }
        // real 10: one complex doublet
        Row("real 10", "2 e8 (neutral direction)", 9, true, Vec((8, 2)));
        Row("real 10", "3 e8 - 5 e9 (neutral plane, rotated by Y)", 9, true, Vec((8, 3), (9, -5)));
        Row("real 10", "e6 (conjugate alignment)", 9, false, Vec((6, 1)));
        Row("real 10", "e6 + 2 e7 - e8 + 3 e9 (arbitrary)", 9, false, Vec((6, 1), (7, 2), (8, -1), (9, 3)));
        // two real 10s = complex 10: two doublets
        Row("complex 10", "phi1 = 2 e8, phi2 = e8 + e9 (neutral, generic magnitudes and phase)", 9, true, Vec((8, 2)), Vec((8, 1), (9, 1)));
        Row("complex 10", "phi1 = 3 e8 + e9, phi2 = -2 e8 + 7 e9", 9, true, Vec((8, 3), (9, 1)), Vec((8, -2), (9, 7)));
        Row("complex 10", "phi1 = e8, phi2 = e9 (only one of the two doublets nonzero)", 9, true, Vec((8, 1)), Vec((9, 1)));
        Row("complex 10", "phi1 = 2 e8, phi2 = 5 e8 (zero relative phase)", 9, true, Vec((8, 2)), Vec((8, 5)));
        Row("complex 10", "phi1 = e8, phi2 = e6 (misaligned)", 8, false, Vec((8, 1)), Vec((6, 1)));
        Row("complex 10", "phi1 = 2 e8 + e6, phi2 = e8 + e9 - 3 e7 (generic)", 8, false, Vec((8, 2), (6, 1)), Vec((8, 1), (9, 1), (7, -3)));
        Row("complex 10", "phi1 = e6 + 2 e7 - e8 + 3 e9, phi2 = J4 phi1 (parallel doublets, not in the neutral plane)", 9, false,
            Vec((6, 1), (7, 2), (8, -1), (9, 3)), Rf.MatVec(J10, Vec((6, 1), (7, 2), (8, -1), (9, 3))));
        rep.Tables["electroweakStabilisers"] = new
        {
            rows,
            statement = "REAL 10: the bidoublet is 4 real dimensions = one complex doublet; su(2)_L x u(1)_Y acts transitively on its spheres, so EVERY nonzero value leaves su(3)+u(1) (dimension 9, conjugate to u(1)_em) and no charge-breaking alignment exists (proved; computed at 4 rational points). COMPLEX 10 (two real 10s, 8 real dimensions, two doublets): the stabiliser is su(3)+u(1) exactly when the two doublets are parallel, omega(phi1,phi2) = 0 with omega = z3^zbar4 (a 6-dimensional set; the neutral family with two magnitudes and a relative phase is its slice, with stabiliser su(3)+u(1)_em and Q = T3L + Y); a GENERIC value has stabiliser su(3) only (dimension 8), i.e. breaks electric charge. The task's 'dimension 9 for generic values' holds only inside the aligned family.",
            evidence = "computed at the listed rational points; the if-and-only-if is the standard statement for two doublets of equal hypercharge (proved by transitivity)",
        };
        rep.Check("electroweak-vacuum-stabiliser", allOk,
            "stabiliser in h = su(3)+su(2)_L+u(1)_Y (on top of v0): real 10, every tested nonzero value: dimension 9 with derived algebra su(3) (8); in the neutral plane span(e8,e9) it is su(3)+u(1)_em with Q = T3L + Y exactly. Complex 10: neutral family (two magnitudes, relative phase; also one doublet zero, also zero phase): dimension 9 with Q; misaligned and generic values: dimension 8 (su(3) only, charge-breaking); dimension 9 exactly at the points where omega(phi1,phi2) = 0");

        // G identity
        bool gOk = true;
        var samples = new (Fr[] a, Fr[] b)[]
        {
            (Vec((8, 2)), Vec((8, 1), (9, 1))), (Vec((8, 1)), Vec((6, 1))), (Vec((6, 1), (7, 2), (8, -1), (9, 3)), Vec((6, 2), (7, -1), (8, 4), (9, 1))),
            (Vec((6, 3), (9, 1)), Vec((7, 1), (8, -2))), (Vec((6, 1), (7, 2), (8, -1), (9, 3)), Rf.MatVec(J10, Vec((6, 1), (7, 2), (8, -1), (9, 3)))),
        };
        var gvals = new List<string>();
        foreach (var (a, b) in samples)
        {
            var g = GValue(V0, a, b);
            var om = Omega(a, b);
            var o2 = om.re * om.re + om.im * om.im;
            gOk &= g == Q(4) * o2;
            gvals.Add($"{g}=4*{o2}");
        }
        GIdentityOk = gOk;
        rep.Check("alignment-invariant-g-equals-four-omega-squared", gOk,
            $"the so(10)-invariant quartic G(w;phi1,phi2) = |i_phi1 i_phi2 w|^2 at w = v0 and phi1, phi2 in R^4 equals 4 |omega(phi1,phi2)|^2 >= 0 at 5 rational sample pairs ({string.Join(", ", gvals)}); it vanishes exactly on parallel doublets, so a positive coefficient of G selects the charge-preserving alignment (sampled identity; the general identity follows from v0 = Re(Omega_6 ^ omega))");
    }

    public static bool GIdentityOk;
}
