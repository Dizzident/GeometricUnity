using Tensor = System.Collections.Generic.Dictionary<(int Form, int Blade), Scalar>;
using PairMatrix = System.Collections.Generic.Dictionary<(int Row, int Column), long>;

namespace Phase632;

/// <summary>
/// Known-answer controls that go through the frozen Phase591/592 exact algebra (linked ExactAlgebra.cs):
/// sign-convention parity, table-versus-literal-chain parity, and the Riemann-type subspace reproduction.
/// </summary>
public static class Controls
{
    public static (bool Passed, long Cases) SignParity(Geo g)
    {
        if (g.N != 14 || g.P != 7) throw new InvalidOperationException("upstream algebra is fixed to signature (7,7)");
        bool ok = true; long cases = 0;
        for (int mask = 0; mask < g.Dim; mask++)
        {
            ok &= g.HodgeSign(mask) == Algebra.HodgeSign(mask); cases++;
            int r = Geo.Deg(mask);
            ok &= g.HodgeSign(mask) * g.HodgeSign(g.Full ^ mask) == ((r * (14 - r) + 7) % 2 == 0 ? 1 : -1);
        }
        ok &= g.BladeSign(g.Full, g.Full) == 1 && g.HodgeSign(g.Full) == -1;
        var small = new List<int>();
        for (int a = 0; a < 14; a++) small.Add(1 << a);
        for (int p = 0; p < g.NPairs; p++) small.Add(g.PairMask[p]);
        foreach (int s in small)
            for (int mask = 0; mask < g.Dim; mask++)
            {
                int word = Algebra.WordProductSign(s, mask);
                ok &= g.BladeSign(s, mask) == word && Algebra.BladeSign(s, mask) == word;
                ok &= g.BladeSign(mask, s) == Algebra.BladeSign(mask, s);
                ok &= g.BladeSign(g.Full ^ s, mask) == Algebra.BladeSign(g.Full ^ s, mask) && g.BladeSign(mask, g.Full ^ s) == Algebra.BladeSign(mask, g.Full ^ s);
                cases += 4;
            }
        return (ok, cases);
    }

    private static Tensor OmegaLeft(Tensor t)
    {
        var r = new Tensor();
        foreach (var x in t) Algebra.Put(r, (x.Key.Form, 0x3fff ^ x.Key.Blade), x.Value * Algebra.BladeSign(0x3fff, x.Key.Blade));
        return r;
    }

    /// <summary>Compares the coefficient tables with the upstream literal star/bracket chain on a deterministic sample.</summary>
    public static (bool Passed, long Inputs, long Terms) TablesVersusUpstreamLiteral(Ops ops, int stride)
    {
        Geo g = ops.G;
        var one = new Tensor(); var two = new Tensor();
        for (int a = 0; a < 14; a++) Algebra.Put(one, (1 << a, 1 << a), 1);
        for (int p = 0; p < g.NPairs; p++) Algebra.Put(two, (g.PairMask[p], g.PairMask[p]), 1);
        Tensor[] phi1 = [one, OmegaLeft(one)], phi2 = [two, Algebra.ScaleTensor(OmegaLeft(two), Scalar.I)];
        bool ok = true; long inputs = 0, terms = 0;
        var minusHalf = new Scalar(new Rational(-1, 2), 0);
        for (long idx = 0; idx < (long)g.NPairs * g.Dim; idx += stride)
        {
            int pair = (int)(idx / g.Dim), blade = (int)(idx % g.Dim);
            inputs++;
            var dual = Algebra.Star(Algebra.Single(g.PairMask[pair], blade, 1));
            for (int op = 0; op < Ops.NOps; op++)
            {
                Tensor literal;
                if (op < 4) literal = Algebra.UndoStarOne(Algebra.BracketWedge(phi1[op >> 1], dual, (op & 1) == 0 ? 'C' : 'A'));
                else
                {
                    int oi = (op - 4) >> 2, ki = (op - 4) & 3;
                    var inner = Algebra.Star(Algebra.BracketWedge(phi2[ki >> 1], dual, (ki & 1) == 0 ? 'C' : 'A'));
                    var rawOuter = Algebra.Star(Algebra.BracketWedge(phi1[oi >> 1], inner, (oi & 1) == 0 ? 'C' : 'A'));
                    literal = Algebra.ScaleTensor(Algebra.UndoStarOne(rawOuter), minusHalf);
                }
                int found = 0;
                for (int j = 0; j < 14; j++)
                {
                    int v2 = ops.Comp2(op, pair, blade, j, out int ob);
                    if (v2 == 0) continue;
                    found++; terms++;
                    // table value is in the real f basis: e-basis coefficient = c_f * phase(out) / phase(in)
                    Gi c = new(v2, 0);
                    bool pi = Geo.PhaseIsI(Geo.Deg(blade)), po = Geo.PhaseIsI(Geo.Deg(ob));
                    if (po && !pi) c *= Gi.I; else if (!po && pi) c *= new Gi(0, -1);
                    var expected = new Scalar(new Rational(c.Re, 2), new Rational(c.Im, 2));
                    ok &= literal.TryGetValue((1 << j, ob), out var actual) && actual == expected;
                }
                ok &= found == literal.Count;
            }
        }
        return (ok, inputs, terms);
    }

