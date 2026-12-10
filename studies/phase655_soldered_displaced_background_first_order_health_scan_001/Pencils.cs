using Phase632;
using Phase633;
using Phase654;

namespace Phase655;

/// <summary>Quadratic pencils around a displaced flat background, assembled from the linked phase654 pieces plus the new terms.</summary>
public static class Build
{
    private static readonly int[] Eta = Solder.Eta;

    /// <summary>Linearised Riemann tensor with the derivative replaced by xi (the convention of the linked Solder.Riemann).</summary>
    private static Fr Riem(Fr[] xi, Fr[,] h, int a, int b, int mu, int nu) =>
        Ex.F(1, 2) * (xi[b] * xi[mu] * h[a, nu] + xi[a] * xi[nu] * h[b, mu] - xi[a] * xi[mu] * h[b, nu] - xi[b] * xi[nu] * h[a, mu]);

    /// <summary>h^{ab} G_ab(h) with G = Ric - (1/2) eta R, Ric_{b nu} = eta^{a mu} R_{a b mu nu}, same derivative convention.</summary>
    public static Fr HGh(Fr[] xi, Fr[,] h)
    {
        var ric = new Fr[4, 4];
        Fr r = Fr.Zero;
        for (int b = 0; b < 4; b++)
            for (int nu = 0; nu < 4; nu++)
            {
                Fr s = Fr.Zero;
                for (int a = 0; a < 4; a++) s += (Fr)Eta[a] * Riem(xi, h, a, b, a, nu);
                ric[b, nu] = s;
                if (b == nu) r += (Fr)Eta[b] * s;
            }
        Fr tot = Fr.Zero, tr = Fr.Zero;
        for (int b = 0; b < 4; b++)
        {
            tr += (Fr)Eta[b] * h[b, b];
            for (int nu = 0; nu < 4; nu++) tot += (Fr)(Eta[b] * Eta[nu]) * h[b, nu] * ric[b, nu];
        }
        return tot - Ex.F(1, 2) * tr * r;
    }

    public static Fr[,] Sym4(Fr[] h)
    {
        var s = new Fr[4, 4];
        for (int k = 0; k < 10; k++) { var (a, b) = Solder.HPairs[k]; s[a, b] = h[k]; s[b, a] = h[k]; }
        return s;
    }

    /// <summary>Monomial matrices E[mono] (10 x 10) with h^T (sum_mono xi_mu xi_nu E[mono]) h = h^{ab} G_ab(h).</summary>
    public static Fr[][,] EinsteinMonomials()
    {
        Fr[] Unit(int mu, int nu) { var x = new Fr[4]; for (int i = 0; i < 4; i++) x[i] = Fr.Zero; x[mu] += Fr.One; if (nu != mu) x[nu] += Fr.One; return x; }
        var res = new Fr[10][,];
        var diag = new Fr[4][,];
        for (int mu = 0; mu < 4; mu++) { var x = Unit(mu, mu); diag[mu] = Controls.FromQuadratic(10, h => HGh(x, Sym4(h))); }
        int mono = 0;
        for (int mu = 0; mu < 4; mu++)
            for (int nu = mu; nu < 4; nu++, mono++)
            {
                if (mu == nu) { res[mono] = diag[mu]; continue; }
                var x = Unit(mu, nu);
                res[mono] = Mx.Sub(Mx.Sub(Controls.FromQuadratic(10, h => HGh(x, Sym4(h))), diag[mu]), diag[nu]);
            }
        return res;
    }

    private static readonly Lazy<Fr[][,]> EMono = new(EinsteinMonomials);

