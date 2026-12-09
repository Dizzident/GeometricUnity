using System.Numerics;

namespace Phase632;

/// <summary>One member of the family: bracket reading (first/outer/inner) and real parameters.</summary>
public sealed class Member
{
    public string Id = "";
    public int X1, X2, X3;                 // 0 = commutator C, 1 = i-anticommutator A
    public long A, B, A2, B2, C, D;        // Phi1 = (A+B Omega)G first, (A2+B2 Omega)G outer, Phi2 = (C+iD Omega)Gamma2
    public bool TiedParameters => A == A2 && B == B2;
    public bool TiedBrackets => X1 == X2;
    public string Brackets => string.Concat(new[] { X1, X2, X3 }.Select(x => x == 0 ? 'C' : 'A'));

    public static int[] Coords(int x1, int x2, int x3) =>
    [
        Ops.OpFirst(0, x1), Ops.OpFirst(1, x1),
        Ops.OpSecond(0, x2, 0, x3), Ops.OpSecond(0, x2, 1, x3), Ops.OpSecond(1, x2, 0, x3), Ops.OpSecond(1, x2, 1, x3),
    ];

    public long[] Lambda()
    {
        var l = new long[Ops.NOps];
        int[] c = Coords(X1, X2, X3);
        l[c[0]] = A; l[c[1]] = B; l[c[2]] = A2 * C; l[c[3]] = A2 * D; l[c[4]] = B2 * C; l[c[5]] = B2 * D;
        return l;
    }

    public string LambdaKey() => string.Join(",", Lambda());
}

public sealed class SweepAcc(int n)
{
    public long Total;
    public long[] Sector = new long[n + 1], OutGrade = new long[n + 1], FormRank = new long[n + 1];
    public long[,] Comp = new long[n + 1, 3];           // [k, 0: Lambda^(k+2), 1: Lambda^k, 2: Lambda^(k-2)]
    public long[,] SectorWeight = new long[n + 1, n / 2 + 1];
    public int[] WcMin = Enumerable.Repeat(int.MaxValue, n / 2 + 1).ToArray(), WcMax = Enumerable.Repeat(-1, n / 2 + 1).ToArray();

    public void Merge(SweepAcc o)
    {
        Total += o.Total;
        for (int k = 0; k < Sector.Length; k++)
        {
            Sector[k] += o.Sector[k]; OutGrade[k] += o.OutGrade[k]; FormRank[k] += o.FormRank[k];
            for (int t = 0; t < 3; t++) Comp[k, t] += o.Comp[k, t];
            for (int w = 0; w < WcMin.Length; w++) SectorWeight[k, w] += o.SectorWeight[k, w];
        }
        for (int w = 0; w < WcMin.Length; w++) { WcMin[w] = System.Math.Min(WcMin[w], o.WcMin[w]); WcMax[w] = System.Math.Max(WcMax[w], o.WcMax[w]); }
    }
}

public sealed class KernelAcc(int n)
{
    public RowSpace KillsKerContraction = new(Ops.NOps), KillsKerWedge = new(Ops.NOps), KillsJoint = new(Ops.NOps), OperatorZero = new(Ops.NOps);
    public long[] KerContraction = new long[n + 1], KerWedge = new long[n + 1], KerJoint = new long[n + 1];
    public long BlocksNotClosed;

    public void Merge(KernelAcc o)
    {
        KillsKerContraction.Merge(o.KillsKerContraction); KillsKerWedge.Merge(o.KillsKerWedge); KillsJoint.Merge(o.KillsJoint); OperatorZero.Merge(o.OperatorZero);
        for (int k = 0; k < KerContraction.Length; k++) { KerContraction[k] += o.KerContraction[k]; KerWedge[k] += o.KerWedge[k]; KerJoint[k] += o.KerJoint[k]; }
        BlocksNotClosed += o.BlocksNotClosed;
    }
}

