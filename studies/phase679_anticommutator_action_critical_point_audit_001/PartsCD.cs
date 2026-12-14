using System.Numerics;
using P665;
using P666;
using P671;

namespace P679;

using MV = Dictionary<int, Q>;

/// <summary>A certified zero: dyadic centre, certified radius, and what was established at it.</summary>
public sealed class Pt
{
    public string Label = ""; public int Mi; public bool Action = true; public Reduced Red = null!; public IntervalCert? Pc; public Q Kappa; public Q[] Tc = Array.Empty<Q>(), Wr = Array.Empty<Q>();
    public bool ResidualOk, HInvertible, HSymShift, StabOk, NotSolutionOfOther, GaugeOk, BlockDiag; public int Gauge1, Gauge2; public string Detail = "";
    public Q ActionCentre, ActionBound, MaxOther, OtherBound; public PencilBlock[] Blocks = Array.Empty<PencilBlock>();
    public (Q[,] pa, Q[,] k0, Q[,] ek)[] BlockData = Array.Empty<(Q[,], Q[,], Q[,])>(); public int DefectEntries, DefectEntries60, NonZero100, NonZero60; public bool DefectCertified; public string DefectNote = "";
    public bool InBox;
    public QSys Sys => Red.Full;
}

public static partial class Parts
{
    static Q[][] Series(QSys s, int order)
    {
        int n = s.N; var a = new Q[order + 1][]; a[0] = new Q[n]; a[1] = s.C.Select(c => -c).ToArray();
        for (int nn = 1; nn < order; nn++)
        {
            var nxt = Mx.Apply(s.M, a[nn]).Select(v => -v).ToArray();
            for (int i = 1; i < nn; i++) { var q = s.Qsym(a[i], a[nn - i]); for (int k = 0; k < n; k++) nxt[k] -= q[k]; }
            a[nn + 1] = nxt;
        }
        return a;
    }
    static int SectorOf(Ctx x, int i) => (x.Inv.InK(i) ? 0 : 2) + x.Inv.PPar[i];
    public static readonly (int sec, string name)[] BlockOrder = { (3, "p,P-"), (2, "p,P+"), (0, "k,P+"), (1, "k,P-") };

