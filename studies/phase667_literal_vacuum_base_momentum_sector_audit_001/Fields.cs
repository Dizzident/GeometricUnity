using System.Numerics;
using P665;
using P666;

namespace P667;

/// <summary>Gaussian rational.</summary>
public readonly struct GQ
{
    public readonly Q Re, Im;
    public GQ(Q re, Q im) { Re = re; Im = im; }
    public bool IsZero => Re.IsZero && Im.IsZero;
    public static GQ operator +(GQ a, GQ b) => new(a.Re + b.Re, a.Im + b.Im);
    public static GQ operator *(GQ a, Q c) => new(a.Re * c, a.Im * c);
    public GQ TimesI() => new(-Im, Re);
    public static implicit operator GQ(Q q) => new(q, Q.Zero);
}

/// <summary>Vector-valued polynomial in the frame momentum p_0..p_3 (exponent slots 0..3) and in the frame components
/// e^0..e^3 of a constant vector (slots 4..7), Gaussian-rational coefficients, sparse. Monomial key: 4 bits per slot.
/// Left-invariant operators on modes exp(i k.b) F(kA, A^-1 eps):  e_m -> i p_m ;  S -> (pS)_a d/dp_a - (S e)^a d/de^a.</summary>
public sealed class PF
{
    public readonly Dictionary<int, Dictionary<int, GQ>> D = new();
    public static int Key(params int[] ex) { int k = 0; for (int i = 0; i < ex.Length; i++) k |= ex[i] << (4 * i); return k; }
    public static int Exp(int key, int slot) => (key >> (4 * slot)) & 15;
    public void Add(int mono, int idx, GQ v)
    {
        if (v.IsZero) return;
        if (!D.TryGetValue(mono, out var d)) D[mono] = d = new();
        var nv = d.TryGetValue(idx, out var o) ? o + v : v;
        if (nv.IsZero) { d.Remove(idx); if (d.Count == 0) D.Remove(mono); } else d[idx] = nv;
    }
    public bool IsZero => D.Count == 0;
    public int TermCount => D.Values.Sum(d => d.Count);
    public IEnumerable<(int mono, int idx, GQ v)> Terms() { foreach (var (m, d) in D) foreach (var (i, v) in d) yield return (m, i, v); }
    public PF Plus(PF o, Q f) { var r = new PF(); foreach (var (m, i, v) in Terms()) r.Add(m, i, v); foreach (var (m, i, v) in o.Terms()) r.Add(m, i, v * f); return r; }
    public bool Same(PF o) => Plus(o, -Q.One).IsZero;
    public PF Scale(Q f) { var r = new PF(); foreach (var (m, i, v) in Terms()) r.Add(m, i, v * f); return r; }
    public PF TimesI() { var r = new PF(); foreach (var (m, i, v) in Terms()) r.Add(m, i, v.TimesI()); return r; }
    public PF MulVar(int slot) { var r = new PF(); foreach (var (m, i, v) in Terms()) { if (Exp(m, slot) == 15) throw new InvalidOperationException("exponent overflow"); r.Add(m + (1 << (4 * slot)), i, v); } return r; }
    /// <summary>Apply a linear map given by integer columns, times a rational factor.</summary>
    public PF Apply(Action<int, Action<int, long>> column, Q factor)
    {
        var r = new PF();
        foreach (var (m, i, v) in Terms()) { var vv = v * factor; column(i, (row, x) => r.Add(m, row, vv * (Q)x)); }
        return r;
    }
    public PF Map(Func<int, int> reindex, Func<int, Q> weight) { var r = new PF(); foreach (var (m, i, v) in Terms()) r.Add(m, reindex(i), v * weight(i)); return r; }
    public PF DerivS(Q[,] S)
    {
        var r = new PF();
        foreach (var (m, i, v) in Terms())
            for (int a = 0; a < 4; a++)
            {
                int ka = Exp(m, a);
                if (ka > 0) for (int b = 0; b < 4; b++) if (!S[b, a].IsZero) { if (b != a && Exp(m, b) == 15) throw new InvalidOperationException("exponent overflow"); r.Add(m - (1 << (4 * a)) + (1 << (4 * b)), i, v * (S[b, a] * (Q)ka)); }
                int ke = Exp(m, 4 + a);
                if (ke > 0) for (int b = 0; b < 4; b++) if (!S[a, b].IsZero) r.Add(m - (1 << (4 * (4 + a))) + (1 << (4 * (4 + b))), i, v * (-S[a, b] * (Q)ke));
            }
        return r;
    }
    /// <summary>Restriction to the ray p_0 = p_1 = p_2 = 0 (no dependence on e allowed): power of p_3 -> vector.</summary>
    public PF RestrictRay()
    {
        var r = new PF();
        foreach (var (m, i, v) in Terms()) { if ((m >> 16) != 0) throw new InvalidOperationException("e-dependence"); if ((m & 0xFFF) == 0) r.Add(m, i, v); }
        return r;
    }
    public SortedSet<int> MomentumDegrees() { var s = new SortedSet<int>(); foreach (var m in D.Keys) s.Add(Exp(m, 0) + Exp(m, 1) + Exp(m, 2) + Exp(m, 3)); return s; }
}

