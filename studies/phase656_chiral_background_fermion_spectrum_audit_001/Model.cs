using System.Numerics;
using Phase635;
using Phase645;

namespace Phase656;

/// <summary>Sparse integer matrix on the 1920 real field coordinates (component 0 = nu, component a+1 = zeta_a; 128 spinor states each).</summary>
public sealed class Op
{
    public const int Comps = 15, N = SignedPerm.N, Dim = Comps * N;
    public readonly Dictionary<int, long> E = new();

    public void Add(int r, int c, long v)
    {
        if (v == 0) return;
        int key = r * Dim + c;
        if (E.TryGetValue(key, out long o)) { long n = checked(o + v); if (n == 0) E.Remove(key); else E[key] = n; }
        else E[key] = v;
    }

    public long Get(int r, int c) => E.TryGetValue(r * Dim + c, out long v) ? v : 0;

    public void AddBlock(int a, int b, SignedPerm p, long coef)
    {
        if (coef == 0) return;
        for (int j = 0; j < N; j++) Add(a * N + p.T[j], b * N + j, coef * p.S[j]);
    }

    public Op AddOp(Op o, long c)
    {
        if (c != 0) foreach (var (k, v) in o.E) Add(k / Dim, k % Dim, checked(c * v));
        return this;
    }

    public Op Transpose() { var r = new Op(); foreach (var (k, v) in E) r.E[(k % Dim) * Dim + k / Dim] = v; return r; }
    public static Op Lin(params (long C, Op O)[] t) { var r = new Op(); foreach (var (c, o) in t) r.AddOp(o, c); return r; }
    public bool IsZero => E.Count == 0;

    public List<(int Row, long V)>[] Columns()
    {
        var cols = new List<(int, long)>[Dim];
        foreach (var (k, v) in E) (cols[k % Dim] ??= new List<(int, long)>()).Add((k / Dim, v));
        return cols;
    }

    public static Op Mul(Op a, Op b)
    {
        var ac = a.Columns();
        var r = new Op();
        foreach (var (k, v) in b.E)
        {
            int mid = k / Dim, col = k % Dim;
            var l = ac[mid];
            if (l is null) continue;
            foreach (var (row, w) in l) r.Add(row, col, checked(w * v));
        }
        return r;
    }
}

public enum Tok { Ga, Gb, Gc, T }
public enum Con { None, AB, AC, BC }

/// <summary>One fermion bilinear linear in T: left-field^T C (word) right-field; a is the one-form index of T, b the index of the left zeta, c of the right zeta.</summary>
public sealed record Word(string Id, string Text, bool LeftZeta, bool RightZeta, Con Contraction, Tok[] Tokens)
{
    public string Sector => (LeftZeta, RightZeta) switch { (false, false) => "nu-nu", (false, true) => "nu-zeta", (true, false) => "zeta-nu", _ => "zeta-zeta" };
}

/// <summary>The explicit Cl(7,7) field model: both half-spinors for nu and for the 14 components of zeta.</summary>
public sealed class Fm
{
    public readonly ExplicitModel M = new();
    public SignedPerm[] G => M.G;
    public int[] Eta => M.Eta;
    public int[] Tangent => M.Tangent;      // time 6, space 11, 12, 13
    public int[] Normal => M.Normal;
    public readonly int[] Normal6 = { 0, 1, 2, 3, 4, 5 }, Normal4 = { 7, 8, 9, 10 };
    public SignedPerm Id => M.Id;
    public SignedPerm C => M.C;
    public readonly SignedPerm Beta, Omega, Vol4;
    public const int Z = 13;                // momentum axis (f6); the rotation plane is (11, 12)

    public readonly (SignedPerm Spin, int[] Eps)[] Sym;   // commuting order-4 elements of Spin(6) x Spin(4) x (rotation about the momentum axis)

