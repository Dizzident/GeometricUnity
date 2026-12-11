namespace P669;

/// <summary>Part D: the reviewer's supporting computation in the operator model. Fermions in V = S (x) W, covariant
/// derivative D_a = M_a in End(V) (constant non-abelian background), integration by parts D_a(psibar) = -psibar M_a,
/// F_ab = [M_a, M_b]. "draft setting": M_a generic in End(S (x) W); "internal model": M_a = 1_S (x) m_a.</summary>
public static class PartD
{
    private static long[,] Mul(long[,] a, long[,] b)
    {
        int d = a.GetLength(0);
        var r = new long[d, d];
        for (int i = 0; i < d; i++)
            for (int k = 0; k < d; k++)
            {
                long x = a[i, k];
                if (x == 0) continue;
                for (int j = 0; j < d; j++) r[i, j] += x * b[k, j];
            }
        return r;
    }

    private static void AddLeftSP(long[,] acc, SP g, long[,] m, long s)
    {
        // acc += s * g m
        int d = g.N;
        for (int i = 0; i < d; i++)
        {
            int k = g.C[i]; long c = s * g.S[i];
            for (int j = 0; j < d; j++) acc[i, j] += c * m[k, j];
        }
    }

    private static void AddRightSP(long[,] acc, long[,] m, SP g, long s)
    {
        // acc += s * m g
        int d = g.N;
        for (int k = 0; k < d; k++)
        {
            int j = g.C[k]; long c = s * g.S[k];
            for (int i = 0; i < d; i++) acc[i, j] += c * m[i, k];
        }
    }

    private static void AddTo(long[,] acc, long[,] m, long s)
    {
        int d = acc.GetLength(0);
        for (int i = 0; i < d; i++) for (int j = 0; j < d; j++) acc[i, j] += s * m[i, j];
    }

    private static bool Eq(long[,] a, long[,] b)
    {
        int d = a.GetLength(0);
        for (int i = 0; i < d; i++) for (int j = 0; j < d; j++) if (a[i, j] != b[i, j]) return false;
        return true;
    }

    private static int NonZero(IEnumerable<long[,]> ms) { int c = 0; foreach (var m in ms) foreach (var x in m) if (x != 0) c++; return c; }

    private static Q[] Flat(IEnumerable<long[,]> ms)
    {
        var l = new List<Q>();
        foreach (var m in ms) foreach (var x in m) l.Add(x);
        return l.ToArray();
    }

    private static SP KronId(SP g, int w)
    {
        int n = g.N;
        var c = new int[n * w]; var s = new sbyte[n * w];
        for (int i = 0; i < n; i++) for (int k = 0; k < w; k++) { c[i * w + k] = g.C[i] * w + k; s[i * w + k] = g.S[i]; }
        return new SP(c, s);
    }

    public sealed class Result
    {
        public string Label = "";
        public int N, D;
        public bool P1EqualsL, RemainderFormula, RemainderZero, LEqualsR, LZero, LiteralLeavesR, LiteralVanishes;
        public int RankLR, RankLRP1, RankLRP2;
        public string P1Coefficients = "";
        public int RemainderNonZero, LMinusRNonZero, Entries;
        public bool P2PlusLEqualsZero;
    }

