using System.Numerics;
using Phase633;
using Phase639;
using Du = Phase647.Du;
using S641 = Phase641.Study;
using F5 = Phase641.F5;
using Rf = Phase643.Rf;

namespace Phase650;

public sealed record HType(string Label, string Su3, string SuL, Fr YAbs, int Triality, List<Fr[]> Vectors, int IrrepRealDim, bool ComplexType,
    int Mult, int Goldstone, string Components)
{
    public int Physical => Mult - Goldstone;
    public Fr[,] H1 = Mx.Zero(1), H2 = Mx.Zero(1), H3 = Mx.Zero(1), R0 = Mx.Zero(1);
    public bool HasR;
    public int[] Piv = Array.Empty<int>();
    public Fr[,] PivInv = Mx.Zero(1), B = Mx.Zero(1);

    /// <summary>Matrix of an operator that preserves the block, in the block basis (uses only the pivot rows).</summary>
    public Fr[,] Restrict(Func<int, int, Fr> entry)
    {
        int d = Vectors.Count, n = B.GetLength(0);
        var cb = new Fr[d, d];
        for (int r = 0; r < d; r++)
            for (int j = 0; j < d; j++)
            {
                var t = Fr.Zero;
                for (int k = 0; k < n; k++)
                {
                    if (B[k, j].IsZero) continue;
                    var e = entry(Piv[r], k);
                    if (!e.IsZero) t += e * B[k, j];
                }
                cb[r, j] = t;
            }
        return Alg.MatMul(PivInv, cb);
    }
}

/// <summary>Scalar sector: h-types of Lambda^5 at v0, the explicit phase641 family, the phase643 family.</summary>
public static class Sc
{
    public static List<HType> Types = new();
    public static Fr[,] H1 = Mx.Zero(1), H2 = Mx.Zero(1), H3 = Mx.Zero(1), R0 = Mx.Zero(1), HStable = Mx.Zero(1);
    public static bool BlocksInvariant, LinearityOk;
    public static int FormsOnSlice, FormsOnAll;

    private static int Dim3(string s) => int.Parse(s);

