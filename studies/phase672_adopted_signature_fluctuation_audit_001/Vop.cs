using System.Numerics;
using P665;
using P666;

namespace P672;

/// <summary>One elementary operator on V = m* (x) Cl(m) in LOWER one-form components:
/// (t_b = X)  ->  (t_j = e_L X e_R), all other components zero.</summary>
public readonly record struct TKey(int J, int B, int L, int R);

/// <summary>Orthogonal frame with integer metric g_a and Clifford squares G_a^2 = eps g_a. Monomials e_J (bit mask,
/// increasing order): e_I e_J = Sgn(I,J) GP[I and J] e_{I xor J}.</summary>
public sealed class Frame
{
    public const int NAX = 14, NM = 1 << NAX, DIM = NAX * NM, FULL = NM - 1;
    public readonly long[] G, Sq; public readonly long[] GP = new long[NM]; public readonly int[] XL = new int[NM];
    public readonly long Lcm; public readonly long Om2; public readonly int Eps;
    public Frame(long[] g, int eps = 1)
    {
        G = (long[])g.Clone(); Eps = eps; Sq = g.Select(x => eps * x).ToArray();
        long l = 1; foreach (long v in g) { long a = Math.Abs(v); l = l / (long)BigInteger.GreatestCommonDivisor(l, a) * a; }
        Lcm = l;
        for (int J = 0; J < NM; J++)
        {
            long p = 1; int x = 0;
            for (int a = 0; a < NAX; a++) if ((J >> a & 1) == 1) { p = checked(p * Sq[a]); x ^= (1 << a) - 1; }
            GP[J] = p; XL[J] = x;
        }
        Om2 = Coef(FULL, FULL);
    }
    /// <summary>(-1)^#{(i in I, j in J) : i > j}.</summary>
    public int Sgn(int I, int J) => (BitOperations.PopCount((uint)(J & XL[I])) & 1) == 0 ? 1 : -1;
    public long Coef(int I, int J) => Sgn(I, J) * GP[I & J];
    /// <summary>e_L e_J e_R = LR(L,R,J) e_{J xor L xor R}.</summary>
    public long LR(int L, int R, int J) { int K = L ^ J; return checked(Sgn(L, J) * GP[L & J] * (Sgn(K, R) * GP[K & R])); }
    public static int Pop(int x) => BitOperations.PopCount((uint)x);
}

