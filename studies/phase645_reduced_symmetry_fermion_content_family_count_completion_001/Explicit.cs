using System.Numerics;
using Phase635;

namespace Phase645;

/// <summary>Dense 128 x 128 integer matrix (sums of signed permutations).</summary>
public sealed class LM
{
    public const int N = SignedPerm.N;
    public readonly long[,] A = new long[N, N];

    public LM AddPerm(SignedPerm p, long c)
    {
        if (c != 0) for (int j = 0; j < N; j++) A[p.T[j], j] = checked(A[p.T[j], j] + c * p.S[j]);
        return this;
    }

    public bool IsZero()
    {
        foreach (var x in A) if (x != 0) return false;
        return true;
    }

    /// <summary>Returns c with this = c * b (exact), or null when not proportional.</summary>
    public long? Ratio(SignedPerm b)
    {
        long? c = null;
        for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
            {
                if (i == b.T[j])
                {
                    long v = A[i, j] * b.S[j];
                    if (c == null) c = v; else if (c != v) return null;
                }
                else if (A[i, j] != 0) return null;
            }
        return c;
    }
}

/// <summary>
/// Explicit Cl(7,7) model (phase635 Fock construction). Split as in phase638: time e6, space f4,f5,f6,
/// normal e0..e5 (+) and f0..f3 (-). Vector-spinors are 14 spinor components zeta_a.
/// </summary>
public sealed class ExplicitModel
{
    public const int D = 14;
    public readonly SignedPerm[] G = Cl77.Generators();
    public readonly int[] Eta = Enumerable.Range(0, D).Select(a => a < 7 ? 1 : -1).ToArray();
    public readonly int[] Tangent = { 6, 11, 12, 13 };
    public readonly int[] Normal = { 0, 1, 2, 3, 4, 5, 7, 8, 9, 10 };
    public readonly SignedPerm Id = SignedPerm.Identity();
    public readonly SignedPerm C;        // C_E = e0 e1 ... e6: C Gamma_a = Gamma_a^T C
    public readonly int[] Parity = Cl77.ParityGrading();

    public ExplicitModel()
    {
        var c = Id;
        for (int i = 0; i < 7; i++) c = c.Mul(G[i]);
        C = c;
    }

    public SignedPerm Prod(params SignedPerm[] f)
    {
        var r = Id;
        foreach (var x in f) r = r.Mul(x);
        return r;
    }

    public SignedPerm Monomial(int[] idx) => Prod(idx.Select(i => G[i]).ToArray());

    /// <summary>Sector coefficient vectors: zeta_a = coeff[a] * Gamma_a chi.</summary>
    public long[] Coeff(long tangent, long normal)
    {
        var c = new long[D];
        foreach (var a in Tangent) c[a] = tangent;
        foreach (var a in Normal) c[a] = normal;
        return c;
    }

    public bool CliffordRelations()
    {
        for (int a = 0; a < D; a++)
            for (int b = a; b < D; b++)
            {
                var ab = G[a].Mul(G[b]);
                if (a == b) { if (ab.Cmp(Id) != Eta[a]) return false; }
                else if (ab.Cmp(G[b].Mul(G[a])) != -1) return false;
            }
        return true;
    }

    public bool ChargeConjugationRelation() => Enumerable.Range(0, D).All(a => C.Mul(G[a]).Cmp(G[a].Transpose().Mul(C)) == 1);

    /// <summary>14D gamma-trace of the sector: sum_a eta_a Gamma_a coeff_a Gamma_a = (multiple of the identity).</summary>
    public long? Trace(long[] coeff, int[]? only = null)
    {
        var m = new LM();
        foreach (var a in only ?? Enumerable.Range(0, D).ToArray()) m.AddPerm(G[a].Mul(G[a]), Eta[a] * coeff[a]);
        return m.Ratio(Id);
    }

    /// <summary>
    /// Equivariance of chi -> (coeff_a Gamma_a chi)_a under the generator J_ab acting on vector-spinors by
    /// 2 (J zeta)_c = Gamma_a Gamma_b zeta_c - 2 eta_b delta_bc zeta_a + 2 eta_a delta_ac zeta_b:
    /// true when J E(chi) = E(1/2 Gamma_a Gamma_b chi) for all chi.
    /// </summary>
    public bool Equivariant(long[] coeff, int a, int b)
    {
        var ab = G[a].Mul(G[b]);
        for (int c = 0; c < D; c++)
        {
            var m = new LM();
            m.AddPerm(ab.Mul(G[c]), coeff[c]);
            if (c == b) m.AddPerm(G[a], -2 * Eta[b] * coeff[a]);
            if (c == a) m.AddPerm(G[b], 2 * Eta[a] * coeff[b]);
            m.AddPerm(G[c].Mul(ab), -coeff[c]);
            if (!m.IsZero()) return false;
        }
        return true;
    }

