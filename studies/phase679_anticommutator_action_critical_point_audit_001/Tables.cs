using System.Numerics;
using P665;
using P666;
using P671;

namespace P679;

using MV = Dictionary<int, Q>;

/// <summary>Small exact matrix helpers on rationals (sparse-aware, at most four workers).</summary>
public static class Mx
{
    public static Q Abs(Q q) => q.Sign < 0 ? -q : q;
    /// <summary>Sequential product (safe inside a parallel job).</summary>
    public static Q[,] Mul(Q[,] a, Q[,] b)
    {
        int n = a.GetLength(0), m = b.GetLength(1), k = b.GetLength(0); var c = new Q[n, m];
        var nz = new int[k][]; for (int t = 0; t < k; t++) nz[t] = Enumerable.Range(0, m).Where(j => !b[t, j].IsZero).ToArray();
        for (int i = 0; i < n; i++) for (int t = 0; t < k; t++) { var x = a[i, t]; if (x.IsZero) continue; foreach (int j in nz[t]) c[i, j] += x * b[t, j]; }
        return c;
    }
    public static Q[] Apply(Q[,] a, Q[] v)
    {
        int n = a.GetLength(0), m = a.GetLength(1); var r = new Q[n]; var nz = Enumerable.Range(0, m).Where(i => !v[i].IsZero).ToArray();
        for (int k = 0; k < n; k++) { Q s = Q.Zero; foreach (int i in nz) if (!a[k, i].IsZero) s += a[k, i] * v[i]; r[k] = s; }
        return r;
    }
    public static Q[,] Comb(Q ca, Q[,] a, Q cb, Q[,] b)
    {
        int n = a.GetLength(0), m = a.GetLength(1); var r = new Q[n, m];
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) { Q s = Q.Zero; if (!a[i, j].IsZero) s += ca * a[i, j]; if (!b[i, j].IsZero) s += cb * b[i, j]; r[i, j] = s; }
        return r;
    }
    public static bool IsSym(Q[,] a) { int n = a.GetLength(0); for (int i = 0; i < n; i++) for (int j = 0; j < i; j++) if (a[i, j] != a[j, i]) return false; return true; }
    public static bool IsAnti(Q[,] a) { int n = a.GetLength(0); for (int i = 0; i < n; i++) for (int j = 0; j <= i; j++) if (a[i, j] != -a[j, i]) return false; return true; }
    public static Q[,] Sub(Q[,] a, int[] rows, int[] cols) { var r = new Q[rows.Length, cols.Length]; for (int i = 0; i < rows.Length; i++) for (int j = 0; j < cols.Length; j++) r[i, j] = a[rows[i], cols[j]]; return r; }
    public static Q InfNorm(Q[,] a) { int n = a.GetLength(0), m = a.GetLength(1); Q best = Q.Zero; for (int i = 0; i < n; i++) { Q s = Q.Zero; for (int j = 0; j < m; j++) if (!a[i, j].IsZero) s += Abs(a[i, j]); if (s > best) best = s; } return best; }
    public static BigInteger[,] ToInt(Q[,] a, out BigInteger den)
    {
        den = BigInteger.One; foreach (var x in a) den = den * x.D / BigInteger.GreatestCommonDivisor(den, x.D);
        int n = a.GetLength(0), m = a.GetLength(1); var r = new BigInteger[n, m];
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) r[i, j] = a[i, j].N * (den / a[i, j].D);
        return r;
    }
    public static int Rank(Q[,] a) => XLA.RankBig(ToInt(a, out _));
}

