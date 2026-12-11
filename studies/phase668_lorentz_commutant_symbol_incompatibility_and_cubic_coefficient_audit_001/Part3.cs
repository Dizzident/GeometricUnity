using System.Numerics;
using Phase632;
using Phase633;
using Phase654;
using Phase655;
using Vec = System.Collections.Generic.Dictionary<(int J, int Blade), Phase633.Fr>;

namespace Phase668;

/// <summary>Part 3a: constant matrix-valued forms on a three-dimensional base (the algebraic part of the transgression identity).</summary>
public static class Transgression
{
    private const int D = 3, M = 3;
    private static readonly (int I, int J, int K, int S)[] Eps = [(0, 1, 2, 1), (1, 2, 0, 1), (2, 0, 1, 1), (0, 2, 1, -1), (2, 1, 0, -1), (1, 0, 2, -1)];

    private static Fr[,] Rand(Random r) { var m = new Fr[M, M]; for (int i = 0; i < M; i++) for (int j = 0; j < M; j++) m[i, j] = (Fr)r.Next(-4, 5); return m; }
    public static Fr[][,] RandForm(Random r) => Enumerable.Range(0, D).Select(_ => Rand(r)).ToArray();
    public static Fr[][,] Lin(Fr[][,] a, Fr s, Fr[][,] b) => Enumerable.Range(0, D).Select(i => Mx.Add(a[i], Mx.Scale(s, b[i]))).ToArray();

    /// <summary>(X ^ Y)_{ij} = X_i Y_j - X_j Y_i (matrix product), all ordered (i,j).</summary>
    public static Fr[,][,] Wedge(Fr[][,] x, Fr[][,] y)
    {
        var w = new Fr[D, D][,];
        for (int i = 0; i < D; i++) for (int j = 0; j < D; j++) w[i, j] = Mx.Sub(Mx.Mul(x[i], y[j]), Mx.Mul(x[j], y[i]));
        return w;
    }
    public static Fr[,][,] Add(Fr[,][,] a, Fr s, Fr[,][,] b)
    {
        var w = new Fr[D, D][,];
        for (int i = 0; i < D; i++) for (int j = 0; j < D; j++) w[i, j] = Mx.Add(a[i, j], Mx.Scale(s, b[i, j]));
        return w;
    }
    /// <summary>Curvature of a constant connection form: F_A = A ^ A, i.e. (F_A)_{ij} = [A_i, A_j]... as the wedge square halved over ordered pairs.</summary>
    public static Fr[,][,] Curv(Fr[][,] a)
    {
        var w = new Fr[D, D][,];
        for (int i = 0; i < D; i++) for (int j = 0; j < D; j++) w[i, j] = Mx.Comm(a[i], a[j]);
        return w;
    }
    /// <summary>d_B T for constant forms: B ^ T + T ^ B.</summary>
    public static Fr[,][,] DB(Fr[][,] b, Fr[][,] t) => Add(Wedge(b, t), Fr.One, Wedge(t, b));
    /// <summary>Top-form pairing of a one-form with a two-form: sum over (i, j &lt; k) of epsilon_ijk tr(X_i W_jk).</summary>
    public static Fr Pair(Fr[][,] x, Fr[,][,] w)
    {
        Fr s = Fr.Zero;
        foreach (var (i, j, k, sg) in Eps) if (j < k) s += (Fr)sg * Mx.Tr(Mx.Mul(x[i], w[j, k])); else s -= (Fr)sg * Mx.Tr(Mx.Mul(x[i], w[k, j]));
        return s * Ex.F(1, 2);
    }
    /// <summary>T ^ T as a two-form with the convention (T ^ T)_{ij} = [T_i, T_j] (so that F_{B+T} = F_B + d_B T + T ^ T).</summary>
    public static Fr[,][,] Sq(Fr[][,] t) => Curv(t);
    public static Fr[,][,] DBh(Fr[][,] b, Fr[][,] t)
    {
        // (d_B T)_{ij} = [B_i, T_j] - [B_j, T_i]
        var w = new Fr[D, D][,];
        for (int i = 0; i < D; i++) for (int j = 0; j < D; j++) w[i, j] = Mx.Sub(Mx.Comm(b[i], t[j]), Mx.Comm(b[j], t[i]));
        return w;
    }
    public static Fr Action(Fr[][,] b, Fr[][,] t, Fr c) => Pair(t, Add(Add(Curv(b), Ex.F(1, 2), DBh(b, t)), c, Sq(t)));
}

