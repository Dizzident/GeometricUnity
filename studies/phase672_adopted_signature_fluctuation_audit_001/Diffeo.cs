using System.Numerics;
using P665;
using P666;
using P671;

namespace P672;

/// <summary>Polynomials in (p_0..p_3, e_0..e_3) with Gaussian rational coefficients (exponents below 16).</summary>
public sealed class CPoly
{
    public readonly Dictionary<uint, (Q re, Q im)> T = new();
    public static CPoly Zero => new();
    public static CPoly Const(Q re, Q im) { var r = new CPoly(); r.Add(0, re, im); return r; }
    public static CPoly Var(int v) { var r = new CPoly(); r.Add(1u << (4 * v), Q.One, Q.Zero); return r; }
    public bool IsZero => T.Count == 0;
    void Add(uint k, Q re, Q im)
    {
        if (re.IsZero && im.IsZero) return;
        if (T.TryGetValue(k, out var o)) { re += o.re; im += o.im; if (re.IsZero && im.IsZero) { T.Remove(k); return; } }
        T[k] = (re, im);
    }
    public static CPoly operator +(CPoly a, CPoly b) { var r = new CPoly(); foreach (var (k, v) in a.T) r.Add(k, v.re, v.im); foreach (var (k, v) in b.T) r.Add(k, v.re, v.im); return r; }
    public static CPoly operator -(CPoly a, CPoly b) => a + b.Scale(-Q.One);
    public static CPoly operator *(CPoly a, CPoly b)
    {
        var r = new CPoly();
        foreach (var (ka, va) in a.T) foreach (var (kb, vb) in b.T)
            {
                for (int v = 0; v < 8; v++) if (((ka >> (4 * v)) & 15) + ((kb >> (4 * v)) & 15) > 15) throw new InvalidOperationException("exponent overflow");
                r.Add(ka + kb, va.re * vb.re - va.im * vb.im, va.re * vb.im + va.im * vb.re);
            }
        return r;
    }
    public CPoly Scale(Q c) { var r = new CPoly(); if (c.IsZero) return r; foreach (var (k, v) in T) r.T[k] = (v.re * c, v.im * c); return r; }
    public CPoly TimesI() { var r = new CPoly(); foreach (var (k, v) in T) r.T[k] = (-v.im, v.re); return r; }
    public CPoly Diff(int v)
    {
        var r = new CPoly();
        foreach (var (k, c) in T) { int e = (int)((k >> (4 * v)) & 15); if (e == 0) continue; r.Add(k - (1u << (4 * v)), c.re * (Q)e, c.im * (Q)e); }
        return r;
    }
    /// <summary>Set p = 0.</summary>
    public CPoly AtZeroMomentum() { var r = new CPoly(); foreach (var (k, c) in T) if ((k & 0xFFFF) == 0) r.T[k] = c; return r; }
    public IEnumerable<int> MomentumDegrees() => T.Keys.Select(k => (int)((k & 15) + ((k >> 4) & 15) + ((k >> 8) & 15) + ((k >> 12) & 15))).Distinct();
    /// <summary>The rational r with this = r * o, if there is one.</summary>
    public Q? RatioTo(CPoly o)
    {
        if (IsZero || o.IsZero) return null;
        var (k0, c0) = o.T.First(); if (!T.TryGetValue(k0, out var mine)) return null;
        // (mine) = r (c0), r real rational
        Q den = c0.re * c0.re + c0.im * c0.im; Q rre = (mine.re * c0.re + mine.im * c0.im) / den, rim = (mine.im * c0.re - mine.re * c0.im) / den;
        if (!rim.IsZero) return null;
        return (this - o.Scale(rre)).IsZero ? rre : null;
    }
}

