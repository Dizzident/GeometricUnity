using System.Numerics;

namespace P669;

/// <summary>Part E: conditional consequences at the algebraic level. Unitary gauge (nu = 0), quadratic operator on
/// the odd one-form in the momentum model, units -nE/N removed:
///   Ktilde_JB(u) = G_JAB u^A + a G_J G_B (J != B) + b g_JB   (lower J, B).</summary>
public static class PartE
{
    /// <summary>Integer matrix 2*Ktilde for 2u (lower components), 2a, 2b.</summary>
    public static long[,] BuildK(Cl cl, long[] u2, long a2, long b2)
    {
        int n = cl.Nv, N = cl.Ns;
        var sig = cl.Sig;
        var k = new long[n * N, n * N];
        for (int j = 0; j < n; j++)
            for (int b = 0; b < n; b++)
            {
                if (j == b)
                {
                    for (int i = 0; i < N; i++) k[j * N + i, b * N + i] += b2 * sig[j];
                    continue;
                }
                if (a2 != 0)
                {
                    var g = cl.G[j] * cl.G[b];
                    for (int i = 0; i < N; i++) k[j * N + i, b * N + g.C[i]] += a2 * g.S[i];
                }
                for (int a = 0; a < n; a++)
                {
                    if (u2[a] == 0) continue;
                    var g = cl.G3(j, a, b);
                    if (g == null) continue;
                    long c = sig[a] * u2[a];
                    for (int i = 0; i < N; i++) k[j * N + i, b * N + g.C[i]] += c * g.S[i];
                }
            }
        return k;
    }

    /// <summary>2u with u in plane 0 (directions 0 and m): u = ((s+1)/2) e_0 + ((s-1)/2) e_m, u.u = s.</summary>
    public static long[] UWithSquare(Cl cl, long s)
    {
        var u2 = new long[cl.Nv];
        u2[0] = s + 1; u2[cl.M] = s - 1;
        return u2;
    }

    /// <summary>Vector-index change of basis: planes k = 1..m-1 go to e_pos +- e_neg, plane 0 is untouched.
    /// Returns (V^T (x) 1) K (V (x) 1). det V = (-2)^(m-1) != 0, so ranks are unchanged.</summary>
    public static long[,] ToLightCone(Cl cl, long[,] k)
    {
        int n = cl.Nv, N = cl.Ns, m = cl.M;
        var v = new long[n, n];
        v[0, 0] = 1; v[m, m] = 1;
        for (int p = 1; p < m; p++) { v[p, p] = 1; v[m + p, p] = 1; v[p, m + p] = 1; v[m + p, m + p] = -1; }
        int dim = n * N;
        var tmp = new long[dim, dim];
        // columns: tmp[:, (B',beta)] = sum_B V[B,B'] K[:, (B,beta)]
        for (int bp = 0; bp < n; bp++)
            for (int b = 0; b < n; b++)
            {
                long c = v[b, bp];
                if (c == 0) continue;
                for (int r = 0; r < dim; r++)
                    for (int be = 0; be < N; be++) { long x = k[r, b * N + be]; if (x != 0) tmp[r, bp * N + be] += c * x; }
            }
        var res = new long[dim, dim];
        for (int jp = 0; jp < n; jp++)
            for (int j = 0; j < n; j++)
            {
                long c = v[j, jp];
                if (c == 0) continue;
                for (int al = 0; al < N; al++)
                    for (int col = 0; col < dim; col++) { long x = tmp[j * N + al, col]; if (x != 0) res[jp * N + al, col] += c * x; }
            }
        return res;
    }

    public sealed class BlockSet
    {
        public List<(int[] rows, int[] cols)> Blocks = new();
        public string Sizes = "";
    }