    // ================================================================ structure at one certified zero
    public static void Structure(Ctx x, Member[] mem, Pt pt, bool pencil)
    {
        if (pt.Pc == null) { pt.Detail = "NO point certificate"; return; }
        int n = x.N; var m = mem[pt.Mi]; var red = pt.Red; var sys = pt.Sys; var pc = pt.Pc; var sb = new List<string>();
        pt.Kappa = pc.K0; pt.Tc = red.LiftCentre(pc); pt.Wr = red.LiftRadius(pc); Q kq = pt.Kappa;
        Q maxRes = sys.Fx(pt.Tc, kq).Aggregate(Q.Zero, (a, v) => Mx.Abs(v) > a ? Mx.Abs(v) : a); pt.ResidualOk = maxRes < new Q(1, BigInteger.Pow(10, 20));
        sb.Add($"largest exact residual of the full 216-coordinate system at the dyadic centre {Sci(maxRes)}");
        // ---- linearisation: certified invertibility at the true zero
        var h = sys.Jx(pt.Tc, kq); var e = sys.JacobianPerturbation(pt.Wr);
        var mc = MinorCert.Invertible(h, Mx.InfNorm(e)); pt.HInvertible = mc.Ok;
        sb.Add($"216 x 216 linearisation invertible at the TRUE zero: {mc.Ok} (|1 - Y H|_inf = {Sci(mc.Delta)}, |Y|_inf = {Sci(mc.YNorm)}, perturbation {Sci(Mx.InfNorm(e))}, total {Sci(mc.Total)} < 1)");
        var ph = Mx.Mul(x.P, h); var pa = Mx.Mul(x.P, m.AI); bool shift = true;
        for (int i = 0; i < n && shift; i++) for (int j = 0; j < n; j++) if (ph[i, j] - ph[j, i] != -pa[i, j]) { shift = false; break; }
        pt.HSymShift = shift;
        // ---- the other system does not vanish here (certified)
        {
            var oth = pt.Action ? m.U : m.G; var fo = oth.Fx(pt.Tc, kq); var jo = oth.Jx(pt.Tc, kq); var eo = oth.JacobianPerturbation(pt.Wr); bool found = false; Q best = Q.Zero, bestB = Q.Zero;
            for (int k = 0; k < n; k++)
            {
                if (fo[k].IsZero) continue; Q bnd = Q.Zero; for (int i = 0; i < n; i++) if (!pt.Wr[i].IsZero) bnd += (Mx.Abs(jo[k, i]) + eo[k, i]) * pt.Wr[i];
                if (Mx.Abs(fo[k]) > bnd) { found = true; if (Mx.Abs(fo[k]) > best) { best = Mx.Abs(fo[k]); bestB = bnd; } }
            }
            pt.NotSolutionOfOther = found; pt.MaxOther = best; pt.OtherBound = bestB;
        }
        // ---- stabiliser in so(7,7)
        {
            var g = x.Geo.G; var inv = x.Inv; var up = new MV();
            foreach (int i in red.Piv) { var c = pt.Tc[i]; if (c.IsZero) continue; for (int t = 0; t < inv.Idx[i].Length; t++) Cliff<Q>.Acc(up, inv.Idx[i][t], c * (Q)inv.Val[i][t]); }
            var gens = new List<long[,]>(); for (int c = 0; c < NAX; c++) for (int d = c + 1; d < NAX; d++) { var a = new long[NAX, NAX]; a[c, d] = g[d]; a[d, c] = -g[c]; gens.Add(a); }
            var images = gens.Select(a => { var r = new MV(); foreach (var (ix, v) in up) InvBasis.RhoColumn(a, ix, (row, xx) => Cliff<Q>.Acc(r, row, v * (Q)xx)); return r; }).ToArray();
            var colList = images.SelectMany(d => d.Keys).Distinct().OrderBy(v => v).ToArray(); var colPos = new Dictionary<int, int>(); for (int c = 0; c < colList.Length; c++) colPos[colList[c]] = c;
            var mf = new double[91, colList.Length]; for (int r = 0; r < 91; r++) foreach (var (ix, v) in images[r]) mf[r, colPos[ix]] = Fl.D(v);
            var (pr, pcs) = Fl.CompletePivots(mf, 85);
            bool isoKills = x.Geo.K.Select(Geom.IntScaled).All(ks => { var r = new MV(); foreach (var (ix, v) in up) InvBasis.RhoColumn(ks.A, ix, (row, xx) => Cliff<Q>.Acc(r, row, v * (Q)xx)); return r.Count == 0; });
            bool rankOk = false; string info = "fewer than 85 pivots in floating point";
            if (pr.Length == 85)
            {
                var s0 = new Q[85, 85]; for (int a = 0; a < 85; a++) for (int b = 0; b < 85; b++) s0[a, b] = images[pr[a]].TryGetValue(colList[pcs[b]], out var v) ? v : Q.Zero;
                Q umax = pc.RhoS * pc.MaxWeight; Q vecSum = Q.Zero; foreach (int i in red.Piv) vecSum += (Q)inv.Val[i].Sum(Math.Abs);
                var mcs = MinorCert.Invertible(s0, umax * (Q)(3 * g.Max(Math.Abs)) * vecSum); rankOk = mcs.Ok; info = $"invertible 85 x 85 minor of X -> X.T at the true zero, total {Sci(mcs.Total)} < 1: {mcs.Ok}";
            }
            pt.StabOk = rankOk && isoKills;
            sb.Add($"stabiliser in so(7,7): the six isotropy generators annihilate T ({isoKills}) and X -> X.T has rank >= 85 at the true zero [{info}]: dimension exactly 6");
        }
        // ---- gauge-type directions (action points only)
        if (pt.Action)
        {
            var tform = x.Form(pt.Tc); var aform = Cliff<Q>.FormAdd(x.SA.Bf, tform, Q.One); var e1 = new Echelon(); var e2 = new Echelon(); bool inSpan = true; int cnt = 0;
            foreach (int k in Enumerable.Range(0, n).Where(i => x.Inv.Leg[i] == 2))
            {
                cnt++; var eps = x.SA.Forms[k][13];
                var d1 = Enumerable.Range(0, NAX).Select(a => x.Cl.Comm(aform[a], eps)).ToArray(); var d2 = Enumerable.Range(0, NAX).Select(a => x.Cl.Comm(tform[a], eps)).ToArray();
                var c1 = cnt <= 2 ? x.SA.CoordsVerified(d1) : x.SA.Coords(d1); var c2 = cnt <= 2 ? x.SA.CoordsVerified(d2) : x.SA.Coords(d2);
                if (c1 == null || c2 == null) { inSpan = false; continue; }
                e1.Add(c1); e2.Add(c2);
            }
            pt.Gauge1 = e1.Dim; pt.Gauge2 = e2.Dim; pt.GaugeOk = inSpan && cnt == 32 && e1.Dim == 31 && e2.Dim == 31;
        }
        // ---- action density: exact value at the centre and an exact bound of its change over the certified ball
        if (pt.Action)
        {
            pt.ActionCentre = m.Action(pt.Tc, kq);
            var gr = m.Gred; var f0 = gr.Fx(pt.Tc, kq); var jr = gr.Jx(pt.Tc, kq); var er = gr.JacobianPerturbation(pt.Wr); var sup = new Q[n];
            for (int k = 0; k < n; k++) { Q s = Mx.Abs(f0[k]); for (int i = 0; i < n; i++) if (!pt.Wr[i].IsZero) s += (Mx.Abs(jr[k, i]) + er[k, i]) * pt.Wr[i]; sup[k] = s; }
            Q bnd = Q.Zero; for (int i = 0; i < n; i++) { if (pt.Wr[i].IsZero) continue; Q gi = Q.Zero; foreach (var (j, p) in x.Prow[i]) gi += Mx.Abs(p) * sup[j]; bnd += gi * pt.Wr[i]; }
            pt.ActionBound = bnd;
        }
        // ---- dilation pencil
        if (pencil && shift)
        {
            var k0 = Mx.Comb(Q.One, ph, Q.F(1, 2), pa); var pabs = new Q[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) pabs[i, j] = Mx.Abs(x.P[i, j]);
            var ek = Mx.Mul(pabs, e); bool diag = Mx.IsSym(k0);
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (SectorOf(x, i) != SectorOf(x, j) && (!pa[i, j].IsZero || !k0[i, j].IsZero || !ek[i, j].IsZero)) diag = false;
            pt.BlockDiag = diag; var data = new (Q[,], Q[,], Q[,])[4];
            for (int bi = 0; bi < 4; bi++)
            {
                var ix = Enumerable.Range(0, n).Where(i => SectorOf(x, i) == BlockOrder[bi].sec).ToArray();
                data[bi] = (Mx.Sub(pa, ix, ix), Mx.Sub(k0, ix, ix), Mx.Sub(ek, ix, ix));
            }
            pt.BlockData = data;
        }
        if (!shift)
        {
            // the defect X = P H - (P H)^t: an entry where P A_I vanishes and X does not (certified over the ball) excludes symmetry at every weight
            var pabs = new Q[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) pabs[i, j] = Mx.Abs(x.P[i, j]);
            var ek = Mx.Mul(pabs, e); int cnt = 0; Q best = Q.Zero; string where = "";
            for (int i = 0; i < n; i++) for (int j = 0; j < i; j++)
                {
                    var d = ph[i, j] - ph[j, i]; if (!(d + pa[i, j]).IsZero) cnt += 2;
                    if (!pa[i, j].IsZero || d.IsZero) continue; var bnd = ek[i, j] + ek[j, i];
                    if (Mx.Abs(d) > bnd && Mx.Abs(d) > best) { best = Mx.Abs(d); where = $"entry ({i},{j}): |X| = {Sci(Mx.Abs(d))} at the centre, change over the ball at most {Sci(bnd)}, (P A_I) entry 0"; }
                }
            pt.DefectEntries = cnt; pt.DefectCertified = !best.IsZero; pt.DefectNote = where;
            // the same count at the centre rounded to 60 fractional bits (the exploration's centre precision)
            var t60 = pt.Tc.Select(q => { var num = q.N << 60; var two = num * 2 + (num.Sign >= 0 ? q.D : -q.D); return new Q(BigInteger.Divide(two, q.D * 2), BigInteger.One << 60); }).ToArray();
            var ph60 = Mx.Mul(x.P, sys.Jx(t60, kq)); int c60 = 0;
            for (int i = 0; i < n; i++) for (int j = 0; j < i; j++) if (!(ph60[i, j] - ph60[j, i] + pa[i, j]).IsZero) c60 += 2;
            pt.DefectEntries60 = c60; pt.NonZero100 = pt.Tc.Count(q => !q.IsZero); pt.NonZero60 = t60.Count(q => !q.IsZero);
        }
        pt.Detail = string.Join("; ", sb);
    }
    public static string BlockLine(PencilBlock b) => $"block ({b.Label}) size {b.Size}: rank A_I {b.RankA}, exponents {b.Exponents}, z: {b.Neg} negative / {b.Pos} positive / {b.NonReal} non-real / {b.Zero} zero, largest multiplicity {b.MaxMult}; inertia of K0 (+{b.InK.Pos},-{b.InK.Neg}), on ker A_I (+{b.InZ.Pos},-{b.InZ.Neg},0:{b.InZ.Zero}), index of the dynamical part ({b.KreinPos},{b.KreinNeg}); certified at the true point: inertias {b.CertK && b.CertZ}, sign changes {b.SepNegOk}/{b.SepNegTried} negative and {b.SepPosOk}/{b.SepPosTried} positive";
    public static Dictionary<string, object> BlockRow(PencilBlock b) => new()
    {
        ["block"] = b.Label, ["size"] = b.Size, ["rankOfTraceSymbol"] = b.RankA, ["exponents"] = b.Exponents, ["negativeZ"] = b.Neg, ["positiveZ"] = b.Pos, ["nonRealZ"] = b.NonReal, ["zeroZ"] = b.Zero, ["largestMultiplicity"] = b.MaxMult,
        ["inertiaK0"] = new[] { b.InK.Pos, b.InK.Neg, b.InK.Zero }, ["inertiaK0OnKernelOfTraceSymbol"] = new[] { b.InZ.Pos, b.InZ.Neg, b.InZ.Zero }, ["indexOfDynamicalPart"] = new[] { b.KreinPos, b.KreinNeg },
        ["inertiasCertifiedAtTruePoint"] = b.CertK && b.CertZ, ["certifiedSignChangesNegative"] = b.SepNegOk, ["certifiedSignChangesPositive"] = b.SepPosOk, ["allRootsCertifiedAtTruePoint"] = b.RootsCertifiedAtTruePoint,
    };
    public static Dictionary<string, object> PtRow(Pt p) => new()
    {
        ["point"] = p.Label, ["kappa"] = p.Kappa.ToString(), ["certifiedRadiusWeighted"] = p.Pc == null ? "none" : Sci(p.Pc.RhoS), ["coordinateNorm"] = p.Pc?.NormT ?? double.NaN,
        ["exponents"] = p.Blocks.Sum(b => b.Exponents), ["negativeZ"] = p.Blocks.Sum(b => b.Neg), ["positiveZ"] = p.Blocks.Sum(b => b.Pos), ["nonRealZ"] = p.Blocks.Sum(b => b.NonReal),
        ["indexTotal"] = new[] { p.Blocks.Sum(b => b.KreinPos), p.Blocks.Sum(b => b.KreinNeg) }, ["blocks"] = p.Blocks.Select(BlockRow).ToList(),
    };

