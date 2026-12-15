// Phase683 - the fermionic operator "eq. 9.18 read literally" (definition: phase673 STUDY.md section 2) on
// V = zeta (14 x 128) + nu (128), built in exact Gaussian-integer arithmetic with explicit integer scale factors,
// and arithmetic modulo a prime (used only to FIND invariant vectors; every vector found is then verified exactly).
// Own code, written from the definition and from the exploration's lib.py; nothing imported from earlier phases.
namespace Phase683;

/// <summary>monomial 128x128 matrix: M[To[s], s] = Ph[s]</summary>
public sealed class Mono
{
    public readonly int[] To = new int[128];
    public readonly GZ[] Ph = new GZ[128];
    public static Mono Identity() { var m = new Mono(); for (int s = 0; s < 128; s++) { m.To[s] = s; m.Ph[s] = GZ.One; } return m; }
    public static Mono Mul(Mono a, Mono b)
    {
        var r = new Mono();
        for (int s = 0; s < 128; s++) { int t = b.To[s]; r.To[s] = a.To[t]; r.Ph[s] = a.Ph[t] * b.Ph[s]; }
        return r;
    }
    public Mono Scale(GZ c) { var r = new Mono(); for (int s = 0; s < 128; s++) { r.To[s] = To[s]; r.Ph[s] = c * Ph[s]; } return r; }
    /// <summary>returns the scalar c when the matrix equals c times the identity</summary>
    public bool IsScalar(out GZ c)
    {
        c = Ph[0];
        for (int s = 0; s < 128; s++) if (To[s] != s || Ph[s] != c) return false;
        return true;
    }
    public bool SameAs(Mono o, GZ factor)
    {
        for (int s = 0; s < 128; s++) if (To[s] != o.To[s] || Ph[s] != factor * o.Ph[s]) return false;
        return true;
    }
}

/// <summary>column-sparse 128x128 matrix over the Gaussian integers</summary>
public sealed class SpM
{
    public readonly int[] Start = new int[129];
    public int[] Row = Array.Empty<int>();
    public GZ[] Val = Array.Empty<GZ>();
    public static SpM FromDense(GZ[] d)
    {
        var m = new SpM();
        var rows = new List<int>(); var vals = new List<GZ>();
        for (int s = 0; s < 128; s++)
        {
            m.Start[s] = rows.Count;
            for (int r = 0; r < 128; r++) { GZ v = d[r * 128 + s]; if (!v.IsZero) { rows.Add(r); vals.Add(v); } }
        }
        m.Start[128] = rows.Count; m.Row = rows.ToArray(); m.Val = vals.ToArray();
        return m;
    }
    public static SpM FromMonos(params (Mono m, GZ c)[] terms)
    {
        var d = new GZ[128 * 128];
        foreach (var (m, c) in terms) for (int s = 0; s < 128; s++) d[m.To[s] * 128 + s] += c * m.Ph[s];
        return FromDense(d);
    }
    public int Count => Row.Length;
}

/// <summary>sparse operator on V (1920 components); the true operator is this matrix divided by Scale</summary>
public sealed class Op
{
    public const int N = 1920;
    public int[] RowStart = new int[N + 1];
    public int[] Col = Array.Empty<int>();
    public GZ[] Val = Array.Empty<GZ>();
    public long Scale = 1;

    public GZ[] Apply(GZ[] v)
    {
        var o = new GZ[N];
        for (int r = 0; r < N; r++)
        {
            long re = 0, im = 0;
            for (int k = RowStart[r]; k < RowStart[r + 1]; k++)
            {
                GZ a = Val[k], x = v[Col[k]];
                checked { re += a.Re * x.Re - a.Im * x.Im; im += a.Re * x.Im + a.Im * x.Re; }
            }
            o[r] = new GZ(re, im);
        }
        return o;
    }
    public ulong[] ModVals(ulong iota) { var m = new ulong[Val.Length]; for (int k = 0; k < m.Length; k++) m[k] = Fp.FromGZ(Val[k], iota); return m; }
    public ulong[] ApplyMod(ulong[] v, ulong[] mv)
    {
        var o = new ulong[N];
        for (int r = 0; r < N; r++)
        {
            ulong s = 0;
            for (int k = RowStart[r]; k < RowStart[r + 1]; k++) s = (s + mv[k] * v[Col[k]]) % Fp.P;
            o[r] = s;
        }
        return o;
    }
    public ulong[] RowMod(int r, ulong[] mv)
    {
        var o = new ulong[N];
        for (int k = RowStart[r]; k < RowStart[r + 1]; k++) o[Col[k]] = (o[Col[k]] + mv[k]) % Fp.P;
        return o;
    }
}

