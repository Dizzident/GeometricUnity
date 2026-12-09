using Phase632;

namespace Phase636;

/// <summary>
/// One invariant piece of a first-order symbol sigma(xi) = x SA + y SB (xi = x e_a + y e_b) together with the
/// diagonal output pairings to be evaluated, the input restrictions and the gauge directions.
/// </summary>
public sealed class GroupData
{
    public int NIn, NOut;
    public long[,] SA = new long[0, 0], SB = new long[0, 0];
    public long[][] GOut = [];            // [form variant][out]
    public bool[][] Restr = [];           // [restriction][in]
    public (int IdxA, int IdxB)[] Gauge = []; // gauge vector = x e_IdxA + y e_IdxB
    public long NotClosed;
}

public sealed class Acc
{
    public readonly Dictionary<string, long[]> V = new();
    public void Add(string key, params long[] v)
    {
        if (!V.TryGetValue(key, out var cur)) V[key] = cur = new long[v.Length];
        for (int i = 0; i < v.Length; i++) cur[i] += v[i];
    }
    public void Merge(Acc o) { foreach (var kv in o.V) Add(kv.Key, kv.Value); }
    public long[] Get(string key, int len = 3) => V.TryGetValue(key, out var v) ? v : new long[len];
    public long One(string key) => V.TryGetValue(key, out var v) ? v[0] : 0;
}

public sealed class Plan
{
    public (long X, long Y)[] Xis = [(1, 0), (0, 1), (1, 1), (2, 1), (1, 2)];
    public string[] Forms = ["actual", "posAd", "posForm"];
    public string[] Restrs = ["all", "compact", "noncompact"];
    /// <summary>(form, restriction) combinations whose inertia is computed.</summary>
    public (int F, int R)[] Combos = [(0, 0), (1, 0), (2, 0), (0, 1), (0, 2)];
    public bool Residue = true;      // only meaningful when xi = (1,1) is null
    public bool CharPolyCheck;       // run the independent inertia method on every matrix (small problems only)
}

public static class Engine
{
    public static long[,] SymbolAt(GroupData g, long x, long y)
    {
        var s = new long[g.NOut, g.NIn];
        for (int o = 0; o < g.NOut; o++) for (int i = 0; i < g.NIn; i++) s[o, i] = x * g.SA[o, i] + y * g.SB[o, i];
        return s;
    }

    public static long[,] Pull(long[,] s, long[] gOut, int nOut, int nIn)
    {
        var m = new long[nIn, nIn];
        var nzIdx = new int[nIn]; var nzVal = new long[nIn];
        for (int o = 0; o < nOut; o++)
        {
            long w = gOut[o];
            if (w == 0) continue;
            int c = 0;
            for (int i = 0; i < nIn; i++) if (s[o, i] != 0) { nzIdx[c] = i; nzVal[c] = s[o, i]; c++; }
            for (int a = 0; a < c; a++)
                for (int b = 0; b < c; b++) m[nzIdx[a], nzIdx[b]] = checked(m[nzIdx[a], nzIdx[b]] + w * nzVal[a] * nzVal[b]);
        }
        return m;
    }