    public sealed class RiemannResult
    {
        public int BasisRows;
        public bool OuterCommutatorIsMinusRicci = true, FirstAnticommutatorVanishes = true, InnerCommutatorVanishes = true, InnerAnticommutatorIsHalfScalar = true;
        public bool AllTwentyOperatorFormulas = true;
        public long OperatorComparisons;
        public RowSpace Rows = new(Ops.NOps + 4);
        public bool PairAsymmetricDecoyInnerCommutatorNonzero, BianchiDecoyFirstAnticommutatorNonzero, BianchiDecoyInnerGradeFourNonzero;
    }

    /// <summary>Oracle coefficients (J, Omega J, (R/2) G, (R/2) Omega G) of each base operator on algebraic Riemann tensors (Phase591/592).</summary>
    public static int[] Oracle(int op)
    {
        if (op < 4) return (op & 1) == 1 ? [0, 0, 0, 0] : op >> 1 == 0 ? [-1, 0, 0, 0] : [0, -1, 0, 0];
        int oi = (op - 4) >> 2, ki = (op - 4) & 3, i = oi >> 1, x2 = oi & 1, k = ki >> 1, x3 = ki & 1;
        if (x3 == 0) return [0, 0, 0, 0];
        if (k == 0) return x2 == 0 ? [0, 0, 0, 0] : i == 0 ? [0, 0, 1, 0] : [0, 0, 0, 1];
        return x2 == 1 ? [0, 0, 0, 0] : i == 0 ? [0, 0, 0, -1] : [0, 0, -1, 0];
    }

    private static Dictionary<(int J, int Blade), long>[] ApplyAll(Ops ops, PairMatrix matrix, List<(int A, int B)> pairs, out Dictionary<int, long>[] inner)
    {
        Geo g = ops.G;
        var result = Enumerable.Range(0, Ops.NOps).Select(_ => new Dictionary<(int, int), long>()).ToArray();
        inner = Enumerable.Range(0, 4).Select(_ => new Dictionary<int, long>()).ToArray();
        foreach (var entry in matrix)
        {
            var cd = pairs[entry.Key.Column];
            int pair = entry.Key.Row, blade = (1 << cd.A) | (1 << cd.B);
            long coef = checked(entry.Value * Algebra.Sigma(cd.A) * Algebra.Sigma(cd.B)); // twice the curvature coefficient
            for (int op = 0; op < Ops.NOps; op++)
                for (int j = 0; j < g.N; j++)
                {
                    int v = ops.Comp2(op, pair, blade, j, out int ob);
                    if (v == 0) continue;
                    long s = result[op].GetValueOrDefault((j, ob)) + coef * v;
                    if (s == 0) result[op].Remove((j, ob)); else result[op][(j, ob)] = s;
                }
            for (int ki = 0; ki < 4; ki++)
            {
                int v = ops.Inner[ki][pair][blade];
                if (v == 0) continue;
                int ob = blade ^ ops.BivBlade[ki >> 1][pair];
                long s = inner[ki].GetValueOrDefault(ob) + coef * v;
                if (s == 0) inner[ki].Remove(ob); else inner[ki][ob] = s;
            }
        }
        return result;
    }

