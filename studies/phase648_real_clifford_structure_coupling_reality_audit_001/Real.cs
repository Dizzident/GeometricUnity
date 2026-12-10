using System.Numerics;
using Phase633;
using Phase635;
using Phase645;

namespace Phase648;

/// <summary>Check / table collector shared by all parts.</summary>
public sealed class Log
{
    public readonly List<(string Id, bool Passed, string Detail)> Checks = new();
    public readonly Dictionary<string, object?> Tables = new();
    public readonly Dictionary<string, object> Facts = new();
    public void Check(string id, bool passed, string detail)
    {
        Checks.Add((id, passed, detail));
        Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
    }
    public int I(string key) => (int)Facts[key];
    public bool B(string key) => (bool)Facts[key];
}

/// <summary>Union-find with signs: solves systems whose equations are x_a = +/- x_b or x_a = 0, exactly.</summary>
public sealed class Dsu
{
    private readonly int[] _p;
    private readonly sbyte[] _s;
    private readonly bool[] _dead;
    public Dsu(int n)
    {
        _p = new int[n]; _s = new sbyte[n]; _dead = new bool[n];
        for (int i = 0; i < n; i++) { _p[i] = i; _s[i] = 1; }
    }

    /// <summary>Root r and sign s with x = s * x_r.</summary>
    public (int Root, int Sign) Find(int x)
    {
        int r = x, sign = 1;
        while (_p[r] != r) { sign *= _s[r]; r = _p[r]; }
        int cur = x, cs = sign;
        while (_p[cur] != cur)
        {
            int next = _p[cur]; int ns = cs * _s[cur];
            _p[cur] = r; _s[cur] = (sbyte)cs;
            cur = next; cs = ns;
        }
        return (r, sign);
    }

    /// <summary>Impose x_a = sign * x_b.</summary>
    public void Union(int a, int b, int sign)
    {
        var (ra, sa) = Find(a); var (rb, sb) = Find(b);
        if (ra == rb) { if (sa != sign * sb) _dead[ra] = true; return; }
        _p[ra] = rb; _s[ra] = (sbyte)(sa * sign * sb);
        if (_dead[ra]) _dead[rb] = true;
    }

    public void Kill(int a) => _dead[Find(a).Root] = true;
    public bool Alive(int a) => !_dead[Find(a).Root];
    public bool Same(int a, int b) => Find(a).Root == Find(b).Root;

    /// <summary>Dimension of the solution space: components that are neither contradictory nor forced to zero.</summary>
    public int Dimension(Func<int, bool>? filter = null)
    {
        int c = 0;
        for (int i = 0; i < _p.Length; i++) if (Find(i).Root == i && !_dead[i] && (filter is null || filter(i))) c++;
        return c;
    }
}

/// <summary>Signed permutation on n points: M e_j = S[j] e_{T[j]}.</summary>
public sealed record Sp(int[] T, int[] S)
{
    public int N => T.Length;
}

public static class SpAlg
{
    /// <summary>dim { X : X g = g X for g in commute, X g = -g X for g in anti } by signed union-find.</summary>
    public static int CommutantDim(int n, IEnumerable<Sp> commute, IEnumerable<Sp>? anti = null)
    {
        var d = new Dsu(n * n);
        void Add(Sp g, int c)
        {
            for (int k = 0; k < n; k++) for (int j = 0; j < n; j++) d.Union(g.T[k] * n + g.T[j], k * n + j, c * g.S[k] * g.S[j]);
        }
        foreach (var g in commute) Add(g, 1);
        if (anti is not null) foreach (var g in anti) Add(g, -1);
        return d.Dimension();
    }

    /// <summary>
    /// dim { B : g^T B + B g = 0 for all g } with optional conditions: symmetry (+1 symmetric, -1 antisymmetric)
    /// and type with respect to a complex structure J (+1: J^T B = B J, complex-bilinear; -1: J^T B = -B J, Hermitian type).
    /// </summary>
    public static int BilinearDim(int n, IEnumerable<Sp> gens, int symmetry = 0, Sp? j = null, int jType = 0)
    {
        var d = new Dsu(n * n);
        foreach (var g in gens)
            for (int i = 0; i < n; i++) for (int k = 0; k < n; k++) d.Union(g.T[i] * n + k, i * n + g.T[k], -g.S[i] * g.S[k]);
        if (symmetry != 0)
            for (int i = 0; i < n; i++) for (int k = 0; k < n; k++) d.Union(i * n + k, k * n + i, symmetry);
        if (j is not null && jType != 0)
            for (int i = 0; i < n; i++) for (int k = 0; k < n; k++) d.Union(j.T[i] * n + k, i * n + j.T[k], jType * j.S[i] * j.S[k]);
        return d.Dimension();
    }

    /// <summary>The same two counts by dense rational linear algebra (control for the union-find method).</summary>
    public static int CommutantDimDense(int n, IEnumerable<Sp> commute)
    {
        var rows = new List<Fr[]>();
        foreach (var g in commute)
        {
            var inv = new int[n];
            for (int k = 0; k < n; k++) inv[g.T[k]] = k;
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                {
                    var row = Zero(n * n);
                    row[r * n + g.T[c]] += (Fr)g.S[c];
                    row[inv[r] * n + c] -= (Fr)g.S[inv[r]];
                    rows.Add(row);
                }
        }
        return n * n - Mx.Rank(rows);
    }

