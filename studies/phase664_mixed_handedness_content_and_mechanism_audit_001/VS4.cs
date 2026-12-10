using P662;

namespace P664;

/// <summary>Four-dimensional gamma matrices, chiral basis, metric (+,-,-,-). Same conventions as the exploration.</summary>
public static class G4
{
    public static readonly int[] Eta = { 1, -1, -1, -1 };
    public static readonly GQ[][,] Gu;      // gamma^mu
    public static readonly GQ[][,] Gl;      // gamma_mu
    public static readonly GQ[,] Id4 = LA.Id(4);
    public static readonly GQ[,] G5, PR, PL;
    public static readonly Poly[,] PSlash;  // p^mu gamma_mu with p^mu = (E,0,0,k)
    public static readonly int VE = Poly.Var("E"), Vk = Poly.Var("k");
    public static readonly Poly[] PUp;      // p^mu
    public static readonly Poly[] PLow;     // p_mu

    static G4()
    {
        GQ o = GQ.One, z = GQ.Zero, i = GQ.I;
        var s0 = new GQ[,] { { o, z }, { z, o } };
        var s1 = new GQ[,] { { z, o }, { o, z } };
        var s2 = new GQ[,] { { z, -i }, { i, z } };
        var s3 = new GQ[,] { { o, z }, { z, -o } };
        GQ[,] Blk(GQ[,] b, GQ[,] c)
        {
            var m = LA.Zero(4, 4);
            for (int r = 0; r < 2; r++) for (int cc = 0; cc < 2; cc++) { m[r, 2 + cc] = b[r, cc]; m[2 + r, cc] = c[r, cc]; }
            return m;
        }
        Gu = new[] { Blk(s0, s0), Blk(s1, LA.Scale(s1, -o)), Blk(s2, LA.Scale(s2, -o)), Blk(s3, LA.Scale(s3, -o)) };
        Gl = Enumerable.Range(0, 4).Select(m => LA.Scale(Gu[m], Eta[m])).ToArray();
        G5 = LA.Scale(LA.Mul(LA.Mul(Gu[0], Gu[1]), LA.Mul(Gu[2], Gu[3])), i);
        var half = new GQ(new Q(1, 2), Q.Zero);
        PR = LA.Scale(LA.Add(Id4, G5), half);
        PL = LA.Scale(LA.Sub(Id4, G5), half);
        PUp = new[] { Poly.X(VE), Poly.Zero, Poly.Zero, Poly.X(Vk) };
        PLow = Enumerable.Range(0, 4).Select(m => PUp[m].Scale(Eta[m])).ToArray();
        PSlash = PM.Zero(4, 4);
        for (int m = 0; m < 4; m++) PSlash = PM.Add(PSlash, PM.Scale(PM.From(Gl[m]), PUp[m]));
    }

    /// <summary>Antisymmetrised gamma^{m n r}.</summary>
    public static GQ[,] Gam3(int m, int n, int r)
    {
        var tot = LA.Zero(4, 4);
        (int, int, int, int)[] perms = { (m, n, r, 1), (n, r, m, 1), (r, m, n, 1), (n, m, r, -1), (m, r, n, -1), (r, n, m, -1) };
        foreach (var (a, b, c, sg) in perms) tot = LA.Add(tot, LA.Scale(LA.Mul(LA.Mul(Gu[a], Gu[b]), Gu[c]), sg));
        return LA.Scale(tot, new GQ(new Q(1, 6), Q.Zero));
    }
    /// <summary>gamma^{m n} = (gamma^m gamma^n - gamma^n gamma^m)/2.</summary>
    public static GQ[,] Gam2(int m, int n) => LA.Scale(LA.Sub(LA.Mul(Gu[m], Gu[n]), LA.Mul(Gu[n], Gu[m])), new GQ(new Q(1, 2), Q.Zero));
    /// <summary>gamma^{m n r} p_n.</summary>
    public static Poly[,] M3(int m, int r)
    {
        var tot = PM.Zero(4, 4);
        for (int n = 0; n < 4; n++) if (!PLow[n].IsZero) tot = PM.Add(tot, PM.Scale(PM.From(Gam3(m, n, r)), PLow[n]));
        return tot;
    }
    /// <summary>gamma^{m n} p_n.</summary>
    public static Poly[,] M2(int m)
    {
        var tot = PM.Zero(4, 4);
        for (int n = 0; n < 4; n++) if (!PLow[n].IsZero) tot = PM.Add(tot, PM.Scale(PM.From(Gam2(m, n)), PLow[n]));
        return tot;
    }
}

/// <summary>Quadratic form of a vector-spinor Psi_mu (16 components, lower index) plus extra 4-spinors, at momentum (E,0,0,k).</summary>
public sealed class Sys
{
    public readonly int NExtra, N;
    public Poly[,] K;
    public int Absent;
    public Sys(int nextra) { NExtra = nextra; N = 16 + 4 * nextra; K = PM.Zero(N, N); }