    /// <summary>Connected components of the bipartite non-zero pattern of the given matrices (union of patterns).</summary>
    public static BlockSet Components(params long[][,] mats)
    {
        int dim = mats[0].GetLength(0);
        var parent = new int[2 * dim];
        for (int i = 0; i < 2 * dim; i++) parent[i] = i;
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        foreach (var m in mats)
            for (int i = 0; i < dim; i++)
                for (int j = 0; j < dim; j++)
                    if (m[i, j] != 0) { int a = Find(i), b = Find(dim + j); if (a != b) parent[a] = b; }
        var rmap = new Dictionary<int, List<int>>(); var cmap = new Dictionary<int, List<int>>();
        for (int i = 0; i < dim; i++) { int r = Find(i); if (!rmap.TryGetValue(r, out var l)) rmap[r] = l = new List<int>(); l.Add(i); }
        for (int j = 0; j < dim; j++) { int r = Find(dim + j); if (!cmap.TryGetValue(r, out var l)) cmap[r] = l = new List<int>(); l.Add(j); }
        var bs = new BlockSet();
        var sizes = new SortedDictionary<string, int>();
        foreach (var key in rmap.Keys.Union(cmap.Keys))
        {
            var rows = rmap.TryGetValue(key, out var rl) ? rl.ToArray() : [];
            var cols = cmap.TryGetValue(key, out var cc) ? cc.ToArray() : [];
            if (rows.Length == 0 || cols.Length == 0) continue;
            bs.Blocks.Add((rows, cols));
            string sk = $"{rows.Length}x{cols.Length}";
            sizes[sk] = sizes.GetValueOrDefault(sk) + 1;
        }
        bs.Sizes = string.Join(", ", sizes.Select(kv => $"{kv.Value} of size {kv.Key}"));
        return bs;
    }

    private static Q[][] Sub(long[,] k0, long[,]? k1, BigInteger s, int[] rows, int[] cols)
    {
        var m = new Q[rows.Length][];
        for (int i = 0; i < rows.Length; i++)
        {
            m[i] = new Q[cols.Length];
            for (int j = 0; j < cols.Length; j++)
            {
                BigInteger v = k0[rows[i], cols[j]];
                if (k1 != null) v += s * k1[rows[i], cols[j]];
                m[i][j] = new Q(v);
            }
        }
        return m;
    }

    public static int RankByBlocks(BlockSet bs, long[,] k0, long[,]? k1, BigInteger s)
    {
        int rank = 0;
        foreach (var (rows, cols) in bs.Blocks) rank += Lin.RankQ(Sub(k0, k1, s, rows, cols));
        return rank;
    }

    public sealed class ShellReport
    {
        public int N, Dim;
        public string A = "", B = "", Shell1 = "", Shell2 = "", BlockSizes = "", BlockSizesAtZeroMomentum = "";
        public int KernelAtZero, KernelAtNull, KernelGenericPlus, KernelGenericMinus, KernelShell1, KernelShell2;
        public bool DeterminantIdentity;
        public string DeterminantFactorisation = "";
        public int TotalDegree, NonSquareBlocks;
    }

