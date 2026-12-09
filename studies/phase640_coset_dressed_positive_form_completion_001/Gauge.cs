using Phase633;
using Phase636;

namespace Phase640;

/// <summary>
/// Quadratic action of gauge fields A (4 x DG components) and compensating scalars pi (DP components) around the
/// trivial background, in momentum space, signature (+,-,-,-):
///   L2 = -1/4 GramA(F,F) + (F2/8) GramP-trace of (D M)^2,   D_mu M -> -2 (C^T A_mu + xi_mu pi)
/// written as L2 = 1/2 v^T Q(xi) v (a healthy scalar has Q = xi^2 - m^2). The scalar Fourier amplitude is rotated
/// by a factor i so that Q is real symmetric (unitary change of variables; inertias are unchanged).
/// </summary>
public sealed class GaugeSpec
{
    public string Name = "";
    public int DG, DP;
    public long[,] GramA = new long[0, 0];
    public long[,] GramP = new long[0, 0];
    public long[,] C = new long[0, 0];      // DG x DP: the coset component of algebra direction a
    public long F2;
    public int Dim => 4 * DG + DP;
    public int AIndex(int mu, int a) => mu * DG + a;
    public int PIndex(int i) => 4 * DG + i;
}

public sealed record ShellResult(string Spec, long[] Xi, long XiSquared, long Pos, long Neg, long Zero, long KernelDim, int GaugeDim, bool GaugeInKernel, long NonSimple);

public static class Gauge
{
    public static readonly long[] Metric = [1, -1, -1, -1];

    public static long Sq(long[] xi) => xi[0] * xi[0] - xi[1] * xi[1] - xi[2] * xi[2] - xi[3] * xi[3];

    /// <summary>Lorentz-index part of the Yang-Mills symbol, built from the map A -> F: -(1/2) sum g g F_rs(e_mu) F_rs(e_nu).</summary>
    public static long[,] LorentzPart(long[] xi)
    {
        var l = new long[4, 4];
        for (int mu = 0; mu < 4; mu++)
            for (int nu = 0; nu < 4; nu++)
            {
                long s = 0;
                for (int r = 0; r < 4; r++)
                    for (int t = 0; t < 4; t++)
                    {
                        long fm = xi[r] * (t == mu ? 1 : 0) - xi[t] * (r == mu ? 1 : 0);
                        long fn = xi[r] * (t == nu ? 1 : 0) - xi[t] * (r == nu ? 1 : 0);
                        s += Metric[r] * Metric[t] * fm * fn;
                    }
                if (s % 2 != 0) throw new InvalidOperationException("odd symbol entry");
                l[mu, nu] = -s / 2;
            }
        return l;
    }

    public static long[,] Symbol(GaugeSpec g, long[] xi)
    {
        int n = g.Dim;
        var q = new long[n, n];
        var lp = LorentzPart(xi);
        long xi2 = Sq(xi);
        // C GramP C^T and C GramP
        var cg = new long[g.DG, g.DP];
        for (int a = 0; a < g.DG; a++)
            for (int j = 0; j < g.DP; j++)
            {
                long s = 0;
                for (int i = 0; i < g.DP; i++) s += g.C[a, i] * g.GramP[i, j];
                cg[a, j] = s;
            }
        var cgc = new long[g.DG, g.DG];
        for (int a = 0; a < g.DG; a++)
            for (int b = 0; b < g.DG; b++)
            {
                long s = 0;
                for (int j = 0; j < g.DP; j++) s += cg[a, j] * g.C[b, j];
                cgc[a, b] = s;
            }
        for (int mu = 0; mu < 4; mu++)
            for (int nu = 0; nu < 4; nu++)
                for (int a = 0; a < g.DG; a++)
                    for (int b = 0; b < g.DG; b++)
                    {
                        long v = checked(lp[mu, nu] * g.GramA[a, b]);
                        if (mu == nu) v += g.F2 * Metric[mu] * cgc[a, b];
                        q[g.AIndex(mu, a), g.AIndex(nu, b)] = v;
                    }
        for (int mu = 0; mu < 4; mu++)
            for (int a = 0; a < g.DG; a++)
                for (int j = 0; j < g.DP; j++)
                {
                    long v = g.F2 * Metric[mu] * xi[mu] * cg[a, j];
                    q[g.AIndex(mu, a), g.PIndex(j)] = v;
                    q[g.PIndex(j), g.AIndex(mu, a)] = v;
                }
        for (int i = 0; i < g.DP; i++)
            for (int j = 0; j < g.DP; j++) q[g.PIndex(i), g.PIndex(j)] = g.F2 * xi2 * g.GramP[i, j];
        return q;
    }