    public Poly[,] Psi(int mu, GQ[,] p)
    {
        var x = PM.Zero(4, N);
        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) x[i, 4 * mu + j] = p[i, j];
        return x;
    }
    public Poly[,] Ex(int e, GQ[,] p)
    {
        var x = PM.Zero(4, N);
        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) x[i, 16 + 4 * e + j] = p[i, j];
        return x;
    }
    /// <summary>gamma^mu P Psi_mu.</summary>
    public Poly[,] Tr(GQ[,] p)
    {
        var x = PM.Zero(4, N);
        for (int m = 0; m < 4; m++) x = PM.Add(x, PM.Mul(PM.From(G4.Gu[m]), Psi(m, p)));
        return x;
    }
    /// <summary>psi_mu - gamma_mu gamma.psi / 4.</summary>
    public Poly[,] Hat(int mu, GQ[,] p) => PM.Sub(Psi(mu, p), PM.Scale(PM.Mul(PM.From(G4.Gl[mu]), Tr(p)), new Q(1, 4)));
    /// <summary>p^mu psi(hat)_mu.</summary>
    public Poly[,] Div(GQ[,] p, bool hat = true)
    {
        var x = PM.Zero(4, N);
        for (int m = 0; m < 4; m++) if (!G4.PUp[m].IsZero) x = PM.Add(x, PM.Scale(hat ? Hat(m, p) : Psi(m, p), G4.PUp[m]));
        return x;
    }
    private Poly[,] Word(Poly[,] x, Poly[,] mid, Poly[,] y) => PM.Mul(PM.Dagger(x), PM.Mul(PM.Mul(PM.From(G4.Gu[0]), mid), y));
    /// <summary>c Xbar Mid Y + h.c.</summary>
    public void Add(Poly c, Poly[,] x, Poly[,] mid, Poly[,] y)
    {
        if (c.IsZero) return;
        var w = PM.Scale(Word(x, mid, y), c);
        K = PM.Add(K, PM.Add(w, PM.Dagger(w)));
    }
    public void Add(Poly c, Poly[,] x, GQ[,] mid, Poly[,] y) => Add(c, x, PM.From(mid), y);
    /// <summary>c Xbar Mid Y for a word that is already Hermitian (checked) and a real coefficient.</summary>
    public void AddReal(Poly c, Poly[,] x, Poly[,] mid, Poly[,] y)
    {
        if (c.IsZero) return;
        var w = Word(x, mid, y);
        if (!PM.Same(w, PM.Dagger(w))) throw new InvalidOperationException("word not Hermitian");
        if (!c.Conj().Same(c)) throw new InvalidOperationException("coefficient not real");
        K = PM.Add(K, PM.Scale(w, c));
    }
    /// <summary>c sum_mu eta^{mu mu} psibar^P_mu Mid psi^Q_mu (+ h.c. when P differs from Q).</summary>
    public void VV(Poly c, GQ[,] p, GQ[,] q, Poly[,] mid, bool hat = true)
    {
        for (int m = 0; m < 4; m++)
        {
            var fp = hat ? Hat(m, p) : Psi(m, p);
            var fq = hat ? Hat(m, q) : Psi(m, q);
            if (ReferenceEquals(p, q)) AddReal(c.Scale(G4.Eta[m]), fp, mid, fq);
            else Add(c.Scale(G4.Eta[m]), fp, mid, fq);
        }
    }
    public void VV(Poly c, GQ[,] p, GQ[,] q, GQ[,] mid, bool hat = true) => VV(c, p, q, PM.From(mid), hat);
    public bool IsHermitian => PM.Same(K, PM.Dagger(K));

    public static readonly string[] Hels = { "3/2", "1/2", "-1/2", "-3/2" };

    /// <summary>Explicit helicity basis (rotation about the momentum axis); columns as sparse lists.</summary>
    public List<List<(int Idx, GQ C)>> HelBasis(string h)
    {
        var cols = new List<List<(int, GQ)>>();
        void Unit(int idx) => cols.Add(new List<(int, GQ)> { (idx, GQ.One) });
        void Circ(int s, bool plus) => cols.Add(new List<(int, GQ)> { (4 * 1 + s, GQ.One), (4 * 2 + s, plus ? GQ.I : -GQ.I) });
        switch (h)
        {
            case "3/2": Circ(0, true); Circ(2, true); break;
            case "-3/2": Circ(1, false); Circ(3, false); break;
            case "1/2":
                Unit(0); Unit(2); Unit(12); Unit(14); Circ(1, true); Circ(3, true);
                for (int e = 0; e < NExtra; e++) { Unit(16 + 4 * e); Unit(16 + 4 * e + 2); }
                break;
            default:
                Unit(1); Unit(3); Unit(13); Unit(15); Circ(0, false); Circ(2, false);
                for (int e = 0; e < NExtra; e++) { Unit(16 + 4 * e + 1); Unit(16 + 4 * e + 3); }
                break;
        }
        return cols;
    }

    private Poly Sandwich(List<(int Idx, GQ C)> l, List<(int Idx, GQ C)> r)
    {
        var s = Poly.Zero;
        foreach (var (i, ci) in l)
            foreach (var (j, cj) in r)
                if (!K[i, j].IsZero) s += K[i, j].Scale(ci.Conj * cj);
        return s;
    }

    /// <summary>Helicity blocks; identically absent field combinations (zero rows, constant null vectors) are removed.
    /// Also returns, per block, the surviving basis as columns over the original components.</summary>
    public Dictionary<string, Poly[,]> Blocks(Dictionary<string, GQ[,]>? basisOut = null)
    {
        if (!IsHermitian) throw new InvalidOperationException("K not Hermitian");
        var bases = Hels.ToDictionary(h => h, HelBasis);
        // rotation invariance: no entries between different helicities
        foreach (var h1 in Hels)
            foreach (var h2 in Hels)
            {
                if (h1 == h2) continue;
                foreach (var l in bases[h1]) foreach (var r in bases[h2]) if (!Sandwich(l, r).IsZero) throw new InvalidOperationException("not rotation invariant");
            }
        var outp = new Dictionary<string, Poly[,]>();
        Absent = 0;
        foreach (var h in Hels)
        {
            var b = bases[h];
            int m = b.Count;
            var kb = new Poly[m, m];
            for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) kb[i, j] = Sandwich(b[i], b[j]);
            var keep = Enumerable.Range(0, m).Where(i => Enumerable.Range(0, m).Any(j => !kb[i, j].IsZero)).ToList();
            if (keep.Count == 0) continue;
            var kr = new Poly[keep.Count, keep.Count];
            for (int i = 0; i < keep.Count; i++) for (int j = 0; j < keep.Count; j++) kr[i, j] = kb[keep[i], keep[j]];
            // basis columns over original components
            var vb = LA.Zero(N, keep.Count);
            for (int c = 0; c < keep.Count; c++) foreach (var (idx, co) in b[keep[c]]) vb[idx, c] = co;
            // constant null vectors: K n = 0 identically (coefficient matrix of every monomial kills n)
            int mm = keep.Count;
            var monos = new Dictionary<UInt128, GQ[,]>();
            for (int i = 0; i < mm; i++)
                for (int j = 0; j < mm; j++)
                    foreach (var (key, c) in kr[i, j].Terms)
                    {
                        if (!monos.TryGetValue(key, out var mat)) monos[key] = mat = LA.Zero(mm, mm);
                        mat[i, j] = c;
                    }
            var stack = LA.VStack(monos.OrderBy(kv => kv.Key).Select(kv => kv.Value).ToArray());
            var ns = LA.NullSpace(stack);
            if (ns.GetLength(1) > 0)
            {
                Absent += ns.GetLength(1);
                if (ns.GetLength(1) == mm) continue;
                var w = LA.NullSpace(LA.Dagger(ns));
                var wp = PM.From(w);
                kr = PM.Mul(PM.Dagger(wp), PM.Mul(kr, wp));
                vb = LA.Mul(vb, w);
            }
            outp[h] = kr;
            if (basisOut != null) basisOut[h] = vb;
        }
        return outp;
    }

    /// <summary>K at numeric (E,k) with identically vanishing rows and columns removed.</summary>
    public GQ[,] ReducedAt(Q e, Q k)
    {
        var kn = PM.Map(K, p => p.Subs(G4.VE, e).Subs(G4.Vk, k));
        var keep = Enumerable.Range(0, N).Where(i => Enumerable.Range(0, N).Any(j => !K[i, j].IsZero)).ToList();
        var m = LA.Zero(keep.Count, keep.Count);
        for (int i = 0; i < keep.Count; i++) for (int j = 0; j < keep.Count; j++) m[i, j] = kn[keep[i], keep[j]].ConstValue;
        return m;
    }
    /// <summary>Rank deficiency of the reduced pencil at one off-shell point (an upper bound for the generic deficiency).</summary>
    public int GaugeRank(int e = 7, int k = 3)
    {
        var m = ReducedAt(e, k);
        return m.GetLength(0) - LA.Rank(m);
    }
}

