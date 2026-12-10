namespace Phase660;

/// <summary>
/// A bilinear form left^T B right on the field space of 15 spinor components (component 0 = nu, 1 + a = zeta_a),
/// stored as blocks (component i, component j, signed permutation, integer weight).
/// </summary>
public sealed class BlockForm
{
    public const int Comps = 15, Dim = Comps * SP.N;
    public readonly List<(int I, int J, SP P, long W)> Blocks = new();
    public BlockForm Add(int i, int j, SP p, long w) { if (w != 0) Blocks.Add((i, j, p, w)); return this; }
    public BlockForm AddScaled(BlockForm b, long c) { foreach (var (i, j, p, w) in b.Blocks) Add(i, j, p, checked(w * c)); return this; }

    /// <summary>Index map selecting Fock parity evNu for nu and evZeta for every zeta component (0 = keep both). Entry -1 = dropped.</summary>
    public static (int[] Map, int Count) Select(Model m, int evNu, int evZeta)
    {
        var map = new int[Dim];
        int n = 0;
        for (int c = 0; c < Comps; c++)
            for (int s = 0; s < SP.N; s++)
            {
                int want = c == 0 ? evNu : evZeta;
                map[c * SP.N + s] = (want == 0 || m.Parity[s] == want) ? n++ : -1;
            }
        return (map, n);
    }

    public Dictionary<long, long> Sparse(int[] rowMap, int[] colMap)
    {
        var d = new Dictionary<long, long>();
        foreach (var (i, j, p, w) in Blocks)
            for (int s = 0; s < SP.N; s++)
            {
                int r = rowMap[i * SP.N + p.T[s]], c = colMap[j * SP.N + s];
                if (r < 0 || c < 0) continue;
                long key = (long)r * 4096 + c;
                long v = d.GetValueOrDefault(key) + w * p.S[s];
                if (v == 0) d.Remove(key); else d[key] = v;
            }
        return d;
    }

    public static bool PartNonZero(Dictionary<long, long> d, int sign)
    {
        foreach (var (key, v) in d)
        {
            long r = key / 4096, c = key % 4096;
            if (v + sign * d.GetValueOrDefault(c * 4096 + r) != 0) return true;
        }
        return false;
    }
}

public static class ModRank
{
    public static long PowMod(long b, long e, long p)
    {
        long r = 1; b %= p;
        while (e > 0) { if ((e & 1) == 1) r = (long)((Int128)r * b % p); b = (long)((Int128)b * b % p); e >>= 1; }
        return r;
    }

    /// <summary>Rank over F_p of a dense matrix with entries already reduced to [0,p).</summary>
    public static int Rank(long[,] a, long p)
    {
        int n = a.GetLength(0), m = a.GetLength(1), rank = 0;
        for (int col = 0; col < m && rank < n; col++)
        {
            int piv = -1;
            for (int r = rank; r < n; r++) if (a[r, col] != 0) { piv = r; break; }
            if (piv < 0) continue;
            if (piv != rank) for (int c = col; c < m; c++) (a[piv, c], a[rank, c]) = (a[rank, c], a[piv, c]);
            long inv = PowMod(a[rank, col], p - 2, p);
            for (int r = rank + 1; r < n; r++)
            {
                if (a[r, col] == 0) continue;
                long f = (long)((Int128)a[r, col] * inv % p);
                for (int c = col; c < m; c++)
                {
                    if (a[rank, c] == 0) continue;
                    long v = (a[r, c] - (long)((Int128)f * a[rank, c] % p)) % p;
                    a[r, c] = v < 0 ? v + p : v;
                }
            }
            rank++;
        }
        return rank;
    }
}

/// <summary>The free bilinears (first order in a momentum p, and zeroth order) and the phase656 background words.</summary>
public sealed class Words
{
    private readonly Model M;
    public Words(Model m) { M = m; }

    public static readonly string[] KineticIds = { "k_nn", "k_nz1", "k_nz2", "k_zz1", "k_zz2", "k_zz3", "k_zz4", "k_rs" };
    public static readonly Dictionary<string, string> Text = new()
    {
        ["k_nn"] = "nu^T C Gamma^d p_d nu",
        ["k_nz1"] = "nu^T C p^c zeta_c",
        ["k_nz2"] = "nu^T C Gamma^d Gamma^c p_d zeta_c",
        ["k_zz1"] = "zeta^b^T C Gamma^d p_d zeta_b",
        ["k_zz2"] = "zeta_b^T C Gamma^b p^c zeta_c",
        ["k_zz3"] = "zeta_b^T C p^b Gamma^c zeta_c",
        ["k_zz4"] = "zeta_b^T C Gamma^b Gamma^d Gamma^c p_d zeta_c",
        ["k_rs"] = "zeta_b^T C Gamma^[b Gamma^d Gamma^c] p_d zeta_c (b, d, c distinct)",
        ["m_nn"] = "nu^T C nu",
        ["m_nz"] = "nu^T C Gamma^c zeta_c",
        ["m_zz1"] = "zeta^b^T C zeta_b",
        ["m_zz2"] = "zeta_b^T C Gamma^b Gamma^c zeta_c",
    };
    public static readonly string[] MassIds = { "m_nn", "m_nz", "m_zz1", "m_zz2" };

