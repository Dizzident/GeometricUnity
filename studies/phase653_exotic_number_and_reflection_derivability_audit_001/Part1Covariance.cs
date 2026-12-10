using Phase633;
using Phase635;
using Phase645;

namespace Phase653;

/// <summary>
/// The real Cl(7,7) model of phase635/645 with vector-spinors as 15 spinor components: component 0 is nu (S+ = even
/// Fock states), component a+1 is zeta_a (S- = odd states), a = 0..13.
/// </summary>
public sealed class RealModel
{
    public const int D = 14, N = SignedPerm.N, Comps = 15;
    public readonly ExplicitModel M = new();
    public SignedPerm[] G => M.G;
    public int[] Eta => M.Eta;
    public int[] Tangent => M.Tangent;
    public int[] Normal => M.Normal;
    public readonly int[] Normal6 = { 0, 1, 2, 3, 4, 5 }, Normal4 = { 7, 8, 9, 10 };
    public SignedPerm Id => M.Id;
    public SignedPerm C => M.C;
    public readonly SignedPerm J, Beta;
    public readonly SignedPerm[] GT;

    public RealModel()
    {
        J = M.Prod(G[6], G[11], G[12], G[13]);
        Beta = G[6];
        GT = G.Select(g => g.Transpose()).ToArray();
    }

    public bool Even(int s) => M.Parity[s] == 1;

    public static long[][] Zero() { var v = new long[Comps][]; for (int i = 0; i < Comps; i++) v[i] = new long[N]; return v; }

    public long[][] Random(Lcg rng, bool withNu = true)
    {
        var v = Zero();
        for (int c = withNu ? 0 : 1; c < Comps; c++)
            for (int s = 0; s < N; s++)
                if (Even(s) == (c == 0)) v[c][s] = rng.Small(3);
        return v;
    }

    public static long[] Apply(SignedPerm p, long[] x)
    {
        var r = new long[N];
        for (int j = 0; j < N; j++) if (x[j] != 0) r[p.T[j]] = p.S[j] * x[j];
        return r;
    }

    public static void AddTo(long[] acc, long[] x, long c) { for (int j = 0; j < N; j++) acc[j] = checked(acc[j] + c * x[j]); }
    public static bool IsZero(long[][] v) => v.All(c => c.All(x => x == 0));
    public static long[][] Lin(long ca, long[][] a, long cb, long[][] b)
    {
        var r = Zero();
        for (int c = 0; c < Comps; c++) for (int j = 0; j < N; j++) r[c][j] = checked(ca * a[c][j] + cb * b[c][j]);
        return r;
    }

    /// <summary>2 J_ab on the vector-spinor part (phase645 convention); nu transforms as a spinor.</summary>
    public long[][] TwoJ(int a, int b, long[][] z)
    {
        var ab = G[a].Mul(G[b]);
        var r = Zero();
        for (int c = 0; c < Comps; c++) r[c] = Apply(ab, z[c]);
        AddTo(r[b + 1], z[a + 1], -2 * Eta[b]);
        AddTo(r[a + 1], z[b + 1], 2 * Eta[a]);
        return r;
    }

    /// <summary>Gamma-trace over a set of directions: sum eta_a Gamma_a zeta_a.</summary>
    public long[] Trace(long[][] z, int[] dirs)
    {
        var t = new long[N];
        foreach (int a in dirs) AddTo(t, Apply(G[a], z[a + 1]), Eta[a]);
        return t;
    }

    /// <summary>(Gamma_a chi) on the given directions, zero elsewhere (and on nu).</summary>
    public long[][] Embed(long[] chi, int[] dirs)
    {
        var r = Zero();
        foreach (int a in dirs) r[a + 1] = Apply(G[a], chi);
        return r;
    }

    public static readonly int[] All14 = Enumerable.Range(0, 14).ToArray();

    /// <summary>40 x (projector on Z + Q): 40 zeta - 10 (tangent-trace part x 4) - 4 (normal-trace part x 10); nu -> 0.</summary>
    public long[][] E40(long[][] z)
    {
        var r = Zero();
        for (int c = 1; c < Comps; c++) AddTo(r[c], z[c], 40);
        var pt = Embed(Trace(z, Tangent), Tangent); var pn = Embed(Trace(z, Normal), Normal);
        for (int c = 1; c < Comps; c++) { AddTo(r[c], pt[c], -10); AddTo(r[c], pn[c], -4); }
        return r;
    }

