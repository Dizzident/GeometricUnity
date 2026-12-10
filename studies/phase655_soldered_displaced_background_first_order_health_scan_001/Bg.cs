using Phase632;
using Phase633;
using Phase654;
using TwoForm = System.Collections.Generic.Dictionary<(int Pair, int Blade), Phase633.Fr>;
using Vec = System.Collections.Generic.Dictionary<(int J, int Blade), Phase633.Fr>;

namespace Phase655;

/// <summary>
/// Trilinear machinery of the cubic term of draft eq. 9.4 on the soldered branch: algebra-valued one-forms on X with
/// frame components T_a^J (a = tangent form index 0..3, J = blade of the real basis f_J of u(64,64)), the graded
/// bracket [Y ^ Z]_{mu nu} = [Y_mu, Z_nu] - [Y_nu, Z_mu] (so [T,T]_{mu nu} = 2 [T_mu, T_nu]), the 20 base operators
/// (tangent output legs) and the pairing (metric on the form leg) x (-Re Tr on the algebra).
/// </summary>
public sealed class Tri(Geo g, Ops ops, Solder s)
{
    public readonly Geo G = g; public readonly Ops Ops = ops; public readonly Solder S = s;
    public long ImaginaryBrackets, HessianLeaks;

    /// <summary>Real coefficient c with [f_I, f_J] = c f_(I xor J) (Clifford commutator in the real basis).</summary>
    public int Br(int bi, int bj)
    {
        int c = G.BladeSign(bi, bj) - G.BladeSign(bj, bi);
        if (c == 0) return 0;
        int n = (Geo.PhaseIsI(Geo.Deg(bi)) ? 1 : 0) + (Geo.PhaseIsI(Geo.Deg(bj)) ? 1 : 0) - (Geo.PhaseIsI(Geo.Deg(bi ^ bj)) ? 1 : 0);
        if ((n & 1) != 0) { Interlocked.Increment(ref ImaginaryBrackets); return 0; }
        return n == 2 ? -c : c;
    }

    public int Gd(int j, int blade) => G.Sigma(Solder.TAx[j]) * Phase636.ShiabBuilder.AdSign(G, blade);

    public static void Acc<TK>(Dictionary<TK, Fr> d, TK k, Fr v) where TK : notnull
    {
        if (v.IsZero) return;
        var cur = d.TryGetValue(k, out var c) ? c + v : v;
        if (cur.IsZero) d.Remove(k); else d[k] = cur;
    }

    public TwoForm Wedge(Vec y, Vec z)
    {
        var w = new TwoForm();
        foreach (var ((mu, bi), yv) in y)
            foreach (var ((nu, bj), zv) in z)
            {
                if (mu == nu) continue;
                int c = Br(bi, bj);
                if (c == 0) continue;
                int pair = G.PairIdx[Solder.TAx[mu], Solder.TAx[nu]];
                Acc(w, (pair, bi ^ bj), (Fr)(mu < nu ? c : -c) * yv * zv);
            }
        return w;
    }

    /// <summary>Base operator op on a two-form (tangent pairs), tangent output legs only.</summary>
    public Vec Apply(int op, TwoForm w)
    {
        var r = new Vec();
        foreach (var ((pair, blade), v) in w)
            for (int jo = 0; jo < 4; jo++)
            {
                int c = Ops.Comp2(op, pair, blade, Solder.TAx[jo], out int ob);
                if (c != 0) Acc(r, (jo, ob), v * Ex.F(c, 2));
            }
        return r;
    }

    public Fr Pair(Vec x, Vec y)
    {
        Fr sum = Fr.Zero;
        var (a, b) = x.Count <= y.Count ? (x, y) : (y, x);
        foreach (var (k, v) in a) if (b.TryGetValue(k, out var w)) sum += (Fr)Gd(k.J, k.Blade) * v * w;
        return sum;
    }

