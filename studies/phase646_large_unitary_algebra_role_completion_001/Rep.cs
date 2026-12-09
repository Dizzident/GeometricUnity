using System.Numerics;
using Phase632;
using Phase637;

namespace Phase646;

/// <summary>Gaussian integer (own type: two different Gi structs are linked from earlier phases).</summary>
public readonly record struct Cz(long Re, long Im)
{
    public static readonly Cz Zero = new(0, 0);
    public bool IsZero => Re == 0 && Im == 0;
    public static Cz Unit(int ph) => (ph & 3) switch { 0 => new Cz(1, 0), 1 => new Cz(0, 1), 2 => new Cz(-1, 0), _ => new Cz(0, -1) };
    public Cz Conj => new(Re, -Im);
    public static Cz operator +(Cz a, Cz b) => new(checked(a.Re + b.Re), checked(a.Im + b.Im));
    public static Cz operator -(Cz a, Cz b) => new(checked(a.Re - b.Re), checked(a.Im - b.Im));
    public static Cz operator *(Cz a, Cz b) => new(checked(a.Re * b.Re - a.Im * b.Im), checked(a.Re * b.Im + a.Im * b.Re));
    public override string ToString() => Im == 0 ? $"{Re}" : Re == 0 ? $"{Im}i" : $"{Re}{(Im < 0 ? "" : "+")}{Im}i";
}

/// <summary>Monomial matrix: M |s> = i^Ph[s] |s xor Flip>. Products, adjoints and comparisons are integer operations.</summary>
public sealed class MM
{
    public readonly int Flip;
    public readonly byte[] Ph;
    public MM(int flip, byte[] ph) { Flip = flip; Ph = ph; }
    public int Dim => Ph.Length;
    public static MM Id(int dim) => new(0, new byte[dim]);

    public static MM Mul(MM a, MM b)
    {
        int n = a.Ph.Length;
        var ph = new byte[n];
        for (int s = 0; s < n; s++) ph[s] = (byte)((b.Ph[s] + a.Ph[s ^ b.Flip]) & 3);
        return new MM(a.Flip ^ b.Flip, ph);
    }

    public MM Dagger()
    {
        int n = Ph.Length;
        var ph = new byte[n];
        for (int t = 0; t < n; t++) ph[t] = (byte)((4 - Ph[t ^ Flip]) & 3);
        return new MM(Flip, ph);
    }

    public MM TimesI(int k)
    {
        var ph = new byte[Ph.Length];
        for (int s = 0; s < ph.Length; s++) ph[s] = (byte)((Ph[s] + k) & 3);
        return new MM(Flip, ph);
    }

    /// <summary>k with a = i^k b, or -1 when a is not a power of i times b.</summary>
    public static int Ratio(MM a, MM b)
    {
        if (a.Flip != b.Flip) return -1;
        int k = (a.Ph[0] - b.Ph[0]) & 3;
        for (int s = 1; s < a.Ph.Length; s++) if (((a.Ph[s] - b.Ph[s]) & 3) != k) return -1;
        return k;
    }

    /// <summary>Trace over the span of the listed basis states (must be an invariant subspace when used for products).</summary>
    public Cz Trace(int[] states)
    {
        if (Flip != 0) return Cz.Zero;
        long re = 0, im = 0;
        foreach (int s in states)
            switch (Ph[s]) { case 0: re++; break; case 1: im++; break; case 2: re--; break; default: im--; break; }
        return new Cz(re, im);
    }

    /// <summary>tr_V(x y z) without forming the products.</summary>
    public static Cz Tr3(MM x, MM y, MM z, int[] states)
    {
        if ((x.Flip ^ y.Flip ^ z.Flip) != 0) return Cz.Zero;
        long re = 0, im = 0;
        foreach (int s in states)
        {
            int s1 = s ^ z.Flip, s2 = s1 ^ y.Flip;
            switch ((z.Ph[s] + y.Ph[s1] + x.Ph[s2]) & 3) { case 0: re++; break; case 1: im++; break; case 2: re--; break; default: im--; break; }
        }
        return new Cz(re, im);
    }

