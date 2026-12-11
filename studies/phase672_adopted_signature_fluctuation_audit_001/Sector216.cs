using System.Numerics;
using P665;
using P666;
using P671;

namespace P672;

using MV = Dictionary<int, Q>;

/// <summary>The isotropy-invariant one-forms (216) with the basis of phase671, and exact matrices of operators on them.
/// Coordinates are read off at the pivots of the basis and every image is verified to lie in the span.</summary>
public sealed class Inv216
{
    public const int NAX = Frame.NAX, NM = Frame.NM;
    public readonly InvBasis Inv; public readonly int N; public readonly int[][] Idx; public readonly Int128[][] Low; public readonly Geom Geo;
    public Inv216(Geom geo)
    {
        Geo = geo; Inv = new InvBasis(geo);
        Parallel.For(0, Inv.Blocks, Report.PO, gi => Inv.SolveBlock(gi));
        Inv.Finish(); N = Inv.N; Idx = Inv.Idx; Low = new Int128[N][];
        for (int i = 0; i < N; i++) Low[i] = Idx[i].Select((ix, t) => (Int128)Inv.Val[i][t] * geo.G[ix / NM]).ToArray();
    }
    public MV[] Form(int i) { var f = Cliff<Q>.NewForm(); for (int t = 0; t < Idx[i].Length; t++) f[Idx[i][t] / NM][Idx[i][t] % NM] = new Q((BigInteger)Low[i][t], 1); return f; }
    Q PivDen(int k) => (Q)(Geo.G[Inv.PivIdx[k] / NM] * Inv.PivVal[k]);
    /// <summary>Coordinates of a lower-component vector (numerators over den); null if it is not in the span.</summary>
    public Q[]? Coords(int[] idx, Int128[] val, BigInteger den)
    {
        var d = new Dictionary<int, BigInteger>(idx.Length); for (int t = 0; t < idx.Length; t++) d[idx[t]] = (BigInteger)val[t];
        var c = new Q[N];
        for (int k = 0; k < N; k++) c[k] = d.TryGetValue(Inv.PivIdx[k], out var v) ? new Q(v, den) / PivDen(k) : Q.Zero;
        // residual: den * (Y - sum_k c_k b_k) must vanish; done over a common denominator
        BigInteger cd = BigInteger.One; foreach (var q in c) cd = cd * q.D / BigInteger.GreatestCommonDivisor(cd, q.D);
        foreach (var key in d.Keys.ToArray()) d[key] *= cd;
        for (int k = 0; k < N; k++)
        {
            if (c[k].IsZero) continue; var fct = c[k].N * (cd / c[k].D) * den;
            for (int t = 0; t < Idx[k].Length; t++) { int ix = Idx[k][t]; d[ix] = (d.TryGetValue(ix, out var o) ? o : BigInteger.Zero) - fct * (BigInteger)Low[k][t]; }
        }
        foreach (var v in d.Values) if (!v.IsZero) return null;
        return c;
    }
    public Q[]? Coords(MV[] y)
    {
        BigInteger den = BigInteger.One; foreach (var m in y) foreach (var v in m.Values) den = den * v.D / BigInteger.GreatestCommonDivisor(den, v.D);
        var li = new List<int>(); var lv = new List<Int128>();
        for (int a = 0; a < NAX; a++) foreach (var (k, v) in y[a]) { li.Add(a * NM + k); lv.Add((Int128)(v.N * (den / v.D))); }
        return Coords(li.ToArray(), lv.ToArray(), den);
    }
    /// <summary>Matrix M[k,i] = coordinate k of X(b_i). apply accumulates the numerators of X(vector) into the first
    /// scratch (the second is free for intermediate results) and returns the denominator.</summary>
    public Q[,] Matrix(Func<Scratch, Scratch, int[], Int128[], BigInteger> apply, out bool inSpan)
    {
        var m = new Q[N, N]; int bad = 0;
        Parallel.For(0, N, Report.PO, () => (new Scratch(), new Scratch()), (i, _, st) =>
        {
            var den = apply(st.Item1, st.Item2, Idx[i], Low[i]); var (ix, vl) = st.Item1.Take();
            var c = Coords(ix, vl, den);
            if (c == null) Interlocked.Increment(ref bad); else for (int k = 0; k < N; k++) m[k, i] = c[k];
            return st;
        }, _ => { });
        inSpan = bad == 0; return m;
    }
    /// <summary>Lower-component image of basis vector i as a multivector-valued one-form (for comparison with the reference).</summary>
    public MV[] Image(Func<Scratch, Scratch, int[], Int128[], BigInteger> apply, int i)
    {
        var s1 = new Scratch(); var s2 = new Scratch(); var den = apply(s1, s2, Idx[i], Low[i]); var (ix, vl) = s1.Take();
        var f = Cliff<Q>.NewForm(); for (int t = 0; t < ix.Length; t++) f[ix[t] / NM][ix[t] % NM] = new Q((BigInteger)vl[t], den);
        return f;
    }
    /// <summary>Gram of the pairing sum_j g^jj (-scal(s_j t_j)) on the basis.</summary>
    public Q[,] Gram(Frame f)
    {
        var g = new Q[N, N]; var maps = new Dictionary<int, Int128>[N];
        for (int i = 0; i < N; i++) { maps[i] = new(); for (int t = 0; t < Idx[i].Length; t++) maps[i][Idx[i][t]] = Low[i][t]; }
        for (int i = 0; i < N; i++)
            for (int j = i; j < N; j++)
            {
                if (Inv.Deg[i] != Inv.Deg[j]) continue;
                Q s = Q.Zero;
                for (int t = 0; t < Idx[i].Length; t++)
                    if (maps[j].TryGetValue(Idx[i][t], out var w)) { int ix = Idx[i][t]; s += new Q(-(BigInteger)Low[i][t] * (BigInteger)w * f.Coef(ix % NM, ix % NM), f.G[ix / NM]); }
                g[i, j] = s; g[j, i] = s;
            }
        return g;
    }
}

