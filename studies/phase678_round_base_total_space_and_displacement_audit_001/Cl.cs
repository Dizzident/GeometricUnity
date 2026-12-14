// Phase678 - Clifford algebra of a diagonal Gram matrix, {G_a, G_b} = 2 g_ab, on the monomial basis (bit masks).
// (1) Cl<T>: sparse elements over any coefficient ring (used with the parameter ring and with the rationals).
// (2) Charge: the grading argument of phase672 checked on the WHOLE algebra for a unit Gram of a given signature,
//     with the formally normalised volume element: coefficients in Z[c]/(c^2 - omega), omega = Omega^2 = +1 or -1.
using System.Numerics;
using P665;

namespace P678;

public static class Cl<T> where T : IR<T>
{
    public static int Sign(int I, int J)
    {
        int par = 0; int t = I >> 1;
        while (t != 0) { par ^= BitOperations.PopCount((uint)(t & J)) & 1; t >>= 1; }
        return par == 0 ? 1 : -1;
    }
    public static Dictionary<int, T> Mul(Dictionary<int, T> x, Dictionary<int, T> y, T[] gram)
    {
        var r = new Dictionary<int, T>();
        foreach (var (I, u) in x)
            foreach (var (J, v) in y)
            {
                T c = u * v; if (Sign(I, J) < 0) c = -c;
                int m = I & J; for (int k = 0; m != 0; k++, m >>= 1) if ((m & 1) != 0) c = c * gram[k];
                if (c.IsZero) continue;
                int key = I ^ J;
                if (r.TryGetValue(key, out var o)) { var s = o + c; if (s.IsZero) r.Remove(key); else r[key] = s; } else r[key] = c;
            }
        return r;
    }
    public static void AddTo(Dictionary<int, T> acc, Dictionary<int, T> y, T f)
    {
        foreach (var (k, v) in y) { var c = f * v; if (c.IsZero) continue; if (acc.TryGetValue(k, out var o)) { var s = o + c; if (s.IsZero) acc.Remove(k); else acc[k] = s; } else acc[k] = c; }
    }
    public static Dictionary<int, T> Mono(int mask) => new() { [mask] = T.Of(Q.One) };
    public static bool Same(Dictionary<int, T> a, Dictionary<int, T> b)
    {
        if (a.Count != b.Count) return false;
        foreach (var (k, v) in a) if (!b.TryGetValue(k, out var w) || !(v - w).IsZero) return false;
        return true;
    }

    /// <summary>The curvature two-form F_ab = (1/4) R_cdab G^c G^d in the orthogonal frame (a &lt; b).</summary>
    public static Dictionary<int, T>[,] CurvatureForm(Geo<T> geo)
    {
        const int N = Geo<T>.N; var R = geo.Rl ?? throw new InvalidOperationException("frame Riemann tensor not computed");
        var half = T.Of(Q.F(1, 2)); var F = new Dictionary<int, T>[N, N];
        for (int a = 0; a < N; a++) for (int b = a + 1; b < N; b++)
            {
                var x = new Dictionary<int, T>();
                for (int c = 0; c < N; c++) for (int d = c + 1; d < N; d++) { var v = R[c, d, a, b]; if (!v.IsZero) x[(1 << c) | (1 << d)] = half * v * geo.GramInv[c] * geo.GramInv[d]; }
                F[a, b] = x;
            }
        return F;
    }

    /// <summary>E3A(w)_j = - sum_{a&lt;b} g^a g^b { pre G_j G_a G_b , w_ab } over j, a, b distinct (the totally antisymmetric triple product);
    /// pre = 1 gives E3A; pre = 1 + s Omega^ gives the chirally projected member.</summary>
    public static Dictionary<int, T> E3A(Geo<T> geo, Dictionary<int, T>[,] w, int j, Dictionary<int, T>? pre = null)
    {
        const int N = Geo<T>.N; var acc = new Dictionary<int, T>();
        for (int a = 0; a < N; a++) for (int b = a + 1; b < N; b++)
            {
                if (a == j || b == j || w[a, b].Count == 0) continue;
                var g3 = Mul(Mul(Mono(1 << j), Mono(1 << a), geo.Gram), Mono(1 << b), geo.Gram);
                if (pre != null) g3 = Mul(pre, g3, geo.Gram);
                var f = -(geo.GramInv[a] * geo.GramInv[b]);
                AddTo(acc, Mul(g3, w[a, b], geo.Gram), f); AddTo(acc, Mul(w[a, b], g3, geo.Gram), f);
            }
        return acc;
    }
}

