using Phase633;
using static Phase639.Lx;

namespace Phase639;

/// <summary>so(p,q) = {X : X^T eta + eta X = 0}, eta = diag(+^p, -^q), basis X_ij = E_ij eta.</summary>
public sealed class So
{
    public int P { get; }
    public int Q { get; }
    public int N => P + Q;
    public int[] Eta { get; }
    public List<Fr[,]> Basis { get; } = new();
    public List<(int i, int j)> Index { get; } = new();
    public List<Fr[,]> Compact { get; } = new();
    public List<Fr[,]> NonCompact { get; } = new();
    public List<int> CompactIdx { get; } = new();
    public List<int> NonCompactIdx { get; } = new();
    public string Name => Q == 0 ? $"so({P})" : $"so({P},{Q})";

    public So(int p, int q)
    {
        P = p; Q = q;
        Eta = Enumerable.Range(0, p + q).Select(i => i < p ? 1 : -1).ToArray();
        for (int i = 0; i < N; i++)
            for (int j = i + 1; j < N; j++)
            {
                var x = X(i, j);
                Index.Add((i, j));
                if (Eta[i] == Eta[j]) { Compact.Add(x); CompactIdx.Add(Basis.Count); }
                else { NonCompact.Add(x); NonCompactIdx.Add(Basis.Count); }
                Basis.Add(x);
            }
    }

    public Fr[,] X(int i, int j)
    {
        var m = Mx.Zero(N);
        m[i, j] = Eta[j]; m[j, i] = -Eta[i];
        return m;
    }

    public Fr[] Coords(Fr[,] x) => Index.Select(ix => x[ix.i, ix.j] * (Fr)Eta[ix.j]).ToArray();

    public Fr[,] Theta(Fr[,] x)
    {
        var m = Mx.Zero(N);
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) m[i, j] = x[i, j] * (Fr)(Eta[i] * Eta[j]);
        return m;
    }

    public Fr[,] Elliptic(int r, int s)
    {
        var m = Mx.Zero(N);
        for (int j = 0; j < r; j++) m = Mx.Add(m, X(2 * j, 2 * j + 1));
        for (int j = 0; j < s; j++) m = Mx.Add(m, X(P + 2 * j, P + 2 * j + 1));
        return m;
    }

    public Fr[,] Hyperbolic(int k)
    {
        var m = Mx.Zero(N);
        for (int j = 0; j < k; j++) m = Mx.Add(m, X(j, P + j));
        return m;
    }
}

public sealed record OrbitResult(
    string Label, string Type, int K, int StabiliserDimension, int StabiliserCompactDimension, int DerivedDimension, int CentreDimension,
    string StabiliserAlgebra, int OrbitDimension, string ExistenceCondition, string HyperplaneInertiaForPositiveB, bool RadialDecouples,
    List<RegionResult> Regions, bool EverLocalMinimum, bool EverGhostRelativeTachyonFree);

public sealed record RegionResult(
    string SignB, string SignMu2, string Condition, int Samples, bool UniformAcrossSamples, string HessianInertia, string InertiaOnCompactDirections,
    string InertiaOnNonCompactDirections, bool StrictLocalMinimumModuloGroup, bool TachyonFreeRelativeToInvariantKineticForm, string CriticalValueFormula);

public static class PartB
{
    private static readonly Fr[] AGrid =
    {
        F(-50), F(-3), F(-1), F(-1, 3), F(-1, 7), F(-1, 100), F(1, 100), F(1, 7), F(1, 3), F(1), F(3), F(50),
    };

    public static Fr Potential(Fr mu2, Fr a, Fr b, Fr[,] phi)
    {
        var p2 = Mx.Mul(phi, phi);
        var t2 = Mx.Tr(p2);
        var t4 = TrMul(p2, p2);
        return mu2 * t2 + a * t2 * t2 + b * t4;
    }

    public static Fr[,] Gradient(Fr mu2, Fr a, Fr b, Fr[,] phi)
    {
        var p2 = Mx.Mul(phi, phi);
        var t2 = Mx.Tr(p2);
        return Mx.Add(Mx.Scale(F(2) * mu2 + F(4) * a * t2, phi), Mx.Scale(F(4) * b, Mx.Mul(p2, phi)));
    }