/// <summary>accumulator of 128x128 blocks of an operator on V</summary>
public sealed class Acc
{
    readonly Dictionary<int, GZ[]> blk = new();
    GZ[] Get(int j, int b)
    {
        int key = j * 15 + b;
        if (!blk.TryGetValue(key, out var a)) { a = new GZ[128 * 128]; blk[key] = a; }
        return a;
    }
    public void AddMonoSp(int j, int b, Mono g, SpM sp, GZ coef)
    {
        var a = Get(j, b);
        for (int s = 0; s < 128; s++)
            for (int k = sp.Start[s]; k < sp.Start[s + 1]; k++)
            {
                int r = sp.Row[k];
                int idx = g.To[r] * 128 + s;
                a[idx] += coef * g.Ph[r] * sp.Val[k];
            }
    }
    public void AddMono(int j, int b, Mono g, GZ coef)
    {
        var a = Get(j, b);
        for (int s = 0; s < 128; s++) { int idx = g.To[s] * 128 + s; a[idx] += coef * g.Ph[s]; }
    }
    public void AddSp(int j, int b, SpM sp, GZ coef)
    {
        var a = Get(j, b);
        for (int s = 0; s < 128; s++)
            for (int k = sp.Start[s]; k < sp.Start[s + 1]; k++) { int idx = sp.Row[k] * 128 + s; a[idx] += coef * sp.Val[k]; }
    }
    public void AddIdentity(int j, int b, GZ coef)
    {
        var a = Get(j, b);
        for (int s = 0; s < 128; s++) a[s * 128 + s] += coef;
    }
    public Op Compile(long scale)
    {
        var op = new Op { Scale = scale };
        var cols = new List<int>(); var vals = new List<GZ>();
        for (int j = 0; j < 15; j++)
            for (int r = 0; r < 128; r++)
            {
                op.RowStart[j * 128 + r] = cols.Count;
                for (int b = 0; b < 15; b++)
                {
                    if (!blk.TryGetValue(j * 15 + b, out var a)) continue;
                    int off = r * 128;
                    for (int s = 0; s < 128; s++) { GZ v = a[off + s]; if (!v.IsZero) { cols.Add(b * 128 + s); vals.Add(v); } }
                }
            }
        op.RowStart[Op.N] = cols.Count;
        op.Col = cols.ToArray(); op.Val = vals.ToArray();
        return op;
    }
}

public sealed class Ferm
{
    public readonly Geo Geo;
    public readonly int Cs;
    public readonly int[] Eta;
    public readonly Mono[] Gam = new Mono[14], Gup = new Mono[14];
    public readonly Mono Omhat;
    readonly Mono[,] gupPair = new Mono[14, 14];
    public static readonly SpM IdSp = SpM.FromMonos((Mono.Identity(), GZ.One));

    /// <summary>generators of the kind used by the exploration: Pauli products on seven two-dimensional factors</summary>
    static Mono Pauli(int a)
    {
        int k = a / 2; bool isY = (a & 1) == 1;
        int mask = 1 << (6 - k);
        var m = new Mono();
        for (int s = 0; s < 128; s++)
        {
            int hi = s >> (7 - k);
            int sign = (System.Numerics.BitOperations.PopCount((uint)hi) & 1) == 0 ? 1 : -1;
            m.To[s] = s ^ mask;
            if (!isY) m.Ph[s] = new GZ(sign, 0);
            else m.Ph[s] = (s & mask) == 0 ? new GZ(0, sign) : new GZ(0, -sign);
        }
        return m;
    }