/// <summary>A quadratic system F(T) = c + M T + Q(T,T) + kappa T on the 216 coordinates.</summary>
public sealed class QSys
{
    public readonly string Name; public readonly int N; public readonly Q[] C; public readonly Q[,] M; public readonly (int a, int b, Q co)[][] Ql;
    public QSys(string name, Q[] c, Q[,] m, (int a, int b, Q co)[][] ql) { Name = name; N = c.Length; C = c; M = m; Ql = ql; }
    /// <summary>A phase671 system object carrying these tables (its certificate classes read C, M, Qlist only).</summary>
    public Sys Shell(Geom geo, InvBasis inv) { var s = new Sys(geo, inv); s.C = C; s.M = M; s.Qlist = Ql; return s; }
    public Q[] Quad(Q[] T)
    {
        var r = new Q[N];
        for (int k = 0; k < N; k++) { Q v = Q.Zero; foreach (var (a, b, co) in Ql[k]) if (!T[a].IsZero && !T[b].IsZero) v += co * T[a] * T[b]; r[k] = v; }
        return r;
    }
    public Q[] Fx(Q[] T, Q kappa)
    {
        var q = Quad(T); var mt = Mx.Apply(M, T); var r = new Q[N];
        for (int k = 0; k < N; k++) r[k] = C[k] + mt[k] + q[k] + kappa * T[k];
        return r;
    }
    /// <summary>Exact Jacobian of the quadratic part at T.</summary>
    public Q[,] DQuad(Q[] T)
    {
        var jm = new Q[N, N];
        for (int k = 0; k < N; k++) foreach (var (a, b, co) in Ql[k]) { if (!T[b].IsZero) jm[k, a] += co * T[b]; if (!T[a].IsZero) jm[k, b] += co * T[a]; }
        return jm;
    }
    public Q[,] Jx(Q[] T, Q kappa) { var j = DQuad(T); for (int k = 0; k < N; k++) { for (int i = 0; i < N; i++) if (!M[k, i].IsZero) j[k, i] += M[k, i]; j[k, k] += kappa; } return j; }
    /// <summary>Symmetric bilinear form with Qsym(u,u) = Quad(u).</summary>
    public Q[] Qsym(Q[] u, Q[] v)
    {
        var r = new Q[N]; var half = Q.F(1, 2);
        for (int k = 0; k < N; k++)
        {
            Q acc = Q.Zero;
            foreach (var (a, b, co) in Ql[k]) { if (!u[a].IsZero && !v[b].IsZero) acc += co * u[a] * v[b]; if (!u[b].IsZero && !v[a].IsZero) acc += co * u[b] * v[a]; }
            r[k] = acc * half;
        }
        return r;
    }
    public long Nnz => Ql.Sum(r => (long)r.Length);
    /// <summary>Entrywise bound E[k,i] &gt;= |d/dT_i F_k (T') - d/dT_i F_k (T)| for |T' - T|_i &lt;= w_i.</summary>
    public Q[,] JacobianPerturbation(Q[] w)
    {
        var e = new Q[N, N];
        for (int k = 0; k < N; k++) foreach (var (a, b, co) in Ql[k]) { var ac = Mx.Abs(co); if (!w[b].IsZero) e[k, a] += ac * w[b]; if (!w[a].IsZero) e[k, b] += ac * w[a]; }
        return e;
    }
}

/// <summary>Shared exact data at fibre parameter 1/2: geometry, reference algebra, invariant basis, the two bilinear
/// tables (anticommutator type cL = cR = -1; and cL = -1, cR = +1), the pairing Gram and its inverse, the matrix of
/// left multiplication with the normalised volume element, the symbol tables along the trace axis.</summary>
public sealed class Ctx
{
    public const int NAX = 14, NM = 1 << 14;
    public readonly Geom Geo; public readonly Cliff<Q> Cl; public readonly InvBasis Inv; public readonly int N;
    public readonly Sys SA, SC; public readonly Q[,] P, Pinv, Wm, AIA, AIC; public readonly MV OmHat; public readonly Q Om2, TrScale;
    public readonly int[] Deg; public readonly bool AllInSpan;
    public readonly (int j, Q v)[][] Prow;

