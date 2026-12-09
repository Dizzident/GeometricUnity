using Phase632;

namespace Phase637;

public sealed class TermReport
{
    public string Name = "";
    public long NonZero, Real, Imag;
    public bool InsertionsCommuteWithG;
    public bool? BruteForceInvariant;
    public long InvarianceEvaluations;
    public string? NonInvarianceWitness;
    public int ProportionalityClass = -1;
    public bool IsZero => NonZero == 0;
    public string Phase => NonZero == 0 ? "zero" : Imag == 0 ? "real" : Real == 0 ? "imaginary" : "mixed";
    public bool Invariant => InsertionsCommuteWithG || BruteForceInvariant == true;
}

public static class Family
{
    /// <summary>[g, W] subset of W on basis blades (exact: two blades either commute or their commutator is twice their product).</summary>
    public static bool Stable(int[] gBl, bool[] inW, int[] wBl)
    {
        foreach (int l in gBl)
            foreach (int k in wBl)
                if (!Alg.Commute(l, k) && !inW[l ^ k]) return false;
        return true;
    }

    /// <summary>Smallest ad(g)-stable blade set containing the start set.</summary>
    public static bool[] Closure(int dim, int[] gBl, int[] start)
    {
        var inW = new bool[dim];
        var queue = new Queue<int>();
        foreach (int s in start) { inW[s] = true; queue.Enqueue(s); }
        while (queue.Count > 0)
        {
            int k = queue.Dequeue();
            foreach (int l in gBl)
                if (!Alg.Commute(l, k) && !inW[l ^ k]) { inW[l ^ k] = true; queue.Enqueue(l ^ k); }
        }
        return inW;
    }

    private static Gi Anti(Alg a, Term t, Mono x, Mono y, Mono z) => Member.TermVal(a, t, x, y, z) - Member.TermVal(a, t, y, x, z);

    /// <summary>
    /// Classifies raw single-insertion terms tr(m1 X m2 Y m3 Z) (antisymmetrised in X, Y because of the wedge) on
    /// X, Y in W, Z in g: zero / real / imaginary; invariance; pairwise proportionality.
    /// </summary>
    public static TermReport[] Classify(Alg alg, (string Name, Term T)[] terms, int[] gBl, int[] wBl, int threads, long bruteBudget, int seed)
    {
        int nt = terms.Length, nw = wBl.Length;
        var gIdx = Enumerable.Repeat(-1, alg.Dim).ToArray();
        for (int i = 0; i < gBl.Length; i++) gIdx[gBl[i]] = i;
        var inW = new bool[alg.Dim];
        foreach (int k in wBl) inW[k] = true;
        var rep = terms.Select(t => new TermReport { Name = t.Name }).ToArray();
        var prop = new bool[nt, nt, 4];
        for (int a = 0; a < nt; a++) for (int b = 0; b < nt; b++) for (int u = 0; u < 4; u++) prop[a, b, u] = true;
        var gate = new object();
        Parallel.For(0, nw, new ParallelOptions { MaxDegreeOfParallelism = threads },
            () => (Nz: new long[nt], Re: new long[nt], Im: new long[nt], P: (bool[,,])prop.Clone()),
            (ia, _, loc) =>
            {
                var vals = new Gi[nt];
                var fi = alg.F(wBl[ia]);
                for (int ib = ia + 1; ib < nw; ib++)
                {
                    var fk = alg.F(wBl[ib]);
                    bool any = false;
                    for (int t = 0; t < nt; t++)
                    {
                        var tt = terms[t].T;
                        int j = fi.B ^ fk.B ^ tt.M1 ^ tt.M2 ^ tt.M3;
                        vals[t] = gIdx[j] < 0 ? Gi.Zero : Anti(alg, tt, fi, fk, alg.F(j));
                        if (!vals[t].IsZero)
                        {
                            any = true; loc.Nz[t]++;
                            if (vals[t].Im == 0) loc.Re[t]++; else if (vals[t].Re == 0) loc.Im[t]++;
                        }
                    }
                    if (!any) continue;
                    for (int a = 0; a < nt; a++)
                        for (int b = a + 1; b < nt; b++)
                            for (int u = 0; u < 4; u++)
                                if (loc.P[a, b, u] && vals[a] != Alg.Unit(u) * vals[b]) loc.P[a, b, u] = false;
                }
                return loc;
            },
            loc =>
            {
                lock (gate)
                {
                    for (int t = 0; t < nt; t++) { rep[t].NonZero += loc.Nz[t]; rep[t].Real += loc.Re[t]; rep[t].Imag += loc.Im[t]; }
                    for (int a = 0; a < nt; a++) for (int b = 0; b < nt; b++) for (int u = 0; u < 4; u++) prop[a, b, u] &= loc.P[a, b, u];
                }
            });
        // proportionality classes among non-zero terms
        int cls = 0;
        for (int a = 0; a < nt; a++)
        {
            if (rep[a].IsZero || rep[a].ProportionalityClass >= 0) continue;
            rep[a].ProportionalityClass = cls;
            for (int b = a + 1; b < nt; b++)
                if (!rep[b].IsZero && rep[b].ProportionalityClass < 0 && Enumerable.Range(0, 4).Any(u => prop[a, b, u])) rep[b].ProportionalityClass = cls;
            cls++;
        }
        // invariance
        long total = (long)gBl.Length * nw * nw;
        var rng = new Random(seed);
        for (int t = 0; t < nt; t++)
        {
            var tt = terms[t].T;
            rep[t].InsertionsCommuteWithG = gBl.All(l => Alg.Commute(l, tt.M1) && Alg.Commute(l, tt.M2) && Alg.Commute(l, tt.M3));
            if (rep[t].IsZero) { rep[t].BruteForceInvariant = true; continue; }
            Gi Delta(int l, int i, int k)
            {
                int j = i ^ k ^ l ^ tt.M1 ^ tt.M2 ^ tt.M3;
                if (gIdx[j] < 0) return Gi.Zero;
                Mono fl = alg.F(l), fi = alg.F(i), fk = alg.F(k), fj = alg.F(j);
                var d = Gi.Zero;
                if (!Alg.Commute(i, l)) d += Anti(alg, tt, alg.Mul(fi, fl), fk, fj);
                if (!Alg.Commute(k, l)) d += Anti(alg, tt, fi, alg.Mul(fk, fl), fj);
                if (!Alg.Commute(j, l)) d += Anti(alg, tt, fi, fk, alg.Mul(fj, fl));
                return d;
            }
            if (total <= bruteBudget)
            {
                bool inv = true;
                foreach (int l in gBl)
                {
                    foreach (int i in wBl)
                    {
                        foreach (int k in wBl)
                        {
                            rep[t].InvarianceEvaluations++;
                            if (!Delta(l, i, k).IsZero) { inv = false; rep[t].NonInvarianceWitness = $"lambda=f_{l}, X=f_{i}, Y=f_{k}"; break; }
                        }
                        if (!inv) break;
                    }
                    if (!inv) break;
                }
                rep[t].BruteForceInvariant = inv;
            }
            else
            {
                bool inv = true;
                for (long s = 0; s < System.Math.Min(bruteBudget, 3_000_000) && inv; s++)
                {
                    int l = gBl[rng.Next(gBl.Length)], i = wBl[rng.Next(nw)], k = wBl[rng.Next(nw)];
                    rep[t].InvarianceEvaluations++;
                    if (!Delta(l, i, k).IsZero) { inv = false; rep[t].NonInvarianceWitness = $"lambda=f_{l}, X=f_{i}, Y=f_{k}"; }
                }
                rep[t].BruteForceInvariant = inv ? null : false;
            }
        }
        return rep;
    }