    public static int BilinearDimDense(int n, IEnumerable<Sp> gens, int symmetry = 0)
    {
        var rows = new List<Fr[]>();
        foreach (var g in gens)
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                {
                    var row = Zero(n * n);
                    row[g.T[r] * n + c] += (Fr)g.S[r];
                    row[r * n + g.T[c]] += (Fr)g.S[c];
                    rows.Add(row);
                }
        if (symmetry != 0)
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                {
                    var row = Zero(n * n);
                    row[r * n + c] += Fr.One; row[c * n + r] -= (Fr)symmetry;
                    rows.Add(row);
                }
        return n * n - Mx.Rank(rows);
    }

    private static Fr[] Zero(int n) { var v = new Fr[n]; for (int i = 0; i < n; i++) v[i] = Fr.Zero; return v; }
}

/// <summary>Items 1-3 and the reflection analysis, in the explicit real model of Cl(7,7) on R^128 (phase635 / phase645).</summary>
public static class RealStructure
{
    private static readonly ExplicitModel Ex = new();
    private static readonly int[] Even = Enumerable.Range(0, SignedPerm.N).Where(s => BitOperations.PopCount((uint)s) % 2 == 0).ToArray();
    private static readonly int[] EvenIndex = BuildEvenIndex();

    private static int[] BuildEvenIndex()
    {
        var idx = Enumerable.Repeat(-1, SignedPerm.N).ToArray();
        for (int i = 0; i < Even.Length; i++) idx[Even[i]] = i;
        return idx;
    }

    private static Sp Restrict(SignedPerm g)
    {
        var t = new int[64]; var s = new int[64];
        for (int i = 0; i < 64; i++)
        {
            int img = EvenIndex[g.T[Even[i]]];
            if (img < 0) throw new InvalidOperationException("element does not preserve S+");
            t[i] = img; s[i] = g.S[Even[i]];
        }
        return new Sp(t, s);
    }

    /// <summary>+1 / -1 / 0 comparison of two elements on S+ only.</summary>
    private static int RCmp(SignedPerm a, SignedPerm b)
    {
        int sign = 0;
        foreach (int j in Even)
        {
            if (a.T[j] != b.T[j]) return 0;
            int r = a.S[j] * b.S[j];
            if (sign == 0) sign = r; else if (sign != r) return 0;
        }
        return sign;
    }

    private static int Sym(SignedPerm b) => b.Transpose().Cmp(b);

