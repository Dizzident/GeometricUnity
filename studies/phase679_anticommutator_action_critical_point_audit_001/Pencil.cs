using System.Numerics;
using P665;
using P666;
using P671;

namespace P679;

/// <summary>The dilation pencil L(sig~) = sig~ P A_I + K0 on one block of the 216 invariants, at the dyadic centre of
/// a point certificate, with the certificates that carry its indices to the TRUE critical point.
///   Exact at the centre: det L as a polynomial (multi-modular determinants under a row-sum bound, interpolation), its
///   evenness, Sturm counts of q(z), z = sig~^2; exact inertias of K0 and of K0 on ker A_I.
///   Certified at the true point T*: |K0(T*) - K0(centre)| &lt;= EK entrywise, so
///   (i) K0 and its compression to ker A_I stay invertible along the segment (minor certificate): same inertias;
///   (ii) at rational test points separating the real roots, L stays invertible along the segment, so det L keeps its
///        sign: between two consecutive test points q_(T*) has a root. deg q_(T*) &lt;= rank(A_I)/2 always.</summary>
public sealed class PencilBlock
{
    public string Label = ""; public int Size, RankA, Exponents, DegQ, Neg, Pos, Zero, NonReal, MaxMult;
    public (int Pos, int Neg, int Zero) InK, InZ; public bool Even, OffBlockZero, CertK, CertZ;
    public int SepNegTried, SepNegOk, SepPosTried, SepPosOk; public bool SignsAlternate; public string Note = "";
    public int KreinPos => InK.Pos - InZ.Pos;
    public int KreinNeg => InK.Neg - InZ.Neg;
    public bool Mixed => KreinPos > 0 && KreinNeg > 0;
    /// <summary>All roots are certified at the true point: as many certified sign changes as the largest possible degree.</summary>
    public bool RootsCertifiedAtTruePoint => SignsAlternate && SepNegOk == SepNegTried && SepPosOk == SepPosTried && Neg + Pos == RankA / 2 && NonReal == 0 && MaxMult == 1 && Zero == 0;
    public int CertNegLower => SepNegOk == SepNegTried && SignsAlternate ? Neg : 0;
    public int CertPosLower => SepPosOk == SepPosTried && SignsAlternate ? Pos : 0;
}

public static class Pencil
{
    /// <summary>Exact integer polynomial det(s A + K) for integer matrices: values at the nodes 0..deg by the Chinese
    /// remainder theorem under the bound prod_i sum_j (|s| |A_ij| + |K_ij|), then exact interpolation. deg &gt;= rank A.</summary>
    public static UPoly DetPoly(BigInteger[,] a, BigInteger[,] k, int deg)
    {
        int n = a.GetLength(0); var xs = new List<Q>(); var ys = new List<Q>();
        double bits = 1; bool zeroRow = false;
        for (int i = 0; i < n; i++) { BigInteger rs = BigInteger.Zero; for (int j = 0; j < n; j++) rs += BigInteger.Abs(a[i, j]) * deg + BigInteger.Abs(k[i, j]); if (rs.IsZero) { zeroRow = true; break; } bits += BigInteger.Log(rs, 2.0) + 1e-6; }
        if (zeroRow) return new UPoly(Array.Empty<Q>());
        int np = (int)Math.Ceiling((bits + 2) / 30.9) + 1; if (np > XLA.Primes.Length) throw new InvalidOperationException($"not enough primes ({np})");
        var res = new ulong[deg + 1, np]; var am = new ulong[n * n]; var km = new ulong[n * n]; var buf = new ulong[n * n];
        for (int pi = 0; pi < np; pi++)
        {
            uint p = XLA.Primes[pi];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { am[i * n + j] = XLA.ModOf(a[i, j], p); km[i * n + j] = XLA.ModOf(k[i, j], p); }
            for (int s = 0; s <= deg; s++)
            {
                ulong sm = (ulong)s % p; for (int t = 0; t < n * n; t++) buf[t] = (am[t] * sm + km[t]) % p;
                res[s, pi] = XLA.DetMod(buf, n, p);
            }
        }
        for (int s = 0; s <= deg; s++)
        {
            BigInteger x = BigInteger.Zero, mod = BigInteger.One;
            for (int pi = 0; pi < np; pi++)
            {
                uint p = XLA.Primes[pi]; ulong xm = XLA.ModOf(x, p), mm = XLA.ModOf(mod, p); ulong t = (res[s, pi] + p - xm) % p * XLA.InvMod(mm, p) % p;
                x += mod * t; mod *= p;
            }
            if (x * 2 > mod) x -= mod;
            xs.Add((Q)s); ys.Add(new Q(x, 1));
        }
        return UPoly.Interpolate(xs, ys);
    }