    public static Result Analyse(Cl cl, int w, bool internalModel, int seed, ParallelOptions po, string label)
    {
        int n = cl.Nv, N = cl.Ns, d = N * w;
        var sig = cl.Sig;
        var rnd = new Lcg(seed);
        var g3 = new SP?[n, n, n];
        for (int j = 0; j < n; j++) for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) { var g = cl.G3(j, a, b); if (g != null) g3[j, a, b] = w == 1 ? g : KronId(g, w); }
        long[,] KronIdW(long[,] mw)
        {
            var r = new long[d, d];
            for (int i = 0; i < N; i++) for (int k = 0; k < w; k++) for (int l = 0; l < w; l++) r[i * w + k, i * w + l] = mw[k, l];
            return r;
        }
        long[,] RandW() { var mw = new long[w, w]; for (int k = 0; k < w; k++) for (int l = 0; l < w; l++) mw[k, l] = rnd.Next(-2, 2); return mw; }
        var ts = new long[n][,]; var ps = new long[n][,]; var ms = new long[n][,];
        for (int a = 0; a < n; a++)
        {
            if (internalModel) ts[a] = KronIdW(RandW());
            else { ts[a] = new long[d, d]; for (int i = 0; i < d; i++) for (int j = 0; j < d; j++) ts[a][i, j] = rnd.Next(-2, 2); }
        }
        for (int a = 0; a < n; a++)
        {
            if (w > 1) ps[a] = KronIdW(RandW());
            else { ps[a] = new long[d, d]; long c = rnd.Next(1, 3); for (int i = 0; i < d; i++) ps[a][i, i] = c; }
            ms[a] = new long[d, d]; AddTo(ms[a], ps[a], 1); AddTo(ms[a], ts[a], 1);
        }
        // products M_a M_b and T_j M_a
        var mm = new long[n, n][,]; var tm = new long[n, n][,];
        Parallel.For(0, n * n, po, idx => { int a = idx / n, b = idx % n; mm[a, b] = Mul(ms[a], ms[b]); tm[a, b] = Mul(ts[a], ms[b]); });
        var L = new long[n][,]; var R = new long[n][,]; var P1 = new long[n][,]; var P2 = new long[n][,]; var pred = new long[n][,];
        var kern = new long[n, n][,];
        Parallel.For(0, n, po, j =>
        {
            var lj = new long[d, d]; var rj = new long[d, d];
            for (int a = 0; a < n; a++)
                for (int b = a + 1; b < n; b++)
                {
                    var g = g3[j, a, b];
                    if (g == null) continue;
                    var f = new long[d, d];
                    AddTo(f, mm[a, b], sig[a] * sig[b]); AddTo(f, mm[b, a], -sig[a] * sig[b]);
                    AddLeftSP(lj, g, f, 1);
                    AddRightSP(rj, f, g, 1);
                }
            L[j] = lj; R[j] = rj;
            for (int b = 0; b < n; b++)
            {
                if (b == j) continue;
                var k = new long[d, d];
                for (int a = 0; a < n; a++) { var g = g3[j, a, b]; if (g != null) AddLeftSP(k, g, ms[a], sig[a]); }
                kern[j, b] = k;
            }
            var p1 = new long[d, d];
            for (int b = 0; b < n; b++) if (b != j) AddTo(p1, Mul(kern[j, b], ms[b]), sig[b]);
            P1[j] = p1;
        });
        Parallel.For(0, n, po, b =>
        {
            var p2 = new long[d, d]; var pr = new long[d, d];
            for (int j = 0; j < n; j++)
            {
                if (j == b) continue;
                AddTo(p2, Mul(ms[j], kern[j, b]), -sig[j]);
                // -sig_j ( T_j Kern_jb - sum_a sig_a G_jab T_j M_a )
                AddTo(pr, Mul(ts[j], kern[j, b]), -sig[j]);
                for (int a = 0; a < n; a++) { var g = g3[j, a, b]; if (g != null) AddLeftSP(pr, g, tm[j, a], sig[j] * sig[a]); }
            }
            P2[b] = p2; pred[b] = pr;
        });
        var res = new Result { Label = label, N = n, D = d, Entries = n * d * d };
        res.P1EqualsL = Enumerable.Range(0, n).All(j => Eq(P1[j], L[j]));
        var rem = new long[n][,];
        for (int b = 0; b < n; b++) { rem[b] = new long[d, d]; AddTo(rem[b], P2[b], 1); AddTo(rem[b], L[b], 1); }
        res.RemainderFormula = Enumerable.Range(0, n).All(b => Eq(rem[b], pred[b]));
        res.RemainderNonZero = NonZero(rem);
        res.RemainderZero = res.RemainderNonZero == 0;
        res.P2PlusLEqualsZero = res.RemainderZero;
        res.LEqualsR = Enumerable.Range(0, n).All(j => Eq(L[j], R[j]));
        res.LZero = NonZero(L) == 0;
        var lmr = new long[n][,];
        for (int j = 0; j < n; j++) { lmr[j] = new long[d, d]; AddTo(lmr[j], L[j], 1); AddTo(lmr[j], R[j], -1); }
        res.LMinusRNonZero = NonZero(lmr);
        var vL = Flat(L); var vR = Flat(R); var v1 = Flat(P1); var v2 = Flat(P2);
        res.RankLR = Lin.RankQ(new[] { (Q[])vL.Clone(), (Q[])vR.Clone() });
        res.RankLRP1 = Lin.RankQ(new[] { (Q[])vL.Clone(), (Q[])vR.Clone(), (Q[])v1.Clone() });
        res.RankLRP2 = Lin.RankQ(new[] { (Q[])vL.Clone(), (Q[])vR.Clone(), (Q[])v2.Clone() });
        if (res.RankLR == 2)
        {
            var c = Lin.SolveCombo(v1, new[] { vL, vR });
            res.P1Coefficients = c == null ? "not in span" : $"({c[0]}, {c[1]})";
        }
        else res.P1Coefficients = "L and R dependent";
        // literal normalisation: kinetic -nE/N, EL = nE E3A(F) = -nE (L + R), delta varpi = -(eta zetabar - zeta etabar):
        // (zetabar, eta) channel sum in units nE/N: -P1 + (L + R)
        bool leavesR = true, vanishes = true;
        for (int j = 0; j < n; j++)
        {
            var tot = new long[d, d];
            AddTo(tot, P1[j], -1); AddTo(tot, L[j], 1); AddTo(tot, R[j], 1);
            if (!Eq(tot, R[j])) leavesR = false;
            foreach (var x in tot) if (x != 0) vanishes = false;
        }
        res.LiteralLeavesR = leavesR; res.LiteralVanishes = vanishes;
        return res;
    }

    /// <summary>Explicit Grassmann algebra: the two channels of the variation of zetabar^j G_jab M^a zeta^b and the
    /// compensating term, with independent generators for every component.</summary>
    public static (bool channels, bool compensation) GrassmannSigns(Cl cl, int seed)
    {
        var e = new Engine(cl);
        int n = cl.Nv, d = cl.Ns;
        var sig = cl.Sig;
        var rnd = new Lcg(seed);
        var ms = new Q[n][,];
        for (int a = 0; a < n; a++) { ms[a] = new Q[d, d]; for (int i = 0; i < d; i++) for (int j = 0; j < d; j++) ms[a][i, j] = rnd.Next(-2, 2); }
        GE[] Vec(int[] gens) => gens.Select(g => GE.Gen(g)).ToArray();
        var z = e.Z.Select(Vec).ToArray(); var zb = e.Zb.Select(Vec).ToArray();
        var eta = Vec(e.Eta); var etab = Vec(e.Etab);
        GE[] MatVec(Q[,] m, GE[] v)
        {
            var o = new GE[d];
            for (int i = 0; i < d; i++) { var acc = new GE(); for (int k = 0; k < d; k++) if (!m[i, k].IsZero) acc.AddScaled(v[k], m[i, k]); o[i] = acc; }
            return o;
        }
        GE[] VecMat(GE[] v, Q[,] m)
        {
            var o = new GE[d];
            for (int k = 0; k < d; k++) { var acc = new GE(); for (int i = 0; i < d; i++) if (!m[i, k].IsZero) acc.AddScaled(v[i], m[i, k]); o[k] = acc; }
            return o;
        }
        GE DotV(GE[] a, GE[] b) { var acc = new GE(); for (int i = 0; i < d; i++) acc.AddScaled(a[i] * b[i], Q.One); return acc; }
        var kern = new Q[n, n][,];
        for (int j = 0; j < n; j++)
            for (int b = 0; b < n; b++)
            {
                if (j == b) continue;
                var k = new Q[d, d];
                for (int a = 0; a < n; a++) { var g = cl.G3(j, a, b); if (g != null) k = QM.Add(k, QM.Scale(QM.Mul(QM.From(g), ms[a]), sig[a])); }
                kern[j, b] = k;
            }
        GE Skin(GE[][] zbx, GE[][] zx)
        {
            var s = new GE();
            for (int j = 0; j < n; j++) for (int b = 0; b < n; b++) if (j != b) s.AddScaled(DotV(zbx[j], MatVec(kern[j, b], zx[b])), sig[j] * sig[b]);
            return s;
        }
        var dZ = Enumerable.Range(0, n).Select(b => MatVec(ms[b], eta)).ToArray();
        var dZb = Enumerable.Range(0, n).Select(j => VecMat(etab, ms[j]).Select(x => x.Scale(-Q.One)).ToArray()).ToArray();
        var dS = Skin(zb, dZ) + Skin(dZb, z);
        // prediction with P1 = L(F) computed from the commutators (not from the kernel)
        var pred = new GE();
        for (int j = 0; j < n; j++)
        {
            var lj = new Q[d, d];
            for (int a = 0; a < n; a++)
                for (int b = a + 1; b < n; b++)
                {
                    var g = cl.G3(j, a, b);
                    if (g == null) continue;
                    var f = QM.Sub(QM.Mul(ms[a], ms[b]), QM.Mul(ms[b], ms[a]));
                    lj = QM.Add(lj, QM.Scale(QM.Mul(QM.From(g), f), sig[a] * sig[b]));
                }
            pred.AddScaled(DotV(zb[j], MatVec(lj, eta)), sig[j]);
            var p2 = new Q[d, d];
            for (int jj = 0; jj < n; jj++) if (jj != j) p2 = QM.Sub(p2, QM.Scale(QM.Mul(ms[jj], kern[jj, j]), sig[jj]));
            pred.AddScaled(DotV(etab, MatVec(p2, z[j])), sig[j]);
        }
        bool ok1 = dS.EqualTo(pred) && !dS.IsZero;
        // compensating term: -(1/N) sum_j g^jj tr( c (eta zetabar_j - zeta_j etabar) X_j ) for arbitrary X_j
        Q c = -Q.One;
        var comp = new GE(); var pred2 = new GE();
        for (int j = 0; j < n; j++)
        {
            var x = new Q[d, d];
            for (int i = 0; i < d; i++) for (int k = 0; k < d; k++) x[i, k] = rnd.Next(-2, 2);
            for (int i = 0; i < d; i++)
                for (int k = 0; k < d; k++)
                {
                    if (x[k, i].IsZero) continue;
                    var ent = (eta[i] * zb[j][k] - z[j][i] * etab[k]).Scale(c);
                    comp.AddScaled(ent, x[k, i] * (-sig[j]) / d);
                }
            pred2.AddScaled(DotV(zb[j], MatVec(x, eta)), c * sig[j] / d);
            pred2.AddScaled(DotV(etab, MatVec(x, z[j])), -c * sig[j] / d);
        }
        bool ok2 = comp.EqualTo(pred2) && !comp.IsZero;
        return (ok1, ok2);
    }

    public static void Run(Ctx ctx)
    {
        var rows = new List<object>();
        Result Rec(Result r)
        {
            rows.Add(new
            {
                r.Label, n = r.N, dimension = r.D, r.P1EqualsL, r.P1Coefficients, r.RankLR, r.RankLRP1, r.RankLRP2, r.LEqualsR,
                remainderEqualsCommutatorFormula = r.RemainderFormula, r.RemainderNonZero, r.LMinusRNonZero, r.Entries,
                literalNormalisationLeavesR = r.LiteralLeavesR, literalNormalisationVanishes = r.LiteralVanishes
            });
            return r;
        }
        foreach (int m in new[] { 2, 3 })
        {
            var cl = new Cl(m);
            var (ch, cp) = GrassmannSigns(cl, 11 + m);
            ctx.Check($"d-grassmann-channels-n={cl.Nv}", ch && cp,
                $"explicit Grassmann algebra: delta_eta(zetabar^j G_jab M^a zeta^b) = zetabar^j L(F)_j eta + etabar P2_b zeta^b with L(F)_j = sum_(a<b) G_jab F^ab (one-sided, G left of F): {ch}; compensating term -(1/N) g^jj tr(c (eta zetabar_j - zeta_j etabar) X_j) = (c/N)[zetabar^j X_j eta - etabar X_j zeta^j]: {cp}");
        }
        var generic = new List<Result>();
        generic.Add(Rec(Analyse(new Cl(2), 1, false, 21, ctx.Po, "n=4, W=1, draft setting (dense integer M_a)")));
        generic.Add(Rec(Analyse(new Cl(2), 2, false, 22, ctx.Po, "n=4, W=2, draft setting (dense integer M_a)")));
        generic.Add(Rec(Analyse(new Cl(3), 1, false, 23, ctx.Po, "n=6, W=1, draft setting (dense integer M_a)")));
        generic.Add(Rec(Analyse(new Cl(7), 1, false, 24, ctx.Po, "n=14, W=1, draft setting (dense integer M_a on Cl(7,7))")));
        generic.Add(Rec(Analyse(new Cl(7), 1, false, 25, ctx.Po, "n=14, W=1, draft setting, second sample")));
        var internals = new List<Result>();
        internals.Add(Rec(Analyse(new Cl(2), 2, true, 31, ctx.Po, "n=4, W=2, internal model")));
        internals.Add(Rec(Analyse(new Cl(3), 2, true, 32, ctx.Po, "n=6, W=2, internal model")));
        ctx.Tables["partDSamples"] = rows;

        ctx.Check("d-kinetic-variation-is-one-sided", generic.All(r => r.P1EqualsL && !r.LZero),
            "all draft-setting samples (n = 4, 6 and two dense samples on Cl(7,7)): the (zetabar, eta) channel of the variation of the minimal vector-spinor kinetic term under delta zeta = d_A eta is exactly L(F)_j = sum_(a<b) G_jab F^ab, non-zero");
        ctx.Check("d-cancelling-member-is-L-alone", generic.All(r => r.RankLR == 2 && r.P1Coefficients == "(1, 0)" && !r.LEqualsR && r.LMinusRNonZero > 0),
            "all draft-setting samples: L(F) and R(F) are linearly independent and the unique member a L + b R equal to the (zetabar, eta) channel is (a, b) = (1, 0): L alone = -(1/2)(E3A + E3C'), an equal mixture of the anticommutator-type and commutator-type contractions, NOT the anticommutator type. Non-zero entries of L - R: " + string.Join(", ", generic.Select(r => $"{r.LMinusRNonZero}/{r.Entries}")));
        ctx.Check("d-no-member-cancels-both-channels", generic.All(r => r.RemainderFormula && !r.RemainderZero && r.RankLRP2 == 3),
            "all draft-setting samples: the (etabar, zeta) channel is -L(F) - sum [T^j, G_jab] M^a exactly; the remainder is non-zero and the channel is not in span{L, R} (rank of {L, R, P2} = 3). Since the compensating variation feeds +EL into one channel and -EL into the other, no member of span{L, R} cancels both. Non-zero remainder entries: " + string.Join(", ", generic.Select(r => $"{r.RemainderNonZero}/{r.Entries}")));
        ctx.Check("d-anticommutator-type-only-in-commuting-case", internals.All(r => r.P1EqualsL && r.LEqualsR && r.RemainderZero && !r.LZero && r.LiteralLeavesR && !r.LiteralVanishes && r.RankLR == 1)
                                                               && generic.All(r => r.LiteralLeavesR && !r.LiteralVanishes),
            "internal model (M_a = 1 (x) m_a, n = 4, 6): L = R, the commutator-type contraction vanishes, the remainder is zero, so the anticommutator type does cancel there; but with the literal normalisations (kinetic -nE/N, EL = nE E3A(F), delta varpi = -(eta zetabar - zeta etabar)) the (zetabar, eta) channel sum is (nE/N) R(F), non-zero: off by a factor 2. In the draft setting the same literal sum is (nE/N) R(F) as well, non-zero");
    }
}
