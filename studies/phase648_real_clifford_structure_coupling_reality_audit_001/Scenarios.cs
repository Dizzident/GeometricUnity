using Phase633;
using Phase647;

namespace Phase648;

/// <summary>One flavour scenario of the two-matrix (three-matrix with G) structure of phase643/647, type-I-like neutral term.</summary>
public sealed record Opt(
    string Id,
    string Label,
    string Origin,
    bool CoupReal = false,   // H, F (, G) real
    bool TenReal = false,    // a single real one-form: v_d = conj(v_u)
    bool VevReal = false,    // all vacuum amplitudes real
    bool HasG = false,
    bool GImag = false,      // G = i x (real antisymmetric)
    bool Kin = false,        // H = A^T A, F = A^T D A with A general complex, D real diagonal
    bool SecondH = false,    // a second real one-form with its own symmetric family matrix (kept in the G slot), amplitudes B_u, B_d
    bool SecondOpposite = false, // the second one-form has the opposite reflection type: B_d = -conj(B_u)
    int HandModel = -1,
    int HandEffective = -1,
    string Hand = "")
{
    public bool PhaseBlind => CoupReal && VevReal && !GImag && !Kin;
}

public sealed class Fam
{
    public Cx[,] H = CM.New(3), F = CM.New(3), G = CM.New(3);
    public Cx Vu = Cx.Zero, Vd = Cx.Zero, Au = Cx.Zero, Ad = Cx.Zero, Bu = Cx.Zero, Cu = Cx.Zero, Bd = Cx.Zero, Cd = Cx.Zero, VR = Cx.Zero;
    public Cx[,] A = CM.New(3);
    public Du[] D = { Du.Zero, Du.Zero, Du.Zero };
}

public sealed class GResult
{
    public required Opt Opt;
    public int Seed, ParamDim, ModelOrbit, ExtOrbit, PointShift;
    public bool OrbitInKernel = true, FamilyPreserved = true;
    public Dictionary<string, int> Rank = new();
    public Dictionary<string, int> RankWithScales = new();
}

public static class Scen
{
    private static readonly Cx Three = Cx.Real((Fr)3);

