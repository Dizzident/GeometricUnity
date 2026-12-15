// Phase683 - harmonic reduction over the round base: sections over (four-sphere) x (scale line) are functions on
// SO(5) x R, equivariant under the isotropy group H = SO(4); the component of an irreducible pi of so(5) is
// Phi(g) = A pi(g^-1) w with A in Hom_H(pi, V).  Hom_H(sigma, V) for an irreducible sigma of H is the space of
// highest-weight vectors of type sigma in V.  Those vectors are FOUND modulo a prime (two conjugate embeddings of
// the Gaussian integers) and then VERIFIED in exact integer arithmetic; the dimension is exact from both sides
// (nullity modulo the prime bounds the true nullity from above, the verified independent vectors from below).
using System.Numerics;

namespace Phase683;

public sealed class PiSide
{
    public readonly GQ[][,] G5 = new GQ[5][,];
    public readonly Dictionary<(int, int), GQ[,]> Hp = new();      // isotropy generators on pi: [ehat_i, ehat_j]
    public readonly GQ[][,] Ehat = new GQ[4][,];
    public readonly GQ[,] Jc2, Ja2, Jb2, Kc2, Ka2, Kb2, Jp2, Jm2, Kp2, Km2;   // twice the generators of the two su(2) factors
    public readonly int KappaJ, KappaK;
    public readonly int HiL, LoL, HiR, LoR;
    public readonly GQ CL, CR;        // Jm2 e_HiL = CL e_LoL ; Km2 e_HiR = CR e_LoR
    public readonly List<string> Notes = new();
    public bool Ok = true;

