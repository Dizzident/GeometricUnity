using Phase633;

namespace Phase647;

public sealed record RelationResult(bool Ok, string Detail, string Short, string[] Statements);

/// <summary>Explicit algebraic relations, verified exactly at rational points (no derivatives).</summary>
public static class Relations
{
    private static Fr Re(Cx z) => z.Re.V;

    public static object ObservableCounts() => new
    {
        conventions = "tree level, at the symmetry-breaking scale; masses = singular values of the sector matrices; mixing = mismatch of the left-handed (weak-doublet) bases; rotations of the weak singlets are unobservable; light neutral states of Majorana type",
        chargedFermionMasses = new { upType = 3, downType = 3, chargedLeptons = 3, total = 9 },
        quarkMixing = new { angles = 3, phases = 1, total = 4 },
        lightNeutral = new { masses = 3, angles = 3, diracTypePhase = 1, majoranaTypePhases = 2, total = 9 },
        heavySinglets = new { masses = 3, note = "their mixings are not observable at low energy; kept separate" },
        levelC = 13,
        levelL19 = "13 + 6 = 19: neutral sector without the absolute scale and without Majorana-type phases (2 squared-mass splittings, 3 angles, 1 Dirac-type phase)",
        levelL20 = "13 + 7 = 20: with the absolute neutral scale, without Majorana-type phases",
        levelL22 = "13 + 9 = 22: all low-energy flavour quantities",
        levelL25 = "22 + 3 = 25: with the heavy singlet masses",
        dimensionless = "one overall scale for the charged sectors and one for the light neutral sector: C 12, L19 17, L20 18, L22 20 dimensionless quantities (L25: 22 if the heavy scale is counted as a third scale). Because the two scale directions are tangent to every model image, N - r is the same for the dimensionless quantities.",
        phaseBlindClass = "if all matrices are real every phase is trivial: C 12, L19 17, L20 18, L22 18, L25 21",
    };

    public static RelationResult S1Identities(Spec s1, int salt1, Spec gen, int[] seeds)
    {
        var names = new[]
        {
            "tr Hd^k = tr He^k, k = 1,2,3 (M_d = M_e)",
            "(tr Hu)^2 tr Hd^2 - tr Hu^2 (tr Hd)^2 = 0",
            "(tr Hu)^3 tr Hd^3 - tr Hu^3 (tr Hd)^3 = 0",
            "tr(Hu^a Hd^b) (tr Hd)^a - (tr Hu)^a tr Hd^(a+b) = 0 for a,b in {1,2}",
            "[Hu, Hd] = 0 and Im tr(Hu^2 Hd^2 Hu Hd) = 0",
        };
        Fr[] Eval(Mats m)
        {
            var hu = CM.Mul(m.Mu, CM.Dag(m.Mu)); var hd = CM.Mul(m.Md, CM.Dag(m.Md)); var he = CM.Mul(m.Me, CM.Dag(m.Me));
            Cx[,] Pow(Cx[,] a, int k) { var r = a; for (int i = 1; i < k; i++) r = CM.Mul(r, a); return r; }
            Fr T(Cx[,] a, int k) => Re(CM.Tr(Pow(a, k)));
            var o = new List<Fr>();
            for (int k = 1; k <= 3; k++) o.Add(T(hd, k) - T(he, k));
            Fr tu = T(hu, 1), td = T(hd, 1);
            o.Add(tu * tu * T(hd, 2) - T(hu, 2) * td * td);
            o.Add(tu * tu * tu * T(hd, 3) - T(hu, 3) * td * td * td);
            for (int a = 1; a <= 2; a++)
                for (int b = 1; b <= 2; b++)
                {
                    Fr tda = a == 1 ? td : td * td, tua = a == 1 ? tu : tu * tu;
                    o.Add(Re(CM.TrP(Pow(hu, a), Pow(hd, b))) * tda - tua * T(hd, a + b));
                }
            var c = CM.Sub(CM.Mul(hu, hd), CM.Mul(hd, hu));
            o.Add(CM.IsExactZero(c) ? Fr.Zero : Fr.One);
            o.Add(CM.TrP(CM.Mul(hu, hu, hd, hd), CM.Mul(hu, hd)).Im.V);
            return o.ToArray();
        }
        bool vanish = true, nonVacuous = true;
        foreach (var seed in seeds)
        {
            vanish &= Eval(Runner.BuildConst(s1, Runner.Point(Runner.ParamCount(s1), seed, salt1))).All(x => x.IsZero);
            nonVacuous &= Eval(Runner.BuildConst(gen, Runner.Point(Runner.ParamCount(gen), seed, 0))).All(x => !x.IsZero);
        }
        return new RelationResult(vanish && nonVacuous,
            $"11 polynomial identities among the invariants (3 + 2 + 4 + commutator + phase invariant; 9 independent by the rank count) vanish exactly at 3 rational S1 points: {vanish}; none of them vanishes at the 3 general control points: {nonVacuous}",
            $"vanish at S1: {vanish}; non-vacuous: {nonVacuous}", names);
    }

