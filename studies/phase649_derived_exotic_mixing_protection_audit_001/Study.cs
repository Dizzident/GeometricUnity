using Phase633;
using Phase643;

namespace Phase649;

/// <summary>Explicit invariant spaces, order-parameter coupling structures and the levels fed to the light-theory engine.</summary>
public static class Study
{
    public sealed record PairSpec(string Id, Space A, Space B, bool Sym);
    public static readonly PairSpec FZp = new("fZ+", Ex.F, Ex.Zp, false), FZm = new("fZ-", Ex.F, Ex.Zm, false), ZmZp = new("Z-Z+", Ex.Zm, Ex.Zp, false),
        ZmZm = new("Z-Z-.sym", Ex.Zm, Ex.Zm, true), ZpZp = new("Z+Z+.sym", Ex.Zp, Ex.Zp, true), FF = new("ff.sym", Ex.F, Ex.F, true);
    public static readonly PairSpec[] Pairs = { FF, FZm, FZp, ZmZp, ZmZm, ZpZp };

    public static readonly Dictionary<string, List<Ten>> Bare = new(), KAll = new(), KEven = new(), KOdd = new(), Lin = new(), HZero = new();
    public static readonly Dictionary<string, Dictionary<int, int>> HByGrade = new();
    public static readonly Dictionary<string, (int Plus, int Minus)> LinCounts = new(), SqCounts = new();

    public static long[,] GD1 = L32.Zero(), GD1c = L32.Zero(), GD2 = L32.Zero(), GD2c = L32.Zero(), GD4 = L32.Zero(), GD4c = L32.Zero(), GV0 = L32.Zero(), GVLam = L32.Zero();
    public static Dictionary<int, long> D1 = new(), D2 = new(), D4 = new();
    public static readonly Dictionary<string, Level> Levels = new();

    public static void BuildSpaces()
    {
        foreach (var p in Pairs)
        {
            Bare[p.Id] = Solver.Invariants(p.A, p.B, p.Sym, 0, Ex.GenSo10);
            KAll[p.Id] = Solver.Invariants(p.A, p.B, p.Sym, 0, Ex.GenK);
            var byGrade = new Dictionary<int, int>();
            for (int d = -3; d <= 3; d++) { int n = d == 0 ? 0 : Solver.Invariants(p.A, p.B, p.Sym, d, Ex.GenH).Count; if (n != 0) byGrade[d] = n; }
            HZero[p.Id] = Solver.Invariants(p.A, p.B, p.Sym, 0, Ex.GenH);
            if (HZero[p.Id].Count != 0) byGrade[0] = HZero[p.Id].Count;
            HByGrade[p.Id] = byGrade;
            var lp = Solver.Invariants(p.A, p.B, p.Sym, 1, Ex.GenH.Concat(Ex.KLowering));
            var lm = Solver.Invariants(p.A, p.B, p.Sym, -1, Ex.GenH.Concat(Ex.KRaising));
            Lin[p.Id] = lp.Concat(lm).ToList();
            LinCounts[p.Id] = (lp.Count, lm.Count);
            SqCounts[p.Id] = (Solver.Invariants(p.A, p.B, p.Sym, 2, Ex.GenH.Concat(Ex.KLowering)).Count, Solver.Invariants(p.A, p.B, p.Sym, -2, Ex.GenH.Concat(Ex.KRaising)).Count);
            // split of the k-invariants by the reflection P
            var pa = Ex.POp(p.A); var pb = Ex.POp(p.B);
            var even = new List<Ten>(); var odd = new List<Ten>();
            foreach (var t in KAll[p.Id])
            {
                var tp = Ex.Transform(t, pa, pb);
                even.Add(Ten.Lin(Fr.One, t, Fr.One, tp));
                odd.Add(Ten.Lin(Fr.One, t, -Fr.One, tp));
            }
            KEven[p.Id] = Solver.Independent(even);
            KOdd[p.Id] = Solver.Independent(odd);
        }
    }

    private static Dictionary<int, long> UpVector(int p, int q)
    {
        var colourOps = new[] { Cx.E(0, 1), Cx.E(1, 2), Cx.E(1, 0), Cx.E(2, 1), Cx.E(0, 2), Cx.E(2, 0) };
        var mons = Cx.Monomials(p, q).Where(m => Cx.Weight(m).SequenceEqual(new[] { 0, 0, 0, 0, -1 })).ToList();
        var sol = Cx.Annihilated(mons, colourOps);
        if (sol.Count != 1) throw new InvalidOperationException("doublet vector not unique");
        return sol[0];
    }
    private static long[,] ConjMatrix(Dictionary<int, long> v) => L32.FromReal(Cl.Dense(Cx.Conj(Cx.ToReal(v))));