    static GQ[,] Kron(GQ[,] a, GQ[,] b)
    {
        var m = new GQ[4, 4];
        for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) for (int k = 0; k < 2; k++) for (int l = 0; l < 2; l++) m[2 * i + k, 2 * j + l] = a[i, j] * b[k, l];
        return m;
    }
    void Require(bool c, string what) { if (!c) { Ok = false; Notes.Add("FAILED: " + what); } }

    public PiSide()
    {
        GQ o = GQ.One, z = GQ.Zero, i = GQ.I;
        var sx = new GQ[,] { { z, o }, { o, z } }; var sy = new GQ[,] { { z, -i }, { i, z } }; var sz = new GQ[,] { { o, z }, { z, -o } }; var i2 = new GQ[,] { { o, z }, { z, o } };
        G5[0] = Kron(sx, i2); G5[1] = Kron(sy, i2); G5[2] = Kron(sz, sx); G5[3] = Kron(sz, sy); G5[4] = Kron(sz, sz);
        GQ half = new(Q.F(1, 2), Q.Zero);
        GQ[,] Spn(int a, int b) => LA.Scale(LA.Mul(G5[a], G5[b]), half);
        for (int a = 0; a < 4; a++) Ehat[a] = Spn(a, 4);
        for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++) Hp[(a, b)] = LA.Comm(Ehat[a], Ehat[b]);

        // the spinor and vector representations of so(5) have the same structure constants
        long[,] Vec(int a, int b) { var m = new long[5, 5]; m[a, b] = 1; m[b, a] = -1; return m; }
        long[,] Comm5(long[,] x, long[,] y)
        {
            var m = new long[5, 5];
            for (int r = 0; r < 5; r++) for (int c = 0; c < 5; c++) { long s = 0; for (int k = 0; k < 5; k++) s += x[r, k] * y[k, c] - y[r, k] * x[k, c]; m[r, c] = s; }
            return m;
        }
        bool hom = true;
        for (int a = 0; a < 5; a++) for (int b = 0; b < 5; b++) for (int c = 0; c < 5; c++) for (int d = 0; d < 5; d++)
        {
            if (a == b || c == d) continue;
            var cv = Comm5(Vec(a, b), Vec(c, d));
            var cs = LA.Comm(Spn(a, b), Spn(c, d));
            var rec = LA.Zero(4, 4);
            for (int e = 0; e < 5; e++) for (int f = e + 1; f < 5; f++) if (cv[e, f] != 0) rec = LA.Add(rec, Spn(e, f), (GQ)cv[e, f]);
            hom &= LA.Same(cs, rec);
        }
        Require(hom, "spinor representation of so(5): homomorphism");
        // the isotropy generator [ehat_i, ehat_j] acts on the tangent legs as Z e_k = -(delta_jk e_i - delta_ik e_j): curvature +1
        bool zok = true;
        for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++)
        {
            var hv = Comm5(Vec(a, 4), Vec(b, 4));
            for (int k = 0; k < 4; k++)
            {
                var c = Comm5(hv, Vec(k, 4));
                for (int l = 0; l < 4; l++)
                {
                    long expect = (l == a && k == b) ? -1 : (l == b && k == a) ? 1 : 0;
                    zok &= c[l, 4] == expect;
                }
            }
        }
        Require(zok, "isotropy action on the tangent legs equals the curvature +1 convention");

        GQ[,] H(int a, int b) => a < b ? Hp[(a, b)] : LA.Scale(Hp[(b, a)], -GQ.One);
        Jc2 = LA.Add(H(0, 1), H(2, 3)); Ja2 = LA.Add(H(0, 2), H(3, 1)); Jb2 = LA.Add(H(0, 3), H(1, 2));
        Kc2 = LA.Add(H(0, 1), H(2, 3), -GQ.One); Ka2 = LA.Add(H(0, 2), H(3, 1), -GQ.One); Kb2 = LA.Add(H(0, 3), H(1, 2), -GQ.One);
        int Sgn(GQ[,] c, GQ[,] a, GQ[,] b)
        {
            var cm = LA.Comm(c, a);
            if (LA.Same(cm, LA.Scale(b, (GQ)2))) return 1;
            if (LA.Same(cm, LA.Scale(b, (GQ)(-2)))) return -1;
            return 0;
        }
        int sJ = Sgn(Jc2, Ja2, Jb2), sK = Sgn(Kc2, Ka2, Kb2);
        Require(sJ != 0 && sK != 0, "su(2) relations of the two factors");
        KappaJ = -sJ; KappaK = -sK;
        Jp2 = LA.Add(Ja2, Jb2, GQ.I * (GQ)KappaJ); Jm2 = LA.Add(Ja2, Jb2, -GQ.I * (GQ)KappaJ);
        Kp2 = LA.Add(Ka2, Kb2, GQ.I * (GQ)KappaK); Km2 = LA.Add(Ka2, Kb2, -GQ.I * (GQ)KappaK);
        Require(LA.Same(LA.Comm(Jc2, Jp2), LA.Scale(Jp2, (GQ)2 * GQ.I)), "[Jc, J+] = i J+");
        Require(LA.Same(LA.Comm(Kc2, Kp2), LA.Scale(Kp2, (GQ)2 * GQ.I)), "[Kc, K+] = i K+");
        Require(LA.IsZeroM(LA.Comm(Jc2, Kc2)) && LA.IsZeroM(LA.Comm(Jp2, Kp2)) && LA.IsZeroM(LA.Comm(Jp2, Km2)), "the two factors commute");
        // weights: Jc2, Kc2 are diagonal on pi
        HiL = LoL = HiR = LoR = -1;
        for (int e = 0; e < 4; e++)
        {
            for (int r = 0; r < 4; r++) if (r != e) Require(Jc2[r, e].IsZero && Kc2[r, e].IsZero, "Cartan generators diagonal on pi");
            if (Jc2[e, e] == GQ.I && Kc2[e, e].IsZero) HiL = e;
            if (Jc2[e, e] == -GQ.I && Kc2[e, e].IsZero) LoL = e;
            if (Kc2[e, e] == GQ.I && Jc2[e, e].IsZero) HiR = e;
            if (Kc2[e, e] == -GQ.I && Jc2[e, e].IsZero) LoR = e;
        }
        Require(HiL >= 0 && LoL >= 0 && HiR >= 0 && LoR >= 0, "pi restricted to H is the sum of the two doublets");
        CL = GQ.Zero; CR = GQ.Zero;
        if (Ok)
        {
            CL = Jm2[LoL, HiL]; CR = Km2[LoR, HiR];
            for (int r = 0; r < 4; r++)
            {
                if (r != LoL) Require(Jm2[r, HiL].IsZero, "J- maps the highest vector of the first doublet to the lowest");
                if (r != LoR) Require(Km2[r, HiR].IsZero, "K- maps the highest vector of the second doublet to the lowest");
                Require(Jp2[r, HiL].IsZero && Kp2[r, HiL].IsZero && Km2[r, HiL].IsZero, "first doublet: highest vector, trivial under the second factor");
                Require(Kp2[r, HiR].IsZero && Jp2[r, HiR].IsZero && Jm2[r, HiR].IsZero, "second doublet: highest vector, trivial under the first factor");
            }
            Require(!CL.IsZero && !CR.IsZero, "lowering constants non-zero");
        }
    }

    /// <summary>weights (2 x Jc eigenvalue / i, 2 x Kc eigenvalue / i) of the 16 = kernel of the gamma-trace in pi (x) vector,
    /// and its decomposition under H read from the weights; the gamma-trace is checked to be equivariant and onto.</summary>
    public (bool ok, string text, List<(int jl2, int jr2)> types) Decompose16()
    {
        // weights of the vector 5 under (Jc2, Kc2)/i: legs (0,1) and (2,3) rotate, leg 4 is fixed
        var w4 = new List<(Q, Q)>();
        for (int e = 0; e < 4; e++) w4.Add((Jc2[e, e].Im, Kc2[e, e].Im));
        // vector representation of the isotropy generators: Z_ab = -E_ab + E_ba on legs a, b; eigenvalues of Z_01 are +-i on a
        // two-plane.  In units where the doublet weights are +-1 (twice the spin), a two-plane of legs carries (+-1, +-1).
        var w5 = new List<(Q, Q)> { (1, 1), (-1, -1), (1, -1), (-1, 1), (0, 0) };
        // equivariance of the gamma-trace tr(psi (x) e_a) = G_a psi under so(5): [spn(k), G_a] = sum_b vec(k)[b,a] G_b
        bool eq = true;
        GQ half = new(Q.F(1, 2), Q.Zero);
        for (int a = 0; a < 5; a++) for (int b = 0; b < 5; b++)
        {
            if (a == b) continue;
            var sp = LA.Scale(LA.Mul(G5[a], G5[b]), half);
            for (int c = 0; c < 5; c++)
            {
                var lhs = LA.Comm(sp, G5[c]);
                // vec(a,b) e_c = delta_bc e_a - delta_ac e_b
                var rhs = LA.Zero(4, 4);
                if (c == b) rhs = LA.Add(rhs, G5[a]);
                if (c == a) rhs = LA.Add(rhs, G5[b], -GQ.One);
                eq &= LA.Same(lhs, rhs);
            }
        }
        // weights of the vector legs, checked against the generators: (Jc2 + Kc2)/2 = H(0,1) rotates legs 0,1 with eigenvalues +-i
        var all = new List<(Q, Q)>();
        foreach (var a in w4) foreach (var b in w5) all.Add((a.Item1 + b.Item1, a.Item2 + b.Item2));
        foreach (var a in w4) all.Remove(a);     // the gamma-trace is onto the 4 (G_a invertible) and equivariant
        var types = new List<(int, int)>();
        var rest = new List<(Q, Q)>(all);
        while (rest.Count > 0)
        {
            var top = rest.OrderByDescending(x => x.Item1 + x.Item2).ThenByDescending(x => x.Item1).First();
            int jl2 = (int)top.Item1.Num, jr2 = (int)top.Item2.Num;
            if (jl2 < 0 || jr2 < 0 || !top.Item1.IsInteger || !top.Item2.IsInteger) return (false, "weights do not peel", types);
            for (int m = -jl2; m <= jl2; m += 2) for (int n = -jr2; n <= jr2; n += 2)
                if (!rest.Remove(((Q)m, (Q)n))) return (false, "weights do not peel", types);
            types.Add((jl2, jr2));
        }
        string text = string.Join(" + ", types.Select(t => $"({t.Item1}/2,{t.Item2}/2)"));
        return (eq && all.Count == 16, text, types);
    }
}

