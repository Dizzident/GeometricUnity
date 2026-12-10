using Phase633;

namespace Phase657;

/// <summary>Exact Gaussian rational.</summary>
public readonly record struct Cq(Fr Re, Fr Im)
{
    public static readonly Cq Zero = new(Fr.Zero, Fr.Zero);
    public static readonly Cq One = new(Fr.One, Fr.Zero);
    public bool IsZero => Re.IsZero && Im.IsZero;
    public static Cq Of(int re, int im = 0) => new(re, im);
    public static Cq operator +(Cq a, Cq b) => new(a.Re + b.Re, a.Im + b.Im);
    public static Cq operator -(Cq a, Cq b) => new(a.Re - b.Re, a.Im - b.Im);
    public static Cq operator -(Cq a) => new(-a.Re, -a.Im);
    public static Cq operator *(Cq a, Cq b) => new(a.Re * b.Re - a.Im * b.Im, a.Re * b.Im + a.Im * b.Re);
    public static Cq operator /(Cq a, Cq b)
    {
        var n = b.Re * b.Re + b.Im * b.Im;
        return new((a.Re * b.Re + a.Im * b.Im) / n, (a.Im * b.Re - a.Re * b.Im) / n);
    }

    /// <summary>Multiply by i^k.</summary>
    public Cq TimesIPow(int k) => (k & 3) switch
    {
        0 => this,
        1 => new Cq(-Im, Re),
        2 => new Cq(-Re, -Im),
        _ => new Cq(Im, -Re),
    };

    public override string ToString() => Im.IsZero ? Re.ToString() : $"({Re})+({Im})i";
}

public static class Cm
{
    public static Cq[,] Zero(int r, int c)
    {
        var m = new Cq[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = Cq.Zero;
        return m;
    }

    public static Cq[,] Mul(Cq[,] a, Cq[,] b)
    {
        int r = a.GetLength(0), k = a.GetLength(1), c = b.GetLength(1);
        var m = Zero(r, c);
        for (int i = 0; i < r; i++)
            for (int x = 0; x < k; x++)
            {
                var v = a[i, x];
                if (v.IsZero) continue;
                for (int j = 0; j < c; j++) if (!b[x, j].IsZero) m[i, j] += v * b[x, j];
            }
        return m;
    }

    /// <summary>Reduced row echelon form in place; returns pivot columns.</summary>
    public static List<int> Rref(Cq[,] m)
    {
        int rows = m.GetLength(0), cols = m.GetLength(1);
        var pivots = new List<int>();
        int rank = 0;
        for (int col = 0; col < cols && rank < rows; col++)
        {
            int p = -1;
            for (int r = rank; r < rows; r++) if (!m[r, col].IsZero) { p = r; break; }
            if (p < 0) continue;
            if (p != rank) for (int c = 0; c < cols; c++) (m[rank, c], m[p, c]) = (m[p, c], m[rank, c]);
            var inv = Cq.One / m[rank, col];
            for (int c = col; c < cols; c++) if (!m[rank, c].IsZero) m[rank, c] *= inv;
            for (int r = 0; r < rows; r++)
            {
                if (r == rank) continue;
                var f = m[r, col];
                if (f.IsZero) continue;
                for (int c = col; c < cols; c++) if (!m[rank, c].IsZero) m[r, c] -= f * m[rank, c];
            }
            pivots.Add(col);
            rank++;
        }
        return pivots;
    }

    public static int Rank(Cq[,] m) => Rref((Cq[,])m.Clone()).Count;

    public static List<Cq[]> NullSpace(Cq[,] m)
    {
        var a = (Cq[,])m.Clone();
        int cols = a.GetLength(1);
        var pivots = Rref(a);
        var result = new List<Cq[]>();
        for (int f = 0; f < cols; f++)
        {
            if (pivots.Contains(f)) continue;
            var v = Enumerable.Repeat(Cq.Zero, cols).ToArray();
            v[f] = Cq.One;
            for (int r = 0; r < pivots.Count; r++) v[pivots[r]] = -a[r, f];
            result.Add(v);
        }
        return result;
    }
}

/// <summary>Monomial matrix: M e_j = i^{Ph[j]} e_{P[j]}.</summary>
public sealed class Mono
{
    public int[] P { get; }
    public int[] Ph { get; }
    public int N => P.Length;
    public Mono(int[] p, int[] ph) { P = p; Ph = ph; }

