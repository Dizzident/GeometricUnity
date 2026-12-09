using Phase632;
using Phase636;
using Phase637;

namespace Phase644;

/// <summary>Helpers around the linked phase637 first-order members (read-only reuse).</summary>
public static class Grav
{
    public static int[] Deg(Alg a, params int[] degs) => a.Blades(b => degs.Contains(Alg.Deg(b)));
    public static int[] SpinTN(Alg a) => a.Blades(b => Alg.Deg(b) == 2 && a.TCount(b) != 1);

    /// <summary>Same normalisation rule as phase637 Program.Auto: the coefficient (1 or -i) that makes the term real.</summary>
    public static Term Auto(Alg alg, int m1, int m2, int m3, int[] g, int[] w)
    {
        var raw = new Term(m1, m2, m3, Gi.One);
        var inG = new bool[alg.Dim];
        foreach (int j in g) inG[j] = true;
        for (int a = 0; a < w.Length; a++)
            for (int b = a + 1; b < w.Length; b++)
            {
                int j = w[a] ^ w[b] ^ m1 ^ m2 ^ m3;
                if (!inG[j]) continue;
                var v = Member.TermVal(alg, raw, alg.F(w[a]), alg.F(w[b]), alg.F(j)) - Member.TermVal(alg, raw, alg.F(w[b]), alg.F(w[a]), alg.F(j));
                if (v.IsZero) continue;
                return v.Im == 0 ? raw : new Term(m1, m2, m3, new Gi(0, -1));
            }
        return raw;
    }

    public static Mono[][] DualBackground(Alg alg) =>
        Enumerable.Range(0, 4).Select(mu => new[] { Alg.E(alg.TBit[mu]), alg.DualFrame(mu) }).ToArray();

    public static int Rank(long[,] m)
    {
        int nr = m.GetLength(0), nc = m.GetLength(1);
        if (nr == 0 || nc == 0) return 0;
        var flat = new long[nr * nc];
        for (int r = 0; r < nr; r++) for (int c = 0; c < nc; c++) flat[r * nc + c] = m[r, c];
        return Lin.Rank(flat, nr, nc, new long[flat.Length]);
    }

    /// <summary>All Euler-Lagrange expressions of the member vanish at the flat background jet (theta = background, A = 0, all derivatives 0).</summary>
    public static bool BackgroundSolves(Member m, Mono[][] bg)
    {
        var jet = Jet.Empty();
        for (int mu = 0; mu < 4; mu++)
            foreach (var mono in bg[mu]) jet.Th[mu].AddTo(mono.B, Alg.Unit(mono.Ph));
        return EL.Eval(m, jet).All(v => v == 0);
    }

    /// <summary>
    /// Number of non-zero values of Re tr(m1 X m2 Y m3 Z) (antisymmetrised in X, Y) over X in blades1, Y in blades2,
    /// Z in gBlades: used to show that a class of frame or connection components is absent from the member at all orders
    /// (the action is trilinear in (theta, theta, F)).
    /// </summary>
    public static long TrilinearNonZero(Member m, int[] blades1, int[] blades2, int[] gBlades)
    {
        var alg = m.A;
        var inG = new bool[alg.Dim];
        foreach (int j in gBlades) inG[j] = true;
        long nz = 0;
        foreach (var t in m.Terms)
            foreach (int x in blades1)
                foreach (int y in blades2)
                {
                    int j = x ^ y ^ t.M1 ^ t.M2 ^ t.M3;
                    if (!inG[j]) continue;
                    var v = Member.TermVal(alg, t, alg.F(x), alg.F(y), alg.F(j)).Re - Member.TermVal(alg, t, alg.F(y), alg.F(x), alg.F(j)).Re;
                    if (v != 0) nz++;
                }
        return nz;
    }
}

public sealed record ResidueRow(long[] K, long KSquared, long Pos, long Neg, long Zero, long KernelDim, long GenericKernel, long NonSimple);

