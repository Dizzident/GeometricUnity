using Phase645;

namespace Phase649;

/// <summary>
/// Part A: exact invariant counting on weight multisets of so(10,C) (doubled units, rank 5), using the
/// phase645 Weyl alternating-sum machinery for so(10) and k = so(6)+so(4), and an explicit alternating sum
/// for h = su(3)+su(2)_L+u(1)_Y graded by the broken Cartan direction lambda = (1,1,1,1,-1).
/// </summary>
public static class Rep
{
    public const int R = 5;
    public static readonly int[] Idx = { 0, 1, 2, 3, 4 };
    public static readonly int[] Lam2 = { 2, 2, 2, 2, -2 };      // doubled weight of the 126-type component of v0
    public static readonly WeylProduct W10 = new(R, Idx);
    public static readonly WeylProduct WK = new(R, new[] { 0, 1, 2 }, new[] { 3, 4 });
    public static readonly int[] Zero = new int[R];

    public static readonly WSet S16 = WSet.Spinor(R, Idx, 0);
    public static readonly WSet S16bar = WSet.Spinor(R, Idx, 1);
    public static readonly WSet V10 = WSet.Vector(R, Idx);
    public static readonly WSet Z144bar = WSet.Minus(WSet.Tensor(V10, S16bar), S16);   // Z-
    public static readonly WSet Z144 = WSet.Minus(WSet.Tensor(V10, S16), S16bar);      // Z+

    // su(3) (roots e_i - e_j on coordinates 0..2) x su(2)_L (root e3+e4): shifts rho - w(rho), doubled units
    private static readonly (int[] Shift, int Sign)[] HShifts = BuildHShifts();

    private static (int[], int)[] BuildHShifts()
    {
        var res = new List<(int[], int)>();
        int[] rho = { 2, 0, -2 };
        int[][] perms = { new[] { 0, 1, 2 }, new[] { 1, 0, 2 }, new[] { 0, 2, 1 }, new[] { 2, 1, 0 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 } };
        int[] sgn = { 1, -1, -1, -1, 1, 1 };
        for (int p = 0; p < 6; p++)
            for (int t = 0; t < 2; t++)
            {
                var s = new int[R];
                for (int i = 0; i < 3; i++) s[i] = rho[i] - rho[perms[p][i]];
                if (t == 1) { s[3] = 2; s[4] = 2; }
                res.Add((s, sgn[p] * (t == 0 ? 1 : -1)));
            }
        return res.ToArray();
    }

    /// <summary>Multiplicity of the h-irreducible with dominant highest weight mu (full five-component weight).</summary>
    public static int HMult(WSet p, int[] mu)
    {
        int total = 0;
        var w = new int[R];
        foreach (var (shift, sign) in HShifts)
        {
            bool ok = true;
            for (int i = 0; i < R; i++) { w[i] = mu[i] + shift[i]; if (w[i] < -WSet.Off || w[i] >= WSet.Off) ok = false; }
            if (ok) total += sign * p.Get(w);
        }
        return total;
    }

    /// <summary>h-singlets at grade d (pair weight = d * lambda).</summary>
    public static int HSinglets(WSet p, int d) => HMult(p, Lam2.Select(x => d * x).ToArray());

    /// <summary>All h-singlets, by grade.</summary>
    public static SortedDictionary<int, int> HSingletsByGrade(WSet p)
    {
        var r = new SortedDictionary<int, int>();
        for (int d = -4; d <= 4; d++) { int m = HSinglets(p, d); if (m != 0) r[d] = m; }
        return r;
    }

    /// <summary>Colour-singlet weak doublets (2 T3L = 1 highest weight), by 6Y and grade-like label X = w.lambda.</summary>
    public static SortedDictionary<(int Y6, int X), int> HDoublets(WSet p)
    {
        var r = new SortedDictionary<(int, int), int>();
        foreach (var key in p.M.Keys)
        {
            var w = p.Dec(key);
            if (w[0] != w[1] || w[1] != w[2]) continue;
            if (w[3] + w[4] != 2) continue;
            int m = HMult(p, w);
            if (m == 0) continue;
            int y6 = -(w[0] + w[1] + w[2]) + 3 * (w[3] - w[4]) / 2;
            int x = w[0] + w[1] + w[2] + w[3] - w[4];
            r[(y6, x)] = r.GetValueOrDefault((y6, x)) + m;
        }
        return r;
    }

    public static int So10(WSet p) => W10.Mult(p, Zero);
    public static int K(WSet p) => WK.Mult(p, Zero);
    public static int KIrrep(WSet p, params int[] hw) => WK.Mult(p, hw);
    public static int So10Irrep(WSet p, params int[] hw) => W10.Mult(p, hw);

    // k-irreducibles reached from v0 (x) conj(v0): (A; 1, B), A in {1, 15, 84}, B in {1, 3, 5}
    public static readonly (string Name, int[] Hw)[] QuadraticNeutral =
    {
        ("(1;1,1)", new[] { 0, 0, 0, 0, 0 }), ("(15;1,1)", new[] { 2, 2, 0, 0, 0 }), ("(84;1,1)", new[] { 4, 4, 0, 0, 0 }),
        ("(1;1,3)", new[] { 0, 0, 0, 2, -2 }), ("(15;1,3)", new[] { 2, 2, 0, 2, -2 }), ("(84;1,3)", new[] { 4, 4, 0, 2, -2 }),
        ("(1;1,5)", new[] { 0, 0, 0, 4, -4 }), ("(15;1,5)", new[] { 2, 2, 0, 4, -4 }), ("(84;1,5)", new[] { 4, 4, 0, 4, -4 }),
    };

    public static readonly int[] VLin = { 2, 2, 2, 2, -2 }, VLinBar = { 2, 2, -2, 2, -2 };       // (10;1,3) and its conjugate
    public static readonly int[] VSq = { 4, 4, 4, 4, -4 }, VSqBar = { 4, 4, -4, 4, -4 };         // Cartan squares
    public static readonly int[] KBidoublet = { 0, 0, 0, 2, 0 }, KBidoublet15 = { 2, 2, 0, 2, 0 };

    // so(10) irreducibles of interest (highest weights, doubled)
    public static readonly (string Name, int[] Hw)[] So10Names =
    {
        ("1", new[] { 0, 0, 0, 0, 0 }), ("10", new[] { 2, 0, 0, 0, 0 }), ("45", new[] { 2, 2, 0, 0, 0 }), ("54", new[] { 4, 0, 0, 0, 0 }),
        ("120", new[] { 2, 2, 2, 0, 0 }), ("210", new[] { 2, 2, 2, 2, 0 }), ("126", new[] { 2, 2, 2, 2, 2 }), ("126bar", new[] { 2, 2, 2, 2, -2 }),
    };
}