/// <summary>First-order operators of one geometry and one Clifford sign on polynomial mode functions.</summary>
public sealed class Calc
{
    const int NAX = Cl.NAX, NM = Cl.NM;
    public readonly Geo Geo; public readonly Cl Cl;
    readonly (long[,] A, long D)[] _lam = new (long[,], long)[4];
    public readonly (long[,] A, long D)[] Kint = new (long[,], long)[6];
    public readonly Q[][,] S4 = new Q[Geo.NG][,];
    public Calc(Geo geo, Cl cl)
    {
        Geo = geo; Cl = cl;
        for (int m = 0; m < 4; m++) _lam[m] = Geo.IntScaled(geo.Lam[m]);
        for (int k = 0; k < 6; k++) Kint[k] = Geo.IntScaled(geo.K[k]);
        for (int a = 0; a < Geo.NG; a++) S4[a] = geo.M4(a);
    }
    /// <summary>Derivation action of A on the Clifford factor alone: column J of e_J -> [s(A), e_J].</summary>
    public static void ClRhoColumn(long[,] A, int J, Action<int, long> emit)
    {
        for (int c = 0; c < NAX; c++)
        {
            if ((J >> c & 1) == 0) continue;
            for (int d = 0; d < NAX; d++)
            {
                if ((J >> d & 1) == 1 || A[d, c] == 0) continue;
                int lo = Math.Min(c, d), hi = Math.Max(c, d); int between = ((1 << hi) - 1) & ~((1 << (lo + 1)) - 1);
                long sgn = (Cl.Pop(J & between) & 1) == 0 ? 1 : -1;
                emit(J ^ 1 << c ^ 1 << d, sgn * A[d, c]);
            }
        }
    }
    public PF RhoV(Q[,] A, PF f) { var (ai, d) = Geo.IntScaled(A); return f.Apply((i, e) => Curved.RhoColumn(ai, i, e), Q.F(1, d)); }
    public PF RhoC(Q[,] A, PF f) { var (ai, d) = Geo.IntScaled(A); return f.Apply((i, e) => ClRhoColumn(ai, i, e), Q.F(1, d)); }
    /// <summary>nabla along the scaled basis element a of m; vKind true for V-valued, false for Clifford-valued functions.</summary>
    public PF Nabla(int a, PF f, bool vKind)
    {
        if (a >= 4) return f.DerivS(S4[a]);
        var (ai, d) = _lam[a];
        var conn = vKind ? f.Apply((i, e) => Curved.RhoColumn(ai, i, e), Q.F(1, d)) : f.Apply((i, e) => ClRhoColumn(ai, i, e), Q.F(1, d));
        return f.MulVar(a).TimesI().Plus(conn, Q.One);
    }
    /// <summary>d_B of a Clifford-valued function: V-valued, UPPER components t^A = g^AA nabla_A eps0.</summary>
    public PF DB(PF eps0)
    {
        var acc = new PF();
        for (int a = 0; a < NAX; a++) { int aa = a; acc = acc.Plus(Nabla(a, eps0, false).Map(j => aa * NM + j, _ => Q.One), Q.F(1, Geo.G[a])); }
        return acc;
    }
    public PF Sigma(int axis, PF t, Q factor) => t.Apply((i, e) => Cl.TildeColumn(Cl.Op.S, axis, i, e), factor / (Q)Geo.G[axis]);
    public PF SigmaCov(Q[] cov, PF t) { var acc = new PF(); for (int c = 0; c < NAX; c++) if (!cov[c].IsZero) acc = acc.Plus(Sigma(c, t, cov[c]), Q.One); return acc; }
    /// <summary>sum_A sigma(theta^A) nabla_A t: V-valued (upper components) to LOWER components.</summary>
    public PF SigmaNabla(PF t)
    {
        var acc = new PF();
        for (int a = 0; a < NAX; a++) acc = acc.Plus(Sigma(a, Nabla(a, t, true), Q.One), Q.One);
        return acc;
    }
    /// <summary>E3A of the two-form with components [R(e_a,e_b), eps0] (a &lt; b): LOWER components.</summary>
    public PF E3ACurv(PF eps0)
    {
        var acc = new PF();
        for (int a = 0; a < NAX; a++)
            for (int b = a + 1; b < NAX; b++)
            {
                var r = Geo.Rmat(a, b); if (Lin.IsZero(r)) continue;
                var w = RhoC(r, eps0); if (w.IsZero) continue;
                int bb = b;
                var tv = w.Map(j => bb * NM + j, _ => Q.F(1, Geo.G[bb]));
                acc = acc.Plus(Sigma(a, tv, Q.One), Q.One);
            }
        return acc;
    }
    public PF C(PF t) { var acc = new PF(); for (int m = 0; m < 4; m++) acc = acc.Plus(Sigma(m, RhoV(Geo.Lam[m], t), Q.One), Q.One); return acc; }
    /// <summary>The isotropy term from equivariance: on the ray p = omega theta^3 the transverse derivative is
    /// d/dp_a Psi = - rho(K) Psi / (omega K^3_a) for the generator K with K^3_a != 0, so
    /// sum_A sigma(theta^A) (omega (M_A)^3_a) d/dp_a = - sum_A sum_a ((M_A)^3_a / (K_a)^3_a) sigma(theta^A) rho(K_a).</summary>
    public List<(int axis, int k, Q coef)> IsotropyTerms()
    {
        var res = new List<(int, int, Q)>();
        for (int a = 0; a < 3; a++)
        {
            int k = -1; for (int kk = 0; kk < 6; kk++) if (!S4[Geo.NM + kk][3, a].IsZero) { if (k >= 0) throw new InvalidOperationException("two generators move the ray along one axis"); k = kk; }
            if (k < 0) throw new InvalidOperationException("no generator");
            for (int ax = 4; ax < NAX; ax++) if (!S4[ax][3, a].IsZero) res.Add((ax, k, -S4[ax][3, a] / S4[Geo.NM + k][3, a]));
        }
        return res;
    }
    public PF CK(PF t, Q kappaScale) { var acc = new PF(); foreach (var (ax, k, coef) in IsotropyTerms()) acc = acc.Plus(Sigma(ax, RhoV(Geo.K[k], t), coef * kappaScale), Q.One); return acc; }
    public PF TildeN(PF t, bool prime) => t.Apply((i, e) => Cl.TildeColumn(prime ? Cl.Op.Np : Cl.Op.N, -1, i, e), Q.One);
    public PF Lower(PF up) => up.Map(i => i, i => (Q)Geo.G[i / NM]);

