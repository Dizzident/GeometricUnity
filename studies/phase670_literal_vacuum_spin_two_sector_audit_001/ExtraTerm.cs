using System.Numerics;
using P665;
using P666;
using P667;

namespace P670;

/// <summary>OWN ADDITION: a direct test of the extra term of the reduced operator on modes with a polarisation in
/// Sym^2(W), through phase667's GENERAL operator sum_A sigma(theta^A) nabla_A on polynomial mode functions
/// Psi(p, e), p = kA, e = A^-1 eps (left-invariant fields: e_m -> i p_m + rho(Lambda_m), S -> (pS).d/dp - (Se).d/de).
/// A field homogeneous of degree two in e is a mode with polarisation f = eps (x) eps; on the invariant surface
/// p.e = 0 the polarisation is transverse. On the ray p = omega theta^3, e^3 = 0:
///   u = M(delta) = sum_i [coefficient of (e^i)^2],  v = M(z) = [e0^2] + [e1^2] - 2 [e2^2],
/// and the claim tested is, for f = delta and f = z,
///   (general operator)(f) = Ray(M(f)) - (2/3)(A_I - A_nu) M(f) - (X_0 M)(f),
/// Ray = A_nu omega d/domega + i omega B + C + C_K (phase667), X_0 as in <see cref="Sym2"/>.</summary>
public static class ExtraTerm
{
    const int NAX = Cl.NAX, NM = Cl.NM;
    public sealed record Result(bool Ok, string Detail, int LinkVectors, long LinkEntries, long LinkFailures);

    static PF Restrict(PF f)
    {
        var r = new PF();
        foreach (var (m, i, v) in f.Terms()) { if (PF.Exp(m, 0) != 0 || PF.Exp(m, 1) != 0 || PF.Exp(m, 2) != 0 || PF.Exp(m, 7) != 0) continue; r.Add(m, i, v); }
        return r;
    }
    /// <summary>coefficient of e^a e^b (a &lt;= b &lt; 3) as a function of p_3 alone</summary>
    static PF Component(PF f, int a, int b)
    {
        var r = new PF(); int want = (1 << (4 * (4 + a))) + (1 << (4 * (4 + b)));
        foreach (var (m, i, v) in f.Terms()) if ((m >> 16) == (want >> 16)) r.Add(m & 0xFFFF, i, v);
        return r;
    }
    static PF Lin3(PF a, PF b, PF c, Q fa, Q fb, Q fc) => new PF().Plus(a, fa).Plus(b, fb).Plus(c, fc);