    public static void Analyze(GroupData g, Plan plan, Acc acc)
    {
        int nIn = g.NIn, nOut = g.NOut;
        acc.Add("nIn", nIn); acc.Add("gaugeDim", g.Gauge.Length); acc.Add("notClosed", g.NotClosed); acc.Add("groups", 1);
        var subsets = new int[plan.Restrs.Length][];
        for (int r = 0; r < subsets.Length; r++)
        {
            subsets[r] = Enumerable.Range(0, nIn).Where(i => g.Restr[r][i]).ToArray();
            acc.Add($"dim|{plan.Restrs[r]}", subsets[r].Length);
        }
        var scratch = new long[nOut * nIn]; var flat = new long[nOut * nIn];
        var keep = new Dictionary<(int Xi, int F), long[,]>();
        for (int xi = 0; xi < plan.Xis.Length; xi++)
        {
            var (x, y) = plan.Xis[xi];
            var s = SymbolAt(g, x, y);
            long viol = 0;
            foreach (var (ia, ib) in g.Gauge)
                for (int o = 0; o < nOut; o++) if (x * s[o, ia] + y * s[o, ib] != 0) viol++;
            acc.Add($"gaugeViol|{xi}", viol);
            for (int o = 0; o < nOut; o++) for (int i = 0; i < nIn; i++) flat[o * nIn + i] = s[o, i];
            acc.Add($"rank|{xi}", Lin.Rank(flat, nOut, nIn, scratch));
            for (int f = 0; f < plan.Forms.Length; f++)
            {
                var m = Pull(s, g.GOut[f], nOut, nIn);
                if (plan.Residue && (xi == 0 || xi == 2 || xi == 3)) keep[(xi, f)] = m;
                foreach (var (cf, cr) in plan.Combos)
                {
                    if (cf != f) continue;
                    var (p, q, z) = Sym.Inertia(m, subsets[cr]);
                    acc.Add($"M|{xi}|{plan.Forms[f]}|{plan.Restrs[cr]}", p, q, z);
                    if (plan.CharPolyCheck)
                    {
                        var (p2, q2, z2) = Sym.InertiaByCharPoly(m, subsets[cr]);
                        acc.Add("charPolyCompared", 1);
                        if (p2 != p || q2 != q || z2 != z) acc.Add("charPolyMismatch", 1);
                    }
                }
                if (f == 0)
                    for (int r = 1; r < plan.Restrs.Length; r++)
                    {
                        long cross = 0;
                        for (int i = 0; i < nIn; i++)
                            if (g.Restr[r][i])
                                for (int j = 0; j < nIn; j++) if (!g.Restr[r][j] && m[i, j] != 0) cross++;
                        acc.Add($"cross|{xi}|{plan.Restrs[r]}", cross);
                    }
            }
        }
        if (!plan.Residue) return;
        for (int f = 0; f < plan.Forms.Length; f++)
        {
            long[,] m0 = keep[(2, f)], m3 = keep[(3, f)], m1 = keep[(0, f)];
            var res = new long[nIn, nIn];
            for (int i = 0; i < nIn; i++) for (int j = 0; j < nIn; j++) res[i, j] = m3[i, j] - m0[i, j] - m1[i, j];
            foreach (var (cf, cr) in plan.Combos)
            {
                if (cf != f) continue;
                var (p, q, z, ker) = Sym.OnKernel(m0, res, subsets[cr]);
                acc.Add($"R|{plan.Forms[f]}|{plan.Restrs[cr]}", p, q, z);
                acc.Add($"kerM0|{plan.Forms[f]}|{plan.Restrs[cr]}", ker);
            }
        }
    }
}

/// <summary>Builds symbol pieces of an eq-9.3-family member (coefficient vector over the 20 Phase632 base operators).</summary>
public sealed class ShiabBuilder(Ops ops, long[] lambda)
{
    private readonly Geo _g = ops.G;
    private readonly int[] _active = Enumerable.Range(0, Ops.NOps).Where(i => lambda[i] != 0).ToArray();

    /// <summary>B(f_J, f_J) for the trace form -Re Tr(XY)/dim: +1 on compact, -1 on non-compact generators.</summary>
    public static int AdSign(Geo g, int blade)
        => -(Geo.PhaseIsI(Geo.Deg(blade)) ? -1 : 1) * g.BladeSign(blade, blade);

    public GroupData Build(List<(int J1, int Blade)> inputs, List<(int J1, int Blade)> outputs, int a, int b, Func<int, int, bool>[] extraRestr)
    {
        int dim = _g.Dim, n = _g.N;
        var outMap = new Dictionary<int, int>(outputs.Count);
        for (int o = 0; o < outputs.Count; o++) outMap[outputs[o].J1 * dim + outputs[o].Blade] = o;
        var inMap = new Dictionary<int, int>(inputs.Count);
        for (int i = 0; i < inputs.Count; i++) inMap[inputs[i].J1 * dim + inputs[i].Blade] = i;
        var gd = new GroupData { NIn = inputs.Count, NOut = outputs.Count, SA = new long[outputs.Count, inputs.Count], SB = new long[outputs.Count, inputs.Count] };
        for (int which = 0; which < 2; which++)
        {
            int axis = which == 0 ? a : b;
            var s = which == 0 ? gd.SA : gd.SB;
            for (int col = 0; col < inputs.Count; col++)
            {
                var (j, blade) = inputs[col];
                if (j == axis) continue;
                int pair = _g.PairIdx[axis, j], sgn = axis < j ? 1 : -1; // xi ^ theta^j
                foreach (int op in _active)
                    for (int jo = 0; jo < n; jo++)
                    {
                        int c = ops.Comp2(op, pair, blade, jo, out int ob);
                        if (c == 0) continue;
                        if (!outMap.TryGetValue(jo * dim + ob, out int row)) { gd.NotClosed++; continue; }
                        s[row, col] += sgn * lambda[op] * c;
                    }
            }
        }
        gd.GOut = [new long[gd.NOut], new long[gd.NOut], new long[gd.NOut]];
        for (int o = 0; o < gd.NOut; o++)
        {
            int eta = _g.Sigma(outputs[o].J1), ad = AdSign(_g, outputs[o].Blade);
            gd.GOut[0][o] = eta * ad; gd.GOut[1][o] = eta; gd.GOut[2][o] = ad;
        }
        gd.Restr = new bool[3 + extraRestr.Length][];
        for (int r = 0; r < gd.Restr.Length; r++) gd.Restr[r] = new bool[gd.NIn];
        var gauge = new List<(int, int)>();
        for (int i = 0; i < gd.NIn; i++)
        {
            int ad = AdSign(_g, inputs[i].Blade);
            gd.Restr[0][i] = true; gd.Restr[1][i] = ad > 0; gd.Restr[2][i] = ad < 0;
            for (int e = 0; e < extraRestr.Length; e++) gd.Restr[3 + e][i] = extraRestr[e](inputs[i].J1, inputs[i].Blade);
            if (inputs[i].J1 == a)
            {
                if (!inMap.TryGetValue(b * dim + inputs[i].Blade, out int ib)) { gd.NotClosed++; continue; }
                gauge.Add((i, ib));
            }
        }
        gd.Gauge = gauge.ToArray();
        return gd;
    }

