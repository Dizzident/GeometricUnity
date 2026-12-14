using System.Numerics;
using P665;
using P666;
using P671;

namespace P679;

using MV = Dictionary<int, Q>;

public static partial class Parts
{
    public const int NAX = 14, NM = 1 << 14;
    public static string J<T>(IEnumerable<T> xs) => string.Join(",", xs);
    public static string Sci(Q q) => Fl.D(q).ToString("E3", System.Globalization.CultureInfo.InvariantCulture);
    public static string Dec(Q q, int digits = 6) { var sc = BigInteger.Pow(10, digits); var v = BigInteger.Divide(q.N * sc, q.D); var s = BigInteger.Abs(v).ToString().PadLeft(digits + 1, '0'); return (v.Sign < 0 ? "-" : "") + s[..^digits] + "." + s[^digits..]; }
    public static T[] RunJobs<T>(IReadOnlyList<Func<T>> jobs) { var r = new T[jobs.Count]; Parallel.For(0, jobs.Count, Report.PO, i => r[i] = jobs[i]()); return r; }
    public static string RName(Q r) => r.ToString();

    static Q[] RandomCoords(Random rnd, int n, int terms, int range, int maxDen)
    {
        var c = new Q[n];
        for (int t = 0; t < terms; t++) { int v = rnd.Next(-range, range + 1); if (v == 0) v = 1; c[rnd.Next(n)] += Q.F(v, rnd.Next(1, maxDen + 1)); }
        return c;
    }
    static Q[] RandomDense(Random rnd, int n, int range, int maxDen) => Enumerable.Range(0, n).Select(_ => Q.F(rnd.Next(-range, range + 1), rnd.Next(1, maxDen + 1))).ToArray();

    /// <summary>mid(T)_j = - sum_{a != b; a,b != j} g^a g^b T_a G_j G_a G_b T_b (phase669's formula), reference algebra.</summary>
    static MV[] Mid(Ctx x, MV[] T)
    {
        var cl = x.Cl; var g = x.Geo.G; var res = Cliff<Q>.NewForm();
        for (int j = 0; j < NAX; j++)
            for (int a = 0; a < NAX; a++)
            {
                if (a == j || T[a].Count == 0) continue;
                for (int b = 0; b < NAX; b++)
                {
                    if (b == j || b == a || T[b].Count == 0) continue;
                    var (m, sg) = Cliff<Q>.Gam3(j, a, b);
                    var left = cl.Mul(T[a], cl.Mono(m, (Q)sg));
                    cl.AddMul(res[j], left, T[b], Q.F(-1, g[a] * g[b]));
                }
            }
        return res;
    }
    /// <summary>(rho(A) t)_c = [sigma(A), t_c] - sum_b A^b_c t_b for A in so(7,7) (matrix A[c,d] = A^c_d).</summary>
    static MV[] RhoAct(Ctx x, Q[,] A, MV[] t)
    {
        var cl = x.Cl; var sg = cl.Sigma(A); var r = Cliff<Q>.NewForm();
        for (int c = 0; c < NAX; c++)
        {
            if (t[c].Count != 0) { cl.AddMul(r[c], sg, t[c], Q.One); cl.AddMul(r[c], t[c], sg, -Q.One); }
            for (int b = 0; b < NAX; b++) if (!A[b, c].IsZero && t[b].Count != 0) Cliff<Q>.AddTo(r[c], t[b], -A[b, c]);
        }
        return r;
    }
    /// <summary>sigma(p) t = O_r(p ^ t), (p ^ t)_ab = p_a t_b - p_b t_a.</summary>
    static MV[] SymbolAct(Ctx x, Q[] p, MV[] t, Q r)
    {
        var w = new Dictionary<(int, int), MV>();
        for (int a = 0; a < NAX; a++) for (int b = a + 1; b < NAX; b++)
            {
                var y = new MV(); if (!p[a].IsZero && t[b].Count != 0) Cliff<Q>.AddTo(y, t[b], p[a]); if (!p[b].IsZero && t[a].Count != 0) Cliff<Q>.AddTo(y, t[a], -p[b]);
                if (y.Count != 0) w[(a, b)] = y;
            }
        return x.ORef(w, r);
    }
    static MV[] RandomField(Random rnd, int legs, int monos)
    {
        var f = Cliff<Q>.NewForm();
        for (int l = 0; l < legs; l++) { int a = rnd.Next(NAX); for (int m = 0; m < monos; m++) Cliff<Q>.Acc(f[a], rnd.Next(NM), (Q)(rnd.Next(1, 4) * (rnd.Next(2) == 0 ? 1 : -1))); }
        return f;
    }