    public static void BuildVacua()
    {
        D1 = UpVector(0, 1); D2 = UpVector(2, 3); D4 = UpVector(4, 1);
        GD1 = Ex.FormMatrix(D1); GD1c = ConjMatrix(D1);
        GD2 = Ex.FormMatrix(D2); GD2c = ConjMatrix(D2);
        GD4 = Ex.FormMatrix(D4); GD4c = ConjMatrix(D4);
        int vmask = (1 << 0) | (1 << 2) | (1 << 4) | (1 << 6) | (1 << 9);      // z0 z1 z2 z3 zbar4
        var lam = new Dictionary<int, long> { [vmask] = 1 };
        GVLam = Ex.FormMatrix(lam);
        GV0 = L32.Lin(1, GVLam, 1, ConjMatrix(lam));                             // 2 Re(z0 z1 z2 z3 zbar4)
    }

    private static Ten Concat(Structure s, string[] keys, int db)
    {
        var t = new Ten(s.At[keys[0]].DA, db * keys.Length);
        for (int i = 0; i < keys.Length; i++) foreach (var (k, v) in s.At[keys[i]].E) t.Add(k.Item1, k.Item2 + db * i, v);
        return t;
    }

    private static List<Structure> IndependentStructures(List<Structure> cands, string[] keys, int db)
    {
        var res = new List<Structure>(); var tens = new List<Ten>(); int r = 0;
        foreach (var s in cands)
        {
            var t = Concat(s, keys, db);
            if (t.IsZero) continue;
            tens.Add(t);
            int nr = Solver.Rank(tens);
            if (nr == r) tens.RemoveAt(tens.Count - 1); else { r = nr; res.Add(s); }
        }
        return res;
    }

    public static readonly string[] VecKeys = { "u", "d" }, FiveKeys = { "D2", "D4", "D2c", "D4c", "v0" };
    public static (string Key, long[,] G)[] VecForms => new[] { ("u", GD1), ("d", GD1c) };
    public static (string Key, long[,] G)[] FiveForms => new[] { ("D2", GD2), ("D4", GD4), ("D2c", GD2c), ("D4c", GD4c), ("v0", GV0) };

    public static void BuildStructures()
    {
        var sh = new Structure { Id = "ff.vector" };
        foreach (var (key, g) in VecForms) sh.At[key] = Ex.FF(g);
        var sf = new Structure { Id = "ff.fiveform", FiveForm = true };
        foreach (var (key, g) in FiveForms) sf.At[key] = Ex.FF(g);
        LightModel.SH = sh; LightModel.SF = sf; LightModel.TNN = sf.At["v0"];

        // f Z- Phi: chi^T C Gamma(i_a Phi) psi_a
        var fz = new List<Structure>();
        {
            var s = new Structure { Id = "fZ-.vector: chi^T C psi_a phi^a" };
            foreach (var (key, g) in VecForms) s.At[key] = Ex.FZ(Ex.Zm, kappa => Ex.Contract2(kappa, g, 1));
            fz.AddRange(IndependentStructures(new List<Structure> { s }, VecKeys, Ex.Zm.Dim));
            var five = new List<Structure>();
            foreach (bool dual in new[] { false, true })
            {
                var s5 = new Structure { Id = $"fZ-.fiveform: chi^T C Gamma(i_a Phi{(dual ? "*" : "")}) psi_a", FiveForm = true };
                foreach (var (key, g0) in FiveForms) { var g = dual ? L32.Mul(g0, Ex.G11) : g0; s5.At[key] = Ex.FZ(Ex.Zm, kappa => Ex.Contract2(kappa, g, 5)); }
                five.Add(s5);
            }
            fz.AddRange(IndependentStructures(five, FiveKeys, Ex.Zm.Dim));
        }
        LightModel.SFZm = fz;

        List<Structure> ZZ(Space z, string name)
        {
            var res = new List<Structure>();
            var sv = new Structure { Id = $"{name}.vector: psi_a^T C Gamma(phi) psi_a" };
            foreach (var (key, g) in VecForms) sv.At[key] = Ex.ZZ(z, z, (a, b) => a / 2 == b / 2 && a != b ? g : null).Symmetrised();
            res.AddRange(IndependentStructures(new List<Structure> { sv }, VecKeys, z.Dim));
            var five = new List<Structure>();
            foreach (bool dual in new[] { false, true })
            {
                var s1 = new Structure { Id = $"{name}.fiveform.1: psi_a^T C Gamma(Phi{(dual ? "*" : "")}) psi_a", FiveForm = true };
                var s2 = new Structure { Id = $"{name}.fiveform.2: psi_a^T C Gamma(i_a i_b Phi{(dual ? "*" : "")}) psi_b", FiveForm = true };
                foreach (var (key, g0) in FiveForms)
                {
                    var g = dual ? L32.Mul(g0, Ex.G11) : g0;
                    s1.At[key] = Ex.ZZ(z, z, (a, b) => a / 2 == b / 2 && a != b ? g : null).Symmetrised();
                    var inner = Enumerable.Range(0, 10).Select(b => Ex.Contract2(b, g, 5)).ToArray();
                    s2.At[key] = Ex.ZZ(z, z, (a, b) => Ex.Contract2(a, inner[b], 4)).Symmetrised();
                }
                five.Add(s1); five.Add(s2);
            }
            res.AddRange(IndependentStructures(five, FiveKeys, z.Dim));
            return res;
        }
        LightModel.SZmZm = ZZ(Ex.Zm, "Z-Z-");
        LightModel.SZpZp = ZZ(Ex.Zp, "Z+Z+");
    }

