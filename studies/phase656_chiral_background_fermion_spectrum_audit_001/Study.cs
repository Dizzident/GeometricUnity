using Phase635;

namespace Phase656;

/// <summary>Result of one (kinetic member, mass member, reading) analysis.</summary>
public sealed class MemberResult
{
    public string Label = "", Kinetic = "", Reading = "";
    public int Dim, GaugeCorankSpacelike, GaugeCorankTimelike, NullKernel;
    public string Residue = "";
    public int ResPos, ResNeg, ResZero;
    public bool ResidueHealthy;
    public SortedDictionary<string, int> Physical = new(StringComparer.Ordinal);
    public SortedDictionary<string, int> HalfIndex = new(StringComparer.Ordinal), ThreeHalfIndex = new(StringComparer.Ordinal);
    public int MasslessSpinHalf, MasslessSpinThreeHalf;
    public bool NetChiral, RealityOk;
    public MassResult? Rest;
    public Sys? System;

    public Dictionary<string, object> ToJson()
    {
        var d = new Dictionary<string, object>
        {
            ["member"] = Label, ["kineticMember"] = Kinetic, ["reading"] = Reading, ["fieldComponents"] = Dim,
            ["gaugeCorankAtSpacelikeMomentum"] = GaugeCorankSpacelike, ["gaugeCorankAtTimelikeMomentum"] = GaugeCorankTimelike,
            ["kernelAtNullMomentum"] = NullKernel, ["residueInertiaAtNullMomentum_pos_neg_zero"] = Residue, ["masslessSectorHealthy_K2"] = ResidueHealthy,
            ["physicalMasslessModesByClassAndTwiceHelicity"] = Physical,
            ["masslessHelicityHalfModes"] = MasslessSpinHalf, ["masslessHelicityThreeHalfModes"] = MasslessSpinThreeHalf,
            ["spinHalfIndexByClass_nPlusMinusNMinus"] = HalfIndex, ["spinThreeHalfIndexByClass"] = ThreeHalfIndex,
            ["netChiral_K1"] = NetChiral, ["conjugationSymmetryOfTheTable"] = RealityOk,
        };
        if (Rest is not null) d["restFrameSpectrum"] = Rest.ToJson();
        return d;
    }

    public string Line() =>
        $"{Label} [{Kinetic}, {Reading}]: gauge {GaugeCorankSpacelike}/{GaugeCorankTimelike}, null kernel {NullKernel}, residue {Residue}, massless 1/2: {MasslessSpinHalf}, 3/2: {MasslessSpinThreeHalf}, net chiral {NetChiral}"
        + (Rest is null ? "" : $"; rest: zero {Rest.ZeroRoots}, nonzero {Rest.NonzeroRoots}, inf {Rest.InfiniteRoots}, distinct {Rest.DistinctNonzero} (real {Rest.DistinctReal}), singular blocks {Rest.SingularBlocks}, E^2 [{string.Join("; ", Rest.MassSquared.Select(r => $"{r.X} x{r.ModesPerSign} ({r.Pos},{r.Neg},{r.Zero})"))}] of {Rest.DistinctSquares} distinct");
}

public sealed class Study
{
    public readonly Fm Fm;
    public readonly Blocks Bl;
    public readonly Op TwoJ;
    public readonly List<Word> Words = Fm.Words();
    private readonly Dictionary<string, (Op St, Op Sz)> _kin = new();
    private readonly Dictionary<(string, long, long), Op> _forms = new();

    public Study(Fm fm, Blocks bl) { Fm = fm; Bl = bl; TwoJ = fm.TwoJ(11, 12); }

    public (Op St, Op Sz) Kin(string id)
    {
        if (!_kin.TryGetValue(id, out var k)) { k = (Fm.Kinetic(id, new long[] { 1, 0, 0, 0 }), Fm.Kinetic(id, new long[] { 0, 0, 0, 1 })); _kin[id] = k; }
        return k;
    }

    public Op Form(string wordId, long x, long y)
    {
        if (!_forms.TryGetValue((wordId, x, y), out var f)) { f = Fm.WordForm(Words.First(w => w.Id == wordId), x, y); _forms[(wordId, x, y)] = f; }
        return f;
    }

    /// <summary>Bilinear form of a member: coefficients on (word, background (x, y)).</summary>
    public Op MassForm(IEnumerable<(string Word, long X, long Y, long Coef)> terms)
    {
        var r = new Op();
        foreach (var (w, x, y, c) in terms) r.AddOp(Form(w, x, y), c);
        return r;
    }

    public string ClassOf(int b)
    {
        int c6 = Bl.SigmaOf(b, 0) * Bl.SigmaOf(b, 1) * Bl.SigmaOf(b, 2), c4 = Bl.SigmaOf(b, 3) * Bl.SigmaOf(b, 4);
        return $"c6={(c6 > 0 ? "+" : "-")},c4={(c4 > 0 ? "+" : "-")}";
    }

    public static string Conj(string key)
    {
        // class (c6, c4), 2h  ->  (-c6, c4), -2h
        var parts = key.Split('|');
        string cls = parts[0].StartsWith("c6=+") ? "c6=-" + parts[0][4..] : "c6=+" + parts[0][4..];
        string h = parts[1].Replace("2h=+", "2h=#").Replace("2h=-", "2h=+").Replace("2h=#", "2h=-");
        return cls + "|" + h;
    }