/// <summary>
/// One Z2^n multi-parity block pair {K, K^c}: all basis inputs theta^I (x) f_J with I xor J in {K, K^c}
/// and all outputs theta^j (x) f_J' with {j} xor J' in {K, K^c}.
/// </summary>
public sealed class Block
{
    public readonly Ops O; public readonly Geo G;
    public readonly int K, NCols, NRows;
    public readonly int[] ColBlade, ColGrade, RowBlade, RowGrade;
    public readonly int[][] FirstRow = new int[4][], FirstVal = new int[4][];   // [fi][col*2+which]
    public readonly int[][] InnerVal = new int[4][];                              // [ki][col]
    public readonly int[][] OuterRow = new int[4][], OuterVal = new int[4][];   // [oi][midHalf*N+a]
    public bool Closed = true;

    public Block(Ops ops, int k)
    {
        O = ops; G = ops.G; K = k;
        int n = G.N, np = G.NPairs;
        NCols = 2 * np; NRows = 2 * n;
        ColBlade = new int[NCols]; ColGrade = new int[NCols]; RowBlade = new int[NRows]; RowGrade = new int[NRows];
        for (int h = 0; h < 2; h++)
        {
            int kh = h == 0 ? K : G.Full ^ K;
            for (int p = 0; p < np; p++) { ColBlade[h * np + p] = kh ^ G.PairMask[p]; ColGrade[h * np + p] = Geo.Deg(ColBlade[h * np + p]); }
            for (int j = 0; j < n; j++) { RowBlade[h * n + j] = kh ^ (1 << j); RowGrade[h * n + j] = Geo.Deg(RowBlade[h * n + j]); }
        }
        for (int op = 0; op < 4; op++)
        {
            int i = op >> 1;
            FirstRow[op] = new int[NCols * 2]; FirstVal[op] = new int[NCols * 2];
            InnerVal[op] = new int[NCols];
            OuterRow[op] = new int[2 * n]; OuterVal[op] = new int[2 * n];
            for (int h = 0; h < 2; h++)
            {
                for (int p = 0; p < np; p++)
                {
                    int col = h * np + p, blade = ColBlade[col];
                    for (int which = 0; which < 2; which++)
                    {
                        int t = which == 0 ? G.PairA[p] : G.PairB[p], j = which == 0 ? G.PairB[p] : G.PairA[p];
                        int v = 2 * O.First[op][p * 2 + which][blade];
                        FirstVal[op][col * 2 + which] = v;
                        FirstRow[op][col * 2 + which] = v == 0 ? 0 : RowOf(j, blade ^ O.VecBlade[i][t]);
                    }
                    InnerVal[op][col] = O.Inner[op][p][blade];
                    if (InnerVal[op][col] != 0)
                    {
                        int mid = blade ^ O.BivBlade[i][p];
                        int expected = (h ^ i) == 0 ? K : G.Full ^ K;
                        if (mid != expected) Closed = false;
                    }
                }
                int midBlade = h == 0 ? K : G.Full ^ K;
                for (int a = 0; a < n; a++)
                {
                    int v = O.Outer2[op][a][midBlade];
                    OuterVal[op][h * n + a] = v;
                    OuterRow[op][h * n + a] = v == 0 ? 0 : RowOf(a, midBlade ^ O.VecBlade[i][a]);
                }
            }
        }
    }

    private int RowOf(int j, int blade)
    {
        int kt = blade ^ (1 << j);
        if (kt == K) return j;
        if (kt == (G.Full ^ K)) return G.N + j;
        Closed = false; return 0;
    }

    /// <summary>Twice the member's matrix on this block (row major).</summary>
    public void Assemble(long[] lambda, long[] mat)
    {
        int n = G.N, np = G.NPairs;
        Array.Clear(mat, 0, NRows * NCols);
        for (int col = 0; col < NCols; col++)
        {
            int h = col / np;
            for (int fi = 0; fi < 4; fi++)
            {
                long l = lambda[fi];
                if (l == 0) continue;
                for (int which = 0; which < 2; which++)
                {
                    int v = FirstVal[fi][col * 2 + which];
                    if (v != 0) mat[FirstRow[fi][col * 2 + which] * NCols + col] += l * v;
                }
            }
            for (int oi = 0; oi < 4; oi++)
                for (int mh = 0; mh < 2; mh++)
                {
                    long w = 0;
                    for (int ki = 0; ki < 4; ki++)
                        if ((h ^ (ki >> 1)) == mh) w += lambda[4 + oi * 4 + ki] * InnerVal[ki][col];
                    if (w == 0) continue;
                    for (int a = 0; a < n; a++)
                    {
                        int v = OuterVal[oi][mh * n + a];
                        if (v != 0) mat[OuterRow[oi][mh * n + a] * NCols + col] += w * v;
                    }
                }
        }
    }

