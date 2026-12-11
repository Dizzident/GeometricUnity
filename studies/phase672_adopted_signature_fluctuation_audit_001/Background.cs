using System.Numerics;
using P665;
using P666;
using P671;

namespace P672;

using MV = Dictionary<int, Q>;

/// <summary>Background data of the chirally projected members, with the dictionary reference implementation of the
/// Clifford algebra and of the Wang curvature linked from phase671 (exact rationals).</summary>
public sealed class Background
{
    public const int NAX = 14, FULL = (1 << NAX) - 1;
    public readonly Geom Geo; public readonly Cliff<Q> Cl; public readonly Q Lambda;
    public Q Om2; public Q? Root; public bool Anticommutes;
    public MV[] Bf = Array.Empty<MV>(); public Dictionary<(int, int), MV> FB = new();
    public MV[] CA = Array.Empty<MV>(); public MV[][] C = new MV[2][];      // C[0]: s = +1, C[1]: s = -1  (C = O_s(F_B))
    public Q[] Coef = new Q[NAX]; public bool PureDegreeOne;
    public MV Omega = new();

    public Background(Q lambda)
    {
        Lambda = lambda; Geo = new Geom(lambda); Cl = new Cliff<Q>(Geo);
        Omega = Cl.Mono(FULL, Q.One);
        var o2 = Cl.Mul(Omega, Omega); Om2 = o2.Count == 1 && o2.ContainsKey(0) ? o2[0] : throw new InvalidOperationException("Omega^2 not scalar");
        Anticommutes = Enumerable.Range(0, NAX).All(a => { var x = new MV(); Cl.AddMul(x, Omega, Cl.Mono(1 << a, Q.One), Q.One); Cl.AddMul(x, Cl.Mono(1 << a, Q.One), Omega, Q.One); return x.Count == 0; });
        Root = RationalSqrt(Om2);
        Bf = Cl.Bform(); FB = Cl.Curv(Bf);
        CA = Cl.E3(FB, -1, -1);
        PureDegreeOne = true;
        for (int j = 0; j < NAX; j++) { if (CA[j].Keys.Any(k => k != 1 << j)) PureDegreeOne = false; Coef[j] = CA[j].TryGetValue(1 << j, out var v) ? v : Q.Zero; }
        if (Root != null)
        {
            var cO = Cl.E3(FB, -1, -1, Omega);
            for (int si = 0; si < 2; si++) C[si] = Cliff<Q>.FormAdd(CA, cO, (Q)(si == 0 ? 1 : -1) / Root.Value);
        }
    }
    public static Q? RationalSqrt(Q x)
    {
        if (x.Sign <= 0) return null;
        static BigInteger? Isqrt(BigInteger n) { var r = (BigInteger)Math.Floor(Math.Sqrt((double)n)); while (r * r > n) r--; while ((r + 1) * (r + 1) <= n) r++; return r * r == n ? r : null; }
        var a = Isqrt(x.N); var b = Isqrt(x.D); return a == null || b == null ? null : new Q(a.Value, b.Value);
    }
    /// <summary>O_s(w) = E3A(w) with G_jab replaced by (1 + s Omega^) G_jab on both sides.</summary>
    public MV[] Os(Dictionary<(int, int), MV> w, int s) => Cliff<Q>.FormAdd(Cl.E3(w, -1, -1), Cl.E3(w, -1, -1, Omega), (Q)s / Root!.Value);
    public MV OmHat(MV x) { var r = new MV(); Cl.AddMul(r, Omega, x, Q.One / Root!.Value); return r; }
    /// <summary>Components of charge +1, 0, -1 for the grading (1/2) ad Omega^.</summary>
    public (MV plus, MV zero, MV minus) Charges(MV x)
    {
        var ev = new MV(); var od = new MV();
        foreach (var (k, v) in x) { if ((BitOperations.PopCount((uint)k) & 1) == 0) ev[k] = v; else od[k] = v; }
        var ox = OmHat(od); var p = new MV(); var m = new MV(); var half = Q.F(1, 2);
        Cliff<Q>.AddTo(p, od, half); Cliff<Q>.AddTo(p, ox, half); Cliff<Q>.AddTo(m, od, half); Cliff<Q>.AddTo(m, ox, -half);
        return (p, ev, m);
    }
    public bool PureCharge(MV x, int s) { var (p, z, m) = Charges(x); return z.Count == 0 && (s > 0 ? m.Count == 0 : p.Count == 0); }
    /// <summary>Pairing sum_j g^jj (-scal(s_j t_j)).</summary>
    public Q Pair(MV[] s, MV[] t)
    {
        Q r = Q.Zero;
        for (int j = 0; j < NAX; j++) { if (s[j].Count == 0 || t[j].Count == 0) continue; var x = Cl.Mul(s[j], t[j]); if (x.TryGetValue(0, out var v)) r -= v / (Q)Geo.G[j]; }
        return r;
    }
    public static MV[] Scale(MV[] x, Q f) { var r = Cliff<Q>.NewForm(); for (int a = 0; a < NAX; a++) Cliff<Q>.AddTo(r[a], x[a], f); return r; }

