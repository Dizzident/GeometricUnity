using System.Numerics;
using P665;
using P666;
using P667;

namespace P670;

/// <summary>The smallest closed sector containing spin two with a finite-dimensional polarisation space (side T):
///   F = Sym^2(W), W = ker k (contravariant transverse polarisations), F restricted to so(3) = D_0 + D_2.
///   M in Hom_so(3)(F, V)  &lt;-&gt;  (u, v) = (M(delta), M(z)) in U_0 + U_2,  z = diag(1,1,-2).
/// gl(3) acts on F by F(X) y = X y + y X^t. M(y) for traceless y is obtained from v through the so(3) action
/// M(F(K) y) = rho(K) M(y). The coupling (the part of the extra term that is not a multiple of A_nu and A_I):
///   (X_0 M)(f) = sum_a sigma(theta^a) M(e_a f + f e_a^t),  a over the five traceless spatial symmetric frame directions.
/// Forms: X02[i, n] = G(T0_i, (X_0 M_n)(delta)) L02, X22[m, n] = G(T2_m, (X_0 M_n)(z) from v) L22,
///        X20[m, i] = G(T2_m, (X_0 M_i)(z) from u) L20, all integers.</summary>
public sealed class Sym2
{
    const int NAX = Cl.NAX, NM = Cl.NM;
    public readonly long[][,] X02 = new long[4][,], X20 = new long[4][,], X22 = new long[4][,];
    public long L02, L20, L22;
    public long Closure02, Closure22, Closure20, Cross, WordFailures; public bool ConventionOk, RepOk, TracelessProjectionIsRep; public string RepDefect = "", TraceParts = "";
    public int[] Axes = { 4, 5, 7, 10, 11 };
    public int SchurPairs, SchurFailures;
    public readonly int[][] Words = { Array.Empty<int>(), new[] { 1 }, new[] { 2 }, new[] { 1, 2 }, new[] { 1, 2, 0 } };   // generators applied in the listed order

