namespace P669;

/// <summary>Element of a Grassmann algebra truncated at degree 2, exact rational coefficients.
/// Degree-1 generators carry a weight (+1 unbarred, -1 barred, 0 auxiliary) used by the momentum model:
/// the derivative d_a multiplies a monomial by u_a times the sum of its weights.</summary>
public sealed class GE
{
    /// <summary>Statistics switch used only by the declared variant V2: true makes the generators commute.</summary>
    [ThreadStatic] public static bool Commuting;

    public Q C0;
    public readonly Dictionary<int, Q> C1;
    public readonly Dictionary<long, Q> C2;

    public GE()
    {
        C1 = new Dictionary<int, Q>();
        C2 = new Dictionary<long, Q>();
    }

    public GE(Q c0) : this() { C0 = c0; }

    public static long Key(int i, int j) => ((long)i << 24) | (uint)j;
    public static (int i, int j) Unkey(long k) => ((int)(k >> 24), (int)(k & 0xFFFFFF));

    public static GE Gen(int i) => Gen(i, Q.One);

    public static GE Gen(int i, Q c)
    {
        var g = new GE();
        if (!c.IsZero) g.C1[i] = c;
        return g;
    }

    public bool IsZero => C0.IsZero && C1.Count == 0 && C2.Count == 0;

    public GE Copy()
    {
        var r = new GE(C0);
        foreach (var kv in C1) r.C1[kv.Key] = kv.Value;
        foreach (var kv in C2) r.C2[kv.Key] = kv.Value;
        return r;
    }

    private static void Acc<TK>(Dictionary<TK, Q> d, TK k, Q v) where TK : notnull
    {
        if (v.IsZero) return;
        if (d.TryGetValue(k, out var w))
        {
            w += v;
            if (w.IsZero) d.Remove(k); else d[k] = w;
        }
        else d[k] = v;
    }

    /// <summary>this += s * o (in place).</summary>
    public GE AddScaled(GE o, Q s)
    {
        if (s.IsZero) return this;
        C0 += o.C0 * s;
        foreach (var kv in o.C1) Acc(C1, kv.Key, kv.Value * s);
        foreach (var kv in o.C2) Acc(C2, kv.Key, kv.Value * s);
        return this;
    }

    public static GE operator +(GE a, GE b) => a.Copy().AddScaled(b, Q.One);
    public static GE operator -(GE a, GE b) => a.Copy().AddScaled(b, -Q.One);
    public static GE operator -(GE a) => new GE().AddScaled(a, -Q.One);
    public GE Scale(Q s) => new GE().AddScaled(this, s);

    /// <summary>Ordered product, truncated at degree 2.</summary>
    public static GE operator *(GE a, GE b)
    {
        var r = new GE(a.C0 * b.C0);
        if (!a.C0.IsZero)
        {
            foreach (var kv in b.C1) Acc(r.C1, kv.Key, a.C0 * kv.Value);
            foreach (var kv in b.C2) Acc(r.C2, kv.Key, a.C0 * kv.Value);
        }
        if (!b.C0.IsZero)
        {
            foreach (var kv in a.C1) Acc(r.C1, kv.Key, kv.Value * b.C0);
            foreach (var kv in a.C2) Acc(r.C2, kv.Key, kv.Value * b.C0);
        }
        if (a.C1.Count > 0 && b.C1.Count > 0)
        {
            bool comm = Commuting;
            foreach (var x in a.C1)
                foreach (var y in b.C1)
                {
                    int i = x.Key, j = y.Key;
                    if (i == j)
                    {
                        if (!comm) continue;
                        Acc(r.C2, Key(i, i), x.Value * y.Value);
                    }
                    else if (i < j) Acc(r.C2, Key(i, j), x.Value * y.Value);
                    else Acc(r.C2, Key(j, i), comm ? x.Value * y.Value : -(x.Value * y.Value));
                }
        }
        return r;
    }

    public GE Deriv(Q ua, IReadOnlyList<int> weights)
    {
        var r = new GE();
        if (ua.IsZero) return r;
        foreach (var kv in C1)
        {
            int w = weights[kv.Key];
            if (w != 0) r.C1[kv.Key] = kv.Value * ua * w;
        }
        foreach (var kv in C2)
        {
            var (i, j) = Unkey(kv.Key);
            int w = weights[i] + weights[j];
            if (w != 0) r.C2[kv.Key] = kv.Value * ua * w;
        }
        return r;
    }

    public bool EqualTo(GE o) => (this - o).IsZero;

    /// <summary>The degree-2 part only.</summary>
    public GE Deg2()
    {
        var r = new GE();
        foreach (var kv in C2) r.C2[kv.Key] = kv.Value;
        return r;
    }
}