    public Fm()
    {
        Beta = G[6];
        Omega = M.Monomial(Enumerable.Range(0, 14).ToArray());
        Vol4 = M.Prod(G[6], G[11], G[12], G[13]);
        var planes = new[] { (0, 1), (2, 3), (4, 5), (7, 8), (9, 10), (11, 12) };
        Sym = planes.Select(pl =>
        {
            var eps = new int[Op.Comps];
            for (int a = 0; a < Op.Comps; a++) eps[a] = (a > 0 && (a - 1 == pl.Item1 || a - 1 == pl.Item2)) ? -1 : 1;
            return (G[pl.Item1].Mul(G[pl.Item2]), eps);
        }).ToArray();
    }

    // ---------------------------------------------------------------- words
    public static List<Word> Words()
    {
        var w = new List<Word>
        {
            new("nn1", "nu^T C Gamma^a T_a nu", false, false, Con.None, new[] { Tok.Ga, Tok.T }),
            new("nn2", "nu^T C T_a Gamma^a nu", false, false, Con.None, new[] { Tok.T, Tok.Ga }),
            new("nz1", "nu^T C T^c zeta_c", false, true, Con.AC, new[] { Tok.T }),
            new("nz2", "nu^T C Gamma^a Gamma^c T_a zeta_c", false, true, Con.None, new[] { Tok.Ga, Tok.Gc, Tok.T }),
            new("nz3", "nu^T C Gamma^a T_a Gamma^c zeta_c", false, true, Con.None, new[] { Tok.Ga, Tok.T, Tok.Gc }),
            new("nz4", "nu^T C Gamma^c T_a Gamma^a zeta_c", false, true, Con.None, new[] { Tok.Gc, Tok.T, Tok.Ga }),
            new("nz5", "nu^T C T_a Gamma^a Gamma^c zeta_c", false, true, Con.None, new[] { Tok.T, Tok.Ga, Tok.Gc }),
            new("zn1", "zeta_b^T C T^b nu", true, false, Con.AB, new[] { Tok.T }),
            new("zn2", "zeta_b^T C Gamma^b Gamma^a T_a nu", true, false, Con.None, new[] { Tok.Gb, Tok.Ga, Tok.T }),
            new("zn3", "zeta_b^T C Gamma^b T_a Gamma^a nu", true, false, Con.None, new[] { Tok.Gb, Tok.T, Tok.Ga }),
            new("zn4", "zeta_b^T C Gamma^a T_a Gamma^b nu", true, false, Con.None, new[] { Tok.Ga, Tok.T, Tok.Gb }),
            new("zn5", "zeta_b^T C T_a Gamma^b Gamma^a nu", true, false, Con.None, new[] { Tok.T, Tok.Gb, Tok.Ga }),
            new("zz1", "zeta^b^T C Gamma^a T_a zeta_b", true, true, Con.BC, new[] { Tok.Ga, Tok.T }),
            new("zz2", "zeta^b^T C T_a Gamma^a zeta_b", true, true, Con.BC, new[] { Tok.T, Tok.Ga }),
            new("zz3", "zeta_b^T C T^b Gamma^c zeta_c", true, true, Con.AB, new[] { Tok.T, Tok.Gc }),
            new("zz4", "zeta_b^T C Gamma^c T^b zeta_c", true, true, Con.AB, new[] { Tok.Gc, Tok.T }),
            new("zz5", "zeta_b^T C Gamma^b T^c zeta_c", true, true, Con.AC, new[] { Tok.Gb, Tok.T }),
            new("zz6", "zeta_b^T C T^c Gamma^b zeta_c", true, true, Con.AC, new[] { Tok.T, Tok.Gb }),
        };
        // the eight orderings: each of Gamma^b, Gamma^a, Gamma^c is either left or right of T, each side in the order b, a, c
        var order = new[] { Tok.Gb, Tok.Ga, Tok.Gc };
        var names = new[] { "b", "a", "c" };
        for (int mask = 0; mask < 8; mask++)
        {
            var left = Enumerable.Range(0, 3).Where(i => (mask >> i & 1) == 1).ToArray();
            var right = Enumerable.Range(0, 3).Where(i => (mask >> i & 1) == 0).ToArray();
            var toks = left.Select(i => order[i]).Append(Tok.T).Concat(right.Select(i => order[i])).ToArray();
            string text = "zeta_b^T C " + string.Join(" ", left.Select(i => "Gamma^" + names[i])) + (left.Length > 0 ? " " : "") + "T_a" + (right.Length > 0 ? " " : "") + string.Join(" ", right.Select(i => "Gamma^" + names[i])) + " zeta_c";
            w.Add(new Word($"zz{7 + mask}", text, true, true, Con.None, toks));
        }
        foreach (var x in w) Validate(x);
        return w;
    }