    /// <summary>Multi-parity group {K, K^c, K^ab, K^abc} of inputs and the matching output group.</summary>
    public GroupData BuildBlock(int k, int a, int b, Func<int, int, bool>[] extraRestr)
    {
        int n = _g.N, ab = (1 << a) | (1 << b);
        int[] inPar = [k, _g.Full ^ k, k ^ ab, _g.Full ^ k ^ ab];
        int[] outPar = [k ^ (1 << a), _g.Full ^ k ^ (1 << a), k ^ (1 << b), _g.Full ^ k ^ (1 << b)];
        var inputs = new List<(int, int)>(4 * n); var outputs = new List<(int, int)>(4 * n);
        foreach (int p in inPar) for (int j = 0; j < n; j++) inputs.Add((j, p ^ (1 << j)));
        foreach (int p in outPar) for (int j = 0; j < n; j++) outputs.Add((j, p ^ (1 << j)));
        return Build(inputs, outputs, a, b, extraRestr);
    }

    public static List<int> GroupRepresentatives(Geo g, int a, int b)
    {
        int ab = (1 << a) | (1 << b);
        var reps = new List<int>();
        for (int k = 0; k < g.Dim; k++)
        {
            int m = System.Math.Min(System.Math.Min(k, g.Full ^ k), System.Math.Min(k ^ ab, g.Full ^ k ^ ab));
            if (m == k) reps.Add(k);
        }
        return reps;
    }

    public GroupData BuildDense(int a, int b, Func<int, int, bool>[] extraRestr)
    {
        var all = new List<(int, int)>(_g.N * _g.Dim);
        for (int j = 0; j < _g.N; j++) for (int blade = 0; blade < _g.Dim; blade++) all.Add((j, blade));
        return Build(all, all, a, b, extraRestr);
    }
}

/// <summary>Plain Yang-Mills symbol alpha -> xi ^ alpha on Lambda^1 (x) g with pairing (metric on two-forms) x (diagonal form on g).</summary>
public static class YangMills
{
    public static GroupData Build(Geo g, int[] adSigns, int a, int b, Func<int, bool>[]? axisRestr = null)
    {
        axisRestr ??= [];
        int n = g.N, ng = adSigns.Length;
        var gd = new GroupData { NIn = n * ng, NOut = g.NPairs * ng, SA = new long[g.NPairs * ng, n * ng], SB = new long[g.NPairs * ng, n * ng] };
        for (int which = 0; which < 2; which++)
        {
            int axis = which == 0 ? a : b;
            var s = which == 0 ? gd.SA : gd.SB;
            for (int j = 0; j < n; j++)
            {
                if (j == axis) continue;
                int pair = g.PairIdx[axis, j], sgn = axis < j ? 1 : -1;
                for (int c = 0; c < ng; c++) s[pair * ng + c, j * ng + c] = sgn;
            }
        }
        gd.GOut = [new long[gd.NOut], new long[gd.NOut], new long[gd.NOut]];
        for (int p = 0; p < g.NPairs; p++)
            for (int c = 0; c < ng; c++)
            {
                int eta = g.Sigma(g.PairA[p]) * g.Sigma(g.PairB[p]);
                gd.GOut[0][p * ng + c] = eta * adSigns[c]; gd.GOut[1][p * ng + c] = eta; gd.GOut[2][p * ng + c] = adSigns[c];
            }
        gd.Restr = new bool[3 + axisRestr.Length][];
        for (int r = 0; r < gd.Restr.Length; r++) gd.Restr[r] = new bool[gd.NIn];
        var gauge = new List<(int, int)>();
        for (int j = 0; j < n; j++)
            for (int c = 0; c < ng; c++)
            {
                int i = j * ng + c;
                gd.Restr[0][i] = true; gd.Restr[1][i] = adSigns[c] > 0; gd.Restr[2][i] = adSigns[c] < 0;
                for (int e = 0; e < axisRestr.Length; e++) gd.Restr[3 + e][i] = axisRestr[e](j);
            }
        for (int c = 0; c < ng; c++) gauge.Add((a * ng + c, b * ng + c));
        gd.Gauge = gauge.ToArray();
        return gd;
    }
}