/// <summary>Square matrix over the truncated Grassmann algebra; null entries are zero.</summary>
public sealed class SM
{
    public readonly int D;
    public readonly GE?[,] A;

    public SM(int d) { D = d; A = new GE?[d, d]; }

    public GE Get(int i, int j) => A[i, j] ?? new GE();

    public void AddTo(int i, int j, GE x, Q s)
    {
        if (x.IsZero || s.IsZero) return;
        var cur = A[i, j];
        if (cur == null) { cur = new GE(); A[i, j] = cur; }
        cur.AddScaled(x, s);
        if (cur.IsZero) A[i, j] = null;
    }

    public SM Copy()
    {
        var r = new SM(D);
        for (int i = 0; i < D; i++) for (int j = 0; j < D; j++) if (A[i, j] != null) r.A[i, j] = A[i, j]!.Copy();
        return r;
    }

    public static SM operator +(SM a, SM b)
    {
        var r = a.Copy();
        for (int i = 0; i < a.D; i++) for (int j = 0; j < a.D; j++) if (b.A[i, j] != null) r.AddTo(i, j, b.A[i, j]!, Q.One);
        return r;
    }

    public static SM operator -(SM a, SM b)
    {
        var r = a.Copy();
        for (int i = 0; i < a.D; i++) for (int j = 0; j < a.D; j++) if (b.A[i, j] != null) r.AddTo(i, j, b.A[i, j]!, -Q.One);
        return r;
    }

    public SM Scale(Q s)
    {
        var r = new SM(D);
        for (int i = 0; i < D; i++) for (int j = 0; j < D; j++) if (A[i, j] != null) r.AddTo(i, j, A[i, j]!, s);
        return r;
    }

    public static SM operator *(SM a, SM b)
    {
        int d = a.D;
        var r = new SM(d);
        for (int i = 0; i < d; i++)
            for (int k = 0; k < d; k++)
            {
                var x = a.A[i, k];
                if (x == null) continue;
                for (int j = 0; j < d; j++)
                {
                    var y = b.A[k, j];
                    if (y == null) continue;
                    r.AddTo(i, j, x * y, Q.One);
                }
            }
        return r;
    }

    public SM Comm(SM o) => this * o - o * this;

    public SM Deriv(Q ua, IReadOnlyList<int> w)
    {
        var r = new SM(D);
        for (int i = 0; i < D; i++)
            for (int j = 0; j < D; j++)
                if (A[i, j] != null)
                {
                    var e = A[i, j]!.Deriv(ua, w);
                    if (!e.IsZero) r.A[i, j] = e;
                }
        return r;
    }

    public bool IsZero
    {
        get
        {
            foreach (var x in A) if (x != null && !x.IsZero) return false;
            return true;
        }
    }
}

public sealed class Blocks
{
    public required Q[,] Zz, Zn, Nz, Nn;
    public int Leftover;
}

/// <summary>The literal odd extension of the first-order action on (N|1) supermatrices, quadratic order in the odd
/// fields. Conventions C0-C5 of the exploration's prediction file (restated in STUDY.md section 1).</summary>
public sealed class Engine
{
    public readonly Cl Cl;
    public readonly int Nv, Ns;
    public readonly List<int> W = new();
    public readonly int[][] Z, Zb;
    public readonly int[] Nu, Nub, Eta, Etab, Dummy;
    private readonly Dictionary<int, (int kind, int idx)> _where = new();

    private int NewGen(int weight) { W.Add(weight); return W.Count - 1; }

    public Engine(Cl cl)
    {
        Cl = cl; Nv = cl.Nv; Ns = cl.Ns;
        Z = new int[Nv][]; Zb = new int[Nv][];
        for (int j = 0; j < Nv; j++) { Z[j] = new int[Ns]; for (int a = 0; a < Ns; a++) { Z[j][a] = NewGen(+1); _where[Z[j][a]] = (0, j * Ns + a); } }
        for (int j = 0; j < Nv; j++) { Zb[j] = new int[Ns]; for (int a = 0; a < Ns; a++) { Zb[j][a] = NewGen(-1); _where[Zb[j][a]] = (1, j * Ns + a); } }
        Nu = new int[Ns]; Nub = new int[Ns]; Eta = new int[Ns]; Etab = new int[Ns];
        for (int a = 0; a < Ns; a++) { Nu[a] = NewGen(+1); _where[Nu[a]] = (2, a); }
        for (int a = 0; a < Ns; a++) { Nub[a] = NewGen(-1); _where[Nub[a]] = (3, a); }
        for (int a = 0; a < Ns; a++) Eta[a] = NewGen(+1);
        for (int a = 0; a < Ns; a++) Etab[a] = NewGen(-1);
        int need = Nv * (Ns * Ns + 1);
        int pn = 2;
        while (pn * (pn - 1) / 2 < need) pn++;
        Dummy = new int[pn];
        for (int k = 0; k < pn; k++) Dummy[k] = NewGen(0);
    }

