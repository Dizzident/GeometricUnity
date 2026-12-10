using Phase633;
using Phase647;

namespace Phase649;

public enum Kind { F, Zm, Zp }

public readonly record struct StateRef(Kind K, int Fam, int Idx);

/// <summary>Rectangular complex matrices of dual numbers (phase647 number types).</summary>
public static class RM
{
    public static Cx[,] New(int r, int c)
    {
        var m = new Cx[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = Cx.Zero;
        return m;
    }
    public static Cx[,] Id(int n) { var m = New(n, n); for (int i = 0; i < n; i++) m[i, i] = Cx.One; return m; }
    public static Cx[,] Mul(Cx[,] a, Cx[,] b)
    {
        int r = a.GetLength(0), n = a.GetLength(1), c = b.GetLength(1);
        if (b.GetLength(0) != n) throw new InvalidOperationException("shape");
        var m = New(r, c);
        for (int i = 0; i < r; i++)
            for (int k = 0; k < n; k++)
            {
                var x = a[i, k];
                if (x.Re.IsConstZero && x.Im.IsConstZero) continue;
                for (int j = 0; j < c; j++)
                {
                    var y = b[k, j];
                    if (y.Re.IsConstZero && y.Im.IsConstZero) continue;
                    m[i, j] += x * y;
                }
            }
        return m;
    }
    public static Cx[,] Mul(params Cx[][,] ms) { var r = ms[0]; for (int i = 1; i < ms.Length; i++) r = Mul(r, ms[i]); return r; }
    public static Cx[,] Map(Cx[,] a, Func<Cx, Cx> f)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new Cx[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = f(a[i, j]);
        return m;
    }
    public static Cx[,] T(Cx[,] a)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new Cx[c, r];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[j, i] = a[i, j];
        return m;
    }
    public static Cx[,] Conj(Cx[,] a) => Map(a, x => x.Conj());
    public static Cx[,] Dag(Cx[,] a) => Conj(T(a));
    public static Cx[,] Neg(Cx[,] a) => Map(a, x => -x);
    public static Cx[,] Add(Cx[,] a, Cx[,] b)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new Cx[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = a[i, j] + b[i, j];
        return m;
    }
    public static bool IsZeroValue(Cx x) => x.Re.V.IsZero && x.Im.V.IsZero;

    /// <summary>Solve A X = B exactly (Gauss-Jordan; pivots chosen among entries with nonzero value).</summary>
    public static Cx[,] Solve(Cx[,] a0, Cx[,] b0)
    {
        int n = a0.GetLength(0), c = b0.GetLength(1);
        if (a0.GetLength(1) != n || b0.GetLength(0) != n) throw new InvalidOperationException("shape");
        var a = (Cx[,])a0.Clone(); var b = (Cx[,])b0.Clone();
        for (int col = 0; col < n; col++)
        {
            int p = -1;
            for (int r = col; r < n; r++) if (!IsZeroValue(a[r, col])) { p = r; break; }
            if (p < 0) throw new InvalidOperationException("singular heavy block");
            if (p != col)
            {
                for (int j = 0; j < n; j++) (a[col, j], a[p, j]) = (a[p, j], a[col, j]);
                for (int j = 0; j < c; j++) (b[col, j], b[p, j]) = (b[p, j], b[col, j]);
            }
            var inv = a[col, col].Inv();
            for (int j = col; j < n; j++) a[col, j] = a[col, j] * inv;
            for (int j = 0; j < c; j++) b[col, j] = b[col, j] * inv;
            for (int r = 0; r < n; r++)
            {
                if (r == col) continue;
                var f = a[r, col];
                if (f.Re.IsConstZero && f.Im.IsConstZero) continue;
                for (int j = col; j < n; j++) a[r, j] = a[r, j] - f * a[col, j];
                for (int j = 0; j < c; j++) b[r, j] = b[r, j] - f * b[col, j];
            }
        }
        return b;
    }
}

/// <summary>One invariant order-parameter coupling structure, evaluated at the vacuum directions.</summary>
public sealed class Structure
{
    public string Id = "";
    public bool FiveForm;
    public Dictionary<string, Ten> At = new();   // "u", "d" (vector doublets); "D2", "D4", "D2c", "D4c", "v0" (five-form)
}

/// <summary>Which terms are switched on.</summary>
public sealed class Level
{
    public string Id = "", Label = "";
    public List<Ten> FZp = new(), FZm = new(), ZmZp = new(), ZmZm = new(), ZpZp = new();
    public bool ExoticYukawa, Tied;
}