/// <summary>
/// Joined quadratic symbol. Variables: [a (connection of the first-order member, 4 x dim g)] [h (frame, 4 x dim W)]
/// [extra gauge components not contained in the member's connection] [coset scalars].
///   H(k) = gravScale * [[Q, C(k)], [C(k)^T, 0]]  +  kappa * (phase640 gauge/coset symbol placed on its components)
/// Both pieces are the real symmetric matrices of L2 = 1/2 u^dagger H u in their own (unitarily rotated) Fourier
/// variables; the rotations are compatible (connection: i relative to the frame; coset scalar: i relative to the
/// gauge field), so the sum is the symbol of the sum of the actions.
/// </summary>
public sealed class Joined
{
    public readonly QuadModel Qm;
    public readonly Phase640.GaugeSpec? Spec;
    public readonly long GravScale, Kappa;
    public readonly int Na, Nh, Dim;
    public readonly int[] GaugeIndex;   // phase640 symbol index -> joined index
    public readonly bool[] IsGaugeSector;
    public readonly int[] All;
    public static readonly long[] N0 = [1, 0, 0, 0];

    /// <param name="map">(mu, phase640 algebra index) -> connection index of the member, or -1 to append a new variable.</param>
    public Joined(QuadModel qm, long gravScale, Phase640.GaugeSpec? spec, Func<int, int, int>? map, long kappa)
    {
        Qm = qm; Spec = spec; GravScale = gravScale; Kappa = kappa; Na = qm.Na; Nh = qm.Nh;
        int next = Na + Nh;
        if (spec is null) { GaugeIndex = []; }
        else
        {
            GaugeIndex = new int[spec.Dim];
            for (int mu = 0; mu < 4; mu++)
                for (int a = 0; a < spec.DG; a++)
                {
                    int t = map is null ? -1 : map(mu, a);
                    GaugeIndex[spec.AIndex(mu, a)] = t >= 0 ? t : next++;
                }
            for (int j = 0; j < spec.DP; j++) GaugeIndex[spec.PIndex(j)] = next++;
        }
        Dim = next;
        IsGaugeSector = new bool[Dim];
        foreach (int g in GaugeIndex) IsGaugeSector[g] = true;
        All = Enumerable.Range(0, Dim).ToArray();
    }

    public long[,] H(long[] k)
    {
        var h = new long[Dim, Dim];
        for (int i = 0; i < Na; i++)
        {
            foreach (var (j, v) in Qm.QRow[i]) h[i, j] += GravScale * v;
            foreach (var (j, c) in Qm.CRowA[i])
            {
                long v = GravScale * QuadModel.Dot(c, k);
                h[i, Na + j] += v; h[Na + j, i] += v;
            }
        }
        if (Spec is not null)
        {
            var q = Phase640.Gauge.Symbol(Spec, k);
            for (int p = 0; p < Spec.Dim; p++)
                for (int r = 0; r < Spec.Dim; r++)
                    if (q[p, r] != 0) h[GaugeIndex[p], GaugeIndex[r]] += Kappa * q[p, r];
        }
        return h;
    }

    public static long Sq(long[] k) => k[0] * k[0] - k[1] * k[1] - k[2] * k[2] - k[3] * k[3];

    public long KernelDim(long[] k) => Sym.Inertia(H(k)).Zero;

    public (long Pos, long Neg, long Zero) Inertia(long[] k) => Sym.Inertia(H(k));

    /// <summary>Residue form d/d omega H(k0 + omega n), n = (1,0,0,0), on ker H(k0) (H is at most quadratic in k).</summary>
    public ResidueRow Residue(long[] k0, long genericKernel)
    {
        var h0 = H(k0);
        var hp = H([k0[0] + 1, k0[1], k0[2], k0[3]]);
        var hm = H([k0[0] - 1, k0[1], k0[2], k0[3]]);
        var r = new long[Dim, Dim];
        for (int i = 0; i < Dim; i++)
            for (int j = 0; j < Dim; j++)
            {
                long d = hp[i, j] - hm[i, j];
                if ((d & 1) != 0) throw new InvalidOperationException("odd derivative entry");
                r[i, j] = d / 2;
            }
        var res = Sym.OnKernel(h0, r, All);
        return new ResidueRow(k0, Sq(k0), res.Pos, res.Neg, res.Zero, res.KerDim, genericKernel, res.KerDim - genericKernel - res.Pos - res.Neg);
    }

