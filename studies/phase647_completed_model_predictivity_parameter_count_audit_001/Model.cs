using Phase633;

namespace Phase647;

public enum Seesaw { None, TypeI, Triplet, Both }

/// <summary>How the three light families overlap with the family-like part of the exotic block.</summary>
public enum Exotic
{
    None,
    Universal,        // one general matrix A for every member of a family
    HermitianBL,      // A_x = 1 + s_x K, K Hermitian, s = 1/9 (quark members), 1 (lepton members)
    HermitianSinglet, // A = 1 for the weak doublets, 1 + K for the weak singlets
    LinearBL,         // A_x = 1 + q_x E, E general, q = B-L of the member
    Independent,      // six independent general matrices
}

public sealed record Spec(
    string Id,
    string Label,
    bool Real = false,
    bool General = false,
    bool TenReal = false,
    bool HasF = true,
    bool FDoublets = true,
    bool HasG = false,
    Seesaw Seesaw = Seesaw.None,
    Exotic Exotic = Exotic.None,
    int HandModel = -1,
    int HandEffective = -1,
    string HandCount = "")
{
    public bool HasNu => General || Seesaw != Seesaw.None;
    public bool HasGroup => !General && Exotic == Exotic.None;
}

public sealed class Reader
{
    private readonly Func<int, Du> _src;
    private readonly bool _real;
    public int Count;
    public Reader(Func<int, Du> src, bool real) { _src = src; _real = real; }
    public Du R() => _src(Count++);
    public Cx C() => _real ? Cx.Real(R()) : new Cx(R(), R());
    public Cx[,] Sym()
    {
        var m = new Cx[3, 3];
        for (int i = 0; i < 3; i++) for (int j = i; j < 3; j++) { m[i, j] = C(); m[j, i] = m[i, j]; }
        return m;
    }
    public Cx[,] Asym()
    {
        var m = CM.New(3);
        for (int i = 0; i < 3; i++) for (int j = i + 1; j < 3; j++) { m[i, j] = C(); m[j, i] = -m[i, j]; }
        return m;
    }
    public Cx[,] Gen()
    {
        var m = new Cx[3, 3];
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) m[i, j] = C();
        return m;
    }
    public Cx[,] Herm()
    {
        var m = new Cx[3, 3];
        for (int i = 0; i < 3; i++) m[i, i] = Cx.Real(R());
        for (int i = 0; i < 3; i++) for (int j = i + 1; j < 3; j++) { m[i, j] = C(); m[j, i] = m[i, j].Conj(); }
        return m;
    }
}

/// <summary>The parameters of one scenario, read from and written to a flat list in one fixed order.</summary>
public sealed class P
{
    public Cx[,] H = CM.New(3), F = CM.New(3), G = CM.New(3);
    public Cx Vu = Cx.Zero, Vd = Cx.Zero, Au = Cx.Zero, Ad = Cx.Zero, Bu = Cx.Zero, Cu = Cx.Zero, Bd = Cx.Zero, Cd = Cx.Zero, VR = Cx.Zero, VL = Cx.Zero;
    public List<Cx[,]> Extra = new();

    public static P Read(Spec s, Reader r)
    {
        var p = new P();
        if (s.General)
        {
            for (int i = 0; i < 3; i++) p.Extra.Add(r.Gen()); // M_u, M_d, M_e
            p.Extra.Add(r.Sym());                              // light neutral matrix
            p.Extra.Add(r.Sym());                              // heavy singlet matrix
            return p;
        }
        p.H = r.Sym();
        if (s.HasF) p.F = r.Sym();
        if (s.HasG) p.G = r.Asym();
        p.Vu = r.C();
        if (!s.TenReal) p.Vd = r.C();
        if (s.HasF && s.FDoublets) { p.Au = r.C(); p.Ad = r.C(); }
        if (s.HasG) { p.Bu = r.C(); p.Cu = r.C(); p.Bd = r.C(); p.Cd = r.C(); }
        if (s.Seesaw != Seesaw.None) p.VR = r.C();
        if (s.Seesaw is Seesaw.Triplet or Seesaw.Both) p.VL = r.C();
        switch (s.Exotic)
        {
            case Exotic.Universal: case Exotic.LinearBL: p.Extra.Add(r.Gen()); break;
            case Exotic.HermitianBL: case Exotic.HermitianSinglet: p.Extra.Add(r.Herm()); break;
            case Exotic.Independent: for (int i = 0; i < 6; i++) p.Extra.Add(r.Gen()); break;
        }
        return p;
    }

