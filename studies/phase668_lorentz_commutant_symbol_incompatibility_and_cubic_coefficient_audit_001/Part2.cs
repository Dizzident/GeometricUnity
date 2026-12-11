using System.Numerics;
using Phase633;
using Phase654;

namespace Phase668;

/// <summary>
/// Principal symbols on V = R^n (x) Cl(n), index (b, J). For a covector p (lower components, integers):
///   (L t)_j  = sum_{a,b} sigma_a sigma_b p_a Gamma_jab t_b      (left multiplication by the degree-3 monomial)
///   (R t)_j  = sum_{a,b} sigma_a sigma_b p_a t_b Gamma_jab      (right multiplication)
///   (L' t)_j = ... (Omega Gamma_jab) t_b,   (R' t)_j = ... t_b (Omega Gamma_jab),   Omega = volume monomial.
/// The matrices split into equal dense blocks; all four are stored block by block.
/// </summary>
public sealed class SymbolBlocks
{
    public const int NOp = 4;
    public readonly Cl Cl; public readonly int[] P; public readonly bool Omega;
    public int Nb, R, C;
    public short[] Data = [];            // [(blk * NOp + op) * R + r] * C + c
    public int[] RowId = [], ColId = []; // global index j * Dim + J
    public int FullDim, Gauge;
    public static readonly ParallelOptions Po = new() { MaxDegreeOfParallelism = 4 };

    public SymbolBlocks(Cl cl, int[] p, bool omega)
    {
        Cl = cl; P = p; Omega = omega;
        int n = cl.N, dim = cl.Dim, full = cl.Full;
        FullDim = n * dim; Gauge = dim;
        var supp = Enumerable.Range(0, n).Where(a => p[a] != 0).ToArray();
        int smask = supp.Aggregate(0, (m, a) => m | (1 << a)), a0 = supp[0];
        bool single = supp.Length == 1;
        int Key(int c) => (c & ~smask) | ((BitOperations.PopCount((uint)(c & smask)) & 1) != 0 ? 1 << a0 : 0);
        int Canon(int c) => omega ? Math.Min(Key(c), Key(c ^ full)) : Key(c);
        var blockOf = new int[dim]; Array.Fill(blockOf, -1);
        Nb = 0;
        for (int c = 0; c < dim; c++) { int k = Canon(c); if (blockOf[k] < 0) blockOf[k] = Nb++; }
        var colBlk = new int[FullDim]; var colLoc = new int[FullDim]; var rowBlk = new int[FullDim]; var rowLoc = new int[FullDim];
        var cc = new int[Nb]; var rc = new int[Nb];
        for (int b = 0; b < n; b++)
            for (int j = 0; j < dim; j++)
            {
                int g = b * dim + j;
                if (single && b == a0) { colBlk[g] = -1; rowBlk[g] = -1; continue; }
                int cb = blockOf[Canon(j ^ (1 << b))]; colBlk[g] = cb; colLoc[g] = cc[cb]++;
                int rb = blockOf[Canon(j ^ (1 << b) ^ (1 << a0))]; rowBlk[g] = rb; rowLoc[g] = rc[rb]++;
            }
        C = cc.Max(); R = rc.Max();
        if (cc.Any(x => x != C) || rc.Any(x => x != R)) throw new InvalidOperationException("unequal blocks");
        Data = new short[(long)Nb * NOp * R * C];
        RowId = new int[Nb * R]; ColId = new int[Nb * C];
        for (int g = 0; g < FullDim; g++)
        {
            if (colBlk[g] >= 0) ColId[colBlk[g] * C + colLoc[g]] = g;
            if (rowBlk[g] >= 0) RowId[rowBlk[g] * R + rowLoc[g]] = g;
        }
        long bad = 0;
        Parallel.For(0, dim, Po, jm =>
        {
            for (int b = 0; b < n; b++)
            {
                int col = b * dim + jm;
                if (colBlk[col] < 0) continue;
                int blk = colBlk[col], cl0 = colLoc[col];
                foreach (int a in supp)
                {
                    if (a == b) continue;
                    for (int j = 0; j < n; j++)
                    {
                        if (j == a || j == b) continue;
                        int m = (1 << j) | (1 << a) | (1 << b);
                        int cf = cl.Sigma(a) * cl.Sigma(b) * p[a] * Cl.Perm3(j, a, b);
                        int o = jm ^ m;
                        int sl = cl.S(m, jm), sr = cl.S(jm, m);
                        int row = j * dim + o;
                        if (rowBlk[row] != blk) { Interlocked.Increment(ref bad); continue; }
                        long baseIdx = ((long)blk * NOp * R + rowLoc[row]) * C + cl0;
                        long opStride = (long)R * C;
                        Data[baseIdx] += (short)(cf * sl);
                        Data[baseIdx + opStride] += (short)(cf * sr);
                        if (omega)
                        {
                            int row2 = j * dim + (o ^ full);
                            if (rowBlk[row2] != blk) { Interlocked.Increment(ref bad); continue; }
                            long b2 = ((long)blk * NOp * R + rowLoc[row2]) * C + cl0;
                            Data[b2 + 2 * opStride] += (short)(cf * sl * cl.S(full, o));
                            Data[b2 + 3 * opStride] += (short)(cf * cl.S(jm, full) * cl.S(jm ^ full, m));
                        }
                    }
                }
            }
        });
        if (bad != 0) throw new InvalidOperationException("entry outside its block");
    }