public sealed class BlockInfo
{
    public string Hel = "";
    public int Dim, Deg = -1, MultMinusK, MultPlusK, MassiveReal, Other, MaxMult;
    public bool Regular, AllReal, NoTachyon, Semisimple, Positive, Healthy, OnlyExpectedRoots;
    public (int Pos, int Neg, int Zero) GramMinusK, GramPlusK;
    public int KerMinusK, KerPlusK;
    public bool? KernelMethodHealthy;   // exploration's criterion, available when all roots are rational and known
    public string Mode = "";
    public string Det = "";
}

public sealed class Content
{
    public bool Healthy = true, Regular = true;
    public int Massive, Massless, Other, Dim;
    public int LType, RType;            // massless roots by handedness (helicity +1/2 block: E=-k is L-type, E=+k is R-type)
    public List<BlockInfo> Blocks = new();
    public BlockInfo Half => Blocks.First(b => b.Hel == "1/2");
    public string Modes => string.Join("|", Blocks.Where(b => !b.Healthy).Select(b => $"{b.Hel}:{b.Mode}"));
    public override string ToString() => $"healthy={Healthy} regular={Regular} massive={Massive} massless={Massless} other={Other} comps={Dim}";
}

public static class Health
{
    private static GQ[,] At(GQ[,] a, GQ[,] b, Q e)
    {
        int n = a.GetLength(0);
        var m = new GQ[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = a[i, j].IsZero ? b[i, j] : a[i, j] * e + b[i, j];
        return m;
    }
    private static GQ[,]? Inverse(GQ[,] m)
    {
        int n = m.GetLength(0);
        var aug = LA.HStack(m, LA.Id(n));
        var (r, piv) = LA.Rref(aug);
        if (piv.Count < n || piv[n - 1] != n - 1) return null;
        var inv = new GQ[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) inv[i, j] = r[i, n + j];
        return inv;
    }
    private static Q[][] LagrangeBasis(Q[] xs)
    {
        int n = xs.Length;
        var res = new Q[n][];
        for (int j = 0; j < n; j++)
        {
            Q[] p = { Q.One };
            Q den = Q.One;
            for (int i = 0; i < n; i++)
            {
                if (i == j) continue;
                p = UP.Mul(p, new[] { -xs[i], Q.One });
                den *= xs[j] - xs[i];
            }
            var full = new Q[n];
            for (int i = 0; i < n; i++) full[i] = (i < p.Length ? p[i] : Q.Zero) / den;
            res[j] = full;
        }
        return res;
    }
    private static IEnumerable<Q> Nodes()
    {
        yield return 0;
        for (int i = 1; ; i++) { yield return i; yield return -i; }
    }

    /// <summary>Split a block with polynomial entries (in E,k only) into the pencil A E + B at numeric k.</summary>
    public static (GQ[,] A, GQ[,] B) Pencil(Poly[,] kb, Q k)
    {
        int n = kb.GetLength(0);
        var a = LA.Zero(n, n); var b = LA.Zero(n, n);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                var p = kb[i, j].Subs(G4.Vk, k);
                var cs = p.CoeffsIn(G4.VE);
                if (cs.Length > 2) throw new InvalidOperationException("not a pencil");
                if (!cs[0].IsConst || (cs.Length > 1 && !cs[1].IsConst)) throw new InvalidOperationException("free parameters left");
                b[i, j] = cs[0].ConstValue;
                if (cs.Length > 1) a[i, j] = cs[1].ConstValue;
            }
        return (a, b);
    }