    static Q[,] Mul(Q[,] a, Q[,] b) { var r = new Q[3, 3]; for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) { Q s = Q.Zero; for (int k = 0; k < 3; k++) s += a[i, k] * b[k, j]; r[i, j] = s; } return r; }
    static Q[,] Add(Q[,] a, Q[,] b, Q f) { var r = new Q[3, 3]; for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) r[i, j] = a[i, j] + f * b[i, j]; return r; }
    static Q[,] Tp(Q[,] a) { var r = new Q[3, 3]; for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) r[i, j] = a[j, i]; return r; }
    static Q Trc(Q[,] a) => a[0, 0] + a[1, 1] + a[2, 2];
    public static Q[,] Act(Q[,] x, Q[,] y) => Add(Mul(x, y), Mul(y, Tp(x)), Q.One);
    static Q[] Vec6(Q[,] y) => new[] { y[0, 0], y[1, 1], y[2, 2], y[0, 1], y[0, 2], y[1, 2] };
    static bool IsZero3(Q[,] a) { foreach (var x in a) if (!x.IsZero) return false; return true; }
    static Q[,] Delta() { var d = new Q[3, 3]; for (int i = 0; i < 3; i++) d[i, i] = 1; return d; }
    static Q[,] Elem(int i, int j) { var d = new Q[3, 3]; d[i, j] = 1; return d; }
    static Q[,] TracelessPart(Q[,] y) => Add(y, Delta(), -Trc(y) / 3);

    public Sym2(MultSpace ms0, MultSpace ms2, Cl cl, int schurMaxDeg)
    {
        var geo = ms2.Geo; if (geo.Side != "T") throw new InvalidOperationException("side T only");
        // generators of so(3) on the axes e_0, e_1, e_2 must act as E_ij - E_ji
        (int, int)[] ij = { (0, 1), (0, 2), (1, 2) }; int[] ks = { 0, 1, 3 }; var k3 = new Q[3][,]; ConventionOk = true;
        for (int q = 0; q < 3; q++) { k3[q] = Add(Elem(ij[q].Item1, ij[q].Item2), Elem(ij[q].Item2, ij[q].Item1), -Q.One); for (int c = 0; c < 3; c++) for (int b = 0; b < 3; b++) if (geo.K[ks[q]][c, b] != k3[q][c, b]) ConventionOk = false; }
        var z = new Q[3, 3]; z[0, 0] = 1; z[1, 1] = 1; z[2, 2] = -2; var delta = Delta();
        Q[,] WordOn(int[] w, Q[,] y) { foreach (int q in w) y = Act(k3[q], y); return y; }
        var wb = Words.Select(w => Vec6(WordOn(w, z))).ToList();
        Q[] Coef(Q[,] y) => Lin.Coordinates(wb, Vec6(y)) ?? throw new InvalidOperationException("tensor not in the span of the words");
        // representation checks on the 6-dimensional space Sym^2(W) and on its traceless part
        {
            var gens = new List<Q[,]>(); for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) gens.Add(Elem(i, j));
            var basis6 = new List<Q[,]>(); for (int i = 0; i < 3; i++) for (int j = i; j < 3; j++) basis6.Add(i == j ? Elem(i, i) : Add(Elem(i, j), Elem(j, i), Q.One));
            RepOk = true; TracelessProjectionIsRep = true;
            foreach (var x in gens) foreach (var y in gens)
                {
                    var xy = Add(Mul(x, y), Mul(y, x), -Q.One);
                    foreach (var f in basis6)
                    {
                        var lhs = Add(Act(x, Act(y, f)), Act(y, Act(x, f)), -Q.One); if (!IsZero3(Add(lhs, Act(xy, f), -Q.One))) RepOk = false;
                    }
                }
            // traceless projection F~(X) y = (X y + y X^t)_traceless on traceless y, for the SYMMETRIC spatial generators
            var sym = new List<(string, Q[,])>(); for (int i = 0; i < 3; i++) for (int j = i; j < 3; j++) sym.Add(($"S{i}{j}", i == j ? Elem(i, i) : Add(Elem(i, j), Elem(j, i), Q.One)));
            var tl = new List<Q[,]> { z, Add(Elem(0, 0), Elem(1, 1), -Q.One), Add(Elem(0, 1), Elem(1, 0), Q.One), Add(Elem(0, 2), Elem(2, 0), Q.One), Add(Elem(1, 2), Elem(2, 1), Q.One) };
            Q[,] Ft(Q[,] x, Q[,] y) => TracelessPart(Act(x, y));
            foreach (var (nx, x) in sym) foreach (var (ny, y) in sym)
                {
                    var xy = Add(Mul(x, y), Mul(y, x), -Q.One);
                    foreach (var f in tl)
                    {
                        var d = Add(Add(Ft(x, Ft(y, f)), Ft(y, Ft(x, f)), -Q.One), Ft(xy, f), -Q.One);
                        if (!IsZero3(d)) { TracelessProjectionIsRep = false; if (RepDefect == "") RepDefect = $"[F~({nx}),F~({ny})] - F~([{nx},{ny}]) on a traceless tensor has entries ({string.Join(",", Vec6(d).Select(v => v.ToString()))})"; }
                    }
                }
        }
        // frame directions
        var ea = new Dictionary<int, Q[,]>();
        foreach (int a in Axes)
        {
            var m4 = geo.M4(a); var e = new Q[3, 3]; for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) e[i, j] = m4[i, j];
            for (int i = 0; i < 4; i++) if (!m4[3, i].IsZero || !m4[i, 3].IsZero) throw new InvalidOperationException("axis is not spatial");
            if (!Trc(e).IsZero || !IsZero3(Add(e, Tp(e), -Q.One))) throw new InvalidOperationException("axis is not traceless symmetric");
            ea[a] = e;
        }
        var c02 = new List<(int a, Q[] c)>(); var c22 = new List<(int a, Q[] c)>(); var c20 = new List<(int a, Q c)>(); var tp = new List<string>();
        foreach (int a in Axes)
        {
            var g = (Q)geo.G[a];
            c02.Add((a, Coef(ea[a]).Select(x => x * 2 / g).ToArray()));
            var w = Act(ea[a], z); var ca = Trc(w) / 3; var ya = Add(w, delta, -ca);
            if (!ca.IsZero) { c20.Add((a, ca / g)); tp.Add($"{geo.Names[a]}: {ca}"); }
            if (!IsZero3(ya)) c22.Add((a, Coef(ya).Select(x => x / g).ToArray()));
        }
        TraceParts = string.Join(", ", tp);
        static long Lcd(IEnumerable<Q> qs) { BigInteger d = BigInteger.One; foreach (var q in qs) d = d * q.D / BigInteger.GreatestCommonDivisor(d, q.D); return (long)d; }
        L02 = Lcd(c02.SelectMany(t => t.c)); L22 = Lcd(c22.SelectMany(t => t.c)); L20 = Lcd(c20.Select(t => t.c));
        for (int s = 0; s < 4; s++) { X02[s] = new long[ms0.SecIdx[s].Length, ms2.SecIdx[s].Length]; X20[s] = new long[ms2.SecIdx[s].Length, ms0.SecIdx[s].Length]; X22[s] = new long[ms2.SecIdx[s].Length, ms2.SecIdx[s].Length]; }
        long lg = FormBuilder.LcmGram(geo);
        // redundant words for the test that every basis vector of U_2 generates a copy of D_2 with the stated intertwiner
        int[][] extraWords = { new[] { 1, 1 }, new[] { 2, 2 }, new[] { 2, 1 }, new[] { 1, 0 } };
        var extraCoef = extraWords.Select(w => Coef(WordOn(w, z))).ToArray();
        long extraDen = Lcd(extraCoef.SelectMany(c => c));
        long cl02 = 0, cl22 = 0, cl20 = 0, cross = 0, wordFail = 0;
        int n2 = ms2.T.Count, n0 = ms0.T.Count;
        var schurSel = Enumerable.Range(0, n2).Where(n => ms2.Deg[n] <= schurMaxDeg).ToArray(); var schurPos = new Dictionary<int, int>(); for (int q = 0; q < schurSel.Length; q++) schurPos[schurSel[q]] = q;
        // orthogonal basis of the traceless symmetric tensors and its squared norms tr(y^2)
        var orth = new (Q[] c, Q norm)[] { (Coef(z), 6), (Coef(Add(Elem(0, 0), Elem(1, 1), -Q.One)), 2), (Coef(Add(Elem(0, 1), Elem(1, 0), Q.One)), 2), (Coef(Add(Elem(0, 2), Elem(2, 0), Q.One)), 2), (Coef(Add(Elem(1, 2), Elem(2, 1), Q.One)), 2) };
        var schurVecs = new Dictionary<int, Q>[schurSel.Length][];
        Parallel.For(0, n2, Report.PO, () => (b: new Buf(), w1: new Buf(), w2: new Buf(), tot: new Buf(), up: new Buf(), wk: new Buf()), (n, _, st) =>
        {
            var tn = ms2.T[n]; int sn = ms2.Sector[n], ln = ms2.Local[n];
            var v0 = new Dictionary<int, Int128>(); for (int t = 0; t < tn.Idx.Length; t++) v0[tn.Idx[t]] = tn.Val[t];
            Dictionary<int, Int128> Word(int[] w) { var v = v0; foreach (int q in w) v = ms2.Kstab[q].Apply(v, st.wk); return v; }
            var r = Words.Select(Word).ToArray();
            // well-definedness
            for (int e = 0; e < extraWords.Length; e++)
            {
                var lhs = Word(extraWords[e]); var acc = new Dictionary<int, Int128>();
                foreach (var (i, x) in lhs) acc[i] = x * extraDen;
                for (int j = 0; j < 5; j++) { var f = extraCoef[e][j] * (Q)extraDen; if (f.IsZero) continue; long fl = (long)f.N; foreach (var (i, x) in r[j]) acc[i] = (acc.TryGetValue(i, out var o) ? o : 0) - x * fl; }
                if (acc.Values.Any(x => x != 0)) Interlocked.Increment(ref wordFail);
            }
            if (schurPos.TryGetValue(n, out int sp))
            {
                var arr = new Dictionary<int, Q>[orth.Length];
                for (int y = 0; y < orth.Length; y++) { var d = new Dictionary<int, Q>(); for (int j = 0; j < 5; j++) { if (orth[y].c[j].IsZero) continue; foreach (var (i, x) in r[j]) d[i] = (d.TryGetValue(i, out var o) ? o : Q.Zero) + orth[y].c[j] * new Q((BigInteger)x, 1); } arr[y] = d; }
                schurVecs[sp] = arr;
            }
            void Emit(List<(int a, Q[] c)> terms, long den)
            {
                foreach (var (a, c) in terms) for (int j = 0; j < 5; j++) { var f = c[j] * (Q)den; if (f.IsZero) continue; long fl = (long)f.N; foreach (var (i, x) in r[j]) Tilde.S(cl, a, i, x * fl, st.b); }
            }
            void Pair(MultSpace target, long[][,] dest, ref long clFail)
            {
                st.up.Clear(); foreach (int row in st.b.Touched) { var y = st.b.A[row]; if (y != 0) st.up.Add(row, y * (lg / geo.G[row / NM])); }
                if (!target.Contains(st.up, st.w1, st.w2, st.tot)) Interlocked.Increment(ref clFail);
                st.up.Clear();
                var acc = new Dictionary<int, Int128>();
                foreach (int row in st.b.Touched) { var y = st.b.A[row]; if (y == 0) continue; Int128 yp = y * cl.PnU[row % NM]; for (int q = target.RowStart[row]; q < target.RowStart[row + 1]; q++) { int i = target.RowInv[q]; acc[i] = (acc.TryGetValue(i, out var o) ? o : 0) + target.RowVal[q] * yp; } }
                st.b.Clear();
                foreach (var (i, x) in acc) { if (x == 0) continue; if (target.Sector[i] != sn) { Interlocked.Increment(ref cross); continue; } dest[sn][target.Local[i], ln] = checked((long)x); }
            }
            Emit(c02, L02); Pair(ms0, X02, ref cl02);
            Emit(c22, L22); Pair(ms2, X22, ref cl22);
            return st;
        }, _ => { });
        Parallel.For(0, n0, Report.PO, () => (b: new Buf(), w1: new Buf(), w2: new Buf(), tot: new Buf(), up: new Buf()), (n, _, st) =>
        {
            var tn = ms0.T[n]; int sn = ms0.Sector[n], ln = ms0.Local[n];
            foreach (var (a, c) in c20) { long fl = (long)(c * (Q)L20).N; for (int t = 0; t < tn.Idx.Length; t++) Tilde.S(cl, a, tn.Idx[t], (Int128)tn.Val[t] * fl, st.b); }
            st.up.Clear(); foreach (int row in st.b.Touched) { var y = st.b.A[row]; if (y != 0) st.up.Add(row, y * (lg / geo.G[row / NM])); }
            if (!ms2.Contains(st.up, st.w1, st.w2, st.tot)) Interlocked.Increment(ref cl20);
            st.up.Clear();
            var acc = new Dictionary<int, Int128>();
            foreach (int row in st.b.Touched) { var y = st.b.A[row]; if (y == 0) continue; Int128 yp = y * cl.PnU[row % NM]; for (int q = ms2.RowStart[row]; q < ms2.RowStart[row + 1]; q++) { int i = ms2.RowInv[q]; acc[i] = (acc.TryGetValue(i, out var o) ? o : 0) + ms2.RowVal[q] * yp; } }
            st.b.Clear();
            foreach (var (i, x) in acc) { if (x == 0) continue; if (ms2.Sector[i] != sn) { Interlocked.Increment(ref cross); continue; } X20[sn][ms2.Local[i], ln] = checked((long)x); }
            return st;
        }, _ => { });
        Closure02 = cl02; Closure22 = cl22; Closure20 = cl20; Cross = cross; WordFailures = wordFail;
        // Schur: sum_i G(M(y_i) n, M(y_i) n') / |y_i|^2 = (5/6) G(T_n, T_n')
        Q GForm(Dictionary<int, Q> u, Dictionary<int, Q> w) { Q s = Q.Zero; foreach (var (i, x) in u) if (w.TryGetValue(i, out var y)) s += x * y * (Q)cl.GUp(i, true); return s; }
        for (int p = 0; p < schurSel.Length; p++)
            for (int q = 0; q <= p; q++)
            {
                Q lhs = Q.Zero; for (int y = 0; y < orth.Length; y++) lhs += GForm(schurVecs[p][y], schurVecs[q][y]) / orth[y].norm;
                Q g = GForm(schurVecs[p][0], schurVecs[q][0]);        // y_0 = z : M(z) n = T_n
                SchurPairs++; if (lhs != g * Q.F(5, 6)) SchurFailures++;
            }
    }
    public long Count(long[][,] x, int s) { long c = 0; foreach (long v in x[s]) if (v != 0) c++; return c; }
}
