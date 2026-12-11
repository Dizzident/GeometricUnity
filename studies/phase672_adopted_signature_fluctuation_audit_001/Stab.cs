using System.Numerics;
using P665;
using P666;
using P671;

namespace P672;

/// <summary>The base-momentum (little-group scalar) sector: invariants of the stabiliser of the ray p = omega theta^3 in
/// V (generators K_01, K_02, K_12; side S: eta = (+,-,-,-), axis 3 of norm -1; side T: eta = (-,-,-,+), axis 3 of
/// norm +1), basis from the linked phase667 class
/// (built in its own frame, where the trace leg and D_2 carry different scales; a rescaling of single legs maps
/// invariants to invariants, and every vector is re-verified here in the lambda = 1/2 frame).
/// Bilinear forms F_X[i,j] = sum_r T_i^r pn(r) (X T_j)_r with upper components T^r and lower components (X T)_r.</summary>
public sealed class StabSector
{
    public const int NAX = Frame.NAX, NM = Frame.NM, DIM = Frame.DIM;
    public readonly P667.StabInv St; public readonly int N; public readonly int[][] Idx; public readonly Int128[][] Low; public readonly Frame F; public readonly GeoData Geo;
    public readonly long[] PnGl = new long[NM], PnU = new long[NM];
    public StabSector(GeoData geo, Frame f)
    {
        Geo = geo; F = f;
        St = new P667.StabInv(new P667.Geo(geo.Side, geo.Eta));
        N = St.T.Count; Idx = St.T.Select(v => v.Idx).ToArray(); Low = new Int128[N][];
        for (int i = 0; i < N; i++) { var v = St.T[i]; Low[i] = v.Idx.Select((ix, t) => (Int128)v.Val[t] * geo.G[ix / NM]).ToArray(); }
        for (int J = 0; J < NM; J++) { long gl = -f.Coef(J, J); int d = Frame.Pop(J) & 3; PnGl[J] = gl; PnU[J] = d == 0 || d == 3 ? -gl : gl; }
    }
    public long[,] Form(Func<Scratch, Scratch, int[], Int128[], BigInteger> apply, long[] pn, out BigInteger den)
    {
        var m = new long[N, N]; var dens = new BigInteger[N]; var st0 = St;
        Parallel.For(0, N, Report.PO, () => (s1: new Scratch(), s2: new Scratch(), acc: new Int128[N], hit: new List<int>()), (j, _, st) =>
        {
            dens[j] = apply(st.s1, st.s2, Idx[j], Low[j]); var (ix, vl) = st.s1.Take(); var acc = st.acc; var hit = st.hit;
            checked
            {
                for (int t = 0; t < ix.Length; t++)
                {
                    int r = ix[t]; Int128 yp = vl[t] * pn[r % NM];
                    for (int q = st0.RowStart[r]; q < st0.RowStart[r + 1]; q++) { int i = st0.RowInv[q]; if (acc[i] == 0) hit.Add(i); acc[i] += st0.RowVal[q] * yp; }
                }
                foreach (int i in hit) { var v = acc[i]; acc[i] = 0; if (v != 0) m[i, j] = (long)v; }
            }
            hit.Clear();
            return st;
        }, _ => { });
        den = dens[0]; if (dens.Any(d => d != dens[0])) throw new InvalidOperationException("denominator not constant");
        return m;
    }
    /// <summary>Number of basis vectors that an operator does NOT annihilate.</summary>
    public int NotAnnihilated(Applier ap)
    {
        int bad = 0;
        Parallel.For(0, N, Report.PO, () => new Scratch(), (j, _, s) => { var (ix, _) = ap.Apply(s, Idx[j], Low[j]); if (ix.Length != 0) Interlocked.Increment(ref bad); return s; }, _ => { });
        return bad;
    }
}

