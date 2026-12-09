using System.Numerics;

namespace Phase635;

/// <summary>Signed permutation matrix on R^128: M e_j = S[j] e_{T[j]}. Every Clifford monomial of Cl(7,7) in the Fock model is one.</summary>
public sealed class SignedPerm
{
    public const int N = 128;
    public readonly int[] T;
    public readonly int[] S;
    public SignedPerm(int[] t, int[] s) { T = t; S = s; }

    public static SignedPerm Identity()
    {
        var t = new int[N]; var s = new int[N];
        for (int j = 0; j < N; j++) { t[j] = j; s[j] = 1; }
        return new SignedPerm(t, s);
    }

    public SignedPerm Mul(SignedPerm b)
    {
        var t = new int[N]; var s = new int[N];
        for (int j = 0; j < N; j++) { int m = b.T[j]; t[j] = T[m]; s[j] = b.S[j] * S[m]; }
        return new SignedPerm(t, s);
    }

    public SignedPerm Transpose()
    {
        var t = new int[N]; var s = new int[N];
        for (int j = 0; j < N; j++) { t[T[j]] = j; s[T[j]] = S[j]; }
        return new SignedPerm(t, s);
    }

    /// <summary>+1 if equal, -1 if equal to the negative, 0 otherwise.</summary>
    public int Cmp(SignedPerm b)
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

    /// <summary>
    /// Chirality block type of the bilinear form B(a,b) = a^T M b with respect to the diagonal grading g:
    /// +1 if it only pairs equal grades, -1 if it only pairs opposite grades, 0 if mixed.
    /// </summary>
    public int BlockType(int[] g)
    {
        int type = 0;
        for (int j = 0; j < N; j++)
        {
            int r = g[T[j]] * g[j];
            if (type == 0) type = r; else if (type != r) return 0;
        }
        return type;
    }
}

/// <summary>Cl(7,7) on the real Fock space of 7 fermionic modes: e_i = a_i + a_i^dagger (square +1), f_i = a_i^dagger - a_i (square -1).</summary>
public static class Cl77
{
    public const int Modes = 7;

    public static SignedPerm[] Generators()
    {
        var g = new SignedPerm[2 * Modes];
        for (int i = 0; i < Modes; i++)
        {
            var te = new int[SignedPerm.N]; var se = new int[SignedPerm.N];
            var tf = new int[SignedPerm.N]; var sf = new int[SignedPerm.N];
            for (int s = 0; s < SignedPerm.N; s++)
            {
                int sign = BitOperations.PopCount((uint)(s & ((1 << i) - 1))) % 2 == 0 ? 1 : -1;
                bool occupied = (s >> i & 1) == 1;
                te[s] = s ^ (1 << i); se[s] = sign;
                tf[s] = s ^ (1 << i); sf[s] = occupied ? -sign : sign;
            }
            g[i] = new SignedPerm(te, se);
            g[Modes + i] = new SignedPerm(tf, sf);
        }
        return g;
    }

    /// <summary>All 2^14 ordered monomials: bit k of the index set selects generator k, product in ascending order.</summary>
    public static SignedPerm[] Monomials(SignedPerm[] g)
    {
        int count = 1 << g.Length;
        var m = new SignedPerm[count];
        m[0] = SignedPerm.Identity();
        for (int i = 1; i < count; i++)
        {
            int low = BitOperations.TrailingZeroCount(i);
            m[i] = g[low].Mul(m[i & (i - 1)]);
        }
        return m;
    }

    public static int[] ParityGrading()
    {
        var g = new int[SignedPerm.N];
        for (int s = 0; s < SignedPerm.N; s++) g[s] = BitOperations.PopCount((uint)s) % 2 == 0 ? 1 : -1;
        return g;
    }
}