    /// <summary>Inverse of Read for the scenarios with a redundancy group (no exotic part).</summary>
    public List<Du> Flatten(Spec s)
    {
        var o = new List<Du>();
        void C(Cx z) { o.Add(z.Re); if (!s.Real) o.Add(z.Im); }
        void Sym(Cx[,] m) { for (int i = 0; i < 3; i++) for (int j = i; j < 3; j++) C(m[i, j]); }
        void Asym(Cx[,] m) { for (int i = 0; i < 3; i++) for (int j = i + 1; j < 3; j++) C(m[i, j]); }
        Sym(H);
        if (s.HasF) Sym(F);
        if (s.HasG) Asym(G);
        C(Vu);
        if (!s.TenReal) C(Vd);
        if (s.HasF && s.FDoublets) { C(Au); C(Ad); }
        if (s.HasG) { C(Bu); C(Cu); C(Bd); C(Cd); }
        if (s.Seesaw != Seesaw.None) C(VR);
        if (s.Seesaw is Seesaw.Triplet or Seesaw.Both) C(VL);
        return o;
    }
}

public sealed record Mats(Cx[,] Mu, Cx[,] Md, Cx[,] Me, Cx[,] MnuD, Cx[,]? Mnu, Cx[,]? MR);

public static class Model
{
    private static readonly Cx Three = Cx.Real((Fr)3);