    static Q Eval(UPoly p, Q x) { Q s = Q.Zero; for (int i = p.Deg; i >= 0; i--) s = s * x + p.C[i]; return s; }

    /// <summary>Rational points m_1 &lt; ... &lt; m_k &gt; 0 such that the intervals between consecutive values of
    /// y = sign * m^2 (starting from y = 0) contain exactly one root of q each (exact Sturm counts).</summary>
    static List<Q> Separators(UPoly.Sturm st, UPoly q, int sign, int count)
    {
        var res = new List<Q>(); if (count == 0) return res;
        int v0 = st.VarAt(Q.Zero);
        int N(Q m) => sign < 0 ? st.VarAt(-(m * m)) - v0 : v0 - st.VarAt(m * m);        // roots strictly between 0 and sign m^2 (0 is not a root)
        Q hi = Q.One; int guard = 0; while (N(hi) < count && guard++ < 400) hi = hi * 2;
        if (N(hi) < count) return res;
        var cuts = new SortedDictionary<Q, int>(Comparer<Q>.Create((a, b) => a.CompareTo(b))) { [Q.Zero] = 0, [hi] = count };
        var stack = new Stack<(Q lo, int clo, Q hi, int chi)>(); stack.Push((Q.Zero, 0, hi, count));
        while (stack.Count > 0)
        {
            var (lo, clo, h, chi) = stack.Pop(); if (chi - clo <= 1) continue;
            Q mid = (lo + h) * Q.F(1, 2); if (Eval(q, sign < 0 ? -(mid * mid) : mid * mid).IsZero) mid = (lo + mid) * Q.F(1, 2) + (h - lo) * Q.F(1, 7);
            int cm = N(mid); if (mid.D.GetBitLength() > 400) return new List<Q>();
            if (cm > clo && cm < chi) cuts[mid] = cm;
            stack.Push((lo, clo, mid, cm)); stack.Push((mid, cm, h, chi));
        }
        // keep one cut per count value 1..count (the cut with count j lies above root j and below root j+1)
        var byCount = new Dictionary<int, Q>(); foreach (var (m, c) in cuts) if (c >= 1 && !byCount.ContainsKey(c)) byCount[c] = m;
        for (int j = 1; j <= count; j++) { if (!byCount.TryGetValue(j, out var m)) return new List<Q>(); res.Add(m); }
        return res;
    }