    private static void Validate(Word w)
    {
        int na = w.Tokens.Count(t => t == Tok.Ga) + (w.Contraction is Con.AB or Con.AC ? 1 : 0);
        int nb = w.Tokens.Count(t => t == Tok.Gb) + (w.Contraction is Con.AB or Con.BC ? 1 : 0);
        int nc = w.Tokens.Count(t => t == Tok.Gc) + (w.Contraction is Con.AC or Con.BC ? 1 : 0);
        if (na != 1 || nb != (w.LeftZeta ? 1 : 0) || nc != (w.RightZeta ? 1 : 0) || w.Tokens.Count(t => t == Tok.T) != 1)
            throw new InvalidOperationException($"word {w.Id} has unbalanced indices");
    }

    /// <summary>
    /// The bilinear form matrix B (Psi^T B Psi) of a word on the background T_a = Gamma_a (x + y Omega) for tangent a, 0 for normal a.
    /// Upper indices are raised with eta. The chiral background of phase655 is (x, y) = (1, s).
    /// </summary>
    public Op WordForm(Word w, long x, long y)
    {
        var b = new Op();
        int[] none = { -1 };
        int[] all = Enumerable.Range(0, 14).ToArray();
        foreach (int a in Tangent)
            foreach (int bi in w.LeftZeta ? all : none)
                foreach (int ci in w.RightZeta ? all : none)
                {
                    long coef = 1;
                    switch (w.Contraction)
                    {
                        case Con.AB: if (a != bi) continue; coef *= Eta[a]; break;
                        case Con.AC: if (a != ci) continue; coef *= Eta[a]; break;
                        case Con.BC: if (bi != ci) continue; coef *= Eta[bi]; break;
                    }
                    var terms = new List<(SignedPerm P, long W)> { (C, coef) };
                    foreach (var t in w.Tokens)
                    {
                        var next = new List<(SignedPerm, long)>();
                        foreach (var (p, wt) in terms)
                        {
                            switch (t)
                            {
                                case Tok.Ga: next.Add((p.Mul(G[a]), wt * Eta[a])); break;
                                case Tok.Gb: next.Add((p.Mul(G[bi]), wt * Eta[bi])); break;
                                case Tok.Gc: next.Add((p.Mul(G[ci]), wt * Eta[ci])); break;
                                case Tok.T:
                                    var pg = p.Mul(G[a]);
                                    if (x != 0) next.Add((pg, wt * x));
                                    if (y != 0) next.Add((pg.Mul(Omega), wt * y));
                                    break;
                            }
                        }
                        terms = next;
                    }
                    foreach (var (p, wt) in terms) b.AddBlock(bi + 1, ci + 1, p, wt);
                }
        return b;
    }

    // ---------------------------------------------------------------- kinetic members of phase653 (ported; both half-spinors)
    public sealed class Probe
    {
        public readonly List<(int Comp, SignedPerm P, long W)> Terms = new();
        public static Probe Of(int comp, SignedPerm p, long w = 1) { var r = new Probe(); r.Terms.Add((comp, p, w)); return r; }
        public Probe Left(SignedPerm g, long w = 1) { var r = new Probe(); foreach (var (c, p, x) in Terms) r.Terms.Add((c, g.Mul(p), checked(x * w))); return r; }
        public static Probe Sum(params Probe[] ps) { var r = new Probe(); foreach (var p in ps) r.Terms.AddRange(p.Terms); return r; }
        public Probe Scale(long w) { var r = new Probe(); foreach (var (c, p, x) in Terms) r.Terms.Add((c, p, checked(x * w))); return r; }
    }