    private static Q[] MulConjReal(GQ[] a, GQ[] b)
    {
        // real part of a(E) * conj-coefficients(b)(E)
        var r = new Q[a.Length + b.Length - 1];
        for (int i = 0; i < r.Length; i++) r[i] = Q.Zero;
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i].IsZero) continue;
            for (int j = 0; j < b.Length; j++) r[i + j] += a[i].Re * b[j].Re + a[i].Im * b[j].Im;
        }
        return UP.Trim(r);
    }

    /// <summary>Exact health analysis of the Hermitian pencil A E + B at momentum k. m2: expected mass-squared of the massive poles (for bookkeeping).</summary>
    public static BlockInfo Analyse(GQ[,] a, GQ[,] b, Q k, Q? m2 = null, Q? eM = null)
    {
        int n = a.GetLength(0);
        var info = new BlockInfo { Dim = n };
        if (!LA.IsHermitian(a) || !LA.IsHermitian(b)) throw new InvalidOperationException("pencil not Hermitian");
        // determinant by exact interpolation (degree <= n)
        var xs = new List<Q>(); var ys = new List<Q>();
        var invNodes = new List<Q>(); var adjs = new List<GQ[,]>();
        foreach (var e in Nodes())
        {
            bool needDet = xs.Count < n + 1, needAdj = invNodes.Count < n;
            if (!needDet && !needAdj) break;
            if (xs.Count >= n + 1 && ys.All(y => y.IsZero)) break;
            var m = At(a, b, e);
            var d = LA.Det(m);
            if (!d.IsReal) throw new InvalidOperationException("determinant not real");
            if (needDet) { xs.Add(e); ys.Add(d.Re); }
            if (needAdj && !d.IsZero)
            {
                var inv = Inverse(m) ?? throw new InvalidOperationException("inverse");
                invNodes.Add(e); adjs.Add(LA.Scale(inv, d));
            }
        }
        var lb = LagrangeBasis(xs.ToArray());
        Q[] det = Array.Empty<Q>();
        for (int j = 0; j < xs.Count; j++) det = UP.Add(det, UP.Scale(lb[j], ys[j]));
        info.Det = UP.Str(det);
        if (det.Length == 0) { info.Regular = false; info.Mode = "singular"; return info; }
        info.Regular = true; info.Deg = det.Length - 1;
        // expected-root bookkeeping
        {
            var rest = det;
            foreach (var x in new[] { k, -k }) { Q[] lin = { -x, Q.One }; while (rest.Length > 1 && UP.Eval(rest, x).IsZero) rest = UP.DivRem(rest, lin).Quo; }
            if (m2 is Q mm)
            {
                Q[] quad = { -(k * k + mm), Q.Zero, Q.One };
                while (rest.Length > 2) { var (q, r) = UP.DivRem(rest, quad); if (r.Length != 0) break; rest = q; }
            }
            info.OnlyExpectedRoots = rest.Length == 1;
        }
        info.MultMinusK = UP.Mult(det, -k); info.MultPlusK = UP.Mult(det, k);
        // kernel and Gram at the massless points
        foreach (bool plus in new[] { false, true })
        {
            if ((plus ? info.MultPlusK : info.MultMinusK) == 0) continue;
            var ns = LA.NullSpace(At(a, b, plus ? k : -k));
            var g = LA.Mul(LA.Dagger(ns), a, ns);
            if (plus) { info.KerPlusK = ns.GetLength(1); info.GramPlusK = LA.Inertia(g); }
            else { info.KerMinusK = ns.GetLength(1); info.GramMinusK = LA.Inertia(g); }
        }
        if (info.Deg == 0) { info.AllReal = info.NoTachyon = info.Semisimple = info.Positive = info.Healthy = true; info.KernelMethodHealthy = true; return info; }
        var yun = UP.Yun(det);
        Q[] dred = { Q.One }, gpoly = { Q.One };
        int nonReal = 0, inside = 0;
        foreach (var (f, mult) in yun)
        {
            info.MaxMult = System.Math.Max(info.MaxMult, mult);
            dred = UP.Mul(dred, f); gpoly = UP.Mul(gpoly, UP.Pow(f, mult - 1));
            int nr = UP.RealRoots(f);
            int atK = (UP.Eval(f, k).IsZero ? 1 : 0) + (UP.Eval(f, -k).IsZero ? 1 : 0);
            var f2 = f;
            foreach (var x in new[] { k, -k }) if (UP.Eval(f2, x).IsZero) f2 = UP.DivRem(f2, new[] { -x, Q.One }).Quo;
            int ins = UP.RealRootsIn(f2, -k, k);
            nonReal += (f.Length - 1) - nr; inside += ins;
            info.MassiveReal += mult * (nr - ins - atK);
            info.Other += mult * ((f.Length - 1) - nr + ins);
        }
        info.AllReal = nonReal == 0; info.NoTachyon = inside == 0;
        // adjugate entries by interpolation (degree <= n-1)
        var lba = LagrangeBasis(invNodes.ToArray());
        var adj = new GQ[n, n][];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                var p = new GQ[n];
                for (int t = 0; t < n; t++) p[t] = GQ.Zero;
                for (int s = 0; s < n; s++)
                {
                    var v = adjs[s][i, j];
                    if (v.IsZero) continue;
                    for (int t = 0; t < n; t++) if (!lba[s][t].IsZero) p[t] += v * (GQ)lba[s][t];
                }
                adj[i, j] = p;
            }
        // simple poles: adj divisible by gpoly
        var rr = new GQ[n, n][];
        info.Semisimple = true;
        for (int i = 0; i < n && info.Semisimple; i++)
            for (int j = 0; j < n; j++)
            {
                var re = UP.DivRem(adj[i, j].Select(x => x.Re).ToArray(), gpoly);
                var im = UP.DivRem(adj[i, j].Select(x => x.Im).ToArray(), gpoly);
                if (re.Rem.Length != 0 || im.Rem.Length != 0) { info.Semisimple = false; break; }
                int len = System.Math.Max(re.Quo.Length, im.Quo.Length);
                rr[i, j] = Enumerable.Range(0, len).Select(t => new GQ(t < re.Quo.Length ? re.Quo[t] : Q.Zero, t < im.Quo.Length ? im.Quo[t] : Q.Zero)).ToArray();
            }
        // positivity of all residues: elementary symmetric functions of R(E0)/dredFull'(E0) are >= 0 at every root
        info.Positive = false;
        if (info.Semisimple && info.AllReal)
        {
            var dredFull = UP.Scale(dred, det[^1]);
            var dp = UP.Deriv(dredFull);
            int nroots = dred.Length - 1;
            // power sums p_j = tr R^j
            var pows = new List<Q[]>();
            GQ[,][]? cur = null;
            for (int j = 1; j <= info.MaxMult; j++)
            {
                if (j == 1)
                {
                    Q[] tr = Array.Empty<Q>();
                    for (int i = 0; i < n; i++)
                    {
                        if (rr[i, i].Any(x => !x.IsReal)) throw new InvalidOperationException("residue numerator not Hermitian");
                        tr = UP.Add(tr, rr[i, i].Select(x => x.Re).ToArray());
                    }
                    pows.Add(tr);
                }
                else if (j == 2)
                {
                    Q[] s = Array.Empty<Q>();
                    for (int i = 0; i < n; i++) for (int l = 0; l < n; l++) if (rr[i, l].Length > 0) s = UP.Add(s, MulConjReal(rr[i, l], rr[i, l]));
                    pows.Add(s);
                }
                else
                {
                    cur = MatMul(cur ?? rr, rr, n);
                    // tr(R^j) = sum_{i,l} (R^{j-1})_{il} R_{li} ; R_{li} = conj-coefficients of R_{il}
                    Q[] s = Array.Empty<Q>();
                    for (int i = 0; i < n; i++) for (int l = 0; l < n; l++) if (cur[i, l].Length > 0 && rr[i, l].Length > 0) s = UP.Add(s, MulConjReal(cur[i, l], rr[i, l]));
                    pows.Add(s);
                }
            }
            // Newton identities
            var es = new List<Q[]> { new[] { Q.One } };
            for (int j = 1; j <= info.MaxMult; j++)
            {
                Q[] s = Array.Empty<Q>();
                for (int i = 1; i <= j; i++)
                {
                    var t = UP.Mul(es[j - i], pows[i - 1]);
                    s = (i % 2 == 1) ? UP.Add(s, t) : UP.Sub(s, t);
                }
                es.Add(UP.Scale(s, new Q(1, j)));
            }
            info.Positive = true;
            for (int j = 1; j <= info.MaxMult; j++)
            {
                var sj = UP.Mul(es[j], UP.Pow(dp, j));
                sj = UP.DivRem(sj, dred).Rem;
                int zero = sj.Length == 0 ? nroots : UP.Gcd(dred, sj).Length - 1;
                int tq = sj.Length == 0 ? 0 : UP.Tarski(dred, sj);
                int neg = (nroots - zero - tq) / 2;
                if (neg > 0) info.Positive = false;
            }
        }
        info.Healthy = info.Regular && info.AllReal && info.NoTachyon && info.Semisimple && info.Positive;
        info.Mode = info.Healthy ? "healthy" : string.Join(",", new[] { info.AllReal ? null : "complex-roots", info.NoTachyon ? null : "tachyonic", info.Semisimple ? null : "non-diagonalisable", (info.Semisimple && info.AllReal && !info.Positive) ? "negative-norm" : null }.Where(x => x != null));
        // second method (the exploration's): kernel dimension and Gram at every root, when all roots are rational and known
        if (info.OnlyExpectedRoots && (info.MassiveReal == 0 || eM is not null))
        {
            bool ok = true;
            var roots = new List<Q> { k, -k };
            if (eM is Q em) { roots.Add(em); roots.Add(-em); }
            foreach (var x in roots)
            {
                int mult = UP.Mult(det, x);
                if (mult == 0) continue;
                var ns = LA.NullSpace(At(a, b, x));
                if (ns.GetLength(1) != mult) { ok = false; continue; }
                var (pos, neg, zer) = LA.Inertia(LA.Mul(LA.Dagger(ns), a, ns));
                if (neg > 0 || zer > 0) ok = false;
            }
            info.KernelMethodHealthy = ok;
        }
        return info;
    }

    private static GQ[,][] MatMul(GQ[,][] x, GQ[,][] y, int n)
    {
        var r = new GQ[n, n][];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                var acc = new List<GQ>();
                for (int l = 0; l < n; l++)
                {
                    var p = x[i, l]; var q = y[l, j];
                    if (p.Length == 0 || q.Length == 0) continue;
                    while (acc.Count < p.Length + q.Length - 1) acc.Add(GQ.Zero);
                    for (int s = 0; s < p.Length; s++) { if (p[s].IsZero) continue; for (int t = 0; t < q.Length; t++) acc[s + t] += p[s] * q[t]; }
                }
                r[i, j] = acc.ToArray();
            }
        return r;
    }

    public static Content Analyse(Sys s, Q k, Q? m2 = null, Q? eM = null)
    {
        var c = new Content();
        var blocks = s.Blocks();
        foreach (var h in Sys.Hels)
        {
            if (!blocks.TryGetValue(h, out var kb)) continue;
            var (a, b) = Pencil(kb, k);
            var info = Analyse(a, b, k, m2, eM);
            info.Hel = h;
            c.Blocks.Add(info);
            c.Healthy &= info.Healthy; c.Regular &= info.Regular; c.Dim += info.Dim;
            c.Massless += info.MultMinusK + info.MultPlusK; c.Massive += info.MassiveReal; c.Other += info.Other;
            if (h == "1/2") { c.LType = info.MultMinusK; c.RType = info.MultPlusK; }
        }
        return c;
    }
}