/// <summary>Part 3b: the cubic coefficient in the linked phase655 code, and the chiral branch with that coefficient as a parameter.</summary>
public sealed class Rerun
{
    public readonly Geo Geo = new(7, 7);
    public readonly Ops Ops; public readonly Solder Sol; public readonly Tri Tri;
    public const int NOps = Ops.NOps;
    public readonly Vec Theta, OmTheta; public readonly Vec[] THat;
    public readonly Fr[] AOp, BOp; public readonly Fr[][] AHat;
    public readonly GuSpace Sp0; public readonly Fr[,] Rot0; public readonly Fr[][][,] Mv0;
    public readonly int TMask, NMask;

    public static Fr F(long n, long d = 1) => Ex.F(n, d);

    public Rerun()
    {
        Ops = new Ops(Geo); Sol = new Solder(Geo); Tri = new Tri(Geo, Ops, Sol);
        TMask = Tri.TangentMask; NMask = Geo.Full & ~TMask;
        Theta = MakeTheta(0);
        OmTheta = AddV(MakeTheta(1), Fr.One, Theta, -Fr.One);
        THat = [MakeTheta(1), MakeTheta(-1)];
        var f1 = Tri.UnitCurvature();
        AOp = Tri.PairOp(Theta, f1).Select(x => x / F(12)).ToArray();
        BOp = Tri.PairOp(OmTheta, f1).Select(x => x / F(12)).ToArray();
        AHat = THat.Select(t => Tri.PairOp(t, f1).Select(x => x / F(12)).ToArray()).ToArray();
        int[] tangentBlades = Enumerable.Range(0, 16).Select(k => { int t = 0; for (int i = 0; i < 4; i++) if ((k >> i & 1) != 0) t |= 1 << Solder.TAx[i]; return t; }).ToArray();
        Sp0 = new GuSpace(Geo, Ops, Sol, tangentBlades.SelectMany(t => new[] { t, t | NMask }).ToArray(), true);
        Rot0 = Sp0.LorentzAction(Solder.Generator(1, 2), true);
        Mv0 = [Tri.CubicHessian(Sp0, THat[0]), Tri.CubicHessian(Sp0, THat[1])];
    }

    public Vec MakeTheta(int s)
    {
        var v = new Vec();
        for (int mu = 0; mu < 4; mu++)
        {
            int b = 1 << Solder.TAx[mu];
            v[(mu, b)] = Fr.One;
            if (s != 0) v[(mu, Geo.Full ^ b)] = (Fr)(s * Geo.BladeSign(Geo.Full, b));
        }
        return v;
    }
    public static Vec AddV(Vec a, Fr ca, Vec b, Fr cb) { var r = new Vec(); foreach (var (k, v) in a) Tri.Acc(r, k, ca * v); foreach (var (k, v) in b) Tri.Acc(r, k, cb * v); return r; }
    public static Vec ScaleV(Vec a, Fr c) => AddV(a, c, [], Fr.Zero);
    public static Fr Dot(Fr[] a, Fr[] b) { Fr s = Fr.Zero; for (int i = 0; i < a.Length; i++) s += a[i] * b[i]; return s; }
    public static Fr[] VecM(params (int Op, int C)[] t) { var v = Enumerable.Repeat(Fr.Zero, NOps).ToArray(); foreach (var (op, c) in t) v[op] += (Fr)c; return v; }
    public static Fr[] UnitOp(int op) { var v = Enumerable.Repeat(Fr.Zero, NOps).ToArray(); v[op] = Fr.One; return v; }
    public static int F1(int i, int x) => Ops.OpFirst(i, x);
    public static int S2(int i, int x2, int k, int x3) => Ops.OpSecond(i, x2, k, x3);

