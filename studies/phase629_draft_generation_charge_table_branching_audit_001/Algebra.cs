using System.Numerics;

namespace Phase629;

/// <summary>Convention for reading Standard Model labels off so(14,C) weights.</summary>
public sealed class Convention
{
    public bool WeakIsSum { get; init; } = true;   // 2*T3(weak) = (H4+H5)/2 when true, (H4-H5)/2 when false
    public int YSign { get; init; } = 1;           // overall sign of the abelian charge
    public bool ColourFlip { get; init; }          // name 3 <-> 3bar
    public int NuParity { get; init; }             // parity (number of minus signs mod 2) of the internal 16 carried by nu at L
    public string Name => $"weak={(WeakIsSum ? "H4+H5" : "H4-H5")};ySign={YSign};colourFlip={ColourFlip};nuInternalParity={(NuParity == 0 ? "even" : "odd")}";
}

/// <summary>Irrep of sl2 x sl2 (Lorentz, labels A=2*j1, B=2*j2) x su3 (Dynkin p,q) x su2 (T = 2*isospin) x u1 (n = 6Y).</summary>
public readonly record struct Irrep(int A, int B, int P, int Q, int T, int N)
{
    public int ColourDim => (P + 1) * (Q + 1) * (P + Q + 2) / 2;
    public int WeakDim => T + 1;
    public int LorentzDim => (A + 1) * (B + 1);
    public int InternalDim => ColourDim * WeakDim;
    public int Dim => LorentzDim * InternalDim;
    public Irrep Conj() => new(B, A, Q, P, T, -N);
    public Irrep Internal() => new(0, 0, P, Q, T, N);
    public string ColourName => (P, Q) switch
    {
        (0, 0) => "1", (1, 0) => "3", (0, 1) => "3bar", (2, 0) => "6", (0, 2) => "6bar", (1, 1) => "8",
        _ => $"({P},{Q})"
    };
    public string InternalName => $"[{ColourName} x {WeakDim}] n={N}";
    public string LorentzName => $"({Half(A)},{Half(B)})";
    public override string ToString() => $"{LorentzName} {InternalName}";
    public static string Half(int twice) => twice % 2 == 0 ? (twice / 2).ToString() : $"{twice}/2";
}

public static class Alg
{
    public const int Rank = 7; // so(14,C): indices 0..4 internal so(10), indices 5,6 Lorentz so(4)

    public static string Key(int[] w) => string.Join(",", w);
    public static int[] Parse(string k) => k.Split(',').Select(int.Parse).ToArray();

    public static void Add(Dictionary<string, int> m, int[] w, int c)
    {
        var k = Key(w);
        m[k] = m.GetValueOrDefault(k) + c;
        if (m[k] == 0) m.Remove(k);
    }

    /// <summary>Weights (doubled) of a half-spinor on the index set idx: all sign patterns with given minus-parity.</summary>
    public static Dictionary<string, int> Spinor(int[] idx, int parity)
    {
        var m = new Dictionary<string, int>();
        for (int mask = 0; mask < 1 << idx.Length; mask++)
        {
            if (BitOperations.PopCount((uint)mask) % 2 != parity) continue; // set bit = minus sign
            var w = new int[Rank];
            for (int i = 0; i < idx.Length; i++) w[idx[i]] = (mask >> i & 1) == 1 ? -1 : 1;
            Add(m, w, 1);
        }
        return m;
    }

    public static Dictionary<string, int> Vector(int[] idx)
    {
        var m = new Dictionary<string, int>();
        foreach (var i in idx)
            foreach (var s in new[] { 2, -2 })
            {
                var w = new int[Rank];
                w[i] = s;
                Add(m, w, 1);
            }
        return m;
    }

    public static Dictionary<string, int> Tensor(Dictionary<string, int> a, Dictionary<string, int> b)
    {
        var m = new Dictionary<string, int>();
        foreach (var (ka, ca) in a)
        {
            var wa = Parse(ka);
            foreach (var (kb, cb) in b)
            {
                var wb = Parse(kb);
                var w = new int[Rank];
                for (int i = 0; i < Rank; i++) w[i] = wa[i] + wb[i];
                Add(m, w, ca * cb);
            }
        }
        return m;
    }