    /// <summary>
    /// Sector matrices with the weak-doublet family index first. Coefficients from phase643:
    /// vector 10: lepton/quark = 1; five-form (15;2,2): -3; three-form (1;2,2): 1; three-form (15;2,2): -3.
    /// </summary>
    public static Mats Build(Spec s, P p, Cx sc, Cx sn, Cx sr)
    {
        if (s.General)
            return new Mats(CM.Scale(sc, p.Extra[0]), CM.Scale(sc, p.Extra[1]), CM.Scale(sc, p.Extra[2]), CM.New(3),
                CM.Scale(sn, p.Extra[3]), CM.Scale(sr, p.Extra[4]));

        Cx[,] mu, md, me, mn;
        if (s.TenReal)
        {
            // one real vector: a single complex amplitude w; the conjugate doublet carries conj(w)
            mu = CM.Scale(p.Vu, p.H); mn = mu;
            md = CM.Scale(p.Vu.Conj(), p.H); me = md;
        }
        else
        {
            mu = CM.Lin((p.Vu, p.H), (p.Au, p.F), (p.Bu + p.Cu, p.G));
            mn = CM.Lin((p.Vu, p.H), (-(Three * p.Au), p.F), (p.Bu - Three * p.Cu, p.G));
            md = CM.Lin((p.Vd, p.H), (p.Ad, p.F), (p.Bd + p.Cd, p.G));
            me = CM.Lin((p.Vd, p.H), (-(Three * p.Ad), p.F), (p.Bd - Three * p.Cd, p.G));
        }
        var mR = CM.Scale(p.VR, p.F);
        var mL = CM.Scale(p.VL, p.F);

        if (s.Exotic != Exotic.None)
        {
            // order: Q, u^c, d^c, L, e^c, N
            var a = new Cx[6][,];
            var one = CM.Id(3);
            Cx[,] Shift(Fr w) => CM.Add(one, CM.Scale(Cx.Real(w), p.Extra[0]));
            switch (s.Exotic)
            {
                case Exotic.Universal: for (int i = 0; i < 6; i++) a[i] = p.Extra[0]; break;
                case Exotic.HermitianBL:
                    a[0] = a[1] = a[2] = Shift(Fr.Of(1, 9)); a[3] = a[4] = a[5] = Shift(Fr.One); break;
                case Exotic.HermitianSinglet:
                    a[0] = a[3] = one; a[1] = a[2] = a[4] = a[5] = Shift(Fr.One); break;
                case Exotic.LinearBL:
                    a[0] = Shift(Fr.Of(1, 3)); a[1] = a[2] = Shift(Fr.Of(-1, 3)); a[3] = Shift(-Fr.One); a[4] = a[5] = Shift(Fr.One); break;
                default: for (int i = 0; i < 6; i++) a[i] = p.Extra[i]; break;
            }
            mu = CM.Mul(CM.T(a[0]), mu, a[1]);
            md = CM.Mul(CM.T(a[0]), md, a[2]);
            me = CM.Mul(CM.T(a[3]), me, a[4]);
            mn = CM.Mul(CM.T(a[3]), mn, a[5]);
            mR = CM.Mul(CM.T(a[5]), mR, a[5]);
            mL = CM.Mul(CM.T(a[3]), mL, a[3]);
        }

        Cx[,]? mnu = null, mRout = null;
        if (s.Seesaw != Seesaw.None)
        {
            mRout = CM.Scale(sr, mR);
            Cx[,] typeI() => CM.Scale(-Cx.One, CM.Mul(mn, CM.Inv3(mR), CM.T(mn)));
            mnu = s.Seesaw switch
            {
                Seesaw.TypeI => typeI(),
                Seesaw.Triplet => mL,
                _ => CM.Add(mL, typeI()),
            };
            mnu = CM.Scale(sn, mnu);
        }
        return new Mats(CM.Scale(sc, mu), CM.Scale(sc, md), CM.Scale(sc, me), mn, mnu, mRout);
    }

    /// <summary>
    /// Redundancy action near the identity; the derivative at t = 0 spans the tangent space of the orbit.
    /// Model level: family rotation (H, F, G -> U^T . U), coupling/vacuum-value rescalings.
    /// Extended (ext): in addition the rephasings that no low-energy quantity can see.
    /// </summary>
    public static P Act(Spec s, P p, Reader t, bool ext)
    {
        var x = CM.New(3);
        if (s.Real)
        {
            for (int i = 0; i < 3; i++) for (int j = i + 1; j < 3; j++) { var a = Cx.Real(t.R()); x[i, j] = a; x[j, i] = -a; }
        }
        else
        {
            for (int i = 0; i < 3; i++) x[i, i] = new Cx(Du.Zero, t.R());
            for (int i = 0; i < 3; i++)
                for (int j = i + 1; j < 3; j++)
                {
                    Du a = t.R(), b = t.R();
                    x[i, j] = new Cx(a, b); x[j, i] = new Cx(-a, b);
                }
        }
        var u = CM.Add(CM.Id(3), x);
        var ut = CM.T(u);
        Cx Phase() => new Cx(Du.One, t.R());
        Cx Resc(bool realOnly) => Cx.One + (realOnly ? Cx.Real(t.R()) : new Cx(t.R(), t.R()));

        var q = new P();
        var lam = Resc(s.Real || s.TenReal);
        q.H = CM.Scale(lam, CM.Mul(ut, p.H, u));
        q.Vu = p.Vu / lam; q.Vd = p.Vd / lam;
        if (s.TenReal) q.Vu = q.Vu * Phase(); // the abelian gauge rotation of the single amplitude
        q.Au = p.Au; q.Ad = p.Ad; q.VR = p.VR; q.VL = p.VL; q.Bu = p.Bu; q.Cu = p.Cu; q.Bd = p.Bd; q.Cd = p.Cd;
        if (s.HasF)
        {
            var mu = Resc(s.Real);
            q.F = CM.Scale(mu, CM.Mul(ut, p.F, u));
            q.Au = p.Au / mu; q.Ad = p.Ad / mu; q.VR = p.VR / mu; q.VL = p.VL / mu;
        }
        if (s.HasG)
        {
            var nu = Resc(s.Real);
            q.G = CM.Scale(nu, CM.Mul(ut, p.G, u));
            q.Bu = p.Bu / nu; q.Cu = p.Cu / nu; q.Bd = p.Bd / nu; q.Cd = p.Cd / nu;
        }
        if (ext && !s.Real && !s.TenReal)
        {
            Cx pu = Phase(), pd = Phase();
            q.Vu = q.Vu * pu; q.Au = q.Au * pu; q.Bu = q.Bu * pu; q.Cu = q.Cu * pu;
            q.Vd = q.Vd * pd; q.Ad = q.Ad * pd; q.Bd = q.Bd * pd; q.Cd = q.Cd * pd;
            switch (s.Seesaw)
            {
                case Seesaw.TypeI: q.VR = q.VR * Phase(); break;
                case Seesaw.Triplet: q.VR = q.VR * Phase(); q.VL = q.VL * Phase(); break;
                case Seesaw.Both:
                    {
                        var pn = Phase();
                        q.VL = q.VL * pu * pu * pn; q.VR = q.VR / pn;
                        break;
                    }
            }
        }
        return q;
    }