    public long Idx(int blk, int op, int r, int c) => (((long)blk * NOp + op) * R + r) * C + c;

    /// <summary>Residue of a Gaussian rational (re, im) mod p, with i -> iota.</summary>
    public static long Res((Fr Re, Fr Im) z, long p, long iota)
    {
        long F(Fr x) => La.Mod((long)(x.N % p) * La.InvMod(La.Mod((long)(x.D % p), p), p) % p, p);
        return (F(z.Re) + iota * F(z.Im)) % p;
    }

    /// <summary>Rank mod p (summed over blocks) of cL L + cR R + cL' L' + cR' R'.</summary>
    public long RankMod((Fr Re, Fr Im)[] coef, long p)
    {
        long iota = La.SqrtMinusOne(p);
        var res = coef.Select(z => Res(z, p, iota)).ToArray();
        long total = 0;
        int sz = R * C;
        Parallel.For(0, Nb, Po, () => (Buf: new long[sz], Sum: 0L), (blk, _, st) =>
        {
            var buf = st.Buf;
            Array.Clear(buf);
            for (int op = 0; op < NOp; op++)
            {
                long f = res[op]; if (f == 0) continue;
                long off = ((long)blk * NOp + op) * sz;
                for (int i = 0; i < sz; i++) { int v = Data[off + i]; if (v != 0) buf[i] = (buf[i] + f * (v < 0 ? v + p : v)) % p; }
            }
            return (buf, st.Sum + La.RankMod(buf, R, C, p));
        }, st => Interlocked.Add(ref total, st.Sum));
        return total;
    }

    public long[] IntBlock(int blk, long[] coef)
    {
        int sz = R * C;
        var m = new long[sz];
        for (int op = 0; op < NOp; op++)
        {
            if (coef[op] == 0) continue;
            long off = ((long)blk * NOp + op) * sz;
            for (int i = 0; i < sz; i++) m[i] += coef[op] * Data[off + i];
        }
        return m;
    }

    private sealed class ArrCmp : IEqualityComparer<long[]>
    {
        public bool Equals(long[]? a, long[]? b) => a is not null && b is not null && a.AsSpan().SequenceEqual(b);
        public int GetHashCode(long[] a) { var h = new HashCode(); foreach (long v in a) h.Add(v); return h.ToHashCode(); }
    }

    /// <summary>Exact rank over Q (summed over blocks) of an integer combination; identical blocks are computed once.</summary>
    public (long Rank, int Distinct) RankExact(long[] coef)
    {
        var distinct = new Dictionary<long[], int>(new ArrCmp());
        var list = new List<long[]>(); var which = new int[Nb];
        for (int blk = 0; blk < Nb; blk++)
        {
            var m = IntBlock(blk, coef);
            if (!distinct.TryGetValue(m, out int id)) { id = list.Count; distinct[m] = id; list.Add(m); }
            which[blk] = id;
        }
        var ranks = new int[list.Count];
        Parallel.For(0, list.Count, Po, i => ranks[i] = La.RankExact(list[i], R, C));
        long tot = 0; for (int blk = 0; blk < Nb; blk++) tot += ranks[which[blk]];
        return (tot, list.Count);
    }