    public static Dictionary<string, int> Sum(params Dictionary<string, int>[] parts)
    {
        var m = new Dictionary<string, int>();
        foreach (var p in parts) foreach (var (k, c) in p) Add(m, Parse(k), c);
        return m;
    }

    /// <summary>a - b as multisets; throws if b is not contained in a (that would be an internal failure).</summary>
    public static Dictionary<string, int> Minus(Dictionary<string, int> a, Dictionary<string, int> b)
    {
        var m = new Dictionary<string, int>(a);
        foreach (var (k, c) in b)
        {
            int have = m.GetValueOrDefault(k);
            if (have < c) throw new InvalidOperationException($"multiset difference negative at {k}");
            if (have == c) m.Remove(k); else m[k] = have - c;
        }
        return m;
    }

    public static bool Same(Dictionary<string, int> a, Dictionary<string, int> b) =>
        a.Count == b.Count && a.All(kv => b.GetValueOrDefault(kv.Key) == kv.Value);

    public static int Count(Dictionary<string, int> a) => a.Values.Sum();

    private static int HalfExact(int x)
    {
        if (x % 2 != 0) throw new InvalidOperationException("non-integral label");
        return x / 2;
    }

    /// <summary>Project a doubled so(14) weight onto (2m1, 2m2, a1, a2, 2T3, n=6Y).</summary>
    public static (int A, int B, int A1, int A2, int T, int N) Project(int[] h, Convention c)
    {
        int a = HalfExact(h[5] + h[6]);
        int b = HalfExact(h[5] - h[6]);
        int a1 = HalfExact(h[0] - h[1]);
        int a2 = HalfExact(h[1] - h[2]);
        if (c.ColourFlip) { (a1, a2) = (-a1, -a2); }
        int sum = HalfExact(h[3] + h[4]);
        int diff = HalfExact(h[3] - h[4]);
        int t = c.WeakIsSum ? sum : diff;   // 2*T3 of the weak su(2)
        int r = c.WeakIsSum ? diff : sum;   // 2*T3 of the other su(2)
        // Y = (B-L)/2 + T3_R, B-L = -(2/3)(h1+h2+h3) with h = H/2  =>  n = 6Y = -(H1+H2+H3) + 3*(2*T3_R)
        int n = c.YSign * (-(h[0] + h[1] + h[2]) + 3 * r);
        return (a, b, a1, a2, t, n);
    }

    public static Dictionary<(int, int, int, int, int, int), int> ProjectAll(Dictionary<string, int> m, Convention c)
    {
        var d = new Dictionary<(int, int, int, int, int, int), int>();
        foreach (var (k, cnt) in m)
        {
            var p = Project(Parse(k), c);
            d[p] = d.GetValueOrDefault(p) + cnt;
        }
        return d;
    }

    // rho - w(rho) for the su(3) Weyl group in Dynkin coordinates, with signs.
    private static readonly (int D1, int D2, int Sign)[] Su3Shifts =
    {
        (0, 0, 1), (2, -1, -1), (-1, 2, -1), (0, 3, 1), (3, 0, 1), (2, 2, -1)
    };

