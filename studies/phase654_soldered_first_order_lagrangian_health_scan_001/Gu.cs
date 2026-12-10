using Phase632;
using Phase633;
using Gi = Phase633.Gi;

namespace Phase654;

/// <summary>
/// Soldered-branch data: tangent axes of R^(7,7), a rational orthonormal basis of (Sym^2, G_lambda) at the flat point,
/// the induced so(1,3) action on it, and the Clifford element of an so(1,3) generator acting on tangent + Sym^2.
/// </summary>
public sealed class Solder
{
    public static readonly int[] TAx = [0, 7, 8, 9];             // (+,-,-,-)
    public static readonly int[] NAx = [1, 2, 3, 4, 5, 6, 10, 11, 12, 13]; // six positive, three negative traceless, trace (negative for lambda > 1/4)
    public static readonly int[] Eta = [1, -1, -1, -1];
    public readonly Geo G;
    /// <summary>Nine traceless basis tensors N_i (upper indices, symmetric 4x4), G-orthonormal with signs Sigma(NAx[i]).</summary>
    public readonly Fr[][,] NBasis = new Fr[9][,];

    public Solder(Geo g)
    {
        G = g;
        Fr h = Ex.F(1, 2), q3 = Ex.F(3, 4), q1 = Ex.F(1, 4);
        Fr[,] Diag(int a, int b, int c, int d) { var m = Mx.Zero(4); m[0, 0] = h * (Fr)a; m[1, 1] = h * (Fr)b; m[2, 2] = h * (Fr)c; m[3, 3] = h * (Fr)d; return m; }
        Fr[,] Off(int i, int j, Fr cs, int t, Fr cu) { var m = Mx.Zero(4); m[i, j] = cs; m[j, i] = cs; m[0, t] = cu; m[t, 0] = cu; return m; }
        NBasis[0] = Diag(1, 1, 1, -1); NBasis[1] = Diag(1, 1, -1, 1); NBasis[2] = Diag(1, -1, 1, 1);
        NBasis[3] = Off(2, 3, q3, 1, q1); NBasis[4] = Off(1, 3, q3, 2, q1); NBasis[5] = Off(1, 2, q3, 3, q1);
        NBasis[6] = Off(2, 3, q1, 1, q3); NBasis[7] = Off(1, 3, q1, 2, q3); NBasis[8] = Off(1, 2, q1, 3, q3);
    }

    /// <summary>G_lambda on upper-index symmetric tensors at the flat point: tr(eta h eta k) - lambda tr(eta h) tr(eta k).</summary>
    public static Fr GLam(Fr lam, Fr[,] hh, Fr[,] kk)
    {
        Fr s = Fr.Zero, th = Fr.Zero, tk = Fr.Zero;
        for (int a = 0; a < 4; a++)
        {
            th += (Fr)Eta[a] * hh[a, a]; tk += (Fr)Eta[a] * kk[a, a];
            for (int b = 0; b < 4; b++) s += (Fr)(Eta[a] * Eta[b]) * hh[a, b] * kk[a, b];
        }
        return s - lam * th * tk;
    }