    /// <summary>
    /// Dimension of the space of symmetric bilinear forms on span{f_J : J in basis} invariant under ad of the
    /// generator blades. Every equation relates at most two unknowns with coefficients +-1, so the solution space is
    /// found exactly by a signed union-find (no elimination needed).
    /// </summary>
    public static int InvariantSymmetricFormCount(Alg alg, int[] basis, int[] generators)
    {
        int n = basis.Length;
        var idx = Enumerable.Repeat(-1, alg.Dim).ToArray();
        for (int i = 0; i < n; i++) idx[basis[i]] = i;
        int nu = n * (n + 1) / 2;
        int U(int a, int b) { if (a > b) (a, b) = (b, a); return a * n - a * (a - 1) / 2 + (b - a); }
        var parent = new int[nu]; var sgn = new int[nu]; var dead = new bool[nu];
        for (int i = 0; i < nu; i++) { parent[i] = i; sgn[i] = 1; }
        (int Root, int Sign) Find(int x)
        {
            int s = 1, r = x;
            while (parent[r] != r) { s *= sgn[r]; r = parent[r]; }
            // path compression
            int cur = x, cs = s;
            while (parent[cur] != cur) { int next = parent[cur], ns = cs * sgn[cur]; parent[cur] = r; sgn[cur] = cs; cs = ns; cur = next; }
            return (r, s);
        }
        // action of lambda on f_X: [f_L, f_X] = c f_(L^X), c in {0, +-2}
        (int Target, int Coef) Act(int l, int xi)
        {
            int x = basis[xi];
            if (Alg.Commute(l, x)) return (-1, 0);
            var prod = alg.Mul(alg.F(l), alg.F(x));
            int tIdx = idx[prod.B];
            if (tIdx < 0) throw new InvalidOperationException("basis not stable under generators");
            int rel = (prod.Ph - alg.F(prod.B).Ph) & 3;
            if ((rel & 1) != 0) throw new InvalidOperationException("commutator not real in the f-basis");
            return (tIdx, rel == 0 ? 1 : -1);
        }
        foreach (int l in generators)
            for (int x = 0; x < n; x++)
            {
                var (tx, cx) = Act(l, x);
                for (int y = x; y < n; y++)
                {
                    var (ty, cy) = Act(l, y);
                    // cx B(tx, y) + cy B(x, ty) = 0
                    if (cx == 0 && cy == 0) continue;
                    if (cx != 0 && cy != 0)
                    {
                        int u1 = U(tx, y), u2 = U(x, ty);
                        var (r1, s1) = Find(u1); var (r2, s2) = Find(u2);
                        // cx s1 R1 + cy s2 R2 = 0
                        if (r1 == r2) { if (cx * s1 + cy * s2 != 0) dead[r1] = true; }
                        else { parent[r1] = r2; sgn[r1] = -(cy * s2) * (cx * s1); dead[r2] |= dead[r1]; }
                    }
                    else
                    {
                        int u = cx != 0 ? U(tx, y) : U(x, ty);
                        dead[Find(u).Root] = true;
                    }
                }
            }
        int count = 0;
        for (int i = 0; i < nu; i++) if (parent[i] == i && !dead[i]) count++;
        return count;
    }
}