    /// <summary>
    /// Exact multiplicities of irreps via the Weyl alternating-sum formula
    /// mult(lambda) = sum_w sgn(w) N(lambda + rho - w rho), over W = Z2 x Z2 x S3 x Z2.
    /// </summary>
    public static Dictionary<Irrep, int> Decompose(Dictionary<(int, int, int, int, int, int), int> wts)
    {
        var res = new Dictionary<Irrep, int>();
        foreach (var key in wts.Keys)
        {
            var (a, b, a1, a2, t, n) = key;
            if (a < 0 || b < 0 || a1 < 0 || a2 < 0 || t < 0) continue;
            int mult = 0;
            for (int sa = 0; sa < 2; sa++)
                for (int sb = 0; sb < 2; sb++)
                    for (int st = 0; st < 2; st++)
                        foreach (var (d1, d2, sg) in Su3Shifts)
                        {
                            int sign = sg * (sa == 1 ? -1 : 1) * (sb == 1 ? -1 : 1) * (st == 1 ? -1 : 1);
                            mult += sign * wts.GetValueOrDefault((a + 2 * sa, b + 2 * sb, a1 + d1, a2 + d2, t + 2 * st, n));
                        }
            if (mult < 0) throw new InvalidOperationException("negative irrep multiplicity");
            if (mult > 0) res[new Irrep(a, b, a1, a2, t, n)] = mult;
        }
        return res;
    }

    private static Dictionary<(int, int), int> SymPower((int, int)[] fund, int k)
    {
        // multisets of size k from 3 weights: iterate counts
        var res = new Dictionary<(int, int), int>();
        for (int i = 0; i <= k; i++)
            for (int j = 0; i + j <= k; j++)
            {
                int l = k - i - j;
                var w = (i * fund[0].Item1 + j * fund[1].Item1 + l * fund[2].Item1,
                         i * fund[0].Item2 + j * fund[1].Item2 + l * fund[2].Item2);
                res[w] = res.GetValueOrDefault(w) + 1;
            }
        return res;
    }

    /// <summary>su(3) character of (p,q), independent of Decompose: Sym^p(3) x Sym^q(3bar) - Sym^(p-1)(3) x Sym^(q-1)(3bar).</summary>
    public static Dictionary<(int, int), int> Su3Character(int p, int q)
    {
        var f = new[] { (1, 0), (-1, 1), (0, -1) };
        var fb = new[] { (-1, 0), (1, -1), (0, 1) };
        Dictionary<(int, int), int> Prod(int pp, int qq)
        {
            var r = new Dictionary<(int, int), int>();
            if (pp < 0 || qq < 0) return r;
            foreach (var (x, cx) in SymPower(f, pp))
                foreach (var (y, cy) in SymPower(fb, qq))
                {
                    var w = (x.Item1 + y.Item1, x.Item2 + y.Item2);
                    r[w] = r.GetValueOrDefault(w) + cx * cy;
                }
            return r;
        }
        var res = Prod(p, q);
        foreach (var (w, c) in Prod(p - 1, q - 1))
        {
            res[w] = res.GetValueOrDefault(w) - c;
            if (res[w] == 0) res.Remove(w);
        }
        return res;
    }

    /// <summary>Rebuild the projected weight multiset from an irrep list (independent route used to validate Decompose).</summary>
    public static Dictionary<(int, int, int, int, int, int), int> Reconstruct(Dictionary<Irrep, int> irreps)
    {
        var d = new Dictionary<(int, int, int, int, int, int), int>();
        foreach (var (r, m) in irreps)
        {
            var ch = Su3Character(r.P, r.Q);
            for (int a = -r.A; a <= r.A; a += 2)
                for (int b = -r.B; b <= r.B; b += 2)
                    for (int t = -r.T; t <= r.T; t += 2)
                        foreach (var (w, c) in ch)
                        {
                            var k = (a, b, w.Item1, w.Item2, t, r.N);
                            d[k] = d.GetValueOrDefault(k) + m * c;
                        }
        }
        return d;
    }

    public static bool SameProj(Dictionary<(int, int, int, int, int, int), int> a, Dictionary<(int, int, int, int, int, int), int> b) =>
        a.Count == b.Count && a.All(kv => b.GetValueOrDefault(kv.Key) == kv.Value);

