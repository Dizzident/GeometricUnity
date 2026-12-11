using System.Numerics;
using P665;
using P666;
using P667;

namespace P670;

/// <summary>The transverse-traceless degree-one vector v_TT = sum_{a,b&lt;3} z_ab theta^a (x) Gamma^b, z = diag(1,1,-2),
/// inside the diagonal block of U_2, sector (k,P+), side T; exact rational arithmetic.
/// Leading order in 1/c elimination of Clifford degree two from the degree-one equation:
///   rho (H - cG)_11 - sum_mu Q_mu / (mu - c),  Q_mu = D_12 R_mu D_21, R_mu = (projector on the H-eigenvalue mu in degree 2) G_22^-1,
///   Q_mu = - s~^2 [ss] + omega^2 [oo] + [cc] + s~ [s] + i omega [o] - i s~ omega [so].</summary>
public sealed class TTMode
{
    public bool InSpace, Deg1OnlyToDeg2, HookEigen, RSymmetric, SpectrumDeg1, SpectrumDeg2;
    public int Dim1, Dim2, Dim5, Dim1Even, Dim1Odd; public int[] Deg2Neighbours = Array.Empty<int>(), T3Classes = Array.Empty<int>(); public int NonZeroCoefficients;
    public Q GNorm; public int MultMinus48, MultPlus48;
    public Q[] Mus = { Q.F(-56, 3), Q.F(112, 3), 224 }; public int[] Mult2 = new int[3];
    public Dictionary<string, Q[]> Diag = new();          // name -> value on each mu, divided by G(v_TT, v_TT)
    public Dictionary<string, bool[]> OffDiag = new();    // name -> couples v_TT to the G-orthogonal complement of degree one
    public Dictionary<string, Q[]> Image = new();         // operator -> G-norm^2 of the image component in each H-eigenspace / G_TT
    public bool AnuNonZero;