    public static readonly (string Name, Fr[] M)[] Named =
    [
        ("E3A", VecM((F1(0, 0), 1), (S2(0, 0, 0, 0), -1), (S2(0, 1, 0, 1), 1))),
        ("E3C", VecM((F1(0, 1), -1), (S2(0, 0, 0, 1), 1), (S2(0, 1, 0, 0), 1))),
        ("OmegaE3A", VecM((F1(1, 0), 1), (S2(1, 0, 0, 0), -1), (S2(1, 1, 0, 1), 1))),
        ("OmegaE3C", VecM((F1(1, 1), -1), (S2(1, 0, 0, 1), 1), (S2(1, 1, 0, 0), 1))),
        ("first[G,C] alone", VecM((F1(0, 0), 1))),
        ("first[OmegaG,C] alone", VecM((F1(1, 0), 1))),
    ];

    private static int SwapOuter(int op) => op < 4 ? op ^ 2 : (op - 4 < 8 ? op + 8 : op - 8);
    private static readonly int[] HalfOps = [0, 1, 4, 5, 6, 7, 8, 9, 10, 11];
    public static Fr[] ChiralMember(Fr[] half, int sigma)
    {
        var m = Enumerable.Repeat(Fr.Zero, NOps).ToArray();
        for (int k = 0; k < HalfOps.Length; k++) { m[HalfOps[k]] = half[k]; m[SwapOuter(HalfOps[k])] = (Fr)sigma * half[k]; }
        return m;
    }

    /// <summary>Background amplitude solving the T equation with V = c3 Phi(T;T,T): c = kappa / (48 c3 (a + s b)).</summary>
    public Fr? Amplitude(Fr[] m, int si, Fr kappa, Fr c3)
    {
        var den = Dot(m, AHat[si]);
        return den.IsZero ? null : kappa / (F(48) * c3 * den);
    }

    /// <summary>
    /// Pencils on the tangent Clifford sector around T0 = c theta (1 + s Omega): the linked phase655 builder with the
    /// Hessian of c3 Phi at T0 (= 3 c3 c x the linked Hessian of (1/3) Phi at the unit background) and the h-h block
    /// coefficient given explicitly.
    /// </summary>
    public (Pencil WithH, Pencil TBlock, Pencil WithHNoEinstein, Fr[,] MassV) Pencils(string name, Fr[] m, int si, Fr kappa, Fr c3, Fr c, Fr einstein)
    {
        var massV = Build.Combine(Mv0[si], m, F(3) * c3 * c);
        var withH = Build.Displaced(name + " | tangent Clifford sector + h", Sp0, m, kappa, massV, einstein, true, null, Rot0);
        var tBlock = Build.Displaced(name + " | tangent Clifford sector, T block", Sp0, m, kappa, massV, Fr.Zero, false, null, null);
        var noE = Build.Displaced(name + " | tangent Clifford sector + h, no h-h block", Sp0, m, kappa, massV, Fr.Zero, true, null, null);
        return (withH, tBlock, noE, massV);
    }

    public static readonly Fr[][] Xis =
    [
        [F(5, 3), F(-2, 7), F(3, 4), F(1, 5)], [F(1, 2), F(3), F(-1, 4), F(2, 3)], [F(-7, 5), F(1, 9), F(2), F(4, 3)],
        [F(9, 4), F(1, 3), F(1, 6), F(-5, 7)], [F(2, 11), F(-3, 5), F(7, 2), F(1, 8)],
    ];

    /// <summary>Exact rank of a rational matrix: rows scaled separately to integers, fraction-free elimination.</summary>
    public static int RankOf(Fr[,] m)
    {
        int r = m.GetLength(0), c = m.GetLength(1);
        var b = new BigInteger[r, c];
        for (int i = 0; i < r; i++)
        {
            BigInteger l = 1;
            for (int j = 0; j < c; j++) if (!m[i, j].IsZero) l = l * m[i, j].D / BigInteger.GreatestCommonDivisor(l, m[i, j].D);
            BigInteger g = 0;
            for (int j = 0; j < c; j++) { b[i, j] = m[i, j].N * (l / m[i, j].D); g = BigInteger.GreatestCommonDivisor(g, b[i, j]); }
            if (!g.IsZero && !g.IsOne) for (int j = 0; j < c; j++) b[i, j] /= g;
        }
        return La.RankExactBig(b);
    }