    /// <summary>First-order word with momentum the basis covector p_d = 1 (lower index d).</summary>
    public BlockForm Kinetic(string id, int d)
    {
        var b = new BlockForm();
        var G = M.G; var eta = M.Eta; var C = M.C;
        switch (id)
        {
            case "k_nn": b.Add(0, 0, C.Mul(G[d]), eta[d]); break;
            case "k_nz1": b.Add(0, 1 + d, C, eta[d]); break;
            case "k_nz2": for (int c = 0; c < 14; c++) b.Add(0, 1 + c, M.Prod(C, G[d], G[c]), eta[d] * eta[c]); break;
            case "k_zz1": for (int x = 0; x < 14; x++) b.Add(1 + x, 1 + x, C.Mul(G[d]), eta[d] * eta[x]); break;
            case "k_zz2": for (int x = 0; x < 14; x++) b.Add(1 + x, 1 + d, C.Mul(G[x]), eta[x] * eta[d]); break;
            case "k_zz3": for (int c = 0; c < 14; c++) b.Add(1 + d, 1 + c, C.Mul(G[c]), eta[d] * eta[c]); break;
            case "k_zz4":
            case "k_rs":
                for (int x = 0; x < 14; x++)
                    for (int c = 0; c < 14; c++)
                    {
                        if (id == "k_rs" && (x == c || x == d || c == d)) continue;
                        b.Add(1 + x, 1 + c, M.Prod(C, G[x], G[d], G[c]), eta[x] * eta[d] * eta[c]);
                    }
                break;
            default: throw new ArgumentException(id);
        }
        return b;
    }

    public BlockForm Mass(string id)
    {
        var b = new BlockForm();
        var G = M.G; var eta = M.Eta; var C = M.C;
        switch (id)
        {
            case "m_nn": b.Add(0, 0, C, 1); break;
            case "m_nz": for (int c = 0; c < 14; c++) b.Add(0, 1 + c, C.Mul(G[c]), eta[c]); break;
            case "m_zz1": for (int x = 0; x < 14; x++) b.Add(1 + x, 1 + x, C, eta[x]); break;
            case "m_zz2": for (int x = 0; x < 14; x++) for (int c = 0; c < 14; c++) b.Add(1 + x, 1 + c, M.Prod(C, G[x], G[c]), eta[x] * eta[c]); break;
            default: throw new ArgumentException(id);
        }
        return b;
    }

    // ------------------------------------------------------------------ phase656 background words (ported verbatim)
    public enum Tok { Ga, Gb, Gc, T }
    public enum Con { None, AB, AC, BC }
    public sealed record Word(string Id, string Text, bool LeftZeta, bool RightZeta, Con Contraction, Tok[] Tokens)
    {
        public string Sector => (LeftZeta, RightZeta) switch { (false, false) => "nu-nu", (false, true) => "nu-zeta", (true, false) => "zeta-nu", _ => "zeta-zeta" };
    }

    public static List<Word> BackgroundWords()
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
        return w;
    }

    /// <summary>Form of a word on the background T_a = Gamma_a (x + y Omega) for base a, 0 for fibre a (phase656 convention; chiral background (x, y) = (1, s)).</summary>
    public BlockForm WordForm(Word w, long x, long y)
    {
        var b = new BlockForm();
        var G = M.G; var eta = M.Eta;
        int[] none = { -1 };
        int[] all = Enumerable.Range(0, 14).ToArray();
        foreach (int a in M.Tangent)
            foreach (int bi in w.LeftZeta ? all : none)
                foreach (int ci in w.RightZeta ? all : none)
                {
                    long coef = 1;
                    switch (w.Contraction)
                    {
                        case Con.AB: if (a != bi) continue; coef *= eta[a]; break;
                        case Con.AC: if (a != ci) continue; coef *= eta[a]; break;
                        case Con.BC: if (bi != ci) continue; coef *= eta[bi]; break;
                    }
                    var terms = new List<(SP P, long W)> { (M.C, coef) };
                    foreach (var t in w.Tokens)
                    {
                        var next = new List<(SP, long)>();
                        foreach (var (p, wt) in terms)
                        {
                            switch (t)
                            {
                                case Tok.Ga: next.Add((p.Mul(G[a]), wt * eta[a])); break;
                                case Tok.Gb: next.Add((p.Mul(G[bi]), wt * eta[bi])); break;
                                case Tok.Gc: next.Add((p.Mul(G[ci]), wt * eta[ci])); break;
                                case Tok.T:
                                    var pg = p.Mul(G[a]);
                                    if (x != 0) next.Add((pg, wt * x));
                                    if (y != 0) next.Add((pg.Mul(M.Omega), wt * y));
                                    break;
                            }
                        }
                        terms = next;
                    }
                    foreach (var (p, wt) in terms) b.Add(bi + 1, ci + 1, p, wt);
                }
        return b;
    }
}