    public TTMode(Sec s, MultSpace ms)
    {
        const int NM = Cl.NM;
        var i1 = s.Sel(i => s.Deg[i] == 1); var i2 = s.Sel(i => s.Deg[i] == 2); var i5 = s.Sel(i => s.Deg[i] == 5);
        Dim1 = i1.Length; Dim2 = i2.Length; Dim5 = i5.Length; Dim1Even = i1.Count(i => s.T3[i] == 0); Dim1Odd = Dim1 - Dim1Even;
        // v_TT in upper components: theta^a (x) Gamma^b = g^aa theta_a (x) g^bb Gamma_b ; spatial Gram entries are -1, so the product is +1
        var target = new Dictionary<int, Q>(); int[] zz = { 1, 1, -2 };
        for (int a = 0; a < 3; a++) target[a * NM + (1 << a)] = (Q)zz[a] / ((Q)ms.Geo.G[a] * (Q)ms.Geo.G[a]);
        var rowsSet = new SortedSet<int>(target.Keys); foreach (int i in i1) foreach (int ix in ms.T[s.Glob[i]].Idx) rowsSet.Add(ix);
        var rows = rowsSet.ToArray(); var pos = new Dictionary<int, int>(); for (int q = 0; q < rows.Length; q++) pos[rows[q]] = q;
        var basis = i1.Select(i => { var v = new Q[rows.Length]; var t = ms.T[s.Glob[i]]; for (int q = 0; q < t.Idx.Length; q++) v[pos[t.Idx[q]]] = t.Val[q]; return v; }).ToList();
        var tv = new Q[rows.Length]; foreach (var (ix, x) in target) tv[pos[ix]] = x;
        var c = Lin.Coordinates(basis, tv); InSpace = c != null; if (c == null) return;
        NonZeroCoefficients = c.Count(x => !x.IsZero); T3Classes = Enumerable.Range(0, Dim1).Where(q => !c[q].IsZero).Select(q => s.T3[i1[q]]).Distinct().OrderBy(x => x).ToArray();
        Q[,] M(long[,] m, int[] r, int[] cc, Q den) { var x = new Q[r.Length, cc.Length]; for (int a = 0; a < r.Length; a++) for (int b = 0; b < cc.Length; b++) x[a, b] = new Q(m[r[a], cc[b]], 1) / den; return x; }
        var g11 = M(s.G, i1, i1, 1); var h11 = M(s.Hn, i1, i1, 3); var g22 = M(s.G, i2, i2, 1); var h22 = M(s.Hn, i2, i2, 3);
        var a12 = M(s.An, i1, i2, s.Ad); var b12 = M(s.Bn, i1, i2, s.Bd); var c12 = M(s.Csn, i1, i2, s.Csd);
        Deg1OnlyToDeg2 = true;
        foreach (var x in new[] { s.An, s.AIn, s.Bn, s.Csn }) foreach (int i in i1) for (int j = 0; j < s.N; j++) if (x[i, j] != 0 && s.Deg[j] != 2) Deg1OnlyToDeg2 = false;
        var nb = new SortedSet<int>(); foreach (var x in new[] { s.An, s.AIn, s.Bn, s.Csn }) foreach (int i in i2) for (int j = 0; j < s.N; j++) if (x[i, j] != 0) nb.Add(s.Deg[j]);
        Deg2Neighbours = nb.ToArray();
        var g11i = Lin.Inverse(g11); var g22i = Lin.Inverse(g22); var e1 = Lin.Mul(g11i, h11); var e2 = Lin.Mul(g22i, h22);
        Q[,] Shift(Q[,] m, Q mu) { int n = m.GetLength(0); var r = (Q[,])m.Clone(); for (int i = 0; i < n; i++) r[i, i] -= mu; return r; }
        Q[,] Scale(Q[,] m, Q f) { var r = (Q[,])m.Clone(); for (int i = 0; i < r.GetLength(0); i++) for (int j = 0; j < r.GetLength(1); j++) r[i, j] *= f; return r; }
        SpectrumDeg1 = Lin.IsZero(Lin.Mul(Shift(e1, -48), Shift(e1, 48)));
        var tr1 = Lin.Tr(e1); MultPlus48 = (int)((tr1 / 48 + Dim1) / 2).N; MultMinus48 = Dim1 - MultPlus48;
        SpectrumDeg2 = Lin.IsZero(Lin.Mul(Lin.Mul(Shift(e2, Mus[0]), Shift(e2, Mus[1])), Shift(e2, Mus[2])));
        var pm = new Q[3][,];
        for (int m = 0; m < 3; m++)
        {
            Q[,]? x = null;
            for (int n = 0; n < 3; n++) { if (n == m) continue; var f = Scale(Shift(e2, Mus[n]), Q.One / (Mus[m] - Mus[n])); x = x == null ? f : Lin.Mul(x, f); }
            pm[m] = x!; Mult2[m] = (int)Lin.Tr(x!).N;
        }
        Q[,] Col(Q[] v) { var r = new Q[v.Length, 1]; for (int i = 0; i < v.Length; i++) r[i, 0] = v[i]; return r; }
        var cv = Col(c); var cvt = Lin.Transpose(cv);
        HookEigen = Lin.IsZero(Lin.Mul(Shift(e1, -48), cv));
        GNorm = Lin.Mul(Lin.Mul(cvt, g11), cv)[0, 0];
        foreach (var (nm, x, sgn) in new[] { ("A_nu", a12, -1), ("B", b12, -1), ("C_s", c12, 1) })
        {
            var img = Scale(Lin.Mul(g22i, Lin.Mul(Lin.Transpose(x), cv)), sgn);      // (X v)_2 as an endomorphism image; antisymmetric forms: X_21 = - X_12^t
            Image[nm] = Enumerable.Range(0, 3).Select(m => { var pi = Lin.Mul(pm[m], img); return Lin.Mul(Lin.Mul(Lin.Transpose(pi), g22), pi)[0, 0] / GNorm; }).ToArray();
            if (nm == "A_nu") AnuNonZero = !Lin.IsZero(img);
        }
        RSymmetric = true;
        string[] names = { "ss", "oo", "cc", "s", "o", "so" }; foreach (var nm in names) { Diag[nm] = new Q[3]; OffDiag[nm] = new bool[3]; }
        var at = Lin.Transpose(a12); var bt = Lin.Transpose(b12); var ct = Lin.Transpose(c12);
        for (int m = 0; m < 3; m++)
        {
            var r = Lin.Mul(pm[m], g22i); if (!Lin.IsZero(Lin.Sub(r, Lin.Transpose(r)))) RSymmetric = false;
            Q[,] P3(Q[,] l, Q[,] rt) => Lin.Mul(Lin.Mul(l, r), rt);
            var terms = new Dictionary<string, Q[,]>
            {
                ["ss"] = P3(a12, at), ["oo"] = P3(b12, bt), ["cc"] = P3(c12, ct),
                ["s"] = Lin.Sub(P3(a12, ct), P3(c12, at)), ["o"] = Lin.Sub(P3(b12, ct), P3(c12, bt)), ["so"] = Lin.Sub(P3(a12, bt), Scale(P3(b12, at), -1)),
            };
            foreach (var nm in names)
            {
                var mc = Lin.Mul(terms[nm], cv); var d = Lin.Mul(cvt, mc)[0, 0] / GNorm; Diag[nm][m] = d;
                var gc = Lin.Mul(g11, cv); bool off = false; for (int i = 0; i < Dim1; i++) if (!(mc[i, 0] - gc[i, 0] * d).IsZero) off = true;
                OffDiag[nm][m] = off;
            }
        }
    }
}