    /// <summary>
    /// Basis-independent coordinates on observable space. Every entry is invariant under independent
    /// unitary changes of basis of the quark doublets, the lepton doublets and all weak singlets.
    /// </summary>
    public static List<(string Name, Du Val)> Invariants(Mats m)
    {
        var o = new List<(string, Du)>();
        var hu = CM.Mul(m.Mu, CM.Dag(m.Mu));
        var hd = CM.Mul(m.Md, CM.Dag(m.Md));
        var he = CM.Mul(m.Me, CM.Dag(m.Me));
        var hu2 = CM.Mul(hu, hu); var hd2 = CM.Mul(hd, hd); var he2 = CM.Mul(he, he);
        o.Add(("q.u1", CM.Tr(hu).Re)); o.Add(("q.u2", CM.Tr(hu2).Re)); o.Add(("q.u3", CM.TrP(hu2, hu).Re));
        o.Add(("q.d1", CM.Tr(hd).Re)); o.Add(("q.d2", CM.Tr(hd2).Re)); o.Add(("q.d3", CM.TrP(hd2, hd).Re));
        o.Add(("q.m11", CM.TrP(hu, hd).Re)); o.Add(("q.m21", CM.TrP(hu2, hd).Re));
        o.Add(("q.m12", CM.TrP(hu, hd2).Re)); o.Add(("q.m22", CM.TrP(hu2, hd2).Re));
        o.Add(("q.cp", CM.TrP(CM.Mul(hu2, hd2), CM.Mul(hu, hd)).Im));
        o.Add(("e.1", CM.Tr(he).Re)); o.Add(("e.2", CM.Tr(he2).Re)); o.Add(("e.3", CM.TrP(he2, he).Re));
        if (m.Mnu is null) return o;

        var mn = m.Mnu;
        var mnd = CM.Dag(mn);
        var hn = CM.Mul(mn, mnd);
        var hn2 = CM.Mul(hn, hn);
        var t1 = CM.Tr(hn);
        o.Add(("n.1", t1.Re)); o.Add(("n.2", CM.Tr(hn2).Re)); o.Add(("n.3", CM.TrP(hn2, hn).Re));
        o.Add(("n.m11", CM.TrP(he, hn).Re)); o.Add(("n.m21", CM.TrP(he2, hn).Re));
        o.Add(("n.m12", CM.TrP(he, hn2).Re)); o.Add(("n.m22", CM.TrP(he2, hn2).Re));
        o.Add(("n.cp", CM.TrP(CM.Mul(he2, hn2), CM.Mul(he, hn)).Im));

        // oscillation-type subset: only the traceless part of the light neutral hermitian square
        var third = Cx.Real(Fr.Of(1, 3));
        var hz = CM.Sub(hn, CM.Scale(third * t1, CM.Id(3)));
        var hz2 = CM.Mul(hz, hz);
        o.Add(("o.2", CM.Tr(hz2).Re)); o.Add(("o.3", CM.TrP(hz2, hz).Re));
        o.Add(("o.m11", CM.TrP(he, hz).Re)); o.Add(("o.m21", CM.TrP(he2, hz).Re));
        o.Add(("o.m12", CM.TrP(he, hz2).Re)); o.Add(("o.m22", CM.TrP(he2, hz2).Re));
        o.Add(("o.cp", CM.TrP(CM.Mul(he2, hz2), CM.Mul(he, hz)).Im));

        // sensitive to the Majorana-type phases: G_k = m (He^*)^k m^dagger transforms like He
        var g1 = CM.Mul(mn, CM.Conj(he), mnd);
        var g2 = CM.Mul(mn, CM.Conj(he2), mnd);
        o.Add(("j.1", CM.TrP(he, g1).Re)); o.Add(("j.2", CM.TrP(he2, g1).Re)); o.Add(("j.3", CM.TrP(he2, g2).Re));
        var w1 = CM.TrP(CM.Mul(he, hn), g1);
        var w2 = CM.TrP(CM.Mul(he2, hn), g1);
        var w3 = CM.TrP(CM.Mul(he, hn), g2);
        o.Add(("j.4", w1.Re)); o.Add(("j.5", w1.Im)); o.Add(("j.6", w2.Re)); o.Add(("j.7", w2.Im));
        o.Add(("j.8", w3.Re)); o.Add(("j.9", w3.Im));

        if (m.MR is not null)
        {
            var hr = CM.Mul(m.MR, CM.Dag(m.MR));
            var hr2 = CM.Mul(hr, hr);
            o.Add(("r.1", CM.Tr(hr).Re)); o.Add(("r.2", CM.Tr(hr2).Re)); o.Add(("r.3", CM.TrP(hr2, hr).Re));
        }
        return o;
    }

