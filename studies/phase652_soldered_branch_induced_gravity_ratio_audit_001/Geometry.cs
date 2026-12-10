using Phase633;

namespace Phase652;

/// <summary>Truncated power series (total degree at most 2) in N variables with exact rational coefficients.</summary>
public sealed class Ser
{
    public readonly int N;
    public Fr C0;
    public readonly Fr[] C1;
    public readonly Fr[] C2; // packed, coefficient of x_i x_j for i <= j

    public Ser(int n)
    {
        N = n;
        C0 = Fr.Zero;
        C1 = new Fr[n];
        C2 = new Fr[n * (n + 1) / 2];
        Array.Fill(C1, Fr.Zero);
        Array.Fill(C2, Fr.Zero);
    }

    public static int P(int n, int i, int j)
    {
        if (i > j) (i, j) = (j, i);
        return i * n - i * (i - 1) / 2 + (j - i);
    }

    public static Ser Const(int n, Fr v) => new(n) { C0 = v };

    public static Ser Var(int n, int i)
    {
        var s = new Ser(n);
        s.C1[i] = Fr.One;
        return s;
    }

    public void AddMonomial2(int i, int j, Fr c) => C2[P(N, i, j)] += c;

    public static Ser operator +(Ser a, Ser b)
    {
        var r = new Ser(a.N) { C0 = a.C0 + b.C0 };
        for (int i = 0; i < r.C1.Length; i++) r.C1[i] = a.C1[i] + b.C1[i];
        for (int i = 0; i < r.C2.Length; i++) r.C2[i] = a.C2[i] + b.C2[i];
        return r;
    }

    public static Ser operator -(Ser a, Ser b) => a + (-Fr.One) * b;

    public static Ser operator *(Fr c, Ser a)
    {
        var r = new Ser(a.N);
        if (c.IsZero) return r;
        r.C0 = c * a.C0;
        for (int i = 0; i < r.C1.Length; i++) if (!a.C1[i].IsZero) r.C1[i] = c * a.C1[i];
        for (int i = 0; i < r.C2.Length; i++) if (!a.C2[i].IsZero) r.C2[i] = c * a.C2[i];
        return r;
    }

    public static Ser operator *(Ser a, Ser b)
    {
        int n = a.N;
        var r = new Ser(n) { C0 = a.C0 * b.C0 };
        if (!a.C0.IsZero)
        {
            for (int i = 0; i < n; i++) if (!b.C1[i].IsZero) r.C1[i] += a.C0 * b.C1[i];
            for (int i = 0; i < r.C2.Length; i++) if (!b.C2[i].IsZero) r.C2[i] += a.C0 * b.C2[i];
        }
        if (!b.C0.IsZero)
        {
            for (int i = 0; i < n; i++) if (!a.C1[i].IsZero) r.C1[i] += b.C0 * a.C1[i];
            for (int i = 0; i < r.C2.Length; i++) if (!a.C2[i].IsZero) r.C2[i] += b.C0 * a.C2[i];
        }
        for (int i = 0; i < n; i++)
        {
            if (a.C1[i].IsZero) continue;
            for (int j = 0; j < n; j++)
            {
                if (b.C1[j].IsZero) continue;
                r.C2[P(n, i, j)] += a.C1[i] * b.C1[j];
            }
        }
        return r;
    }

    public bool IsZeroSeries => C0.IsZero && C1.All(c => c.IsZero) && C2.All(c => c.IsZero);

    /// <summary>First partial derivative at the origin.</summary>
    public Fr D1(int k) => C1[k];

    /// <summary>Second partial derivative at the origin.</summary>
    public Fr D2(int k, int l) => k == l ? (Fr)2 * C2[P(N, k, k)] : C2[P(N, k, l)];

    /// <summary>Partial derivative as a series (valid through degree 1).</summary>
    public Ser Deriv(int k)
    {
        var r = new Ser(N) { C0 = C1[k] };
        for (int i = 0; i < N; i++) r.C1[i] = D2(k, i);
        return r;
    }
}

public static class SerMx
{
    public static Ser[,] Mul(Ser[,] a, Ser[,] b)
    {
        int n = a.GetLength(0), nv = a[0, 0].N;
        var r = new Ser[n, n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                var s = new Ser(nv);
                for (int k = 0; k < n; k++) s += a[i, k] * b[k, j];
                r[i, j] = s;
            }
        return r;
    }