/// <summary>Model builders: exact ports of the exploration's b3_lib.build, lib4.rs14 / w1, d4_c1c2.M1 / M2, d4_draft and d4_c4 models.</summary>
public static class Models
{
    private static readonly GQ[,] PR = G4.PR, PL = G4.PL, I4 = G4.Id4;
    private static Poly Qp(int n, int d) => new Q(n, d);

    /// <summary>Fields Psi_mu; extras are L Weyl. Phi = (lambda = gamma.psi^R, extra0, extra1, ...).</summary>
    public static Sys Build(Poly aR, Poly[] bR, Poly[,] aRm, Poly aL, Poly bL, Poly alL, Poly mu1, Poly[] m, int nextra = 2, bool traceL = true)
    {
        var s = new Sys(nextra);
        int n = nextra + 1;
        var phi = new List<Poly[,]> { s.Tr(PR) };
        for (int i = 0; i < nextra; i++) phi.Add(s.Ex(i, PL));
        s.VV(aR, PR, PR, G4.PSlash);
        for (int i = 0; i < n; i++)
        {
            s.Add(bR[i], phi[i], I4, s.Div(PR));
            for (int j = i; j < n; j++)
            {
                if (aRm[i, j].IsZero) continue;
                if (i == j) s.AddReal(aRm[i, i], phi[i], G4.PSlash, phi[i]);
                else s.Add(aRm[i, j], phi[i], G4.PSlash, phi[j]);
            }
        }
        s.VV(aL, PL, PL, G4.PSlash);
        if (traceL)
        {
            var lp = s.Tr(PL);
            s.Add(bL, lp, I4, s.Div(PL));
            s.AddReal(alL, lp, G4.PSlash, lp);
            for (int i = 0; i < n; i++) s.Add(m[i], lp, I4, phi[i]);
        }
        s.VV(mu1, PL, PR, I4);
        return s;
    }