    /// <summary>Gram coefficient g with sum_a eta_a (x_a Gamma_a)^T C (y_a Gamma_a) = g C (invariant pairing).</summary>
    public long? GramInvariant(long[] x, long[] y)
    {
        var m = new LM();
        for (int a = 0; a < D; a++) m.AddPerm(G[a].Transpose().Mul(C).Mul(G[a]), Eta[a] * x[a] * y[a]);
        return m.Ratio(C);
    }

    /// <summary>Gram coefficient for the positive form sum_a zeta_a^T zeta'_a.</summary>
    public long? GramPositive(long[] x, long[] y)
    {
        var m = new LM();
        for (int a = 0; a < D; a++) m.AddPerm(G[a].Transpose().Mul(G[a]), x[a] * y[a]);
        return m.Ratio(Id);
    }

    // ---- family-space reduction of 14D-covariant bilinears -------------------------------------------

    public static readonly string[] StructureIds =
    {
        "A1: nu^T C Phi nu",
        "B1: nu^T C Phi Gamma^a zeta_a",
        "B2: nu^T C Gamma^a Phi zeta_a",
        "C1: zeta_a^T C Phi zeta^a",
        "C2: zeta_a^T C Gamma^a Phi Gamma^b zeta_b",
        "C3: zeta_a^T C Gamma^b Phi Gamma^a zeta_b",
        "C5a: zeta_a^T C Gamma^a Gamma^b Phi zeta_b",
        "C5b: zeta_a^T C Phi Gamma^a Gamma^b zeta_b",
    };

    /// <summary>
    /// For a normal form monomial Phi = Gamma_I, the 3x3 coefficient matrix M[s][i,j] of each structure s on
    /// (chi_0 = nu, chi_1 = tangent-trace spinor, chi_2 = normal-trace spinor), i.e. structure = sum_ij M_ij chi_i^T (C Gamma_I) chi_j.
    /// Returns null when some block is not an exact multiple of C Gamma_I.
    /// </summary>
    public long[][,]? FamilyMatrices(int[] formIdx)
    {
        var phi = Monomial(formIdx);
        var baseForm = C.Mul(phi);
        int[][] sec = { Array.Empty<int>(), Tangent, Normal };
        var res = new long[StructureIds.Length][,];
        for (int s = 0; s < res.Length; s++) res[s] = new long[3, 3];
        bool ok = true;
        long R(LM m) { var c = m.Ratio(baseForm); if (c == null) { ok = false; return 0; } return c.Value; }

        res[0][0, 0] = 1;
        for (int j = 1; j <= 2; j++)
        {
            var b1 = new LM(); var b2 = new LM();
            foreach (var a in sec[j])
            {
                b1.AddPerm(Prod(C, phi, G[a], G[a]), Eta[a]);
                b2.AddPerm(Prod(C, G[a], phi, G[a]), Eta[a]);
            }
            res[1][0, j] = R(b1);
            res[2][0, j] = R(b2);
        }
        for (int i = 1; i <= 2; i++)
            for (int j = 1; j <= 2; j++)
            {
                var c1 = new LM(); var c2 = new LM(); var c3 = new LM(); var c5a = new LM(); var c5b = new LM();
                foreach (var a in sec[i])
                {
                    var at = G[a].Transpose();
                    if (i == j) c1.AddPerm(Prod(at, C, phi, G[a]), Eta[a]);
                    foreach (var b in sec[j])
                    {
                        long e = Eta[a] * Eta[b];
                        c2.AddPerm(Prod(at, C, G[a], phi, G[b], G[b]), e);
                        c3.AddPerm(Prod(at, C, G[b], phi, G[a], G[b]), e);
                        c5a.AddPerm(Prod(at, C, G[a], G[b], phi, G[b]), e);
                        c5b.AddPerm(Prod(at, C, phi, G[a], G[b], G[b]), e);
                    }
                }
                res[3][i, j] = R(c1); res[4][i, j] = R(c2); res[5][i, j] = R(c3); res[6][i, j] = R(c5a); res[7][i, j] = R(c5b);
            }
        return ok ? res : null;
    }

    /// <summary>+1 when C Gamma_I is symmetric, -1 when antisymmetric, 0 otherwise; also whether it pairs S+ with S+.</summary>
    public (int Symmetry, int BlockType) BaseFormType(int[] formIdx)
    {
        var b = C.Mul(Monomial(formIdx));
        return (b.Transpose().Cmp(b), b.BlockType(Parity));
    }

    public static int RankOf(long[][] rows)
    {
        if (rows.Length == 0) return 0;
        int cols = rows[0].Length;
        var m = rows.Select(r => r.Select(x => (BigInteger)x).ToArray()).ToArray();
        return Phase629.Alg.ExactRank(m, cols);
    }
}