    /// <summary>a, b integers; shells predicted at s1 = (b-a)^2 and s2 = mu^2, mu = (b-a)((n-1)a+b)/((n-2)b).</summary>
    public static ShellReport Shells(Cl cl, long a, long b, bool withIdentity)
    {
        int n = cl.Nv, N = cl.Ns, dim = n * N;
        var rep = new ShellReport { N = n, Dim = dim, A = a.ToString(), B = b.ToString() };
        BigInteger s1 = BigInteger.Pow(b - a, 2);
        BigInteger? s2 = null;
        if (b != 0)
        {
            var mu = new Q((b - a) * ((n - 1) * a + b), (n - 2) * b);
            if (!mu.Den.IsOne) throw new InvalidOperationException("choose x0 so that mu is an integer");
            s2 = mu.Num * mu.Num;
            rep.Shell2 = s2.Value.ToString();
        }
        rep.Shell1 = s1.ToString();
        // K(u(s)) = K0 + s K1
        var k0 = ToLightCone(cl, BuildK(cl, UWithSquare(cl, 0), 2 * a, 2 * b));
        var kAt1 = ToLightCone(cl, BuildK(cl, UWithSquare(cl, 1), 2 * a, 2 * b));
        var k1 = new long[dim, dim];
        for (int i = 0; i < dim; i++) for (int j = 0; j < dim; j++) k1[i, j] = kAt1[i, j] - k0[i, j];
        var bs = Components(k0, k1);
        rep.BlockSizes = bs.Sizes;
        rep.NonSquareBlocks = bs.Blocks.Count(x => x.rows.Length != x.cols.Length);
        var kz = ToLightCone(cl, BuildK(cl, new long[n], 2 * a, 2 * b));
        var bz = Components(kz);
        rep.BlockSizesAtZeroMomentum = bz.Sizes;
        rep.KernelAtZero = dim - RankByBlocks(bz, kz, null, 0);
        rep.KernelAtNull = dim - RankByBlocks(bs, k0, k1, 0);
        rep.KernelGenericPlus = dim - RankByBlocks(bs, k0, k1, 5);
        rep.KernelGenericMinus = dim - RankByBlocks(bs, k0, k1, -7);
        rep.KernelShell1 = dim - RankByBlocks(bs, k0, k1, s1);
        rep.KernelShell2 = s2.HasValue ? dim - RankByBlocks(bs, k0, k1, s2.Value) : -1;
        if (withIdentity && s2.HasValue && rep.NonSquareBlocks == 0)
        {
            // det of every block is c (s - s1)^p (s - s2)^q with p, q the kernel dimensions of the block at s1, s2
            bool ok = true;
            var facs = new SortedDictionary<string, int>();
            int total = 0;
            foreach (var (rows, cols) in bs.Blocks)
            {
                int size = rows.Length;
                int p = size - Lin.RankQ(Sub(k0, k1, s1, rows, cols));
                int q = size - Lin.RankQ(Sub(k0, k1, s2.Value, rows, cols));
                BigInteger Cand(BigInteger s) => BigInteger.Pow(s - s1, p) * BigInteger.Pow(s - s2.Value, q);
                BigInteger sRef = -11;
                Q dRef = Lin.DetQ(Sub(k0, k1, sRef, rows, cols));
                if (dRef.IsZero) ok = false;
                for (int t = -8; t <= size + 2 && ok; t++)
                {
                    Q dt = Lin.DetQ(Sub(k0, k1, t, rows, cols));
                    if (dt * new Q(Cand(sRef)) != dRef * new Q(Cand(t))) ok = false;
                }
                string key = $"size {size}: (s - s1)^{p} (s - s2)^{q}";
                facs[key] = facs.GetValueOrDefault(key) + 1;
                total += p + q;
            }
            rep.DeterminantIdentity = ok;
            rep.DeterminantFactorisation = string.Join("; ", facs.Select(kv => $"{kv.Value} block(s) of {kv.Key}"));
            rep.TotalDegree = total;
        }
        return rep;
    }

    public static int RankModOfK(Cl cl, long[] u2, long a2, long b2, long p)
    {
        var k = BuildK(cl, u2, a2, b2);
        int dim = k.GetLength(0);
        var rows = new long[dim][];
        for (int i = 0; i < dim; i++)
        {
            rows[i] = new long[dim];
            for (int j = 0; j < dim; j++) { long v = k[i, j] % p; if (v < 0) v += p; rows[i][j] = v; }
        }
        return Lin.RankMod(rows, p);
    }

    // ---- chirality ----