public sealed class Comp
{
    public string Name = "";
    public int State;                       // coordinate of the family member in the 16
    public List<StateRef> Exotic = new();   // exotic states with the same h-weight
    public List<StateRef> Rows = new();     // exotic states with the opposite h-weight
}

public sealed class LightResult
{
    public Cx[,] Bu = RM.New(3, 3), Bd = RM.New(3, 3), Be = RM.New(3, 3), BnuD = RM.New(3, 3), Mnu = RM.New(3, 3), MR = RM.New(3, 3);
    public Dictionary<string, Cx[,]> Kin = new();    // kinetic Gram matrix of the light states, per member
    public Dictionary<string, Cx[,]> X = new();
}

public static class LightModel
{
    public static readonly string[] CompNames = { "u", "d", "uc", "dc", "nu", "e", "ec", "N" };
    public static readonly Dictionary<string, Comp> Comps = new();
    public static Ten TNN = new(16, 16);
    public static Structure SH = new(), SF = new();
    public static List<Structure> SFZm = new(), SZmZm = new(), SZpZp = new();
    public static int[] HKeyZm = Array.Empty<int>(), HKeyZp = Array.Empty<int>();

    public static void BuildCatalog(Func<string, int> famState)
    {
        HKeyZm = Ex.Zm.W.Select(w => Ex.HKeyOf(w, out _)).ToArray();
        HKeyZp = Ex.Zp.W.Select(w => Ex.HKeyOf(w, out _)).ToArray();
        foreach (var name in CompNames)
        {
            int st = famState(name is "u" or "d" or "uc" or "dc" ? name + "[0]" : name);
            var w = Ex.F.W[st];
            int key = Ex.HKeyOf(w, out _), neg = Ex.HKeyOf(w.Select(x => -x).ToArray(), out _);
            var c = new Comp { Name = name, State = st };
            for (int j = 0; j < Ex.Zm.Dim; j++) { if (HKeyZm[j] == key) c.Exotic.Add(new StateRef(Kind.Zm, 0, j)); if (HKeyZm[j] == neg) c.Rows.Add(new StateRef(Kind.Zm, 0, j)); }
            for (int j = 0; j < Ex.Zp.Dim; j++) { if (HKeyZp[j] == key) c.Exotic.Add(new StateRef(Kind.Zp, 0, j)); if (HKeyZp[j] == neg) c.Rows.Add(new StateRef(Kind.Zp, 0, j)); }
            if (c.Exotic.Count != c.Rows.Count) throw new InvalidOperationException($"member {name}: {c.Exotic.Count} exotic columns against {c.Rows.Count} rows");
            Comps[name] = c;
        }
    }

    public sealed class Couplings
    {
        public Cx[,] H = CM.New(3), F = CM.New(3);
        public Cx Vu = Cx.Zero, Vd = Cx.Zero, A = Cx.Zero, B = Cx.Zero, VR = Cx.Zero;
        public List<(Ten T, Cx[] C)> MFZp = new(), MFZm = new(), YFZm = new();
        public List<(Ten T, Cx C)> MZmZp = new(), MZmZm = new(), MZpZp = new(), YZmZm = new(), YZpZp = new();
        public List<(Ten T, Cx C)> YH = new(), YF = new();
    }

    private static Cx Fc(Fr v) => Cx.Real(v);