    public static void Init()
    {
        var v0 = Alg.ToFr(S641.V0);
        var basis = Enumerable.Range(0, F5.Dim).Select(k => Alg.Unit(F5.Dim, k)).ToList();
        var blocks = S641.Blocks(basis, S641.Apply);
        var comps = S641.Components;
        foreach (var b in blocks)
        {
            bool complex = b.Su3 is "3" or "6" || !b.YAbs.IsZero;
            if (!complex && b.SuL == "2") throw new InvalidOperationException("quaternionic type not handled");
            int d = Dim3(b.Su3) * Dim3(b.SuL) * (complex ? 2 : 1);
            var parts = new List<(int tri, List<Fr[]> sub)>();
            if (b.Su3 is "3" or "6" && !b.YAbs.IsZero)
            {
                var y6 = b.YAbs * Alg.Q(6);
                var split = S641.Split(b.Vectors, v => S641.Apply(S641.J6, S641.Apply(S641.Y10, v)).Select(x => -x).ToArray(),
                    Enumerable.Range(-3, 7).Select(n => Alg.Q(n) * y6));
                foreach (var grp in split.GroupBy(s => (((int)(s.val / y6).N % 3) + 3) % 3))
                    parts.Add((grp.Key, grp.SelectMany(g => g.sub).ToList()));
            }
            else parts.Add((0, b.Vectors));
            foreach (var (tri, sub) in parts)
            {
                if (sub.Count % d != 0) throw new InvalidOperationException($"block {b.Label} dimension {sub.Count} not a multiple of {d}");
                int gold = Mx.Rank(S641.OrbitV0.Select(o => sub.Select(u => Lx.Dot(u, o)).ToArray()).Where(r => r.Any(x => !x.IsZero)).DefaultIfEmpty(Alg.Zeros(sub.Count)));
                if (gold % d != 0) throw new InvalidOperationException("orbit part of a block is not a multiple of the irreducible dimension");
                var where = comps.Where(c => sub.Any(u => !S641.ProjNorm(c, u).IsZero)).Select(c => c.Name).ToList();
                string tag = tri == 0 ? "" : tri == 1 ? " [triality aligned with Y]" : " [triality opposite to Y]";
                Types.Add(new HType($"({b.Su3},{b.SuL})|Y|={b.YAbs}{tag}", b.Su3, b.SuL, b.YAbs, tri, sub, d, complex, sub.Count / d, gold / d, string.Join("+", where)));
            }
        }
        FormsOnSlice = Types.Sum(t => t.ComplexType ? t.Physical * t.Physical : t.Physical * (t.Physical + 1) / 2);
        FormsOnAll = Types.Sum(t => t.ComplexType ? t.Mult * t.Mult : t.Mult * (t.Mult + 1) / 2);

        // unit Hessians of the phase641 family on shell: H = s l1 H1 + s l2 H2 + m2 H3, mu2 = 32 s (l1 - l2)
        var one = Fr.One;
        H1 = S641.HessianOf(new Phase641.Couplings("u1", Alg.Q(32), one, Fr.Zero, Fr.Zero), S641.V0, one, S641.HF0);
        H2 = S641.HessianOf(new Phase641.Couplings("u2", Alg.Q(-32), Fr.Zero, one, Fr.Zero), S641.V0, one, S641.HF0);
        H3 = S641.HessianOf(new Phase641.Couplings("u3", Fr.Zero, Fr.Zero, Fr.Zero, one), S641.V0, one, S641.HF0);
        HStable = S641.HessianOf(S641.Points[0], S641.V0, one, S641.HF0);
        LinearityOk = Mx.Eq(HStable, Mx.Lin((Alg.Q(2), H1), (one, H2), (Alg.Q(64), H3)));
        // a second on-shell point with s != 1: s = 1/4, l1 = 3, l2 = 1/2, m2 = 5, mu2 = 32 s (l1 - l2) = 20
        var alt = S641.HessianOf(new Phase641.Couplings("alt", Alg.Q(20), Alg.Q(3), Alg.Q(1, 2), Alg.Q(5)), S641.V0, Alg.Q(1, 4), S641.HF0);
        LinearityOk &= Mx.Eq(alt, Mx.Lin((Alg.Q(3, 4), H1), (Alg.Q(1, 8), H2), (Alg.Q(5), H3)));
        LinearityOk &= S641.OrbitV0.All(o => Lx.MulVec(alt, o).All(x => x.IsZero));

        R0 = Mx.Zero(F5.Dim);
        for (int a = 0; a < Alg.NG; a++)
        {
            if (Alg.GenBlock[a] != 3) continue;
            var u = Alg.Act5L(Alg.Gen[a], S641.V0);
            for (int i = 0; i < F5.Dim; i++)
                if (u[i] != 0)
                    for (int j = 0; j < F5.Dim; j++)
                        if (u[j] != 0) R0[i, j] += Alg.Q(u[i] * u[j]) / Alg.GenNorm[a];
        }

        BlocksInvariant = true;
        foreach (var t in Types)
        {
            var b = Alg.Columns(t.Vectors);
            var bt = Alg.Transpose(b);
            var pinv = Alg.MatMul(Lx.Inverse(Alg.MatMul(bt, b)), bt);
            Fr[,] Restrict(Fr[,] x)
            {
                var xb = Alg.MatMul(x, b);
                var r = Alg.MatMul(pinv, xb);
                var back = Alg.MatMul(b, r);
                for (int i = 0; i < xb.GetLength(0); i++) for (int j = 0; j < xb.GetLength(1); j++) BlocksInvariant &= xb[i, j] == back[i, j];
                return r;
            }
            t.H1 = Restrict(H1); t.H2 = Restrict(H2); t.H3 = Restrict(H3); t.R0 = Restrict(R0);
            t.B = b;
            t.Piv = Mx.Rref(t.Vectors, F5.Dim).pivots.ToArray();
            var minor = new Fr[t.Vectors.Count, t.Vectors.Count];
            for (int r = 0; r < t.Piv.Length; r++) for (int j = 0; j < t.Vectors.Count; j++) minor[r, j] = b[t.Piv[r], j];
            t.PivInv = Lx.Inverse(minor);
            var chk = t.Restrict((i, j) => H2[i, j]);
            for (int i = 0; i < chk.GetLength(0); i++) for (int j = 0; j < chk.GetLength(1); j++) BlocksInvariant &= chk[i, j] == t.H2[i, j];
            t.HasR = false;
            foreach (var x in t.R0) if (!x.IsZero) { t.HasR = true; break; }
        }
    }