    /// <summary>Exact ranks of an integer combination restricted to the two classes of algebra degree (1,2 mod 4) and (0,3 mod 4).</summary>
    public (long RankK, long RankP, long Mixing, long Preserving) RankExactByClass(long[] coef)
    {
        int dim = Cl.Dim;
        static bool IsK(int blade) { int d = BitOperations.PopCount((uint)blade) & 3; return d is 1 or 2; }
        long rk = 0, rp = 0, mix = 0, pres = 0;
        Parallel.For(0, Nb, Po, blk =>
        {
            var m = IntBlock(blk, coef);
            var rowK = Enumerable.Range(0, R).Select(r => IsK(RowId[blk * R + r] % dim)).ToArray();
            var colK = Enumerable.Range(0, C).Select(c => IsK(ColId[blk * C + c] % dim)).ToArray();
            long lm = 0, lp = 0;
            for (int r = 0; r < R; r++) for (int c = 0; c < C; c++) if (m[r * C + c] != 0) { if (rowK[r] == colK[c]) lp++; else lm++; }
            long a = 0, b = 0;
            foreach (bool cls in new[] { true, false })
            {
                var rs = Enumerable.Range(0, R).Where(r => rowK[r] == cls).ToArray();
                var cs = Enumerable.Range(0, C).Where(c => colK[c] == cls).ToArray();
                if (rs.Length == 0 || cs.Length == 0) continue;
                var sub = new long[rs.Length * cs.Length];
                for (int i = 0; i < rs.Length; i++) for (int j = 0; j < cs.Length; j++) sub[i * cs.Length + j] = m[rs[i] * C + cs[j]];
                int rank = La.RankExact(sub, rs.Length, cs.Length);
                if (cls) a = rank; else b = rank;
            }
            Interlocked.Add(ref rk, a); Interlocked.Add(ref rp, b); Interlocked.Add(ref mix, lm); Interlocked.Add(ref pres, lp);
        });
        return (rk, rp, mix, pres);
    }

    /// <summary>
    /// Exact determinant polynomials det(L_b + z R_b) of all blocks (square blocks, no volume-element operators needed),
    /// grouped: polynomial -> number of blocks.
    /// </summary>
    public Dictionary<string, (Pol P, int Count)> DetPolynomials(out int distinctPairs)
    {
        if (R != C) throw new InvalidOperationException("blocks not square");
        int sz = R * C, n = R;
        var distinct = new Dictionary<long[], int>(new ArrCmp());
        var list = new List<long[]>(); var which = new int[Nb];
        for (int blk = 0; blk < Nb; blk++)
        {
            var key = new long[2 * sz];
            long o0 = ((long)blk * NOp) * sz, o1 = ((long)blk * NOp + 1) * sz;
            for (int i = 0; i < sz; i++) { key[i] = Data[o0 + i]; key[sz + i] = Data[o1 + i]; }
            if (!distinct.TryGetValue(key, out int id)) { id = list.Count; distinct[key] = id; list.Add(key); }
            which[blk] = id;
        }
        distinctPairs = list.Count;
        var pts = Enumerable.Range(-(n / 2), n + 1).Select(x => (long)x).ToArray();
        var vals = new BigInteger[list.Count][];
        Parallel.For(0, list.Count, Po, i =>
        {
            var key = list[i]; var v = new BigInteger[pts.Length]; var m = new long[sz];
            for (int t = 0; t < pts.Length; t++)
            {
                for (int k = 0; k < sz; k++) m[k] = key[k] + pts[t] * key[sz + k];
                v[t] = La.DetExact(m, n);
            }
            vals[i] = v;
        });
        var groups = new Dictionary<string, (BigInteger[] V, int Count)>();
        for (int blk = 0; blk < Nb; blk++)
        {
            var v = vals[which[blk]];
            string k = string.Join(",", v.Select(x => x.ToString()));
            groups[k] = groups.TryGetValue(k, out var g) ? (g.V, g.Count + 1) : (v, 1);
        }
        var res = new Dictionary<string, (Pol, int)>();
        var xs = pts.Select(x => Ex.F(x)).ToArray();
        foreach (var (k, g) in groups) res[k] = (Pol.Interpolate(xs, g.V.Select(x => Fr.Of(x, 1)).ToArray()), g.Count);
        return res;
    }
}