    /// <summary>Induced curvature two-form of a constant-curvature metric with K = 1: R_{ab mu nu} = eta_{a mu} eta_{b nu} - eta_{a nu} eta_{b mu}.</summary>
    public TwoForm UnitCurvature(bool tangentOnly = false, bool normalOnly = false)
    {
        var w = new TwoForm();
        for (int mu = 0; mu < 4; mu++)
            for (int nu = mu + 1; nu < 4; nu++)
            {
                var m = Mx.Scale((Fr)(Solder.Eta[mu] * Solder.Eta[nu]), Solder.Generator(mu, nu));
                int pair = G.PairIdx[Solder.TAx[mu], Solder.TAx[nu]];
                foreach (var (blade, coef) in S.Clifford(S.M14(m)))
                {
                    bool tangent = (blade & ~TangentMask) == 0;
                    if ((tangentOnly && !tangent) || (normalOnly && tangent)) continue;
                    Acc(w, (pair, blade), coef);
                }
            }
        return w;
    }

    public static readonly int TangentMask = Solder.TAx.Aggregate(0, (a, t) => a | (1 << t));

    /// <summary>Per base operator: Phi_op(X; Y, Z) = &lt; X, O_op([Y ^ Z]) &gt;.</summary>
    public Fr[] Phi(Vec x, Vec y, Vec z)
    {
        var w = Wedge(y, z);
        var r = new Fr[Ops.NOps];
        for (int op = 0; op < Ops.NOps; op++) r[op] = Pair(x, Apply(op, w));
        return r;
    }

    /// <summary>Per base operator: &lt; X, O_op(F) &gt; for a two-form F.</summary>
    public Fr[] PairOp(Vec x, TwoForm f)
    {
        var r = new Fr[Ops.NOps];
        for (int op = 0; op < Ops.NOps; op++) r[op] = Pair(x, Apply(op, f));
        return r;
    }

    /// <summary>W_op(pair, K) = &lt; T0, O_op(theta^pair (x) f_K) &gt; for all tangent pairs and the given blades.</summary>
    public Dictionary<(int Pair, int Blade), Fr>[] Adjoint(Vec t0, IEnumerable<int> blades)
    {
        var res = new Dictionary<(int, int), Fr>[Ops.NOps];
        for (int op = 0; op < Ops.NOps; op++) res[op] = [];
        var forms = t0.Keys.Select(k => k.J).Distinct().ToArray();
        foreach (int blade in blades)
            for (int mu = 0; mu < 4; mu++)
                for (int nu = mu + 1; nu < 4; nu++)
                {
                    int pair = G.PairIdx[Solder.TAx[mu], Solder.TAx[nu]];
                    for (int op = 0; op < Ops.NOps; op++)
                        foreach (int jo in forms)
                        {
                            int c = Ops.Comp2(op, pair, blade, Solder.TAx[jo], out int ob);
                            if (c == 0 || !t0.TryGetValue((jo, ob), out var tv)) continue;
                            Acc(res[op], (pair, blade), tv * Ex.F(c, 2) * (Fr)Gd(jo, ob));
                        }
                }
        return res;
    }

    /// <summary>
    /// Full-space gradient of the cubic term V(T) = (1/3) Phi(T;T,T) at T0, per base operator, as a covector
    /// (component = dV[t_k] on the basis one-form t_k): (1/3)[Phi(t;T0,T0) + 2 Phi(T0;T0,t)].
    /// </summary>
    public Vec[] CubicGradient(Vec t0, IEnumerable<int> allBlades)
    {
        var res = new Vec[Ops.NOps];
        var w00 = Wedge(t0, t0);
        var adj = Adjoint(t0, allBlades);
        var third = Ex.F(1, 3);
        for (int op = 0; op < Ops.NOps; op++)
        {
            var r = new Vec();
            foreach (var (k, v) in Apply(op, w00)) Acc(r, k, third * v * (Fr)Gd(k.J, k.Blade));
            foreach (var ((pair, kb), wv) in adj[op])
            {
                int a = Array.IndexOf(Solder.TAx, G.PairA[pair]), b = Array.IndexOf(Solder.TAx, G.PairB[pair]);
                foreach (var ((mu, bi), yv) in t0)
                {
                    // [T0 ^ t]_{ab} = [T0_a, t_b] - [T0_b, t_a]
                    int bj = bi ^ kb;
                    int c = Br(bi, bj);
                    if (c == 0) continue;
                    if (mu == a) Acc(r, (b, bj), (Fr)2 * third * wv * yv * (Fr)c);
                    else if (mu == b) Acc(r, (a, bj), -(Fr)2 * third * wv * yv * (Fr)c);
                }
            }
            res[op] = r;
        }
        return res;
    }