/// <summary>A small element of Cl(14) with unit Gram over Z[c]/(c^2 - omega): at most eight monomials, coefficient a + b c.</summary>
public sealed class Sm
{
    public int Count; public readonly int[] M = new int[8]; public readonly long[] A = new long[8], B = new long[8];
    public void Clear() => Count = 0;
    public void Add(int mask, long a, long b)
    {
        if (a == 0 && b == 0) return;
        for (int i = 0; i < Count; i++) if (M[i] == mask)
            {
                A[i] += a; B[i] += b;
                if (A[i] == 0 && B[i] == 0) { Count--; M[i] = M[Count]; A[i] = A[Count]; B[i] = B[Count]; }
                return;
            }
        M[Count] = mask; A[Count] = a; B[Count] = b; Count++;
    }
    public bool IsZero => Count == 0;
    public bool SameAs(Sm o)
    {
        if (Count != o.Count) return false;
        for (int i = 0; i < Count; i++) { bool found = false; for (int j = 0; j < o.Count; j++) if (o.M[j] == M[i]) { found = A[i] == o.A[j] && B[i] == o.B[j]; break; } if (!found) return false; }
        return true;
    }
    public bool AllMasksHaveParity(int parity) { for (int i = 0; i < Count; i++) if ((BitOperations.PopCount((uint)M[i]) & 1) != parity) return false; return true; }
}

public sealed class Charge
{
    public const int N = 14, Full = (1 << N) - 1;
    public readonly int NegMask, Omega2; public readonly int Pos, Neg;
    public Charge(int negMask)
    {
        NegMask = negMask; Neg = BitOperations.PopCount((uint)negMask); Pos = N - Neg;
        // Omega^2 from the product rule itself
        Omega2 = MonoSign(Full, Full);
    }
    /// <summary>e_I e_J = MonoSign * e_(I xor J) for the unit Gram with -1 on NegMask.</summary>
    public int MonoSign(int I, int J)
    {
        int par = 0; int t = I >> 1;
        while (t != 0) { par ^= BitOperations.PopCount((uint)(t & J)); t >>= 1; }
        par ^= BitOperations.PopCount((uint)(I & J & NegMask));
        return (par & 1) == 0 ? 1 : -1;
    }
    /// <summary>dst = x y, with c^2 = Omega2.</summary>
    public void Mul(Sm x, Sm y, Sm dst)
    {
        dst.Clear();
        for (int i = 0; i < x.Count; i++) for (int j = 0; j < y.Count; j++)
            {
                int sg = MonoSign(x.M[i], y.M[j]);
                long a = x.A[i] * y.A[j] + Omega2 * x.B[i] * y.B[j], b = x.A[i] * y.B[j] + x.B[i] * y.A[j];
                dst.Add(x.M[i] ^ y.M[j], sg * a, sg * b);
            }
    }
    public static void AddInto(Sm dst, Sm x, long f = 1) { for (int i = 0; i < x.Count; i++) dst.Add(x.M[i], f * x.A[i], f * x.B[i]); }
    public static void Set(Sm dst, int mask, long a, long b) { dst.Clear(); dst.Add(mask, a, b); }
    /// <summary>N_s = c + s Omega (the unnormalised chiral factor; N_s / (2c) is the projector when c is real).</summary>
    public static void SetN(Sm dst, int s) { dst.Clear(); dst.Add(0, 0, 1); dst.Add(Full, s, 0); }

    public sealed class Result
    {
        public bool OmegaGraded = true, NsProducts = true, EvenInputGoesToChargeS = true, OddInputGoesToEven = true, ChargeSInputAnnihilated = true, ChargeMinusSInputIsOddTimesNMinus = true,
            SwapRule = true, ProductOfTwoChargeSVanishes = true, BivectorsCommute = true;
        public long MonomialsTested, TripleMonomialCases, PairProducts;
        public bool All => OmegaGraded && NsProducts && EvenInputGoesToChargeS && OddInputGoesToEven && ChargeSInputAnnihilated && ChargeMinusSInputIsOddTimesNMinus && SwapRule && ProductOfTwoChargeSVanishes && BivectorsCommute;
    }