    public static readonly (string Id, string Label, string[] Prefixes, int HandN, int HandNReal)[] Levels =
    {
        ("Q", "quark sector alone: 6 masses, 3 angles, 1 phase", new[] { "q." }, 10, 9),
        ("C", "charged fermions and quark mixing: 9 masses, 3 angles, 1 phase", new[] { "q.", "e." }, 13, 12),
        ("L19", "C + oscillation-type neutral subset: 2 squared-mass splittings, 3 angles, 1 Dirac-type phase", new[] { "q.", "e.", "o." }, 19, 17),
        ("L20", "C + 3 light neutral masses, 3 angles, 1 Dirac-type phase", new[] { "q.", "e.", "n.", "o." }, 20, 18),
        ("L22", "L20 + 2 Majorana-type phases", new[] { "q.", "e.", "n.", "o.", "j." }, 22, 18),
        ("L25", "L22 + 3 heavy singlet masses", new[] { "q.", "e.", "n.", "o.", "j.", "r." }, 25, 21),
    };
}

public sealed class RunResult
{
    public required Spec Spec;
    public required int Seed;
    public int ParamDim;
    public Dictionary<string, int> Rank = new();       // model parameters only
    public Dictionary<string, int> RankWithScales = new(); // with the overall-scale directions appended
    public int RankWithHeavyScale = -1;
    public int ModelOrbit = -1, ExtOrbit = -1;
    public bool OrbitInKernel = true;
    public double Seconds;
}

