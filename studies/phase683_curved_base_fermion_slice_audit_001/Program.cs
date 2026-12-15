// Phase683 - fermionic operator on the conformal slice of the total space over a constant-curvature base:
// link legs, sign table, harmonic reduction to an ordinary system along the scale direction, both Clifford signs,
// end behaviour, discrete values of the constant, off-slice expansions, negative controls.
// Reads NO input file.  Writes output/curved_base_fermion_slice_audit.json and ..._summary.json only.
// No measured value appears anywhere; no number here is a property of the full theory.
using System.Diagnostics;
using System.Numerics;
using System.Text.Json;

namespace Phase683;

public static class Program
{
    static readonly List<(string id, bool passed, string detail)> Checks = new();
    static readonly Dictionary<string, object> Results = new();
    static readonly Stopwatch Clock = Stopwatch.StartNew();

    static void Check(string id, bool ok, string detail)
    {
        Checks.Add((id, ok, detail));
        Console.WriteLine($"[{(ok ? "PASS" : "FAIL")}] {id} ({Clock.Elapsed.TotalSeconds:F1}s): {detail}");
    }

    static readonly ParallelOptions Po = new() { MaxDegreeOfParallelism = 4 };
    static readonly ParallelOptions Po2 = new() { MaxDegreeOfParallelism = 2 };
    static Q F(long a, long b) => Q.F(a, b);

    // ------------------------------------------------------------------------------------------------ geometry
    static (bool diag, bool uniform, Q h, Q nine, Q tr) RicciEig(Geo g, Q ks, out bool bianchi)
    {
        var rm = g.CurvatureOperators(ks);
        bianchi = g.FirstBianchi(rm);
        var ric = Geo.Ricci(rm);
        bool diag = true, uni = true;
        var e = new Q[14];
        for (int b = 0; b < 14; b++) for (int c = 0; c < 14; c++) if (b != c && !ric[b, c].IsZero) diag = false;
        for (int b = 0; b < 14; b++) e[b] = ric[b, b] / g.G[b];
        for (int b = 1; b < 4; b++) uni &= e[b] == e[0];
        for (int b = 5; b < 13; b++) uni &= e[b] == e[4];
        return (diag, uni, e[0], e[4], e[13]);
    }

    static (PolyQ muH, PolyQ muTr, PolyQ mu9, PolyQ gH, PolyQ gTr, PolyQ g9) LegValues(Geo g, bool mergeTrace = false)
    {
        // Ricci eigenvalues are affine in u = K L / s (the bracket term enters linearly); two exact evaluations fix them
        var r0 = RicciEig(g, Q.Zero, out _); var r1 = RicciEig(g, Q.One, out _);
        PolyQ Aff(Q a, Q b) => new(a, b - a);
        PolyQ rh = Aff(r0.h, r1.h), r9 = Aff(r0.nine, r1.nine), rt = Aff(r0.tr, r1.tr);
        PolyQ scal = (Q)4 * rh + (Q)9 * r9 + rt;
        PolyQ half = PolyQ.Const(F(1, 2));
        PolyQ gH = rh - half * scal, gT = rt - half * scal, g9 = r9 - half * scal;
        if (mergeTrace) gT = gH;
        PolyQ sum = (Q)4 * gH + gT + (Q)9 * g9;
        return (sum - (Q)2 * gH, sum - (Q)2 * gT, sum - (Q)2 * g9, gH, gT, g9);
    }

    static bool IsMult(GQ[] x, GQ[] y, GQ c) { for (int i = 0; i < x.Length; i++) if (x[i] != c * y[i]) return false; return true; }
    static bool IsZeroV(GQ[] x) => x.All(v => v.IsZero);

    sealed class BlockReport
    {
        public bool Ok, Rank12;
        public int KerPlus, KerMinus;
        public List<string> Fail = new();
        public GQ[,] Basis = LA.Zero(1, 1);
    }

    /// <summary>splits the 12-dimensional reduced system into four cyclic blocks (e1, e2~ = (C+1) e1, e3~ = B e2~) and checks every relation exactly</summary>
    static BlockReport Blocks(GQ[,] c1, GQ[,] m0, GQ[,] m1, GQ[,] b, int cs)
    {
        var rep = new BlockReport { Ok = true };
        GQ w = cs == 1 ? GQ.I : GQ.One;
        var cols = new List<GQ[]>();
        foreach (int sigma in new[] { 1, -1 })
        {
            GQ lam = (GQ)(99 * sigma) * w;
            var ker = LA.NullSpace(LA.Add(m0, LA.Id(12), -lam));
            if (sigma == 1) rep.KerPlus = ker.Count; else rep.KerMinus = ker.Count;
            foreach (var e1 in ker)
            {
                var e2 = LA.MulVec(c1, e1); var e3 = LA.MulVec(b, e2);
                void Req(bool c, string what) { if (!c) { rep.Ok = false; rep.Fail.Add($"sigma={sigma}: {what}"); } }
                Req(IsMult(LA.MulVec(m1, e1), e1, (GQ)(132 * sigma) * w), "M1 e1 = 132 e1");
                Req(IsZeroV(LA.MulVec(b, e1)), "B e1 = 0");
                Req(IsMult(LA.MulVec(c1, e2), e1, (GQ)(-3)), "(C+1) e2~ = -3 e1");
                Req(IsMult(LA.MulVec(m0, e2), e2, (GQ)(-105 * sigma) * w), "M0 e2~ = -105 e2~");
                Req(IsMult(LA.MulVec(m1, e2), e2, (GQ)(-120 * sigma) * w), "M1 e2~ = -120 e2~");
                Req(IsMult(LA.MulVec(b, e3), e2, (GQ)(-4)), "B e3~ = -4 e2~");
                Req(IsZeroV(LA.MulVec(c1, e3)), "(C+1) e3~ = 0");
                Req(IsMult(LA.MulVec(m0, e3), e3, (GQ)(105 * sigma) * w), "M0 e3~ = 105 e3~");
                Req(IsMult(LA.MulVec(m1, e3), e3, (GQ)(120 * sigma) * w), "M1 e3~ = 120 e3~");
                cols.Add(e1); cols.Add(e2); cols.Add(e3);
            }
        }
        if (cols.Count == 12)
        {
            var m = new GQ[12, 12];
            for (int j = 0; j < 12; j++) for (int i = 0; i < 12; i++) m[i, j] = cols[j][i];
            rep.Basis = m;
            rep.Rank12 = LA.Rank(m) == 12;
        }
        rep.Ok &= rep.Rank12 && rep.KerPlus == 2 && rep.KerMinus == 2;
        return rep;
    }