    public static Ser Tr(Ser[,] a)
    {
        var s = new Ser(a[0, 0].N);
        for (int i = 0; i < a.GetLength(0); i++) s += a[i, i];
        return s;
    }

    public static Ser TrProd(Ser[,] a, Ser[,] b)
    {
        int n = a.GetLength(0);
        var s = new Ser(a[0, 0].N);
        for (int i = 0; i < n; i++)
            for (int k = 0; k < n; k++) s += a[i, k] * b[k, i];
        return s;
    }
}

/// <summary>Curvature at the origin of a metric given by its 2-jet (exact).</summary>
public sealed class Curv
{
    public int N;
    public Fr[,] G0 = null!;
    public Fr[,] Ginv = null!;
    public Fr[,,,] Riem = null!; // R_{ijkl} = g(d_i, R(d_k,d_l) d_j); positive on round spheres: R_{1212} > 0
    public Fr[,] Ric = null!;
    public Fr Scalar;
    public Fr RicSq;
    public Fr Kretschmann;
    public bool HasKretschmann;

    public static Fr[,] Inverse(Fr[,] m)
    {
        int n = m.GetLength(0);
        var a = new Fr[n, 2 * n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < 2 * n; j++)
                a[i, j] = j < n ? m[i, j] : (j - n == i ? Fr.One : Fr.Zero);
        for (int c = 0; c < n; c++)
        {
            int p = -1;
            for (int r = c; r < n; r++) if (!a[r, c].IsZero) { p = r; break; }
            if (p < 0) throw new InvalidOperationException("singular matrix");
            if (p != c) for (int j = 0; j < 2 * n; j++) (a[p, j], a[c, j]) = (a[c, j], a[p, j]);
            var d = a[c, c];
            for (int j = 0; j < 2 * n; j++) a[c, j] = a[c, j] / d;
            for (int r = 0; r < n; r++)
            {
                if (r == c || a[r, c].IsZero) continue;
                var f = a[r, c];
                for (int j = 0; j < 2 * n; j++) if (!a[c, j].IsZero) a[r, j] -= f * a[c, j];
            }
        }
        var inv = new Fr[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) inv[i, j] = a[i, j + n];
        return inv;
    }