    /// <summary>The 14x14 matrix (M on the tangent axes, induced action on the Sym^2 axes) of M^a_b in so(1,3).</summary>
    public Fr[,] M14(Fr[,] m)
    {
        var r = Mx.Zero(14);
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) r[TAx[a], TAx[b]] = m[a, b];
        var mt = Mx.T(m);
        for (int k = 0; k < 9; k++)
        {
            var act = Mx.Add(Mx.Mul(m, NBasis[k]), Mx.Mul(NBasis[k], mt));
            for (int i = 0; i < 9; i++)
            {
                var c = (Fr)G.Sigma(NAx[i]) * GLam(Fr.Zero, NBasis[i], act);
                if (!c.IsZero) r[NAx[i], NAx[k]] = c;
            }
        }
        return r;
    }

    /// <summary>Degree-two Clifford element X = (1/4) sum N_AB e_A e_B, N_AB = M^A_B sigma_B: coefficients on increasing blades.</summary>
    public List<(int Blade, Fr C)> Clifford(Fr[,] m14)
    {
        var res = new List<(int, Fr)>();
        for (int a = 0; a < 14; a++)
            for (int b = a + 1; b < 14; b++)
            {
                var nab = m14[a, b] * (Fr)G.Sigma(b);
                if (!nab.IsZero) res.Add(((1 << a) | (1 << b), nab * Ex.F(1, 2)));
            }
        return res;
    }

    /// <summary>Largest violation of antisymmetry of N_AB (zero iff M14 is in so(7,7)).</summary>
    public bool IsOrthogonal(Fr[,] m14)
    {
        for (int a = 0; a < 14; a++)
            for (int b = 0; b < 14; b++)
                if (!(m14[a, b] * (Fr)G.Sigma(b) + m14[b, a] * (Fr)G.Sigma(a)).IsZero) return false;
        return true;
    }

    public static Fr[,] Generator(int a, int b)
    {
        // so(1,3) generator with (eta M)_{ab} = 1 = -(eta M)_{ba}
        var m = Mx.Zero(4);
        m[a, b] = (Fr)Eta[a]; m[b, a] = (Fr)(-Eta[b]);
        return m;
    }

    public static readonly (int, int)[] HPairs = [(0, 0), (0, 1), (0, 2), (0, 3), (1, 1), (1, 2), (1, 3), (2, 2), (2, 3), (3, 3)];

    /// <summary>Linearised curvature of h at covector xi, as so(1,3) matrices M(mu,nu)^a_b = eta^aa R_{ab mu nu}, mu &lt; nu.</summary>
    public static Fr[,] Riemann(Fr[] xi, Fr[,] hs, int mu, int nu)
    {
        var m = Mx.Zero(4);
        var half = Ex.F(1, 2);
        for (int a = 0; a < 4; a++)
            for (int b = 0; b < 4; b++)
            {
                var r = xi[b] * xi[mu] * hs[a, nu] + xi[a] * xi[nu] * hs[b, mu] - xi[a] * xi[mu] * hs[b, nu] - xi[b] * xi[nu] * hs[a, mu];
                m[a, b] = half * (Fr)Eta[a] * r;
            }
        return m;
    }
}

/// <summary>
/// The displacement one-form restricted to X with values in a chosen set of real basis blades f_J, the 20 phase632
/// base operators restricted to it (kinetic pairing and coupling to the linearised induced curvature).
/// </summary>
public sealed class GuSpace
{
    public readonly Geo G; public readonly Ops Ops; public readonly Solder S;
    public readonly List<(int J, int Blade)> Basis = [];
    public readonly Dictionary<int, int> Index = [];
    public readonly int NT;
    public readonly int[] GDiag; public readonly bool[] Odd;
    /// <summary>[op][mu]: entries (row, col, value) of G S2 (S2 = twice the symbol of O(xi ^ .)), before antisymmetrisation.</summary>
    public readonly List<(int R, int C, long V)>[][] B2 = new List<(int, int, long)>[Ops.NOps][];
    /// <summary>[op][monomial mu&lt;=nu]: entries (row, h index, value) of the coupling O(Riem_xi(h)) (true coefficient).</summary>
    public readonly List<(int R, int H, Fr V)>[][] Cpl = new List<(int, int, Fr)>[Ops.NOps][];
    public long SameParityEntries, SymmetricPartEntries, AntisymmetricPartEntries, LeakOutputs, NonTangentOutputs;
    public long CouplingSameParity;
    public readonly bool WithCoupling;

    public GuSpace(Geo g, Ops ops, Solder s, IEnumerable<int> blades, bool withCoupling)
        : this(g, ops, s, blades.SelectMany(b => Enumerable.Range(0, 4).Select(j => (j, b))), withCoupling, [0, 1, 2, 3]) { }

