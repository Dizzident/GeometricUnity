using System.Numerics;
using P665;

namespace P666;

/// <summary>Clifford algebra on 14 axes with diagonal integer Gram g, relation G_a G_b + G_b G_a = 2 eps g_ab,
/// monomial basis e_J (J a bitmask, generators in increasing order). Fluctuation space V = (R^14)* (x) Cl with
/// basis theta_b (x) e_J ("upper components"), index b * 16384 + J. All operators below are "tilde" maps from
/// upper components to lower components and are integral:
///   (N t)_j       = sum_b Nt[j,b](t^b),  Nt[j,b](X)  = - sum_{a != j,b} g^aa { G_j G_a G_b , [G_a , X] }
///   (N' t)_j      = sum_b Npt[j,b](t^b), Npt[j,b](X) = 24 eps [G_j G_b , X]
///   (sigma(p)t)_j = sum_{c,b} p^c St[c][j,b](t^b), St[c][j,b](X) = - { G_j G_c G_b , X }
/// Each is a monomial map e_J -> coefficient[J] e_{J xor mask}.</summary>
public sealed class Cl
{
    public const int NAX = 14, NM = 1 << NAX, DIM = NAX * NM;
    public readonly long[] G; public readonly int Eps;
    readonly sbyte[][] _sL = new sbyte[NAX][], _sR = new sbyte[NAX][];
    public readonly long[] Sq;        // e_J e_J = Sq[J]
    public readonly long[] PnGl;      // p(e_J, e_J) = -Sq[J]
    public readonly long[] PnU;       // the same with degrees 0,3 mod 4 reversed
    readonly long[]?[] _nt = new long[NAX * NAX][], _npt = new long[NAX * NAX][];
    readonly Dictionary<int, long[]?[]> _st = new();
    public bool Orthonormal => G.All(x => x == 1 || x == -1);

    public static int Pop(int x) => BitOperations.PopCount((uint)x);
    public static bool InK(int deg) => (deg & 3) == 1 || (deg & 3) == 2;

    public Cl(long[] gram, int eps)
    {
        G = gram; Eps = eps;
        for (int a = 0; a < NAX; a++)
        {
            _sL[a] = new sbyte[NM]; _sR[a] = new sbyte[NM];
            for (int J = 0; J < NM; J++)
            {
                _sL[a][J] = (sbyte)((Pop(J & ((1 << a) - 1)) & 1) == 0 ? 1 : -1);
                _sR[a][J] = (sbyte)((Pop(J >> (a + 1)) & 1) == 0 ? 1 : -1);
            }
        }
        Sq = new long[NM]; PnGl = new long[NM]; PnU = new long[NM];
        for (int J = 0; J < NM; J++)
        {
            int k = Pop(J); long s = ((k * (k - 1) / 2) & 1) == 0 ? 1 : -1;
            for (int a = 0; a < NAX; a++) if ((J >> a & 1) == 1) s = checked(s * eps * G[a]);
            Sq[J] = s; PnGl[J] = -s; PnU[J] = InK(k) ? -s : s;
        }
    }
    public int SL(int a, int J) => _sL[a][J];

    // coefficient of the left / right multiplication by G_a on e_J (target e_{J xor a}); unit: g_a replaced by 1
    long Lc(int a, int J, bool unit) => _sL[a][J] * ((J >> a & 1) == 1 ? Eps * (unit ? 1 : G[a]) : 1);
    long Rc(int a, int J, bool unit) => _sR[a][J] * ((J >> a & 1) == 1 ? Eps * (unit ? 1 : G[a]) : 1);

