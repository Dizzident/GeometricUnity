using Phase633;

namespace Phase654;

public sealed class HSectorResult
{
    public int CoupledComponents, CoupledDisplacementComponents, GenericKernel, NullKernel, Pos, Neg, Zero, ChainsGe2, ChainsGe3, ChainsGe4;
    public string PhysHelicity = "", RadicalHelicity = "";
    public int[] PhysHel = [], RadHel = [];
    public bool SimpleSpinTwo => GenericKernel == 4 && NullKernel == 6 && ChainsGe2 == 0 && ((Pos == 2 && Neg == 0) || (Pos == 0 && Neg == 2)) && PhysHel.Length > 2 && PhysHel[2] == 2;
    public string Text => $"T components coupled to h: {CoupledDisplacementComponents} in {CoupledComponents} connected pieces; off-shell kernel {GenericKernel}; null cone: kernel {NullKernel}, residue ({Pos},{Neg},{Zero}), Jordan chains >=2: {ChainsGe2}, >=3: {ChainsGe3}, >=4: {ChainsGe4}; helicity of kernel/radical {{{PhysHelicity}}}, of the radical {{{RadicalHelicity}}}";
}

/// <summary>
/// Null-cone structure of the metric fluctuation by exact elimination of the displacement field. For kappa != 0 the
/// T-block K(u) is invertible at u = 0, so the local structure of the pencil [[K, E],[E^T, 0]] at the null cone is that of
/// S(u) = -E(u)^T K(u)^-1 E(u) (10 x 10), whose Taylor coefficients S0..S3 are computed exactly.
/// </summary>
public static class HSector
{
    public static HSectorResult Analyze(GuSpace gs, Fr[] m, Fr kappa, Fr[,] hRot)
    {
        int nt = gs.NT;
        var parts = gs.Parts(m, true);
        var parent = Enumerable.Range(0, nt).ToArray();
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        var coupled = new HashSet<int>();
        foreach (var ((slot, i, j), _) in parts)
        {
            if (slot < 4) { int a = Find(i), b = Find(j); if (a != b) parent[a] = b; }
            else coupled.Add(i);
        }
        var roots = coupled.Select(Find).ToHashSet();
        var groups = Enumerable.Range(0, nt).Where(i => roots.Contains(Find(i))).GroupBy(Find).Select(g => g.ToArray()).ToList();
        var res = new HSectorResult { CoupledComponents = groups.Count, CoupledDisplacementComponents = groups.Sum(g => g.Length) };
        var s = new Fr[4][,];
        for (int k = 0; k < 4; k++) s[k] = Mx.Zero(10);
        var sGen = Mx.Zero(10);
        Fr uStar = Ex.F(7, 3), half = Ex.F(1, 2), quarter = Ex.F(1, 4);
        foreach (var idx in groups)
        {
            int n = idx.Length;
            var loc = new Dictionary<int, int>();
            for (int i = 0; i < n; i++) loc[idx[i]] = i;
            var k0 = Mx.Zero(n); var k1 = Mx.Zero(n);
            for (int i = 0; i < n; i++) k0[i, i] = kappa * (Fr)gs.GDiag[idx[i]];
            var e = new Fr[3][,];
            for (int t = 0; t < 3; t++) { e[t] = new Fr[n, 10]; for (int i = 0; i < n; i++) for (int j = 0; j < 10; j++) e[t][i, j] = Fr.Zero; }
            foreach (var ((slot, i, j), v) in parts)
            {
                if (!loc.TryGetValue(i, out int li)) continue;
                if (slot < 4)
                {
                    int lj = loc[j];
                    // xi_0 = (u+1)/2, xi_3 = (u-1)/2
                    Fr c0 = slot == 0 ? half * v : slot == 3 ? -half * v : Fr.Zero, c1 = slot == 0 || slot == 3 ? half * v : Fr.Zero;
                    k0[li, lj] += c0; k0[lj, li] += c0; k1[li, lj] += c1; k1[lj, li] += c1;
                }
                else
                {
                    var (mu, nu) = GuSpace.Monos[slot - 4];
                    int hI = j - nt;
                    // xi_0^2 = (u^2+2u+1)/4, xi_0 xi_3 = (u^2-1)/4, xi_3^2 = (u^2-2u+1)/4
                    if (mu == 0 && nu == 0) { e[0][li, hI] += quarter * v; e[1][li, hI] += half * v; e[2][li, hI] += quarter * v; }
                    else if (mu == 0 && nu == 3) { e[0][li, hI] -= quarter * v; e[2][li, hI] += quarter * v; }
                    else if (mu == 3 && nu == 3) { e[0][li, hI] += quarter * v; e[1][li, hI] -= half * v; e[2][li, hI] += quarter * v; }
                }
            }
            var x0 = Phase652.Curv.Inverse(k0);
            var mm = Mx.Mul(x0, k1);
            // K^-1 = X0 - u M X0 + u^2 M^2 X0 - u^3 M^3 X0 + ...
            var kinv = new Fr[4][,];
            kinv[0] = x0;
            for (int t = 1; t < 4; t++) kinv[t] = Mx.Scale(-Fr.One, Mx.Mul(mm, kinv[t - 1]));
            for (int a = 0; a < 3; a++)
                for (int b = 0; b < 3; b++)
                    for (int t = 0; t < 4; t++)
                    {
                        int k = a + b + t;
                        if (k > 3) continue;
                        Accumulate(s[k], e[a], kinv[t], e[b]);
                    }
            // generic point
            var kg = Mx.Add(k0, Mx.Scale(uStar, k1));
            var eg = new Fr[n, 10];
            for (int i = 0; i < n; i++) for (int j = 0; j < 10; j++) eg[i, j] = e[0][i, j] + uStar * e[1][i, j] + uStar * uStar * e[2][i, j];
            Accumulate(sGen, eg, Phase652.Curv.Inverse(kg), eg);
        }
        res.GenericKernel = 10 - Ex.Rank(sGen);
        int g = res.GenericKernel;
        var ker = Ex.Kernel(s[0]);
        res.NullKernel = ker.Count;
        var rk = Ex.Restrict(s[1], ker);
        (res.Pos, res.Neg, res.Zero) = Ex.Inertia(rk);
        int Toeplitz(int k)
        {
            int sz = (k + 1) * 10;
            var t = Mx.Zero(sz);
            for (int bi = 0; bi <= k; bi++) for (int bj = 0; bj <= bi; bj++)
                    for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) t[bi * 10 + i, bj * 10 + j] = s[bi - bj][i, j];
            return sz - Ex.Rank(t);
        }
        int d0 = ker.Count - g, d1 = Toeplitz(1) - 2 * g, d2 = Toeplitz(2) - 3 * g, d3 = Toeplitz(3) - 4 * g;
        res.ChainsGe2 = d1 - d0; res.ChainsGe3 = d2 - d1; res.ChainsGe4 = d3 - d2;
        var rad = new List<Fr[]>();
        foreach (var c in Ex.Kernel(rk))
        {
            var v = new Fr[10];
            for (int i = 0; i < 10; i++) { Fr acc = Fr.Zero; for (int a = 0; a < ker.Count; a++) acc += c[a] * ker[a][i]; v[i] = acc; }
            rad.Add(v);
        }
        var hk = Analyzer.Helicities(hRot, ker); var hr = Analyzer.Helicities(hRot, rad);
        if (hk is not null && hr is not null)
        {
            res.PhysHel = hk.Zip(hr, (x, y) => x - y).ToArray(); res.RadHel = hr;
            res.PhysHelicity = Hel(res.PhysHel); res.RadicalHelicity = Hel(hr);
        }
        else res.PhysHelicity = res.RadicalHelicity = "not-invariant";
        return res;
    }

    private static string Hel(int[] h)
    {
        var p = new List<string>();
        for (int lam = 0; lam < h.Length; lam++) if (h[lam] != 0) p.Add(lam == 0 ? $"0:{h[lam]}" : $"+-{lam}:{h[lam] / 2}");
        return string.Join(",", p);
    }

    /// <summary>s -= E_a^T X E_b.</summary>
    private static void Accumulate(Fr[,] s, Fr[,] ea, Fr[,] x, Fr[,] eb)
    {
        int n = x.GetLength(0);
        var xe = new Fr[n, 10];
        var nzb = new List<(int I, int J, Fr V)>();
        for (int i = 0; i < n; i++) for (int j = 0; j < 10; j++) { xe[i, j] = Fr.Zero; if (!eb[i, j].IsZero) nzb.Add((i, j, eb[i, j])); }
        if (nzb.Count == 0) return;
        foreach (var (i, j, v) in nzb) for (int r = 0; r < n; r++) if (!x[r, i].IsZero) xe[r, j] += x[r, i] * v;
        for (int r = 0; r < n; r++)
            for (int a = 0; a < 10; a++)
            {
                if (ea[r, a].IsZero) continue;
                for (int b = 0; b < 10; b++) if (!xe[r, b].IsZero) s[a, b] -= ea[r, a] * xe[r, b];
            }
    }
}