    /// <summary>Applies every base operator (twice its coefficient) to a column vector; result[row*20+op].</summary>
    public void ApplyAll(long[] vec, int[] cols, long[] result)
    {
        int n = G.N, np = G.NPairs;
        Array.Clear(result, 0, NRows * Ops.NOps);
        Span<long> s = stackalloc long[8]; // [ki*2+mh]
        s.Clear();
        for (int idx = 0; idx < cols.Length; idx++)
        {
            long x = vec[idx];
            if (x == 0) continue;
            int col = cols[idx], h = col / np;
            for (int fi = 0; fi < 4; fi++)
                for (int which = 0; which < 2; which++)
                {
                    int v = FirstVal[fi][col * 2 + which];
                    if (v != 0) result[FirstRow[fi][col * 2 + which] * Ops.NOps + fi] += checked(x * v);
                }
            for (int ki = 0; ki < 4; ki++)
            {
                int v = InnerVal[ki][col];
                if (v != 0) s[ki * 2 + (h ^ (ki >> 1))] += checked(x * v);
            }
        }
        for (int oi = 0; oi < 4; oi++)
            for (int ki = 0; ki < 4; ki++)
                for (int mh = 0; mh < 2; mh++)
                {
                    long w = s[ki * 2 + mh];
                    if (w == 0) continue;
                    for (int a = 0; a < n; a++)
                    {
                        int v = OuterVal[oi][mh * n + a];
                        if (v != 0) result[OuterRow[oi][mh * n + a] * Ops.NOps + 4 + oi * 4 + ki] += checked(w * v);
                    }
                }
    }
}

public static class Pipeline
{
    public const int Threads = 4;

    private sealed class Local(int n, int nPoints, int nr, int nc)
    {
        public SweepAcc[] Acc = Enumerable.Range(0, nPoints).Select(_ => new SweepAcc(n)).ToArray();
        public KernelAcc Kernel = new(n);
        public long[] Mat = new long[nr * nc], Sub = new long[nr * nc], Scratch = new long[nr * nc], Apply = new long[nr * Ops.NOps];
    }

    /// <summary>Full-domain sweep over every block pair: ranks for each member and the kernel-type selectors.</summary>
    public static (SweepAcc[] Sweeps, KernelAcc Kernel) SweepBlocks(Ops ops, long[][] lambdas, bool kernelSelectors)
    {
        Geo g = ops.G;
        int n = g.N;
        var canonical = Enumerable.Range(0, g.Dim).Where(k => k < (g.Full ^ k)).ToArray();
        var total = Enumerable.Range(0, lambdas.Length).Select(_ => new SweepAcc(n)).ToArray();
        var kernel = new KernelAcc(n);
        object gate = new();
        Parallel.For(0, canonical.Length, new ParallelOptions { MaxDegreeOfParallelism = Threads },
            () => new Local(n, lambdas.Length, 2 * n, 2 * g.NPairs),
            (idx, _, loc) =>
            {
                var block = new Block(ops, canonical[idx]);
                if (!block.Closed) loc.Kernel.BlocksNotClosed++;
                for (int p = 0; p < lambdas.Length; p++) SweepBlock(block, lambdas[p], loc.Acc[p], loc);
                if (kernelSelectors) KernelSelectors(block, loc);
                return loc;
            },
            loc => { lock (gate) { for (int p = 0; p < lambdas.Length; p++) total[p].Merge(loc.Acc[p]); kernel.Merge(loc.Kernel); } });
        return (total, kernel);
    }