public static class ModM
{
    public static ulong[][] Of(P667.Fp f, long[,] m, int[] rows, int[] cols, ulong coef = 1)
    {
        var a = new ulong[rows.Length][];
        for (int i = 0; i < rows.Length; i++) { var r = new ulong[cols.Length]; int ri = rows[i]; for (int j = 0; j < cols.Length; j++) { long v = m[ri, cols[j]]; if (v != 0) r[j] = coef == 1 ? f.Of(v) : f.Mul(f.Of(v), coef); } a[i] = r; }
        return a;
    }
    public static void AddTo(P667.Fp f, ulong[][] acc, long[,] m, int[] rows, int[] cols, ulong coef)
    {
        if (coef == 0) return;
        for (int i = 0; i < rows.Length; i++) { var r = acc[i]; int ri = rows[i]; for (int j = 0; j < cols.Length; j++) { long v = m[ri, cols[j]]; if (v != 0) r[j] = f.Red(r[j] + f.Mul(f.Of(v), coef)); } }
    }
    public static ulong[][] Clone(ulong[][] a) => a.Select(r => (ulong[])r.Clone()).ToArray();
    public static ulong[][] Mul(P667.Fp f, ulong[][] a, ulong[][] b, int bc)
    {
        int n = a.Length; var res = new ulong[n][];
        Parallel.For(0, n, Report.PO, i =>
        {
            var acc = new ulong[bc]; var ai = a[i];
            for (int k = 0; k < ai.Length; k++) { ulong x = ai[k]; if (x == 0) continue; var bk = b[k]; for (int t = 0; t < bc; t++) acc[t] = f.Red(acc[t] + x * bk[t]); }
            res[i] = acc;
        });
        return res;
    }
    public static bool IsZero(ulong[][] a) => a.All(r => r.All(x => x == 0));
    /// <summary>Inverse modulo p of a matrix (Gauss-Jordan), null if singular modulo p.</summary>
    public static ulong[][]? Inverse(P667.Fp f, ulong[][] src)
    {
        int n = src.Length; var a = new ulong[n][];
        for (int i = 0; i < n; i++) { a[i] = new ulong[2 * n]; Array.Copy(src[i], a[i], n); a[i][n + i] = 1; }
        for (int c = 0; c < n; c++)
        {
            int pi = -1; for (int i = c; i < n; i++) if (a[i][c] != 0) { pi = i; break; }
            if (pi < 0) return null;
            (a[c], a[pi]) = (a[pi], a[c]); var ac = a[c]; ulong inv = f.Inv(ac[c]);
            for (int t = 0; t < 2 * n; t++) ac[t] = f.Mul(ac[t], inv);
            for (int i = 0; i < n; i++) { if (i == c) continue; var ai = a[i]; if (ai[c] == 0) continue; ulong fct = f.Neg(ai[c]); for (int t = 0; t < 2 * n; t++) ai[t] = f.Red(ai[t] + fct * ac[t]); }
        }
        return a.Select(r => r.Skip(n).ToArray()).ToArray();
    }
    public static ulong SqrtMinusOne(P667.Fp f)
    {
        for (ulong g = 2; g < 1000; g++) { ulong x = f.Pow(g, (f.P - 1) / 4); if (f.Mul(x, x) == f.P - 1) return x; }
        throw new InvalidOperationException("no square root of -1");
    }
}

public static partial class Parts
{
    // the exploration's inertia log (positive, negative) of G and of K0 at kappa = 1, 5, 100 per sector, for comparison only
    static readonly Dictionary<string, int[][]> ExplorationInertias = new()
    {
        ["S+"] = new[] { new[] { 474, 470, 475, 469, 474, 470, 474, 470 }, new[] { 518, 518, 518, 518, 518, 518, 518, 518 }, new[] { 502, 506, 502, 506, 502, 506, 502, 506 }, new[] { 458, 458, 458, 458, 458, 458, 458, 458 } },
        ["S-"] = new[] { new[] { 474, 470, 474, 470, 473, 471, 474, 470 }, new[] { 518, 518, 522, 514, 518, 518, 518, 518 }, new[] { 502, 506, 501, 507, 501, 507, 502, 506 }, new[] { 458, 458, 460, 456, 458, 458, 458, 458 } },
        ["T+"] = new[] { new[] { 488, 456, 489, 455, 488, 456, 488, 456 }, new[] { 532, 504, 532, 504, 532, 504, 532, 504 }, new[] { 488, 520, 488, 520, 488, 520, 488, 520 }, new[] { 444, 472, 444, 472, 444, 472, 444, 472 } },
        ["T-"] = new[] { new[] { 488, 456, 470, 474, 485, 459, 488, 456 }, new[] { 532, 504, 518, 518, 532, 504, 532, 504 }, new[] { 488, 520, 503, 505, 487, 521, 488, 520 }, new[] { 444, 472, 460, 456, 446, 470, 444, 472 } },
    };