    public GuSpace(Geo g, Ops ops, Solder s, IEnumerable<(int J, int Blade)> basis, bool withCoupling, int[] mus)
    {
        G = g; Ops = ops; S = s; WithCoupling = withCoupling;
        foreach (var (j, b) in basis) { Index[j * g.Dim + b] = Basis.Count; Basis.Add((j, b)); }
        NT = Basis.Count;
        GDiag = new int[NT]; Odd = new bool[NT];
        for (int i = 0; i < NT; i++)
        {
            GDiag[i] = g.Sigma(Solder.TAx[Basis[i].J]) * Phase636.ShiabBuilder.AdSign(g, Basis[i].Blade);
            Odd[i] = (Geo.Deg(Basis[i].Blade) & 1) == 1;
        }
        for (int op = 0; op < Ops.NOps; op++)
        {
            B2[op] = new List<(int, int, long)>[4];
            for (int mu = 0; mu < 4; mu++)
            {
                var acc = new Dictionary<(int, int), long>();
                if (!mus.Contains(mu)) { B2[op][mu] = []; continue; }
                int a = Solder.TAx[mu];
                for (int col = 0; col < NT; col++)
                {
                    var (j, blade) = Basis[col];
                    int jj = Solder.TAx[j];
                    if (jj == a) continue;
                    int pair = g.PairIdx[a, jj], sgn = a < jj ? 1 : -1;
                    for (int jo = 0; jo < 14; jo++)
                    {
                        int c = ops.Comp2(op, pair, blade, jo, out int ob);
                        if (c == 0) continue;
                        int ti = Array.IndexOf(Solder.TAx, jo);
                        if (ti < 0) { NonTangentOutputs++; continue; }
                        if (!Index.TryGetValue(ti * g.Dim + ob, out int row)) { LeakOutputs++; continue; }
                        acc[(row, col)] = acc.GetValueOrDefault((row, col)) + (long)sgn * c * GDiag[row];
                    }
                }
                B2[op][mu] = acc.Where(kv => kv.Value != 0).Select(kv => (kv.Key.Item1, kv.Key.Item2, kv.Value)).ToList();
                foreach (var (r, c, v) in B2[op][mu])
                {
                    if (Odd[r] == Odd[c]) SameParityEntries++;
                    long t = acc.GetValueOrDefault((c, r));
                    if (v + t != 0) SymmetricPartEntries++;
                    if (v - t != 0) AntisymmetricPartEntries++;
                }
            }
        }
        if (!withCoupling) return;
        // coupling: quadratic in xi by polarisation
        Fr[] Unit(int mu, int nu) { var x = new Fr[4]; for (int i = 0; i < 4; i++) x[i] = Fr.Zero; x[mu] += Fr.One; if (nu != mu) x[nu] += Fr.One; return x; }
        var raw = new Dictionary<(int, int), Fr[,]>[Ops.NOps]; // [op][(mu,nu)] dense NT x 10
        for (int op = 0; op < Ops.NOps; op++) raw[op] = [];
        for (int mu = 0; mu < 4; mu++)
            for (int nu = mu; nu < 4; nu++)
            {
                if (!mus.Contains(mu) || !mus.Contains(nu)) continue;
                var cv = CouplingAt(Unit(mu, nu));
                for (int op = 0; op < Ops.NOps; op++) raw[op][(mu, nu)] = cv[op];
            }
        for (int op = 0; op < Ops.NOps; op++)
        {
            Cpl[op] = new List<(int, int, Fr)>[10];
            int mono = 0;
            for (int mu = 0; mu < 4; mu++)
                for (int nu = mu; nu < 4; nu++, mono++)
                {
                    var list = new List<(int, int, Fr)>();
                    Cpl[op][mono] = list;
                    if (!mus.Contains(mu) || !mus.Contains(nu)) continue;
                    var m = raw[op][(mu, nu)];
                    for (int r = 0; r < NT; r++)
                        for (int hI = 0; hI < 10; hI++)
                        {
                            var v = m[r, hI];
                            if (mu != nu) v = v - raw[op][(mu, mu)][r, hI] - raw[op][(nu, nu)][r, hI];
                            if (v.IsZero) continue;
                            list.Add((r, hI, v));
                            if (!Odd[r]) CouplingSameParity++;
                        }
                }
        }
    }