    public Ferm(Geo geo, int cs)
    {
        Geo = geo; Cs = cs;
        Eta = geo.FrameSigns();
        for (int a = 0; a < 14; a++) if (geo.G[a].Abs() != Q.One) throw new InvalidOperationException("Ferm needs an orthonormal frame");
        for (int a = 0; a < 14; a++)
        {
            var g = Pauli(a);
            Gam[a] = cs * Eta[a] > 0 ? g : g.Scale(GZ.I);
            Gup[a] = Gam[a].Scale(new GZ(cs * Eta[a], 0));
        }
        for (int a = 0; a < 14; a++) for (int b = 0; b < 14; b++) gupPair[a, b] = Mono.Mul(Gup[a], Gup[b]);
        var om = Mono.Identity();
        for (int a = 0; a < 14; a++) om = Mono.Mul(om, Gam[a]);
        if (!Mono.Mul(om, om).IsScalar(out GZ sq)) throw new InvalidOperationException("volume element: square not scalar");
        if (sq == GZ.One) Omhat = om;
        else if (sq == -GZ.One) Omhat = om.Scale(new GZ(0, -1));
        else throw new InvalidOperationException("volume element: unexpected square");
    }

    /// <summary>gamma_a gamma_b + gamma_b gamma_a = 2 cs eta_ab, and the normalised volume element squares to 1</summary>
    public bool CliffordOk()
    {
        for (int a = 0; a < 14; a++)
            for (int b = 0; b < 14; b++)
            {
                var ab = Mono.Mul(Gam[a], Gam[b]);
                if (a == b) { if (!ab.IsScalar(out GZ c) || c != new GZ(Cs * Eta[a], 0)) return false; }
                else if (!ab.SameAs(Mono.Mul(Gam[b], Gam[a]), -GZ.One)) return false;
            }
        return Mono.Mul(Omhat, Omhat).IsScalar(out GZ one) && one == GZ.One;
    }

    /// <summary>32 x the spin representative (cs/4) z_cd gamma^c gamma^d of a 14x14 generator z^c_d</summary>
    public SpM Spin32(GQ[,] z)
    {
        var d = new GZ[128 * 128];
        for (int c = 0; c < 14; c++)
            for (int e = 0; e < 14; e++)
            {
                if (z[c, e].IsZero) continue;
                GZ coef = GZ.FromGQ((GQ)(long)(8 * Cs * Eta[c]) * z[c, e]);
                var m = gupPair[c, e];
                for (int s = 0; s < 128; s++) d[m.To[s] * 128 + s] += coef * m.Ph[s];
            }
        return SpM.FromDense(d);
    }

    public static GQ[,] ToGQ(Q[,] z) { int n = z.GetLength(0); var r = new GQ[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) r[i, j] = z[i, j]; return r; }

    /// <summary>[S(z), gamma_e] = sum_c z^c_e gamma_c, checked exactly (scaled by 32)</summary>
    public bool SpinCovariant(GQ[,] z)
    {
        var s32 = Spin32(z);
        for (int e = 0; e < 14; e++)
        {
            var acc = new Acc();
            // S gamma_e - gamma_e S - 32 sum_c z[c,e] gamma_c
            acc.AddMonoSp(0, 0, Mono.Identity(), MulSpMono(s32, Gam[e]), GZ.One);
            acc.AddMonoSp(0, 0, Gam[e], s32, -GZ.One);
            for (int c = 0; c < 14; c++) if (!z[c, e].IsZero) acc.AddMono(0, 0, Gam[c], -GZ.FromGQ((GQ)32 * z[c, e]));
            var op = acc.Compile(1);
            if (op.Col.Length != 0) return false;
        }
        return true;
    }
    static SpM MulSpMono(SpM a, Mono b)
    {
        // (a b)[r, s] = a[r, b.To[s]] * b.Ph[s]
        var d = new GZ[128 * 128];
        for (int s = 0; s < 128; s++)
        {
            int t = b.To[s];
            for (int k = a.Start[t]; k < a.Start[t + 1]; k++) d[a.Row[k] * 128 + s] += a.Val[k] * b.Ph[s];
        }
        return SpM.FromDense(d);
    }