    // ---------------- test fields (Clifford-valued, equivariant under the full isotropy algebra)
    public List<(string name, PF f)> TestFields()
    {
        var eta = Geo.Eta; var res = new List<(string, PF)>();
        int[] E(int a, int n = 1) { var e = new int[4]; e[a] = n; return e; }
        var e1 = new PF(); for (int a = 0; a < 4; a++) e1.Add(PF.Key(E(a)), 1 << a, (Q)eta[a]);
        var e2 = new PF(); for (int a = 0; a < 4; a++) e2.Add(PF.Key(E(a)), (1 << a) | (1 << 13), (Q)eta[a]);
        var e3 = new PF();
        for (int a = 0; a < 4; a++)
            for (int b = 0; b < 4; b++)
            {
                var nm = new Q[5, 5]; nm[a, b] = eta[a]; var co = Geo.Coords(nm);
                var ex = new int[4]; ex[a]++; ex[b]++;
                for (int ax = 4; ax < NAX; ax++) { var v = co[ax] / Geo.Sc[ax]; if (!v.IsZero) e3.Add(PF.Key(ex), 1 << ax, v); }
            }
        var e4 = new PF();
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) { var ex = new int[4]; ex[a]++; ex[b] += 2; e4.Add(PF.Key(ex), 1 << a, (Q)(eta[a] * eta[b])); }
        res.Add(("p-slash", e1)); res.Add(("p-slash Gamma_I", e2)); res.Add(("Gamma(p.p)", e3)); res.Add(("xi p-slash", e4));
        return res;
    }
    /// <summary>OWN additional test fields: V-valued equivariant polynomial fields that are not images d_B eps0
    /// (upper components): p (x) 1, p (x) p-slash, xi T0, N_p (x) p-slash (N_p = eta^-1 p^t p as a fibre vector).</summary>
    public List<(string name, PF f)> VTestFields()
    {
        var eta = Geo.Eta; var res = new List<(string, PF)>();
        int[] E(int a, int n = 1) { var e = new int[4]; e[a] = n; return e; }
        var v1 = new PF(); for (int a = 0; a < 4; a++) v1.Add(PF.Key(E(a)), a * NM, (Q)eta[a]);
        var v2 = new PF(); for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) { var ex = new int[4]; ex[a]++; ex[b]++; v2.Add(PF.Key(ex), a * NM + (1 << b), (Q)(eta[a] * eta[b])); }
        var v3 = new PF(); for (int c = 0; c < 4; c++) for (int a = 0; a < NAX; a++) v3.Add(PF.Key(E(c, 2)), a * NM + (1 << a), Q.F(eta[c], Geo.G[a]));
        var v4 = new PF();
        for (int a = 0; a < 4; a++)
            for (int b = 0; b < 4; b++)
            {
                var nm = new Q[5, 5]; nm[a, b] = eta[a]; var co = Geo.Coords(nm);
                for (int ax = 4; ax < NAX; ax++)
                {
                    var v = co[ax] / Geo.Sc[ax]; if (v.IsZero) continue;
                    for (int d = 0; d < 4; d++) { var ex = new int[4]; ex[a]++; ex[b]++; ex[d]++; v4.Add(PF.Key(ex), ax * NM + (1 << d), v * (Q)eta[d]); }
                }
            }
        res.Add(("p (x) 1", v1)); res.Add(("p (x) p-slash", v2)); res.Add(("xi T0", v3)); res.Add(("N_p (x) p-slash", v4));
        return res;
    }
    public bool EquivariantC(PF f) { for (int k = 0; k < 6; k++) if (!f.DerivS(S4[Geo.NM + k]).Plus(RhoC(Geo.K[k], f), Q.One).IsZero) return false; return true; }
    public bool EquivariantV(PF f) { for (int k = 0; k < 6; k++) if (!f.DerivS(S4[Geo.NM + k]).Plus(RhoV(Geo.K[k], f), Q.One).IsZero) return false; return true; }

    /// <summary>The ray-gauge operator A_nu omega d/domega + i omega B + C + kappaScale * C_K applied to a ray function
    /// (polynomial in p_3 only), LOWER components.</summary>
    public PF RayOperator(PF ray, Q kappaScale)
    {
        var acc = new PF();
        foreach (var (mono, d) in ray.D)
        {
            int n3 = PF.Exp(mono, 3); var f = new PF(); foreach (var (i, v) in d) f.Add(mono, i, v);
            if (n3 > 0) acc = acc.Plus(SigmaCov(Geo.Nu, f), (Q)n3);
            acc = acc.Plus(Sigma(3, f.MulVar(3).TimesI(), Q.One), Q.One);
            acc = acc.Plus(C(f), Q.One);
            if (!kappaScale.IsZero) acc = acc.Plus(CK(f, kappaScale), Q.One);
        }
        return acc;
    }
}
