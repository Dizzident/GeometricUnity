using System.Numerics;
using P665;
using P666;
using P672;

namespace P680;

using MV = Dictionary<int, Q>;

/// <summary>A bilinear form on V^stab cut into its four sector blocks (integer numerators over one denominator).</summary>
public sealed class BForm
{
    public long[][,] B = new long[4][,]; public BigInteger Den = BigInteger.One; public long Cross, ParBad, T3Bad; public string Name = "";
}

/// <summary>One side of the cone: the frame, the 3904 stabiliser invariants, and the forms of the reduced ray-gauge
/// operator  s A_nu + sig A_I + i omega B + C + C_K + (algebraic part)  for the two parts of the symbol
/// (part 0: E3A; part 1: Omega^ E3A-type part, so that the member r is part 0 + r part 1).
/// Pairing: sum_j g^jj (-scal(s_j t_j)).</summary>
public sealed class Side
{
    public const int NAX = Frame.NAX, NM = Frame.NM;
    public readonly GeoData Geo; public readonly Mech Mech; public readonly Frame F; public readonly StabSector Sec; public readonly VSet W; public readonly P667.StabInv St;
    public readonly int N; public readonly int[][] SecIdx; public readonly int[] SecSize; public readonly long[] Pn;
    public readonly Q[] NuQ, TrQ; public readonly List<(int axis, int k, Q coef)> Iso = new();
    readonly Applier[] _rhoLam, _rhoK; public readonly SOp[][] Sym = new SOp[2][];
    public BForm G = new(); public BForm[][] SymForms = new BForm[2][];        // [part][0 nu, 1 tr, 2 theta3, 3 C, 4 C_K]
    public static readonly string[] FormNames = { "A_nu", "A_I", "B", "C", "C_K" };
    public int NotInvariant; public readonly int OmegaSign;