    public static Poly[,] Diag(params Poly[] d)
    {
        var m = PM.Zero(d.Length, d.Length);
        for (int i = 0; i < d.Length; i++) m[i, i] = d[i];
        return m;
    }

    /// <summary>Control: -psibar_mu gamma^{mu nu rho} p_nu psi_rho + M psibar_mu gamma^{mu nu} psi_nu, with optional redefinition psi_mu -> psi_mu + shift gamma_mu gamma.psi.</summary>
    public static Sys Baseline(Poly mv, Q shift, int sign = -1)
    {
        var s = new Sys(0);
        Poly[,] Fld(int mu) => PM.Add(s.Psi(mu, I4), PM.Scale(PM.Mul(PM.From(G4.Gl[mu]), s.Tr(I4)), shift));
        var g0 = PM.From(G4.Gu[0]);
        for (int m = 0; m < 4; m++)
            for (int r = 0; r < 4; r++)
            {
                var w = PM.Mul(PM.Dagger(Fld(m)), PM.Mul(PM.Mul(g0, G4.M3(m, r)), Fld(r)));
                s.K = PM.Add(s.K, PM.Scale(w, sign));
                var w2 = PM.Mul(PM.Dagger(Fld(m)), PM.Mul(PM.Mul(g0, PM.From(G4.Gam2(m, r))), Fld(r)));
                s.K = PM.Add(s.K, PM.Scale(w2, mv.Scale(-sign)));
            }
        return s;
    }

