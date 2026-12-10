using Phase633;

namespace Phase649;

/// <summary>
/// Selection rules of an abelian symmetry (U(1): modulus 0; Z_n: modulus n) acting by one charge per sector.
/// Sectors: nu, T, N (families); Zm, Zp (144-type blocks); Qm, Qp (spin 3/2). Order parameters: the vector
/// (charge V; a real vector forces V = 0 for a U(1)) and the five-form, whose component of weight +lambda has charge
/// C5 and whose conjugate component has charge -C5. A mass term of grade d (pair weight = d lambda) absorbs d
/// conjugate components: allowed iff q_A + q_B = d C5.
/// </summary>
public sealed class Candidate
{
    public string Id = "", Label = "", Origin = "";
    public int Modulus;                                  // 0 = U(1)
    public Dictionary<string, int> Q = new();            // nu, T, N, Zm, Zp, Qm, Qp, V, C5
    public bool Natural;
}

public sealed class Verdict
{
    public Candidate C = new();
    public List<string> AllowedHarmful = new(), ForbiddenHarmful = new();
    public bool PairingZ, PairingQ;
    public bool[,] HPattern = new bool[3, 3], FPattern = new bool[3, 3];
    public int RankHF, RankF;
    public bool VacuumNeutral;
    public List<string> AllowedExoticDoublet = new();
    public bool R1 => AllowedHarmful.Count == 0;
    public bool R2 => RankHF == 3 && RankF == 3;
    public bool R3 => PairingZ && PairingQ;
}

public static class Sym
{
    public static readonly string[] Fam = { "nu", "T", "N" };
    public static readonly string[] Sectors = { "nu", "T", "N", "Zm", "Zp", "Qm", "Qp", "V", "C5" };

    private static bool IsZero(int x, int mod) => mod == 0 ? x == 0 : ((x % mod) + mod) % mod == 0;

    /// <summary>Harmful mass channels found in the explicit model: (exotic sector, grade), with their multiplicity.</summary>
    public static List<(string Exotic, int Grade, int Count)> HarmfulChannels = new();
    /// <summary>Grade of the v0-value of the bare five-form coupling f Z- Phi (fixes which five-form component it uses).</summary>
    public static int BareFiveGrade = 1;

    public static Verdict Evaluate(Candidate c)
    {
        var v = new Verdict { C = c };
        int q(string s) => c.Q[s];
        int mod = c.Modulus;
        foreach (var f in Fam)
            foreach (var (ex, d, count) in HarmfulChannels)
            {
                string name = $"{f} x {(ex == "Zp" ? "Z+" : "Z-")} (grade {d}, {count} channel{(count > 1 ? "s" : "")})";
                if (IsZero(q(f) + q(ex) - d * q("C5"), mod)) v.AllowedHarmful.Add(name); else v.ForbiddenHarmful.Add(name);
            }
        v.PairingZ = IsZero(q("Zm") + q("Zp"), mod);
        v.PairingQ = IsZero(q("Qm") + q("Qp"), mod);
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
            {
                v.HPattern[i, j] = IsZero(q(Fam[i]) + q(Fam[j]) + q("V"), mod);
                v.FPattern[i, j] = IsZero(q(Fam[i]) + q(Fam[j]) + q("C5"), mod);
            }
        v.RankF = GenericRank(v.FPattern, null);
        v.RankHF = GenericRank(v.HPattern, v.FPattern);
        v.VacuumNeutral = IsZero(q("C5"), mod) && IsZero(q("V"), mod);
        foreach (var f in Fam)
        {
            if (IsZero(q(f) + q("Zm") + q("V"), mod)) v.AllowedExoticDoublet.Add($"{f} Z- vector");
            if (IsZero(q(f) + q("Zm") - BareFiveGrade * q("C5"), mod)) v.AllowedExoticDoublet.Add($"{f} Z- five-form");
        }
        return v;
    }

    /// <summary>Generic rank of a symmetric texture a*H + b*F with independent entries where allowed (exact, 3 rational fills).</summary>
    public static int GenericRank(bool[,] h, bool[,]? f)
    {
        int best = 0;
        for (int seed = 1; seed <= 3; seed++)
        {
            var rng = new Phase647.Rng((ulong)(seed * 7717 + 5));
            var m = new Fr[3, 3];
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) m[i, j] = Fr.Zero;
            for (int i = 0; i < 3; i++)
                for (int j = i; j < 3; j++)
                {
                    Fr x = Fr.Zero;
                    if (h[i, j]) x += rng.Rational();
                    if (f is not null && f[i, j]) x += rng.Rational() * (Fr)7;
                    m[i, j] = x; m[j, i] = x;
                }
            var rows = Enumerable.Range(0, 3).Select(i => Enumerable.Range(0, 3).Select(j => m[i, j]).ToArray());
            best = System.Math.Max(best, Phase647.Lin.Rank(rows));
        }
        return best;
    }

    public static string Pattern(bool[,] p) =>
        string.Join(" / ", Enumerable.Range(0, 3).Select(i => string.Concat(Enumerable.Range(0, 3).Select(j => p[i, j] ? "x" : "0"))));

    /// <summary>Linear system for U(1) charges: rows are linear forms on (nu, T, N, Zm, Zp, Qm, Qp, V, C5).</summary>
    public static Fr[] Form(params (string S, int C)[] terms)
    {
        var r = new Fr[Sectors.Length];
        for (int i = 0; i < r.Length; i++) r[i] = Fr.Zero;
        foreach (var (s, c) in terms) r[Array.IndexOf(Sectors, s)] += (Fr)c;
        return r;
    }
}
