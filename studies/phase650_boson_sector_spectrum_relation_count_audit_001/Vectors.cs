using Phase633;
using Phase639;
using Du = Phase647.Du;
using Rng = Phase647.Rng;
using S641 = Phase641.Study;
using F5 = Phase641.F5;

namespace Phase650;

/// <summary>A decomposition of the 45-dimensional algebra into sectors invariant under an unbroken subalgebra.</summary>
public sealed class Decomp
{
    public readonly string[] Names;
    public readonly int[] Dims;
    public readonly List<Fr[]>[] Bases;
    public readonly Fr[][,] Proj;

    public Decomp(params (string name, List<Fr[]> basis)[] sectors)
    {
        var all = sectors.SelectMany(s => s.basis).ToList();
        if (all.Count != Alg.NG || Mx.Rank(all) != Alg.NG) throw new InvalidOperationException($"sector decomposition incomplete: {all.Count} vectors, rank {Mx.Rank(all)}");
        var b = Alg.Columns(all);
        var binv = Lx.Inverse(b);
        Names = sectors.Select(s => s.name).ToArray();
        Dims = sectors.Select(s => s.basis.Count).ToArray();
        Bases = sectors.Select(s => s.basis).ToArray();
        Proj = new Fr[sectors.Length][,];
        int off = 0;
        for (int s = 0; s < sectors.Length; s++)
        {
            var p = Mx.Zero(Alg.NG);
            for (int j = off; j < off + Dims[s]; j++)
                for (int r = 0; r < Alg.NG; r++)
                {
                    if (b[r, j].IsZero) continue;
                    for (int c = 0; c < Alg.NG; c++) if (!binv[j, c].IsZero) p[r, c] += b[r, j] * binv[j, c];
                }
            Proj[s] = p;
            off += Dims[s];
        }
    }

    public int Index(string name) => Array.IndexOf(Names, name);

    public bool Commutes(Fr[,] m) => Proj.All(p => Mx.Eq(Alg.MatMul(p, m), Alg.MatMul(m, p)));

    /// <summary>The value c with M P = c P, or null if M is not a scalar on the sector.</summary>
    public Fr? ScalarOn(int s, Fr[,] m)
    {
        var mp = Alg.MatMul(m, Proj[s]);
        var tr = Fr.Zero;
        for (int i = 0; i < Alg.NG; i++) tr += mp[i, i];
        var c = tr / Alg.Q(Dims[s]);
        return Mx.Eq(mp, Mx.Scale(c, Proj[s])) ? c : null;
    }

    public Du Trace(int s, Du[,] m)
    {
        var p = Proj[s];
        var t = Du.Zero;
        for (int a = 0; a < Alg.NG; a++)
            for (int b = 0; b < Alg.NG; b++)
                if (!p[b, a].IsZero) t += p[b, a] * m[a, b];
        return t;
    }

    public Du Trace2(int s, Du[,] m)
    {
        var p = Proj[s];
        var rows = new Du[Alg.NG];
        Parallel.For(0, Alg.NG, new ParallelOptions { MaxDegreeOfParallelism = 4 }, a =>
        {
            var t = Du.Zero;
            for (int c = 0; c < Alg.NG; c++)
            {
                // (P M)[a,c] * M[c,a]
                var pm = Du.Zero;
                for (int b = 0; b < Alg.NG; b++) if (!p[a, b].IsZero) pm += p[a, b] * m[b, c];
                t += pm * m[c, a];
            }
            rows[a] = t;
        });
        var total = Du.Zero;
        foreach (var r in rows) total += r;
        return total;
    }
}

public sealed record Model(string Name, int[] Free, (int from, int to)[] Ties, string Description);

/// <summary>Vector mass-squared operator kappa^-1 mu on so(6,4), stage by stage, with exact Jacobians.</summary>
public static class Vec
{
    // parameter layout
    public const int G4 = 0, GL = 1, GR = 2, GP = 3, F2 = 4, Th5 = 5, Th10 = 13, L1 = 17, L2 = 18, M2 = 19, NP = 20;
    public static readonly string[] ParamNames =
    {
        "g4^2", "gL^2", "gR^2", "gp^2", "f^2", "t[W:ReOmega]", "t[W:ImOmega]", "t[CL:0]", "t[CL:1]", "t[B2:0]", "t[B2:1]", "t[B4:0]", "t[B4:1]",
        "phi1[e8]", "phi1[e9]", "phi2[e8]", "phi2[e9]", "l1", "l2", "m2",
    };