    public static RelationResult S2Linear(Spec s, int salt, int[] seeds)
    {
        bool ok = true, indep = true;
        var four = Cx.Real((Fr)4); var three = Cx.Real((Fr)3);
        foreach (var seed in seeds)
        {
            var v = Runner.Point(Runner.ParamCount(s), seed, salt);
            var p = P.Read(s, new Reader(i => Du.Const(v[i]), s.Real));
            var m = Model.Build(s, p, Cx.One, Cx.One, Cx.One);
            var d = p.Vu * p.Ad - p.Au * p.Vd;
            indep &= !d.IsExactZero;
            var me = CM.Lin((four * p.Vd * p.Ad / d, m.Mu), (-(p.Vd * p.Au + three * p.Ad * p.Vu) / d, m.Md));
            var mn = CM.Lin(((p.Vu * p.Ad + three * p.Au * p.Vd) / d, m.Mu), (-(four * p.Vu * p.Au) / d, m.Md));
            ok &= CM.IsExactZero(CM.Sub(me, m.Me)) && CM.IsExactZero(CM.Sub(mn, m.MnuD));
            // M_R proportional to M_d - M_e and to M_u - M_nuD
            var f1 = CM.Sub(m.Md, m.Me); var f2 = CM.Sub(m.Mu, m.MnuD);
            ok &= CM.IsExactZero(CM.Sub(CM.Scale(four * p.Ad, m.MR!), CM.Scale(p.VR, f1)));
            ok &= CM.IsExactZero(CM.Sub(CM.Scale(four * p.Au, m.MR!), CM.Scale(p.VR, f2)));
        }
        var st = new[]
        {
            "D = v_u a_d - a_u v_d (nonzero generically)",
            "M_e   = [ 4 v_d a_d M_u - (v_d a_u + 3 a_d v_u) M_d ] / D",
            "M_nuD = [ (v_u a_d + 3 a_u v_d) M_u - 4 v_u a_u M_d ] / D",
            "M_R = (v_R / 4 a_d) (M_d - M_e) = (v_R / 4 a_u) (M_u - M_nuD)",
            "light neutral matrix (type-I-like term) = -M_nuD M_R^-1 M_nuD^T with both factors given by the lines above: a function of M_u, M_d, three complex ratios and nothing else",
        };
        return new RelationResult(ok && indep,
            $"{s.Id}: the four Dirac-type matrices span a two-dimensional space; M_e and M_nuD are the stated combinations of M_u and M_d, and M_R is proportional to M_d - M_e: exact at 3 rational points: {ok}; D != 0: {indep}",
            $"{ok}", st);
    }