    public static Curv Compute(Ser[,] g, bool kretschmann)
    {
        int n = g.GetLength(0);
        var half = Fr.Of(1, 2);
        var c = new Curv { N = n, G0 = new Fr[n, n] };
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) c.G0[i, j] = g[i, j].C0;
        c.Ginv = Inverse(c.G0);
        var gam1 = new Fr[n, n, n];
        var gam2 = new Fr[n, n, n];
        for (int m = 0; m < n; m++)
            for (int j = 0; j < n; j++)
                for (int k = 0; k < n; k++)
                    gam1[m, j, k] = half * (g[m, k].D1(j) + g[m, j].D1(k) - g[j, k].D1(m));
        for (int m = 0; m < n; m++)
            for (int j = 0; j < n; j++)
                for (int k = 0; k < n; k++)
                {
                    var s = Fr.Zero;
                    for (int q = 0; q < n; q++)
                        if (!c.Ginv[m, q].IsZero && !gam1[q, j, k].IsZero) s += c.Ginv[m, q] * gam1[q, j, k];
                    gam2[m, j, k] = s;
                }
        var riem = new Fr[n, n, n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) for (int k = 0; k < n; k++) for (int l = 0; l < n; l++) riem[i, j, k, l] = Fr.Zero;
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
                for (int k = 0; k < n; k++)
                    for (int l = k + 1; l < n; l++)
                    {
                        var s = half * (g[i, l].D2(j, k) + g[j, k].D2(i, l) - g[j, l].D2(i, k) - g[i, k].D2(j, l));
                        for (int q = 0; q < n; q++)
                        {
                            if (!gam1[q, j, k].IsZero && !gam2[q, i, l].IsZero) s += gam1[q, j, k] * gam2[q, i, l];
                            if (!gam1[q, j, l].IsZero && !gam2[q, i, k].IsZero) s -= gam1[q, j, l] * gam2[q, i, k];
                        }
                        riem[i, j, k, l] = s;
                        riem[j, i, k, l] = -s;
                        riem[i, j, l, k] = -s;
                        riem[j, i, l, k] = s;
                    }
        c.Riem = riem;
        c.Ric = new Fr[n, n];
        for (int j = 0; j < n; j++)
            for (int l = 0; l < n; l++)
            {
                var s = Fr.Zero;
                for (int i = 0; i < n; i++)
                    for (int k = 0; k < n; k++)
                        if (!c.Ginv[i, k].IsZero && !riem[i, j, k, l].IsZero) s += c.Ginv[i, k] * riem[i, j, k, l];
                c.Ric[j, l] = s;
            }
        c.Scalar = Fr.Zero;
        for (int j = 0; j < n; j++) for (int l = 0; l < n; l++) c.Scalar += c.Ginv[j, l] * c.Ric[j, l];
        // Ric^{jl} Ric_{jl}
        var ricUp = Mx.Mul(Mx.Mul(c.Ginv, c.Ric), c.Ginv);
        c.RicSq = Fr.Zero;
        for (int j = 0; j < n; j++) for (int l = 0; l < n; l++) c.RicSq += ricUp[j, l] * c.Ric[j, l];
        if (kretschmann)
        {
            var up = riem;
            for (int slot = 0; slot < 4; slot++)
            {
                var next = new Fr[n, n, n, n];
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) for (int k = 0; k < n; k++) for (int l = 0; l < n; l++)
                {
                    var s = Fr.Zero;
                    for (int q = 0; q < n; q++)
                    {
                        Fr gi; Fr rv;
                        switch (slot)
                        {
                            case 0: gi = c.Ginv[i, q]; rv = up[q, j, k, l]; break;
                            case 1: gi = c.Ginv[j, q]; rv = up[i, q, k, l]; break;
                            case 2: gi = c.Ginv[k, q]; rv = up[i, j, q, l]; break;
                            default: gi = c.Ginv[l, q]; rv = up[i, j, k, q]; break;
                        }
                        if (!gi.IsZero && !rv.IsZero) s += gi * rv;
                    }
                    next[i, j, k, l] = s;
                }
                up = next;
            }
            var kr = Fr.Zero;
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) for (int k = 0; k < n; k++) for (int l = 0; l < n; l++)
                if (!riem[i, j, k, l].IsZero) kr += riem[i, j, k, l] * up[i, j, k, l];
            c.Kretschmann = kr;
            c.HasKretschmann = true;
        }
        return c;
    }

    /// <summary>Sum of g^{ik} g^{jl} R_{ijkl} with i,k in block A and j,l in block B.</summary>
    public Fr BlockSum(Func<int, bool> inA, Func<int, bool> inB)
    {
        var s = Fr.Zero;
        for (int i = 0; i < N; i++)
        {
            if (!inA(i)) continue;
            for (int k = 0; k < N; k++)
            {
                if (!inA(k) || Ginv[i, k].IsZero) continue;
                for (int j = 0; j < N; j++)
                {
                    if (!inB(j)) continue;
                    for (int l = 0; l < N; l++)
                    {
                        if (!inB(l) || Ginv[j, l].IsZero) continue;
                        s += Ginv[i, k] * Ginv[j, l] * Riem[i, j, k, l];
                    }
                }
            }
        }
        return s;
    }
}

/// <summary>The bundle of metrics over an n-dimensional base, as jets at one point of a section.</summary>
public sealed class MetricBundle
{
    public readonly int n;            // base dimension
    public readonly int m;            // fibre dimension n(n+1)/2
    public readonly int[] Eta;        // diagonal signs of the section metric at the base point
    public readonly List<(int mu, int nu)> Pairs = new();
    public readonly int[,] PairIndex;

    public MetricBundle(int[] eta)
    {
        Eta = eta;
        n = eta.Length;
        m = n * (n + 1) / 2;
        PairIndex = new int[n, n];
        for (int mu = 0; mu < n; mu++)
            for (int nu = mu; nu < n; nu++)
            {
                PairIndex[mu, nu] = Pairs.Count;
                PairIndex[nu, mu] = Pairs.Count;
                Pairs.Add((mu, nu));
            }
    }