    public static readonly List<long[]> B5 = new();
    public static readonly List<string> B5Name = new();
    public static long[] B5Norm = Array.Empty<long>();
    private static readonly List<(int i, int j, Fr[,] m)> S5 = new();
    private static Fr[,] _s88 = Mx.Zero(1), _s89 = Mx.Zero(1), _s99 = Mx.Zero(1), _fForm = Mx.Zero(1);
    public static List<Fr[]> Su3Coords = new(), Singlets = new(), Triplets = new();
    public static Decomp StageA = null!, StageB = null!, StageC = null!;
    public static int FixedDimFive, FixedDimTen;

    public static void Init()
    {
        // vacuum-value basis: the su(3)+u(1)_em-fixed subspace of Lambda^5, component by component
        var ops = S641.Su3.Append(Alg.Qem).Select(x => (Func<Fr[], Fr[]>)(v => Alg.Act5(x, v))).ToList();
        var allFixed = Alg.KernelIn(Enumerable.Range(0, F5.Dim).Select(k => Alg.Unit(F5.Dim, k)).ToList(), ops);
        FixedDimFive = allFixed.Count;
        foreach (var name in new[] { "W", "CL", "B2", "B4" })
        {
            var comp = S641.Components.Single(c => c.Name == name);
            var fx = Alg.KernelIn(comp.Basis.Select(Alg.ToFr).ToList(), ops);
            if (fx.Count != 2) throw new InvalidOperationException($"fixed subspace of {name} has dimension {fx.Count}");
            Fr[] b0, b1;
            if (name == "W")
            {
                b0 = Alg.ToFr(S641.V0); b1 = Alg.ToFr(S641.ImOmega);
                if (Mx.Rank(new[] { fx[0], fx[1], b0, b1 }) != 2) throw new InvalidOperationException("Re/Im Omega do not span the fixed plane of W");
            }
            else
            {
                b0 = fx[0];
                var c = Lx.Dot(fx[0], fx[1]) / Lx.Dot(fx[0], fx[0]);
                b1 = fx[1].Select((x, i) => x - c * fx[0][i]).ToArray();
            }
            B5.Add(Alg.ToIntegerVector(b0)); B5Name.Add(name + ":0");
            B5.Add(Alg.ToIntegerVector(b1)); B5Name.Add(name + ":1");
        }
        B5Norm = B5.Select(b => F5.Dot(b, b)).ToArray();
        var ten = Enumerable.Range(0, 10).Select(k => Alg.Unit(10, k)).ToList();
        FixedDimTen = Alg.KernelIn(ten, S641.Su3.Append(Alg.Qem).Select(x => (Func<Fr[], Fr[]>)(v => Lx.MulVec(x, v)))).Count;

        // Gram-type matrices S_ij[a,b] = <rho_a b_i, rho_b b_j> (+ transpose for i != j)
        var u = B5.Select(b => Alg.Gen.Select(g => Alg.Act5L(g, b)).ToArray()).ToArray();
        for (int i = 0; i < B5.Count; i++)
            for (int j = i; j < B5.Count; j++)
            {
                var m = Mx.Zero(Alg.NG);
                bool any = false;
                for (int a = 0; a < Alg.NG; a++)
                    for (int b = 0; b < Alg.NG; b++)
                    {
                        long v = F5.Dot(u[i][a], u[j][b]);
                        if (i != j) v += F5.Dot(u[j][a], u[i][b]);
                        if (v != 0) { m[a, b] = Alg.Q(v); any = true; }
                    }
                if (any) S5.Add((i, j, m));
            }
        Fr[,] Ten(int i, int j)
        {
            var m = Mx.Zero(Alg.NG);
            for (int a = 0; a < Alg.NG; a++)
                for (int b = 0; b < Alg.NG; b++)
                {
                    var v = Fr.Zero;
                    for (int r = 0; r < 10; r++)
                    {
                        v += Alg.Gen[a][r, i] * Alg.Gen[b][r, j];
                        if (i != j) v += Alg.Gen[a][r, j] * Alg.Gen[b][r, i];
                    }
                    m[a, b] = v;
                }
            return m;
        }
        _s88 = Ten(8, 8); _s89 = Ten(8, 9); _s99 = Ten(9, 9);
        _fForm = Mx.Zero(Alg.NG);
        for (int a = 0; a < Alg.NG; a++) if (Alg.GenBlock[a] == 3) _fForm[a, a] = Alg.GenNorm[a];

        // sectors
        var basis = Enumerable.Range(0, Alg.NG).Select(k => Alg.Unit(Alg.NG, k)).ToList();
        var adSu3 = S641.Su3.Select(Alg.AdOf).ToList();
        Su3Coords = S641.Su3.Select(Alg.Coords).ToList();
        Singlets = Alg.KernelIn(basis, adSu3.Select(m => (Func<Fr[], Fr[]>)(v => Lx.MulVec(m, v))));
        // trace-form orthogonal complement of singlets + octet
        var weighted = Singlets.Concat(Su3Coords).Select(v => v.Select((x, a) => x * Alg.GenNorm[a]).ToArray()).ToList();
        Triplets = Alg.ComplementIn(basis, weighted);
        var adY = Alg.AdOf(Alg.Yg);
        var adQ = Alg.AdOf(Alg.Qem);
        Func<Fr[], Fr[]> Sq(Fr[,] m) => v => Lx.MulVec(m, Lx.MulVec(m, v)).Select(x => -x).ToArray();
        List<Fr[]> Pick(List<Fr[]> space, Fr[,] m, Fr val)
        {
            var parts = S641.Split(space, Sq(m), new[] { Fr.Zero, Alg.Q(1, 36), Alg.Q(1, 9), Alg.Q(4, 9), Alg.Q(25, 36), Fr.One, Alg.Q(16, 9) });
            var hit = parts.Where(p => p.val == val).ToList();
            return hit.Count == 1 ? hit[0].sub : new List<Fr[]>();
        }
        var kIdx = basis.Where((_, a) => Alg.GenBlock[a] != 3).ToList();
        var pIdx = basis.Where((_, a) => Alg.GenBlock[a] == 3).ToList();
        StageA = new Decomp(("k", kIdx), ("p (6;2,2)", pIdx));
        StageB = new Decomp(
            ("su(3) octet (8,1,0)", Su3Coords),
            ("colour singlets Y=0: su(2)_L + Y + Z'", Pick(Singlets, adY, Fr.Zero)),
            ("W_R (1,1,|Y|=1)", Pick(Singlets, adY, Fr.One)),
            ("X (3,1,|Y|=2/3)", Pick(Triplets, adY, Alg.Q(4, 9))),
            ("P1 (3,2,|Y|=1/6)", Pick(Triplets, adY, Alg.Q(1, 36))),
            ("P5 (3,2,|Y|=5/6)", Pick(Triplets, adY, Alg.Q(25, 36))));
        StageC = new Decomp(
            ("su(3) octet", Su3Coords),
            ("colour singlets Q=0", Pick(Singlets, adQ, Fr.Zero)),
            ("colour singlets |Q|=1", Pick(Singlets, adQ, Fr.One)),
            ("colour triplets |Q|=2/3", Pick(Triplets, adQ, Alg.Q(4, 9))),
            ("colour triplets |Q|=1/3", Pick(Triplets, adQ, Alg.Q(1, 9))),
            ("colour triplets |Q|=4/3", Pick(Triplets, adQ, Alg.Q(16, 9))));
    }