    public Cz[,] Dense(int[] states, int[] indexOfState)
    {
        int n = states.Length;
        var m = new Cz[n, n];
        for (int j = 0; j < n; j++)
        {
            int t = states[j] ^ Flip;
            int i = indexOfState[t];
            if (i < 0) throw new InvalidOperationException("subspace not invariant");
            m[i, j] = Cz.Unit(Ph[states[j]]);
        }
        return m;
    }
}

/// <summary>
/// Explicit irreducible complex representation of Cl(p,q) (n = p + q even) on n/2 two-state factors (Jordan-Wigner):
/// slot 2j -> Z..Z X, slot 2j+1 -> Z..Z Y, times i for a generator of square -1. Positive generators are Hermitian,
/// negative ones anti-Hermitian. Blade matrices are the increasing-order products (the convention of the linked Alg).
/// </summary>
public sealed class Rep
{
    public readonly int N, Dim;
    public readonly MM[] Gen;
    public readonly MM[] Blade;

    public Rep(int[] sigma, int[] slotOf)
    {
        N = sigma.Length;
        if ((N & 1) != 0) throw new ArgumentException("even number of generators required");
        Dim = 1 << (N / 2);
        Gen = new MM[N];
        for (int a = 0; a < N; a++)
        {
            int t = slotOf[a], j = t >> 1;
            bool isY = (t & 1) != 0;
            var ph = new byte[Dim];
            for (int s = 0; s < Dim; s++)
            {
                int k = (BitOperations.PopCount((uint)(s & ((1 << j) - 1))) & 1) * 2;
                if (isY) k += 1 + 2 * ((s >> j) & 1);
                if (sigma[a] < 0) k += 1;
                ph[s] = (byte)(k & 3);
            }
            Gen[a] = new MM(1 << j, ph);
        }
        Blade = new MM[1 << N];
        Blade[0] = MM.Id(Dim);
        for (int b = 1; b < Blade.Length; b++)
        {
            int h = 31 - BitOperations.LeadingZeroCount((uint)b);
            Blade[b] = MM.Mul(Blade[b ^ (1 << h)], Gen[h]);
        }
    }
}

/// <summary>Dense Gaussian-integer matrices for the controls and cross-checks.</summary>
public static class Dn
{
    public static Cz[,] Mul(Cz[,] a, Cz[,] b)
    {
        int n = a.GetLength(0);
        var c = new Cz[n, n];
        for (int i = 0; i < n; i++)
            for (int k = 0; k < n; k++)
            {
                var x = a[i, k];
                if (x.IsZero) continue;
                for (int j = 0; j < n; j++) if (!b[k, j].IsZero) c[i, j] += x * b[k, j];
            }
        return c;
    }

    public static Cz[,] Add(Cz[,] a, Cz[,] b, int sign = 1)
    {
        int n = a.GetLength(0);
        var c = new Cz[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) c[i, j] = sign > 0 ? a[i, j] + b[i, j] : a[i, j] - b[i, j];
        return c;
    }

    public static Cz Tr(Cz[,] a)
    {
        var t = Cz.Zero;
        for (int i = 0; i < a.GetLength(0); i++) t += a[i, i];
        return t;
    }

    public static Cz TrProd(Cz[,] a, Cz[,] b)
    {
        int n = a.GetLength(0);
        var t = Cz.Zero;
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (!a[i, j].IsZero && !b[j, i].IsZero) t += a[i, j] * b[j, i];
        return t;
    }

    /// <summary>Number of non-zero values of tr(X_a {X_b, X_c}) over a &lt;= b &lt;= c, and of tr(X_a).</summary>
    public static (long Cubic, long Linear, long Triples) CubicCount(IReadOnlyList<Cz[,]> gens)
    {
        int n = gens.Count;
        long cubic = 0, lin = 0, triples = 0;
        for (int a = 0; a < n; a++) if (!Tr(gens[a]).IsZero) lin++;
        for (int b = 0; b < n; b++)
            for (int c = b; c < n; c++)
            {
                var anti = Add(Mul(gens[b], gens[c]), Mul(gens[c], gens[b]));
                for (int a = 0; a <= b; a++) { triples++; if (!TrProd(gens[a], anti).IsZero) cubic++; }
            }
        return (cubic, lin, triples);
    }