public static class Sym2
{
    /// <summary>Adjoint relations under the pairing g^{jj} x (-scalar part of s_j t_j): counts of violating entries of L^T = -R and L'^T = eps R'.</summary>
    public static (long Entries, long BadLR, long BadPrimeMinus, long BadPrimePlus) Adjoint(Cl cl)
    {
        int n = cl.N, dim = cl.Dim, full = cl.Full;
        var g = new int[dim];
        for (int j = 0; j < dim; j++) g[j] = -cl.S(j, j);
        long entries = 0, bad = 0, badM = 0, badP = 0;
        Parallel.For(0, dim, SymbolBlocks.Po, jm =>
        {
            long le = 0, lb = 0, lm = 0, lp = 0;
            for (int a = 0; a < n; a++)
                for (int b = 0; b < n; b++)
                {
                    if (b == a) continue;
                    for (int j = 0; j < n; j++)
                    {
                        if (j == a || j == b) continue;
                        int m = (1 << j) | (1 << a) | (1 << b);
                        // L[(j, J^m), (b, J)] and R[(b, J), (j, J^m)]
                        int o = jm ^ m;
                        int lv = cl.Sigma(a) * cl.Sigma(b) * Cl.Perm3(j, a, b) * cl.S(m, jm);
                        int rv = cl.Sigma(a) * cl.Sigma(j) * Cl.Perm3(b, a, j) * cl.S(o, m);
                        int gr = cl.Sigma(j) * g[o], gc = cl.Sigma(b) * g[jm];
                        le++;
                        if (gr * lv + gc * rv != 0) lb++;
                        // L'[(j, J^m^full), (b, J)] and R'[(b, J), (j, J^m^full)]
                        int o2 = o ^ full;
                        int lpv = cl.Sigma(a) * cl.Sigma(b) * Cl.Perm3(j, a, b) * cl.S(m, jm) * cl.S(full, o);
                        int rpv = cl.Sigma(a) * cl.Sigma(j) * Cl.Perm3(b, a, j) * cl.S(o2, full) * cl.S(o2 ^ full, m);
                        int gr2 = cl.Sigma(j) * g[o2];
                        if (gr2 * lpv + gc * rpv != 0) lm++;
                        if (gr2 * lpv - gc * rpv != 0) lp++;
                    }
                }
            Interlocked.Add(ref entries, le); Interlocked.Add(ref bad, lb); Interlocked.Add(ref badM, lm); Interlocked.Add(ref badP, lp);
        });
        return (entries, bad, badM, badP);
    }

    /// <summary>
    /// Covector-independent kernel: common kernel of sigma(e_a), a = 0..n-1, of cL L + cR R (Gaussian integer
    /// coefficients). It is block diagonal in the label C = J xor {b}; each block is a (n*n) x n stack (realified if complex).
    /// </summary>
    public static long CommonKernel(Cl cl, (long Re, long Im) cL, (long Re, long Im) cR)
    {
        int n = cl.N, dim = cl.Dim;
        bool cplx = cL.Im != 0 || cR.Im != 0;
        long total = 0;
        Parallel.For(0, dim, SymbolBlocks.Po, label =>
        {
            int rows = n * n, cols = n;
            var re = new long[rows * cols]; var im = new long[rows * cols];
            for (int b = 0; b < n; b++)
            {
                int jm = label ^ (1 << b);
                for (int a = 0; a < n; a++)
                {
                    if (a == b) continue;
                    for (int j = 0; j < n; j++)
                    {
                        if (j == a || j == b) continue;
                        int m = (1 << j) | (1 << a) | (1 << b);
                        int cf = cl.Sigma(a) * cl.Sigma(b) * Cl.Perm3(j, a, b);
                        int sl = cl.S(m, jm), sr = cl.S(jm, m);
                        re[(a * n + j) * cols + b] = cf * (cL.Re * sl + cR.Re * sr);
                        im[(a * n + j) * cols + b] = cf * (cL.Im * sl + cR.Im * sr);
                    }
                }
            }
            int ker;
            if (!cplx) ker = cols - La.RankExact(re, rows, cols);
            else
            {
                var big = new long[2 * rows * 2 * cols];
                for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++)
                    {
                        big[r * 2 * cols + c] = re[r * cols + c]; big[r * 2 * cols + cols + c] = -im[r * cols + c];
                        big[(rows + r) * 2 * cols + c] = im[r * cols + c]; big[(rows + r) * 2 * cols + cols + c] = re[r * cols + c];
                    }
                ker = (2 * cols - La.RankExact(big, 2 * rows, 2 * cols)) / 2;
            }
            Interlocked.Add(ref total, ker);
        });
        return total;
    }
}