    public static Mono Id(int n) => new(Enumerable.Range(0, n).ToArray(), new int[n]);

    public static Mono operator *(Mono a, Mono b)
    {
        int n = a.N;
        var p = new int[n];
        var ph = new int[n];
        for (int j = 0; j < n; j++)
        {
            int mid = b.P[j];
            p[j] = a.P[mid];
            ph[j] = (b.Ph[j] + a.Ph[mid]) & 3;
        }
        return new Mono(p, ph);
    }

    public Mono TimesIPow(int k) => new(P, Ph.Select(x => (x + k) & 3).ToArray());

    public bool Same(Mono o)
    {
        for (int j = 0; j < N; j++) if (P[j] != o.P[j] || Ph[j] != o.Ph[j]) return false;
        return true;
    }

    /// <summary>True when this equals i^k times the identity.</summary>
    public bool IsScalar(int k)
    {
        for (int j = 0; j < N; j++) if (P[j] != j || Ph[j] != (k & 3)) return false;
        return true;
    }

    public bool IsDiagonal => Enumerable.Range(0, N).All(j => P[j] == j);

    public Cq[,] Dense()
    {
        var m = Cm.Zero(N, N);
        for (int j = 0; j < N; j++) m[P[j], j] = Cq.One.TimesIPow(Ph[j]);
        return m;
    }

    /// <summary>Euclidean generators e_1..e_2d on (C^2)^{tensor d}, squares +1, mutually anticommuting.</summary>
    public static Mono[] EuclideanGenerators(int d)
    {
        int n = 1 << d;
        var gens = new Mono[2 * d];
        for (int k = 0; k < d; k++)
        {
            int bit = 1 << k;
            var p = new int[n];
            var phX = new int[n];
            var phY = new int[n];
            for (int j = 0; j < n; j++)
            {
                p[j] = j ^ bit;
                int str = 2 * (System.Numerics.BitOperations.PopCount((uint)(j & (bit - 1))) & 1);
                phX[j] = str;
                phY[j] = (str + ((j & bit) == 0 ? 1 : 3)) & 3;
            }
            gens[2 * k] = new Mono(p, phX);
            gens[2 * k + 1] = new Mono((int[])p.Clone(), phY);
        }
        return gens;
    }
}

/// <summary>
/// Flat model on R^{p,q}: D = sum_k ( gamma_k d_k + mu c_k y_k Gamma_k ), gamma_k^2 = s_k, Gamma_k^2 = t_k,
/// all 2d generators mutually anticommuting. Sigma_k = gamma_k Gamma_k is diagonal.
/// </summary>
public sealed class FlatModel
{
    public int D { get; }
    public int[] S { get; }
    public int[] T { get; }
    public int[] C { get; }
    public int Mu { get; }
    public Mono[] Gam { get; }
    public Mono[] Big { get; }
    public Mono[] Sig { get; }
    public int N => 1 << D;

    public FlatModel(int[] s, int[] t, int[] c, int mu)
    {
        D = s.Length; S = s; T = t; C = c; Mu = mu;
        var e = Mono.EuclideanGenerators(D);
        Gam = new Mono[D]; Big = new Mono[D]; Sig = new Mono[D];
        for (int k = 0; k < D; k++)
        {
            Gam[k] = e[2 * k].TimesIPow(s[k] > 0 ? 0 : 1);
            Big[k] = e[2 * k + 1].TimesIPow(t[k] > 0 ? 0 : 1);
            Sig[k] = Gam[k] * Big[k];
        }
    }

    public int Tau(int k) => -S[k] * T[k];
    public static int Chirality(int b) => (System.Numerics.BitOperations.PopCount((uint)b) & 1) == 0 ? +1 : -1;

