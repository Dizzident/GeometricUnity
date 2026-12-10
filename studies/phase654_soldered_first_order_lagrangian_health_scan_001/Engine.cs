using System.Numerics;
using Phase633;

namespace Phase654;

/// <summary>
/// A real symmetric momentum-space pencil P(xi) of degree at most 2 in the covector xi (lower components,
/// xi^2 = xi_0^2 - xi_1^2 - xi_2^2 - xi_3^2). L2 = (1/2) Phi^T P(xi) Phi after the standard unitary rescaling that
/// makes a first-order Hermitian symbol real (fields of one grading multiplied by i).
/// </summary>
public sealed class Pencil
{
    public string Name = "";
    public int N;
    public Func<Fr[], Fr[,]> Eval = null!;
    /// <summary>Optional: generator of the rotation in the tangent (1,2) plane on field space (commutes with the analysis line).</summary>
    public Fr[,]? Rot12;
}

public sealed class Shell
{
    public string U = "";           // root in u = xi^2: a rational number, or "root of <poly> in (a,b)"
    public Fr? Rational;
    public string Kind = "";        // massless | massive | spacelike
    public int AlgMult;             // multiplicity in the reduced characteristic polynomial (summed over components)
    public int KernelDim;           // dim ker P on the shell
    public int GaugeDim;            // generic (off-shell) kernel dimension
    public int Pos, Neg, Zero;      // inertia of the residue form dP/du restricted to ker P
    public int NonSemisimple;       // number of Jordan chains of length >= 2 ( = Zero - GaugeDim )
    public int ChainsGe3 = -1;      // number of chains of length >= 3 (-1: not computed)
    public int JumpPos, JumpNeg;    // change of (n+, n-) of P(u) across the shell
    public List<Fr[]> Kernel = [];  // kernel vectors in full coordinates (rational shells only)
    public List<Fr[]> Radical = []; // radical of the residue form inside the kernel
    public string Helicity = "";    // helicity content of kernel / radical when a rotation generator is supplied
    public string Spins = "";
    public int[]? PhysHel, RadHel;  // multiplicities of |helicity| = 0..4 on kernel/radical and on the radical
    public string Approx = "";
    public int Physical => KernelDim - GaugeDim;
}

public sealed class Health
{
    public string Name = "";
    public int N, Components;
    public int GenericKernel;
    public bool GenericKernelStable = true;
    public int Degree;                 // degree of the reduced characteristic polynomial in u
    public string CharPoly = "";
    public List<Shell> Shells = [];
    public int NonRealRoots;           // counted with multiplicity
    public int SpuriousDropped;
    public bool RationalSearchComplete = true;
    public bool DegreeTwoCheck = true;
    public List<string> Notes = [];