    private static void SweepBlock(Block b, long[] lambda, SweepAcc acc, Local loc)
    {
        Geo g = b.G;
        int n = g.N, nr = b.NRows, nc = b.NCols, np = g.NPairs;
        b.Assemble(lambda, loc.Mat);
        int total = Lin.Rank(loc.Mat, nr, nc, loc.Scratch);
        acc.Total += total;
        int wc = System.Math.Min(Geo.Deg(b.K), n - Geo.Deg(b.K));
        acc.WcMin[wc] = System.Math.Min(acc.WcMin[wc], total); acc.WcMax[wc] = System.Math.Max(acc.WcMax[wc], total);

        // rank restricted to each ad-degree sector k (column subsets)
        for (int k = 0; k <= n; k++)
        {
            int m = 0;
            for (int col = 0; col < nc; col++)
                if (b.ColGrade[col] == k) { for (int r = 0; r < nr; r++) loc.Sub[r * nc + m] = loc.Mat[r * nc + col]; m++; }
            if (m == 0) continue;
            // compact to nr x m
            if (m != nc) for (int r = 1; r < nr; r++) Array.Copy(loc.Sub, r * nc, loc.Sub, r * m, m);
            int rk = Lin.Rank(loc.Sub, nr, m, loc.Scratch);
            acc.Sector[k] += rk; acc.SectorWeight[k, wc] += rk;
        }
        // rank of the projection of the image to each output ad-degree m (row subsets)
        for (int k = 0; k <= n; k++)
        {
            int m = 0;
            for (int r = 0; r < nr; r++)
                if (b.RowGrade[r] == k) { Array.Copy(loc.Mat, r * nc, loc.Sub, m * nc, nc); m++; }
            if (m == 0) continue;
            acc.OutGrade[k] += Lin.Rank(loc.Sub, m, nc, loc.Scratch);
        }
        // images of the three form-type isotypic lines of each half block
        // tau = |I cap K_h|: 2 -> Lambda^(k+2) component of sector k=w-2, 1 -> Lambda^k of sector k=w, 0 -> Lambda^(k-2) of sector k=w+2
        Span<long> images = stackalloc long[6 * nr];
        Span<int> imgSector = stackalloc int[6];
        Span<int> imgType = stackalloc int[6];
        int count = 0;
        for (int h = 0; h < 2; h++)
        {
            int kh = h == 0 ? b.K : g.Full ^ b.K, w = Geo.Deg(kh);
            for (int tau = 0; tau <= 2; tau++)
            {
                int sector = w + 2 - 2 * tau;
                if (sector < 0 || sector > n) continue;
                bool any = false;
                var img = images.Slice(count * nr, nr);
                img.Clear();
                for (int p = 0; p < np; p++)
                {
                    int mask = g.PairMask[p];
                    if (Geo.Deg(mask & kh) != tau) continue;
                    any = true;
                    int coef = g.Sigma(g.PairA[p]) * g.Sigma(g.PairB[p]) * g.BladeSign(mask, kh ^ mask);
                    int col = h * np + p;
                    for (int r = 0; r < nr; r++) img[r] += coef * loc.Mat[r * nc + col];
                }
                if (!any) continue;
                imgSector[count] = sector; imgType[count] = tau == 2 ? 0 : tau == 1 ? 1 : 2; count++;
            }
        }
        for (int k = 0; k <= n; k++)
        {
            int m = 0;
            for (int i = 0; i < count; i++)
                if (imgSector[i] == k) { images.Slice(i * nr, nr).CopyTo(loc.Sub.AsSpan(m * nr, nr)); m++; }
            if (m == 0) continue;
            acc.FormRank[k] += Lin.Rank(loc.Sub, m, nr, loc.Scratch);
            for (int t = 0; t < 3; t++)
            {
                m = 0;
                for (int i = 0; i < count; i++)
                    if (imgSector[i] == k && imgType[i] == t) { images.Slice(i * nr, nr).CopyTo(loc.Sub.AsSpan(m * nr, nr)); m++; }
                if (m > 0) acc.Comp[k, t] += Lin.Rank(loc.Sub, m, nr, loc.Scratch);
            }
        }
    }

    /// <summary>Coefficient of gamma^t e_J -> e_(J xor t): the lowering part is the metric contraction, the raising part the wedge.</summary>
    public static int CliffordLeft(Geo g, int t, int blade) => g.Sigma(t) * g.BladeSign(1 << t, blade);

