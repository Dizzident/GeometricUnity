// Phase678 - one geometry run (any coefficient ring) and everything extracted from it: Ricci blocks, the
// displacement identity on the computed curvature, the Laplacian tests, the checks on the base charts.
using System.Diagnostics;
using P665;

namespace P678;

public sealed class Out<T> where T : IR<T>
{
    public string Label = ""; public int[] Eta = Array.Empty<int>(); public int Chart; public bool Slice; public double Seconds;
    public bool InverseVerified, FrameOrthogonal, RiemannSymmetries, BaseConnectionIsLeviCivita, BaseCurvatureIsK;
    public T CH = default!, C1 = default!, C9 = default!, Scal = default!;
    public bool BlockScalar, HOffZero, MixedZero;
    public T[] HDiag = Array.Empty<T>(); public T VerticalTrace = default!;
    public T[] Gram = Array.Empty<T>(), GramInv = Array.Empty<T>(); public T[,] G0 = new T[0, 0];
    public bool E3aDone, E3aOk; public int E3aLegs; public bool EinsteinFrameDiagonal;
    public T[] EinsteinMixedDiag = Array.Empty<T>(), RicMixedDiag = Array.Empty<T>();
    public readonly List<(string name, T val, T exp, bool ok)> Lap = new();
    public object? Extra;
    public bool LapAllOk => Lap.All(x => x.ok);
}

public static class An
{
    const int n = 4, N = 14;
    static T Qc<T>(long a, long b = 1) where T : IR<T> => T.Of(Q.F(a, b));