    public Shell? Massless => Shells.FirstOrDefault(s => s.Kind == "massless");
    public bool AnySpacelike => Shells.Any(s => s.Kind == "spacelike");
    public bool AnyNonSemisimple => Shells.Any(s => s.NonSemisimple > 0);
    /// <summary>Irrational shells whose signature jump is smaller than the multiplicity: both signs or a Jordan chain (not resolved further).</summary>
    public bool AnyIrrationalMixed => Shells.Any(s => s.Rational is null && Math.Abs(s.JumpPos) != s.AlgMult);
    public int TotalPos => Shells.Sum(s => s.Rational is null ? Math.Max(s.JumpPos, 0) : s.Pos);
    public int TotalNeg => Shells.Sum(s => s.Rational is null ? Math.Max(-s.JumpPos, 0) : s.Neg);
    public bool BothSigns => TotalPos > 0 && TotalNeg > 0;
    public bool MasslessSpinTwoOnly => Massless is { } m && m.Physical == 2 && m.NonSemisimple == 0 && ((m.Pos == 2 && m.Neg == 0) || (m.Pos == 0 && m.Neg == 2))
        && (m.PhysHel is null || (m.PhysHel[2] == 2 && m.PhysHel.Sum() == 2));
    public bool Healthy(int expectedGauge) =>
        GenericKernel == expectedGauge && NonRealRoots == 0 && !AnySpacelike && !AnyNonSemisimple && !AnyIrrationalMixed && !BothSigns && MasslessSpinTwoOnly;
    public string FailureList(int expectedGauge)
    {
        var f = new List<string>();
        if (GenericKernel != expectedGauge) f.Add($"gauge-kernel {GenericKernel} != {expectedGauge}");
        if (NonRealRoots > 0) f.Add($"non-real roots {NonRealRoots}");
        if (AnySpacelike) f.Add("spacelike shell");
        if (AnyNonSemisimple) f.Add("non-diagonalisable multiple root");
        if (AnyIrrationalMixed) f.Add("irrational shell with mixed signature");
        if (BothSigns) f.Add("residues of both signs");
        if (!MasslessSpinTwoOnly) f.Add(Massless is null ? "no massless shell" : "massless sector is not a simple (2,0)");
        return f.Count == 0 ? "healthy" : string.Join("; ", f);
    }
    public string Summary() =>
        $"N={N} g={GenericKernel} deg={Degree} nonreal={NonRealRoots} | " + string.Join(" | ", Shells.OrderBy(s => s.Rational is null ? 1 : 0).ThenBy(s => s.U).Select(s =>
            $"u={s.U} [{s.Kind}] ker={s.KernelDim} res=({s.Pos},{s.Neg},{s.Zero}) jordan>=2:{s.NonSemisimple}{(s.ChainsGe3 >= 0 ? $" >=3:{s.ChainsGe3}" : "")} jump=({s.JumpPos:+0;-0;0},{s.JumpNeg:+0;-0;0}){(s.Helicity.Length > 0 ? " hel:" + s.Helicity : "")}{(s.Spins.Length > 0 ? " spins:" + s.Spins : "")}"));
}

public static class Analyzer
{
    public static Fr[] Xi(Fr u) => [(u + Fr.One) / (Fr)2, Fr.Zero, Fr.Zero, (u - Fr.One) / (Fr)2];

    private sealed class Comp
    {
        public int[] Idx = [];
        public Fr[,] A0 = null!, A1 = null!, A2 = null!;
        public int G;
    }