    public bool CliffordRelationsHold(out string detail)
    {
        var all = Gam.Concat(Big).ToArray();
        bool ok = true;
        for (int a = 0; a < all.Length; a++)
            for (int b = a + 1; b < all.Length; b++)
                ok &= (all[a] * all[b]).Same((all[b] * all[a]).TimesIPow(2));
        for (int k = 0; k < D; k++)
        {
            ok &= (Gam[k] * Gam[k]).IsScalar(S[k] > 0 ? 0 : 2);
            ok &= (Big[k] * Big[k]).IsScalar(T[k] > 0 ? 0 : 2);
            ok &= Sig[k].IsDiagonal;
            ok &= (Sig[k] * Sig[k]).IsScalar(Tau(k) > 0 ? 0 : 2);
            // Gamma_k = s_k gamma_k Sigma_k
            ok &= Big[k].Same((Gam[k] * Sig[k]).TimesIPow(S[k] > 0 ? 0 : 2));
            for (int l = 0; l < D; l++) ok &= (Sig[k] * Sig[l]).Same(Sig[l] * Sig[k]);
        }
        // Chirality operator prod Z: diagonal (-1)^popcount, anticommutes with every generator.
        foreach (var g in all)
            for (int j = 0; j < N; j++) ok &= Chirality(g.P[j]) == -Chirality(j);
        detail = $"{all.Length} generators on a {N}-dimensional module";
        return ok;
    }
}

/// <summary>Spinor-valued polynomials, exact.</summary>
public sealed class PolySpinor
{
    public Dictionary<(ulong mono, int idx), Cq> Terms { get; } = new();
    private const int Bits = 5;

    public static int Exp(ulong m, int k) => (int)((m >> (Bits * k)) & 31UL);
    public static ulong Shift(ulong m, int k, int delta) => (ulong)((long)m + ((long)delta << (Bits * k)));

    public void Add(ulong mono, int idx, Cq v)
    {
        if (v.IsZero) return;
        var key = (mono, idx);
        if (Terms.TryGetValue(key, out var old))
        {
            var s = old + v;
            if (s.IsZero) Terms.Remove(key); else Terms[key] = s;
        }
        else Terms[key] = v;
    }

    public bool IsZero => Terms.Count == 0;

    public static PolySpinor Sub(PolySpinor a, PolySpinor b)
    {
        var r = new PolySpinor();
        foreach (var kv in a.Terms) r.Add(kv.Key.mono, kv.Key.idx, kv.Value);
        foreach (var kv in b.Terms) r.Add(kv.Key.mono, kv.Key.idx, -kv.Value);
        return r;
    }

    /// <summary>D psi with D = sum_k gamma_k (d_k - shift_k y_k) + mu c_k y_k Gamma_k (shift = 0: the bare operator).</summary>
    public static PolySpinor ApplyD(FlatModel m, PolySpinor psi, int[]? gaussianShift = null)
    {
        var r = new PolySpinor();
        foreach (var kv in psi.Terms)
        {
            var (mono, idx) = kv.Key;
            for (int k = 0; k < m.D; k++)
            {
                int e = Exp(mono, k);
                var g = m.Gam[k];
                if (e > 0) r.Add(Shift(mono, k, -1), g.P[idx], (kv.Value * Cq.Of(e)).TimesIPow(g.Ph[idx]));
                if (gaussianShift is not null && gaussianShift[k] != 0)
                    r.Add(Shift(mono, k, +1), g.P[idx], (kv.Value * Cq.Of(-gaussianShift[k])).TimesIPow(g.Ph[idx]));
                var G = m.Big[k];
                r.Add(Shift(mono, k, +1), G.P[idx], (kv.Value * Cq.Of(m.Mu * m.C[k])).TimesIPow(G.Ph[idx]));
            }
        }
        return r;
    }