    private static void AddForm(Op f, Probe l1, IEnumerable<(SignedPerm P, long W)> ker, Probe l2, long coef)
    {
        if (coef == 0) return;
        foreach (var (kp, kw) in ker)
        {
            if (kw == 0) continue;
            foreach (var (c1, p1, w1) in l1.Terms)
            {
                var left = p1.Transpose().Mul(kp);
                foreach (var (c2, p2, w2) in l2.Terms) f.AddBlock(c1, c2, left.Mul(p2), checked(coef * kw * w1 * w2));
            }
        }
    }

    private List<(SignedPerm, long)> BetaSlash(long[] p) => Tangent.Select((a, i) => (Beta.Mul(G[a]), Eta[a] * p[i])).ToList();
    private List<(SignedPerm, long)> BetaOnly() => new() { (Beta, 1) };
    public Probe Nu => Probe.Of(0, Id);
    public Probe Zc(int a) => Probe.Of(a + 1, Id);
    public Probe TraceOf(int[] dirs) => Probe.Sum(dirs.Select(a => Probe.Of(a + 1, G[a], Eta[a])).ToArray());
    private Probe TraceOf(Func<int, Probe> psi, int[] dirs) => Probe.Sum(dirs.Select(a => psi(a).Left(G[a], Eta[a])).ToArray());
    private Probe PDot(Func<int, Probe> psi, long[] p) => Probe.Sum(Tangent.Select((a, i) => psi(a).Scale(Eta[a] * p[i])).ToArray());

    private void AddVectorSpinor(Op f, Func<int, Probe> psi, long[] p, long cDiag, long cCross2, long cTrace)
    {
        var bs = BetaSlash(p);
        foreach (int a in Tangent) AddForm(f, psi(a), bs, psi(a), cDiag * Eta[a]);
        var tr = TraceOf(psi, Tangent);
        AddForm(f, PDot(psi, p), BetaOnly(), tr, cCross2);
        AddForm(f, tr, bs, tr, cTrace);
    }

    private void AddDirac(Op f, Probe chi, long[] p, long c) => AddForm(f, chi, BetaSlash(p), chi, c);

    public static readonly string[] KineticIds = { "M-std", "M-nu-comp", "M-zf-comp", "M-dirac" };

    /// <summary>Symmetric kinetic matrix K(p) = B + B^T of a phase653 member at covariant momentum p (time, x, y, z).</summary>
    public Op Kinetic(string id, long[] p)
    {
        var f = new Op();
        Func<int, Probe> zeta = Zc;
        Probe tauT = TraceOf(Tangent), tr6 = TraceOf(Normal6), tr4 = TraceOf(Normal4);
        void NormalDirac(long c6, long c4)
        {
            foreach (int a in Normal6) AddDirac(f, Zc(a), p, c6);
            foreach (int a in Normal4) AddDirac(f, Zc(a), p, c4);
        }
        switch (id)
        {
            case "M-std":
                AddDirac(f, Nu, p, 1); AddVectorSpinor(f, zeta, p, -1, 2, -1); NormalDirac(1, 1); break;
            case "M-dirac":
                AddDirac(f, Nu, p, 1); AddVectorSpinor(f, zeta, p, -1, 0, 0); NormalDirac(1, 1); break;
            case "M-nu-comp":
            {
                Func<int, Probe> psiNu = a => Probe.Sum(Zc(a).Scale(4), tauT.Left(G[a], -1), Nu.Left(G[a], 1));
                AddVectorSpinor(f, psiNu, p, -1, 2, -1); AddDirac(f, tauT, p, 1); NormalDirac(1, 1); break;
            }
            case "M-zf-comp":
            {
                Probe tauZf = Probe.Sum(tr6.Scale(2), tr4.Scale(-3));
                Func<int, Probe> psiZf = a => Probe.Sum(Zc(a).Scale(4), tauT.Left(G[a], -1), tauZf.Left(G[a], 1));
                AddVectorSpinor(f, psiZf, p, -1, 2, -1); AddDirac(f, Nu, p, 1); AddDirac(f, tauT, p, 1); NormalDirac(60, 60); AddDirac(f, tauZf, p, -1); break;
            }
            default: throw new ArgumentException(id);
        }
        return Op.Lin((1, f), (1, f.Transpose()));
    }

