using System.Numerics;
using P665;
using P666;

namespace P667;

/// <summary>Whole-space exact checks that do not fit the sector forms.</summary>
public static class Whole
{
    const int NAX = Cl.NAX, NM = Cl.NM, DIM = Cl.DIM;

    /// <summary>For every invariant basis vector T_j: the covector (C + kappaScale * C_K) T_j, raised with the metric,
    /// must be annihilated by the stabiliser generators (the ray operator maps ray values of covariant fields to ray
    /// values of covariant fields). Returns the number of basis vectors violating this.</summary>
    public static int RayOperatorInvarianceViolations(Build b, Calc calc, Q kappaScale)
    {
        var geo = b.Geo; var cl = b.Cl; var inv = b.Inv;
        var lam = Enumerable.Range(0, 4).Select(m => Geo.IntScaled(geo.Lam[m])).ToArray();
        var terms = Enumerable.Range(0, 4).Select(m => (axis: m, a: lam[m].A, coef: Q.F(1, geo.G[m] * lam[m].D))).ToList();
        if (!kappaScale.IsZero) terms.AddRange(calc.IsotropyTerms().Select(t => { var (a, d) = inv.Kint[t.k]; return (t.axis, a, coef: kappaScale * t.coef / (Q)(geo.G[t.axis] * d)); }));
        BigInteger dd = BigInteger.One; foreach (var t in terms) dd = dd * t.coef.D / BigInteger.GreatestCommonDivisor(dd, t.coef.D);
        long den = (long)dd; long lg = 1; foreach (long g in geo.G) lg = lg * Math.Abs(g) / (long)BigInteger.GreatestCommonDivisor(lg, Math.Abs(g));
        var gens = new[] { inv.Kint[0].A, inv.Kint[3].A, inv.Kint[1].A };
        int viol = 0;
        foreach (var tj in inv.T)
        {
            var y = new Dictionary<int, Int128>();
            foreach (var (axis, a, coef) in terms)
            {
                long f = (long)(coef * (Q)den).N; var img = new Dictionary<int, long>();
                for (int t = 0; t < tj.Idx.Length; t++) { long v = tj.Val[t]; Curved.RhoColumn(a, tj.Idx[t], (r, x) => { long nv = checked((img.TryGetValue(r, out var o) ? o : 0) + v * x); if (nv == 0) img.Remove(r); else img[r] = nv; }); }
                foreach (var (ix, v) in img) { long vv = checked(v * f); cl.TildeColumn(Cl.Op.S, axis, ix, (r, x) => { var nv = checked((y.TryGetValue(r, out var o) ? o : 0) + (Int128)vv * x); if (nv == 0) y.Remove(r); else y[r] = nv; }); }
            }
            bool bad = false;
            foreach (var k in gens)
            {
                var res = new Dictionary<int, Int128>();
                foreach (var (ix, v) in y) { Int128 up = checked(v * (lg / geo.G[ix / NM])); Curved.RhoColumn(k, ix, (r, x) => { var nv = checked((res.TryGetValue(r, out var o) ? o : 0) + up * x); if (nv == 0) res.Remove(r); else res[r] = nv; }); }
                if (res.Count != 0) { bad = true; break; }
            }
            if (bad) viol++;
        }
        return viol;
    }