    /// <summary>For every base operator: the matrix (NT x 10) of O(Riem_xi(h_basis)) components in this space.</summary>
    public Fr[][,] CouplingAt(Fr[] xi)
    {
        var res = new Fr[Ops.NOps][,];
        for (int op = 0; op < Ops.NOps; op++) { res[op] = new Fr[NT, 10]; for (int r = 0; r < NT; r++) for (int hI = 0; hI < 10; hI++) res[op][r, hI] = Fr.Zero; }
        for (int hI = 0; hI < 10; hI++)
        {
            var hs = Mx.Zero(4);
            var (p, q) = Solder.HPairs[hI];
            hs[p, q] = Fr.One; hs[q, p] = Fr.One;
            for (int mu = 0; mu < 4; mu++)
                for (int nu = mu + 1; nu < 4; nu++)
                {
                    var m = Solder.Riemann(xi, hs, mu, nu);
                    if (Mx.IsZero(m)) continue;
                    int pair = G.PairIdx[Solder.TAx[mu], Solder.TAx[nu]];
                    foreach (var (blade, coef) in S.Clifford(S.M14(m)))
                        for (int op = 0; op < Ops.NOps; op++)
                            for (int jo = 0; jo < 4; jo++)
                            {
                                int c = Ops.Comp2(op, pair, blade, Solder.TAx[jo], out int ob);
                                if (c == 0) continue;
                                if (!Index.TryGetValue(jo * G.Dim + ob, out int row)) continue;
                                res[op][row, hI] += coef * Ex.F(c, 2);
                            }
                }
        }
        return res;
    }

    /// <summary>
    /// Sparse slot matrices of a member (upper triangle i &lt; j of real symmetric matrices): slots 0..3 multiply xi_mu
    /// (kinetic, real form -A between even and odd algebra degree, A = (B - B^T)/2), slots 4..13 multiply
    /// xi_mu xi_nu (coupling G C between T and h, h placed at NT..NT+9).
    /// </summary>
    public Dictionary<(int Slot, int I, int J), Fr> Parts(Fr[] m, bool withH)
    {
        var d = new Dictionary<(int, int, int), Fr>();
        void Add(int slot, int i, int j, Fr v)
        {
            if (i > j) (i, j) = (j, i);
            var key = (slot, i, j);
            var cur = d.TryGetValue(key, out var c) ? c + v : v;
            if (cur.IsZero) d.Remove(key); else d[key] = cur;
        }
        for (int op = 0; op < Ops.NOps; op++)
        {
            if (m[op].IsZero) continue;
            for (int mu = 0; mu < 4; mu++)
                foreach (var (r, c, v) in B2[op][mu])
                {
                    if (Odd[r] == Odd[c]) continue; // never occurs (SameParityEntries == 0 is a check)
                    var val = m[op] * Ex.F(v, 4);
                    Add(mu, r, c, Odd[r] ? val : -val);
                }
            if (!withH || !WithCoupling) continue;
            for (int mono = 0; mono < 10; mono++)
                foreach (var (r, hI, v) in Cpl[op][mono]) Add(4 + mono, r, NT + hI, m[op] * v * (Fr)GDiag[r]);
        }
        return d;
    }

    public static readonly (int, int)[] Monos = [(0, 0), (0, 1), (0, 2), (0, 3), (1, 1), (1, 2), (1, 3), (2, 2), (2, 3), (3, 3)];

    /// <summary>Slot matrices (dense, after an optional embedding E: (NT+10) x n') and the kappa-independent mass form.</summary>
    public (Fr[][,] Slots, Fr[,] Mass, int N) SlotMatrices(Fr[] m, bool withH, Fr[,]? embed)
    {
        int nFull = NT + (withH ? 10 : 0);
        var parts = Parts(m, withH);
        int n = embed is null ? nFull : embed.GetLength(1);
        var slots = new Fr[14][,];
        // sparse columns of the embedding
        List<(int C, Fr V)>[]? erow = null;
        if (embed is not null)
        {
            erow = new List<(int, Fr)>[nFull];
            for (int i = 0; i < nFull; i++) { erow[i] = []; for (int c = 0; c < n; c++) if (!embed[i, c].IsZero) erow[i].Add((c, embed[i, c])); }
        }
        for (int s = 0; s < 14; s++) { slots[s] = new Fr[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) slots[s][i, j] = Fr.Zero; }
        foreach (var ((s, i, j), v) in parts)
        {
            if (erow is null) { slots[s][i, j] += v; slots[s][j, i] += v; continue; }
            foreach (var (ci, vi) in erow[i]) foreach (var (cj, vj) in erow[j]) { var w = v * vi * vj; slots[s][ci, cj] += w; slots[s][cj, ci] += w; }
        }
        var mass = new Fr[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) mass[i, j] = Fr.Zero;
        for (int i = 0; i < NT; i++)
        {
            if (erow is null) { mass[i, i] = (Fr)GDiag[i]; continue; }
            foreach (var (ci, vi) in erow[i]) foreach (var (cj, vj) in erow[i]) mass[ci, cj] += (Fr)GDiag[i] * vi * vj;
        }
        return (slots, mass, n);
    }

