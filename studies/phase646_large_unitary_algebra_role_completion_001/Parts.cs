using System.Collections.Concurrent;
using System.Numerics;
using Phase632;
using Phase636;
using Phase637;
using Phase644;

namespace Phase646;

public sealed class Report
{
    public readonly List<(string Id, bool Passed, string Detail)> Checks = [];
    public void Check(string id, bool passed, string detail)
    {
        Checks.Add((id, passed, detail));
        if (!passed) Console.WriteLine($"  FAILED {id}: {detail}");
    }
}

public sealed class IntData
{
    public int[] Lorentz = [], GInt = [], GEven = [], Centre = [], SoInt = [];
    public int T, N;
}

public sealed record Block(string Name, int[] States, bool Right);

public static class Parts
{
    public const int Threads = 4;

    public static long Binom(int n, int k)
    {
        if (k < 0 || k > n) return 0;
        long r = 1;
        for (int i = 1; i <= k; i++) r = r * (n - k + i) / i;
        return r;
    }

    // ------------------------------------------------------------------ 1 + 2: structure, centraliser, Cartan data

    public static (IntData Data, object Json) Structure(Ctx c, Report rep, string tag, bool main)
    {
        var alg = c.A;
        int nInt = c.NInt;
        var d = new IntData { T = alg.TMask, N = alg.NMask };
        rep.Check($"{tag}/representation-and-form", c.Failures.Count == 0,
            c.Failures.Count == 0
                ? $"explicit {c.R.Dim}-dimensional representation agrees with the signed multiplication law on all {c.Dim} x {alg.N} blade-generator products; H = blade {c.HBlade} is Hermitian, H^2 = 1, tr H = 0 (signature ({c.R.Dim / 2},{c.R.Dim / 2})); all {c.Dim} elements f_J are H-anti-self-adjoint; Hermiticity of every f_J matches the combinatorial rule"
                : string.Join("; ", c.Failures));

        // block table
        int spatial = 0;
        for (int i = 1; i < 4; i++) spatial |= alg.TBit[i];
        var rows = new List<object>();
        long total = 0, compactTotal = 0; bool dimsOk = true;
        for (int p = 0; p <= 4; p++)
            for (int q = 0; q <= nInt; q++)
            {
                var bl = Enumerable.Range(0, c.Dim).Where(b => c.P[b] == p && c.Qd[b] == q).ToArray();
                long comp = bl.LongCount(b => c.Compact[b]);
                total += bl.Length; compactTotal += comp;
                if (bl.Length != Binom(4, p) * Binom(nInt, q)) dimsOk = false;
                long parityOdd = bl.LongCount(b => (Alg.Deg(b & spatial) & 1) != 0);
                rows.Add(new
                {
                    p, q, degree = p + q, dimension = bl.Length, factorOfI = Geo.PhaseIsI(p + q), compact = comp, nonCompact = bl.Length - comp,
                    oddUnderSpatialReflection = parityOdd,
                    lorentzType = p switch { 0 => "scalar", 4 => "pseudoscalar", 1 => "vector", 3 => "axial vector", _ => "antisymmetric tensor" },
                });
            }
        long half = c.R.Dim / 2;
        rep.Check($"{tag}/block-table", dimsOk && total == c.Dim && compactTotal == 2 * half * half,
            $"blocks (p,q): dimensions C(4,p) C({nInt},q), total {total}; compact (anti-Hermitian) directions {compactTotal} = dim u({half})+u({half}) = {2 * half * half}; factor i exactly for total degree 0,3 mod 4 (phase630 rule)");

        // centraliser of spin(1,3)
        d.Lorentz = Enumerable.Range(0, c.Dim).Where(b => c.P[b] == 2 && c.Qd[b] == 0).ToArray();
        d.GInt = Enumerable.Range(0, c.Dim).Where(b => d.Lorentz.All(l => c.Commute(b, l))).ToArray();
        bool onlyP04 = d.GInt.All(b => c.P[b] == 0 || c.P[b] == 4) && d.GInt.Length == 2 * (1 << nInt);
        // distinctness of images: [f_L, f_S] is a non-zero multiple of the blade S xor L, injective in S
        rep.Check($"{tag}/centraliser-of-lorentz", onlyP04,
            $"blades commuting with all 6 tangent bivectors: {d.GInt.Length} = exactly the blocks p = 0 and p = 4 (2 x 2^{nInt}). Since ad(f_L) maps each blade to 0 or to +-2 times a different blade, injectively, the centraliser is spanned by these blades (proved from that; computed blade by blade)");

        // complex structure and centre
        var inG = new bool[c.Dim];
        foreach (int b in d.GInt) inG[b] = true;
        bool jOk = alg.Mul(Alg.E(d.T), Alg.E(d.T)).Ph == 2;
        foreach (int b in d.GInt)
        {
            if (!c.Commute(d.T, b)) jOk = false;
            var m = alg.Mul(Alg.E(d.T), alg.F(b));
            if (!inG[m.B] || ((m.Ph - alg.F(m.B).Ph) & 1) != 0) jOk = false;
        }
        d.Centre = d.GInt.Where(b => d.GInt.All(x => c.Commute(b, x))).ToArray();
        int centreCompact = d.Centre.Count(b => c.Compact[b]);
        int compactInt = d.GInt.Count(b => c.Compact[b]);
        int derived = d.GInt.Count(b => d.GInt.Any(k => !c.Commute(k, b ^ k)));
        bool swap = !c.Compact[d.T]; // f_T Hermitian and H-anti-self-adjoint => H exchanges its two eigenspaces
        long m32 = 1L << (nInt / 2);
        rep.Check($"{tag}/centraliser-is-gl-m-C", jOk && d.Centre.Length == 2 && centreCompact == 1 && d.Centre.Contains(0) && d.Centre.Contains(d.T)
                                                   && compactInt == d.GInt.Length / 2 && derived == d.GInt.Length - 2 && swap,
            $"left multiplication by omega4 maps g_int to itself with real coefficients, squares to -1 and omega4 is central in g_int (so g_int is a complex Lie algebra of complex dimension {d.GInt.Length / 2}); centre = span{{f_0 = i, f_T = i omega4}} with f_0 compact and f_T non-compact; compact dimension {compactInt}; derived algebra = all {derived} non-central blades; f_T is Hermitian and H-anti-self-adjoint, so H exchanges the two 4D chiralities and X -> X restricted to one chirality is injective on g_int with image all of the complexified internal Clifford algebra = M({m32},C). Hence g_int = gl({m32},C) as a real Lie algebra (proved from these computed facts and blade independence); it is not u(a,b)+u(a,b), whose centre is compact");

        // parity-even part
        var p0 = d.GInt.Where(b => c.P[b] == 0).ToArray();
        int p0Compact = p0.Count(b => c.Compact[b]);
        var p0Centre = p0.Where(b => p0.All(x => c.Commute(b, x))).ToArray();
        long sq = 2L * p0Compact - m32 * m32; // (a-b)^2 for u(a,b), a+b = m32
        rep.Check($"{tag}/parity-even-part", p0.Length == 1 << nInt && sq >= 0 && p0Centre.Length == 1,
            $"p = 0 part (even under a spatial reflection; the p = 4 half is odd): dimension {p0.Length}, compact {p0Compact}, centre {p0Centre.Length}; a unitary algebra u(a,b) with a + b = {m32} and a^2 + b^2 = {p0Compact} has (a-b)^2 = {sq}");

        // so(internal)
        d.SoInt = d.GInt.Where(b => c.P[b] == 0 && c.Qd[b] == 2).ToArray();
        int soCompact = d.SoInt.Count(b => c.Compact[b]);

        // Cartan involution theta0 = -dagger: relations on g_int (and on the whole algebra for the main case)
        long viol = 0;
        foreach (int j in d.GInt)
            foreach (int k in d.GInt)
                if (!c.Commute(j, k) && c.Compact[j ^ k] != (c.Compact[j] == c.Compact[k])) viol++;
        long violAll = 0;
        if (main)
        {
            Parallel.For(0, c.Dim, new ParallelOptions { MaxDegreeOfParallelism = Threads }, () => 0L, (j, _, acc) =>
            {
                for (int k = 0; k < c.Dim; k++)
                    if (!c.Commute(j, k) && c.Compact[j ^ k] != (c.Compact[j] == c.Compact[k])) acc++;
                return acc;
            }, acc => Interlocked.Add(ref violAll, acc));
        }
        // trace form and Killing form (both diagonal in the blade basis)
        bool traceless = Enumerable.Range(1, c.Dim - 1).All(b => c.R.Blade[b].Trace(Enumerable.Range(0, c.R.Dim).ToArray()).IsZero);
        long trPos = 0, trNeg = 0, kPos = 0, kNeg = 0, kZero = 0; bool signsOk = true;
        var all = Enumerable.Range(0, c.R.Dim).ToArray();
        foreach (int b in d.GInt)
        {
            int k = MM.Ratio(MM.Mul(c.F[b], c.F[b]), MM.Id(c.R.Dim));
            if (k == 0) trPos++; else if (k == 2) trNeg++; else signsOk = false;
            if ((k == 2) != c.Compact[b]) signsOk = false;
            long kap = 0;
            foreach (int t in d.GInt) { int x = c.Br(b, t); if (x != 0) kap += x * c.Br(b, b ^ t); }
            if (kap > 0) kPos++; else if (kap < 0) kNeg++; else kZero++;
            if (kap > 0 && c.Compact[b] || kap < 0 && !c.Compact[b] || kap == 0 && !d.Centre.Contains(b)) signsOk = false;
        }
        rep.Check($"{tag}/cartan-involution-and-dressed-form",
            viol == 0 && violAll == 0 && traceless && signsOk && trPos == trNeg && kZero == 2 && soCompact == Binom(nInt, 2) - (long)alg.NAx.Count(a => alg.G.Sigma(a) > 0) * alg.NAx.Count(a => alg.G.Sigma(a) < 0),
            $"theta0 = -dagger maps every f_J to +-f_J; on g_int: k = {compactInt}, p = {d.GInt.Length - compactInt}, [k,k] in k, [k,p] in p, [p,p] in k on all {(long)d.GInt.Length * d.GInt.Length} ordered pairs (violations {viol}{(main ? $"; on the whole algebra, {(long)c.Dim * c.Dim} pairs: {violAll}" : "")}); every non-scalar blade is traceless, so tr(XY) and the Killing form are diagonal in the blade basis; trace form on g_int: inertia ({trPos},{trNeg},0), negative exactly on k; dressed form -tr(X theta0 Y): ({d.GInt.Length},0,0); Killing form: ({kPos},{kNeg},{kZero}), positive on p, negative on k, zero on the centre; internal bivectors (block (0,2)) lie in g_int: {d.SoInt.Length}, of which {soCompact} compact (in k_int) and {d.SoInt.Length - soCompact} non-compact. Lorentz acts trivially on g_int (it is the centraliser), so theta0 restricted to g_int commutes with the Lorentz action and the coset field is a set of Lorentz scalars (proved)");

        d.GEven = d.GInt.Where(b => (c.Qd[b] & 1) == 0).ToArray();
        var json = new
        {
            algebra = alg.Name, internalDimension = nInt, spinorDimension = c.R.Dim, blocks = rows,
            centraliserDimension = d.GInt.Length, centraliserIdentification = $"gl({m32},C) as a real Lie algebra",
            centreDimension = d.Centre.Length, centreCompactDimension = centreCompact,
            maximalCompactDimension = compactInt, cosetDimension = d.GInt.Length - compactInt,
            parityEvenDimension = p0.Length, parityEvenCompactDimension = p0Compact, parityEvenIdentification = $"u({m32 / 2},{m32 / 2})",
            internalSpinDimension = d.SoInt.Length, internalSpinCompact = soCompact,
            traceFormInertia = new[] { trPos, trNeg, 0 }, killingInertia = new[] { kPos, kNeg, kZero },
            cartanRelationViolations = viol, cartanRelationViolationsWholeAlgebra = violAll,
        };
        return (d, json);
    }