    static R3[,] Mul3(R3[,] a, R3[,] b)
    {
        var m = new R3[3, 3];
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) { R3 s = GQ.Zero; for (int k = 0; k < 3; k++) s += a[i, k] * b[k, j]; m[i, j] = s; }
        return m;
    }
    static bool Same3(R3[,] a, R3[,] b) { for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) if (a[i, j] != b[i, j]) return false; return true; }
    static R3[,] M3(params R3[] e) => new[,] { { e[0], e[1], e[2] }, { e[3], e[4], e[5] }, { e[6], e[7], e[8] } };
    static R3 Rq(long a) => (GQ)a;

    /// <summary>the cyclic (rational) form of a block against the displayed forms with sqrt 3: T P = P X for each generator</summary>
    static bool DisplayForms(int cs, int sigma, out string text) => DisplayForms(cs, sigma, out text, out _);

    static bool DisplayForms(int cs, int sigma, out string text, out R3[][,] forms)
    {
        R3 z = Rq(0), s = R3.Sqrt3, i = GQ.I;
        GQ w = cs == 1 ? GQ.I : GQ.One;
        R3 sw = (GQ)sigma * w;
        var tC = M3(z, Rq(-3), z, Rq(1), z, z, z, z, z);
        var tB = M3(z, z, z, z, z, Rq(-4), z, Rq(1), z);
        var tM0 = M3(sw * Rq(99), z, z, z, sw * Rq(-105), z, z, z, sw * Rq(105));
        var tM1 = M3(sw * Rq(132), z, z, z, sw * Rq(-120), z, z, z, sw * Rq(120));
        R3 third = new R3(GQ.Zero, new GQ(F(1, 3), Q.Zero)), sixth = new R3(GQ.Zero, new GQ(F(1, 6), Q.Zero));   // sqrt3/3, sqrt3/6
        R3[,] p, xC, xB, xM0, xM1;
        if (cs == -1)
        {
            // e1 = e1~, e2 = -e2~/sqrt3, e3 = -e3~/(2 sqrt3)
            p = M3(Rq(1), z, z, z, Rq(-1) * third, z, z, z, Rq(-1) * sixth);
            xC = M3(z, s, z, Rq(-1) * s, z, z, z, z, z);
            xB = M3(z, z, z, z, z, Rq(-2), z, Rq(2), z);
            R3 sg = Rq(sigma);
            xM0 = M3(sg * Rq(99), z, z, z, sg * Rq(-105), z, z, z, sg * Rq(105));
            xM1 = M3(sg * Rq(132), z, z, z, sg * Rq(-120), z, z, z, sg * Rq(120));
            text = "N1 = (C+1) + eps (M0 - u M1) - sqrt(u) B = [[a1, r3, 0], [-r3, -a9, 2 sqrt u], [0, -2 sqrt u, a9]], a1 = sigma eps (99 - 132 u), a9 = sigma eps (105 - 120 u), r3 = sqrt 3";
        }
        else
        {
            // order (e1, e_b = e3~/(2 sqrt3), e_c = -i e2~/sqrt3):  generator = i H, H real symmetric
            p = M3(Rq(1), z, z, z, z, Rq(-1) * i * third, z, sixth, z);
            xC = M3(z, z, i * s, z, z, z, i * s, z, z);
            xB = M3(z, z, z, z, z, Rq(-2) * i, z, Rq(-2) * i, z);
            R3 sg = Rq(sigma) * i;
            xM0 = M3(sg * Rq(99), z, z, z, sg * Rq(105), z, z, z, sg * Rq(-105));
            xM1 = M3(sg * Rq(132), z, z, z, sg * Rq(120), z, z, z, sg * Rq(-120));
            text = "generator = i H, H = [[a1, 0, r3], [0, a9, 2 sqrt u], [r3, 2 sqrt u, -a9]] real symmetric, a1 = sigma eps (99 - 132 u), a9 = sigma eps (105 - 120 u)";
        }
        forms = new[] { xC, xB, xM0, xM1 };
        return Same3(Mul3(tC, p), Mul3(p, xC)) && Same3(Mul3(tB, p), Mul3(p, xB)) && Same3(Mul3(tM0, p), Mul3(p, xM0)) && Same3(Mul3(tM1, p), Mul3(p, xM1));
    }

    static PolyQ? RealPoly(GQ[] c)
    {
        if (c.Any(x => !x.IsReal)) return null;
        return new PolyQ(c.Select(x => x.Re).ToArray());
    }

    static string Dec(Q q, int digits) => q.ToDecimal(digits);

    public static int Main()
    {
        Directory.SetCurrentDirectory(AppContext.BaseDirectory);
        string studyDir = FindStudyDir();
        Console.WriteLine("phase683-curved-base-fermion-slice-audit; units L = n_E = 1, fibre parameter 1/2, eps := n_E/(kappa sqrt L), u := K L / s");

        // =============================================================== A. geometry on the slice (exact rationals)
        var sigs = new (int[] eta, int sL, string name, (int, int) pq)[]
        {
            (new[] { 1, -1, -1, -1 }, 1, "(7,7)", (7, 7)), (new[] { -1, 1, 1, 1 }, 1, "(9,5)", (9, 5)),
            (new[] { 1, 1, 1, 1 }, 1, "(13,1)", (13, 1)), (new[] { 1, -1, -1, -1 }, -1, "(5,9)", (5, 9)),
        };
        Q lamHalf = F(1, 2);
        var geos = sigs.Select(s => new Geo(s.eta, s.sL, lamHalf)).ToArray();
        {
            bool signsOk = true, lcOk = true, horizOk = true; var txt = new List<string>();
            for (int n = 0; n < geos.Length; n++)
            {
                var fs = geos[n].FrameSigns();
                var pq = (fs.Count(x => x > 0), fs.Count(x => x < 0));
                signsOk &= pq == sigs[n].pq;
                lcOk &= geos[n].MetricCompatible() && geos[n].TorsionFree();
                for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) for (int c = 0; c < 14; c++) horizOk &= geos[n].C[i, j, c].IsZero;
                txt.Add($"{sigs[n].name}: frame signature ({pq.Item1},{pq.Item2})");
            }
            Check("A1-frame-signatures", signsOk, "[exact] " + string.Join("; ", txt) + " for base signs (+,-,-,-), (-,+,+,+), (+,+,+,+) with L > 0 and (+,-,-,-) with L < 0");
            Check("A2-levi-civita-on-slice-equals-flat-base-map", lcOk && horizOk,
                "[exact + argument in STUDY.md 3.1] at a slice point the bracket of two horizontal frame legs has no frame component (it is a rotation preserving the fibre point), so the Koszul formula returns the flat-base map; metric compatibility and vanishing torsion hold identically in all four signature classes");
        }
        var ksList = new[] { Q.Zero, Q.One, F(-4, 5), F(37, 100) };
        var ricRows = new (bool ok, bool b0, bool bK, string text)[geos.Length];
        Parallel.For(0, geos.Length, Po, n =>
        {
            bool ok = true, b0 = false, bK = true; var parts = new List<string>();
            foreach (var ks in ksList)
            {
                var r = RicciEig(geos[n], ks, out bool bi);
                Q sl = (Q)sigs[n].sL;
                ok &= r.diag && r.uniform && r.h == sl * F(1, 4) + (Q)3 * ks && r.nine == -sl * F(5, 4) && r.tr == sl * F(1, 4);
                if (ks.IsZero) b0 = bi; else bK &= !bi;
                parts.Add($"K/s={ks}: ({r.h}, {r.nine}, {r.tr})");
            }
            ricRows[n] = (ok, b0, bK, $"{sigs[n].name}: " + string.Join(", ", parts));
        });
        {
            // other fibre parameters, (7,7)
            bool lamOk = true; var lt = new List<string>();
            foreach (var lam in new[] { F(1, 3), Q.One })
            {
                var g = new Geo(sigs[0].eta, 1, lam);
                Q wv = Q.One / ((Q)4 * lam - Q.One);
                foreach (var ks in new[] { Q.Zero, Q.One })
                {
                    var r = RicciEig(g, ks, out _);
                    lamOk &= r.diag && r.uniform && r.h == wv / (Q)4 + (Q)3 * ks && r.nine == F(-5, 4) && r.tr == wv / (Q)4;
                }
                lt.Add($"fibre parameter {lam}: W/4 = {wv / (Q)4}");
            }
            Check("A3-ricci-on-slice-reproduced", ricRows.All(r => r.ok) && lamOk,
                "[exact] Ric/g on (4 horizontal, 9 traceless, trace) = (sgn(L)/4 + 3 K/s, -5 sgn(L)/4, sgn(L)/4), mixed entries zero, as phase678 item 2: " + string.Join(" | ", ricRows.Select(r => r.text)) + " | " + string.Join("; ", lt) + " (reproduced too)");
            Check("A4-frozen-bracket-formula-is-not-the-riemann-tensor", ricRows.All(r => r.b0 && r.bK),
                "[exact] the operators [Lam_a, Lam_b] - Lam_[a,b] - (isotropy bracket) satisfy the first Bianchi identity at K = 0 and VIOLATE it at every K != 0 tested, in all four classes: off the slice the brackets are not constant, so only the Ricci contraction (A3) and the connection map (A2) are used below, never this object as a curvature tensor");
        }
        var geoR = new Geo(new[] { 1, 1, 1, 1 }, 1, lamHalf, orthonormalRoundFrame: true);
        {
            var fs = geoR.FrameSigns();
            var r0 = RicciEig(geoR, Q.Zero, out _); var r1 = RicciEig(geoR, Q.One, out _);
            Q div = geoR.DivTraceLeg();
            bool ok = fs.Take(13).All(x => x == 1) && fs[13] == -1 && geoR.G.All(g => g.Abs() == Q.One) && geoR.MetricCompatible() && geoR.TorsionFree()
                      && r0.diag && r1.diag && r0.h == F(1, 4) && r1.h == F(13, 4) && r0.nine == F(-5, 4) && r1.nine == F(-5, 4) && r0.tr == F(1, 4) && r1.tr == F(1, 4)
                      && div == -Q.One && geoR.X[9][0, 0] == F(1, 4);
            Check("A5-round-base-orthonormal-rational-frame", ok,
                $"[exact] round base: a rational orthonormal frame exists (signs 13 x +, trace leg -); same Ricci eigenvalues; trace leg = (1/4) identity, divergence of the trace leg = {div}, so with e_I = -(1/2) d/dtau the scalar operator along the scale direction is -(1/4)(d_tau^2 + 2 d_tau), the form proved in phase678 item 5 (this fixes the orientation of tau = log s)");
        }

        // =============================================================== B. link legs, zeros, sign table, projected member
        var legs = LegValues(geos[0]);
        {
            PolyQ eH = new(F(99, 2), -66), eT = new(F(99, 2), -60), e9 = new(F(105, 2), -60);
            bool ok = legs.muH.Same(eH) && legs.muTr.Same(eT) && legs.mu9.Same(e9);
            Q zH = -legs.muH[0] / legs.muH[1], zT = -legs.muTr[0] / legs.muTr[1], z9 = -legs.mu9[0] / legs.mu9[1];
            ok &= zH == F(3, 4) && zT == F(33, 40) && z9 == F(7, 8);
            bool same = true;
            for (int n = 1; n < 3; n++) { var l2 = LegValues(geos[n]); same &= l2.muH.Same(eH) && l2.muTr.Same(eT) && l2.mu9.Same(e9); }
            Check("B1-link-leg-values-and-zeros", ok && same,
                $"[exact; mu_j = sum t - 2 t_j inherited from phase673 E1, t = Einstein eigenvalue] mu_H = {legs.muH}, mu_tr = {legs.muTr}, mu_9 = {legs.mu9} in units n_E/(kappa L), x = u = K L/s; zeros u = {zH}, {zT}, {z9}; identical in (7,7), (9,5), (13,1) as functions of u");
            Q fH = legs.muH[0], f9 = legs.mu9[0];
            Check("B2-flat-limit-of-the-link", fH == F(99, 2) && legs.muTr[0] == F(99, 2) && f9 == F(105, 2) && fH / f9 == F(33, 35),
                $"[exact] u -> 0 (curvature radius -> infinity at fixed fibre point): mu -> ({fH}, {legs.muTr[0]}, {f9}), ratio 33:35, never zero: the link tends to its flat-base value, not to zero");
            // other fibre parameters against the exploration's general formula
            bool genOk = true;
            foreach (var lam in new[] { F(1, 3), Q.One })
            {
                var l2 = LegValues(new Geo(sigs[0].eta, 1, lam));
                Q den = (Q)4 * lam - Q.One;
                PolyQ gH = new(-(Q)3 * ((Q)(-75) * lam + (Q)21) / den, -(Q)3 * ((Q)88 * lam - (Q)22) / den);
                PolyQ gT = new(-(Q)3 * ((Q)(-75) * lam + (Q)21) / den, -(Q)3 * ((Q)80 * lam - (Q)20) / den);
                PolyQ g9 = new(-(Q)5 * ((Q)(-47) * lam + (Q)13) / den, -(Q)5 * ((Q)48 * lam - (Q)12) / den);
                genOk &= l2.muH.Same(gH) && l2.muTr.Same(gT) && l2.mu9.Same(g9);
            }
            Check("B3-link-leg-values-other-fibre-parameters", genOk, "[exact, sampled at fibre parameter 1/3 and 1] mu_H = -3(88 lam u - 75 lam - 22 u + 21)/(4 lam - 1), mu_tr = -3(80 lam u - 75 lam - 20 u + 21)/(4 lam - 1), mu_9 = -5(48 lam u - 47 lam - 12 u + 13)/(4 lam - 1)");
        }
        {
            // sign table: zeros lie at u > 0, i.e. K L > 0.  K is defined against the base metric as signed; the quadric
            // eta(x,x) + w^2/K = 1/K has constant curvature K and ambient form eta (+) sign(K) (standard; chart 2 of phase678).
            var rows = new List<string>(); bool ok = true;
            var expect = new Dictionary<string, string> { ["(7,7)"] = "so(2,3)", ["(9,5)"] = "so(1,4)", ["(13,1)"] = "so(5)", ["(5,9)"] = "so(1,4)" };
            for (int n = 0; n < sigs.Length; n++)
            {
                foreach (int sK in new[] { 1, -1 })
                {
                    int p = sigs[n].eta.Count(x => x > 0) + (sK > 0 ? 1 : 0), q = 5 - p;
                    string alg = (p == 5 || q == 5) ? "so(5)" : $"so({Math.Min(p, q)},{Math.Max(p, q)})";
                    bool zeros = sK * sigs[n].sL > 0;
                    rows.Add($"{sigs[n].name} K{(sK > 0 ? ">" : "<")}0: {alg}-type base, zeros {(zeros ? "exist" : "absent")}");
                    if (zeros) ok &= alg == expect[sigs[n].name];
                }
            }
            Check("B4-sign-table", ok,
                "[exact bookkeeping; hyperquadric fact inherited] zeros of mu exist iff K L > 0 (all three zeros are at positive u): " + string.Join("; ", rows) +
                ". In (7,7) only the so(2,3)-type base, in (9,5) only the so(1,4)-type base (the constant positive curvature Lorentzian base with spatial spheres), in (13,1) the sphere");
        }
        {
            // chirally projected member: W(P) = sum_j (sum_(a != j) tau_a^2) eta_j P_j^2 with tau = 4 G (phase673 D5, inherited)
            PolyQ tH = (Q)4 * legs.gH, tT = (Q)4 * legs.gTr, t9 = (Q)4 * legs.g9;
            PolyQ wH = (Q)3 * (tH * tH) + tT * tT + (Q)9 * (t9 * t9), wT = (Q)4 * (tH * tH) + (Q)9 * (t9 * t9), w9 = (Q)4 * (tH * tH) + tT * tT + (Q)8 * (t9 * t9);
            Q Disc(PolyQ w) => w[1] * w[1] - (Q)4 * w[2] * w[0];
            Q MinVal(PolyQ w) => w.At(-w[1] / ((Q)2 * w[2]));
            bool ok = wH.Same(new PolyQ(3789, -9000, 6192)) && wT.Same(new PolyQ(3789, -8496, 5760)) && w9.Same(new PolyQ(4005, -8784, 5760))
                      && Disc(wH).Sign < 0 && Disc(wT).Sign < 0 && Disc(w9).Sign < 0;
            Check("B5-projected-member-quadratics-never-vanish", ok,
                $"[exact; form of the moved factor inherited from phase673 D5] w_H = {wH} (discriminant {Disc(wH)}, minimum {MinVal(wH)}), w_tr = {wT} (discriminant {Disc(wT)}, minimum {MinVal(wT)}), w_9 = {w9} (discriminant {Disc(w9)}, minimum {MinVal(w9)}): positive for every real u");
        }

        // =============================================================== C. operator, harmonic reduction (round base)
        if (!Fp.ModulusIsPrime()) throw new InvalidOperationException("modulus not a prime congruent to 1 mod 4");
        ulong iota = Fp.SqrtMinusOne();
        var pi = new PiSide();
        Check("C1-harmonic-setup-conventions", pi.Ok,
            "[exact] spinor 4 of so(5) is a representation with the structure constants of the vector 5; [ehat_i, ehat_j] acts on the tangent legs with the curvature +1 convention; restricted to H = so(4) it is the sum of two doublets; " +
            (pi.Notes.Count == 0 ? "no failure" : string.Join("; ", pi.Notes)));
        var secs = new Sector[2];
        var sv = new[] { 1, -1 };
        long[] t0 = Ferm.TVec(21, 21, 15), t1 = Ferm.TVec(12, 24, 24), t1m = Ferm.TVec(12, 12, 24);
        Parallel.For(0, 2, Po2, n =>
        {
            var s = new Sector(sv[n], geoR, pi);
            for (int a = 0; a < 4; a++) s.Ops[$"S{a}"] = s.F.Symbol(a);
            s.Ops["S13"] = s.F.Symbol(13);
            s.Ops["C"] = s.F.Connection(Enumerable.Range(0, 14));
            s.Ops["Ctan"] = s.F.Connection(new[] { 0, 1, 2, 3, 13 });
            foreach (int ec in new[] { 1, -1 })
            {
                s.Ops[$"M0{(ec > 0 ? "+" : "-")}"] = s.F.Link(t0, ec, 0, 4);
                s.Ops[$"M1{(ec > 0 ? "+" : "-")}"] = s.F.Link(t1, ec, 0, 4);
            }
            s.Ops["M0c"] = s.F.Link(t0, 1, 1, 4);
            s.Ops["M1c"] = s.F.Link(t1, 1, 1, 4);
            if (sv[n] == 1) s.Ops["M1merged"] = s.F.Link(t1m, 1, 0, 4);
            secs[n] = s;
        });
        Console.WriteLine($"operators built ({Clock.Elapsed.TotalSeconds:F1}s); non-zeros of 32 C: {secs[0].Ops["C"].Col.Length}");
        {
            bool cl = secs.All(s => s.F.CliffordOk());
            bool cov = true;
            foreach (var s in secs)
            {
                for (int a = 0; a < 14; a += 5) cov &= s.F.SpinCovariant(Ferm.ToGQ(geoR.Lam[a]));
                var z4 = new Q[4, 4];
                for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) z4[a, b] = Q.Zero;
                z4[0, 2] = -Q.One; z4[2, 0] = Q.One;
                cov &= s.F.SpinCovariant(Ferm.ToGQ(geoR.KAction(z4)));
            }
            Check("C2-clifford-and-spin-covariance", cl && cov,
                "[exact] gamma_a gamma_b + gamma_b gamma_a = 2 cs eta_ab for cs = +1 (recorded sign of phases 673/674) and cs = -1; normalised volume element squares to 1; [S(z), gamma_e] = z^c_e gamma_c for the connection maps of legs 0, 5, 10 and one isotropy generator");
        }

        // --- frozen shells with three-valued legs (cs = +1, momentum along horizontal leg 0), exact block determinants
        var shellText = new List<string>(); bool shellOk = true; int mergedH = -1; bool mergedDiffers = false;
        {
            var sp = secs[0];
            // expected multiplicities per block and per sign of the root: (mu_H, mu_tr, mu_9); -1 = recorded, not asserted
            // (first run: the trace value turned out to be a simple root at u = 7/8, where mu_9 = 0; see STUDY.md section 8)
            var samples = new (long a, long b, int eH, int eT, int e9)[] { (0, 1, 3, 3, 8), (3, 10, 2, 0, 8), (1, 2, 2, 0, 8), (3, 4, 6, 0, 8), (33, 40, 2, -1, 8), (7, 8, 2, 1, 16), (1, 1, 2, 0, 8), (2, 1, 2, 0, 8) };
            foreach (var (a, b, eH, eT, e9) in samples)
            {
                long rH = 198 * b - 264 * a, rT = 198 * b - 240 * a, r9 = 210 * b - 240 * a;
                var roots = new[] { ("+H", rH), ("-H", -rH), ("+tr", rT), ("-tr", -rT), ("+9", r9), ("-9", -r9) };
                var r = Shell.Analyse(sp.Ops["S0"], sp.Ops["M0+"], sp.Ops["M1+"], a, b, roots, Po);
                bool ok = r.Split && r.AllBlocksSize30 && r.Blocks == 64 && r.MinDegree == 30 && r.MaxDegree == 30;
                if (ok)
                {
                    foreach (var (nm, e) in new[] { ("+H", eH), ("-H", eH), ("+tr", eT), ("-tr", eT), ("+9", e9), ("-9", e9) })
                        ok &= e < 0 || (r.Mult[nm].min == e && r.Mult[nm].max == e);
                    int totH = rH == 0 ? r.Mult["+H"].total : r.Mult["+H"].total + r.Mult["-H"].total;
                    int tot9 = r9 == 0 ? r.Mult["+9"].total : r.Mult["+9"].total + r.Mult["-9"].total;
                    shellText.Add($"u={F(a, b)}: per block and sign of root mult(mu_H)={r.Mult["+H"].min}..{r.Mult["+H"].max}, mult(mu_tr)={r.Mult["+tr"].min}..{r.Mult["+tr"].max}, mult(mu_9)={r.Mult["+9"].min}..{r.Mult["+9"].max}; totals at P.P = mu_H^2: {totH}, at mu_9^2: {tot9}; even in p: {r.EvenInP}");
                }
                else shellText.Add($"u={F(a, b)}: split={r.Split} blocks={r.Blocks} degree {r.MinDegree}..{r.MaxDegree}");
                shellOk &= ok;
            }
            Check("C3-frozen-shells-at-three-valued-legs", shellOk,
                "[exact at eight rational u; 64 blocks of 30, block determinants as polynomials of degree 30 in p; round-base signature, cs = +1; units n_E/(4 kappa)] roots of det(p S_0 + M) at p = +-(198 - 264u) (multiplicity 2 per block and sign, 256 in all as a value of P.P) and +-(210 - 240u) (8 per block and sign, 1024 in all); the trace value 198 - 240u is not a root at the generic samples u = 3/10, 1/2, 3/4, 1, 2; it IS a simple root per block at u = 7/8, where mu_9 = 0 (found in the first run, not in the exploration's printed list); at u = 3/4 the root 0 has multiplicity 6 per block (384), at u = 7/8 multiplicity 16 (1024). " + string.Join(" | ", shellText));
            // merged control at u = 1/2
            {
                long a = 1, b = 2;
                var roots = new[] { ("+H", 198 * b - 264 * a), ("+9", 210 * b - 240 * a), ("+H5", 198 * b - 252 * a), ("+9m", 210 * b - 228 * a) };
                var r = Shell.Analyse(sp.Ops["S0"], sp.Ops["M0+"], sp.Ops["M1merged"], a, b, roots, Po);
                if (r.Split && r.AllBlocksSize30)
                {
                    mergedH = r.Mult["+H5"].min;
                    mergedDiffers = r.Mult["+H"].max == 0 && r.Mult["+9"].max == 0 && r.Mult["+H5"].min == 3 && r.Mult["+9m"].min >= 7;
                    shellText.Add($"merged control u=1/2: mult at three-valued roots {r.Mult["+H"].max}, {r.Mult["+9"].max}; at 198-252u: {r.Mult["+H5"].min}..{r.Mult["+H5"].max}; at 210-228u: {r.Mult["+9m"].min}..{r.Mult["+9m"].max}");
                }
            }
        }

        // --- highest-weight vectors, intertwiners, reduced matrices
        var dec16 = pi.Decompose16();
        var types4 = new[] { ("L", 1, 0), ("R", 0, 1) };
        var types16 = new[] { ("L", 1, 0), ("R", 0, 1), ("T21", 2, 1), ("T12", 1, 2) };
        Parallel.Invoke(Po2, () => secs[0].FindHw(types16, iota, Po2), () => secs[1].FindHw(types4, iota, Po2));
        foreach (var s in secs) foreach (var l in s.Log) Console.WriteLine("  " + l);
        Console.WriteLine($"highest-weight vectors found and verified ({Clock.Elapsed.TotalSeconds:F1}s)");
        {
            bool ok = true; var txt = new List<string>();
            foreach (var s in secs)
                foreach (var nm in new[] { "L", "R" })
                {
                    var h = s.Hw[nm];
                    ok &= h.Verified && h.ModDim == 6 && h.Vec.Count == 6;
                    txt.Add($"cs={s.Cs} {nm}: nullity mod p {h.ModDim}, exact verified vectors {h.Vec.Count}, largest entry {h.MaxAbsEntry}");
                }
            Check("C4-lowest-harmonic-dimension-12", ok,
                "[exact, two-sided] dim Hom_H(4, V) = 6 + 6 = 12 for both Clifford signs: the joint nullity of the four highest-weight conditions modulo the prime bounds the dimension from above, six independent vectors verified in exact integer arithmetic bound it from below. " + string.Join("; ", txt));
            var hp = secs[0];
            bool ok16 = dec16.ok && dec16.types.Count == 4 && dec16.types.Contains((2, 1)) && dec16.types.Contains((1, 2)) && dec16.types.Contains((1, 0)) && dec16.types.Contains((0, 1))
                        && hp.Hw["T21"].Verified && hp.Hw["T12"].Verified && hp.Hw["T21"].ModDim == 18 && hp.Hw["T12"].ModDim == 18 && hp.Hw["T21"].Vec.Count == 18 && hp.Hw["T12"].Vec.Count == 18;
            Check("C5-next-harmonic-dimension-48", ok16,
                $"[exact, two-sided; cs = +1] the 16 = kernel of the gamma-trace in 4 (x) 5 restricts to H as {dec16.text} (from the weights; the gamma-trace is equivariant and onto); highest-weight spaces of the two new types have dimension {hp.Hw["T21"].Vec.Count} and {hp.Hw["T12"].Vec.Count} (nullity mod p {hp.Hw["T21"].ModDim}, {hp.Hw["T12"].ModDim}); dim Hom_H(16, V) = 12 + 18 + 18 = 48");
        }
        var red = new Dictionary<string, GQ[,]>[2];
        var closedAll = new bool[2]; var sInv = new bool[2]; var ctanSame = new bool[2];
        Parallel.For(0, 2, Po2, n =>
        {
            var s = secs[n];
            s.BuildIntertwiners("L", "R");
            var d = new Dictionary<string, GQ[,]>(); bool closed = true;
            var raw = new Dictionary<string, GQ[,]>();
            foreach (var nm in new[] { "S13", "C", "Ctan", "M0+", "M1+", "M0-", "M1-", "M0c", "M1c" })
            {
                var (m, cl) = s.Reduce4(s.ActV(s.Ops[nm]), s.Ops[nm].Scale);
                raw[nm] = m; closed &= cl;
            }
            var (mb, clb) = s.Reduce4(s.ActB(new[] { s.Ops["S0"], s.Ops["S1"], s.Ops["S2"], s.Ops["S3"] }), 2);
            raw["B"] = mb; closed &= clb;
            sInv[n] = LA.Rank(raw["S13"]) == 12;
            ctanSame[n] = LA.Same(raw["C"], raw["Ctan"]);
            if (sInv[n])
                foreach (var kv in raw) if (kv.Key != "S13") d[kv.Key] = LA.Scale(LA.Solve(raw["S13"], kv.Value), (GQ)2);
            if (d.ContainsKey("C")) d["C1"] = LA.Add(d["C"], LA.Id(12));
            red[n] = d; closedAll[n] = closed;
        });
        Check("C6-intertwiners-and-closure", secs.All(s => s.IntertwinersVerified) && closedAll.All(x => x) && sInv.All(x => x) && ctanSame.All(x => x),
            "[exact] twelve maps A_k: 4 -> V with rho(h) A = A pi(h) for the six generators of H (both Clifford signs); the symbol S_I of the trace leg, the connection term C (all 14 legs), the plain link at u-independent and u-linear order (both invariant bilinear forms), the projected link and the base term B = sum_i S_i A ehat_i all map the span of the A_k into itself, with exact 12 x 12 matrices; S_I is invertible there; the connection terms of the nine traceless legs act as zero on this space (C restricted to the five slice legs gives the same matrix). Reduced system: A' = 2 S_I^-1 [C + eps (M0 - u M1) - sqrt(u) B] A, Phi = e^tau A");

        // --- blocks
        var blockTxt = new List<string>();
        {
            bool okM = true, okP = true, formsM = true, formsP = true;
            foreach (int n in new[] { 0, 1 })
                foreach (string ec in new[] { "+", "-" })
                {
                    var d = red[n];
                    if (!d.ContainsKey("C1")) { okM = okP = false; continue; }
                    var rep = Blocks(d["C1"], d["M0" + ec], d["M1" + ec], d["B"], secs[n].Cs);
                    if (secs[n].Cs == 1) okP &= rep.Ok; else okM &= rep.Ok;
                    blockTxt.Add($"cs={secs[n].Cs}, bilinear form {ec}: eigenspaces of 2 S^-1 M0 at +-99{(secs[n].Cs == 1 ? " i" : "")}: {rep.KerPlus} + {rep.KerMinus}, rank of the twelve block vectors 12: {rep.Rank12}" + (rep.Fail.Count > 0 ? "; FAILED: " + string.Join(", ", rep.Fail.Take(4)) : ""));
                }
            string tM = "", tP = "";
            foreach (int sg in new[] { 1, -1 }) { formsM &= DisplayForms(-1, sg, out tM); formsP &= DisplayForms(1, sg, out tP); }
            Check("C7-four-3x3-blocks-other-clifford-sign", okM && formsM,
                "[exact, derived] cs = -1: the 12-dimensional system is the direct sum of four invariant 3-dimensional subspaces, two of type sigma = +1 and two of type sigma = -1 (sigma -> -sigma is eps -> -eps). In the cyclic basis (e1, (C+1) e1, B (C+1) e1) every entry is rational: (C+1) = [[0,-3,0],[1,0,0],[0,0,0]], B = [[0,0,0],[0,0,-4],[0,1,0]], M0 = sigma diag(99,-105,105), M1 = sigma diag(132,-120,120); rescaling by diag(1, -1/sqrt3, -1/(2 sqrt3)) gives the real form " + tM + ". " + string.Join(" | ", blockTxt.Where(x => x.StartsWith("cs=-1"))));
            Check("C8-four-3x3-blocks-recorded-clifford-sign", okP && formsP,
                "[exact, derived] cs = +1: same splitting with M0 = i sigma diag(99,-105,105), M1 = i sigma diag(132,-120,120) in the cyclic basis; after rescaling: " + tP + ". " + string.Join(" | ", blockTxt.Where(x => x.StartsWith("cs=1"))));
            // invariant definite form for cs = +1
            GQ[,] gt = LA.Zero(3, 3); gt[0, 0] = (GQ)1; gt[1, 1] = (GQ)3; gt[2, 2] = (GQ)12;
            bool AntiH(GQ[,] t) => LA.IsZeroM(LA.Add(LA.Mul(gt, t), LA.Mul(LA.ConjT(t), gt)));
            GQ[,] D3(GQ a, GQ b, GQ c) { var m = LA.Zero(3, 3); m[0, 0] = a; m[1, 1] = b; m[2, 2] = c; return m; }
            var tC = LA.Zero(3, 3); tC[0, 1] = (GQ)(-3); tC[1, 0] = GQ.One;
            var tB = LA.Zero(3, 3); tB[1, 2] = (GQ)(-4); tB[2, 1] = GQ.One;
            bool uniP = AntiH(tC) && AntiH(tB), uniM = AntiH(tC) && AntiH(tB);
            foreach (int sg in new[] { 1, -1 })
            {
                uniP &= AntiH(D3(GQ.I * (GQ)(99 * sg), GQ.I * (GQ)(-105 * sg), GQ.I * (GQ)(105 * sg))) && AntiH(D3(GQ.I * (GQ)(132 * sg), GQ.I * (GQ)(-120 * sg), GQ.I * (GQ)(120 * sg)));
                uniM &= AntiH(D3((GQ)(99 * sg), (GQ)(-105 * sg), (GQ)(105 * sg)));
            }
            var cp12 = red[0].ContainsKey("C1") ? RealPoly(LA.CharPoly(red[0]["C1"])) : null;
            PolyQ x2p3 = new(3, 0, 1); PolyQ x4 = new(0, 0, 0, 0, 1);
            bool cpOk = cp12 != null && cp12.Same(x4 * x2p3 * x2p3 * x2p3 * x2p3);
            Check("C9-recorded-sign-lowest-harmonic-unitary-flow", okP && uniP && !uniM && cpOk,
                "[exact + two-line proof] cs = +1: the Hermitian form diag(1, 3, 12) on each cyclic block (positive definite on the 12-dimensional space) satisfies G X + X^dagger G = 0 for X = C+1, M0, M1, B; hence d/dtau (Phi^dagger G Phi) = 0 for all real eps and u >= 0, |A|^2 e^{2 tau} is bounded above and below, and NO solution is square-integrable at either end in the lowest harmonic. For cs = -1 the same form fails on M0 (real diagonal): no such statement. Characteristic polynomial of C+1 on the 12-dimensional space: x^4 (x^2+3)^4");
        }

        // --- next harmonic: the unitary structure fails
        {
            var sp = secs[0]; bool ok = true; var txt = new List<string>();
            PolyQ guess = new(-113, 0, 68, 0, 12);
            foreach (var nm in new[] { "T21", "T12" })
            {
                var hs = sp.Hw[nm];
                if (!hs.Verified || hs.Vec.Count == 0) { ok = false; continue; }
                var (ms, c1) = sp.ReduceHw(hs, sp.Ops["S13"]); var (mc, c2) = sp.ReduceHw(hs, sp.Ops["C"]);
                bool inv = LA.Rank(ms) == hs.Vec.Count;
                if (!c1 || !c2 || !inv) { ok = false; txt.Add($"{nm}: closure {c1}/{c2}, S invertible {inv}"); continue; }
                var m = LA.Add(LA.Scale(LA.Solve(ms, mc), (GQ)2), LA.Id(hs.Vec.Count));
                var cp = RealPoly(LA.CharPoly(m));
                if (cp == null) { ok = false; txt.Add($"{nm}: characteristic polynomial not real"); continue; }
                var g = PolyQ.Gcd(cp, cp.Derivative());
                var sf = PolyQ.DivRem(cp, g).quot;
                string bracket = "none";
                for (int k = 1; k < 64; k++)
                {
                    Q a = F(k, 16), b = F(k + 1, 16);
                    if (sf.At(a).Sign * sf.At(b).Sign < 0) { bracket = $"({a}, {b})"; break; }
                }
                bool div = PolyQ.DivRem(sf, guess).rem.IsZero;
                ok &= bracket != "none";
                txt.Add($"{nm}: square-free part of the characteristic polynomial of C+1 (degree {cp.Deg}): {sf}; sign change on {bracket}; divisible by 12 x^4 + 68 x^2 - 113: {div}");
            }
            Check("C10-recorded-sign-next-harmonic-not-unitary", ok,
                "[exact] cs = +1, next harmonic (the 16): on the highest-weight spaces of the two new H-types the operator C + 1 (the generator at eps = 0, u -> 0) has a REAL non-zero eigenvalue, so no definite invariant form exists and the argument of C9 fails there. " + string.Join(" | ", txt) +
                ". [not done] the base term and the block structure of the 48-dimensional system (the exploration's float statements: two blocks of 24, balanced end counts for cs = -1)");
        }

        // --- projected member in the reduced system
        {
            bool ok = true; var txt = new List<string>();
            PolyQ x2p3 = new(3, 0, 1); PolyQ target = new PolyQ(0, 0, 0, 0, 1) * x2p3 * x2p3 * x2p3 * x2p3;
            foreach (int n in new[] { 0, 1 })
            {
                var d = red[n];
                if (!d.ContainsKey("M0c")) { ok = false; continue; }
                bool nil = LA.IsZeroM(LA.Mul(d["M0c"], d["M0c"])) && LA.IsZeroM(LA.Mul(d["M1c"], d["M1c"])) && LA.IsZeroM(LA.Mul(d["M0c"], d["M1c"])) && LA.IsZeroM(LA.Mul(d["M1c"], d["M0c"]));
                bool indep = true;
                for (int k = -6; k <= 6; k++)
                {
                    var m = LA.Add(d["C1"], d["M0c"], (GQ)F(k, 7));
                    var cp = RealPoly(LA.CharPoly(m));
                    indep &= cp != null && cp.Same(target);
                }
                ok &= nil && indep;
                txt.Add($"cs={secs[n].Cs}: ranks {LA.Rank(d["M0c"])}, {LA.Rank(d["M1c"])}; squares and products zero: {nil}; characteristic polynomial of C+1+eps M0c equal to x^4 (x^2+3)^4 at 13 values of eps: {indep}");
            }
            Check("C11-projected-member-reduced-system", ok,
                "[exact; the coefficients of the characteristic polynomial have degree at most 12 in eps, 13 values fix them] chirally projected member (displacement (1 + Omega^) G_a gamma_a, form inherited from phase678 item 4): reduced link matrices are nilpotent of square zero with vanishing mutual products; exponents at the regular end 0 (x4), +-i sqrt 3 (x4 each) relative to the line Re = -1, independent of the constant, both Clifford signs. " + string.Join(" | ", txt));
        }

        // =============================================================== D. the other Clifford sign: ends and the discrete set
        Q epsC2 = F(3, 10404), epsS2 = F(1, 3465), range2 = F(64, 603 * 603);
        {
            PolyQ e = PolyQ.X;
            PolyQ tr2 = (Q)99 * e - (Q)105 * e, det2 = ((Q)99 * e) * ((Q)(-105) * e) - PolyQ.Const(-3);
            PolyQ disc = tr2 * tr2 - (Q)4 * det2;
            bool ok = tr2.Same(new PolyQ(0, -6)) && det2.Same(new PolyQ(3, 0, -10395)) && disc.Same(new PolyQ(-12, 0, 41616)) && (Q)41616 == (Q)4 * (Q)102 * (Q)102
                      && range2 < epsC2 && epsC2 < epsS2;
            Check("D1-regular-end-exponents-and-thresholds", ok,
                "[exact] cs = -1, block sigma = +1, tau -> +infinity (u -> 0): exponents of Phi are 105 eps and the roots of x^2 + 6 eps x + 3 - 10395 eps^2, i.e. -3 eps +- sqrt((102 eps)^2 - 3) (A ~ e^{-tau} Phi). eps_c = sqrt(3)/102 = 0.0169808903 (pair complex below, real above); (8/603)^2 = 64/363609 < 3/10404 = eps_c^2, so eps_c lies outside the certified range of the plain link (kappa >= 603/8, phase671). " +
                "DISAGREEMENT with the exploration: the number of decaying solutions changes where the PRODUCT 3 - 10395 eps^2 changes sign, at eps_* = 1/sqrt(3465) = 0.0169882962, not at eps_c; for eps_c < eps < eps_* both real exponents are still negative. eps_c^2 < eps_*^2 verified exactly");
        }
        {
            // end counts (number of solutions square-integrable at each end), from exact signs
            (int dm, int dp) Count(Q eps, bool negativeKL)
            {
                // leading rates at the irregular end, in units of |u|: sigma eps (-132, 120, -120) for K L > 0, (132, -120, 120) for K L < 0;
                // a solution decays towards tau -> -infinity iff its rate is positive
                int dm = 0;
                foreach (int r in new[] { -132, 120, -120 }) if (((Q)(negativeKL ? -r : r) * eps).Sign > 0) dm++;
                int dp = 0;
                if (((Q)105 * eps).Sign < 0) dp++;
                Q disc = (Q)10404 * eps * eps - (Q)3, prod = (Q)3 - (Q)10395 * eps * eps, sum = -(Q)6 * eps;
                if (disc.Sign < 0) { if (sum.Sign < 0) dp += 2; }
                else if (prod.Sign > 0) { if (sum.Sign < 0) dp += 2; }
                else if (prod.Sign < 0) dp += 1;
                return (dm, dp);
            }
            var rows = new List<string>(); bool ok = true;
            var expect = new Dictionary<string, ((int, int), (int, int))>
            {
                ["1/100"] = ((1, 2), (2, 1)), ["169/10000"] = ((1, 2), (2, 1)), ["3397/200000"] = ((1, 2), (2, 1)), ["1/50"] = ((1, 1), (2, 2)), ["3/10"] = ((1, 1), (2, 2)),
            };
            foreach (var eps in new[] { F(1, 100), F(169, 10000), F(16985, 1000000), F(1, 50), F(3, 10) })
            {
                var a = Count(eps, false); var b = Count(-eps, false);
                ok &= expect[eps.ToString()] == (a, b);
                rows.Add($"eps={eps}: sigma=+ ({a.dm},{a.dp}), sigma=- ({b.dm},{b.dp})");
            }
            var n1 = Count(F(1, 200), true); var n2 = Count(-F(1, 200), true);
            ok &= n1 == (2, 2) && n2 == (1, 1);
            Check("D2-end-counts", ok,
                "[exact signs of the leading rates; that the leading diagonal governs the irregular end is proved for the block sigma = +1, eps > 0 by the cone lemma (STUDY.md 4.3) and taken from standard asymptotic theory otherwise] (decaying at tau -> -infinity, decaying at tau -> +infinity) per block, K L > 0: " + string.Join("; ", rows) +
                $". For |eps| < eps_* the counts are (1,2) and (2,1): a both-ends solution needs one condition, hence a discrete set. For |eps| > eps_* the two blocks with counts (2,2) carry such a solution for every eps. K L < 0 (formal continuation u -> -|u|), eps = 1/200: ({n1.dm},{n1.dp}) and ({n2.dm},{n2.dp}): two blocks carry a both-ends solution although mu has no zero there");
        }
        {
            // adjoint identity in the displayed real form
            // -N1(eps)^T = N1(-eps): (C+1) and B are antisymmetric, M0 and M1 diagonal; the mirror block has M0, M1 -> -M0, -M1
            bool ok = DisplayForms(-1, 1, out _, out var fp) & DisplayForms(-1, -1, out _, out var fm);
            R3 zero = (GQ)0L;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    ok &= fp[0][i, j] + fp[0][j, i] == zero && fp[1][i, j] + fp[1][j, i] == zero;      // antisymmetric
                    if (i != j) ok &= fp[2][i, j] == zero && fp[3][i, j] == zero;                      // diagonal
                    ok &= fm[0][i, j] == fp[0][i, j] && fm[1][i, j] == fp[1][i, j];                    // same in both types
                    ok &= fm[2][i, j] + fp[2][i, j] == zero && fm[3][i, j] + fp[3][i, j] == zero;      // link odd under sigma
                }
            Check("D3-adjoint-of-a-block-is-the-mirror-block", ok,
                "[exact] in the real form (C+1) and B are antisymmetric and the link is diagonal, so -N1(eps)^T = N1(-eps): the adjoint system of a block of type sigma is the block of type -sigma. Consequently at a zero of the matching function ALL FOUR blocks carry one solution square-integrable at both ends (the adjoint solution with exponent 210 eps is that solution in the mirror block). The exploration's 12-dimensional float cross-check showed two small singular values, its script a5 states the mirror property; four is the exact count");
        }
        var epsTxt = new List<string>(); var epsJson = new List<Dictionary<string, object>>();
        {
            // scan of the certified sign of the matching function on a grid of 1/eps
            int x0 = 5887, nGrid = 343;     // 1/eps = 58.87, 59.87, ..., 400.87 ; sqrt(3465) = 58.864...
            var sign = new int[nGrid];
            Parallel.For(0, nGrid, Po, k => { sign[k] = Ode.Certify(new Q(100, x0 + 100 * k), 1.0).Sign; });
            var cells = new List<int>();
            for (int k = 0; k + 1 < nGrid; k++) if (sign[k] * sign[k + 1] < 0) cells.Add(k);
            bool allCert = sign.All(s => s != 0);
            Check("D4-scan-of-the-matching-function", allCert && cells.Count == 6,
                $"[certified signs at {nGrid} grid points; nothing certified between grid points] sign of Delta(eps) for 1/eps = 58.87 + k, k = 0..{nGrid - 1} (from just below eps_* down to eps = 1/400.87): all signs certified: {allCert}; sign changes in {cells.Count} cells, at 1/eps in " + string.Join(", ", cells.Select(k => $"[{(x0 + 100 * k) / 100.0:F2}, {(x0 + 100 * (k + 1)) / 100.0:F2}]")));
            double[] expl = { 0.014839828066, 0.007970759906, 0.005454883935, 0.004126059011, 0.003312888920, 0.002766035724 };
            double[] explW = { 0.0512, 0.0284, 0.0199, 0.0163, 0.0138, 0.0120 };
            int nr = Math.Min(cells.Count, 6);
            var rootRes = new (Q r, Q half, bool certA, bool certB, Ode.Cert a1, Ode.Cert a2, Ode.Cert b1, Ode.Cert b2, int it)[nr];
            Parallel.For(0, nr, Po, j =>
            {
                Q lo = new(100, x0 + 100 * (cells[j] + 1)), hi = new(100, x0 + 100 * cells[j]);
                int z1 = Ode.Z1For(lo, 1.5); int p = Ode.PFor(1.5) + 200;
                Q best = Ode.Refine(lo, hi, z1, p, out int it);
                BigInteger ten34 = BigInteger.Pow(10, 34);
                Q r = new((best.Num * ten34 * 2 + best.Den) / (best.Den * 2), ten34);
                foreach (int wexp in new[] { 34, 32, 30, 28, 24, 20, 16 })
                {
                    Q half = new(BigInteger.One, BigInteger.Pow(10, wexp));
                    var a1 = Ode.Certify(r - half, 1.5); var a2 = Ode.Certify(r + half, 1.5);
                    bool cA = a1.Sign * a2.Sign < 0;
                    if (!cA && wexp != 16) continue;
                    var b1 = Ode.Certify(r - half, 2.5); var b2 = Ode.Certify(r + half, 2.5);
                    rootRes[j] = (r, half, cA, b1.Sign == a1.Sign && b2.Sign == a2.Sign && b1.Sign * b2.Sign < 0, a1, a2, b1, b2, it);
                    break;
                }
            });
            bool certAll = nr == 6, cert2All = nr == 6, explAll = nr == 6, width34 = nr == 6;
            var inv = new double[nr];
            for (int j = 0; j < nr; j++)
            {
                var rr = rootRes[j];
                certAll &= rr.certA; cert2All &= rr.certB;
                width34 &= rr.half == new Q(BigInteger.One, BigInteger.Pow(10, 34));
                double ev = rr.r.ToDouble();
                explAll &= Math.Abs(ev - expl[j]) < 1.0e-11;
                inv[j] = 1.0 / ev;
                epsTxt.Add($"eps_{j + 1} in [{Dec(rr.r - rr.half, 36)}, {Dec(rr.r + rr.half, 36)}] (1/eps = {inv[j]:F6}; signs {rr.a1.Sign}/{rr.a2.Sign}; z1 = {rr.a1.Z1} and {rr.b1.Z1}; kappa^2 = {rr.a1.KappaSq.ToDouble():F4} and {rr.b1.KappaSq.ToDouble():F4}; terms {rr.a1.Terms} and {rr.b1.Terms}; log10 of psi_2^2 / (kappa^2 (psi_1^2 + psi_3^2)) at the two ends {rr.a1.LogDominance:F1}/{rr.a2.LogDominance:F1}; log2 of |psi_2| over the width of its enclosure {rr.a1.Log2SignalOverWidth:F0}/{rr.a2.Log2SignalOverWidth:F0}; exploration {expl[j]:F12})");
                epsJson.Add(new Dictionary<string, object>
                {
                    ["k"] = j + 1, ["lower"] = Dec(rr.r - rr.half, 36), ["upper"] = Dec(rr.r + rr.half, 36), ["centre"] = Dec(rr.r, 34),
                    ["certifiedSignChange"] = rr.certA, ["secondRadiusAgrees"] = rr.certB, ["inverse"] = inv[j], ["explorationValue"] = expl[j],
                    ["evaluationPointsZ1"] = new[] { rr.a1.Z1, rr.b1.Z1 }, ["precisionBits"] = new[] { rr.a1.P, rr.b1.P }, ["seriesTerms"] = new[] { rr.a1.Terms, rr.b1.Terms },
                });
            }
            Check("D5-discrete-set-certified-enclosures", certAll && width34,
                "[certified sign change of the matching function at the two rational ends of each interval: entire Frobenius series of the adjoint solution summed in interval arithmetic with a rigorous tail, plus the cone lemma at the irregular end; existence of a zero inside follows by continuity; uniqueness inside an interval is NOT certified] values of eps = n_E/(kappa sqrt L) below eps_* at which each of the four blocks has a solution square-integrable at both ends: " + string.Join("; ", epsTxt));
            Q rangeEnd = F(8, 603);
            bool firstOutside = nr == 6 && rootRes[0].r - rootRes[0].half > rangeEnd, othersInside = nr == 6;
            for (int j = 1; j < nr; j++) othersInside &= rootRes[j].r + rootRes[j].half < rangeEnd;
            Check("D6-discrete-set-second-radius-and-exploration", cert2All && explAll && firstOutside && othersInside,
                "[exact comparison] eps_1 > 8/603 (outside the range in which the plain link is certified, phase671), eps_2 .. eps_6 < 8/603. " +
                "[certified at a second, larger matching radius with higher working precision: same signs at the same interval ends; float comparison] the six centres agree with the exploration's float values to better than 1e-11; differences of 1/eps_k: " + string.Join(", ", Enumerable.Range(1, Math.Max(0, nr - 1)).Select(j => (inv[j] - inv[j - 1]).ToString("F4"))) + " (the exploration's estimate of the limit spacing, 60, is a hand argument and is not tested here)");
            // float side note: weights
            var wtxt = new List<string>(); bool wOk = nr == 6;
            for (int j = 0; j < nr; j++)
            {
                var pr = Ode.Profile(rootRes[j].r.ToDouble());
                wOk &= pr.window < 0.10 && Math.Abs(pr.window - explW[j]) < 0.004;
                wtxt.Add($"k={j + 1}: weight in 0.5<u<1.2 = {pr.window:F4} (exploration {explW[j]:F4}), in the far tail u<e^-9 = {pr.tail:F3}, density peak at u = {pr.peakU:G4}");
            }
            Check("D7-solutions-not-concentrated-at-the-sign-change", wOk,
                "[FLOAT side note, fourth-order steps, one step size] fraction of the weight |A|^2 e^{2 tau} dtau of the both-ends solution lying in the window 0.5 < u < 1.2 around the zeros of mu (3/4, 33/40, 7/8): " + string.Join("; ", wtxt));
            Results["discreteSet"] = epsJson;
        }

        // =============================================================== E. off the slice
        {
            var r = OffSlice.Run();
            Check("E1-off-slice-expansions", r.All && r.SplitAtH == F(9, 2) && r.HessAtH == F(45, 8) && r.HessAtTr == F(297, 40) && r.HessAt9 == F(35, 4),
                "[exact second-order series; closed-form Ricci tensor off the slice inherited from phase678 item 3; diagonal traceless shape deviations h, S2 = tr h^2] R = -10 + 12u + u(3/2 - 4u) S2; mu_tr = 99/2 - 60u + 5u(4u - 3/2) S2; mu_diag = 105/2 - 60u + 5u(4u - 3/2) S2; mu_(ij) = mu_diag - 2u^2 (h_i - h_j)^2; mu_H,i = 99/2 - 66u + 6u h_i - 3u h_i^2 + 2u^2 (4 h_i^2 + S2) + 5u(4u - 3/2) S2. " +
                $"{r.FirstOrder} (first-order splitting of the four horizontal legs, {r.SplitAtH} at u = 3/4); {r.Hessian}; its values at u = 3/4, 33/40, 7/8: {r.HessAtH}, {r.HessAtTr}, {r.HessAt9} (positive)");
            var s77 = OffSlice.ShapeSignature(sigs[0].eta); var s95 = OffSlice.ShapeSignature(sigs[1].eta); var s131 = OffSlice.ShapeSignature(sigs[2].eta);
            // cross-check with the fibre metric of the frames
            bool frameAgree = true;
            for (int n = 0; n < 3; n++)
            {
                var fs = geos[n].FrameSigns().Skip(4).Take(9).ToArray();
                var ss = OffSlice.ShapeSignature(sigs[n].eta);
                frameAgree &= fs.Count(x => x > 0) == ss.pos && fs.Count(x => x < 0) == ss.neg;
            }
            Check("E2-transverse-quadratic-form-signature", s77 == (6, 3) && s95 == (6, 3) && s131 == (9, 0) && frameAgree,
                $"[exact] tr h^2 on the nine traceless shape directions has signature ({s77.pos},{s77.neg}) over a Lorentzian base in (7,7), ({s95.pos},{s95.neg}) in (9,5), ({s131.pos},{s131.neg}) over the sphere (equal to the sign pattern of the fibre metric there). With the positive coefficient 5u(4u - 3/2) the transverse quadratic form of the scalar-type legs is indefinite over a Lorentzian base. [proved only on the three diagonal directions; extension to all nine by invariance of the scalar curvature: argument in STUDY.md 5] [inferred] no normalisable transverse profile is expected there");
        }

        // =============================================================== F. negative controls
        {
            var gBad = new Geo(sigs[0].eta, 1, lamHalf) { CurvatureBracketSign = -1 };
            var lb = LegValues(gBad);
            PolyQ eH = new(F(99, 2), -66), eT = new(F(99, 2), -60), e9 = new(F(105, 2), -60);
            bool reproduced = lb.muH.Same(eH) && lb.muTr.Same(eT) && lb.mu9.Same(e9);
            Q zH = -lb.muH[0] / lb.muH[1];
            Check("F1-control-wrong-sign-of-base-curvature-term-fails", !reproduced && zH.Sign < 0,
                $"[exact] with the sign of the isotropy bracket of two horizontal legs reversed: mu_H = {lb.muH}, mu_tr = {lb.muTr}, mu_9 = {lb.mu9}; the table of B1 is NOT reproduced and the zeros move to negative u (first zero {zH})");
            var lm = LegValues(geos[0], mergeTrace: true);
            bool rep2 = lm.muH.Same(eH) && lm.mu9.Same(e9);
            Check("F2-control-trace-leg-merged-with-horizontal-legs-fails", !rep2 && mergedDiffers,
                $"[exact] with the trace leg given the horizontal coefficient: mu = {lm.muH} on five legs, {lm.mu9} on nine: the table of B1 is NOT reproduced; frozen shells at u = 1/2: the three-valued roots are absent and the horizontal root has multiplicity {mergedH} per block instead of 2. " + (shellText.Count > 0 ? shellText[^1] : ""));
        }

        // =============================================================== verdict and output
        int passed = Checks.Count(c => c.passed), total = Checks.Count;
        string status = passed == total ? "curved-base-fermion-slice-audit-all-checks-passed" : "curved-base-fermion-slice-audit-review-required";
        string verdict =
            "Slice-truncated model of OUR reading of the fermionic operator (eq. 9.18 read literally, plain link at leading order) on the conformal slice of the total space over a constant-curvature base. " +
            "(1) Over a constant-curvature base the frozen link changes sign along the scale direction only when K L > 0 (zeros at u = K L/s = 3/4, 33/40, 7/8). " +
            "(2) With the RECORDED Clifford sign nothing is normalisable in the lowest harmonic: the flow along the scale direction is unitary. " +
            "(3) With the other Clifford sign a discrete set of values of the CONSTANT n_E/(kappa sqrt L) - not of a base label, and not a quantity of mass type - admits a solution normalisable at both ends; these solutions are not concentrated at the sign change. " +
            "(4) The slice truncation is NOT a consistent truncation of the full operator: it drops the derivatives along the nine shape directions, which are of the same order as the terms kept. " +
            "(5) Over a Lorentzian base the transverse quadratic form is indefinite, so no normalisable transverse profile is expected [inferred]. " +
            "(6) As the curvature radius grows the link tends to its flat value, so the two halves do not decouple in the low-curvature regime. " +
            "(7) For the chirally projected member nothing vanishes. " +
            "No number here is a property of the full theory; nothing is compared with any measurement; no physical claim is made. promotedPhysicalMassClaimCount = 0.";
        var proc = Process.GetCurrentProcess();
        double peakGiB = proc.PeakWorkingSet64 / (1024.0 * 1024.0 * 1024.0);
        Results["runSeconds"] = Math.Round(Clock.Elapsed.TotalSeconds, 1);
        Results["peakWorkingSetGiB"] = Math.Round(peakGiB, 2);
        Results["modulusOfTheSearch"] = Fp.P;
        Results["thresholds"] = new Dictionary<string, object>
        {
            ["epsCritical"] = "sqrt(3)/102", ["epsCriticalSquared"] = epsC2.ToString(), ["epsCountChange"] = "1/sqrt(3465)", ["epsCountChangeSquared"] = epsS2.ToString(), ["certifiedRangeOfPlainLink"] = "8/603",
        };
        Results["blocks"] = new Dictionary<string, object>
        {
            ["cyclicBasis"] = "(e1, (C+1) e1, B (C+1) e1)",
            ["connectionPlusOne"] = "[[0,-3,0],[1,0,0],[0,0,0]]", ["baseTerm"] = "[[0,0,0],[0,0,-4],[0,1,0]]",
            ["linkM0"] = "omega sigma diag(99,-105,105)", ["linkM1"] = "omega sigma diag(132,-120,120)", ["omega"] = "1 for cs = -1, i for cs = +1; sigma = +1 on two blocks, -1 on two",
            ["realFormOtherSign"] = "[[a1, sqrt3, 0], [-sqrt3, -a9, 2 sqrt u], [0, -2 sqrt u, a9]], a1 = sigma eps (99 - 132 u), a9 = sigma eps (105 - 120 u)",
            ["recordedSign"] = "i [[a1, 0, sqrt3], [0, a9, 2 sqrt u], [sqrt3, 2 sqrt u, -a9]]",
        };
        Directory.CreateDirectory(Path.Combine(studyDir, "output"));
        WriteJson(Path.Combine(studyDir, "output", "curved_base_fermion_slice_audit.json"), status, verdict, passed, total, full: true);
        WriteJson(Path.Combine(studyDir, "output", "curved_base_fermion_slice_audit_summary.json"), status, verdict, passed, total, full: false);
        Console.WriteLine($"run time {Clock.Elapsed.TotalSeconds:F1} s, peak working set {peakGiB:F2} GiB");
        Console.WriteLine($"terminalStatus: {status}");
        Console.WriteLine($"checks: {passed}/{total}");
        return passed == total ? 0 : 1;
    }

    static string FindStudyDir()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "Phase683CurvedBaseFermionSliceAudit.csproj"))) d = d.Parent;
        if (d == null) throw new InvalidOperationException("study directory not found");
        return d.FullName;
    }

    static void WriteJson(string path, string status, string verdict, int passed, int total, bool full)
    {
        using var fs = File.Create(path);
        using var w = new Utf8JsonWriter(fs, new JsonWriterOptions { Indented = true });
        w.WriteStartObject();
        w.WriteString("phaseId", "phase683-curved-base-fermion-slice-audit");
        w.WriteString("terminalStatus", status);
        w.WriteNumber("checksPassed", passed);
        w.WriteNumber("checksTotal", total);
        w.WriteNumber("promotedPhysicalMassClaimCount", 0);
        w.WriteString("verdict", verdict);
        w.WriteString("scope", "our analysis of one reading and one truncation; pure mathematics of the stated setting; reads no input file");
        w.WritePropertyName("checks");
        w.WriteStartArray();
        foreach (var (id, ok, detail) in Checks)
        {
            w.WriteStartObject();
            w.WriteString("id", id);
            w.WriteBoolean("passed", ok);
            w.WriteString("detail", full || detail.Length <= 400 ? detail : detail[..400] + " ...");
            w.WriteEndObject();
        }
        w.WriteEndArray();
        if (full)
        {
            w.WritePropertyName("results");
            JsonSerializer.Serialize(w, Results);
        }
        w.WriteEndObject();
    }
}