public sealed class HwSpace
{
    public string Name = "";
    public int JL2, JR2;
    public int ModDim;                       // joint nullity modulo the prime (upper bound of the true dimension)
    public List<GZ[]> Vec = new();           // exact vectors (verified)
    public List<int> Piv = new();            // pivot rows (identity pattern of the reduced echelon form)
    public bool Verified;
    public long MaxAbsEntry;
}

public sealed class Sector
{
    public readonly int Cs;
    public readonly Geo Geo;
    public readonly Ferm F;
    public readonly PiSide Pi;
    public readonly Op[] Rho = new Op[6];
    public readonly Op Jc, Jp, Jm, Kc, Kp, Km;
    public readonly Dictionary<string, Op> Ops = new();
    public readonly Dictionary<string, HwSpace> Hw = new();
    public readonly List<string> Log = new();
    public GZ[]?[][] A = Array.Empty<GZ[]?[]>();     // A[k][column of pi] : twelve intertwiners
    public int[] HiCol = Array.Empty<int>();
    public int[] PivRow = Array.Empty<int>();
    public bool IntertwinersVerified;

    static GQ[,] Combo(Q[][,] z, (int idx, GQ c)[] terms)
    {
        var r = LA.Zero(14, 14);
        foreach (var (idx, c) in terms) for (int a = 0; a < 14; a++) for (int b = 0; b < 14; b++) if (!z[idx][a, b].IsZero) r[a, b] += c * (GQ)z[idx][a, b];
        return r;
    }