public static class QM
{
    public static Q[,] Mul(Q[,] a, Q[,] b)
    {
        int n = a.GetLength(0), m = b.GetLength(1), k = b.GetLength(0); var c = new Q[n, m];
        var nz = new List<int>[k]; for (int t = 0; t < k; t++) { nz[t] = new(); for (int j = 0; j < m; j++) if (!b[t, j].IsZero) nz[t].Add(j); }
        Parallel.For(0, n, Report.PO, i => { for (int t = 0; t < k; t++) { var x = a[i, t]; if (x.IsZero) continue; foreach (int j in nz[t]) c[i, j] += x * b[t, j]; } });
        return c;
    }
    public static Q[,] Comb(params (Q c, Q[,] m)[] terms)
    {
        int n = terms[0].m.GetLength(0), k = terms[0].m.GetLength(1); var r = new Q[n, k];
        foreach (var (c, m) in terms) { if (c.IsZero) continue; for (int i = 0; i < n; i++) for (int j = 0; j < k; j++) if (!m[i, j].IsZero) r[i, j] += c * m[i, j]; }
        return r;
    }
    public static bool IsZero(Q[,] a) { foreach (var x in a) if (!x.IsZero) return false; return true; }
    public static BigInteger[,] ToInt(Q[,] a, out BigInteger den)
    {
        den = BigInteger.One; foreach (var x in a) den = den * x.D / BigInteger.GreatestCommonDivisor(den, x.D);
        int n = a.GetLength(0), m = a.GetLength(1); var r = new BigInteger[n, m];
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) r[i, j] = a[i, j].N * (den / a[i, j].D);
        return r;
    }
    public static int Rank(Q[,] a) => XLA.RankBig(ToInt(a, out _));
    public static Q[,] Sub(Q[,] a, int[] rows, int[] cols) { var r = new Q[rows.Length, cols.Length]; for (int i = 0; i < rows.Length; i++) for (int j = 0; j < cols.Length; j++) r[i, j] = a[rows[i], cols[j]]; return r; }
    /// <summary>Exact determinant of an integer matrix (fraction-free elimination).</summary>
    public static BigInteger Det(BigInteger[,] src)
    {
        int n = src.GetLength(0); if (n == 0) return BigInteger.One;
        var a = new BigInteger[n][]; for (int i = 0; i < n; i++) { a[i] = new BigInteger[n]; for (int j = 0; j < n; j++) a[i][j] = src[i, j]; }
        int sign = 1; BigInteger prev = BigInteger.One;
        for (int k = 0; k < n - 1; k++)
        {
            if (a[k][k].IsZero) { int sw = -1; for (int i = k + 1; i < n; i++) if (!a[i][k].IsZero) { sw = i; break; } if (sw < 0) return BigInteger.Zero; (a[k], a[sw]) = (a[sw], a[k]); sign = -sign; }
            var pk = a[k][k]; var ak = a[k];
            for (int i = k + 1; i < n; i++) { var ai = a[i]; var f = ai[k]; for (int j = k + 1; j < n; j++) ai[j] = (pk * ai[j] - f * ak[j]) / prev; ai[k] = BigInteger.Zero; }
            prev = pk;
        }
        return sign * a[n - 1][n - 1];
    }
}