    public static RiemannResult Riemann(Ops ops)
    {
        Geo g = ops.G;
        var pairs = Algebra.Pairs(); var quads = Algebra.Quadruples();
        var basis = Algebra.RiemannBasis(pairs, quads);
        var res = new RiemannResult { BasisRows = basis.Count };
        var row = new long[Ops.NOps + 4];
        foreach (var b in basis)
        {
            var outputs = ApplyAll(ops, b.Matrix, pairs, out var inner);   // 4 x true operator values
            var (ricci, scalar) = Algebra.RicciScalar(b.Matrix);
            // oracle tensors, scaled by 4
            var oracle = Enumerable.Range(0, 4).Select(_ => new Dictionary<(int, int), long>()).ToArray();
            for (int j = 0; j < 14; j++)
            {
                for (int d = 0; d < 14; d++)
                {
                    long c = 4 * ricci[j, d] * Algebra.Sigma(d);
                    if (c == 0) continue;
                    oracle[0][(j, 1 << d)] = c;
                    oracle[1][(j, g.Full ^ (1 << d))] = c * g.BladeSign(g.Full, 1 << d);
                }
                if (scalar != 0)
                {
                    oracle[2][(j, 1 << j)] = 2 * scalar;
                    oracle[3][(j, g.Full ^ (1 << j))] = 2 * scalar * g.BladeSign(g.Full, 1 << j);
                }
            }
            var keys = new HashSet<(int, int)>();
            foreach (var o in outputs) keys.UnionWith(o.Keys);
            foreach (var o in oracle) keys.UnionWith(o.Keys);
            for (int op = 0; op < Ops.NOps; op++)
            {
                int[] w = Oracle(op);
                bool match = true;
                foreach (var key in keys)
                {
                    long expected = 0;
                    for (int t = 0; t < 4; t++) expected += w[t] * oracle[t].GetValueOrDefault(key);
                    match &= outputs[op].GetValueOrDefault(key) == expected;
                }
                res.OperatorComparisons++;
                res.AllTwentyOperatorFormulas &= match;
                if (op == Ops.OpFirst(0, 0)) res.OuterCommutatorIsMinusRicci &= match;
                if (op == Ops.OpFirst(0, 1)) res.FirstAnticommutatorVanishes &= match && outputs[op].Count == 0;
            }
            // inner contractions with canonical Phi2 (inputs are scaled by two): commutator zero, i-anticommutator = (Scal/2) f_0
            res.InnerCommutatorVanishes &= inner[0].Count == 0;
            res.InnerAnticommutatorIsHalfScalar &= scalar == 0 ? inner[1].Count == 0 : inner[1].Count == 1 && inner[1].GetValueOrDefault(0) == scalar;
            foreach (var key in keys)
            {
                for (int op = 0; op < Ops.NOps; op++) row[op] = outputs[op].GetValueOrDefault(key);
                for (int t = 0; t < 4; t++) row[Ops.NOps + t] = oracle[t].GetValueOrDefault(key);
                res.Rows.Add(row);
            }
        }
        // off-subspace decoys from Phase591
        var asym = new PairMatrix { [(Algebra.Pair(0, 1), Algebra.Pair(0, 2))] = 1 };
        ApplyAll(ops, asym, pairs, out var innerAsym);
        res.PairAsymmetricDecoyInnerCommutatorNonzero = innerAsym[0].Count > 0 && innerAsym[0].Keys.All(k => Geo.Deg(k) == 2);
        var bianchi = new PairMatrix(); Algebra.SetSym(bianchi, Algebra.Pair(0, 1), Algebra.Pair(2, 3), 1);
        var outB = ApplyAll(ops, bianchi, pairs, out var innerB);
        res.BianchiDecoyFirstAnticommutatorNonzero = outB[Ops.OpFirst(0, 1)].Count > 0 && outB[Ops.OpFirst(0, 1)].Keys.All(k => Geo.Deg(k.Blade) == 3);
        res.BianchiDecoyInnerGradeFourNonzero = innerB[1].Keys.Any(k => Geo.Deg(k) == 4);
        return res;
    }

    /// <summary>Reading map for the Einstein-type target -P(J - R G/2) on the Riemann row space (width 24).</summary>
    public static List<(int, int, int)> EinsteinMap(int x1, int x2, int x3)
    {
        var map = Analysis.PlainMap(x1, x2, x3);
        map.Add((0, Ops.NOps + 0, 1)); map.Add((0, Ops.NOps + 2, -1));
        map.Add((1, Ops.NOps + 1, 1)); map.Add((1, Ops.NOps + 3, -1));
        return map;
    }
}
