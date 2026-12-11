using System.Numerics;
using P665;
using P666;
using P671;

namespace P672;

/// <summary>The charge grading and the structural identities, as identities of coefficient tables in
/// M_14 (x) Cl (x) Cl^op (see SOp: the expansion is unique, so each identity holds on all of V).</summary>
public sealed class Mech
{
    public const int NAX = Frame.NAX, FULL = Frame.FULL;
    public readonly Frame F; public readonly long Root; public readonly SOp Id, LO, RO, Alpha, Podd, Pev;
    readonly SOp[] _pi = new SOp[3];
    public readonly SOp[][] Sym = new SOp[2][];     // chiral symbols sigma_s(theta^a): [s index][axis]
    public readonly SOp[] SymA = new SOp[NAX], SymC = new SOp[NAX];
    public readonly SOp[] RhoLam = new SOp[NAX], RhoK = new SOp[6];
    public readonly SOp[] AT = new SOp[2];           // kappa x algebraic term at T_s = -(1/kappa) O_s(F_B)
    public SOp Pi(int charge) => _pi[1 - charge];
    public static int Si(int s) => s > 0 ? 0 : 1;
    public static long[] Axis(int a, long v = 1) { var p = new long[NAX]; p[a] = v; return p; }

    public readonly GeoData Gd; public readonly Dictionary<int, Q>[][] C = new Dictionary<int, Q>[2][];     // O_s(F_B), own tables
    public readonly Dictionary<int, Q>[] CA = Array.Empty<Dictionary<int, Q>>();

    /// <summary>chiral = false: only the tables of the anticommutator and commutator symbols and of the connection.</summary>
    public Mech(GeoData gd, int eps = 1, bool chiral = true)
    {
        Gd = gd; F = new Frame(gd.G, eps);
        long r = (long)Math.Round(Math.Sqrt((double)F.Om2)); Root = r * r == F.Om2 ? r : throw new InvalidOperationException("Omega^2 is not a positive integer square");
        Id = SOp.Identity(F); LO = SOp.LeftMono(F, FULL); RO = SOp.RightMono(F, FULL);
        Alpha = LO * RO; Alpha.Den = F.Om2;                       // X -> Omega X Omega^-1
        Podd = Id.Plus(Alpha, Q.F(1, 2), -Q.F(1, 2)); Pev = Id.Plus(Alpha, Q.F(1, 2), Q.F(1, 2));
        _pi[0] = Podd * Id.Plus(LO, Q.F(1, 2), Q.F(1, 2 * Root)); _pi[1] = Pev; _pi[2] = Podd * Id.Plus(LO, Q.F(1, 2), -Q.F(1, 2 * Root));
        for (int si = 0; si < 2; si++) { Sym[si] = new SOp[NAX]; for (int a = 0; a < NAX; a++) Sym[si][a] = SOp.Symbol(F, Axis(a), -1, -1, si == 0 ? 1 : -1, Root); }
        for (int a = 0; a < NAX; a++) { SymA[a] = SOp.Symbol(F, Axis(a), -1, -1); SymC[a] = SOp.Symbol(F, Axis(a), 1, -1); RhoLam[a] = SOp.Rho(F, gd.Lam[a]); }
        for (int k = 0; k < 6; k++) RhoK[k] = SOp.Rho(F, gd.K[k]);
        if (!chiral) return;
        CA = gd.OperatorOnBackgroundCurvature(F); var om = new Dictionary<int, Q> { [FULL] = Q.One };
        for (int si = 0; si < 2; si++)
        {
            C[si] = new Dictionary<int, Q>[NAX];
            for (int j = 0; j < NAX; j++) { var x = new Dictionary<int, Q>(CA[j]); GeoData.Mul(F, om, CA[j], Q.F(si == 0 ? 1 : -1, Root), x); C[si][j] = x; }
            AT[si] = SOp.Algebraic(F, Background.Scale(C[si], -Q.One), -1, -1, si == 0 ? 1 : -1, Root);
        }
    }
    public SOp Symbol(long[] p, int s) { var r = new SOp(F); for (int a = 0; a < NAX; a++) if (p[a] != 0) r = r.Plus(Sym[Si(s)][a], Q.One, (Q)p[a]); return r; }
    public SOp SymbolA(long[] p) { var r = new SOp(F); for (int a = 0; a < NAX; a++) if (p[a] != 0) r = r.Plus(SymA[a], Q.One, (Q)p[a]); return r; }
    /// <summary>t_{b0} = X  ->  p (x) X  (lower components p_j X).</summary>
    public SOp GaugeInjection(long[] p, int b0 = 0) { var r = new SOp(F); for (int j = 0; j < NAX; j++) if (p[j] != 0) r.Add(j, b0, 0, 0, p[j]); return r; }