    public MemberResult Analyse(string label, string kinetic, Op? massForm, bool hermitian, bool rest, Op? subspace = null, Func<int, string>? classOf = null, Func<string, string>? conj = null, Blocks? blocks = null)
    {
        var (st, sz) = Kin(kinetic);
        return Analyse(label, kinetic, st, sz, massForm, hermitian, rest, subspace, classOf, conj, blocks);
    }

    public MemberResult Analyse(string label, string kinetic, Op st, Op sz, Op? massForm, bool hermitian, bool rest, Op? subspace = null, Func<int, string>? classOf = null, Func<string, string>? conj = null, Blocks? blocks = null)
    {
        var sys = Sys.Build(label, blocks ?? Bl, st, sz, massForm, hermitian, TwoJ, subspace, classOf ?? ClassOf);
        sys.RemoveContent();
        var res = new MemberResult { Label = label, Kinetic = kinetic, Reading = hermitian ? "real fields (Hermitian)" : "independent barred fields (operator, not symmetrised)", Dim = sys.Dim };
        var gs = sys.Kernel(1, 2, false);      // spacelike: only gauge directions
        res.GaugeCorankSpacelike = gs.Kernel;
        res.GaugeCorankTimelike = sys.Dim - sys.Rank(2, 1);
        var nk = sys.Kernel(1, 1);             // null, along +z
        res.NullKernel = nk.Kernel; res.Residue = hermitian ? nk.Residue : "n/a"; res.ResPos = nk.Pos; res.ResNeg = nk.Neg; res.ResZero = nk.Zero;
        res.ResidueHealthy = hermitian && (nk.Pos == 0 || nk.Neg == 0) && nk.Zero == gs.Kernel;
        foreach (var key in nk.ByClass.Keys.Union(gs.ByClass.Keys))
        {
            int n = nk.ByClass.GetValueOrDefault(key) - gs.ByClass.GetValueOrDefault(key);
            if (n != 0) res.Physical[key] = n;
        }
        var classes = res.Physical.Keys.Select(k => k.Split('|')[0]).Distinct().ToList();
        foreach (var c in classes)
        {
            int h = res.Physical.GetValueOrDefault(c + "|2h=+1") - res.Physical.GetValueOrDefault(c + "|2h=-1");
            int t = res.Physical.GetValueOrDefault(c + "|2h=+3") - res.Physical.GetValueOrDefault(c + "|2h=-3");
            res.HalfIndex[c] = h; res.ThreeHalfIndex[c] = t;
        }
        res.MasslessSpinHalf = res.Physical.Where(kv => kv.Key.EndsWith("1")).Sum(kv => kv.Value);
        res.MasslessSpinThreeHalf = res.Physical.Where(kv => kv.Key.EndsWith("3")).Sum(kv => kv.Value);
        res.NetChiral = res.HalfIndex.Values.Any(v => v != 0) || res.ThreeHalfIndex.Values.Any(v => v != 0);
        var cj = conj ?? Conj;
        res.RealityOk = res.Physical.All(kv => res.Physical.GetValueOrDefault(cj(kv.Key)) == kv.Value);
        if (rest) res.Rest = sys.RestSpectrum();
        res.System = sys;
        return res;
    }

    /// <summary>Rank of the span of a list of sparse operators (exact).</summary>
    public static int SpanRank(IReadOnlyList<Op> ops)
    {
        if (ops.Count == 0) return 0;
        var keys = new HashSet<int>();
        foreach (var o in ops) foreach (var k in o.E.Keys) keys.Add(k);
        var seen = new HashSet<string>();
        var rows = new List<Gz[]>();
        foreach (int k in keys)
        {
            var row = ops.Select(o => o.E.TryGetValue(k, out long v) ? v : 0L).ToArray();
            if (seen.Add(string.Join(",", row))) rows.Add(row.Select(v => new Gz(v, 0)).ToArray());
        }
        return Lin.Rank(rows.ToArray(), ops.Count);
    }

    /// <summary>Which (field type, half-spinor) pairs a real antisymmetric mass form couples; A = half {nu even, zeta odd}, B = the other half.</summary>
    public SortedDictionary<string, int> PairingSignature(Op a)
    {
        var sig = new SortedDictionary<string, int>(StringComparer.Ordinal);
        string Type(int idx)
        {
            int comp = idx / Op.N, state = idx % Op.N;
            bool even = Fm.M.Parity[state] == 1;
            string f = comp == 0 ? "nu" : Fm.Tangent.Contains(comp - 1) ? "zetaT" : "zetaN";
            bool halfA = comp == 0 ? even : !even;
            return $"{f}{(even ? "+" : "-")}({(halfA ? "A" : "B")})";
        }
        foreach (var (k, _) in a.E)
        {
            int r = k / Op.Dim, c = k % Op.Dim;
            string x = Type(r), y = Type(c);
            if (string.CompareOrdinal(x, y) > 0) (x, y) = (y, x);
            string key = $"{x} with {y}";
            sig[key] = sig.GetValueOrDefault(key) + 1;
        }
        return sig;
    }
}
