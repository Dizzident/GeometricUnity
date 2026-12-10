using System.Collections.Concurrent;
using Phase647;
using Phase648;
using Phase649;
using PStudy = Phase649.Study;

namespace Phase653;

/// <summary>Closure with both symmetries imposed, the rank engine of phase647 on the resulting light theory, and the ledger.</summary>
public static class Part4
{
    private static readonly string[] Lv = { "C", "L19", "L20", "L22", "L25" };
    private static readonly int[] NBlind = { 12, 17, 18, 18, 21 };

    public static void Run(Log log, bool threeFamiliesHealthyOnlyWithZfCompensator, string rOddSummary, bool phase643PointBreaksR)
    {
        // ------------------------------------------------------------------ linked phase649 machinery
        PStudy.BuildSpaces(); PStudy.BuildVacua(); PStudy.BuildStructures();
        int bareFiveGrade = 1;
        {
            var tied = LightModel.SFZm.Single(s => s.FiveForm).At["v0"];
            foreach (var (k, _) in tied.E) { bareFiveGrade = Ex.F.W[k.Item1].Zip(Ex.Zm.W[k.Item2], (x, y) => x + y).ToArray()[0] / 2; break; }
        }
        Sym.HarmfulChannels = new List<(string, int, int)> { ("Zp", 0, PStudy.HZero["fZ+"].Count) };
        foreach (var (d, n) in PStudy.HByGrade["fZ-"]) Sym.HarmfulChannels.Add(("Zm", d, n));
        Sym.BareFiveGrade = bareFiveGrade;
        LightModel.BuildCatalog(Phase643.Cl.StateIndex);
        PStudy.BuildLevels();

        // ------------------------------------------------------------------ symmetry candidates (phase649 rows + variants)
        Candidate Cand(string id, string label, int mod, int zm, int zp, int qm, int qp) => new()
        {
            Id = id, Label = label, Origin = "phase653", Modulus = mod, Natural = false,
            Q = new Dictionary<string, int> { ["nu"] = 0, ["T"] = 0, ["N"] = 0, ["Zm"] = zm, ["Zp"] = zp, ["Qm"] = qm, ["Qp"] = qp, ["V"] = 0, ["C5"] = 0 },
        };
        var cands = new[]
        {
            Cand("c1", "exotic number of phase649: Z- and Q- +1, added conjugates -1", 0, 1, -1, 1, -1),
            Cand("c3", "exotic parity: Z and Q sectors odd", 2, 1, 1, 1, 1),
            Cand("z1", "Z-number: Z- +1, Z+ -1, spin-3/2 sectors neutral", 0, 1, -1, 0, 0),
            Cand("z2", "Z-parity: only the Z sectors odd", 2, 1, 1, 0, 0),
            Cand("m1", "modified number: Z- +1, Z+ -1, Q- -1, Q+ +1", 0, 1, -1, -1, 1),
            Cand("q1", "spin-3/2 number alone: Q- +1, Q+ -1 (control: must NOT protect)", 0, 0, 0, 1, -1),
        };
        var ver = cands.Select(Sym.Evaluate).ToDictionary(v => v.C.Id);
        bool Works(string id) { var v = ver[id]; return v.R1 && v.RankHF == 3 && v.RankF == 3 && v.PairingZ && v.PairingQ && v.VacuumNeutral && v.AllowedExoticDoublet.Count == 0; }
        var kineticCompat = new Dictionary<string, string>
        {
            ["c1"] = "NO healthy member: the spin-3/2 sector needs a first-order cross term with a neutral or equally charged compensator, and none exists (M-exotic-number is unhealthy)",
            ["c3"] = "compensator = family-like part of Z (M-zf-comp): three family-type multiplets propagate",
            ["z1"] = "compensator T (M-std) or nu (M-nu-comp): two of the three family-type multiplets propagate",
            ["z2"] = "as z1",
            ["m1"] = "compensator = family-like part of Z (M-zf-comp): three family-type multiplets propagate",
            ["q1"] = "-",
        };
        log.Tables["symmetryCandidates"] = cands.Select(c => new Dictionary<string, object>
        {
            ["candidate"] = c.Id, ["label"] = c.Label, ["group"] = c.Modulus == 0 ? "U(1)" : "Z2", ["charges"] = c.Q,
            ["forbidsAllFamilyExoticMassTerms"] = ver[c.Id].R1, ["familyExoticChannelsStillAllowed"] = ver[c.Id].AllowedHarmful,
            ["threeMassiveFamiliesNoTextureZero"] = ver[c.Id].RankHF == 3 && ver[c.Id].RankF == 3,
            ["exoticPairingsAllowed"] = ver[c.Id].PairingZ && ver[c.Id].PairingQ, ["vacuumNeutral"] = ver[c.Id].VacuumNeutral,
            ["familyExoticDoubletCouplingsStillAllowed"] = ver[c.Id].AllowedExoticDoublet,
            ["protectsTheMassTerms"] = Works(c.Id), ["compatibleHealthyKineticMember_phase653Part2"] = kineticCompat[c.Id],
        }).ToList();
        bool okC = Works("c1") && Works("c3") && Works("z1") && Works("z2") && Works("m1") && !Works("q1") && Sym.HarmfulChannels.Sum(h => h.Count) == 14;
        log.Check("control-phase649-exotic-number-rows-and-variants", "control", okC,
            $"phase649's evaluator on its own harmful channels ({Sym.HarmfulChannels.Sum(h => h.Count)} per family: 11 with Z+, 3 with Z-): c1 (exotic number) and c3 (exotic parity) forbid every family-exotic mass term, force no texture zero, allow both pairings, vacuum neutral ({Works("c1")}, {Works("c3")}: as in phase649). The non-derivative protection never uses the charge of the spin-3/2 sectors (a spin-1/2 field and a gamma-traceless spin-3/2 field have no Lorentz-invariant bilinear without a derivative: recalled), so the Z-number, the Z-parity and the modified number protect equally ({Works("z1")}, {Works("z2")}, {Works("m1")}); the spin-3/2 number alone does not ({Works("q1")}). Which of them can be a symmetry of the whole Lagrangian is decided by the kinetic terms (part 2)");

        // ------------------------------------------------------------------ allowed non-derivative terms
        int ff = PStudy.HByGrade["ff.sym"].Values.Sum(), zz0 = PStudy.HZero["Z-Z+"].Count, zzK = PStudy.KAll["Z-Z+"].Count, zzBare = PStudy.Bare["Z-Z+"].Count;
        int zmzm = PStudy.Lin["Z-Z-.sym"].Count, zpzp = PStudy.Lin["Z+Z+.sym"].Count, fzp = PStudy.HZero["fZ+"].Count, fzm = PStudy.Lin["fZ-"].Count;
        var qq = WSetCounts();
        log.Tables["allowedTermsWithBothSymmetries"] = new Dictionary<string, object>
        {
            ["familyFamilyMassChannels_hInvariant"] = ff,
            ["familyFamilyDoubletCouplings"] = "one vector-type and one five-form-type structure, each with a symmetric 3 x 3 family matrix (6 + 6 coefficients); R makes them real",
            ["zMinusZPlusPairing_bare_compact_hInvariant"] = new[] { zzBare, zzK, zz0 },
            ["qMinusQPlusPairing_bare_compact_hInvariant"] = new[] { qq.Bare, qq.K, qq.H },
            ["forbiddenByTheExoticSymmetry_familyZPlus"] = fzp, ["forbiddenByTheExoticSymmetry_familyZMinus"] = fzm,
            ["zMinusZMinus_and_zPlusZPlus_linearInV0"] = new Dictionary<string, object> { ["count"] = new[] { zmzm, zpzp }, ["withAU1"] = "forbidden", ["withTheParityOnly"] = "allowed; they mix no family with an exotic" },
            ["familyExoticDoubletCouplings"] = "all forbidden (every candidate above)",
            ["effectOfR"] = "every surviving coefficient real (phase648: recalled), vacuum amplitudes real when the vacuum preserves R",
        };

        // ------------------------------------------------------------------ rank engine on the protected levels
        var none = new List<Ten>();
        var levels = new List<Level>
        {
            PStudy.Levels["B"],
            new Level { Id = "E-U1", Label = "U(1) exotic symmetry: every h-invariant Z- Z+ pairing on, nothing else", FZp = none, FZm = none, ZmZp = PStudy.HZero["Z-Z+"], ZmZm = none, ZpZp = none },
            new Level { Id = "E-Z2", Label = "exotic parity only: every h-invariant Z- Z+ pairing and every Z- Z-, Z+ Z+ term linear in v0", FZp = none, FZm = none, ZmZp = PStudy.HZero["Z-Z+"], ZmZm = PStudy.Lin["Z-Z-.sym"], ZpZp = PStudy.Lin["Z+Z+.sym"] },
            PStudy.Levels["V2"],
        };
        int[] seeds = { 1, 2, 3, 4, 5 };
        var bag = new ConcurrentBag<LightModel.RankRun>();
        var jobs = levels.SelectMany((l, i) => new[] { false, true }.SelectMany(real => seeds.Select(seed => (l, i, real, seed)))).ToList();
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, j => bag.Add(LightModel.Run(j.l, j.real, j.seed, 100 + j.i)));
        string Ranks(string id, bool real) => string.Join(" / ", Lv.Select(l => bag.Where(r => r.LevelId == id && r.Real == real).Max(r => r.Rank[l])));
        int Attained(string id, bool real) => Lv.Min(l => { int mx = bag.Where(r => r.LevelId == id && r.Real == real).Max(r => r.Rank[l]); return bag.Count(r => r.LevelId == id && r.Real == real && r.Rank[l] == mx); });
        var structural = new Dictionary<string, object>();
        bool structOk = true;
        foreach (var lv in levels.Where(l => l.Id.StartsWith("E-", StringComparison.Ordinal)))
        {
            foreach (int seed in new[] { 1, 2, 3 })
            {
                var r = LightModel.SolveConst(lv, true, seed, 11);
                var b = LightModel.SolveConst(PStudy.Levels["B"], true, seed, 11);
                bool id3 = LightModel.CompNames.All(n => LightModel.IsIdentity(r.Kin[n]));
                int span = LightModel.SpanDim(r.Bu, r.Bd, r.Be, r.BnuD);
                bool sym = LightModel.IsSymmetric(r.Bu) && LightModel.IsSymmetric(r.Bd) && LightModel.IsSymmetric(r.Be) && LightModel.IsSymmetric(r.BnuD);
                bool mrIn = LightModel.SpanDim(r.Bu, r.Bd, r.Be, r.BnuD, r.MR) == span;
                bool real = new[] { r.Bu, r.Bd, r.Be, r.BnuD, r.MR, r.Mnu }.All(m => { for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) if (!m[i, j].Im.V.IsZero) return false; return true; });
                structOk &= id3 && span == 2 && sym && real;
                structural[$"{lv.Id}, point {seed}"] = new Dictionary<string, object> { ["lightStatesArePureFamilyStates_kineticGramIdentity"] = id3, ["spanOfTheFourDiracTypeMatrices"] = span, ["allSymmetric"] = sym, ["allReal"] = real, ["heavySingletMatrixInTheSpan"] = mrIn, ["spanAtLevelB"] = LightModel.SpanDim(b.Bu, b.Bd, b.Be, b.BnuD) };
            }
        }
        var rankRows = levels.SelectMany(l => new[] { false, true }.Select(real => new Dictionary<string, object>
        {
            ["level"] = l.Id, ["label"] = l.Label, ["couplings"] = real ? "all real (R imposed and unbroken)" : "complex (R not imposed)",
            ["realParameterDimension"] = LightModel.ParamCount(l, real), ["rank_C_L19_L20_L22_L25"] = Ranks(l.Id, real), ["pointsAtTheMaximalRank_min"] = Attained(l.Id, real),
        })).ToList();
        log.Tables["rankEngineOnTheProtectedTheory"] = new Dictionary<string, object> { ["rows"] = rankRows, ["structure"] = structural, ["singularPointsReplaced"] = LightModel.Resampled };
        const string bC = "13 / 19 / 19 / 19 / 19", bR = "11 / 12 / 12 / 12 / 12";
        bool okRank = Ranks("B", false) == bC && Ranks("B", true) == bR && Ranks("E-U1", false) == bC && Ranks("E-U1", true) == bR && Ranks("E-Z2", false) == bC && Ranks("E-Z2", true) == bR
            && structOk && new[] { "B", "E-U1", "E-Z2" }.All(id => Attained(id, false) >= 3 && Attained(id, true) >= 3) && Ranks("V2", false) != bC;
        log.Check("protected-theory-reduces-to-the-real-two-matrix-form", "computed", okRank,
            $"phase647 rank engine through phase649's light-state solver, 5 rational points per row, ranks at C / L19 / L20 / L22 / L25. Level B (bare pairing only; phase649 control): complex {Ranks("B", false)}, real {Ranks("B", true)}. With a U(1) exotic symmetry and EVERY allowed pairing on ({zz0} Z- Z+ terms): complex {Ranks("E-U1", false)}, real {Ranks("E-U1", true)}. With the parity only (+ {zmzm} + {zpzp} same-sector terms): complex {Ranks("E-Z2", false)}, real {Ranks("E-Z2", true)}. Without the symmetry (phase649 level V2, control): complex {Ranks("V2", false)}, real {Ranks("V2", true)}. At the protected levels the light states are pure family states (kinetic Gram matrix = identity), the four Dirac-type matrices are real symmetric and span exactly 2 dimensions at every point tested ({structOk}): the light sector is the real two-matrix form, independent of all {zz0 + zmzm + zpzp} exotic-sector coefficients (tree level, non-derivative terms)");
        log.Predict("P15", "protected theory has the ranks of level B: complex 13/19/19/19/19, real 11/12/12/12/12; allowed bilinears: family x family 1, Z- Z+ 1/6/40, Z- Z- and Z+ Z+ 8 + 8 with the parity only",
            okRank && ff == 1 && zzBare == 1 && zzK == 6 && zz0 == 40 && zmzm == 8 && zpzp == 8 ? "held" : "refuted in part",
            $"E-U1 {Ranks("E-U1", false)} | {Ranks("E-U1", true)}; E-Z2 {Ranks("E-Z2", false)} | {Ranks("E-Z2", true)}; family x family {ff}; Z- Z+ {zzBare}/{zzK}/{zz0}; Z- Z- {zmzm}, Z+ Z+ {zpzp}");

        // ------------------------------------------------------------------ phase648 rows: one-vector and two-vector variants
        var opts = new (Opt Opt, int Salt)[]
        {
            (new Opt("S-CP", "R imposed and unbroken: H, F real, amplitudes real; two real one-forms locked into one complex one-form", "ADDED discrete symmetry", CoupReal: true, VevReal: true), 8),
            (new Opt("S-CP-1", "S-CP with a single real one-form", "ADDED discrete symmetry, real one-form not doubled", CoupReal: true, TenReal: true, VevReal: true), 22),
        };
        var gbag = new ConcurrentBag<GResult>();
        Parallel.ForEach(opts.SelectMany(o => seeds.Select(s => (o, s))), new ParallelOptions { MaxDegreeOfParallelism = 4 }, j => gbag.Add(Scen.Run(j.o.Opt, j.s, j.o.Salt)));
        int R(string id, string l) => gbag.Where(r => r.Opt.Id == id).Max(r => r.Rank[l]);
        int At(string id) => Lv.Min(l => gbag.Count(r => r.Opt.Id == id && r.Rank[l] == R(id, l)));
        int Par(string id) { var r = gbag.First(x => x.Opt.Id == id); return r.ParamDim - r.ExtOrbit; }
        string RS(string id) => string.Join(" / ", Lv.Select(l => R(id, l)));
        string Rel(string id) => string.Join(" / ", Lv.Select((l, i) => NBlind[i] - R(id, l)));
        bool okS = Par("S-CP") == 12 && RS("S-CP") == "11 / 12 / 12 / 12 / 12" && Par("S-CP-1") == 11 && RS("S-CP-1") == "10 / 11 / 11 / 11 / 11" && At("S-CP") >= 3 && At("S-CP-1") >= 3
            && gbag.All(r => r.OrbitInKernel && r.FamilyPreserved) && RS("S-CP") == Ranks("E-U1", true);
        log.Tables["oneVectorAndTwoVectorVariants"] = opts.Select(o => new Dictionary<string, object>
        {
            ["scenario"] = o.Opt.Id, ["label"] = o.Opt.Label, ["effectiveRealParameters"] = Par(o.Opt.Id), ["rank_C_L19_L20_L22_L25"] = RS(o.Opt.Id),
            ["relationsAgainstThePhaseBlindClass_12_17_18_18_21"] = Rel(o.Opt.Id), ["pointsAtTheMaximalRank_min"] = At(o.Opt.Id),
        }).ToList();
        log.Check("control-phase648-rows-s-cp-and-s-cp-1", "control", okS,
            $"phase648's runner at its own points (5 each): S-CP {Par("S-CP")} parameters, ranks {RS("S-CP")}, relations against the phase-blind class {Rel("S-CP")}; S-CP-1 {Par("S-CP-1")} parameters, ranks {RS("S-CP-1")}, relations {Rel("S-CP-1")}. The protected explicit theory with real couplings (previous check) has the S-CP ranks: nothing else is left");
        log.Predict("P16", "S-CP 12 parameters, 11/12/12/12/12 (relations 1/5/6/6/9); S-CP-1 11 parameters, 10/11/11/11/11 (2/6/7/7/10)", okS && Rel("S-CP") == "1 / 5 / 6 / 6 / 9" && Rel("S-CP-1") == "2 / 6 / 7 / 7 / 10" ? "held" : "refuted in part",
            $"S-CP {Par("S-CP")}: {RS("S-CP")} ({Rel("S-CP")}); S-CP-1 {Par("S-CP-1")}: {RS("S-CP-1")} ({Rel("S-CP-1")})");

        // ------------------------------------------------------------------ the ledger
        var ledger = new List<Dictionary<string, object>>();
        void Input(string what, string status, string evidence) => ledger.Add(new Dictionary<string, object> { ["n"] = ledger.Count + 1, ["handMadeInput"] = what, ["status"] = status, ["evidence"] = evidence });
        Input("one chirality of the one-form spinor as the matter content", "chosen", "recalled (phases 635-645)");
        Input("the added conjugate sectors Z+ and Q+ that give the exotic sectors a pairing", "added; not part of the 14-dimensional field content", "recalled (phases 645, 649)");
        Input("the positive dressing of the normal directions in the kinetic terms (the invariant metric gives wrong-sign modes)", "needed; uses the coset field", "computed here (M-inv-metric), phase638/640 recalled");
        Input("the kinetic member, i.e. WHICH family-type multiplet is the compensator of the fermionic gauge invariance", "chosen; decides how many family-type multiplets propagate (2 or 3) and which exotic symmetry is even possible", "computed here on six members; the general statement is inferred");
        Input("an exotic symmetry on the non-derivative terms", "imposed; NOT derivable from 14-dimensional covariance (which correlates the family and the family-exotic blocks) and NOT from kinetic health (which excludes the phase649 form and leaves a choice among the others)", "computed here (parts 1, 2)");
        Input("the reflection R on the fermion couplings AND on the bosonic action", "imposed; the bosonic action is not R-symmetric by itself: " + rOddSummary, "computed here (part 3)");
        Input("R of the 6-block type rather than the 4-block type", "forced once R is wanted: v0 breaks every 4-block reflection", "proved/computed here");
        Input("a vacuum member that preserves R", phase643PointBreaksR ? "chosen: the two-vector point of phase643 breaks R spontaneously; the perpendicular (or collinear, or single-vector) member preserves it and is a local minimum modulo the orbit" : "chosen", "computed here (part 3)");
        Input("one real vector, or two real vectors locked into one complex vector", "chosen; changes the count by one", "phase648 rows reproduced here");
        Input("which weak doublets are light, and the heavy-singlet term from v0", "assumed", "recalled (phases 643, 647); not re-derived");
        Input("the vacuum v0 in the K-irreducible W rather than its mirror", "chosen (the two are exchanged by the 4-block reflection)", "computed here (q_W test)");
        int relC = NBlind[0] - R("S-CP", "C"), relC1 = NBlind[0] - R("S-CP-1", "C"), rel22 = NBlind[3] - R("S-CP", "L22"), rel221 = NBlind[3] - R("S-CP-1", "L22");
        log.Tables["ledger"] = new Dictionary<string, object>
        {
            ["handMadeInputs"] = ledger, ["handMadeInputCount"] = ledger.Count,
            ["relationsObtained"] = new Dictionary<string, object>
            {
                ["amongChargedFermionQuantities_twoVectorsLocked"] = relC, ["amongChargedFermionQuantities_singleVector"] = relC1,
                ["atL22AgainstThePhaseBlindClass_twoVectorsLocked"] = rel22, ["atL22AgainstThePhaseBlindClass_singleVector"] = rel221,
                ["caveat"] = "the comparison class is itself the class with no phases; against the general class the count of relations is larger only because R removes the phases by hand. Counting only: no relation has been compared with anything measured, and none is a validated prediction",
            },
            ["technicalClosure"] = new Dictionary<string, object>
            {
                ["treeLevelNonDerivativeTerms"] = "closed: computed (ranks equal to the two-matrix form with every allowed term on)",
                ["stabilityUnderCorrections"] = "inferred, not computed: holds only if the symmetries are symmetries of the WHOLE Lagrangian and of the vacuum. For the exotic symmetry this excludes the phase649 form (the healthy kinetic terms violate it) and requires the Z-number (two propagating family-type multiplets) or the parity / modified number (three, with the family-like part of Z as compensator). For R it requires the R-odd bosonic coefficients to be absent and an R-preserving vacuum member",
                ["threeFamilyCountAppliesTo"] = threeFamiliesHealthyOnlyWithZfCompensator ? "the M-zf-comp-type member only; with compensator T or nu the light theory has two family-type multiplets and its count was NOT computed here (unresolved)" : "see part 2",
                ["notDone"] = "interacting consistency of the fermionic gauge invariance (its closure with the gauge and order-parameter couplings), anomalies, loop corrections",
            },
        };
        bool okL = ledger.Count >= 7 && relC == 1 && relC1 == 2;
        log.Check("ledger-inputs-versus-relations", "computed", okL,
            $"{ledger.Count} hand-made inputs (listed in the ledger table) against {relC} relation among charged-fermion quantities with two locked vectors ({rel22} at L22 against the phase-blind class) or {relC1} with a single real vector ({rel221} at L22). The closure is real but bought: each symmetry is an input, each brings further choices (kinetic member, vacuum member, R-odd bosonic coefficients), and the three-family count holds only for the kinetic member whose compensator is the family-like part of Z");
        log.Predict("P17", "at least 7 hand-made inputs against 1 (two one-forms) or 2 (single one-form) charged relations; the three-family premise itself fails kinetic health",
            okL ? "held in part" : "refuted", $"{ledger.Count} inputs, relations {relC} / {relC1}: held. The last clause is refuted as stated: three propagating family-type multiplets ARE compatible with kinetic health (M-zf-comp), but not with the exotic number of phase649 and not with the Z-number");
    }

    private static (int Bare, int K, int H) WSetCounts()
    {
        var p = Phase645.WSet.Tensor(Rep.S16bar, Rep.S16);
        return (Rep.So10(p), Rep.K(p), Rep.HSingletsByGrade(p).Values.Sum());
    }
}
