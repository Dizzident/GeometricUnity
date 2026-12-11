using System.Numerics;
using Phase632;
using Phase633;

namespace Phase668;

/// <summary>
/// The span of the 20 base operators of the linked phase632 tables (read-only), as principal symbols
/// sigma(e_a) t = O(e_a ^ t) on the real basis f_J, together with this study's own E3A = -(L+R), E3C = i(L-R) and their
/// volume-element partners converted to the same real basis (columns 20..23). All entries are twice the true ones.
/// </summary>
public sealed class Span632
{
    public const int K = 24, RowsPerColumn = 28;
    public readonly Geo G; public readonly Ops Ops; public readonly Cl Cl;
    public readonly int N, Dim, Full;
    public long ImaginaryMine, ComplementMismatch;
    public readonly bool[] MineNeedsI = new bool[4];
    public long PairingMismatch;
    public readonly int PairingSign;
    private readonly sbyte[] _ad;

    public Span632(int p, int q)
    {
        G = new Geo(p, q); Ops = new Ops(G); Cl = Cl.Signature(p, q);
        N = G.N; Dim = G.Dim; Full = G.Full;
        _ad = new sbyte[Dim];
        // pairing on the real basis: linked sign against this study's -phase^2 x scalar part
        int first = 0;
        for (int j = 0; j < Dim; j++)
        {
            int linked = Phase636.ShiabBuilder.AdSign(G, j);
            int own = -(Geo.PhaseIsI(Geo.Deg(j)) ? -1 : 1) * Cl.S(j, j);
            _ad[j] = (sbyte)linked;
            if (first == 0) first = linked * own;
            if (linked * own != first) PairingMismatch++;
        }
        PairingSign = first;
        // decide whether the volume-element partners need a factor i to be real on the real basis
        var rnd = new Random(668);
        for (int k = 0; k < 4; k++)
        {
            long re = 0, im = 0;
            for (int t = 0; t < 400; t++)
            {
                int a = rnd.Next(N), b = rnd.Next(N), jm = rnd.Next(Dim);
                if (a == b) continue;
                for (int j = 0; j < N; j++) { var z = MineCoef(a, b, jm, j, k); if (z.Re != 0) re++; if (z.Im != 0) im++; }
            }
            if (re != 0 && im != 0) throw new InvalidOperationException("mixed real and imaginary entries");
            MineNeedsI[k] = im != 0;
        }
    }

    public int Gd(int j, int blade) => G.Sigma(j) * _ad[blade];

    /// <summary>Gaussian coefficient on the real basis (twice the true value) of own operator k at covector e_a, input (b, f_J), output axis j.</summary>
    private (int Re, int Im) MineCoef(int a, int b, int jm, int j, int k)
    {
        if (j == a || j == b || a == b) return (0, 0);
        int m = (1 << j) | (1 << a) | (1 << b);
        int cf = 2 * Cl.Sigma(a) * Cl.Sigma(b) * Cl.Perm3(j, a, b);
        int o = jm ^ m;
        int l, r, ob;
        if (k < 2) { l = Cl.S(m, jm); r = Cl.S(jm, m); ob = o; }
        else { l = Cl.S(m, jm) * Cl.S(Full, o); r = Cl.S(jm, Full) * Cl.S(jm ^ Full, m); ob = o ^ Full; }
        // E3A-type: -(l + r); E3C-type: i (l - r)
        (int Re, int Im) z = (k & 1) == 0 ? (-cf * (l + r), 0) : (0, cf * (l - r));
        // to the real basis f_J = phase_J e_J: multiply by phase_J / phase_out
        bool pi = Geo.PhaseIsI(Geo.Deg(jm)), po = Geo.PhaseIsI(Geo.Deg(ob));
        if (pi && !po) z = (-z.Im, z.Re); else if (!pi && po) z = (z.Im, -z.Re);
        return z;
    }