    public static Couplings Read(Level lv, Reader r)
    {
        var c = new Couplings();
        c.H = r.Sym(); c.F = r.Sym();
        c.Vu = r.C(); c.Vd = r.C(); c.A = r.C(); c.B = r.C(); c.VR = r.C();
        foreach (var t in lv.FZp) c.MFZp.Add((t, new[] { r.C(), r.C(), r.C() }));
        foreach (var t in lv.FZm) c.MFZm.Add((t, new[] { r.C(), r.C(), r.C() }));
        foreach (var t in lv.ZmZp) c.MZmZp.Add((t, r.C()));
        foreach (var t in lv.ZmZm) c.MZmZm.Add((t, r.C()));
        foreach (var t in lv.ZpZp) c.MZpZp.Add((t, r.C()));
        Cx Amp(string at) => at switch
        {
            "u" => c.Vu, "d" => c.Vd, "D2" => c.A, "D4" => c.B, "D2c" => c.A.Conj(), "D4c" => c.B.Conj(), "v0" => c.VR,
            _ => throw new ArgumentException(at)
        };
        foreach (var (at, t) in SH.At) c.YH.Add((t, Amp(at)));
        foreach (var (at, t) in SF.At) if (at != "v0") c.YF.Add((t, Amp(at)));
        if (lv.ExoticYukawa || lv.Tied)
        {
            foreach (var s in SFZm)
            {
                var g = new[] { r.C(), r.C(), r.C() };
                foreach (var (at, t) in s.At)
                {
                    if (t.IsZero) continue;
                    var amp = Amp(at);
                    var gc = g.Select(x => x * amp).ToArray();
                    if (at == "v0") { if (lv.Tied) c.MFZm.Add((t, gc)); }
                    else if (lv.ExoticYukawa) c.YFZm.Add((t, gc));
                }
            }
            foreach (var (structs, mass, yuk) in new[] { (SZmZm, c.MZmZm, c.YZmZm), (SZpZp, c.MZpZp, c.YZpZp) })
                foreach (var s in structs)
                {
                    var g = r.C();
                    foreach (var (at, t) in s.At)
                    {
                        if (t.IsZero) continue;
                        var gc = g * Amp(at);
                        if (at == "v0") { if (lv.Tied) mass.Add((t, gc)); }
                        else if (lv.ExoticYukawa) yuk.Add((t, gc));
                    }
                }
        }
        return c;
    }

    private static Cx Sum(List<(Ten T, Cx C)> l, int i, int j)
    {
        var s = Cx.Zero;
        foreach (var (t, c) in l) { var v = t[i, j]; if (!v.IsZero) s += Fc(v) * c; }
        return s;
    }
    private static Cx SumF(List<(Ten T, Cx[] C)> l, int fam, int i, int j)
    {
        var s = Cx.Zero;
        foreach (var (t, c) in l) { var v = t[i, j]; if (!v.IsZero) s += Fc(v) * c[fam]; }
        return s;
    }

    /// <summary>Heavy (electroweak-preserving) part of the symmetric bilinear on all left-handed spin-1/2 fields.</summary>
    public static Cx Mass(Couplings c, StateRef x, StateRef y) => (x.K, y.K) switch
    {
        (Kind.F, Kind.F) => TNN[x.Idx, y.Idx].IsZero ? Cx.Zero : Fc(TNN[x.Idx, y.Idx]) * c.VR * c.F[x.Fam, y.Fam],
        (Kind.F, Kind.Zm) => SumF(c.MFZm, x.Fam, x.Idx, y.Idx),
        (Kind.Zm, Kind.F) => SumF(c.MFZm, y.Fam, y.Idx, x.Idx),
        (Kind.F, Kind.Zp) => SumF(c.MFZp, x.Fam, x.Idx, y.Idx),
        (Kind.Zp, Kind.F) => SumF(c.MFZp, y.Fam, y.Idx, x.Idx),
        (Kind.Zm, Kind.Zp) => Sum(c.MZmZp, x.Idx, y.Idx),
        (Kind.Zp, Kind.Zm) => Sum(c.MZmZp, y.Idx, x.Idx),
        (Kind.Zm, Kind.Zm) => Sum(c.MZmZm, x.Idx, y.Idx),
        _ => Sum(c.MZpZp, x.Idx, y.Idx),
    };

    /// <summary>Part linear in the electroweak doublet values.</summary>
    public static Cx Yuk(Couplings c, StateRef x, StateRef y) => (x.K, y.K) switch
    {
        (Kind.F, Kind.F) => Sum(c.YH, x.Idx, y.Idx) * c.H[x.Fam, y.Fam] + Sum(c.YF, x.Idx, y.Idx) * c.F[x.Fam, y.Fam],
        (Kind.F, Kind.Zm) => SumF(c.YFZm, x.Fam, x.Idx, y.Idx),
        (Kind.Zm, Kind.F) => SumF(c.YFZm, y.Fam, y.Idx, x.Idx),
        (Kind.Zm, Kind.Zm) => Sum(c.YZmZm, x.Idx, y.Idx),
        (Kind.Zp, Kind.Zp) => Sum(c.YZpZp, x.Idx, y.Idx),
        _ => Cx.Zero,
    };

    private static Fr Gram(StateRef a, StateRef b) =>
        a.K != b.K ? Fr.Zero : a.K == Kind.Zm ? Ex.Zm.Gram(a.Idx, b.Idx) : a.K == Kind.Zp ? Ex.Zp.Gram(a.Idx, b.Idx) : (a.Idx == b.Idx && a.Fam == b.Fam ? Fr.One : Fr.Zero);

