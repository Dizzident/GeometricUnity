namespace P662;

/// <summary>Four-dimensional field space: one right-handed vector-spinor psi_mu (8 complex components) and n
/// left-handed Weyl fields (2 components each), all in one internal component. Metric (+,-,-,-), chiral
/// gamma matrices. A quadratic first-order term is a Hermitian matrix K(p) = p_mu K^mu on C^(8+2n).</summary>
public sealed class Fields
{
    public readonly int NWeyl;
    public readonly int N;
    public static readonly int[] Eta = { 1, -1, -1, -1 };
    public readonly GQ[][,] GamUp = new GQ[4][,];
    public readonly GQ[][,] GamDn = new GQ[4][,];
    public readonly GQ[,] G5;
    public readonly int[] RRows;  // rows of the 4-spinor carrying the right-handed block
    public readonly int[] LRows;
    public readonly GQ[][,] Psi = new GQ[4][,];     // 4 x N embeddings of psi_mu
    public readonly GQ[][,] PsiHat = new GQ[4][,];  // gamma-traceless part
    public readonly GQ[,] Lam;                       // gamma^mu psi_mu (left-handed)
    public readonly GQ[][,] F;                       // F[0] = Lam, F[I] = I-th Weyl field

    public Fields(int nWeyl)
    {
        NWeyl = nWeyl; N = 8 + 2 * nWeyl;
        var s = new GQ[3][,];
        s[0] = new GQ[,] { { 0, 1 }, { 1, 0 } };
        s[1] = new GQ[,] { { 0, -GQ.I }, { GQ.I, 0 } };
        s[2] = new GQ[,] { { 1, 0 }, { 0, -1 } };
        GamUp[0] = LA.Zero(4, 4);
        for (int i = 0; i < 2; i++) { GamUp[0][i, 2 + i] = GQ.One; GamUp[0][2 + i, i] = GQ.One; }
        for (int k = 0; k < 3; k++)
        {
            GamUp[k + 1] = LA.Zero(4, 4);
            for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++)
            {
                GamUp[k + 1][i, 2 + j] = s[k][i, j];
                GamUp[k + 1][2 + i, j] = -s[k][i, j];
            }
        }
        for (int m = 0; m < 4; m++) GamDn[m] = LA.Scale(GamUp[m], Eta[m]);
        G5 = LA.Scale(LA.Mul(LA.Mul(GamUp[0], GamUp[1]), LA.Mul(GamUp[2], GamUp[3])), GQ.I);
        var rr = new List<int>(); var lr = new List<int>();
        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 4; j++) if (i != j && !G5[i, j].IsZero) throw new InvalidOperationException("g5 not diagonal");
            if (G5[i, i] == GQ.One) rr.Add(i); else if (G5[i, i] == -GQ.One) lr.Add(i); else throw new InvalidOperationException("g5");
        }
        RRows = rr.ToArray(); LRows = lr.ToArray();
        for (int m = 0; m < 4; m++)
        {
            Psi[m] = LA.Zero(4, N);
            for (int sp = 0; sp < 2; sp++) Psi[m][RRows[sp], 2 * m + sp] = GQ.One;
        }
        Lam = LA.Zero(4, N);
        for (int m = 0; m < 4; m++) Lam = LA.Add(Lam, LA.Mul(GamUp[m], Psi[m]));
        var quarter = new GQ(new Q(1, 4), Q.Zero);
        for (int m = 0; m < 4; m++) PsiHat[m] = LA.Sub(Psi[m], LA.Scale(LA.Mul(GamDn[m], Lam), quarter));
        F = new GQ[nWeyl + 1][,];
        F[0] = Lam;
        for (int w = 1; w <= nWeyl; w++)
        {
            F[w] = LA.Zero(4, N);
            for (int sp = 0; sp < 2; sp++) F[w][LRows[sp], 8 + 2 * (w - 1) + sp] = GQ.One;
        }
    }

    public GQ[,] Slash(Q[] p)
    {
        var m = LA.Zero(4, 4);
        for (int mu = 0; mu < 4; mu++) if (!p[mu].IsZero) m = LA.Add(m, LA.Scale(GamUp[mu], p[mu]));
        return m;
    }

    /// <summary>X^dagger gamma^0 G Y.</summary>
    public GQ[,] Sesq(GQ[,] x, GQ[,] g, GQ[,] y) => LA.Mul(LA.Dagger(x), LA.Mul(GamUp[0], g), y);

    public GQ[,] PDot(Q[] p, GQ[][,] x)
    {
        var m = LA.Zero(4, N);
        for (int mu = 0; mu < 4; mu++) if (!p[mu].IsZero) m = LA.Add(m, LA.Scale(x[mu], p[mu] * Eta[mu]));
        return m;
    }

    private static readonly GQ[,] Id4 = LA.Id(4);

    // ---- words of the task ("T basis") ----
    public GQ[,] T1(Q[] p)
    {
        var m = LA.Zero(N, N); var ps = Slash(p);
        for (int mu = 0; mu < 4; mu++) m = LA.Add(m, LA.Scale(Sesq(Psi[mu], ps, Psi[mu]), Eta[mu]));
        return m;
    }
    public GQ[,] T2(Q[] p) => Sesq(Lam, Id4, PDot(p, Psi));
    public GQ[,] T3(Q[] p) => Sesq(Lam, Slash(p), Lam);
    public GQ[,] X1(int w, Q[] p) => Sesq(F[w], Id4, PDot(p, Psi));
    public GQ[,] X2(int w, Q[] p) => Sesq(F[w], Slash(p), Lam);

    // ---- irreducible words ----
    public GQ[,] Qw(Q[] p)
    {
        var m = LA.Zero(N, N); var ps = Slash(p);
        for (int mu = 0; mu < 4; mu++) m = LA.Add(m, LA.Scale(Sesq(PsiHat[mu], ps, PsiHat[mu]), Eta[mu]));
        return m;
    }
    public GQ[,] Y(int i, Q[] p) => Sesq(F[i], Id4, PDot(p, PsiHat));
    public GQ[,] Z(int i, int j, Q[] p) => Sesq(F[i], Slash(p), F[j]);

    /// <summary>K = a Q + sum_I (b_I Y_I + h.c.) + sum_IJ A_IJ Z_IJ, indices 0..n (0 = gamma-trace of psi).</summary>
    public GQ[,] KIrr(Q a, GQ[] b, GQ[,] A, Q[] p)
    {
        var m = LA.Scale(Qw(p), a);
        for (int i = 0; i <= NWeyl; i++)
        {
            if (!b[i].IsZero)
            {
                var y = Y(i, p);
                m = LA.Add(m, LA.Add(LA.Scale(y, b[i]), LA.Scale(LA.Dagger(y), b[i].Conj)));
            }
            for (int j = 0; j <= NWeyl; j++) if (!A[i, j].IsZero) m = LA.Add(m, LA.Scale(Z(i, j, p), A[i, j]));
        }
        return m;
    }

    /// <summary>K in the T basis: c1 T1 + (c2 T2 + h.c.) + c3 T3 + sum_w (x1 X1 + x2 X2 + h.c.) + W_vw Z_vw.</summary>
    public GQ[,] KT(Q c1, GQ c2, Q c3, GQ[] x1, GQ[] x2, GQ[,] W, Q[] p)
    {
        var m = LA.Scale(T1(p), c1);
        var t2 = T2(p);
        m = LA.Add(m, LA.Add(LA.Scale(t2, c2), LA.Scale(LA.Dagger(t2), c2.Conj)));
        m = LA.Add(m, LA.Scale(T3(p), c3));
        for (int w = 1; w <= NWeyl; w++)
        {
            var a1 = X1(w, p); var a2 = X2(w, p);
            m = LA.Add(m, LA.Add(LA.Scale(a1, x1[w - 1]), LA.Scale(LA.Dagger(a1), x1[w - 1].Conj)));
            m = LA.Add(m, LA.Add(LA.Scale(a2, x2[w - 1]), LA.Scale(LA.Dagger(a2), x2[w - 1].Conj)));
            for (int v = 1; v <= NWeyl; v++) if (!W[w - 1, v - 1].IsZero) m = LA.Add(m, LA.Scale(Z(w, v, p), W[w - 1, v - 1]));
        }
        return m;
    }

    public static Q[] Unit(int mu) { var p = new Q[4]; for (int i = 0; i < 4; i++) p[i] = i == mu ? Q.One : Q.Zero; return p; }

    /// <summary>Lorentz generator (rho,sigma) on the field space; vecSign fixes the relative convention of the
    /// vector and spinor actions.</summary>
    public (GQ[,] D, Q[,] M) Generator(int rho, int sigma, int vecSign)
    {
        var half = new GQ(new Q(1, 2), Q.Zero);
        var s = LA.Scale(LA.Mul(GamDn[rho], GamDn[sigma]), half); // rho != sigma
        var mv = new Q[4, 4];
        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) mv[i, j] = Q.Zero;
        mv[rho, sigma] = mv[rho, sigma] + vecSign * Eta[rho];
        mv[sigma, rho] = mv[sigma, rho] - vecSign * Eta[sigma];
        var d = LA.Zero(N, N);
        for (int mu = 0; mu < 4; mu++)
            for (int nu = 0; nu < 4; nu++)
                for (int a = 0; a < 2; a++)
                    for (int b = 0; b < 2; b++)
                    {
                        GQ v = GQ.Zero;
                        if (mu == nu) v = v + s[RRows[a], RRows[b]];
                        if (a == b) v = v + mv[mu, nu];
                        d[2 * mu + a, 2 * nu + b] = v;
                    }
        for (int w = 0; w < NWeyl; w++)
            for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) d[8 + 2 * w + a, 8 + 2 * w + b] = s[LRows[a], LRows[b]];
        return (d, mv);
    }

    /// <summary>Residual of the invariance condition D^dagger K(p) + K(p) D + K(delta p) for a word.</summary>
    public bool Invariant(Func<Q[], GQ[,]> word, int vecSign)
    {
        var p = new Q[] { 3, new Q(-2, 5), 7, new Q(1, 3) };
        for (int r = 0; r < 4; r++) for (int s = r + 1; s < 4; s++)
        {
            var (d, mv) = Generator(r, s, vecSign);
            var dp = new Q[4];
            for (int mu = 0; mu < 4; mu++) { dp[mu] = Q.Zero; for (int nu = 0; nu < 4; nu++) dp[mu] = dp[mu] + mv[mu, nu] * p[nu]; }
            var k = word(p);
            var res = LA.Add(LA.Add(LA.Mul(LA.Dagger(d), k), LA.Mul(k, d)), word(dp));
            if (!LA.IsZero(res)) return false;
        }
        return true;
    }

    /// <summary>Helicity basis (columns) and labels 2h for momentum along the third axis.</summary>
    public (GQ[,] S, int[] TwoH) HelicityBasis(int vecSign)
    {
        var s = LA.Zero(N, N);
        int col = 0;
        void Put(Action<GQ[,], int> fill) { fill(s, col); col++; }
        for (int sp = 0; sp < 2; sp++)
        {
            int q = sp;
            Put((m, c) => m[2 * 0 + q, c] = GQ.One);
            Put((m, c) => m[2 * 3 + q, c] = GQ.One);
            Put((m, c) => { m[2 * 1 + q, c] = GQ.One; m[2 * 2 + q, c] = GQ.I; });
            Put((m, c) => { m[2 * 1 + q, c] = GQ.One; m[2 * 2 + q, c] = -GQ.I; });
        }
        for (int w = 0; w < NWeyl; w++) for (int sp = 0; sp < 2; sp++) { int q = 8 + 2 * w + sp; Put((m, c) => m[q, c] = GQ.One); }
        var (d, _) = Generator(1, 2, vecSign);
        var ds = LA.Mul(d, s);
        var twoH = new int[N];
        for (int c = 0; c < N; c++)
        {
            GQ? ev = null;
            for (int i = 0; i < N; i++)
            {
                if (s[i, c].IsZero) { if (!ds[i, c].IsZero) throw new InvalidOperationException("not an eigenvector"); continue; }
                var e = ds[i, c] / s[i, c];
                if (ev is null) ev = e; else if (ev.Value != e) throw new InvalidOperationException("not an eigenvector");
            }
            // eigenvalue = -i h  ->  2h = 2 i * eigenvalue
            var th = ev!.Value * GQ.I * new GQ(2, Q.Zero);
            if (!th.IsReal || !th.Re.D.IsOne) throw new InvalidOperationException("helicity");
            twoH[c] = (int)th.Re.N;
        }
        return (s, twoH);
    }
}