    /// <summary>Column table of all 24 operators at covector e_a for the input basis vector (b, f_J): tab[(j*2+flag)*K + op].</summary>
    public void Column(int a, int b, int jm, int[] tab, ref long imaginary, ref long mismatch)
    {
        Array.Clear(tab);
        if (a == b) return;
        int pair = G.PairIdx[a, b], orient = a < b ? 1 : -1, pm = (1 << a) | (1 << b);
        for (int op = 0; op < Ops.NOps; op++)
            for (int j = 0; j < N; j++)
            {
                int v = Ops.Comp2(op, pair, jm, j, out int ob);
                if (v == 0) continue;
                int expect = jm ^ pm ^ (1 << j);
                int flag;
                if (ob == expect) flag = 0; else if (ob == (expect ^ Full)) flag = 1; else { mismatch++; continue; }
                tab[(j * 2 + flag) * K + op] += orient * v;
            }
        for (int k = 0; k < 4; k++)
            for (int j = 0; j < N; j++)
            {
                var z = MineCoef(a, b, jm, j, k);
                if (z.Re == 0 && z.Im == 0) continue;
                int flag = k < 2 ? 0 : 1;
                int v;
                if (MineNeedsI[k]) { if (z.Re != 0) imaginary++; v = -z.Im; }   // i x (i y) = -y
                else { if (z.Im != 0) imaginary++; v = z.Re; }
                tab[(j * 2 + flag) * K + 20 + k] += v;
            }
    }

    public int RowBlade(int a, int b, int jm, int j, int flag) => jm ^ (1 << a) ^ (1 << b) ^ (1 << j) ^ (flag == 0 ? 0 : Full);

    public sealed class Grams
    {
        public long[,] G0 = new long[K, K], GA = new long[K, K], GS = new long[K, K], GP = new long[K, K];
        public long Columns;
    }

    /// <summary>Gram matrices of the symbols, of G sigma +- sigma^T G and of the gauge-perpendicularity conditions on a sample of columns.</summary>
    public Grams Sample(int[] blades)
    {
        var res = new Grams();
        var lockObj = new object();
        Parallel.For(0, blades.Length, SymbolBlocks.Po, bi =>
        {
            int jm = blades[bi];
            var g0 = new long[K, K]; var ga = new long[K, K]; var gs = new long[K, K]; var gp = new long[K, K];
            var tc = new int[RowsPerColumn * K]; var tr = new int[RowsPerColumn * K]; var t2 = new int[RowsPerColumn * K];
            var w = new long[K]; var w2 = new long[K];
            long im = 0, mm = 0, cols = 0;
            void Outer(long[,] g, long[] v) { for (int x = 0; x < K; x++) if (v[x] != 0) for (int y = 0; y < K; y++) g[x, y] += v[x] * v[y]; }
            for (int a = 0; a < N; a++)
                for (int b = 0; b < N; b++)
                {
                    Column(a, b, jm, tc, ref im, ref mm);
                    cols++;
                    for (int row = 0; row < RowsPerColumn; row++)
                    {
                        bool nz = false;
                        for (int k = 0; k < K; k++) { w[k] = tc[row * K + k]; nz |= w[k] != 0; }
                        if (nz) Outer(g0, w);
                        // transposed entry: column r = (j, J'), row c = (b, J)
                        int j = row / 2, flag = row % 2;
                        if (a == b) continue;
                        int jp = RowBlade(a, b, jm, j, flag);
                        Column(a, j, jp, tr, ref im, ref mm);
                        int back = jp ^ (1 << a) ^ (1 << j) ^ (1 << b);
                        int f2 = back == jm ? 0 : 1;
                        if (f2 == 1 && (back ^ Full) != jm) { mm++; continue; }
                        int gr = Gd(j, jp), gc = Gd(b, jm);
                        bool any = false;
                        for (int k = 0; k < K; k++)
                        {
                            long x = (long)gr * tc[row * K + k], y = (long)gc * tr[(b * 2 + f2) * K + k];
                            w[k] = x + y; w2[k] = x - y; any |= x != 0 || y != 0;
                        }
                        if (any) { Outer(ga, w); Outer(gs, w2); }
                    }
                    // gauge-perpendicularity, polarised: sigma_a2 O_a(t)_a2 + sigma_a O_a2(t)_a = 0
                    for (int a2 = a; a2 < N; a2++)
                    {
                        Column(a2, b, jm, t2, ref im, ref mm);
                        for (int flag = 0; flag < 2; flag++)
                        {
                            bool any = false;
                            for (int k = 0; k < K; k++)
                            {
                                w[k] = (long)G.Sigma(a2) * tc[(a2 * 2 + flag) * K + k] + (long)G.Sigma(a) * t2[(a * 2 + flag) * K + k];
                                any |= w[k] != 0;
                            }
                            if (any) Outer(gp, w);
                        }
                    }
                }
            lock (lockObj)
            {
                for (int x = 0; x < K; x++) for (int y = 0; y < K; y++) { res.G0[x, y] += g0[x, y]; res.GA[x, y] += ga[x, y]; res.GS[x, y] += gs[x, y]; res.GP[x, y] += gp[x, y]; }
                res.Columns += cols; ImaginaryMine += im; ComplementMismatch += mm;
            }
        });
        return res;
    }