    /// <summary>Mass form mu in the generator basis.</summary>
    public static Du[,] MassForm(Du[] p)
    {
        var terms = new List<(Du c, Fr[,] m)> { (p[F2], _fForm) };
        foreach (var (i, j, m) in S5)
        {
            var c = p[Th5 + i] * p[Th5 + j];
            if (!c.IsConstZero) terms.Add((c, m));
        }
        terms.Add((p[Th10] * p[Th10] + p[Th10 + 2] * p[Th10 + 2], _s88));
        terms.Add((p[Th10] * p[Th10 + 1] + p[Th10 + 2] * p[Th10 + 3], _s89));
        terms.Add((p[Th10 + 1] * p[Th10 + 1] + p[Th10 + 3] * p[Th10 + 3], _s99));
        terms = terms.Where(t => !t.c.IsConstZero).ToList();
        var mu = new Du[Alg.NG, Alg.NG];
        for (int a = 0; a < Alg.NG; a++)
            for (int b = 0; b < Alg.NG; b++)
            {
                var t = Du.Zero;
                foreach (var (c, m) in terms) if (!m[a, b].IsZero) t += m[a, b] * c;
                mu[a, b] = t;
            }
        return mu;
    }

    /// <summary>Mass-squared operator kappa^-1 mu in the generator basis.</summary>
    public static Du[,] MassOperator(Du[] p)
    {
        var mu = MassForm(p);
        var m = new Du[Alg.NG, Alg.NG];
        for (int a = 0; a < Alg.NG; a++)
        {
            var pref = (Fr.One / Alg.GenNorm[a]) * p[Alg.GenBlock[a]];
            for (int b = 0; b < Alg.NG; b++) m[a, b] = pref * mu[a, b];
        }
        return m;
    }