    /// <summary>10 x (projector on Z): normal components minus their trace part.</summary>
    public long[][] EZ10(long[][] z)
    {
        var r = Zero();
        foreach (int a in Normal) AddTo(r[a + 1], z[a + 1], 10);
        var pn = Embed(Trace(z, Normal), Normal);
        foreach (int a in Normal) AddTo(r[a + 1], pn[a + 1], -1);
        return r;
    }

    /// <summary>4 x (projector on Q).</summary>
    public long[][] EQ4(long[][] z)
    {
        var r = Zero();
        foreach (int a in Tangent) AddTo(r[a + 1], z[a + 1], 4);
        var pt = Embed(Trace(z, Tangent), Tangent);
        foreach (int a in Tangent) AddTo(r[a + 1], pt[a + 1], -1);
        return r;
    }

    /// <summary>14 x (14D trace projector).</summary>
    public long[][] P14(long[][] z) => Embed(Trace(z, All14), All14);
}

public static class Part1
{
    private static readonly string[] SNames = { "A1", "B1", "B2", "C1", "C2", "C3", "C5a", "C5b" };

    /// <summary>Terms of M^{AB} for structure s (A, B = -1 for nu, else 0..13), form matrix phi.</summary>
    private static IEnumerable<(SignedPerm P, long C)> Terms(RealModel m, int s, int a, int b, SignedPerm phi)
    {
        var g = m.G; var eta = m.Eta; var c = m.C;
        if (s == 0) { if (a < 0 && b < 0) yield return (c.Mul(phi), 1); yield break; }
        if (s <= 2)
        {
            if (a >= 0 || b < 0) yield break;
            yield return s == 1 ? (m.M.Prod(c, phi, g[b]), eta[b]) : (m.M.Prod(c, g[b], phi), eta[b]);
            yield break;
        }
        if (a < 0 || b < 0) yield break;
        long e = eta[a] * eta[b];
        switch (s)
        {
            case 3: if (a == b) yield return (c.Mul(phi), eta[a]); break;
            case 4: yield return (m.M.Prod(c, g[a], phi, g[b]), e); break;
            case 5: yield return (m.M.Prod(c, g[b], phi, g[a]), e); break;
            case 6: yield return (m.M.Prod(c, g[a], g[b], phi), e); break;
            case 7: yield return (m.M.Prod(c, phi, g[a], g[b]), e); break;
        }
    }

    /// <summary>
    /// Covector W^B (B = -1, 0..13) of the Grassmann-effective bilinear of structure s with the first argument in the
    /// family embedding (cNu on nu, coeff[a] Gamma_a chi on zeta_a): value = chi^T sum_B W^B Psi_B.
    /// sign = -1: mass-type (effective form M^{AB} - (M^{BA})^T); sign = +1: one derivative (M^{AB} + (M^{BA})^T).
    /// </summary>
    public static long[][,] Covector(RealModel m, int s, long cNu, long[] coeff, SignedPerm phi, int sign)
    {
        var w = new long[15][,];
        for (int bb = -1; bb < 14; bb++)
        {
            var acc = Dm.New();
            for (int aa = -1; aa < 14; aa++)
            {
                long ca = aa < 0 ? cNu : coeff[aa];
                if (ca == 0) continue;
                var left = aa < 0 ? m.Id : m.GT[aa];
                foreach (var (p, c) in Terms(m, s, aa, bb, phi)) Dm.AddPerm(acc, left.Mul(p), ca * c);
                foreach (var (p, c) in Terms(m, s, bb, aa, phi)) Dm.AddPerm(acc, left.Mul(p.Transpose()), sign * ca * c);
            }
            w[bb + 1] = acc;
        }
        return w;
    }

    /// <summary>Covector for a unit first argument (component A itself, no gamma in the embedding).</summary>
    public static long[][,] CovectorRaw(RealModel m, int s, long cNu, long[] unit, SignedPerm phi, int sign)
    {
        var w = new long[15][,];
        for (int bb = -1; bb < 14; bb++)
        {
            var acc = Dm.New();
            for (int aa = -1; aa < 14; aa++)
            {
                long ca = aa < 0 ? cNu : unit[aa];
                if (ca == 0) continue;
                foreach (var (p, c) in Terms(m, s, aa, bb, phi)) Dm.AddPerm(acc, p, ca * c);
                foreach (var (p, c) in Terms(m, s, bb, aa, phi)) Dm.AddPerm(acc, p.Transpose(), sign * ca * c);
            }
            w[bb + 1] = acc;
        }
        return w;
    }