    /// <summary>Brute-force linear algebra (no blade-by-blade argument): centraliser of the six Lorentz generators in u(H) and in the full matrix algebra.</summary>
    public static (int InUnitary, int FullComplex, int Restricted) BruteCentraliser(Ctx c, IntData d)
    {
        int n = c.R.Dim;
        var all = Enumerable.Range(0, n).ToArray();
        var lor = d.Lorentz.Select(l => c.F[l].Dense(all, all)).ToArray();
        long[] Image(Cz[,] x)
        {
            var v = new long[lor.Length * 2 * n * n];
            for (int i = 0; i < lor.Length; i++)
            {
                var comm = Dn.Add(Dn.Mul(x, lor[i]), Dn.Mul(lor[i], x), -1);
                Array.Copy(Dn.Realify(comm), 0, v, i * 2 * n * n, 2 * n * n);
            }
            return v;
        }
        var rowsU = Enumerable.Range(0, c.Dim).Select(b => Image(c.F[b].Dense(all, all))).ToList();
        int inU = c.Dim - Dn.RankOfRows(rowsU);
        var rowsFull = new List<long[]>();
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                foreach (var unit in new[] { new Cz(1, 0), new Cz(0, 1) })
                {
                    var e = new Cz[n, n]; e[i, j] = unit;
                    rowsFull.Add(Image(e));
                }
        int full = 2 * n * n - Dn.RankOfRows(rowsFull);
        // restriction of the blade-spanned centraliser to one chirality: real rank
        var phT = c.R.Blade[d.T].Ph;
        int[] left = all.Where(s => phT[s] == phT[0]).ToArray();
        var idx = Enumerable.Repeat(-1, n).ToArray();
        for (int i = 0; i < left.Length; i++) idx[left[i]] = i;
        int restricted = Dn.RankOfRows(d.GInt.Select(b => Dn.Realify(c.F[b].Dense(left, idx))).ToList());
        return (inU, full / 2, restricted);
    }

    // ------------------------------------------------------------------ 3: fermion content and the cubic invariant

    public static int[] States(Ctx c, IntData d, int? a, int? b)
    {
        var phT = c.R.Blade[d.T].Ph; var phN = c.R.Blade[d.N].Ph;
        return Enumerable.Range(0, c.R.Dim).Where(s => (a is null || phT[s] == a) && (b is null || phN[s] == b)).ToArray();
    }