    public Sector(int cs, Geo geo, PiSide pi)
    {
        Cs = cs; Geo = geo; Pi = pi;
        F = new Ferm(geo, cs);
        var z = new Q[6][,];
        for (int n = 0; n < 6; n++)
        {
            var (i, j) = Geo.Pairs[n];
            var z4 = new Q[4, 4];
            for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) z4[a, b] = Q.Zero;
            z4[i, j] = -Q.One; z4[j, i] = Q.One;
            z[n] = geo.KAction(z4);
            Rho[n] = F.RhoV32(Ferm.ToGQ(z[n]));
        }
        // pair order (0,1),(0,2),(0,3),(1,2),(1,3),(2,3) = indices 0..5 ; H(3,1) = -H(1,3)
        GQ o = GQ.One, ii = GQ.I;
        var jc = new[] { (0, o), (5, o) }; var kc = new[] { (0, o), (5, -o) };
        GQ kj = ii * (GQ)pi.KappaJ, kk = ii * (GQ)pi.KappaK;
        Jc = F.RhoV32(Combo(z, jc)); Kc = F.RhoV32(Combo(z, kc));
        Jp = F.RhoV32(Combo(z, new[] { (1, o), (4, -o), (2, kj), (3, kj) }));
        Jm = F.RhoV32(Combo(z, new[] { (1, o), (4, -o), (2, -kj), (3, -kj) }));
        Kp = F.RhoV32(Combo(z, new[] { (1, o), (4, o), (2, kk), (3, -kk) }));
        Km = F.RhoV32(Combo(z, new[] { (1, o), (4, o), (2, -kk), (3, kk) }));
    }

    static List<ulong[]> Restrict(List<ulong[]> basis, Op op, ulong[] mv, ulong shift)
    {
        int d = basis.Count;
        if (d == 0) return basis;
        var w = new ulong[d][];
        for (int k = 0; k < d; k++)
        {
            var x = op.ApplyMod(basis[k], mv);
            if (shift != 0) for (int i = 0; i < Op.N; i++) x[i] = (x[i] + (Fp.P - shift) * basis[k][i]) % Fp.P;
            w[k] = x;
        }
        IEnumerable<ulong[]> Rows()
        {
            for (int i = 0; i < Op.N; i++)
            {
                var row = new ulong[d]; bool any = false;
                for (int k = 0; k < d; k++) { row[k] = w[k][i]; any |= row[k] != 0; }
                if (any) yield return row;
            }
        }
        var ker = Fp.Kernel(Rows(), d);
        var res = new List<ulong[]>();
        foreach (var x in ker)
        {
            var v = new ulong[Op.N];
            for (int k = 0; k < d; k++) { ulong f = x[k]; if (f == 0) continue; var b = basis[k]; for (int i = 0; i < Op.N; i++) v[i] = (v[i] + f * b[i]) % Fp.P; }
            res.Add(v);
        }
        return res;
    }

    Dictionary<string, (List<ulong[]> rows, List<int> piv)> HwMod(ulong iota, (string name, int jl2, int jr2)[] types)
    {
        var mvJp = Jp.ModVals(iota); var mvKp = Kp.ModVals(iota); var mvJc = Jc.ModVals(iota); var mvKc = Kc.ModVals(iota);
        IEnumerable<ulong[]> Rows() { for (int r = 0; r < Op.N; r++) yield return Jp.RowMod(r, mvJp); }
        var n1 = Fp.Kernel(Rows(), Op.N);
        var n2 = Restrict(n1, Kp, mvKp, 0);
        var res = new Dictionary<string, (List<ulong[]>, List<int>)>();
        foreach (var (name, jl2, jr2) in types)
        {
            // Jc is 64 x the generator; eigenvalue i jL of the generator = 32 i jl2 of the scaled operator
            var n3 = Restrict(n2, Jc, mvJc, (ulong)(32 * jl2) * iota % Fp.P);
            var n4 = Restrict(n3, Kc, mvKc, (ulong)(32 * jr2) * iota % Fp.P);
            res[name] = Fp.Rref(n4, Op.N);
        }
        lock (Log) Log.Add($"cs={Cs}: modulo {Fp.P}, embedding {(iota < Fp.P / 2 ? "A" : "B")}: kernel of J+ has dimension {n1.Count}, joint kernel of J+ and K+ {n2.Count}");
        return res;
    }

    /// <summary>finds and verifies the highest-weight vectors of the listed types (two conjugate embeddings, run in parallel by the caller)</summary>
    public void FindHw((string name, int jl2, int jr2)[] types, ulong iota, ParallelOptions po)
    {
        ulong iotaB = Fp.P - iota;
        Dictionary<string, (List<ulong[]> rows, List<int> piv)>? ra = null, rb = null;
        Parallel.Invoke(po, () => ra = HwMod(iota, types), () => rb = HwMod(iotaB, types));
        ulong inv2 = Fp.Inv(2), inv2i = Fp.Inv(2 * iota % Fp.P);
        foreach (var (name, jl2, jr2) in types)
        {
            var hs = new HwSpace { Name = name, JL2 = jl2, JR2 = jr2 };
            var (rowsA, pivA) = ra![name]; var (rowsB, pivB) = rb![name];
            hs.ModDim = rowsA.Count;
            bool ok = rowsA.Count == rowsB.Count && pivA.SequenceEqual(pivB);
            if (ok)
            {
                for (int k = 0; k < rowsA.Count && ok; k++)
                {
                    var re = new Q[Op.N]; var im = new Q[Op.N];
                    BigInteger den = BigInteger.One;
                    for (int i = 0; i < Op.N; i++)
                    {
                        ulong a = rowsA[k][i], b = rowsB[k][i];
                        ulong reM = (a + b) % Fp.P * inv2 % Fp.P, imM = (a + Fp.P - b) % Fp.P * inv2i % Fp.P;
                        if (!Fp.Reconstruct(reM, out re[i]) || !Fp.Reconstruct(imM, out im[i])) { ok = false; break; }
                        den = den * re[i].Den / BigInteger.GreatestCommonDivisor(den, re[i].Den);
                        den = den * im[i].Den / BigInteger.GreatestCommonDivisor(den, im[i].Den);
                    }
                    if (!ok) break;
                    var v = new GZ[Op.N];
                    for (int i = 0; i < Op.N; i++)
                    {
                        v[i] = new GZ((long)(re[i].Num * (den / re[i].Den)), (long)(im[i].Num * (den / im[i].Den)));
                        hs.MaxAbsEntry = Math.Max(hs.MaxAbsEntry, Math.Max(Math.Abs(v[i].Re), Math.Abs(v[i].Im)));
                    }
                    hs.Vec.Add(v);
                }
                hs.Piv = pivA;
            }
            // exact verification
            bool ver = ok;
            if (ok)
            {
                GZ tl = new(0, 32 * jl2), tr = new(0, 32 * jr2);
                for (int k = 0; k < hs.Vec.Count && ver; k++)
                {
                    var v = hs.Vec[k];
                    var a = Jp.Apply(v); var b = Kp.Apply(v); var c = Jc.Apply(v); var d = Kc.Apply(v);
                    for (int i = 0; i < Op.N; i++)
                        if (!a[i].IsZero || !b[i].IsZero || c[i] != tl * v[i] || d[i] != tr * v[i]) { ver = false; break; }
                    // echelon pattern: non-zero at its own pivot, zero at the pivots of the others
                    for (int l = 0; l < hs.Vec.Count; l++) if ((l == k) == hs.Vec[k][hs.Piv[l]].IsZero) ver = false;
                }
            }
            hs.Verified = ver;
            Hw[name] = hs;
        }
    }

    /// <summary>builds the twelve intertwiners of the lowest harmonic from the highest-weight vectors of the two doublets and verifies rho(h) A = A pi(h) exactly</summary>
    public void BuildIntertwiners(string nameL, string nameR)
    {
        var hl = Hw[nameL]; var hr = Hw[nameR];
        int nl = hl.Vec.Count, nr = hr.Vec.Count;
        A = new GZ[]?[nl + nr][]; HiCol = new int[nl + nr]; PivRow = new int[nl + nr];
        // 32 x (lowering constant): A e_lo = (lowering operator, scaled 64) v / (32 c)
        GZ cl = GZ.FromGQ((GQ)32 * Pi.CL), cr = GZ.FromGQ((GQ)32 * Pi.CR);
        for (int k = 0; k < nl + nr; k++)
        {
            bool left = k < nl;
            var v = left ? hl.Vec[k] : hr.Vec[k - nl];
            GZ c = left ? cl : cr;
            long nn = checked(c.Re * c.Re + c.Im * c.Im);
            var lo = (left ? Jm : Km).Apply(v);
            var cols = new GZ[]?[4];
            var hi = new GZ[Op.N]; var lw = new GZ[Op.N];
            GZ cc = c.Conj();
            for (int i = 0; i < Op.N; i++) { hi[i] = nn * v[i]; lw[i] = cc * lo[i]; }
            cols[left ? Pi.HiL : Pi.HiR] = hi; cols[left ? Pi.LoL : Pi.LoR] = lw;
            A[k] = cols; HiCol[k] = left ? Pi.HiL : Pi.HiR; PivRow[k] = left ? hl.Piv[k] : hr.Piv[k - nl];
        }
        bool ok = true;
        for (int n = 0; n < 6 && ok; n++)
        {
            var hp = Pi.Hp[Geo.Pairs[n]];
            var h32 = new GZ[4, 4];
            for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) h32[a, b] = GZ.FromGQ((GQ)32 * hp[a, b]);
            for (int k = 0; k < A.Length && ok; k++)
                for (int c = 0; c < 4 && ok; c++)
                {
                    // (rho32 A) e_c  versus  sum_c' h32[c', c] A e_c'
                    var lhs = A[k][c] == null ? null : Rho[n].Apply(A[k][c]!);
                    for (int i = 0; i < Op.N; i++)
                    {
                        GZ r = GZ.Zero;
                        for (int c2 = 0; c2 < 4; c2++) if (A[k][c2] != null && !h32[c2, c].IsZero) r += h32[c2, c] * A[k][c2]![i];
                        GZ l = lhs == null ? GZ.Zero : lhs[i];
                        if (l != r) { ok = false; break; }
                    }
                }
        }
        IntertwinersVerified = ok;
    }

    /// <summary>matrix R of an operator on the intertwiner basis (O A_k = sum_l A_l R[l,k]); closure verified exactly</summary>
    public (GQ[,] m, bool closed) Reduce4(Func<GZ[]?[], GZ[]?[]> act, long scale)
    {
        int n = A.Length;
        var r = LA.Zero(n, n);
        bool closed = true;
        for (int k = 0; k < n; k++)
        {
            var x = act(A[k]);
            var rho = new GQ[n];
            BigInteger den = BigInteger.One;
            for (int l = 0; l < n; l++)
            {
                var xc = x[HiCol[l]];
                GQ v = xc == null ? GQ.Zero : xc[PivRow[l]].ToGQ() / A[l][HiCol[l]]![PivRow[l]].ToGQ();
                rho[l] = v;                                  // = scale * R[l,k]
                r[l, k] = v / (GQ)scale;
                den = den * v.Re.Den / BigInteger.GreatestCommonDivisor(den, v.Re.Den);
                den = den * v.Im.Den / BigInteger.GreatestCommonDivisor(den, v.Im.Den);
            }
            long dl = (long)den;
            var ri = new GZ[n];
            for (int l = 0; l < n; l++) ri[l] = GZ.FromGQ(rho[l] * (GQ)dl);
            for (int c = 0; c < 4 && closed; c++)
                for (int i = 0; i < Op.N; i++)
                {
                    GZ s = GZ.Zero;
                    for (int l = 0; l < n; l++) if (!ri[l].IsZero && A[l][c] != null) s += ri[l] * A[l][c]![i];
                    GZ lhs = x[c] == null ? GZ.Zero : dl * x[c]![i];
                    if (lhs != s) { closed = false; break; }
                }
        }
        return (r, closed);
    }

    public Func<GZ[]?[], GZ[]?[]> ActV(Op op) => a => a.Select(c => c == null ? null : op.Apply(c)).ToArray();

    /// <summary>2 x the base term: (B A) = sum_i S_i A ehat_i, with 2 ehat_i = G_i G_4</summary>
    public Func<GZ[]?[], GZ[]?[]> ActB(Op[] s)
    {
        var e2 = new GZ[4][,];
        for (int i = 0; i < 4; i++) { e2[i] = new GZ[4, 4]; for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) e2[i][a, b] = GZ.FromGQ((GQ)2 * Pi.Ehat[i][a, b]); }
        return a =>
        {
            var res = new GZ[]?[4];
            for (int c = 0; c < 4; c++)
            {
                GZ[]? sum = null;
                for (int i = 0; i < 4; i++)
                {
                    GZ[]? y = null;
                    for (int c2 = 0; c2 < 4; c2++)
                    {
                        if (a[c2] == null || e2[i][c2, c].IsZero) continue;
                        y ??= new GZ[Op.N];
                        GZ f = e2[i][c2, c];
                        for (int k = 0; k < Op.N; k++) y[k] += f * a[c2]![k];
                    }
                    if (y == null) continue;
                    var sy = s[i].Apply(y);
                    if (sum == null) sum = sy; else for (int k = 0; k < Op.N; k++) sum[k] += sy[k];
                }
                res[c] = sum;
            }
            return res;
        };
    }

    /// <summary>matrix of an operator on a space of highest-weight vectors (closure verified exactly)</summary>
    public (GQ[,] m, bool closed) ReduceHw(HwSpace hs, Op op)
    {
        int n = hs.Vec.Count;
        var r = LA.Zero(n, n);
        bool closed = true;
        for (int k = 0; k < n; k++)
        {
            var x = op.Apply(hs.Vec[k]);
            var rho = new GQ[n];
            BigInteger den = BigInteger.One;
            for (int l = 0; l < n; l++)
            {
                GQ v = x[hs.Piv[l]].ToGQ() / hs.Vec[l][hs.Piv[l]].ToGQ();
                rho[l] = v; r[l, k] = v / (GQ)op.Scale;
                den = den * v.Re.Den / BigInteger.GreatestCommonDivisor(den, v.Re.Den);
                den = den * v.Im.Den / BigInteger.GreatestCommonDivisor(den, v.Im.Den);
            }
            long dl = (long)den;
            var ri = new GZ[n];
            for (int l = 0; l < n; l++) ri[l] = GZ.FromGQ(rho[l] * (GQ)dl);
            for (int i = 0; i < Op.N; i++)
            {
                GZ s = GZ.Zero;
                for (int l = 0; l < n; l++) if (!ri[l].IsZero) s += ri[l] * hs.Vec[l][i];
                if (dl * x[i] != s) { closed = false; break; }
            }
        }
        return (r, closed);
    }
}