    /// <summary>
    /// S3: M_e = alpha M_u + beta M_d with real alpha, beta and real symmetric matrices. With the signed traces
    /// t_x = tr M_x, s_xy = tr(M_x M_y), c_xyz = tr(M_x M_y M_z) the three trace equations for M_e leave one
    /// condition after eliminating alpha and beta: a resultant.
    /// </summary>
    public static RelationResult S3Resultant(Spec s, int salt, int[] seeds)
    {
        Fr[,] Val(Cx[,] m) { var r = new Fr[3, 3]; for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) r[i, j] = m[i, j].Re.V; return r; }
        Fr Res(Fr[,] mu, Fr[,] md, Fr[,] me)
        {
            Fr T1(Fr[,] a) => Mx.Tr(a);
            Fr T2(Fr[,] a, Fr[,] b) => Mx.Tr(Mx.Mul(a, b));
            Fr T3(Fr[,] a, Fr[,] b, Fr[,] c) => Mx.Tr(Mx.Mul(Mx.Mul(a, b), c));
            Fr tu = T1(mu), td = T1(md), te = T1(me);
            Fr[] beta = { te / td, -(tu / td) };          // beta = b0 + b1 alpha
            Fr[] alpha = { Fr.Zero, Fr.One };
            Fr[] Mul(Fr[] a, Fr[] b)
            {
                var r = Enumerable.Repeat(Fr.Zero, a.Length + b.Length - 1).ToArray();
                for (int i = 0; i < a.Length; i++) for (int j = 0; j < b.Length; j++) r[i + j] += a[i] * b[j];
                return r;
            }
            Fr[] Sum(int deg, params (Fr c, Fr[] p)[] terms)
            {
                var r = Enumerable.Repeat(Fr.Zero, deg + 1).ToArray();
                foreach (var (c, p) in terms) for (int i = 0; i < p.Length; i++) r[i] += c * p[i];
                return r;
            }
            var a2 = Mul(alpha, alpha); var ab = Mul(alpha, beta); var b2 = Mul(beta, beta);
            var quad = Sum(2, (T2(mu, mu), a2), ((Fr)2 * T2(mu, md), ab), (T2(md, md), b2), (-T2(me, me), new[] { Fr.One }));
            var cub = Sum(3, (T3(mu, mu, mu), Mul(a2, alpha)), ((Fr)3 * T3(mu, mu, md), Mul(a2, beta)), ((Fr)3 * T3(mu, md, md), Mul(alpha, b2)),
                (T3(md, md, md), Mul(b2, beta)), (-T3(me, me, me), new[] { Fr.One }));
            // Sylvester matrix of quad (degree 2) and cub (degree 3): 5 x 5
            var syl = new Fr[5, 5];
            for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) syl[i, j] = Fr.Zero;
            for (int r = 0; r < 3; r++) for (int k = 0; k <= 2; k++) syl[r, r + k] = quad[2 - k];
            for (int r = 0; r < 2; r++) for (int k = 0; k <= 3; k++) syl[3 + r, r + k] = cub[3 - k];
            return Lin.Det(syl);
        }
        bool vanish = true, nonVacuous = true;
        int n = Runner.ParamCount(s);
        var built = seeds.Select(seed => Runner.BuildConst(s, Runner.Point(n, seed, salt))).ToList();
        for (int i = 0; i < built.Count; i++)
        {
            var m = built[i];
            vanish &= Res(Val(m.Mu), Val(m.Md), Val(m.Me)).IsZero;
            // three unrelated real symmetric matrices: sectors taken from three different model points
            var other = built[(i + 1) % built.Count]; var third = built[(i + 2) % built.Count];
            nonVacuous &= !Res(Val(m.Mu), Val(other.Md), Val(third.Me)).IsZero;
        }
        var st = new[]
        {
            "signed traces of the real symmetric matrices: t_x = tr M_x, s_xy = tr(M_x M_y), c_xyz = tr(M_x M_y M_z)",
            "beta = (t_e - alpha t_u) / t_d",
            "q(alpha) = s_uu alpha^2 + 2 s_ud alpha beta + s_dd beta^2 - s_ee",
            "c(alpha) = c_uuu alpha^3 + 3 c_uud alpha^2 beta + 3 c_udd alpha beta^2 + c_ddd beta^3 - c_eee",
            "relation: Resultant_alpha(q, c) = 0 (5 x 5 Sylvester determinant)",
            "the signed traces are fixed by masses and mixing only up to the unobservable signs of the nine eigenvalues: the relation holds for one sign assignment",
        };
        return new RelationResult(vanish && nonVacuous,
            $"S3: the one relation among charged-lepton, down-type and up-type quantities and quark mixing, as a resultant of signed-trace polynomials: vanishes exactly at 3 rational S3 points: {vanish}; nonzero for unrelated real symmetric matrices: {nonVacuous}",
            $"vanishes at S3 points: {vanish}; non-vacuous: {nonVacuous}", st);
    }
}