    /// <summary>(1/2) Hessian / s = b Q1 + a Q2 at Phi = sqrt(s) Phi0 with Phi0^2 = eps P on its image.</summary>
    public static (Fr[,] Q1, Fr[,] Q2) HessianForms(So g, Fr[,] phi0, int eps)
    {
        int m = g.Basis.Count;
        var p2 = Mx.Mul(phi0, phi0);
        var a = g.Basis.Select(x => Mx.Mul(phi0, x)).ToArray();
        var bm = g.Basis.Select(x => Mx.Mul(p2, x)).ToArray();
        var tra = a.Select(Mx.Tr).ToArray();
        var q1 = Mx.Zero(m); var q2 = Mx.Zero(m);
        for (int i = 0; i < m; i++)
            for (int j = i; j < m; j++)
            {
                var v = F(-2 * eps) * TrMul(g.Basis[i], g.Basis[j])
                        + F(2) * (TrMul(bm[i], g.Basis[j]) + TrMul(g.Basis[i], bm[j]))
                        + F(2) * TrMul(a[i], a[j]);
                q1[i, j] = v; q1[j, i] = v;
                var w = F(4) * tra[i] * tra[j];
                q2[i, j] = w; q2[j, i] = w;
            }
        return (q1, q2);
    }

    private static Fr[,] Sub(Fr[,] m, IReadOnlyList<int> idx)
    {
        var r = Mx.Zero(idx.Count);
        for (int i = 0; i < idx.Count; i++) for (int j = 0; j < idx.Count; j++) r[i, j] = m[idx[i], idx[j]];
        return r;
    }

    private static string StabName(So g, string type, int r, int s, int k)
    {
        string SoName(int p, int q) => p + q == 0 ? "" : p + q == 1 ? "" : q == 0 ? $"+so({p})" : p == 0 ? $"+so({q})" : $"+so({p},{q})";
        if (type == "elliptic")
        {
            string u = s == 0 ? $"u({r})" : r == 0 ? $"u({s})" : $"u({r},{s})";
            return u + SoName(g.P - 2 * r, g.Q - 2 * s);
        }
        return $"gl({k},R)" + SoName(g.P - k, g.Q - k);
    }