    public static long[] GaugeVector(GaugeSpec g, long[] xi, int a)
    {
        var v = new long[g.Dim];
        for (int mu = 0; mu < 4; mu++) v[g.AIndex(mu, a)] = xi[mu];
        for (int j = 0; j < g.DP; j++) v[g.PIndex(j)] = -g.C[a, j];
        return v;
    }

    public static bool GaugeVectorsInKernel(GaugeSpec g, long[] xi, long[,] q)
    {
        for (int a = 0; a < g.DG; a++)
        {
            var v = GaugeVector(g, xi, a);
            for (int i = 0; i < g.Dim; i++)
            {
                long s = 0;
                for (int j = 0; j < g.Dim; j++) s += q[i, j] * v[j];
                if (s != 0) return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Residue criterion (phase636, extended to massive shells): at the covector xi0, the on-shell space is
    /// ker Q(xi0); the residue form is d/d omega of Q(xi0 + omega n), n = (1,0,0,0), restricted to that kernel.
    /// Q is a polynomial of degree 2 in omega, so the derivative is [Q(xi0+n) - Q(xi0-n)]/2 exactly.
    /// With xi0 future-directed (positive frequency) a healthy mode gives a positive residue, a ghost a negative one;
    /// the gauge radical gives zeros; zeros beyond the gauge radical are non-simple roots.
    /// </summary>
    public static ShellResult Residue(GaugeSpec g, long[] xi0)
    {
        var q0 = Symbol(g, xi0);
        var plus = Symbol(g, [xi0[0] + 1, xi0[1], xi0[2], xi0[3]]);
        var minus = Symbol(g, [xi0[0] - 1, xi0[1], xi0[2], xi0[3]]);
        int n = g.Dim;
        var r = new long[n, n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                long d = plus[i, j] - minus[i, j];
                if (d % 2 != 0) throw new InvalidOperationException("odd derivative entry");
                r[i, j] = d / 2;
            }
        var idx = Enumerable.Range(0, n).ToArray();
        var (pos, neg, zero, ker) = Sym.OnKernel(q0, r, idx);
        bool gaugeOk = GaugeVectorsInKernel(g, xi0, q0);
        bool xiNonZero = xi0.Any(x => x != 0);
        int gaugeDim = xiNonZero ? g.DG : 0;
        return new ShellResult(g.Name, xi0, Sq(xi0), pos, neg, zero, ker, gaugeDim, gaugeOk, zero - gaugeDim);
    }

    public static (long Pos, long Neg, long Zero) OffShellInertia(GaugeSpec g, long[] xi) => Sym.Inertia(Symbol(g, xi));

    // ---------------------------------------------------------------- completeness of the shell list

    /// <summary>
    /// For fixed spatial momentum k, decomposes Q into its connected blocks, removes one coordinate per gauge vector
    /// (a coordinate on which the gauge vector is a nonzero constant in omega) and determines the determinant of each
    /// reduced block as an exact polynomial in omega by interpolation. Each must factor completely as
    /// c (omega^2 - k^2)^a prod_i (omega^2 - k^2 - m_i^2)^b_i with c != 0: then the listed shells are all the shells.
    /// </summary>
    public static (bool Complete, string Summary, int Blocks, long NullExponent, long MassiveExponent) ShellCompleteness(GaugeSpec g, long[] k, IReadOnlyList<Fr> massSquares)
    {
        if (k[3] == 0) throw new ArgumentException("k_z must be nonzero");
        int n = g.Dim;
        var idx = Enumerable.Range(0, n).ToArray();
        var comps = Sym.Components(idx, Symbol(g, [7, k[1], k[2], k[3]]), Symbol(g, [11, k[1], k[2], k[3]]));
        var blockOf = new int[n];
        for (int c = 0; c < comps.Count; c++) foreach (int i in comps[c]) blockOf[i] = c;
        var drop = new HashSet<int>();
        var gaugePerBlock = new int[comps.Count];
        for (int a = 0; a < g.DG; a++)
        {
            var v = GaugeVector(g, [7, k[1], k[2], k[3]], a);
            var support = Enumerable.Range(0, n).Where(i => v[i] != 0).ToArray();
            int b = blockOf[support[0]];
            if (support.Any(i => blockOf[i] != b)) return (false, "gauge vector not supported in one block", comps.Count, 0, 0);
            gaugePerBlock[b]++;
            if (gaugePerBlock[b] > 1) return (false, "more than one gauge vector in a block (basis not diagonal)", comps.Count, 0, 0);
            int coord = -1;
            for (int j = 0; j < g.DP; j++) if (g.C[a, j] != 0) { coord = g.PIndex(j); break; }
            if (coord < 0) coord = g.AIndex(3, a);
            drop.Add(coord);
        }
        long k2 = k[1] * k[1] + k[2] * k[2] + k[3] * k[3];
        var patterns = new Dictionary<string, int>();
        long nullExp = 0, massExp = 0;
        bool complete = true;
        foreach (var comp in comps)
        {
            var keep = comp.Where(i => !drop.Contains(i)).ToArray();
            int m = keep.Length;
            if (m == 0) continue;
            int deg = 2 * m;
            var xs = new Fr[deg + 3];
            var ys = new Fr[deg + 3];
            for (int t = 0; t < deg + 3; t++)
            {
                long w = t - (deg + 2) / 2;
                var q = Symbol(g, [w, k[1], k[2], k[3]]);
                var sub = Mx.Zero(m);
                for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) sub[i, j] = new Fr(q[keep[i], keep[j]], 1);
                xs[t] = new Fr(w, 1); ys[t] = Q.Det(sub);
            }
            var poly = Poly.Interpolate(xs, ys);
            int actualDeg = Poly.Degree(poly);
            if (actualDeg > deg) { complete = false; continue; }
            int e0 = 0;
            var rest = poly;
            while (Poly.TryDivideQuadratic(rest, new Fr(k2, 1), out var quo)) { rest = quo; e0++; }
            var parts = new List<string> { $"(w^2-k^2)^{e0}" };
            int em = 0;
            foreach (var m2 in massSquares)
            {
                int e = 0;
                while (Poly.TryDivideQuadratic(rest, new Fr(k2, 1) + m2, out var quo)) { rest = quo; e++; }
                parts.Add($"(w^2-k^2-({m2}))^{e}");
                em += e;
            }
            bool constant = Poly.Degree(rest) == 0;
            if (!constant) complete = false;
            nullExp += e0; massExp += em;
            string key = $"size {comp.Length} -> reduced {m}: det = c {string.Join(" ", parts)}{(constant ? "" : " * UNFACTORED degree " + Poly.Degree(rest))}";
            patterns[key] = patterns.TryGetValue(key, out var cnt) ? cnt + 1 : 1;
        }
        string summary = string.Join("; ", patterns.OrderBy(p => p.Key).Select(p => $"{p.Value} block(s) {p.Key}"));
        return (complete, summary, comps.Count, nullExp, massExp);
    }
}

/// <summary>Exact univariate polynomials as coefficient arrays (index = degree).</summary>
public static class Poly
{
    public static Fr[] Interpolate(Fr[] xs, Fr[] ys)
    {
        int n = xs.Length;
        // Newton divided differences
        var coef = (Fr[])ys.Clone();
        for (int j = 1; j < n; j++)
            for (int i = n - 1; i >= j; i--)
                coef[i] = (coef[i] - coef[i - 1]) / (xs[i] - xs[i - j]);
        var poly = new Fr[n];
        for (int i = 0; i < n; i++) poly[i] = Fr.Zero;
        // Horner in Newton form
        for (int i = n - 1; i >= 0; i--)
        {
            // poly = poly * (x - xs[i]) + coef[i]
            var next = new Fr[n];
            for (int d = 0; d < n; d++) next[d] = Fr.Zero;
            for (int d = 0; d < n - 1; d++)
            {
                if (poly[d].IsZero) continue;
                next[d + 1] += poly[d];
                next[d] -= poly[d] * xs[i];
            }
            next[0] += coef[i];
            poly = next;
        }
        return poly;
    }

    public static int Degree(Fr[] p)
    {
        for (int d = p.Length - 1; d >= 0; d--) if (!p[d].IsZero) return d;
        return -1;
    }

    /// <summary>Divides by (x^2 - c) when the division is exact.</summary>
    public static bool TryDivideQuadratic(Fr[] p, Fr c, out Fr[] quotient)
    {
        int deg = Degree(p);
        quotient = p;
        if (deg < 2) return false;
        var rem = (Fr[])p.Clone();
        var quo = new Fr[p.Length];
        for (int d = 0; d < quo.Length; d++) quo[d] = Fr.Zero;
        for (int d = deg; d >= 2; d--)
        {
            var lead = rem[d];
            if (lead.IsZero) continue;
            quo[d - 2] = lead;
            rem[d] = Fr.Zero;
            rem[d - 2] += lead * c;
        }
        if (!rem[0].IsZero || !rem[1].IsZero) return false;
        quotient = quo;
        return true;
    }
}
