namespace P669;

/// <summary>Part C: the literal odd extension of the first-order action against the draft's printed fermionic
/// structure. Exact Grassmann engine at n = 4 and 6; closed formulas at n = 14.</summary>
public static class PartC
{
    public static Q[][,] ZeroT(Engine e) => Enumerable.Range(0, e.Nv).Select(_ => new Q[e.Ns, e.Ns]).ToArray();

    public static (Q[][,] t, Q[] tl, Q[] u) RandBackground(Engine e, int seed)
    {
        var rnd = new Lcg(seed);
        var t = ZeroT(e);
        for (int j = 0; j < e.Nv; j++) for (int i = 0; i < e.Ns; i++) for (int k = 0; k < e.Ns; k++) t[j][i, k] = rnd.Next(-2, 2);
        var tl = new Q[e.Nv];
        for (int j = 0; j < e.Nv; j++) tl[j] = rnd.Next(-2, 2);
        return (t, tl, RandU(e, rnd));
    }

    public static Q[] RandU(Engine e, Lcg rnd)
    {
        var u = new Q[e.Nv];
        for (int j = 0; j < e.Nv; j++) { int v = rnd.Next(1, 4); u[j] = rnd.Next(0, 1) == 1 ? v : -v; }
        return u;
    }

    public static Q[][,] GammaBackground(Engine e, Q x0)
    {
        var t = ZeroT(e);
        for (int j = 0; j < e.Nv; j++) t[j] = QM.Scale(QM.From(e.Cl.G[j]), x0);
        return t;
    }

    public static Q Dot(Engine e, Q[] u, Q[] v)
    {
        Q s = Q.Zero;
        for (int j = 0; j < e.Nv; j++) s += u[j] * v[j] * e.Cl.Sig[j];
        return s;
    }

    /// <summary>Claimed zetabar-zeta block: rows (J,alpha), columns (B,beta), lower-index generators.
    /// K = g^JJ g^BB { -(nE/N) sum_A g^AA [ u_A G_JAB + 2 c3 ({T_A, G_JAB} - t_A G_JAB) ] } + (kappa/N) g^JJ delta.</summary>
    public static Q[,] KFormula(Engine e, Q[][,] t, Q[] tl, Q[] u, Q nE, Q kappa, Q c3, bool kin = true, bool cub = true, bool mass = true)
    {
        int n = e.Nv, N = e.Ns;
        var sig = e.Cl.Sig;
        var k = new Q[n * N, n * N];
        for (int j = 0; j < n; j++)
            for (int b = 0; b < n; b++)
            {
                if (j == b) continue;
                var blk = new Q[N, N];
                for (int a = 0; a < n; a++)
                {
                    var g3 = e.Cl.G3(j, a, b);
                    if (g3 == null) continue;
                    var g = QM.From(g3);
                    var term = new Q[N, N];
                    if (kin) term = QM.Add(term, QM.Scale(g, u[a]));
                    if (cub)
                    {
                        var ac = QM.Sub(QM.Add(QM.Mul(t[a], g), QM.Mul(g, t[a])), QM.Scale(g, tl[a]));
                        term = QM.Add(term, QM.Scale(ac, c3 * 2));
                    }
                    blk = QM.Add(blk, QM.Scale(term, sig[a]));
                }
                QM.SetBlock(k, j * N, b * N, QM.Scale(blk, -nE / N * (sig[j] * sig[b])));
            }
        if (mass) for (int j = 0; j < n; j++) for (int al = 0; al < N; al++) k[j * N + al, j * N + al] += kappa / N * sig[j];
        return k;
    }

    /// <summary>Minimal coupling -(nE/N) taubar^J G_JAB (T^A - t^A) tau^B, for the comparison only.</summary>
    public static Q[,] KMinimal(Engine e, Q[][,] t, Q[] tl, Q nE)
    {
        int n = e.Nv, N = e.Ns;
        var sig = e.Cl.Sig;
        var k = new Q[n * N, n * N];
        for (int j = 0; j < n; j++)
            for (int b = 0; b < n; b++)
            {
                if (j == b) continue;
                var blk = new Q[N, N];
                for (int a = 0; a < n; a++)
                {
                    var g3 = e.Cl.G3(j, a, b);
                    if (g3 == null) continue;
                    var g = QM.From(g3);
                    blk = QM.Add(blk, QM.Scale(QM.Sub(QM.Mul(g, t[a]), QM.Scale(g, tl[a])), sig[a]));
                }
                QM.SetBlock(k, j * N, b * N, QM.Scale(blk, -nE / N * (sig[j] * sig[b])));
            }
        return k;
    }

    /// <summary>(d_A nu)_B = u_B nu + T_B nu - t_B nu as an (nN x N) matrix.</summary>
    public static Q[,] DFormula(Engine e, Q[][,] t, Q[] tl, Q[] u)
    {
        int n = e.Nv, N = e.Ns;
        var d = new Q[n * N, N];
        for (int b = 0; b < n; b++)
            for (int i = 0; i < N; i++)
                for (int k = 0; k < N; k++) d[b * N + i, k] = t[b][i, k] + (i == k ? u[b] - tl[b] : Q.Zero);
        return d;
    }