    /// <summary>
    /// Left-handed inventory: irreps with j1 &gt; j2 are kept, those with j1 &lt; j2 are replaced by their conjugates.
    /// Returns (kept, conjugated) separately so self-conjugacy of a real carrier can be checked.
    /// </summary>
    public static (Dictionary<Irrep, int> Kept, Dictionary<Irrep, int> FromConj) LeftHanded(Dictionary<Irrep, int> irreps)
    {
        var kept = new Dictionary<Irrep, int>();
        var conj = new Dictionary<Irrep, int>();
        foreach (var (r, m) in irreps)
        {
            if (r.A == r.B) throw new InvalidOperationException("bosonic Lorentz label in a fermion carrier");
            if (r.A > r.B) kept[r] = kept.GetValueOrDefault(r) + m;
            else { var c = r.Conj(); conj[c] = conj.GetValueOrDefault(c) + m; }
        }
        return (kept, conj);
    }

    public static bool SameIrreps(Dictionary<Irrep, int> a, Dictionary<Irrep, int> b) =>
        a.Count == b.Count && a.All(kv => b.GetValueOrDefault(kv.Key) == kv.Value);

    /// <summary>Internal (colour, weak, n) inventory of the entries with the given Lorentz labels.</summary>
    public static Dictionary<Irrep, int> InternalOf(Dictionary<Irrep, int> lh, int a, int b)
    {
        var d = new Dictionary<Irrep, int>();
        foreach (var (r, m) in lh)
            if (r.A == a && r.B == b) { var i = r.Internal(); d[i] = d.GetValueOrDefault(i) + m; }
        return d;
    }

    public static Dictionary<Irrep, int> ConjAll(Dictionary<Irrep, int> a)
    {
        var d = new Dictionary<Irrep, int>();
        foreach (var (r, m) in a) d[r.Conj()] = m;
        return d;
    }

    public static Dictionary<Irrep, int> AddInv(params Dictionary<Irrep, int>[] parts)
    {
        var d = new Dictionary<Irrep, int>();
        foreach (var p in parts) foreach (var (r, m) in p) d[r] = d.GetValueOrDefault(r) + m;
        return d;
    }

    public static int DimOf(Dictionary<Irrep, int> a) => a.Sum(kv => kv.Key.Dim * kv.Value);

    /// <summary>Net chirality index N(r) - N(conj r) for each internal irrep with positive index.</summary>
    public static Dictionary<Irrep, int> NetIndex(Dictionary<Irrep, int> inv)
    {
        var d = new Dictionary<Irrep, int>();
        foreach (var (r, m) in inv)
        {
            int net = m - inv.GetValueOrDefault(r.Conj());
            if (net > 0) d[r] = net;
        }
        return d;
    }

    // ---- exact Clifford (Fock-space) gamma-trace rank -------------------------------------------------

    /// <summary>
    /// Rank of the Clifford contraction V (x) S_parity -> S_(1-parity) for so(2n,C), in the Fock model:
    /// vector weight basis v(+i) = creation a_i^dagger, v(-i) = annihilation a_i, spinor basis = occupation
    /// bitmasks (bit set = weight +1/2). Entries are 0, +1, -1; elimination is exact over the integers.
    /// Also asserts that every nonzero matrix entry preserves the weight.
    /// </summary>
    public static (int Rank, bool WeightPreserving, int Rows, int Cols) CliffordTraceRank(int n, int parity)
    {
        var src = new List<int>();
        var dst = new List<int>();
        for (int s = 0; s < 1 << n; s++)
        {
            int minus = n - BitOperations.PopCount((uint)s);
            if (minus % 2 == parity) src.Add(s); else dst.Add(s);
        }
        var dstIndex = dst.Select((s, i) => (s, i)).ToDictionary(x => x.s, x => x.i);
        int cols = 2 * n * src.Count;
        var mat = new BigInteger[dst.Count][];
        for (int i = 0; i < dst.Count; i++) mat[i] = new BigInteger[cols];
        bool wp = true;
        int col = 0;
        for (int i = 0; i < n; i++)
            for (int create = 0; create < 2; create++)
                foreach (var s in src)
                {
                    bool occ = (s >> i & 1) == 1;
                    if ((create == 1) != occ)
                    {
                        int t = s ^ (1 << i);
                        int sign = BitOperations.PopCount((uint)(s & ((1 << i) - 1))) % 2 == 0 ? 1 : -1;
                        mat[dstIndex[t]][col] = sign;
                        // weight check: target weight = source weight +/- 2 e_i (doubled units)
                        for (int k = 0; k < n; k++)
                        {
                            int hs = (s >> k & 1) == 1 ? 1 : -1;
                            int ht = (t >> k & 1) == 1 ? 1 : -1;
                            int dv = k == i ? (create == 1 ? 2 : -2) : 0;
                            if (hs + dv != ht) wp = false;
                        }
                    }
                    col++;
                }
        return (ExactRank(mat, cols), wp, dst.Count, cols);
    }