    /// <summary>Number of non-zero symbol entries between the gauge/coset variables and all other variables.</summary>
    public long CrossEntries(long[] k)
    {
        var h = H(k);
        long n = 0;
        for (int i = 0; i < Dim; i++)
            for (int j = 0; j < Dim; j++)
                if (h[i, j] != 0 && IsGaugeSector[i] != IsGaugeSector[j]) n++;
        return n;
    }

    public bool Annihilated(long[,] h, long[] v)
    {
        for (int i = 0; i < Dim; i++)
        {
            long s = 0;
            for (int j = 0; j < Dim; j++) if (v[j] != 0 && h[i, j] != 0) s += h[i, j] * v[j];
            if (s != 0) return false;
        }
        return true;
    }

    /// <summary>
    /// Linearised gauge vector of the member generator gi: a_sigma = k_sigma f_L, h_mu = s [theta_mu, f_L]; when the
    /// generator is identified with the phase640 algebra index specA, the coset scalars shift by -C[specA, .].
    /// </summary>
    public long[] GaugeVector(int gi, long[] k, int s, int specA)
    {
        var v = new long[Dim];
        for (int sigma = 0; sigma < 4; sigma++) v[sigma * Qm.Ng + gi] = k[sigma];
        foreach (var (j, val) in Qm.GaugeHPart(gi)) v[Na + j] += s * val;
        if (specA >= 0 && Spec is not null)
            for (int j = 0; j < Spec.DP; j++) v[GaugeIndex[Spec.PIndex(j)]] = -Spec.C[specA, j];
        return v;
    }

    /// <summary>Gauge vector of an appended (non-member) gauge generator.</summary>
    public long[] ExtraGaugeVector(int specA, long[] k)
    {
        var v = new long[Dim];
        var g = Phase640.Gauge.GaugeVector(Spec!, k, specA);
        for (int p = 0; p < Spec!.Dim; p++) v[GaugeIndex[p]] = g[p];
        return v;
    }

    /// <summary>Linearised diffeomorphism h_mu = k_mu (background theta_nu), everything else 0. Null when the background leaves W.</summary>
    public long[]? DiffeoVector(int nu, long[] k)
    {
        var v = new long[Dim];
        foreach (var gn in Qm.Bg[nu])
        {
            int wk = Qm.M.WIdx[gn.B];
            int rel = (gn.Ph - Qm.M.A.F(gn.B).Ph) & 3;
            if (wk < 0 || (rel & 1) != 0) return null;
            for (int mu = 0; mu < 4; mu++) v[Na + mu * Qm.Nw + wk] += k[mu] * (rel == 0 ? 1 : -1);
        }
        return v;
    }

    /// <summary>
    /// Value of the eliminated gravity form -c^T Q^-1 c, c = C(k) h, for a frame fluctuation h supported on the
    /// tangent frame, eliminating the listed connection components (Q restricted to them must be invertible and
    /// c must be supported on them). Returns null otherwise.
    /// </summary>
    public Frac? EliminatedValue(long[] k, long[] hVec, int[] aIdx)
    {
        var c = new long[Na];
        for (int i = 0; i < Na; i++)
            foreach (var (j, cc) in Qm.CRowA[i]) c[i] += GravScale * QuadModel.Dot(cc, k) * hVec[j];
        var inSet = new bool[Na];
        foreach (int i in aIdx) inSet[i] = true;
        for (int i = 0; i < Na; i++) if (c[i] != 0 && !inSet[i]) return null;
        int n = aIdx.Length;
        var pos = new Dictionary<int, int>();
        for (int i = 0; i < n; i++) pos[aIdx[i]] = i;
        var q = new Frac[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) q[i, j] = 0;
        for (int i = 0; i < n; i++)
            foreach (var (j, v) in Qm.QRow[aIdx[i]])
                if (pos.TryGetValue(j, out int pj)) q[i, pj] = GravScale * v;
        var b = new Frac[n, 1];
        for (int i = 0; i < n; i++) b[i, 0] = c[aIdx[i]];
        var x = Frac.Solve(q, b);
        if (x is null) return null;
        Frac s = 0;
        for (int i = 0; i < n; i++) s += (Frac)c[aIdx[i]] * x[i, 0];
        return -s;
    }
}