public sealed class BlockResult
{
    public int Size;
    public int CommonKernel;      // field combinations absent from the action
    public int GaugeDim;          // first-order gauge directions
    public int ReducedSize;
    public int InfiniteRoots;     // constraints
    public bool Unclassified;     // singular with no first-order gauge direction
    public bool OffCone;
    public int[] Alg = new int[2];   // algebraic multiplicity at E/k = +1, -1
    public int[] Geo = new int[2];
    public int[] Pos = new int[2];
    public int[] Neg = new int[2];
    public int[] Nul = new int[2];
    public bool Defective => Alg[0] != Geo[0] || Alg[1] != Geo[1];
    public bool Healthy => !Unclassified && !OffCone && !Defective && Neg[0] + Neg[1] == 0 && Nul[0] + Nul[1] == 0;
    public string Describe() =>
        $"size {Size}, absent {CommonKernel}, gauge {GaugeDim}, reduced {ReducedSize}, constraints {InfiniteRoots}, " +
        $"root+1: alg {Alg[0]} geo {Geo[0]} (+{Pos[0]},-{Neg[0]},0:{Nul[0]}), root-1: alg {Alg[1]} geo {Geo[1]} (+{Pos[1]},-{Neg[1]},0:{Nul[1]})" +
        (Unclassified ? ", UNCLASSIFIED-SINGULAR" : "") + (OffCone ? ", OFF-CONE" : "");
}