    /// <summary>
    /// Hessian of V(T) = (1/3) Phi(T;T,T) at T0 on the basis of a GuSpace, per base operator:
    /// M_ij = (2/3)[Phi(T0;t_i,t_j) + Phi(t_i;T0,t_j) + Phi(t_j;T0,t_i)].
    /// </summary>
    public Fr[][,] CubicHessian(GuSpace sp, Vec t0)
    {
        int n = sp.NT;
        var blades = sp.Basis.Select(b => b.Blade).Distinct().ToArray();
        var prod = new HashSet<int>();
        foreach (int a in blades) foreach (int b in blades) prod.Add(a ^ b);
        var adj = Adjoint(t0, prod);
        var res = new Fr[Ops.NOps][,];
        var nmat = new Fr[Ops.NOps][,];
        for (int op = 0; op < Ops.NOps; op++)
        {
            res[op] = new Fr[n, n]; nmat[op] = new Fr[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { res[op][i, j] = Fr.Zero; nmat[op][i, j] = Fr.Zero; }
        }
        for (int j = 0; j < n; j++)
        {
            var tj = new Vec { [sp.Basis[j]] = Fr.One };
            var z = Wedge(t0, tj);
            if (z.Count == 0) continue;
            for (int op = 0; op < Ops.NOps; op++)
                foreach (var (k, v) in Apply(op, z))
                {
                    if (sp.Index.TryGetValue(k.J * G.Dim + k.Blade, out int i)) nmat[op][i, j] += v * (Fr)sp.GDiag[i];
                    else Interlocked.Increment(ref HessianLeaks);
                }
        }
        var twoThirds = Ex.F(2, 3);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                var (mu, bi) = sp.Basis[i]; var (nu, bj) = sp.Basis[j];
                int c = mu == nu ? 0 : Br(bi, bj);
                int pair = mu == nu ? 0 : G.PairIdx[Solder.TAx[mu], Solder.TAx[nu]];
                for (int op = 0; op < Ops.NOps; op++)
                {
                    Fr sv = Fr.Zero;
                    if (c != 0 && adj[op].TryGetValue((pair, bi ^ bj), out var wv)) sv = (Fr)(mu < nu ? c : -c) * wv;
                    res[op][i, j] = twoThirds * (sv + nmat[op][i, j] + nmat[op][j, i]);
                }
            }
        return res;
    }

    /// <summary>Number of Lorentz-invariant algebra-valued one-forms, by algebra degree, from weight multiplicities (exact).</summary>
    public static long[] InvariantCountByDegree(int normalCount = 10)
    {
        // so(1,3)_C = sl2 + sl2, weights in doubled units. V: (+-1, +-1). Sym^2_0 V = (1,1): (a,b), a,b in {-2,0,2}. Trace: (0,0).
        var vw = new List<(int, int)> { (1, 1), (1, -1), (-1, 1), (-1, -1) };
        var nw = new List<(int, int)>();
        foreach (int a in new[] { -2, 0, 2 }) foreach (int b in new[] { -2, 0, 2 }) nw.Add((a, b));
        if (normalCount == 10) nw.Add((0, 0));
        var all = vw.Concat(nw).ToList();
        int nAx = all.Count;
        // generating function prod (1 + t x^w): dictionary (deg, w1, w2) -> count
        var gf = new Dictionary<(int, int, int), long> { [(0, 0, 0)] = 1 };
        foreach (var (w1, w2) in all)
        {
            var next = new Dictionary<(int, int, int), long>(gf);
            foreach (var ((d, a, b), cnt) in gf) next[(d + 1, a + w1, b + w2)] = next.GetValueOrDefault((d + 1, a + w1, b + w2)) + cnt;
            gf = next;
        }
        var res = new long[nAx + 1];
        for (int d = 0; d <= nAx; d++)
        {
            long N(int a, int b)
            {
                long sum = 0;
                foreach (var (w1, w2) in vw) sum += gf.GetValueOrDefault((d, a - w1, b - w2));
                return sum;
            }
            res[d] = N(0, 0) - N(2, 0) - N(0, 2) + N(2, 2);
        }
        return res;
    }
}