    /// <summary>Table of phase666 (section B there): eigenvalues of N and N' on the three components of
    /// m* (x) Lambda^k: hook, Lambda^(k+1), Lambda^(k-1); H = (2N + N')/3. Returned as 3 H.</summary>
    public static long[] ThreeH(int k)
    {
        long hookN = -24 + 4 * (k % 2 == 0 ? 1 : -1) * (7 - k), hookNp = -48;
        long upN = k % 2 == 0 ? 4L * k * (k - 1) : 4L * k * (13 - k), upNp = 48L * k;
        long dnN = k % 2 == 0 ? 4L * (k - 1) * (14 - k) : 4L * (13 - k) * (14 - k), dnNp = 48L * (14 - k);
        // only the components that exist: degree 0 is Lambda^1 alone, degree 14 is Lambda^13 alone
        if (k == 0) return new[] { 2 * upN + upNp };
        if (k == 14) return new[] { 2 * dnN + dnNp };
        return new[] { 2 * hookN + hookNp, 2 * upN + upNp, 2 * dnN + dnNp };
    }
    /// <summary>prod_i (H_op - mu_i) T_j = 0 for every invariant basis vector, mu_i the table values (three; one for degree 0 and 14) of its
    /// Clifford degree (H_op the endomorphism in upper components). Hence spec(H_op) on V^stab is inside the table.</summary>
    public static int SpectrumViolations(Build b)
    {
        var geo = b.Geo; var cl = b.Cl; var inv = b.Inv; long lg = 1; foreach (long g in geo.G) lg = lg * Math.Abs(g) / (long)BigInteger.GreatestCommonDivisor(lg, Math.Abs(g));
        int viol = 0;
        Parallel.For(0, inv.T.Count, Report.PO, () => (a: new Int128[DIM], b: new Int128[DIM], ta: new List<int>(), tb: new List<int>()), (j, _, st) =>
        {
            var tj = inv.T[j]; var cur = st.a; var nxt = st.b; var tc = st.ta; var tn = st.tb;
            foreach (int r in tc) cur[r] = 0; tc.Clear(); foreach (int r in tn) nxt[r] = 0; tn.Clear();
            for (int t = 0; t < tj.Idx.Length; t++) { cur[tj.Idx[t]] = tj.Val[t]; tc.Add(tj.Idx[t]); }
            foreach (long mu3 in ThreeH(tj.Deg))
            {
                // nxt = (lg * 3 H_op - lg * mu3) cur ; 3 H_op = diag(1/g) (2 N~ + N~')
                foreach (int ix in tc)
                {
                    var v = cur[ix]; cur[ix] = 0; if (v == 0) continue;      // zeroed at once: the touched list may hold duplicates
                    void Add(int r, Int128 x) { if (nxt[r] == 0) tn.Add(r); nxt[r] = checked(nxt[r] + x); }
                    Add(ix, checked(-v * lg * mu3));
                    cl.TildeColumn(Cl.Op.N, -1, ix, (r, x) => Add(r, checked(v * (2 * x * (lg / geo.G[r / NM])))));
                    cl.TildeColumn(Cl.Op.Np, -1, ix, (r, x) => Add(r, checked(v * (x * (lg / geo.G[r / NM])))));
                }
                foreach (int r in tc) cur[r] = 0; tc.Clear();
                (cur, nxt) = (nxt, cur); (tc, tn) = (tn, tc);
            }
            bool bad = false; foreach (int r in tc) if (cur[r] != 0) { bad = true; break; }
            if (bad) Interlocked.Increment(ref viol);
            foreach (int r in tc) cur[r] = 0; tc.Clear();
            return st;
        }, _ => { });
        return viol;
    }