    public Ctx(Action<string> log)
    {
        Geo = new Geom(Q.F(1, 2)); Cl = new Cliff<Q>(Geo);
        Inv = new InvBasis(Geo); Parallel.For(0, Inv.Blocks, Report.PO, gi => Inv.SolveBlock(gi)); Inv.Finish(); N = Inv.N; Deg = Inv.Deg;
        log($"invariants: {N}");
        SA = new Sys(Geo, Inv, -1, -1); SC = new Sys(Geo, Inv, -1, 1);
        Parallel.For(0, 2 * N, Report.PO, t => (t < N ? SA : SC).BuildQRow(t % N));
        log("bilinear tables built");
        bool span = true;
        // linear parts, symbol tables along the trace axis, volume element: independent jobs
        TrScale = (Q)4 * Geo.Sc[13];
        int full = NM - 1; Om2 = (Q)(Cliff<Q>.Sgn(full, full) * Cl.GPl[full]);
        Q root = Q.Zero; for (long t = 1; t < 100000; t++) if ((Q)(t * t) == Om2) { root = (Q)t; break; }
        if (root.IsZero) throw new InvalidOperationException("the square of the volume element is not a positive square");
        OmHat = new MV { [full] = Q.One / root };
        var aia = new Q[N, N]; var aic = new Q[N, N]; var wm = new Q[N, N]; var bad = new int[1];
        var jobs = new List<Action> { () => { SA.BuildLinearParts(); SA.Assemble(); }, () => { SC.BuildLinearParts(); SC.Assemble(); } };
        Parallel.Invoke(Report.PO, jobs.ToArray());
        span &= SA.LinearPartsInSpan && SC.LinearPartsInSpan;
        var sa = SA; var cl = Cl; var om = OmHat; var tsc = TrScale;
        Parallel.For(0, N, Report.PO, i =>
        {
            var f = sa.Forms[i];
            var wI = new Dictionary<(int, int), MV>();
            for (int a = 0; a < 13; a++) if (f[a].Count != 0) { var x = new MV(); Cliff<Q>.AddTo(x, f[a], -tsc); wI[(a, 13)] = x; }
            var ya = cl.E3(wI, -1, -1); var yc = cl.E3(wI, -1, 1);
            var ca = sa.CoordsVerified(ya); var cc = sa.CoordsVerified(yc);
            var yo = Cliff<Q>.NewForm(); for (int a = 0; a < NAX; a++) if (f[a].Count != 0) yo[a] = cl.Mul(om, f[a]);
            var co = sa.CoordsVerified(yo);
            if (ca == null || cc == null || co == null) { Interlocked.Increment(ref bad[0]); return; }
            for (int k = 0; k < N; k++) { aia[k, i] = ca[k]; aic[k, i] = cc[k]; wm[k, i] = co[k]; }
        });
        span &= bad[0] == 0; AIA = aia; AIC = aic; Wm = wm; AllInSpan = span;
        // pairing Gram <b_i, b_j> = sum_a g^a ( - scal( b_i,a b_j,a ) ), lower components
        P = new Q[N, N];
        for (int i = 0; i < N; i++)
            for (int j = i; j < N; j++)
            {
                if (Deg[i] != Deg[j]) continue; Q s = Q.Zero;
                for (int a = 0; a < NAX; a++)
                {
                    var x = SA.Forms[i][a]; var y = SA.Forms[j][a]; if (x.Count == 0 || y.Count == 0) continue;
                    Q t = Q.Zero; foreach (var (K, v) in x) if (y.TryGetValue(K, out var w)) t += v * w * (Q)(Cliff<Q>.Sgn(K, K) * Cl.GPl[K]);
                    if (!t.IsZero) s -= t / (Q)Geo.G[a];
                }
                P[i, j] = s; P[j, i] = s;
            }
        Pinv = new Q[N, N];
        foreach (var grp in Enumerable.Range(0, N).GroupBy(i => Deg[i]))
        {
            var ix = grp.ToArray(); var bi = Lin.Inverse(Mx.Sub(P, ix, ix));
            for (int a = 0; a < ix.Length; a++) for (int b = 0; b < ix.Length; b++) Pinv[ix[a], ix[b]] = bi[a, b];
        }
        Prow = Enumerable.Range(0, N).Select(k => Enumerable.Range(0, N).Where(j => !P[k, j].IsZero).Select(j => (j, P[k, j])).ToArray()).ToArray();
        log("linear parts, trace-axis symbols, volume element, pairing done");
    }
    public Q Pair(Q[] u, Q[] v) { Q s = Q.Zero; for (int k = 0; k < N; k++) { if (u[k].IsZero) continue; foreach (var (j, p) in Prow[k]) if (!v[j].IsZero) s += u[k] * p * v[j]; } return s; }
    public MV[] Form(Q[] c) => SA.FromCoords(c);
    /// <summary>Reference pairing of two Clifford-valued one-forms (lower components).</summary>
    public Q PairRef(MV[] s, MV[] t)
    {
        Q r = Q.Zero;
        for (int a = 0; a < NAX; a++) { if (s[a].Count == 0 || t[a].Count == 0) continue; Q x = Q.Zero; foreach (var (K, v) in s[a]) if (t[a].TryGetValue(K, out var w)) x += v * w * (Q)(Cliff<Q>.Sgn(K, K) * Cl.GPl[K]); r -= x / (Q)Geo.G[a]; }
        return r;
    }
    /// <summary>Reference operator of the member r: O_r(w) = (1 + r Omega^) E3A(w).</summary>
    public MV[] ORef(Dictionary<(int, int), MV> w, Q r)
    {
        var y = Cl.E3(w, -1, -1); if (r.IsZero) return y;
        var y2 = Cl.E3(w, -1, -1, OmHat); return Cliff<Q>.FormAdd(y, y2, r);
    }
}