    public static List<OrbitResult> Analyse(So g, Report rep, string tag)
    {
        int n = g.N, rank = n / 2, dimG = g.Basis.Count;
        // --- Cartan classes (a compact planes in R^p, b in R^q, c boost planes, d complex quadruples) ---
        var classes = new List<(int a, int b, int c, int d)>();
        for (int d = 0; d <= rank; d++)
            for (int c = 0; c <= rank; c++)
                for (int a = 0; a <= rank; a++)
                {
                    int b = rank - a - c - 2 * d;
                    if (b < 0) continue;
                    if (2 * a + c + 2 * d > g.P || 2 * b + c + 2 * d > g.Q) continue;
                    classes.Add((a, b, c, d));
                }
        bool cartanOk = true;
        var found = new Dictionary<string, (string type, int r, int s, int k, int stabDim)>();
        int patterns = 0, mixedPatterns = 0;
        bool patternConsistent = true;
        foreach (var (ca, cb, cc, cd) in classes)
        {
            int ip = 0, iq = g.P;
            var gens = new List<(Fr[,] m, string kind)>();
            for (int i = 0; i < cd; i++)
            {
                gens.Add((Mx.Sub(g.X(ip, ip + 1), g.X(iq, iq + 1)), "quad-theta"));
                gens.Add((Mx.Add(g.X(ip, iq), g.X(ip + 1, iq + 1)), "quad-lambda"));
                ip += 2; iq += 2;
            }
            for (int i = 0; i < cc; i++) { gens.Add((g.X(ip, iq), "boost")); ip++; iq++; }
            for (int i = 0; i < ca; i++) { gens.Add((g.X(ip, ip + 1), "rot-p")); ip += 2; }
            for (int i = 0; i < cb; i++) { gens.Add((g.X(iq, iq + 1), "rot-q")); iq += 2; }
            var mats = gens.Select(x => x.m).ToList();
            bool abelian = true;
            for (int i = 0; i < mats.Count; i++) for (int j = i + 1; j < mats.Count; j++) abelian &= Mx.IsZero(Mx.Comm(mats[i], mats[j]));
            cartanOk &= abelian && mats.Count == rank && Mx.Rank(mats) == rank && Mx.Centralizer(g.Basis, mats).Count == rank;

            for (int mask = 1; mask < (1 << rank); mask++)
            {
                patterns++;
                var phi0 = Mx.Zero(n);
                int nE = 0, nH = 0, r = 0, s = 0, mixedQuads = 0;
                for (int i = 0; i < cd; i++)
                {
                    bool th = ((mask >> (2 * i)) & 1) == 1, la = ((mask >> (2 * i + 1)) & 1) == 1;
                    if (th && la) mixedQuads++;
                    else if (th) { nE += 2; r++; s++; }
                    else if (la) nH += 2;
                }
                for (int i = 2 * cd; i < rank; i++)
                {
                    if (((mask >> i) & 1) == 0) continue;
                    switch (gens[i].kind)
                    {
                        case "boost": nH++; break;
                        case "rot-p": nE++; r++; break;
                        default: nE++; s++; break;
                    }
                }
                for (int i = 0; i < rank; i++) if (((mask >> i) & 1) == 1) phi0 = Mx.Add(phi0, mats[i]);
                var p2 = Mx.Mul(phi0, phi0);
                var p3 = Mx.Mul(p2, phi0);
                bool pure = mixedQuads == 0 && (nE == 0 || nH == 0);
                if (!pure)
                {
                    // eigenvalue squares of mixed sign or non-real: Phi0^3 is not proportional to Phi0,
                    // and no rescaling of the individual Cartan coordinates can make all nonzero
                    // eigenvalue squares equal (they have different signs / are non-real).
                    mixedPatterns++;
                    patternConsistent &= !Mx.Eq(p3, phi0) && !Mx.Eq(p3, Mx.Scale(-Fr.One, phi0));
                    continue;
                }
                int eps = nE > 0 ? -1 : 1;
                patternConsistent &= Mx.Eq(p3, Mx.Scale(F(eps), phi0));
                string label = eps < 0 ? $"E({r},{s})" : $"H({nH})";
                int stabDim = Mx.Centralizer(g.Basis, new[] { phi0 }).Count;
                if (found.TryGetValue(label, out var prev)) patternConsistent &= prev.stabDim == stabDim;
                else found[label] = (eps < 0 ? "elliptic" : "hyperbolic", r, s, nH, stabDim);
            }
        }
        int expectedE = (g.P / 2 + 1) * (g.Q / 2 + 1) - 1, expectedH = Math.Min(g.P, g.Q);
        int foundE = found.Count(kv => kv.Value.type == "elliptic"), foundH = found.Count(kv => kv.Value.type == "hyperbolic");
        rep.Check($"{tag}-cartan-classes-and-critical-patterns", cartanOk && patternConsistent && foundE == expectedE && foundH == expectedH,
            $"{g.Name}: {classes.Count} Cartan classes (a,b,c,d) = {string.Join(" ", classes.Select(c => $"({c.a},{c.b},{c.c},{c.d})"))}, each an abelian self-centralising subalgebra of dimension {rank}: {cartanOk}; {patterns} support patterns, {mixedPatterns} of mixed/non-real type (cannot satisfy Phi(c + 4b Phi^2) = 0), the pure ones give {foundE} elliptic and {foundH} hyperbolic orbit types (expected {expectedE} and {expectedH}); the same type reached from different Cartan classes has the same stabiliser dimension: {patternConsistent}");

        // --- per-orbit analysis on standard representatives ---
        var results = new List<OrbitResult>();
        bool structureOk = true, kernelOk = true, blockOk = true, uniformOk = true;
        foreach (var (label, info) in found.OrderBy(kv => kv.Value.type).ThenBy(kv => kv.Value.type == "elliptic" ? kv.Value.r + kv.Value.s : kv.Value.k).ThenBy(kv => kv.Key))
        {
            bool ell = info.type == "elliptic";
            int eps = ell ? -1 : 1;
            int k = ell ? info.r + info.s : info.k;
            var phi0 = ell ? g.Elliptic(info.r, info.s) : g.Hyperbolic(info.k);
            var stab = Mx.Centralizer(g.Basis, new[] { phi0 });
            int stabK = Mx.Centralizer(g.Compact, new[] { phi0 }).Count;
            int derived = stab.Count == 0 ? 0 : Mx.Derived(stab).Count;
            int centre = Mx.Centralizer(stab, stab).Count;
            int expDim, expK;
            int rp = ell ? g.P - 2 * info.r : g.P - k, rq = ell ? g.Q - 2 * info.s : g.Q - k;
            int soDim = (rp + rq) * (rp + rq - 1) / 2, soK = rp * (rp - 1) / 2 + rq * (rq - 1) / 2;
            if (ell) { expDim = k * k + soDim; expK = info.r * info.r + info.s * info.s + soK; }
            else { expDim = k * k + soDim; expK = k * (k - 1) / 2 + soK; }
            structureOk &= stab.Count == expDim && stabK == expK && stab.Count == info.stabDim;
            int orbitDim = dimG - stab.Count;

            var (q1, q2) = HessianForms(g, phi0, eps);
            // orbit tangent lies in the kernel of both forms
            foreach (var x in g.Basis)
            {
                var t = g.Coords(Mx.Comm(x, phi0));
                kernelOk &= MulVec(q1, t).All(v => v.IsZero) && MulVec(q2, t).All(v => v.IsZero);
            }
            // hyperplane W = {tr(Phi0 X) = 0}
            var f = g.Basis.Select(x => TrMul(phi0, x)).ToArray();
            var w = Mx.NullSpace(new[] { f }, dimG);
            var wInertia = Mx.Inertia(Restrict(q1, w));
            var phiCoords = g.Coords(phi0);
            var q1phi = MulVec(q1, phiCoords);
            bool radial = w.All(v => Dot(v, q1phi).IsZero);
            var q1pp = Dot(phiCoords, q1phi); var q2pp = Dot(phiCoords, MulVec(q2, phiCoords));
            // radial value identity: (b Q1 + a Q2)(Phi0,Phi0) = 8k(b + 2ak)
            structureOk &= q1pp == F(8 * k) && q2pp == F(16 * k * k);

            var regions = new List<RegionResult>();
            bool everMin = false, everTf = false;
            foreach (int sb in new[] { 1, -1 })
                foreach (int sd in new[] { 1, -1 })
                {
                    // D = 2ak + b; s = -eps mu2 / (2D) > 0  =>  sign(mu2) = -eps sign(D)
                    var samples = AGrid.Where(a => (F(2 * k) * a + F(sb)).Sign == sd).ToList();
                    if (samples.Count == 0) continue;
                    var seen = new HashSet<string>();
                    (int pos, int neg, int zero) full = default, onK = default, onP = default;
                    foreach (var a in samples)
                    {
                        var h = Mx.Add(Mx.Scale(F(sb), q1), Mx.Scale(a, q2));
                        full = Mx.Inertia(h);
                        onK = Mx.Inertia(Sub(h, g.CompactIdx));
                        onP = g.NonCompactIdx.Count == 0 ? (0, 0, 0) : Mx.Inertia(Sub(h, g.NonCompactIdx));
                        foreach (int i in g.CompactIdx) foreach (int j in g.NonCompactIdx) blockOk &= h[i, j].IsZero;
                        seen.Add($"{I3(full)}{I3(onK)}{I3(onP)}");
                    }
                    bool uniform = seen.Count == 1;
                    uniformOk &= uniform;
                    bool localMin = full.neg == 0 && full.zero == orbitDim;
                    bool tachyonFree = onK.neg == 0 && onP.pos == 0 && full.zero == orbitDim;
                    everMin |= localMin; everTf |= tachyonFree;
                    int smu = -eps * sd;
                    regions.Add(new RegionResult(sb > 0 ? "b>0" : "b<0", smu > 0 ? "mu2>0" : "mu2<0",
                        $"{2 * k}a+b {(sd > 0 ? ">" : "<")} 0", samples.Count, uniform, I3(full), I3(onK), I3(onP), localMin, tachyonFree,
                        $"V = -{k} mu2^2 / (2({2 * k}a+b))"));
                }
            results.Add(new OrbitResult(label, info.type, k, stab.Count, stabK, derived, centre, StabName(g, info.type, info.r, info.s, info.k), orbitDim,
                ell ? $"mu2/({2 * k}a+b) > 0, theta^2 = mu2/(2({2 * k}a+b))" : $"mu2/({2 * k}a+b) < 0, lambda^2 = -mu2/(2({2 * k}a+b))",
                I3(wInertia), radial, regions, everMin, everTf));
        }
        rep.Check($"{tag}-stabilisers-and-hessians", structureOk && kernelOk && blockOk,
            $"{g.Name}: stabiliser dimensions and compact parts match u(r,s)+so(p-2r,q-2s) / gl(k,R)+so(p-k,q-k) for all {results.Count} orbit types: {structureOk}; orbit tangent in the Hessian kernel: {kernelOk}; Hessian block-diagonal across compact/non-compact directions: {blockOk}; inertia uniform over the sampled a-grid within each sign region: {uniformOk}");
        return results;
    }