    public static void BuildLevels()
    {
        Level L(string id, string label, List<Ten> fzp, List<Ten> fzm, List<Ten> zmzp, List<Ten> zmzm, List<Ten> zpzp, bool yuk, bool tied = false)
        {
            var lv = new Level { Id = id, Label = label, FZp = fzp, FZm = fzm, ZmZp = zmzp, ZmZm = zmzm, ZpZp = zpzp, ExoticYukawa = yuk, Tied = tied };
            Levels[id] = lv; return lv;
        }
        var none = new List<Ten>();
        var bare = Bare[ZmZp.Id];
        foreach (bool y in new[] { false, true })
        {
            string s = y ? "+Y" : "";
            string ys = y ? "; bare family-exotic and exotic-exotic doublet couplings ON" : "; family-exotic doublet couplings off";
            L("B" + s, "bare pairing only (no mixing term)" + ys, none, none, bare, none, none, y);
            L("Kp" + s, "k-invariant mass terms even under the reflection P" + ys, KEven[FZp.Id], none, KEven[ZmZp.Id], none, none, y);
            L("K" + s, "all k-invariant mass terms" + ys, KAll[FZp.Id], none, KAll[ZmZp.Id], none, none, y);
            L("V1" + s, "k-invariant terms plus every term linear in v0" + ys, KAll[FZp.Id], Lin[FZm.Id], KAll[ZmZp.Id], Lin[ZmZm.Id], Lin[ZpZp.Id], y);
            L("V2" + s, "every h-invariant mass term (= all terms up to second order in v0)" + ys, HZero[FZp.Id], Lin[FZm.Id], HZero[ZmZp.Id], Lin[ZmZm.Id], Lin[ZpZp.Id], y);
        }
        L("U", "undressed theory: bare pairing, bare order-parameter couplings of every sector pair, their values at v0 as mass terms (couplings tied)", none, none, bare, none, none, true, true);
    }

    /// <summary>Raw vector of the family-like embedding zeta_a = c_a Gamma_a chi_s (c = c6 on R^6, c4 on R^4) in Z- coordinates.</summary>
    public static (int M, long C)[] FamilyLikeVector(int spinorState, long c6, long c4, Space z)
    {
        var raw = new Dictionary<int, long>();
        for (int kappa = 0; kappa < 10; kappa++)
        {
            long c = kappa / 2 <= 2 ? c6 : c4;
            int bar = kappa ^ 1;
            for (int i = 0; i < 32; i++)
            {
                long v = Ex.A(bar)[i, spinorState];
                if (v != 0) raw[kappa * 32 + i] = raw.GetValueOrDefault(kappa * 32 + i) + 2 * c * v;
            }
        }
        return z.Coordinates(raw);
    }

    /// <summary>B(x, E(y)) for a tensor on 16 x Z with the family-like embedding E.</summary>
    public static Ten RestrictToFamilyLike(Ten t, Space z, long c6, long c4)
    {
        var r = new Ten(16, 16);
        for (int j = 0; j < 16; j++)
        {
            var e = FamilyLikeVector(Ex.SPlus[j], c6, c4, z);
            for (int i = 0; i < 16; i++)
            {
                Fr s = Fr.Zero;
                foreach (var (m, c) in e) { var v = t[i, m]; if (!v.IsZero) s += (Fr)(int)c * v; }
                r.Add(i, j, s);
            }
        }
        return r;
    }

    /// <summary>Constant c with a = c b, or null.</summary>
    public static Fr? Ratio(Ten a, Ten b)
    {
        Fr? c = null;
        foreach (var key in a.E.Keys.Concat(b.E.Keys).Distinct())
        {
            var x = a[key.Item1, key.Item2]; var y = b[key.Item1, key.Item2];
            if (y.IsZero) { if (!x.IsZero) return null; continue; }
            var q = x / y;
            if (c is null) c = q; else if (c.Value != q) return null;
        }
        return c ?? Fr.Zero;
    }

    /// <summary>B(Xx, y) + B(x, Xy): the variation of a bilinear under a root vector.</summary>
    public static Ten Variation(Space a, Space b, Ten t, Root g)
    {
        var opA = Ex.Op(a, g); var opB = Ex.Op(b, g);
        var r = new Ten(a.Dim, b.Dim);
        for (int j = 0; j < a.Dim; j++)
            for (int jp = 0; jp < b.Dim; jp++)
            {
                Fr s = Fr.Zero;
                foreach (var (m, c) in opA[j]) { var v = t[m, jp]; if (!v.IsZero) s += (Fr)(int)c * v; }
                foreach (var (mp, c) in opB[jp]) { var v = t[j, mp]; if (!v.IsZero) s += (Fr)(int)c * v; }
                r.Add(j, jp, s);
            }
        return r;
    }
}