    /// <summary>(d_A nubar)_J = -u_J nubar - nubar T_J + t_J nubar as an (N x nN) matrix acting from the right.</summary>
    public static Q[,] DbarFormula(Engine e, Q[][,] t, Q[] tl, Q[] u)
    {
        int n = e.Nv, N = e.Ns;
        var d = new Q[N, n * N];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < N; i++)
                for (int k = 0; k < N; k++) d[i, j * N + k] = -t[j][i, k] + (i == k ? tl[j] - u[j] : Q.Zero);
        return d;
    }

    private static readonly Q Third = Q.Of(1, 3);

    public static void Run(Ctx ctx)
    {
        var table = new List<object>();
        foreach (int m in new[] { 2, 3 })
        {
            var cl = new Cl(m);
            var e = new Engine(cl);
            int n = e.Nv, N = e.Ns;
            string tag = $"n={n}";

            // ---- C1: unitary gauge, random dense background ----
            {
                var (t, tl, u) = RandBackground(e, 100 + m);
                Q nE = 3, kappa = 5;
                var (kin, cub, mass) = e.Action(e.Pi(t, tl), u, nE, kappa, Q.One, Q.One, Third);
                var s = kin + cub + mass;
                var b = e.Extract(s);
                bool full = QM.Eq(b.Zz, KFormula(e, t, tl, u, nE, kappa, Third));
                bool pk = QM.Eq(e.Extract(kin).Zz, KFormula(e, t, tl, u, nE, kappa, Third, true, false, false));
                var cubBlock = e.Extract(cub).Zz;
                bool pc = QM.Eq(cubBlock, KFormula(e, t, tl, u, nE, kappa, Third, false, true, false));
                bool pm = QM.Eq(e.Extract(mass).Zz, KFormula(e, t, tl, u, nE, kappa, Third, false, false, true));
                bool onlyZz = b.Leftover == 0 && QM.IsZero(b.Zn) && QM.IsZero(b.Nz) && QM.IsZero(b.Nn) && s.C1.Count == 0;
                ctx.Check($"c-engine-equals-formula-{tag}", full && pk && pc && pm && onlyZz,
                    $"random dense T, t, u; nE=3, kappa=5: zeta-zeta block of the engine equals -(nE/N) taubar^J [G_JAB d^A + (2/3)({{T^A,G_JAB}} - t^A G_JAB)] tau^B + (kappa/N) taubar_J tau^J: all={full}, kinetic={pk}, cubic={pc}, kappa={pm}; no other bilinear and no degree-1 term: {onlyZz}; non-zero entries {QM.NonZero(b.Zz)} of {b.Zz.Length}");
                var kmin = KMinimal(e, t, tl, nE);
                var ratios = new HashSet<string>();
                for (int i = 0; i < n * N && ratios.Count < 4; i++)
                    for (int j = 0; j < n * N && ratios.Count < 4; j++)
                    {
                        if (!kmin[i, j].IsZero) ratios.Add((cubBlock[i, j] / kmin[i, j]).ToString());
                        else if (!cubBlock[i, j].IsZero) ratios.Add("inf");
                    }
                bool notMin = !QM.Eq(cubBlock, kmin) && ratios.Count >= 2;
                ctx.Check($"c-displacement-coupling-not-minimal-{tag}", notMin,
                    $"cubic block differs from minimal coupling -(nE/N) taubar^J G_JAB (T^A - t^A) tau^B and is not proportional to it: first distinct entrywise ratios {{{string.Join(", ", ratios)}}}");
            }

            // ---- C2: a Lhat + b Rhat ----
            {
                var rnd = new Lcg(200 + m);
                var u = RandU(e, rnd);
                var t0 = ZeroT(e); var tl0 = new Q[n];
                var pi = e.Pi(t0, tl0);
                Q[,]? refB = null;
                bool ok = true; var notes = new List<string>();
                foreach (var (cL, cR) in new[] { (1, 1), (1, -1), (2, 0), (0, 2), (1, 0), (3, -1) })
                {
                    var (kin, _, _) = e.Action(pi, u, Q.One, Q.Zero, cL, cR, Third);
                    var zz = e.Extract(kin).Zz;
                    refB ??= zz;
                    bool eq = QM.Eq(zz, QM.Scale(refB, Q.Of(cL + cR, 2)));
                    ok &= eq;
                    notes.Add($"({cL},{cR}):{QM.NonZero(zz)}");
                    if (cL + cR == 0 && !QM.IsZero(zz)) ok = false;
                }
                ok &= !QM.IsZero(refB!);
                ctx.Check($"c-contraction-side-family-{tag}", ok,
                    $"T=0: kinetic block for O = -(cL Lhat + cR Rhat) equals ((cL+cR)/2) x the anticommutator-type block; it vanishes for the commutator type (1,-1). Non-zero entries per (cL,cR): {string.Join(" ", notes)}");
            }

            // ---- C3: dressing ----
            {
                var (t, tl, u) = RandBackground(e, 300 + m);
                var pi = e.Pi(t, tl);
                var hat = e.Dress(pi, u);
                var d = DFormula(e, t, tl, u);
                var db = DbarFormula(e, t, tl, u);
                bool ok1 = true, ok2 = true, ok3 = true, ok4 = true;
                GE Dnu(int j, int i) { var g = new GE(); for (int k = 0; k < N; k++) if (!d[j * N + i, k].IsZero) g.AddScaled(GE.Gen(e.Nu[k]), d[j * N + i, k]); return g; }
                GE Dnub(int j, int i) { var g = new GE(); for (int k = 0; k < N; k++) if (!db[k, j * N + i].IsZero) g.AddScaled(GE.Gen(e.Nub[k]), db[k, j * N + i]); return g; }
                Q half = Q.Of(1, 2);
                for (int j = 0; j < n; j++)
                {
                    var lr = new GE();
                    for (int i = 0; i < N; i++)
                    {
                        if (!hat[j].Get(i, N).EqualTo(GE.Gen(e.Z[j][i]) - Dnu(j, i))) ok1 = false;
                        if (!hat[j].Get(N, i).EqualTo(GE.Gen(e.Zb[j][i]) - Dnub(j, i))) ok2 = false;
                        for (int k = 0; k < N; k++)
                        {
                            var want = GE.Gen(e.Nu[i]) * GE.Gen(e.Zb[j][k]) - GE.Gen(e.Z[j][i]) * GE.Gen(e.Nub[k])
                                       - (GE.Gen(e.Nu[i]) * Dnub(j, k) - Dnu(j, i) * GE.Gen(e.Nub[k])).Scale(half);
                            var got = hat[j].Get(i, k);
                            if (!got.Deg2().EqualTo(want) || got.C0 != t[j][i, k] || got.C1.Count != 0) ok3 = false;
                        }
                        lr = lr + GE.Gen(e.Nub[i]) * GE.Gen(e.Z[j][i]) - GE.Gen(e.Zb[j][i]) * GE.Gen(e.Nu[i])
                             - (GE.Gen(e.Nub[i]) * Dnu(j, i) - Dnub(j, i) * GE.Gen(e.Nu[i])).Scale(half);
                    }
                    var g2 = hat[j].Get(N, N);
                    if (!g2.Deg2().EqualTo(lr) || g2.C0 != tl[j]) ok4 = false;
                }
                ctx.Check($"c-dressing-{tag}", ok1 && ok2 && ok3 && ok4,
                    $"That = g Pi g^-1 - dg g^-1, g = exp[[0,nu],[nubar,0]], random T, t, u (degree <= 2): odd part zeta - d_A nu: {ok1}; zetabar - d_A nubar: {ok2}; even part T + (nu zetabar - zeta nubar) - (1/2)(nu d_A nubar - d_A nu nubar): {ok3}; lower-right t + (nubar zeta - zetabar nu) - (1/2)(nubar d_A nu - d_A nubar nu): {ok4}. The even part carries derivative terms and nu-nubar terms: the bosonic equation of the extension has such sources.");
            }

            // ---- C4: full quadratic action in (zeta, nu) ----
            (Blocks b, Q[,] k, Q[,] d, Q[,] db, bool square, int gradNz, int gradTot) Full(Q[][,] t, Q[] tl, Q[] u, Q nE, Q kappa)
            {
                var s = e.ActionStd(e.Dress(e.Pi(t, tl), u), u, nE, kappa);
                var b = e.Extract(s);
                var k = KFormula(e, t, tl, u, nE, kappa, Third);
                var d = DFormula(e, t, tl, u);
                var db = DbarFormula(e, t, tl, u);
                bool sq = b.Leftover == 0 && QM.Eq(b.Zz, k) && QM.Eq(b.Zn, QM.Scale(QM.Mul(k, d), -Q.One))
                          && QM.Eq(b.Nz, QM.Scale(QM.Mul(db, k), -Q.One)) && QM.Eq(b.Nn, QM.Mul(QM.Mul(db, k), d));
                var (gT, gt) = e.BosonicGradient(t, tl, nE, kappa, Third);
                int nz = gT.Sum(QM.NonZero) + gt.Count(x => !x.IsZero);
                return (b, k, d, db, sq, nz, n * (N * N + 1));
            }
            {
                var rnd = new Lcg(400 + m);
                var u = RandU(e, rnd);
                Q nE = 3, kappa = 5;
                var t0 = ZeroT(e); var tl0 = new Q[n];
                var r = Full(t0, tl0, u, nE, kappa);
                var sig = cl.Sig;
                var zn = new Q[n * N, N]; var nzb = new Q[N, n * N];
                for (int j = 0; j < n; j++)
                    for (int a = 0; a < N; a++)
                    {
                        zn[j * N + a, a] = -kappa / N * sig[j] * u[j];
                        nzb[a, j * N + a] = kappa / N * sig[j] * u[j];
                    }
                Q uu = Dot(e, u, u);
                var nn = QM.Scale(QM.Identity(N), -kappa / N * uu);
                bool blocks = QM.Eq(r.b.Zn, zn) && QM.Eq(r.b.Nz, nzb) && QM.Eq(r.b.Nn, nn) && !uu.IsZero;
                ctx.Check($"c-trivial-background-blocks-{tag}", r.square && r.gradNz == 0 && blocks,
                    $"T=0, nE=3, kappa=5, u.u={uu}: I2(zeta,nu) = I_F[zeta - d_A nu] exactly: {r.square}; bosonic gradient non-zero components {r.gradNz} of {r.gradTot}; blocks K_zn = -(kappa/N) zetabar^J u_J nu, K_nz = +(kappa/N) nubar u_J zeta^J, K_nn = -(kappa/N) u.u (second order): {blocks}. In units -nE/N: [[G d - kappa', kappa' d],[kappa' d*, -kappa' d* d]], kappa' = kappa/nE.");
                // kappa = 0: nu drops out
                var r0 = Full(t0, tl0, u, Q.One, Q.Zero);
                bool drop = QM.IsZero(r0.b.Zn) && QM.IsZero(r0.b.Nz) && QM.IsZero(r0.b.Nn) && !QM.IsZero(r0.b.Zz);
                ctx.Check($"c-kappa-zero-nu-absent-{tag}", drop, $"T=0, kappa=0: the blocks zeta-nu, nu-zeta, nu-nu vanish identically and the zeta-zeta block has {QM.NonZero(r0.b.Zz)} non-zero entries");

                Q x0 = Q.Of(1, 2);
                Q kap = (Q)(-2 * (n - 1) * (n - 2)) * nE * x0;
                var tg = GammaBackground(e, x0);
                var ron = Full(tg, tl0, u, nE, kap);
                var roff = Full(tg, tl0, u, nE, 7);
                // the mass operator at T0: K = -(nE/N) g^JJ g^BB [G_JAB u^A + a G_J G_B + b g_JB]
                Q aCoef = Q.Of(-4 * (n - 2), 3) * x0, bb = (Q)(2 * (n - 1) * (n - 2)) * x0;
                var kt = new Q[n * N, n * N];
                for (int j = 0; j < n; j++)
                    for (int b2 = 0; b2 < n; b2++)
                    {
                        var blk = new Q[N, N];
                        if (j == b2) blk = QM.Scale(QM.Identity(N), bb * sig[j]);
                        else
                        {
                            blk = QM.Scale(QM.From(cl.G[j] * cl.G[b2]), aCoef);
                            for (int aa = 0; aa < n; aa++) { var g3 = cl.G3(j, aa, b2); if (g3 != null) blk = QM.Add(blk, QM.Scale(QM.From(g3), u[aa] * sig[aa])); }
                        }
                        QM.SetBlock(kt, j * N, b2 * N, QM.Scale(blk, -nE / N * (sig[j] * sig[b2])));
                    }
                bool massOp = QM.Eq(ron.b.Zz, kt);
                ctx.Check($"c-compensator-square-on-shell-{tag}", ron.square && ron.gradNz == 0 && !roff.square && roff.gradNz > 0,
                    $"T0 = x0 G, x0=1/2, nE=3: with kappa = -2(n-1)(n-2) nE x0 = {kap} the bosonic gradient vanishes ({ron.gradNz} of {ron.gradTot} components) and I2(zeta,nu) = I_F[zeta - d_A nu]: {ron.square}; with kappa = 7 (not a solution; {roff.gradNz} gradient components non-zero) the identity fails: {!roff.square}");
                ctx.Check($"e-mass-operator-at-displaced-background-{tag}", massOp,
                    $"T0 = x0 G on shell: zeta-zeta block = -(nE/N) [G_JAB u^A + a G_JB + b g_JB] with a = -(4/3)(n-2) x0 = {aCoef}, b = 2(n-1)(n-2) x0 = {bb} (x0 = 1/2): {massOp}");
                table.Add(new { n, background = "T=0", nonZeroZz = QM.NonZero(r.b.Zz), nonZeroZn = QM.NonZero(r.b.Zn), nonZeroNz = QM.NonZero(r.b.Nz), nonZeroNn = QM.NonZero(r.b.Nn) });
                table.Add(new { n, background = "T0 on shell", nonZeroZz = QM.NonZero(ron.b.Zz), nonZeroZn = QM.NonZero(ron.b.Zn), nonZeroNz = QM.NonZero(ron.b.Nz), nonZeroNn = QM.NonZero(ron.b.Nn) });
            }

            // ---- true gradient of the bosonic action at generic constant T ----
            {
                var (t, _, _) = RandBackground(e, 950 + m);
                var tl0 = new Q[n];
                Q nE = 3, kappa = 5;
                var (gT, _) = e.BosonicGradient(t, tl0, nE, kappa, Third);
                var sig = cl.Sig;
                bool okTrue = true, okNaive = true;
                for (int j = 0; j < n; j++)
                {
                    var e3a = new Q[N, N]; var mid = new Q[N, N];
                    for (int a = 0; a < n; a++)
                        for (int b = 0; b < n; b++)
                        {
                            var g3 = cl.G3(j, a, b);
                            if (g3 == null) continue;
                            var g = QM.From(g3);
                            Q s = sig[a] * sig[b];
                            mid = QM.Sub(mid, QM.Scale(QM.Mul(QM.Mul(t[a], g), t[b]), s));
                            if (a < b)
                            {
                                var w = QM.Sub(QM.Mul(t[a], t[b]), QM.Mul(t[b], t[a]));
                                e3a = QM.Sub(e3a, QM.Scale(QM.Add(QM.Mul(g, w), QM.Mul(w, g)), s));
                            }
                        }
                    var elTrue = QM.Add(QM.Scale(QM.Add(e3a, mid), nE * Q.Of(2, 3)), QM.Scale(t[j], kappa));
                    var elNaive = QM.Add(QM.Scale(e3a, nE), QM.Scale(t[j], kappa));
                    // dI = sum_J g^JJ (-1/N) tr(delta T_J EL_J)  =>  dI/dT_J[i,k] = -(g^JJ/N) EL_J[k,i]
                    for (int i = 0; i < N; i++)
                        for (int k = 0; k < N; k++)
                        {
                            if (gT[j][i, k] != -elTrue[k, i] * sig[j] / N) okTrue = false;
                            if (gT[j][i, k] != -elNaive[k, i] * sig[j] / N) okNaive = false;
                        }
                }
                ctx.Check($"c-true-bosonic-gradient-{tag}", okTrue && !okNaive,
                    $"generic constant T: gradient of the literal bosonic action = (2/3) nE [E3A(T^T) + mid] + kappa T, mid_j = -sum T^a G_jab T^b: {okTrue}; it is NOT nE E3A(T^T) + kappa T: {!okNaive}");
            }

            // ---- sources: coefficient 2/3 ----
            {
                var (t, _, u) = RandBackground(e, 900 + m);
                var tl0 = new Q[n];
                Q nE = 3;
                var (_, cub, _) = e.Action(e.Pi(t, tl0), u, nE, Q.Zero, Q.One, Q.One, Third);
                var sig = cl.Sig;
                var src = new GE();
                for (int aIdx = 0; aIdx < n; aIdx++)
                {
                    var acc = new SM(N);
                    for (int a = 0; a < n; a++)
                        for (int b = a + 1; b < n; b++)
                        {
                            var g = cl.G3(aIdx, a, b);
                            if (g == null) continue;
                            Q s = sig[a] * sig[b];
                            // W = tau_a taubar_b - tau_b taubar_a (N x N matrix of bilinears)
                            GE Wij(int i, int k) => GE.Gen(e.Z[a][i]) * GE.Gen(e.Zb[b][k]) - GE.Gen(e.Z[b][i]) * GE.Gen(e.Zb[a][k]);
                            for (int i = 0; i < N; i++)
                            {
                                int kc = g.C[i]; Q c = s * g.S[i];
                                for (int jj = 0; jj < N; jj++)
                                {
                                    acc.AddTo(i, jj, Wij(kc, jj), -c);       // -(G W)[i,jj]
                                    acc.AddTo(jj, kc, Wij(jj, i), -c);       // -(W G)[jj,kc]
                                }
                            }
                        }
                    for (int i = 0; i < N; i++)
                        for (int k = 0; k < N; k++)
                            if (!t[aIdx][i, k].IsZero && acc.A[k, i] != null)
                                src.AddScaled(acc.A[k, i]!, t[aIdx][i, k] * sig[aIdx] * Q.Of(-1, N));
                }
                var cub2 = cub.Deg2();
                string found = "none";
                foreach (var c in new[] { Q.One, Q.Of(2, 3), Q.Of(1, 3), Q.Of(4, 3), Q.Of(1, 2) })
                    if (cub2.EqualTo(src.Scale(c * nE))) found = c.ToString();
                ctx.Check($"c-source-coefficient-{tag}", found == "2/3" && !src.IsZero,
                    $"boson-fermion cubic term == c nE <T, E3A(tau ^ taubar)> holds for c = {found} among {{1, 2/3, 1/3, 4/3, 1/2}} (the draft prints the source with coefficient 1)");
            }

            // ---- declared variants ----
            {
                var rnd = new Lcg(700 + m);
                var u = RandU(e, rnd);
                var t0 = ZeroT(e); var tl0 = new Q[n];
                // V1: odd part S only
                var sV1 = e.ActionStd(e.Dress(e.Pi(t0, tl0, true, false), u, false), u, Q.One, 5);
                bool v1 = sV1.C2.Count == 0 && sV1.C1.Count == 0;
                var pi = e.Pi(t0, tl0);
                var stat = new List<string>();
                bool v2 = true;
                foreach (var (label, comm, str) in new[] { ("V0 anticommuting+str", false, true), ("V2a anticommuting+tr", false, false), ("V2b commuting+str", true, true), ("V2c commuting+tr", true, false) })
                {
                    GE.Commuting = comm;
                    var (kin, _, mass) = e.Action(pi, u, Q.One, 5, Q.One, Q.One, Third, str);
                    int nk = QM.NonZero(e.Extract(kin, comm).Zz), nm = QM.NonZero(e.Extract(mass, comm).Zz);
                    GE.Commuting = false;
                    stat.Add($"{label}: kinetic {nk}, kappa-term {nm}");
                    bool expectNonZero = comm != str;   // V0 (anticommuting, str) and V2c (commuting, tr)
                    if ((nk != 0) != expectNonZero || (nm != 0) != expectNonZero) v2 = false;
                }
                var side = new List<string>();
                bool v3 = true;
                Blocks? b0 = null;
                foreach (var (label, cL, cR) in new[] { ("(1,1)", 1, 1), ("(2,0)", 2, 0), ("(0,2)", 0, 2), ("(1,-1)", 1, -1) })
                {
                    var s = e.ActionTotal(e.Dress(pi, u), u, Q.One, 5, cL, cR, Third);
                    var b = e.Extract(s);
                    side.Add($"{label}: zz {QM.NonZero(b.Zz)}, zn {QM.NonZero(b.Zn)}, nz {QM.NonZero(b.Nz)}, nn {QM.NonZero(b.Nn)}");
                    if (b0 == null) b0 = b;
                    else if (cL + cR == 2) v3 &= QM.Eq(b.Zz, b0.Zz) && QM.Eq(b.Zn, b0.Zn) && QM.Eq(b.Nz, b0.Nz) && QM.Eq(b.Nn, b0.Nn);
                    else
                    {
                        // commutator type: no kinetic term; the zeta-zeta block is the kappa term only
                        var onlyMass = KFormula(e, t0, tl0, u, Q.One, 5, Third, false, false, true);
                        v3 &= QM.Eq(b.Zz, onlyMass);
                    }
                }
                // V4, V5 on a random background
                var (t, tl, u2) = RandBackground(e, 40 + m);
                var tlTr = new Q[n];
                for (int j = 0; j < n; j++) tlTr[j] = QM.Trace(t[j]);
                bool v4 = QM.Eq(e.Extract(e.ActionStd(e.Pi(t, tlTr), u2, 3, 5)).Zz, KFormula(e, t, tlTr, u2, 3, 5, Third))
                          && QM.Eq(e.Extract(e.ActionStd(e.Pi(t, tl0), u2, 3, 5)).Zz, KFormula(e, t, tl0, u2, 3, 5, Third));
                bool v5 = QM.Eq(e.Extract(e.ActionTotal(e.Pi(t, tl), u2, 3, 5, Q.One, Q.One, Q.Of(2, 3))).Zz, KFormula(e, t, tl, u2, 3, 5, Q.Of(2, 3)));
                // V1': single real spinor, taubar = tau^T C
                var osp = new List<string>();
                bool v1p = true;
                foreach (var (name, sign) in new[] { ("C_+", +1), ("C_-", -1) })
                {
                    var c = cl.FindC(sign)!.Value.c;
                    var piR = new SM[n];
                    for (int j = 0; j < n; j++)
                    {
                        var mm = new SM(N + 1);
                        for (int i = 0; i < N; i++) mm.A[i, N] = GE.Gen(e.Z[j][i]);
                        // (tau^T C)_i = sum_k tau_k C[k,i]; C[k, C.C[k]] = C.S[k]
                        for (int k = 0; k < N; k++) mm.AddTo(N, c.C[k], GE.Gen(e.Z[j][k]), c.S[k]);
                        piR[j] = mm;
                    }
                    var (kin, _, mass) = e.Action(piR, u, Q.One, 5, Q.One, Q.One, Third);
                    osp.Add($"{name} ({(c.IsAntisymmetric() ? "antisymmetric" : "symmetric")}): kinetic bilinears {kin.C2.Count}, kappa-term bilinears {mass.C2.Count}");
                    if (kin.C2.Count != 0) v1p = false;
                }
                ctx.Check($"c-declared-variants-{tag}", v1 && v2 && v3 && v4 && v5 && v1p,
                    $"V1 (no dual) no fermion bilinear: {v1}; statistics [{string.Join("; ", stat)}]: {v2}; contraction side [{string.Join("; ", side)}] left-only and right-only identical to the anticommutator type, commutator type has no kinetic block: {v3}; V4 (t = tr T, t = 0) formula holds: {v4}; V5 (cubic coefficient doubled) gives coupling 4/3: {v5}; V1' single real spinor [{string.Join("; ", osp)}] kinetic term zero: {v1p}. None gives non-zero cross blocks with zero nu-nu block and no zeta kappa-term.");
            }

            // ---- kappa_2 slot ----
            {
                var tl0 = new Q[n]; var u0 = new Q[n];
                bool ok = true; var notes = new List<string>();
                foreach (var (x0, nE) in new[] { (Q.Of(1, 2), (Q)3), (Q.Of(-2, 3), Q.Of(5, 7)) })
                {
                    Q kap = (Q)(-2 * (n - 1) * (n - 2)) * nE * x0;
                    var b = e.Extract(e.ActionStd(e.Dress(e.Pi(GammaBackground(e, x0), tl0), u0), u0, nE, kap));
                    Q want = Q.Of(2, 3) * (n * (n - 1) * (n - 2)) * nE * x0 * x0 * x0 / N;
                    Q alt = -(Q)n / (3 * N) * kap * x0 * x0;
                    bool eq = QM.Eq(b.Nn, QM.Scale(QM.Identity(N), want)) && want == alt;
                    ok &= eq;
                    notes.Add($"x0={x0}, nE={nE}, kappa={kap}: K_nn = {want} x 1: {eq}");
                }
                var bz = e.Extract(e.ActionStd(e.Dress(e.Pi(ZeroT(e), tl0), u0), u0, 3, 5));
                ok &= QM.IsZero(bz.Nn);
                ctx.Check($"c-kappa2-slot-{tag}", ok,
                    $"zeroth-order nubar-nu term at u=0: zero at T=0 ({QM.NonZero(bz.Nn)} entries); at T0 on shell (2/3) n(n-1)(n-2) nE x0^3/N = -(n/(3N)) kappa x0^2: {string.Join("; ", notes)}");
            }

            // ---- invariance of the printed block pattern ----
            Invariance(ctx, cl, 6 + m, tag);
            if (m == 2) Invariance(ctx, cl, 9, tag + "-second-u");
        }
        ctx.Tables["partCBlockCounts"] = table;

        // ---- R1 and the closed formulas at n = 14 ----
        foreach (int m in new[] { 2, 3, 7 })
        {
            var cl = new Cl(m);
            ctx.Check($"c-einstein-form-n={cl.Nv}", EinsteinForm(cl, m), "sum_{a<b} G_jab xi^ab = -[rho_j - (1/2) G_j sigma], rho_j = G^b xi_jb, sigma = G^j rho_j, on a random integer spinor-valued two-form: the degree-three one-sided contraction is the 'Ricci-like minus half scalar-like' shape of the draft's eq. 9.3 acting by Clifford multiplication");
        }
    }

    private static long[] Apply(SP m, long[] v)
    {
        var r = new long[v.Length];
        for (int i = 0; i < v.Length; i++) r[i] = m.S[i] * v[m.C[i]];
        return r;
    }

    public static bool EinsteinForm(Cl cl, int seed)
    {
        int n = cl.Nv, N = cl.Ns;
        var rnd = new Lcg(seed);
        var xi = new long[n, n][];
        for (int a = 0; a < n; a++)
        {
            xi[a, a] = new long[N];
            for (int b = a + 1; b < n; b++)
            {
                xi[a, b] = new long[N];
                for (int i = 0; i < N; i++) xi[a, b][i] = rnd.Next(-3, 3);
                xi[b, a] = xi[a, b].Select(x => -x).ToArray();
            }
        }
        var sig = cl.Sig;
        var rho = new long[n][];
        for (int j = 0; j < n; j++)
        {
            rho[j] = new long[N];
            for (int b = 0; b < n; b++)
            {
                if (b == j) continue;
                var v = Apply(cl.G[b], xi[j, b]);
                for (int i = 0; i < N; i++) rho[j][i] += sig[b] * v[i];
            }
        }
        var sigma = new long[N];
        for (int j = 0; j < n; j++) { var v = Apply(cl.G[j], rho[j]); for (int i = 0; i < N; i++) sigma[i] += sig[j] * v[i]; }
        for (int j = 0; j < n; j++)
        {
            var lhs = new long[N];
            for (int a = 0; a < n; a++)
                for (int b = a + 1; b < n; b++)
                {
                    var g = cl.G3(j, a, b);
                    if (g == null) continue;
                    var v = Apply(g, xi[a, b]);
                    for (int i = 0; i < N; i++) lhs[i] += sig[a] * sig[b] * v[i];
                }
            var gs = Apply(cl.G[j], sigma);
            for (int i = 0; i < N; i++) if (2 * lhs[i] != -(2 * rho[j][i] - gs[i])) return false;
        }
        return true;
    }

    /// <summary>Free quadratic forms at T = 0 in the momentum model,
    /// Q = zetabar^J [G_JAB u^A + mm g_JB] zeta^B + al zetabar^J u_J nu + be (d_J nubar) zeta^J + ga (d nubar).(d nu),
    /// under delta nu = c eta, delta zeta_J = u_J eta, delta nubar = cb etabar, delta zetabar_J = -u_J etabar.</summary>
    private static void Invariance(Ctx ctx, Cl cl, int seed, string tag)
    {
        int n = cl.Nv, N = cl.Ns;
        var sig = cl.Sig;
        var rnd = new Lcg(seed);
        var u = new Q[n];
        for (int j = 0; j < n; j++) u[j] = rnd.Next(1, 4);
        Q uu = Q.Zero;
        for (int j = 0; j < n; j++) uu += u[j] * u[j] * sig[j];

        Q[] Variation(Q mm, Q al, Q be, Q ga, Q c, Q cb)
        {
            int dim = n * N + N;
            var mat = new Q[dim, dim];
            for (int j = 0; j < n; j++)
                for (int b = 0; b < n; b++)
                {
                    var blk = new Q[N, N];
                    if (j == b) blk = QM.Scale(QM.Identity(N), mm * sig[j]);
                    else for (int a = 0; a < n; a++) { var g3 = cl.G3(j, a, b); if (g3 != null) blk = QM.Add(blk, QM.Scale(QM.From(g3), u[a] * (sig[j] * sig[b] * sig[a]))); }
                    QM.SetBlock(mat, j * N, b * N, blk);
                }
            for (int j = 0; j < n; j++)
                for (int a = 0; a < N; a++)
                {
                    mat[j * N + a, n * N + a] = al * sig[j] * u[j];
                    mat[n * N + a, j * N + a] = -be * sig[j] * u[j];
                }
            for (int a = 0; a < N; a++) mat[n * N + a, n * N + a] = -ga * uu;
            var pcol = new Q[dim, N]; var prow = new Q[N, dim];
            for (int j = 0; j < n; j++) for (int a = 0; a < N; a++) { pcol[j * N + a, a] = u[j]; prow[a, j * N + a] = -u[j]; }
            for (int a = 0; a < N; a++) { pcol[n * N + a, a] = c; prow[a, n * N + a] = cb; }
            return QM.Flatten(new[] { QM.Mul(mat, pcol), QM.Mul(prow, mat) });
        }

        bool kinInv = true, rank3 = true, family = true, crossOnly = true;
        var notes = new List<string>();
        foreach (var (c, cb) in new[] { ((Q)1, (Q)1), ((Q)2, (Q)(-3)), (Q.Of(1, 2), (Q)5), ((Q)0, (Q)1), ((Q)0, (Q)0) })
        {
            if (Variation(0, 0, 0, 0, c, cb).Any(x => !x.IsZero)) kinInv = false;
            var vm = Variation(1, 0, 0, 0, c, cb);
            var va = Variation(0, 1, 0, 0, c, cb);
            var vb = Variation(0, 0, 1, 0, c, cb);
            var vg = Variation(0, 0, 0, 1, c, cb);
            int r4 = Lin.RankQ(new[] { (Q[])vm.Clone(), (Q[])va.Clone(), (Q[])vb.Clone(), (Q[])vg.Clone() });
            int r2 = Lin.RankQ(new[] { (Q[])va.Clone(), (Q[])vb.Clone() });
            notes.Add($"(c,cb)=({c},{cb}): rank over (mm,al,be,ga) {r4}, rank over (al,be) {r2}");
            if (!c.IsZero && !cb.IsZero)
            {
                if (r4 != 3) rank3 = false;
                // the invariant direction: (mm, al, be, ga) = (1, -1/c, -1/cb, 1/(c cb))
                for (int i = 0; i < vm.Length; i++)
                    if (!(vm[i] - va[i] / c - vb[i] / cb + vg[i] / (c * cb)).IsZero) { family = false; break; }
            }
            if (!uu.IsZero) { if (r2 != 2) crossOnly = false; }
            else if (!c.IsZero && !cb.IsZero && r2 != 2) crossOnly = false;
        }
        ctx.Check($"c-printed-pattern-not-invariant-{tag}", kinInv && rank3 && family && crossOnly,
            $"u.u = {uu}: gauge-type kinetic part invariant by itself: {kinInv}; for c, cb != 0 the invariant quadratic forms are exactly the one-parameter family (mm, al, be, ga) = mm (1, -1/c, -1/cb, 1/(c cb)), the complete square: rank 3 of 4: {rank3}, family verified: {family}; with mm = ga = 0 (the printed pattern) the two cross-block variations are linearly independent, so invariance forces al = be = 0: {crossOnly} [{string.Join("; ", notes)}]");
    }

    /// <summary>n = 14 closed formulas with signed permutations.</summary>
    public static void RunClosedFormulas(Ctx ctx, Cl cl)
    {
        int n = cl.Nv, N = cl.Ns;
        var sig = cl.Sig;
        // contraction identities
        bool ok1 = true, ok2 = true;
        for (int j = 0; j < n; j++)
            for (int b = 0; b < n; b++)
            {
                if (j == b) continue;
                var acc = new long[N, N]; var acc2 = new long[N, N];
                for (int a = 0; a < n; a++)
                {
                    var g = cl.G3(j, a, b);
                    if (g == null) continue;
                    var l = cl.G[a] * g; var r = g * cl.G[a];
                    for (int i = 0; i < N; i++) { acc[i, l.C[i]] += sig[a] * l.S[i]; acc[i, r.C[i]] += sig[a] * r.S[i]; acc2[i, r.C[i]] += sig[a] * r.S[i]; }
                }
                var jb = cl.G[j] * cl.G[b];
                for (int i = 0; i < N; i++)
                    for (int k = 0; k < N; k++)
                    {
                        long want = jb.C[i] == k ? jb.S[i] : 0;
                        if (acc[i, k] != -2 * (n - 2) * want) ok1 = false;
                        if (acc2[i, k] != -(n - 2) * want) ok2 = false;
                    }
            }
        ctx.Check($"e-contraction-identities-n={n}", ok1 && ok2,
            $"sum_A {{G^A, G_JAB}} = -2(n-2) G_J G_B: {ok1}; sum_A G_JAB G^A = -(n-2) G_J G_B: {ok2}. Hence (2/3){{T^A, G_JAB}} at T = x0 G gives a = -(4/3)(n-2) x0 = {Q.Of(-4 * (n - 2), 3)} x0; minimal coupling would give {-(n - 2)} x0");

        // E3A(T^T) and the middle term on T = x G (x = 1): multiples of G_j
        bool okE = true, okM = true;
        long cE = 0, cM = 0;
        for (int j = 0; j < n; j++)
        {
            var e3a = new long[N, N]; var mid = new long[N, N];
            for (int a = 0; a < n; a++)
                for (int b = 0; b < n; b++)
                {
                    var g = cl.G3(j, a, b);
                    if (g == null) continue;
                    int s = sig[a] * sig[b];
                    var mm = cl.G[a] * g * cl.G[b];
                    for (int i = 0; i < N; i++) mid[i, mm.C[i]] -= s * mm.S[i];
                    if (a < b)
                    {
                        // W_ab = [G_a, G_b] = 2 G_a G_b
                        var w = cl.G[a] * cl.G[b];
                        var l = g * w; var r = w * g;
                        for (int i = 0; i < N; i++) { e3a[i, l.C[i]] -= 2 * s * l.S[i]; e3a[i, r.C[i]] -= 2 * s * r.S[i]; }
                    }
                }
            long ce = e3a[0, cl.G[j].C[0]] * cl.G[j].S[0], cm = mid[0, cl.G[j].C[0]] * cl.G[j].S[0];
            if (j == 0) { cE = ce; cM = cm; }
            for (int i = 0; i < N; i++)
                for (int k = 0; k < N; k++)
                {
                    long gj = cl.G[j].C[i] == k ? cl.G[j].S[i] : 0;
                    if (e3a[i, k] != cE * gj) okE = false;
                    if (mid[i, k] != cM * gj) okM = false;
                }
        }
        Q onShell = -Q.Of(2, 3) * (cE + cM);
        long expectE = 4L * ((n - 1) * (n - 2) / 2), expectM = (long)(n - 1) * (n - 2);
        ctx.Check($"e-on-shell-kappa-n={n}", okE && okM && cE == expectE && cM == expectM,
            $"on T = x G: E3A(T^T)_j = {cE} x^2 G_j, mid_j = {cM} x^2 G_j, so the bosonic equation (2/3) nE [E3A(T^T) + mid] + kappa T = 0 holds iff kappa = {onShell} nE x0; in units -nE/N the kappa term of the fermion block is b g_JB with b = {-onShell} x0");
        ctx.Tables[$"onShellN{n}"] = new { n, e3aConstant = cE, middleConstant = cM, kappaOverNEx0 = onShell.ToString(), a = Q.Of(-4 * (n - 2), 3).ToString(), b = (-onShell).ToString() };

        // kappa_2 slot at n = 14: sum_JB g^JJ g^BB G_J (a G_J G_B [J != B] + b g_JB) G_B = n[(n-1)a + b] 1
        if (n == 14)
        {
            Q a = Q.Of(-4 * (n - 2), 3), b = -onShell;
            long ai = (long)a.Num, bi = (long)b.Num;
            var z = new long[N, N];
            var id = SP.Identity(N);
            for (int j = 0; j < n; j++)
                for (int bx = 0; bx < n; bx++)
                {
                    if (j == bx)
                    {
                        var p = cl.G[j] * cl.G[j];   // = sig_j
                        for (int i = 0; i < N; i++) z[i, p.C[i]] += sig[j] * sig[bx] * bi * sig[j] * p.S[i];
                    }
                    else
                    {
                        var p = cl.G[j] * cl.G[j] * cl.G[bx] * cl.G[bx];
                        for (int i = 0; i < N; i++) z[i, p.C[i]] += sig[j] * sig[bx] * ai * p.S[i];
                    }
                }
            long val = z[0, 0];
            bool scalar = true;
            for (int i = 0; i < N; i++) for (int k = 0; k < N; k++) if (z[i, k] != (i == k ? val : 0)) scalar = false;
            Q slot = new Q(val, N);                       // coefficient of nE x0^3 in K_nn
            Q inKappa = slot / onShell;                   // K_nn = inKappa * kappa_1 x0^2
            bool ok = a.Den.IsOne && b.Den.IsOne && scalar && val == n * ((n - 1) * ai + bi) && slot == Q.Of(91, 8) && inKappa == Q.Of(-7, 192);
            ctx.Check("c-kappa2-slot-n=14", ok,
                $"sum_JB G^J (a G_JB + b g_JB) G^B = {val} x 1 with (a,b) = ({a},{b}); zeroth-order nubar-nu coefficient at T0 (flat, on shell) = ({val}/{N}) nE x0^3 = {slot} nE x0^3 = {inKappa} kappa_1 x0^2; zero at T = 0. It is not an independent coupling and sits in a pure-gauge sector.");
            ctx.Tables["kappa2Slot"] = new { sum = val, coefficientOfNEx0Cubed = slot.ToString(), coefficientOfKappa1x0Squared = inKappa.ToString(), atTrivialBackground = "0" };
        }
    }
}