    /// <summary>
    /// Pencil of L2 = (1/2) g(t, O(dt)) + g(t, O(Riem_lin h)) + (kappa/2) g(t,t) + (1/2) t^T massV t + einstein x (sqrt(g) R)_2[h],
    /// i.e. the phase654 pencil plus the Hessian massV of the cubic term at the background and the second-order term
    /// (sqrt(g) R)_2 = -(1/2) h^{ab} G_ab(h) (true derivatives; with the derivative replaced by xi the Hessian is + einstein x h G h).
    /// </summary>
    public static Pencil Displaced(string name, GuSpace sp, Fr[] m, Fr kappa, Fr[,]? massV, Fr einstein, bool withH, Fr[,]? embed = null, Fr[,]? rot = null)
    {
        var (slots, mass, n) = sp.SlotMatrices(m, withH, embed);
        int nFull = sp.NT + (withH ? 10 : 0);
        var total = new Fr[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) total[i, j] = kappa * mass[i, j];
        if (massV is not null)
        {
            if (embed is null)
            {
                for (int i = 0; i < sp.NT; i++) for (int j = 0; j < sp.NT; j++) total[i, j] += massV[i, j];
            }
            else
            {
                var cols = new List<(int R, Fr V)>[n];
                for (int c = 0; c < n; c++) { cols[c] = []; for (int i = 0; i < sp.NT; i++) if (!embed[i, c].IsZero) cols[c].Add((i, embed[i, c])); }
                for (int a = 0; a < n; a++)
                    for (int b = 0; b < n; b++)
                    {
                        Fr s = Fr.Zero;
                        foreach (var (i, vi) in cols[a]) foreach (var (j, vj) in cols[b]) if (!massV[i, j].IsZero) s += vi * massV[i, j] * vj;
                        total[a, b] += s;
                    }
            }
        }
        if (withH && !einstein.IsZero)
        {
            // h occupies the last ten coordinates (identity embedding on h in every embedding used here)
            int off = n - 10;
            var em = EMono.Value;
            for (int mono = 0; mono < 10; mono++)
                for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) slots[4 + mono][off + i, off + j] += einstein * em[mono][i, j];
        }
        _ = nFull;
        return GuSpace.FromSlots(name, slots, total, Fr.One, n, rot);
    }

    /// <summary>Number of entries of a t-t matrix joining equal/unequal algebra-degree parity.</summary>
    public static (long Same, long Mixed) ParityCount(GuSpace sp, Fr[,] mat)
    {
        long same = 0, mixed = 0;
        for (int i = 0; i < sp.NT; i++) for (int j = 0; j < sp.NT; j++) if (!mat[i, j].IsZero) { if (sp.Odd[i] == sp.Odd[j]) same++; else mixed++; }
        return (same, mixed);
    }

    public static Fr[,] Combine(Fr[][,] perOp, Fr[] m, Fr scale)
    {
        int n = perOp[0].GetLength(0);
        var r = new Fr[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) r[i, j] = Fr.Zero;
        for (int op = 0; op < Ops.NOps; op++)
        {
            if (m[op].IsZero) continue;
            var c = m[op] * scale;
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (!perOp[op][i, j].IsZero) r[i, j] += c * perOp[op][i, j];
        }
        return r;
    }

    /// <summary>For a symmetric matrix [[K, C],[C^T, H]] with H the last nh x nh block: H - C^T K^-1 C (K must be invertible).</summary>
    public static Fr[,] SchurOntoLast(Fr[,] full, int nh)
    {
        int n = full.GetLength(0) - nh, w = n + nh;
        var a = new Fr[n, w];
        for (int i = 0; i < n; i++) for (int j = 0; j < w; j++) a[i, j] = full[i, j];
        for (int c = 0; c < n; c++)
        {
            int p = -1;
            for (int r = c; r < n; r++) if (!a[r, c].IsZero) { p = r; break; }
            if (p < 0) throw new InvalidOperationException("singular displacement block");
            if (p != c) for (int j = 0; j < w; j++) (a[p, j], a[c, j]) = (a[c, j], a[p, j]);
            var d = a[c, c];
            for (int j = c; j < w; j++) if (!a[c, j].IsZero) a[c, j] = a[c, j] / d;
            for (int r = 0; r < n; r++)
            {
                if (r == c || a[r, c].IsZero) continue;
                var f = a[r, c];
                for (int j = c; j < w; j++) if (!a[c, j].IsZero) a[r, j] -= f * a[c, j];
            }
        }
        var s = new Fr[nh, nh];
        for (int i = 0; i < nh; i++)
            for (int j = 0; j < nh; j++)
            {
                Fr acc = full[n + i, n + j];
                for (int k = 0; k < n; k++) if (!full[n + i, k].IsZero && !a[k, n + j].IsZero) acc -= full[n + i, k] * a[k, n + j];
                s[i, j] = acc;
            }
        return s;
    }
}