    /// <summary>omegaSign: +1 if the top monomial of this frame is the volume element Omega of the reference frame
    /// (phase671), -1 if it is its negative; the Omega^ part of every operator is built with the reference Omega.</summary>
    public Side(GeoData geo, int omegaSign = 1)
    {
        OmegaSign = omegaSign; Geo = geo; Mech = new Mech(geo); F = Mech.F; Sec = new StabSector(geo, F); St = Sec.St; W = new VSet(Sec); N = Sec.N; SecIdx = St.SecIdx; SecSize = SecIdx.Select(x => x.Length).ToArray(); Pn = Sec.PnGl;
        NotInvariant = new[] { 0, 1, 3 }.Sum(k => Sec.NotAnnihilated(new Applier(Mech.RhoK[k])));
        NuQ = Enumerable.Range(0, NAX).Select(a => geo.B5[a][3, 3]).ToArray(); TrQ = Enumerable.Range(0, NAX).Select(a => geo.B5[a][0, 0] + geo.B5[a][1, 1] + geo.B5[a][2, 2] + geo.B5[a][3, 3]).ToArray();
        for (int a = 0; a < 3; a++)
        {
            int k = -1; for (int kk = 0; kk < 6; kk++) if (!geo.B5[NAX + kk][3, a].IsZero) { if (k >= 0) throw new InvalidOperationException("two generators move the ray along one axis"); k = kk; }
            if (k < 0) throw new InvalidOperationException("no generator moves the ray along this axis");
            for (int ax = 4; ax < NAX; ax++) if (!geo.B5[ax][3, a].IsZero) Iso.Add((ax, k, -geo.B5[ax][3, a] / geo.B5[NAX + k][3, a]));
        }
        _rhoLam = Applier.CommonDen(Mech.RhoLam.Take(4)).Select(o => new Applier(o)).ToArray();
        _rhoK = Applier.CommonDen(Iso.Select(t => Mech.RhoK[t.k])).Select(o => new Applier(o)).ToArray();
        Sym[0] = Mech.SymA; Sym[1] = Enumerable.Range(0, NAX).Select(a => Mech.Sym[0][a].Plus(Mech.Sym[1][a], Q.F(omegaSign, 2), Q.F(-omegaSign, 2)).Reduced()).ToArray();
    }
    public SOp Lin(SOp[] sym, Q[] cov) { var r = new SOp(F); for (int a = 0; a < NAX; a++) if (!cov[a].IsZero) r = r.Plus(sym[a], Q.One, cov[a]); return r; }
    public static Func<Scratch, Scratch, int[], Int128[], BigInteger> One(SOp op) { var ap = new Applier(op); return (s1, s2, ix, vl) => { ap.Accumulate(s1, ix, vl); return ap.Den; }; }
    public Func<Scratch, Scratch, int[], Int128[], BigInteger> ConnPart(SOp[] sym, bool isotropy)
    {
        var rhoLam = _rhoLam; var rhoK = _rhoK; var iso = Iso;
        if (!isotropy) { var ap = Applier.CommonDen(Enumerable.Range(0, 4).Select(m => sym[m])).Select(o => new Applier(o)).ToArray(); return (s1, s2, ix, vl) => { for (int m = 0; m < 4; m++) { var y = rhoLam[m].Apply(s2, ix, vl); ap[m].Accumulate(s1, y.idx, y.val); } return ap[0].Den * rhoLam[0].Den; }; }
        var ak = Applier.CommonDen(iso.Select(t => sym[t.axis].Scaled(t.coef))).Select(o => new Applier(o)).ToArray();
        return (s1, s2, ix, vl) => { for (int t = 0; t < iso.Count; t++) { var y = rhoK[t].Apply(s2, ix, vl); ak[t].Accumulate(s1, y.idx, y.val); } return ak[0].Den * rhoK[0].Den; };
    }
    public Func<Scratch, Scratch, int[], Int128[], BigInteger>[] Appliers(int part)
    {
        var sym = Sym[part];
        return new[] { One(Lin(sym, NuQ)), One(Lin(sym, TrQ)), One(sym[3]), ConnPart(sym, false), ConnPart(sym, true) };
    }
    BForm Cut(string name, long[,] m, BigInteger den, bool flipsParity, bool flipsT3)
    {
        var f = new BForm { Den = den, Name = name }; var sector = St.Sector; var par = St.Par; var t3 = St.T3; var local = St.Local;
        for (int s = 0; s < 4; s++) f.B[s] = new long[SecSize[s], SecSize[s]];
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++)
            {
                long v = m[i, j]; if (v == 0) continue;
                if (sector[i] != sector[j]) { f.Cross++; continue; }
                if ((par[i] != par[j]) != flipsParity) f.ParBad++;
                if ((t3[i] != t3[j]) != flipsT3) f.T3Bad++;
                f.B[sector[i]][local[i], local[j]] = v;
            }
        return f;
    }
    public void BuildSymbolForms()
    {
        var id = One(Mech.Id);
        { var g = Sec.Form(id, Pn, out var dg); G = Cut("G", g, dg, false, false); }
        for (int p = 0; p < 2; p++)
        {
            SymForms[p] = new BForm[5]; var aps = Appliers(p);
            for (int o = 0; o < 5; o++) { var m = Sec.Form(aps[o], Pn, out var d); SymForms[p][o] = Cut(FormNames[o] + (p == 0 ? "" : "(W)"), m, d, true, o == 2); }
            GC.Collect();
        }
    }
    /// <summary>Numerators of sum_t coef_t M_t / Den_t over one denominator.</summary>
    public static BigInteger[,] Comb(int n, out BigInteger den, params (long[,] m, BigInteger d, Q coef)[] terms)
    {
        var cs = terms.Select(t => t.coef / new Q(t.d, 1)).ToArray(); den = Ar.LcmDen(cs); var den0 = den;
        var fs = cs.Select(c => c.N * (den0 / c.D)).ToArray(); var r = new BigInteger[n, n];
        for (int t = 0; t < terms.Length; t++) { if (fs[t].IsZero) continue; var m = terms[t].m; var f = fs[t]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { long v = m[i, j]; if (v != 0) r[i, j] += f * v; } }
        return r;
    }
    public static long[,] ToLong(BigInteger[,] a) { int n = a.GetLength(0), m = a.GetLength(1); var r = new long[n, m]; for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) r[i, j] = (long)a[i, j]; return r; }
    /// <summary>The form of the symbol-type term o of the member r on sector s.</summary>
    public BigInteger[,] Member(int s, int o, Q r, out BigInteger den)
    {
        var a = SymForms[0][o]; var w = SymForms[1][o];
        return r.IsZero ? Comb(SecSize[s], out den, (a.B[s], a.Den, Q.One)) : Comb(SecSize[s], out den, (a.B[s], a.Den, Q.One), (w.B[s], w.Den, r));
    }
    /// <summary>C_s = C + C_K - (al_nu/2) A_nu - (al_I/2) A_I of the member r on sector s.</summary>
    public BigInteger[,] Cs(int s, Q r, Q alNu, Q alI, out BigInteger den)
    {
        var l = new List<(long[,], BigInteger, Q)>();
        for (int p = 0; p < (r.IsZero ? 1 : 2); p++)
        {
            Q f = p == 0 ? Q.One : r; var sf = SymForms[p];
            l.Add((sf[3].B[s], sf[3].Den, f)); l.Add((sf[4].B[s], sf[4].Den, f)); l.Add((sf[0].B[s], sf[0].Den, -f * alNu / 2)); l.Add((sf[1].B[s], sf[1].Den, -f * alI / 2));
        }
        return Comb(SecSize[s], out den, l.ToArray());
    }
}