public static class Pencil
{
    private static GQ[,] PencilAt(GQ[,] a, GQ[,] b, Q e) => LA.Sub(LA.Scale(a, e), b);

    private static bool Regular(GQ[,] a, GQ[,] b)
    {
        int r = a.GetLength(0);
        if (r == 0) return true;
        for (int i = 0; i <= r; i++) if (!LA.Det(PencilAt(a, b, 2 + i)).IsZero) return true;
        return false;
    }

    /// <summary>Complement, inside span(cols of big), of span(cols of small); small must lie in span(big).</summary>
    private static GQ[,] ComplementCols(GQ[,] small, GQ[,] big)
    {
        var st = LA.HStack(small, big);
        var (_, piv) = LA.Rref(st);
        int ns = small.GetLength(1);
        return LA.Cols(big, piv.Where(c => c >= ns).Select(c => c - ns));
    }

    /// <summary>Analysis of the Hermitian pencil E*A - k*B (see predictions_before_run.txt for the criteria).</summary>
    public static BlockResult Analyze(GQ[,] a0, GQ[,] b0)
    {
        int m = a0.GetLength(0);
        var res = new BlockResult { Size = m };
        if (!LA.IsHermitian(a0) || !LA.IsHermitian(b0)) throw new ArgumentException("pencil not Hermitian");
        var a = a0; var b = b0;
        for (int iter = 0; iter < 6; iter++)
        {
            int r = a.GetLength(0);
            if (r == 0) break;
            // (i) common kernel
            var ck = LA.NullSpace(LA.VStack(a, b));
            if (ck.GetLength(1) > 0)
            {
                res.CommonKernel += ck.GetLength(1);
                var u = ComplementCols(ck, LA.Id(r));
                a = LA.Mul(LA.Dagger(u), a, u); b = LA.Mul(LA.Dagger(u), b, u);
                continue;
            }
            if (Regular(a, b)) break;
            // (ii) first-order gauge directions v = E v0 + k v1:  A v0 = 0, B v1 = 0, A v1 = B v0
            var z = LA.Zero(r, r);
            var sys = LA.VStack(LA.HStack(a, z), LA.HStack(z, b), LA.HStack(LA.Scale(b, -GQ.One), a));
            var ns = LA.NullSpace(sys);
            int g = ns.GetLength(1);
            if (g == 0) { res.Unclassified = true; break; }
            var v0 = LA.Zero(r, g); var v1 = LA.Zero(r, g);
            for (int c = 0; c < g; c++) for (int i = 0; i < r; i++) { v0[i, c] = ns[i, c]; v1[i, c] = ns[r + i, c]; }
            var cons = LA.Mul(LA.Dagger(v0), b);
            var kc = LA.NullSpace(cons);
            var v = LA.HStack(v0, v1);
            var (_, pv) = LA.Rref(v);
            var vind = LA.Cols(v, pv);
            if (!LA.IsZero(LA.Mul(cons, vind))) { res.Unclassified = true; break; }
            if (!LA.IsZero(LA.Mul(LA.Dagger(kc), a, vind)) || !LA.IsZero(LA.Mul(LA.Dagger(kc), b, vind))) { res.Unclassified = true; break; }
            var w = ComplementCols(vind, kc);
            res.GaugeDim += g;
            a = LA.Mul(LA.Dagger(w), a, w); b = LA.Mul(LA.Dagger(w), b, w);
        }
        int rr = a.GetLength(0);
        res.ReducedSize = rr;
        if (res.Unclassified) return res;
        if (!Regular(a, b)) { res.Unclassified = true; return res; }
        if (rr == 0) return res;
        var xs = new Q[rr + 1]; var ys = new Q[rr + 1];
        for (int i = 0; i <= rr; i++)
        {
            xs[i] = 2 + i;
            var d = LA.Det(PencilAt(a, b, xs[i]));
            if (!d.IsReal) throw new InvalidOperationException("non-real determinant");
            ys[i] = d.Re;
        }
        var poly = LA.Interpolate(xs, ys);
        int deg = LA.Degree(poly);
        res.InfiniteRoots = rr - deg;
        var cur = poly.Take(deg + 1).ToArray();
        Q[] roots = { Q.One, -Q.One };
        for (int t = 0; t < 2; t++)
        {
            while (cur.Length > 1 && LA.PolyEval(cur, roots[t]).IsZero) { cur = LA.DivideByRoot(cur, roots[t]); res.Alg[t]++; }
            var ker = LA.NullSpace(PencilAt(a, b, roots[t]));
            res.Geo[t] = ker.GetLength(1);
            if (res.Geo[t] > 0)
            {
                var (p, n, zc) = LA.Inertia(LA.Mul(LA.Dagger(ker), a, ker));
                res.Pos[t] = p; res.Neg[t] = n; res.Nul[t] = zc;
            }
        }
        if (cur.Length > 1) res.OffCone = true;
        return res;
    }
}

