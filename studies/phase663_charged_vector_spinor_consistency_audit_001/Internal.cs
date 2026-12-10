using P662;

namespace P663;

/// <summary>Five fermionic oscillators: the 32 of the complexified so(10); 16 = even number of minus signs.</summary>
public static class Fock
{
    public const int Nq = 5;
    public static readonly int[] Even16;

    static Fock()
    {
        Even16 = Enumerable.Range(0, 32).Where(s => (Nq - System.Numerics.BitOperations.PopCount((uint)s)) % 2 == 0).ToArray();
    }

    /// <summary>Doubled weights: +1 if oscillator k is occupied, else -1.</summary>
    public static int[] Weight2(int state) => Enumerable.Range(0, Nq).Select(k => ((state >> k) & 1) == 1 ? 1 : -1).ToArray();

    public static GQ[,] Adag(int k)
    {
        var m = LA.Zero(32, 32);
        for (int s = 0; s < 32; s++)
        {
            if (((s >> k) & 1) == 1) continue;
            int below = System.Numerics.BitOperations.PopCount((uint)(s & ((1 << k) - 1)));
            m[s | (1 << k), s] = below % 2 == 0 ? GQ.One : -GQ.One;
        }
        return m;
    }

    public static GQ[,] A(int k) => LA.Dagger(Adag(k));

    public static GQ[,] Gamma(int a)
    {
        int k = a / 2;
        return a % 2 == 0 ? LA.Add(A(k), Adag(k)) : LA.Scale(LA.Sub(A(k), Adag(k)), GQ.I);
    }

    public static GQ[,] J(int a, int b) => LA.Scale(LA.Mul(Gamma(a), Gamma(b)), new GQ(new Q(1, 2), Q.Zero));

    /// <summary>Restriction of an even operator to the 16; null if it leaks out of the 16.</summary>
    public static GQ[,]? Restrict(GQ[,] m32)
    {
        var set = new HashSet<int>(Even16);
        foreach (int j in Even16)
            for (int i = 0; i < 32; i++)
                if (!set.Contains(i) && !m32[i, j].IsZero) return null;
        return G4.Sub(m32, Even16, Even16);
    }

    public static GQ[,] Diag16(Func<int[], Q> f)
    {
        var m = LA.Zero(16, 16);
        for (int i = 0; i < 16; i++) m[i, i] = f(Weight2(Even16[i]));
        return m;
    }
}

/// <summary>Multiset of weights in projected coordinates.</summary>
public sealed class WSet
{
    public readonly Dictionary<string, (Q[] W, long N)> T = new();
    public static string Key(Q[] w) => string.Join(",", w.Select(x => x.ToString()));

    public void Add(Q[] w, long n)
    {
        string k = Key(w);
        if (T.TryGetValue(k, out var e)) T[k] = (e.W, e.N + n); else T[k] = (w, n);
    }

    public long Mult(Q[] w) => T.TryGetValue(Key(w), out var e) ? e.N : 0;
    public long Count => T.Values.Sum(e => e.N);

    public static WSet operator *(WSet a, WSet b)
    {
        var r = new WSet();
        foreach (var x in a.T.Values)
            foreach (var y in b.T.Values)
                r.Add(x.W.Zip(y.W, (p, q) => p + q).ToArray(), x.N * y.N);
        return r;
    }

    public static WSet operator +(WSet a, WSet b)
    {
        var r = new WSet();
        foreach (var x in a.T.Values) r.Add(x.W, x.N);
        foreach (var y in b.T.Values) r.Add(y.W, y.N);
        return r;
    }

    public WSet Neg()
    {
        var r = new WSet();
        foreach (var x in T.Values) r.Add(x.W.Select(q => -q).ToArray(), x.N);
        return r;
    }

    public bool SameAs(WSet o) => T.Count == o.T.Count && T.All(kv => o.T.TryGetValue(kv.Key, out var e) && e.N == kv.Value.N);
}

/// <summary>A reductive subalgebra of the complexified so(10), given by a Cartan projection, its roots
/// (as projections of so(10) roots) and explicit generators on the 16.</summary>
public sealed class SubAlg
{
    public readonly string Name;
    public readonly Q[,] P;                       // m x 5 projection of so(10) weights
    public readonly int M;
    public readonly List<Q[]> Roots = new();
    public readonly List<Q[]> Pos = new();
    public readonly Q[] Rho;
    public readonly List<(Q[,] Mat, int Sign)> Weyl = new();
    public readonly List<GQ[,]> Gens;
    public readonly int DeclaredDim;