    /// <summary>Dirac kinetic matrix on the listed components only (controls).</summary>
    public Op DiracOn(int[] comps, long[] p)
    {
        var f = new Op();
        foreach (int c in comps) AddDirac(f, Probe.Of(c, Id), p, 1);
        return Op.Lin((1, f), (1, f.Transpose()));
    }

    /// <summary>The same Clifford element acting on the spinor index of the listed components.</summary>
    public Op SpinorOp(IEnumerable<(int Comp, SignedPerm P, long W)> terms)
    {
        var r = new Op();
        foreach (var (c, p, w) in terms) r.AddBlock(c, c, p, w);
        return r;
    }

    /// <summary>2 J_ab acting on all fields (phase645 convention for the vector index).</summary>
    public Op TwoJ(int a, int b)
    {
        var r = new Op();
        var ab = G[a].Mul(G[b]);
        for (int c = 0; c < Op.Comps; c++) r.AddBlock(c, c, ab, 1);
        r.AddBlock(b + 1, a + 1, Id, -2 * Eta[b]);
        r.AddBlock(a + 1, b + 1, Id, 2 * Eta[a]);
        return r;
    }

    /// <summary>Is the bilinear form invariant under the signed-permutation group element (spin part, component signs)?</summary>
    public static bool FormInvariant(Op b, SignedPerm g, int[] eps)
    {
        foreach (var (k, v) in b.E)
        {
            int r = k / Op.Dim, c = k % Op.Dim;
            int ra = r / Op.N, rs = r % Op.N, ca = c / Op.N, cs = c % Op.N;
            long img = b.Get(ra * Op.N + g.T[rs], ca * Op.N + g.T[cs]);
            if (img != v * eps[ra] * g.S[rs] * eps[ca] * g.S[cs]) return false;
        }
        return true;
    }

    /// <summary>Is the bilinear form annihilated by the Lie-algebra element x (x^T B + B x = 0)?</summary>
    public static bool FormAnnihilated(Op b, Op x) => Op.Lin((1, Op.Mul(x.Transpose(), b)), (1, Op.Mul(b, x))).IsZero;
}

/// <summary>Joint eigenbasis of the six commuting order-4 symmetry elements: 64 blocks of dimension 30 on the 1920 coordinates.</summary>
public sealed class Blocks
{
    public readonly int Count, Elements;
    public readonly (int Idx, long Re, long Im)[][][] Basis;   // [block][k] sparse vector
    private readonly int[][] _slot;
    private readonly (long Re, long Im)[][] _coef;
    private readonly int[] _symIdx;
    public long Gram;
    public int Sigma(int block, int k) => (block >> k & 1) == 0 ? 1 : -1;
    /// <summary>Sign label of the symmetry element with index symIndex in Fm.Sym (0 when that element is not used).</summary>
    public int SigmaOf(int block, int symIndex) { int k = Array.IndexOf(_symIdx, symIndex); return k < 0 ? 0 : Sigma(block, k); }