    /// <summary>The claimed square: sum_k ( s_k d_k^2 + t_k mu^2 c_k^2 y_k^2 + mu c_k Sigma_k ) psi.</summary>
    public static PolySpinor ApplyClaimedSquare(FlatModel m, PolySpinor psi)
    {
        var r = new PolySpinor();
        foreach (var kv in psi.Terms)
        {
            var (mono, idx) = kv.Key;
            for (int k = 0; k < m.D; k++)
            {
                int e = Exp(mono, k);
                if (e > 1) r.Add(Shift(mono, k, -2), idx, kv.Value * Cq.Of(m.S[k] * e * (e - 1)));
                r.Add(Shift(mono, k, +2), idx, kv.Value * Cq.Of(m.T[k] * m.Mu * m.Mu * m.C[k] * m.C[k]));
                r.Add(mono, idx, (kv.Value * Cq.Of(m.Mu * m.C[k])).TimesIPow(m.Sig[k].Ph[idx]));
            }
        }
        return r;
    }
}

public sealed record LevelResult(int Dim, int Kernel, int KernelEven, int KernelOdd, bool SquareOk, bool ExplicitKernelOk, long SquareScalar);

/// <summary>
/// Level decomposition for a model in which every direction has tau = +1 (a Gaussian exists in each direction).
/// Direction k, on Sigma_k = eps: gamma_k (d_k + mu kappa_k eps y_k), kappa_k = s_k c_k. With w = mu |c_k| > 0,
/// L = d + w y annihilates g = exp(-w y^2/2); R = d - w y; phi_N = R^N g; L phi_N = -2 w N phi_{N-1}.
/// "good" spinor bit: mu kappa eps > 0 (operator L); "bad": operator R. Level n_k = N_k + [bad].
/// The level spaces are finite-dimensional, D-invariant, and span all of L^2 (Hermite functions).
/// </summary>
public static class Levels
{
    public static int[] GoodBits(FlatModel m)
    {
        var good = new int[m.D];
        for (int k = 0; k < m.D; k++)
        {
            if (m.Tau(k) != 1) throw new InvalidOperationException("direction without a Gaussian");
            int kappa = m.S[k] * m.C[k] * m.Mu;
            // eps(bit value v) from the diagonal of Sigma_k (phase 0 -> +1, phase 2 -> -1).
            int eps0 = m.Sig[k].Ph[0] == 0 ? 1 : -1;
            int eps1 = m.Sig[k].Ph[1 << k] == 0 ? 1 : -1;
            if (eps0 == eps1 || (m.Sig[k].Ph[0] & 1) != 0) throw new InvalidOperationException("unexpected Sigma");
            good[k] = kappa * eps0 > 0 ? 0 : 1;
        }
        return good;
    }

    public static int GroundIndex(FlatModel m)
    {
        var good = GoodBits(m);
        int b = 0;
        for (int k = 0; k < m.D; k++) b |= good[k] << k;
        return b;
    }

    public static LevelResult Analyse(FlatModel m, int[] n, bool explicitCheck)
    {
        var good = GoodBits(m);
        var active = Enumerable.Range(0, m.D).Where(k => n[k] > 0).ToArray();
        int ground = GroundIndex(m);
        int dim = 1 << active.Length;
        var states = new int[dim];
        var pos = new Dictionary<int, int>();
        for (int mask = 0; mask < dim; mask++)
        {
            int b = ground;
            for (int a = 0; a < active.Length; a++) if ((mask >> a & 1) == 1) b ^= 1 << active[a];
            states[mask] = b; pos[b] = mask;
        }
        var d = Cm.Zero(dim, dim);
        for (int col = 0; col < dim; col++)
        {
            int b = states[col];
            foreach (int k in active)
            {
                var g = m.Gam[k];
                int b2 = g.P[b];
                bool isGood = ((b >> k) & 1) == good[k];
                int w = m.Mu * System.Math.Abs(m.C[k]);
                var coef = isGood ? Cq.Of(-2 * w * n[k]) : Cq.One;
                d[pos[b2], col] += coef.TimesIPow(g.Ph[b]);
            }
        }
        long scalar = 0;
        foreach (int k in active) scalar += -2L * m.Mu * System.Math.Abs(m.C[k]) * m.S[k] * n[k];
        var sq = Cm.Mul(d, d);
        bool sqOk = true;
        for (int i = 0; i < dim; i++)
            for (int j = 0; j < dim; j++)
                sqOk &= sq[i, j] == (i == j ? new Cq((int)scalar, Fr.Zero) : Cq.Zero);
        int evenCount = states.Count(b => FlatModel.Chirality(b) > 0);
        int oddCount = dim - evenCount;
        Cq[,] Cols(int chir)
        {
            var cols = Enumerable.Range(0, dim).Where(c => FlatModel.Chirality(states[c]) == chir).ToArray();
            var sub = Cm.Zero(dim, System.Math.Max(1, cols.Length));
            for (int c = 0; c < cols.Length; c++) for (int r = 0; r < dim; r++) sub[r, c] = d[r, cols[c]];
            return sub;
        }
        int rank = Cm.Rank(d);
        int kerEven = evenCount - (evenCount == 0 ? 0 : Cm.Rank(Cols(+1)));
        int kerOdd = oddCount - (oddCount == 0 ? 0 : Cm.Rank(Cols(-1)));
        bool explicitOk = true;
        if (explicitCheck)
        {
            // Turn every kernel vector into an explicit polynomial-times-Gaussian spinor and apply the
            // differential operator (conjugated by the Gaussian) directly.
            var shift = Enumerable.Range(0, m.D).Select(k => m.Mu * System.Math.Abs(m.C[k])).ToArray();
            foreach (var v in Cm.NullSpace(d))
            {
                var psi = new PolySpinor();
                for (int col = 0; col < dim; col++)
                {
                    if (v[col].IsZero) continue;
                    int b = states[col];
                    // product over directions of the polynomial of phi_N
                    var poly = new Dictionary<ulong, Fr> { [0UL] = Fr.One };
                    for (int k = 0; k < m.D; k++)
                    {
                        bool isGood = ((b >> k) & 1) == good[k];
                        int bigN = isGood ? n[k] : n[k] - 1;
                        var p1 = HermiteLike(bigN, shift[k]);
                        var next = new Dictionary<ulong, Fr>();
                        foreach (var kv in poly)
                            for (int e = 0; e < p1.Length; e++)
                            {
                                if (p1[e].IsZero) continue;
                                ulong key = PolySpinor.Shift(kv.Key, k, e);
                                next[key] = (next.TryGetValue(key, out var o) ? o : Fr.Zero) + kv.Value * p1[e];
                            }
                        poly = next;
                    }
                    foreach (var kv in poly) psi.Add(kv.Key, b, v[col] * new Cq(kv.Value, Fr.Zero));
                }
                explicitOk &= !psi.IsZero && PolySpinor.ApplyD(m, psi, shift).IsZero;
            }
        }
        return new LevelResult(dim, dim - rank, kerEven, kerOdd, sqOk, explicitOk, scalar);
    }