    public long[] Nt(int j, int b)
    {
        var c = _nt[j * NAX + b]; if (c != null) return c;
        var acc = new long[NM]; int mj = 1 << j, mb = 1 << b;
        for (int a = 0; a < NAX; a++)
        {
            if (a == j || a == b) continue;
            int ma = 1 << a;
            for (int J = 0; J < NM; J++)
            {
                // o3 = L_a (sign +) then L_j L_a L_b ; and R_b R_a R_j
                long l3 = Lc(a, J, true); int J1 = J ^ ma;
                long c1 = l3 * Lc(b, J1, false) * Lc(a, J1 ^ mb, true) * Lc(j, J1 ^ mb ^ ma, false);
                long c2 = l3 * Rc(j, J1, false) * Rc(a, J1 ^ mj, true) * Rc(b, J1 ^ mj ^ ma, false);
                long r3 = Rc(a, J, true);
                long d1 = r3 * Lc(b, J1, false) * Lc(a, J1 ^ mb, true) * Lc(j, J1 ^ mb ^ ma, false);
                long d2 = r3 * Rc(j, J1, false) * Rc(a, J1 ^ mj, true) * Rc(b, J1 ^ mj ^ ma, false);
                acc[J] += -(c1 + c2) + (d1 + d2);
            }
        }
        _nt[j * NAX + b] = acc; return acc;
    }
    public long[] Npt(int j, int b)
    {
        var c = _npt[j * NAX + b]; if (c != null) return c;
        var acc = new long[NM]; int mj = 1 << j, mb = 1 << b;
        for (int J = 0; J < NM; J++)
        {
            long c1 = Lc(b, J, false) * Lc(j, J ^ mb, false);
            long c2 = Rc(j, J, false) * Rc(b, J ^ mj, false);
            acc[J] = 24 * Eps * (c1 - c2);
        }
        _npt[j * NAX + b] = acc; return acc;
    }
    public long[] St(int c, int j, int b)
    {
        long[]?[]? tab;
        lock (_st) { if (!_st.TryGetValue(c, out tab)) { tab = new long[NAX * NAX][]; _st[c] = tab; } }
        var r = tab[j * NAX + b]; if (r != null) return r;
        var acc = new long[NM]; int mj = 1 << j, mb = 1 << b, mc = 1 << c;
        for (int J = 0; J < NM; J++)
        {
            long c1 = Lc(b, J, false) * Lc(c, J ^ mb, false) * Lc(j, J ^ mb ^ mc, false);
            long c2 = Rc(j, J, false) * Rc(c, J ^ mj, false) * Rc(b, J ^ mj ^ mc, false);
            acc[J] = -(c1 + c2);
        }
        tab[j * NAX + b] = acc; return acc;
    }
    public void Prebuild(int threads, params int[] symbolAxes)
    {
        var po = new ParallelOptions { MaxDegreeOfParallelism = threads };
        Parallel.For(0, NAX * NAX, po, q => { int j = q / NAX, b = q % NAX; if (j != b) { Nt(j, b); Npt(j, b); } });
        foreach (int c in symbolAxes)
            Parallel.For(0, NAX * NAX, po, q => { int j = q / NAX, b = q % NAX; if (j != b && j != c && b != c) St(c, j, b); });
    }

    public long GUp(int idx, bool uForm) => G[idx / NM] * (uForm ? PnU : PnGl)[idx % NM];

    public enum Op { N, Np, S }
    /// <summary>Entries of column idx of a tilde map: (row index, value); for S the axis c is given.</summary>
    public void TildeColumn(Op op, int c, int idx, Action<int, long> emit)
    {
        int b = idx / NM, J = idx % NM;
        for (int j = 0; j < NAX; j++)
        {
            if (j == b) continue;
            if (op == Op.S && (j == c || b == c)) continue;
            long v = op == Op.N ? Nt(j, b)[J] : op == Op.Np ? Npt(j, b)[J] : St(c, j, b)[J];
            if (v == 0) continue;
            int m = (1 << j) ^ (1 << b) ^ (op == Op.S ? 1 << c : 0);
            emit(j * NM + (J ^ m), v);
        }
    }
    /// <summary>Upper-to-upper endomorphism column (orthonormal frames only): g^jj times the tilde map.</summary>
    public void UpColumn(Op op, int c, int idx, Action<int, long> emit)
    {
        if (!Orthonormal) throw new InvalidOperationException("orthonormal frame required");
        TildeColumn(op, c, idx, (r, v) => emit(r, G[r / NM] * v));
    }
    public Dictionary<int, Q> ApplyUp(Op op, int c, Dictionary<int, Q> v)
    {
        var res = new Dictionary<int, Q>();
        foreach (var (idx, val) in v)
            UpColumn(op, c, idx, (r, x) => { var nv = (res.TryGetValue(r, out var o) ? o : Q.Zero) + val * (Q)x; if (nv.IsZero) res.Remove(r); else res[r] = nv; });
        return res;
    }
    public static int DegOf(int idx) => Pop(idx % NM);
    public static int ParityClass(int idx) => (idx % NM) ^ (1 << (idx / NM));
}