    /// <summary>Supermatrices [[T_J, zeta_J],[zetabar_J, t_J]] (lower form index J).</summary>
    public SM[] Pi(Q[][,] t, Q[] tl, bool withFermions = true, bool bar = true)
    {
        var res = new SM[Nv];
        for (int j = 0; j < Nv; j++)
        {
            var m = new SM(Ns + 1);
            for (int i = 0; i < Ns; i++)
                for (int k = 0; k < Ns; k++)
                    if (!t[j][i, k].IsZero) m.A[i, k] = new GE(t[j][i, k]);
            if (!tl[j].IsZero) m.A[Ns, Ns] = new GE(tl[j]);
            if (withFermions)
                for (int i = 0; i < Ns; i++)
                {
                    m.A[i, Ns] = GE.Gen(Z[j][i]);
                    if (bar) m.A[Ns, i] = GE.Gen(Zb[j][i]);
                }
            res[j] = m;
        }
        return res;
    }

    public SM NMat(bool bar = true)
    {
        var m = new SM(Ns + 1);
        for (int i = 0; i < Ns; i++)
        {
            m.A[i, Ns] = GE.Gen(Nu[i]);
            if (bar) m.A[Ns, i] = GE.Gen(Nub[i]);
        }
        return m;
    }

    /// <summary>That_J = e^N Pi_J e^-N - (d_J e^N) e^-N truncated at degree 2, N = [[0,nu],[nubar,0]].</summary>
    public SM[] Dress(SM[] pi, Q[] u, bool bar = true)
    {
        var nm = NMat(bar);
        var res = new SM[Nv];
        for (int j = 0; j < Nv; j++)
        {
            var c1 = nm.Comm(pi[j]);
            var c2 = nm.Comm(c1).Scale(Q.Of(1, 2));
            var dn = nm.Deriv(u[j], W);
            var c3 = nm.Comm(dn).Scale(Q.Of(1, 2));
            res[j] = pi[j] + c1 + c2 - dn - c3;
        }
        return res;
    }

    private SM LeftG(SP g, SM x, Q s)
    {
        // diag(g, 0) * x
        var r = new SM(Ns + 1);
        for (int i = 0; i < Ns; i++)
        {
            int k = g.C[i];
            Q c = s * g.S[i];
            for (int j = 0; j <= Ns; j++) if (x.A[k, j] != null) r.AddTo(i, j, x.A[k, j]!, c);
        }
        return r;
    }

    private SM RightG(SM x, SP g, Q s)
    {
        // x * diag(g, 0)
        var r = new SM(Ns + 1);
        for (int k = 0; k < Ns; k++)
        {
            int j = g.C[k];
            Q c = s * g.S[k];
            for (int i = 0; i <= Ns; i++) if (x.A[i, k] != null) r.AddTo(i, j, x.A[i, k]!, c);
        }
        return r;
    }

    /// <summary>-(1/N) str(A B) (or tr for the declared statistics variants).</summary>
    public GE Pairing(SM a, SM b, bool str)
    {
        var acc = new GE();
        for (int i = 0; i <= Ns; i++)
        {
            Q sgn = (i == Ns && str) ? -Q.One : Q.One;
            for (int k = 0; k <= Ns; k++)
            {
                var x = a.A[i, k]; if (x == null) continue;
                var y = b.A[k, i]; if (y == null) continue;
                acc.AddScaled(x * y, sgn);
            }
        }
        return acc.Scale(Q.Of(-1, Ns));
    }

    /// <summary>I = &lt;TT, nE O(1/2 dTT + c3 TT^TT)&gt; + kappa/2 &lt;TT,TT&gt;,
    /// O(W)_J = -sum_{a&lt;b} g^aa g^bb (cL Ghat_Jab W_ab + cR W_ab Ghat_Jab), &lt;A,B&gt; = sum_J g^JJ p(A_J,B_J).</summary>
    public (GE kin, GE cub, GE mass) Action(SM[] tt, Q[] u, Q nE, Q kappa, Q cL, Q cR, Q c3, bool str = true)
    {
        var sig = Cl.Sig;
        var kin = new GE(); var cub = new GE();
        var dT = new SM?[Nv, Nv]; var ww = new SM?[Nv, Nv];
        for (int a = 0; a < Nv; a++)
            for (int b = a + 1; b < Nv; b++)
            {
                dT[a, b] = tt[b].Deriv(u[a], W) - tt[a].Deriv(u[b], W);
                ww[a, b] = tt[a].Comm(tt[b]);
            }
        for (int j = 0; j < Nv; j++)
            for (int a = 0; a < Nv; a++)
                for (int b = a + 1; b < Nv; b++)
                {
                    if (j == a || j == b) continue;
                    var g = Cl.G3(j, a, b)!;
                    int s = sig[j] * sig[a] * sig[b];
                    for (int which = 0; which < 2; which++)
                    {
                        var src = which == 0 ? dT[a, b]! : ww[a, b]!;
                        if (src.IsZero) continue;
                        var x = new SM(Ns + 1);
                        if (!cL.IsZero) x = x + LeftG(g, src, cL);
                        if (!cR.IsZero) x = x + RightG(src, g, cR);
                        var val = Pairing(tt[j], x, str);
                        (which == 0 ? kin : cub).AddScaled(val, -s);
                    }
                }
        var mass = new GE();
        for (int j = 0; j < Nv; j++) mass.AddScaled(Pairing(tt[j], tt[j], str), sig[j]);
        return (kin.Scale(nE * Q.Of(1, 2)), cub.Scale(nE * c3), mass.Scale(kappa * Q.Of(1, 2)));
    }