    public sealed class StableResult { public int[] Support = Array.Empty<int>(); public int Dim; public bool Closed; }
    /// <summary>Smallest linear subspace containing c and stable under D and the bilinear part: support closure (a
    /// coordinate subspace containing it), then an exact echelon closure inside it.</summary>
    public static StableResult Stable(QSys s)
    {
        int n = s.N; var inS = new bool[n]; for (int k = 0; k < n; k++) if (!s.C[k].IsZero) inS[k] = true;
        bool grew = true;
        while (grew)
        {
            grew = false;
            for (int k = 0; k < n; k++)
            {
                if (inS[k]) continue; bool hit = false;
                for (int i = 0; i < n && !hit; i++) if (inS[i] && !s.M[k, i].IsZero) hit = true;
                if (!hit) foreach (var (a, b, _) in s.Ql[k]) if (inS[a] && inS[b]) { hit = true; break; }
                if (hit) { inS[k] = true; grew = true; }
            }
        }
        var sup = Enumerable.Range(0, n).Where(k => inS[k]).ToArray(); int m = sup.Length; var pos = new int[n]; Array.Fill(pos, -1); for (int a = 0; a < m; a++) pos[sup[a]] = a;
        bool closed = true;
        for (int k = 0; k < n; k++) { if (inS[k]) continue; if (!s.C[k].IsZero) closed = false; foreach (int i in sup) if (!s.M[k, i].IsZero) closed = false; foreach (var (a, b, _) in s.Ql[k]) if (inS[a] && inS[b]) closed = false; }
        Q[] Lift(Q[] v) { var f = new Q[n]; for (int a = 0; a < m; a++) f[sup[a]] = v[a]; return f; }
        Q[] Restrict(Q[] f) => sup.Select(i => f[i]).ToArray();
        var ech = new Echelon(); var vecs = new List<Q[]>();
        bool Add(Q[] v) { if (v.All(q => q.IsZero)) return false; if (ech.Add(v)) { vecs.Add(v); return true; } return false; }
        Add(Restrict(s.C)); int doneLin = 0; var donePairs = new HashSet<(int, int)>();
        while (ech.Dim < m)
        {
            int cnt = vecs.Count; bool g2 = false;
            for (int a = doneLin; a < cnt; a++) g2 |= Add(Restrict(Mx.Apply(s.M, Lift(vecs[a]))));
            doneLin = cnt;
            for (int a = 0; a < cnt && ech.Dim < m; a++) for (int b = a; b < cnt && ech.Dim < m; b++) { if (!donePairs.Add((a, b))) continue; g2 |= Add(Restrict(s.Qsym(Lift(vecs[a]), Lift(vecs[b])))); }
            if (!g2) break;
        }
        return new StableResult { Support = sup, Dim = ech.Dim, Closed = closed };
    }

