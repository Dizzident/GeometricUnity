using Phase633;
using Phase654;

namespace Phase659;

/// <summary>Exact invariant counting and invariance tests for question 1.</summary>
public static class Q1
{
    private static readonly int[] Eta = Layout.Eta;

    public static Fr[,] Inv(Fr[,] m)
    {
        int n = m.GetLength(0);
        var rows = new List<Fr[]>();
        for (int i = 0; i < n; i++)
        {
            var r = new Fr[2 * n];
            for (int j = 0; j < n; j++) { r[j] = m[i, j]; r[n + j] = i == j ? Fr.One : Fr.Zero; }
            rows.Add(r);
        }
        var (red, piv) = Mx.Rref(rows, 2 * n);
        if (red.Count != n || piv.Count != n || piv[n - 1] != n - 1) throw new InvalidOperationException("singular");
        var inv = new Fr[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) inv[i, j] = red[i][n + j];
        return inv;
    }

    /// <summary>Lorentz generator (mixed indices) from the antisymmetric pair (a,b): G^i_j = A^{ik} eta_kj.</summary>
    public static Fr[,] Gen(int a, int b)
    {
        var g = Mx.Zero(4);
        g[a, b] = (Fr)Eta[b]; g[b, a] = -(Fr)Eta[a];
        return g;
    }

    /// <summary>Rational Lorentz transformation by the Cayley transform of a rational generator.</summary>
    public static Fr[,] Cayley(Fr[] c)
    {
        var a = Mx.Zero(4);
        for (int k = 0; k < 6; k++) a = Mx.Add(a, Mx.Scale(c[k], Gen(Layout.Pairs[k].I, Layout.Pairs[k].J)));
        return Mx.Mul(Inv(Mx.Sub(Mx.Id(4), a)), Mx.Add(Mx.Id(4), a));
    }

    public static bool IsLorentz(Fr[,] l)
    {
        var eta = Mx.Diag(1, -1, -1, -1);
        return Mx.Eq(Mx.Mul(Mx.T(l), Mx.Mul(eta, l)), eta);
    }

    // ---- representations ----------------------------------------------------------------------------------

    /// <summary>Factor kinds: 'V' vector (4), 'S' spatial vector (3; rotations only), 'L' antisymmetric pair (6).</summary>
    public static Fr[,] FactorRep(char kind, Fr[,] g)
    {
        switch (kind)
        {
            case 'V': return g;
            case 'S':
                {
                    var m = Mx.Zero(3);
                    for (int i = 1; i <= 3; i++) for (int j = 1; j <= 3; j++) m[i - 1, j - 1] = g[i, j];
                    return m;
                }
            default:
                {
                    var m = Mx.Zero(6);
                    for (int c = 0; c < 6; c++)
                    {
                        var (i, j) = Layout.Pairs[c];
                        // (rho A)^{ab} = G^a_k A^{kb} + G^b_k A^{ak} on the basis tensor A = e_i ^ e_j
                        for (int a = 0; a < 4; a++)
                        {
                            if (!g[a, i].IsZero && a != j) { m[Layout.PairIdx[a, j], c] += (a < j ? Fr.One : -Fr.One) * g[a, i]; }
                            if (!g[a, j].IsZero && a != i) { m[Layout.PairIdx[i, a], c] += (i < a ? Fr.One : -Fr.One) * g[a, j]; }
                        }
                    }
                    return m;
                }
        }
    }

    public static int[] FactorParity(char kind) => kind switch
    {
        'V' => [1, -1, -1, -1],
        'S' => [-1, -1, -1],
        _ => [-1, -1, -1, 1, 1, 1],
    };

    public static Fr[,] Kron(Fr[,] a, Fr[,] b)
    {
        int n = a.GetLength(0), m = b.GetLength(0);
        var r = Mx.Zero(n * m);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            {
                if (a[i, j].IsZero) continue;
                for (int k = 0; k < m; k++) for (int l = 0; l < m; l++) if (!b[k, l].IsZero) r[i * m + k, j * m + l] = a[i, j] * b[k, l];
            }
        return r;
    }

    public sealed class Rep
    {
        public int Dim;
        public List<Fr[,]> Gens = [];
        public int[] Parity = [];
    }