/// <summary>One member O_r = (1 + r Omega^) E3A of the operator family on the 216 invariants:
/// Upsilon = c + D T + Q(T,T) + kappa T (printed equation); G = c + D T + (1/3) N(T) + kappa T (Euler-Lagrange
/// expression of the first-order action); G_red = G + (1/2) A_I T (gradient of the reduced cubic).</summary>
public sealed class Member
{
    public readonly Ctx X; public readonly Q R; public readonly int N;
    public readonly Q[] C; public readonly Q[,] D, AI; public readonly (int a, int b, Q co)[][] Qt, Nt;
    public readonly QSys U, G, Gred;

    public Member(Ctx x, Q r)
    {
        X = x; R = r; int n = N = x.N; var deg = x.Deg;
        var qd = new Dictionary<(int, int), Q>[n];
        if (r.IsZero)
        {
            C = (Q[])x.SA.C.Clone(); D = (Q[,])x.SA.M.Clone(); AI = (Q[,])x.AIA.Clone();
            for (int k = 0; k < n; k++) qd[k] = x.SA.Qlist[k].ToDictionary(e => (e.a, e.b), e => e.co);
        }
        else
        {
            // glue by parity of the argument and multiply by the matrix of Omega^ (left multiplication)
            var mixM = new Q[n, n]; var mixA = new Q[n, n];
            for (int k = 0; k < n; k++) for (int i = 0; i < n; i++) { mixM[k, i] = deg[i] % 2 == 0 ? x.SA.M[k, i] : x.SC.M[k, i]; mixA[k, i] = deg[i] % 2 == 0 ? x.AIA[k, i] : x.AIC[k, i]; }
            D = Mx.Comb(Q.One, x.SA.M, r, Mx.Mul(x.Wm, mixM)); AI = Mx.Comb(Q.One, x.AIA, r, Mx.Mul(x.Wm, mixA));
            var wc = Mx.Apply(x.Wm, x.SA.C); C = new Q[n]; for (int k = 0; k < n; k++) C[k] = x.SA.C[k] + r * wc[k];
            var wcols = Enumerable.Range(0, n).Select(kp => Enumerable.Range(0, n).Where(k => !x.Wm[k, kp].IsZero).Select(k => (k, x.Wm[k, kp])).ToArray()).ToArray();
            for (int k = 0; k < n; k++) qd[k] = x.SA.Qlist[k].ToDictionary(e => (e.a, e.b), e => e.co);
            for (int kp = 0; kp < n; kp++)
            {
                foreach (var src in new[] { (even: true, list: x.SA.Qlist[kp]), (even: false, list: x.SC.Qlist[kp]) })
                    foreach (var (a, b, co) in src.list)
                    {
                        if (((deg[a] + deg[b]) % 2 == 0) != src.even) continue;
                        foreach (var (k, w) in wcols[kp]) { var v = r * w * co; var key = (a, b); if (qd[k].TryGetValue(key, out var o)) { var s = o + v; if (s.IsZero) qd[k].Remove(key); else qd[k][key] = s; } else qd[k][key] = v; }
                    }
            }
        }
        Qt = qd.Select(d => d.Where(e => !e.Value.IsZero).OrderBy(e => e.Key).Select(e => (e.Key.Item1, e.Key.Item2, e.Value)).ToArray()).ToArray();
        // N = pairing-gradient of the cubic c3(T) = <T, Q(T,T)> = sum_k (P T)_k Q_k(T):
        //   N_k = Q_k + sum_m Pinv[k,m] R_m,  R_m = sum_k (P T)_k dQ_k/dT_m
        var rm = new Dictionary<(int, int), Q>[n]; for (int m = 0; m < n; m++) rm[m] = new();
        static void AddQ(Dictionary<(int, int), Q> d, int a, int b, Q v) { var key = a <= b ? (a, b) : (b, a); if (d.TryGetValue(key, out var o)) d[key] = o + v; else d[key] = v; }
        for (int k = 0; k < n; k++)
            foreach (var (a, b, co) in Qt[k])
                foreach (var (j, p) in x.Prow[k]) { var v = co * p; AddQ(rm[a], j, b, v); AddQ(rm[b], j, a, v); }
        var rl = rm.Select(d => d.Where(e => !e.Value.IsZero).ToArray()).ToArray();
        var nt = new (int, int, Q)[n][];
        Parallel.For(0, n, Report.PO, k =>
        {
            var d = Qt[k].ToDictionary(e => (e.a, e.b), e => e.co);
            for (int m = 0; m < n; m++)
            {
                var pv = x.Pinv[k, m]; if (pv.IsZero) continue;
                foreach (var (key, v) in rl[m]) { if (d.TryGetValue(key, out var o)) d[key] = o + pv * v; else d[key] = pv * v; }
            }
            nt[k] = d.Where(e => !e.Value.IsZero).OrderBy(e => e.Key).Select(e => (e.Key.Item1, e.Key.Item2, e.Value)).ToArray();
        });
        Nt = nt;
        var third = Q.F(1, 3);
        var n3 = Nt.Select(row => row.Select(e => (e.a, e.b, e.co * third)).ToArray()).ToArray();
        U = new QSys("Upsilon", C, D, Qt); G = new QSys("G", C, D, n3);
        Gred = new QSys("G_red", C, Mx.Comb(Q.One, D, Q.F(1, 2), AI), n3);
    }
    /// <summary>Value of the action density I(T) = <T,c> + (1/2)<T,D T> + (1/3)<T,Q(T,T)> + (kappa/2)<T,T>.</summary>
    public Q Action(Q[] T, Q kappa)
    {
        var dt = Mx.Apply(D, T); var q = U.Quad(T); var v = new Q[N]; var half = Q.F(1, 2); var third = Q.F(1, 3);
        for (int k = 0; k < N; k++) v[k] = C[k] + half * dt[k] + third * q[k] + half * kappa * T[k];
        return X.Pair(T, v);
    }
}