    public static Result Run(Calc calc, MultSpace ms0, MultSpace ms2, Sym2 sym2, int linkMaxDeg)
    {
        var geo = calc.Geo; var eta = geo.Eta; var cl = calc.Cl;
        // ---- polarisation algebra (as in Sym2)
        (int, int)[] ij = { (0, 1), (0, 2), (1, 2) }; int[] ks = { 0, 1, 3 }; var k3 = new Q[3][,];
        for (int q = 0; q < 3; q++) { k3[q] = new Q[3, 3]; k3[q][ij[q].Item1, ij[q].Item2] = 1; k3[q][ij[q].Item2, ij[q].Item1] = -1; }
        var z = new Q[3, 3]; z[0, 0] = 1; z[1, 1] = 1; z[2, 2] = -2;
        int[][] words = { Array.Empty<int>(), new[] { 1 }, new[] { 2 }, new[] { 1, 2 }, new[] { 1, 2, 0 } };
        Q[] Vec6(Q[,] y) => new[] { y[0, 0], y[1, 1], y[2, 2], y[0, 1], y[0, 2], y[1, 2] };
        Q[,] WordOn(int[] w, Q[,] y) { foreach (int q in w) y = Sym2.Act(k3[q], y); return y; }
        var wb = words.Select(w => Vec6(WordOn(w, z))).ToList();
        Q[] Coef(Q[,] y) => Lin.Coordinates(wb, Vec6(y)) ?? throw new InvalidOperationException("not in the span");
        int[] axes = { 4, 5, 7, 10, 11 };
        var ea = axes.ToDictionary(a => a, a => { var m4 = geo.M4(a); var e = new Q[3, 3]; for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) e[i, j] = m4[i, j]; return e; });
        PF MofV(PF v, Q[] c)
        {
            var acc = new PF();
            for (int j = 0; j < 5; j++) { if (c[j].IsZero) continue; var w = v; foreach (int q in words[j]) w = calc.RhoV(geo.K[ks[q]], w); acc = acc.Plus(w, c[j]); }
            return acc;
        }
        // (X_0 M)(delta) and (X_0 M)(z) for ray values u, v (lower components)
        (PF d, PF zz) X0(PF u, PF v)
        {
            var d = new PF(); var zz = new PF();
            foreach (int a in axes)
            {
                d = d.Plus(calc.Sigma(a, MofV(v, Coef(ea[a])), Q.One), 2);
                var w = Sym2.Act(ea[a], z); Q ca = (w[0, 0] + w[1, 1] + w[2, 2]) / 3; var ya = (Q[,])w.Clone(); for (int i = 0; i < 3; i++) ya[i, i] -= ca;
                var arg = new PF(); if (!ca.IsZero) arg = arg.Plus(u, ca);
                bool yz = true; foreach (var x in ya) if (!x.IsZero) yz = false;
                if (!yz) arg = arg.Plus(MofV(v, Coef(ya)), Q.One);
                zz = zz.Plus(calc.Sigma(a, arg, Q.One), Q.One);
            }
            return (d, zz);
        }
        PF TraceTerm(PF m) => calc.SigmaCov(geo.Tr, m).Plus(calc.SigmaCov(geo.Nu, m), -Q.One);      // (A_I - A_nu) m
        // ---- test fields, V-valued (upper components), homogeneous of degree two in e
        int[] Ex(params (int slot, int n)[] e) { var x = new int[8]; foreach (var (s, n) in e) x[s] += n; return x; }
        var fields = new List<(string name, PF f)>();
        var fa = new PF(); for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) fa.Add(PF.Key(Ex((4 + a, 1), (4 + b, 1))), a * NM + (1 << b), Q.One);
        fields.Add(("theta(e) (x) Gamma(e)", fa));
        var fb = new PF(); for (int c = 0; c < 4; c++) for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) fb.Add(PF.Key(Ex((c, 2), (4 + a, 1), (4 + b, 1))), a * NM + (1 << b), (Q)eta[c]);
        fields.Add(("xi theta(e) (x) Gamma(e)", fb));
        var fc = new PF();
        for (int a = 0; a < 4; a++) for (int c = 0; c < 4; c++) for (int b = 0; b < 4; b++) { if (c == b) continue; fc.Add(PF.Key(Ex((c, 1), (4 + a, 1), (4 + b, 1))), a * NM + ((1 << c) | (1 << b)), (Q)(eta[c] * (c < b ? 1 : -1))); }
        fields.Add(("theta(e) (x) Gamma(p)^Gamma(e)", fc));
        var fd = new PF();
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++)
            {
                var nm = new Q[5, 5]; nm[a, b] = eta[b]; var co = geo.Coords(nm);
                for (int ax = 4; ax < NAX; ax++) { var v = co[ax] / geo.Sc[ax]; if (v.IsZero) continue; for (int d = 0; d < 4; d++) fd.Add(PF.Key(Ex((d, 1), (4 + a, 1), (4 + b, 1))), ax * NM + (1 << d), v * (Q)eta[d]); }
            }
        fields.Add(("N_e (x) p-slash (N_e = e e^t eta as a fibre vector)", fd));
        bool all = true; int discriminating = 0; var det = new List<string>(); bool vIsTT = false;
        string[] variantNames = { "X_0 with the opposite sign", "X_0 dropped", "trace scalar 2/3 replaced by 0", "trace scalar with the opposite sign", "isotropy term dropped" };
        foreach (var (name, psi) in fields)
        {
            bool eq = calc.EquivariantV(psi);
            var gen = Restrict(calc.SigmaNabla(psi)); var ray = Restrict(psi);
            PF Delta(PF f) => Lin3(Component(f, 0, 0), Component(f, 1, 1), Component(f, 2, 2), 1, 1, 1);
            PF Zc(PF f) => Lin3(Component(f, 0, 0), Component(f, 1, 1), Component(f, 2, 2), 1, 1, -2);
            var u = Delta(ray); var v = Zc(ray); var ld = Delta(gen); var lz = Zc(gen);
            if (name == "theta(e) (x) Gamma(e)")
            {
                var tt = new PF(); int[] zz = { 1, 1, -2 }; for (int a = 0; a < 3; a++) tt.Add(0, a * NM + (1 << a), (Q)zz[a]);
                vIsTT = v.Same(tt);
            }
            var (xd, xz) = X0(u, v);
            (bool, bool) Test(Q xSign, Q trace, Q kappa)
            {
                var rd = calc.RayOperator(u, kappa).Plus(TraceTerm(u), -trace).Plus(xd, -xSign);
                var rz = calc.RayOperator(v, kappa).Plus(TraceTerm(v), -trace).Plus(xz, -xSign);
                return (ld.Same(rd), lz.Same(rz));
            }
            var good = Test(Q.One, Q.F(2, 3), Q.One);
            var bad = new[] { Test(-Q.One, Q.F(2, 3), Q.One), Test(Q.Zero, Q.F(2, 3), Q.One), Test(Q.One, Q.Zero, Q.One), Test(Q.One, Q.F(-2, 3), Q.One), Test(Q.One, Q.F(2, 3), Q.Zero) };
            bool ok = eq && good.Item1 && good.Item2 && !ld.IsZero; all &= ok;
            int fails = bad.Count(b => !(b.Item1 && b.Item2)); if (fails == bad.Length) discriminating++;
            det.Add($"{name}: equivariant under the six isotropy generators {eq}; {psi.TermCount} coefficients; general operator on the ray: {gen.TermCount} coefficients; u has {u.TermCount}, v has {v.TermCount} coefficients; delta-component reproduced {good.Item1}, z-component reproduced {good.Item2}; wrong variants ({string.Join("; ", variantNames)}) reproduce (delta,z): {string.Join(" ", bad.Select(b => $"({b.Item1},{b.Item2})"))}");
        }
        // ---- tie the polynomial route to the integer sector forms X02, X22, X20 on the basis vectors of low Clifford degree
        int linkVectors = 0; long linkEntries = 0, linkFailures = 0;
        PF FromVec(Curved.SVec t) { var f = new PF(); for (int q = 0; q < t.Idx.Length; q++) f.Add(0, t.Idx[q], (Q)t.Val[q]); return f; }
        void Compare(PF lower, MultSpace target, long[,] x, long scale, int sector, int col)
        {
            var acc = new Dictionary<int, Q>();
            foreach (var (m, idx, val) in lower.Terms())
            {
                if (m != 0 || !val.Im.IsZero) { linkFailures++; continue; }
                for (int q = target.RowStart[idx]; q < target.RowStart[idx + 1]; q++) { int i = target.RowInv[q]; acc[i] = (acc.TryGetValue(i, out var o) ? o : Q.Zero) + val.Re * (Q)(target.RowVal[q] * cl.PnU[idx % NM]); }
            }
            foreach (var (i, v) in acc) if (target.Sector[i] != sector && !v.IsZero) linkFailures++;
            foreach (int i in target.SecIdx[sector]) { linkEntries++; Q got = acc.TryGetValue(i, out var o) ? o : Q.Zero; if (got * (Q)scale != (Q)x[target.Local[i], col]) linkFailures++; }
        }
        for (int n = 0; n < ms2.T.Count; n++)
        {
            if (ms2.Deg[n] > linkMaxDeg) continue; linkVectors++;
            var (xd, xz) = X0(new PF(), FromVec(ms2.T[n])); int s = ms2.Sector[n];
            Compare(xd, ms0, sym2.X02[s], sym2.L02, s, ms2.Local[n]); Compare(xz, ms2, sym2.X22[s], sym2.L22, s, ms2.Local[n]);
        }
        for (int n = 0; n < ms0.T.Count; n++)
        {
            if (ms0.Deg[n] > linkMaxDeg) continue; linkVectors++;
            var (xd, xz) = X0(FromVec(ms0.T[n]), new PF()); int s = ms0.Sector[n];
            if (!xd.IsZero) linkFailures++;
            Compare(xz, ms2, sym2.X20[s], sym2.L20, s, ms0.Local[n]);
        }
        string detail = "phase667's general operator sum_A sigma(theta^A) nabla_A (linked Calc, exact Gaussian-rational polynomial arithmetic on the full 229376-component space) applied to four V-valued equivariant fields of degree two in a constant vector eps (frame components e = A^-1 eps), restricted to the ray p = omega theta^3 and to the transverse surface e^3 = 0 (multiplication by the invariant p.e commutes with the operator, so the restriction is legitimate), and compared with the reduced operator of the closed sector F = Sym^2(W) evaluated on (u, v) = (M(delta), M(z)): diagonal ray-gauge operator on values minus (2/3)(A_I - A_nu) minus X_0 (M(y) for traceless y from v through the so(3) words). "
            + string.Join(" | ", det) + $". The v-component of the first field is v_TT itself: {vIsTT}. Fields on which ALL five wrong variants fail: {discriminating} of {fields.Count}. LINK to the sector forms: for all {linkVectors} basis vectors of U_2 and U_0 of Clifford degree at most {linkMaxDeg} the same polynomial routine for X_0 reproduces the corresponding columns of the integer forms X02, X22, X20 used in D1-D3 ({linkEntries} entries, failures {linkFailures}). So the sign and the normalisation of the extra term (coupling X_0, trace scalar 2/3, isotropy term) are validated on these test fields, for the components f = delta and f = z [computed; four fields, not a proof for all fields; the exploration had only the structural validation].";
        return new Result(all && vIsTT && discriminating >= 1 && linkFailures == 0 && linkVectors > 0, detail, linkVectors, linkEntries, linkFailures);
    }
}