    /// <summary>c * 14D gauge-type word reduced to base momentum, 16-sector: psibar_m g^{mnr} p_n psi_r + (psibar_m g^{mn} p_n X + h.c.) + (9/10) Xbar pslash X.</summary>
    public static void Rs14(Sys s, Poly c, GQ[,] p, Poly[,]? x)
    {
        var w = PM.Zero(s.N, s.N);
        var g0 = PM.From(G4.Gu[0]);
        for (int m = 0; m < 4; m++)
            for (int r = 0; r < 4; r++)
                w = PM.Add(w, PM.Mul(PM.Dagger(s.Psi(m, p)), PM.Mul(PM.Mul(g0, G4.M3(m, r)), s.Psi(r, p))));
        if (!PM.Same(w, PM.Dagger(w))) throw new InvalidOperationException("gauge-type word not Hermitian");
        s.K = PM.Add(s.K, PM.Scale(w, c));
        if (x != null)
        {
            for (int m = 0; m < 4; m++) s.Add(c, s.Psi(m, p), G4.M2(m), x);
            s.AddReal(c * Qp(9, 10), x, G4.PSlash, x);
        }
    }
    /// <summary>c * [zeta_a pslash zeta^a] reduced: raw psibar_m pslash psi^m - (1/10) Xbar pslash X.</summary>
    public static void W1(Sys s, Poly c, GQ[,] p, Poly[,]? x)
    {
        s.VV(c, p, p, G4.PSlash, hat: false);
        if (x != null) s.AddReal(c * Qp(-1, 10), x, G4.PSlash, x);
    }
    /// <summary>14D-selected mass pairing on (zeta-, traceless zeta+): mu1 [hat.hat' + kap (lambda/4 - chi/10) lambda'].</summary>
    public static void Mass832(Sys s, Poly mu1, int kap, Poly[,] chi)
    {
        var lam = s.Tr(PR); var lp = s.Tr(PL);
        s.VV(mu1, PL, PR, I4);
        s.Add(mu1.Scale(new Q(kap, 4)), lp, I4, lam);
        s.Add(mu1.Scale(new Q(-kap, 10)), lp, I4, chi);
    }
    /// <summary>C1 family: zeta- with the 14D-covariant kinetic words (c1, c2, c4), nu couplings (n1, n2, n3), traceless zeta+ with its unique word.</summary>
    public static Sys M1(Poly c2, Poly c4, Poly n1, Poly n2, Poly n3, Poly mu, int kap, int c1 = -1, bool withNu = true)
    {
        var s = new Sys(2);
        var chi = s.Ex(0, PL); var nu = s.Ex(1, PL); var lam = s.Tr(PR); var tau = PM.Add(lam, chi); var lp = s.Tr(PL);
        W1(s, c1, PR, chi);
        s.Add(c2, tau, I4, s.Div(PR, hat: false));
        s.AddReal(c4, tau, G4.PSlash, tau);
        if (withNu)
        {
            s.AddReal(n1, nu, G4.PSlash, nu);
            s.Add(n2, nu, I4, s.Div(PR, hat: false));
            s.Add(n3, nu, G4.PSlash, tau);
        }
        W1(s, -1, PL, PM.Scale(lp, -1));
        Mass832(s, mu, kap, chi);
        return s;
    }
    /// <summary>C2 (B): zeta- kinetic = reduced 14D gauge-type word; zeta+ traceless with either the 14D word or a general 4D kinetic (aL, bL, alL).</summary>
    public static Sys M2(Poly n1, Poly n2, Poly mu, int kap, (Poly aL, Poly bL, Poly alL)? lkin, int cR = -1)
    {
        var s = new Sys(2);
        var chi = s.Ex(0, PL); var nu = s.Ex(1, PL); var lam = s.Tr(PR); var tau = PM.Add(lam, chi); var lp = s.Tr(PL);
        Rs14(s, cR, PR, chi);
        s.AddReal(n1, nu, G4.PSlash, nu);
        if (!n2.IsZero) { s.Add(n2, nu, I4, s.Div(PR, hat: false)); s.Add(-n2, nu, G4.PSlash, tau); }
        if (lkin is null) W1(s, -1, PL, PM.Scale(lp, -1));
        else
        {
            var (aL, bL, alL) = lkin.Value;
            s.VV(aL, PL, PL, G4.PSlash); s.Add(bL, lp, I4, s.Div(PL)); s.AddReal(alL, lp, G4.PSlash, lp);
        }
        Mass832(s, mu, kap, chi);
        return s;
    }

