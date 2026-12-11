using System.Numerics;
using P665;
using P666;

namespace P673;

/// <summary>Shared context and small exact tools of the study.</summary>
public sealed class Ctx
{
    public readonly Report Rep; public readonly ParallelOptions PO = Report.PO;
    public static readonly int[] Eta = P673.Rep.Eta;
    /// <summary>4 G_a at fibre parameter 1/2: 21 on the five legs (four horizontal + fibre trace), 15 on the nine.</summary>
    public static readonly long[] Tau = Enumerable.Range(0, 14).Select(a => P673.Rep.Five.Contains(a) ? 21L : 15L).ToArray();
    public Ctx(Report rep) { Rep = rep; }
    public static long[] Axis(int a, long v = 1) { var p = new long[14]; p[a] = v; return p; }
    public static long Dot(long[] p) { long s = 0; for (int a = 0; a < 14; a++) s += Eta[a] * p[a] * p[a]; return s; }
    public static long DotFive(long[] p) => P673.Rep.Five.Sum(a => Eta[a] * p[a] * p[a]);
    public static long DotNine(long[] p) => P673.Rep.Nine.Sum(a => Eta[a] * p[a] * p[a]);
    public static string MomStr(long[] p) => string.Join(" ", Enumerable.Range(0, 14).Where(a => p[a] != 0).Select(a => (p[a] == 1 ? "" : p[a] == -1 ? "-" : p[a] + "*") + P673.Rep.Names[a]));
    /// <summary>W(P) = sum_j (sum_{a != j} tau_a^2) eta_j P_j^2.</summary>
    public static BigInteger W(long[] tau, long[] p) { BigInteger st = 0; foreach (var t in tau) st += t * t; BigInteger w = 0; for (int j = 0; j < 14; j++) w += (st - tau[j] * tau[j]) * Eta[j] * p[j] * p[j]; return w; }

    /// <summary>A representation adapted to the support of p: the axes of the support are placed in the first slots, so that
    /// every remaining slot carries one unused axis of each square sign whenever possible.</summary>
    public static Rep Adapted(int cs, long[] p)
    {
        var r = new Rep(cs, Enumerable.Range(0, 14).Where(a => p[a] != 0).ToArray());
        if (!r.CliffordRelations() || !r.OmDiagonal) throw new InvalidOperationException("representation check failed");
        return r;
    }
    public static Rep Default(int cs = 1) => Adapted(cs, new long[14]);

    /// <summary>Exact rank over the rationals (fraction-free elimination, arbitrary precision).</summary>
    public static int Rank(long[,] src)
    {
        int n = src.GetLength(0), m = src.GetLength(1); var a = new BigInteger[n, m];
        for (int i = 0; i < n; i++) for (int k = 0; k < m; k++) a[i, k] = src[i, k];
        int r = 0; BigInteger prev = 1;
        for (int c = 0; c < m && r < n; c++)
        {
            int piv = -1; for (int i = r; i < n; i++) if (!a[i, c].IsZero) { piv = i; break; }
            if (piv < 0) continue;
            if (piv != r) for (int k = 0; k < m; k++) (a[r, k], a[piv, k]) = (a[piv, k], a[r, k]);
            for (int i = r + 1; i < n; i++) { for (int k = c + 1; k < m; k++) a[i, k] = (a[i, k] * a[r, c] - a[i, c] * a[r, k]) / prev; a[i, c] = 0; }
            prev = a[r, c]; r++;
        }
        return r;
    }
    /// <summary>Exact rank of an operator on V: sum of the exact ranks of the blocks of its zero pattern.</summary>
    public static int RankV(long[] m) { var comps = Op.Components(m); int r = 0; foreach (var c in comps) if (c.Length > 1 || m[(long)c[0] * Op.NV + c[0]] != 0) r += Rank(Op.Sub(m, c)); return r; }

    /// <summary>Half of an input index: +1 for I = {zeta_+, nu_-}, -1 for II = {zeta_-, nu_+}.</summary>
    public static int InHalf(Rep r, int k) => k < 14 * 128 ? r.Chi[k % 128] : -r.Chi[k % 128];
    /// <summary>Half of an output index: +1 for I' = {E_zeta,-, E_nu,+}, -1 for II' = {E_zeta,+, E_nu,-}.</summary>
    public static int OutHalf(Rep r, int i) => i < 14 * 128 ? -r.Chi[i % 128] : r.Chi[i % 128];
    /// <summary>Which of the four (input half -> output half) patterns carry entries: "I->I'", "I->II'", "II->I'", "II->II'".</summary>
    public static string HalfPattern(Rep r, long[] m)
    {
        var seen = new bool[4];
        for (int i = 0; i < Op.NV; i++) { long o = (long)i * Op.NV; int oh = OutHalf(r, i); for (int k = 0; k < Op.NV; k++) if (m[o + k] != 0) seen[(InHalf(r, k) > 0 ? 0 : 2) + (oh > 0 ? 0 : 1)] = true; }
        var names = new[] { "I->I'", "I->II'", "II->I'", "II->II'" };
        var l = names.Where((_, i) => seen[i]).ToList();
        return l.Count == 0 ? "none" : string.Join(",", l);
    }