    public static List<Fr[]> Null(long[,] g)
    {
        var rows = new List<Fr[]>();
        for (int i = 0; i < K; i++) { var r = new Fr[K]; for (int j = 0; j < K; j++) r[j] = Fr.Of(g[i, j], 1); rows.Add(r); }
        return Mx.NullSpace(rows, K);
    }

    public static long[] ToInt(Fr[] v)
    {
        BigInteger l = 1;
        foreach (var x in v) l = l * x.D / BigInteger.GreatestCommonDivisor(l, x.D);
        return v.Select(x => (long)(x.N * (l / x.D))).ToArray();
    }

    /// <summary>Number of (column, row) cells, over ALL columns and all 14 axis covectors, where one of the given combinations is non-zero.</summary>
    public long[] VerifyRelationsEverywhere(List<long[]> vecs)
    {
        var bad = new long[vecs.Count];
        Parallel.For(0, Dim, SymbolBlocks.Po, () => (Tab: new int[RowsPerColumn * K], Bad: new long[vecs.Count]), (jm, _, st) =>
        {
            long im = 0, mm = 0;
            for (int a = 0; a < N; a++)
                for (int b = 0; b < N; b++)
                {
                    if (a == b) continue;
                    Column(a, b, jm, st.Tab, ref im, ref mm);
                    for (int row = 0; row < RowsPerColumn; row++)
                        for (int v = 0; v < vecs.Count; v++)
                        {
                            long s = 0; var vec = vecs[v];
                            for (int k = 0; k < K; k++) s += vec[k] * st.Tab[row * K + k];
                            if (s != 0) st.Bad[v]++;
                        }
                }
            if (im != 0 || mm != 0) { Interlocked.Add(ref ImaginaryMine, im); Interlocked.Add(ref ComplementMismatch, mm); }
            return st;
        }, st => { lock (bad) for (int v = 0; v < bad.Length; v++) bad[v] += st.Bad[v]; });
        return bad;
    }

    /// <summary>Gauge-perpendicularity of the four own operators on every column and every pair of axes (count of violations, cells tested).</summary>
    public (long Bad, long Tested) VerifyMineGaugePerpendicularEverywhere()
    {
        long bad = 0, tested = 0;
        Parallel.For(0, Dim, SymbolBlocks.Po, jm =>
        {
            long lb = 0, lt = 0;
            for (int k = 0; k < 4; k++)
                for (int a = 0; a < N; a++)
                    for (int a2 = a; a2 < N; a2++)
                        for (int b = 0; b < N; b++)
                        {
                            // sigma_a2 O_a(t)_a2 + sigma_a O_a2(t)_a, t = e_b (x) f_J
                            var x = MineCoef(a, b, jm, a2, k); var y = MineCoef(a2, b, jm, a, k);
                            lt++;
                            if (G.Sigma(a2) * x.Re + G.Sigma(a) * y.Re != 0 || G.Sigma(a2) * x.Im + G.Sigma(a) * y.Im != 0) lb++;
                        }
            Interlocked.Add(ref bad, lb); Interlocked.Add(ref tested, lt);
        });
        return (bad, tested);
    }
}