    /// <summary>Tensor product representation of the listed factors; direct sums are formed with <see cref="Sum"/>.</summary>
    public static Rep Tensor(string factors, bool lorentz)
    {
        var gens = new List<Fr[,]> { Gen(1, 2), Gen(1, 3), Gen(2, 3) };
        if (lorentz) { gens.Add(Gen(0, 1)); gens.Add(Gen(0, 2)); gens.Add(Gen(0, 3)); }
        var rep = new Rep();
        int[] par = [1];
        foreach (char f in factors) par = par.SelectMany(x => FactorParity(f).Select(y => x * y)).ToArray();
        rep.Parity = par; rep.Dim = par.Length;
        foreach (var g in gens)
        {
            var total = Mx.Zero(rep.Dim);
            for (int s = 0; s < factors.Length; s++)
            {
                Fr[,] acc = Mx.Id(1);
                for (int t = 0; t < factors.Length; t++)
                {
                    var fr = FactorRep(factors[t], g);
                    acc = Kron(acc, t == s ? fr : Mx.Id(fr.GetLength(0)));
                }
                total = Mx.Add(total, acc);
            }
            rep.Gens.Add(total);
        }
        return rep;
    }

    public static Rep Sum(Rep a, Rep b)
    {
        var r = new Rep { Dim = a.Dim + b.Dim, Parity = a.Parity.Concat(b.Parity).ToArray() };
        for (int g = 0; g < a.Gens.Count; g++)
        {
            var m = Mx.Zero(r.Dim);
            for (int i = 0; i < a.Dim; i++) for (int j = 0; j < a.Dim; j++) m[i, j] = a.Gens[g][i, j];
            for (int i = 0; i < b.Dim; i++) for (int j = 0; j < b.Dim; j++) m[a.Dim + i, a.Dim + j] = b.Gens[g][i, j];
            r.Gens.Add(m);
        }
        return r;
    }

    /// <summary>Dimension of the space of invariant symmetric bilinear forms B (rho^T B + B rho = 0) supported on allowed entries.</summary>
    public static int InvariantForms(Rep rep, Func<int, int, bool> allowed)
    {
        int n = rep.Dim;
        var col = new Dictionary<(int, int), int>();
        for (int i = 0; i < n; i++) for (int j = i; j < n; j++) if (allowed(i, j)) col[(i, j)] = col.Count;
        if (col.Count == 0) return 0;
        var rows = new List<Fr[]>();
        foreach (var g in rep.Gens)
        {
            // sparse columns of g
            var nz = new List<(int K, Fr V)>[n];
            for (int j = 0; j < n; j++) { nz[j] = []; for (int k = 0; k < n; k++) if (!g[k, j].IsZero) nz[j].Add((k, g[k, j])); }
            for (int i = 0; i < n; i++)
                for (int j = i; j < n; j++)
                {
                    Fr[]? row = null;
                    void Add(int a, int b, Fr v)
                    {
                        var key = a <= b ? (a, b) : (b, a);
                        if (!col.TryGetValue(key, out int c)) return;
                        row ??= Enumerable.Repeat(Fr.Zero, col.Count).ToArray();
                        row[c] += v;
                    }
                    foreach (var (k, v) in nz[i]) Add(k, j, v);  // sum_k rho[k,i] B[k,j]
                    foreach (var (k, v) in nz[j]) Add(i, k, v);  // sum_k B[i,k] rho[k,j]
                    if (row is not null && row.Any(x => !x.IsZero)) rows.Add(row);
                }
        }
        return col.Count - Mx.Rank(rows);
    }

    /// <summary>Invariant linear functionals: (all, parity even).</summary>
    public static (int All, int Even) InvariantFunctionals(Rep rep)
    {
        int Count(Func<int, bool> allowed)
        {
            var cols = Enumerable.Range(0, rep.Dim).Where(allowed).ToList();
            if (cols.Count == 0) return 0;
            var rows = new List<Fr[]>();
            // functional phi with phi . rho = 0: for every column j of rho: sum_i phi_i rho[i,j] = 0
            foreach (var g in rep.Gens)
                for (int j = 0; j < rep.Dim; j++)
                {
                    var row = cols.Select(i => g[i, j]).ToArray();
                    if (row.Any(x => !x.IsZero)) rows.Add(row);
                }
            return cols.Count - (rows.Count == 0 ? 0 : Mx.Rank(rows));
        }
        return (Count(_ => true), Count(i => rep.Parity[i] > 0));
    }