    public GE ActionTotal(SM[] tt, Q[] u, Q nE, Q kappa, Q cL, Q cR, Q c3, bool str = true)
    {
        var (k, c, m) = Action(tt, u, nE, kappa, cL, cR, c3, str);
        return k + c + m;
    }

    public GE ActionStd(SM[] tt, Q[] u, Q nE, Q kappa) => ActionTotal(tt, u, nE, kappa, Q.One, Q.One, Q.Of(1, 3));

    /// <summary>S = sum theta_row K theta_col for (row, col) in (zetabar, zeta), (zetabar, nu), (nubar, zeta), (nubar, nu).</summary>
    public Blocks Extract(GE s, bool commuting = false)
    {
        int nn = Nv * Ns;
        var b = new Blocks { Zz = new Q[nn, nn], Zn = new Q[nn, Ns], Nz = new Q[Ns, nn], Nn = new Q[Ns, Ns] };
        foreach (var kv in s.C2)
        {
            var (i, j) = GE.Unkey(kv.Key);
            if (!_where.TryGetValue(i, out var wi) || !_where.TryGetValue(j, out var wj)) { b.Leftover++; continue; }
            // barred kinds are 1 (zetabar) and 3 (nubar); unbarred 0 (zeta) and 2 (nu)
            bool iBar = wi.kind is 1 or 3, jBar = wj.kind is 1 or 3;
            if (iBar == jBar) { b.Leftover++; continue; }
            var row = iBar ? wi : wj;
            var col = iBar ? wj : wi;
            Q v = iBar ? kv.Value : (commuting ? kv.Value : -kv.Value);
            if (row.kind == 1 && col.kind == 0) b.Zz[row.idx, col.idx] += v;
            else if (row.kind == 1 && col.kind == 2) b.Zn[row.idx, col.idx] += v;
            else if (row.kind == 3 && col.kind == 0) b.Nz[row.idx, col.idx] += v;
            else b.Nn[row.idx, col.idx] += v;
        }
        return b;
    }

    /// <summary>Gradient of the bosonic action with respect to every entry of T_J and t_J through independent
    /// nilpotent even infinitesimals (products of two auxiliary generators). Returns dI/dT_J[i,k] and dI/dt_J.</summary>
    public (Q[][,] dT, Q[] dt) BosonicGradient(Q[][,] t, Q[] tl, Q nE, Q kappa, Q c3)
    {
        var pi = Pi(t, tl, withFermions: false);
        var where = new Dictionary<long, (int j, int i, int k)>();
        int pa = 0, pb = 1;
        void NextPair() { pb++; if (pb == Dummy.Length) { pa++; pb = pa + 1; } }
        for (int j = 0; j < Nv; j++)
            for (int i = 0; i <= Ns; i++)
                for (int k = 0; k <= Ns; k++)
                {
                    if ((i == Ns) != (k == Ns)) continue;
                    var eps = GE.Gen(Dummy[pa]) * GE.Gen(Dummy[pb]);
                    where[GE.Key(Dummy[pa], Dummy[pb])] = (j, i, k);
                    pi[j].AddTo(i, k, eps, Q.One);
                    NextPair();
                }
        var u = new Q[Nv];
        var s = ActionTotal(pi, u, nE, kappa, Q.One, Q.One, c3);
        var dT = new Q[Nv][,];
        for (int j = 0; j < Nv; j++) dT[j] = new Q[Ns, Ns];
        var dt = new Q[Nv];
        foreach (var kv in s.C2)
        {
            var (j, i, k) = where[kv.Key];
            if (i == Ns) dt[j] = kv.Value; else dT[j][i, k] = kv.Value;
        }
        return (dT, dt);
    }
}