    private static void KernelSelectors(Block b, Local loc)
    {
        Geo g = b.G;
        int n = g.N, np = g.NPairs;
        // every matrix entry of every base operator: the row space gives all linear identities among the 20 operators
        var unit = new long[] { 1 };
        var single = new int[1];
        for (int col = 0; col < b.NCols; col++)
        {
            single[0] = col;
            b.ApplyAll(unit, single, loc.Apply);
            for (int r = 0; r < b.NRows; r++) loc.Kernel.OperatorZero.Add(loc.Apply.AsSpan(r * Ops.NOps, Ops.NOps));
        }
        for (int h = 0; h < 2; h++)
        {
            int kh = h == 0 ? b.K : g.Full ^ b.K, w = Geo.Deg(kh);
            for (int tau = 0; tau <= 2; tau++)
            {
                int sector = w + 2 - 2 * tau;
                if (sector < 0 || sector > n) continue;
                var cols = new List<int>();
                for (int p = 0; p < np; p++) if (Geo.Deg(g.PairMask[p] & kh) == tau) cols.Add(h * np + p);
                if (cols.Count == 0) continue;
                var colArr = cols.ToArray();
                var contraction = new List<long[]>(); var wedge = new List<long[]>();
                for (int j = 0; j < n; j++) { contraction.Add(new long[colArr.Length]); wedge.Add(new long[colArr.Length]); }
                for (int ci = 0; ci < colArr.Length; ci++)
                {
                    int p = colArr[ci] - h * np, blade = b.ColBlade[colArr[ci]], a = g.PairA[p], bb = g.PairB[p];
                    // L(theta^ab (x) Y) = theta^b (x) gamma^a Y - theta^a (x) gamma^b Y
                    int ca = CliffordLeft(g, a, blade), cb = -CliffordLeft(g, bb, blade);
                    if ((blade & (1 << a)) != 0) contraction[bb][ci] += ca; else wedge[bb][ci] += ca;
                    if ((blade & (1 << bb)) != 0) contraction[a][ci] += cb; else wedge[a][ci] += cb;
                }
                var kerC = Lin.Nullspace(contraction, colArr.Length);
                var kerW = Lin.Nullspace(wedge, colArr.Length);
                var kerJ = Lin.Nullspace(contraction.Concat(wedge).ToList(), colArr.Length);
                loc.Kernel.KerContraction[sector] += kerC.Count; loc.Kernel.KerWedge[sector] += kerW.Count; loc.Kernel.KerJoint[sector] += kerJ.Count;
                Feed(b, kerC, colArr, loc, loc.Kernel.KillsKerContraction);
                Feed(b, kerW, colArr, loc, loc.Kernel.KillsKerWedge);
                Feed(b, kerJ, colArr, loc, loc.Kernel.KillsJoint);
            }
        }
    }

    private static void Feed(Block b, List<long[]> kernel, int[] cols, Local loc, RowSpace target)
    {
        foreach (var v in kernel)
        {
            b.ApplyAll(v, cols, loc.Apply);
            for (int r = 0; r < b.NRows; r++) target.Add(loc.Apply.AsSpan(r * Ops.NOps, Ops.NOps));
        }
    }

    public static int Kappa(int blade) => (Geo.PhaseIsI(Geo.Deg(blade)) ? 1 : -1); // times BladeSign(blade,blade), applied by caller