    /// <summary>mech carries the frame (side through its geometry, Clifford sign through its frame). chiral: also the
    /// chirally projected member s = +1 (Clifford sign +1 only).</summary>
    public static void BaseMomentumSector(Report rep, Mech mech, bool chiral, bool quick)
    {
        var geo = mech.Gd; var f = mech.F; var sec = new StabSector(geo, f); int n = sec.N; var st = sec.St;
        string side = geo.Side, tag = $"side{side}-sign{(f.Eps > 0 ? "plus" : "minus")}", key = side + (f.Eps > 0 ? "+" : "-");
        var fp = new P667.Fp(2147483629UL); ulong iota = ModM.SqrtMinusOne(fp);
        // ---- the basis in the lambda = 1/2 frame
        int notInv = new[] { 0, 1, 3 }.Sum(k => sec.NotAnnihilated(new Applier(mech.RhoK[k])));
        int[] secDim = st.SecIdx.Select(x => x.Length).ToArray();
        rep.Check($"S0-stabiliser-invariant-basis-{tag}", n == 3904 && st.Failures == 0 && st.UpperBound == n && notInv == 0 && secDim.SequenceEqual(new[] { 944, 1036, 1008, 916 }),
            $"side {side} (eta = ({string.Join(",", geo.Eta)}), ray along the base axis 3 of norm {geo.G[3]}, stabiliser generators K_01, K_02, K_12), Clifford sign {f.Eps}, Gram ({string.Join(",", geo.G)}): {n} invariants (modular upper bound {st.UpperBound}, failures {st.Failures}); re-verified exactly in the lambda = 1/2 frame: rho(K_01), rho(K_02), rho(K_12) annihilate every basis vector ({notInv} exceptions); sectors (Clifford part k/p, spatial class b): {string.Join(", ", secDim)}; own geometry tables consistent (torsion-free, metric, closed): {geo.Consistent}");
        Console.WriteLine($"   [{rep.Clock.Elapsed.TotalSeconds:F0}s] {tag}: basis ready");
        // ---- covectors and connection terms
        var nuQ = Enumerable.Range(0, NAX).Select(a => geo.B5[a][3, 3]).ToArray(); var trQ = Enumerable.Range(0, NAX).Select(a => geo.B5[a][0, 0] + geo.B5[a][1, 1] + geo.B5[a][2, 2] + geo.B5[a][3, 3]).ToArray();
        var iso = new List<(int axis, int k, Q coef)>();
        for (int a = 0; a < 3; a++)
        {
            int k = -1; for (int kk = 0; kk < 6; kk++) if (!geo.B5[NAX + kk][3, a].IsZero) { if (k >= 0) throw new InvalidOperationException("two generators move the ray along one axis"); k = kk; }
            if (k < 0) throw new InvalidOperationException("no generator moves the ray along this axis");
            for (int ax = 4; ax < NAX; ax++) if (!geo.B5[ax][3, a].IsZero) iso.Add((ax, k, -geo.B5[ax][3, a] / geo.B5[NAX + k][3, a]));
        }
        var rhoLam = Applier.CommonDen(mech.RhoLam.Take(4)).Select(o => new Applier(o)).ToArray();
        var rhoK = Applier.CommonDen(iso.Select(t => mech.RhoK[t.k])).Select(o => new Applier(o)).ToArray();
        SOp Lin(SOp[] sym, Q[] cov) { var r = new SOp(f); for (int a = 0; a < NAX; a++) if (!cov[a].IsZero) r = r.Plus(sym[a], Q.One, cov[a]); return r; }
        Func<Scratch, Scratch, int[], Int128[], BigInteger> One(SOp op) { var ap = new Applier(op); return (s1, s2, ix, vl) => { ap.Accumulate(s1, ix, vl); return ap.Den; }; }
        Func<Scratch, Scratch, int[], Int128[], BigInteger> Conn(SOp[] sym)
        {
            // C + C_K = sum_{m<4} sigma(theta^m) rho(Lambda(e_m)) + sum (coef) sigma(theta^ax) rho(K_k), over one denominator
            var all = Applier.CommonDen(Enumerable.Range(0, 4).Select(m => sym[m].Scaled(new Q(1, rhoLam[0].Den))).Concat(iso.Select(t => sym[t.axis].Scaled(t.coef / new Q(rhoK[0].Den, 1))))).Select(o => new Applier(o)).ToArray();
            return (s1, s2, ix, vl) =>
            {
                for (int m = 0; m < 4; m++) { var y = rhoLam[m].Apply(s2, ix, vl); all[m].Accumulate(s1, y.idx, y.val); }
                for (int t = 0; t < iso.Count; t++) { var y = rhoK[t].Apply(s2, ix, vl); all[4 + t].Accumulate(s1, y.idx, y.val); }
                return all[0].Den;
            };
        }
        Func<Scratch, Scratch, int[], Int128[], BigInteger> ConnPart(SOp[] sym, bool isotropy)
        {
            if (!isotropy) { var ap = Applier.CommonDen(Enumerable.Range(0, 4).Select(m => sym[m])).Select(o => new Applier(o)).ToArray(); return (s1, s2, ix, vl) => { for (int m = 0; m < 4; m++) { var y = rhoLam[m].Apply(s2, ix, vl); ap[m].Accumulate(s1, y.idx, y.val); } return ap[0].Den * rhoLam[0].Den; }; }
            var ak = Applier.CommonDen(iso.Select(t => sym[t.axis].Scaled(t.coef))).Select(o => new Applier(o)).ToArray();
            return (s1, s2, ix, vl) => { for (int t = 0; t < iso.Count; t++) { var y = rhoK[t].Apply(s2, ix, vl); ak[t].Accumulate(s1, y.idx, y.val); } return ak[0].Den * rhoK[0].Den; };
        }
        var id = One(mech.Id);
        int[] par = st.Par, bcls = st.BClass, t3 = st.T3, sector = st.Sector;
        int[][] bbIdx = { Enumerable.Range(0, n).Where(i => bcls[i] == 0).ToArray(), Enumerable.Range(0, n).Where(i => bcls[i] == 1).ToArray() };

        // =====================================================================================================
        // chirally projected member, s = +1 (pairing: sum_j g^jj (-scal(s_j t_j)))
        // =====================================================================================================
        if (chiral)
        {
            if (f.Eps != 1) throw new InvalidOperationException("chiral member: Clifford sign +1 only");
            var sym = mech.Sym[0];
            var G = sec.Form(id, sec.PnGl, out var dG);
            var FA = sec.Form(One(Lin(sym, nuQ)), sec.PnGl, out var dA); var FI = sec.Form(One(Lin(sym, trQ)), sec.PnGl, out var dI); var FB = sec.Form(One(sym[3]), sec.PnGl, out var dB);
            var FC = sec.Form(Conn(sym), sec.PnGl, out var dC); var FT = sec.Form(One(mech.AT[0]), sec.PnGl, out var dT);
            var FPp = sec.Form(One(mech.Pi(1)), sec.PnGl, out _); var FPm = sec.Form(One(mech.Pi(-1)), sec.PnGl, out _);
            Console.WriteLine($"   [{rep.Clock.Elapsed.TotalSeconds:F0}s] chiral forms built");
            long cross = 0; bool anti = true, symG = true;
            foreach (var m in new[] { G, FA, FI, FB, FC, FT, FPp, FPm }) for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (m[i, j] != 0 && bcls[i] != bcls[j]) cross++;
            for (int i = 0; i < n; i++) for (int j = 0; j <= i; j++) { if (G[i, j] != G[j, i] || FT[i, j] != FT[j, i]) symG = false; if (FA[i, j] != -FA[j, i] || FI[i, j] != -FI[j, i] || FB[i, j] != -FB[j, i]) anti = false; }
            // charges
            int all = Enumerable.Range(0, n).Count(i => par[i] == 0);
            int[] odd = Enumerable.Range(0, n).Where(i => par[i] == 1).ToArray(), ev = Enumerable.Range(0, n).Where(i => par[i] == 0).ToArray();
            int dPl = 0, dMi = 0, gRank = 0;
            int[] leg13odd = odd.Where(i => sec.Idx[i].All(ix => ix / NM == 13)).ToArray(); int[] leg13 = Enumerable.Range(0, n).Where(i => sec.Idx[i].All(ix => ix / NM == 13)).ToArray();
            int dClMinus = 0, dClPlus = 0;
            {
                var jobs = new Func<int>[] { () => fp.Rank(ModM.Of(fp, FPp, odd, odd), odd.Length), () => fp.Rank(ModM.Of(fp, FPm, odd, odd), odd.Length), () => bbIdx.Sum(ix => fp.Rank(ModM.Of(fp, G, ix, ix), ix.Length)),
                    () => fp.Rank(ModM.Of(fp, FPm, leg13odd, leg13odd), leg13odd.Length), () => fp.Rank(ModM.Of(fp, FPp, leg13odd, leg13odd), leg13odd.Length) };
                var r = new int[jobs.Length]; Parallel.For(0, jobs.Length, Report.PO, t => r[t] = jobs[t]());
                dPl = r[0]; dMi = r[1]; gRank = r[2]; dClMinus = r[3]; dClPlus = r[4];
            }
            bool chargeOk = dPl + dMi == odd.Length && all == 1952 && dPl == 976 && dMi == 976 && gRank == n;
            rep.Check($"S1-chiral-member-charges-on-the-sector-{tag}", chargeOk && cross == 0 && anti && symG && dClMinus + dClPlus == leg13odd.Length,
                $"forms of sigma_s(nu), sigma_s(tr), sigma_s(theta^3) antisymmetric: {anti}; pairing and the form of A symmetric: {symG}; entries coupling the two spatial classes: {cross}; the pairing is non-degenerate on V^stab (rank modulo p {gRank} of {n}). Charge 0 = even Clifford degree: {all}; ranks modulo p of the forms of Pi_+ and Pi_- on the odd part: {dPl} + {dMi} = {odd.Length}; lower bounds adding up to the whole: V^stab = {dPl} + {all} + {dMi} by charge (+1, 0, -1) EXACTLY. Stabiliser invariants of the algebra itself (basis vectors on the trace leg): {leg13.Length}, odd {leg13odd.Length} = {dClPlus} + {dClMinus} by charge (same argument)");
            // G^-1 blockwise
            var endo = new Dictionary<string, ulong[][][]>();            // name -> [bb] -> matrix on the bb index list
            var ginv = new ulong[2][][];
            for (int b = 0; b < 2; b++) { var gi = ModM.Inverse(fp, ModM.Of(fp, G, bbIdx[b], bbIdx[b])); ginv[b] = gi ?? throw new InvalidOperationException("pairing singular modulo p"); }
            ulong[][][] Endo(long[,] form, BigInteger den) { ulong c = fp.Mul(fp.Of(dG), fp.Inv(fp.Of(den))); return Enumerable.Range(0, 2).Select(b => ModM.Mul(fp, ginv[b], ModM.Of(fp, form, bbIdx[b], bbIdx[b], c), bbIdx[b].Length)).ToArray(); }
            var eA = Endo(FA, dA); var eI = Endo(FI, dI); var eB = Endo(FB, dB); var eC = Endo(FC, dC); var eT = Endo(FT, dT);
            Console.WriteLine($"   [{rep.Clock.Elapsed.TotalSeconds:F0}s] chiral endomorphisms modulo p");
            int RankBB(ulong[][][] m) { var r = new int[2]; Parallel.For(0, 2, Report.PO, b => r[b] = fp.Rank(ModM.Clone(m[b]), m[b].Length)); return r.Sum(); }
            int rA = RankBB(eA), rI = RankBB(eI), rB = RankBB(eB), rC = RankBB(eC), rT = RankBB(eT);
            var a2 = Enumerable.Range(0, 2).Select(b => ModM.Mul(fp, eA[b], eA[b], eA[b].Length)).ToArray(); int rA2 = RankBB(a2);
            bool a3 = Enumerable.Range(0, 2).All(b => ModM.IsZero(ModM.Mul(fp, a2[b], eA[b], eA[b].Length)));
            int bound = 2 * (dMi - dClMinus);
            BigInteger nuDen = BigInteger.One; foreach (var x in nuQ) nuDen = nuDen * x.D / BigInteger.GreatestCommonDivisor(nuDen, x.D);
            var nuInt = nuQ.Select(x => (long)(x * new Q(nuDen, 1)).N).ToArray(); bool gaugeNu = (mech.Symbol(nuInt, 1) * mech.GaugeInjection(nuInt)).IsZero && nuInt.Any(x => x != 0);
            bool nuInvariant = Enumerable.Range(0, NAX).All(a => nuInt[a] == 0 || a == 3 || a == 12 || a == 13);
            rep.Check($"S2-chiral-member-leading-matrix-{tag}", rA == 1760 && rA == bound && rA2 == 880 && a3 && rT == 976 && gaugeNu && nuInvariant,
                $"leading matrix A_nu = sigma_s(nu) on V^stab: rank modulo p {rA} (lower bound). Upper bound: on V_- the kernel contains nu (x) X for X a charge -1 stabiliser invariant of the algebra (table identity sigma_s(nu)(nu (x) X) = 0 in this frame: {gaugeNu}; nu = {string.Join(" + ", Enumerable.Range(0, NAX).Where(a => nuInt[a] != 0).Select(a => $"({nuQ[a]}) theta^{geo.Names[a]}"))} lies on stabiliser-invariant legs: {nuInvariant}), at least {dClMinus} dimensions, so rank(V_- -> V_0) <= {dMi} - {dClMinus}; the block V_0 -> V_+ is minus its transpose (antisymmetric form); V_+ is annihilated: rank <= {bound}. Hence rank A_nu = {rA} EXACTLY (the exploration: 1760 modulo two primes). rank A_nu^2 = {rA2} modulo p (= the rank on V_-, exact), A_nu^3 = 0 modulo p: {a3}. Other ranks modulo p: sigma_s(tr) {rI}, sigma_s(theta^3) {rB}, C + C_K {rC}, A {rT} (= dim V_-, exact)");
            var pts = new[] { (s: Q.F(3, 7), sg: Q.F(2, 5), om: Q.F(5, 3), kap: (Q)1), (s: Q.F(-11, 4), sg: Q.F(1, 3), om: Q.F(7, 2), kap: (Q)100), (s: (Q)0, sg: (Q)0, om: (Q)0, kap: (Q)5) };
            var lines = new List<string>(); bool genOk = true, cubeOk = true;
            for (int pi = 0; pi < (quick ? 1 : pts.Length); pi++)
            {
                var (s, sg, om, kap) = pts[pi];
                ulong cs = fp.Of(s), csg = fp.Of(sg), com = fp.Mul(fp.Of(om), iota), ck = fp.Of(Q.One / kap);
                var Nm = new ulong[2][][];
                for (int b = 0; b < 2; b++)
                {
                    int m = bbIdx[b].Length; var x = new ulong[m][];
                    for (int i = 0; i < m; i++) { var r = new ulong[m]; for (int j = 0; j < m; j++) r[j] = fp.Red(fp.Red(cs * eA[b][i][j] + csg * eI[b][i][j]) + fp.Red(fp.Red(com * eB[b][i][j] + eC[b][i][j]) + ck * eT[b][i][j])); x[i] = r; }
                    Nm[b] = x;
                }
                int r1 = RankBB(Nm); var n2 = Enumerable.Range(0, 2).Select(b => ModM.Mul(fp, Nm[b], Nm[b], Nm[b].Length)).ToArray(); int r2 = RankBB(n2);
                bool cube = Enumerable.Range(0, 2).All(b => ModM.IsZero(ModM.Mul(fp, n2[b], Nm[b], Nm[b].Length))); if (!cube) cubeOk = false;
                bool generic = pi < 2; if (generic && (r1 != 1952 || r2 != 976)) genOk = false;
                lines.Add($"(s, sig, omega, kappa) = ({s}, {sg}, {om}, {kap}): rank N = {r1}, rank N^2 = {r2}, N^3 = 0: {cube}, Jordan (3,2,1) = ({r2}, {r1 - 2 * r2}, {n - 2 * r1 + r2})");
                Console.WriteLine($"   [{rep.Clock.Elapsed.TotalSeconds:F0}s] chiral point {pi}: rank N {r1}, N^2 {r2}, N^3 = 0 {cube}");
            }
            rep.Check($"S3-chiral-member-sector-is-nilpotent-{tag}", genOk && cubeOk,
                $"N = s A_nu + sig A_I + i omega B + C + C_K + A/kappa on V^stab, modulo p = {fp.P} with i -> a square root of -1 (64-bit products of residues below 2^31 with Barrett reduction; no overflow possible): " + string.Join("; ", lines) + $". Rank N <= 976 + 976 and rank N^2 <= 976 by the charge structure, so the generic values 1952 and 976 are EXACT. N^3 = 0 is an identity (A3, A4, A6 restricted to the invariant subspace): det(kappa + N) = kappa^{n} for all (s, sig, omega): no exponent although the leading matrix has rank {rA}, no finite singular point, and (kappa + N) t = 0 is the chain kappa t_- = 0, kappa t_0 + N t_- = 0, kappa t_+ + N t_0 + N t_- = 0: t_- = 0, then t_0 = 0, then t_+ = 0");
            rep.Table($"baseMomentumSectorChiral-{tag}", new Dictionary<string, object> { ["charges"] = new[] { dPl, all, dMi }, ["algebraInvariantsOddByCharge"] = new[] { dClPlus, dClMinus }, ["rankLeading"] = rA, ["rankLeadingSquared"] = rA2, ["rankTraceSymbol"] = rI, ["rankBaseSymbol"] = rB, ["rankConnection"] = rC, ["rankAlgebraic"] = rT, ["points"] = lines }, true);
        }
        GC.Collect();

        // =====================================================================================================
        // commutator member at zero displacement = anticommutator symbol with the scalar term kappa (E1);
        // u-type pairing (degrees 0, 3 mod 4 with the opposite sign) as in phase667
        // =====================================================================================================
        {
            var sym = mech.SymA;
            var G = sec.Form(id, sec.PnU, out var dG);
            var BA = sec.Form(One(Lin(sym, nuQ)), sec.PnU, out var dA); var BI = sec.Form(One(Lin(sym, trQ)), sec.PnU, out var dI); var BB = sec.Form(One(sym[3]), sec.PnU, out var dB);
            var BC = sec.Form(ConnPart(sym, false), sec.PnU, out var dC); var BK = sec.Form(ConnPart(sym, true), sec.PnU, out var dK);
            Console.WriteLine($"   [{rep.Clock.Elapsed.TotalSeconds:F0}s] commutator-member forms built");
            if (!dG.IsOne) throw new InvalidOperationException("Gram denominator");
            long cross = 0, parBad = 0, t3Bad = 0; bool symOk = true;
            var named = new (string nm, long[,] m, bool flipsParity, bool flipsT3)[] { ("G", G, false, false), ("A_nu", BA, true, false), ("A_I", BI, true, false), ("B", BB, true, true), ("C", BC, true, false), ("C_K", BK, true, false) };
            foreach (var (nm, m, fpar, ft3) in named)
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
                    {
                        if (m[i, j] == 0) continue;
                        if (sector[i] != sector[j]) cross++;
                        if ((par[i] != par[j]) != fpar) parBad++;
                        if ((t3[i] != t3[j]) != ft3) t3Bad++;
                    }
            for (int i = 0; i < n; i++) for (int j = 0; j <= i; j++) if (G[i, j] != G[j, i] || BA[i, j] != -BA[j, i] || BI[i, j] != -BI[j, i] || BB[i, j] != -BB[j, i]) symOk = false;
            // unitary shifts: (C + C_K) - (C + C_K)^t = al_nu A_nu + al_I A_I
            Q X(int i, int j) => new Q(BC[i, j] - BC[j, i], dC) + new Q(BK[i, j] - BK[j, i], dK);
            (Q, Q)? sol = null; var cand = new List<(int, int)>();
            for (int i = 0; i < n && cand.Count < 400; i++) for (int j = 0; j < i; j++) if (BA[i, j] != 0 || BI[i, j] != 0) { cand.Add((i, j)); if (cand.Count >= 400) break; }
            for (int u = 0; u < cand.Count && sol == null; u++)
                for (int v = u + 1; v < cand.Count && sol == null; v++)
                {
                    var (i1, j1) = cand[u]; var (i2, j2) = cand[v];
                    Q a11 = new Q(BA[i1, j1], dA), a12 = new Q(BI[i1, j1], dI), a21 = new Q(BA[i2, j2], dA), a22 = new Q(BI[i2, j2], dI); var det = a11 * a22 - a12 * a21; if (det.IsZero) continue;
                    Q r1 = X(i1, j1), r2 = X(i2, j2); sol = ((r1 * a22 - a12 * r2) / det, (a11 * r2 - a21 * r1) / det);
                }
            if (sol == null) throw new InvalidOperationException("unitary shifts not solvable");
            var (alNu, alI) = sol.Value;
            // integer identity: L [ (C - C^t)/dC + (K - K^t)/dK - alNu A/dA - alI AI/dI ] = 0, and C_s = C + C_K - (alNu/2) A_nu - (alI/2) A_I over 2L
            BigInteger L = dC; foreach (var d in new[] { dK, dA * alNu.D, dI * alI.D }) L = L * d / BigInteger.GreatestCommonDivisor(L, d);
            Int128 fC = (Int128)(L / dC), fK = (Int128)(L / dK), fA = (Int128)(alNu.N * (L / (dA * alNu.D))), fI = (Int128)(alI.N * (L / (dI * alI.D)));
            bool shiftOk = true; var Cs = new long[n, n];
            checked
            {
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
                    {
                        if (fC * (BC[i, j] - BC[j, i]) + fK * (BK[i, j] - BK[j, i]) - fA * BA[i, j] - fI * BI[i, j] != 0) shiftOk = false;
                        Cs[i, j] = (long)(2 * fC * BC[i, j] + 2 * fK * BK[i, j] - fA * BA[i, j] - fI * BI[i, j]);
                    }
            }
            BigInteger dCs = 2 * L; bool csSym = true; for (int i = 0; i < n; i++) for (int j = 0; j < i; j++) if (Cs[i, j] != Cs[j, i]) csSym = false;
            rep.Check($"S4-commutator-member-reduced-operator-{tag}", cross == 0 && parBad == 0 && t3Bad == 0 && symOk && shiftOk && csSym && alNu == (Q)4 && alI == (Q)(-2),
                $"forms of the reduced ray-gauge operator s A_nu + sig A_I + i omega B + C + C_K + kappa on V^stab with the anticommutator symbol (the commutator member is conjugate to it, E1): G symmetric, A_nu, A_I, B antisymmetric: {symOk}; entries coupling different sectors: {cross}; violations of the Clifford-parity rule (G even, the others odd): {parBad}; of the index-3 parity rule (only B flips it): {t3Bad}; (C + C_K) - (C + C_K)^t = al_nu A_nu + al_I A_I on all entries with al_nu = {alNu}, al_I = {alI}: {shiftOk}; C_s = C + C_K - (al_nu/2) A_nu - (al_I/2) A_I symmetric: {csSym}; shifted variables s~ = s + {alNu / 2}, sig~ = sig + ({alI / 2})");
            // ---- sector structure
            var secRows = new List<Dictionary<string, object>>(); int nTot = 0; bool structOk = true, regOk = true, indefOk = true, certOk = true, agree = true; var lines = new List<string>(); var certLines = new List<string>();
            var kappas = new[] { (Q)1, (Q)5, (Q)100 };
            for (int s = 0; s < 4; s++)
            {
                var gl = st.SecIdx[s]; int[] E = gl.Where(i => par[i] == 0).ToArray(), O = gl.Where(i => par[i] == 1).ToArray(); int ne = E.Length, no = O.Length;
                long[,] SubM(long[,] m, int[] r, int[] c) { var x = new long[r.Length, c.Length]; for (int i = 0; i < r.Length; i++) for (int j = 0; j < c.Length; j++) x[i, j] = m[r[i], c[j]]; return x; }
                var aeo = SubM(BA, E, O); var aoe = SubM(BA, O, E);
                List<BigInteger[]>? zo = null, ze = null; int rk1 = 0, rk2 = 0; string st1 = "", st2 = "";
                Parallel.Invoke(Report.PO, () => zo = P667.ExactKernel.Kernel(aeo, out rk1, out st1), () => ze = P667.ExactKernel.Kernel(aoe, out rk2, out st2));
                if (zo == null || ze == null) { structOk = false; lines.Add($"sector {s}: exact kernel failed ({st1}; {st2})"); continue; }
                bool exactN = no - zo.Count == rk1 && ne - ze.Count == rk2 && rk1 == rk2; int nLead = rk1 + rk2;
                // compressions to ker A_nu
                bool Compress(long[,] m, out long nonZero)
                {
                    long bad = 0; var meo = SubM(m, E, O);
                    var nzr = new List<int>[ne]; for (int i = 0; i < ne; i++) { nzr[i] = new(); for (int j = 0; j < no; j++) if (meo[i, j] != 0) nzr[i].Add(j); }
                    Parallel.For(0, zo.Count, Report.PO, v =>
                    {
                        var w = new BigInteger[ne]; var z = zo[v];
                        for (int i = 0; i < ne; i++) { BigInteger sm = BigInteger.Zero; foreach (int j in nzr[i]) if (!z[j].IsZero) sm += meo[i, j] * z[j]; w[i] = sm; }
                        foreach (var y in ze) { BigInteger sm = BigInteger.Zero; for (int i = 0; i < ne; i++) if (!w[i].IsZero && !y[i].IsZero) sm += w[i] * y[i]; if (!sm.IsZero) Interlocked.Increment(ref bad); }
                    });
                    nonZero = bad; return bad == 0;
                }
                bool bz = Compress(BB, out long nb), cz = Compress(Cs, out long nc), iz = Compress(BI, out long ni);
                // G on the kernels
                int GzzRank(List<BigInteger[]> z, int[] ix)
                {
                    int m = ix.Length, k = z.Count; if (k == 0) return 0; var gz = new ulong[k][]; var zr = z.Select(v => v.Select(x => fp.Of(x)).ToArray()).ToArray();
                    var gm = ModM.Of(fp, G, ix, ix); var gzv = ModM.Mul(fp, zr, gm, m);            // k x m
                    Parallel.For(0, k, Report.PO, a => { var r = new ulong[k]; for (int b = 0; b < k; b++) { ulong sm = 0; var x = gzv[a]; var y = zr[b]; for (int t = 0; t < m; t++) sm = fp.Red(sm + x[t] * y[t]); r[b] = sm; } gz[a] = r; });
                    return fp.Rank(gz, k);
                }
                int ge = GzzRank(ze, E), go = GzzRank(zo, O); bool gNon = ge == ze.Count && go == zo.Count;
                bool idx1 = bz && cz && iz && gNon; if (!exactN || !idx1) structOk = false; nTot += nLead;
                // regularity at rational points, modulo p with i -> a square root of -1
                var regs = new List<int>();
                foreach (var (sv, sgv, om, kap) in new[] { (Q.F(3, 7), Q.F(2, 5), Q.F(5, 3), (Q)1), (Q.F(-11, 4), Q.F(1, 3), Q.F(7, 2), (Q)100) })
                {
                    var pm = ModM.Of(fp, BA, gl, gl, fp.Mul(fp.Of(sv), fp.Inv(fp.Of(dA))));
                    ModM.AddTo(fp, pm, BI, gl, gl, fp.Mul(fp.Of(sgv), fp.Inv(fp.Of(dI)))); ModM.AddTo(fp, pm, BB, gl, gl, fp.Mul(fp.Mul(fp.Of(om), iota), fp.Inv(fp.Of(dB))));
                    ModM.AddTo(fp, pm, Cs, gl, gl, fp.Inv(fp.Of(dCs))); ModM.AddTo(fp, pm, G, gl, gl, fp.Of(kap));
                    int r = fp.Rank(pm, gl.Length); regs.Add(r); if (r != gl.Length) regOk = false;
                }
                lines.Add($"sector {P667.Build.SecNames[s]} (dim {gl.Length}, even {ne}, odd {no}): rank A_nu = {rk1} + {rk2} = {nLead}, exact (verified integer kernels of dimensions {ze.Count} + {zo.Count}): {exactN}; compressions to ker A_nu: B {(bz ? "0" : nb + " non-zero")}, C_s {(cz ? "0" : nc + " non-zero")}, A_I {(iz ? "0" : ni + " non-zero")}; kappa G on the kernels non-singular (ranks {ge}, {go} modulo p): {gNon}; pencil of full rank modulo p at two rational points: {string.Join(",", regs)}");
                // indefiniteness of G and K0 = C_s + kappa G: exact inertia certificates
                var mats = new List<(string name, BigInteger[,] m)>();
                { var gm = new BigInteger[gl.Length, gl.Length]; for (int i = 0; i < gl.Length; i++) for (int j = 0; j < gl.Length; j++) gm[i, j] = G[gl[i], gl[j]]; mats.Add(("G", gm)); }
                foreach (var kap in kappas) { var km = new BigInteger[gl.Length, gl.Length]; var fk = kap.N * dCs; for (int i = 0; i < gl.Length; i++) for (int j = 0; j < gl.Length; j++) km[i, j] = Cs[gl[i], gl[j]] + fk * G[gl[i], gl[j]]; mats.Add(($"K0(kappa={kap})", km)); }
                var certs = new P667.Cert.Result[mats.Count];
                Parallel.For(0, mats.Count, Report.PO, t => { try { certs[t] = P667.Cert.Inertia(mats[t].m); } catch (InvalidOperationException) { certs[t] = new P667.Cert.Result(0, 0, false, 0, "bound exceeded"); } });
                // a certificate-free witness of indefiniteness: two diagonal entries of opposite sign, or a 2x2 minor
                for (int t = 0; t < mats.Count; t++)
                {
                    var m = mats[t].m; bool pos = false, neg = false; for (int i = 0; i < gl.Length; i++) { if (m[i, i].Sign > 0) pos = true; if (m[i, i].Sign < 0) neg = true; }
                    if (!(pos && neg)) indefOk = false;
                    if (!certs[t].Ok) certOk = false; else if (certs[t].Pos == 0 || certs[t].Neg == 0) indefOk = false;
                }
                if (certs.All(c => c.Ok)) { var mine = certs.SelectMany(c => new[] { c.Pos, c.Neg }).ToArray(); if (!mine.SequenceEqual(ExplorationInertias[key][s])) agree = false; } else agree = false;
                certLines.Add($"{P667.Build.SecNames[s]}: " + string.Join(" ", mats.Select((m, t) => $"{m.name} {certs[t]}")));
                secRows.Add(new() { ["sector"] = P667.Build.SecNames[s], ["dimension"] = gl.Length, ["even"] = ne, ["odd"] = no, ["exponents"] = nLead, ["kernelEven"] = ze.Count, ["kernelOdd"] = zo.Count, ["compressionBZero"] = bz, ["compressionCsZero"] = cz, ["compressionTraceSymbolZero"] = iz, ["inertias"] = mats.Select((m, t) => new Dictionary<string, object> { ["matrix"] = m.name, ["positive"] = certs[t].Pos, ["negative"] = certs[t].Neg, ["certified"] = certs[t].Ok }).ToList() });
                Console.WriteLine($"   [{rep.Clock.Elapsed.TotalSeconds:F0}s] {lines[^1]}"); Console.WriteLine($"        {certLines[^1]}");
            }
            rep.Table($"baseMomentumSectorCommutatorMember-{tag}", secRows);
            rep.Table($"baseMomentumSectorCommutatorMemberExponents-{tag}", secRows.Select(r => new Dictionary<string, object> { ["sector"] = r["sector"], ["dimension"] = r["dimension"], ["exponents"] = r["exponents"] }).ToList(), true);
            rep.Check($"S5-commutator-member-exponents-and-index-{tag}", structOk && regOk && nTot == 2136 && secRows.Select(r => (int)r["exponents"]).SequenceEqual(new[] { 498, 580, 566, 492 }),
                string.Join(" | ", lines) + $". N = {string.Join(" + ", secRows.Select(r => r["exponents"]))} = {nTot} of {n}. The compression of s~ A_nu + sig~ A_I + i omega B + C_s + kappa G to ker A_nu is kappa G_zz for all (sig~, omega) (the compression of A_I, not tested by the exploration, vanishes too): index one for every kappa != 0, the coefficient of s~^N is a non-zero constant times kappa^(dim ker), independent of omega: no finite singular point");
            rep.Check($"S6-commutator-member-forms-indefinite-{tag}", indefOk && certOk,
                $"exact inertia certificates (integer congruence + diagonal dominance, phase667 routine) of the u-type pairing G and of K0 = C_s + kappa G at kappa = 1, 5, 100, per sector: " + string.Join(" | ", certLines) + $"; every certificate valid: {certOk}; every one of the 16 matrices also has diagonal entries of both signs; all indefinite: {indefOk}. All 32 numbers equal to the exploration's log for this side and sign: {agree}");
        }
    }
}