    public static void Run(Log log)
    {
        var g = Ex.G;
        int[] tan = Ex.Tangent, nor = Ex.Normal;
        var id = Ex.Id;
        bool cliff = Ex.CliffordRelations() && Ex.ChargeConjugationRelation();
        log.Check("control-clifford-relations-and-invariant-form", cliff,
            "Cl(7,7) on R^128 (phase635 Fock model, 14 real signed-permutation matrices): {G_a,G_b} = 2 eta_ab and C G_a = G_a^T C for C = e0...e6, all 14 directions. Split as in phase638: time e6, space f4 f5 f6, normal e0..e5 (+) and f0..f3 (-)");

        // ---- generators
        var red = new List<SignedPerm>(); var lor = new List<SignedPerm>(); var intl = new List<SignedPerm>(); var mixed = new List<SignedPerm>(); var all = new List<SignedPerm>();
        for (int a = 0; a < 14; a++)
            for (int b = a + 1; b < 14; b++)
            {
                var ab = g[a].Mul(g[b]);
                all.Add(ab);
                bool ta = tan.Contains(a), tb = tan.Contains(b);
                if (ta && tb) { lor.Add(ab); red.Add(ab); }
                else if (!ta && !tb) { intl.Add(ab); red.Add(ab); }
                else mixed.Add(ab);
            }

        // ---- item 1: the complex structure
        var J = Ex.Prod(g[6], g[11], g[12], g[13]);
        var w10 = Ex.Monomial(nor);
        bool jsq = J.Mul(J).Cmp(id) == -1;
        bool jComm = red.All(x => J.Mul(x).Cmp(x.Mul(J)) == 1);
        bool jAnti = mixed.All(x => J.Mul(x).Cmp(x.Mul(J)) == -1);
        int jVsW10 = RCmp(J, w10);
        bool jEven = J.BlockType(Ex.Parity) == 1;
        // boosts are -J times rotations: e6 f_i = c J f_j f_k
        var boostRel = new List<string>(); bool boostOk = true;
        int[] sp = { 11, 12, 13 };
        for (int i = 0; i < 3; i++)
        {
            int j1 = sp[(i + 1) % 3], j2 = sp[(i + 2) % 3];
            int c = g[6].Mul(g[sp[i]]).Cmp(J.Mul(g[j1]).Mul(g[j2]));
            boostOk &= c != 0;
            boostRel.Add($"e6 f{sp[i] - 7} = {(c > 0 ? "+" : "-")} J f{j1 - 7} f{j2 - 7}");
        }
        log.Check("complex-structure-is-the-tangent-volume-element", jsq && jComm && jAnti && jVsW10 != 0 && jEven && boostOk,
            $"J = e6 f4 f5 f6 (the four-dimensional volume element, a real signed permutation): J^2 = -1 ({jsq}); preserves S+ ({jEven}); commutes with all 51 generators of so(1,3)+so(6,4) ({jComm}); anticommutes with all 40 mixed generators ({jAnti}), so it is not a Spin(7,7) invariant; on S+ it equals {(jVsW10 > 0 ? "+" : "-")} the normal volume element e0..e5 f0..f3. Boosts are J times rotations as exact identities ({string.Join("; ", boostRel)}): so(1,3) acts J-linearly through one chirality");

        var redS = red.Select(Restrict).ToList(); var lorS = lor.Select(Restrict).ToList(); var intS = intl.Select(Restrict).ToList(); var allS = all.Select(Restrict).ToList();
        var jS = Restrict(J);
        int cAll = SpAlg.CommutantDim(64, allS), cRed = SpAlg.CommutantDim(64, redS), cLor = SpAlg.CommutantDim(64, lorS), cInt = SpAlg.CommutantDim(64, intS);
        int antiLinear = SpAlg.CommutantDim(64, redS, new[] { jS });
        log.Facts["commutantReduced"] = cRed;
        log.Check("commutant-dimensions-on-real-half-spinor", cAll == 1 && cRed == 2 && cLor == 512 && cInt == 8 && antiLinear == 0,
            $"real dimension of the commutant on S+ = R^64, by exact solution of X g = g X: so(7,7): {cAll} (real type); so(1,3)+so(6,4): {cRed} (= span of 1 and J: complex type); so(1,3) alone: {cLor} (= M_16(C): 16 copies of one complex two-component spinor); so(6,4) alone: {cInt} (= M_2(C): 2 copies of one complex 16). Hence (S+, J) = (2,1) (x) 16 with 2 x 16 = 32 complex = 64 real dimensions. Equivariant J-antilinear maps: {antiLinear}: there is no invariant real structure on the complex 32, i.e. no Majorana-type condition and nothing further to impose: one real S+ field IS one unconstrained complex left-handed 16");

        // ---- bilinear forms
        int bilRed = SpAlg.BilinearDim(64, redS), bilAll = SpAlg.BilinearDim(64, allS);
        int bilInt = SpAlg.BilinearDim(64, intS), bilIntSym = SpAlg.BilinearDim(64, intS, 1), bilIntAsym = SpAlg.BilinearDim(64, intS, -1);
        int bilLor = SpAlg.BilinearDim(64, lorS), bilLorSym = SpAlg.BilinearDim(64, lorS, 1), bilLorAsym = SpAlg.BilinearDim(64, lorS, -1);
        int bilLorJb = SpAlg.BilinearDim(64, lorS, 0, jS, 1), bilLorJh = SpAlg.BilinearDim(64, lorS, 0, jS, -1);
        var C = Ex.C;
        bool kinAnti = tan.All(m => Sym(C.Mul(g[m])) == -1 && C.Mul(g[m]).BlockType(Ex.Parity) == 1);
        bool kinSym = tan.All(m => Sym(C.Mul(g[m]).Mul(J)) == 1);
        bool kinInv = tan.All(m => intl.All(x => x.Transpose().Mul(C.Mul(g[m])).Cmp(C.Mul(g[m]).Mul(x)) == -1));
        log.Facts["lorentzScalarBilinears"] = bilLor;
        log.Check("invariant-bilinear-forms-on-real-half-spinor", bilRed == 0 && bilAll == 0 && bilInt == 8 && bilIntSym == 4 && bilIntAsym == 4 && kinAnti && kinSym && kinInv,
            $"exact solution of g^T B + B g = 0 on S+: invariant under so(1,3)+so(6,4): {bilRed} (no bare mass term); under so(7,7): {bilAll}; under so(6,4) alone: {bilInt} = two Lorentz vectors, {bilIntAsym} antisymmetric + {bilIntSym} symmetric as matrices. Explicitly C gamma^mu is antisymmetric on S+ ({kinAnti}) and so(6,4)-invariant ({kinInv}): for one anticommuting real field it is a total derivative (phase638 item 1); C gamma^mu J is symmetric ({kinSym}): the kinetic term of a real half-spinor contains J, i.e. the tangent orientation");
        log.Check("lorentz-scalar-bilinears-count", bilLor == 512 && bilLorSym == 240 && bilLorAsym == 272 && bilLorJb == 512 && bilLorJh == 0,
            $"so(1,3)-invariant bilinear forms on S+: {bilLor} = 2 x 256 (hand: (2,1)x(2,1) contains one scalar, times 16 x 16, real and imaginary parts); symmetric {bilLorSym}, antisymmetric {bilLorAsym}; J-bilinear (J^T B = B J, 'psi psi' type) {bilLorJb}, J-Hermitian type {bilLorJh}: every Lorentz-scalar bilinear is the real part of a complex-bilinear form on the complex 32");

        // ---- normal monomials and the form action
        var gam = new SignedPerm[1024];
        gam[0] = id;
        for (int m = 1; m < 1024; m++)
        {
            int high = 31 - BitOperations.LeadingZeroCount((uint)m);
            gam[m] = gam[m & ~(1 << high)].Mul(g[nor[high]]);
        }
        int full = 1023;
        var odd = Enumerable.Range(0, 1024).Where(m => BitOperations.PopCount((uint)m) % 2 == 1).ToArray();
        var oddIndex = Enumerable.Repeat(-1, 1024).ToArray();
        for (int i = 0; i < odd.Length; i++) oddIndex[odd[i]] = i;

        // basis B_A = C Gamma_A: Lorentz invariant, preserves S+, mutually orthogonal for the trace form on S+
        var bs = odd.Select(m => C.Mul(gam[m])).ToArray();
        bool basisInv = bs.All(b => b.BlockType(Ex.Parity) == 1 && lor.All(x => x.Transpose().Mul(b).Cmp(b.Mul(x)) == -1));
        var bsR = bs.Select(Restrict).ToArray();
        bool orth = true;
        for (int i = 0; i < 512 && orth; i++)
            for (int k = i; k < 512; k++)
            {
                int tr = 0;
                for (int j = 0; j < 64; j++) if (bsR[i].T[j] == bsR[k].T[j]) tr += bsR[i].S[j] * bsR[k].S[j];
                if (tr != (i == k ? 64 : 0)) { orth = false; break; }
            }
        var symByDeg = new SortedDictionary<int, int>(); bool symUniform = true;
        for (int i = 0; i < 512; i++)
        {
            int deg = BitOperations.PopCount((uint)odd[i]); int sy = Sym(bs[i]);
            if (symByDeg.TryGetValue(deg, out int old)) symUniform &= old == sy; else symByDeg[deg] = sy;
        }
        log.Check("lorentz-scalar-bilinears-are-the-odd-normal-monomials", basisInv && orth && odd.Length == bilLor && symUniform,
            $"the 512 forms B_A = C Gamma_A (A an odd subset of the ten normal directions: 10 + 120 + 252 + 120 + 10) preserve S+, are so(1,3)-invariant ({basisInv}) and mutually orthogonal with norm 64 for the trace form on S+ ({orth}): they are a basis of the {bilLor}-dimensional space of Lorentz-scalar bilinears. Matrix symmetry by degree (+1 symmetric, -1 antisymmetric): {string.Join(", ", symByDeg.Select(kv => $"{kv.Key}: {kv.Value}"))}; for anticommuting fields the family matrix has the opposite symmetry (symmetric for degrees 1, 5, antisymmetric for degree 3)");

        // duality: B_A J = +/- B_{complement}
        bool dualOk = true;
        foreach (int m in odd) dualOk &= RCmp(C.Mul(gam[m]).Mul(J), C.Mul(gam[full ^ m])) != 0;
        log.Check("j-twist-equals-hodge-dual-coupling", dualOk,
            "on S+: C Gamma_A J = +/- C Gamma_{complement of A} for all 512 odd normal subsets A: the second real invariant of a k-form is its coupling through the Hodge-dual (10-k)-form; the 'phase' of a coupling is the mixing angle between the two");

        // signs of the so(6,4) action on monomials: (1/2)[G_a G_b, Gamma_A] = s Gamma_{A xor ab} when exactly one of a, b lies in A
        var pairs = new List<(int a, int b)>();
        for (int a = 0; a < 10; a++) for (int b = a + 1; b < 10; b++) pairs.Add((a, b));
        var sgn = new sbyte[pairs.Count][];
        bool actionOk = true;
        for (int p = 0; p < pairs.Count; p++)
        {
            var (a, b) = pairs[p];
            var ab = g[nor[a]].Mul(g[nor[b]]);
            sgn[p] = new sbyte[1024];
            for (int m = 0; m < 1024; m++)
            {
                bool split = (((m >> a) ^ (m >> b)) & 1) == 1;
                var left = ab.Mul(gam[m]);
                int comm = left.Cmp(gam[m].Mul(ab));
                actionOk &= comm == (split ? -1 : 1);
                if (!split) continue;
                int s = left.Cmp(gam[m ^ (1 << a) ^ (1 << b)]);
                actionOk &= s != 0;
                sgn[p][m] = (sbyte)s;
            }
        }
        log.Check("control-form-action-from-clifford-commutators", actionOk,
            "for all 45 normal pairs and all 1024 normal monomials: G_a G_b commutes with Gamma_A when it does not split A and anticommutes otherwise, and then G_a G_b Gamma_A = +/- Gamma_{A xor ab}: the so(6,4) action on the bilinears B_A = C Gamma_A (C[g, Gamma_A]) is the form action, with exact signs taken from the matrices");

        // ---- item 2: equivariant maps Lambda^k -> Lorentz-scalar bilinears
        bool IsCompact((int a, int b) pr) => (pr.a < 6) == (pr.b < 6);
        var compactIdx = Enumerable.Range(0, pairs.Count).Where(p => IsCompact(pairs[p])).ToArray();
        var allIdx = Enumerable.Range(0, pairs.Count).ToArray();
        (SortedDictionary<int, int> byTarget, int total, bool idAlive, bool dualAlive, bool distinct) Hom(int k, int[] use)
        {
            var src = Enumerable.Range(0, 1024).Where(m => BitOperations.PopCount((uint)m) == k).ToArray();
            var d = new Dsu(src.Length * 512);
            foreach (int p in use)
            {
                var (a, b) = pairs[p]; int flip = (1 << a) ^ (1 << b);
                var srcIndex = new Dictionary<int, int>();
                for (int i = 0; i < src.Length; i++) srcIndex[src[i]] = i;
                for (int i = 0; i < src.Length; i++)
                {
                    int I = src[i];
                    bool iSplit = (((I >> a) ^ (I >> b)) & 1) == 1;
                    for (int q = 0; q < 512; q++)
                    {
                        int A = odd[q];
                        bool aSplit = (((A >> a) ^ (A >> b)) & 1) == 1;
                        if (iSplit != aSplit) { d.Kill(i * 512 + q); continue; }
                        if (!iSplit) continue;
                        // s_I t[A, I xor ab] = s_{A xor ab} t[A xor ab, I]
                        d.Union(srcIndex[I ^ flip] * 512 + q, i * 512 + oddIndex[A ^ flip], sgn[p][I] * sgn[p][A ^ flip]);
                    }
                }
            }
            var by = new SortedDictionary<int, int>();
            foreach (int deg in new[] { 1, 3, 5, 7, 9 })
            {
                int c = d.Dimension(node => BitOperations.PopCount((uint)odd[node % 512]) == deg);
                if (c != 0) by[deg] = c;
            }
            int n0 = 0 * 512 + oddIndex[src[0]], n1 = 0 * 512 + oddIndex[full ^ src[0]];
            return (by, by.Values.Sum(), d.Alive(n0), d.Alive(n1), !d.Same(n0, n1));
        }

        var homRows = new List<object>(); bool homOk = true, endOk = true;
        var endExpect = new Dictionary<int, int> { [1] = 1, [3] = 1, [5] = 2 };
        var compactDims = new Dictionary<int, int>();
        foreach (int k in new[] { 1, 3, 5 })
        {
            var full64 = Hom(k, allIdx);
            var comp = Hom(k, compactIdx);
            compactDims[k] = comp.total;
            int endo = full64.byTarget.GetValueOrDefault(k, 0);
            bool targets = full64.byTarget.Keys.All(p => p == k || p == 10 - k);
            homOk &= full64.total == 2 && full64.idAlive && full64.dualAlive && full64.distinct && targets;
            endOk &= endo == endExpect[k];
            log.Facts[$"realInvariants{k}"] = full64.total;
            homRows.Add(new
            {
                formDegree = k,
                realInvariantsUnderReducedSymmetry = full64.total,
                byTargetDegree = full64.byTarget.ToDictionary(kv => $"Lambda^{kv.Key}", kv => kv.Value),
                theTwoInvariants = "Phi^I chi1^T (C Gamma_I) chi2 and Phi^I chi1^T (C Gamma_I J) chi2 (= coupling through the Hodge dual form)",
                complexLanguage = "Re[ y (16 16 Phi) ] with y = h + i h' an arbitrary complex number: both real and imaginary parts of y are real invariants",
                couplingPhaseFixedByRealStructure = full64.total == 1,
                endomorphismsOfTheFormFieldCommutingWithSo64 = endo,
                phaseAbsorbableByCovariantFieldRedefinition = endo == 2,
                realInvariantsIfOnlyTheCompactAlgebraSo6PlusSo4IsRequired = comp.total,
                compactByTargetDegree = comp.byTarget.ToDictionary(kv => $"Lambda^{kv.Key}", kv => kv.Value),
                evidence = "computed: exact solution of the invariance equations (every equation has at most two terms; signed union-find)",
            });
        }
        log.Tables["realTrilinearInvariants"] = homRows;
        log.Check("two-real-trilinear-invariants-per-form-degree", homOk,
            "so(1,3)+so(6,4)-invariant real trilinears (real spinor) x (real spinor) x (real normal k-form): k = 1: " + log.I("realInvariants1") + ", k = 3: " + log.I("realInvariants3") + ", k = 5: " + log.I("realInvariants5") +
            ". In each case the solution space is spanned by the direct coupling B_I and the J-twisted (Hodge-dual) coupling B_I J, in distinct components. TWO real dimensions per form degree: the complex coupling is an arbitrary complex number. The real structure does NOT fix its phase");
        log.Check("form-field-endomorphisms", endOk,
            "so(6,4)-equivariant endomorphisms of the real form field: Lambda^1: 1, Lambda^3: 1, Lambda^5: 2 (identity and Hodge star, which squares to -1 in signature (6,4)). Only the five-form can absorb the phase of its coupling by a covariant field redefinition; that redefinition is a symmetry only if the bosonic action allows it. With only the compact algebra so(6)+so(4) required the invariant counts rise to " +
            string.Join(", ", compactDims.Select(kv => $"k = {kv.Key}: {kv.Value}")) + " (the form field splits into several irreducibles, each with its own pair)");

        // ---- reflections (CP type)
        int plusCount = 0, minusCount = 0; bool refOk = true; bool couplingRule = true, kineticRule = true;
        foreach (int t in tan)
            for (int ni = 0; ni < 10; ni++)
            {
                int n = nor[ni];
                var R = g[t].Mul(g[n]);
                int sq = R.Mul(R).Cmp(id);
                int etaProd = Ex.Eta[t] * Ex.Eta[n];
                refOk &= sq == -etaProd && R.Mul(J).Cmp(J.Mul(R)) == -1 && R.BlockType(Ex.Parity) == 1;
                refOk &= red.All(x => R.Mul(x).Cmp(x.Mul(R)) != 0);
                if (sq == 1) plusCount++; else minusCount++;
                if (etaProd != -1) continue;
                var Rt = R.Transpose();
                refOk &= Rt.Mul(C).Mul(R).Cmp(C) == -1;
                foreach (int m in tan)
                {
                    int vec = m == t ? -1 : 1;
                    var k1 = C.Mul(g[m]).Mul(J); var k0 = C.Mul(g[m]);
                    kineticRule &= Rt.Mul(k1).Mul(R).Cmp(k1) == vec && Rt.Mul(k0).Mul(R).Cmp(k0) == -vec;
                }
                foreach (int m in odd)
                {
                    int refl = ((m >> ni) & 1) == 1 ? -1 : 1;
                    var b = C.Mul(gam[m]); var bj = b.Mul(J);
                    couplingRule &= Rt.Mul(b).Mul(R).Cmp(b) == -refl && Rt.Mul(bj).Mul(R).Cmp(bj) == refl;
                }
            }
        log.Facts["reflectionsSquarePlus"] = plusCount;
        log.Check("reflection-elements-are-antilinear-and-select-one-invariant", refOk && kineticRule && couplingRule && plusCount == 22 && minusCount == 18,
            $"R = G_t G_n (one tangent, one normal direction; even, preserves S+): anticommutes with J (J-antilinear), normalises so(1,3)+so(6,4), R^2 = -eta_t eta_n: {plusCount} of the 40 square to +1 (time with a negative normal direction, or space with a positive one) and {minusCount} to -1. For the {plusCount}: R^T C R = -C; the kinetic form C gamma^mu J transforms as a true vector under the tangent reflection and C gamma^mu with the opposite sign ({kineticRule}); every B_I goes to -(reflection sign of I) B_I and every B_I J to +(reflection sign) B_I J, for all 512 I ({couplingRule}). In complex language R is a CP-type map (antilinear, spatial reflection, twisted by an internal reflection). Requiring R-invariance, with each form field of definite reflection type, allows exactly ONE of the two real invariants per form degree and forbids the family-antisymmetric kinetic mixing");

        // ---- item 3: family space
        var forms = new (string Name, int Degree, int[][] Samples)[]
        {
            ("one-form (vector 10)", 1, new[] { new[] { 0 }, new[] { 7 }, new[] { 5 } }),
            ("three-form (120)", 3, new[] { new[] { 0, 1, 2 }, new[] { 0, 7, 8 }, new[] { 3, 9, 10 } }),
            ("five-form (126 + conjugate)", 5, new[] { new[] { 0, 1, 2, 3, 4 }, new[] { 0, 2, 4, 7, 9 }, new[] { 1, 5, 7, 8, 10 } }),
        };
        var famRows = new List<object>(); bool famOk = true;
        foreach (var (name, degree, samples) in forms)
        {
            int rankH = -1, rankHp = -1, entriesCount = -1, es = 0; bool consistent = true, dualBase = true;
            long[][]? rowsH = null, rowsHp = null;
            foreach (var smp in samples)
            {
                var m = Ex.FamilyMatrices(smp);
                var dualIdx = smp.Concat(tan).ToArray();
                var md = Ex.FamilyMatrices(dualIdx);
                var (sy, bl) = Ex.BaseFormType(smp);
                var (syd, bld) = Ex.BaseFormType(dualIdx);
                dualBase &= C.Mul(Ex.Monomial(dualIdx)).Cmp(C.Mul(Ex.Monomial(smp)).Mul(J)) == 1;
                if (m is null || md is null || sy == 0 || sy != syd || bl != 1 || bld != 1) { consistent = false; continue; }
                int e = -sy;
                var entries = new List<(int I, int K)>();
                for (int i = 0; i < 3; i++) for (int k = i; k < 3; k++) if (e == 1 || i != k) entries.Add((i, k));
                long[][] Rows(long[][,] mm) => mm.Select(x => entries.Select(en => x[en.I, en.K] + e * x[en.K, en.I]).ToArray()).ToArray();
                var r1 = Rows(m); var r2 = Rows(md);
                int k1 = ExplicitModel.RankOf(r1.Select(r => (long[])r.Clone()).ToArray()), k2 = ExplicitModel.RankOf(r2.Select(r => (long[])r.Clone()).ToArray());
                if (rankH < 0) { rankH = k1; rankHp = k2; entriesCount = entries.Count; es = e; rowsH = r1; rowsHp = r2; }
                else
                {
                    consistent &= rankH == k1 && rankHp == k2 && es == e;
                    for (int s = 0; s < r1.Length; s++) consistent &= r1[s].SequenceEqual(rowsH![s]) && r2[s].SequenceEqual(rowsHp![s]);
                }
            }
            famOk &= consistent && dualBase && rankH == entriesCount && rankHp == entriesCount;
            log.Facts[$"familyEntries{degree}"] = entriesCount;
            log.Facts[$"familyRankDirect{degree}"] = rankH;
            log.Facts[$"familyRankDual{degree}"] = rankHp;
            famRows.Add(new
            {
                orderParameter = name, formDegree = degree,
                familyMatrixSymmetry = es == 1 ? "symmetric" : "antisymmetric",
                independentEntries = entriesCount,
                realInvariantsPerEntryUnderReducedSymmetry = 2,
                realInvariantsTotalUnderReducedSymmetry = 2 * entriesCount,
                rankFromTheEightOrientationFreeStructures = new { onDirectCouplingsH = rankH, onJTwistedCouplingsHPrime = 0 },
                rankFromTheEightDualStructures = new { onDirectCouplingsH = 0, onJTwistedCouplingsHPrime = rankHp },
                rankFromAllSixteen = rankH + rankHp,
                directStructureEntries = rowsH, dualStructureEntries = rowsHp,
                sameForAllSampledMonomials = consistent,
                reading = "under the reduced symmetry each entry is a free complex number H_ij = h_ij + i h'_ij; the orientation-free 14D-covariant structures reach only the real part",
                evidence = "computed (phase645 reduction code, linked; dual structures = the same eight with Phi replaced by Phi wedge the tangent volume form)",
            });
        }
        log.Tables["familySpaceCouplings"] = famRows;
        log.Check("family-entries-real-or-complex", famOk,
            "three families (nu, tangent trace, normal trace), entries of the family matrix per form degree 1 / 3 / 5: " +
            $"{log.I("familyEntries1")} / {log.I("familyEntries3")} / {log.I("familyEntries5")}. The eight 14D-covariant structures of phase645 reduce to exact multiples of the direct form C Gamma_I only: rank {log.I("familyRankDirect1")} / {log.I("familyRankDirect3")} / {log.I("familyRankDirect5")} on h, 0 on h'. Their eight duals (Phi -> Phi wedge tangent volume; base form exactly C Gamma_I J) give rank {log.I("familyRankDual1")} / {log.I("familyRankDual3")} / {log.I("familyRankDual5")} on h'. So: real coefficients if the orientation is not used, free complex coefficients (twice as many real invariants) under the reduced symmetry");

        // ---- orientation-free kinetic structures
        int[][] sec = { Array.Empty<int>(), tan, nor };
        string[] kinIds =
        {
            "K2: nu^T C d^a zeta_a", "K3: nu^T C G^a G^b d_a zeta_b", "K3': nu^T C G^b G^a d_a zeta_b", "K4: zeta_a^T C G^b d_b zeta^a",
            "K5: zeta_a^T C G^a G^b G^c d_b zeta_c", "K6: zeta_a^T C G^c G^b G^a d_b zeta_c", "K7: zeta_a^T C G^a d^b zeta_b", "K8: zeta_a^T C G^b d^a zeta_b",
        };
        long[][,]? kinFirst = null; bool kinMultiple = true, kinSame = true;
        foreach (int mu in tan)
        {
            var baseForm = C.Mul(g[mu]);
            var res = new long[kinIds.Length][,];
            for (int s = 0; s < res.Length; s++) res[s] = new long[3, 3];
            long Rat(LM m) { var c = m.Ratio(baseForm); if (c is null) { kinMultiple = false; return 0; } return c.Value; }
            res[0][0, 1] = 1;
            for (int j = 1; j <= 2; j++)
            {
                var k3 = new LM(); var k3p = new LM();
                foreach (int b in sec[j])
                {
                    k3.AddPerm(Ex.Prod(C, g[mu], g[b], g[b]), Ex.Eta[b]);
                    k3p.AddPerm(Ex.Prod(C, g[b], g[mu], g[b]), Ex.Eta[b]);
                }
                res[1][0, j] = Rat(k3); res[2][0, j] = Rat(k3p);
            }
            for (int i = 1; i <= 2; i++)
            {
                var k4 = new LM(); var k7 = new LM();
                foreach (int a in sec[i])
                {
                    k4.AddPerm(Ex.Prod(g[a].Transpose(), C, g[mu], g[a]), Ex.Eta[a]);
                    k7.AddPerm(Ex.Prod(g[a].Transpose(), C, g[a], g[mu]), Ex.Eta[a]);
                }
                res[3][i, i] = Rat(k4); res[6][i, 1] = Rat(k7);
                for (int j = 1; j <= 2; j++)
                {
                    var k5 = new LM(); var k6 = new LM(); var k8 = new LM();
                    foreach (int c in sec[j])
                    {
                        foreach (int a in sec[i])
                        {
                            long e = Ex.Eta[a] * Ex.Eta[c];
                            k5.AddPerm(Ex.Prod(g[a].Transpose(), C, g[a], g[mu], g[c], g[c]), e);
                            k6.AddPerm(Ex.Prod(g[a].Transpose(), C, g[c], g[mu], g[a], g[c]), e);
                        }
                        if (i == 1) k8.AddPerm(Ex.Prod(g[mu].Transpose(), C, g[c], g[c]), Ex.Eta[c]);
                    }
                    res[4][i, j] = Rat(k5); res[5][i, j] = Rat(k6);
                    if (i == 1) res[7][i, j] = Rat(k8);
                }
            }
            if (kinFirst is null) kinFirst = res;
            else for (int s = 0; s < res.Length; s++) for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) kinSame &= res[s][i, j] == kinFirst[s][i, j];
        }
        // anticommuting fields and an antisymmetric base form: only the antisymmetric part of the family matrix survives
        (int, int)[] offDiag = { (0, 1), (0, 2), (1, 2) };
        var kinRows = kinFirst!.Select(m => offDiag.Select(e => m[e.Item1, e.Item2] - m[e.Item2, e.Item1]).ToArray()).ToArray();
        int kinRank = ExplicitModel.RankOf(kinRows.Select(r => (long[])r.Clone()).ToArray());
        log.Facts["kineticOrientationFreeRank"] = kinRank;
        log.Tables["orientationFreeKineticStructures"] = new
        {
            statement = "every structure reduces to kappa_ij chi_i^T (C gamma^mu) d_mu chi_j with the same kappa for all four tangent directions; C gamma^mu is antisymmetric, so for anticommuting fields only kappa - kappa^T survives: a real antisymmetric 3 x 3 family matrix, i.e. the Hermitian form i (kappa - kappa^T) with eigenvalues (+x, -x, 0)",
            structures = kinIds.Select((id2, s) => new { structure = id2, antisymmetricEntriesNuT_NuN_TN = kinRows[s] }).ToList(),
            spanRank = kinRank,
            consequence = "no orientation-free first-order action gives three (or even two same-sign) propagating families from real fields: one family has no kinetic term and one has the wrong sign. The healthy kinetic term C gamma^mu J uses the tangent volume element. 'Do not use the orientation' is therefore not an available principle (proved for all contraction structures by reflection covariance: a contraction of G's and C with only the metric is a true vector, C gamma^mu J is not; computed for the eight listed)",
        };
        log.Check("orientation-free-kinetic-structures-cannot-carry-three-families", kinMultiple && kinSame && kinRank <= 3 && kinRank >= 1,
            $"eight 14D-covariant first-order structures built with C and G^a only: every block is an exact multiple of C gamma^mu ({kinMultiple}), identical for the four tangent directions ({kinSame}); only the family-antisymmetric part survives (span rank {kinRank} of 3). A 3 x 3 antisymmetric kinetic matrix has rank at most 2 and indefinite sign: the positive kinetic term requires C gamma^mu J");

