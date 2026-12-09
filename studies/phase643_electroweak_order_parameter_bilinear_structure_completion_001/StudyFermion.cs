using System.Numerics;
using Phase633;
using Phase639;

namespace Phase643;

/// <summary>Parts 3-5: fermion bilinears, structural consequences, mediators.</summary>
public static partial class Study
{
    public sealed record Doublet(string Piece, string KPiece, int Degree, string Type, Dictionary<int, long> Vector, Gi[] Real, Gi[,] M);

    public static readonly List<Doublet> Doublets = new();
    public static readonly Dictionary<string, string> LeptonOverQuark = new();
    public static bool SymmetryOk, RatiosOk, MajoranaOk, TripletOk;
    public static string TenMagnitudes = "", FiveFormIndependence = "";

    private static readonly (int p, int q, string piece, string kPiece)[] DoubletPieces =
    {
        (0, 1, "10", "(1;2,2) of Lambda^1"),
        (0, 3, "120a", "(1;2,2) of Lambda^3"),
        (2, 1, "120b", "(15;2,2) of Lambda^3"),
        (2, 3, "B2", "(15;2,2) of Lambda^5 [B2]"),
        (4, 1, "B4", "(15;2,2) of Lambda^5 [B4]"),
    };

    private static bool IsSym(Gi[,] m, int sign)
    {
        for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++)
            if (m[i, j] != (sign > 0 ? m[j, i] : new Gi(-m[j, i].Re, -m[j, i].Im))) return false;
        return true;
    }

    private static bool IsZero(Gi[,] m) { foreach (var z in m) if (!z.IsZero) return false; return true; }

    public static void Part3(Report rep)
    {
        // ---- symmetry type and ranks of the 16 x 16 tensors
        var rowsByDeg = new Dictionary<int, List<Fr[]>>();
        bool symOk = true, evenZero = true, phaseOk = true;
        for (int mask = 0; mask < 1024; mask++)
        {
            int deg = BitOperations.PopCount((uint)mask);
            if (deg > 5) continue;
            var form = new Gi[1024]; form[mask] = Gi.One;
            var m = Cl.PairBlock(form);
            if (deg % 2 == 0) { evenZero &= IsZero(m); continue; }
            symOk &= IsSym(m, deg == 3 ? -1 : 1) && !IsSym(m, deg == 3 ? 1 : -1);
            // strip the common unit: entries are i^k times a real matrix
            Gi unit = Gi.Zero;
            foreach (var z in m) if (!z.IsZero) { unit = z; break; }
            var row = new Fr[256];
            for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++)
            {
                var (re, im) = Cl.Div(m[i, j], unit);
                phaseOk &= im.IsZero;
                row[i * 16 + j] = re;
            }
            if (!rowsByDeg.TryGetValue(deg, out var l)) rowsByDeg[deg] = l = new List<Fr[]>();
            l.Add(row);
        }
        int r1 = Mx.Rank(rowsByDeg[1]), r3 = Mx.Rank(rowsByDeg[3]), r5 = Mx.Rank(rowsByDeg[5]);
        int rSym = Mx.Rank(rowsByDeg[1].Concat(rowsByDeg[5])), rAll = Mx.Rank(rowsByDeg[1].Concat(rowsByDeg[3]).Concat(rowsByDeg[5]));
        SymmetryOk = symOk && evenZero && phaseOk && r1 == 10 && r3 == 120 && r5 == 126 && rSym == 136 && rAll == 256;
        rep.Check("control-sixteen-times-sixteen-decomposition", SymmetryOk,
            $"16x16 blocks of C Gamma_I on S+ x S+: even degrees vanish ({evenZero}); degree 1 and 5 symmetric, degree 3 antisymmetric ({symOk}); exact ranks of the spans: degree 1: {r1}, degree 3: {r3}, degree 5: {r5} (from 252 five-forms: only one duality half couples to S+); symmetric part {rSym} = 10 + 126, total {rAll} = 10 + 120 + 126 (each block is a unit times a real matrix: {phaseOk}, so rational rank = complex rank)");
        rep.Tables["bilinearTensors"] = new
        {
            degree1 = new { rank = r1, symmetry = "symmetric", familyMatrix = "symmetric" },
            degree3 = new { rank = r3, symmetry = "antisymmetric", familyMatrix = "antisymmetric (vanishes for one family)" },
            degree5 = new { rank = r5, symmetry = "symmetric", familyMatrix = "symmetric", note = "126 of the 252: the other duality half pairs S- with S-" },
            symmetricTotal = rSym, total = rAll, evidence = "computed",
        };

        // ---- doublet vectors
        var colourOps = new[] { Cx.E(0, 1), Cx.E(1, 2), Cx.E(1, 0), Cx.E(2, 1), Cx.E(0, 2), Cx.E(2, 0) };
        bool vecOk = true;
        foreach (var (p, q, piece, kPiece) in DoubletPieces)
        {
            var mons = Cx.Monomials(p, q).Where(m => Cx.Weight(m).SequenceEqual(new[] { 0, 0, 0, 0, -1 })).ToList();
            var sol = Cx.Annihilated(mons, colourOps);
            vecOk &= sol.Count == 1;
            if (sol.Count != 1) continue;
            var up = Cx.ToReal(sol[0]);
            var down = Cx.Conj(up);
            // the conjugate vector must be a colour singlet of weight +e4: T3L = +1/2, Y = -1/2
            Doublets.Add(new Doublet(piece, kPiece, p + q, "up", sol[0], up, Cl.PairBlock(up)));
            Doublets.Add(new Doublet(piece, kPiece, p + q, "down", sol[0], down, Cl.PairBlock(down)));
        }
        Doublet D(string piece, string type) => Doublets.Single(d => d.Piece == piece && d.Type == type);

        var pairs = new Dictionary<string, (string a, string b)[]>
        {
            ["up"] = new[] { ("u[0]", "uc[0]"), ("u[1]", "uc[1]"), ("u[2]", "uc[2]"), ("nu", "N") },
            ["down"] = new[] { ("d[0]", "dc[0]"), ("d[1]", "dc[1]"), ("d[2]", "dc[2]"), ("e", "ec") },
        };
        bool patternOk = true, ratiosOk = true;
        var table = new List<object>();
        foreach (var d in Doublets)
        {
            var allowed = new HashSet<(int, int)>();
            foreach (var (a, b) in pairs[d.Type]) { allowed.Add((Cl.StateIndex(a), Cl.StateIndex(b))); allowed.Add((Cl.StateIndex(b), Cl.StateIndex(a))); }
            for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++) patternOk &= d.M[i, j].IsZero == !allowed.Contains((i, j));
            var ten = D("10", d.Type);
            var rel = pairs[d.Type].Select(pr => Cl.Div(d.M[Cl.StateIndex(pr.a), Cl.StateIndex(pr.b)], ten.M[Cl.StateIndex(pr.a), Cl.StateIndex(pr.b)])).ToArray();
            bool colourUniform = rel[0] == rel[1] && rel[1] == rel[2] && !(rel[0].re.IsZero && rel[0].im.IsZero);
            var lq = (re: Fr.Zero, im: Fr.Zero);
            if (colourUniform)
            {
                // lepton / quark
                var den = rel[0].re * rel[0].re + rel[0].im * rel[0].im;
                lq = ((rel[3].re * rel[0].re + rel[3].im * rel[0].im) / den, (rel[3].im * rel[0].re - rel[3].re * rel[0].im) / den);
            }
            ratiosOk &= colourUniform && lq.im.IsZero;
            LeptonOverQuark[$"{d.Piece}/{d.Type}"] = Cl.Str(lq);
            table.Add(new
            {
                piece = d.Piece, kPiece = d.KPiece, formDegree = d.Degree, doubletType = d.Type == "up" ? "Y = +1/2 (neutral weight -e4): pairs u with u^c and nu with N" : "Y = -1/2 (neutral weight +e4): pairs d with d^c and e with e^c",
                vectorUpTypeComplexBasis = Cx.Show(d.Vector) + (d.Type == "down" ? "  (complex conjugate of this)" : ""),
                rawEntries = pairs[d.Type].Select(pr => new { pair = $"[{pr.a},{pr.b}]", value = Cl.Str(d.M[Cl.StateIndex(pr.a), Cl.StateIndex(pr.b)]) }).ToList(),
                relativeToTheTen = new { quarkColour0 = Cl.Str(rel[0]), quarkColour1 = Cl.Str(rel[1]), quarkColour2 = Cl.Str(rel[2]), lepton = Cl.Str(rel[3]) },
                leptonOverQuark = Cl.Str(lq),
                symmetry = d.Degree == 3 ? "antisymmetric" : "symmetric",
            });
        }
        // magnitudes for the 10 at conjugate unit vectors
        var tu = D("10", "up"); var td = D("10", "down");
        long mu = Cl.Abs2(tu.M[Cl.StateIndex("u[0]"), Cl.StateIndex("uc[0]")]), mn = Cl.Abs2(tu.M[Cl.StateIndex("nu"), Cl.StateIndex("N")]);
        long md = Cl.Abs2(td.M[Cl.StateIndex("d[0]"), Cl.StateIndex("dc[0]")]), me = Cl.Abs2(td.M[Cl.StateIndex("e"), Cl.StateIndex("ec")]);
        bool tenEqual = mu == mn && mn == md && md == me && mu > 0;
        TenMagnitudes = $"|M|^2 at the doublet vector zbar4 (up-type) and its conjugate z4 (down-type): u {mu}, nu-Dirac {mn}, d {md}, e {me}";
        // B2 / B4 proportionality and independence of up/down 126-type amplitudes for a real five-form
        Gi U(string piece, string type, string a, string b) => D(piece, type).M[Cl.StateIndex(a), Cl.StateIndex(b)];
        var m2u = U("B2", "up", "u[0]", "uc[0]"); var m4u = U("B4", "up", "u[0]", "uc[0]");
        var m2d = U("B2", "down", "d[0]", "dc[0]"); var m4d = U("B4", "down", "d[0]", "dc[0]");
        bool prop = true;
        foreach (var type in new[] { "up", "down" })
        {
            var a = D("B2", type).M; var b = D("B4", type).M;
            Gi fa = type == "up" ? m2u : m2d, fb = type == "up" ? m4u : m4d;
            for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++) prop &= (a[i, j] * fb) == (b[i, j] * fa);
        }
        Gi Cj(Gi z) => new(z.Re, -z.Im);
        var det = m2u * Cj(m4d) - m4u * Cj(m2d);
        var xiU = Cl.Div(m4u, m2u); var xiD = Cl.Div(m4d, m2d);
        FiveFormIndependence = $"126-type projection: M(B4)/M(B2) = {Cl.Str(xiU)} (up-type vectors), {Cl.Str(xiD)} (conjugate, down-type vectors); for a real five-form value a D_B2 + b D_B4 + c.c. the up-type amplitude is a m2u + b m4u and the down-type amplitude conj(a) m2d + conj(b) m4d; independence determinant m2u conj(m4d) - m4u conj(m2d) = {Cl.Str(det)}";
        bool indep = !det.IsZero;
        RatiosOk = vecOk && patternOk && ratiosOk && tenEqual && prop && indep
                   && LeptonOverQuark["10/up"] == "1" && LeptonOverQuark["10/down"] == "1";
        rep.Tables["doubletPairings"] = new
        {
            convention = "all 16 states are left-handed fields; entry [a,b] of the 16x16 matrix C Gamma(D) pairs field a with field b. Raw entries depend on the phase convention of the basis states; the entries RELATIVE to the 10 (same pair, same doublet type) and the lepton/quark ratio do not.",
            rows = table,
            leptonOverQuark = LeptonOverQuark,
            tenMagnitudes = TenMagnitudes,
            fiveFormUpDownIndependence = FiveFormIndependence,
            b2AndB4GiveProportionalBlocks = prop,
            evidence = "computed",
        };
        rep.Check("doublet-pairing-matrices-and-clebsch-ratios", RatiosOk,
            $"one colour-singlet neutral doublet vector per sign in each of the pieces 10, 120a = (1;2,2), 120b = (15;2,2), B2, B4 ({vecOk}); each pairing matrix is nonzero exactly on the four pairs of its type (u-u^c x3 colours, nu-N; or d-d^c x3, e-e^c) ({patternOk}); ratios relative to the 10 are colour-independent and the lepton/quark ratio is real ({ratiosOk}): " +
            string.Join(", ", LeptonOverQuark.Select(kv => $"{kv.Key}: {kv.Value}")) + $". {TenMagnitudes} (all equal: {tenEqual}). B2 and B4 give proportional blocks on the 16 ({prop}): one 126-type doublet per sign. {FiveFormIndependence} (nonzero: {indep})");

        // ---- Majorana-type and triplet-type pairings
        var v0g = new Gi[1024];
        for (int i = 0; i < 252; i++) v0g[Rf.Masks5[i]] = new Gi((long)V0[i].N, 0);
        var mv0 = Cl.PairBlock(v0g);
        int iN = Cl.StateIndex("N"), iNu = Cl.StateIndex("nu");
        int nz = 0; foreach (var z in mv0) if (!z.IsZero) nz++;
        MajoranaOk = nz == 1 && !mv0[iN, iN].IsZero;
        int trip = (1 << 1) | (1 << 3) | (1 << 5) | (1 << 7) | (1 << 9);
        var mt = Cl.PairBlock(Cx.ToReal(trip));
        int nzt = 0; foreach (var z in mt) if (!z.IsZero) nzt++;
        var wt = Cx.Weight(trip);
        // charges of the triplet direction: T3L = (w3+w4)/2, Y = -(w0+w1+w2)/3 + (w3-w4)/2
        Fr t3 = Q(wt[3] + wt[4], 2), yy = Q(-(wt[0] + wt[1] + wt[2]), 3) + Q(wt[3] - wt[4], 2);
        // it lies in CL: annihilated by su(2)_R raising and lowering (z4 -> z3, zbar3 -> -zbar4 and reverse)
        var one = new Dictionary<int, Fr> { [trip] = Fr.One };
        bool rSinglet = Cx.Derive(new[] { (8, 6, 1), (7, 9, -1) }, one).Count == 0 && Cx.Derive(new[] { (6, 8, 1), (9, 7, -1) }, one).Count == 0;
        bool lTriplet = Cx.Derive(Cx.TLPlus, one).Count > 0 && Cx.Derive(Cx.TLPlus, Cx.Derive(Cx.TLPlus, one)).Count > 0 && Cx.Derive(Cx.TLMinus, one).Count == 0;
        TripletOk = nzt == 1 && !mt[iNu, iNu].IsZero && rSinglet && lTriplet && (t3 + yy).IsZero && yy == Q(1);
        rep.Tables["majoranaAndTripletPairings"] = new
        {
            fiveFormVacuum = new { direction = "v0 = Re(z0 z1 z2 z3 zbar4), in W = (10;1,3)+conj", nonzeroEntries = nz, entry = "[N,N] = " + Cl.Str(mv0[iN, iN]), meaning = "Majorana-type self-pairing of the singlet N; family structure = the five-form coupling matrix F" },
            leftTriplet = new { direction = "zbar0 zbar1 zbar2 zbar3 zbar4, in CL = (10;3,1)+conj", nonzeroEntries = nzt, entry = "[nu,nu] = " + Cl.Str(mt[iNu, iNu]), t3L = t3.ToString(), y = yy.ToString(), q = (t3 + yy).ToString(), su2RSinglet = rSinglet, su2LTriplet = lTriplet, meaning = "if this neutral component had a value it would pair nu with nu (triplet-type), again with family matrix F" },
            evidence = "computed",
        };
        rep.Check("majorana-type-and-triplet-type-pairings", MajoranaOk && TripletOk,
            $"phase641 reproduced: C Gamma(v0) on the 16 has {nz} nonzero entry, [N,N] = {Cl.Str(mv0[iN, iN])} (rank 1). The monomial zbar0..zbar4 (su(2)_R singlet: {rSinglet}; lowest component of an su(2)_L triplet: {lTriplet}; T3L = {t3}, Y = {yy}, Q = {t3 + yy}) gives {nzt} nonzero entry, [nu,nu] = {Cl.Str(mt[iNu, iNu])}");
    }

    // ---------------------------------------------------------------- Part 4
    public static bool NoMixingOk, TwoMatrixOk, InducedOk, SeesawOk, InducedUpOnly = true;
    public static string InducedDetail = "";

    private static Fr[,] M3(params long[] v)
    {
        var m = Mx.Zero(3);
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) m[i, j] = Q(v[3 * i + j]);
        return m;
    }

    /// <summary>Sector matrix: coefficient of psi_i[a] psi_j[b] in sum_ij Y_ij psi_i^T M psi_j, divided by 2 M10[a,b] (a rephasing of the sector).</summary>
    private static Fr[,] Sector(Fr[,] fam, Gi[,] m, Gi norm, string a, string b)
    {
        int ia = Cl.StateIndex(a), ib = Cl.StateIndex(b);
        var x = Cl.Div(m[ia, ib], norm); var y = Cl.Div(m[ib, ia], norm);
        // a purely imaginary common factor is absorbed in the phase of the coupling matrix
        Fr xr = x.re, yr = y.re;
        if (xr.IsZero && yr.IsZero) { xr = x.im; yr = y.im; }
        else if (!x.im.IsZero || !y.im.IsZero) throw new InvalidOperationException("Clebsch neither real nor imaginary after rephasing");
        var r = Mx.Zero(3);
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) r[i, j] = (fam[i, j] * xr + fam[j, i] * yr) / Q(2);
        return r;
    }

    public static void Part4(Report rep)
    {
        Doublet D(string piece, string type) => Doublets.Single(d => d.Piece == piece && d.Type == type);
        var h = M3(1, 2, 0, 2, 3, 1, 0, 1, 5);          // symmetric, coupling of the 10
        var f = M3(2, 0, 1, 0, 1, 3, 1, 3, 4);          // symmetric, coupling of the five-form
        var g = M3(0, 1, -2, -1, 0, 3, 2, -3, 0);       // antisymmetric, coupling of the three-form
        var sectors = new (string name, string type, string a, string b)[] { ("up", "up", "u[0]", "uc[0]"), ("down", "down", "d[0]", "dc[0]"), ("chargedLepton", "down", "e", "ec"), ("neutrinoDirac", "up", "nu", "N") };
        Gi Norm(string type, string a, string b) => D("10", type).M[Cl.StateIndex(a), Cl.StateIndex(b)];
        Dictionary<string, Fr[,]> Unit(string piece, Fr[,] fam) =>
            sectors.ToDictionary(s => s.name, s => Sector(fam, D(piece, s.type).M, Norm(s.type, s.a, s.b), s.a, s.b));
        // colour independence of the sector matrices
        bool colourOk = true;
        foreach (var piece in new[] { "10", "B2", "120a", "120b" })
        {
            var fam = piece.StartsWith("120") ? g : piece == "10" ? h : f;
            for (int c = 1; c < 3; c++)
            {
                colourOk &= Mx.Eq(Sector(fam, D(piece, "up").M, Norm("up", $"u[{c}]", $"uc[{c}]"), $"u[{c}]", $"uc[{c}]"), Unit(piece, fam)["up"]);
                colourOk &= Mx.Eq(Sector(fam, D(piece, "down").M, Norm("down", $"d[{c}]", $"dc[{c}]"), $"d[{c}]", $"dc[{c}]"), Unit(piece, fam)["down"]);
            }
        }
        var u10 = Unit("10", h); var u126 = Unit("B2", f); var u120a = Unit("120a", g); var u120b = Unit("120b", g);
        // a symmetric family matrix with the antisymmetric tensor gives nothing; an antisymmetric one with a symmetric tensor likewise
        bool wrongSymZero = Unit("120a", h).Values.All(Mx.IsZero) && Unit("120b", h).Values.All(Mx.IsZero) && Unit("10", g).Values.All(Mx.IsZero) && Unit("B2", g).Values.All(Mx.IsZero);
        Fr vu = 2, vd = 3, au = 1, ad = 5, bu = 1, bd = 2;
        Fr[,] Comm2(Fr[,] m1, Fr[,] m2) => Mx.Comm(Mx.Mul(m1, Mx.T(m1)), Mx.Mul(m2, Mx.T(m2)));

        // (a) the 10 alone
        var a10 = sectors.ToDictionary(s => s.name, s => Mx.Scale(s.type == "up" ? vu : vd, u10[s.name]));
        int rank10 = Mx.Rank(a10.Values);
        bool comm10 = Mx.IsZero(Comm2(a10["up"], a10["down"]));
        bool equalUnit = Mx.Eq(u10["up"], h) && Mx.Eq(u10["down"], h) && Mx.Eq(u10["chargedLepton"], h) && Mx.Eq(u10["neutrinoDirac"], h);
        NoMixingOk = colourOk && wrongSymZero && rank10 == 1 && comm10 && equalUnit;
        rep.Check("ten-only-all-four-sector-matrices-proportional-no-quark-mixing", NoMixingOk,
            $"family tensor sum_ij H_ij psi_i^T C Gamma(D) psi_j with an explicit rational symmetric H: after rephasing each sector by the 10's own entry, all four sector matrices at unit doublet value equal H exactly ({equalUnit}), colour-independent ({colourOk}); with amplitudes v_u, v_d: M_u = M_nuD = v_u H, M_d = M_e = v_d H, span rank {rank10}; [M_u M_u^T, M_d M_d^T] = 0 ({comm10}). PROVED consequence: up-type and down-type matrices are diagonalised by the same family rotation, so the quark mixing matrix is the identity; likewise the lepton Dirac sector. A symmetric family matrix contracted with the antisymmetric (three-form) tensor, or an antisymmetric one with a symmetric tensor, gives zero identically ({wrongSymZero})");

        // (b) 10 + five-form doublets; 10 + three-form doublets
        Fr lqU = u126["neutrinoDirac"][0, 0] / u126["up"][0, 0], lqD = u126["chargedLepton"][0, 0] / u126["down"][0, 0];
        var b = sectors.ToDictionary(s => s.name, s => Mx.Add(a10[s.name], Mx.Scale(s.type == "up" ? au : ad, u126[s.name])));
        bool commB = !Mx.IsZero(Comm2(b["up"], b["down"]));
        // relations: M_e - rho M_d and M_nu - rho M_u proportional to H ; M_d - M_e, M_u - M_nu proportional to F
        int relH = Mx.Rank(new[] { Mx.Sub(b["chargedLepton"], Mx.Scale(lqD, b["down"])), Mx.Sub(b["neutrinoDirac"], Mx.Scale(lqU, b["up"])), h });
        int relF = Mx.Rank(new[] { Mx.Sub(b["down"], b["chargedLepton"]), Mx.Sub(b["up"], b["neutrinoDirac"]), f });
        int span = Mx.Rank(b.Values);
        var c120 = sectors.ToDictionary(s => s.name, s => Mx.Lin((Fr.One, a10[s.name]), (s.type == "up" ? au : ad, u120a[s.name]), (s.type == "up" ? bu : bd, u120b[s.name])));
        bool comm120 = !Mx.IsZero(Comm2(c120["up"], c120["down"]));
        TwoMatrixOk = commB && comm120 && relH == 1 && relF == 1 && span == 2 && lqU == lqD;
        rep.Check("second-coupling-matrix-gives-mixing-and-leaves-linear-relations", TwoMatrixOk,
            $"10 (matrix H) plus the five-form doublet (matrix F, lepton/quark = {lqU}): [M_u M_u^T, M_d M_d^T] != 0 at the sample point ({commB}): mixing generically present. The four Dirac-type matrices span only {span} dimensions (H and F): M_e - ({lqD}) M_d and M_nuD - ({lqU}) M_u are multiples of H (joint rank with H: {relH}); M_d - M_e and M_u - M_nuD are multiples of F (joint rank with F: {relF}), and F is also the matrix of the Majorana-type pairing. 10 plus the three-form doublets (antisymmetric G): commutator nonzero ({comm120})");

        // induced five-form doublet: derivative of I(w,phi) = Re tr(A(w)^dag A(w) A(w)^dag gamma(phi)) at w = v0 in direction e_I
        long c2 = Cl.Abs2(CEntry);
        var induced = new Dictionary<string, object>();
        bool indOk = true;
        var details = new List<string>();
        var pairList = new[] { ("u[0]", "uc[0]"), ("u[1]", "uc[1]"), ("u[2]", "uc[2]"), ("nu", "N"), ("d[0]", "dc[0]"), ("d[1]", "dc[1]"), ("d[2]", "dc[2]"), ("e", "ec") };
        foreach (var (label, axis) in new[] { ("phi = e8", 8), ("phi = e9", 9) })
        {
            var gphi = Cl.Gamma[axis];
            var gT = gphi.T();
            int rowN = gphi.Row[SN], phN = gphi.Ph[SN];           // column N of gamma(phi)
            int colNb = gT.Row[SNb], phNb = gT.Ph[SNb];           // row Nbar of gamma(phi)
            var tCol = Rf.Zero(252); var tRow = Rf.Zero(252); var tAll = Rf.Zero(252);
            for (int i = 0; i < 252; i++)
            {
                var m = Cl.GammaMask[Rf.Masks5[i]];
                if (m.Row[SN] == rowN) tCol[i] = Q(c2 * ReConjProd(m.Ph[SN], phN));
                var mT = m.T();
                if (mT.Row[SNb] == colNb) tRow[i] = Q(c2 * ReConjProd(mT.Ph[SNb], phNb));
                tAll[i] = tCol[i] + tRow[i];
            }
            Fr[] Part(Fr[] t, int p) => t.Select((z, i) => BitOperations.PopCount((uint)(Rf.Masks5[i] & 63)) == p ? z : Fr.Zero).ToArray();
            var phi = Rf.Zero(10); phi[axis] = Fr.One;
            var stab = Mx.Where(HBasis, x => Rf.MatVec(x, phi));
            var pg = new Gi[1024]; pg[1 << axis] = Gi.One;
            var m10 = Cl.PairBlock(pg);
            // returns (norm^2, bidegree content, invariant, ratios to the 10, up ok, down ok, down zero)
            (Fr n2, string content, bool inv, bool onlyB, string ratios, bool upM3, bool downM3, bool downZero) Analyse(Fr[] t)
            {
                var content = new SortedDictionary<string, Fr>();
                for (int i = 0; i < 252; i++)
                {
                    if (t[i].IsZero) continue;
                    int p = BitOperations.PopCount((uint)(Rf.Masks5[i] & 63));
                    string key = $"Lambda^{p}xLambda^{5 - p}";
                    content[key] = content.GetValueOrDefault(key, Fr.Zero) + t[i] * t[i];
                }
                bool inv = stab.Count == 9 && stab.All(x => Rf.Act5(x, t).All(z => z.IsZero));
                bool onlyB = content.Keys.All(k => k == "Lambda^2xLambda^3" || k == "Lambda^4xLambda^1");
                var tg = new Gi[1024];
                for (int i = 0; i < 252; i++) tg[Rf.Masks5[i]] = new Gi((long)t[i].N, 0);
                var mt = Cl.PairBlock(tg);
                var rr = pairList.ToDictionary(pr => pr.Item1, pr => Cl.Div(mt[Cl.StateIndex(pr.Item1), Cl.StateIndex(pr.Item2)], m10[Cl.StateIndex(pr.Item1), Cl.StateIndex(pr.Item2)]));
                bool Z((Fr re, Fr im) z) => z.re.IsZero && z.im.IsZero;
                bool M3(string q0, string q1, string q2, string l) => !Z(rr[q0]) && rr[q0] == rr[q1] && rr[q1] == rr[q2] && rr[l].re == Q(-3) * rr[q0].re && rr[l].im == Q(-3) * rr[q0].im;
                return (Lx.Dot(t, t), string.Join(", ", content.Select(kv => kv.Key + ": " + kv.Value)), inv, onlyB,
                    string.Join(", ", pairList.Select(pr => $"[{pr.Item1},{pr.Item2}] {Cl.Str(rr[pr.Item1])}")),
                    M3("u[0]", "u[1]", "u[2]", "nu"), M3("d[0]", "d[1]", "d[2]", "e"), new[] { "d[0]", "d[1]", "d[2]", "e" }.All(k => Z(rr[k])));
            }
            var full = Analyse(tAll);
            var b2 = Analyse(Part(tCol, 2));
            var b4 = Analyse(Part(tCol, 4));
            bool fullOk = !full.n2.IsZero && full.inv && full.onlyB && full.upM3 && full.downZero;
            bool partOk = !b2.n2.IsZero && !b4.n2.IsZero && b2.inv && b4.inv && b2.upM3 && b2.downM3 && b4.upM3 && b4.downM3;
            indOk &= fullOk && partOk;
            InducedUpOnly &= full.downZero;
            details.Add($"{label}: so(10)-invariant quartic: |gradient|^2 = {full.n2}, content {full.content}, invariant under the 9-dimensional stabiliser ({full.inv}), pairing relative to the 10 at the same value: {full.ratios} (up-type lepton/quark = -3: {full.upM3}; down-type entries all zero: {full.downZero}). K-invariant variants with the third factor projected on B2 or on B4: B2: {b2.ratios}; B4: {b4.ratios} (both types present with lepton/quark = -3: {partOk})");
            induced[label] = new
            {
                so10Invariant = new { gradientNormSquared = full.n2.ToString(), full.content, invariantUnderUnbrokenAlgebra = full.inv, pairingRelativeToTheTen = full.ratios, upTypeLeptonOverQuarkMinusThree = full.upM3, downTypeAbsent = full.downZero },
                kInvariantProjectedOnB2 = new { gradientNormSquared = b2.n2.ToString(), pairingRelativeToTheTen = b2.ratios, upTypeMinusThree = b2.upM3, downTypeMinusThree = b2.downM3 },
                kInvariantProjectedOnB4 = new { gradientNormSquared = b4.n2.ToString(), pairingRelativeToTheTen = b4.ratios, upTypeMinusThree = b4.upM3, downTypeMinusThree = b4.downM3 },
            };
        }
        InducedOk = indOk;
        InducedDetail = string.Join(" | ", details);
        rep.Tables["inducedFiveFormDoublet"] = new
        {
            invariant = "I(w,phi) = Re tr(A(w)^dag A(w) A(w)^dag gamma(phi)), A = five-form bilinear S+ -> S-, gamma(phi) = vector bilinear S+ -> S-; so(10)-invariant, cubic in the five-form and linear in the 10. K-invariant variants: the third factor A(w) replaced by A(P w) with P the K-equivariant projection on B2 or on B4",
            statement = "the first derivative with respect to the five-form at (v0, doublet value of the 10) is nonzero and points along the (15;2,2) pieces B2+B4: once the 10 has a doublet value, the five-form's own doublet is sourced linearly. The so(10)-invariant quartic sources ONLY the up-type 126-type doublet (its down-type pairing entries vanish exactly); the K-invariant variants, which are allowed once the symmetry is only so(6)+so(4), source both types. Lepton/quark = -3 in every nonzero case.",
            cases = induced,
            consequence = "the five-form must couple to the 16 (matrix F) to give the Majorana-type pairing at all; with H and F both present and these quartics not tuned to zero, two coupling matrices contribute to the Dirac-type sectors without adding any field",
            firstRunNote = "the first execution of this check demanded the ratio -3 in BOTH doublet types for the so(10)-invariant quartic and FAILED (down-type entries are zero). The check was then restated to assert what is computed; the failed expectation is kept as prediction P9 = refuted in part.",
            evidence = "computed",
        };
        rep.Check("induced-five-form-doublet", indOk, "derivative with respect to the five-form at (v0, phi): " + InducedDetail);


        // (c) seesaw-type structure: exact Schur complement identity
        Fr vR = 7, vL = 0;
        var mD = b["neutrinoDirac"];
        var mR = Mx.Scale(vR, f);
        var mL = Mx.Scale(vL, f);
        var mRi = Lx.Inverse(mR);
        var big = Mx.Zero(6); var pm = Mx.Id(6);
        var x21 = Mx.Scale(Q(-1), Mx.Mul(mRi, Mx.T(mD)));
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
        {
            big[i, j] = mL[i, j]; big[i, 3 + j] = mD[i, j]; big[3 + i, j] = mD[j, i]; big[3 + i, 3 + j] = mR[i, j];
            pm[3 + i, j] = x21[i, j];
        }
        var cong = Mx.Mul(Mx.T(pm), Mx.Mul(big, pm));
        var light = Mx.Sub(mL, Mx.Mul(mD, Mx.Mul(mRi, Mx.T(mD))));
        bool schur = true;
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
            schur &= cong[i, j] == light[i, j] && cong[3 + i, 3 + j] == mR[i, j] && cong[i, 3 + j].IsZero && cong[3 + i, j].IsZero;
        bool lightSym = Mx.Eq(light, Mx.T(light));
        SeesawOk = schur && lightSym;
        rep.Check("seesaw-type-structure-of-the-neutral-sector", SeesawOk,
            $"neutral sector in the basis (nu_i, N_i): [[M_L, M_D],[M_D^T, M_R]] with M_D = v_u H + (lepton/quark = {lqU}) a_u F, M_R = v_R F, M_L = v_L F; exact congruence by [[1,0],[-M_R^-1 M_D^T,1]] gives diag(M_L - M_D M_R^-1 M_D^T, M_R) ({schur}), symmetric ({lightSym}); sample rational matrices only, no physical values");

        rep.Tables["structuralConsequences"] = new
        {
            tenOnly = new
            {
                sectorMatrices = "M_u = v_u H, M_nuD = v_u H, M_d = v_d H, M_e = v_d H (H symmetric 3x3, common to all four sectors; equalities up to sector rephasing)",
                realTen = "for a REAL 10 (the draft's one-forms on the real normal fibre) there is one doublet: |v_u| = |v_d|, so all four matrices coincide",
                freeParameters = "after a family rotation H = diag(h1,h2,h3) >= 0: 3 real numbers, plus 2 doublet magnitudes (1 for a real 10); the relative phase does not enter these matrices",
                quantitiesToDescribe = "12 Dirac-type eigenvalues (3 in each of 4 sectors) plus the quark mixing matrix (3 angles, 1 phase) plus lepton mixing",
                relations = "the three eigenvalue ratios are the same in all four sectors; M_d = M_e and M_u = M_nuD eigenvalue by eigenvalue; quark mixing matrix = identity; Dirac-type lepton mixing = identity",
                verdict = "the minimal construction gives NO quark mixing (structural failure of the 10-only coupling)",
            },
            secondIngredient = new
            {
                minimal = "a second fermion-coupled representation containing a doublet: the five-form's (15;2,2) [126-type, symmetric F] or the three-form [120, antisymmetric G]. The five-form is already in the construction and its doublet value is induced (table inducedFiveFormDoublet)",
                withFiveForm = $"M_u = v_u H + a_u F, M_d = v_d H + a_d F, M_e = v_d H + ({lqD}) a_d F, M_nuD = v_u H + ({lqU}) a_u F, M_R = v_R F, M_L = v_L F",
                survivingRelations = "four Dirac-type matrices in the 2-dimensional span of H and F (two matrix relations): M_d - M_e and M_u - M_nuD proportional to F and hence to M_R; 3 M_d + M_e proportional to 3 M_u + M_nuD (both proportional to H)",
                withThreeForm = "two doublets ((1;2,2): lepton/quark = " + LeptonOverQuark["120a/up"] + "; (15;2,2): " + LeptonOverQuark["120b/up"] + "), antisymmetric family matrix: contributes only to mixing-type off-diagonal structure; needs at least two families",
            },
            neutralSector = "light matrix = M_L - M_D M_R^-1 M_D^T with M_D tied to the up-type matrix (M_D = M_u for the 10 alone; M_D = M_u - 4 a_u F with the five-form doublet) and M_R = v_R F from the five-form vacuum v0",
            evidence = "computed (tensor-level sector matrices, exact rational sample matrices) and proved (simultaneous diagonalisation)",
        };
    }

    // ---------------------------------------------------------------- Part 5
    public static bool MediatorsOk;
    public static readonly List<string> BaryonViolatingMediators = new();
    public static readonly List<string> SafeTriplets = new();

    private static HashSet<(Fr b, Fr l)> BilinearCharges(Gi[,] m)
    {
        var s = new HashSet<(Fr, Fr)>();
        for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++)
            if (!m[i, j].IsZero) s.Add((Cl.States[i].B + Cl.States[j].B, Cl.States[i].L + Cl.States[j].L));
        return s;
    }

    private static HashSet<(Fr b, Fr l)> CurrentCharges(Gi[,] m)
    {
        var s = new HashSet<(Fr, Fr)>();
        for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++)
            if (!m[i, j].IsZero) s.Add((Cl.States[i].B - Cl.States[j].B, Cl.States[i].L - Cl.States[j].L));
        return s;
    }

    private static string Show(HashSet<(Fr b, Fr l)> s) => s.Count == 0 ? "none" : string.Join(" ", s.OrderBy(x => x.b.ToString()).Select(x => $"(B={x.b},L={x.l})"));

    public static void Part5(Report rep)
    {
        // ---- vector fields: broken generators
        var vrows = new List<object>();
        bool vectorsSafe = true;
        void Vector(string name, int symA, int symB, string charges)
        {
            // root generator ~ gamma(sym A) gamma(sym B); conjugate root: conjugate symbols
            var plus = Cl.EvenBlock(Cx.ToReal((1 << symA) | (1 << symB)));
            var minus = Cl.EvenBlock(Cx.ToReal((1 << (symA ^ 1)) | (1 << (symB ^ 1))));
            var sp = CurrentCharges(plus); var sm = CurrentCharges(minus);
            var four = sp.SelectMany(x => sm.Select(y => (b: x.b + y.b, l: x.l + y.l))).ToHashSet();
            bool safe = four.All(x => x.b.IsZero && x.l.IsZero) && sp.Count > 0;
            vectorsSafe &= safe;
            vrows.Add(new { field = name, charges, currentCarries = Show(sp), conjugateCurrentCarries = Show(sm), singleExchangeDeltaBDeltaL = Show(four), baryonNumberViolating = !safe });
        }
        for (int i = 0; i < 3; i++)
            for (int j = i + 1; j < 3; j++)
                Vector($"su(4)/su(3)xu(1) colour triplet, root e{i}+e{j}", 2 * i, 2 * j, "colour (anti)triplet, T3L = 0, |Y| = 2/3, |B-L| = 4/3");
        Vector("su(2)_R charged pair, root e3-e4", 6, 9, "colour singlet, T3L = 0, |Y| = 1, B-L = 0");

        // ---- scalar colour triplets: highest-weight vectors of h-irreducibles (3 or 3bar) in every piece of degree 1, 3, 5
        var srows = new List<object>();
        var raising = new[] { Cx.E(0, 1), Cx.E(1, 2), Cx.E(0, 2), Cx.TLPlus };
        int count = 0;
        var summary = new SortedDictionary<string, (int total, int viol)>();
        foreach (int k in new[] { 1, 3, 5 })
            for (int p = 0; p <= Math.Min(k, 6); p++)
            {
                int q = k - p;
                if (q > 4) continue;
                var byWeight = Cx.Monomials(p, q).GroupBy(m => string.Join(",", Cx.Weight(m)));
                foreach (var grp in byWeight)
                {
                    var w = Cx.Weight(grp.First());
                    int a = w[0] - w[1], b = w[1] - w[2];
                    if (!((a == 1 && b == 0) || (a == 0 && b == 1)) || w[3] + w[4] < 0) continue;
                    var sols = Cx.Annihilated(grp.ToList(), raising);
                    foreach (var sol in sols)
                    {
                        count++;
                        var real = Cx.ToReal(sol);
                        var s1 = BilinearCharges(Cl.PairBlock(real));
                        var s2 = BilinearCharges(Cl.PairBlock(Cx.Conj(real)));
                        var four = s1.SelectMany(x => s2.Select(y => (b: x.b + y.b, l: x.l + y.l))).ToHashSet();
                        bool viol = four.Any(x => !x.b.IsZero);
                        bool bothInOne = s1.Select(x => x.b).Distinct().Count() > 1 || s2.Select(x => x.b).Distinct().Count() > 1;
                        Fr y = Q(-(w[0] + w[1] + w[2]), 3) + Q(w[3] - w[4], 2);
                        string irrep = $"({(a == 1 ? "3" : "3bar")},{w[3] + w[4] + 1},{y})";
                        string piece = $"Lambda^{k}: {PieceName[(p, q)]}";
                        string key = $"{piece} {irrep}";
                        var old = summary.GetValueOrDefault(key);
                        summary[key] = (old.total + 1, old.viol + (viol ? 1 : 0));
                        srows.Add(new
                        {
                            piece, irrep, bMinusL = Q(-2 * (w[0] + w[1] + w[2]), 3).ToString(),
                            couplesToBilinears = Show(s1), conjugateComponentCouplesTo = Show(s2),
                            singleExchangeDeltaBDeltaL = Show(four), baryonNumberViolating = viol,
                            diquarkAndLeptoquarkInOneVertex = bothInOne,
                        });
                    }
                }
            }
        foreach (var (key, (total, viol)) in summary)
        {
            if (viol > 0) BaryonViolatingMediators.Add($"{key} [{viol} of {total}]");
            else SafeTriplets.Add($"{key} [{total}]");
        }
        // the triplets of the 10 must be among the violators; the (15;2,2) triplets must be safe by B-L
        bool tenViol = summary.Any(kv => kv.Key.StartsWith("Lambda^1") && kv.Value.viol == kv.Value.total && kv.Value.total > 0);
        MediatorsOk = vectorsSafe && tenViol && count > 0;
        rep.Tables["mediators"] = new
        {
            criterion = "B and L are assigned to the 16 states by sector (Q: B = 1/3; u^c, d^c: B = -1/3; L-doublet: L = 1; e^c, N: L = -1). For a scalar component T with vertex set S(T) (the (B,L) of the fermion pairs it couples to) and conjugate component with set S(T*), single exchange through the T T* propagator gives four-fermion terms with (Delta B, Delta L) in S(T) + S(T*). For a vector field the same with current charges. For five-forms only the duality half that couples to the 16 enters.",
            vectorFields = vrows,
            scalarColourTriplets = srows,
            baryonNumberViolating = BaryonViolatingMediators,
            notViolating = SafeTriplets,
            note = "fields with equal h-quantum numbers in different pieces mix after the five-form vacuum; the per-piece verdict is for the unmixed highest-weight vector. A |Delta B| = 1 entry is a structural constraint (these components must be heavy or their couplings absent), not a rate.",
            evidence = "computed",
        };
        rep.Check("mediators-of-baryon-number-violation", MediatorsOk,
            $"vector fields (3 colour-triplet roots of su(4), 1 charged root of su(2)_R): each current carries a single (Delta B, Delta L) and single exchange gives only (0,0) ({vectorsSafe}): no Delta B = 1 four-fermion term from the broken vector fields. Scalar colour-triplet h-irreducibles examined: {count}. Violating (couple to both quark-quark and quark-lepton pairs across T and T*): {string.Join("; ", BaryonViolatingMediators)}. Not violating: {string.Join("; ", SafeTriplets)}");
    }
}