public sealed class MemberResult
{
    public Dictionary<int, BlockResult> Blocks = new(); // key 2h
    public bool Healthy => Blocks.Values.All(b => b.Healthy);
    public bool Strict => Healthy && Blocks.Values.All(b => b.CommonKernel == 0);
    public bool Regular => Blocks.Values.All(b => b.GaugeDim == 0 && b.CommonKernel == 0 && !b.Unclassified);
    public int GaugeTotal => Blocks.Values.Sum(b => b.GaugeDim);
    public int N32 => Blocks[3].Pos[0] + Blocks[3].Pos[1];
    public int N12 => Blocks[1].Pos[0] + Blocks[1].Pos[1];
    public bool Mirror => Blocks[3].Pos[0] == Blocks[-3].Pos[1] && Blocks[3].Pos[1] == Blocks[-3].Pos[0]
                          && Blocks[1].Pos[0] == Blocks[-1].Pos[1] && Blocks[1].Pos[1] == Blocks[-1].Pos[0]
                          && Blocks[3].Neg[0] == Blocks[-3].Neg[1] && Blocks[1].Neg[0] == Blocks[-1].Neg[1]
                          && Blocks[1].Neg[1] == Blocks[-1].Neg[0];
    public int NegTotal => Blocks.Values.Sum(b => b.Neg[0] + b.Neg[1]);
    public bool AnyDefective => Blocks.Values.Any(b => b.Defective);
    public string Summary() =>
        $"healthy={Healthy} strict={Strict} N3/2={N32} N1/2={N12} [h=+1/2 roots: +1:{Blocks[1].Pos[0]} -1:{Blocks[1].Pos[1]}] neg={NegTotal} defective={AnyDefective} gauge={GaugeTotal}";
}

public static class Member
{
    public static MemberResult Analyze(Fields f, GQ[,] a, GQ[,] b, GQ[,] s, int[] twoH)
    {
        var ah = LA.Mul(LA.Dagger(s), a, s);
        var bh = LA.Mul(LA.Dagger(s), b, s);
        int n = f.N;
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            if (twoH[i] != twoH[j] && (!ah[i, j].IsZero || !bh[i, j].IsZero)) throw new InvalidOperationException("helicity blocks mix");
        var res = new MemberResult();
        foreach (int h in new[] { 3, 1, -1, -3 })
        {
            var idx = Enumerable.Range(0, n).Where(i => twoH[i] == h).ToList();
            var ab = LA.Zero(idx.Count, idx.Count); var bb = LA.Zero(idx.Count, idx.Count);
            for (int i = 0; i < idx.Count; i++) for (int j = 0; j < idx.Count; j++) { ab[i, j] = ah[idx[i], idx[j]]; bb[i, j] = bh[idx[i], idx[j]]; }
            res.Blocks[h] = Pencil.Analyze(ab, bb);
        }
        return res;
    }
}
