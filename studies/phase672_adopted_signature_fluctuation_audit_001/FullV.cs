using System.Numerics;
using P665;
using P666;
using P671;

namespace P672;

public static partial class Parts
{
    public static long[] Cov(params (int axis, long v)[] c) { var p = new long[NAX]; foreach (var (a, v) in c) p[a] = v; return p; }
    public static Q NormInv(long[] g, long[] p) { Q u = Q.Zero; for (int a = 0; a < NAX; a++) if (p[a] != 0) u += Q.F(p[a] * p[a], g[a]); return u; }
    public static string CovName(Geom geo, long[] p) => string.Join(" + ", Enumerable.Range(0, NAX).Where(a => p[a] != 0).Select(a => (p[a] == 1 ? "" : p[a] + " ") + "theta^" + geo.Names[a]));

    /// <summary>The covector nu = d log(omega) of the ray gauge on the scaled frame (integer multiple): nu(e_a) = (e_a)^3_3.</summary>
    public static long[] NuCovector(Geom geo, out Q scale)
    {
        var q = Enumerable.Range(0, NAX).Select(a => geo.B5[a][3, 3]).ToArray(); BigInteger d = BigInteger.One; foreach (var x in q) d = d * x.D / BigInteger.GreatestCommonDivisor(d, x.D);
        scale = new Q(1, d); return q.Select(x => (long)(x * new Q(d, 1)).N).ToArray();
    }
    public static long[] TrCovector(Geom geo, out Q scale)
    {
        var q = Enumerable.Range(0, NAX).Select(a => geo.B5[a][0, 0] + geo.B5[a][1, 1] + geo.B5[a][2, 2] + geo.B5[a][3, 3]).ToArray(); BigInteger d = BigInteger.One; foreach (var x in q) d = d * x.D / BigInteger.GreatestCommonDivisor(d, x.D);
        scale = new Q(1, d); return q.Select(x => (long)(x * new Q(d, 1)).N).ToArray();
    }