public static partial class Parts
{
    /// <summary>Part D: lifted base vector fields Z = e^{ik.x}(eps^a e_a + i Sym_eta(eps (x) k)) in frame variables
    /// p = kA, e = A^-1 eps; h = Lie_Z g_tot; variation of the solution under g -> g + h in symmetric frame gauge:
    /// delta T_A = -(1/kappa)(1 + s Omega^) dE_AB Gamma^B, dE = Lie_Z E - (1/2) E g^-1 h, E_AB = c_A g_AB.</summary>
    public static void Diffeomorphisms(Report rep, Background bg)
    {
        var geo = bg.Geo; var g = geo.G; int[] eta = Geom.Eta;
        var p = Enumerable.Range(0, 4).Select(CPoly.Var).ToArray(); var e = Enumerable.Range(4, 4).Select(CPoly.Var).ToArray();
        Q S4(int A, int i, int j) => geo.B5[A][i, j];
        CPoly DL(int A, CPoly f)
        {
            if (A < 4) return (p[A] * f).TimesI();
            var r = CPoly.Zero;
            for (int a = 0; a < 4; a++)
            {
                var c1 = CPoly.Zero; var c2 = CPoly.Zero;
                for (int b = 0; b < 4; b++) { c1 += p[b].Scale(S4(A, b, a)); c2 += e[b].Scale(S4(A, a, b)); }
                if (!c1.IsZero) r += c1 * f.Diff(a);
                if (!c2.IsZero) r -= c2 * f.Diff(4 + a);
            }
            return r;
        }
        CPoly[] MComponents(CPoly[] vec4, CPoly[,] m4)
        {
            var z = new List<CPoly>(vec4); var half = Q.F(1, 2);
            CPoly Sm(int i, int j) => (m4[i, j] + m4[j, i].Scale((Q)(eta[i] * eta[j]))).Scale(half);
            for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) z.Add(Sm(i, j));
            foreach (var d in Geom.Diags) { var s = CPoly.Zero; int nn = 0; for (int i = 0; i < 4; i++) { s += Sm(i, i).Scale((Q)d[i]); nn += d[i] * d[i]; } z.Add(s.Scale(Q.F(1, nn))); }
            return z.Select((x, a) => x.Scale(Q.One / geo.Sc[a])).ToArray();
        }
        CPoly[,] Nabla(CPoly[] z)
        {
            var r = new CPoly[NAX, NAX];           // r[A, C] = (nabla_A Z)^C
            for (int A = 0; A < NAX; A++) for (int C = 0; C < NAX; C++) { var x = DL(A, z[C]); for (int D = 0; D < NAX; D++) if (!geo.Lam[A][C, D].IsZero && !z[D].IsZero) x += z[D].Scale(geo.Lam[A][C, D]); r[A, C] = x; }
            return r;
        }
        var zero4 = new CPoly[4, 4]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) zero4[i, j] = CPoly.Zero;
        var nt = Nabla(MComponents(e, zero4)); bool killing = true;
        for (int A = 0; A < NAX; A++) for (int B = 0; B < NAX; B++) if (!(nt[A, B].Scale((Q)g[B]) + nt[B, A].Scale((Q)g[A])).AtZeroMomentum().IsZero) killing = false;
        var m4 = new CPoly[4, 4]; for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) m4[a, b] = (e[a] * p[b]).TimesI();
        var Z = MComponents(e, m4); var nab = Nabla(Z);
        var h = new CPoly[NAX, NAX]; for (int A = 0; A < NAX; A++) for (int B = 0; B < NAX; B++) h[A, B] = nab[A, B].Scale((Q)g[B]) + nab[B, A].Scale((Q)g[A]);
        string Typ(int A) => geo.FType[A] == 0 ? "h" : geo.FType[A] == 2 ? "t" : "f";
        var kinds = new SortedDictionary<string, int>(); var degs = new SortedSet<int>(); var trace = CPoly.Zero;
        for (int A = 0; A < NAX; A++) { trace += h[A, A].Scale(Q.F(1, g[A])); for (int B = A; B < NAX; B++) if (!h[A, B].IsZero) { string k = Typ(A) + Typ(B); kinds[k] = (kinds.TryGetValue(k, out int o) ? o : 0) + 1; foreach (int d in h[A, B].MomentumDegrees()) degs.Add(d); } }
        // h[mu, a] = k_a (i p_mu) Z^a on the fibre legs: h vanishes iff p = 0 or Sym_eta(e (x) p) = 0
        bool product = true; var ks = new List<string>();
        for (int a = 4; a < NAX; a++)
        {
            Q? ka = null;
            for (int mu = 0; mu < 4; mu++)
            {
                var rhs = (p[mu] * Z[a]).TimesI(); var r = h[mu, a].RatioTo(rhs);
                if (r == null || r.Value.IsZero || (ka != null && ka.Value != r.Value)) product = false; else ka = r;
            }
            ks.Add($"{geo.Names[a]}:{ka}");
        }
        bool onlyMixed = true; for (int A = 0; A < NAX; A++) for (int B = 0; B < NAX; B++) if ((geo.FType[A] == 0) == (geo.FType[B] == 0) && !h[A, B].IsZero) onlyMixed = false;
        rep.Check("D1-lifted-field-and-metric-variation", killing && product && onlyMixed && trace.IsZero && degs.SetEquals(new[] { 2 }) && kinds.Count == 2 && kinds.GetValueOrDefault("hf") == 36 && kinds.GetValueOrDefault("ht") == 4,
            $"control: the lifts of translations are Killing (Lie_Z g_tot = 0 at k = 0): {killing}; h = Lie_Z g_tot for Z = lift of eps^mu e^(ik.x) d_mu: non-zero components (A <= B) by block {{{string.Join(", ", kinds.Select(kv => kv.Key + ": " + kv.Value))}}} (h horizontal, f traceless fibre, t trace), purely horizontal x fibre: {onlyMixed}; homogeneous of degree {{{string.Join(",", degs)}}} in the momentum; g-trace 0: {trace.IsZero}; h[mu, a] = k_a (i p_mu) Z^a for every fibre leg a with non-zero constants k_a ({string.Join(" ", ks)}): {product}. Z^a on the fibre legs are the components of i Sym_eta(e (x) p), which vanishes only for e = 0 or p = 0 [if p_b != 0: the (b,b) entry gives e_b = 0, then the (a,b) entries give e_a = 0]: h != 0 for every non-affine field of this family");
        // projector on the traceless fibre and its Lie derivative
        CPoly[,] MatMul(CPoly[,] a, CPoly[,] b) { var r = new CPoly[NAX, NAX]; for (int i = 0; i < NAX; i++) for (int j = 0; j < NAX; j++) { var s = CPoly.Zero; for (int k = 0; k < NAX; k++) if (!a[i, k].IsZero && !b[k, j].IsZero) s += a[i, k] * b[k, j]; r[i, j] = s; } return r; }
        CPoly[,] Lin2(CPoly[,] a, Q ca, CPoly[,] b, Q cb) { var r = new CPoly[NAX, NAX]; for (int i = 0; i < NAX; i++) for (int j = 0; j < NAX; j++) r[i, j] = a[i, j].Scale(ca) + b[i, j].Scale(cb); return r; }
        CPoly[,] Diag(Func<int, Q> d) { var r = new CPoly[NAX, NAX]; for (int i = 0; i < NAX; i++) for (int j = 0; j < NAX; j++) r[i, j] = i == j ? CPoly.Const(d(i), Q.Zero) : CPoly.Zero; return r; }
        bool MZero(CPoly[,] a) { foreach (var x in a) if (!x.IsZero) return false; return true; }
        var Pi = Diag(a => geo.FType[a] == 1 ? Q.One : Q.Zero); var One = Diag(_ => Q.One);
        var nabM = new CPoly[NAX, NAX]; var LamZ = new CPoly[NAX, NAX]; var hsharp = new CPoly[NAX, NAX];
        for (int C = 0; C < NAX; C++) for (int A = 0; A < NAX; A++)
            {
                nabM[C, A] = nab[A, C]; hsharp[C, A] = h[A, C].Scale(Q.F(1, g[C]));
                var s = CPoly.Zero; for (int X = 0; X < NAX; X++) if (!Z[X].IsZero && !geo.Lam[X][C, A].IsZero) s += Z[X].Scale(geo.Lam[X][C, A]); LamZ[C, A] = s;
            }
        var LPi = Lin2(Lin2(MatMul(LamZ, Pi), Q.One, MatMul(Pi, LamZ), -Q.One), Q.One, Lin2(MatMul(Pi, nabM), Q.One, MatMul(nabM, Pi), -Q.One), Q.One);
        bool piClaim = MZero(Lin2(LPi, Q.One, MatMul(MatMul(Pi, hsharp), Lin2(One, Q.One, Pi, -Q.One)), -Q.One)), piNonZero = !MZero(LPi);
        // E_AB = c_A g_AB with the coefficients computed in part B: c = c5 + (c9 - c5) Pi
        Q c5 = bg.Coef[0], c9 = bg.Coef[4]; bool eDiag = Enumerable.Range(0, NAX).All(a => bg.Coef[a] == (geo.FType[a] == 1 ? c9 : c5));
        var gM = Diag(a => (Q)g[a]); var hM = h;
        var LE = Lin2(hM, c5, Lin2(MatMul(hM, Pi), Q.One, MatMul(gM, LPi), Q.One), c9 - c5);
        var dE = Lin2(LE, Q.One, MatMul(Diag(a => bg.Coef[a]), hM), -Q.F(1, 2));
        var ratios = new SortedDictionary<string, SortedSet<string>>(); bool ratioOk = true; int nzd = 0;
        for (int A = 0; A < NAX; A++) for (int B = 0; B < NAX; B++)
            {
                string k = Typ(A) + Typ(B);
                if (dE[A, B].IsZero) { if (!h[A, B].IsZero) ratioOk = false; continue; }
                nzd++; var r = dE[A, B].RatioTo(h[A, B]); if (r == null) { ratioOk = false; continue; }
                if (!ratios.TryGetValue(k, out var set)) ratios[k] = set = new(); set.Add(r.Value.ToString());
            }
        bool expected = ratios.Count == 4 && ratios.TryGetValue("hf", out var s1) && s1.SetEquals(new[] { "-9/8" }) && ratios.TryGetValue("fh", out var s2) && s2.SetEquals(new[] { "-15/8" }) && ratios.TryGetValue("ht", out var s3) && s3.SetEquals(new[] { "-21/8" }) && ratios.TryGetValue("th", out var s4) && s4.SetEquals(new[] { "-21/8" });
        rep.Check("D2-induced-variation-of-the-solution", piClaim && piNonZero && eDiag && ratioOk && expected && nzd == 80,
            $"Pi = projector on the nine traceless fibre legs: Lie_Z Pi = Pi h^sharp (1 - Pi) exactly: {piClaim}, non-zero: {piNonZero}; E_AB = c_A g_AB with c = {c5} + ({c9 - c5}) Pi (part B): {eDiag}; dE = Lie_Z E - (1/2) E g^-1 h has {nzd} non-zero components and dE_AB = r h_AB with r constant on each block (first index = form leg, second = Clifford leg): {string.Join(", ", ratios.Select(kv => kv.Key + ": " + string.Join("/", kv.Value)))}; dE = 0 exactly where h = 0: {ratioOk}. So delta T = -(1/kappa)(1 + s Omega^) dE_AB theta^A Gamma^B is non-zero whenever h is (D1), with coefficients -9/8, -15/8, -21/8 times the metric variation");
        rep.Check("D3-no-invariance-under-base-diffeomorphisms", piClaim && ratioOk && expected,
            "delta T is (1 + s Omega^) times degree-one elements: pure charge s. The fluctuation operator is kappa + N with N = O_s(d_B . + T ^ . + . ^ T); O_s annihilates charge-s input (A3, with A4) and the algebraic term is Pi_s A Pi_-s (A6): N delta T = 0 and L(delta T) = kappa delta T = -(1 + s Omega^) dE_AB theta^A Gamma^B != 0. The lifted base diffeomorphisms do not generate a zero mode: no protected mode. Whether delta T is a gauge image d_B e + [T, e] was NOT tested (neither here nor in the exploration); it could not be a zero mode in any case, since kappa + N is invertible");
    }
}