/// <summary>An operator on V as an element of M_14 (x) Cl (x) Cl^op with rational coefficients (integer numerators over
/// one positive denominator). Cl(14) is central simple, so the left-right monomials e_L (.) e_R are a BASIS of End(Cl):
/// the expansion is unique and the operator vanishes iff the table is empty.</summary>
public sealed class SOp
{
    public readonly Frame F; public readonly Dictionary<TKey, Int128> T = new(); public BigInteger Den = BigInteger.One;
    public SOp(Frame f) { F = f; }
    public bool IsZero => T.Count == 0;
    public int Terms => T.Count;
    public void Add(TKey k, Int128 v)
    {
        if (v == 0) return;
        if (T.TryGetValue(k, out var o)) { var s = checked(o + v); if (s == 0) T.Remove(k); else T[k] = s; }
        else T[k] = v;
    }
    public void Add(int j, int b, int L, int R, Int128 v) => Add(new TKey(j, b, L, R), v);
    /// <summary>Composition: (a b)(t) = a(b(t)).</summary>
    public static SOp operator *(SOp a, SOp b)
    {
        var r = new SOp(a.F) { Den = a.Den * b.Den }; var f = a.F;
        var byOut = new List<(TKey k, Int128 v)>[Frame.NAX];
        for (int i = 0; i < Frame.NAX; i++) byOut[i] = new();
        foreach (var (k, v) in b.T) byOut[k.J].Add((k, v));
        checked
        {
            foreach (var (ka, va) in a.T)
                foreach (var (kb, vb) in byOut[ka.B])
                {
                    Int128 c = va * vb * f.Coef(ka.L, kb.L) * f.Coef(kb.R, ka.R);
                    r.Add(new TKey(ka.J, kb.B, ka.L ^ kb.L, kb.R ^ ka.R), c);
                }
        }
        return r;
    }
    /// <summary>ca * this + cb * o (rational combination; result over the least common denominator).</summary>
    public SOp Plus(SOp o, Q ca, Q cb)
    {
        BigInteger da = Den * ca.D, db = o.Den * cb.D;
        var den = da * db / BigInteger.GreatestCommonDivisor(da, db);
        var fa = (Int128)(ca.N * (den / da)); var fb = (Int128)(cb.N * (den / db));
        var r = new SOp(F) { Den = den };
        checked { foreach (var (k, v) in T) r.Add(k, v * fa); foreach (var (k, v) in o.T) r.Add(k, v * fb); }
        return r;
    }
    public SOp Plus(SOp o) => Plus(o, Q.One, Q.One);
    public SOp Minus(SOp o) => Plus(o, Q.One, -Q.One);
    public SOp Scaled(Q c) => Plus(new SOp(F), c, Q.One);
    /// <summary>Divide numerators and denominator by their common factor; the operator is unchanged.</summary>
    public SOp Reduced()
    {
        BigInteger g = Den; foreach (var v in T.Values) { g = BigInteger.GreatestCommonDivisor(g, (BigInteger)v); if (g.IsOne) break; }
        var r = new SOp(F) { Den = Den / g }; foreach (var (k, v) in T) r.T[k] = (Int128)((BigInteger)v / g);
        return r;
    }
    /// <summary>The same operator up to a positive rational factor, with coprime integer numerators and denominator 1
    /// (used only where the scale is irrelevant: zero tests and ranks).</summary>
    public SOp Primitive()
    {
        BigInteger g = BigInteger.Zero; foreach (var v in T.Values) { g = BigInteger.GreatestCommonDivisor(g, (BigInteger)v); if (g.IsOne) break; }
        var r = new SOp(F); if (g.IsZero) return r; foreach (var (k, v) in T) r.T[k] = (Int128)((BigInteger)v / g);
        return r;
    }
    public bool Same(SOp o) => Minus(o).IsZero;
    /// <summary>Trace on V: only the identity monomials (L = R = 0, j = b) have a trace.</summary>
    public Q Trace() { BigInteger s = BigInteger.Zero; foreach (var (k, v) in T) if (k.J == k.B && k.L == 0 && k.R == 0) s += (BigInteger)v; return new Q(s * Frame.NM, Den); }
    /// <summary>Adjoint for the pairing sum_j g^jj (-scal(s_j t_j)): scal(s e_L t e_R) = scal(e_R s e_L t).</summary>
    public SOp Adjoint()
    {
        var r = new SOp(F) { Den = Den * F.Lcm };
        checked { foreach (var (k, v) in T) r.Add(new TKey(k.B, k.J, k.R, k.L), v * F.G[k.B] * (F.Lcm / F.G[k.J])); }
        return r;
    }