    /// <summary>
    /// Symbol-level selectors on the full domain.
    /// gaugePerp: i_xi S(xi ^ alpha) = 0 for all covectors xi and all alpha in Lambda^1 (x) ad (polarised in xi).
    /// helmholtz: g(beta, S(xi ^ alpha)) = -/+ g(alpha, S(xi ^ beta)) for all xi, alpha, beta.
    /// </summary>
    public static (RowSpace GaugePerp, RowSpace HelmholtzAnti, RowSpace HelmholtzSym, RowSpace[] GaugePerpBySector) SymbolSelectors(Ops ops)
    {
        Geo g = ops.G;
        int n = g.N;
        var gp = new RowSpace(Ops.NOps); var ha = new RowSpace(Ops.NOps); var hs = new RowSpace(Ops.NOps);
        var bySector = Enumerable.Range(0, n + 1).Select(_ => new RowSpace(Ops.NOps)).ToArray();
        object gate = new();
        Parallel.For(0, g.Dim, new ParallelOptions { MaxDegreeOfParallelism = Threads },
            () => (Gp: Enumerable.Range(0, n + 1).Select(_ => new RowSpace(Ops.NOps)).ToArray(), Ha: new RowSpace(Ops.NOps), Hs: new RowSpace(Ops.NOps)),
            (blade, _, loc) =>
            {
                var keys = new int[64]; var rows = new long[64 * Ops.NOps]; var anti = new long[Ops.NOps]; var sym = new long[Ops.NOps];
                var tj = new int[256]; var tb = new int[256]; var fw = new long[256 * Ops.NOps];
                for (int r = 0; r < n; r++)
                {
                    // ---- gauge perpendicularity ----
                    for (int p = 0; p < n; p++)
                        for (int q = p; q < n; q++)
                        {
                            int nk = 0;
                            void Acc(int pairA, int pairB, int comp, int sign)
                            {
                                if (pairA == pairB) return;
                                int pair = g.PairIdx[pairA, pairB];
                                int s = (pairA < pairB ? 1 : -1) * sign;
                                for (int op = 0; op < Ops.NOps; op++)
                                {
                                    int v = ops.Comp2(op, pair, blade, comp, out int ob);
                                    if (v == 0) continue;
                                    int slot = -1;
                                    for (int i = 0; i < nk; i++) if (keys[i] == ob) { slot = i; break; }
                                    if (slot < 0) { slot = nk++; keys[slot] = ob; Array.Clear(rows, slot * Ops.NOps, Ops.NOps); }
                                    rows[slot * Ops.NOps + op] += s * v;
                                }
                            }
                            if (p == q) Acc(p, r, p, g.Sigma(p));
                            else { Acc(q, r, p, g.Sigma(p)); Acc(p, r, q, g.Sigma(q)); }
                            for (int i = 0; i < nk; i++) loc.Gp[Geo.Deg(blade)].Add(rows.AsSpan(i * Ops.NOps, Ops.NOps));
                        }
                    // ---- Helmholtz symbol (anti)symmetry ----
                    int gAlpha = g.Sigma(r) * Kappa(blade) * g.BladeSign(blade, blade);
                    for (int p = 0; p < n; p++)
                    {
                        if (p == r) continue;
                        int pair = g.PairIdx[p, r], sgn = p < r ? 1 : -1, nt = 0;
                        for (int op = 0; op < Ops.NOps; op++)
                            for (int j = 0; j < n; j++)
                            {
                                int v = ops.Comp2(op, pair, blade, j, out int ob);
                                if (v == 0) continue;
                                int slot = -1;
                                for (int i = 0; i < nt; i++) if (tj[i] == j && tb[i] == ob) { slot = i; break; }
                                if (slot < 0) { slot = nt++; tj[slot] = j; tb[slot] = ob; Array.Clear(fw, slot * Ops.NOps, Ops.NOps); }
                                fw[slot * Ops.NOps + op] += sgn * v;
                            }
                        for (int i = 0; i < nt; i++)
                        {
                            int s = tj[i], l = tb[i];
                            int gBeta = g.Sigma(s) * Kappa(l) * g.BladeSign(l, l);
                            for (int op = 0; op < Ops.NOps; op++)
                            {
                                long back = 0;
                                if (s != p)
                                {
                                    int v = ops.Comp2(op, g.PairIdx[p, s], l, r, out int ob);
                                    if (v != 0 && ob == blade) back = (p < s ? 1 : -1) * v;
                                }
                                long f = fw[i * Ops.NOps + op];
                                anti[op] = gBeta * f + gAlpha * back;
                                sym[op] = gBeta * f - gAlpha * back;
                            }
                            loc.Ha.Add(anti); loc.Hs.Add(sym);
                        }
                    }
                }
                return loc;
            },
            loc => { lock (gate) { for (int k = 0; k <= n; k++) { bySector[k].Merge(loc.Gp[k]); } ha.Merge(loc.Ha); hs.Merge(loc.Hs); } });
        for (int k = 0; k <= n; k++) gp.Merge(bySector[k]);
        return (gp, ha, hs, bySector);
    }