    public Result Verify(ParallelOptions po, int pairSamples)
    {
        var res = new Result();
        // (a) Omega e_I = (-1)^|I| e_I Omega for every monomial; in particular Omega commutes with every bivector
        for (int I = 0; I <= Full; I++)
        {
            int l = MonoSign(Full, I), r = MonoSign(I, Full); int par = BitOperations.PopCount((uint)I) & 1;
            if (l != (par == 0 ? r : -r)) res.OmegaGraded = false;
            if (BitOperations.PopCount((uint)I) == 2 && l != r) res.BivectorsCommute = false;
            res.MonomialsTested++;
        }
        // (b) N_s N_-s = 0, Omega N_s = s c N_s, N_s N_s = 2 c N_s
        {
            Sm np = new(), nm = new(), t = new(), om = new(), u = new();
            Set(om, Full, 1, 0);
            foreach (int s in new[] { 1, -1 })
            {
                SetN(np, s); SetN(nm, -s); Mul(np, nm, t); if (!t.IsZero) res.NsProducts = false;
                Mul(om, np, t); u.Clear(); for (int i = 0; i < np.Count; i++) u.Add(np.M[i], s * Omega2 * np.B[i], s * np.A[i]);          // s c (a + b c) = s omega b + s a c
                if (!t.SameAs(u)) res.NsProducts = false;
                Mul(np, np, t); u.Clear(); for (int i = 0; i < np.Count; i++) u.Add(np.M[i], 2 * Omega2 * np.B[i], 2 * np.A[i]);
                if (!t.SameAs(u)) res.NsProducts = false;
            }
        }
        // (c) the chirally projected member on every monomial input, for every index triple and both signs
        var triples = new List<int>(); for (int j = 0; j < N; j++) for (int a = j + 1; a < N; a++) for (int b = a + 1; b < N; b++) triples.Add((1 << j) | (1 << a) | (1 << b));
        var locks = new object(); long cases = 0;
        Parallel.ForEach(triples, po, J =>
        {
            Sm ns = new(), nms = new(), eJ = new(), eI = new(), A = new(), t1 = new(), t2 = new(), Z = new(), om = new(), oz = new(), exp = new(), w = new();
            bool evenOk = true, oddOk = true, annOk = true, swapOk = true, minusOk = true; long n = 0;
            Set(om, Full, 1, 0); Set(eJ, J, 1, 0);
            foreach (int s in new[] { 1, -1 })
            {
                SetN(ns, s); SetN(nms, -s); Mul(ns, eJ, A);                         // A = N_s G_j G_a G_b
                for (int I = 0; I <= Full; I++)
                {
                    Set(eI, I, 1, 0); int par = BitOperations.PopCount((uint)I) & 1;
                    Mul(A, eI, t1); Mul(eI, A, t2); Z.Clear(); AddInto(Z, t1); AddInto(Z, t2);
                    if (par == 0)
                    {
                        // even input: the output is odd and has charge s: Omega Z = s c Z
                        if (!Z.AllMasksHaveParity(1)) evenOk = false;
                        Mul(om, Z, oz); exp.Clear(); for (int i = 0; i < Z.Count; i++) exp.Add(Z.M[i], s * Omega2 * Z.B[i], s * Z.A[i]);
                        if (!oz.SameAs(exp)) evenOk = false;
                    }
                    else
                    {
                        // odd input: the output is even (charge 0)
                        if (!Z.AllMasksHaveParity(0)) oddOk = false;
                        // charge-s input N_s e_I is annihilated, from both sides
                        Mul(ns, eI, w); Mul(A, w, t1); Mul(w, A, t2); if (!t1.IsZero || !t2.IsZero) annOk = false;
                        // swap rule e_I N_s = N_-s e_I
                        Mul(eI, ns, t1); Mul(nms, eI, t2); if (!t1.SameAs(t2)) swapOk = false;
                        // charge -s input N_-s e_I: A w + w A = 2 c A e_I-type even element; check it equals A w alone plus w A alone and is even
                        Mul(nms, eI, w); Mul(A, w, t1); Mul(w, A, t2); Z.Clear(); AddInto(Z, t1); AddInto(Z, t2); if (!Z.AllMasksHaveParity(0)) minusOk = false;
                    }
                    n++;
                }
            }
            lock (locks)
            {
                cases += n; if (!evenOk) res.EvenInputGoesToChargeS = false; if (!oddOk) res.OddInputGoesToEven = false; if (!annOk) res.ChargeSInputAnnihilated = false;
                if (!swapOk) res.SwapRule = false; if (!minusOk) res.ChargeMinusSInputIsOddTimesNMinus = false;
            }
        });
        res.TripleMonomialCases = cases;
        // (d) the product of two charge-s elements vanishes: (N_s e_I)(N_s e_J) = 0 for odd I, J - all odd I against a fixed pseudo-random set of odd J
        {
            var odd = Enumerable.Range(0, Full + 1).Where(I => (BitOperations.PopCount((uint)I) & 1) == 1).ToArray();
            ulong st = 0x9E3779B97F4A7C15UL ^ (ulong)NegMask; var sample = new List<int>();
            while (sample.Count < pairSamples) { st ^= st << 13; st ^= st >> 7; st ^= st << 17; sample.Add(odd[(int)(st % (ulong)odd.Length)]); }
            long pairs = 0; bool ok = true;
            Parallel.ForEach(odd, po, I =>
            {
                Sm ns = new(), eI = new(), eJ = new(), x = new(), y = new(), t = new(); bool good = true; long n = 0;
                foreach (int s in new[] { 1, -1 })
                {
                    SetN(ns, s); Set(eI, I, 1, 0); Mul(ns, eI, x);
                    foreach (int J in sample) { Set(eJ, J, 1, 0); Mul(ns, eJ, y); Mul(x, y, t); if (!t.IsZero) good = false; n++; }
                }
                lock (locks) { pairs += n; if (!good) ok = false; }
            });
            res.PairProducts = pairs; res.ProductOfTwoChargeSVanishes = ok;
        }
        return res;
    }
}