    public SubAlg(string name, Q[,] p, IEnumerable<int[]> rootSources, List<GQ[,]> gens, int declaredDim)
    {
        Name = name; P = p; M = p.GetLength(0); Gens = gens; DeclaredDim = declaredDim;
        var seen = new HashSet<string>();
        foreach (var src in rootSources)
        {
            foreach (int sg in new[] { 1, -1 })
            {
                var w = Project(src.Select(x => 2 * sg * x).ToArray());
                if (w.All(q => q.IsZero)) throw new InvalidOperationException("root projects to zero");
                if (seen.Add(WSet.Key(w))) Roots.Add(w);
            }
        }
        int[] f = { 101, 37, 13, 5, 2, 1, 1 };
        foreach (var r in Roots)
        {
            Q v = Q.Zero;
            for (int i = 0; i < M; i++) v = v + r[i] * f[i];
            if (v.IsZero) throw new InvalidOperationException("ordering functional vanishes on a root");
            if (v.Sign > 0) Pos.Add(r);
        }
        Rho = new Q[M];
        for (int i = 0; i < M; i++) Rho[i] = Q.Zero;
        foreach (var r in Pos) for (int i = 0; i < M; i++) Rho[i] = Rho[i] + r[i] / 2;
        // Weyl group: closure of the reflections in the positive roots
        var id = new Q[M, M];
        for (int i = 0; i < M; i++) for (int j = 0; j < M; j++) id[i, j] = i == j ? Q.One : Q.Zero;
        var refl = Pos.Select(Reflection).ToList();
        var known = new Dictionary<string, int> { [MKey(id)] = 1 };
        var queue = new Queue<(Q[,] Mat, int Sign)>();
        queue.Enqueue((id, 1)); Weyl.Add((id, 1));
        while (queue.Count > 0)
        {
            var (g, s) = queue.Dequeue();
            foreach (var r in refl)
            {
                var h = MMul(r, g);
                string k = MKey(h);
                if (known.TryGetValue(k, out int s0))
                {
                    if (s0 != -s) throw new InvalidOperationException("inconsistent Weyl sign");
                    continue;
                }
                known[k] = -s; Weyl.Add((h, -s)); queue.Enqueue((h, -s));
            }
        }
    }

    /// <summary>Project a doubled so(10) weight (integers) to projected coordinates.</summary>
    public Q[] Project(int[] w2)
    {
        var r = new Q[M];
        for (int i = 0; i < M; i++)
        {
            Q v = Q.Zero;
            for (int k = 0; k < 5; k++) v = v + P[i, k] * new Q(w2[k], 2);
            r[i] = v;
        }
        return r;
    }

    public WSet Project(IEnumerable<int[]> ws2)
    {
        var r = new WSet();
        foreach (var w in ws2) r.Add(Project(w), 1);
        return r;
    }

    private Q[,] Reflection(Q[] a)
    {
        Q aa = Q.Zero;
        for (int i = 0; i < M; i++) aa = aa + a[i] * a[i];
        var r = new Q[M, M];
        for (int i = 0; i < M; i++)
            for (int j = 0; j < M; j++)
                r[i, j] = (i == j ? Q.One : Q.Zero) - new Q(2, 1) * a[i] * a[j] / aa;
        return r;
    }

    private Q[,] MMul(Q[,] a, Q[,] b)
    {
        var r = new Q[M, M];
        for (int i = 0; i < M; i++)
            for (int j = 0; j < M; j++)
            {
                Q v = Q.Zero;
                for (int k = 0; k < M; k++) v = v + a[i, k] * b[k, j];
                r[i, j] = v;
            }
        return r;
    }

    private string MKey(Q[,] a)
    {
        var parts = new List<string>();
        for (int i = 0; i < M; i++) for (int j = 0; j < M; j++) parts.Add(a[i, j].ToString());
        return string.Join(",", parts);
    }

    private Q[] Apply(Q[,] g, Q[] v)
    {
        var r = new Q[M];
        for (int i = 0; i < M; i++)
        {
            Q s = Q.Zero;
            for (int k = 0; k < M; k++) s = s + g[i, k] * v[k];
            r[i] = s;
        }
        return r;
    }

    /// <summary>Multiplicity of the irreducible representation of highest weight lam in the weight multiset:
    /// m = sum_w sign(w) n(w(lam + rho) - rho).</summary>
    public long Mult(WSet v, Q[] lam)
    {
        var lr = lam.Zip(Rho, (a, b) => a + b).ToArray();
        long tot = 0;
        foreach (var (g, s) in Weyl)
        {
            var t = Apply(g, lr);
            for (int i = 0; i < M; i++) t[i] = t[i] - Rho[i];
            tot += s * v.Mult(t);
        }
        return tot;
    }

    public long Singlets(WSet v) => Mult(v, Enumerable.Repeat(Q.Zero, M).ToArray());

    public bool IsDominant(Q[] lam) => Pos.All(a => Dot(lam, a).Sign >= 0);

    public static Q Dot(Q[] a, Q[] b)
    {
        Q v = Q.Zero;
        for (int i = 0; i < a.Length; i++) v = v + a[i] * b[i];
        return v;
    }

    public Q WeylDim(Q[] lam)
    {
        Q d = Q.One;
        var lr = lam.Zip(Rho, (a, b) => a + b).ToArray();
        foreach (var a in Pos) d = d * Dot(lr, a) / Dot(Rho, a);
        return d;
    }