    public static (int All, int Even) Forms(Rep rep, Func<int, int, bool>? block = null)
    {
        block ??= (_, _) => true;
        int all = InvariantForms(rep, block);
        int even = InvariantForms(rep, (i, j) => block(i, j) && rep.Parity[i] == rep.Parity[j]);
        return (all, even);
    }

    // ---- invariance tests ---------------------------------------------------------------------------------

    public sealed class Sample
    {
        public Fr[,] E = null!;        // e^I_mu : [I, mu]
        public Fr[] U = null!;         // u^I
        public Fr[,] X = null!;        // D_mu u^I : [mu, I]
        public Fr[,,,] R = null!;      // F_mu nu^{IJ}
    }

    public static Fr EtaDot(Fr[] a, Fr[] b)
    {
        Fr s = Fr.Zero;
        for (int i = 0; i < 4; i++) s += (Fr)Eta[i] * a[i] * b[i];
        return s;
    }

    public static Sample Random(Random rnd)
    {
        Fr Rq(int lim = 4) => Fr.Of(rnd.Next(-lim, lim + 1), rnd.Next(1, 4));
        var s = new Sample();
        Fr[,] l;
        while (true)
        {
            try { l = Cayley([Fr.Of(rnd.Next(-2, 3), 5), Fr.Of(rnd.Next(-2, 3), 7), Fr.Of(rnd.Next(1, 3), 4), Rq(1), Rq(1), Rq(1)]); break; }
            catch (InvalidOperationException) { }
        }
        s.U = [l[0, 0], l[1, 0], l[2, 0], l[3, 0]];
        while (true)
        {
            s.E = Mx.Zero(4);
            for (int i = 0; i < 4; i++) for (int m = 0; m < 4; m++) s.E[i, m] = (i == m ? (Fr)3 : Fr.Zero) + Rq(2);
            if (!Ex.Det(s.E).IsZero) break;
        }
        s.X = Mx.Zero(4);
        for (int m = 0; m < 4; m++)
        {
            var x = new Fr[4];
            for (int i = 0; i < 4; i++) x[i] = Rq();
            Fr d = EtaDot(s.U, x);
            for (int i = 0; i < 4; i++) s.X[m, i] = x[i] - d * s.U[i];
        }
        s.R = new Fr[4, 4, 4, 4];
        for (int m = 0; m < 4; m++) for (int n = 0; n < 4; n++) for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) s.R[m, n, i, j] = Fr.Zero;
        for (int m = 0; m < 4; m++) for (int n = m + 1; n < 4; n++) for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++)
                    {
                        Fr v = Rq();
                        s.R[m, n, i, j] = v; s.R[n, m, i, j] = -v; s.R[m, n, j, i] = -v; s.R[n, m, j, i] = v;
                    }
        return s;
    }

    /// <summary>Apply internal Lorentz transformation to the frame (onFrame) and/or to u, Du, F (onInternal).</summary>
    public static Sample Transform(Sample s, Fr[,] l, bool onFrame, bool onInternal)
    {
        var t = new Sample { E = s.E, U = s.U, X = s.X, R = s.R };
        if (onFrame) t.E = Mx.Mul(l, s.E);
        if (onInternal)
        {
            t.U = new Fr[4];
            for (int i = 0; i < 4; i++) { Fr a = Fr.Zero; for (int j = 0; j < 4; j++) a += l[i, j] * s.U[j]; t.U[i] = a; }
            t.X = Mx.Zero(4);
            for (int m = 0; m < 4; m++) for (int i = 0; i < 4; i++) { Fr a = Fr.Zero; for (int j = 0; j < 4; j++) a += l[i, j] * s.X[m, j]; t.X[m, i] = a; }
            t.R = new Fr[4, 4, 4, 4];
            for (int m = 0; m < 4; m++) for (int n = 0; n < 4; n++)
                {
                    var a = Mx.Zero(4);
                    for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) a[i, j] = s.R[m, n, i, j];
                    var b = Mx.Mul(l, Mx.Mul(a, Mx.T(l)));
                    for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) t.R[m, n, i, j] = b[i, j];
                }
        }
        return t;
    }

    /// <summary>Dressed adjoint form M(A,B) = -aK tr(XY) - 2 (aK + aP) eta(Xu, Yu), X = A eta (phase658 S2).</summary>
    public static Fr MAd(Fr[] u, Fr[,] a, Fr[,] b, Fr aK, Fr aP)
    {
        Fr tr = Fr.Zero;
        var xu = new Fr[4]; var yu = new Fr[4];
        for (int i = 0; i < 4; i++)
        {
            xu[i] = Fr.Zero; yu[i] = Fr.Zero;
            for (int j = 0; j < 4; j++)
            {
                xu[i] += a[i, j] * (Fr)Eta[j] * u[j]; yu[i] += b[i, j] * (Fr)Eta[j] * u[j];
                tr += a[i, j] * (Fr)Eta[j] * b[j, i] * (Fr)Eta[i];
            }
        }
        return -aK * tr - (Fr)2 * (aK + aP) * EtaDot(xu, yu);
    }

    /// <summary>The six scalars: K1, K2, K3, K4, the first-order gravity scalar e e F, the dressed gauge-kinetic scalar.</summary>
    public static Fr[] Scalars(Sample s, Fr aK, Fr aP)
    {
        var ei = Inv(s.E); // [mu, I]
        var gi = Mx.Zero(4);
        for (int m = 0; m < 4; m++) for (int n = 0; n < 4; n++) { Fr a = Fr.Zero; for (int i = 0; i < 4; i++) a += ei[m, i] * (Fr)Eta[i] * ei[n, i]; gi[m, n] = a; }
        Fr k1 = Fr.Zero, div = Fr.Zero, k3 = Fr.Zero, ec = Fr.Zero, ym = Fr.Zero;
        for (int m = 0; m < 4; m++) for (int n = 0; n < 4; n++)
            {
                if (!gi[m, n].IsZero) for (int i = 0; i < 4; i++) k1 += gi[m, n] * (Fr)Eta[i] * s.X[m, i] * s.X[n, i];
                for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++)
                    {
                        k3 += ei[m, i] * ei[n, j] * s.X[m, j] * s.X[n, i];
                        ec += ei[m, i] * ei[n, j] * s.R[m, n, i, j];
                    }
            }
        for (int m = 0; m < 4; m++) for (int i = 0; i < 4; i++) div += ei[m, i] * s.X[m, i];
        var acc = new Fr[4];
        for (int i = 0; i < 4; i++)
        {
            acc[i] = Fr.Zero;
            for (int m = 0; m < 4; m++) for (int k = 0; k < 4; k++) acc[i] += s.U[k] * ei[m, k] * s.X[m, i];
        }
        Fr k4 = EtaDot(acc, acc);
        Fr[,] Rm(int m, int n) { var a = Mx.Zero(4); for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) a[i, j] = s.R[m, n, i, j]; return a; }
        for (int m = 0; m < 4; m++) for (int n = 0; n < 4; n++) for (int r = 0; r < 4; r++) for (int t = 0; t < 4; t++)
                    {
                        Fr w = gi[m, r] * gi[n, t];
                        if (!w.IsZero) ym += w * MAd(s.U, Rm(m, n), Rm(r, t), aK, aP);
                    }
        return [k1, div * div, k3, k4, ec, ym];
    }

    /// <summary>phase658 soldered contractions of P_a^{IJ} = 2 (u^I X_a^J - u^J X_a^I), all indices internal: (P.P, P_abc P^bac, (P^a_ac)^2).</summary>
    public static Fr[] PContractions(Sample s)
    {
        var ei = Inv(s.E);
        var p = new Fr[4, 4, 4]; // P^{K I J}, K = converted form index (upper)
        for (int k = 0; k < 4; k++) for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++)
                {
                    Fr a = Fr.Zero;
                    for (int m = 0; m < 4; m++) a += (Fr)Eta[k] * ei[m, k] * (Fr)2 * (s.U[i] * s.X[m, j] - s.U[j] * s.X[m, i]);
                    p[k, i, j] = a;
                }
        Fr c1 = Fr.Zero, c2 = Fr.Zero, c3 = Fr.Zero;
        for (int k = 0; k < 4; k++) for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++)
                {
                    Fr e3 = (Fr)(Eta[k] * Eta[i] * Eta[j]);
                    c1 += e3 * p[k, i, j] * p[k, i, j];
                    c2 += e3 * p[k, i, j] * p[i, k, j];
                }
        for (int j = 0; j < 4; j++)
        {
            Fr t = Fr.Zero;
            for (int k = 0; k < 4; k++) t += (Fr)Eta[k] * p[k, k, j];
            c3 += (Fr)Eta[j] * t * t;
        }
        return [c1, c2, c3];
    }
}