    public static Fam Read(Opt o, Func<int, Du> src, out int count)
    {
        int n = 0;
        Du R() => src(n++);
        Cx Rc(bool real) => real ? Cx.Real(R()) : new Cx(R(), R());
        Cx[,] Sym(bool real)
        {
            var m = new Cx[3, 3];
            for (int i = 0; i < 3; i++) for (int j = i; j < 3; j++) { m[i, j] = Rc(real); m[j, i] = m[i, j]; }
            return m;
        }
        var p = new Fam();
        if (o.Kin)
        {
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) p.A[i, j] = Rc(false);
            for (int i = 0; i < 3; i++) p.D[i] = R();
            Derive(p);
        }
        else
        {
            p.H = Sym(o.CoupReal);
            p.F = Sym(o.CoupReal);
        }
        if (o.SecondH) p.G = Sym(o.CoupReal);
        if (o.HasG)
            for (int i = 0; i < 3; i++)
                for (int j = i + 1; j < 3; j++)
                {
                    Cx z = o.GImag ? new Cx(Du.Zero, R()) : Rc(o.CoupReal);
                    p.G[i, j] = z; p.G[j, i] = -z;
                }
        p.Vu = Rc(o.VevReal);
        p.Vd = o.TenReal ? p.Vu.Conj() : Rc(o.VevReal);
        p.Au = Rc(o.VevReal); p.Ad = Rc(o.VevReal);
        if (o.HasG) { p.Bu = Rc(o.VevReal); p.Cu = Rc(o.VevReal); p.Bd = Rc(o.VevReal); p.Cd = Rc(o.VevReal); }
        if (o.SecondH) { p.Bu = Rc(o.VevReal); p.Bd = o.SecondOpposite ? -p.Bu.Conj() : p.Bu.Conj(); }
        p.VR = Rc(o.VevReal);
        count = n;
        return p;
    }

    private static void Derive(Fam p)
    {
        var d = CM.New(3);
        for (int i = 0; i < 3; i++) d[i, i] = Cx.Real(p.D[i]);
        p.H = CM.Mul(CM.T(p.A), p.A);
        p.F = CM.Mul(CM.T(p.A), d, p.A);
    }

    public static int ParamCount(Opt o) { Read(o, _ => Du.One, out int n); return n; }

    /// <summary>Inverse of Read, plus the quantities that must stay exactly zero for the point to remain in the scenario.</summary>
    public static (List<Du> Flat, List<Du> MustVanish) Flatten(Opt o, Fam p)
    {
        var f = new List<Du>(); var z = new List<Du>();
        void C(Cx x, bool real) { f.Add(x.Re); if (real) z.Add(x.Im); else f.Add(x.Im); }
        if (o.Kin)
        {
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) C(p.A[i, j], false);
            f.AddRange(p.D);
        }
        else
        {
            for (int i = 0; i < 3; i++) for (int j = i; j < 3; j++) C(p.H[i, j], o.CoupReal);
            for (int i = 0; i < 3; i++) for (int j = i; j < 3; j++) C(p.F[i, j], o.CoupReal);
        }
        if (o.SecondH)
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    if (j >= i) C(p.G[i, j], o.CoupReal);
                    else { var dlt = p.G[i, j] - p.G[j, i]; z.Add(dlt.Re); z.Add(dlt.Im); }
                }
        if (o.HasG)
            for (int i = 0; i < 3; i++)
                for (int j = i + 1; j < 3; j++)
                {
                    if (o.GImag) { f.Add(p.G[i, j].Im); z.Add(p.G[i, j].Re); }
                    else C(p.G[i, j], o.CoupReal);
                }
        C(p.Vu, o.VevReal);
        if (o.TenReal) { var dlt = p.Vd - p.Vu.Conj(); z.Add(dlt.Re); z.Add(dlt.Im); }
        else C(p.Vd, o.VevReal);
        C(p.Au, o.VevReal); C(p.Ad, o.VevReal);
        if (o.HasG) { C(p.Bu, o.VevReal); C(p.Cu, o.VevReal); C(p.Bd, o.VevReal); C(p.Cd, o.VevReal); }
        if (o.SecondH)
        {
            C(p.Bu, o.VevReal);
            var dlt = o.SecondOpposite ? p.Bd + p.Bu.Conj() : p.Bd - p.Bu.Conj();
            z.Add(dlt.Re); z.Add(dlt.Im);
        }
        C(p.VR, o.VevReal);
        return (f, z);
    }

    /// <summary>Sector matrices, weak-doublet family index first; coefficients from phase643 (identical to phase647 Model.Build).</summary>
    public static Mats Build(Fam p, Cx sc, Cx sn, Cx sr)
    {
        var mu = CM.Lin((p.Vu, p.H), (p.Au, p.F), (p.Bu + p.Cu, p.G));
        var mn = CM.Lin((p.Vu, p.H), (-(Three * p.Au), p.F), (p.Bu - Three * p.Cu, p.G));
        var md = CM.Lin((p.Vd, p.H), (p.Ad, p.F), (p.Bd + p.Cd, p.G));
        var me = CM.Lin((p.Vd, p.H), (-(Three * p.Ad), p.F), (p.Bd - Three * p.Cd, p.G));
        var mR = CM.Scale(p.VR, p.F);
        var mnu = CM.Scale(-Cx.One, CM.Mul(mn, CM.Inv3(mR), CM.T(mn)));
        return new Mats(CM.Scale(sc, mu), CM.Scale(sc, md), CM.Scale(sc, me), mn, CM.Scale(sn, mnu), CM.Scale(sr, mR));
    }

    /// <summary>
    /// Redundancy action near the identity. Model level (as in phase647): family rotation and one rescaling per coupling
    /// matrix against its amplitudes. Extended: in addition every rephasing that stays inside the scenario and that no
    /// low-energy quantity can see (sector-matrix rephasings, including the gauge rotation; the phase of v_R).
    /// </summary>
    public static Fam Act(Opt o, Fam p, Func<Du> t, bool ext)
    {
        var x = CM.New(3);
        if (o.CoupReal && !o.Kin)
        {
            for (int i = 0; i < 3; i++) for (int j = i + 1; j < 3; j++) { var a = Cx.Real(t()); x[i, j] = a; x[j, i] = -a; }
        }
        else
        {
            for (int i = 0; i < 3; i++) x[i, i] = new Cx(Du.Zero, t());
            for (int i = 0; i < 3; i++)
                for (int j = i + 1; j < 3; j++)
                {
                    Du a = t(), b = t();
                    x[i, j] = new Cx(a, b); x[j, i] = new Cx(-a, b);
                }
        }
        var u = CM.Add(CM.Id(3), x);
        var ut = CM.T(u);
        Cx Phase() => new Cx(Du.One, t());
        Cx Resc(bool realOnly) => Cx.One + (realOnly ? Cx.Real(t()) : new Cx(t(), t()));

        var q = new Fam { Vu = p.Vu, Vd = p.Vd, Au = p.Au, Ad = p.Ad, Bu = p.Bu, Cu = p.Cu, Bd = p.Bd, Cd = p.Cd, VR = p.VR };
        if (o.Kin)
        {
            var s = Resc(false);                 // A -> s A: H, F -> s^2 H, s^2 F
            q.A = CM.Scale(s, CM.Mul(p.A, u));
            var s2 = s * s;
            q.Vu = q.Vu / s2; q.Vd = q.Vd / s2; q.Au = q.Au / s2; q.Ad = q.Ad / s2; q.VR = q.VR / s2;
            var m = Du.One + t();                // D -> m D
            q.D = p.D.Select(d => m * d).ToArray();
            var mc = Cx.Real(m);
            q.Au = q.Au / mc; q.Ad = q.Ad / mc; q.VR = q.VR / mc;
            Derive(q);
        }
        else if (o.SecondH && !o.SecondOpposite)
        {
            // two real one-forms of the same kind: any real invertible mixing of them is a field redefinition
            Du a = Du.One + t(), b = t(), c = t(), d = Du.One + t();
            var h1 = CM.Mul(ut, p.H, u); var h2 = CM.Mul(ut, p.G, u);
            q.H = CM.Lin((Cx.Real(a), h1), (Cx.Real(b), h2));
            q.G = CM.Lin((Cx.Real(c), h1), (Cx.Real(d), h2));
            var det = (a * d - b * c).Inv();
            // (Vu, Bu) -> (Vu, Bu) m^-1 keeps Vu H + Bu H2 fixed; the conjugate amplitudes transform alike because m is real
            Cx Row1(Cx x, Cx y) => Cx.Real(det) * (Cx.Real(d) * x - Cx.Real(c) * y);
            Cx Row2(Cx x, Cx y) => Cx.Real(det) * (Cx.Real(a) * y - Cx.Real(b) * x);
            (q.Vu, q.Bu) = (Row1(p.Vu, p.Bu), Row2(p.Vu, p.Bu));
            (q.Vd, q.Bd) = (Row1(p.Vd, p.Bd), Row2(p.Vd, p.Bd));
            var mu = Resc(o.CoupReal);
            q.F = CM.Scale(mu, CM.Mul(ut, p.F, u));
            q.Au = q.Au / mu; q.Ad = q.Ad / mu; q.VR = q.VR / mu;
        }
        else
        {
            var lam = Resc(o.CoupReal || o.TenReal);
            q.H = CM.Scale(lam, CM.Mul(ut, p.H, u));
            q.Vu = q.Vu / lam; q.Vd = q.Vd / lam;
            if (o.SecondH)
            {
                var l2 = Resc(true);
                q.G = CM.Scale(l2, CM.Mul(ut, p.G, u));
                q.Bu = q.Bu / l2; q.Bd = q.Bd / l2;
            }
            var mu = Resc(o.CoupReal);
            q.F = CM.Scale(mu, CM.Mul(ut, p.F, u));
            q.Au = q.Au / mu; q.Ad = q.Ad / mu; q.VR = q.VR / mu;
        }
        if (o.HasG)
        {
            var nu = Resc(o.CoupReal);
            q.G = CM.Scale(nu, CM.Mul(ut, p.G, u));
            q.Bu = q.Bu / nu; q.Cu = q.Cu / nu; q.Bd = q.Bd / nu; q.Cd = q.Cd / nu;
        }
        if (ext && !o.VevReal)
        {
            var tu = t();
            var pu = new Cx(Du.One, tu);
            var pd = o.TenReal ? new Cx(Du.One, -tu) : Phase();
            q.Vu = q.Vu * pu; q.Au = q.Au * pu; q.Bu = q.Bu * pu; q.Cu = q.Cu * pu;
            q.Vd = q.Vd * pd; q.Ad = q.Ad * pd; q.Bd = q.Bd * pd; q.Cd = q.Cd * pd;
            q.VR = q.VR * Phase();
        }
        return q;
    }

    /// <summary>
    /// The rational point of (seed, salt). If the heavy matrix v_R F is singular there (a special point: the
    /// type-I-like term does not exist), the salt is shifted by 1000 until it is not; the shift is reported.
    /// </summary>
    public static (Fr[] V, int Shift) PointWithShift(Opt o, int seed, int salt)
    {
        int n = ParamCount(o);
        for (int shift = 0; shift < 20; shift++)
        {
            var v = Runner.Point(n, seed, salt + 1000 * shift);
            var p = Read(o, i => Du.Const(v[i]), out _);
            if (!CM.Det3(CM.Scale(p.VR, p.F)).IsExactZero) return (v, shift);
        }
        throw new InvalidOperationException("no regular point found");
    }

    public static Fr[] Point(Opt o, int seed, int salt) => PointWithShift(o, seed, salt).V;

    public static Mats BuildConst(Opt o, Fr[] v) => Build(Read(o, i => Du.Const(v[i]), out _), Cx.One, Cx.One, Cx.One);

    public static GResult Run(Opt o, int seed, int salt)
    {
        int n = ParamCount(o);
        var (v, shift) = PointWithShift(o, seed, salt);
        int tot = n + 3;
        var res = new GResult { Opt = o, Seed = seed, ParamDim = n, PointShift = shift };
        var p = Read(o, i => Du.Var(v[i], i, tot), out _);
        Cx Aux(int k) => Cx.Real(Du.Var(Fr.One, n + k, tot));
        var inv = Model.Invariants(Build(p, Aux(0), Aux(1), Aux(2)));
        Fr[] Grad(Du d, int len)
        {
            var g = new Fr[len];
            for (int i = 0; i < len; i++) g[i] = d.G is null ? Fr.Zero : d.G[i];
            return g;
        }
        foreach (var (id, _, prefixes, _, _) in Model.Levels)
        {
            var rows = inv.Where(x => prefixes.Any(pre => x.Name.StartsWith(pre, StringComparison.Ordinal))).ToList();
            res.Rank[id] = Lin.Rank(rows.Select(x => Grad(x.Val, n)));
            int extra = id is "Q" or "C" ? 1 : 2;
            if (id != "L25") res.RankWithScales[id] = Lin.Rank(rows.Select(x => Grad(x.Val, n + extra)));
        }

        var pc = Read(o, i => Du.Const(v[i]), out _);
        foreach (bool ext in new[] { false, true })
        {
            int tn = 0;
            Act(o, pc, () => { tn++; return Du.Zero; }, ext);
            int k = 0;
            var (flat, zero) = Flatten(o, Act(o, pc, () => Du.Var(Fr.Zero, k++, tn), ext));
            if (flat.Count != n) throw new InvalidOperationException("flatten/read mismatch");
            for (int i = 0; i < n; i++)
                if (!(flat[i].V - v[i]).IsZero) throw new InvalidOperationException("action is not the identity at t = 0");
            foreach (var d in zero)
                if (!d.V.IsZero || (d.G is not null && d.G.Any(c => !c.IsZero))) res.FamilyPreserved = false;
            var gen = flat.Select(d => Grad(d, tn)).ToArray();
            int rank = Lin.Rank(gen);
            if (ext) res.ExtOrbit = rank; else res.ModelOrbit = rank;
            if (!ext) continue;
            foreach (var (_, val) in inv)
            {
                if (val.G is null) continue;
                for (int tt = 0; tt < tn; tt++)
                {
                    Fr sum = Fr.Zero;
                    for (int i = 0; i < n; i++)
                        if (!val.G[i].IsZero && !gen[i][tt].IsZero) sum += val.G[i] * gen[i][tt];
                    if (!sum.IsZero) res.OrbitInKernel = false;
                }
            }
        }
        return res;
    }

    // ---------------------------------------------------------------- explicit relations (real matrices)

    public static Fr[,] RealPart(Cx[,] m, out bool isReal)
    {
        var r = new Fr[3, 3]; isReal = true;
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) { r[i, j] = m[i, j].Re.V; isReal &= m[i, j].Im.V.IsZero; }
        return r;
    }

    private static Fr[] PMul(Fr[] a, Fr[] b)
    {
        var r = Enumerable.Repeat(Fr.Zero, a.Length + b.Length - 1).ToArray();
        for (int i = 0; i < a.Length; i++) for (int j = 0; j < b.Length; j++) r[i + j] += a[i] * b[j];
        return r;
    }

    private static Fr[] PSum(int deg, params (Fr c, Fr[] p)[] terms)
    {
        var r = Enumerable.Repeat(Fr.Zero, deg + 1).ToArray();
        foreach (var (c, p) in terms) for (int i = 0; i < p.Length; i++) r[i] += c * p[i];
        return r;
    }

    private static Fr T1(Fr[,] a) => Mx.Tr(a);
    private static Fr T2(Fr[,] a, Fr[,] b) => Mx.Tr(Mx.Mul(a, b));
    private static Fr T3(Fr[,] a, Fr[,] b, Fr[,] c) => Mx.Tr(Mx.Mul(Mx.Mul(a, b), c));

    /// <summary>The quadratic and cubic signed-trace polynomials in alpha, with beta = b0 + b1 alpha.</summary>
    private static (Fr[] Quad, Fr[] Cub) Polys(Fr[,] mu, Fr[,] md, Fr[,] me, Fr[] beta)
    {
        Fr[] alpha = { Fr.Zero, Fr.One };
        var a2 = PMul(alpha, alpha); var ab = PMul(alpha, beta); var b2 = PMul(beta, beta);
        var quad = PSum(2, (T2(mu, mu), a2), ((Fr)2 * T2(mu, md), ab), (T2(md, md), b2), (-T2(me, me), new[] { Fr.One }));
        var cub = PSum(3, (T3(mu, mu, mu), PMul(a2, alpha)), ((Fr)3 * T3(mu, mu, md), PMul(a2, beta)), ((Fr)3 * T3(mu, md, md), PMul(alpha, b2)),
            (T3(md, md, md), PMul(b2, beta)), (-T3(me, me, me), new[] { Fr.One }));
        return (quad, cub);
    }

    /// <summary>phase647's S3 relation: Resultant_alpha(q, c) with beta = (t_e - alpha t_u)/t_d.</summary>
    public static Fr? Resultant(Fr[,] mu, Fr[,] md, Fr[,] me)
    {
        Fr tu = T1(mu), td = T1(md), te = T1(me);
        if (td.IsZero) return null; // special point: beta is not fixed by the traces
        var (quad, cub) = Polys(mu, md, me, new[] { te / td, -(tu / td) });
        var syl = new Fr[5, 5];
        for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) syl[i, j] = Fr.Zero;
        for (int r = 0; r < 3; r++) for (int k = 0; k <= 2; k++) syl[r, r + k] = quad[2 - k];
        for (int r = 0; r < 2; r++) for (int k = 0; k <= 3; k++) syl[3 + r, r + k] = cub[3 - k];
        return Lin.Det(syl);
    }

    /// <summary>
    /// Single real one-form with real vacuum: M_e = alpha M_u + (1 - alpha) M_d. alpha from the traces; the quadratic
    /// and cubic signed-trace polynomials must both vanish there (two relations).
    /// </summary>
    public static (Fr Quad, Fr Cub)? SingleFormRelations(Fr[,] mu, Fr[,] md, Fr[,] me)
    {
        Fr tu = T1(mu), td = T1(md), te = T1(me);
        if ((tu - td).IsZero) return null; // special point: alpha is not fixed by the traces
        var alpha = (te - td) / (tu - td);
        var (quad, cub) = Polys(mu, md, me, new[] { Fr.One, -Fr.One });
        Fr Eval(Fr[] p) { Fr s = Fr.Zero; for (int i = p.Length - 1; i >= 0; i--) s = s * alpha + p[i]; return s; }
        return (Eval(quad), Eval(cub));
    }
}