    /// <summary>Real structure constant c with [f_B, f_C] = c f_(B xor C) in the u(H) basis.</summary>
    public static long Structure(Geo g, int b, int c)
    {
        int diff = g.BladeSign(b, c) - g.BladeSign(c, b);
        if (diff == 0) return 0;
        Gi v = new(diff, 0);
        if (Geo.PhaseIsI(Geo.Deg(b))) v *= Gi.I;
        if (Geo.PhaseIsI(Geo.Deg(c))) v *= Gi.I;
        if (Geo.PhaseIsI(Geo.Deg(b ^ c))) v *= new Gi(0, -1);
        if (v.Im != 0) throw new InvalidOperationException("u(H) is not closed under the commutator");
        return v.Re;
    }

    /// <summary>
    /// Necessary rows of the zeroth-order (cubic) Helmholtz condition on a declared finite sample of triples:
    /// tau(alpha; beta, gamma) = g(alpha, S([beta, gamma])) must be symmetric under alpha &lt;-&gt; beta.
    /// Any sample gives necessary conditions only; a trivial common solution space is therefore a proof.
    /// </summary>
    public static (RowSpace Rows, RowSpace RawValues, long Triples) CubicHelmholtzSample(Ops ops, int[] axes, int[] blades)
    {
        Geo g = ops.G;
        var total = new RowSpace(Ops.NOps); var rawTotal = new RowSpace(Ops.NOps);
        long triples = 0;
        object gate = new();
        Parallel.For(0, blades.Length, new ParallelOptions { MaxDegreeOfParallelism = Threads },
            () => (Rows: new RowSpace(Ops.NOps), Raw: new RowSpace(Ops.NOps), Count: 0L),
            (ia, _, loc) =>
            {
                var row = new long[Ops.NOps]; var raw = new long[Ops.NOps];
                int a = blades[ia];
                foreach (int b in blades)
                    foreach (int c in blades)
                    {
                        long sbc = Structure(g, b, c), sac = Structure(g, a, c);
                        if (sbc == 0 && sac == 0) continue;
                        int gA = Kappa(a) * g.BladeSign(a, a), gB = Kappa(b) * g.BladeSign(b, b);
                        foreach (int i in axes)
                            foreach (int j in axes)
                                foreach (int k in axes)
                                {
                                    loc.Count++;
                                    bool any = false;
                                    for (int op = 0; op < Ops.NOps; op++)
                                    {
                                        long t1 = 0, t2 = 0;
                                        if (j != k && sbc != 0)
                                        {
                                            int v = ops.Comp2(op, g.PairIdx[j, k], b ^ c, i, out int ob);
                                            if (v != 0 && ob == a) t1 = (long)g.Sigma(i) * gA * (j < k ? 1 : -1) * sbc * v;
                                        }
                                        if (i != k && sac != 0)
                                        {
                                            int v = ops.Comp2(op, g.PairIdx[i, k], a ^ c, j, out int ob);
                                            if (v != 0 && ob == b) t2 = (long)g.Sigma(j) * gB * (i < k ? 1 : -1) * sac * v;
                                        }
                                        row[op] = t1 - t2; raw[op] = t1;
                                        any |= row[op] != 0;
                                    }
                                    if (any) loc.Rows.Add(row);
                                    loc.Raw.Add(raw);
                                }
                    }
                return loc;
            },
            loc => { lock (gate) { total.Merge(loc.Rows); rawTotal.Merge(loc.Raw); triples += loc.Count; } });
        return (total, rawTotal, triples);
    }