    /// <summary>32 x the representation on V: spin on the spinor index, dual vector on the form index</summary>
    public Op RhoV32(GQ[,] z)
    {
        var s32 = Spin32(z);
        var acc = new Acc();
        for (int b = 0; b < 15; b++) acc.AddSp(b, b, s32, GZ.One);
        for (int c = 0; c < 14; c++)
            for (int b = 0; b < 14; b++)
                if (!z[c, b].IsZero) acc.AddIdentity(b, c, -GZ.FromGQ((GQ)32 * z[c, b]));   // (rho zeta)_b = S zeta_b - z^c_b zeta_c
        return acc.Compile(32);
    }

    /// <summary>generic assembly (exploration lib.py, Ferm.assemble), with the integer scale tracked by the caller</summary>
    Op Assemble(IEnumerable<int> legs, Func<int, SpM?> sa, Func<int, GZ[,]?> fa, Func<int, SpM?> ta, int epsC, long scale)
    {
        var acc = new Acc();
        foreach (int a in legs)
        {
            SpM? s = sa(a); GZ[,]? f = fa(a); SpM? t = ta(a);
            for (int j = 0; j < 14; j++)
            {
                if (j == a) continue;
                for (int b = 0; b < 14; b++)
                {
                    if (b == j || b == a) continue;
                    var g = Mono.Mul(Gam[j], gupPair[a, b]);     // gamma_j gamma^a gamma^b
                    if (s != null)
                    {
                        acc.AddMonoSp(j, b, g, s, GZ.One);
                        if (f != null) for (int c = 0; c < 14; c++) if (!f[c, b].IsZero) acc.AddMono(j, c, g, -f[c, b]);
                    }
                    if (t != null) acc.AddMonoSp(j, b, g, t, GZ.One);
                }
            }
            if (s != null) acc.AddSp(a, 14, s, GZ.One);
            if (t != null) acc.AddSp(a, 14, t, GZ.One);
            if (s != null)
            {
                acc.AddSp(14, a, s, new GZ(Eta[a], 0));
                if (f != null) for (int c = 0; c < 14; c++) if (!f[c, a].IsZero) acc.AddIdentity(14, c, -(Eta[a] * f[c, a]));
            }
            if (t != null) acc.AddSp(14, a, t, new GZ(-epsC * Eta[a], 0));
        }
        return acc.Compile(scale);
    }

    /// <summary>principal symbol in the direction of leg a (scale 1)</summary>
    public Op Symbol(int a) => Assemble(new[] { a }, _ => IdSp, _ => null, _ => null, 1, 1);

    /// <summary>32 x the Levi-Civita connection terms of the listed legs</summary>
    public Op Connection(IEnumerable<int> legs)
    {
        return Assemble(legs,
            a => Spin32(ToGQ(Geo.Lam[a])),
            a => { var f = new GZ[14, 14]; for (int c = 0; c < 14; c++) for (int b = 0; b < 14; b++) f[c, b] = GZ.FromGQ((GQ)32 * (GQ)Geo.Lam[a][c, b]); return f; },
            _ => null, 1, 32);
    }

    /// <summary>scale x the zeroth-order link T_a = t_a gamma_a (chiral = 0) or t_a (1 + chiral Omega^) gamma_a; tScaled = scale * t</summary>
    public Op Link(long[] tScaled, int epsC, int chiral, long scale)
    {
        return Assemble(Enumerable.Range(0, 14), _ => null, _ => null,
            a =>
            {
                if (tScaled[a] == 0) return null;
                var g = Gam[a].Scale(new GZ(tScaled[a], 0));
                return chiral == 0 ? SpM.FromMonos((g, GZ.One)) : SpM.FromMonos((g, GZ.One), (Mono.Mul(Omhat, g), new GZ(chiral, 0)));
            }, epsC, scale);
    }

    public static long[] TVec(long h, long tr, long nine)
    {
        var t = new long[14];
        for (int a = 0; a < 4; a++) t[a] = h;
        for (int a = 4; a < 13; a++) t[a] = nine;
        t[13] = tr;
        return t;
    }
}