    public sealed class F3 { public Poly[,] Chi = null!, Nu = null!, Chip = null!, Lam = null!, Lamp = null!; }
    public static F3 Fields(Sys s) => new() { Chi = s.Ex(0, PL), Nu = s.Ex(1, PL), Chip = s.Ex(2, PR), Lam = s.Tr(PR), Lamp = s.Tr(PL) };
    /// <summary>m1*B1 + m2*B2 with full traces: B1 = psibar'^m psi_m + chibar' chi/10 ; B2 = (lam'+chi')bar (lam+chi).</summary>
    public static void MassFull(Sys s, F3 f, Poly m1, Poly m2)
    {
        if (!m1.IsZero) { s.VV(m1, PL, PR, I4, hat: false); s.Add(m1 * Qp(1, 10), f.Chip, I4, f.Chi); }
        if (!m2.IsZero) s.Add(m2, PM.Add(f.Lamp, f.Chip), I4, PM.Add(f.Lam, f.Chi));
    }

    /// <summary>C4 family (port of d4_c4.model): the standard decoupled solution with chi' independent and optional multiplier.</summary>
    public static Sys C4(Q t1, Q t2, Q sNu, Q sTau, Q mult, Q eMu, Q wnu, bool withMu = true, bool constrained = false, int mv = 4, int kap = 1)
    {
        var s = new Sys(4);
        var chi = s.Ex(0, PL); var nu = s.Ex(1, PL); var chip = s.Ex(2, PR); var mu = s.Ex(3, PL); var lam = s.Tr(PR); var lp = s.Tr(PL);
        GQ q(int a, int b = 1) => new GQ(new Q(a, b), Q.Zero);
        var gm = new GQ[,] { { q(-3, kap), q(4), q(0) }, { q(0), q(10), q(0) }, { q(0), q(0), q(1) } };
        var gi = Inv(gm);
        var gih = LA.Dagger(gi);
        var b = LA.Mul(gih, new GQ[,] { { q(1, 2) }, { q(0) }, { q(0) } });
        var aNew = LA.Zero(3, 3); aNew[0, 0] = q(-3, 8); aNew[1, 1] = q(1); aNew[2, 2] = (GQ)wnu;
        var a = LA.Mul(gih, aNew, gi);
        var m = LA.Mul(new GQ[,] { { q(3 * mv, 4), q(0), q(0) } }, gi);
        var phi = new[] { lam, chi, nu };
        s.VV(-1, PR, PR, G4.PSlash);
        for (int i = 0; i < 3; i++)
        {
            s.Add(b[i, 0], phi[i], I4, s.Div(PR));
            for (int j = i; j < 3; j++)
            {
                if (a[i, j].IsZero) continue;
                if (i == j) s.AddReal(a[i, i], phi[i], G4.PSlash, phi[i]);
                else s.Add(a[i, j], phi[i], G4.PSlash, phi[j]);
            }
        }
        s.VV(-1, PL, PL, G4.PSlash); s.Add(Qp(1, 2), lp, I4, s.Div(PL)); s.AddReal(Qp(-3, 8), lp, G4.PSlash, lp);
        for (int i = 0; i < 3; i++) s.Add(m[0, i], lp, I4, phi[i]);
        s.VV(-mv, PL, PR, I4);
        if (constrained) return s;
        var taup = PM.Add(lp, chip); var tau = PM.Add(lam, chi);
        if (!t1.IsZero) s.AddReal(t1, taup, G4.PSlash, taup);
        if (!t2.IsZero) s.Add(t2, taup, I4, s.Div(PL));
        if (!sNu.IsZero) s.Add(sNu, taup, I4, nu);
        if (!sTau.IsZero) s.Add(sTau, taup, I4, tau);
        if (withMu && !mult.IsZero) s.Add(mult, taup, I4, mu);
        if (!eMu.IsZero) s.AddReal(eMu, mu, G4.PSlash, mu);
        return s;
    }

    public static GQ[,] Inv(GQ[,] m)
    {
        int n = m.GetLength(0);
        var (r, piv) = LA.Rref(LA.HStack(m, LA.Id(n)));
        if (piv.Count < n || piv[n - 1] != n - 1) throw new InvalidOperationException("singular");
        var inv = new GQ[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) inv[i, j] = r[i, n + j];
        return inv;
    }
}