    // ================================================================ A: the gradient
    public static void PartA(Report rep, Ctx x, Member[] mem, int[][] explPivots, int[] explWG, int[] explWU, out int[] wG, out int[] wU)
    {
        int n = x.N; var inv = x.Inv; var deg = x.Deg; var rnd = new Random(679);
        // ---- A0: basis and tables
        {
            int same = 0;
            if (explPivots.Length == n) for (int i = 0; i < n; i++) if (explPivots[i][0] == inv.PivIdx[i] / NM && explPivots[i][1] == inv.PivIdx[i] % NM && explPivots[i][2] == inv.PivVal[i] && explPivots[i][3] == inv.Deg[i] && explPivots[i][4] == inv.Leg[i]) same++;
            var trials = new List<(int mi, Q[] c)>();
            for (int mi = 0; mi < mem.Length; mi++) for (int t = 0; t < 3; t++) trials.Add((mi, RandomCoords(rnd, n, 3, 2, 3)));
            var res = RunJobs(trials.Select(tr => (Func<bool>)(() =>
            {
                var m = mem[tr.mi]; var T = x.Form(tr.c);
                var y = x.ORef(x.Cl.Curv(Cliff<Q>.FormAdd(x.SA.Bf, T, Q.One)), m.R);
                var viaTable = m.U.Fx(tr.c, Q.Zero);
                return Cliff<Q>.Same(x.Form(viaTable), y);
            })).ToArray());
            bool aiOk = true;
            foreach (var m in mem)
            {
                var c = RandomCoords(rnd, n, 3, 2, 2); var tI = new Q[NAX]; tI[13] = x.TrScale;
                if (!Cliff<Q>.Same(x.Form(Mx.Apply(m.AI, c)), SymbolAct(x, tI, x.Form(c), m.R))) aiOk = false;
            }
            bool ok = same == 216 && n == 216 && x.AllInSpan && res.All(b => b) && aiOk && x.Om2 == (Q)2304 && x.Geo.Pos == 7 && x.Geo.Neg == 7;
            rep.Check("A0-tables-of-the-three-members-reproduce-the-reference-operator", ok,
                $"fibre parameter 1/2, Gram ({J(x.Geo.G)}), signature ({x.Geo.Pos},{x.Geo.Neg}); 216 invariants (phase671's linked construction), my basis coincides vector by vector with the exploration's recorded pivots: {same} of 216 (so its zeros can serve as Newton starting guesses). Members O_r = (1 + r Omega^) E3A, Omega^2 = {x.Om2}, Omega^ = Omega/48, r = {J(mem.Select(m => RName(m.R)))}: the tables c, D, Q are assembled from two linked bilinear tables (E3A type, and the type with the opposite sign on the right for arguments of odd Clifford parity) and the matrix of left multiplication by Omega^ on the invariants (all images verified in the span: {x.AllInSpan}); full 14 x Cl comparison of c + D T + Q(T,T) with O_r(F_(B+T)) of the dictionary reference algebra (Wang curvature) at 3 random 3-term rational T per member: {J(res)}; A_I T = O_r(tr ^ T), tr = {x.TrScale} theta^I, against the reference at one random T per member: {aiOk}");
        }
        // ---- A1: N is the pairing-gradient; phase669's formula
        {
            var jobs = new List<Func<(bool, bool)>>();
            foreach (var m in mem)
                for (int t = 0; t < (m.R.IsZero ? 4 : 2); t++)
                {
                    var tc = RandomCoords(rnd, n, 3, 3, 2); var sc = RandomCoords(rnd, n, 2, 2, 1); var mm = m;
                    jobs.Add(() =>
                    {
                        Q C3(Q[] c) { var T = x.Form(c); return x.PairRef(T, x.ORef(x.Cl.Wedge(T), mm.R)); }
                        var plus = tc.Zip(sc, (a, b) => a + b).ToArray(); var minus = tc.Zip(sc, (a, b) => a - b).ToArray();
                        Q lhs = (C3(plus) - C3(minus)) * Q.F(1, 2) - C3(sc);
                        var nT = mm.G.Quad(tc).Select(q => q * 3).ToArray();
                        bool okN = lhs == x.Pair(sc, nT) && C3(tc) == x.Pair(tc, mm.U.Quad(tc));
                        bool okMid = true;
                        if (mm.R.IsZero)
                        {
                            var mid = Mid(x, x.Form(tc)); var cm = x.SA.CoordsVerified(mid); var qT = mm.U.Quad(tc);
                            okMid = cm != null && Enumerable.Range(0, n).All(k => nT[k] == (qT[k] + cm[k]) * 2);
                        }
                        return (okN, okMid);
                    });
                }
            var res = RunJobs(jobs);
            rep.Check("A1-N-is-the-pairing-gradient-of-the-cubic-and-equals-2-Q-plus-2-mid", res.All(r => r.Item1 && r.Item2),
                $"N := pairing-gradient of c3(T) = <T, O(T^T)>, built from the bilinear table and the exact Gram of the pairing (inverse taken block by block in the Clifford degree). Independent evaluation in the dictionary reference algebra: <S, N(T)> = directional derivative of the reference cubic, (c3(T+S) - c3(T-S))/2 - c3(S), and c3(T) = <T, Q(T,T)>, at random rational (T, S) (4 pairs for r = 0, 2 each for r = 1/2 and 2): {J(res.Select(r => r.Item1))}; r = 0: N(T) = 2 Q(T,T) + 2 mid(T) with mid_j = -sum_(a != b) g^a g^b T_a G_jab T_b (phase669's formula), mid computed in the reference algebra and verified to lie in the span of the invariants: {J(res.Take(4).Select(r => r.Item2))}");
        }
        // ---- A2: G - Upsilon
        {
            var det = new List<string>(); bool ok = true; var rows = new List<Dictionary<string, object>>();
            foreach (var m in mem)
            {
                var dl = new Dictionary<(int, int), Q>[n]; long nnz = 0; int comps = 0;
                for (int k = 0; k < n; k++)
                {
                    var d = m.G.Ql[k].ToDictionary(e => (e.a, e.b), e => e.co);
                    foreach (var (a, b, co) in m.U.Ql[k]) { var key = (a, b); var v = (d.TryGetValue(key, out var o) ? o : Q.Zero) - co; if (v.IsZero) d.Remove(key); else d[key] = v; }
                    dl[k] = d; nnz += d.Count; if (d.Count > 0) comps++;
                }
                // radical {v : Delta(v,.) = 0}: rows of the symmetric matrices of all components, rank mod p (full rank mod p is full rank)
                var ech = new ModP.Ech(); int rank = 0;
                for (int k = 0; k < n && rank < n; k++)
                {
                    var byRow = new Dictionary<int, long[]>();
                    foreach (var ((a, b), v) in dl[k])
                    {
                        long vm = ModP.Of(v);
                        if (!byRow.TryGetValue(a, out var ra)) byRow[a] = ra = new long[n];
                        if (a == b) ra[a] = (2 * vm) % ModP.P;
                        else { ra[b] = vm; if (!byRow.TryGetValue(b, out var rb)) byRow[b] = rb = new long[n]; rb[a] = vm; }
                    }
                    foreach (var row in byRow.Values) { if (ech.Add(row)) rank++; if (rank == n) break; }
                }
                int[] d1 = Enumerable.Range(0, n).Where(i => deg[i] == 1).ToArray();
                int onDeg1 = dl.Sum(d => d.Keys.Count(key => deg[key.Item1] == 1 && deg[key.Item2] == 1));
                var dcc = new QSys("Delta", new Q[n], new Q[n, n], dl.Select(d => d.Select(e => (e.Key.Item1, e.Key.Item2, e.Value)).ToArray()).ToArray()).Quad(m.C);
                bool dccZero = dcc.All(q => q.IsZero);
                bool okm = comps == n && rank == n && d1.Length == 3 && (m.R.IsZero ? onDeg1 == 0 : onDeg1 > 0);
                ok &= okm;
                det.Add($"r = {RName(m.R)}: Delta := G - Upsilon = (1/3) N - Q has no constant and no linear part (same source c and same D, see B1-B3) and {nnz} quadratic coefficients (Q: {m.U.Nnz}, N/3: {m.G.Nnz}); non-zero in {comps} of 216 components; radical {{v: Delta(v,.) = 0}} has dimension 216 - {rank} (rank of the stacked symmetric matrices modulo {ModP.P}; a full rank modulo a prime is a full rank); coefficients on pairs of the three degree-one invariants: {onDeg1}; Delta(c,c) = 0: {dccZero}");
                rows.Add(new() { ["r"] = RName(m.R), ["coefficientsOfDifference"] = nnz, ["coefficientsOfQ"] = m.U.Nnz, ["coefficientsOfNOverThree"] = m.G.Nnz, ["nonZeroComponents"] = comps, ["radicalDimension"] = n - rank, ["coefficientsOnDegreeOne"] = onDeg1, ["differenceVanishesOnTheSource"] = dccZero });
            }
            rep.Table("gradientMinusPrintedEquation", rows, true);
            rep.Check("A2-G-minus-Upsilon-is-purely-quadratic-with-trivial-radical", ok, string.Join(" | ", det) + ". At r = 0 the difference vanishes identically on the three degree-one invariants (so also on the source c and on the uniform one-form G_a e^a); for r != 0 it does not");
        }
        // ---- A3: grade involution
        {
            bool ok = true; var det = new List<string>();
            foreach (var m in mem)
                foreach (var s in new[] { m.U, m.G, m.Gred })
                {
                    bool cOdd = Enumerable.Range(0, n).All(k => s.C[k].IsZero || deg[k] % 2 == 1); int badM = 0, badQ = 0;
                    for (int k = 0; k < n; k++) { for (int i = 0; i < n; i++) if (!s.M[k, i].IsZero && deg[k] % 2 == deg[i] % 2) badM++; foreach (var (a, b, _) in s.Ql[k]) if ((deg[a] + deg[b] + deg[k]) % 2 != 1) badQ++; }
                    bool o = cOdd && badM == 0 && badQ == 0; ok &= o; det.Add($"r = {RName(m.R)} {s.Name}: {o}");
                }
            bool pDeg = true; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (!x.P[i, j].IsZero && deg[i] != deg[j]) pDeg = false;
            rep.Check("A3-grade-involution-for-Upsilon-G-and-the-reduced-gradient", ok && pDeg,
                $"exact pattern statements on the tables: the constant part has odd Clifford degree, the linear part flips the degree parity, every quadratic coefficient has parity(a) + parity(b) + parity(k) odd: {string.Join("; ", det)}. With alpha = (-1)^degree: F_kappa(alpha T) = -alpha F_(-kappa)(T) for F = Upsilon, G, G_red and every T, kappa [proved on the tables]; the pairing preserves the degree ({pDeg}), so I_(-kappa)(alpha T) = -I_kappa(T). Zeros at -kappa are the grade images of zeros at kappa");
        }
        // ---- A4: stable subspaces
        {
            var jobs = new List<Func<StableResult>>(); foreach (var m in mem) { var mm = m; jobs.Add(() => Stable(mm.U)); jobs.Add(() => Stable(mm.G)); jobs.Add(() => Stable(mm.Gred)); }
            var res = RunJobs(jobs); var su = res[0]; var sg = res[1]; var sr = res[2];
            string DegPat(int[] sup) => string.Join(" ", sup.GroupBy(i => deg[i]).OrderBy(g => g.Key).Select(g => $"{g.Key}:{g.Count()}"));
            int[] kPe = Enumerable.Range(0, n).Where(i => inv.InK(i) && inv.PPar[i] == 0).ToArray();
            bool ok = su.Dim == 55 && su.Support.Length == 55 && su.Closed && sg.Dim == 59 && sg.Support.Length == 59 && sg.Closed && sr.Dim == 59 && sr.Support.SequenceEqual(sg.Support) && sg.Support.SequenceEqual(kPe)
                && su.Support.All(i => sg.Support.Contains(i)) && sg.Support.SequenceEqual(explWG) && su.Support.SequenceEqual(explWU);
            for (int mi = 1; mi < mem.Length; mi++) ok &= res[3 * mi + 1].Dim == 59 && res[3 * mi + 1].Support.SequenceEqual(sg.Support) && res[3 * mi + 1].Closed;
            wG = sg.Support; wU = su.Support;
            rep.Check("A4-smallest-stable-subspace-59-for-G-versus-55-for-Upsilon", ok,
                $"r = 0, smallest linear subspace containing c and stable under the linear and bilinear parts (support closure, then exact echelon closure inside it; coordinate subspaces): Upsilon {su.Dim} (degrees {DegPat(su.Support)}; closed {su.Closed}); G {sg.Dim} (degrees {DegPat(sg.Support)}; closed {sg.Closed}) = the whole class (k, P-even): {sg.Support.SequenceEqual(kPe)}; G_red {sr.Dim}, the same coordinates as G: {sr.Support.SequenceEqual(sg.Support)}; the 55 lie inside the 59; the 59 coordinates are also Upsilon-stable; equal to the exploration's index lists: {sg.Support.SequenceEqual(explWG) && su.Support.SequenceEqual(explWU)}. Other members: " + string.Join("; ", Enumerable.Range(1, mem.Length - 1).Select(mi => $"r = {RName(mem[mi].R)}: Upsilon {res[3 * mi].Dim}, G {res[3 * mi + 1].Dim}, G_red {res[3 * mi + 2].Dim}")));
            rep.Table("stableSubspaces", mem.Select((m, mi) => new Dictionary<string, object> { ["r"] = RName(m.R), ["printedEquation"] = res[3 * mi].Dim, ["gradient"] = res[3 * mi + 1].Dim, ["reducedGradient"] = res[3 * mi + 2].Dim }).ToList(), true);
        }
    }