    public static void Run(Report rep)
    {
        // ---- formula validation on explicit rational points ----
        var g64 = new So(6, 4);
        var g10 = new So(10, 0);
        bool formulaOk = true;
        var rng = new Random(639);
        Fr[,] RandomElement(So g)
        {
            var c = g.Basis.Select(_ => (Fr)rng.Next(-2, 3)).ToArray();
            return Mx.Combo(g.Basis, c);
        }
        foreach (var (g, phi0, eps, k) in new[] { (g64, g64.Elliptic(3, 2), -1, 5), (g64, g64.Hyperbolic(2), 1, 2), (g64, g64.Elliptic(1, 1), -1, 2), (g10, g10.Elliptic(2, 0), -1, 2) })
        {
            Fr a = F(1, 3), b = F(-2, 5);
            // s = 1: mu2 = -eps * 2 (2ak + b)
            var mu2 = F(-2 * eps) * (F(2 * k) * a + b);
            formulaOk &= Mx.IsZero(Gradient(mu2, a, b, phi0));
            var (q1, q2) = HessianForms(g, phi0, eps);
            var h = Mx.Add(Mx.Scale(b, q1), Mx.Scale(a, q2));
            for (int trial = 0; trial < 4; trial++)
            {
                var x = RandomElement(g);
                var x2 = Mx.Mul(x, x);
                var lhs = (Potential(mu2, a, b, Mx.Add(phi0, x)) + Potential(mu2, a, b, Mx.Sub(phi0, x)) - F(2) * Potential(mu2, a, b, phi0)) / F(2)
                          - a * Mx.Tr(x2) * Mx.Tr(x2) - b * TrMul(x2, x2);
                var c = g.Coords(x);
                formulaOk &= lhs == Dot(c, MulVec(h, c));
            }
        }
        // gradient formula at a non-critical point: [V(P+X) - V(P-X)]/2 = tr(grad X) + cubic
        for (int trial = 0; trial < 4; trial++)
        {
            Fr mu2 = F(3, 2), a = F(-1, 4), b = F(2, 3);
            var p = RandomElement(g64); var x = RandomElement(g64);
            var x2 = Mx.Mul(x, x);
            var cubic = F(4) * a * Mx.Tr(x2) * TrMul(p, x) + F(4) * b * TrMul(p, Mx.Mul(x2, x));
            var lhs = (Potential(mu2, a, b, Mx.Add(p, x)) - Potential(mu2, a, b, Mx.Sub(p, x))) / F(2) - cubic;
            formulaOk &= lhs == TrMul(Gradient(mu2, a, b, p), x);
        }
        rep.Check("b1-gradient-and-hessian-formulas-exact", formulaOk,
            "dV = tr(((2 mu2 + 4a tr Phi^2) Phi + 4b Phi^3) X) and (1/2)Hess/s = b Q1 + a Q2 reproduce the exact polynomial V(Phi +/- X) on random integer elements at critical and non-critical points (so(6,4) and so(10))");

        // ---- control: so(10) ----
        var ctl = Analyse(g10, rep, "b1-control-so10");
        var ctlDims = ctl.Select(o => o.StabiliserDimension).ToArray();
        OrbitResult Orb(List<OrbitResult> l, string label) => l.Single(o => o.Label == label);
        RegionResult? Reg(OrbitResult o, string sb, string smu) => o.Regions.SingleOrDefault(r => r.SignB == sb && r.SignMu2 == smu);
        bool u5MinPos = Reg(Orb(ctl, "E(5,0)"), "b>0", "mu2>0")?.StrictLocalMinimumModuloGroup == true;
        bool u5SaddleNeg = Reg(Orb(ctl, "E(5,0)"), "b<0", "mu2>0")?.StrictLocalMinimumModuloGroup == false;
        bool so8MinNeg = Reg(Orb(ctl, "E(1,0)"), "b<0", "mu2>0")?.StrictLocalMinimumModuloGroup == true;
        bool so8SaddlePos = Reg(Orb(ctl, "E(1,0)"), "b>0", "mu2>0")?.StrictLocalMinimumModuloGroup == false;
        bool midSaddles = new[] { "E(2,0)", "E(3,0)", "E(4,0)" }.All(l => !Orb(ctl, l).EverLocalMinimum);
        // global minimum among critical values in the bounded region (2a+b > 0 and 10a+b > 0), mu2 = 1
        bool lowestOk = true;
        var lowestRows = new List<object>();
        foreach (var (a, b) in new[] { (F(1, 100), F(1)), (F(1), F(1)), (F(3), F(1)), (F(-1, 20), F(1)), (F(1), F(-1)), (F(3), F(-1)), (F(3, 5), F(-1)) })
        {
            bool bounded = (F(2) * a + b).Sign > 0 && (F(10) * a + b).Sign > 0;
            int bestK = 0; Fr best = Fr.Zero;
            for (int k = 1; k <= 5; k++)
            {
                var d = F(2 * k) * a + b;
                if (d.Sign <= 0) continue;
                var v = -F(k) / (F(2) * d);
                if (bestK == 0 || (v - best).Sign < 0) { bestK = k; best = v; }
            }
            lowestOk &= bounded && bestK == (b.Sign > 0 ? 5 : 1);
            lowestRows.Add(new { a = a.ToString(), b = b.ToString(), mu2 = "1", boundedBelow = bounded, lowestCriticalOrbit = $"E({bestK},0)", value = best.ToString() });
        }
        bool ctlOk = ctl.Count == 5 && ctlDims.SequenceEqual(new[] { 29, 19, 15, 17, 25 }) && u5MinPos && u5SaddleNeg && so8MinNeg && so8SaddlePos && midSaddles && lowestOk;
        rep.Check("b1-control-so10-textbook-pattern", ctlOk,
            $"so(10): critical orbit stabilisers u(1)+so(8), u(2)+so(6), u(3)+so(4), u(4)+so(2), u(5) with dimensions {string.Join(",", ctlDims)}; u(5) strict local minimum for b>0: {u5MinPos} and saddle for b<0: {u5SaddleNeg}; so(8)+so(2) strict local minimum for b<0: {so8MinNeg} and saddle for b>0: {so8SaddlePos}; k=2,3,4 never minima: {midSaddles}; lowest critical value in the bounded region is u(5) for b>0 and so(8)+so(2) for b<0: {lowestOk}");
        rep.Predict("P5", ctlOk, "so(10) control reproduces the textbook pattern");
        rep.Tables["b1ControlSo10"] = ctl;
        rep.Tables["b1ControlSo10LowestCriticalValue"] = lowestRows;

        // ---- so(6,4) ----
        var res = Analyse(g64, rep, "b1-so64");
        rep.Tables["b1So64CriticalOrbits"] = res;
        int nE = res.Count(o => o.Type == "elliptic"), nH = res.Count(o => o.Type == "hyperbolic");
        rep.Predict("P6", nE == 11 && nH == 4, $"so(6,4): {nE} elliptic and {nH} hyperbolic critical orbit types");

        // unboundedness
        var phiA = Mx.Add(Mx.Sub(g64.X(0, 1), g64.X(6, 7)), Mx.Add(g64.X(0, 6), g64.X(1, 7)));
        var phiB = Mx.Add(g64.X(0, 1), g64.X(2, 6));
        Fr T2(Fr[,] p) => Mx.Tr(Mx.Mul(p, p));
        Fr T4(Fr[,] p) { var p2 = Mx.Mul(p, p); return TrMul(p2, p2); }
        var nil = Mx.Add(g64.X(0, 1), g64.X(1, 6)); // e0-e1 rotation + e1-e6 boost: nilpotent
        var nil2 = Mx.Mul(nil, nil); var nil3 = Mx.Mul(nil2, nil);
        bool unb = T2(phiA).IsZero && T4(phiA).Sign < 0 && T2(phiB).IsZero && T4(phiB).Sign > 0 && Mx.IsZero(nil3) && !Mx.IsZero(nil);
        rep.Check("b2-potential-unbounded-below-on-so64", unb,
            $"so(6,4) contains A (rotation+boost quadruple, eigenvalues +-1+-i) with tr A^2 = {T2(phiA)}, tr A^4 = {T4(phiA)} and B (one rotation plane + one boost plane) with tr B^2 = {T2(phiB)}, tr B^4 = {T4(phiB)}: V(tA) = {T4(phiA)} b t^4 and V(tB) = {T4(phiB)} b t^4, so V is unbounded below for every a, every mu2 and every b != 0 (b>0 along A, b<0 along B); a nonzero nilpotent N (N^3 = 0) has V(tN) = 0 for all t, so V is never proper. For b = 0, V depends on tr Phi^2 only: bounded below iff a > 0, with critical set the 44-dimensional level set tr Phi^2 = -mu2/(2a), which selects no orbit");
        rep.Predict("P7", unb, "V unbounded below on so(6,4) for all b != 0");

        var e32 = Orb(res, "E(3,2)");
        var e32Regions = e32.Regions;
        bool e32Never = !e32.EverLocalMinimum;
        bool anyMin = res.Any(o => o.EverLocalMinimum);
        bool e32Hess = e32Regions.All(r => r.HessianInertia is "(13,12,20)" or "(12,13,20)");
        rep.Check("b2-compatible-complex-structure-orbit-is-a-saddle", e32.StabiliserDimension == 25 && e32.StabiliserCompactDimension == 13 && e32Never && e32Hess,
            $"E(3,2) (Phi = theta J, stabiliser u(3,2), orbit dimension {e32.OrbitDimension}) is critical iff mu2/(10a+b) > 0; transverse Hessian inertias by region: {string.Join("; ", e32Regions.Select(r => $"{r.SignB},{r.SignMu2}: {r.HessianInertia} [compact dirs {r.InertiaOnCompactDirections}, non-compact {r.InertiaOnNonCompactDirections}]"))}; never a local minimum: {e32Never}");
        rep.Predict("P8", e32Never && e32Hess && !anyMin, $"E(3,2) always has 12 or 13 negative transverse directions; critical orbits of so(6,4) that are local minima in some region: {(anyMin ? string.Join(",", res.Where(o => o.EverLocalMinimum).Select(o => o.Label)) : "none")}");
        var tf = e32Regions.Where(r => r.TachyonFreeRelativeToInvariantKineticForm).Select(r => $"{r.SignB},{r.SignMu2}").ToList();
        rep.Predict("P9", tf.Count == 1 && tf[0] == "b>0,mu2>0", $"E(3,2) tachyon-free relative to the invariant kinetic form in regions: {(tf.Count == 0 ? "none" : string.Join(" | ", tf))}");
        var tfAll = res.Where(o => o.EverGhostRelativeTachyonFree)
            .Select(o => new { orbit = o.Label, stabiliser = o.StabiliserAlgebra, regions = o.Regions.Where(r => r.TachyonFreeRelativeToInvariantKineticForm).Select(r => $"{r.SignB},{r.SignMu2},{r.Condition}").ToList() }).ToList();
        rep.Tables["b2So64Summary"] = new
        {
            criticalOrbitTypes = res.Count,
            localMinimaModuloGroup = res.Where(o => o.EverLocalMinimum).Select(o => o.Label).ToList(),
            zeroFieldHessian = "2 mu2 tr(X^2): indefinite (21 compact directions of one sign, 24 non-compact of the other) for either sign of mu2",
            unboundedBelow = "for every (a, b != 0, mu2)",
            tachyonFreeRelativeToInvariantKineticForm = tfAll,
            reading = "As a function, V has no local minimum on so(6,4) at all. Relative to the invariant kinetic form -tr((dPhi)^2), which is negative on the 24 non-compact directions, the E(3,2) orbit has mass-squared of one sign on all 25 transverse directions exactly when b>0 and mu2>0 (the same sign region in which u(5) is the minimum for compact so(10)), but 12 of those directions (plus 12 of the 20 orbit directions) carry negative kinetic norm, and the energy is unbounded below.",
        };

        // ---- input 2: alignment with a given compact reduction ----
        var j = g64.Elliptic(3, 2);
        var mAnti = Mx.Where(g64.Basis, x => Mx.Flat(Mx.Add(Mx.Mul(x, j), Mx.Mul(j, x))));
        Fr F2(Fr[,] x)
        {
            var c1 = Mx.Comm(x, j);
            var c2 = Mx.Comm(x, c1);
            return TrMul(c1, g64.Theta(c1)) + TrMul(c2, g64.Theta(j));
        }
        var quad = Mx.Zero(mAnti.Count);
        bool firstOrder = true;
        for (int i = 0; i < mAnti.Count; i++)
        {
            firstOrder &= TrMul(Mx.Comm(mAnti[i], j), g64.Theta(j)).IsZero;
            for (int k = i; k < mAnti.Count; k++)
            {
                var v = i == k ? F2(mAnti[i]) : (F2(Mx.Add(mAnti[i], mAnti[k])) - F2(mAnti[i]) - F2(mAnti[k])) / F(2);
                quad[i, k] = v; quad[k, i] = v;
            }
        }
        var alignInertia = Mx.Inertia(quad);
        // explicit boosted J: boost in the (e0,e6) plane with cosh = 5/4, sinh = 3/4
        var boost = Mx.Id(10);
        boost[0, 0] = F(5, 4); boost[6, 6] = F(5, 4); boost[0, 6] = F(3, 4); boost[6, 0] = F(3, 4);
        var jb = Mx.Mul(boost, Mx.Mul(j, Inverse(boost)));
        var fSplit = TrMul(j, g64.Theta(j));
        var fBoost = TrMul(jb, g64.Theta(jb));
        bool jbOk = Mx.Eq(Mx.Mul(jb, jb), Mx.Scale(-Fr.One, Mx.Id(10))) && Mx.Contains(g64.Basis, jb) && !Mx.Eq(g64.Theta(jb), jb);
        int jbCompactCentraliser = Mx.Centralizer(g64.Compact, new[] { jb }).Count;
        bool alignOk = mAnti.Count == 20 && firstOrder && alignInertia == (0, 12, 8) && fSplit == F(-10) && (fBoost - fSplit).Sign < 0 && jbOk;
        rep.Check("b2-compact-compatibility-not-automatic", alignOk,
            $"V is constant on the 20-dimensional orbit of J, which contains non-split J (explicit boost conjugate: J^2 = -1, in so(6,4), theta(J) != J, centraliser in so(6)+so(4) of dimension {jbCompactCentraliser} instead of 13); the cross-invariant f(J) = tr(J theta(J)) equals {fSplit} at split J and {fBoost} at the boosted J; at split J its first variation vanishes: {firstOrder} and its second variation on the 20 orbit directions has inertia {I3(alignInertia)}: split J are exactly the non-degenerate maxima of f (12 = 20 - 8 transverse directions)");
        rep.Predict("P10", alignOk, $"alignment functional inertia {I3(alignInertia)}, f(split) = {fSplit}, f(boosted) = {fBoost}");
        rep.Tables["b2Input2Alignment"] = new
        {
            automatic = false,
            everyCriticalJIsElliptic = "yes (proved: each J lies in some maximal compact subalgebra), but not in a given one",
            orbitDimension = 20, splitSubfamilyDimension = 8, misalignmentDirections = 12,
            crossInvariant = "f(J) = tr(J theta(J)) <= -10 with equality iff J is split (proved: f = -10 - 2 tr(J_p^2), tr(J_p^2) >= 0); second variation inertia " + I3(alignInertia),
            consequence = "A coupling -c tr(Phi theta(Phi)) with c > 0 between the J order parameter and whatever supplies theta aligns them at quadratic order (12 transverse directions lifted with one sign as a function); with c < 0 it drives J away from every split configuration without bound. The sign of c is an input.",
        };
    }
}