    // ================================================================ C: critical points at r = 0
    public static void PartC(Report rep, Ctx x, Member[] mem, Zeros z, Dictionary<double, double[][]> multi, Dictionary<string, Pt> pts, int[] wG)
    {
        int n = x.N; var deg = x.Deg; var m0 = mem[0]; var red = z.G[0];
        // ---- C1 box
        {
            var bw = z.BoxW[0]; var bf = z.BoxFull[0];
            bool contained = bw.W.Length == 59 && bf.W.Length == n;
            rep.Check("C1-unique-critical-point-in-an-explicit-box-for-kappa-at-least-607-over-8", bw.SelfMap && bw.Contraction && bf.SelfMap && bf.Contraction && contained,
                $"r = 0, kappa* = 607/8 = 75.875, phase671's linked box class (rational arithmetic, componentwise): reduced system on the 59 coordinates: self-map |c| + |D| w + |N/3|(w,w) <= kappa* w: {bw.SelfMap}, contraction in a weighted max norm: {bw.Contraction} (box of positive width in every coordinate, max w = {bw.MaxW:F5}); full system on the 216: self-map {bf.SelfMap}, contraction {bf.Contraction} (max w = {bf.MaxW:F5}). For every real kappa with |kappa| >= 607/8 the action has exactly one critical point in the box: the perturbative one, T = -c/kappa + O(kappa^-2) [certified]. Float only: the majorant iteration on the 59 first converges near kappa = {Tail.MajorantThreshold(red.W.C, red.W.M, red.W.Qd):F4}");
        }
        // ---- C2 series
        {
            var aU = Series(m0.U, 6); var aG = Series(m0.G, 6); var det = new List<string>(); bool ok = true;
            for (int o = 1; o <= 6; o++)
            {
                var diff = Enumerable.Range(0, n).Where(k => aG[o][k] != aU[o][k]).ToArray();
                det.Add($"order {o}: " + (diff.Length == 0 ? "equal" : "differ at (index, degree, value) " + string.Join(" ", diff.Take(4).Select(k => $"({k},{deg[k]},{aG[o][k] - aU[o][k]})")) + (diff.Length > 4 ? $" and {diff.Length - 4} more" : "")));
                if (o <= 3 && diff.Length != 0) ok = false;
                if (o == 4) ok &= diff.Length == 1 && deg[diff[0]] == 2 && aG[4][diff[0]] - aU[4][diff[0]] == Q.F(61, 4);
            }
            // on-shell action density: exact series coefficients
            var a = aG; Q I(int order)
            {
                Q s = x.Pair(a[order], m0.C);
                for (int i = 1; i < order; i++) s += Q.F(1, 2) * x.Pair(a[i], Mx.Apply(m0.D, a[order - i]));
                for (int i = 1; i < order; i++) for (int j = 1; i + j < order; j++) s += Q.F(1, 3) * x.Pair(a[i], m0.U.Qsym(a[j], a[order - i - j]));
                for (int i = 1; i <= order; i++) s += Q.F(1, 2) * x.Pair(a[i], a[order + 1 - i]);
                return s;
            }
            Q cc = x.Pair(m0.C, m0.C); Q i1 = I(1), i2 = I(2), i3 = I(3);
            ok &= cc == Q.F(-2115, 8) && i1 == Q.F(2115, 16);
            rep.Check("C2-series-comparison-action-and-printed-equation-separate-at-order-four", ok,
                $"r = 0, exact rational series T = sum a_n kappa^-n of the perturbative zero, on all 216 coordinates, for G (action) and Upsilon (printed equation): {string.Join("; ", det)}. a_1, a_2, a_3 coincide and a_4 differs by 61/4 on one degree-two coordinate: the two theories separate at order kappa^-4. On-shell action density of the perturbative critical point, exact series: <c,c> = {cc}; I = ({i1})/kappa + ({i2})/kappa^2 + ({i3})/kappa^3 + ...; leading term -<c,c>/(2 kappa) = 2115/(16 kappa)");
            rep.Table("seriesComparison", new Dictionary<string, object> { ["orders"] = det, ["sourcePairing"] = cc.ToString(), ["onShellActionSeries"] = new[] { i1.ToString(), i2.ToString(), i3.ToString() } }, true);
        }
        // ---- C3 chain X
        var X = z.X[0]; Q xLo = Fl.Exact(XLow0), xHi = Fl.Exact(76.375);
        {
            var cov = X.Covers(xLo, xHi); var inside = new List<string>(); bool allInside = true; var bw = z.BoxW[0];
            foreach (double kd in new[] { 75.875, 76.0, 76.375 })
            {
                var pc = X.PointOn(kd);
                bool ins = pc != null && bw.W.Length == 59 && Enumerable.Range(0, 59).All(k => !(Mx.Abs(pc.Centre(k, pc.K0)) + pc.RhoS * pc.Weight(k) > bw.W[k]));
                allInside &= ins; inside.Add($"kappa = {kd}: {ins}");
            }
            bool ok = cov.ok && X.OneCurve && X.RadiiOk && allInside && X.Signs == "1";
            rep.Check("C3-perturbative-curve-certified-from-7-point-91328-to-the-box", ok,
                $"r = 0, reduced action system on the 59 coordinates. Chain X: {X.Iv.Count} exact interval certificates of this phase cover [{XLow0}, 76.375] contiguously (exact: {cov.ok}; reached {Dec(cov.reached)}); smallest half-width {(X.Iv.Count > 0 ? Sci(X.Iv.Min(c => c.H)) : "-")}; every certificate: exactly one zero in a ball around a dyadic centre line for EVERY kappa of its interval, linearisation invertible there (radii re-checked: {X.RadiiOk}). ONE curve of regular critical points: {X.Junctions} junctions, {X.Direct} direct, {X.Bridged} bridged, {X.Failed} not shown; determinant sign (float label) {X.Signs}. It IS the box zero: point certificates on the chain lie inside the box of C1 ({string.Join(", ", inside)}). The exploration's chain: 125 intervals on [7.913276, 76.375]. BELOW: UNRESOLVED. FLOAT ONLY: my floating-point continuation in kappa from {XLow0} towards 7.9 ends with the note '{z.LowProbe}' (the exploration's certified chain stuck at 7.913276239); the exploration saw a nearly singular linearisation near 7.9127 and two floating-point arclength runs that disagree. No turning value is claimed and none is ruled out; nothing is certified about the perturbative curve below {XLow0}");
        }
        // ---- C4 existence for every real kappa
        {
            var all = z.CA.Iv.Concat(z.CB.Iv).Concat(z.CC.Iv).Concat(X.Iv).ToList();
            var cov = Chain.Covers(all, new Q(-1, 1024), z.KStar[0]); var ca = z.CA.Covers(new Q(-1, 1024), Fl.Exact(0.36)); var cb = z.CB.Covers(Fl.Exact(0.30), Q.One); var cc = z.CC.Covers(Fl.Exact(0.85), Fl.Exact(8.2));
            bool radii = z.CA.RadiiOk && z.CB.RadiiOk && z.CC.RadiiOk && X.RadiiOk; bool box = z.BoxW[0].SelfMap && z.BoxW[0].Contraction;
            bool ok = cov.ok && ca.ok && cb.ok && cc.ok && radii && box;
            string CI(Chain c) => $"{c.Iv.Count} intervals, one curve: {c.OneCurve} ({c.Junctions} junctions: {c.Direct} direct, {c.Bridged} bridged, {c.Failed} not shown), determinant sign {c.Signs}";
            rep.Check("C4-a-critical-point-exists-for-every-real-kappa", ok,
                $"r = 0, MY OWN certificates only (the exploration's zeros enter as Newton starting guesses, its certificates not at all): curve A (through the exploration's zero no. 1 at kappa = 0) covers [-1/1024, 0.36] ({ca.ok}; {CI(z.CA)}); curve B (zero no. 2 at kappa = 1) covers [0.30, 1] ({cb.ok}; {CI(z.CB)}); curve C (zero no. 1 at kappa = 1) covers [0.85, 8.2] ({cc.ok}; {CI(z.CC)}); chain X covers [{XLow0}, 76.375]; the box holds from 607/8 on. The union covers [-1/1024, 607/8] without a gap (exact comparison of rational endpoints: {cov.ok}; reached {Dec(cov.reached)}) and overlaps the box. With the grade involution A3: for EVERY real kappa the action of the anticommutator-type member has a real invariant critical point in the 59-dimensional stable subspace [certified]. The exploration covered [-0.007176, oo) with 13 curves; the range [-0.007176, -1/1024) is not re-certified here and is not needed (the involution covers negative kappa). Existence needs only the union of intervals; the one-curve statements are extra");
            rep.Table("coverage", new Dictionary<string, object> { ["curveA"] = new Dictionary<string, object> { ["range"] = "[-1/1024, 0.36]", ["intervals"] = z.CA.Iv.Count, ["oneCurve"] = z.CA.OneCurve }, ["curveB"] = new Dictionary<string, object> { ["range"] = "[0.30, 1]", ["intervals"] = z.CB.Iv.Count, ["oneCurve"] = z.CB.OneCurve }, ["curveC"] = new Dictionary<string, object> { ["range"] = "[0.85, 8.2]", ["intervals"] = z.CC.Iv.Count, ["oneCurve"] = z.CC.OneCurve }, ["chainX"] = new Dictionary<string, object> { ["range"] = $"[{XLow0}, 76.375]", ["intervals"] = X.Iv.Count, ["oneCurve"] = X.OneCurve }, ["box"] = "[607/8, infinity)", ["unionCoversWithoutGap"] = cov.ok, ["certificatesOfTheExplorationUsed"] = 0 }, true);
        }
        // ---- C5 multiplicity
        {
            var kaps = new[] { 100.0, 20.0, 5.0, 1.0, 0.0 }; var expect = new[] { 69, 52, 31, 26, 22 }; var det = new List<string>(); var rows = new List<Dictionary<string, object>>(); bool ok = true;
            for (int ki = 0; ki < kaps.Length; ki++)
            {
                double kap = kaps[ki]; var zs = multi.TryGetValue(kap, out var l) ? l : Array.Empty<double[]>();
                var pcs = RunJobs(zs.Select(t => (Func<IntervalCert?>)(() => red.Point(kap, t))).ToArray());
                var good = pcs.Where(p => p != null).Select(p => p!).ToList(); int distinct = 0; bool pairwise = true;
                for (int i = 0; i < good.Count; i++) { bool d = true; for (int j = 0; j < i; j++) if (!Chain.Disjoint(good[i], good[j])) { d = false; pairwise = false; } if (d) distinct++; }
                int extra = 0; string xn = "";
                if (kap >= 8) { var px = pts.TryGetValue("X" + (int)kap, out var pp) ? pp.Pc : null; if (px != null && good.All(g => Chain.Disjoint(px, g))) { extra = 1; xn = $", and the perturbative point X({kap}) is certified different from all of them: {distinct + 1} in total"; } }
                ok &= good.Count == zs.Length && pairwise && distinct == expect[ki] && (kap < 8 || extra == 1);
                det.Add($"kappa = {kap}: {zs.Length} stored zeros, point certificates (isolated zero in the 59 coordinates) {good.Count}, pairwise certified different {distinct}{xn}");
                rows.Add(new() { ["kappa"] = kap, ["startingGuesses"] = zs.Length, ["certifiedIsolatedZeros"] = good.Count, ["pairwiseDistinct"] = distinct, ["withPerturbativePoint"] = distinct + extra });
            }
            rep.Table("multiplicity", rows, true);
            rep.Check("C5-many-certified-isolated-critical-points-at-five-values-of-kappa", ok,
                $"r = 0. The exploration's multi-start zeros (400 starts per kappa; an INPUT file, starting guesses only) re-certified here one by one (exact point certificates, 100 fractional bits) and separated pairwise by disjoint certified balls: {string.Join("; ", det)}. These are LOWER bounds for the number of critical points in the stable subspace (a search, not a classification); expected from the exploration: 69 / 52 / 31 / 26 / 22");
        }
    }
}