    public Pencil Member(string name, Fr[] m, Fr kappa, bool withH, Fr[,]? embed = null, Fr[,]? rot = null)
    {
        var (slots, mass, n) = SlotMatrices(m, withH, embed);
        return FromSlots(name, slots, mass, kappa, n, rot);
    }

    public static Pencil FromSlots(string name, Fr[][,] slots, Fr[,] mass, Fr kappa, int n, Fr[,]? rot)
    {
        var sparse = new List<(int I, int J, Fr V)>[14];
        for (int s = 0; s < 14; s++)
        {
            sparse[s] = [];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (!slots[s][i, j].IsZero) sparse[s].Add((i, j, slots[s][i, j]));
        }
        var massSparse = new List<(int I, int J, Fr V)>();
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (!mass[i, j].IsZero) massSparse.Add((i, j, mass[i, j]));
        Fr[,] Eval(Fr[] xi)
        {
            var p = new Fr[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) p[i, j] = Fr.Zero;
            if (!kappa.IsZero) foreach (var (i, j, v) in massSparse) p[i, j] += kappa * v;
            for (int s = 0; s < 14; s++)
            {
                if (sparse[s].Count == 0) continue;
                Fr w = s < 4 ? xi[s] : xi[Monos[s - 4].Item1] * xi[Monos[s - 4].Item2];
                if (w.IsZero) continue;
                foreach (var (i, j, v) in sparse[s]) p[i, j] += w * v;
            }
            return p;
        }
        return new Pencil { Name = name, N = n, Eval = Eval, Rot12 = rot };
    }

    /// <summary>Infinitesimal Lorentz action on (T, h) for M^a_b in so(1,3): soldered (acts on tangent and Sym^2 axes).</summary>
    public Fr[,] LorentzAction(Fr[,] m, bool withH)
    {
        int n = NT + (withH ? 10 : 0);
        var l = new Fr[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) l[i, j] = Fr.Zero;
        var x = S.Clifford(S.M14(m));
        for (int col = 0; col < NT; col++)
        {
            var (j, blade) = Basis[col];
            // form index: delta theta^j = - sum_b M^j_b theta^b
            for (int b = 0; b < 4; b++) if (!m[j, b].IsZero) l[Index[b * G.Dim + blade], col] -= m[j, b];
            // algebra index: [X, f_J]
            foreach (var (ab, coef) in x)
            {
                int d = G.BladeSign(ab, blade) - G.BladeSign(blade, ab);
                if (d == 0) continue;
                int ob = ab ^ blade;
                if (!Index.TryGetValue(j * G.Dim + ob, out int row)) throw new InvalidOperationException("Lorentz action leaves the blade set");
                l[row, col] += coef * (Fr)d;
            }
        }
        if (withH)
            for (int hc = 0; hc < 10; hc++)
            {
                var (p, q) = Solder.HPairs[hc];
                // delta h_{b nu} = - M^mu_b h_{mu nu} - M^mu_nu h_{b mu}; h = E_pq + E_qp (or E_pp)
                var hs = Mx.Zero(4); hs[p, q] = Fr.One; hs[q, p] = Fr.One;
                var dh = Mx.Zero(4);
                for (int b = 0; b < 4; b++) for (int nu = 0; nu < 4; nu++)
                    {
                        Fr sacc = Fr.Zero;
                        for (int mu = 0; mu < 4; mu++) sacc -= m[mu, b] * hs[mu, nu] + m[mu, nu] * hs[b, mu];
                        dh[b, nu] = sacc;
                    }
                for (int hr = 0; hr < 10; hr++) { var (a, b) = Solder.HPairs[hr]; if (!dh[a, b].IsZero) l[NT + hr, NT + hc] += dh[a, b]; }
            }
        return l;
    }

    public static Fr[] DeltaXi(Fr[,] m, Fr[] xi)
    {
        var d = new Fr[4];
        for (int b = 0; b < 4; b++) { Fr s = Fr.Zero; for (int mu = 0; mu < 4; mu++) s -= m[mu, b] * xi[mu]; d[b] = s; }
        return d;
    }
}