    /// <summary>
    /// Anomaly polynomial of a set of 4D Weyl multiplets on the real span of the given blades:
    /// D(X,Y,Z) = sum over left-handed blocks of tr_V(X{Y,Z}) + sum over right-handed blocks of conj tr_V(X{Y,Z})
    /// (a right-handed multiplet is a left-handed one in the conjugate representation), and the linear trace likewise.
    /// Returns the number of non-zero values on basis triples (i &lt;= j, any k).
    /// </summary>
    public static (long Cubic, long Linear, long Tested, string? Witness) Scan(Ctx c, IntData d, int[] blades, Block[] content)
    {
        var idx = Enumerable.Repeat(-1, c.Dim).ToArray();
        for (int i = 0; i < blades.Length; i++) idx[blades[i]] = i;
        foreach (var blk in content)
        {
            var inV = new bool[c.R.Dim];
            foreach (int s in blk.States) inV[s] = true;
            foreach (int b in blades)
                if (!inV[blk.States[0] ^ c.F[b].Flip]) throw new InvalidOperationException($"blade {b} does not preserve content block {blk.Name}");
        }
        int[] consts = new[] { 0, d.T, d.N, d.T ^ d.N }.Distinct().ToArray();
        long linear = 0;
        foreach (int b in blades)
        {
            var t = Cz.Zero;
            foreach (var blk in content) { var v = c.F[b].Trace(blk.States); t += blk.Right ? v.Conj : v; }
            if (!t.IsZero) linear++;
        }
        long cubic = 0, tested = 0; string? witness = null; var gate = new object();
        Parallel.For(0, blades.Length, new ParallelOptions { MaxDegreeOfParallelism = Threads }, () => (0L, 0L, (string?)null), (i, _, acc) =>
        {
            var fi = c.F[blades[i]];
            for (int j = i; j < blades.Length; j++)
            {
                var fj = c.F[blades[j]];
                foreach (int cst in consts)
                {
                    int k = idx[blades[i] ^ blades[j] ^ cst];
                    if (k < 0) continue;
                    var fk = c.F[blades[k]];
                    var t = Cz.Zero;
                    foreach (var blk in content)
                    {
                        var v = MM.Tr3(fi, fj, fk, blk.States) + MM.Tr3(fi, fk, fj, blk.States);
                        t += blk.Right ? v.Conj : v;
                    }
                    acc.Item2++;
                    if (!t.IsZero) { acc.Item1++; acc.Item3 ??= $"D(f_{blades[i]}, f_{blades[j]}, f_{blades[k]}) = {t}"; }
                }
            }
            return acc;
        }, acc => { lock (gate) { cubic += acc.Item1; tested += acc.Item2; witness ??= acc.Item3; } });
        return (cubic, linear, tested, witness);
    }

    public static List<Cz[,]> DenseOn(Ctx c, int[] blades, int[] states)
    {
        var idx = Enumerable.Repeat(-1, c.R.Dim).ToArray();
        for (int i = 0; i < states.Length; i++) idx[states[i]] = i;
        return blades.Select(b => c.F[b].Dense(states, idx)).ToList();
    }

    public static int ImageRank(Ctx c, int[] blades, int[] states) =>
        blades.Length == 0 ? 0 : Dn.RankOfRows(DenseOn(c, blades, states).Select(Dn.Realify).ToList());

    public sealed class AnomalyOut
    {
        public object Json = new();
        public int ImageDim, CompactImageDim, AnomalyFreeMax, EvenDim;
        public long SoCubic, SoLinear, CompactCubic, CompactLinear, SoCCubic, FullCubic, FullLinear;
        public Dictionary<string, (int Dim, int Image, long CubicA, long LinearA, long CubicB, long LinearB)> Ext = new();
    }