    public static Health Analyze(Pencil pc, bool wantKernels = false, bool deep = false)
    {
        var h = new Health { Name = pc.Name, N = pc.N };
        int n = pc.N;
        var e0 = pc.Eval(Xi(Fr.Zero)); var e1 = pc.Eval(Xi(Fr.One)); var em = pc.Eval(Xi(-Fr.One)); var e2 = pc.Eval(Xi((Fr)2));
        var a0 = e0; var a1 = new Fr[n, n]; var a2 = new Fr[n, n];
        var half = Ex.F(1, 2);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                a1[i, j] = half * (e1[i, j] - em[i, j]);
                a2[i, j] = half * (e1[i, j] + em[i, j]) - e0[i, j];
                if (!(a0[i, j] + (Fr)2 * a1[i, j] + (Fr)4 * a2[i, j] - e2[i, j]).IsZero) h.DegreeTwoCheck = false;
            }
        bool asym = false;
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
                if (!(a0[i, j] - a0[j, i]).IsZero || !(a1[i, j] - a1[j, i]).IsZero || !(a2[i, j] - a2[j, i]).IsZero) asym = true;
        if (asym) h.Notes.Add("asymmetric");
        // connected components along the line
        var parent = Enumerable.Range(0, n).ToArray();
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
                if (!a0[i, j].IsZero || !a1[i, j].IsZero || !a2[i, j].IsZero) { int a = Find(i), b = Find(j); if (a != b) parent[a] = b; }
        var groups = Enumerable.Range(0, n).GroupBy(Find).Select(g => g.ToArray()).ToList();
        h.Components = groups.Count;
        var agg = new Dictionary<string, Shell>();
        var polys = new Dictionary<string, int>();
        foreach (var idx in groups)
        {
            var c = new Comp { Idx = idx, A0 = Ex.Sub(a0, idx), A1 = Ex.Sub(a1, idx), A2 = Ex.Sub(a2, idx) };
            string key = wantKernels ? "" : Key(c);
            List<Shell> shells; int g; int deg; int nonReal; int spurious; bool complete; string poly; bool stable;
            if (!wantKernels && CacheFull.TryGetValue(key, out var hit)) (shells, g, deg, nonReal, spurious, complete, poly, stable) = hit;
            else
            {
                (shells, g, deg, nonReal, spurious, complete, poly, stable) = AnalyzeComponent(c, wantKernels, deep);
                if (!wantKernels) CacheFull[key] = (shells, g, deg, nonReal, spurious, complete, poly, stable);
            }
            h.GenericKernel += g; h.Degree += deg; h.NonRealRoots += nonReal; h.SpuriousDropped += spurious;
            h.RationalSearchComplete &= complete; h.GenericKernelStable &= stable;
            if (poly.Length > 0 && poly != "1") polys[poly] = polys.GetValueOrDefault(poly) + 1;
            foreach (var s in shells)
            {
                if (!agg.TryGetValue(s.U, out var t)) agg[s.U] = t = new Shell { U = s.U, Rational = s.Rational, Kind = s.Kind, ChainsGe3 = -1 };
                t.AlgMult += s.AlgMult; t.KernelDim += s.KernelDim; t.GaugeDim += s.GaugeDim; t.Pos += s.Pos; t.Neg += s.Neg; t.Zero += s.Zero;
                t.NonSemisimple += s.NonSemisimple; t.JumpPos += s.JumpPos; t.JumpNeg += s.JumpNeg;
                if (s.ChainsGe3 >= 0) t.ChainsGe3 = Math.Max(t.ChainsGe3, 0) + s.ChainsGe3;
                foreach (var v in s.Kernel) t.Kernel.Add(Lift(v, idx, n));
                foreach (var v in s.Radical) t.Radical.Add(Lift(v, idx, n));
            }
        }
        h.Shells = agg.Values.ToList();
        // components without a rank drop still contribute their generic kernel to the kernel on every shell
        foreach (var s in h.Shells.Where(s => s.Rational is not null))
        {
            int extra = h.GenericKernel - s.GaugeDim;
            s.KernelDim += extra; s.Zero += extra; s.GaugeDim += extra;
        }
        h.CharPoly = string.Join(" * ", polys.OrderBy(kv => kv.Key.Length).ThenBy(kv => kv.Key).Select(kv => kv.Value == 1 ? $"[{kv.Key}]" : $"[{kv.Key}]^{kv.Value}"));
        if (pc.Rot12 is not null && wantKernels)
            foreach (var s in h.Shells.Where(s => s.Rational is not null))
            {
                var hk = Helicities(pc.Rot12, s.Kernel);
                var hr = Helicities(pc.Rot12, s.Radical);
                if (hk is null || hr is null) { s.Helicity = "not-invariant"; continue; }
                var phys = hk.Zip(hr, (x, y) => x - y).ToArray();
                s.PhysHel = phys; s.RadHel = hr;
                s.Helicity = "phys{" + HelText(phys) + "}" + (hr.Sum() > 0 ? " radical{" + HelText(hr) + "}" : "");
                if (s.Kind == "massive") s.Spins = SpinText(phys);
            }
        return h;
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (List<Shell>, int, int, int, int, bool, string, bool)> CacheFull = new();

    private static string Key(Comp c)
    {
        var sb = new System.Text.StringBuilder();
        int n = c.Idx.Length;
        sb.Append(n).Append(':');
        for (int i = 0; i < n; i++)
            for (int j = i; j < n; j++)
            {
                if (c.A0[i, j].IsZero && c.A1[i, j].IsZero && c.A2[i, j].IsZero) continue;
                sb.Append(i).Append(',').Append(j).Append('=').Append(c.A0[i, j]).Append(';').Append(c.A1[i, j]).Append(';').Append(c.A2[i, j]).Append('|');
            }
        return sb.ToString();
    }

    private static Fr[] Lift(Fr[] v, int[] idx, int n)
    {
        var w = new Fr[n];
        for (int i = 0; i < n; i++) w[i] = Fr.Zero;
        for (int i = 0; i < idx.Length; i++) w[idx[i]] = v[i];
        return w;
    }

    private static readonly Fr[] GenericU = [Ex.F(7, 3), Ex.F(-11, 5), Ex.F(23, 7)];