    /// <summary>Part of the covector that survives on the gamma-traceless vectors of the direction set: |dirs| W^n - (sum_m W^m Gamma_m) eta_n Gamma_n.</summary>
    public static long[][,] TracelessPart(RealModel m, long[][,] w, int[] dirs)
    {
        var u = Dm.New();
        foreach (int a in dirs) Dm.AddMulRight(u, w[a + 1], m.G[a], 1);
        var res = new long[dirs.Length][,];
        for (int i = 0; i < dirs.Length; i++)
        {
            int n = dirs[i];
            var r = Dm.New();
            Dm.AddScaled(r, w[n + 1], dirs.Length);
            Dm.AddMulRight(r, u, m.G[n], -m.Eta[n]);
            res[i] = r;
        }
        return res;
    }

    public static string StructureName(int s) => SNames[s];
    public static IEnumerable<(SignedPerm P, long C)> KineticTerms(RealModel m, int s, int a, int b, SignedPerm phi) => Terms(m, s, a, b, phi);

    private static readonly (string Name, long Nu, long T, long N)[] Fams = { ("nu", 1, 0, 0), ("T", 0, 1, 0), ("N", 0, 0, 1) };

    public static void Run(Log log, RealModel m)
    {
        var x = m.M;
        // ---- 1a. trace weights and intertwining (linked phase645 routines)
        var cT = x.Coeff(1, 0); var cN = x.Coeff(0, 1); var cG = x.Coeff(1, 1); var cF = x.Coeff(5, -2);
        var red = new List<(int, int)>(); var mix = new List<(int, int)>();
        for (int a = 0; a < 14; a++)
            for (int b = a + 1; b < 14; b++)
                (x.Tangent.Contains(a) == x.Tangent.Contains(b) ? red : mix).Add((a, b));
        int Count(long[] c, List<(int, int)> gens) => gens.Count(g => x.Equivariant(c, g.Item1, g.Item2));
        long? tT = x.Trace(cT), tN = x.Trace(cN), tG = x.Trace(cG), tF = x.Trace(cF);
        bool ok1 = x.CliffordRelations() && x.ChargeConjugationRelation() && tT == 4 && tN == 10 && tG == 14 && tF == 0
            && Count(cG, red) == 51 && Count(cG, mix) == 40 && Count(cT, red) == 51 && Count(cT, mix) == 0 && Count(cN, red) == 51 && Count(cN, mix) == 0 && Count(cF, red) == 51 && Count(cF, mix) == 0;
        log.Check("trace-weights-and-which-combination-is-the-14d-trace", "control", ok1,
            $"14D gamma-trace of the T embedding = {tT} chi, of the N embedding = {tN} chi (ratio 4:10); G = T + N has trace {tG} and intertwines {Count(cG, red)}+{Count(cG, mix)} of the 51+40 generators; F = 5T - 2N has trace {tF} (it lies in the 14D-traceless part) and intertwines {Count(cF, red)} reduced and {Count(cF, mix)} mixed generators; T: {Count(cT, red)}/{Count(cT, mix)}; N: {Count(cN, red)}/{Count(cN, mix)}. So only T + N is the 14D gamma-trace; the orthogonal family combination F sits in the 14D-irreducible traceless piece together with Z and Q");
        log.Predict("P1", "trace weights 4 and 10; G = T + N intertwines all 91; F = 5T - 2N traceless; T, N, F intertwine only the 51", ok1 ? "held" : "refuted", $"{tT}, {tN}; G {Count(cG, red) + Count(cG, mix)}; F trace {tF}");

        // ---- 1b. commutant of so(7,7) on vector (x) half-spinor: characters
        int[] idx = { 0, 1, 2, 3, 4, 5, 6 };
        var w14 = new WeylProduct(7, idx);
        var v = WSet.Vector(7, idx); var sp = WSet.Spinor(7, idx, 0); var sm = WSet.Spinor(7, idx, 1);
        var zeta = WSet.Tensor(v, sm);
        var dec = w14.Decompose(zeta);
        int commDim = dec.Sum(d => d.Mult * d.Mult);
        string decStr = string.Join(" + ", dec.Select(d => $"{d.Mult} x [dim {w14.Dim(d.Hw)}]"));
        var r832 = WSet.Minus(zeta, sp);
        // explicit: commutators on integer vectors
        var rng = new Lcg(653);
        var vecs = Enumerable.Range(0, 3).Select(_ => m.Random(rng, false)).ToArray();
        int eRed = 0, eMix = 0, pAll = 0, zRed = 0, zMix = 0, qRed = 0, qMix = 0;
        foreach (var (gens, isRed) in new[] { (red, true), (mix, false) })
            foreach (var (a, b) in gens)
            {
                bool eC = true, pC = true, zC = true, qC = true;
                foreach (var z in vecs)
                {
                    var jz = m.TwoJ(a, b, z);
                    eC &= RealModel.IsZero(RealModel.Lin(1, m.E40(jz), -1, m.TwoJ(a, b, m.E40(z))));
                    pC &= RealModel.IsZero(RealModel.Lin(1, m.P14(jz), -1, m.TwoJ(a, b, m.P14(z))));
                    zC &= RealModel.IsZero(RealModel.Lin(1, m.EZ10(jz), -1, m.TwoJ(a, b, m.EZ10(z))));
                    qC &= RealModel.IsZero(RealModel.Lin(1, m.EQ4(jz), -1, m.TwoJ(a, b, m.EQ4(z))));
                }
                if (pC) pAll++;
                if (isRed) { if (eC) eRed++; if (zC) zRed++; if (qC) qRed++; } else { if (eC) eMix++; if (zC) zMix++; if (qC) qMix++; }
            }
        // idempotency of the projectors on the same vectors
        bool idem = vecs.All(z => RealModel.IsZero(RealModel.Lin(1, m.E40(m.E40(z)), -40, m.E40(z))) && RealModel.IsZero(RealModel.Lin(1, m.P14(m.P14(z)), -14, m.P14(z)))
            && RealModel.IsZero(m.E40(m.Embed(z[1], m.Tangent))) && RealModel.IsZero(m.E40(m.Embed(z[1], m.Normal))));
        bool ok2 = dec.Count == 2 && commDim == 2 && pAll == 91 && eRed == 51 && eMix == 0 && idem && zRed == 51 && zMix == 0 && qRed == 51 && qMix == 0;
        log.Tables["commutant"] = new Dictionary<string, object>
        {
            ["decompositionOfVectorTimesHalfSpinorUnderSo14"] = decStr, ["commutantDimension"] = commDim,
            ["traceProjectorCommutesWithGenerators"] = pAll, ["exoticNumberProjectorCommutes_reduced51"] = eRed, ["exoticNumberProjectorCommutes_mixed40"] = eMix,
            ["zProjectorCommutes_reduced51_mixed40"] = $"{zRed} / {zMix}", ["qProjectorCommutes_reduced51_mixed40"] = $"{qRed} / {qMix}",
            ["evidence"] = "characters (Weyl alternating sum, linked phase645 machinery) for the dimension; commutators evaluated exactly on 3 integer vectors of the 896-dimensional space (a nonzero commutator is a proof; 'commutes' is exact on the sample and proved for the 51 by the intertwining check)",
        };
        log.Check("exotic-number-is-not-in-the-commutant-of-so77", "computed", ok2,
            $"vector (x) S- = {decStr} under so(14,C): commutant dimension {commDim} (identity and the 14D trace projector; the latter commutes with {pAll}/91 generators). The exotic-number projector E (onto Z + Q) commutes with {eRed}/51 reduced generators and with {eMix}/40 mixed ones; likewise the Z projector ({zRed}/51, {zMix}/40) and the Q projector ({qRed}/51, {qMix}/40). E is not an so(7,7)-invariant operator: the 14D-traceless irreducible piece contains the family combination F together with Z and Q, so no so(7,7)-covariant statement can single out Z + Q");
        log.Predict("P2", "commutant dimension 2; E commutes with the 51 and none of the 40", ok2 ? "held" : "refuted", $"dimension {commDim}; E {eRed}/51, {eMix}/40");

        // ---- 1c. so(7,7)-invariant bilinears by characters
        var zero = new int[7];
        var fields = new (string Name, WSet W)[] { ("nu", sp), ("trace(zeta)", sp), ("traceless(zeta)", r832) };
        var forms = new (string Name, WSet? W)[] { ("mass-type (no order parameter)", null), ("one derivative / vector", v), ("three-form", WSet.Exterior(7, idx, 3)), ("five-form", WSet.Exterior(7, idx, 5)) };
        var rows = new List<Dictionary<string, object>>();
        var cnt = new Dictionary<string, int>();
        foreach (var (fn, fw) in forms)
        {
            var row = new Dictionary<string, object> { ["orderParameter"] = fn };
            int nuNu = 0, nuZeta = 0, zetaZeta = 0;
            for (int i = 0; i < 3; i++)
                for (int j = i; j < 3; j++)
                {
                    var p = WSet.Tensor(fields[i].W, fields[j].W);
                    int c = fw is null ? w14.Mult(p, zero) : CountPair(w14, p, fw);
                    int full = i == j ? c : 2 * c;   // ordered pairs
                    row[$"{fields[i].Name} x {fields[j].Name}"] = c;
                    if (i == 0 && j == 0) nuNu += c; else if (i == 0) nuZeta += c; else zetaZeta += full;
                }
            row["nu nu"] = nuNu; row["nu zeta"] = nuZeta; row["zeta zeta (ordered blocks)"] = zetaZeta;
            rows.Add(row);
            cnt[fn + "|nn"] = nuNu; cnt[fn + "|nz"] = nuZeta; cnt[fn + "|zz"] = zetaZeta;
        }
        log.Tables["so77InvariantBilinears"] = rows;
        string F(string k) => $"nu nu {cnt[k + "|nn"]}, nu zeta {cnt[k + "|nz"]}, zeta zeta {cnt[k + "|zz"]}";
        bool ok3 = cnt[forms[0].Name + "|nn"] == 0 && cnt[forms[0].Name + "|nz"] == 0 && cnt[forms[0].Name + "|zz"] == 0
            && cnt[forms[1].Name + "|nn"] == 1 && cnt[forms[1].Name + "|nz"] == 2 && cnt[forms[1].Name + "|zz"] == 4;
        log.Check("so77-invariant-bilinear-counts", "computed", ok3,
            $"multiplicity of the trivial representation (characters), per pairing of {{nu, 14D trace of zeta, 14D-traceless part of zeta}}; zeta-zeta counted as ordered blocks (no symmetrisation). No order parameter: {F(forms[0].Name)} (no bare mass term of any kind). One derivative or a vector: {F(forms[1].Name)}. Three-form: {F(forms[2].Name)}. Five-form: {F(forms[3].Name)}. phase645's list (1 + 2 + 5 structures) is therefore {(cnt[forms[3].Name + "|zz"] == 5 ? "complete" : "not complete")} for the five-form and has {5 - cnt[forms[1].Name + "|zz"]} linear relation(s) in degree 1");
        log.Predict("P3", "mass-type 0; one derivative: 1, 2, 4; degrees 3 and 5: 1, 2, at least 5", ok3 && cnt[forms[2].Name + "|zz"] >= 5 && cnt[forms[3].Name + "|zz"] >= 5 ? "held" : "refuted in part",
            $"vector {F(forms[1].Name)}; three-form {F(forms[2].Name)}; five-form {F(forms[3].Name)}");

        // ---- 1d. exotic-number content of the eight 14D-covariant structures (normal form order parameters)
        var degrees = new (string Name, int[][] Monos, int Expect)[]
        {
            ("vector", new[] { new[] { 0 }, new[] { 7 } }, 6),
            ("three-form", new[] { new[] { 0, 1, 2 }, new[] { 0, 1, 7 }, new[] { 7, 8, 9 } }, 3),
            ("five-form", new[] { new[] { 0, 1, 2, 3, 4 }, new[] { 0, 1, 2, 7, 8 }, new[] { 0, 7, 8, 9, 10 } }, 6),
        };
        var degRows = new List<Dictionary<string, object>>();
        bool engineOk = true, p13 = true, shiftOk = true;
        var effDims = new List<string>(); var famRanks = new List<string>(); var matRanks = new List<string>(); var traceEq = new List<bool>();
        foreach (var (dn, monos, expect) in degrees)
        {
            var exoticRows = new HashSet<string>(); var exoticList = new List<Fr[]>();
            var fullRows = new HashSet<string>(); var fullList = new List<Fr[]>();
            var shiftRows = new HashSet<string>(); var shiftList = new List<Fr[]>();
            var shift14Rows = new HashSet<string>(); var shift14List = new List<Fr[]>();
            var blocks = new Dictionary<string, bool[]>();
            var famVec = new List<Fr[]>[8];
            for (int s = 0; s < 8; s++) famVec[s] = new List<Fr[]>();
            foreach (var mono in monos)
            {
                var phi = x.Monomial(mono);
                var baseForm = m.C.Mul(phi);
                int sym = x.BaseFormType(mono).Symmetry;
                var linked = x.FamilyMatrices(mono) ?? throw new InvalidOperationException("family matrices not proportional");
                // covectors: [family][structure][component]
                var cov = new long[3][][][,];
                for (int f = 0; f < 3; f++)
                {
                    cov[f] = new long[8][][,];
                    var coeff = x.Coeff(Fams[f].T, Fams[f].N);
                    for (int s = 0; s < 8; s++) cov[f][s] = Covector(m, s, Fams[f].Nu, coeff, phi, -1);
                }
                // the full effective bilinear: covectors of every unit first argument (nu and each zeta_a)
                for (int a = -1; a < 14; a++)
                {
                    var ce = new long[14]; if (a >= 0) ce[a] = 1;
                    var parts = Enumerable.Range(0, 8).Select(s => CovectorRaw(m, s, a < 0 ? 1 : 0, ce, phi, -1)).ToArray();
                    Collect(m, parts, 15, fullRows, fullList, false, anyRow: true);
                }
                // control: family-family blocks against the linked matrices
                for (int s = 0; s < 8; s++)
                {
                    var eff = new Fr[9];
                    for (int f = 0; f < 3; f++)
                        for (int f2 = 0; f2 < 3; f2++)
                        {
                            var acc = Dm.New();
                            if (Fams[f2].Nu != 0) Dm.AddScaled(acc, cov[f][s][0], 1);
                            var c2 = x.Coeff(Fams[f2].T, Fams[f2].N);
                            for (int a = 0; a < 14; a++) if (c2[a] != 0) Dm.AddMulRight(acc, cov[f][s][a + 1], m.G[a], c2[a]);
                            long? ratio = Dm.Ratio(acc, baseForm);
                            long want = linked[s][f, f2] - sym * linked[s][f2, f];
                            engineOk &= ratio == want;
                            eff[3 * f + f2] = Fr.Of(want, 1);
                        }
                    famVec[s].Add(eff);
                }
                // family-exotic blocks
                foreach (var (ex, dirs) in new[] { ("Z", m.Normal), ("Q", m.Tangent) })
                    for (int f = 0; f < 3; f++)
                    {
                        var parts = Enumerable.Range(0, 8).Select(s => TracelessPart(m, cov[f][s], dirs)).ToArray();
                        string key = $"{Fams[f].Name} x {ex}";
                        if (!blocks.ContainsKey(key)) blocks[key] = new bool[8];
                        for (int s = 0; s < 8; s++) if (parts[s].Any(p => !Dm.IsZero(p))) blocks[key][s] = true;
                        Collect(m, parts, dirs.Length, exoticRows, exoticList, true);
                    }
                // shift symmetries: the whole covector of the T and of the N embedding must vanish (and of G = T + N for the 14D shift)
                for (int f = 1; f < 3; f++)
                {
                    var parts = Enumerable.Range(0, 8).Select(s => cov[f][s]).ToArray();
                    Collect(m, parts, 15, shiftRows, shiftList, false);
                }
                {
                    var parts = Enumerable.Range(0, 8).Select(s => Enumerable.Range(0, 15).Select(c =>
                    {
                        var a = Dm.New(); Dm.AddScaled(a, cov[1][s][c], 1); Dm.AddScaled(a, cov[2][s][c], 1); return a;
                    }).ToArray()).ToArray();
                    Collect(m, parts, 15, shift14Rows, shift14List, false);
                }
            }
            int FamRank(IEnumerable<Fr[]> combos) => Ker.Rank(combos.Select(c =>
            {
                var r = new Fr[9 * monos.Length];
                for (int i = 0; i < r.Length; i++) r[i] = Fr.Zero;
                for (int s = 0; s < 8; s++)
                    if (!c[s].IsZero)
                        for (int k = 0; k < monos.Length; k++) for (int i = 0; i < 9; i++) r[9 * k + i] += c[s] * famVec[s][k][i];
                return r;
            }), 9 * monos.Length);
            var unit = Enumerable.Range(0, 8).Select(s => Enumerable.Range(0, 8).Select(t => s == t ? Fr.One : Fr.Zero).ToArray()).ToList();
            var (_, kerNull) = Ker.Solve(fullList.ToArray(), 8);
            var (rankE, kerE) = Ker.Solve(exoticList.ToArray(), 8);
            var (_, kerS) = Ker.Solve(shiftList.ToArray(), 8);
            var (_, kerS14) = Ker.Solve(shift14List.ToArray(), 8);
            var traceOnlySpan = new[] { unit[0], unit[1], unit[4] };
            int nul = kerNull.Count;
            int dAll = 8 - nul, dE = kerE.Count - nul, dTrace = Ker.Rank(kerNull.Concat(traceOnlySpan), 8) - nul;
            bool nullInside = Ker.Rank(kerE.Concat(kerNull), 8) == kerE.Count;
            bool containsTrace = Ker.Rank(kerE.Concat(traceOnlySpan), 8) == kerE.Count;
            int MatRank(List<Fr[]> combos)
            {
                int best = 0;
                var rr = new Lcg(77);
                for (int trial = 0; trial < 3 && combos.Count > 0; trial++)
                {
                    var c = new Fr[8];
                    for (int t = 0; t < 8; t++) c[t] = Fr.Zero;
                    foreach (var k in combos) { var w = Fr.Of(rr.Small(4) * 2 + 1, 1); for (int t = 0; t < 8; t++) c[t] += w * k[t]; }
                    for (int k = 0; k < monos.Length; k++)
                    {
                        var mat = new Fr[3][];
                        for (int i = 0; i < 3; i++)
                        {
                            mat[i] = new Fr[3];
                            for (int j = 0; j < 3; j++) { Fr v = Fr.Zero; for (int t = 0; t < 8; t++) if (!c[t].IsZero) v += c[t] * famVec[t][k][3 * i + j]; mat[i][j] = v; }
                        }
                        best = System.Math.Max(best, Ker.Rank(mat, 3));
                    }
                }
                return best;
            }
            int fullRank = FamRank(unit), kerRank = FamRank(kerE), traceOnly = FamRank(traceOnlySpan), shiftRank = FamRank(kerS), shift14Rank = FamRank(kerS14);
            int matAll = MatRank(unit), matE = MatRank(kerE), matTrace = MatRank(traceOnlySpan.ToList());
            bool kerIsTraceOnly = containsTrace && dE == dTrace;
            effDims.Add($"{dE} of {dAll}"); famRanks.Add($"{kerRank} of {fullRank}"); matRanks.Add($"{matE} (all: {matAll})"); traceEq.Add(kerIsTraceOnly);
            p13 &= nullInside && containsTrace && fullRank == expect && kerRank < fullRank && matAll == (expect == 3 ? 2 : 3);
            shiftOk &= shiftRank <= 1 && shift14Rank < fullRank;
            degRows.Add(new Dictionary<string, object>
            {
                ["orderParameter"] = dn, ["monomialsTested"] = monos.Select(mm => "e[" + string.Join(",", mm) + "]").ToArray(),
                ["structuresWithNonzeroFamilyExoticBlock"] = blocks.ToDictionary(kv => kv.Key, kv => (object)string.Join(", ", Enumerable.Range(0, 8).Where(s => kv.Value[s]).Select(s => SNames[s]))),
                ["independentEffectiveBilinears_ofEight"] = dAll, ["combinationsVanishingIdentically"] = nul,
                ["rankOfTheFamilyExoticMap"] = rankE,
                ["exoticNumberConservingBilinears"] = dE, ["traceOnlyBilinears_A1_B1_C2"] = dTrace,
                ["exoticNumberConservingEqualsTraceOnly"] = kerIsTraceOnly,
                ["familyRank_allEightStructures"] = fullRank, ["familyRank_exoticNumberConserving"] = kerRank, ["familyRank_traceOnlyControl"] = traceOnly,
                ["genericRankOfThe3x3FamilyMatrix_all"] = matAll, ["genericRankOfThe3x3FamilyMatrix_exoticNumberConserving"] = matE, ["genericRankOfThe3x3FamilyMatrix_traceOnly"] = matTrace,
                ["shiftInvariant_T_and_N_shifts_combinations"] = kerS.Count - nul, ["familyRank_shiftInvariant"] = shiftRank,
                ["shiftInvariant_14D_shift_combinations"] = kerS14.Count - nul, ["familyRank_14DShiftInvariant"] = shift14Rank,
            });
        }
        log.Tables["exoticNumberContentOf14DCovariantStructures"] = degRows;
        log.Check("control-covector-engine-agrees-with-linked-family-matrices", "control", engineOk,
            "the Grassmann-effective family-family blocks computed by this study's covector engine equal the linked phase645 FamilyMatrices (antisymmetrised with the symmetry of C Gamma_I) for all 8 structures, 9 entries, 8 form monomials");
        log.Check("exotic-number-versus-14d-covariant-couplings", "computed", p13,
            $"for normal form order parameters of degree 1 / 3 / 5 (Grassmann-effective bilinears; combinations vanishing identically removed): the exotic-number-conserving ones (family x Z and family x Q blocks all zero) number {string.Join(" / ", effDims)}; they contain the trace-only structures A1, B1, C2 and equal their span in degree 1 / 3 / 5: {string.Join(" / ", traceEq)}. Rank on family couplings: {string.Join(" / ", famRanks)}; generic rank of the 3 x 3 family matrix: {string.Join(" / ", matRanks)}. In every degree exotic-number conservation removes 14D-covariant family couplings: 14D covariance does not imply the exotic number, and it is not neutral - the family-exotic terms are cross terms of the same contractions that supply the full set of family couplings");
        bool p4 = p13 && traceEq.All(b => b) && famRanks[0].StartsWith("3 ") && famRanks[1].StartsWith("1 ") && famRanks[2].StartsWith("3 ");
        log.Predict("P4", "E-conserving 14D-covariant combinations = span(A1, B1, C2); family rank 3 of 6 (1 of 3 for the three-form)", p4 ? "held" : "refuted in part", $"E-conserving {string.Join(" / ", effDims)}; equal to the trace-only span: {string.Join(" / ", traceEq)}; family ranks {string.Join(" / ", famRanks)}; generic 3 x 3 matrix rank {string.Join(" / ", matRanks)}");
        log.Check("control-fermionic-shift-row-of-phase649", "control", shiftOk,
            "combinations of the eight structures invariant under the algebraic shifts zeta_mu -> zeta_mu + gamma_mu eps and zeta_n -> zeta_n + Gamma_n eps: family rank " +
            string.Join(" / ", degRows.Select(r => $"{r["familyRank_shiftInvariant"]} of {r["familyRank_allEightStructures"]}")) + " (only nu couples: three families become one); invariant under the single 14D shift zeta_a -> zeta_a + Gamma_a eps: " +
            string.Join(" / ", degRows.Select(r => $"{r["familyRank_14DShiftInvariant"]} of {r["familyRank_allEightStructures"]}")) + ". phase649's verdict (the shift removes T and N from every non-derivative term; it is not a protection) is reproduced on the 14D-covariant structures");
    }

    private static int CountPair(WeylProduct w, WSet p, WSet f)
    {
        // multiplicity of the trivial representation in p (x) f = sum over irreducibles of mult_p(lambda) mult_f(lambda*) ; computed directly
        return w.Mult(WSet.Tensor(p, f), new int[w.Rank]);
    }

    /// <summary>Adds the distinct coefficient rows (one per matrix entry with an S+ row and S- column) of the 8-structure family.</summary>
    private static void Collect(RealModel m, long[][][,] parts, int count, HashSet<string> seen, List<Fr[]> list, bool spinorZetaOnly, bool anyRow = false)
    {
        var row = new long[8];
        for (int k = 0; k < count; k++)
            for (int i = 0; i < Dm.N; i++)
            {
                if (!anyRow && !m.Even(i)) continue;
                for (int j = 0; j < Dm.N; j++)
                {
                    bool any = false;
                    for (int s = 0; s < 8; s++) { row[s] = parts[s][k][i, j]; any |= row[s] != 0; }
                    if (!any) continue;
                    if (spinorZetaOnly && m.Even(j)) continue;
                    string key = string.Join(",", row);
                    if (seen.Add(key)) list.Add(Ker.Row(row));
                }
            }
    }
}