    public Fr[,] BasisMatrix(int a)
    {
        var e = Mx.Zero(n);
        var (mu, nu) = Pairs[a];
        e[mu, nu] = Fr.One;
        e[nu, mu] = Fr.One;
        return e;
    }

    /// <summary>X = eta^{-1} h as an endomorphism.</summary>
    public Fr[,] Endo(Fr[,] h)
    {
        var x = Mx.Zero(n);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) x[i, j] = (Fr)Eta[i] * h[i, j];
        return x;
    }

    /// <summary>G_lambda at the point eta, on symmetric tensors h, k.</summary>
    public Fr G(Fr lam, Fr[,] h, Fr[,] k)
    {
        var x = Endo(h);
        var y = Endo(k);
        return Mx.Tr(Mx.Mul(x, y)) - lam * Mx.Tr(x) * Mx.Tr(y);
    }

    public Fr[,] GMatrix(Fr lam)
    {
        var g = new Fr[m, m];
        for (int a = 0; a < m; a++) for (int b = 0; b < m; b++) g[a, b] = G(lam, BasisMatrix(a), BasisMatrix(b));
        return g;
    }

    // ---- series construction -------------------------------------------------

    /// <summary>The fibre point g = eta + y as a matrix of series; fibre variables start at offset.</summary>
    public Ser[,] FibrePoint(int nv, int offset)
    {
        var g = new Ser[n, n];
        for (int mu = 0; mu < n; mu++)
            for (int nu = 0; nu < n; nu++)
            {
                var s = Ser.Var(nv, offset + PairIndex[mu, nu]);
                if (mu == nu) s.C0 = Eta[mu];
                g[mu, nu] = s;
            }
        return g;
    }

    public Ser[,] InverseOfFibrePoint(int nv, int offset)
    {
        // g = eta (1 + N), N = eta^{-1} y; g^{-1} = (1 - N + N^2) eta^{-1} through degree 2.
        var nm = new Ser[n, n];
        var one = new Ser[n, n];
        for (int mu = 0; mu < n; mu++)
            for (int nu = 0; nu < n; nu++)
            {
                nm[mu, nu] = (Fr)Eta[mu] * Ser.Var(nv, offset + PairIndex[mu, nu]);
                one[mu, nu] = Ser.Const(nv, mu == nu ? Fr.One : Fr.Zero);
            }
        var n2 = SerMx.Mul(nm, nm);
        var inv = new Ser[n, n];
        for (int mu = 0; mu < n; mu++)
            for (int nu = 0; nu < n; nu++)
                inv[mu, nu] = (Fr)Eta[nu] * (one[mu, nu] - nm[mu, nu] + n2[mu, nu]);
        return inv;
    }

    Ser[,] Times(Ser[,] ginv, Fr[,] e)
    {
        int nv = ginv[0, 0].N;
        var r = new Ser[n, n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                var s = new Ser(nv);
                for (int k = 0; k < n; k++) if (!e[k, j].IsZero) s += e[k, j] * ginv[i, k];
                r[i, j] = s;
            }
        return r;
    }

    /// <summary>The fibre metric alone (m variables), as a matrix of series.</summary>
    public Ser[,] FibreMetricSeries(Fr lam)
    {
        var ginv = InverseOfFibrePoint(m, 0);
        var ma = new Ser[m][,];
        var tr = new Ser[m];
        for (int a = 0; a < m; a++) { ma[a] = Times(ginv, BasisMatrix(a)); tr[a] = SerMx.Tr(ma[a]); }
        var g = new Ser[m, m];
        for (int a = 0; a < m; a++)
            for (int b = a; b < m; b++)
            {
                g[a, b] = SerMx.TrProd(ma[a], ma[b]) - lam * (tr[a] * tr[b]);
                g[b, a] = g[a, b];
            }
        return g;
    }

    /// <summary>Section metric jet: eta + q(x,x), q[mu,nu,a,b] symmetric in (mu,nu) and (a,b).</summary>
    public Ser[,] SectionSeries(int nv, Fr[,,,] q)
    {
        var s = new Ser[n, n];
        for (int mu = 0; mu < n; mu++)
            for (int nu = 0; nu < n; nu++)
            {
                var t = Ser.Const(nv, mu == nu ? (Fr)Eta[mu] : Fr.Zero);
                for (int a = 0; a < n; a++)
                    for (int b = a; b < n; b++)
                    {
                        var coeff = a == b ? q[mu, nu, a, a] : q[mu, nu, a, b] + q[mu, nu, b, a];
                        if (!coeff.IsZero) t.AddMonomial2(a, b, coeff);
                    }
                s[mu, nu] = t;
            }
        return s;
    }

    /// <summary>Connection coefficients Gamma^rho_{sigma mu} of the section, exact through degree 2 (the degree-2 part vanishes for a pure 2-jet).</summary>
    public Ser[,,] Christoffel(Ser[,] section)
    {
        int nv = section[0, 0].N;
        var half = Fr.Of(1, 2);
        var d = new Ser[n, n, n];
        for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) for (int c = 0; c < n; c++) d[a, b, c] = section[a, b].Deriv(c);
        var gam = new Ser[n, n, n];
        for (int rho = 0; rho < n; rho++)
            for (int sig = 0; sig < n; sig++)
                for (int mu = 0; mu < n; mu++)
                {
                    var s = d[rho, mu, sig] + d[rho, sig, mu] - d[sig, mu, rho];
                    // remove the constant part (zero here since the 1-jet of the section vanishes)
                    gam[rho, sig, mu] = (half * (Fr)Eta[rho]) * s;
                }
        return gam;
    }

    /// <summary>omega_sigma = Gamma_sigma . g : the horizontal lift is d_sigma + omega_sigma^A d_A.</summary>
    public Ser[][,] Omega(Ser[,,] gam, Ser[,] gPoint)
    {
        int nv = gPoint[0, 0].N;
        var om = new Ser[n][,];
        for (int sig = 0; sig < n; sig++)
        {
            om[sig] = new Ser[n, n];
            for (int mu = 0; mu < n; mu++)
                for (int nu = mu; nu < n; nu++)
                {
                    var s = new Ser(nv);
                    for (int rho = 0; rho < n; rho++)
                        s += gam[rho, sig, mu] * gPoint[rho, nu] + gam[rho, sig, nu] * gPoint[mu, rho];
                    om[sig][mu, nu] = s;
                    om[sig][nu, mu] = s;
                }
        }
        return om;
    }

    /// <summary>
    /// The metric on the total space near the point (0, eta):
    ///   (tautological ? g : section)(dx,dx) + L G_lambda(theta, theta), theta = dg - omega_sigma dx^sigma.
    /// Variables: x^0..x^{n-1}, then the m fibre coordinates y_(mu nu) = g_(mu nu) - eta_(mu nu).
    /// </summary>
    public Ser[,] TotalMetricSeries(Fr[,,,] q, Fr lam, Fr L, bool tautological)
    {
        int nv = n + m;
        var gPoint = FibrePoint(nv, n);
        var ginv = InverseOfFibrePoint(nv, n);
        var section = SectionSeries(nv, q);
        var om = Omega(Christoffel(section), gPoint);
        var ma = new Ser[m][,];
        var tra = new Ser[m];
        for (int a = 0; a < m; a++) { ma[a] = Times(ginv, BasisMatrix(a)); tra[a] = SerMx.Tr(ma[a]); }
        var w = new Ser[n][,];
        var trw = new Ser[n];
        for (int s = 0; s < n; s++) { w[s] = SerMx.Mul(ginv, om[s]); trw[s] = SerMx.Tr(w[s]); }
        var g = new Ser[nv, nv];
        for (int a = 0; a < m; a++)
            for (int b = a; b < m; b++)
            {
                g[n + a, n + b] = L * (SerMx.TrProd(ma[a], ma[b]) - lam * (tra[a] * tra[b]));
                g[n + b, n + a] = g[n + a, n + b];
            }
        for (int s = 0; s < n; s++)
            for (int a = 0; a < m; a++)
            {
                g[s, n + a] = (-L) * (SerMx.TrProd(w[s], ma[a]) - lam * (trw[s] * tra[a]));
                g[n + a, s] = g[s, n + a];
            }
        for (int s = 0; s < n; s++)
            for (int t = s; t < n; t++)
            {
                g[s, t] = (tautological ? gPoint[s, t] : section[s, t]) + L * (SerMx.TrProd(w[s], w[t]) - lam * (trw[s] * trw[t]));
                g[t, s] = g[s, t];
            }
        return g;
    }
}