    public static Out<T> Run<T>(string label, Par<T> par, bool slice, bool frame, bool lap, Func<Geo<T>, Dictionary<int, T>[,], object?>? extra = null) where T : IR<T>
    {
        var sw = Stopwatch.StartNew();
        var geo = new Geo<T>(par, frame); T one = Qc<T>(1), zero = default!;
        var o = new Out<T> { Label = label, Eta = par.Eta, Chart = par.Chart, Slice = slice, InverseVerified = geo.InverseVerified, FrameOrthogonal = geo.FrameOrthogonal, Scal = geo.Scal, Gram = geo.Gram, GramInv = geo.GramInv, G0 = geo.G0 };

        // ---- the base chart: the stated coefficients are the Levi-Civita connection of the chart metric to the order used, with curvature K
        {
            var x2 = new Jet<T>(); for (int i = 0; i < n; i++) x2 += (geo.X[i] * geo.X[i]).Scale(Qc<T>(par.Eta[i]));
            var gm = new Jet<T>[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
                    gm[i, j] = par.Chart == 1
                        ? (i == j ? (Jet<T>.Const(one) - x2.Scale(Qc<T>(1, 2) * par.K)).Scale(Qc<T>(par.Eta[i])) : new Jet<T>())
                        : (i == j ? Jet<T>.Const(Qc<T>(par.Eta[i])) : new Jet<T>()) + (geo.X[i] * geo.X[j]).Scale(Qc<T>(par.Eta[i] * par.Eta[j]) * par.K);
            bool lc = true, curv = true;
            for (int s = 0; s < n; s++) for (int m = 0; m < n; m++) for (int nn = 0; nn < n; nn++)
                    {
                        // nabla_s g_mn = d_s g_mn - Gam^r_sm g_rn - Gam^r_sn g_mr : value and first derivatives at 0
                        var acc = new Jet<T>();
                        for (int r = 0; r < n; r++) acc += geo.Gam(r, s, m) * gm[r, nn] + geo.Gam(r, s, nn) * gm[m, r];
                        if (!(gm[m, nn].D1(s) - acc.Value).IsZero) lc = false;
                        for (int t = 0; t < n; t++) if (!(gm[m, nn].D2(s, t) - acc.D1(t)).IsZero) lc = false;
                        for (int r = 0; r < n; r++) if (!(geo.Gam(r, s, m) - geo.Gam(r, m, s)).IsZeroJet) lc = false;
                    }
            for (int r = 0; r < n; r++) for (int s = 0; s < n; s++) for (int m = 0; m < n; m++) for (int nn = 0; nn < n; nn++)
                        {
                            // R^r_{s m n}(0) = d_m Gam^r_{n s} - d_n Gam^r_{m s}  (the connection vanishes at the origin)
                            T v = geo.Gam(r, nn, s).D1(m) - geo.Gam(r, m, s).D1(nn);
                            T e = zero; if (r == m && nn == s) e += Qc<T>(par.Eta[s]) * par.K; if (r == nn && m == s) e -= Qc<T>(par.Eta[s]) * par.K;
                            if (!(v - e).IsZero) curv = false;
                        }
            o.BaseConnectionIsLeviCivita = lc; o.BaseCurvatureIsK = curv;
        }

        // ---- Ricci: blocks
        var R = geo.RicUp;
        o.HDiag = Enumerable.Range(0, n).Select(i => R[i, i]).ToArray();
        o.HOffZero = true; o.MixedZero = true;
        for (int i = 0; i < n; i++) for (int A = 0; A < N; A++) { if (A == i) continue; if (A < n) { if (!R[i, A].IsZero) o.HOffZero = false; } else if (!R[i, A].IsZero || !R[A, i].IsZero) o.MixedZero = false; }
        { T vt = zero; for (int A = n; A < N; A++) vt += R[A, A]; o.VerticalTrace = vt; }
        o.CH = R[0, 0]; int k01 = n + Geo<T>.PairIndex(0, 1); o.C9 = R[k01, k01];
        { T s = zero; int k00 = n + Geo<T>.PairIndex(0, 0); for (int B = 0; B < N; B++) if (!geo.Frame[B, 13].IsZero) s += R[k00, B] * geo.Frame[B, 13]; o.C1 = par.Dinv[0] * s; }
        o.BlockScalar = true;
        for (int a = 0; a < N; a++)
        {
            T c = a < n ? o.CH : a < 13 ? o.C9 : o.C1;
            for (int A = 0; A < N; A++) { T s = zero; for (int B = 0; B < N; B++) if (!geo.Frame[B, a].IsZero && !R[A, B].IsZero) s += R[A, B] * geo.Frame[B, a]; if (!(s - c * geo.Frame[A, a]).IsZero) o.BlockScalar = false; }
        }

        // ---- the displacement identity on the computed curvature: E3A(F_B)_j = -(Ric - R g/2)_j^k Gamma_k
        if (frame)
        {
            o.RiemannSymmetries = geo.RiemannSymmetriesVerified;
            var F = Cl<T>.CurvatureForm(geo); bool ok = true, diag = true; T halfR = Qc<T>(1, 2) * geo.Scal; o.EinsteinMixedDiag = new T[N]; o.RicMixedDiag = Enumerable.Range(0, N).Select(a => geo.RicFrame[a, a] * geo.GramInv[a]).ToArray();
            for (int j = 0; j < N; j++)
            {
                var got = Cl<T>.E3A(geo, F, j); var exp = new Dictionary<int, T>();
                for (int k = 0; k < N; k++)
                {
                    T ein = geo.RicFrame[j, k]; if (j == k) ein -= halfR * geo.Gram[j]; else if (!ein.IsZero) diag = false;
                    if (j == k) o.EinsteinMixedDiag[j] = ein * geo.GramInv[j];
                    T c = -(ein * geo.GramInv[k]) * (par.Mutate == 3 && j == 0 ? Qc<T>(2) : one); if (!c.IsZero) exp[1 << k] = c;
                }
                if (!Cl<T>.Same(got, exp)) ok = false;
            }
            o.E3aDone = true; o.E3aOk = ok; o.E3aLegs = N; o.EinsteinFrameDiagonal = diag;
            if (extra != null) o.Extra = extra(geo, F);
        }

        // ---- the Laplace-Beltrami operator on test functions
        if (lap)
        {
            T K = par.K; int detEta = par.Eta.Aggregate(1, (x, y) => x * y);
            var x2 = new Jet<T>(); for (int i = 0; i < n; i++) x2 += (geo.X[i] * geo.X[i]).Scale(Qc<T>(par.Eta[i]));
            var J1 = Jet<T>.Const(one);
            var detg = geo.Det4(geo.G);
            // D = det g / det(section): chart 2: det(section)/det(eta) = 1 + K x.x ; chart 1: (1 + K x.x/4)^-8
            var D = (par.Chart == 2 ? detg * (J1 - x2.Scale(K)) : detg * (J1 + x2.Scale(Qc<T>(2) * K))).Scale(Qc<T>(detEta));
            // tr(section^-1 g): chart 2: section^-1 = eta - K x x^T ; chart 1: eta (1 + K x.x/2)
            var trEta = new Jet<T>(); for (int i = 0; i < n; i++) trEta += geo.G[i, i].Scale(Qc<T>(par.Eta[i]));
            Jet<T> trg;
            if (par.Chart == 2) { var xgx = new Jet<T>(); for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) xgx += geo.X[i] * geo.X[j] * geo.G[i, j]; trg = trEta - xgx.Scale(K); }
            else trg = (J1 + x2.Scale(Qc<T>(1, 2) * K)) * trEta;
            var Y5 = J1 - x2.Scale(Qc<T>(1, 2) * K);
            T D0 = Qc<T>(detEta); for (int i = 0; i < n; i++) D0 *= par.D[i];
            T trinv = zero; for (int i = 0; i < n; i++) trinv += Qc<T>(par.Eta[i]) * par.Dinv[i];
            void Test(string name, Jet<T> psi, T exp) { var v = geo.Laplace(psi); o.Lap.Add((name, v, exp, (v - exp).IsZero)); }
            // an arbitrary 2-jet in x with fixed rational coefficients
            var c1 = new[] { Q.F(2, 7), Q.F(-3, 5), Q.F(5, 3), Q.F(1, 11) }; var c2 = new Q[n, n]; int cnt = 0;
            for (int i = 0; i < n; i++) for (int j = i; j < n; j++) { c2[i, j] = Q.F(3 + 2 * cnt, 1 + (cnt * cnt + cnt) % 7) * (cnt % 3 == 1 ? -1 : 1); cnt++; }
            Q c0 = Q.F(3, 2); var Yg = Jet<T>.Const(T.Of(c0));
            for (int i = 0; i < n; i++) Yg += geo.X[i].Scale(T.Of(c1[i]));
            for (int i = 0; i < n; i++) for (int j = i; j < n; j++) Yg += (geo.X[i] * geo.X[j]).Scale(T.Of(c2[i, j]));
            T hessG = zero; for (int a = 0; a < n; a++) hessG += T.Of((Q)2 * c2[a, a]) * par.Dinv[a];
            var Dp = J1; T D0p = one;
            for (int p = 1; p <= 3; p++)
            {
                Dp *= D; D0p *= D0; T fib = Qc<T>(-(4 * p * p + 2 * p)) * par.W * par.Linv * D0p;
                Test($"1 * D^{p}", Dp, fib);
                Test($"Y5 * D^{p}", Y5 * Dp, fib - K * trinv * D0p);
                Test($"x1 * D^{p}", geo.X[1] * Dp, zero);
                if (p <= 2) Test($"(generic 2-jet in x) * D^{p}", Yg * Dp, T.Of(c0) * fib + hessG * D0p);
                if (p == 1)
                {
                    Test("(x0^2 - x1^2) * D", (geo.X[0] * geo.X[0] - geo.X[1] * geo.X[1]) * Dp, Qc<T>(2) * (par.Dinv[0] - par.Dinv[1]) * D0);
                    if (par.Eta.All(e => e == 1))
                        for (int ell = 0; ell <= 6; ell++)
                        {
                            // exact 2-jet of the degree-ell harmonic Re(sqrt(K) X_5 + i sqrt(K) X_1)^ell on the sphere, value 1 at the pole
                            var Yl = J1 - x2.Scale(Qc<T>(ell, 2) * K) - (geo.X[1] * geo.X[1]).Scale(Qc<T>(ell * (ell - 1) / 2) * K);
                            Test($"Y_ell({ell}) * D", Yl * Dp, fib - K * (Qc<T>(ell) * trinv + Qc<T>(ell * (ell - 1)) * par.Dinv[1]) * D0);
                        }
                }
            }
            if (slice)
            {
                T s = par.D[0]; T ft = s * (Qc<T>(9) - Qc<T>(3) * par.W) * par.Linv;
                Test("1 * tr(section^-1 g)", trg, ft);
                Test("Y5 * tr(section^-1 g)", Y5 * trg, ft - K * trinv * Qc<T>(4) * s);
            }
        }
        o.Seconds = sw.Elapsed.TotalSeconds;
        return o;
    }
}