    /// <summary>symIdx: indices into Fm.Sym of the elements used; the rotation about the momentum axis (index 5) must be included.</summary>
    public Blocks(Fm fm, int[] symIdx)
    {
        if (!symIdx.Contains(5)) throw new ArgumentException("the rotation element is required");
        _symIdx = symIdx; Elements = symIdx.Length; Count = 1 << Elements;
        Basis = new (int, long, long)[Count][][]; _slot = new int[Count][]; _coef = new (long, long)[Count][];
        Gram = -1;
        for (int blk = 0; blk < Count; blk++)
        {
            var slot = new int[Op.Dim]; Array.Fill(slot, -1);
            var coef = new (long, long)[Op.Dim];
            var list = new List<(int, long, long)[]>();
            for (int j = 0; j < Op.Dim; j++)
            {
                if (slot[j] >= 0) continue;
                var v = new Dictionary<int, (long Re, long Im)> { [j] = (1, 0) };
                for (int k = 0; k < Elements; k++)
                {
                    var (g, eps) = fm.Sym[symIdx[k]];
                    int sg = Sigma(blk, k);
                    var nv = new Dictionary<int, (long Re, long Im)>(v);
                    foreach (var (idx, z) in v)
                    {
                        int a = idx / Op.N, s = idx % Op.N;
                        int t = a * Op.N + g.T[s];
                        long sign = eps[a] * g.S[s];
                        // add (-i sigma) * sign * z
                        long re = sg * sign * z.Im, im = -sg * sign * z.Re;
                        var o = nv.TryGetValue(t, out var cur) ? cur : (0, 0);
                        nv[t] = (o.Item1 + re, o.Item2 + im);
                    }
                    v = nv.Where(kv => kv.Value.Re != 0 || kv.Value.Im != 0).ToDictionary(kv => kv.Key, kv => kv.Value);
                }
                if (v.Count == 0) continue;
                long norm = v.Values.Sum(z => z.Re * z.Re + z.Im * z.Im);
                if (Gram < 0) Gram = norm; else if (Gram != norm) throw new InvalidOperationException("basis vectors of unequal norm");
                foreach (var (idx, z) in v)
                {
                    if (slot[idx] >= 0) throw new InvalidOperationException("overlapping orbits");
                    slot[idx] = list.Count; coef[idx] = z;
                }
                list.Add(v.Select(kv => (kv.Key, kv.Value.Re, kv.Value.Im)).ToArray());
            }
            Basis[blk] = list.ToArray(); _slot[blk] = slot; _coef[blk] = coef;
        }
    }

    public int Size(int blk) => Basis[blk].Length;
    public int CompOf(int blk, int k) => Basis[blk][k][0].Idx / Op.N;
    public int StateOf(int blk, int k) => Basis[blk][k][0].Idx % Op.N;

    /// <summary>
    /// u_k^dagger O u_l for the block (equal to Gram times the matrix of O in the orthonormal basis). Verifies that O maps the block into itself:
    /// Gram * (O u_l) = sum_k M[k,l] u_k exactly.
    /// </summary>
    public Gz[,] Project(List<(int Row, long V)>[] cols, int blk)
    {
        var basis = Basis[blk]; int n = basis.Length;
        var slot = _slot[blk]; var coef = _coef[blk];
        var m = new Gz[n, n];
        var w = new Dictionary<int, (long Re, long Im)>();
        for (int l = 0; l < n; l++)
        {
            w.Clear();
            foreach (var (c, ure, uim) in basis[l])
            {
                var col = cols[c];
                if (col is null) continue;
                foreach (var (r, v) in col)
                {
                    var o = w.TryGetValue(r, out var cur) ? cur : (0, 0);
                    w[r] = (checked(o.Item1 + v * ure), checked(o.Item2 + v * uim));
                }
            }
            var acc = new (long Re, long Im)[n];
            foreach (var (r, z) in w)
            {
                if (z.Re == 0 && z.Im == 0) continue;
                int k = slot[r];
                if (k < 0) throw new InvalidOperationException("operator leaves the symmetry block");
                var u = coef[r];
                // conj(u) * z
                acc[k] = (checked(acc[k].Re + u.Re * z.Re + u.Im * z.Im), checked(acc[k].Im + u.Re * z.Im - u.Im * z.Re));
            }
            for (int k = 0; k < n; k++) m[k, l] = new Gz(acc[k].Re, acc[k].Im);
            // closure check
            foreach (var (r, z) in w)
            {
                if (z.Re == 0 && z.Im == 0) continue;
                int k = slot[r]; var u = coef[r];
                long ere = checked(acc[k].Re * u.Re - acc[k].Im * u.Im), eim = checked(acc[k].Re * u.Im + acc[k].Im * u.Re);
                if (ere != checked(Gram * z.Re) || eim != checked(Gram * z.Im)) throw new InvalidOperationException("operator does not commute with the symmetry elements");
            }
        }
        return m;
    }
}
