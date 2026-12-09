using Phase633;
using Phase639;

namespace Phase643;

/// <summary>Part 2b: explicit quartic potential for (five-form, one or two real 10s) and exact Hessian at the electroweak vacuum.</summary>
public static partial class Study
{
    public static int SN, SNb;                 // 32-dim state indices of the singlet N and its weight-conjugate
    public static Gi CEntry;                   // A(v0)[Nbar, N]
    public static Fr[,] H641 = new Fr[0, 0];
    public static Fr[] Phi1 = Array.Empty<Fr>(), Phi2 = Array.Empty<Fr>();
    public static readonly Dictionary<string, (int pos, int neg, int zero)> Inertias = new();
    public static bool VacuumOk;

    private static int ReConjProd(int p, int q) => ((q - p) & 3) switch { 0 => 1, 2 => -1, _ => 0 };

    public static void Part2b(Report rep)
    {
        SN = Cl.States[Cl.StateIndex("N")].State;
        SNb = 31 ^ SN;
        var v0g = new Gi[1024];
        for (int i = 0; i < 252; i++) v0g[Rf.Masks5[i]] = new Gi((long)V0[i].N, 0);
        var a0 = Cl.Dense(v0g);
        int nzPlus = 0, nzAll = 0;
        for (int r = 0; r < 32; r++) for (int c = 0; c < 32; c++) if (!a0[r, c].IsZero) { nzAll++; if (Cl.PlusIndex[c] >= 0) nzPlus++; }
        CEntry = a0[SNb, SN];
        long c2 = Cl.Abs2(CEntry);
        bool rankOne = nzPlus == 1 && nzAll == 2 && c2 == 256;

        // column N and row Nbar of each Gamma_I
        var rI = new int[252]; var pI = new int[252]; var sI = new int[252]; var qI = new int[252];
        var x = new Gi[252];
        for (int i = 0; i < 252; i++)
        {
            var m = Cl.GammaMask[Rf.Masks5[i]];
            rI[i] = m.Row[SN]; pI[i] = m.Ph[SN];
            var t = m.T();
            sI[i] = t.Row[SNb]; qI[i] = t.Ph[SNb];
            x[i] = rI[i] == SNb ? Cl.IPow(pI[i]) : Gi.Zero;
        }
        var cbar2 = new Gi(CEntry.Re, -CEntry.Im) * new Gi(CEntry.Re, -CEntry.Im);
        var hessF = Mx.Zero(252);
        var gradF = Rf.Zero(252);
        for (int i = 0; i < 252; i++)
        {
            gradF[i] = Q(4 * c2 * (new Gi(x[i].Re, -x[i].Im) * CEntry).Re);
            for (int j = 0; j < 252; j++)
            {
                long v = 0;
                if (rI[i] == rI[j]) v += 4 * c2 * ReConjProd(pI[i], pI[j]);
                if (sI[i] == sI[j]) v += 4 * c2 * ReConjProd(qI[i], qI[j]);
                v += 4 * (cbar2 * x[i] * x[j]).Re;
                hessF[i, j] = Q(v);
            }
        }
        // projector on W = Lambda^3(R^6) (x) span(e67 - e89, e68 + e79, e69 - e78)
        var pW = Mx.Zero(252);
        var asd = new[] { ((6, 7), (8, 9), -1), ((6, 8), (7, 9), 1), ((6, 9), (7, 8), -1) };
        for (int t = 0; t < 64; t++)
        {
            if (System.Numerics.BitOperations.PopCount((uint)t) != 3) continue;
            foreach (var ((a, b), (c, d), s) in asd)
            {
                int i1 = Rf.Index5[t | (1 << a) | (1 << b)], i2 = Rf.Index5[t | (1 << c) | (1 << d)];
                pW[i1, i1] += Q(1, 2); pW[i2, i2] += Q(1, 2); pW[i1, i2] += Q(s, 2); pW[i2, i1] += Q(s, 2);
            }
        }
        bool inW = Rf.MatVec(pW, V0).SequenceEqual(V0);

        // phase641 potential V = -mu2 q + l1 q^2 - l2 F16/256 + m2 (q - q_W) at mu2 = 32, l1 = 2, l2 = 1, m2 = 64
        Fr mu2 = 32, l1 = 2, l2 = 1, m2 = 64, q0 = 16;
        var pv = Rf.MatVec(pW, V0);
        bool critical = true;
        for (int i = 0; i < 252; i++)
            critical &= (Q(-2) * mu2 * V0[i] + Q(4) * l1 * q0 * V0[i] - l2 / Q(256) * gradF[i] + Q(2) * m2 * (V0[i] - pv[i])).IsZero;
        H641 = Mx.Zero(252);
        for (int i = 0; i < 252; i++)
            for (int j = 0; j < 252; j++)
            {
                var v = Q(8) * l1 * V0[i] * V0[j] - l2 / Q(256) * hessF[i, j] - Q(2) * m2 * pW[i, j];
                if (i == j) v += Q(-2) * mu2 + Q(4) * l1 * q0 + Q(2) * m2;
                H641[i, j] = v;
            }
        var in641 = Rf.Inertia(H641);
        var orbit5 = KBasis.Select(g => Rf.Act5(g, V0)).ToList();
        bool kills = orbit5.All(o => Rf.MatVec(H641, o).All(z => z.IsZero));
        int orbRank = Mx.Rank(orbit5);
        var radial = Lx.Dot(V0, Rf.MatVec(H641, V0)) / q0;
        Inertias["phase641"] = in641;
        bool ctl = rankOne && inW && critical && in641 == (243, 0, 9) && kills && orbRank == 9 && radial == Q(128);
        rep.Check("control-phase641-hessian-reproduced", ctl,
            $"A(v0) on S+ has one nonzero entry [Nbar,N] = {Cl.Str(CEntry)} with |c|^2 = {c2} ({rankOne}); v0 lies in W ({inW}); for V = -mu2 q + l1 q^2 - l2 F16/256 + m2 (q - q_W) at (32, 2, 1, 64) the gradient at v0 vanishes ({critical}); the 252x252 Hessian, rebuilt here from the closed form of the second derivative of tr((A^dag A)^2) at a rank-one point, has inertia {Lx.I3(in641)} (phase641: (243,0,9)), annihilates the {orbRank} orbit directions ({kills}), radial curvature {radial} (phase641: 128)");

        Phi1 = Vec((8, 2));
        Phi2 = Vec((8, 1), (9, 1));
        var rows = new List<object>();
        bool ok = true;

        void Run(string id, int nPhi, Fr tau, (int, int, int) expect, (int, int, int) expectBlock, string note)
        {
            Fr lam = 1, kappa = Q(1, 2), m6 = 1;
            int n = 252 + 10 * nPhi;
            var h = Mx.Zero(n);
            for (int i = 0; i < 252; i++) for (int j = 0; j < 252; j++) h[i, j] = H641[i, j];
            var phis = nPhi == 1 ? new[] { Phi1 } : new[] { Phi1, Phi2 };
            Fr[] Embed(int slot, Fr[] v) { var r = Rf.Zero(n); for (int a = 0; a < 10; a++) r[252 + 10 * slot + a] = v[a]; return r; }
            void AddOuter(Fr c, Fr[] u, Fr[] v)
            {
                for (int i = 0; i < n; i++)
                {
                    if (u[i].IsZero) continue;
                    for (int j = 0; j < n; j++) if (!v[j].IsZero) h[i, j] += c * u[i] * v[j];
                }
            }
            for (int s = 0; s < nPhi; s++) for (int a = 0; a < 6; a++) h[252 + 10 * s + a, 252 + 10 * s + a] += Q(2) * m6;
            var g = phis.Select((p, s) => Embed(s, p.Select(z => Q(2) * z).ToArray())).ToList();
            foreach (var gi in g) AddOuter(Q(2) * lam, gi, gi);
            if (nPhi == 2)
            {
                var g3 = Embed(0, Phi2);
                var e = Embed(1, Phi1);
                for (int i = 0; i < n; i++) g3[i] += e[i];
                AddOuter(Q(4) * lam, g3, g3);
            }
            var gq = Rf.Zero(n);
            for (int i = 0; i < 252; i++) gq[i] = Q(2) * V0[i];
            var gs = Rf.Zero(n);
            foreach (var gi in g) for (int i = 0; i < n; i++) gs[i] += gi[i];
            AddOuter(kappa, gq, gs);
            AddOuter(kappa, gs, gq);
            bool gZero = true;
            if (nPhi == 2 && !tau.IsZero)
            {
                var v0d = Rf.FromVec5(V0);
                gZero = Rf.Contract(Phi1, Rf.Contract(Phi2, v0d)).Count == 0;
                var cols = new Dictionary<int, Fr>[n];
                var c2v = Rf.Contract(Phi2, v0d);
                for (int i = 0; i < 252; i++)
                    cols[i] = Rf.Contract(Phi1, Rf.Contract(Phi2, new Dictionary<int, Fr> { [Rf.Masks5[i]] = Fr.One }));
                for (int a = 0; a < 10; a++)
                {
                    var ea = Rf.Zero(10); ea[a] = Fr.One;
                    cols[252 + a] = Rf.Contract(ea, c2v);
                    cols[262 + a] = Rf.Contract(Phi1, Rf.Contract(ea, v0d));
                }
                var nzc = Enumerable.Range(0, n).Where(i => cols[i].Count > 0).ToArray();
                foreach (int i in nzc) foreach (int j in nzc) h[i, j] += Q(2) * tau * Rf.Dot(cols[i], cols[j]);
            }
            bool sym = true;
            for (int i = 0; i < n && sym; i++) for (int j = 0; j < i; j++) if (h[i, j] != h[j, i]) { sym = false; break; }
            var orbit = KBasis.Select(k =>
            {
                var r = Rf.Zero(n);
                var w = Rf.Act5(k, V0);
                for (int i = 0; i < 252; i++) r[i] = w[i];
                for (int s = 0; s < nPhi; s++) { var pv2 = Rf.MatVec(k, phis[s]); for (int a = 0; a < 10; a++) r[252 + 10 * s + a] = pv2[a]; }
                return r;
            }).ToList();
            int rank = Mx.Rank(orbit);
            bool annih = orbit.All(o => Rf.MatVec(h, o).All(z => z.IsZero));
            var inertia = Rf.Inertia(h);
            var idx = Enumerable.Range(0, nPhi).SelectMany(s => Enumerable.Range(6, 4).Select(a => 252 + 10 * s + a)).ToArray();
            var blk = Mx.Zero(idx.Length);
            for (int i = 0; i < idx.Length; i++) for (int j = 0; j < idx.Length; j++) blk[i, j] = h[idx[i], idx[j]];
            var bi = Rf.Inertia(blk);
            Inertias[id] = inertia;
            bool good = sym && gZero && rank == 12 && annih && inertia == expect && bi == expectBlock;
            ok &= good;
            rows.Add(new
            {
                caseId = id, fields = nPhi == 1 ? "five-form + one real 10" : "five-form + two real 10s (complex 10)", dimension = n, tau = tau.ToString(),
                hessianInertia = Lx.I3(inertia), expectedInertia = Lx.I3(expect), orbitRank = rank, hessianAnnihilatesOrbit = annih,
                kernelIsExactlyTheOrbit = annih && inertia.zero == rank,
                bidoubletBlockInertia = Lx.I3(bi), physicalScalarsInBidoublet = bi.pos, asPredicted = good, note,
            });
        }

        Run("real-10", 1, Fr.Zero, (250, 0, 12), (1, 0, 3), "one doublet: 4 real - 3 absorbed = 1 physical scalar; strict local minimum modulo symmetry");
        Run("complex-10-tau-positive", 2, Fr.One, (260, 0, 12), (5, 0, 3), "two doublets: 8 real - 3 absorbed = 5 physical scalars (1 + 4); strict local minimum modulo symmetry");
        Run("complex-10-tau-zero", 2, Fr.Zero, (258, 0, 14), (3, 0, 5), "without the alignment coupling two charged directions are flat and are not orbit directions: alignment undetermined at this order");
        Run("complex-10-tau-negative", 2, Q(-1, 64), (258, 2, 12), (3, 2, 3), "negative alignment coupling: the charge-preserving vacuum is a saddle (two charged directions negative)");
        VacuumOk = ok;
        rep.Tables["electroweakVacuumPotential"] = new
        {
            potential = "V = V641(w) + m6 sum_i |phi_i restricted to R^6|^2 + lam [ (|phi1|^2 - a0)^2 + (|phi2|^2 - b0)^2 + 2 (phi1.phi2 - c0)^2 ] + kappa (q(w) - 16)(|phi1|^2 + |phi2|^2 - a0 - b0) + tau |i_phi1 i_phi2 w|^2; all terms K-invariant polynomials of degree <= 4",
            couplingPoint = "V641: mu2 = 32, l1 = 2, l2 = 1, m2 = 64 (phase641 point); m6 = 1, lam = 1, kappa = 1/2, tau as listed; vacuum w = v0, phi1 = 2 e8, phi2 = e8 + e9 (a0 = 4, b0 = 2, c0 = 2); real-10 case: phi2 absent",
            doubletAmplitudes = "Phi = phi1 + i phi2 = ((3+i)/2) z4 + ((1+i)/2) zbar4: the Y = -1/2 and Y = +1/2 neutral amplitudes have different magnitudes and a relative phase",
            cases = rows,
            scope = "the family contains only norm-type couplings between the five-form and the 10 plus the alignment invariant G; other mixed quartics (for example the one of check 'induced-five-form-doublet') displace the vacuum inside the su(3)+u(1)_em-fixed subspace. A strict minimum modulo symmetry persists, with conjugate stabiliser, under any small K-invariant perturbation (recalled: stability of nondegenerate critical orbits), so the conclusion holds on an open coupling region; that region is not mapped.",
            evidence = "computed (exact rational Hessians and inertia)",
        };
        rep.Check("electroweak-vacuum-is-a-strict-local-minimum-modulo-symmetry", ok,
            "exact Hessian inertia at the charge-preserving vacuum (v0; doublet values) for an explicit rational coupling point: " +
            string.Join("; ", Inertias.Where(kv => kv.Key != "phase641").Select(kv => $"{kv.Key} {Lx.I3(kv.Value)}")) +
            ". With one real 10: kernel = the 12 orbit directions of k -> su(3)+u(1)_em (9 from the five-form stage, 3 from su(2)_L+u(1)_Y -> u(1)_em), 1 physical scalar in the bidoublet. With a complex 10 and positive alignment coupling: kernel again exactly the 12 orbit directions, 5 physical scalars in the two doublets. With zero alignment coupling: two extra flat charged directions; with negative: two negative directions (charge-breaking preferred)");
    }
}