/// <summary>arithmetic modulo a prime p = 1 mod 4 (so that a square root of -1 exists)</summary>
public static class Fp
{
    public const ulong P = 2147483629UL;
    public static ulong Pow(ulong a, ulong e) { ulong r = 1; a %= P; while (e > 0) { if ((e & 1) == 1) r = r * a % P; a = a * a % P; e >>= 1; } return r; }
    public static ulong Inv(ulong a) => Pow(a, P - 2);
    public static bool ModulusIsPrime()
    {
        ulong p = ulong.Parse(P.ToString());
        if (p % 4 != 1) return false;
        for (ulong d = 2; d * d <= p; d++) if (p % d == 0) return false;
        return true;
    }
    public static ulong SqrtMinusOne()
    {
        for (ulong a = 2; ; a++)
        {
            ulong x = Pow(a, (P - 1) / 4);
            if (x * x % P == P - 1) return x;
        }
    }
    public static ulong FromLong(long v) { long m = v % (long)P; if (m < 0) m += (long)P; return (ulong)m; }
    public static ulong FromGZ(GZ v, ulong iota) => (FromLong(v.Re) + FromLong(v.Im) * iota) % P;

    static void AddMul(ulong[] dst, ulong[] src, ulong f)
    {
        for (int j = 0; j < dst.Length; j++) dst[j] = (dst[j] + f * src[j]) % P;
    }

    /// <summary>basis of { x : rows . x = 0 }; the rows are modified</summary>
    public static List<ulong[]> Kernel(IEnumerable<ulong[]> rows, int n)
    {
        var pr = new List<ulong[]>(); var pc = new List<int>();
        foreach (var r in rows)
        {
            for (int k = 0; k < pr.Count; k++) { ulong f = r[pc[k]]; if (f != 0) AddMul(r, pr[k], P - f); }
            int c = -1;
            for (int j = 0; j < n; j++) if (r[j] != 0) { c = j; break; }
            if (c < 0) continue;
            ulong inv = Inv(r[c]);
            for (int j = 0; j < n; j++) r[j] = r[j] * inv % P;
            for (int k = 0; k < pr.Count; k++) { ulong f = pr[k][c]; if (f != 0) AddMul(pr[k], r, P - f); }
            pr.Add(r); pc.Add(c);
        }
        var isPiv = new bool[n];
        foreach (int c in pc) isPiv[c] = true;
        var res = new List<ulong[]>();
        for (int f = 0; f < n; f++)
        {
            if (isPiv[f]) continue;
            var x = new ulong[n];
            x[f] = 1;
            for (int k = 0; k < pr.Count; k++) x[pc[k]] = (P - pr[k][f]) % P;
            res.Add(x);
        }
        return res;
    }

    /// <summary>reduced row echelon form of a list of independent vectors (canonical basis of their span)</summary>
    public static (List<ulong[]> rows, List<int> piv) Rref(List<ulong[]> basis, int n)
    {
        var pr = new List<ulong[]>(); var pc = new List<int>();
        foreach (var r0 in basis)
        {
            var r = (ulong[])r0.Clone();
            for (int k = 0; k < pr.Count; k++) { ulong f = r[pc[k]]; if (f != 0) AddMul(r, pr[k], P - f); }
            int c = -1;
            for (int j = 0; j < n; j++) if (r[j] != 0) { c = j; break; }
            if (c < 0) continue;
            ulong inv = Inv(r[c]);
            for (int j = 0; j < n; j++) r[j] = r[j] * inv % P;
            for (int k = 0; k < pr.Count; k++) { ulong f = pr[k][c]; if (f != 0) AddMul(pr[k], r, P - f); }
            pr.Add(r); pc.Add(c);
        }
        var order = Enumerable.Range(0, pr.Count).OrderBy(k => pc[k]).ToArray();
        return (order.Select(k => pr[k]).ToList(), order.Select(k => pc[k]).ToList());
    }

    /// <summary>rational n/d with |n|, d below sqrt(P/2) congruent to a, when it exists</summary>
    public static bool Reconstruct(ulong a, out Q q)
    {
        long bound = (long)Math.Floor(Math.Sqrt(P / 2.0));
        long r0 = (long)P, r1 = (long)a, t0 = 0, t1 = 1;
        while (r1 > bound)
        {
            long qq = r0 / r1;
            (r0, r1) = (r1, r0 - qq * r1);
            (t0, t1) = (t1, t0 - qq * t1);
        }
        if (t1 == 0 || Math.Abs(t1) > bound) { q = Q.Zero; return false; }
        q = new Q(r1, t1);
        return true;
    }
}