    private static Du[,] DuMul(Du[,] a, Du[,] b)
    {
        int n = a.GetLength(0);
        var r = new Du[n, n];
        Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            for (int j = 0; j < n; j++)
            {
                var t = Du.Zero;
                for (int k = 0; k < n; k++) t += a[i, k] * b[k, j];
                r[i, j] = t;
            }
        });
        return r;
    }

    /// <summary>
    /// Physical scalar mass-squared operator on a type block: S = H (1 + (s/f^2) R0), H = s l1 H1 + s l2 H2 + m2 H3.
    /// noMixing drops the (s/f^2) R0 factor (f -> infinity).
    /// </summary>
    public static Du[,] BlockOperator(HType t, Du[] p, bool noMixing)
    {
        int n = t.Vectors.Count;
        var s = p[Vec.Th5] * p[Vec.Th5];
        Du x1 = s * p[Vec.L1], x2 = s * p[Vec.L2], x3 = p[Vec.M2];
        var h = new Du[n, n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                var v = Du.Zero;
                if (!t.H1[i, j].IsZero) v += t.H1[i, j] * x1;
                if (!t.H2[i, j].IsZero) v += t.H2[i, j] * x2;
                if (!t.H3[i, j].IsZero) v += t.H3[i, j] * x3;
                h[i, j] = v;
            }
        if (noMixing || !t.HasR) return h;
        var r = s / p[Vec.F2];
        var g = new Du[n, n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                var v = i == j ? Du.One : Du.Zero;
                if (!t.R0[i, j].IsZero) v += t.R0[i, j] * r;
                g[i, j] = v;
            }
        return DuMul(h, g);
    }

    /// <summary>Power sums p_1..p_K of the nonzero eigenvalues of each type block (each eigenvalue counted once).</summary>
    public static Du[] PowerSums(HType t, Du[] p, bool noMixing)
    {
        int kmax = t.Physical;
        var res = new Du[kmax];
        if (kmax == 0) return res;
        var s = BlockOperator(t, p, noMixing);
        int n = s.GetLength(0);
        var cur = s;
        var norm = Alg.Q(1, t.IrrepRealDim);
        for (int k = 1; k <= kmax; k++)
        {
            if (k > 1) cur = DuMul(cur, s);
            var tr = Du.Zero;
            for (int i = 0; i < n; i++) tr += cur[i, i];
            res[k - 1] = norm * tr;
        }
        return res;
    }

    public static Du[] AllPowerSums(Du[] p, bool noMixing) => Types.SelectMany(t => PowerSums(t, p, noMixing)).ToArray();

    /// <summary>Monic polynomial with the given power sums (Newton identities); coefficients c[0..K], c[K] = 1.</summary>
    public static Fr[] CharPoly(Fr[] ps)
    {
        int k = ps.Length;
        var e = new Fr[k + 1];
        e[0] = Fr.One;
        for (int m = 1; m <= k; m++)
        {
            var t = Fr.Zero;
            for (int i = 1; i <= m; i++) t += (i % 2 == 1 ? Fr.One : -Fr.One) * e[m - i] * ps[i - 1];
            e[m] = t / Alg.Q(m);
        }
        var c = new Fr[k + 1];
        for (int m = 0; m <= k; m++) c[k - m] = (m % 2 == 0 ? Fr.One : -Fr.One) * e[m];
        return c;
    }

    private static Fr EvalPoly(Fr[] c, Fr x)
    {
        var t = Fr.Zero;
        for (int i = c.Length - 1; i >= 0; i--) t = t * x + c[i];
        return t;
    }

    private static List<BigInteger> Divisors(BigInteger n)
    {
        n = BigInteger.Abs(n);
        var list = new List<BigInteger>();
        if (n.IsZero || n > BigInteger.Pow(10, 12)) return list;
        for (BigInteger d = 1; d * d <= n; d++)
            if ((n % d).IsZero) { list.Add(d); if (d * d != n) list.Add(n / d); }
        return list;
    }

    /// <summary>Rational roots with multiplicity; null if the polynomial does not split over Q (or is too large to test).</summary>
    public static List<Fr>? RationalRoots(Fr[] poly)
    {
        var c = (Fr[])poly.Clone();
        var roots = new List<Fr>();
        while (c.Length > 1)
        {
            if (c[0].IsZero) { roots.Add(Fr.Zero); c = c.Skip(1).ToArray(); continue; }
            BigInteger l = BigInteger.One;
            foreach (var x in c) l = l / BigInteger.GreatestCommonDivisor(l, x.D) * x.D;
            var a0 = c[0].N * (l / c[0].D);
            var an = c[^1].N * (l / c[^1].D);
            Fr? found = null;
            foreach (var pn in Divisors(a0))
            {
                foreach (var qn in Divisors(an))
                {
                    foreach (int sign in new[] { 1, -1 })
                    {
                        var cand = Fr.Of(sign * pn, qn);
                        if (EvalPoly(c, cand).IsZero) { found = cand; break; }
                    }
                    if (found != null) break;
                }
                if (found != null) break;
            }
            if (found is not { } r) return null;
            roots.Add(r);
            // deflate
            var q = new Fr[c.Length - 1];
            var carry = Fr.Zero;
            for (int i = c.Length - 1; i >= 1; i--) { carry = c[i] + carry * r; q[i - 1] = carry; }
            c = q;
        }
        return roots.OrderBy(x => (double)x.N / (double)x.D).ToList();
    }

    // ---- enlarged family of K-invariant quartics: lower bound on the rank of (couplings -> scalar masses) ----
    public sealed record GeneralResult(int ExchangeForms, int Forms, bool AllRadial, bool AllGoldstone, int FormRank, int FormRankWW, int[] MassRanks, int Multiplets, int Parameters, List<string> FormNames);

    /// <summary>
    /// Quartics Q_abcd(w) = Re tr(A(P_a w) A(P_b w)^dagger A(P_c w) A(P_d w)^dagger) with component projectors P_a
    /// (at least two slots on W), plus the 7 quadratic invariants other than the W norm. On-shell Hessian contribution
    /// of a quartic: Hess Q(v0) - (4 Q(v0)/|v0|^2) P_W. Returns the rank of the span of these Hessians in the space of
    /// h-invariant forms, and the Jacobian rank of the multiplet masses at random base points of the enlarged family.
    /// </summary>
    public static GeneralResult GeneralPotentialRank(int basePoints, ulong seed)
    {
        var comps = S641.Components;
        int nc = comps.Count, wIdx = comps.FindIndex(c => c.Name == "W");
        var types = Types.Where(t => t.Physical > 0).ToList();
        // integer projectors 2 P_c
        var proj2 = new long[nc][,];
        for (int c = 0; c < nc; c++)
        {
            var m = new long[F5.Dim, F5.Dim];
            foreach (var b in comps[c].Basis)
            {
                long n2 = F5.Dot(b, b);
                if (2 % n2 != 0) throw new InvalidOperationException("unexpected basis norm");
                long f = 2 / n2;
                for (int i = 0; i < F5.Dim; i++) if (b[i] != 0) for (int j = 0; j < F5.Dim; j++) if (b[j] != 0) m[i, j] += f * b[i] * b[j];
            }
            proj2[c] = m;
        }
        // the 12 K-equivariant endomorphisms of Lambda^5 (integer multiples): projectors, the complex structure
        // star_6 on W and CL, and the Hodge-star intertwiners A1 <-> A5, B2 <-> B4
        var maps = new List<(string name, string cls, long[,] m)>();
        long[,] Compose(Func<long[], long[]> f, long[,] p)
        {
            var r = new long[F5.Dim, F5.Dim];
            for (int i = 0; i < F5.Dim; i++)
            {
                var col = new long[F5.Dim];
                for (int j = 0; j < F5.Dim; j++) col[j] = p[j, i];
                var img = f(col);
                for (int j = 0; j < F5.Dim; j++) r[j, i] = img[j];
            }
            return r;
        }
        int Ci(string n) => comps.FindIndex(c => c.Name == n);
        maps.Add(("W", "W", proj2[Ci("W")])); maps.Add(("IW", "W", Compose(F5.Star6, proj2[Ci("W")])));
        maps.Add(("CL", "CL", proj2[Ci("CL")])); maps.Add(("ICL", "CL", Compose(F5.Star6, proj2[Ci("CL")])));
        maps.Add(("A1", "A", proj2[Ci("A1")])); maps.Add(("A5", "A", proj2[Ci("A5")]));
        maps.Add(("*A1", "A", Compose(F5.Star10, proj2[Ci("A1")]))); maps.Add(("*A5", "A", Compose(F5.Star10, proj2[Ci("A5")])));
        maps.Add(("B2", "B", proj2[Ci("B2")])); maps.Add(("B4", "B", proj2[Ci("B4")]));
        maps.Add(("*B2", "B", Compose(F5.Star10, proj2[Ci("B2")]))); maps.Add(("*B4", "B", Compose(F5.Star10, proj2[Ci("B4")])));
        var slots = new Phase641.CM[maps.Count][];
        for (int c = 0; c < maps.Count; c++)
        {
            slots[c] = new Phase641.CM[F5.Dim];
            for (int i = 0; i < F5.Dim; i++)
            {
                var col = new long[F5.Dim];
                for (int j = 0; j < F5.Dim; j++) col[j] = maps[c].m[j, i];
                slots[c][i] = Phase641.CM.Combo(col, S641.SpA);
            }
        }
        var seen = new HashSet<string>();
        var patterns = new List<int[]>();
        int nm = maps.Count;
        for (int a = 0; a < nm; a++) for (int b = 0; b < nm; b++) for (int c = 0; c < nm; c++) for (int d = 0; d < nm; d++)
        {
            var p = new[] { a, b, c, d };
            var others = p.Where(x => maps[x].cls != "W").Select(x => maps[x].cls).ToList();
            bool ok = others.Count == 2 && others[0] == others[1] || others.Count == 1 && others[0] == "A";
            if (!ok) continue;
            var variants = new[] { new[] { a, b, c, d }, new[] { c, d, a, b }, new[] { d, c, b, a }, new[] { b, a, d, c } };
            string key = variants.Select(v => string.Join(",", v)).Min()!;
            if (seen.Add(key)) patterns.Add(p);
        }
        var formNames = new List<string>();
        var restricted = new List<Fr[][,]>();   // per parameter: per type restricted matrix
        bool allRadial = true, allGold = true;
        var orbitL = S641.OrbitV0.Select(S641.ToLong).ToList();
        var pwOrbit = S641.OrbitV0.Select(o => Lx.MulVec(S641.PW, o)).ToList();
        long q0 = F5.Dot(S641.V0, S641.V0);
        foreach (var p in patterns)
        {
            var form = new Phase641.QuarticForm(string.Join(".", p.Select(x => maps[x].name)), slots[p[0]], slots[p[1]], slots[p[2]], slots[p[3]]);
            long val = form.Eval(S641.V0);
            var grad = form.Gradient(S641.V0);
            bool radial = true;
            for (int i = 0; i < F5.Dim; i++) radial &= q0 * grad[i] == 4 * val * S641.V0[i];
            var hess = form.Hessian(S641.V0);
            bool zero = true;
            foreach (var x in hess) if (x != 0) { zero = false; break; }
            if (zero && val == 0) continue;
            var shift = Alg.Q(4 * val, q0);
            Fr Entry(int i, int j) => Alg.Q(hess[i, j]) - shift * S641.PW[i, j];
            bool gold = true;
            for (int oi = 0; oi < orbitL.Count && gold; oi++)
                for (int i = 0; i < F5.Dim && gold; i++)
                {
                    long t = 0;
                    for (int j = 0; j < F5.Dim; j++) t += hess[i, j] * orbitL[oi][j];
                    gold &= Alg.Q(t) == shift * pwOrbit[oi][i];
                }
            allRadial &= radial; allGold &= gold;
            restricted.Add(types.Select(t => t.Restrict(Entry)).ToArray());
            formNames.Add(form.Name);
        }
        // the 7 quartic invariants on W of phase641 (complete basis there), transported to Lambda^5 coordinates
        var wb = S641.W.Basis;
        foreach (var f in S641.WBasisForms)
        {
            long val = f.Eval(S641.X0);
            var hw = f.Hessian(S641.X0);
            var cw = new Fr[60, 60];
            for (int m = 0; m < 60; m++) for (int n = 0; n < 60; n++) cw[m, n] = Alg.Q(hw[m, n]) - (m == n ? Alg.Q(val, 2) : Fr.Zero);
            var full = Mx.Zero(F5.Dim);
            for (int m = 0; m < 60; m++)
                for (int n = 0; n < 60; n++)
                {
                    if (cw[m, n].IsZero) continue;
                    var c4 = cw[m, n] / Alg.Q(4);
                    for (int i = 0; i < F5.Dim; i++) if (wb[m][i] != 0) for (int j = 0; j < F5.Dim; j++) if (wb[n][j] != 0) full[i, j] += c4 * Alg.Q(wb[m][i] * wb[n][j]);
                }
            foreach (var o in S641.OrbitV0) allGold &= Lx.MulVec(full, o).All(x => x.IsZero);
            restricted.Add(types.Select(t => t.Restrict((i, j) => full[i, j])).ToArray());
            formNames.Add("W:" + f.Name);
        }
        // moment-map and exchange quartics: sum_a <w_W, X_a I w_W><E w, X_a E' w> and
        // sum_ab <X_a w_W, X_b w_W><X_a E w, X_b E' w>, a, b over a simple factor of k (or one over so(6), one over su(2)_R).
        // For E, E' outside the W class their value and gradient vanish at v0 and the Hessian is E^T Omega E' + transpose with
        // Omega = rho(xi_F) (moment map) or sum_ab G_ab rho_a^T rho_b (G = vector mass form of v0).
        int exchangeForms = 0;
        {
            var v0 = Alg.ToFr(S641.V0);
            var iv0 = Alg.ToFr(F5.Star6(S641.V0));
            int[] so6 = Enumerable.Range(0, Alg.NG).Where(a => Alg.GenBlock[a] == 0).ToArray();
            int[] suR = Enumerable.Range(0, Alg.NG).Where(a => Alg.GenBlock[a] == 2).ToArray();
            var xv = Alg.Gen.Select(g => Alg.Act5(g, v0)).ToArray();
            Fr[,] OpMatrix(Func<Fr[], Fr[]> op)
            {
                var m = new Fr[F5.Dim, F5.Dim];
                for (int j = 0; j < F5.Dim; j++)
                {
                    var img = op(Alg.Unit(F5.Dim, j));
                    for (int i = 0; i < F5.Dim; i++) m[i, j] = img[i];
                }
                return m;
            }
            Fr[,] Moment(int[] fac)
            {
                var xi = Mx.Zero(10);
                foreach (int a in fac) xi = Mx.Add(xi, Mx.Scale(Lx.Dot(v0, Alg.Act5(Alg.Gen[a], iv0)) / Alg.GenNorm[a], Alg.Gen[a]));
                return OpMatrix(u => Alg.Act5(xi, u));
            }
            Fr[,] Exchange(int[] f1, int[] f2)
            {
                // Omega u = - sum_b rho(Y_b) rho(X_b) u, Y_b = sum_a G_ab X_a / (n_a n_b)
                var ys = f2.Select(b =>
                {
                    var y = Mx.Zero(10);
                    foreach (int a in f1)
                    {
                        var g = Lx.Dot(xv[a], xv[b]);
                        if (!g.IsZero) y = Mx.Add(y, Mx.Scale(g / (Alg.GenNorm[a] * Alg.GenNorm[b]), Alg.Gen[a]));
                    }
                    return y;
                }).ToArray();
                return OpMatrix(u =>
                {
                    var r = Alg.Zeros(F5.Dim);
                    for (int k = 0; k < f2.Length; k++)
                    {
                        if (Mx.IsZero(ys[k])) continue;
                        var t = Alg.Act5(ys[k], Alg.Act5(Alg.Gen[f2[k]], u));
                        for (int i = 0; i < F5.Dim; i++) r[i] -= t[i];
                    }
                    return r;
                });
            }
            var omegas = new List<(string name, Fr[,] m)>
            {
                ("moment so(6)", Moment(so6)), ("moment su(2)_R", Moment(suR)),
                ("exchange so(6) so(6)", Exchange(so6, so6)), ("exchange su(2)_R su(2)_R", Exchange(suR, suR)), ("exchange so(6) su(2)_R", Exchange(so6, suR)),
            };
            foreach (var (oname, om) in omegas)
                for (int al = 0; al < maps.Count; al++)
                    for (int be = 0; be < maps.Count; be++)
                    {
                        if (maps[al].cls == "W" || maps[al].cls != maps[be].cls) continue;
                        // M = E_al^T Omega E_be + transpose
                        var t1 = new Fr[F5.Dim, F5.Dim];
                        for (int i = 0; i < F5.Dim; i++) for (int j = 0; j < F5.Dim; j++) t1[i, j] = Fr.Zero;
                        var eb = maps[be].m; var ea = maps[al].m;
                        for (int k = 0; k < F5.Dim; k++)
                            for (int j = 0; j < F5.Dim; j++)
                            {
                                if (eb[k, j] == 0) continue;
                                var c = Alg.Q(eb[k, j]);
                                for (int i = 0; i < F5.Dim; i++) if (!om[i, k].IsZero) t1[i, j] += om[i, k] * c;
                            }
                        var mm = new Fr[F5.Dim, F5.Dim];
                        for (int i = 0; i < F5.Dim; i++) for (int j = 0; j < F5.Dim; j++) mm[i, j] = Fr.Zero;
                        for (int k = 0; k < F5.Dim; k++)
                            for (int i = 0; i < F5.Dim; i++)
                            {
                                if (ea[k, i] == 0) continue;
                                var c = Alg.Q(ea[k, i]);
                                for (int j = 0; j < F5.Dim; j++) if (!t1[k, j].IsZero) mm[i, j] += c * t1[k, j];
                            }
                        bool any = false;
                        var symm = new Fr[F5.Dim, F5.Dim];
                        for (int i = 0; i < F5.Dim; i++) for (int j = 0; j < F5.Dim; j++) { symm[i, j] = mm[i, j] + mm[j, i]; any |= !symm[i, j].IsZero; }
                        if (!any) continue;
                        foreach (var o in S641.OrbitV0) allGold &= Lx.MulVec(symm, o).All(x => x.IsZero);
                        // block preservation on one column per type
                        foreach (var t in types)
                        {
                            var col = t.Vectors[0];
                            var img = Lx.MulVec(symm, col);
                            allGold &= Mx.Rank(t.Vectors.Append(img)) == t.Vectors.Count;
                        }
                        restricted.Add(types.Select(t => t.Restrict((i, j) => symm[i, j])).ToArray());
                        formNames.Add($"{oname}: {maps[al].name},{maps[be].name}");
                        exchangeForms++;
                    }
        }
        int nQuartic = restricted.Count;
        // quadratic invariants other than the W norm: norms of A1, A5, B2, B4, CL and the cross forms A1-A5, B2-B4 (via the Hodge star)
        for (int c = 0; c < nc; c++)
        {
            if (c == wIdx) continue;
            var pc = proj2[c];
            restricted.Add(types.Select(t => t.Restrict((i, j) => Alg.Q(pc[i, j]))).ToArray());
            formNames.Add("norm " + comps[c].Name);
        }
        foreach (var (x, y) in new[] { ("A1", "A5"), ("B2", "B4") })
        {
            int cx = comps.FindIndex(c => c.Name == x), cy = comps.FindIndex(c => c.Name == y);
            // b(u, v) = <P_x u, * P_y v> + <P_x v, * P_y u>
            var m = new long[F5.Dim, F5.Dim];
            var starPy = new long[F5.Dim][];
            for (int j = 0; j < F5.Dim; j++)
            {
                var col = new long[F5.Dim];
                for (int k = 0; k < F5.Dim; k++) col[k] = proj2[cy][k, j];
                starPy[j] = F5.Star10(col);
            }
            for (int i = 0; i < F5.Dim; i++)
                for (int j = 0; j < F5.Dim; j++)
                {
                    long t = 0;
                    for (int k = 0; k < F5.Dim; k++) if (proj2[cx][k, i] != 0) t += proj2[cx][k, i] * starPy[j][k];
                    m[i, j] += t; m[j, i] += t;
                }
            bool nonzero = false;
            foreach (var v in m) if (v != 0) { nonzero = true; break; }
            if (!nonzero) throw new InvalidOperationException("cross quadratic form vanishes");
            restricted.Add(types.Select(t => t.Restrict((i, j) => Alg.Q(m[i, j]))).ToArray());
            formNames.Add($"cross {x}-{y}");
        }
        int np = restricted.Count;
        // span of the forms
        Fr[] Flat(Fr[][,] r, Func<HType, bool> pick) => r.Zip(types).Where(z => pick(z.Second)).SelectMany(z => z.First.Cast<Fr>()).ToArray();
        int formRank = Phase647.Lin.Rank(restricted.Select(r => Flat(r, _ => true)));
        int formRankWW = Phase647.Lin.Rank(restricted.Take(nQuartic).Select(r => Flat(r, t => t.Components == "W")));
        // Jacobian of the multiplet masses at random base points
        var rng = new Phase647.Rng(seed);
        var ranks = new int[basePoints];
        int nMult = types.Sum(t => t.Physical);
        for (int bp = 0; bp < basePoints; bp++)
        {
            var theta = Enumerable.Range(0, np).Select(_ => rng.Rational()).ToArray();
            var rows = new List<Fr[]>();
            for (int ti = 0; ti < types.Count; ti++)
            {
                var t = types[ti];
                int d = t.Vectors.Count;
                var sMat = Mx.Zero(d);
                for (int a = 0; a < np; a++) sMat = Mx.Add(sMat, Mx.Scale(theta[a], restricted[a][ti]));
                var pow = Mx.Id(d);
                for (int k = 1; k <= t.Physical; k++)
                {
                    var row = new Fr[np];
                    for (int a = 0; a < np; a++) row[a] = Alg.Q(k, t.IrrepRealDim) * Lx.TrMul(pow, restricted[a][ti]);
                    rows.Add(row);
                    if (k < t.Physical) pow = Mx.Mul(pow, sMat);
                }
            }
            ranks[bp] = Phase647.Lin.Rank(rows);
        }
        return new GeneralResult(exchangeForms, nQuartic, allRadial, allGold, formRank, formRankWW, ranks, nMult, np, formNames);
    }

    /// <summary>
    /// Hessian of the phase643 explicit family at (v0; phi1[, phi2]) and the k-orbit directions.
    /// V = V641(w) + m6 sum|phi_i on R^6|^2 + lam[(|phi1|^2-a0)^2 + (|phi2|^2-b0)^2 + 2(phi1.phi2-c0)^2]
    ///     + kappa (q(w)-16)(|phi1|^2+|phi2|^2-a0-b0) + tau |i_phi1 i_phi2 w|^2, phase641 part at the stable point.
    /// </summary>
    public static (Fr[,] h, List<Fr[]> orbit) Family643(Fr[][] phis, Fr lam, Fr kappa, Fr m6, Fr tau)
    {
        int nPhi = phis.Length;
        int n = 252 + 10 * nPhi;
        var v0 = Alg.ToFr(S641.V0);
        var h = Mx.Zero(n);
        for (int i = 0; i < 252; i++) for (int j = 0; j < 252; j++) h[i, j] = HStable[i, j];
        Fr[] Embed(int slot, Fr[] v) { var r = Alg.Zeros(n); for (int a = 0; a < 10; a++) r[252 + 10 * slot + a] = v[a]; return r; }
        void AddOuter(Fr c, Fr[] u, Fr[] v)
        {
            for (int i = 0; i < n; i++)
            {
                if (u[i].IsZero) continue;
                for (int j = 0; j < n; j++) if (!v[j].IsZero) h[i, j] += c * u[i] * v[j];
            }
        }
        for (int s = 0; s < nPhi; s++) for (int a = 0; a < 6; a++) h[252 + 10 * s + a, 252 + 10 * s + a] += Alg.Q(2) * m6;
        var g = phis.Select((p, s) => Embed(s, p.Select(z => Alg.Q(2) * z).ToArray())).ToList();
        foreach (var gi in g) AddOuter(Alg.Q(2) * lam, gi, gi);
        if (nPhi == 2)
        {
            var g3 = Embed(0, phis[1]);
            var e = Embed(1, phis[0]);
            for (int i = 0; i < n; i++) g3[i] += e[i];
            AddOuter(Alg.Q(4) * lam, g3, g3);
        }
        var gq = Alg.Zeros(n);
        for (int i = 0; i < 252; i++) gq[i] = Alg.Q(2) * v0[i];
        var gs = Alg.Zeros(n);
        foreach (var gi in g) for (int i = 0; i < n; i++) gs[i] += gi[i];
        AddOuter(kappa, gq, gs);
        AddOuter(kappa, gs, gq);
        if (nPhi == 2 && !tau.IsZero)
        {
            var v0d = Rf.FromVec5(v0);
            if (Rf.Contract(phis[0], Rf.Contract(phis[1], v0d)).Count != 0) throw new InvalidOperationException("doublets not aligned: G has a nonzero gradient");
            var cols = new Dictionary<int, Fr>[n];
            var c2v = Rf.Contract(phis[1], v0d);
            for (int i = 0; i < 252; i++)
                cols[i] = Rf.Contract(phis[0], Rf.Contract(phis[1], new Dictionary<int, Fr> { [Rf.Masks5[i]] = Fr.One }));
            for (int a = 0; a < 10; a++)
            {
                var ea = Alg.Unit(10, a);
                cols[252 + a] = Rf.Contract(ea, c2v);
                cols[262 + a] = Rf.Contract(phis[0], Rf.Contract(ea, v0d));
            }
            var nzc = Enumerable.Range(0, n).Where(i => cols[i].Count > 0).ToArray();
            foreach (int i in nzc) foreach (int j in nzc) h[i, j] += Alg.Q(2) * tau * Rf.Dot(cols[i], cols[j]);
        }
        var orbit = S641.KBasis.Select(k =>
        {
            var r = Alg.Zeros(n);
            var w = S641.Apply(k.M, v0);
            for (int i = 0; i < 252; i++) r[i] = w[i];
            for (int s = 0; s < nPhi; s++) { var pv = Lx.MulVec(k.M, phis[s]); for (int a = 0; a < 10; a++) r[252 + 10 * s + a] = pv[a]; }
            return r;
        }).ToList();
        return (h, orbit);
    }
}