public static partial class Parts
{
    /// <summary>The isotropy-invariant sector (216): the chiral member and the commutator member (dilation modes
    /// t = |det A|^sig x invariant one-form, pencil sig A_I + D + algebraic part + kappa).</summary>
    public static void InvariantSector(Report rep, Mech mech, Background bg, bool quick)
    {
        var geo = bg.Geo; var f = mech.F; var inv = new Inv216(geo); int n = inv.N; var cl = bg.Cl;
        var rho = Applier.CommonDen(mech.RhoLam).Select(o => new Applier(o)).ToArray();
        var tr = TrCovector(geo, out var trScale);
        Func<Scratch, Scratch, int[], Int128[], BigInteger> DOp(SOp[] sym)
        {
            var ap = sym.Select(o => new Applier(o)).ToArray();
            return (s1, s2, ix, vl) => { for (int a = 0; a < NAX; a++) { var y = rho[a].Apply(s2, ix, vl); ap[a].Accumulate(s1, y.idx, y.val); } return rho[0].Den * ap[0].Den; };
        }
        Func<Scratch, Scratch, int[], Int128[], BigInteger> One(SOp op) { var ap = new Applier(op); return (s1, s2, ix, vl) => { ap.Accumulate(s1, ix, vl); return ap.Den; }; }
        var dPlus = DOp(mech.Sym[0]); var dC = DOp(mech.SymC); var aiPlus = One(mech.Symbol(tr, 1));
        var symCtr = new SOp(f); for (int a = 0; a < NAX; a++) if (tr[a] != 0) symCtr = symCtr.Plus(mech.SymC[a], Q.One, (Q)tr[a]);
        var aiC = One(symCtr); var atPlus = One(mech.AT[0]);
        // ---- cross-validation of the operator tables against the dictionary reference implementation (phase671 code)
        bool refOk = true; int refCount = 0; var trq = tr.Select(x => (Q)x).ToArray();
        foreach (int i in new[] { 0, 5, 41, 97, 150, n - 1 }.Where(x => x < n).Distinct())
        {
            var fm = inv.Form(i); var dB = cl.DB(fm, bg.Bf);
            var wT = Cliff<Q>.TwoAdd(cl.Wedge(Background.Scale(bg.C[0], -Q.One), fm), cl.Wedge(fm, Background.Scale(bg.C[0], -Q.One)), Q.One);
            var wI = new Dictionary<(int, int), MV>();
            for (int a = 0; a < NAX; a++) for (int b = a + 1; b < NAX; b++) { var x = new MV(); if (!trq[a].IsZero) Cliff<Q>.AddTo(x, fm[b], trq[a]); if (!trq[b].IsZero) Cliff<Q>.AddTo(x, fm[a], -trq[b]); if (x.Count != 0) wI[(a, b)] = x; }
            refOk &= Cliff<Q>.Same(inv.Image(dPlus, i), bg.Os(dB, 1)) && Cliff<Q>.Same(inv.Image(dC, i), cl.E3(dB, 1, -1)) && Cliff<Q>.Same(inv.Image(atPlus, i), bg.Os(wT, 1))
                && Cliff<Q>.Same(inv.Image(aiPlus, i), bg.Os(wI, 1)) && Cliff<Q>.Same(inv.Image(aiC, i), cl.E3(wI, 1, -1));
            refCount++;
        }
        rep.Check("I0-operator-tables-agree-with-reference-implementation", refOk && n == 216 && inv.Inv.Failures == 0,
            $"isotropy invariants: {n} (basis construction of phase671, {inv.Inv.Failures} failures); on {refCount} basis invariants the table operators sum_a sigma(theta^a) rho(Lambda(e_a)) [chiral and commutator], O_s(T ^ . + . ^ T) and sigma(tr) [chiral and commutator] reproduce O(d_B t), O(T ^ t + t ^ T), O(tr ^ t) of the dictionary reference implementation (Wang formulas of phase671) exactly, component by component: {refOk}");
        // ---- chiral member
        var D = inv.Matrix(dPlus, out bool sp1); var A1 = inv.Matrix(atPlus, out bool sp2); var AI = inv.Matrix(aiPlus, out bool sp3);
        var cc = inv.Coords(bg.C[0]); bool cIn = cc != null; cc ??= new Q[n];
        bool dc0 = true, ac0 = true; for (int k = 0; k < n; k++) { Q s1 = Q.Zero, s2 = Q.Zero; for (int i = 0; i < n; i++) { if (!cc[i].IsZero) { s1 += D[k, i] * cc[i]; s2 += A1[k, i] * cc[i]; } } if (!s1.IsZero) dc0 = false; if (!s2.IsZero) ac0 = false; }
        var pPlus = inv.Matrix(One(mech.Pi(1)), out bool sp4); var pMinus = inv.Matrix(One(mech.Pi(-1)), out bool sp5);
        int dPl = QM.Rank(pPlus), dMi = QM.Rank(pMinus), dEven = Enumerable.Range(0, n).Count(i => inv.Inv.Deg[i] % 2 == 0);
        int rD = QM.Rank(D), rA = QM.Rank(A1), rI = QM.Rank(AI);
        var pts = new[] { (ik: (Q)1, sg: (Q)0), (ik: Q.F(-3, 5), sg: Q.F(7, 3)), (ik: (Q)5, sg: (Q)(-2)) }; bool cube = true; var rk = new List<string>(); int rGen = 0, rGen2 = 0;
        foreach (var (ik, sg) in pts)
        {
            var N1 = QM.Comb((Q.One, D), (ik, A1), (sg, AI)); var N2 = QM.Mul(N1, N1); var N3 = QM.Mul(N2, N1);
            if (!QM.IsZero(N3)) cube = false;
            int r1 = QM.Rank(N1), r2 = QM.Rank(N2); rk.Add($"(1/kappa, sig) = ({ik}, {sg}): rank N = {r1}, rank N^2 = {r2}"); rGen = Math.Max(rGen, r1); rGen2 = Math.Max(rGen2, r2);
        }
        rep.Check("I1-chiral-member-invariant-sector", sp1 && sp2 && sp3 && sp4 && sp5 && cIn && dc0 && ac0 && cube && dPl + dMi + dEven == n && rGen == dMi + dPl && rGen2 == Math.Min(dMi, dPl),
            $"s = +1 on the 216 invariants (all images verified in the span: {sp1 && sp2 && sp3}); charges (+1, 0, -1): {dPl} + {dEven} + {dMi}; O_s(d_B T_s) = 0 and A T_s = 0 in coordinates: {dc0 && ac0}; N = D + A/kappa + sig A_I: N^3 = 0 exactly at {pts.Length} rational points: {cube} (it is an identity by A3, A4, A6); exact ranks: D {rD}, kappa A {rA}, A_I {rI}; {string.Join("; ", rk)}; so det(kappa + N) = kappa^216: no exponent in sig");
        rep.Table("invariantSectorChiral", new Dictionary<string, object> { ["charges"] = new[] { dPl, dEven, dMi }, ["rankD"] = rD, ["rankAlgebraic"] = rA, ["rankTraceSymbol"] = rI, ["rankGenericN"] = rGen, ["rankGenericNSquared"] = rGen2 }, true);
        // ---- commutator member at zero displacement
        var DC = inv.Matrix(dC, out bool sp6); var AIC = inv.Matrix(aiC, out bool sp7);
        var G = inv.Gram(f); var Gt = new Q[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) Gt[i, j] = inv.Inv.Deg[j] % 2 == 0 ? G[i, j] : -G[i, j];
        var GA = QM.Mul(Gt, AIC); var GD = QM.Mul(Gt, DC);
        bool anti = true; for (int i = 0; i < n; i++) for (int j = 0; j <= i; j++) if (GA[i, j] != -GA[j, i]) anti = false;
        Q? al = null; for (int i = 0; i < n && al == null; i++) for (int j = 0; j < n; j++) if (!GA[i, j].IsZero) { al = (GD[i, j] - GD[j, i]) / GA[i, j]; break; }
        bool alOk = al != null; al ??= Q.Zero;
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (GD[i, j] - GD[j, i] != al.Value * GA[i, j]) alOk = false;
        var Ks = new Q[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) Ks[i, j] = GD[i, j] - al.Value / 2 * GA[i, j];
        bool ksSym = true; for (int i = 0; i < n; i++) for (int j = 0; j < i; j++) if (Ks[i, j] != Ks[j, i]) ksSym = false;
        rep.Check("I2-commutator-member-unitary-shift", sp6 && sp7 && anti && alOk && ksSym && al.Value == -Q.One,
            $"twisted form Gt = (pairing) x (-1)^degree on the 216 invariants; D = E3C d_B, A_I = E3C(tr ^ .) (images in the span: {sp6 && sp7}); Gt A_I antisymmetric: {anti}; Gt D - (Gt D)^t = al Gt A_I exactly on all entries with al = {al}: {alOk}; symmetric part K_s = Gt D - (al/2) Gt A_I symmetric: {ksSym}; shifted exponent sig~ = sig + ({al.Value / 2})");
        var rows = new List<Dictionary<string, object>>(); bool sturmOk = true; var expect = new Dictionary<string, (int neg, int pos, int non)> { ["100"] = (60, 0, 0), ["5"] = (52, 6, 2), ["1"] = (47, 11, 2) };
        var summary = new List<string>(); bool allEven = true;
        foreach (var kap in new[] { (Q)100, (Q)5, (Q)1 })
        {
            var K0 = QM.Comb((Q.One, Ks), (kap, Gt));
            // blocks of the pattern of Gt A_I and K0
            var par = Enumerable.Range(0, n).ToArray(); int Find(int a) { while (par[a] != a) { par[a] = par[par[a]]; a = par[a]; } return a; }
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (!GA[i, j].IsZero || !K0[i, j].IsZero) par[Find(i)] = Find(j);
            var comps = Enumerable.Range(0, n).GroupBy(Find).Select(g => g.ToArray()).OrderBy(c => c.Length).ThenBy(c => c[0]).ToArray();
            var res = new (int deg, int neg, int pos, int zero, int non, int mult, int kp, int km)[comps.Length];
            Parallel.For(0, comps.Length, Report.PO, ci =>
            {
                var c = comps[ci]; int m = c.Length; var a = QM.Sub(GA, c, c); var k = QM.Sub(K0, c, c);
                BigInteger den = BigInteger.One; foreach (var x in a) den = den * x.D / BigInteger.GreatestCommonDivisor(den, x.D); foreach (var x in k) den = den * x.D / BigInteger.GreatestCommonDivisor(den, x.D);
                var ai = new BigInteger[m, m]; var ki = new BigInteger[m, m];
                for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) { ai[i, j] = a[i, j].N * (den / a[i, j].D); ki[i, j] = k[i, j].N * (den / k[i, j].D); }
                int rka = XLA.RankBig(ai); var xs = new List<Q>(); var ys = new List<Q>();
                for (int node = 0; node <= rka + 1; node++)
                {
                    var mm = new BigInteger[m, m]; for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) mm[i, j] = ai[i, j] * node + ki[i, j];
                    xs.Add((Q)node); ys.Add(new Q(QM.Det(mm), 1));
                }
                var pol = UPoly.Interpolate(xs, ys);                      // (positive factor) x det(sig~ Gt A_I + K0) as a polynomial in sig~
                bool even = true; for (int d = 1; d < pol.C.Length; d += 2) if (!pol.C[d].IsZero) even = false;
                if (!even) { res[ci] = (-1, 0, 0, 0, 0, 0, 0, 0); return; }
                var q = new UPoly(Enumerable.Range(0, (pol.C.Length + 1) / 2).Select(d => pol.C[2 * d]));     // q(z), z = sig~^2
                int dq = Math.Max(q.Deg, 0); var rc = dq > 0 ? q.RootCounts() : (Neg: 0, Pos: 0, Zero: 0, NonReal: 0, MaxMult: 1);
                var inK = XLA.Inertia(ki); var ker = XLA.Nullspace(ai); (int Pos, int Neg, int Zero) inZ = (0, 0, 0);
                if (ker.Count > 0)
                {
                    var gz = new BigInteger[ker.Count, ker.Count];
                    for (int u = 0; u < ker.Count; u++) for (int v = u; v < ker.Count; v++) { BigInteger s = BigInteger.Zero; for (int i = 0; i < m; i++) { if (ker[u][i].IsZero) continue; for (int j = 0; j < m; j++) if (!ker[v][j].IsZero && !ki[i, j].IsZero) s += ker[u][i] * ki[i, j] * ker[v][j]; } gz[u, v] = s; gz[v, u] = s; }
                    inZ = XLA.Inertia(gz);
                }
                res[ci] = (dq, rc.Neg, rc.Pos, rc.Zero, rc.NonReal, rc.MaxMult, inK.Pos - inZ.Pos, inK.Neg - inZ.Neg);
            });
            if (res.Any(r => r.deg < 0)) allEven = false;
            int exps = 2 * res.Sum(r => Math.Max(r.deg, 0)), neg = res.Sum(r => r.neg), pos = res.Sum(r => r.pos), zero = res.Sum(r => r.zero), non = res.Sum(r => r.non), kp = res.Sum(r => r.kp), km = res.Sum(r => r.km); int maxMult = res.Max(r => r.mult);
            var e = expect[kap.ToString()]; bool ok = exps == 120 && neg == e.neg && pos == e.pos && non == e.non && zero == 0; if (!ok) sturmOk = false;
            int dynBlocks = res.Count(r => r.deg > 0), dynMixed = res.Count(r => r.deg > 0 && r.kp > 0 && r.km > 0);
            summary.Add($"kappa = {kap}: {comps.Length} blocks of sizes ({string.Join(",", comps.Select(c => c.Length))}); exponents {exps}; roots z of q counted with multiplicity: {neg} negative (oscillatory exponents), {pos} positive (real exponents), {non} non-real, {zero} zero, largest multiplicity {maxMult}; index of K0 on the dynamical part (positive, negative) = ({kp},{km}); blocks with exponents: {dynBlocks}, of which with both signs: {dynMixed}");
            rows.Add(new() { ["kappa"] = kap.ToString(), ["blockSizes"] = comps.Select(c => c.Length).ToArray(), ["exponents"] = exps, ["negativeRoots"] = neg, ["positiveRoots"] = pos, ["nonRealRoots"] = non, ["largestMultiplicity"] = maxMult, ["dynamicalIndexPositive"] = kp, ["dynamicalIndexNegative"] = km,
                ["perBlock"] = res.Select((r, i) => new Dictionary<string, object> { ["size"] = comps[i].Length, ["degrees"] = comps[i].Select(x => inv.Inv.Deg[x]).Distinct().OrderBy(x => x).ToArray(), ["degreeInZ"] = r.deg, ["negative"] = r.neg, ["positive"] = r.pos, ["nonReal"] = r.non, ["indexPositive"] = r.kp, ["indexNegative"] = r.km }).ToList() });
        }
        rep.Table("dilationSectorCommutatorMember", rows);
        rep.Table("dilationSectorCommutatorMemberTotals", rows.Select(r => r.Where(kv => kv.Key != "perBlock").ToDictionary(kv => kv.Key, kv => kv.Value)).ToList(), true);
        rep.Check("I3-commutator-member-dilation-exponents", sturmOk && allEven,
            $"det(sig~ Gt A_I + K_s + kappa Gt) by exact determinants at integer nodes and interpolation, block by block; even in sig~ on every block: {allEven}; q(z), z = sig~^2; exact Sturm counts. " + string.Join(" | ", summary) + $". Counts (negative, positive, non-real) equal to the exploration's (60, 0, 0), (52, 6, 2), (47, 11, 2) at kappa = 100, 5, 1 with 120 exponents each: {sturmOk}");
    }
}