    // ---------------- constructors
    public static SOp Identity(Frame f) { var r = new SOp(f); for (int j = 0; j < Frame.NAX; j++) r.Add(j, j, 0, 0, 1); return r; }
    /// <summary>Left multiplication by the monomial e_m on every component.</summary>
    public static SOp LeftMono(Frame f, int m) { var r = new SOp(f); for (int j = 0; j < Frame.NAX; j++) r.Add(j, j, m, 0, 1); return r; }
    public static SOp RightMono(Frame f, int m) { var r = new SOp(f); for (int j = 0; j < Frame.NAX; j++) r.Add(j, j, 0, m, 1); return r; }
    /// <summary>G_j G_a G_b (distinct) = sign e_mask.</summary>
    public static (int mask, int sign) Gam3(Frame f, int j, int a, int b)
    {
        int m = (1 << j) | (1 << a); int x = f.Sgn(1 << j, 1 << a); x *= f.Sgn(m, 1 << b); m |= 1 << b; return (m, x);
    }
    /// <summary>Principal symbol in lower components:
    ///   (sigma(p) t)_j = sum_{a != b, both != j} g^a g^b p_a ( cL M G_jab t_b + cR t_b M G_jab ),
    /// M = 1 (omegaSign = 0) or M = 1 + s Omega / w with w^2 = Omega^2 (omegaSign = s, w = root).
    /// E3A: cL = cR = -1; E3C: cL = +1, cR = -1.</summary>
    public static SOp Symbol(Frame f, long[] p, int cL, int cR, int omegaSign = 0, long root = 1)
    {
        var r = new SOp(f); long d2 = checked(f.Lcm * f.Lcm);
        r.Den = (BigInteger)d2 * (omegaSign != 0 ? root : 1);
        long baseF = omegaSign != 0 ? root : 1;
        checked
        {
            for (int a = 0; a < Frame.NAX; a++)
            {
                if (p[a] == 0) continue;
                for (int b = 0; b < Frame.NAX; b++)
                {
                    if (b == a) continue;
                    for (int j = 0; j < Frame.NAX; j++)
                    {
                        if (j == a || j == b) continue;
                        var (m, x) = Gam3(f, j, a, b);
                        long w = d2 / (f.G[a] * f.G[b]) * p[a] * x;
                        if (cL != 0) r.Add(j, b, m, 0, (Int128)w * baseF * cL);
                        if (cR != 0) r.Add(j, b, 0, m, (Int128)w * baseF * cR);
                        if (omegaSign != 0)
                        {
                            long c = f.Coef(Frame.FULL, m) * omegaSign;       // Omega e_m = c e_{FULL^m}
                            if (cL != 0) r.Add(j, b, Frame.FULL ^ m, 0, (Int128)w * c * cL);
                            if (cR != 0) r.Add(j, b, 0, Frame.FULL ^ m, (Int128)w * c * cR);
                        }
                    }
                }
            }
        }
        return r;
    }
    /// <summary>The algebraic term of the linearisation at a displacement T (lower components, multivectors with
    /// rational coefficients):  (A t)_j = sum_{a != b, both != j} g^a g^b ( cL M G_jab [T_a, t_b] + cR [T_a, t_b] M G_jab ).</summary>
    public static SOp Algebraic(Frame f, Dictionary<int, Q>[] Tf, int cL, int cR, int omegaSign = 0, long root = 1)
    {
        BigInteger dT = BigInteger.One; foreach (var m in Tf) foreach (var v in m.Values) dT = dT * v.D / BigInteger.GreatestCommonDivisor(dT, v.D);
        var r = new SOp(f); long d2 = checked(f.Lcm * f.Lcm); long baseF = omegaSign != 0 ? root : 1;
        r.Den = (BigInteger)d2 * baseF * dT;
        checked
        {
            for (int a = 0; a < Frame.NAX; a++)
            {
                if (Tf[a].Count == 0) continue;
                var ta = Tf[a].Select(kv => (n: kv.Key, c: (Int128)(kv.Value.N * (dT / kv.Value.D)))).ToArray();
                for (int b = 0; b < Frame.NAX; b++)
                {
                    if (b == a) continue;
                    for (int j = 0; j < Frame.NAX; j++)
                    {
                        if (j == a || j == b) continue;
                        var (m0, x) = Gam3(f, j, a, b);
                        long w = d2 / (f.G[a] * f.G[b]) * x;
                        var mg = new List<(int m, Int128 c)> { (m0, (Int128)w * baseF) };
                        if (omegaSign != 0) mg.Add((Frame.FULL ^ m0, (Int128)w * f.Coef(Frame.FULL, m0) * omegaSign));
                        foreach (var (m, cm) in mg)
                            foreach (var (n, cn) in ta)
                            {
                                Int128 c = cm * cn;
                                if (cL != 0)
                                {
                                    r.Add(j, b, m ^ n, 0, c * cL * f.Coef(m, n));      // M G3 T_a t
                                    r.Add(j, b, m, n, -c * cL);                         // - M G3 t T_a
                                }
                                if (cR != 0)
                                {
                                    r.Add(j, b, n, m, c * cR);                          // T_a t M G3
                                    r.Add(j, b, 0, n ^ m, -c * cR * f.Coef(n, m));      // - t T_a M G3
                                }
                            }
                    }
                }
            }
        }
        return r;
    }
    /// <summary>rho(A) in lower components for a g-antisymmetric A (A[c,b] = A^c_b):
    /// (rho(A) t)_c = [s(A), t_c] - sum_b A^b_c t_b,  s(A) = (1/2) sum_{c&lt;d} (A^c_d / G_d^2) e_cd  (G_d^2 = eps g_d).</summary>
    public static SOp Rho(Frame f, Q[,] A)
    {
        BigInteger d = BigInteger.One; foreach (var q in A) d = d * q.D / BigInteger.GreatestCommonDivisor(d, q.D);
        long den = checked((long)d * 2 * f.Lcm);
        var r = new SOp(f) { Den = den };
        checked
        {
            for (int c = 0; c < Frame.NAX; c++) for (int b = 0; b < Frame.NAX; b++) if (!A[b, c].IsZero) r.Add(c, b, 0, 0, -(Int128)(A[b, c].N * (den / A[b, c].D)));
            for (int c = 0; c < Frame.NAX; c++)
                for (int dd = c + 1; dd < Frame.NAX; dd++)
                {
                    if (A[c, dd].IsZero) continue;
                    var co = (Int128)(A[c, dd].N * (den / 2 / f.Sq[dd] / A[c, dd].D));
                    if ((BigInteger)co * 2 * f.Sq[dd] * A[c, dd].D != A[c, dd].N * den) throw new InvalidOperationException("rho scaling");
                    int m = (1 << c) | (1 << dd);
                    for (int j = 0; j < Frame.NAX; j++) { r.Add(j, j, m, 0, co); r.Add(j, j, 0, m, -co); }
                }
        }
        return r;
    }
}