    public void Run(Report rep, Background bg)
    {
        var f = F;
        bool same = Gd.SameAs(bg.Geo) && Gd.Consistent && Gd.GramDiagonal && Enumerable.Range(0, 2).All(si => Cliff<Q>.Same(C[si], bg.C[si]));
        rep.Check("A0-own-tables-agree-with-reference-geometry", same,
            $"own construction of the homogeneous geometry (general eta) at eta = (+,-,-,-), lambda = 1/2 agrees entry by entry with the linked phase671 class (Gram, structure constants, Levi-Civita and isotropy matrices), is torsion-free and metric; O_s(F_B) computed with the tables of this study (own Clifford product, own spin lift, Wang curvature) equals the dictionary reference value for both signs: {same}");
        // ---- Omega
        bool anti = true; for (int a = 0; a < NAX; a++) { var la = SOp.LeftMono(f, 1 << a); if (!(la * LO).Plus(LO * la).IsZero) anti = false; }
        bool lr = (LO * LO).Same(Id.Scaled((Q)f.Om2)) && (RO * RO).Same(Id.Scaled((Q)f.Om2));
        rep.Check("A1-volume-element", f.Om2 == 2304 && Root == 48 && anti && lr && bg.Om2 == (Q)2304 && bg.Anticommutes,
            $"frame Gram ({string.Join(",", f.G)}), signature ({f.G.Count(x => x > 0)},{f.G.Count(x => x < 0)}); Omega^2 = {f.Om2} = {Root}^2 (table) and {bg.Om2} (dictionary reference); L_Omega L_a + L_a L_Omega = 0 for all 14 generators: {anti}; L_Omega^2 = R_Omega^2 = Omega^2: {lr}");
        // ---- grading
        var al = Csr.Realize(Alpha.Reduced()); bool alphaOk = al.Nnz == Frame.DIM;
        for (int c = 0; c < Frame.DIM && alphaOk; c++) { int q = al.ColStart[c]; if (al.ColStart[c + 1] != q + 1 || al.Row[q] != c || (BigInteger)al.Val[q] != al.Den * ((Frame.Pop(c % Frame.NM) & 1) == 0 ? 1 : -1)) alphaOk = false; }
        bool idem = true, orth = true;
        for (int c = -1; c <= 1; c++) for (int d = -1; d <= 1; d++) { var pr = Pi(c) * Pi(d); if (c == d) { if (!pr.Same(Pi(c))) idem = false; } else if (!pr.IsZero) orth = false; }
        bool sum = Pi(1).Plus(Pi(0)).Plus(Pi(-1)).Same(Id);
        var qop = LO.Plus(RO, Q.F(1, 2 * Root), -Q.F(1, 2 * Root));                 // (1/2) ad Omega^
        bool eig = qop.Same(Pi(1).Minus(Pi(-1)));
        Q tp = Pi(1).Trace(), t0 = Pi(0).Trace(), tm = Pi(-1).Trace();
        rep.Check("A2-charge-grading", alphaOk && idem && orth && sum && eig && tp == (Q)57344 && t0 == (Q)114688 && tm == (Q)57344,
            $"X -> Omega X Omega^-1 is the grade involution on all 16384 monomials: {alphaOk}; Pi_+, Pi_0, Pi_- idempotent: {idem}, mutually orthogonal: {orth}, sum = 1: {sum}; (1/2) ad Omega^ = Pi_+ - Pi_-: {eig} (charges +1, 0, -1; charge 0 = even Clifford degree, charge +-1 = odd with Omega^ X = +-X); dimensions on V (traces): {tp}, {t0}, {tm}");
        // ---- O_s raises the charge by s
        int zeroOk = 0, zeroBad = 0, nonZeroOk = 0, nonZeroBad = 0; bool adj = true;
        foreach (int s in new[] { 1, -1 })
            for (int a = 0; a < NAX; a++)
            {
                var sg = Sym[Si(s)][a];
                for (int cOut = -1; cOut <= 1; cOut++)
                    for (int cIn = -1; cIn <= 1; cIn++)
                    {
                        var x = Pi(cOut) * sg * Pi(cIn); bool expectNonZero = cOut == cIn + s;
                        if (expectNonZero) { if (x.IsZero) nonZeroBad++; else nonZeroOk++; } else { if (x.IsZero) zeroOk++; else zeroBad++; }
                    }
                if (!sg.Adjoint().Plus(sg).IsZero) adj = false;
            }
        rep.Check("A3-operator-raises-charge-by-s", zeroBad == 0 && nonZeroBad == 0 && zeroOk == 2 * 14 * 7 && nonZeroOk == 2 * 14 * 2,
            $"symbols sigma_s(theta^a) of O_s = (1 + s Omega^) E3A, s = +-1, all 14 axes a (hence every covector and every Clifford-valued two-form): Pi_c' sigma Pi_c = 0 for the 7 pairs with c' != c + s: {zeroOk} of {2 * 14 * 7} tables empty ({zeroBad} not); the two allowed blocks (-s -> 0, 0 -> s) are non-zero: {nonZeroOk} of {2 * 14 * 2}. So O_s annihilates charge-s input, maps charge -s to 0 and 0 to s, and never outputs charge -s.");
        // ---- the connection preserves charge
        bool comm = true;
        foreach (var rho in RhoLam.Concat(RhoK)) { if (!(rho * LO).Minus(LO * rho).IsZero || !(rho * RO).Minus(RO * rho).IsZero) comm = false; for (int c = -1; c <= 1; c++) if (!(rho * Pi(c)).Minus(Pi(c) * rho).IsZero) comm = false; }
        rep.Check("A4-connection-preserves-charge", comm,
            $"rho(Lambda(e_a)) (14) and rho(K_k) (6) commute with left and with right multiplication by Omega and with the three charge projectors: {comm}; d_B differentiates coefficients and acts through these, so d_B preserves charge");
        // ---- products of two charge-s elements
        bool leftRight = true, annih = true;
        foreach (int s in new[] { 1, -1 })
        {
            if (!Pi(s).Same(Podd * Id.Plus(RO, Q.F(1, 2), -Q.F(s, 2 * Root)))) leftRight = false;     // Pi_s X = X_odd (1 - s Omega^)/2
            if (!(Id.Plus(LO, Q.One, -Q.F(s, Root)) * Id.Plus(LO, Q.One, Q.F(s, Root))).IsZero) annih = false;   // (1 - s Omega^)(1 + s Omega^) = 0
        }
        rep.Check("A5-product-of-equal-charges-vanishes", leftRight && annih,
            $"Pi_s X = (1 + s Omega^) X_odd / 2 = X_odd (1 - s Omega^) / 2 as operators: {leftRight}; (1 - s Omega^)(1 + s Omega^) = 0: {annih}; hence (Pi_s X)(Pi_s Y) = X_odd (1 - s Omega^)(1 + s Omega^) Y_odd / 4 = 0 for all X, Y [associativity]. The grading is multiplicative because (1/2) ad Omega^ is a derivation.");
        // ---- algebraic term
        bool aBlock = true, aSq = true, aSig = true, aAdj = true; int aTerms = 0;
        foreach (int s in new[] { 1, -1 })
        {
            var A = AT[Si(s)]; aTerms = A.Terms;
            if (A.IsZero || !(Pi(s) * A * Pi(-s)).Same(A)) aBlock = false;
            if (!(A * A).IsZero) aSq = false;
            for (int a = 0; a < NAX; a++) if (!(A * Sym[Si(s)][a]).IsZero || !(Sym[Si(s)][a] * A).IsZero) aSig = false;
            if (!A.Adjoint().Same(A)) aAdj = false;
        }
        bool piAdj = Pi(1).Adjoint().Same(Pi(-1)) && Pi(0).Adjoint().Same(Pi(0));
        rep.Check("A6-algebraic-term-structure", aBlock && aSq && aSig && aAdj && adj && piAdj,
            $"A = O_s(T ^ . + . ^ T) at T = T_s ({aTerms} table entries per sign): A = Pi_s A Pi_-s and A != 0: {aBlock}; A^2 = 0: {aSq}; A sigma_s(theta^a) = 0 = sigma_s(theta^a) A for all 14 axes: {aSig}. Pairing <s,t> = sum_j g^jj (-scal(s_j t_j)): sigma_s adjoint = -sigma_s (all axes, both signs): {adj}; A adjoint = A: {aAdj}; Pi_+ adjoint = Pi_-, Pi_0 adjoint = Pi_0: {piAdj}");
    }
}
