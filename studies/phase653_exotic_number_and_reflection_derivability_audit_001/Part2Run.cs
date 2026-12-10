using Phase633;
using Phase635;

namespace Phase653;

public static class Part2
{
    public static readonly long[][] Nulls = { new long[] { 3, 1, 2, 2 }, new long[] { 7, 2, 3, 6 }, new long[] { 9, 4, 1, 8 } };
    public static readonly long[] Generic = { 2, 1, 3, 5 };

    private static string Same(IEnumerable<Inertia> xs) { var d = xs.Select(x => x.ToString()).Distinct().ToList(); return d.Count == 1 ? d[0] : string.Join(" | ", d); }

    public static void Run(Log log, RealModel m, KineticModel km)
    {
        var tangentComps = m.Tangent.Select(a => a + 1).ToArray();
        var normalComps = m.Normal.Select(a => a + 1).ToArray();
        var actT = km.ActiveComps(tangentComps);
        Func<int, Probe> zeta = km.Z;

        // ---------------------------------------------------------------- controls
        var dirac = Nulls.Select(p => km.Analyse(q => { var f = new Form(); km.AddDirac(f, km.Nu, q, 1); return f; }, p, Generic, km.ActiveComps(0))).ToList();
        var rs = Nulls.Select(p => km.Analyse(q => { var f = new Form(); km.AddVectorSpinor(f, zeta, q, -1, 2, -1); return f; }, p, Generic, actT)).ToList();
        // gauge invariance of the Rarita-Schwinger member: K(p) (p_mu eps) = 0 identically, checked on all 64 eps at 2 momenta
        bool rsGauge = true;
        foreach (var p in new[] { Generic, Nulls[0] })
        {
            var f = new Form(); km.AddVectorSpinor(f, zeta, p, 1, -2, 1);
            for (int s = 0; s < 128; s++)
            {
                if (m.Even(s)) continue;
                var u = RealModel.Zero();
                for (int i = 0; i < 4; i++) u[m.Tangent[i] + 1][s] = p[i];
                rsGauge &= RealModel.IsZero(f.Apply(u));
            }
        }
        bool okCtl = dirac.All(x => x is { Pos: 32, Neg: 0, Zero: 0, GaugeGeneric: 0 }) && rs.All(x => x is { Pos: 32, Neg: 0, Zero: 64, GaugeGeneric: 64 }) && rsGauge;
        var rsPlus = Nulls.Select(p => km.Analyse(q => { var f = new Form(); km.AddVectorSpinor(f, zeta, q, 1, -2, 1); return f; }, p, Generic, actT)).ToList();
        log.Check("control-dirac-and-rarita-schwinger-residues", "control", okCtl,
            $"through the kinetic-inertia code at 3 rational null momenta (3;1,2,2), (7;2,3,6), (9;4,1,8): a 64-component real spinor with beta p-slash: residue inertia {Same(dirac)} (one-signed, 32 modes); the 4D Rarita-Schwinger operator on zeta_mu (256 components), written -zeta_mu^T beta gamma^(mu nu rho) p_nu zeta_rho: {Same(rs)} = 32 one-signed helicity-3/2 modes and 64 zeros equal to the gauge kernel at generic momentum (with the opposite overall sign: {Same(rsPlus)}; the minus sign is the one that agrees with a Dirac field, because the Lorentz metric gives the spatial components a minus sign); delta zeta_mu = p_mu eps annihilated exactly for all 64 eps ({rsGauge})");
        log.Predict("P5", "Dirac (32,0,0); Rarita-Schwinger gauge kernel 64 and residue (32,0,64)", okCtl ? "held" : "refuted", $"Dirac {Same(dirac)}; Rarita-Schwinger {Same(rs)}");

        // ---------------------------------------------------------------- Q alone
        var f0 = new Form(); km.AddVectorSpinor(f0, zeta, new long[] { 1, 0, 0, 0 }, -1, 0, 0);
        var unitT = new List<long[][]>();
        foreach (int a in m.Tangent) for (int s = 0; s < 128; s++) if (!m.Even(s)) { var u = RealModel.Zero(); u[a + 1][s] = 1; unitT.Add(u); }
        var qSpan = unitT.Select(m.EQ4).ToList();
        var qIn = km.TimeDensityOn(f0, qSpan);
        var tSpan = Enumerable.Range(0, 128).Where(m.Even).Select(s => { var chi = new long[128]; chi[s] = 1; return m.Embed(chi, m.Tangent); }).ToList();
        var tIn = km.TimeDensityOn(f0, tSpan);
        // the member (x, y) = (-1/2, 3/8) acts on Q alone: it annihilates every T vector
        bool qOnly = true;
        { var f = new Form(); km.AddVectorSpinor(f, zeta, Generic, -8, 8, -3); foreach (var u in tSpan) qOnly &= RealModel.IsZero(f.Apply(u)); }
        var qOnlyIn = Nulls.Select(p => km.Analyse(q => { var f = new Form(); km.AddVectorSpinor(f, zeta, q, -8, 8, -3); return f; }, p, Generic, actT)).ToList();
        bool okQ = qIn == (128, 64, 0) && tIn == (64, 0, 0) && qOnly && qOnlyIn.All(x => !x.Healthy && x is { Pos: 32, Neg: 0, Zero: 96, GaugeGeneric: 64 });
        log.Check("spin-three-half-sector-alone-is-indefinite", "computed", okQ,
            $"time density of -zeta_mu^T beta p-slash zeta^mu (sign with spin 3/2 positive) restricted to the gamma-traceless subspace Q (192 real components): inertia ({qIn.Item1},{qIn.Item2},{qIn.Item3}); on the trace subspace T (64): ({tIn.Item1},{tIn.Item2},{tIn.Item3}). The member (x, y) = (-1/2, 3/8) annihilates all 64 T vectors ({qOnly}): it is the kinetic operator of Q alone, with the algebraic shift symmetry zeta_mu -> zeta_mu + gamma_mu eps; its residues at the 3 null momenta: {Same(qOnlyIn)}: 32 one-signed modes, and 96 zeros of which only 64 are the (trivial) shift kernel - 32 zero-norm on-shell solutions beyond the gauge kernel, i.e. non-simple roots (Jordan pairs of indefinite signature, matching the 64 negative directions of the time density over both signs of the frequency). By Schur (Q is one irreducible (1,1/2) multiplet per K-irreducible: recalled) every invariant first-order form on Q alone is a multiple of this one per K-block, so no kinetic operator acting on Q alone is healthy (its helicity-1/2 components are dipole-type)");
        log.Predict("P6", "Q alone: time density inertia (128,64,0); no healthy operator on Q alone", okQ ? "held (the unhealthiness is non-simple roots, not wrong-sign residues)" : "refuted", $"({qIn.Item1},{qIn.Item2},{qIn.Item3}); Q-only member {Same(qOnlyIn)}");

        // ---------------------------------------------------------------- two-parameter family on zeta_mu
        // q = zeta p-slash zeta + x (p.zeta gamma.zeta + transposed) + y gamma.zeta p-slash gamma.zeta, coefficients over 8
        var xs = new (long Num, string Name)[] { (-16, "-2"), (-8, "-1"), (-4, "-1/2"), (0, "0"), (8, "1") };
        var gridRows = new List<Dictionary<string, object>>();
        bool gridOk = true; int healthyOn = 0, healthyOff = 0, onCurve = 0, offCurve = 0;
        foreach (var (x8, xn) in xs)
        {
            // curve: y = (3x^2 + 2x + 1)/2 ; with x = x8/8: 8y = (3 x8^2/64 + 2 x8/8 + 1) * 4 = 3 x8^2/16 + x8 + 4
            long yc8 = 3 * x8 * x8 / 16 + x8 + 4;
            foreach (long y8 in new[] { yc8, yc8 + 8, yc8 - 8, 0L }.Distinct())
            {
                var res = Nulls.Select(p => km.Analyse(q => { var f = new Form(); km.AddVectorSpinor(f, zeta, q, 8, 2 * x8, y8); return f; }, p, Generic, actT)).ToList();
                bool on = y8 == yc8, healthy = res.All(r => r.Healthy) && res.All(r => r.Pos + r.Neg == 32 && r.GaugeGeneric == 64);
                bool shiftOnly = x8 == -4 && on;
                if (on) onCurve++; else offCurve++;
                if (healthy && on) healthyOn++;
                if (healthy && !on) healthyOff++;
                gridOk &= on ? (shiftOnly ? !healthy : healthy) : !healthy;
                gridRows.Add(new Dictionary<string, object>
                {
                    ["x"] = xn, ["y"] = Fr.Of(y8, 8).ToString(), ["onGaugeCurve"] = on, ["residueInertia_pos_neg_zero"] = res.Select(r => $"({r.Pos},{r.Neg},{r.Zero})").ToArray(),
                    ["gaugeKernelAtGenericMomentum"] = res[0].GaugeGeneric, ["healthy"] = healthy,
                    ["note"] = shiftOnly ? "operator of Q alone (algebraic shift symmetry removes T): wrong-sign modes" : on ? "Rarita-Schwinger after zeta_mu -> zeta_mu + a gamma_mu gamma.zeta: T is pure gauge" : "no fermionic gauge invariance",
                });
            }
        }
        log.Tables["vectorSpinorKineticFamily"] = new Dictionary<string, object>
        {
            ["family"] = "q = zeta_mu^T beta p-slash zeta^mu + x (p.zeta^T beta gamma.zeta + transposed) + y (gamma.zeta)^T beta p-slash (gamma.zeta); Rarita-Schwinger is (x, y) = (-1, 1); the gauge curve is y = (3 x^2 + 2 x + 1)/2",
            ["criterion"] = "healthy = residue form one-signed on the on-shell space at each of 3 rational null momenta and its zeros equal to the gauge kernel at generic momentum",
            ["rows"] = gridRows,
        };
        log.Check("vector-spinor-family-healthy-only-with-gauge-invariance", "computed", gridOk && healthyOff == 0,
            $"{onCurve + offCurve} members at 3 null momenta each: on the gauge curve {healthyOn} of {onCurve} are healthy (the exception is x = -1/2, the Q-only operator); off the curve {healthyOff} of {offCurve} are healthy. Healthy propagation of the spin-3/2 part requires the fermionic gauge invariance, and that invariance makes the trace combination pure gauge: in every healthy member exactly 32 modes (helicity 3/2) propagate out of the 256 components, none of them in T");
        log.Predict("P7", "healthy exactly on the curve y = (3x^2+2x+1)/2 with x != -1/2", gridOk && healthyOff == 0 ? "held" : "refuted in part", $"on curve healthy {healthyOn}/{onCurve}, off curve healthy {healthyOff}/{offCurve}");

        // ---------------------------------------------------------------- full members on all 960 components
        Probe tauT = km.TraceOf(m.Tangent), tr6 = km.TraceOf(m.Normal6), tr4 = km.TraceOf(m.Normal4);
        Probe tauZf = Probe.Sum(tr6.Scale(2), tr4.Scale(-3));
        Func<int, Probe> psiNu = a => Probe.Sum(km.Z(a).Scale(4), tauT.Left(m.G[a], -1), km.Nu.Left(m.G[a], 1));
        Func<int, Probe> psiZf = a => Probe.Sum(km.Z(a).Scale(4), tauT.Left(m.G[a], -1), tauZf.Left(m.G[a], 1));
        void NormalDirac(Form f, long[] p, long c6, long c4)
        {
            foreach (int a in m.Normal6) km.AddDirac(f, km.Z(a), p, c6);
            foreach (int a in m.Normal4) km.AddDirac(f, km.Z(a), p, c4);
        }
        var members = new (string Id, string Label, Func<long[], Form> Build)[]
        {
            ("M-dirac", "Dirac-type term on every component (nu, zeta_mu with the Lorentz metric, zeta_n with the dressed positive metric): three would-be families", p =>
                { var f = new Form(); km.AddDirac(f, km.Nu, p, 1); km.AddVectorSpinor(f, zeta, p, -1, 0, 0); NormalDirac(f, p, 1, 1); return f; }),
            ("M-std", "Dirac(nu) + Rarita-Schwinger(zeta_mu) + Dirac(zeta_n, dressed positive metric)", p =>
                { var f = new Form(); km.AddDirac(f, km.Nu, p, 1); km.AddVectorSpinor(f, zeta, p, -1, 2, -1); NormalDirac(f, p, 1, 1); return f; }),
            ("M-inv-metric", "as M-std with the invariant (6,4) metric on the normal index instead of the dressed one", p =>
                { var f = new Form(); km.AddDirac(f, km.Nu, p, 1); km.AddVectorSpinor(f, zeta, p, -1, 2, -1); NormalDirac(f, p, 1, -1); return f; }),
            ("M-nu-comp", "Rarita-Schwinger on psi_mu = (traceless part of zeta_mu) + gamma_mu nu, Dirac on the trace T and on zeta_n: nu is the compensator", p =>
                { var f = new Form(); km.AddVectorSpinor(f, psiNu, p, -1, 2, -1); km.AddDirac(f, tauT, p, 1); NormalDirac(f, p, 1, 1); return f; }),
            ("M-zf-comp", "Rarita-Schwinger on psi_mu = (traceless part of zeta_mu) + gamma_mu chi_Z, chi_Z the family-like K-submultiplet of Z; Dirac on nu, T and on the rest of zeta_n", p =>
                { var f = new Form(); km.AddVectorSpinor(f, psiZf, p, -1, 2, -1); km.AddDirac(f, km.Nu, p, 1); km.AddDirac(f, tauT, p, 1); NormalDirac(f, p, 60, 60); km.AddDirac(f, tauZf, p, -1); return f; }),
            ("M-exotic-number", "exotic number of phase649 imposed (Q charged): Dirac(nu) + Dirac(T) + the operator of Q alone + Dirac(zeta_n)", p =>
                { var f = new Form(); km.AddDirac(f, km.Nu, p, 1); km.AddDirac(f, tauT, p, 1); km.AddVectorSpinor(f, zeta, p, -8, 8, -3); NormalDirac(f, p, 1, 1); return f; }),
        };
        // sector vectors for the conservation tests
        var evenStates = Enumerable.Range(0, 128).Where(m.Even).ToArray();
        var famVecs = new List<long[][]>();
        foreach (int s in evenStates)
        {
            var chi = new long[128]; chi[s] = 1;
            var nu = RealModel.Zero(); nu[0][s] = 1;
            famVecs.Add(nu); famVecs.Add(m.Embed(chi, m.Tangent)); famVecs.Add(m.Embed(chi, m.Normal));
        }
        long[][] CompNu(long[][] v) { var r = RealModel.Lin(1, v, 0, v); r[0] = new long[128]; return r; }
        long[][] CompT(long[][] v) => RealModel.Lin(4, v, -1, m.Embed(m.Trace(v, m.Tangent), m.Tangent));
        long[][] CompN(long[][] v) => RealModel.Lin(10, v, -1, m.Embed(m.Trace(v, m.Normal), m.Normal));
        long[][] CompZ(long[][] v) => RealModel.Lin(10, v, -1, m.EZ10(v));
        long[][] CompQ(long[][] v) => RealModel.Lin(4, v, -1, m.EQ4(v));
        // spanning vectors of the whole field space, and the exotic-number generators X = J x (projector combination)
        var unitAll = new List<long[][]>();
        for (int c = 0; c < 15; c++) for (int s = 0; s < 128; s++) if (m.Even(s) == (c == 0)) { var u = RealModel.Zero(); u[c][s] = 1; unitAll.Add(u); }
        long[][] ApplyJ(long[][] v) { var r = RealModel.Zero(); for (int c = 0; c < 15; c++) r[c] = RealModel.Apply(m.J, v[c]); return r; }
        var gens = new (string Id, Func<long[][], long[][]> P)[]
        {
            ("exoticNumber_Z+1_Q+1", v => m.E40(v)),
            ("zNumber_Z+1_Q0", v => m.EZ10(v)),
            ("modifiedNumber_Z+1_Q-1", v => RealModel.Lin(4, m.EZ10(v), -10, m.EQ4(v))),
        };
        var rows = new List<Dictionary<string, object>>();
        var byId = new Dictionary<string, (List<Inertia> In, bool E, bool EZ, int[] Pure, Dictionary<string, bool> U1)>();
        foreach (var (id, label, build) in members)
        {
            var kern = new List<long[][]>[KineticModel.Blocks];
            var res = new List<Inertia>();
            for (int i = 0; i < Nulls.Length; i++) res.Add(km.Analyse(build, Nulls[i], Generic, null, i == 0 ? kern : null));
            var fg = build(Generic);
            // parities: the cross blocks between the even and the odd sectors vanish
            bool consE = famVecs.All(u => RealModel.IsZero(m.E40(fg.Apply(u))));
            bool consEZ = famVecs.All(u => RealModel.IsZero(m.EZ10(fg.Apply(u)))) && qSpan.All(u => RealModel.IsZero(m.EZ10(fg.Apply(u))));
            // U(1): K commutes with X = J P (X^T K + K X = [K, J P] because J^T = -J, P^T = P, [J, P] = 0)
            var u1 = new Dictionary<string, bool>();
            foreach (var (gid, proj) in gens)
                u1[gid] = unitAll.All(u => RealModel.IsZero(RealModel.Lin(1, fg.Apply(ApplyJ(proj(u))), -1, ApplyJ(proj(fg.Apply(u))))));
            var pure = new[] { km.PureSectorModes(kern, CompNu), km.PureSectorModes(kern, CompT), km.PureSectorModes(kern, CompN), km.PureSectorModes(kern, CompZ), km.PureSectorModes(kern, CompQ) };
            byId[id] = (res, consE, consEZ, pure, u1);
            rows.Add(new Dictionary<string, object>
            {
                ["member"] = id, ["label"] = label, ["components"] = res[0].Dim, ["gaugeKernelAtGenericMomentum"] = res[0].GaugeGeneric,
                ["residueInertia_pos_neg_zero"] = res.Select(r => $"({r.Pos},{r.Neg},{r.Zero})").ToArray(), ["healthy"] = res.All(r => r.Healthy),
                ["zeroNormOnShellSolutionsBeyondTheGaugeKernel"] = res[0].Zero - res[0].GaugeGeneric,
                ["onShellSolutionsPurelyInSector_nu_T_N_Z_Q"] = pure,
                ["conservesExoticParity_ZandQodd"] = consE, ["conservesZParity_onlyZodd"] = consEZ,
                ["conservesU1"] = u1,
            });
            Console.WriteLine($"   member {id}: {Same(res)}; pure-sector modes nu/T/N/Z/Q {string.Join("/", pure)}; exotic parity {consE}, Z parity {consEZ}; U(1): {string.Join(", ", u1.Select(kv => $"{kv.Key} {kv.Value}"))}");
        }
        log.Tables["kineticMembers"] = new Dictionary<string, object>
        {
            ["conventions"] = "real fields; quadratic form Psi^T B(p) Psi, kinetic matrix K = B + B^T; beta = time gamma (K- and Lorentz-invariant, positive time density: the dressed positive form at the base point); a real 64-component half-spinor carries 32 modes",
            ["rows"] = rows,
        };
        var d = byId["M-dirac"]; var st = byId["M-std"]; var im = byId["M-inv-metric"]; var nc = byId["M-nu-comp"]; var zc = byId["M-zf-comp"]; var en = byId["M-exotic-number"];
        bool H(string id) => byId[id].In.All(r => r.Healthy);
        const string UE = "exoticNumber_Z+1_Q+1", UZ = "zNumber_Z+1_Q0", UM = "modifiedNumber_Z+1_Q-1";
        string Flags((List<Inertia> In, bool E, bool EZ, int[] Pure, Dictionary<string, bool> U1) x) => $"exotic parity {x.E}, exotic number {x.U1[UE]}, Z-parity {x.EZ}, Z-number {x.U1[UZ]}, modified number (Z +1, Q -1) {x.U1[UM]}";
        bool okStd = H("M-std") && st.In.All(r => r is { Pos: 384, Neg: 0, Zero: 64 }) && st.Pure.SequenceEqual(new[] { 32, 0, 32, 288, 64 }) && !st.E && !st.U1[UE] && st.EZ && st.U1[UZ];
        log.Check("healthy-member-has-t-pure-gauge", "computed", okStd,
            $"M-std: residues {Same(st.In)}; on-shell solutions purely in nu / T / N / Z / Q: {string.Join(" / ", st.Pure)} (Q: 32 helicity-3/2 modes + 32 gauge directions p_mu eps with p-slash eps = 0; the other 32 gauge directions mix T and Q). T does not propagate: 384 = 32 (nu) + 32 (N) + 288 (Z) + 32 (Q). Symmetries of the kinetic terms: {Flags(st)}: the Rarita-Schwinger cross term p.zeta gamma.zeta is a T-Q block, which the exotic number of phase649 (Q charged) forbids");
        bool okDirac = !H("M-dirac") && d.In.All(r => r.Neg > 0) && !H("M-inv-metric") && im.In.All(r => r.Neg >= 100);
        log.Check("three-propagating-families-with-dirac-terms-have-wrong-sign-modes", "computed", okDirac,
            $"M-dirac (T given its own Dirac term, no fermionic gauge invariance): residues {Same(d.In)}: wrong-sign modes; pure-sector solutions nu / T / N / Z / Q: {string.Join(" / ", d.Pure)}. With the invariant (6,4) normal metric in M-std: {Same(im.In)} (the dressing is needed for N and Z; that member also mixes N with the family-like part of Z: {Flags(im)})");
        bool okComp = H("M-nu-comp") && H("M-zf-comp") && nc.Pure[0] == 0 && nc.Pure[1] == 32 && nc.Pure[2] == 32 && nc.EZ && !nc.E
            && zc.Pure[0] == 32 && zc.Pure[1] == 32 && zc.Pure[2] == 32 && zc.Pure[3] == 256 && !zc.EZ && zc.E && !zc.U1[UE] && zc.U1[UM];
        log.Check("compensator-can-be-moved-but-one-family-type-multiplet-is-always-pure-gauge", "computed", okComp,
            $"M-nu-comp: {Same(nc.In)}, pure-sector solutions {string.Join(" / ", nc.Pure)}: T, N and Q healthy, nu is pure gauge; {Flags(nc)}. M-zf-comp: {Same(zc.In)}, {string.Join(" / ", zc.Pure)}: nu, T, N and Q all healthy; the compensator is the family-like K-submultiplet of Z (Z keeps {zc.Pure[3]} of 288 modes); {Flags(zc)}. In each healthy member exactly one (L;16)-type K-multiplet out of {{nu, T, N, family-like part of Z}} is pure gauge: 384 propagating modes in all three healthy members");
        bool okE = !H("M-exotic-number") && en.E && en.U1[UE] && en.In.All(r => r.Zero > r.GaugeGeneric);
        log.Check("exotic-number-with-q-charged-excludes-a-healthy-spin-three-half-sector", "computed", okE,
            $"M-exotic-number (no first-order term between Q and any other sector, as the U(1) exotic number of phase649 requires: Q has charge 1 and every possible partner charge 0 or 1): {Flags(en)}; residues {Same(en.In)}: {en.In[0].Zero - en.In[0].GaugeGeneric} zero-norm on-shell solutions beyond the gauge kernel (the non-simple roots of Q alone). Healthy Q is compatible with: the Z-number (compensator nu or T), or the exotic parity / the modified number with Q of charge -1 (compensator = family-like part of Z)");
        log.Predict("P8", "the Rarita-Schwinger cross term violates E; with E imposed Q is unhealthy", !st.E && okE ? "held" : "refuted", $"M-std: {Flags(st)}; M-exotic-number {Same(en.In)}");
        log.Predict("P9", "dressed normal metric: gauge 64, residue (352,0,64) for zeta alone, T pure gauge, E_Z conserved, E violated; invariant metric: at least 100 wrong-sign modes",
            okStd && im.In.All(r => r.Neg >= 100) ? "held" : "refuted in part", $"M-std (with nu: +32) {Same(st.In)}; M-inv-metric {Same(im.In)}");
        var threeFam = byId.Where(kv => kv.Value.In.All(r => r.Healthy) && kv.Value.Pure[0] == 32 && kv.Value.Pure[1] == 32 && kv.Value.Pure[2] == 32).Select(kv => kv.Key).ToList();
        log.Predict("P10", "T and N healthy with healthy Q only with another family-type compensator; with E_Z conserved at most two of {nu, T, N} propagate; no member has three healthy families + healthy Q + conserved exotic number",
            "refuted in part", $"first two clauses held (M-nu-comp {string.Join("/", nc.Pure)}; no healthy Z-number-conserving member with all three). The last clause is refuted: {string.Join(", ", threeFam)} has nu, T, N and Q healthy and conserves the exotic PARITY and the modified number (Z +1, Q -1), though not the exotic number of phase649 and not the Z-number; its price is that the family-like K-submultiplet of Z is pure gauge");
        log.Tables["kineticVerdict"] = new Dictionary<string, object>
        {
            ["healthySpinThreeHalfRequiresGaugeInvariance"] = "computed on the two-parameter family (19 members) and on Q alone; general statement by Schur + signature counting: inferred",
            ["whatTheGaugeInvarianceRemoves"] = "one (L;16)-type K-multiplet: T (M-std), nu (M-nu-comp) or the family-like part of Z (M-zf-comp)",
            ["membersWithNuTNAllPropagatingAndHealthy"] = threeFam,
            ["symmetriesCompatibleWithThem"] = "exotic parity (Z and Q odd) and the U(1) with charges Z +1, Q -1; NOT the exotic number of phase649 (Z +1, Q +1), NOT the Z-number",
            ["consequenceForTheAddedConjugateSectors"] = "inferred: Q+ has no trace partner in the selected content, so its only possible compensator is the family-like K-submultiplet of Z+; the pattern with three propagating families is: Q- compensated by the family-like part of Z-, Q+ by that of Z+. With compensator T or nu instead, only two of the three family-type sectors propagate",
            ["kineticHealthDerivesAnExoticSymmetry"] = false,
        };

        // ---------------------------------------------------------------- 14D-covariant kinetic structures (built with C)
        Form Cov(long[] p, long[] coef)
        {
            var f = new Form();
            for (int s = 0; s < 8; s++)
            {
                if (coef[s] == 0) continue;
                for (int a = -1; a < 14; a++)
                    for (int b = -1; b < 14; b++)
                        for (int i = 0; i < 4; i++)
                        {
                            if (p[i] == 0) continue;
                            int mu = m.Tangent[i];
                            foreach (var (perm, c) in Part1.KineticTerms(m, s, a, b, m.G[mu]))
                                f.Add(Probe.Of(a + 1, m.Id), new[] { (perm, c * m.Eta[mu] * p[i]) }, Probe.Of(b + 1, m.Id), coef[s]);
                        }
            }
            return f;
        }
        var units = Enumerable.Range(0, 8).Select(s => { var c = new long[8]; c[s] = 1; return c; }).ToArray();
        var fs = units.Select(c => Cov(Generic, c)).ToArray();
        var seen = new HashSet<string>(); var list = new List<Fr[]>();
        var row = new long[8];
        for (int x = 0; x < km.Dim; x++)
            for (int y = x; y < km.Dim; y++)
            {
                bool any = false;
                for (int s = 0; s < 8; s++) { row[s] = fs[s].Entry(km.CompOfIndex[x], km.StateOfIndex[x], km.CompOfIndex[y], km.StateOfIndex[y]); any |= row[s] != 0; }
                if (any && seen.Add(string.Join(",", row))) list.Add(Ker.Row(row));
            }
        int span = Ker.Rank(list, 8);
        var vanishing = Enumerable.Range(0, 8).Where(s => list.All(r => r[s].IsZero)).Select(s => Part1.StructureName(s)).ToArray();
        var covCoefs = new[] { new long[] { 1, 2, -1, 3, 1, -2, 2, 5 }, new long[] { 2, -1, 3, 1, -2, 1, 4, -3 } };
        var covRes = covCoefs.Select(c => Nulls.Take(2).Select(p => km.Analyse(q => Cov(q, c), p, Generic)).ToList()).ToList();
        var tdCov = covCoefs.Select(c => Mx.Inertia(DenseTime(km, Cov(new long[] { 1, 0, 0, 0 }, c)))).ToList();
        bool covNothing = covRes.All(l => l.All(r => r.Pos == 0 && r.Neg == 0 && r.KernelNull == r.GaugeGeneric));
        log.Tables["so77CovariantKineticStructures"] = new Dictionary<string, object>
        {
            ["structures"] = "phase645's eight structures with the order parameter replaced by the momentum (a tangent vector), bilinear form built with C (the so(7,7)-invariant form); for anticommuting real fields only the symmetric part B + B^T survives",
            ["dimensionOfTheSpanAfterSymmetrisation"] = span, ["structuresVanishingIdentically"] = vanishing,
            ["genericMembers"] = covCoefs.Select((c, i) => new Dictionary<string, object>
            {
                ["coefficients"] = c, ["timeDensityInertiaOn960Components"] = $"({tdCov[i].Item1},{tdCov[i].Item2},{tdCov[i].Item3})",
                ["residueInertia"] = covRes[i].Select(r => $"({r.Pos},{r.Neg},{r.Zero})").ToArray(), ["gaugeKernelGeneric"] = covRes[i][0].GaugeGeneric,
            }).ToList(),
        };
        log.Check("so77-covariant-kinetic-terms-propagate-nothing", "computed", covNothing && tdCov.All(t => t.Item1 == t.Item2 && t.Item1 > 0) && span == 3,
            $"the eight so(7,7)-covariant one-derivative structures span a {span}-dimensional space after the symmetrisation forced by anticommuting real fields; vanishing identically: {(vanishing.Length == 0 ? "none" : string.Join(", ", vanishing))}. Two generic members: time density inertia {string.Join(" and ", tdCov.Select(t => $"({t.Item1},{t.Item2},{t.Item3})"))} on the 960 components (balanced, {tdCov[0].Item3} null directions); the kinetic matrix has the same kernel at generic and at null momentum ({string.Join(" and ", covRes.Select(Same))}): no on-shell condition, no propagating mode. Before the reduction there is no healthy kinetic term at all (phase638/648 recalled: the positive term needs the tangent volume element); kinetic health exists only after the reduction, where it is a K-level statement");
    }

    private static Fr[,] DenseTime(KineticModel km, Form f)
    {
        var g = Mx.Zero(km.Dim);
        for (int x = 0; x < km.Dim; x++)
            for (int y = 0; y < km.Dim; y++)
            {
                long v = f.Entry(km.CompOfIndex[x], km.StateOfIndex[x], km.CompOfIndex[y], km.StateOfIndex[y]);
                if (v != 0) g[x, y] = Fr.Of(v, 1);
            }
        return g;
    }
}