    public static int ExactRank(BigInteger[][] m, int cols)
    {
        int rows = m.Length, rank = 0;
        for (int c = 0; c < cols && rank < rows; c++)
        {
            int piv = -1;
            for (int r = rank; r < rows; r++) if (!m[r][c].IsZero) { piv = r; break; }
            if (piv < 0) continue;
            (m[rank], m[piv]) = (m[piv], m[rank]);
            for (int r = rank + 1; r < rows; r++)
            {
                if (m[r][c].IsZero) continue;
                var f = m[r][c];
                var p = m[rank][c];
                BigInteger g = 0;
                for (int k = c; k < cols; k++)
                {
                    m[r][k] = m[r][k] * p - m[rank][k] * f;
                    g = BigInteger.GreatestCommonDivisor(g, m[r][k]);
                }
                if (g > 1) for (int k = c; k < cols; k++) m[r][k] /= g;
            }
            rank++;
        }
        return rank;
    }

    /// <summary>Weyl dimension formula for D_n with doubled highest weight (exact).</summary>
    public static BigInteger WeylDimD(int[] twiceLambda)
    {
        int n = twiceLambda.Length;
        BigInteger num = 1, den = 1;
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            {
                BigInteger li = twiceLambda[i] + 2 * (n - 1 - i), lj = twiceLambda[j] + 2 * (n - 1 - j);
                BigInteger ri = 2 * (n - 1 - i), rj = 2 * (n - 1 - j);
                num *= li * li - lj * lj;
                den *= ri * ri - rj * rj;
            }
        var (q, rem) = BigInteger.DivRem(num, den);
        if (!rem.IsZero) throw new InvalidOperationException("Weyl dimension not integral");
        return q;
    }

    // ---- anomaly sums on an internal left-handed inventory (all exact integers) -----------------------

    public static Dictionary<string, BigInteger> AnomalySums(Dictionary<Irrep, int> inv)
    {
        BigInteger y = 0, y3 = 0, w2y = 0, c2y = 0, c3 = 0, w2 = 0;
        foreach (var (r, m) in inv)
        {
            BigInteger dc = r.ColourDim, dw = r.WeakDim, n = r.N;
            BigInteger iw = dw * (dw * dw - 1) / 6;                                         // weak index, doublet = 1
            BigInteger ic = dc * (r.P * r.P + r.Q * r.Q + r.P * r.Q + 3 * r.P + 3 * r.Q) / 12; // colour index, triplet = 1
            BigInteger a3 = (BigInteger)(r.P + 1) * (r.Q + 1) * (r.P + r.Q + 2) * (r.P - r.Q) * (r.P + 2 * r.Q + 3) * (r.Q + 2 * r.P + 3) / 120;
            y += m * dc * dw * n;
            y3 += m * dc * dw * n * n * n;
            w2y += m * dc * iw * n;
            c2y += m * dw * ic * n;
            c3 += m * dw * a3;
            w2 += m * dc * iw;
        }
        return new Dictionary<string, BigInteger>
        {
            ["sumN"] = y, ["sumNCubed"] = y3, ["weakSquaredN"] = w2y, ["colourSquaredN"] = c2y,
            ["colourCubed"] = c3, ["weakIndexTotalMod2"] = w2 % 2
        };
    }
}