    public static Du[] Consts(Fr[] p) => p.Select(Du.Const).ToArray();

    public static Fr[,] Values(Du[,] m)
    {
        int n = m.GetLength(0), k = m.GetLength(1);
        var r = new Fr[n, k];
        for (int i = 0; i < n; i++) for (int j = 0; j < k; j++) r[i, j] = m[i, j].V;
        return r;
    }

    public static Fr[,] MassOperatorFr(Fr[] p) => Values(MassOperator(Consts(p)));

    public static Fr[] ZeroParams() => Alg.Zeros(NP);

    public static Fr[] Point(params (int idx, Fr val)[] set)
    {
        var p = ZeroParams();
        foreach (var (i, v) in set) p[i] = v;
        return p;
    }

    /// <summary>Random rational point of a model; couplings and f^2 are positive.</summary>
    public static (Du[] du, Fr[] val) RandomPoint(Model model, Rng rng)
    {
        var val = ZeroParams();
        var du = new Du[NP];
        for (int k = 0; k < NP; k++) du[k] = Du.Zero;
        for (int f = 0; f < model.Free.Length; f++)
        {
            int k = model.Free[f];
            var r = rng.Rational();
            if (k <= F2 || k >= L1) r = r * r + Alg.Q(f + 1, 7);
            val[k] = r;
            du[k] = Du.Var(r, f, model.Free.Length);
        }
        foreach (var (from, to) in model.Ties) { val[to] = val[from]; du[to] = du[from]; }
        return (du, val);
    }

    public static (int rank, int[] perPoint) JacobianRank(Model model, Func<Du[], Du[]> observables, int points, ulong seed)
    {
        var rng = new Rng(seed);
        var ranks = new int[points];
        for (int t = 0; t < points; t++)
        {
            var (du, _) = RandomPoint(model, rng);
            var obs = observables(du);
            var rows = obs.Select(o => o.G ?? Alg.Zeros(model.Free.Length)).ToList();
            ranks[t] = Phase647.Lin.Rank(rows);
        }
        return (ranks.Max(), ranks);
    }

    // ---- observables ----
    public static Du[] ObsA(Du[] p)
    {
        var m = MassOperator(p);
        return new[] { Alg.Q(1, 24) * StageA.Trace(1, m) };
    }

    public static readonly string[] ObsBNames = { "Z' (1,1,0)", "W_R (1,1,|Y|=1)", "X (3,1,|Y|=2/3)", "P1 (3,2,|Y|=1/6)", "P5 (3,2,|Y|=5/6)" };