    /// <summary>Irreducible constituents (highest weight, multiplicity, dimension) of a weight multiset.</summary>
    public List<(Q[] Lam, long Mult, long Dim)> Decompose(WSet v)
    {
        var res = new List<(Q[] Lam, long Mult, long Dim)>();
        foreach (var e in v.T.Values)
        {
            if (!IsDominant(e.W)) continue;
            long m = Mult(v, e.W);
            if (m < 0) throw new InvalidOperationException("negative multiplicity");
            if (m == 0) continue;
            var d = WeylDim(e.W);
            if (!d.D.IsOne) throw new InvalidOperationException("non-integer dimension");
            res.Add((e.W, m, (long)d.N));
        }
        return res;
    }
}

public static class Inv
{
    private static bool IsDiagonal(GQ[,] x)
    {
        int n = x.GetLength(0);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (i != j && !x[i, j].IsZero) return false;
        return true;
    }

    /// <summary>Basis of the matrices B with X^T B + B X = 0 (bilinear: transposeFirst = true) or
    /// B X - X B = 0 (commutant: transposeFirst = false) for every generator X.</summary>
    public static List<GQ[,]> Invariants(List<GQ[,]> gens, bool bilinear)
    {
        int n = gens[0].GetLength(0);
        var support = new List<(int I, int J)>();
        var diag = gens.Where(IsDiagonal).ToList();
        var rest = gens.Where(g => !IsDiagonal(g)).ToList();
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                bool ok = true;
                foreach (var d in diag)
                {
                    var v = bilinear ? d[i, i] + d[j, j] : d[j, j] - d[i, i];
                    if (!v.IsZero) { ok = false; break; }
                }
                if (ok) support.Add((i, j));
            }
        if (support.Count == 0) return new List<GQ[,]>();
        var col = new Dictionary<(int, int), int>();
        for (int u = 0; u < support.Count; u++) col[support[u]] = u;
        var rows = new List<Dictionary<int, GQ>>();
        foreach (var x in rest)
        {
            // equation (i,j): bilinear  sum_k X[k,i] B[k,j] + B[i,k] X[k,j];  commutant  sum_k B[i,k] X[k,j] - X[i,k] B[k,j]
            var eq = new Dictionary<(int, int), Dictionary<int, GQ>>();
            void Put(int i, int j, int u, GQ c)
            {
                if (!eq.TryGetValue((i, j), out var row)) { row = new Dictionary<int, GQ>(); eq[(i, j)] = row; }
                row[u] = row.TryGetValue(u, out var old) ? old + c : c;
            }
            foreach (var (bi, bj) in support)
            {
                int u = col[(bi, bj)];
                for (int t = 0; t < n; t++)
                {
                    // B[bi,bj] appears as B[i,k] X[k,j] with i = bi, k = bj, j = t
                    if (!x[bj, t].IsZero) Put(bi, t, u, x[bj, t]);
                    if (bilinear)
                    {
                        // X[k,i] B[k,j] with k = bi, j = bj, i = t
                        if (!x[bi, t].IsZero) Put(t, bj, u, x[bi, t]);
                    }
                    else
                    {
                        // - X[i,k] B[k,j] with k = bi, j = bj, i = t
                        if (!x[t, bi].IsZero) Put(t, bj, u, -x[t, bi]);
                    }
                }
            }
            foreach (var row in eq.Values) if (row.Values.Any(c => !c.IsZero)) rows.Add(row);
        }
        GQ[,] ns;
        if (rows.Count == 0) ns = LA.Id(support.Count);
        else
        {
            var m = LA.Zero(rows.Count, support.Count);
            for (int r = 0; r < rows.Count; r++) foreach (var kv in rows[r]) m[r, kv.Key] = kv.Value;
            ns = LA.NullSpace(m);
        }
        var res = new List<GQ[,]>();
        for (int k = 0; k < ns.GetLength(1); k++)
        {
            var b = LA.Zero(n, n);
            for (int u = 0; u < support.Count; u++) b[support[u].I, support[u].J] = ns[u, k];
            res.Add(b);
        }
        return res;
    }

    public static bool CheckInvariant(List<GQ[,]> gens, GQ[,] b, bool bilinear)
    {
        foreach (var x in gens)
        {
            var t = bilinear ? LA.Add(LA.Mul(G4.Transpose(x), b), LA.Mul(b, x)) : LA.Sub(LA.Mul(b, x), LA.Mul(x, b));
            if (!LA.IsZero(t)) return false;
        }
        return true;
    }

    /// <summary>Dimension of the span of { B + sign B^T }.</summary>
    public static int SymDim(List<GQ[,]> basis, int sign)
    {
        if (basis.Count == 0) return 0;
        int n = basis[0].GetLength(0);
        var m = LA.Zero(basis.Count, n * n);
        for (int k = 0; k < basis.Count; k++)
        {
            var t = G4.Transpose(basis[k]);
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[k, i * n + j] = basis[k][i, j] + (sign > 0 ? t[i, j] : -t[i, j]);
        }
        return LA.Rank(m);
    }
}