    /// <summary>Analysis of one block. pa, k0: the block of P A_I and of K0 at the centre (rational); ek: entrywise
    /// bound of the change of K0 over the certified ball.</summary>
    public static PencilBlock Analyse(string label, Q[,] pa, Q[,] k0, Q[,] ek, bool separate)
    {
        int m = pa.GetLength(0); var b = new PencilBlock { Label = label, Size = m, OffBlockZero = true };
        var ai = Mx.ToInt(pa, out var la); var ki = Mx.ToInt(k0, out var lc);
        b.RankA = XLA.RankBig(ai);
        var pol = DetPoly(ai, ki, b.RankA);           // det(s La PA + Lc K0); sig~ = s La / Lc
        b.Even = true; for (int d = 1; d < pol.C.Length; d += 2) if (!pol.C[d].IsZero) b.Even = false;
        var q = new UPoly(Enumerable.Range(0, (pol.C.Length + 1) / 2).Select(d => pol.C[2 * d]));
        b.DegQ = Math.Max(q.Deg, 0); b.Exponents = 2 * b.DegQ;
        if (b.Even && q.Deg > 0) { var rc = q.RootCounts(); b.Neg = rc.Neg; b.Pos = rc.Pos; b.Zero = rc.Zero; b.NonReal = rc.NonReal; b.MaxMult = rc.MaxMult; }
        b.InK = XLA.InertiaQ(k0);
        var ker = XLA.Nullspace(ai); int kz = ker.Count; Q pertK = Mx.InfNorm(ek);
        Q[,] zq = new Q[kz, m];
        for (int u = 0; u < kz; u++) { BigInteger mx = BigInteger.Zero; foreach (var v in ker[u]) if (BigInteger.Abs(v) > mx) mx = BigInteger.Abs(v); for (int i = 0; i < m; i++) zq[u, i] = new Q(ker[u][i], mx); }
        if (kz > 0)
        {
            var zk = Mx.Mul(Mx.Mul(zq, k0), Lin.Transpose(zq)); b.InZ = XLA.InertiaQ(zk);
            var za = new Q[kz, m]; for (int u = 0; u < kz; u++) for (int i = 0; i < m; i++) za[u, i] = Mx.Abs(zq[u, i]);
            Q pertZ = Mx.InfNorm(Mx.Mul(Mx.Mul(za, ek), Lin.Transpose(za)));
            b.CertZ = b.InZ.Zero == 0 && MinorCert.Invertible(zk, pertZ).Ok;
        }
        else b.CertZ = true;
        b.CertK = b.InK.Zero == 0 && MinorCert.Invertible(k0, pertK).Ok;
        if (!separate || !b.Even || q.Deg <= 0 || b.MaxMult != 1 || b.Zero != 0) { b.Note = "no separation certificates"; return b; }
        // ---- separation of the real roots and sign certificates at the true point
        var st = new UPoly.Sturm(q); Q scale = new Q(la, lc);     // sig~ = s * scale ; y = s^2
        var sepNeg = Separators(st, q, -1, b.Neg); var sepPos = Separators(st, q, 1, b.Pos);
        if (sepNeg.Count != b.Neg || sepPos.Count != b.Pos) { b.Note = "separators not found"; return b; }
        bool alt = true; int s0 = Eval(q, Q.Zero).Sign; int last = s0;
        foreach (var mm in sepNeg) { int sg = Eval(q, -(mm * mm)).Sign; if (sg == 0 || sg == last) alt = false; last = sg; }
        last = s0; foreach (var mm in sepPos) { int sg = Eval(q, mm * mm).Sign; if (sg == 0 || sg == last) alt = false; last = sg; }
        b.SignsAlternate = alt && s0 != 0;
        b.SepNegTried = sepNeg.Count; b.SepPosTried = sepPos.Count;
        foreach (var mm in sepNeg)
        {
            // Hermitian L(i mu) = i mu PA + K0 as the real symmetric matrix [[K0, -mu PA],[mu PA, K0]]
            Q mu = mm * scale; var r = new Q[2 * m, 2 * m];
            for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) { r[i, j] = k0[i, j]; r[m + i, m + j] = k0[i, j]; var t = mu * pa[i, j]; r[i, m + j] = -t; r[m + i, j] = t; }
            if (MinorCert.Invertible(r, pertK).Ok) b.SepNegOk++;
        }
        foreach (var mm in sepPos)
        {
            Q mu = mm * scale; var r = new Q[m, m]; for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) r[i, j] = mu * pa[i, j] + k0[i, j];
            if (MinorCert.Invertible(r, pertK).Ok) b.SepPosOk++;
        }
        return b;
    }
}