    public static Du[] ObsB(Du[] p)
    {
        var m = MassOperator(p);
        return new[]
        {
            StageB.Trace(1, m),
            Alg.Q(1, 2) * StageB.Trace(2, m),
            Alg.Q(1, 6) * StageB.Trace(3, m),
            Alg.Q(1, 12) * StageB.Trace(4, m),
            Alg.Q(1, 12) * StageB.Trace(5, m),
        };
    }

    public static readonly string[] ObsCNames =
    {
        "p1[neutral singlets] = m_Z^2 + m_Z'^2", "p2[neutral singlets] = m_Z^4 + m_Z'^4",
        "p1[charged singlets] = m_W^2 + m_WR^2", "p2[charged singlets]",
        "p1[triplets |Q|=2/3]", "p2[triplets |Q|=2/3]",
        "p1[triplets |Q|=1/3]", "p2[triplets |Q|=1/3]",
        "m^2[triplet |Q|=4/3]",
    };

    public static Du[] ObsC(Du[] p)
    {
        var m = MassOperator(p);
        return new[]
        {
            StageC.Trace(1, m), StageC.Trace2(1, m),
            Alg.Q(1, 2) * StageC.Trace(2, m), Alg.Q(1, 2) * StageC.Trace2(2, m),
            Alg.Q(1, 6) * StageC.Trace(3, m), Alg.Q(1, 6) * StageC.Trace2(3, m),
            Alg.Q(1, 6) * StageC.Trace(4, m), Alg.Q(1, 6) * StageC.Trace2(4, m),
            Alg.Q(1, 6) * StageC.Trace(5, m),
        };
    }

    // ---- light sector at the level of h ----
    public sealed record Light(Fr MW2, Fr MZ2, Fr Cos2, Fr Rho, bool Structure, Fr D, Fr T, Fr[,] Op);

    public static List<Fr[]> LightBasis() => Alg.TauL.Append(Alg.Yg).Select(Alg.Coords).ToList();

    public static Fr Kappa(Fr[] x, Fr[] y, Fr[] p)
    {
        var t = Fr.Zero;
        for (int a = 0; a < Alg.NG; a++) if (!x[a].IsZero && !y[a].IsZero) t += x[a] * y[a] * Alg.GenNorm[a] / p[Alg.GenBlock[a]];
        return t;
    }

    public static (Fr d, Fr t) DoubletTripletNorms(Fr[] p)
    {
        var d = p[Th10] * p[Th10] + p[Th10 + 1] * p[Th10 + 1] + p[Th10 + 2] * p[Th10 + 2] + p[Th10 + 3] * p[Th10 + 3];
        for (int i = 4; i < 8; i++) d += p[Th5 + i] * p[Th5 + i] * Alg.Q(B5Norm[i]);
        var t = p[Th5 + 2] * p[Th5 + 2] * Alg.Q(B5Norm[2]) + p[Th5 + 3] * p[Th5 + 3] * Alg.Q(B5Norm[3]);
        return (d, t);
    }