    /// <summary>Integer covectors used for exact kernel dimensions (non-null, no vanishing component).</summary>
    public static readonly Fr[][] IntXis = [[F(3), F(1), F(2), F(1)], [F(1), F(2), F(-1), F(3)], [F(2), F(-1), F(1), F(4)], [F(5), F(2), F(-3), F(1)], [F(1), F(-4), F(2), F(2)]];
    public static int[] Kernels(Pencil pc, int count = 5) => IntXis.Take(count).Select(x => pc.N - RankOf(pc.Eval(x))).ToArray();
    /// <summary>Kernel dimension of a pencil at the covector of the linked analyser with xi^2 = u.</summary>
    public static int KernelAtShell(Pencil pc, Fr u) => pc.N - RankOf(pc.Eval(Analyzer.Xi(u)));

    public static string ShellLine(Health h) => string.Join(" | ", h.Shells.OrderBy(s => s.Rational is null ? 1 : 0).ThenBy(s => s.U).Select(s =>
        $"u={s.U} [{s.Kind}] ker={s.KernelDim} res=({s.Pos},{s.Neg},{s.Zero}) chains>=2:{s.NonSemisimple}"));

    public static object HealthRow(Health h) => new
    {
        genericKernel = h.GenericKernel, characteristicDegree = h.Degree, nonRealRoots = h.NonRealRoots, healthy = h.Healthy(4), failures = h.FailureList(4),
        shells = h.Shells.OrderBy(s => s.Rational is null ? 1 : 0).ThenBy(s => s.U).Select(s => new
        {
            u = s.U, kind = s.Kind, algebraicMultiplicity = s.AlgMult, kernelDim = s.KernelDim, residueInertia = new[] { s.Pos, s.Neg, s.Zero },
            jordanChainsLengthAtLeast2 = s.NonSemisimple, jordanChainsLengthAtLeast3 = s.ChainsGe3, helicity = s.Helicity,
        }).ToArray(),
    };

    /// <summary>Signature of a Health record used to compare the two coefficients.</summary>
    public static string Fingerprint(Health h) =>
        $"kernel {h.GenericKernel}; degree {h.Degree}; non-real {h.NonRealRoots}; {h.FailureList(4)}; " + string.Join(" | ", h.Shells.OrderBy(s => s.Rational is null ? 1 : 0).ThenBy(s => s.U).Select(s =>
            $"{s.Kind}:ker{s.KernelDim}:res({s.Pos},{s.Neg},{s.Zero}):chains{s.NonSemisimple}:jump({s.JumpPos},{s.JumpNeg})"));
    public static string ShellValues(Health h) => string.Join(", ", h.Shells.OrderBy(s => s.Rational is null ? 1 : 0).ThenBy(s => s.U).Select(s => s.U));
}

/// <summary>Draft text lookups (line numbers are 1-based lines of the repository's text mirror).</summary>
public sealed class Draft
{
    public readonly string[] Lines;
    public readonly string Path;
    public Draft(string repoRoot)
    {
        Path = System.IO.Path.Combine(repoRoot, "docs", "Reference", "ExperimentReferences", "texts", "GU-DRAFT-2021-TEXT.txt");
        Lines = File.Exists(Path) ? File.ReadAllLines(Path) : [];
    }
    public static string Squeeze(string s) => string.Join(" ", s.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    public bool Has(int line, string fragment) => line >= 1 && line <= Lines.Length && Squeeze(Lines[line - 1]).Contains(fragment, StringComparison.Ordinal);
    public string At(int line) => line >= 1 && line <= Lines.Length ? Squeeze(Lines[line - 1]) : "";
}

public static class BigHelp
{
    public static bool IsSquare(BigInteger n)
    {
        if (n.Sign < 0) return false;
        var r = (BigInteger)Math.Sqrt((double)n);
        for (var x = r - 2; x <= r + 2; x++) if (x >= 0 && x * x == n) return true;
        return false;
    }
}