    // ------------------------------------------------------------------ lifted base vector fields
    public sealed class Diffeo
    {
        public bool TranslationKilling, Traceless, Equivariant, PureHook, QuadraticOnly, AllBaseFibre; public int NonZero, KineticTerms; public int[] KineticDegrees = Array.Empty<int>();
        public List<string> RayComponents = new();
    }
    /// <summary>Z = e^a e_a + i Sym_eta(e (x) p) (the lift of eps^mu exp(ik.x) d_mu); h = Lie_Z g_tot,
    /// h_AB = (nabla_A Z, E_B) + (nabla_B Z, E_A); delta T proportional to h_AB theta^A Gamma^B.</summary>
    public static Diffeo LiftedField(Calc calc)
    {
        var geo = calc.Geo; var res = new Diffeo(); var eta = geo.Eta;
        PF Scalar() => new PF();
        PF[] MComponents(PF[] vec4, PF[,] m4)
        {
            var z = new List<PF>(); for (int a = 0; a < 4; a++) z.Add(vec4[a]);
            PF Sm(int i, int j) => m4[i, j].Plus(m4[j, i], (Q)(eta[i] * eta[j])).Scale(Q.F(1, 2));
            for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) z.Add(Sm(i, j));
            foreach (var d in Geo.Diags) { var acc = Scalar(); int nn = 0; for (int i = 0; i < 4; i++) { acc = acc.Plus(Sm(i, i), (Q)d[i]); nn += d[i] * d[i]; } z.Add(acc.Scale(Q.F(1, nn))); }
            return z.Select((f, a) => f.Scale(Q.One / geo.Sc[a])).ToArray();
        }
        PF DL(int a, PF f) => a < 4 ? f.MulVar(a).TimesI() : f.DerivS(calc.S4[a]);
        PF[,] LieMetric(PF[] z)
        {
            var nab = new PF[NAX, NAX];
            for (int a = 0; a < NAX; a++) for (int c = 0; c < NAX; c++) { var acc = DL(a, z[c]); for (int d = 0; d < NAX; d++) if (!geo.Lam[a][c, d].IsZero) acc = acc.Plus(z[d], geo.Lam[a][c, d]); nab[a, c] = acc; }
            var h = new PF[NAX, NAX];
            for (int a = 0; a < NAX; a++) for (int bb = 0; bb < NAX; bb++) h[a, bb] = nab[a, bb].Scale((Q)geo.G[bb]).Plus(nab[bb, a], (Q)geo.G[a]);
            return h;
        }
        PF EVar(int a) { var f = new PF(); var ex = new int[8]; ex[4 + a] = 1; f.Add(PF.Key(ex), 0, Q.One); return f; }
        var evec = Enumerable.Range(0, 4).Select(EVar).ToArray();
        var zero4 = new PF[4, 4]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) zero4[i, j] = Scalar();
        var ht = LieMetric(MComponents(evec, zero4));
        res.TranslationKilling = true;
        foreach (var f in ht) foreach (var (m, _, _) in f.Terms()) if ((m & 0xFFFF) == 0) res.TranslationKilling = false;   // terms surviving at p = 0
        var mk = new PF[4, 4]; for (int a = 0; a < 4; a++) for (int bb = 0; bb < 4; bb++) mk[a, bb] = evec[a].MulVar(bb).TimesI();
        var h = LieMetric(MComponents(evec, mk));
        res.QuadraticOnly = true; res.AllBaseFibre = true;
        for (int a = 0; a < NAX; a++) for (int bb = a; bb < NAX; bb++)
            {
                if (h[a, bb].IsZero) continue; res.NonZero++;
                if (!h[a, bb].MomentumDegrees().SetEquals(new[] { 2 })) res.QuadraticOnly = false;
                if (!(a < 4 && bb >= 4)) res.AllBaseFibre = false;
                var ray = new PF(); foreach (var (m, i, v) in h[a, bb].Terms()) if ((m & 0xFFF) == 0) ray.Add(m, i, v);
                if (!ray.IsZero) res.RayComponents.Add($"h[{geo.Names[a]},{geo.Names[bb]}]");
            }
        for (int a = 0; a < NAX; a++) for (int bb = 0; bb < a; bb++) if (!h[a, bb].Same(h[bb, a])) throw new InvalidOperationException("h not symmetric");
        var tr = Scalar(); for (int a = 0; a < NAX; a++) tr = tr.Plus(h[a, a], Q.F(1, geo.G[a]));
        res.Traceless = tr.IsZero;
        // V-valued field: upper component t^A on Gamma_B is h_AB / (g_A g_B)
        var hv = new PF();
        for (int a = 0; a < NAX; a++) for (int bb = 0; bb < NAX; bb++) foreach (var (m, _, v) in h[a, bb].Terms()) hv.Add(m, a * NM + (1 << bb), v * Q.F(1, geo.G[a] * geo.G[bb]));
        res.Equivariant = calc.EquivariantV(hv);
        var x1 = calc.SigmaNabla(hv); res.KineticTerms = x1.TermCount;
        res.KineticDegrees = x1.Terms().Select(t => Cl.DegOf(t.idx)).Distinct().OrderBy(x => x).ToArray();
        var hh = calc.TildeN(hv, false).Scale(Q.F(2, 3)).Plus(calc.TildeN(hv, true), Q.F(1, 3));
        res.PureHook = hh.Plus(calc.Lower(hv), (Q)48).IsZero;
        return res;
    }
}