    private static (List<Shell>, int G, int Deg, int NonReal, int Spurious, bool Complete, string Poly, bool Stable) AnalyzeComponent(Comp c, bool wantKernels, bool deep)
    {
        int n = c.Idx.Length;
        var shells = new List<Shell>();
        // generic kernel
        var gens = GenericU.Select(u => n - Ex.Rank(Ex.Lin3(c.A0, c.A1, c.A2, u))).ToArray();
        int g = gens.Min();
        bool stable = gens.All(x => x == g);
        c.G = g;
        // reduced characteristic polynomial: gcd of the determinants of two maximal principal minors
        var pg = Ex.Lin3(c.A0, c.A1, c.A2, GenericU[0]);
        var i1 = Ex.IndependentRows(pg, Enumerable.Range(0, n));
        var p1 = MinorPoly(c, i1);
        Pol p = p1;
        if (g > 0)
        {
            var i2 = Ex.IndependentRows(Ex.Lin3(c.A0, c.A1, c.A2, GenericU[1]), Enumerable.Range(0, n).Reverse());
            p = Pol.Gcd(p1, MinorPoly(c, i2));
            // a third set from a shuffled order
            var rnd = new Random(12345 + n);
            var i3 = Ex.IndependentRows(Ex.Lin3(c.A0, c.A1, c.A2, GenericU[2]), Enumerable.Range(0, n).OrderBy(_ => rnd.Next()).ToList());
            p = Pol.Gcd(p, MinorPoly(c, i3));
        }
        p = p.Monic();
        int deg = p.Deg, nonReal = 0, spurious = 0;
        bool complete = true;
        // multiplicity of every root
        var sf = p.SquareFree();
        var radical = sf.Aggregate(Pol.Const(Fr.One), (acc, f) => acc * f.F);
        var st = radical.Deg > 0 ? radical.Sturm() : [];
        var rationalRoots = new List<(Fr U, int M)>();
        var irr = new List<(Pol F, int M)>();
        foreach (var (f, m) in sf)
        {
            var rr = f.RationalRoots(out bool cpl);
            complete &= cpl;
            var rest = f;
            foreach (var r in rr) { rationalRoots.Add((r, m)); rest = Pol.DivRem(rest, new Pol([-r, Fr.One])).Q; }
            if (rest.Deg > 0) irr.Add((rest, m));
        }
        // always examine the null cone
        if (!rationalRoots.Any(r => r.U.IsZero)) rationalRoots.Add((Fr.Zero, 0));
        foreach (var (u, m) in rationalRoots)
        {
            var p0 = Ex.Lin3(c.A0, c.A1, c.A2, u);
            var ker = Ex.Kernel(p0);
            if (ker.Count <= g) { if (m > 0) spurious += m; continue; }
            var r = new Fr[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) r[i, j] = c.A1[i, j] + (Fr)2 * u * c.A2[i, j];
            var rk = Ex.Restrict(r, ker);
            var (pos, neg, zero) = Ex.Inertia(rk);
            var s = new Shell { U = u.ToString(), Rational = u, Kind = u.IsZero ? "massless" : u.Sign > 0 ? "massive" : "spacelike", AlgMult = m, KernelDim = ker.Count, GaugeDim = g, Pos = pos, Neg = neg, Zero = zero, NonSemisimple = zero - g };
            // inertia jump across the shell
            var d = Ex.F(1, 16);
            if (st.Count > 0) while (Pol.CountRoots(st, u - d, u + d) > (radical.Eval(u).IsZero ? 1 : 0) || radical.Eval(u - d).IsZero || radical.Eval(u + d).IsZero) d = d / (Fr)2;
            var ia = Ex.Inertia(Ex.Lin3(c.A0, c.A1, c.A2, u - d)); var ib = Ex.Inertia(Ex.Lin3(c.A0, c.A1, c.A2, u + d));
            s.JumpPos = ib.Pos - ia.Pos; s.JumpNeg = ib.Neg - ia.Neg;
            if (wantKernels)
            {
                s.Kernel = ker;
                var radk = Ex.Kernel(rk);
                foreach (var cvec in radk)
                {
                    var v = new Fr[n];
                    for (int i = 0; i < n; i++) { Fr acc = Fr.Zero; for (int a = 0; a < ker.Count; a++) if (!cvec[a].IsZero) acc += cvec[a] * ker[a][i]; v[i] = acc; }
                    s.Radical.Add(v);
                }
            }
            if (deep && s.NonSemisimple > 0)
            {
                // block-Toeplitz kernel: dim ker T_k = (k+1) g + sum_i min(m_i, k+1)
                int d1 = ToeplitzKernel(p0, r, c.A2, 1) - 2 * g, d2 = ToeplitzKernel(p0, r, c.A2, 2) - 3 * g;
                int d0 = ker.Count - g;
                s.ChainsGe3 = d2 - d1;
                if (d1 - d0 != s.NonSemisimple) s.ChainsGe3 = -2; // inconsistency marker
            }
            shells.Add(s);
        }
        foreach (var (f, m) in irr)
        {
            var fst = f.Sturm();
            var b = f.CauchyBound();
            int real = Pol.CountRoots(fst, -b, b);
            nonReal += (f.Deg - real) * m;
            // isolate real roots
            var isolated = new List<(Fr Lo, Fr Hi)>();
            var stack = new Stack<(Fr A, Fr B)>(); stack.Push((-b, b));
            while (stack.Count > 0)
            {
                var (lo, hi) = stack.Pop();
                int cnt = Pol.CountRoots(fst, lo, hi);
                if (cnt == 0) continue;
                bool iso = cnt == 1 && Pol.CountRoots(st, lo, hi) == 1 && (lo.Sign >= 0 || hi.Sign <= 0) && !radical.Eval(lo).IsZero && !radical.Eval(hi).IsZero;
                if (!iso)
                {
                    var mid = (lo + hi) / (Fr)2;
                    if (f.Eval(mid).IsZero || radical.Eval(mid).IsZero) mid = mid + (hi - lo) / (Fr)7;
                    stack.Push((lo, mid)); stack.Push((mid, hi));
                    continue;
                }
                isolated.Add((lo, hi));
            }
            isolated.Sort((x, y) => Ex.Cmp(x.Lo, y.Lo));
            for (int k = 0; k < isolated.Count; k++)
            {
                var (lo, hi) = isolated[k];
                var ia = Ex.Inertia(Ex.Lin3(c.A0, c.A1, c.A2, lo)); var ib = Ex.Inertia(Ex.Lin3(c.A0, c.A1, c.A2, hi));
                int jp = ib.Pos - ia.Pos, jn = ib.Neg - ia.Neg;
                for (int it = 0; it < 40; it++)
                {
                    var mid = (lo + hi) / (Fr)2;
                    if (f.Eval(mid).IsZero) break;
                    if (Pol.CountRoots(fst, lo, mid) == 1) hi = mid; else lo = mid;
                }
                double approx = (double)lo.N / (double)lo.D;
                shells.Add(new Shell
                {
                    U = $"root {k + 1} of {isolated.Count} real of [{f}] ~ {approx.ToString("G6", System.Globalization.CultureInfo.InvariantCulture)}", Rational = null,
                    Kind = lo.Sign >= 0 ? "massive" : "spacelike", AlgMult = m, KernelDim = m, GaugeDim = 0,
                    Pos = Math.Max(jp, 0), Neg = Math.Max(-jp, 0), Zero = 0, NonSemisimple = 0, JumpPos = jp, JumpNeg = jn,
                    Approx = approx.ToString("G6", System.Globalization.CultureInfo.InvariantCulture),
                });
            }
        }
        return (shells, g, deg, nonReal, spurious, complete, p.ToString(), stable);
    }