    // ================================================================ B: non-unimodularity and what is symmetric
    public static void PartB(Report rep, Ctx x, Member[] mem)
    {
        int n = x.N; var geo = x.Geo; var rnd = new Random(1679); var deg = x.Deg;
        var tau = Enumerable.Range(0, NAX).Select(a => Enumerable.Range(0, NAX).Aggregate(Q.Zero, (s, b) => s + geo.C[a, b, b])).ToArray();
        bool tauOk = tau[13] == Q.One && Enumerable.Range(0, 13).All(a => tau[a].IsZero) && x.TrScale == Q.One;
        // ---- B1
        {
            bool ok = tauOk; var det = new List<string>();
            foreach (var m in mem)
            {
                var pd = Mx.Mul(x.P, m.D); var pa = Mx.Mul(x.P, m.AI); bool anti = Mx.IsAnti(pa), symD = Mx.IsSym(pd), id = true; int nzA = 0;
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { if (pd[i, j] - pd[j, i] != -pa[i, j]) id = false; if (!pa[i, j].IsZero) nzA++; }
                var pg = Mx.Mul(x.P, m.Gred.M); bool redSym = Mx.IsSym(pg);
                ok &= anti && id && !symD && nzA > 0 && redSym;
                det.Add($"r = {RName(m.R)}: P A_I antisymmetric {anti} ({nzA} non-zero entries, rank of A_I {Mx.Rank(m.AI)}); P D symmetric: {symD}; P D - (P D)^t = -P A_I on all 216 x 216 entries: {id}; P (D + A_I/2) symmetric: {redSym}");
            }
            rep.Check("B1-first-order-part-is-not-P-symmetric-on-the-invariants-defect-is-the-trace-symbol", ok,
                $"tr ad_m(e_a) = ({J(tau)}): only the trace axis has a non-zero trace, tr ad_m(e_I) = 1 for the scaled axis (the group is not unimodular); trace covector tr = {x.TrScale} theta^I; A_I := O_r(tr ^ .). " + string.Join(" | ", det) + ". So the restriction D of the first-order operator to the invariants is NOT symmetric for the pairing; its antisymmetric defect is exactly the symbol along the trace axis");
        }
        // ---- B2: P dN symmetric, P dQ not
        {
            var jobs = new List<Func<(bool, int)>>();
            foreach (var m in mem) for (int t = 0; t < (m.R.IsZero ? 2 : 1); t++) { var T = RandomDense(rnd, n, 9, 5); var mm = m; jobs.Add(() => { var pn = Mx.Mul(x.P, mm.G.DQuad(T)); var pq = Mx.Mul(x.P, mm.U.DQuad(T)); int ns = 0; for (int i = 0; i < n; i++) for (int j = 0; j < i; j++) if (pq[i, j] != pq[j, i]) ns++; return (Mx.IsSym(pn), ns); }); }
            var res = RunJobs(jobs);
            rep.Check("B2-P-dN-is-symmetric-P-dQ-is-not", res.All(r => r.Item1 && r.Item2 > 0),
                $"P dN(T) is the Hessian of the cubic c3 and therefore symmetric for every T [proved]; verified on the tables at random dense rational T (2 points for r = 0, 1 each for r = 1/2, 2): {J(res.Select(r => r.Item1))}; P dQ(T) of the printed equation at the same points: asymmetric entry pairs {J(res.Select(r => r.Item2))}. Consequence with B1 [proved for every T]: for the Hessian H = dG(T) = D + (1/3) dN(T) + kappa, P H - (P H)^t = -P A_I; on modes |det A|^sig x invariant, H(sig) = sig A_I + H and P H(sig) = sig~ P A_I + K0 with sig~ = sig - 1/2 and K0 = P (H + A_I/2) symmetric: symmetric exactly at sig~ = 0, Hermitian on the axis sig~ = i mu");
        }
        // ---- B3: the formal adjoint recomputed from the Nomizu map
        {
            // (N1) divergence of an invariant vector field: sum_a Lambda(e_a)^a_c = -tr ad_m(e_c)
            bool n1 = true; for (int c = 0; c < NAX; c++) { Q s = Q.Zero; for (int a = 0; a < NAX; a++) s += geo.Lam[a][a, c]; if (s != -tau[c]) n1 = false; }
            var theta = Enumerable.Range(0, NAX).Select(a => { var p = new Q[NAX]; p[a] = Q.One; return p; }).ToArray();
            var fields = Enumerable.Range(0, 3).Select(_ => (s: RandomField(rnd, 3, 2), t: RandomField(rnd, 3, 2))).ToArray();
            var rs = new[] { Q.Zero, Q.F(1, 2) };
            var jobs = new List<Func<(bool n2, bool n3s, bool n3r)>>();
            foreach (var r in rs) foreach (var (s, t) in fields)
                {
                    var rr = r;
                    jobs.Add(() =>
                    {
                        // (N2) sum_a [rho(Lambda_a), sigma(theta^a)] t = sigma(tr) t ; (N3) antisymmetry of sigma(theta^a) and rho(Lambda_a)
                        var acc = Cliff<Q>.NewForm(); bool n3s = true, n3r = true;
                        for (int a = 0; a < NAX; a++)
                        {
                            var st = SymbolAct(x, theta[a], t, rr); var rt = RhoAct(x, geo.Lam[a], t);
                            acc = Cliff<Q>.FormAdd(acc, RhoAct(x, geo.Lam[a], st), Q.One); acc = Cliff<Q>.FormAdd(acc, SymbolAct(x, theta[a], rt, rr), -Q.One);
                            if (!(x.PairRef(s, st) + x.PairRef(SymbolAct(x, theta[a], s, rr), t)).IsZero) n3s = false;
                            if (!(x.PairRef(s, rt) + x.PairRef(RhoAct(x, geo.Lam[a], s), t)).IsZero) n3r = false;
                        }
                        return (Cliff<Q>.Same(acc, SymbolAct(x, tau, t, rr)), n3s, n3r);
                    });
                }
            // (N4) on invariants: O(d_B b) = sum_a sigma(theta^a) rho(Lambda_a) b = the table D
            var n4jobs = new List<Func<bool>>();
            foreach (var m in new[] { mem[0], mem[1] }) foreach (int i in new[] { 0, 7, 60, 131, 215 })
                {
                    var mm = m; int ii = i;
                    n4jobs.Add(() =>
                    {
                        var b = x.SA.Forms[ii]; var acc = Cliff<Q>.NewForm();
                        for (int a = 0; a < NAX; a++) acc = Cliff<Q>.FormAdd(acc, SymbolAct(x, theta[a], RhoAct(x, geo.Lam[a], b), mm.R), Q.One);
                        var e = new Q[n]; e[ii] = Q.One;
                        return Cliff<Q>.Same(acc, x.ORef(x.Cl.DB(b, x.SA.Bf), mm.R)) && Cliff<Q>.Same(acc, x.Form(Mx.Apply(mm.D, e)));
                    });
                }
            var res = RunJobs(jobs); var res4 = RunJobs(n4jobs);
            bool ok = n1 && res.All(r => r.n2 && r.n3s && r.n3r) && res4.All(b => b) && tauOk;
            rep.Check("B3-formal-adjoint-recomputed-from-the-Nomizu-map-D-star-equals-D", ok,
                $"The first-order operator on ALL fields (equivariant functions on the group) is D_full t = sum_a sigma(theta^a) ( e_a.t + rho(Lambda(e_a)) t ), Lambda = Nomizu map. Exact ingredients, computed here directly from the Nomizu map and the reference algebra, on fields that are NOT invariant (3 random sparse pairs, r = 0 and 1/2): (N1) sum_a Lambda(e_a)^a_c = -tr ad_m(e_c) for all 14 axes, i.e. div V = sum_a e_a(V^a) - tr ad_m(V) for a vector field in the invariant frame: {n1}; (N2) sum_a [rho(Lambda(e_a)), sigma(theta^a)] t = sigma(tr) t: {J(res.Select(r => r.n2))}; (N3) <s, sigma(theta^a) t> = -<sigma(theta^a) s, t> and <s, rho(Lambda(e_a)) t> = -<rho(Lambda(e_a)) s, t> for all a: {J(res.Select(r => r.n3s && r.n3r))} (the first is also a two-line hand identity: the scalar part is cyclic and G_jab is antisymmetric in j, b); (N4) on invariants sum_a sigma(theta^a) rho(Lambda(e_a)) b = O(d_B b) = the table D (5 basis invariants, r = 0 and 1/2): {J(res4)}. Integrating by parts with (N1), (N3): (sum_a sigma^a e_a)* = sum_a sigma^a e_a - sigma(tr) and, with (N2), (sum_a sigma^a rho_a)* = sum_a rho_a sigma^a = sum_a sigma^a rho_a + sigma(tr); the two trace-symbol terms cancel: D_full* = D_full, the operator is formally self-adjoint on all fields, and the Euler-Lagrange expression of the action at an invariant T has linear part D (not the P-symmetric part of D). FINDING: this confirms the exploration's item A1, which rested on a hand identity plus the matrix identity B1; here the divergence constant and the commutator sum are computed from the Nomizu map itself. Sampled on non-invariant fields plus a hand argument, not an identity checked on a basis of the full space");
        }
        // ---- B4: symmetric criticality fails
        {
            bool ok = true; var det = new List<string>(); var rows = new List<Dictionary<string, object>>();
            foreach (var m in mem)
            {
                // gradient of the cubic polynomial I restricted to the invariants, by exact directional derivatives
                bool grad = true;
                for (int t = 0; t < 2; t++)
                {
                    var T = RandomDense(rnd, n, 5, 3); var S = RandomDense(rnd, n, 3, 2); var kap = Q.F(rnd.Next(1, 9), 2);
                    var plus = T.Zip(S, (a, b) => a + b).ToArray(); var minus = T.Zip(S, (a, b) => a - b).ToArray();
                    Q lhs = (m.Action(plus, kap) - m.Action(minus, kap)) * Q.F(1, 2) - Q.F(1, 3) * x.Pair(S, m.U.Quad(S));
                    if (lhs != x.Pair(S, m.Gred.Fx(T, kap))) grad = false;
                    if (lhs == x.Pair(S, m.G.Fx(T, kap))) grad = false;       // and it is NOT <S, G(T)>
                }
                var aic = Mx.Apply(m.AI, m.C); var nz = Enumerable.Range(0, n).Where(k => !aic[k].IsZero).ToArray();
                ok &= grad && nz.Length > 0;
                det.Add($"r = {RName(m.R)}: dI_T(S) = <S, G_red(T)> with G_red = G + (1/2) A_I T at 2 random dense rational (T, S, kappa), and not <S, G(T)>: {grad}; A_I c non-zero components (index, degree, value): {string.Join(" ", nz.Select(k => $"({k},{deg[k]},{aic[k]})"))}");
                rows.Add(new() { ["r"] = RName(m.R), ["traceSymbolOnSource"] = nz.Select(k => new Dictionary<string, object> { ["index"] = k, ["degree"] = deg[k], ["value"] = aic[k].ToString() }).ToList() });
            }
            rep.Table("traceSymbolOnSource", rows, true);
            rep.Check("B4-symmetric-criticality-fails-reduced-gradient-is-not-the-field-equation", ok,
                string.Join(" | ", det) + ". Since A_I c != 0, the zero of G_red differs from the zero of G already at order kappa^-2: critical points of the reduced cubic are NOT solutions of the field equation (the principle of symmetric criticality fails for this non-unimodular, non-compact group; this corrects the commissioning brief). What holds instead [argument]: the Euler-Lagrange expression of the full action is equivariant under the group, so at an invariant T it is again invariant; G(T) is that expression in the coordinates of the invariants (B3), so G(T) = 0 on the invariants IS the full field equation at T");
        }
    }
}