    /// <summary>Anti-Hermitian basis of su(n) in the defining representation.</summary>
    public static List<Cz[,]> SuFundamental(int n)
    {
        var l = new List<Cz[,]>();
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            {
                var a = new Cz[n, n]; a[i, j] = new Cz(1, 0); a[j, i] = new Cz(-1, 0); l.Add(a);
                var b = new Cz[n, n]; b[i, j] = new Cz(0, 1); b[j, i] = new Cz(0, 1); l.Add(b);
            }
        for (int i = 0; i + 1 < n; i++)
        {
            var d = new Cz[n, n]; d[i, i] = new Cz(0, 1); d[i + 1, i + 1] = new Cz(0, -1); l.Add(d);
        }
        return l;
    }

    /// <summary>Bivectors of the first nUse axes of the definite Clifford algebra on nAxes generators, on one chirality half.</summary>
    public static List<Cz[,]> SpinHalfSpinor(int nAxes, int nUse)
    {
        var rep = new Rep(Enumerable.Repeat(1, nAxes).ToArray(), Enumerable.Range(0, nAxes).ToArray());
        var vol = rep.Blade[(1 << nAxes) - 1];
        if (vol.Flip != 0) throw new InvalidOperationException("volume element not diagonal");
        int[] states = Enumerable.Range(0, rep.Dim).Where(s => vol.Ph[s] == vol.Ph[0]).ToArray();
        var idx = Enumerable.Repeat(-1, rep.Dim).ToArray();
        for (int i = 0; i < states.Length; i++) idx[states[i]] = i;
        var l = new List<Cz[,]>();
        for (int a = 0; a < nUse; a++)
            for (int b = a + 1; b < nUse; b++) l.Add(rep.Blade[(1 << a) | (1 << b)].Dense(states, idx));
        return l;
    }

    public static long[] Realify(Cz[,] m)
    {
        int n = m.GetLength(0);
        var v = new long[2 * n * n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { v[2 * (i * n + j)] = m[i, j].Re; v[2 * (i * n + j) + 1] = m[i, j].Im; }
        return v;
    }

    public static int RankOfRows(IReadOnlyList<long[]> rows)
    {
        if (rows.Count == 0) return 0;
        int nc = rows[0].Length;
        var flat = new long[rows.Count * nc];
        for (int r = 0; r < rows.Count; r++) Array.Copy(rows[r], 0, flat, r * nc, nc);
        return Lin.Rank(flat, rows.Count, nc, new long[flat.Length]);
    }
}

/// <summary>The Clifford algebra with its tangent/internal split, explicit representation, Hermitian form and compactness data.</summary>
public sealed class Ctx
{
    public readonly Alg A;
    public readonly Rep R;
    public readonly int Dim, NInt;
    public readonly MM[] F;          // matrix of f_B = phase(|B|) e_B
    public readonly bool[] Compact;  // f_B anti-Hermitian
    public readonly int[] P, Qd;
    public readonly MM H;
    public readonly int HBlade;
    public readonly byte[] Par;
    public readonly List<string> Failures = [];