    /// <summary>The 4x4 operator kappa^-1 mu on span(tau1, tau2, tau3, Y) and the derived quantities.</summary>
    public static Light LightSector(Fr[] p)
    {
        var lb = LightBasis();
        var mu = Values(MassForm(Consts(p)));
        var muL = new Fr[4, 4]; var kap = new Fr[4, 4];
        for (int i = 0; i < 4; i++)
            for (int j = 0; j < 4; j++)
            {
                muL[i, j] = Lx.Dot(lb[i], Lx.MulVec(mu, lb[j]));
                kap[i, j] = Kappa(lb[i], lb[j], p);
            }
        var op = Alg.MatMul(Lx.Inverse(kap), muL);
        bool structure = op[0, 0] == op[1, 1] && kap[0, 1].IsZero && kap[2, 3].IsZero;
        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++)
            if (i != j && !(i >= 2 && j >= 2) && !op[i, j].IsZero) structure = false;
        var det = op[2, 2] * op[3, 3] - op[2, 3] * op[3, 2];
        structure &= det.IsZero;
        var mw = op[0, 0];
        var mz = op[2, 2] + op[3, 3];
        var cos2 = kap[3, 3] / (kap[2, 2] + kap[3, 3]);
        var (d, t) = DoubletTripletNorms(p);
        var rho = mz.IsZero ? Fr.Zero : mw / (mz * cos2);
        return new Light(mw, mz, cos2, rho, structure, d, t, op);
    }

    /// <summary>
    /// Second-order light-sector operator: kernel of the stage-B operator M0 (h + su(3) directions) against its range,
    /// M_eff = V_LL - V_LH (M0_HH)^-1 V_HL with V = M - M0.  Returns (mW2 leading, mZ2 leading, delta mW2, delta mZ2).
    /// </summary>
    public static (Fr mw0, Fr mz0, Fr dmw, Fr dmz, bool leadingAgrees, bool photonExact) LightSecondOrder(Fr[] p)
    {
        var p0 = (Fr[])p.Clone();
        for (int k = Th5 + 2; k < Th5 + 8; k++) p0[k] = Fr.Zero;
        for (int k = Th10; k < Th10 + 4; k++) p0[k] = Fr.Zero;
        var m0 = MassOperatorFr(p0);
        var m = MassOperatorFr(p);
        // range of M0: independent columns
        var cols = new List<Fr[]>();
        for (int c = 0; c < Alg.NG; c++)
        {
            var col = Enumerable.Range(0, Alg.NG).Select(r => m0[r, c]).ToArray();
            if (Mx.Rank(cols.Append(col)) > cols.Count) cols.Add(col);
        }
        var lb = LightBasis();
        var all = lb.Concat(cols).Concat(Su3Coords).ToList();
        if (cols.Count != 33 || Mx.Rank(all) != Alg.NG) throw new InvalidOperationException("light/heavy split failed");
        var b = Alg.Columns(all);
        var binv = Lx.Inverse(b);
        var mp = Alg.MatMul(binv, Alg.MatMul(m, b));
        var m0p = Alg.MatMul(binv, Alg.MatMul(m0, b));
        int nh = 33;
        var hh = new Fr[nh, nh];
        for (int i = 0; i < nh; i++) for (int j = 0; j < nh; j++) hh[i, j] = m0p[4 + i, 4 + j];
        var hhInv = Lx.Inverse(hh);
        var vll = new Fr[4, 4]; var vlh = new Fr[4, nh]; var vhl = new Fr[nh, 4];
        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) vll[i, j] = mp[i, j] - m0p[i, j];
        for (int i = 0; i < 4; i++) for (int j = 0; j < nh; j++) { vlh[i, j] = mp[i, 4 + j] - m0p[i, 4 + j]; vhl[j, i] = mp[4 + j, i] - m0p[4 + j, i]; }
        var delta = Alg.MatMul(vlh, Alg.MatMul(hhInv, vhl));
        var light = LightSector(p);
        bool agrees = true;
        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) agrees &= vll[i, j] == light.Op[i, j];
        // exact photon: M.Q = 0
        var q = Alg.Coords(Alg.Qem);
        bool photon = Lx.MulVec(m, q).All(x => x.IsZero);
        var dmw = -(delta[0, 0] + delta[1, 1]) / Alg.Q(2);
        var dmz = -(delta[2, 2] + delta[3, 3]);
        return (light.MW2, light.MZ2, dmw, dmz, agrees, photon);
    }

    /// <summary>Multiplicity of a rational eigenvalue of an operator.</summary>
    public static int Multiplicity(Fr[,] m, Fr lambda)
    {
        int n = m.GetLength(0);
        var rows = new List<Fr[]>();
        for (int i = 0; i < n; i++)
        {
            var row = new Fr[n];
            for (int j = 0; j < n; j++) row[j] = i == j ? m[i, j] - lambda : m[i, j];
            rows.Add(row);
        }
        return n - Mx.Rank(rows);
    }

    public static int RankOf(Fr[,] m)
    {
        var rows = new List<Fr[]>();
        for (int i = 0; i < m.GetLength(0); i++) rows.Add(Enumerable.Range(0, m.GetLength(1)).Select(j => m[i, j]).ToArray());
        return Mx.Rank(rows);
    }
}