    private static List<StateRef> Columns(Comp c)
    {
        var l = new List<StateRef>();
        for (int i = 0; i < 3; i++) l.Add(new StateRef(Kind.F, i, c.State));
        l.AddRange(c.Exotic);
        return l;
    }

    private static Cx[,] Block(Func<StateRef, StateRef, Cx> f, List<StateRef> rows, List<StateRef> cols)
    {
        var m = new Cx[rows.Count, cols.Count];
        for (int i = 0; i < rows.Count; i++) for (int j = 0; j < cols.Count; j++) m[i, j] = f(rows[i], cols[j]);
        return m;
    }

    /// <summary>
    /// Integrate out every heavy state at leading order in (doublet value)/(heavy scale): light states = kernel of the
    /// heavy bilinear in the graph form (family, X family); Dirac-type matrices at first order, the light neutral
    /// matrix at second order through the whole neutral weight-zero sector.
    /// </summary>
    public static LightResult Solve(Couplings c)
    {
        var res = new LightResult();
        var k = new Dictionary<string, Cx[,]>();
        var cols = new Dictionary<string, List<StateRef>>();
        Cx[,]? mrfN = null;
        foreach (var name in CompNames)
        {
            var comp = Comps[name];
            var fam = Enumerable.Range(0, 3).Select(i => new StateRef(Kind.F, i, comp.State)).ToList();
            int n = comp.Exotic.Count;
            Cx[,] x;
            if (n == 0) x = RM.New(0, 3);
            else
            {
                var mre = Block((a, b) => Mass(c, a, b), comp.Rows, comp.Exotic);
                var mrf = Block((a, b) => Mass(c, a, b), comp.Rows, fam);
                try { x = RM.Neg(RM.Solve(mre, mrf)); }
                catch (InvalidOperationException) { throw new InvalidOperationException($"singular heavy block for member {name} ({comp.Rows.Count} x {n})"); }
                if (name == "N") mrfN = mrf;
            }
            var kk = RM.New(3 + n, 3);
            for (int i = 0; i < 3; i++) kk[i, i] = Cx.One;
            for (int e = 0; e < n; e++) for (int i = 0; i < 3; i++) kk[3 + e, i] = x[e, i];
            k[name] = kk; cols[name] = Columns(comp);
            var g = new Cx[n, n];
            for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) g[a, b] = Cx.Real(Gram(comp.Exotic[a], comp.Exotic[b]));
            res.Kin[name] = n == 0 ? RM.Id(3) : RM.Add(RM.Id(3), RM.Mul(RM.Dag(x), g, x));
            res.X[name] = x;
        }
        Cx[,] Dirac(string a, string b) => RM.Mul(RM.T(k[a]), Block((p, q) => Yuk(c, p, q), cols[a], cols[b]), k[b]);
        res.Bu = Dirac("u", "uc"); res.Bd = Dirac("d", "dc"); res.Be = Dirac("e", "ec"); res.BnuD = Dirac("nu", "N");