/// <summary>Integer matrix of an operator on the monomial basis (b, J) of V (column-compressed), numerators only.</summary>
public sealed class Csr
{
    public int[] ColStart = Array.Empty<int>(); public int[] Row = Array.Empty<int>(); public long[] Val = Array.Empty<long>(); public BigInteger Den = BigInteger.One;
    public long Nnz => Row.LongLength;

    public static Csr Realize(SOp op)
    {
        var f = op.F; const int NM = Frame.NM, NAX = Frame.NAX;
        var byLeg = new List<(int j, int L, int R, long c)>[NAX]; for (int b = 0; b < NAX; b++) byLeg[b] = new();
        foreach (var (k, v) in op.T) byLeg[k.B].Add((k.J, k.L, k.R, checked((long)v)));
        const int chunk = 1024; int nChunks = Frame.DIM / chunk;
        var rows = new int[nChunks][]; var vals = new long[nChunks][]; var cnt = new int[Frame.DIM];
        Parallel.For(0, nChunks, Report.PO, () => (buf: new long[Frame.DIM], touched: new List<int>()), (ch, _, st) =>
        {
            var (buf, touched) = st; var lr = new List<int>(); var lv = new List<long>();
            for (int col = ch * chunk; col < (ch + 1) * chunk; col++)
            {
                int b = col / NM, J = col % NM;
                foreach (var (j, L, R, c) in byLeg[b])
                {
                    int row = j * NM + (J ^ L ^ R); long x = checked(c * f.LR(L, R, J));
                    if (buf[row] == 0) touched.Add(row);
                    buf[row] = checked(buf[row] + x);
                }
                int n0 = lr.Count;
                foreach (int row in touched) { long x = buf[row]; buf[row] = 0; if (x != 0) { lr.Add(row); lv.Add(x); } }
                // (a row that cancelled to zero and was touched again is listed twice; the second visit finds zero)
                touched.Clear();
                cnt[col] = lr.Count - n0;
            }
            rows[ch] = lr.ToArray(); vals[ch] = lv.ToArray();
            return st;
        }, _ => { });
        var m = new Csr { Den = op.Den, ColStart = new int[Frame.DIM + 1] };
        for (int c = 0; c < Frame.DIM; c++) m.ColStart[c + 1] = m.ColStart[c] + cnt[c];
        m.Row = new int[m.ColStart[Frame.DIM]]; m.Val = new long[m.Row.Length];
        int pos = 0;
        for (int ch = 0; ch < nChunks; ch++) { Array.Copy(rows[ch], 0, m.Row, pos, rows[ch].Length); Array.Copy(vals[ch], 0, m.Val, pos, vals[ch].Length); pos += rows[ch].Length; }
        return m;
    }
    public bool IsZero => Row.Length == 0;
}

