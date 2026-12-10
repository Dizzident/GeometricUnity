using System.Numerics;

namespace Phase660;

/// <summary>Signed permutation matrix on R^128: M e_j = S[j] e_{T[j]}. Every Clifford monomial of Cl(7,7) in the Fock model is one.</summary>
public sealed class SP
{
    public const int N = 128;
    public readonly int[] T;
    public readonly int[] S;
    public SP(int[] t, int[] s) { T = t; S = s; }

    public static SP Identity()
    {
        var t = new int[N]; var s = new int[N];
        for (int j = 0; j < N; j++) { t[j] = j; s[j] = 1; }
        return new SP(t, s);
    }

    /// <summary>this * b.</summary>
    public SP Mul(SP b)
    {
        var t = new int[N]; var s = new int[N];
        for (int j = 0; j < N; j++) { int m = b.T[j]; t[j] = T[m]; s[j] = b.S[j] * S[m]; }
        return new SP(t, s);
    }

    public SP Transpose()
    {
        var t = new int[N]; var s = new int[N];
        for (int j = 0; j < N; j++) { t[T[j]] = j; s[T[j]] = S[j]; }
        return new SP(t, s);
    }

    /// <summary>+1 if equal, -1 if equal to the negative, 0 otherwise.</summary>
    public int Cmp(SP b)
    {
        int sign = 0;
        for (int j = 0; j < N; j++)
        {
            if (T[j] != b.T[j]) return 0;
            int r = S[j] * b.S[j];
            if (sign == 0) sign = r; else if (sign != r) return 0;
        }
        return sign;
    }

    public long Trace()
    {
        long t = 0;
        for (int j = 0; j < N; j++) if (T[j] == j) t += S[j];
        return t;
    }

    /// <summary>trace(this * b) without forming the product.</summary>
    public long TraceMul(SP b)
    {
        long t = 0;
        for (int j = 0; j < N; j++) { int m = b.T[j]; if (T[m] == j) t += b.S[j] * S[m]; }
        return t;
    }

    /// <summary>+1 if the matrix maps each Fock parity to itself, -1 if it exchanges them.</summary>
    public int ParityType()
    {
        int type = 0;
        for (int j = 0; j < N; j++)
        {
            int r = (BitOperations.PopCount((uint)(T[j] ^ j)) & 1) == 0 ? 1 : -1;
            if (type == 0) type = r; else if (type != r) return 0;
        }
        return type;
    }
}

/// <summary>
/// Cl(7,7) on the real Fock space of 7 fermionic modes (the phase635 construction, rebuilt here):
/// e_i = a_i + a_i^dagger (square +1, index i), f_i = a_i^dagger - a_i (square -1, index 7+i).
/// Split as in phases 638/645/656: base time e6, base space f4,f5,f6; fibre e0..e5 (+) and f0..f3 (-).
/// </summary>
public sealed class Model
{
    public const int D = 14;
    public readonly SP[] G = new SP[D];
    public readonly int[] Eta = Enumerable.Range(0, D).Select(a => a < 7 ? 1 : -1).ToArray();
    public readonly int[] Tangent = { 6, 11, 12, 13 };
    public readonly int[] Normal = { 0, 1, 2, 3, 4, 5, 7, 8, 9, 10 };
    public readonly SP Id = SP.Identity();
    public readonly SP C, Omega, Vol4, J;
    /// <summary>Fock parity of each basis state: +1 even, -1 odd.</summary>
    public readonly int[] Parity = new int[SP.N];
    /// <summary>Cartan elements H_k = i^Unit[k] * HM[k], each squaring to +1. k = 0..4 fibre, 5..6 base.</summary>
    public readonly SP[] HM = new SP[7];
    public readonly int[] HUnit = { 0, 0, 0, 0, 1, 1, 0 };
    public readonly (int A, int B)[] HPair = { (0, 7), (1, 8), (2, 9), (3, 10), (4, 5), (11, 12), (6, 13) };

    public Model()
    {
        for (int i = 0; i < 7; i++)
        {
            var te = new int[SP.N]; var se = new int[SP.N];
            var tf = new int[SP.N]; var sf = new int[SP.N];
            for (int s = 0; s < SP.N; s++)
            {
                int sign = BitOperations.PopCount((uint)(s & ((1 << i) - 1))) % 2 == 0 ? 1 : -1;
                bool occupied = (s >> i & 1) == 1;
                te[s] = s ^ (1 << i); se[s] = sign;
                tf[s] = s ^ (1 << i); sf[s] = occupied ? -sign : sign;
            }
            G[i] = new SP(te, se);
            G[7 + i] = new SP(tf, sf);
        }
        for (int s = 0; s < SP.N; s++) Parity[s] = BitOperations.PopCount((uint)s) % 2 == 0 ? 1 : -1;
        C = Monomial(Enumerable.Range(0, 7));
        Omega = Monomial(Enumerable.Range(0, 14));
        Vol4 = Monomial(Tangent);
        J = Monomial(Normal);
        for (int k = 0; k < 7; k++) HM[k] = G[HPair[k].A].Mul(G[HPair[k].B]);
    }

    public SP Monomial(IEnumerable<int> idx)
    {
        var r = Id;
        foreach (int i in idx) r = r.Mul(G[i]);
        return r;
    }

    public SP Prod(params SP[] f)
    {
        var r = Id;
        foreach (var x in f) r = r.Mul(x);
        return r;
    }
}

/// <summary>Gaussian integer.</summary>
public readonly record struct GI(long Re, long Im)
{
    public static GI operator +(GI a, GI b) => new(a.Re + b.Re, a.Im + b.Im);
    public GI Scale(long c) => new(Re * c, Im * c);
    /// <summary>Multiply by i^u.</summary>
    public GI Unit(int u) => (((u % 4) + 4) % 4) switch { 0 => this, 1 => new GI(-Im, Re), 2 => new GI(-Re, -Im), _ => new GI(Im, -Re) };
    public bool IsZero => Re == 0 && Im == 0;
    public override string ToString() => Im == 0 ? Re.ToString() : $"{Re}+{Im}i";
}