/// <summary>Toy with a known answer: two real symmetric 2x2 coupling matrices, sectors with fixed ratios.</summary>
public static class Toy
{
    public static RelationResult Run()
    {
        bool ok = true; var notes = new List<string>();
        int[] seeds = { 1, 2, 3, 4, 5 };
        int full2 = 0, full3 = 0, max2 = 0, max3 = 0, cfull = 0, cmax2 = 0, cmax3 = 0; bool specialExplained = true;
        Cx[,] Sym2(Du a, Du b, Du c)
        {
            var m = new Cx[2, 2];
            m[0, 0] = Cx.Real(a); m[0, 1] = Cx.Real(b); m[1, 0] = Cx.Real(b); m[1, 1] = Cx.Real(c);
            return m;
        }
        List<Du> Inv(Cx[,] m1, Cx[,] m2, Cx[,]? m3)
        {
            var h1 = CM.Mul(m1, m1); var h2 = CM.Mul(m2, m2);
            var o = new List<Du> { CM.Tr(h1).Re, CM.TrP(h1, h1).Re, CM.Tr(h2).Re, CM.TrP(h2, h2).Re, CM.TrP(h1, h2).Re };
            if (m3 is not null) { var h3 = CM.Mul(m3, m3); o.Add(CM.Tr(h3).Re); o.Add(CM.TrP(h3, h3).Re); }
            return o;
        }
        int RankOf(List<Du> inv, int n) => Lin.Rank(inv.Select(d => Enumerable.Range(0, n).Select(i => d.G is null ? Fr.Zero : d.G[i]).ToArray()));
        var ranks = new List<string>();
        foreach (var seed in seeds)
        {
            var v = Runner.Point(9, seed, 99);
            // general control: independent symmetric matrices
            var g = Enumerable.Range(0, 9).Select(i => Du.Var(v[i], i, 9)).ToArray();
            Cx[,] g1 = Sym2(g[0], g[1], g[2]), g2 = Sym2(g[3], g[4], g[5]), g3 = Sym2(g[6], g[7], g[8]);
            int c2 = RankOf(Inv(g1, g2, null), 9), c3 = RankOf(Inv(g1, g2, g3), 9);
            // model
            var p = Enumerable.Range(0, 6).Select(i => Du.Var(v[i], i, 6)).ToArray();
            Cx[,] h = Sym2(p[0], p[1], p[2]), f = Sym2(p[3], p[4], p[5]);
            Cx K(int k) => Cx.Real((Fr)k);
            Cx[,] m1 = CM.Add(h, f), m2 = CM.Lin((K(1), h), (K(-3), f)), m3 = CM.Lin((K(1), h), (K(2), f));
            int r2 = RankOf(Inv(m1, m2, null), 6), r3 = RankOf(Inv(m1, m2, m3), 6);
            // orbit of the common rotation: derivative of (1+tX)^T M (1+tX) at t = 0
            var t = Du.Var(Fr.Zero, 0, 1);
            var u = CM.Id(2); u[0, 1] = Cx.Real(t); u[1, 0] = Cx.Real(-t);
            Cx[,] hc = Sym2(Du.Const(v[0]), Du.Const(v[1]), Du.Const(v[2])), fc = Sym2(Du.Const(v[3]), Du.Const(v[4]), Du.Const(v[5]));
            var hr = CM.Mul(CM.T(u), hc, u); var fr = CM.Mul(CM.T(u), fc, u);
            var gen = new[] { hr[0, 0], hr[0, 1], hr[1, 1], fr[0, 0], fr[0, 1], fr[1, 1] }.Select(d => new[] { d.Re.G![0] });
            int orbit = Lin.Rank(gen);
            // explicit identities with signed traces: M3 = (5 M1 - M2)/4
            Fr T(Cx[,] a) => CM.Tr(a).Re.V;
            Fr T2(Cx[,] a, Cx[,] b) => CM.TrP(a, b).Re.V;
            bool id1 = ((Fr)4 * T(m3) - (Fr)5 * T(m1) + T(m2)).IsZero;
            bool id2 = ((Fr)16 * T2(m3, m3) - (Fr)25 * T2(m1, m1) + (Fr)10 * T2(m1, m2) - T2(m2, m2)).IsZero;
            bool nv = !((Fr)4 * T(g3) - (Fr)5 * T(g1) + T(g2)).IsZero && !((Fr)16 * T2(g3, g3) - (Fr)25 * T2(g1, g1) + (Fr)10 * T2(g1, g2) - T2(g2, g2)).IsZero;
            ok &= orbit == 1 && id1 && id2 && nv;
            cmax2 = System.Math.Max(cmax2, c2); cmax3 = System.Math.Max(cmax3, c3);
            if (c2 == 5 && c3 == 7) cfull++;
            max2 = System.Math.Max(max2, r2); max3 = System.Math.Max(max3, r3);
            if (r2 == 5) full2++;
            if (r3 == 5) full3++;
            string special = "";
            if (!(r2 == 5 && r3 == 5 && c2 == 5 && c3 == 7))
            {
                var zero = new List<string>();
                foreach (var (nm, mat) in new[] { ("M1", m1), ("M2", m2), ("M3", m3), ("control 1", g1), ("control 2", g2), ("control 3", g3) })
                    if (T(mat).IsZero) zero.Add(nm);
                bool Commute(Cx[,] a, Cx[,] b) { var a2 = CM.Mul(a, a); var b2 = CM.Mul(b, b); return CM.IsExactZero(CM.Sub(CM.Mul(a2, b2), CM.Mul(b2, a2))); }
                if (Commute(m1, m2)) zero.Add("[M1^2, M2^2] = 0");
                if (Commute(g1, g2)) zero.Add("[control 1^2, control 2^2] = 0");
                if (zero.Count == 0) specialExplained = false;
                special = $" [special point of the squared-matrix coordinates: {(zero.Count == 0 ? "unexplained" : "traceless or commuting squares: " + string.Join(", ", zero))}]";
            }
            ranks.Add($"control {c2}/{c3}, model {r2}/{r3}, orbit {orbit}{special}");
        }
        ok &= max2 == 5 && max3 == 5 && full2 >= 3 && full3 >= 3 && cmax2 == 5 && cmax3 == 7 && cfull >= 3 && specialExplained;
        string shortText = $"6 - 1 = 5 parameters; two sectors N = 5, generic r = {max2} (attained at {full2} of 5 points), {5 - max2} relations; three sectors N = 7, generic r = {max3} (attained at {full3} of 5 points), {7 - max3} relations ({string.Join("; ", ranks)})";
        return new RelationResult(ok,
            "M1 = H + F, M2 = H - 3F, M3 = H + 2F, real symmetric 2x2; sectors 1 and 2 share a basis (2 + 2 eigenvalues and one angle), sector 3 has 2 eigenvalues. Hand count: " + shortText + "; the two relations are the stated signed-trace identities, exact at 5 points and violated by independent matrices",
            shortText,
            new[] { "4 tr M3 = 5 tr M1 - tr M2", "16 tr M3^2 = 25 tr M1^2 - 10 tr(M1 M2) + tr M2^2" });
    }
}