    /// <summary>Exact check of the infinitesimal covariance on the 1920-dimensional space. For the generator of the
    /// rotation in the plane (a,b): u = (1/2) G_a G_b on every spinor index minus the vector action l on the leg index,
    /// l_b^a = cs eta_b, l_a^b = -cs eta_a. Tested (multiplied by 2): for every basis momentum e_c
    ///   sigma(e_c) (2u) - (2u) sigma(e_c) = 2 sigma(l e_c),    and for every zeroth-order operator M:  M (2u) - (2u) M = 0.
    /// The symbol is linear in the momentum, so the 14 basis momenta give the identity for all momenta.</summary>
    public bool Covariant(Rep r, long[][]? sigmaBasis, long[][] zeroth, (int a, int b)[] gens, int targetSign = 1)
    {
        var sRows = sigmaBasis?.Select(Op.Rows).ToArray(); var mRows = zeroth.Select(Op.Rows).ToArray();
        int bad = 0;
        Parallel.For(0, gens.Length, PO, gi =>
        {
            var (a, b) = gens[gi]; var g2 = r.G[a] * r.G[b];
            long lba = r.Cs * Eta[b], lab = -r.Cs * Eta[a];       // l_b^a, l_a^b
            // rows of 2u
            var u = new (int c, long v)[Op.NV][];
            for (int idx = 0; idx < Op.NV; idx++)
            {
                int leg = idx / 128, i = idx % 128;
                var l = new List<(int, long)> { (leg * 128 + g2.Perm[i], g2.Sgn[i]) };
                if (leg == b) l.Add((a * 128 + i, -2 * lba));
                if (leg == a) l.Add((b * 128 + i, -2 * lab));
                u[idx] = l.ToArray();
            }
            var acc = new long[Op.NV]; var touched = new List<int>();
            bool Test((int c, long v)[][] A, (int c, long v)[][]? target, long tf)
            {
                for (int i = 0; i < Op.NV; i++)
                {
                    touched.Clear();
                    foreach (var (l, av) in A[i]) foreach (var (k, uv) in u[l]) { acc[k] += av * uv; touched.Add(k); }
                    foreach (var (l, uv) in u[i]) foreach (var (k, av) in A[l]) { acc[k] -= uv * av; touched.Add(k); }
                    if (target != null) foreach (var (k, tv) in target[i]) { acc[k] -= 2 * tf * tv; touched.Add(k); }
                    bool ok = true;
                    foreach (int k in touched) { if (acc[k] != 0) ok = false; acc[k] = 0; }
                    if (!ok) return false;
                }
                return true;
            }
            bool good = true;
            if (sRows != null)
                for (int c = 0; c < 14 && good; c++)
                    good = c == a ? Test(sRows[c], sRows[b], targetSign * lba) : c == b ? Test(sRows[c], sRows[a], targetSign * lab) : Test(sRows[c], null, 0);
            foreach (var m in mRows) if (good) good = Test(m, null, 0);
            if (!good) Interlocked.Increment(ref bad);
        });
        return bad == 0;
    }
    public static (int a, int b)[] Pairs(int[] axes) { var l = new List<(int, int)>(); for (int i = 0; i < axes.Length; i++) for (int j = i + 1; j < axes.Length; j++) l.Add((axes[i], axes[j])); return l.ToArray(); }

    /// <summary>The operator of the plain link written through the collective spinors (the leg-by-leg reduction):
    ///   E_j  = cnorm [ (Pslash + mu_j) zeta_j + (G_j Pslash - P_j - (s1 - t_j) G_j) c1 + G_j c2 - cs G_j c3 ] + (P_j + t_j G_j) nu,
    ///   E_nu = c3 - epsC cs c2,
    /// c1 = sum_b G^b zeta_b, c2 = sum_b t_b G^b zeta_b, c3 = sum_b eta_b P_b zeta_b, Pslash = sum_a P_a G^a, s1 = sum t, mu_j = s1 - 2 t_j.</summary>
    public static long[] Reduced(Rep r, long[] p, long[] t, int epsC, long cnorm)
    {
        const int NS = 128; var m = new long[(long)Op.NV * Op.NV];
        long s1 = t.Sum();
        var ps = new Dense(); for (int a = 0; a < 14; a++) if (p[a] != 0) ps.AddMono(r.Up[a], p[a]);
        void Put(int rowLeg, int colLeg, Dense d, long f) { for (int i = 0; i < NS; i++) for (int c = 0; c < NS; c++) { long v = d.V[i * NS + c]; if (v != 0) m[(long)(rowLeg * NS + i) * Op.NV + colLeg * NS + c] += f * v; } }
        for (int j = 0; j < 14; j++)
        {
            var gj = Dense.FromMono(r.G[j]);
            var diag = Dense.Add(ps, P673.Rep.Scalar(s1 - 2 * t[j])); Put(j, j, diag, cnorm);
            var x = ps.LeftMono(r.G[j]); x.AddScaled(P673.Rep.Scalar(1), -p[j]); x.AddScaled(gj, -(s1 - t[j]));
            for (int b = 0; b < 14; b++)
            {
                Put(j, b, x.RightMono(r.Up[b]), cnorm);
                if (t[b] != 0) Put(j, b, gj.RightMono(r.Up[b]), cnorm * t[b]);
                if (p[b] != 0) Put(j, b, gj, -cnorm * r.Cs * Eta[b] * p[b]);
            }
            var zn = P673.Rep.Scalar(p[j]); zn.AddScaled(gj, t[j]); Put(j, 14, zn, 1);
            var nz = P673.Rep.Scalar(Eta[j] * p[j]); nz.AddMono(r.Up[j], -epsC * r.Cs * t[j]); Put(14, j, nz, 1);
        }
        return m;
    }

    public static UPoly U(params long[] ascending) => new(ascending.Select(v => (Q)v));
    public static UPoly UBig(params BigInteger[] ascending) => new(ascending.Select(v => new Q(v, 1)));
    public static string RootStr(UPoly p) { var (neg, pos, zero, nonReal, maxMult) = p.RootCounts(); return $"{pos} positive real, {neg} negative real, {zero} zero, {nonReal} non-real (largest multiplicity {maxMult})"; }
}