/// <summary>Dense scratch vector with a touched list, for applying sparse operators to sparse vectors.</summary>
public sealed class Scratch
{
    public readonly Int128[] Buf = new Int128[Frame.DIM]; public readonly List<int> Touched = new();
    public void Add(int r, Int128 v) { if (Buf[r] == 0) Touched.Add(r); Buf[r] = checked(Buf[r] + v); }
    /// <summary>Returns the non-zero entries and clears the buffer.</summary>
    public (int[] idx, Int128[] val) Take()
    {
        var li = new List<int>(Touched.Count); var lv = new List<Int128>(Touched.Count);
        foreach (int r in Touched) { var x = Buf[r]; if (x != 0) { li.Add(r); lv.Add(x); Buf[r] = 0; } }
        Touched.Clear();
        return (li.ToArray(), lv.ToArray());
    }
    public (int[] idx, Int128[] val) Apply(Csr m, int[] idx, Int128[] val)
    {
        for (int t = 0; t < idx.Length; t++)
        {
            int c = idx[t]; var v = val[t];
            for (int q = m.ColStart[c]; q < m.ColStart[c + 1]; q++) Add(m.Row[q], checked(v * m.Val[q]));
        }
        return Take();
    }
}

/// <summary>Block decomposition of sparse integer matrices on V and exact block ranks.</summary>
public sealed class Blocks
{
    public readonly List<(int[] rows, int[] cols)> Comp = new();
    public int MaxRows, MaxCols;
    /// <summary>Connected components of the bipartite graph (row nodes, column nodes) of the union pattern.</summary>
    public Blocks(params Csr[] mats)
    {
        int n = Frame.DIM; var par = new int[2 * n]; for (int i = 0; i < 2 * n; i++) par[i] = i;
        int Find(int a) { while (par[a] != a) { par[a] = par[par[a]]; a = par[a]; } return a; }
        var used = new bool[2 * n];
        foreach (var m in mats)
            for (int c = 0; c < n; c++)
                for (int q = m.ColStart[c]; q < m.ColStart[c + 1]; q++)
                {
                    int ra = Find(m.Row[q]), rb = Find(n + c); if (ra != rb) par[ra] = rb;
                    used[m.Row[q]] = true; used[n + c] = true;
                }
        var map = new Dictionary<int, int>(); var lr = new List<List<int>>(); var lc = new List<List<int>>();
        for (int i = 0; i < 2 * n; i++)
        {
            if (!used[i]) continue;
            int r = Find(i); if (!map.TryGetValue(r, out int id)) { id = lr.Count; map[r] = id; lr.Add(new()); lc.Add(new()); }
            if (i < n) lr[id].Add(i); else lc[id].Add(i - n);
        }
        for (int i = 0; i < lr.Count; i++) { if (lr[i].Count == 0 || lc[i].Count == 0) continue; Comp.Add((lr[i].ToArray(), lc[i].ToArray())); MaxRows = Math.Max(MaxRows, lr[i].Count); MaxCols = Math.Max(MaxCols, lc[i].Count); }
    }
    public string Shapes() => string.Join(" ", Comp.GroupBy(c => (c.rows.Length, c.cols.Length)).OrderBy(g => g.Key).Select(g => $"{g.Key.Item1}x{g.Key.Item2}:{g.Count()}"));