    public Ctx(Alg alg)
    {
        A = alg; Dim = alg.Dim; NInt = alg.NAx.Length;
        var sigma = Enumerable.Range(0, alg.N).Select(a => alg.G.Sigma(a)).ToArray();
        var slot = new int[alg.N];
        for (int i = 0; i < 4; i++) slot[alg.TAx[i]] = i;
        for (int i = 0; i < alg.NAx.Length; i++) slot[alg.NAx[i]] = 4 + i;
        R = new Rep(sigma, slot);
        // homomorphism: blade times generator against the signed multiplication law of Alg
        long bad = 0;
        for (int b = 0; b < Dim; b++)
            for (int a = 0; a < alg.N; a++)
            {
                int k = MM.Ratio(MM.Mul(R.Blade[b], R.Gen[a]), R.Blade[b ^ (1 << a)]);
                if (k != (alg.Sign(b, 1 << a) > 0 ? 0 : 2)) bad++;
            }
        if (bad != 0) Failures.Add($"representation disagrees with the multiplication law on {bad} products");
        for (int a = 0; a < alg.N; a++)
            if (MM.Ratio(R.Gen[a].Dagger(), R.Gen[a]) != (sigma[a] > 0 ? 0 : 2)) Failures.Add($"generator {a} has the wrong Hermiticity");
        P = new int[Dim]; Qd = new int[Dim]; Par = new byte[Dim];
        F = new MM[Dim]; Compact = new bool[Dim];
        long ruleBad = 0;
        for (int b = 0; b < Dim; b++)
        {
            P[b] = alg.TCount(b); Qd[b] = Alg.Deg(b & alg.NMask); Par[b] = (byte)(Alg.Deg(b) & 1);
            F[b] = R.Blade[b].TimesI(alg.F(b).Ph);
            int k = MM.Ratio(F[b].Dagger(), F[b]);
            if (k != 0 && k != 2) Failures.Add($"f_{b} neither Hermitian nor anti-Hermitian");
            Compact[b] = k == 2;
            // combinatorial rule: e_S^dagger = (-1)^(k(k-1)/2 + #negative) e_S
            int d = Alg.Deg(b);
            bool eAnti = ((d * (d - 1) / 2 + Alg.Deg(b & alg.G.NegMask)) & 1) != 0;
            bool fAnti = (alg.F(b).Ph & 1) != 0 ? !eAnti : eAnti;
            if (fAnti != Compact[b]) ruleBad++;
        }
        if (ruleBad != 0) Failures.Add($"combinatorial Hermiticity rule fails on {ruleBad} blades");
        // H_minus: the blade commuting with negative generators and anticommuting with positive ones
        var cand = Enumerable.Range(0, Dim).Where(b => Enumerable.Range(0, alg.N).All(a => Alg.Commute(b, 1 << a) == (sigma[a] < 0))).ToArray();
        if (cand.Length != 1) { Failures.Add($"form blade not unique: {cand.Length}"); HBlade = cand.Length > 0 ? cand[0] : 0; }
        else HBlade = cand[0];
        var h = R.Blade[HBlade];
        if (MM.Ratio(h.Dagger(), h) != 0) h = h.TimesI(1);
        if (MM.Ratio(h.Dagger(), h) != 0) Failures.Add("form not Hermitian");
        H = h;
        if (MM.Ratio(MM.Mul(H, H), MM.Id(R.Dim)) != 0) Failures.Add("H^2 != 1");
        if (!H.Trace(Enumerable.Range(0, R.Dim).ToArray()).IsZero) Failures.Add("tr H != 0");
        long notU = 0, iInU = 0;
        for (int b = 0; b < Dim; b++)
        {
            int k = MM.Ratio(MM.Mul(F[b].Dagger(), H), MM.Mul(H, F[b]));
            if (k != 2) notU++;
            if (k == 0) iInU++;
        }
        if (notU != 0) Failures.Add($"{notU} basis elements are not H-anti-self-adjoint");
    }

    public bool Commute(int a, int b) => ((Par[a] & Par[b]) ^ (BitOperations.PopCount((uint)(a & b)) & 1)) == 0;

    /// <summary>[f_J, f_K] = c f_(J xor K), c in {0, +2, -2}.</summary>
    public int Br(int j, int k)
    {
        if (Commute(j, k)) return 0;
        var m = A.Mul(A.F(j), A.F(k));
        int rel = (m.Ph - A.F(j ^ k).Ph) & 3;
        if ((rel & 1) != 0) throw new InvalidOperationException("non-real structure constant");
        return rel == 0 ? 2 : -2;
    }

    /// <summary>Span of blades closed under the bracket, generated by the given blades (brackets of blades are blades).</summary>
    public bool[] Closure(IEnumerable<int> gens)
    {
        var inSet = new bool[Dim];
        var list = new List<int>();
        foreach (int g in gens) if (!inSet[g]) { inSet[g] = true; list.Add(g); }
        for (int i = 0; i < list.Count; i++)
        {
            int x = list[i];
            for (int j = 0; j < i; j++)
            {
                int y = list[j];
                if (Commute(x, y)) continue;
                int z = x ^ y;
                if (!inSet[z]) { inSet[z] = true; list.Add(z); }
            }
        }
        return inSet;
    }
}