    public sealed class MemberData
    {
        public bool ChargePure, DbNonZero, DbChargePure, OsOfDbZero, WedgeZero, ProductsZero, Equivariant, AllSolutions = true, AllNilpotentShift = true, AllPairZero = true, AllActionZero = true;
        public int DbCount, StabDim, BlockGenerators; public string DbTypes = "", DbDegrees = "", Degrees = "", Example = "", BlockSignatures = ""; public bool StabIsBlocks;
    }
    public string LegType(int a) => Geo.FType[a] == 0 ? "h" : Geo.FType[a] == 2 ? "t" : "f";

    public MemberData Member(int s, Q[] kappas)
    {
        var d = new MemberData(); var c = C[s > 0 ? 0 : 1];
        d.Degrees = string.Join(",", c.SelectMany(x => x.Keys).Select(k => BitOperations.PopCount((uint)k)).Distinct().OrderBy(x => x));
        d.ChargePure = c.All(x => PureCharge(x, s));
        var dc = Cl.DB(c, Bf); d.DbCount = dc.Count(kv => kv.Value.Count != 0); d.DbNonZero = d.DbCount > 0;
        d.DbChargePure = dc.Values.All(x => PureCharge(x, s));
        d.DbTypes = string.Join(",", dc.Where(kv => kv.Value.Count != 0).Select(kv => LegType(kv.Key.Item1) + LegType(kv.Key.Item2)).Distinct().OrderBy(x => x));
        d.DbDegrees = string.Join(",", dc.Values.SelectMany(x => x.Keys).Select(k => BitOperations.PopCount((uint)k)).Distinct().OrderBy(x => x));
        if (dc.Count > 0) { var ex = dc.OrderBy(kv => kv.Key).First(); d.Example = $"(d_B c)[{Geo.Names[ex.Key.Item1]},{Geo.Names[ex.Key.Item2]}] = " + string.Join(" ", ex.Value.OrderBy(kv => kv.Key).Select(kv => $"({kv.Value}) e[{Convert.ToString(kv.Key, 2)}]")); }
        d.OsOfDbZero = Cliff<Q>.IsZero(Os(dc, s));
        d.WedgeZero = Cliff<Q>.IsZero(Cl.Wedge(c));
        d.ProductsZero = true; for (int a = 0; a < NAX; a++) for (int b = 0; b < NAX; b++) if (Cl.Mul(c[a], c[b]).Count != 0) d.ProductsZero = false;
        d.Equivariant = Cl.Equivariant(c);
        foreach (var kap in kappas)
        {
            var T = Scale(c, -Q.One / kap);
            var FA = Cl.Curv(Cliff<Q>.FormAdd(Bf, T, Q.One));
            var U = Cliff<Q>.FormAdd(Os(FA, s), T, kap);
            if (!Cliff<Q>.IsZero(U)) d.AllSolutions = false;
            var dT = Cl.DB(T, Bf);
            var diff = Cliff<Q>.TwoAdd(Cliff<Q>.TwoAdd(FA, FB, -Q.One), dT, -Q.One);
            if (!Cliff<Q>.IsZero(diff)) d.AllNilpotentShift = false;
            Q tt = Pair(T, T), t1 = Pair(T, c), t2 = Pair(T, Os(dT, s)), t3 = Pair(T, Os(Cl.Wedge(T), s));
            if (!tt.IsZero) d.AllPairZero = false;
            // first-order action functional S(T) = <T,O(F_B)> + (1/2)<T,O(d_B T)> + (1/3)<T,O(T^T)> + (kappa/2)<T,T>
            var action = t1 + Q.F(1, 2) * t2 + Q.F(1, 3) * t3 + kap / 2 * tt;
            if (!action.IsZero || !t1.IsZero || !t2.IsZero || !t3.IsZero) d.AllActionZero = false;
        }
        // stabiliser in so(g): generators X = E_ab - (g_a/g_b) E_ba (a < b); (X.T)_f = [sigma(X), T_f] - sum_b X^b_f T_b
        var g = Geo.G; var images = new List<MV[]>(); var pairs = new List<(int, int)>();
        for (int a = 0; a < NAX; a++)
            for (int b = a + 1; b < NAX; b++)
            {
                var X = new Q[NAX, NAX]; X[a, b] = Q.One; X[b, a] = -Q.F(g[a], g[b]);
                var sX = Cl.Sigma(X); var img = Cliff<Q>.NewForm();
                for (int f = 0; f < NAX; f++)
                {
                    if (c[f].Count != 0) { Cl.AddMul(img[f], sX, c[f], Q.One); Cl.AddMul(img[f], c[f], sX, -Q.One); }
                    for (int bb = 0; bb < NAX; bb++) if (!X[bb, f].IsZero && c[bb].Count != 0) Cliff<Q>.AddTo(img[f], c[bb], -X[bb, f]);
                }
                images.Add(img); pairs.Add((a, b));
            }
        var keys = images.SelectMany(im => Enumerable.Range(0, NAX).SelectMany(f => im[f].Keys.Select(k => (f, k)))).Distinct().OrderBy(x => x).ToList();
        var index = new Dictionary<(int, int), int>(); for (int i = 0; i < keys.Count; i++) index[keys[i]] = i;
        var ech = new Echelon(); int inBlocks = 0, zeroInBlocks = 0, zeroOutside = 0;
        for (int t = 0; t < images.Count; t++)
        {
            var v = new Q[Math.Max(keys.Count, 1)]; bool zero = true;
            for (int f = 0; f < NAX; f++) foreach (var (k, val) in images[t][f]) { v[index[(f, k)]] = val; zero = false; }
            bool same = (Geo.FType[pairs[t].Item1] == 1) == (Geo.FType[pairs[t].Item2] == 1);      // both in the 5 or both in the 9
            if (same) { inBlocks++; if (zero) zeroInBlocks++; } else if (zero) zeroOutside++;
            ech.Add(v);
        }
        d.StabDim = 91 - ech.Dim; d.BlockGenerators = inBlocks;
        d.StabIsBlocks = zeroInBlocks == inBlocks && zeroOutside == 0 && d.StabDim == inBlocks;
        int[] five = Enumerable.Range(0, NAX).Where(a => Geo.FType[a] != 1).ToArray(), nine = Enumerable.Range(0, NAX).Where(a => Geo.FType[a] == 1).ToArray();
        d.BlockSignatures = $"({five.Count(a => g[a] > 0)},{five.Count(a => g[a] < 0)}) on the {five.Length} legs (horizontal + trace), ({nine.Count(a => g[a] > 0)},{nine.Count(a => g[a] < 0)}) on the {nine.Length} traceless fibre legs";
        return d;
    }
}