    public long[,] Dense(Csr m, int blk, int[] rowPos)
    {
        var (rows, cols) = Comp[blk]; var d = new long[rows.Length, cols.Length];
        for (int j = 0; j < cols.Length; j++)
            for (int q = m.ColStart[cols[j]]; q < m.ColStart[cols[j] + 1]; q++)
            {
                int rp = rowPos[m.Row[q]]; if (rp < 0 || rp >= rows.Length || rows[rp] != m.Row[q]) throw new InvalidOperationException("entry outside its block");
                d[rp, j] = m.Val[q];
            }
        return d;
    }
    int[]? _rowPos;
    public int[] RowPos()
    {
        if (_rowPos != null) return _rowPos;
        var rp = new int[Frame.DIM]; Array.Fill(rp, -1);
        foreach (var (rows, _) in Comp) for (int i = 0; i < rows.Length; i++) rp[rows[i]] = i;
        return _rowPos = rp;
    }
    /// <summary>Sum of block ranks modulo the prime of f: a LOWER bound for the rank over Q.</summary>
    public long RankMod(Csr m, P667.Fp f)
    {
        var rp = RowPos(); long tot = 0;
        Parallel.For(0, Comp.Count, Report.PO, () => 0L, (blk, _, acc) =>
        {
            var d = Dense(m, blk, rp); int nr = d.GetLength(0), nc = d.GetLength(1);
            bool any = false; var a = new ulong[nr][];
            for (int i = 0; i < nr; i++) { a[i] = new ulong[nc]; for (int j = 0; j < nc; j++) { a[i][j] = f.Of(d[i, j]); any |= d[i, j] != 0; } }
            return any ? acc + f.Rank(a, nc) : acc;
        }, acc => Interlocked.Add(ref tot, acc));
        return tot;
    }
    /// <summary>Sum of EXACT block ranks: a verified integer kernel per block (upper bound) together with the modular
    /// rank (lower bound); if the reconstruction fails the block is eliminated fraction-free in big integers.</summary>
    public (long rank, int fallbacks) RankExact(Csr m)
    {
        var rp = RowPos(); long tot = 0; int fb = 0;
        Parallel.For(0, Comp.Count, Report.PO, () => (r: 0L, f: 0), (blk, _, acc) =>
        {
            var d = Dense(m, blk, rp);
            bool any = false; foreach (long x in d) if (x != 0) { any = true; break; }
            if (!any) return acc;
            var (rk, fell) = ExactRank(d);
            return (acc.r + rk, acc.f + (fell ? 1 : 0));
        }, acc => { Interlocked.Add(ref tot, acc.r); Interlocked.Add(ref fb, acc.f); });
        return (tot, fb);
    }
    public static (int rank, bool fallback) ExactRank(long[,] d)
    {
        int nc = d.GetLength(1);
        var ker = P667.ExactKernel.Kernel(d, out int rmod, out _);
        if (ker != null && nc - ker.Count == rmod) return (rmod, false);
        return (XLA.RankBig(XLA.ToBig(d)), true);
    }
}

/// <summary>An operator table compiled for application to sparse vectors (lower components, index j * 16384 + J).</summary>
public sealed class Applier
{
    public readonly Frame F; public readonly BigInteger Den; readonly (int j, int L, int R, long c)[][] _byLeg;
    public Applier(SOp op)
    {
        F = op.F; Den = op.Den; var l = new List<(int, int, int, long)>[Frame.NAX]; for (int b = 0; b < Frame.NAX; b++) l[b] = new();
        foreach (var (k, v) in op.T) l[k.B].Add((k.J, k.L, k.R, checked((long)v)));
        _byLeg = l.Select(x => x.ToArray()).ToArray();
    }
    /// <summary>target += factor * (numerator table applied to the vector).</summary>
    public void Accumulate(Scratch target, int[] idx, Int128[] val)
    {
        var f = F;
        checked
        {
            for (int t = 0; t < idx.Length; t++)
            {
                int b = idx[t] / Frame.NM, J = idx[t] % Frame.NM; var v = val[t];
                foreach (var (j, L, R, c) in _byLeg[b]) target.Add(j * Frame.NM + (J ^ L ^ R), v * c * f.LR(L, R, J));
            }
        }
    }
    public (int[] idx, Int128[] val) Apply(Scratch s, int[] idx, Int128[] val) { Accumulate(s, idx, val); return s.Take(); }
    /// <summary>Bring a family of tables to one common denominator.</summary>
    public static SOp[] CommonDen(IEnumerable<SOp> ops)
    {
        var list = ops.ToArray(); BigInteger d = BigInteger.One; foreach (var o in list) d = d * o.Den / BigInteger.GreatestCommonDivisor(d, o.Den);
        return list.Select(o => { var r = new SOp(o.F) { Den = d }; var fct = (Int128)(d / o.Den); checked { foreach (var (k, v) in o.T) r.T[k] = v * fct; } return r; }).ToArray();
    }
}