        // neutral weight-zero sector: the three singlets and every exotic state of zero h-weight
        var z0 = cols["N"];
        var s00 = Block((p, q) => Mass(c, p, q), z0, z0);
        var y0 = Block((p, q) => Yuk(c, p, q), cols["nu"], z0);
        var y0k = RM.Mul(RM.T(y0), k["nu"]);                    // |z0| x 3
        Cx[,] sol;
        try { sol = RM.Solve(s00, y0k); }
        catch (InvalidOperationException) { throw new InvalidOperationException($"singular neutral weight-zero block ({z0.Count})"); }
        res.Mnu = RM.Neg(RM.Mul(RM.T(y0k), sol));
        var mr = new Cx[3, 3];
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) mr[i, j] = s00[i, j];
        if (mrfN is not null) mr = RM.Add(mr, RM.Mul(RM.T(mrfN), res.X["N"]));
        res.MR = mr;
        return res;
    }

    /// <summary>
    /// The phase647 invariant coordinates, written for light fields in a non-orthonormal basis: every Hermitian
    /// square M M^dagger of the canonically normalised matrices is replaced by a similar matrix built from the
    /// kinetic Gram matrices (traces of words are unchanged).
    /// </summary>
    public static List<(string Name, Du Val)> Invariants(LightResult r)
    {
        Cx[,] Inv(string n) => CM.Inv3(r.Kin[n]);
        Cx[,] InvBar(string n) => CM.Conj(CM.Inv3(r.Kin[n]));
        var hu = CM.Mul(InvBar("u"), r.Bu, Inv("uc"), CM.Dag(r.Bu));
        var hd = CM.Mul(InvBar("d"), r.Bd, Inv("dc"), CM.Dag(r.Bd));
        var he = CM.Mul(InvBar("e"), r.Be, Inv("ec"), CM.Dag(r.Be));
        var o = new List<(string, Du)>();
        var hu2 = CM.Mul(hu, hu); var hd2 = CM.Mul(hd, hd); var he2 = CM.Mul(he, he);
        o.Add(("q.u1", CM.Tr(hu).Re)); o.Add(("q.u2", CM.Tr(hu2).Re)); o.Add(("q.u3", CM.TrP(hu2, hu).Re));
        o.Add(("q.d1", CM.Tr(hd).Re)); o.Add(("q.d2", CM.Tr(hd2).Re)); o.Add(("q.d3", CM.TrP(hd2, hd).Re));
        o.Add(("q.m11", CM.TrP(hu, hd).Re)); o.Add(("q.m21", CM.TrP(hu2, hd).Re));
        o.Add(("q.m12", CM.TrP(hu, hd2).Re)); o.Add(("q.m22", CM.TrP(hu2, hd2).Re));
        o.Add(("q.cp", CM.TrP(CM.Mul(hu2, hd2), CM.Mul(hu, hd)).Im));
        o.Add(("e.1", CM.Tr(he).Re)); o.Add(("e.2", CM.Tr(he2).Re)); o.Add(("e.3", CM.TrP(he2, he).Re));

        var kn = Inv("nu"); var knBar = InvBar("nu");
        var mbar = CM.Conj(r.Mnu);
        var hn = CM.Mul(knBar, r.Mnu, kn, mbar);
        var hn2 = CM.Mul(hn, hn);
        var t1 = CM.Tr(hn);
        o.Add(("n.1", t1.Re)); o.Add(("n.2", CM.Tr(hn2).Re)); o.Add(("n.3", CM.TrP(hn2, hn).Re));
        o.Add(("n.m11", CM.TrP(he, hn).Re)); o.Add(("n.m21", CM.TrP(he2, hn).Re));
        o.Add(("n.m12", CM.TrP(he, hn2).Re)); o.Add(("n.m22", CM.TrP(he2, hn2).Re));
        o.Add(("n.cp", CM.TrP(CM.Mul(he2, hn2), CM.Mul(he, hn)).Im));
        var third = Cx.Real(Fr.Of(1, 3));
        var hz = CM.Sub(hn, CM.Scale(third * t1, CM.Id(3)));
        var hz2 = CM.Mul(hz, hz);
        o.Add(("o.2", CM.Tr(hz2).Re)); o.Add(("o.3", CM.TrP(hz2, hz).Re));
        o.Add(("o.m11", CM.TrP(he, hz).Re)); o.Add(("o.m21", CM.TrP(he2, hz).Re));
        o.Add(("o.m12", CM.TrP(he, hz2).Re)); o.Add(("o.m22", CM.TrP(he2, hz2).Re));
        o.Add(("o.cp", CM.TrP(CM.Mul(he2, hz2), CM.Mul(he, hz)).Im));
        var g1 = CM.Mul(knBar, r.Mnu, CM.Conj(he), kn, mbar);
        var g2 = CM.Mul(knBar, r.Mnu, CM.Conj(he2), kn, mbar);
        o.Add(("j.1", CM.TrP(he, g1).Re)); o.Add(("j.2", CM.TrP(he2, g1).Re)); o.Add(("j.3", CM.TrP(he2, g2).Re));
        var w1 = CM.TrP(CM.Mul(he, hn), g1);
        var w2 = CM.TrP(CM.Mul(he2, hn), g1);
        var w3 = CM.TrP(CM.Mul(he, hn), g2);
        o.Add(("j.4", w1.Re)); o.Add(("j.5", w1.Im)); o.Add(("j.6", w2.Re)); o.Add(("j.7", w2.Im));
        o.Add(("j.8", w3.Re)); o.Add(("j.9", w3.Im));
        var hr = CM.Mul(InvBar("N"), r.MR, Inv("N"), CM.Conj(r.MR));
        var hr2 = CM.Mul(hr, hr);
        o.Add(("r.1", CM.Tr(hr).Re)); o.Add(("r.2", CM.Tr(hr2).Re)); o.Add(("r.3", CM.TrP(hr2, hr).Re));
        return o;
    }

    public static int ParamCount(Level lv, bool real)
    {
        var r = new Reader(_ => Du.One, real);
        Read(lv, r);
        return r.Count;
    }

    public sealed class RankRun
    {
        public string LevelId = ""; public bool Real; public int Seed; public int ParamDim;
        public Dictionary<string, int> Rank = new();
        public double Seconds; public int Resamples;
    }

    /// <summary>
    /// The linked point generator draws from 24 small rationals, so a heavy block is occasionally singular at a drawn
    /// point (a non-generic point, not a property of the level). Such a point is replaced by the next draw
    /// (salt + 1000 per attempt); every replacement is counted and reported.
    /// </summary>
    public static int Resampled;
    private static T AtRegularPoint<T>(int salt, Func<int, T> f, out int attempts)
    {
        for (int a = 0; ; a++)
        {
            try { var r = f(salt + 1000 * a); attempts = a; return r; }
            catch (InvalidOperationException) when (a < 5) { System.Threading.Interlocked.Increment(ref Resampled); }
        }
    }

    public static RankRun Run(Level lv, bool real, int seed, int salt)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int n = ParamCount(lv, real);
        var inv = AtRegularPoint(salt, s =>
        {
            var v = Runner.Point(n, seed, s);
            return Invariants(Solve(Read(lv, new Reader(i => Du.Var(v[i], i, n), real))));
        }, out int attempts);
        var res = new RankRun { LevelId = lv.Id, Real = real, Seed = seed, ParamDim = n, Resamples = attempts };
        Fr[] Grad(Du d)
        {
            var g = new Fr[n];
            for (int i = 0; i < n; i++) g[i] = d.G is null ? Fr.Zero : d.G[i];
            return g;
        }
        foreach (var (id, _, prefixes, _, _) in Model.Levels)
        {
            var rows = inv.Where(x => prefixes.Any(pre => x.Name.StartsWith(pre, StringComparison.Ordinal))).ToList();
            res.Rank[id] = Lin.Rank(rows.Select(x => Grad(x.Val)));
        }
        res.Seconds = sw.Elapsed.TotalSeconds;
        return res;
    }

    public static LightResult SolveConst(Level lv, bool real, int seed, int salt)
    {
        int n = ParamCount(lv, real);
        return AtRegularPoint(salt, s =>
        {
            var v = Runner.Point(n, seed, s);
            return Solve(Read(lv, new Reader(i => Du.Const(v[i]), real)));
        }, out _);
    }

    // ---- exact comparisons at constant points -------------------------------------------------------------
    public static bool SameMatrix(Cx[,] a, Cx[,] b)
    {
        if (a.GetLength(0) != b.GetLength(0) || a.GetLength(1) != b.GetLength(1)) return false;
        for (int i = 0; i < a.GetLength(0); i++) for (int j = 0; j < a.GetLength(1); j++)
            if (a[i, j].Re.V != b[i, j].Re.V || a[i, j].Im.V != b[i, j].Im.V) return false;
        return true;
    }

    /// <summary>Partition of the eight member types by equality of the light-state kinetic Gram matrix.</summary>
    public static string MemberClasses(LightResult r)
    {
        var classes = new List<List<string>>();
        foreach (var n in CompNames)
        {
            var hit = classes.FirstOrDefault(cl => SameMatrix(r.Kin[cl[0]], r.Kin[n]));
            if (hit is null) classes.Add(new List<string> { n }); else hit.Add(n);
        }
        return string.Join(" | ", classes.Select(cl => string.Join(",", cl)));
    }

    public static bool IsIdentity(Cx[,] a) => SameMatrix(a, RM.Id(3));

    /// <summary>Complex dimension of the span of the given 3x3 matrices (exact).</summary>
    public static int SpanDim(params Cx[][,] ms)
    {
        var rows = new List<Fr[]>();
        foreach (var m in ms)
        {
            var re = new Fr[18]; var im = new Fr[18];
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
            {
                int p = 3 * i + j;
                re[p] = m[i, j].Re.V; re[9 + p] = m[i, j].Im.V;          // v
                im[p] = -m[i, j].Im.V; im[9 + p] = m[i, j].Re.V;         // i v
            }
            rows.Add(re); rows.Add(im);
        }
        return Lin.Rank(rows) / 2;
    }

    public static bool IsSymmetric(Cx[,] m) => SameMatrix(m, RM.T(m));
}
