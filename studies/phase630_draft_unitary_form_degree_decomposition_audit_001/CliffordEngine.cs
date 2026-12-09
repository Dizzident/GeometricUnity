// Phase630 exact Clifford engine. Every matrix is a monomial matrix with
// Gaussian-unit entries: column x has its single nonzero entry i^Ph[x] in row
// x ^ Mask. All arithmetic is integer arithmetic on masks and phase exponents
// modulo 4. No floating point is used anywhere.

using System.Numerics;

namespace Phase630;

internal readonly struct Mono
{
    public readonly int Mask;
    public readonly byte[] Ph;

    public Mono(int mask, byte[] ph)
    {
        Mask = mask;
        Ph = ph;
    }

    public int Dim => Ph.Length;

    public static Mono Identity(int dim) => new(0, new byte[dim]);

    public static Mono Mul(in Mono a, in Mono b)
    {
        var ph = new byte[b.Ph.Length];
        for (var x = 0; x < ph.Length; x++)
        {
            ph[x] = (byte)((b.Ph[x] + a.Ph[x ^ b.Mask]) & 3);
        }

        return new Mono(a.Mask ^ b.Mask, ph);
    }

    public static Mono Dagger(in Mono a)
    {
        var ph = new byte[a.Ph.Length];
        for (var y = 0; y < ph.Length; y++)
        {
            ph[y] = (byte)((4 - a.Ph[y ^ a.Mask]) & 3);
        }

        return new Mono(a.Mask, ph);
    }

    public static Mono Transpose(in Mono a)
    {
        var ph = new byte[a.Ph.Length];
        for (var y = 0; y < ph.Length; y++)
        {
            ph[y] = a.Ph[y ^ a.Mask];
        }

        return new Mono(a.Mask, ph);
    }

    public static Mono Conj(in Mono a)
    {
        var ph = new byte[a.Ph.Length];
        for (var x = 0; x < ph.Length; x++)
        {
            ph[x] = (byte)((4 - a.Ph[x]) & 3);
        }

        return new Mono(a.Mask, ph);
    }

    public static Mono Scale(in Mono a, int power)
    {
        var ph = new byte[a.Ph.Length];
        for (var x = 0; x < ph.Length; x++)
        {
            ph[x] = (byte)((a.Ph[x] + power) & 3);
        }

        return new Mono(a.Mask, ph);
    }

    /// <summary>Returns k with a = i^k b as full matrices, or -1 when a is not a unit multiple of b.</summary>
    public static int Ratio(in Mono a, in Mono b)
    {
        if (a.Mask != b.Mask)
        {
            return -1;
        }

        var k = (a.Ph[0] - b.Ph[0]) & 3;
        for (var x = 1; x < a.Ph.Length; x++)
        {
            if (((a.Ph[x] - b.Ph[x]) & 3) != k)
            {
                return -1;
            }
        }

        return k;
    }

    public bool IsReal()
    {
        foreach (var p in Ph)
        {
            if ((p & 1) != 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Exact trace as a Gaussian integer (re, im).</summary>
    public (int Re, int Im) Trace()
    {
        if (Mask != 0)
        {
            return (0, 0);
        }

        int re = 0, im = 0;
        foreach (var p in Ph)
        {
            switch (p)
            {
                case 0: re++; break;
                case 1: im++; break;
                case 2: re--; break;
                default: im--; break;
            }
        }

        return (re, im);
    }
}

internal sealed class Check
{
    public required string CheckId { get; init; }
    public required bool Passed { get; init; }
    public required string Detail { get; init; }
}

internal sealed class FormResult
{
    public required string Label { get; init; }
    public required int VectorSign { get; init; }
    public required int BladeMask { get; init; }
    public required int BladeDegree { get; init; }
    public required string UnitFactor { get; init; }
    public required int SignaturePlus { get; init; }
    public required int SignatureMinus { get; init; }
    public required int RealStructureCompatibilitySign { get; init; }
    public required string RealBilinearSymmetry { get; init; }
    public required int[] AdjointSignByDegree { get; init; }
    public required int RealSkewBladeCount { get; init; }
    public required string RealLieAlgebra { get; init; }
    public required long RealLieAlgebraExpectedDimension { get; init; }
    public required string UnitaryLieAlgebra { get; init; }
    public required string[] UnitaryPhaseByDegree { get; init; }
    public required int UnitaryRealPhaseBladeCount { get; init; }
    public required int UnitaryImaginaryPhaseBladeCount { get; init; }
    public required string AdjointMatchesNamedOperation { get; init; }
    public required bool ExteriorToUnitaryEquivariantUnderBivectors { get; init; }
    public required bool ExteriorToUnitaryEquivariantUnderVectorTwistedConjugation { get; init; }
}

internal sealed class PatternResult
{
    public required string ImaginaryDegreeClassesMod4 { get; init; }
    public required bool ClosedUnderCommutator { get; init; }
    public required int TracelessTraceFormPositive { get; init; }
    public required int TracelessTraceFormNegative { get; init; }
    public required string Identification { get; init; }
}

internal sealed class CaseResult
{
    public required string Label { get; init; }
    public required int P { get; init; }
    public required int Q { get; init; }
    public required int SpinorDimension { get; init; }
    public required int BladeCount { get; init; }
    public required bool RepresentationIsLiterallyReal { get; init; }
    public required string RealAlgebraType { get; init; }
    public required string RealAlgebra { get; init; }
    public required string ExpectedRealAlgebra { get; init; }
    public required int[] SpinCommutantBladeMasks { get; init; }
    public required FormResult FormMinus { get; init; }
    public required FormResult FormPlus { get; init; }
    public required bool FormsAnticommute { get; init; }
    public required List<PatternResult> ClosedPhasePatterns { get; init; }
    public required int ClosedPhasePatternCount { get; init; }
    public required Dictionary<string, string> DirectRealBilinear { get; init; }
}

internal sealed class CliffordCase
{
    public readonly int P;
    public readonly int Q;
    public readonly int N;
    public readonly int Pairs;
    public readonly int Dim;
    public readonly int[] Sq;
    public readonly Mono[] Gen;
    public readonly Mono[] Blade;
    public readonly int[] Comm;
    public readonly int[] CommInverse;
    public readonly string Label;
    private readonly List<Check> _checks;

    public CliffordCase(int p, int q, List<Check> checks)
    {
        if (((p + q) & 1) != 0)
        {
            throw new InvalidOperationException("even total dimension required");
        }

        P = p;
        Q = q;
        N = p + q;
        Pairs = N / 2;
        Dim = 1 << Pairs;
        Label = $"cl-{p}-{q}";
        _checks = checks;
        Sq = new int[N];
        for (var g = 0; g < N; g++)
        {
            Sq[g] = g < p ? 1 : -1;
        }

        // Slot assignment. Generators 0..p-1 square to +1, p..n-1 to -1.
        // Mixed pairs come first (positive -> X slot, negative -> Y slot, so
        // the negative generator is i*Y, a real matrix). Leftover generators
        // of equal sign are paired among themselves (X slot, Y slot).
        var slotPair = new int[N];
        var slotIsY = new bool[N];
        var mixed = System.Math.Min(p, q);
        var pair = 0;
        for (var j = 0; j < mixed; j++, pair++)
        {
            slotPair[j] = pair;
            slotIsY[j] = false;
            slotPair[p + j] = pair;
            slotIsY[p + j] = true;
        }

        var leftovers = new List<int>();
        for (var g = mixed; g < p; g++)
        {
            leftovers.Add(g);
        }

        for (var g = p + mixed; g < N; g++)
        {
            leftovers.Add(g);
        }

        for (var j = 0; j < leftovers.Count; j += 2, pair++)
        {
            slotPair[leftovers[j]] = pair;
            slotIsY[leftovers[j]] = false;
            slotPair[leftovers[j + 1]] = pair;
            slotIsY[leftovers[j + 1]] = true;
        }

        Gen = new Mono[N];
        for (var g = 0; g < N; g++)
        {
            var bit = 1 << slotPair[g];
            var lower = bit - 1;
            var ph = new byte[Dim];
            for (var x = 0; x < Dim; x++)
            {
                var k = (BitOperations.PopCount((uint)(x & lower)) & 1) * 2; // Z string
                if (slotIsY[g])
                {
                    k += (x & bit) == 0 ? 1 : 3; // Y = [[0,-i],[i,0]]
                }

                if (Sq[g] < 0)
                {
                    k += 1; // factor i
                }

                ph[x] = (byte)(k & 3);
            }

            Gen[g] = new Mono(bit, ph);
        }

        Blade = new Mono[1 << N];
        Blade[0] = Mono.Identity(Dim);
        for (var i = 1; i < Blade.Length; i++)
        {
            var top = 31 - BitOperations.LeadingZeroCount((uint)i);
            Blade[i] = Mono.Mul(Blade[i & ~(1 << top)], Gen[top]);
        }

        Comm = new int[Blade.Length];
        CommInverse = new int[Blade.Length];
    }

    private void Add(string id, bool passed, string detail) =>
        _checks.Add(new Check { CheckId = $"{Label}:{id}", Passed = passed, Detail = detail });

    private static int Deg(int mask) => BitOperations.PopCount((uint)mask);

    public CaseResult Run(string expectedAlgebra, string expectedMinus, string expectedPlus)
    {
        var all = (1 << N) - 1;

        // C1: Clifford relations on full matrices.
        var relOk = true;
        for (var a = 0; a < N && relOk; a++)
        {
            for (var b = a; b < N; b++)
            {
                var ab = Mono.Mul(Gen[a], Gen[b]);
                var ba = Mono.Mul(Gen[b], Gen[a]);
                if (a == b)
                {
                    relOk &= Mono.Ratio(ab, Blade[0]) == (Sq[a] > 0 ? 0 : 2);
                }
                else
                {
                    relOk &= Mono.Ratio(ab, ba) == 2;
                }
            }
        }

        Add("clifford-relations", relOk, $"e_a e_b + e_b e_a = 2 eta_ab on full {Dim}x{Dim} matrices, signature ({P},{Q})");

        // C2: blade times generator follows the signed multiplication law.
        var lawOk = true;
        long lawCount = 0;
        for (var i = 0; i < Blade.Length && lawOk; i++)
        {
            for (var g = 0; g < N; g++)
            {
                var prod = Mono.Mul(Blade[i], Gen[g]);
                var above = Deg(i >> (g + 1));
                var sign = (above & 1) == 0 ? 1 : -1;
                if ((i & (1 << g)) != 0)
                {
                    sign *= Sq[g];
                }

                lawOk &= Mono.Ratio(prod, Blade[i ^ (1 << g)]) == (sign > 0 ? 0 : 2);
                lawCount++;
            }
        }

        Add("blade-generator-law", lawOk, $"{lawCount} blade*generator products equal the predicted signed blade (full matrices)");

        // C3: traces. Non-scalar blades are traceless; identity has trace Dim.
        var traceOk = Blade[0].Trace() == (Dim, 0);
        for (var i = 1; i < Blade.Length; i++)
        {
            traceOk &= Blade[i].Trace() == (0, 0);
        }

        Add("blade-traces", traceOk, $"tr(e_I)=0 for all {Blade.Length - 1} non-empty I, tr(1)={Dim}");

        // C4: direct independence. Blades sharing a flip mask have mutually
        // orthogonal phase vectors (a complex Hadamard family).
        var groups = new List<int>[Dim];
        for (var m = 0; m < Dim; m++)
        {
            groups[m] = new List<int>();
        }

        for (var i = 0; i < Blade.Length; i++)
        {
            groups[Blade[i].Mask].Add(i);
        }

        var hadOk = true;
        long hadPairs = 0;
        foreach (var grp in groups)
        {
            hadOk &= grp.Count == Dim;
            for (var u = 0; u < grp.Count && hadOk; u++)
            {
                var pu = Blade[grp[u]].Ph;
                for (var v = u + 1; v < grp.Count; v++)
                {
                    var pv = Blade[grp[v]].Ph;
                    int re = 0, im = 0;
                    for (var x = 0; x < Dim; x++)
                    {
                        switch ((pv[x] - pu[x]) & 3)
                        {
                            case 0: re++; break;
                            case 1: im++; break;
                            case 2: re--; break;
                            default: im--; break;
                        }
                    }

                    hadOk &= re == 0 && im == 0;
                    hadPairs++;
                }
            }
        }

        Add("blade-independence-hadamard", hadOk,
            $"{Dim} flip masks x {Dim} blades each; {hadPairs} same-mask pairs have exactly orthogonal phase vectors, so the {Blade.Length} blades are linearly independent and span all {Dim}x{Dim} matrices");

        // Commutation signature of every blade against every generator (full matrices).
        var commOk = true;
        for (var i = 0; i < Blade.Length; i++)
        {
            var bits = 0;
            for (var g = 0; g < N; g++)
            {
                var r = Mono.Ratio(Mono.Mul(Blade[i], Gen[g]), Mono.Mul(Gen[g], Blade[i]));
                if (r == 2)
                {
                    bits |= 1 << g;
                }
                else if (r != 0)
                {
                    commOk = false;
                }
            }

            Comm[i] = bits;
        }

        Array.Fill(CommInverse, -1);
        for (var i = 0; i < Blade.Length; i++)
        {
            commOk &= CommInverse[Comm[i]] == -1;
            CommInverse[Comm[i]] = i;
        }

        Add("commutation-pattern-bijection", commOk,
            "every blade commutes or anticommutes with each generator, and each of the 2^n sign patterns is realized by exactly one blade");

        // C5: real structure. conj(e_a) = c_a e_a; C with C conj(X) C^-1 = X on generators.
        var conjBits = 0;
        var conjOk = true;
        for (var g = 0; g < N; g++)
        {
            var r = Mono.Ratio(Mono.Conj(Gen[g]), Gen[g]);
            conjOk &= r == 0 || r == 2;
            if (r == 2)
            {
                conjBits |= 1 << g;
            }
        }

        var cMask = CommInverse[conjBits];
        var cMat = Blade[cMask];
        var ccbar = Mono.Ratio(Mono.Mul(cMat, Mono.Conj(cMat)), Blade[0]);
        conjOk &= ccbar == 0 || ccbar == 2;
        var type = ccbar == 0 ? "R" : "H";
        var realAlgebra = type == "R" ? $"R({Dim})" : $"H({Dim / 2})";
        var literallyReal = true;
        foreach (var gen in Gen)
        {
            literallyReal &= gen.IsReal();
        }

        var bladesReal = true;
        if (literallyReal)
        {
            foreach (var b in Blade)
            {
                bladesReal &= b.IsReal();
            }
        }

        Add("real-structure-type", conjOk && realAlgebra == expectedAlgebra && (!literallyReal || (cMask == 0 && bladesReal)),
            $"antilinear commuting structure J = C*conj with C = blade mask {cMask}, J^2 = {(ccbar == 0 ? "+1" : "-1")}; real algebra {realAlgebra}; textbook {expectedAlgebra}; representation literally real: {literallyReal}");

        // Spin commutant: blades commuting with every bivector.
        var commutant = new List<int>();
        for (var i = 0; i < Blade.Length; i++)
        {
            if (Comm[i] == 0 || Comm[i] == all)
            {
                commutant.Add(i);
            }
        }

        var commutantOk = commutant.Count == 2 && commutant[0] == 0 && commutant[1] == all;
        Add("spin-commutant", commutantOk,
            $"blades commuting with all bivectors: masks [{string.Join(",", commutant)}]; conjugation by a bivector sends each blade to +-itself, so the commutant of spin in the matrix algebra is span{{1, omega}}");

        // Hermiticity signs of generators.
        var dagBits = 0;
        var dagOk = true;
        for (var g = 0; g < N; g++)
        {
            var r = Mono.Ratio(Mono.Dagger(Gen[g]), Gen[g]);
            dagOk &= r == (Sq[g] > 0 ? 0 : 2);
            if (r == 2)
            {
                dagBits |= 1 << g;
            }
        }

        Add("generator-hermiticity", dagOk, "positive generators are Hermitian, negative generators anti-Hermitian (unitary representation)");

        // Named Clifford operations computed as literal matrix products.
        var cliffConj = new Mono[Blade.Length];
        var reversal = new Mono[Blade.Length];
        for (var i = 0; i < Blade.Length; i++)
        {
            var cc = Blade[0];
            var rv = Blade[0];
            for (var g = N - 1; g >= 0; g--)
            {
                if ((i & (1 << g)) != 0)
                {
                    cc = Mono.Mul(cc, Mono.Scale(Gen[g], 2));
                    rv = Mono.Mul(rv, Gen[g]);
                }
            }

            cliffConj[i] = cc;
            reversal[i] = rv;
        }

        var minus = BuildForm(-1, dagBits, cMat, type, cliffConj, reversal, expectedMinus);
        var plus = BuildForm(+1, dagBits, cMat, type, cliffConj, reversal, expectedPlus);

        // The two forms anticommute and differ by omega (up to a unit).
        var hm = FormMatrix(minus);
        var hp = FormMatrix(plus);
        var antiRatio = Mono.Ratio(Mono.Mul(hm, hp), Mono.Mul(hp, hm));
        var anti = antiRatio == 2;
        var viaOmega = Mono.Ratio(hp, Mono.Mul(hm, Blade[all])) >= 0;
        var oddForm = (minus.BladeDegree & 1) == 1;
        Add("forms-related-by-omega", viaOmega && (antiRatio == 0 || antiRatio == 2) && anti == oddForm && (plus.BladeDegree & 1) == (minus.BladeDegree & 1),
            oddForm
                ? "H_plus is a unit multiple of H_minus*omega; both are odd blades (they exchange the two chirality halves) and they anticommute, so (a H_minus + b H_plus)^2 = a^2+b^2 and every nonzero real combination is a balanced invariant Hermitian form"
                : "H_plus is a unit multiple of H_minus*omega; both are even blades (they preserve each chirality half) and they commute, so real combinations restrict independently to the two halves and their signature depends on the combination");

        // Phase-pattern closure and trace-form signatures.
        var patterns = ClosurePatterns(minus, plus);

        // Direct real bilinear analysis when the representation is literally real.
        var direct = new Dictionary<string, string>();
        if (literallyReal)
        {
            var tBits = 0;
            var tOk = true;
            for (var g = 0; g < N; g++)
            {
                var r = Mono.Ratio(Mono.Transpose(Gen[g]), Gen[g]);
                tOk &= r == 0 || r == 2;
                if (r == 2)
                {
                    tBits |= 1 << g;
                }
            }

            foreach (var s in new[] { -1, +1 })
            {
                var want = s > 0 ? tBits : (~tBits) & all; // B e_a B^-1 = s t_a e_a
                var bMask = CommInverse[want];
                var b = Blade[bMask];
                var genOk = true;
                for (var g = 0; g < N; g++)
                {
                    genOk &= Mono.Ratio(Mono.Mul(Mono.Transpose(Gen[g]), b), Mono.Mul(b, Gen[g])) == (s > 0 ? 0 : 2);
                }

                var skewOk = true;
                for (var a = 0; a < N; a++)
                {
                    for (var c = a + 1; c < N; c++)
                    {
                        var biv = Blade[(1 << a) | (1 << c)];
                        skewOk &= Mono.Ratio(Mono.Mul(Mono.Transpose(biv), b), Mono.Mul(b, biv)) == 2;
                    }
                }

                var sym = Mono.Ratio(Mono.Transpose(b), b);
                var sq = Mono.Ratio(Mono.Mul(b, b), Blade[0]);
                var skewCount = 0;
                var uniform = true;
                var signByDeg = new int[N + 1];
                for (var i = 0; i < Blade.Length; i++)
                {
                    var r = Mono.Ratio(Mono.Mul(Mono.Transpose(Blade[i]), b), Mono.Mul(b, Blade[i]));
                    var e = r == 0 ? 1 : r == 2 ? -1 : 0;
                    uniform &= e != 0 && (signByDeg[Deg(i)] == 0 || signByDeg[Deg(i)] == e);
                    signByDeg[Deg(i)] = e;
                    if (e == -1)
                    {
                        skewCount++;
                    }
                }

                var symmetry = sym == 0 ? "symmetric" : sym == 2 ? "antisymmetric" : "neither";
                string algebra;
                long expectDim;
                if (sym == 0)
                {
                    var tr = b.Trace().Re;
                    var plusCount = (Dim + System.Math.Abs(tr)) / 2;
                    algebra = $"so({plusCount},{Dim - plusCount})";
                    expectDim = (long)Dim * (Dim - 1) / 2;
                    tOk &= sq == 0;
                }
                else
                {
                    algebra = $"sp({Dim},R)";
                    expectDim = (long)Dim * (Dim + 1) / 2;
                }

                var hermForm = s > 0 ? plus : minus;
                var agrees = bMask == hermForm.BladeMask && algebra == hermForm.RealLieAlgebra
                    && signByDeg.SequenceEqual(hermForm.AdjointSignByDegree);
                var key = s > 0 ? "bPlus" : "bMinus";
                direct[key] =
                    $"real blade mask {bMask} (degree {Deg(bMask)}), e_a^T B = {(s > 0 ? "+" : "-")}B e_a, {symmetry}, B^2 = {(sq == 0 ? "+1" : "-1")}, skew blades {skewCount}, algebra {algebra}";
                Add($"direct-real-bilinear-{key}", tOk && genOk && skewOk && uniform && skewCount == expectDim && agrees,
                    direct[key] + $"; all {N * (N - 1) / 2} bivectors B-skew; agrees with Hermitian-route result: {agrees}");
            }
        }

        return new CaseResult
        {
            Label = Label,
            P = P,
            Q = Q,
            SpinorDimension = Dim,
            BladeCount = Blade.Length,
            RepresentationIsLiterallyReal = literallyReal,
            RealAlgebraType = type,
            RealAlgebra = realAlgebra,
            ExpectedRealAlgebra = expectedAlgebra,
            SpinCommutantBladeMasks = commutant.ToArray(),
            FormMinus = minus,
            FormPlus = plus,
            FormsAnticommute = anti,
            ClosedPhasePatterns = patterns,
            ClosedPhasePatternCount = patterns.Count,
            DirectRealBilinear = direct,
        };
    }

    public Mono FormMatrix(FormResult f)
    {
        var m = Blade[f.BladeMask];
        return f.UnitFactor switch
        {
            "1" => m,
            "i" => Mono.Scale(m, 1),
            "-1" => Mono.Scale(m, 2),
            _ => Mono.Scale(m, 3),
        };
    }

    private FormResult BuildForm(int s, int dagBits, Mono cMat, string type, Mono[] cliffConj, Mono[] reversal, string expectedReal)
    {
        var all = (1 << N) - 1;
        var tag = s > 0 ? "h-plus" : "h-minus";

        // Need e_a^dagger H = s H e_a, i.e. H e_a H^-1 = s h_a e_a.
        var want = s > 0 ? dagBits : (~dagBits) & all;
        var mask = CommInverse[want];
        var f = Blade[mask];
        var lam = Mono.Ratio(Mono.Dagger(f), f);
        var power = lam == 0 ? 0 : 1;
        var h = Mono.Scale(f, power);
        var tr = h.Trace();
        if (tr.Re < 0)
        {
            power += 2;
            h = Mono.Scale(f, power);
            tr = h.Trace();
        }

        var basic = (lam == 0 || lam == 2)
            && Mono.Ratio(Mono.Dagger(h), h) == 0
            && Mono.Ratio(Mono.Mul(h, h), Blade[0]) == 0
            && tr.Im == 0;
        for (var g = 0; g < N; g++)
        {
            basic &= Mono.Ratio(Mono.Mul(Mono.Dagger(Gen[g]), h), Mono.Mul(h, Gen[g])) == (s > 0 ? 0 : 2);
        }

        for (var a = 0; a < N; a++)
        {
            for (var c = a + 1; c < N; c++)
            {
                var biv = Blade[(1 << a) | (1 << c)];
                basic &= Mono.Ratio(Mono.Mul(Mono.Dagger(biv), h), Mono.Mul(h, biv)) == 2;
            }
        }

        var sigPlus = (Dim + tr.Re) / 2;
        var sigMinus = Dim - sigPlus;
        Add($"{tag}-form", basic,
            $"H = i^{power & 3} * blade(mask {mask}, degree {Deg(mask)}) is Hermitian, H^2 = 1, tr H = {tr.Re}, signature ({sigPlus},{sigMinus}); e_a^dagger H = {(s > 0 ? "+" : "-")}H e_a for all generators; all bivectors H-anti-Hermitian; unique blade with this pattern");

        // Compatibility with the real structure J = C conj: C^dagger H C = r conj(H).
        var rr = Mono.Ratio(Mono.Mul(Mono.Mul(Mono.Dagger(cMat), h), cMat), Mono.Conj(h));
        var r = rr == 0 ? 1 : rr == 2 ? -1 : 0;

        // Degree table on every blade, full matrices.
        var signByDeg = new int[N + 1];
        var uniform = true;
        var skewCount = 0;
        var namedOk = true;
        var named = s > 0 ? reversal : cliffConj;
        for (var i = 0; i < Blade.Length; i++)
        {
            var lhs = Mono.Mul(Mono.Dagger(Blade[i]), h);
            var q = Mono.Ratio(lhs, Mono.Mul(h, Blade[i]));
            var e = q == 0 ? 1 : q == 2 ? -1 : 0;
            var k = Deg(i);
            uniform &= e != 0 && (signByDeg[k] == 0 || signByDeg[k] == e);
            signByDeg[k] = e;
            if (e == -1)
            {
                skewCount++;
            }

            namedOk &= Mono.Ratio(lhs, Mono.Mul(h, named[i])) == 0;
        }

        var formula = true;
        for (var k = 0; k <= N; k++)
        {
            var expo = s > 0 ? k * (k - 1) / 2 : k * (k + 1) / 2;
            formula &= signByDeg[k] == ((expo & 1) == 0 ? 1 : -1);
        }

        var opName = s > 0 ? "reversal" : "canonical automorphism composed with reversal";
        Add($"{tag}-degree-table", uniform && formula && namedOk,
            $"H-adjoint of e_I equals the literal '{opName}' of e_I on all {Blade.Length} blades; sign depends only on degree k and equals (-1)^(k(k{(s > 0 ? "-" : "+")}1)/2)");

        // Real Lie algebra of real-blade combinations that are H-skew.
        string realName;
        long expectDim;
        string symmetry;
        if (type == "R")
        {
            if (r == 1)
            {
                realName = $"so({sigPlus},{sigMinus})";
                expectDim = (long)Dim * (Dim - 1) / 2;
                symmetry = "symmetric";
            }
            else
            {
                realName = $"sp({Dim},R)";
                expectDim = (long)Dim * (Dim + 1) / 2;
                symmetry = "antisymmetric";
            }
        }
        else
        {
            var m = Dim / 2;
            if (r == 1)
            {
                realName = $"sp({sigPlus / 2},{sigMinus / 2})";
                expectDim = (long)m * (2 * m + 1);
                symmetry = "quaternionic-hermitian";
            }
            else
            {
                realName = $"so*({Dim})";
                expectDim = (long)m * (2 * m - 1);
                symmetry = "quaternionic-skew-hermitian";
            }
        }

        Add($"{tag}-real-lie-algebra", r != 0 && skewCount == expectDim && realName == expectedReal,
            $"real structure compatibility C^dagger H C = {(r > 0 ? "+" : "-")}conj(H): form on the real algebra's module is {symmetry}; H-skew real blades = {skewCount}; dim {realName} = {expectDim}; textbook {expectedReal}");

        // Unitary Lie algebra: phase-adjusted blades.
        var phases = new string[N + 1];
        var realCount = 0;
        var imagCount = 0;
        var memberOk = true;
        for (var i = 0; i < Blade.Length; i++)
        {
            var k = Deg(i);
            var ph = signByDeg[k] == -1 ? 0 : 1;
            phases[k] = ph == 0 ? "1" : "i";
            if (ph == 0)
            {
                realCount++;
            }
            else
            {
                imagCount++;
            }

            var x = Mono.Scale(Blade[i], ph);
            memberOk &= Mono.Ratio(Mono.Mul(Mono.Dagger(x), h), Mono.Mul(h, x)) == 2;
        }

        var uName = $"u({sigPlus},{sigMinus})";
        Add($"{tag}-unitary-basis", memberOk && realCount + imagCount == Dim * Dim,
            $"{realCount} real-phase and {imagCount} i-phase blades are all H-anti-Hermitian (full matrices); total {realCount + imagCount} = {Dim}^2 = dim_R {uName}; blades are C-independent so this is a real basis of {uName}");

        // Equivariance of Lambda^k -> u(H), e_I^wedge -> phase(k) e_I, against the
        // independently coded derivation action of so(p,q) on the exterior algebra.
        var equiv = true;
        long equivCount = 0;
        for (var a = 0; a < N; a++)
        {
            for (var b = a + 1; b < N; b++)
            {
                var biv = Blade[(1 << a) | (1 << b)];
                var between = ((1 << b) - 1) & ~((1 << (a + 1)) - 1);
                for (var i = 0; i < Blade.Length; i++)
                {
                    var hasA = (i & (1 << a)) != 0;
                    var hasB = (i & (1 << b)) != 0;
                    var coeff = 0;
                    if (hasA != hasB)
                    {
                        var perm = (Deg(i & between) & 1) == 0 ? 1 : -1;
                        coeff = hasB ? Sq[b] * perm : -Sq[a] * perm;
                    }

                    var target = i ^ (1 << a) ^ (1 << b);
                    var ab = Mono.Mul(biv, Blade[i]);
                    var ba = Mono.Mul(Blade[i], biv);
                    var q = Mono.Ratio(ab, ba);
                    if (coeff == 0)
                    {
                        equiv &= q == 0;
                    }
                    else
                    {
                        // (1/2)[e_a e_b, e_I] = e_a e_b e_I when they anticommute.
                        equiv &= q == 2 && Deg(target) == Deg(i)
                            && Mono.Ratio(ab, Blade[target]) == (coeff > 0 ? 0 : 2);
                    }

                    equivCount++;
                }
            }
        }

        Add($"{tag}-exterior-equivariance-bivectors", equiv,
            $"{equivCount} (bivector, blade) pairs: (1/2)[e_a e_b, phase(k) e_I] equals phase(k) times the image of the exterior-algebra derivation M_ab(e_I), with M_ab e_c = eta_bc e_a - eta_ac e_b; the action preserves degree and phase(k) depends only on degree");

        var twisted = true;
        for (var c = 0; c < N; c++)
        {
            for (var i = 0; i < Blade.Length; i++)
            {
                var k = Deg(i);
                var inI = (i & (1 << c)) != 0 ? 1 : 0;
                var expectSign = ((k - inI) & 1) == 0 ? 1 : -1;
                var conj = Mono.Mul(Mono.Mul(Gen[c], Blade[i]), Gen[c]);
                var total = expectSign * Sq[c];
                twisted &= Mono.Ratio(conj, Blade[i]) == (total > 0 ? 0 : 2);
            }
        }

        Add($"{tag}-exterior-equivariance-vectors", twisted,
            "e_c X e_c^-1 on blades equals the exterior power of minus the reflection in e_c; products of such conjugations give all of Pin, so the map is equivariant for every component of the spin group, not only the identity component");

        return new FormResult
        {
            Label = tag,
            VectorSign = s,
            BladeMask = mask,
            BladeDegree = Deg(mask),
            UnitFactor = (power & 3) switch { 0 => "1", 1 => "i", 2 => "-1", _ => "-i" },
            SignaturePlus = sigPlus,
            SignatureMinus = sigMinus,
            RealStructureCompatibilitySign = r,
            RealBilinearSymmetry = symmetry,
            AdjointSignByDegree = signByDeg,
            RealSkewBladeCount = skewCount,
            RealLieAlgebra = realName,
            RealLieAlgebraExpectedDimension = expectDim,
            UnitaryLieAlgebra = uName,
            UnitaryPhaseByDegree = phases,
            UnitaryRealPhaseBladeCount = realCount,
            UnitaryImaginaryPhaseBladeCount = imagCount,
            AdjointMatchesNamedOperation = opName,
            ExteriorToUnitaryEquivariantUnderBivectors = equiv,
            ExteriorToUnitaryEquivariantUnderVectorTwistedConjugation = twisted,
        };
    }

    /// <summary>
    /// For each assignment "degree class mod 4 -> factor 1 or i", decide whether the
    /// real span of the phase-adjusted blades is closed under the commutator, using
    /// every ordered pair of blades. Then report the signature of tr(XY) on the
    /// traceless part of each closed span (a positive multiple of the Killing form of
    /// the derived algebra, hence an isomorphism invariant).
    /// </summary>
    private List<PatternResult> ClosurePatterns(FormResult minus, FormResult plus)
    {
        var count = Blade.Length;
        var ph0 = new byte[count];
        var mask = new int[count];
        var deg = new byte[count];
        var flat = new byte[(long)count * Dim];
        for (var i = 0; i < count; i++)
        {
            ph0[i] = Blade[i].Ph[0];
            mask[i] = Blade[i].Mask;
            deg[i] = (byte)(Deg(i) & 3);
            Buffer.BlockCopy(Blade[i].Ph, 0, flat, i * Dim, Dim);
        }

        var realized = new bool[64];
        var consistent = true;
        for (var i = 0; i < count; i++)
        {
            var ci = Comm[i];
            var baseI = i * Dim;
            for (var j = 0; j < count; j++)
            {
                // column 0 of e_I e_J and of e_J e_I
                var pij = (ph0[j] + flat[baseI + mask[j]]) & 3;
                var pji = (ph0[i] + flat[j * Dim + mask[i]]) & 3;
                var d = (pij - pji) & 3;
                var antiByLaw = (BitOperations.PopCount((uint)(ci & j)) & 1) != 0;
                if (d == 2)
                {
                    consistent &= antiByLaw && ((pij - ph0[i ^ j]) & 1) == 0;
                    realized[(deg[i] << 4) | (deg[j] << 2) | deg[i ^ j]] = true;
                }
                else
                {
                    consistent &= d == 0 && !antiByLaw;
                }
            }
        }

        Add("pairwise-commutation-consistency", consistent,
            $"all {(long)count * count} ordered blade pairs commute or anticommute, agree with the generator-level commutation law, and their product is a real multiple of e_(I xor J)");

        var squareSign = new int[count];
        var sqOk = true;
        for (var i = 0; i < count; i++)
        {
            var r = Mono.Ratio(Mono.Mul(Blade[i], Blade[i]), Blade[0]);
            sqOk &= r == 0 || r == 2;
            squareSign[i] = r == 0 ? 1 : -1;
        }

        var present = new bool[4];
        for (var k = 0; k <= N; k++)
        {
            present[k & 3] = true;
        }

        static int[] PatternOf(FormResult f)
        {
            var p = new int[4];
            for (var k = 0; k < f.UnitaryPhaseByDegree.Length; k++)
            {
                p[k & 3] = f.UnitaryPhaseByDegree[k] == "i" ? 1 : 0;
            }

            return p;
        }

        var pm = PatternOf(minus);
        var pp = PatternOf(plus);
        var results = new List<PatternResult>();
        var seen = new HashSet<string>();
        for (var pat = 0; pat < 16; pat++)
        {
            var pb = new[] { pat & 1, (pat >> 1) & 1, (pat >> 2) & 1, (pat >> 3) & 1 };
            var key = string.Join(",", Enumerable.Range(0, 4).Where(c => present[c] && pb[c] == 1));
            var skip = false;
            for (var c = 0; c < 4; c++)
            {
                skip |= !present[c] && pb[c] == 1;
            }

            if (skip || !seen.Add(key))
            {
                continue;
            }

            var closed = true;
            for (var t = 0; t < 64; t++)
            {
                if (realized[t] && ((pb[t >> 4] + pb[(t >> 2) & 3] + pb[t & 3]) & 1) != 0)
                {
                    closed = false;
                }
            }

            if (!closed)
            {
                continue;
            }

            int pos = 0, neg = 0;
            for (var i = 1; i < count; i++)
            {
                var sgn = squareSign[i] * (pb[Deg(i) & 3] == 1 ? -1 : 1);
                if (sgn > 0)
                {
                    pos++;
                }
                else
                {
                    neg++;
                }
            }

            bool Same(int[] q)
            {
                for (var c = 0; c < 4; c++)
                {
                    if (present[c] && q[c] != pb[c])
                    {
                        return false;
                    }
                }

                return true;
            }

            var ident = pat == 0 ? "real span of blades (the real Clifford algebra under commutator)"
                : Same(pm) ? $"anti-Hermitian elements of H_minus: {minus.UnitaryLieAlgebra}"
                : Same(pp) ? $"anti-Hermitian elements of H_plus: {plus.UnitaryLieAlgebra}"
                : "even blades real, odd blades times i (real form fixed by conjugation composed with the grade involution)";
            results.Add(new PatternResult
            {
                ImaginaryDegreeClassesMod4 = "{" + key + "}",
                ClosedUnderCommutator = true,
                TracelessTraceFormPositive = pos,
                TracelessTraceFormNegative = neg,
                Identification = ident,
            });
        }

        Add("phase-pattern-closure", sqOk && results.Count == 4,
            "of the period-4 assignments degree -> {1,i}, exactly these close under the commutator: "
            + string.Join("; ", results.Select(r => $"i on {r.ImaginaryDegreeClassesMod4} -> trace-form signature on traceless part (+{r.TracelessTraceFormPositive},-{r.TracelessTraceFormNegative})")));
        return results;
    }
}