    /// <summary>Part C on the full fluctuation space V (229376): the chirally projected member, s = +1 (all tables of
    /// part A hold for both signs; the rank of the algebraic term is computed for both).</summary>
    public static void FullV(Report rep, Mech mech, Geom geo, bool quick)
    {
        var f = mech.F; var fp = new P667.Fp(2147483629UL); const int s = 1;
        // ---- algebraic part
        var rankA = new long[2];
        foreach (int ss in new[] { 1, -1 }) { var a = Csr.Realize(mech.AT[Mech.Si(ss)].Primitive()); rankA[Mech.Si(ss)] = new Blocks(a).RankMod(a, fp); }
        rep.Check("C1-algebraic-part", rankA[0] == 57344 && rankA[1] == 57344,
            $"A = Pi_s A Pi_-s (table identity, A6) has rank at most dim V_-s = 57344; rank modulo {fp.P} (a lower bound): {rankA[0]} (s = +1), {rankA[1]} (s = -1): A is an isomorphism V_-s -> V_s, rank exactly 57344. With A^2 = 0 the algebraic part kappa + A has 57344 Jordan blocks of size 2 and {DIM - 2 * 57344} of size 1 and is invertible for kappa != 0.");
        var A1 = mech.AT[0].Primitive();
        var nu = NuCovector(geo, out _);
        var dirs = new List<(string name, long[] p)>
        {
            ("horizontal e0", Cov((0, 1))), ("horizontal e1", Cov((1, 1))), ("trace axis I", Cov((13, 1))), ("traceless fibre S01", Cov((4, 1))), ("traceless fibre S12", Cov((7, 1))),
            ("mixed e0 + 2 S12", Cov((0, 1), (7, 2))), ("mixed 2 e1 + S12", Cov((1, 2), (7, 1))), ("ray-gauge covector nu", nu),
            ("null e0 + e1 (inside the 5)", Cov((0, 1), (1, 1))), ("null S01 + S12 (inside the 9)", Cov((4, 1), (7, 1))), ("null e0 + S01 + S02 (mixed)", Cov((0, 1), (4, 1), (5, 1))), ("null e1 + S12 + S13 (mixed)", Cov((1, 1), (7, 1), (8, 1))),
        };
        if (quick) dirs = new() { dirs[0], dirs[8] };
        var rows = new List<Dictionary<string, object>>(); bool nonNullOk = true, nullOk = true, cubeOk = true, gaugeOk = true; int fallbacks = 0; bool crossOk = true; string cross = "";
        var jordanNonNull = new HashSet<string>(); var jordanNull = new List<string>();
        foreach (var (name, p) in dirs)
        {
            var u = NormInv(f.G, p); var sg = mech.Symbol(p, s);
            var sg2 = sg * sg;
            if (!(sg2 * sg).IsZero) cubeOk = false;
            if (!(sg * mech.GaugeInjection(p)).IsZero) gaugeOk = false;
            var row = new Dictionary<string, object> { ["covector"] = name, ["components"] = CovName(geo, p), ["normSquared"] = u.ToString() };
            var mN = Csr.Realize(sg.Primitive().Plus(A1)); var bN = new Blocks(mN); var (rN, fbN) = bN.RankExact(mN); fallbacks += fbN;
            long rS, r2, rMinus;
            if (!u.IsZero)
            {
                var mM = Csr.Realize((sg * mech.Pi(-s)).Primitive()); rMinus = new Blocks(mM).RankMod(mM, fp);
                var m2 = Csr.Realize(sg2.Primitive()); r2 = new Blocks(m2).RankMod(m2, fp);
                rS = 2 * rMinus;
                if (name == dirs[0].name)
                {
                    var mS = Csr.Realize(sg.Primitive()); var (rSx, fb1) = new Blocks(mS).RankExact(mS); fallbacks += fb1;
                    var m0 = Csr.Realize((sg * mech.Pi(0)).Primitive()); long r0 = new Blocks(m0).RankMod(m0, fp);
                    var (r2x, fb2) = new Blocks(m2).RankExact(m2); fallbacks += fb2;
                    crossOk = rSx == rS && r0 == rMinus && r2x == r2;
                    cross = $"cross-check at {name}: rank sigma by verified kernels on blocks {rSx}, rank of sigma on V_0 modulo the prime {r0}, rank sigma^2 by verified kernels {r2x}";
                }
                row["rankOnChargeMinus"] = rMinus; row["rankMethod"] = "modular lower bound + gauge kernel upper bound; adjoint symmetry";
                if (rMinus != 53248 || r2 != 53248 || rN != 106496) nonNullOk = false;
            }
            else
            {
                var mS = Csr.Realize(sg.Primitive()); var bS = new Blocks(mS); (rS, int fb1) = bS.RankExact(mS); fallbacks += fb1;
                var m2 = Csr.Realize(sg2.Primitive()); (r2, int fb2) = new Blocks(m2).RankExact(m2); fallbacks += fb2;
                row["rankMethod"] = "verified kernels on blocks";
                if (rS != 86016 || r2 != 16384) nullOk = false;
            }
            long j3 = r2, j2 = rN - 2 * r2, j1 = DIM - 2 * rN + r2;
            row["rankSymbol"] = rS; row["rankSymbolSquared"] = r2; row["rankSymbolPlusAlgebraic"] = rN; row["kernelBeyondGauge"] = DIM - rS - NM;
            row["jordanSizes321"] = new[] { j3, j2, j1 }; row["blocksOfSymbolPlusAlgebraic"] = bN.Shapes();
            rows.Add(row);
            if (!u.IsZero) jordanNonNull.Add($"({j3}, {j2}, {j1})"); else jordanNull.Add($"{name}: ({j3}, {j2}, {j1})");
            Console.WriteLine($"   [{rep.Clock.Elapsed.TotalSeconds:F0}s] {name} (u = {u}): rank sigma {rS}, sigma^2 {r2}, sigma + A {rN}; Jordan (3,2,1) = ({j3}, {j2}, {j1}); blocks {bN.Shapes()}");
        }
        rep.Table("fullSpaceChiralSymbol", rows);
        rep.Table("fullSpaceChiralSymbolRanks", rows.Select(r => r.Where(kv => kv.Key != "blocksOfSymbolPlusAlgebraic" && kv.Key != "rankMethod").ToDictionary(kv => kv.Key, kv => kv.Value)).ToList(), true);
        int nn = rows.Count(r => (string)r["normSquared"] != "0");
        rep.Check("C2-symbol-at-non-null-covectors", nonNullOk && crossOk && gaugeOk && jordanNonNull.SetEquals(new[] { "(53248, 0, 69632)" }),
            $"{nn} non-null covectors (both signs of the norm; horizontal, trace, traceless fibre, mixed, and the ray-gauge covector): sigma(p)(p (x) X) = 0 as a table: {gaugeOk}, so the kernel on V_- contains the 4096 gauge directions and rank(sigma: V_- -> V_0) <= 53248; modulo {fp.P} the rank is 53248 for every covector: EXACT; rank(sigma: V_0 -> V_+) is the same by adjointness (A6): rank sigma = 106496 = 53248 + 53248; rank sigma^2 = 53248 (lower bound mod p, upper bound rank on V_-); kernel beyond the 16384 gauge directions: 106496; rank(sigma + A) = 106496 by verified kernels on blocks; Jordan type of the frozen nilpotent (sizes 3, 2, 1): {string.Join(" ", jordanNonNull)} for every covector: {nonNullOk}. {cross}: {crossOk}");
        rep.Check("C3-symbol-at-null-covectors", nullOk,
            $"null covectors, exact ranks by verified kernels on blocks: rank sigma = 86016 and rank sigma^2 = 16384 for each: {nullOk}; Jordan types (sizes 3, 2, 1): {string.Join("; ", jordanNull)} (the type depends on the direction only here)");
        rep.Check("C4-frozen-pencil-has-no-shell", cubeOk,
            $"sigma(p)^3 = 0 as a table for all {dirs.Count} covectors: {cubeOk}; with A sigma = sigma A = A^2 = 0 (A6): (i sigma + A)^2 = -sigma^2, (i sigma + A)^3 = 0, so det(kappa + i sigma(p) + A) = kappa^229376 identically in p: no shell in any direction. Big-integer fallbacks used in the exact block ranks: {fallbacks}");
    }
}