    public static (bool evenPairsOpposite, bool oddPairsEqual) Chirality(Cl cl)
    {
        // h = C_- ; volume element Om, Om^T h = ? : pairing psi^T h X chi between chirality eigenspaces.
        // P_+^T h X P_+ = 0  <=>  for all vectors: restricted pairing vanishes. With Om^2 = 1, Om^T h = eps h Om and
        // X Om = delta Om X: (1 + Om)^T h X (1 + Om) = (1 + eps delta) h X (1 + Om)... evaluated directly below.
        int N = cl.Ns;
        var cm = cl.FindC(-1)!.Value.c;
        var om = cl.Volume();
        if (om.SquareSign() != 1) return (false, false);
        long[,] Dense(SP p) => p.Dense();
        long[,] Mul(long[,] x, long[,] y)
        {
            var r = new long[N, N];
            for (int i = 0; i < N; i++) for (int k = 0; k < N; k++) { long v = x[i, k]; if (v == 0) continue; for (int j = 0; j < N; j++) r[i, j] += v * y[k, j]; }
            return r;
        }
        var id = Dense(SP.Identity(N)); var omd = Dense(om);
        var pp = new long[N, N]; var pm = new long[N, N];
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) { pp[i, j] = id[i, j] + omd[i, j]; pm[i, j] = id[i, j] - omd[i, j]; }
        long[,] Tr(long[,] x) { var r = new long[N, N]; for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) r[j, i] = x[i, j]; return r; }
        bool Z(long[,] x) { foreach (var v in x) if (v != 0) return false; return true; }
        var h = Dense(cm);
        var even = Dense(cl.G[0] * cl.G[1]);
        var odd = Dense(cl.G[0] * cl.G[1] * cl.G[2]);
        long[,] Pair(long[,] left, long[,] x, long[,] right) => Mul(Mul(Mul(Tr(left), h), x), right);
        bool evenOpp = Z(Pair(pp, even, pp)) && Z(Pair(pm, even, pm)) && Z(Pair(pp, id, pp)) && !Z(Pair(pp, even, pm)) && !Z(Pair(pp, id, pm));
        bool oddEq = Z(Pair(pp, odd, pm)) && Z(Pair(pm, odd, pp)) && !Z(Pair(pp, odd, pp));
        return (evenOpp, oddEq);
    }

    // ---- four-dimensional Lorentzian analogue ----

    public sealed class LorentzSample
    {
        public string A = "", B = "", Mu = "", DetIdentity = "";
        public bool Hermitian, Identity, Degenerate;
        public List<string> Shells = new();
        public string Signs = "";
        public bool OppositeSigns, SingleSign;
    }

    /// <summary>Cl(3,1), g = diag(-,+,+,+), real gammas, h = i G_0. L = -psibar_J [G^{JAB} d_A + a G^{JB} + b g^{JB}] psi_B,
    /// rest frame d_0 -> -iE. Q(E) = -h K(E) (Hermitian); modes = kernel of Q(E); norm = v^dagger (dQ/dE) v.</summary>
    public static LorentzSample Lorentz(Q a, Q b)
    {
        var s1 = new Q[,] { { 0, 1 }, { 1, 0 } };
        var s3 = new Q[,] { { 1, 0 }, { 0, -1 } };
        var e2 = new Q[,] { { 0, 1 }, { -1, 0 } };
        var i2 = QM.Identity(2);
        var gl = new[] { QM.Kron(e2, s1), QM.Kron(s1, i2), QM.Kron(s3, i2), QM.Kron(e2, e2) };
        int[] g = [-1, 1, 1, 1];
        for (int x = 0; x < 4; x++)
            for (int y = 0; y < 4; y++)
            {
                var ac = QM.Add(QM.Mul(gl[x], gl[y]), QM.Mul(gl[y], gl[x]));
                var want = x == y ? QM.Scale(QM.Identity(4), 2 * g[x]) : new Q[4, 4];
                if (!QM.Eq(ac, want)) throw new InvalidOperationException("Clifford relations fail");
            }
        var gu = gl.Select((m, x) => QM.Scale(m, g[x])).ToArray();
        GQ[,] C(Q[,] m, GQ f) { var r = new GQ[4, 4]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) r[i, j] = f * (GQ)m[i, j]; return r; }
        GQ[,] MulG(GQ[,] x, GQ[,] y)
        {
            int d = x.GetLength(0);
            var r = new GQ[d, d];
            for (int i = 0; i < d; i++) for (int k = 0; k < d; k++) { if (x[i, k].IsZero) continue; for (int j = 0; j < d; j++) r[i, j] = r[i, j] + x[i, k] * y[k, j]; }
            return r;
        }
        var h = C(gl[0], GQ.I);
        // h Hermitian and h G_x = -G_x^dagger h
        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) if (h[i, j] != h[j, i].Conj) throw new InvalidOperationException("h not Hermitian");
        for (int x = 0; x < 4; x++)
        {
            var l = MulG(h, C(gl[x], GQ.One));
            var gt = new Q[4, 4];
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) gt[j, i] = gl[x][i, j];
            var r = MulG(C(gt, GQ.One), h);
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) if (l[i, j] != -r[i, j]) throw new InvalidOperationException("G not in u(h)");
        }
        var q0 = new GQ[16, 16]; var q1 = new GQ[16, 16];
        for (int jj = 0; jj < 4; jj++)
            for (int bb = 0; bb < 4; bb++)
            {
                // E-part: G^{J0B} (-i E)
                if (jj != bb && jj != 0 && bb != 0)
                {
                    var g3 = QM.Mul(QM.Mul(gu[jj], gu[0]), gu[bb]);
                    var blk = MulG(h, C(g3, -GQ.I));
                    for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) q1[jj * 4 + i, bb * 4 + j] = -blk[i, j];
                }
                Q[,] zero = jj != bb ? QM.Scale(QM.Mul(gu[jj], gu[bb]), a) : QM.Scale(QM.Identity(4), b * g[jj]);
                var blk0 = MulG(h, C(zero, GQ.One));
                for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) q0[jj * 4 + i, bb * 4 + j] = -blk0[i, j];
            }
        GQ[,] At(Q e) { var r = new GQ[16, 16]; for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++) r[i, j] = q0[i, j] + (GQ)e * q1[i, j]; return r; }
        var res = new LorentzSample { A = a.ToString(), B = b.ToString() };
        bool herm = true;
        for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++) if (q0[i, j] != q0[j, i].Conj || q1[i, j] != q1[j, i].Conj) herm = false;
        res.Hermitian = herm;
        Q m32 = b - a;
        Q? mu = b.IsZero ? null : (b - a) * (a * 3 + b) / (b * 2);
        res.Mu = mu?.ToString() ?? "none";
        res.Degenerate = m32.IsZero || (mu.HasValue && (mu.Value.IsZero || mu.Value == m32 || mu.Value == -m32));
        // determinant identity: det Q(E) = C (E^2 - (b-a)^2)^4 (E^2 - mu^2)^2   [or C (E^2 - a^2)^4 when b = 0]
        Q Cand(Q e)
        {
            Q f = e * e - m32 * m32;
            Q r = f * f * f * f;
            if (mu.HasValue) { Q f2 = e * e - mu.Value * mu.Value; r = r * f2 * f2; }
            return r;
        }
        Q eRef = Q.Of(1, 7);
        var dRef = Lin.DetG(At(eRef));
        bool ident = !Cand(eRef).IsZero && dRef.Im.IsZero;
        for (int t = -9; t <= 9 && ident; t++)
        {
            Q e = Q.Of(2 * t + 1, 3);
            var d = Lin.DetG(At(e));
            if (!d.Im.IsZero || d.Re * Cand(eRef) != dRef.Re * Cand(e)) ident = false;
        }
        res.Identity = ident;
        res.DetIdentity = mu.HasValue ? $"det Q(E) = ({dRef.Re / Cand(eRef)}) (E^2 - ({m32})^2)^4 (E^2 - ({mu})^2)^2" : $"det Q(E) = ({dRef.Re / Cand(eRef)}) (E^2 - ({m32})^2)^4";
        if (res.Degenerate) return res;
        var signs = new HashSet<string>();
        var roots = new List<(Q e, string kind, int expect)> { (m32, "3/2-type", 4), (-m32, "3/2-type", 4) };
        if (mu.HasValue) { roots.Add((mu.Value, "1/2-type", 2)); roots.Add((-mu.Value, "1/2-type", 2)); }
        string s32 = "", s12 = "";
        foreach (var (e, kind, expect) in roots)
        {
            var ker = Lin.KernelG(At(e));
            int kd = ker.Count;
            var gram = new GQ[kd, kd];
            for (int x = 0; x < kd; x++)
                for (int y = 0; y < kd; y++)
                {
                    GQ acc = GQ.Zero;
                    for (int i = 0; i < 16; i++)
                    {
                        if (ker[x][i].IsZero) continue;
                        for (int j = 0; j < 16; j++) if (!q1[i, j].IsZero && !ker[y][j].IsZero) acc = acc + ker[x][i].Conj * q1[i, j] * ker[y][j];
                    }
                    gram[x, y] = acc;
                }
            var (pos, neg, zero) = Lin.InertiaHermitian(gram);
            string sg = (pos == kd && kd > 0) ? "+" : (neg == kd && kd > 0) ? "-" : "mixed";
            if (kd != expect) sg = "unexpected-dimension";
            res.Shells.Add($"E = {e} ({kind}): kernel {kd}, inertia (+{pos}, -{neg}, 0:{zero})");
            if (kind == "3/2-type") s32 = s32 == "" || s32 == sg ? sg : "mixed"; else s12 = s12 == "" || s12 == sg ? sg : "mixed";
        }
        res.Signs = mu.HasValue ? $"3/2-type {s32}, 1/2-type {s12}" : $"3/2-type {s32}";
        res.OppositeSigns = mu.HasValue && ((s32 == "+" && s12 == "-") || (s32 == "-" && s12 == "+"));
        res.SingleSign = !mu.HasValue && (s32 == "+" || s32 == "-");
        return res;
    }

    public static void Run(Ctx ctx)
    {
        var cl14 = new Cl(7);
        PartC.RunClosedFormulas(ctx, new Cl(2));
        PartC.RunClosedFormulas(ctx, new Cl(3));
        PartC.RunClosedFormulas(ctx, cl14);

        foreach (int m in new[] { 3, 7 })
        {
            var cl = m == 7 ? cl14 : new Cl(m);
            var (ev, od) = Chirality(cl);
            ctx.Check($"e-vector-like-pairing-n={cl.Nv}", ev && od,
                $"h = C_-: the two zeroth-order terms (G_JB and g_JB, even Clifford elements) pair OPPOSITE chiralities of the {cl.Nv}-dimensional spinor, the kinetic term (G_JAB, odd) pairs equal chiralities: even {ev}, odd {od}. The mass-type operator is of Dirac (vector-like) type.");
        }

        // shells: T0 background with x0 = 9 (so that mu is an integer) and the trivial background with b = n - 2
        var reports = new List<ShellReport>();
        var jobs = new List<(int m, long a, long b, string tag)>
        {
            (2, -24, 108, "T0 x0=9"), (3, -48, 360, "T0 x0=9"), (7, -144, 2808, "T0 x0=9"),
            (2, 0, 2, "trivial"), (3, 0, 4, "trivial"), (7, 0, 12, "trivial"),
            (3, 0, 0, "kappa=0"), (7, 0, 0, "kappa=0"), (3, 5, 0, "tuned control"),
        };
        var results = new ShellReport[jobs.Count];
        Parallel.For(0, jobs.Count, ctx.Po, i =>
        {
            var (m, a, b, _) = jobs[i];
            results[i] = Shells(m == 7 ? cl14 : new Cl(m), a, b, b != 0);
        });
        var tab = new List<object>();
        for (int i = 0; i < jobs.Count; i++)
        {
            var r = results[i];
            tab.Add(new
            {
                background = jobs[i].tag, n = r.N, a = r.A, b = r.B, dimension = r.Dim, shell1 = r.Shell1, shell2 = r.Shell2, blocks = r.BlockSizes, blocksAtZeroMomentum = r.BlockSizesAtZeroMomentum,
                kernelAtZeroMomentum = r.KernelAtZero, kernelAtNullMomentum = r.KernelAtNull, kernelAtGenericPlus5 = r.KernelGenericPlus, kernelAtGenericMinus7 = r.KernelGenericMinus,
                kernelAtShell1 = r.KernelShell1, kernelAtShell2 = r.KernelShell2, determinantIdentity = r.DeterminantIdentity, determinantFactorisation = r.DeterminantFactorisation, totalDegree = r.TotalDegree
            });
        }
        ctx.Tables["partEShells"] = tab;
        ShellReport R(int idx) => results[idx];
        for (int i = 0; i < 6; i++)
        {
            var r = R(i);
            int n = r.N, N = r.Dim / r.N;
            bool ok = r.KernelAtZero == 0 && r.KernelAtNull == 0 && r.KernelGenericPlus == 0 && r.KernelGenericMinus == 0
                      && r.KernelShell1 == (n - 2) * N / 2 && r.KernelShell2 == N / 2 && r.DeterminantIdentity && r.TotalDegree == (n - 1) * N / 2 && r.NonSquareBlocks == 0;
            string id = jobs[i].tag.StartsWith("T0") ? $"e-shells-displaced-background-n={n}" : $"e-shells-trivial-background-n={n}";
            ctx.Check(id, ok,
                $"{jobs[i].tag}: a = {r.A}, b = {r.B}; exact ranks over Q by blocks [{r.BlockSizes}]: kernel 0 at u = 0, 0 at null u, 0 at u.u = 5 and -7; kernel {r.KernelShell1} at u.u = (b-a)^2 = {r.Shell1} [(n-2)N/2 = {(n - 2) * N / 2}], kernel {r.KernelShell2} at u.u = mu^2 = {r.Shell2} [N/2 = {N / 2}]; determinant identity along u(s) for every block [{r.DeterminantFactorisation}]: {r.DeterminantIdentity}; total degree {r.TotalDegree} = (n-1)N/2 = {(n - 1) * N / 2}. So the operator is invertible unless u.u is one of the two shells: no massless mode of any spin when kappa_1 != 0.");
        }
        {
            var r6 = R(6); var r14 = R(7);
            bool ok = r14.KernelAtNull == 832 && r14.KernelGenericPlus == 128 && r14.KernelGenericMinus == 128 && r14.KernelAtZero == r14.Dim
                      && r6.KernelGenericPlus == 8 && r6.KernelGenericMinus == 8;
            ctx.Check("e-kappa-zero-gauge-kernel", ok,
                $"kappa = 0, T = 0 (a = b = 0): n = 14 kernel {r14.KernelGenericPlus} = N at generic u (the gauge directions u_J eta), {r14.KernelAtNull} at null u, {r14.KernelAtZero} at u = 0; n = 6: {r6.KernelGenericPlus} at generic u, {r6.KernelAtNull} at null u. Massless gauge-type zeta only; nu absent (part C).");
            var rc = R(8);
            ctx.Check("e-tuned-control-n=6", rc.KernelAtZero == 0 && rc.KernelAtNull == 0 && rc.KernelShell1 == 16 && rc.KernelGenericPlus == 0,
                $"control with b = 0, a = 5 (tuned G_JB term only), n = 6: kernel {rc.KernelShell1} at u.u = a^2, 0 at u = 0, null and generic u: a single shell");
        }
        // modular cross-check on the untransformed matrix (T0, n = 14)
        {
            var cases = new (string label, long[] u2, int expect)[]
            {
                ("u = 0", new long[14], 1792), ("null u", UWithSquare(cl14, 0), 1792),
                ("shell (b-a)^2", UWithSquare(cl14, 2952L * 2952L), 1024), ("shell mu^2", UWithSquare(cl14, 82L * 82L), 1728),
            };
            var ranks = new int[cases.Length];
            Parallel.For(0, cases.Length, ctx.Po, i => ranks[i] = RankModOfK(cl14, cases[i].u2, 2 * -144, 2 * 2808, Lin.P1));
            bool ok = true;
            for (int i = 0; i < cases.Length; i++) ok &= ranks[i] == cases[i].expect;
            ctx.Check("e-modular-cross-check-n=14", ok,
                $"rank modulo {Lin.P1} of the untransformed 1792 x 1792 matrix (no change of basis, no block decomposition), T0 x0 = 9: " + string.Join("; ", cases.Select((c, i) => $"{c.label}: {ranks[i]}")) + " [mod p: lower bound for the rank over Q, exact where it equals 1792; consistent with the exact block ranks]");
        }

        // Lorentzian analogue
        {
            var samples = new List<LorentzSample>();
            var named = new (Q a, Q b)[] { (0, 2), (-24, 108), (-144, 2808), (-1, 2), (2, 1), (5, -3), (0, -5) };
            foreach (var (a, b) in named) samples.Add(Lorentz(a, b));
            for (int a = -3; a <= 3; a++)
                for (int b = -3; b <= 3; b++)
                {
                    if (b == 0) continue;
                    if (named.Any(x => x.a == (Q)a && x.b == (Q)b)) continue;
                    samples.Add(Lorentz(a, b));
                }
            foreach (var (a, b) in new (Q, Q)[] { (Q.Of(1, 2), Q.Of(-7, 3)), (Q.Of(-5, 4), Q.Of(2, 9)) }) samples.Add(Lorentz(a, b));
            var controls = new List<LorentzSample> { Lorentz(3, 0), Lorentz(-24, 0), Lorentz(7, 0) };
            var nondeg = samples.Where(s => !s.Degenerate).ToList();
            int opp = nondeg.Count(s => s.OppositeSigns);
            bool allId = samples.All(s => s.Identity && s.Hermitian) && controls.All(s => s.Identity && s.Hermitian);
            ctx.Tables["partELorentzianAnalogue"] = samples.Concat(controls).Select(s => new { a = s.A, b = s.B, mu = s.Mu, s.Hermitian, determinantIdentity = s.Identity, determinant = s.DetIdentity, s.Degenerate, shells = s.Shells, signs = s.Signs }).ToList();
            ctx.Check("e-lorentzian-analogue-determinant", allId,
                $"Cl(3,1) rest frame, {samples.Count} samples with b != 0 and {controls.Count} controls with b = 0: Q(E) Hermitian and det Q(E) = C (E^2 - (b-a)^2)^4 (E^2 - mu^2)^2 with mu = (b-a)(3a+b)/(2b) [b = 0: C (E^2 - a^2)^4], verified at 19 rational points (degree at most 16): {allId}");
            ctx.Check("e-lorentzian-analogue-opposite-norms", opp == nondeg.Count && nondeg.Count >= 20 && controls.All(c => c.SingleSign),
                $"non-degenerate samples with b != 0 (kappa_1 term present): {nondeg.Count} of {samples.Count} (degenerate = shells coincide or sit at E = 0); in {opp} of {nondeg.Count} the spin-1/2-type shell (kernel 2) has a definite norm of sign OPPOSITE to the definite norm of the spin-3/2-type shell (kernel 4), at both signs of E. Includes the extension's values (a,b) = (0,2) [trivial], (-24,108) [T0, n = 4, x0 = 9]. Controls with b = 0: one shell, one sign: {controls.All(c => c.SingleSign)} [{string.Join("; ", controls.Select(c => $"({c.A},{c.B}): {c.Signs}"))}]");
        }
    }
}