        // ---- toy control
        var qi = new Sp(new[] { 1, 0, 3, 2 }, new[] { 1, -1, 1, -1 });
        var qj = new Sp(new[] { 2, 3, 0, 1 }, new[] { 1, -1, -1, 1 });
        var qk = new Sp(new[] { 3, 2, 1, 0 }, new[] { 1, 1, -1, -1 });
        var ri = new Sp(new[] { 1, 0, 3, 2 }, new[] { 1, -1, -1, 1 });
        bool quat = true;
        {
            // L_i L_j = L_k, squares -1, R_i commutes with the left multiplications
            Sp Mul(Sp a, Sp b) => new(Enumerable.Range(0, 4).Select(x => a.T[b.T[x]]).ToArray(), Enumerable.Range(0, 4).Select(x => b.S[x] * a.S[b.T[x]]).ToArray());
            bool Eq(Sp a, Sp b, int s) => a.T.SequenceEqual(b.T) && Enumerable.Range(0, 4).All(x => a.S[x] == s * b.S[x]);
            var one = new Sp(new[] { 0, 1, 2, 3 }, new[] { 1, 1, 1, 1 });
            quat = Eq(Mul(qi, qj), qk, 1) && Eq(Mul(qi, qi), one, -1) && Eq(Mul(qj, qj), one, -1) && Eq(Mul(qk, qk), one, -1) && Eq(Mul(ri, ri), one, -1)
                && new[] { qi, qj, qk }.All(q => Eq(Mul(q, ri), Mul(ri, q), 1));
        }
        var su2 = new[] { qi, qj, qk }; var u2 = new[] { qi, qj, qk, ri };
        int tc1 = SpAlg.CommutantDim(4, su2), tc2 = SpAlg.CommutantDim(4, u2);
        int tb1 = SpAlg.BilinearDim(4, su2), tb1s = SpAlg.BilinearDim(4, su2, 1), tb1a = SpAlg.BilinearDim(4, su2, -1);
        int tb2 = SpAlg.BilinearDim(4, u2), tb2s = SpAlg.BilinearDim(4, u2, 1), tb2a = SpAlg.BilinearDim(4, u2, -1);
        int tb1jb = SpAlg.BilinearDim(4, su2, 0, ri, 1), tb1jh = SpAlg.BilinearDim(4, su2, 0, ri, -1), tb2jb = SpAlg.BilinearDim(4, u2, 0, ri, 1);
        bool dense = SpAlg.CommutantDimDense(4, su2) == tc1 && SpAlg.CommutantDimDense(4, u2) == tc2
            && SpAlg.BilinearDimDense(4, su2) == tb1 && SpAlg.BilinearDimDense(4, su2, 1) == tb1s && SpAlg.BilinearDimDense(4, su2, -1) == tb1a
            && SpAlg.BilinearDimDense(4, u2) == tb2 && SpAlg.BilinearDimDense(4, u2, 1) == tb2s && SpAlg.BilinearDimDense(4, u2, -1) == tb2a;
        bool toyOk = quat && tc1 == 4 && tc2 == 2 && tb1 == 4 && tb1s == 1 && tb1a == 3 && tb2 == 2 && tb2s == 1 && tb2a == 1 && tb1jb == 2 && tb1jh == 2 && tb2jb == 0 && dense;
        log.Facts["toyOk"] = toyOk;
        log.Tables["toyRealStructure"] = new
        {
            model = "R^4 = quaternions = C^2; su(2) = left multiplication by i, j, k; commuting complex structure = right multiplication by i",
            su2 = new { commutant = tc1, invariantBilinearForms = tb1, symmetric = tb1s, antisymmetric = tb1a, complexBilinearType = tb1jb, hermitianType = tb1jh },
            u2 = new { commutant = tc2, invariantBilinearForms = tb2, symmetric = tb2s, antisymmetric = tb2a, complexBilinearType = tb2jb },
            knownAnswer = "su(2) on C^2 is of quaternionic type: commutant H (4), real invariant bilinears 4 = norm + 3 Kaehler forms, of which the complex-bilinear ones (Re and Im of epsilon) are 2; adding the u(1): complex type, commutant C (2), invariants = Re and Im of the Hermitian form (2), no complex-bilinear invariant",
            unionFindEqualsDenseRationalLinearAlgebra = dense,
        };
        log.Check("control-toy-real-four-dimensional-representation", toyOk,
            $"R^4 = C^2 with the quaternion units (relations verified: {quat}). su(2): commutant {tc1}, real invariant bilinear forms {tb1} ({tb1s} symmetric + {tb1a} antisymmetric), complex-bilinear type {tb1jb}, Hermitian type {tb1jh}. With the commuting complex structure: commutant {tc2}, invariant bilinears {tb2} ({tb2s} + {tb2a}), complex-bilinear {tb2jb}. All equal the known answers, and the union-find solver agrees with dense rational elimination on every count ({dense})");
    }
}