    public static AnomalyOut Anomaly(Ctx c, IntData d, Report rep, string tag, bool main)
    {
        var alg = c.A; int nInt = c.NInt;
        var o = new AnomalyOut();
        var mT = c.R.Blade[d.T]; var mN = c.R.Blade[d.N];
        if (mT.Flip != 0 || mN.Flip != 0) throw new InvalidOperationException("volume elements not diagonal");
        int a0 = mT.Ph[0], b0 = mN.Ph[0], a1 = (a0 + 2) & 3, b1 = (b0 + 2) & 3;
        var vA = States(c, d, a0, b0);
        var vPartner = States(c, d, a1, b1);
        var contentA = new[] { new Block("left (2,1) x S_int+", vA, false) };
        var contentB = new[] { new Block("left (2,1) x S_int+", vA, false), new Block("right (1,2) x S_int-", vPartner, true) };
        var contentC = new[] { new Block("left (2,1) x (S_int+ + S_int-)", States(c, d, a0, null), false), new Block("right (1,2) x (S_int+ + S_int-)", States(c, d, a1, null), true) };
        int mult = vA.Length / 2; // internal half-spinor dimension (the 4D Weyl factor is 2)
        bool sizes = vA.Length == c.R.Dim / 4 && vPartner.Length == vA.Length && !c.Compact[d.T];

        o.EvenDim = d.GEven.Length;
        bool evenPreserve = d.GEven.All(b => c.Commute(b, d.N)) && d.GInt.Where(b => (c.Qd[b] & 1) != 0).All(b => !c.Commute(b, d.N));
        var evenCompact = d.GEven.Where(b => c.Compact[b]).ToArray();
        var evenP0 = d.GEven.Where(b => c.P[b] == 0).ToArray();
        o.ImageDim = ImageRank(c, d.GEven, vA);
        o.CompactImageDim = ImageRank(c, evenCompact, vA);
        int p0Image = ImageRank(c, evenP0, vA);
        int p0CompactImage = ImageRank(c, evenP0.Where(b => c.Compact[b]).ToArray(), vA);
        // the Lorentz factor acts on the 2 Weyl components; the internal multiplicity space has dimension mult
        rep.Check($"{tag}/action-on-family", sizes && evenPreserve && o.ImageDim == 2 * mult * mult && o.CompactImageDim == mult * mult && (!main || (p0Image == mult * mult && 2L * p0CompactImage == (long)mult * mult)),
            $"family = (2,1) x S_int+ ({vA.Length} complex components, internal multiplicity {mult}); elements of g_int with even internal degree ({d.GEven.Length}) commute with the internal volume element and preserve it, odd ones ({d.GInt.Length - d.GEven.Length}) exchange S_int+ and S_int-; image of the even part on the family: real dimension {o.ImageDim} = dim gl({mult},C); image of its compact part: {o.CompactImageDim} = dim u({mult}); image of the parity-even (p = 0) part: {p0Image}, compact {p0CompactImage} (u(a,b) with a + b = {mult}: (a-b)^2 = {2L * p0CompactImage - (long)mult * mult})");

        var scanCompact = Scan(c, d, evenCompact, contentA);
        var scanEven = Scan(c, d, d.GEven, contentA);
        var scanSo = Scan(c, d, d.SoInt, contentA);
        var centreLike = d.GEven.Where(b => c.Qd[b] == 0 || c.Qd[b] == nInt).ToArray();
        var scanCentre = Scan(c, d, centreLike, contentA);
        var soC = d.GInt.Where(b => c.Qd[b] == 2).ToArray();
        var scanSoC = Scan(c, d, soC, contentA);
        int soCImage = ImageRank(c, soC, vA);
        int soCCompact = soC.Count(b => c.Compact[b]);
        bool soCClosed = c.Closure(soC).Count(x => x) == soC.Length;
        var scanC = Scan(c, d, d.GInt, contentC);
        var scanB = Scan(c, d, d.GEven, contentB);
        var soCC = d.GInt.Where(b => c.Qd[b] == 2 || c.Qd[b] == nInt - 2).ToArray();
        var scanSoCCB = Scan(c, d, soCC, contentB);
        var diagPlusCentre = soC.Concat(d.Centre).ToArray();
        var scanDiagB = Scan(c, d, diagPlusCentre, contentB);
        var scanDiagA = Scan(c, d, diagPlusCentre, contentA);

        o.SoCubic = scanSo.Cubic; o.SoLinear = scanSo.Linear; o.CompactCubic = scanCompact.Cubic; o.CompactLinear = scanCompact.Linear; o.SoCCubic = scanSoC.Cubic; o.FullCubic = scanC.Cubic; o.FullLinear = scanC.Linear;
        // extension table: algebra generated by the internal spin algebra and one further even block
        var ext = new List<object>();
        for (int p = 0; p <= 4; p += 4)
            for (int q = 0; q <= nInt; q += 2)
            {
                if (p == 0 && q == 2) continue;
                var blk = d.GInt.Where(b => c.P[b] == p && c.Qd[b] == q).ToArray();
                var cl = c.Closure(d.SoInt.Concat(blk));
                var list = Enumerable.Range(0, c.Dim).Where(b => cl[b]).ToArray();
                int img = ImageRank(c, list, vA);
                var sA = Scan(c, d, list, contentA);
                var sB = Scan(c, d, list, contentB);
                o.Ext[$"({p},{q})"] = (list.Length, img, sA.Cubic, sA.Linear, sB.Cubic, sB.Linear);
                ext.Add(new
                {
                    addedBlock = $"({p},{q})", blockDimension = blk.Length, generatedDimension = list.Length, imageOnFamily = img,
                    cubicNonZeroOneFamily = sA.Cubic, linearNonZeroOneFamily = sA.Linear, anomalyFreeOneFamily = sA.Cubic == 0 && sA.Linear == 0,
                    cubicNonZeroChiralHalf = sB.Cubic, linearNonZeroChiralHalf = sB.Linear, anomalyFreeChiralHalf = sB.Cubic == 0 && sB.Linear == 0,
                    witness = sA.Witness ?? sB.Witness,
                });
            }

        o.Json = new
        {
            familyComplexDimension = vA.Length, internalMultiplicity = mult,
            evenInternalDimension = d.GEven.Length, imageOnFamily = o.ImageDim, imageIdentification = $"gl({mult},C)",
            compactImage = o.CompactImageDim, parityEvenImage = p0Image, parityEvenCompactImage = p0CompactImage,
            oneFamily = new
            {
                compactPart = new { generators = evenCompact.Length, cubicNonZero = scanCompact.Cubic, linearNonZero = scanCompact.Linear, triplesTested = scanCompact.Tested, witness = scanCompact.Witness },
                evenPart = new { generators = d.GEven.Length, cubicNonZero = scanEven.Cubic, linearNonZero = scanEven.Linear, triplesTested = scanEven.Tested },
                internalSpin = new { generators = d.SoInt.Length, cubicNonZero = scanSo.Cubic, linearNonZero = scanSo.Linear, triplesTested = scanSo.Tested },
                internalSpinPlusPseudoscalarPartner = new { generators = soC.Length, closed = soCClosed, imageOnFamily = soCImage, compact = soCCompact, cubicNonZero = scanSoC.Cubic, linearNonZero = scanSoC.Linear, triplesTested = scanSoC.Tested },
                scalarsAndVolumeElements = new { generators = centreLike.Length, cubicNonZero = scanCentre.Cubic, linearNonZero = scanCentre.Linear },
                spinPlusCentre = new { generators = diagPlusCentre.Length, cubicNonZero = scanDiagA.Cubic, linearNonZero = scanDiagA.Linear },
            },
            chiralHalf = new
            {
                description = "(2,1) x S_int+ plus (1,2) x S_int-: two left-handed multiplets",
                evenPart = new { generators = d.GEven.Length, cubicNonZero = scanB.Cubic, linearNonZero = scanB.Linear },
                twoCopiesOfComplexifiedSpin = new { generators = soCC.Length, cubicNonZero = scanSoCCB.Cubic, linearNonZero = scanSoCCB.Linear },
                complexifiedSpinPlusCentre = new { generators = diagPlusCentre.Length, cubicNonZero = scanDiagB.Cubic, linearNonZero = scanDiagB.Linear },
            },
            fullSpinor = new { generators = d.GInt.Length, cubicNonZero = scanC.Cubic, linearNonZero = scanC.Linear, triplesTested = scanC.Tested },
            extensionTable = ext,
        };
        rep.Check($"{tag}/full-spinor-is-vectorlike", scanC.Cubic == 0 && scanC.Linear == 0,
            $"full spinor (both 4D chiralities, all internal components): the anomaly polynomial vanishes identically on all of g_int ({scanC.Tested} basis triples, {d.GInt.Length} linear traces): the opposite half cancels everything; the content is then non-chiral");
        if (main)
        {
            rep.Check($"{tag}/unitary-gauging-is-anomalous", scanCompact.Cubic > 0 && scanCompact.Linear > 0 && scanEven.Cubic > 0 && scanCentre.Linear > 0 && scanDiagA.Cubic > 0,
                $"one family: cubic invariant on the compact part u({mult}): {scanCompact.Cubic} non-zero basis values of {scanCompact.Tested} (e.g. {scanCompact.Witness}); linear trace non-zero on {scanCompact.Linear} compact generators; scalars and volume elements: {scanCentre.Linear} of {centreLike.Length} have non-zero trace; spin algebra plus centre: {scanDiagA.Cubic} non-zero cubic values (mixed abelian-spin-spin)");
            rep.Check($"{tag}/spin-and-pseudoscalar-partner-anomaly-free",
                scanSo.Cubic == 0 && scanSo.Linear == 0 && scanSoC.Cubic == 0 && scanSoC.Linear == 0 && soCClosed && soCImage == soC.Length && soCCompact == soC.Length / 2,
                $"one family: cubic invariant and linear trace vanish identically on block (0,2) ({d.SoInt.Length} generators, {scanSo.Tested} triples) and on (0,2)+(4,2) ({soC.Length} generators, closed under the bracket, faithful on the family, {soCCompact} compact; {scanSoC.Tested} triples)");
            rep.Check($"{tag}/chiral-half", scanB.Cubic > 0 && scanSoCCB.Cubic == 0 && scanSoCCB.Linear == 0 && scanDiagB.Cubic == 0 && scanDiagB.Linear == 0,
                $"14D chiral half (two left-handed multiplets): even part of g_int anomalous ({scanB.Cubic} non-zero); blocks (0,2),(4,2),(0,{nInt - 2}),(4,{nInt - 2}) ({soCC.Length} generators): identically zero; (0,2)+(4,2)+centre ({diagPlusCentre.Length}): identically zero (the central pair is vectorlike here)");
        }
        return o;
    }

    /// <summary>Dense cross-check of the monomial trace path and irreducibility data for the maximality argument (main case).</summary>
    public static object Maximality(Ctx c, IntData d, Report rep, string tag)
    {
        int nInt = c.NInt;
        var mT = c.R.Blade[d.T]; var mN = c.R.Blade[d.N];
        var vA = States(c, d, mT.Ph[0], mN.Ph[0]);
        var content = new[] { new Block("A", vA, false) };
        // dense cross-check on the 90 generators and on sampled triples of the even part
        var soC = d.GInt.Where(b => c.Qd[b] == 2).ToArray();
        var dense = DenseOn(c, soC, vA);
        long mismatch = 0, nonZero = 0, triples = 0;
        for (int j = 0; j < soC.Length; j++)
            for (int k = j; k < soC.Length; k++)
            {
                var anti = Dn.Add(Dn.Mul(dense[j], dense[k]), Dn.Mul(dense[k], dense[j]));
                for (int i = 0; i < soC.Length; i++)
                {
                    var v = Dn.TrProd(dense[i], anti);
                    var w = MM.Tr3(c.F[soC[i]], c.F[soC[j]], c.F[soC[k]], vA) + MM.Tr3(c.F[soC[i]], c.F[soC[k]], c.F[soC[j]], vA);
                    triples++;
                    if (v != w) mismatch++;
                    if (!v.IsZero) nonZero++;
                }
            }
        var rng = new Random(646);
        var denseEven = DenseOn(c, d.GEven, vA);
        long sampleMismatch = 0, sampleNonZero = 0; int samples = 20000;
        for (int t = 0; t < samples; t++)
        {
            int i = rng.Next(d.GEven.Length), j = rng.Next(d.GEven.Length);
            int kb = d.GEven[i] ^ d.GEven[j] ^ (rng.Next(2) == 0 ? 0 : d.T) ^ (rng.Next(2) == 0 ? 0 : d.N);
            int k = Array.IndexOf(d.GEven, kb);
            var v = Dn.TrProd(denseEven[i], Dn.Add(Dn.Mul(denseEven[j], denseEven[k]), Dn.Mul(denseEven[k], denseEven[j])));
            var w = MM.Tr3(c.F[d.GEven[i]], c.F[d.GEven[j]], c.F[d.GEven[k]], vA) + MM.Tr3(c.F[d.GEven[i]], c.F[d.GEven[k]], c.F[d.GEven[j]], vA);
            if (v != w) sampleMismatch++;
            if (!v.IsZero) sampleNonZero++;
        }
        rep.Check($"{tag}/dense-cross-check", mismatch == 0 && nonZero == 0 && sampleMismatch == 0 && sampleNonZero > 0,
            $"dense {vA.Length}x{vA.Length} matrices: all {triples} triples of the 90-dimensional algebra agree with the monomial path and vanish; {samples} random selection-rule-allowed triples of the even part agree, {sampleNonZero} of them non-zero");