    private static int ToeplitzKernel(Fr[,] p0, Fr[,] p1, Fr[,] a2, int k)
    {
        int n = p0.GetLength(0), sz = (k + 1) * n;
        var t = new Fr[sz, sz];
        for (int i = 0; i < sz; i++) for (int j = 0; j < sz; j++) t[i, j] = Fr.Zero;
        for (int bi = 0; bi <= k; bi++)
            for (int bj = 0; bj <= bi; bj++)
            {
                var blk = bi - bj == 0 ? p0 : bi - bj == 1 ? p1 : bi - bj == 2 ? a2 : null;
                if (blk is null) continue;
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) t[bi * n + i, bj * n + j] = blk[i, j];
            }
        return sz - Ex.Rank(t);
    }

    private static Pol MinorPoly(Comp c, List<int> rows)
    {
        int r = rows.Count;
        if (r == 0) return Pol.Const(Fr.One);
        var s0 = Ex.Sub(c.A0, rows); var s1 = Ex.Sub(c.A1, rows); var s2 = Ex.Sub(c.A2, rows);
        // degree bound: sum of row degrees
        int bound = 0;
        for (int i = 0; i < r; i++)
        {
            int d = 0;
            for (int j = 0; j < r; j++) { if (!s2[i, j].IsZero) { d = 2; break; } if (!s1[i, j].IsZero) d = 1; }
            bound += d;
        }
        var xs = new Fr[bound + 1]; var ys = new Fr[bound + 1];
        for (int k = 0; k <= bound; k++)
        {
            int v = (k + 1) / 2 * ((k & 1) == 0 ? 1 : -1); // 0, -1, 1, -2, 2, ...
            xs[k] = (Fr)v;
            ys[k] = Ex.Det(Ex.Lin3(s0, s1, s2, xs[k]));
        }
        return Pol.Interpolate(xs, ys);
    }

    /// <summary>Multiplicities of helicity |lambda| = 0..4 (dimension of ker(L^2 + lambda^2) on the invariant subspace); null if not invariant.</summary>
    public static int[]? Helicities(Fr[,] rot, List<Fr[]> space)
    {
        int k = space.Count;
        var res = new int[5];
        if (k == 0) return res;
        int n = rot.GetLength(0);
        // reduce to an independent basis
        var (basis, pivots) = Mx.Rref(space, n);
        k = basis.Count;
        // L restricted: coordinates on pivots (rref basis has identity on pivot columns)
        var lk = new Fr[k, k];
        for (int a = 0; a < k; a++)
        {
            var lv = new Fr[n];
            for (int i = 0; i < n; i++) { Fr s = Fr.Zero; for (int j = 0; j < n; j++) if (!rot[i, j].IsZero && !basis[a][j].IsZero) s += rot[i, j] * basis[a][j]; lv[i] = s; }
            for (int b = 0; b < k; b++) lk[b, a] = lv[pivots[b]];
            // invariance: lv == sum_b lk[b,a] basis[b]
            for (int i = 0; i < n; i++)
            {
                Fr s = lv[i];
                for (int b = 0; b < k; b++) if (!lk[b, a].IsZero && !basis[b][i].IsZero) s -= lk[b, a] * basis[b][i];
                if (!s.IsZero) return null;
            }
        }
        var l2 = Mx.Mul(lk, lk);
        int total = 0;
        for (int lam = 0; lam <= 4; lam++)
        {
            var m = (Fr[,])l2.Clone();
            for (int i = 0; i < k; i++) m[i, i] += (Fr)(lam * lam);
            // generalised eigenspace dimension is not needed: rotation generators are semisimple
            res[lam] = k - Ex.Rank(m);
            total += res[lam];
        }
        if (total != k) return null;
        return res;
    }

    private static string HelText(int[] h)
    {
        var parts = new List<string>();
        for (int lam = 0; lam < h.Length; lam++) if (h[lam] != 0) parts.Add(lam == 0 ? $"0:{h[lam]}" : $"+-{lam}:{h[lam] / 2}{((h[lam] & 1) != 0 ? "?" : "")}");
        return string.Join(",", parts);
    }

    /// <summary>Spin multiplicities from helicity multiplicities on a massive shell.</summary>
    private static string SpinText(int[] h)
    {
        var parts = new List<string>();
        int[] pair = h.Select((v, i) => i == 0 ? v : v / 2).ToArray(); // number of states with helicity exactly +lam
        for (int s = 4; s >= 0; s--)
        {
            int cnt = pair[s] - (s + 1 < pair.Length ? pair[s + 1] : 0);
            if (cnt != 0) parts.Add($"spin{s}x{cnt}");
        }
        return string.Join(",", parts);
    }
}