    /// <summary>
    /// Direct degree-three contraction D^{x,i}(theta^ab (x) Y)_j = bracket_x(i * [Omega^i] gamma_j gamma^a gamma^b, Y), j not in {a,b},
    /// in the real f basis (twice the coefficient, matching Comp2). Returns 0 when the component vanishes.
    /// </summary>
    public static int Phi3Comp2(Geo g, int x, int i, int pair, int blade, int j, out int outBlade, ref bool real)
    {
        int a = g.PairA[pair], b = g.PairB[pair];
        outBlade = 0;
        if (j == a || j == b) return 0;
        int t = (1 << j) | (1 << a) | (1 << b);
        int perm = j > a && j < b ? -1 : 1;
        long pre = (long)g.Sigma(a) * g.Sigma(b) * perm;
        int bl = t;
        if (i == 1) { pre *= g.BladeSign(g.Full, t); bl = g.Full ^ t; }
        int xy = g.BladeSign(bl, blade), yx = g.BladeSign(blade, bl);
        Gi c = (x == 0 ? new Gi(xy - yx, 0) : new Gi(0, xy + yx)) * Gi.I * pre;
        outBlade = blade ^ bl;
        bool pi = Geo.PhaseIsI(Geo.Deg(blade)), po = Geo.PhaseIsI(Geo.Deg(outBlade));
        if (pi && !po) c *= Gi.I; else if (!pi && po) c *= new Gi(0, -1);
        if (c.Im != 0) real = false;
        return checked((int)(2 * c.Re));
    }

    /// <summary>
    /// Verifies on every basis input and component that sum_op lambda_op S_op = (num/den) D^{x,i}.
    /// </summary>
    public static bool MatchesPhi3(Ops ops, long[] lambda, int x, int i, long num, long den, out long compared)
    {
        Geo g = ops.G;
        bool ok = true, real = true;
        long count = 0;
        var keys = new int[4]; var vals = new long[4];
        for (int pair = 0; pair < g.NPairs && ok; pair++)
            for (int blade = 0; blade < g.Dim && ok; blade++)
                for (int j = 0; j < g.N; j++)
                {
                    int nk = 0;
                    for (int op = 0; op < Ops.NOps; op++)
                    {
                        if (lambda[op] == 0) continue;
                        int v = ops.Comp2(op, pair, blade, j, out int ob);
                        if (v == 0) continue;
                        int slot = Array.IndexOf(keys, ob, 0, nk);
                        if (slot < 0) { slot = nk++; keys[slot] = ob; vals[slot] = 0; }
                        vals[slot] += lambda[op] * v;
                    }
                    int d = Phi3Comp2(g, x, i, pair, blade, j, out int db, ref real);
                    if (d != 0)
                    {
                        int slot = Array.IndexOf(keys, db, 0, nk);
                        if (slot < 0) { slot = nk++; keys[slot] = db; vals[slot] = 0; }
                        if (den * vals[slot] != num * d) ok = false;
                        vals[slot] = 0;
                    }
                    for (int s = 0; s < nk; s++) if (vals[s] != 0) ok = false;
                    count++;
                }
        compared = count;
        return ok && real;
    }

    /// <summary>Weyl dimension formula for so(2m), exact.</summary>
    public static BigInteger WeylDimD(int[] lambda)
    {
        int m = lambda.Length;
        BigInteger num = 1, den = 1;
        for (int i = 0; i < m; i++)
            for (int j = i + 1; j < m; j++)
            {
                int ri = m - 1 - i, rj = m - 1 - j, li = lambda[i] + ri, lj = lambda[j] + rj;
                num *= (li - lj) * (BigInteger)(li + lj); den *= (ri - rj) * (BigInteger)(ri + rj);
            }
        if (!(num % den).IsZero) throw new InvalidOperationException("Weyl dimension not integral");
        return num / den;
    }

    /// <summary>Dimension of the Cartan-type component(s) [2,2,1^(k-2)] of Lambda^2 (x) Lambda^k for O(n), n = 2m.</summary>
    public static BigInteger CartanDimension(int n, int k)
    {
        int m = n / 2, kk = System.Math.Min(k, n - k);
        if (kk < 2) return 0;
        var lambda = new int[m];
        lambda[0] = 2; lambda[1] = 2;
        for (int i = 2; i < kk; i++) lambda[i] = 1;
        BigInteger d = WeylDimD(lambda);
        return kk == m ? 2 * d : d;
    }

    public static long HookDimension(int n, int m)
        => m < 1 || m > n - 1 ? 0 : n * Geo.Binom(n, m) - Geo.Binom(n, m + 1) - Geo.Binom(n, m - 1);
}