public static class Runner
{
    public static Fr[] Point(int n, int seed, int salt)
    {
        var rng = new Rng((ulong)(seed * 1000003 + salt * 7919 + 17));
        var v = new Fr[n];
        for (int i = 0; i < n; i++) v[i] = rng.Rational();
        return v;
    }

    public static int ParamCount(Spec s)
    {
        var r = new Reader(_ => Du.One, s.Real);
        P.Read(s, r);
        return r.Count;
    }

    public static Mats BuildConst(Spec s, Fr[] v) =>
        Model.Build(s, P.Read(s, new Reader(i => Du.Const(v[i]), s.Real)), Cx.One, Cx.One, Cx.One);

    public static RunResult Run(Spec s, int seed, int salt)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int n = ParamCount(s);
        var v = Point(n, seed, salt);
        int tot = n + 3;
        var res = new RunResult { Spec = s, Seed = seed, ParamDim = n };

        var p = P.Read(s, new Reader(i => Du.Var(v[i], i, tot), s.Real));
        Cx Aux(int k) => Cx.Real(Du.Var(Fr.One, n + k, tot));
        var mats = Model.Build(s, p, Aux(0), Aux(1), Aux(2));
        var inv = Model.Invariants(mats);
        Fr[] Grad(Du d, int len)
        {
            var g = new Fr[len];
            for (int i = 0; i < len; i++) g[i] = d.G is null ? Fr.Zero : d.G[i];
            return g;
        }
        foreach (var (id, _, prefixes, _, _) in Model.Levels)
        {
            var rows = inv.Where(x => prefixes.Any(pre => x.Name.StartsWith(pre, StringComparison.Ordinal))).ToList();
            if (id is "L19" or "L20" or "L22" && !s.HasNu) continue;
            if (id == "L25" && (!s.HasNu || mats.MR is null)) continue;
            res.Rank[id] = Lin.Rank(rows.Select(x => Grad(x.Val, n)));
            // scale directions: charged (always), light neutral (from L19 on); the heavy scale separately
            int extra = id is "Q" or "C" ? 1 : 2;
            res.RankWithScales[id] = Lin.Rank(rows.Select(x => Grad(x.Val, n + extra)));
            if (id == "L25") res.RankWithHeavyScale = Lin.Rank(rows.Select(x => Grad(x.Val, n + 3)));
        }

        if (s.HasGroup)
        {
            var pc = P.Read(s, new Reader(i => Du.Const(v[i]), s.Real));
            foreach (bool ext in new[] { false, true })
            {
                var counter = new Reader(_ => Du.Zero, false);
                Model.Act(s, pc, counter, ext);
                int tn = counter.Count;
                var outp = Model.Act(s, pc, new Reader(i => Du.Var(Fr.Zero, i, tn), false), ext).Flatten(s);
                if (outp.Count != n) throw new InvalidOperationException("flatten/read mismatch");
                for (int i = 0; i < n; i++)
                    if (!(outp[i].V - v[i]).IsZero) throw new InvalidOperationException("action is not the identity at t = 0");
                var gen = outp.Select(d => Grad(d, tn)).ToArray(); // n x tn
                int rank = Lin.Rank(gen);
                if (ext) res.ExtOrbit = rank; else res.ModelOrbit = rank;
                if (ext)
                {
                    foreach (var (_, val) in inv)
                    {
                        if (val.G is null) continue;
                        for (int t = 0; t < tn; t++)
                        {
                            Fr sum = Fr.Zero;
                            for (int i = 0; i < n; i++)
                                if (!val.G[i].IsZero && !gen[i][t].IsZero) sum += val.G[i] * gen[i][t];
                            if (!sum.IsZero) res.OrbitInKernel = false;
                        }
                    }
                }
            }
        }
        res.Seconds = sw.Elapsed.TotalSeconds;
        return res;
    }
}