    /// <summary>Polynomial p_N with (d - w y)^N exp(-w y^2/2) = p_N(y) exp(-w y^2/2): p_{N+1} = p_N' - 2 w y p_N.</summary>
    public static Fr[] HermiteLike(int bigN, int w)
    {
        var p = new[] { Fr.One };
        for (int i = 0; i < bigN; i++)
        {
            var q = Enumerable.Repeat(Fr.Zero, p.Length + 1).ToArray();
            for (int e = 0; e < p.Length; e++)
            {
                if (e > 0) q[e - 1] += p[e] * (Fr)e;
                q[e + 1] -= p[e] * (Fr)(2 * w);
            }
            p = q;
        }
        return p;
    }

    /// <summary>All levels with weighted space sum equal to weighted time sum and plain space sum equal to m.</summary>
    public static IEnumerable<int[]> NullLevels(FlatModel m, int spaceSum)
    {
        var space = Enumerable.Range(0, m.D).Where(k => m.S[k] > 0).ToArray();
        var time = Enumerable.Range(0, m.D).Where(k => m.S[k] < 0).ToArray();
        foreach (var ns in Compositions(space.Length, spaceSum))
        {
            int target = 0;
            for (int a = 0; a < space.Length; a++) target += System.Math.Abs(m.C[space[a]]) * ns[a];
            foreach (var nt in WeightedSolutions(time.Select(k => System.Math.Abs(m.C[k])).ToArray(), target))
            {
                var n = new int[m.D];
                for (int a = 0; a < space.Length; a++) n[space[a]] = ns[a];
                for (int a = 0; a < time.Length; a++) n[time[a]] = nt[a];
                yield return n;
            }
        }
    }

    public static IEnumerable<int[]> Compositions(int parts, int total)
    {
        if (parts == 0) { if (total == 0) yield return Array.Empty<int>(); yield break; }
        for (int first = 0; first <= total; first++)
            foreach (var rest in Compositions(parts - 1, total - first))
                yield return new[] { first }.Concat(rest).ToArray();
    }

    public static IEnumerable<int[]> WeightedSolutions(int[] weights, int target)
    {
        if (weights.Length == 0) { if (target == 0) yield return Array.Empty<int>(); yield break; }
        for (int first = 0; first * weights[0] <= target; first++)
            foreach (var rest in WeightedSolutions(weights.Skip(1).ToArray(), target - first * weights[0]))
                yield return new[] { first }.Concat(rest).ToArray();
    }
}