        // classes of even internal blades modulo complement = a complex basis of End(S_int+)
        int nMask = d.N;
        int low = nMask & -nMask;
        var classes = Enumerable.Range(0, c.Dim).Where(b => (b & ~nMask) == 0 && (Alg.Deg(b) & 1) == 0 && (b & low) == 0).ToArray();
        var pairs = new List<int>();
        for (int a = 0; a < c.A.N; a++) for (int b = a + 1; b < c.A.N; b++) if (((nMask >> a) & 1) != 0 && ((nMask >> b) & 1) != 0) pairs.Add((1 << a) | (1 << b));
        BigInteger Character(int s)
        {
            BigInteger x = 0;
            for (int i = 0; i < pairs.Count; i++) if ((Alg.Deg(s & pairs[i]) & 1) != 0) x |= BigInteger.One << i;
            return x;
        }
        bool complementSame = classes.All(s => Character(s) == Character(s ^ nMask));
        int distinct = classes.Select(Character).Distinct().Count();
        int Canon(int s) => (s & low) != 0 ? s ^ nMask : s;
        int Orbit(int start)
        {
            var seen = new HashSet<int> { start }; var queue = new Queue<int>(); queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int s = queue.Dequeue();
                foreach (int pr in pairs)
                {
                    if ((Alg.Deg(s & pr) & 1) == 0) continue; // commuting
                    int t = Canon(s ^ pr);
                    if (seen.Add(t)) queue.Enqueue(t);
                }
            }
            return seen.Count;
        }
        var byType = classes.GroupBy(s => Math.Min(Alg.Deg(s), nInt - Alg.Deg(s))).OrderBy(g => g.Key).Select(g => new { type = g.Key, count = g.Count(), orbit = Orbit(g.First()) }).ToList();
        bool irreducible = byType.All(g => g.count == g.orbit);
        int big = byType.Count > 2 ? byType[2].count : 0;
        // sl(16): witness of a non-zero cubic value involving the third component
        var withFour = d.GEven.Where(b => c.P[b] == 0 && (c.Qd[b] == 2 || c.Qd[b] == 4)).ToArray();
        var scanFour = Scan(c, d, withFour, content);
        rep.Check($"{tag}/maximality-ingredients", complementSame && distinct == classes.Length && irreducible && byType.Count == 3 && byType[0].count == 1 && byType[1].count == 45 && big == 210 && scanFour.Cubic > 0,
            $"End(S_int+) has the complex basis of {classes.Length} even internal blade classes (blade ~ complement): 1 + 45 + 210 by degree; the sign characters of the {pairs.Count} bivector conjugations separate all {distinct} classes and coincide on a blade and its complement, and bracketing with bivectors connects each degree class into one orbit ({string.Join(", ", byType.Select(g => $"{g.count}:{g.orbit}"))}); hence 1, 45, 210 are irreducible and pairwise inequivalent under the complexified spin algebra (proved from these computed facts), and the complex subalgebras containing it are exactly so(10,C), so(10,C)+C, sl(16,C), gl(16,C). Cubic invariant on bivectors + four-vectors: {scanFour.Cubic} non-zero values (e.g. {scanFour.Witness})");
        return new { denseTriples = triples, denseMismatch = mismatch, sampled = samples, sampledNonZero = sampleNonZero, classes = classes.Length, degreeClasses = byType, charactersDistinct = distinct };
    }

    // ------------------------------------------------------------------ 2: gauge engine

    public static object GaugeEngine(Ctx c, IntData d, Report rep, string tag)
    {
        long f2 = Phase640.PartGroup.F2;
        Phase640.GaugeSpec Spec(string name, int[] blades, bool dressed)
        {
            int dg = blades.Length;
            var nc = Enumerable.Range(0, dg).Where(i => !c.Compact[blades[i]]).ToArray();
            int dp = dressed ? nc.Length : 0;
            var ga = new long[dg, dg];
            for (int i = 0; i < dg; i++) ga[i, i] = dressed || c.Compact[blades[i]] ? 1 : -1;
            var gp = new long[dp, dp]; var cm = new long[dg, dp];
            for (int i = 0; i < dp; i++) { gp[i, i] = 1; cm[nc[i], i] = 1; }
            return new Phase640.GaugeSpec { Name = name, DG = dg, DP = dp, GramA = ga, GramP = gp, C = cm, F2 = dressed ? f2 : 0 };
        }
        int compactBlade = d.GInt.First(b => c.Compact[b] && !d.Centre.Contains(b));
        int nonCompactBlade = d.GInt.First(b => !c.Compact[b] && !d.Centre.Contains(b));
        var sC = Spec("one compact generator", [compactBlade], true);
        var sN = Spec("one non-compact generator, dressed", [nonCompactBlade], true);
        var sU = Spec("one non-compact generator, undressed", [nonCompactBlade], false);
        var nulls = Phase640.PartGroup.NullShells; var massive = Phase640.PartGroup.MassiveShells;
        object Rows(Phase640.GaugeSpec s, long[][] xis) => xis.Select(xi => Phase640.PartGroup.ShellRow(Phase640.Gauge.Residue(s, xi))).ToList();
        var rC = nulls.Select(xi => Phase640.Gauge.Residue(sC, xi)).ToList();
        var rCm = massive.Select(xi => Phase640.Gauge.Residue(sC, xi)).ToList();
        var rN = massive.Select(xi => Phase640.Gauge.Residue(sN, xi)).ToList();
        var rNn = nulls.Select(xi => Phase640.Gauge.Residue(sN, xi)).ToList();
        var rU = nulls.Select(xi => Phase640.Gauge.Residue(sU, xi)).ToList();
        var compC = Phase640.Gauge.ShellCompleteness(sC, Phase640.PartGroup.KSpatial, []);
        var compN = Phase640.Gauge.ShellCompleteness(sN, Phase640.PartGroup.KSpatial, [new Phase633.Fr(f2, 1)]);
        int nk = d.GInt.Count(b => c.Compact[b]), np = d.GInt.Length - nk;
        bool perBlock = rC.All(r => r.Pos == 2 && r.Neg == 0 && r.NonSimple == 0 && r.GaugeInKernel) && rCm.All(r => r.KernelDim == r.GaugeDim)
                        && rN.All(r => r.Pos == 3 && r.Neg == 0 && r.NonSimple == 0 && r.GaugeInKernel) && rNn.All(r => r.Pos == 0 && r.Neg == 0 && r.NonSimple == 0)
                        && rU.All(r => r.Pos == 0 && r.Neg == 2) && compC.Complete && compN.Complete;
        rep.Check($"{tag}/gauge-engine-per-generator", perBlock,
            $"phase640 gauge engine on single-generator blocks (the dressed form and the coset form are diagonal in the blade basis, so the symbol of g_int is the direct sum of {nk} compact and {np} non-compact blocks: proved from the computed diagonality): compact (2,0) at {nulls.Length} null covectors, nothing at the massive shell; non-compact with its coset scalar (3,0) at {massive.Length} covectors of xi^2 = {f2}, nothing at the null cone; undressed non-compact (0,2); determinants: {compC.Summary} | {compN.Summary}. Totals for g_int: {2L * nk} massless + {3L * np} massive polarisations of one sign; undressed: ({2L * nk},{2L * np}) at the null cone");

        // full engine on the 90-dimensional candidate and on the 45-dimensional spin algebra
        var soC = d.GInt.Where(b => c.Qd[b] == 2).ToArray();
        var full = Spec("so(10,C) as a real algebra, dressed", soC, true);
        var fullU = Spec("so(10,C) as a real algebra, undressed trace form", soC, false);
        var fN = nulls.Select(xi => Phase640.Gauge.Residue(full, xi)).ToList();
        var fM = massive.Select(xi => Phase640.Gauge.Residue(full, xi)).ToList();
        var fU = nulls.Take(1).Select(xi => Phase640.Gauge.Residue(fullU, xi)).ToList();
        var compF = Phase640.Gauge.ShellCompleteness(full, Phase640.PartGroup.KSpatial, [new Phase633.Fr(f2, 1)]);
        int ck = soC.Count(b => c.Compact[b]), cp = soC.Length - ck;
        rep.Check($"{tag}/gauge-engine-complexified-spin",
            fN.All(r => r.Pos == 2 * ck && r.Neg == 0 && r.NonSimple == 0 && r.GaugeInKernel) && fM.All(r => r.Pos == 3 * cp && r.Neg == 0 && r.NonSimple == 0 && r.GaugeInKernel)
            && fU.All(r => r.Pos == 2 * ck && r.Neg == 2 * cp) && compF.Complete,
            $"full engine on blocks (0,2)+(4,2) ({soC.Length} generators, {cp} coset scalars, {full.Dim} variables): null cone ({fN[0].Pos},{fN[0].Neg}) with {fN[0].Zero} gauge zeros at {nulls.Length} covectors; massive shell ({fM[0].Pos},{fM[0].Neg}) at {massive.Length} covectors; undressed ({fU[0].Pos},{fU[0].Neg}); {compF.Summary}");
        return new
        {
            compactGenerators = nk, nonCompactGenerators = np, masslessPolarisations = 2L * nk, massivePolarisations = 3L * np,
            perGenerator = new { compactNull = Rows(sC, nulls), nonCompactMassive = Rows(sN, massive), undressedNonCompactNull = Rows(sU, nulls) },
            complexifiedSpin = new { generators = soC.Length, compact = ck, nonCompact = cp, nullCone = Rows(full, nulls.Take(1).ToArray()), massive = Rows(full, massive.Take(1).ToArray()), determinant = compF.Summary },
        };
    }

    // ------------------------------------------------------------------ 4: mixed blocks

    public static List<long[,]> InvariantForms(long[][,] ad, int[] sub, int symmetry)
    {
        int n = sub.Length;
        var rows = new List<long[]>();
        foreach (var a in ad)
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    var row = new long[n * n]; bool any = false;
                    for (int k = 0; k < n; k++)
                    {
                        long x = a[sub[k], sub[i]]; if (x != 0) { row[k * n + j] += x; any = true; }
                        long y = a[sub[k], sub[j]]; if (y != 0) { row[i * n + k] += y; any = true; }
                    }
                    if (any) rows.Add(row);
                }
        for (int i = 0; i < n; i++)
            for (int j = symmetry > 0 ? i + 1 : i; j < n; j++)
            {
                var row = new long[n * n];
                row[i * n + j] += 1; row[j * n + i] -= symmetry;
                rows.Add(row);
            }
        var ns = Lin.Nullspace(rows, n * n);
        return ns.Select(v => { var m = new long[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = v[i * n + j]; return m; }).ToList();
    }

    public static object Mixed(Ctx c, IntData d, Report rep, string tag)
    {
        var alg = c.A;
        var tb = Enumerable.Range(0, c.Dim).Where(b => (b & ~d.T) == 0).ToArray(); // 16 tangent blades
        var ti = Enumerable.Repeat(-1, c.Dim).ToArray();
        for (int i = 0; i < tb.Length; i++) ti[tb[i]] = i;
        var ad = d.Lorentz.Select(l =>
        {
            var a = new long[16, 16];
            foreach (int p in tb) { int x = c.Br(l, p); if (x != 0) a[ti[p ^ l], ti[p]] = x; }
            return a;
        }).ToArray();
        // the blocks (p, S') carry the same Lorentz representation as (p, empty)
        long eqBad = 0, parBad = 0, eqTested = 0;
        var relPar = new Dictionary<(int, int), int>();
        for (int s = 0; s < c.Dim; s++)
        {
            if ((s & d.T) != 0) continue;
            foreach (int p in tb)
            {
                int Rel(int pp) { var m = alg.Mul(alg.F(pp), Alg.E(s)); return (m.Ph - alg.F(pp | s).Ph) & 3; }
                int rp = Rel(p);
                var key = (Alg.Deg(p), Alg.Deg(s));
                if (relPar.TryGetValue(key, out int old)) { if (old != (rp & 1)) parBad++; } else relPar[key] = rp & 1;
                foreach (int l in d.Lorentz)
                {
                    eqTested++;
                    if (!c.Commute(l, s)) { eqBad++; continue; }
                    int r0 = c.Br(l, p), r1 = c.Br(l, p | s);
                    if ((r0 == 0) != (r1 == 0)) { eqBad++; continue; }
                    if (r0 == 0) continue;
                    var lhs = Cz.Unit(rp) * new Cz(r1, 0);
                    var rhs = Cz.Unit(Rel(p ^ l)) * new Cz(r0, 0);
                    if (lhs != rhs) eqBad++;
                }
            }
        }
        var blockRows = new List<object>();
        bool formsOk = true;
        var counts = new Dictionary<int, int>();
        var rng = new Random(4);
        foreach (int p in new[] { 1, 2, 3 })
        {
            var sub = Enumerable.Range(0, 16).Where(i => Alg.Deg(tb[i]) == p).ToArray();
            var sym = InvariantForms(ad, sub, +1);
            var anti = InvariantForms(ad, sub, -1);
            counts[p] = sym.Count;
            var inertias = sym.Select(s => Sym.Inertia(s)).ToList();
            var combos = new List<(long, long, long)>();
            for (int t = 0; t < 8; t++)
            {
                var m = new long[sub.Length, sub.Length]; bool nz = false;
                foreach (var s in sym) { long co = rng.Next(-5, 6); if (co != 0) nz = true; for (int i = 0; i < sub.Length; i++) for (int j = 0; j < sub.Length; j++) m[i, j] += co * s[i, j]; }
                if (!nz) continue;
                var ine = Sym.Inertia(m); combos.Add((ine.Pos, ine.Neg, ine.Zero));
            }
            bool definite = inertias.Concat(combos.Select(x => (Pos: x.Item1, Neg: x.Item2, Zero: x.Item3))).Any(x => (x.Pos == 0 || x.Neg == 0) && x.Pos + x.Neg > 0);
            bool jOk = true;
            if (p == 2)
            {
                // J = left multiplication by omega4 on tangent bivectors
                var j = new long[6, 6];
                for (int i = 0; i < 6; i++)
                {
                    var m = alg.Mul(Alg.E(d.T), alg.F(tb[sub[i]]));
                    int rel = (m.Ph - alg.F(m.B).Ph) & 3;
                    if ((rel & 1) != 0) jOk = false;
                    j[Array.IndexOf(sub, ti[m.B]), i] = rel == 0 ? 1 : -1;
                }
                long[,] Mul(long[,] x, long[,] y) { var z = new long[6, 6]; for (int i = 0; i < 6; i++) for (int k = 0; k < 6; k++) for (int l = 0; l < 6; l++) z[i, l] += x[i, k] * y[k, l]; return z; }
                long[,] Tr(long[,] x) { var z = new long[6, 6]; for (int i = 0; i < 6; i++) for (int k = 0; k < 6; k++) z[k, i] = x[i, k]; return z; }
                bool Eq(long[,] x, long[,] y, long s) { for (int i = 0; i < 6; i++) for (int k = 0; k < 6; k++) if (x[i, k] != s * y[i, k]) return false; return true; }
                var id = new long[6, 6]; for (int i = 0; i < 6; i++) id[i, i] = 1;
                if (!Eq(Mul(j, j), id, -1)) jOk = false;
                foreach (var a in ad)
                {
                    var asub = new long[6, 6];
                    for (int i = 0; i < 6; i++) for (int k = 0; k < 6; k++) asub[i, k] = a[sub[i], sub[k]];
                    if (!Eq(Mul(j, asub), Mul(asub, j), 1)) jOk = false;
                }
                foreach (var s in sym) if (!Eq(Mul(Tr(j), Mul(s, j)), s, -1)) jOk = false;
            }
            if (definite || !jOk || anti.Count != 0) formsOk = false;
            blockRows.Add(new
            {
                p, dimension = sub.Length, invariantSymmetricForms = sym.Count, invariantAntisymmetricForms = anti.Count,
                basisInertias = inertias.Select(x => new[] { x.Pos, x.Neg, x.Zero }).ToList(),
                sampledCombinationInertias = combos.Select(x => new[] { x.Item1, x.Item2, x.Item3 }).Distinct(new ArrCmp()).ToList(),
                anyDefinite = definite, antiIsometryJ = p == 2 ? jOk : (bool?)null,
            });
        }
        var allSub = Enumerable.Range(0, 16).ToArray();
        int symAll = InvariantForms(ad, allSub, +1).Count, antiAll = InvariantForms(ad, allSub, -1).Count;
        var odd = Enumerable.Range(0, 16).Where(i => (Alg.Deg(tb[i]) & 1) != 0).ToArray();
        int symOdd = InvariantForms(ad, odd, +1).Count;
        rep.Check($"{tag}/lorentz-invariant-forms", formsOk && counts[1] == 1 && counts[2] == 2 && counts[3] == 1 && symAll == 8 && antiAll == 2 && symOdd == 3 && eqBad == 0 && parBad == 0,
            $"invariant symmetric forms on Lambda^p(R^(1,3)) under the six Lorentz generators (exact nullspace): {counts[1]}, {counts[2]}, {counts[3]} for p = 1, 2, 3; none definite (vector and axial vector: one form of inertia {{1,3}}; bivectors: J = omega4 commutes with the action, J^2 = -1, J^T S J = -S for every invariant S, so every non-zero member has inertia (3,3)); on all 16 tangent blades: {symAll} symmetric, {antiAll} antisymmetric invariants; on vector + axial vector: {symOdd} (= eta (x) symmetric 2x2). Every block (p,S') is the same Lorentz representation as (p, empty): [f_L, f_P e_S'] = [f_L, f_P] e_S' on {eqTested} cases, failures {eqBad}, with a block-constant phase (failures {parBad}). Consequence (proved): a positive-semidefinite Lorentz-invariant symmetric form on u(64,64) has every block with p = 1, 2, 3 in its radical");

        // Cartan involution and boosts
        int lorCompact = d.Lorentz.Count(b => c.Compact[b]);
        bool boostsReal = d.Lorentz.All(l =>
        {
            var prods = d.Lorentz.Select(p => (long)c.Br(l, p) * c.Br(l, p ^ l)).Where(x => x != 0).ToList();
            return c.Compact[l] ? prods.All(x => x < 0) : prods.All(x => x > 0);
        });
        rep.Check($"{tag}/no-lorentz-commuting-cartan-involution", lorCompact == 3 && boostsReal,
            $"theta0 fixes {lorCompact} of the 6 Lorentz generators (the rotations) and reverses the 3 boosts; ad(boost)^2 = +4 and ad(rotation)^2 = -4 on the Lorentz generators they do not commute with. Proved from this: if an involutive automorphism theta of a subalgebra containing spin(1,3) commuted with ad(boost), theta(boost) - boost would be central, so ad(boost) = ad(its compact part) would have imaginary spectrum, contradicting the eigenvalues +-2; hence no Cartan involution, and no dressed positive form, is Lorentz invariant on any subalgebra containing spin(1,3)");

        // closures
        var keys = new List<(int P, int Q)>();
        for (int p = 1; p <= 3; p++) for (int q = 0; q <= c.NInt; q++) if (!(p == 2 && q == 0)) keys.Add((p, q));
        var res = new ConcurrentDictionary<(int, int), (int WithSpin, int SpinCompact, int WithInt)>();
        var baseSpin = d.Lorentz.Concat(d.SoInt).ToArray();
        var baseInt = d.Lorentz.Concat(d.GInt).ToArray();
        Parallel.ForEach(keys, new ParallelOptions { MaxDegreeOfParallelism = Threads }, key =>
        {
            var blk = Enumerable.Range(0, c.Dim).Where(b => c.P[b] == key.P && c.Qd[b] == key.Q).ToArray();
            var c1 = c.Closure(baseSpin.Concat(blk));
            var c2 = c.Closure(baseInt.Concat(blk));
            int n1 = 0, k1 = 0;
            for (int b = 0; b < c.Dim; b++) if (c1[b]) { n1++; if (c.Compact[b]) k1++; }
            res[key] = (n1, k1, c2.Count(x => x));
        });
        var closureRows = keys.Select(k => new { p = k.P, q = k.Q, blockDimension = Binom(4, k.P) * Binom(c.NInt, k.Q), generatedWithLorentzAndInternalSpin = res[k].WithSpin, compactInThat = res[k].SpinCompact, generatedWithLorentzAndCentraliser = res[k].WithInt }).ToList();
        return new { tangentBlocks = blockRows, invariantSymmetricOnAllTangentBlades = symAll, invariantAntisymmetricOnAllTangentBlades = antiAll, lorentzCompactGenerators = lorCompact, closures = closureRows, closureMap = keys.ToDictionary(k => $"({k.P},{k.Q})", k => new[] { res[k].WithSpin, res[k].SpinCompact, res[k].WithInt }) };
    }

    private sealed class ArrCmp : IEqualityComparer<long[]>
    {
        public bool Equals(long[]? x, long[]? y) => x is not null && y is not null && x.SequenceEqual(y);
        public int GetHashCode(long[] o) => o.Aggregate(17, (h, v) => h * 31 + v.GetHashCode());
    }

    // ------------------------------------------------------------------ 5: first-order roles

    public sealed class FoResult
    {
        public string Name = "";
        public int Na, Nh, Components, MaxComponent;
        public long RankQ, ADrop, AMult, HDrop, QPos, QNeg;
        public long[] Res1 = new long[4], Res2 = new long[4];
        public long InternalQEntries, InternalCEntries;
        public SortedDictionary<string, long[]> AType = new(StringComparer.Ordinal); // count, determined, kernel-supported, drop-supported, coupled-to-frame
        public SortedDictionary<string, long[]> HType = new(StringComparer.Ordinal); // count, drop
        public object Json => new
        {
            name = Name, connectionComponents = Na, frameComponents = Nh, components = Components, largestComponent = MaxComponent,
            rankQ = RankQ, connectionDropOut = ADrop, connectionMultipliers = AMult, frameDropOut = HDrop, inertiaQ = new[] { QPos, QNeg, Na - QPos - QNeg },
            residueNull1 = new { positive = Res1[0], negative = Res1[1], zero = Res1[2], kernel = Res1[3] },
            residueNull2 = new { positive = Res2[0], negative = Res2[1], zero = Res2[2], kernel = Res2[3] },
            entriesOnCentraliserRowsQ = InternalQEntries, entriesOnCentraliserRowsC = InternalCEntries,
            byBlock = AType.Select(kv => new { block = kv.Key, components = kv.Value[0], determined = kv.Value[1], inKernelOfQ = kv.Value[2], dropOut = kv.Value[3], multipliers = kv.Value[2] - kv.Value[3], withDerivativeCouplingToFrame = kv.Value[4] }).ToList(),
            frame = HType.Select(kv => new { type = kv.Key, components = kv.Value[0], dropOut = kv.Value[1] }).ToList(),
        };
    }

    public static FoResult FirstOrder(Ctx c, string name, Term[] terms, int[] gBl, int[] wBl)
    {
        var alg = c.A;
        var mem = new Member(name, alg, terms, gBl, wBl);
        var qm = new QuadModel(mem);
        int ng = qm.Ng, nw = qm.Nw, naAll = qm.Na;
        var comps = qm.Components();
        var loc = new int[qm.Na + qm.Nh];
        foreach (var (ca, ch) in comps)
        {
            for (int i = 0; i < ca.Length; i++) loc[ca[i]] = i;
            for (int j = 0; j < ch.Length; j++) loc[naAll + ch[j]] = j;
        }
        string AT(int i) { int b = gBl[i % ng]; return $"({c.P[b]},{c.Qd[b]})"; }
        string HT(int j) { int b = wBl[j % nw]; return c.P[b] == 1 ? "hT" : "hN"; }
        var r = new FoResult { Name = name, Na = qm.Na, Nh = qm.Nh, Components = comps.Count, MaxComponent = comps.Max(x => x.A.Length + x.H.Length) };
        for (int i = 0; i < qm.Na; i++)
        {
            int b = gBl[i % ng];
            if (c.P[b] == 0 || c.P[b] == 4) { r.InternalQEntries += qm.QRow[i].Count; r.InternalCEntries += qm.CRowA[i].Count; }
        }
        var gate = new object();
        long[] k1 = QuadModel.Covectors[2], s1 = QuadModel.Covectors[0], k2 = QuadModel.Null2, s2 = QuadModel.Null2Shift;
        Parallel.ForEach(comps, new ParallelOptions { MaxDegreeOfParallelism = Threads }, comp =>
        {
            var (ca, ch) = comp;
            int na = ca.Length, nh = ch.Length, n = na + nh;
            var aT = ca.Select(AT).ToArray(); var hT = ch.Select(HT).ToArray();
            var localA = new Dictionary<string, long[]>(); var localH = new Dictionary<string, long[]>();
            long rankQ = 0, aDrop = 0, hDrop = 0, qPos = 0, qNeg = 0;
            long[] res1 = new long[4], res2 = new long[4];
            if (n == 1)
            {
                if (na == 1) { aDrop = 1; localA[aT[0]] = [1, 0, 1, 1, 0]; res1 = [0, 0, 1, 1]; res2 = [0, 0, 1, 1]; }
                else { hDrop = 1; localH[hT[0]] = [1, 1]; res1 = [0, 0, 1, 1]; res2 = [0, 0, 1, 1]; }
            }
            else
            {
                var q = new long[na, na];
                var cc = new long[4][,];
                for (int x = 0; x < 4; x++) cc[x] = new long[na, nh];
                for (int i = 0; i < na; i++)
                {
                    foreach (var (j, v) in qm.QRow[ca[i]]) q[i, loc[j]] = v;
                    foreach (var (j, cv) in qm.CRowA[ca[i]]) for (int x = 0; x < 4; x++) cc[x][i, loc[naAll + j]] = cv[x];
                }
                var stackA = new long[na + 4 * nh, na];
                for (int i = 0; i < na; i++) for (int j = 0; j < na; j++) stackA[i, j] = q[i, j];
                for (int x = 0; x < 4; x++) for (int j = 0; j < nh; j++) for (int i = 0; i < na; i++) stackA[na + x * nh + j, i] = cc[x][i, j];
                var stackH = new long[4 * na, nh];
                for (int x = 0; x < 4; x++) for (int i = 0; i < na; i++) for (int j = 0; j < nh; j++) stackH[x * na + i, j] = cc[x][i, j];
                long[,] Cols(long[,] m, int[] cols) { var z = new long[m.GetLength(0), cols.Length]; for (int i = 0; i < z.GetLength(0); i++) for (int j = 0; j < cols.Length; j++) z[i, j] = m[i, cols[j]]; return z; }
                rankQ = Grav.Rank(q);
                aDrop = na - Grav.Rank(stackA);
                hDrop = nh - Grav.Rank(stackH);
                foreach (var ty in aT.Distinct())
                {
                    var cols = Enumerable.Range(0, na).Where(i => aT[i] == ty).ToArray();
                    int ker = cols.Length - Grav.Rank(Cols(q, cols)), drop = cols.Length - Grav.Rank(Cols(stackA, cols));
                    long coupled = cols.LongCount(i => qm.CRowA[ca[i]].Count > 0);
                    localA[ty] = [cols.Length, cols.Length - ker, ker, drop, coupled];
                }
                foreach (var ty in hT.Distinct())
                {
                    var cols = Enumerable.Range(0, nh).Where(j => hT[j] == ty).ToArray();
                    localH[ty] = [cols.Length, cols.Length - Grav.Rank(Cols(stackH, cols))];
                }
                var iq = Sym.Inertia(q); qPos = iq.Pos; qNeg = iq.Neg;
                long[,] Hm(long[] k, bool withQ)
                {
                    var h = new long[n, n];
                    for (int i = 0; i < na; i++)
                    {
                        if (withQ) for (int j = 0; j < na; j++) h[i, j] = q[i, j];
                        for (int j = 0; j < nh; j++)
                        {
                            long v = k[0] * cc[0][i, j] + k[1] * cc[1][i, j] + k[2] * cc[2][i, j] + k[3] * cc[3][i, j];
                            h[i, na + j] = v; h[na + j, i] = v;
                        }
                    }
                    return h;
                }
                var idxAll = Enumerable.Range(0, n).ToArray();
                var o1 = Sym.OnKernel(Hm(k1, true), Hm(s1, false), idxAll); res1 = [o1.Pos, o1.Neg, o1.Zero, o1.KerDim];
                var o2 = Sym.OnKernel(Hm(k2, true), Hm(s2, false), idxAll); res2 = [o2.Pos, o2.Neg, o2.Zero, o2.KerDim];
            }
            lock (gate)
            {
                r.RankQ += rankQ; r.ADrop += aDrop; r.AMult += na - rankQ - aDrop; r.HDrop += hDrop; r.QPos += qPos; r.QNeg += qNeg;
                for (int x = 0; x < 4; x++) { r.Res1[x] += res1[x]; r.Res2[x] += res2[x]; }
                foreach (var kv in localA) { if (!r.AType.TryGetValue(kv.Key, out var acc)) r.AType[kv.Key] = acc = new long[5]; for (int x = 0; x < 5; x++) acc[x] += kv.Value[x]; }
                foreach (var kv in localH) { if (!r.HType.TryGetValue(kv.Key, out var acc)) r.HType[kv.Key] = acc = new long[2]; for (int x = 0; x < 2; x++) acc[x] += kv.Value[x]; }
            }
        });
        return r;
    }
}
