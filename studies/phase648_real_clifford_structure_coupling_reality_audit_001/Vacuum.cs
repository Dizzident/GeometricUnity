using System.Numerics;
using Phase633;
using Phase639;
using Phase643;

namespace Phase648;

/// <summary>Item 4: which phases of the vacuum values are physical, and what the explicit potentials of phase641/643 do with them.</summary>
public static class Vacuum
{
    private static Gi[,] Dense(Mono m)
    {
        var d = new Gi[32, 32];
        for (int j = 0; j < 32; j++) d[m.Row[j], j] = Cl.IPow(m.Ph[j]);
        return d;
    }

    private static Gi[,] Mul(Gi[,] a, Gi[,] b)
    {
        var c = new Gi[32, 32];
        for (int i = 0; i < 32; i++)
            for (int k = 0; k < 32; k++)
            {
                var x = a[i, k];
                if (x.IsZero) continue;
                for (int j = 0; j < 32; j++) if (!b[k, j].IsZero) c[i, j] += x * b[k, j];
            }
        return c;
    }

    private static Gi Conj(Gi z) => new(z.Re, -z.Im);

    private static Gi[,] Dag(Gi[,] a)
    {
        var c = new Gi[32, 32];
        for (int i = 0; i < 32; i++) for (int j = 0; j < 32; j++) c[j, i] = Conj(a[i, j]);
        return c;
    }

    private static readonly (string a, string b, string type)[] Pairs =
    {
        ("u[0]", "uc[0]", "up"), ("u[1]", "uc[1]", "up"), ("u[2]", "uc[2]", "up"), ("nu", "N", "up"),
        ("d[0]", "dc[0]", "down"), ("d[1]", "dc[1]", "down"), ("d[2]", "dc[2]", "down"), ("e", "ec", "down"),
    };

    private sealed record Sourced(string Text, bool AllReal, bool AllImaginary, bool UpNonZero, bool DownNonZero, bool MinusThree, (Fr re, Fr im)[] Ratios);

    private static Sourced Analyse(long[] t, Gi[,] m10)
    {
        var tg = new Gi[1024];
        for (int i = 0; i < 252; i++) tg[Rf.Masks5[i]] = new Gi(t[i], 0);
        var mt = Cl.PairBlock(tg);
        var rr = Pairs.Select(p => Cl.Div(mt[Cl.StateIndex(p.a), Cl.StateIndex(p.b)], m10[Cl.StateIndex(p.a), Cl.StateIndex(p.b)])).ToArray();
        bool Z((Fr re, Fr im) z) => z.re.IsZero && z.im.IsZero;
        bool allReal = rr.All(z => z.im.IsZero), allIm = rr.All(z => z.re.IsZero);
        bool up = !Z(rr[0]), down = !Z(rr[4]);
        bool m3 = rr[0] == rr[1] && rr[1] == rr[2] && rr[3].re == (Fr)(-3) * rr[0].re && rr[3].im == (Fr)(-3) * rr[0].im
               && rr[4] == rr[5] && rr[5] == rr[6] && rr[7].re == (Fr)(-3) * rr[4].re && rr[7].im == (Fr)(-3) * rr[4].im;
        string text = string.Join(", ", Pairs.Select((p, i) => $"[{p.a},{p.b}] {Cl.Str(rr[i])}"));
        return new Sourced(text, allReal, allIm, up, down, m3, rr);
    }

    public static void Run(Log log)
    {
        // ---- linked phase643 parts (their console output is suppressed; their checks are re-asserted here)
        var rep = new Report();
        var saved = Console.Out;
        Console.SetOut(TextWriter.Null);
        try
        {
            Study.Part0(rep); Study.Part1(rep); Study.Part2a(rep); Study.Part2b(rep); Study.Part3(rep); Study.Part4(rep);
        }
        finally { Console.SetOut(saved); }
        bool linkedOk = rep.Checks.All(c => c.Passed);
        var inertia = Study.Inertias.GetValueOrDefault("complex-10-tau-positive");
        var inertiaReal = Study.Inertias.GetValueOrDefault("real-10");
        log.Check("control-linked-phase643-parts-reproduced", linkedOk && inertia == (260, 0, 12) && inertiaReal == (250, 0, 12),
            $"phase643 parts 0-4 executed through the linked sources: {rep.Checks.Count(c => c.Passed)}/{rep.Checks.Count} of their checks pass; Hessian inertia at the electroweak vacuum: one real one-form {Lx.I3(inertiaReal)}, two real one-forms with positive alignment coupling {Lx.I3(inertia)} (kernel = the 12 orbit directions: no flat direction, in particular no flat phase direction)");

        // ---- (a) charges of the neutral order parameters under the Cartan rotations
        int[] W(IEnumerable<int> smasks)
        {
            var ws = smasks.Select(Phase643.Cx.Weight).ToList();
            if (ws.Any(w => !w.SequenceEqual(ws[0]))) throw new InvalidOperationException("mixed weights");
            return ws[0];
        }
        Study.Doublet D(string piece) => Study.Doublets.Single(d => d.Piece == piece && d.Type == "up");
        int smaskV0 = (1 << 0) | (1 << 2) | (1 << 4) | (1 << 6) | (1 << 9);
        int smaskTriplet = (1 << 1) | (1 << 3) | (1 << 5) | (1 << 7) | (1 << 9);
        var omega = Phase643.Cx.ToReal(smaskV0);
        bool v0Match = Enumerable.Range(0, 252).All(i => Study.V0[i] == Fr.Of(omega[Rf.Masks5[i]].Re, 1));
        int[] wU = W(D("10").Vector.Keys), wB2 = W(D("B2").Vector.Keys), wB4 = W(D("B4").Vector.Keys);
        int[] Neg(int[] w) => w.Select(x => -x).ToArray();
        var named = new (string Name, int[] Weight)[]
        {
            ("v_u (one-form doublet, up-type)", wU), ("v_d (one-form doublet, down-type)", Neg(wU)),
            ("a_u (five-form doublet, up-type)", wB2), ("a_d (five-form doublet, down-type)", Neg(wB2)),
            ("v_R (five-form singlet direction v0)", Phase643.Cx.Weight(smaskV0)), ("v_L (five-form triplet direction)", Phase643.Cx.Weight(smaskTriplet)),
        };
        Fr[] Charges(int[] w) => new Fr[] { w[0] + w[1] + w[2], w[3], w[4] };
        Fr QCharge(int[] w) => Fr.Of(-(w[0] + w[1] + w[2]), 3) + (Fr)w[3];
        bool neutral = named.All(x => QCharge(x.Weight).IsZero) && wB2.SequenceEqual(wB4) && wB2.SequenceEqual(wU) && named.All(x => x.Weight[0] == x.Weight[1] && x.Weight[1] == x.Weight[2]);
        int Removable(params int[] idx) => Mx.Rank(idx.Select(i => Charges(named[i].Weight)));
        int rTwo = Removable(0, 1, 2, 3, 4), rOne = Removable(0, 2, 3, 4), rTen = Removable(0, 1), rTwoL = Removable(0, 1, 2, 3, 4, 5);
        int physTwo = 5 - rTwo, physOne = 4 - rOne, physTwoL = 6 - rTwoL;
        log.Facts["physicalPhasesTwoOneForms"] = physTwo;
        log.Facts["physicalPhasesOneOneForm"] = physOne;
        log.Tables["vacuumPhaseBookkeeping"] = new
        {
            statement = "in the real theory the order parameters are real vectors; v_u, v_d, a_u, a_d, v_R are the complex coordinates of their neutral components (weight vectors). A phase is removable exactly when a rotation by a broken Cartan generator shifts it; colour acts trivially and the unbroken charge Q acts trivially on every one of them",
            chargesUnderBMinusLDirection_w3_w4 = named.Select(x => new { amplitude = x.Name, weight = x.Weight, charges = Charges(x.Weight).Select(c => c.ToString()).ToArray(), electricCharge = QCharge(x.Weight).ToString() }).ToList(),
            twoRealOneForms = new { amplitudes = "v_u, v_d, a_u, a_d, v_R", phases = 5, removableByGaugeRotations = rTwo, physical = physTwo, which = "arg(a_u / v_u), arg(a_d / v_d), arg(v_u v_d)" },
            singleRealOneForm = new { amplitudes = "w (v_u = w, v_d = conj w), a_u, a_d, v_R", phases = 4, removableByGaugeRotations = rOne, physical = physOne, which = "arg(a_u / w), arg(a_d w)" },
            oneFormAlone = new { phases = 2, removable = rTen, physical = 2 - rTen, note = "arg(v_u v_d): gauge-invariant, but it multiplies whole sector matrices and is removed by rephasing weak-singlet fermions; never visible in the flavour quantities" },
            withTriplet = new { phases = 6, removable = rTwoL, physical = physTwoL },
            lowEnergyVisibility = "the rank engine removes in addition the rephasings of whole sector matrices; what stays visible are the relative phases between the one-form's and the five-form's doublet values within the up-type and within the down-type sector",
            evidence = "computed (weights of the explicit vectors of phase643; exact rank)",
        };
        log.Check("vacuum-phases-removable-and-physical", v0Match && neutral && rTwo == 2 && rOne == 2 && physTwo == 3 && physOne == 2 && rTen == 1,
            $"neutral order parameters: all have electric charge 0 and trivial colour ({neutral}); v0 is the real part of the weight vector z0 z1 z2 z3 zbar4 ({v0Match}). Rank of the charge matrix under the three Cartan directions: {rTwo}. Two real one-forms: 5 phases, {rTwo} removable, {physTwo} gauge-invariant (arg a_u/v_u, arg a_d/v_d, arg v_u v_d). Single real one-form (v_d = conj v_u): 4 phases, {rOne} removable, {physOne} gauge-invariant (the two relative phases between the one-form's doublet and the five-form's doublets). The phase of v_R is always removable (B-L)");

        // ---- (b) Hessian of the explicit potential on the five-form's neutral doublet directions
        var dirs = new List<Fr[]>();
        bool inFive = true;
        foreach (string piece in new[] { "B2", "B4" })
        {
            var real = D(piece).Real;
            for (int m = 0; m < 1024; m++) if (!real[m].IsZero && BitOperations.PopCount((uint)m) != 5) inFive = false;
            dirs.Add(Rf.Masks5.Select(m => Fr.Of(real[m].Re, 1)).ToArray());
            dirs.Add(Rf.Masks5.Select(m => Fr.Of(real[m].Im, 1)).ToArray());
        }
        int dirRank = Mx.Rank(dirs);
        var gram = Mx.Zero(4);
        for (int i = 0; i < 4; i++)
        {
            var hv = Rf.MatVec(Study.H641, dirs[i]);
            for (int j = 0; j < 4; j++) gram[i, j] = Lx.Dot(dirs[j], hv);
        }
        var blk = Rf.Inertia(gram);
        // the mixed terms of the phase643 family do not reach these directions: no component along v0, none containing e8 ^ e9
        bool noRadial = dirs.All(d => Lx.Dot(d, Study.V0).IsZero);
        bool no89 = dirs.All(d => Enumerable.Range(0, 252).All(i => d[i].IsZero || (Rf.Masks5[i] & 0x300) != 0x300));
        log.Facts["fiveFormDoubletBlockPositive"] = blk == (4, 0, 0);
        log.Check("five-form-neutral-doublet-directions-are-massive-at-the-stable-point", inFive && dirRank == 4 && blk == (4, 0, 0) && noRadial && no89,
            $"the neutral components of the five-form's two doublets (B2, B4: real and imaginary parts of the weight -e4 vectors) span {dirRank} real directions; the Hessian of the phase641/643 potential restricted to them has inertia {Lx.I3(blk)}; the mixed terms of the phase643 family do not touch them (orthogonal to v0: {noRadial}; no e8^e9 component: {no89}). So at the phase643 stable point a_u = a_d = 0 exactly, no relative phase exists there, and any five-form doublet value is INDUCED by terms linear in it: unique, with the phase of its source");

        // ---- (c) the two real quartic sources: real and imaginary part of the Clifford trace
        var v0g = new Gi[1024];
        for (int i = 0; i < 252; i++) v0g[Rf.Masks5[i]] = new Gi((long)Study.V0[i].N, 0);
        var a0 = Cl.Dense(v0g);
        var a0d = Dag(a0);
        var z = Mul(a0d, a0);
        var monos = Rf.Masks5.Select(m => Cl.GammaMask[m]).ToArray();
        var cases = new Dictionary<string, object>();
        bool reReal = true, imImag = true, rotated = true, projReal = true, projImag = true, projBoth = true, m3 = true, upOnly = true;
        foreach (int axis in new[] { 8, 9 })
        {
            var gphi = Dense(Cl.Gamma[axis]);
            var x1 = Mul(Mul(a0, a0d), gphi);
            var y = Mul(a0d, gphi);
            var full = new Gi[252]; var third = new Gi[252];
            for (int i = 0; i < 252; i++)
            {
                var m = monos[i];
                Gi t1 = Gi.Zero, t2 = Gi.Zero, t3 = Gi.Zero;
                foreach (int j in Cl.Plus)
                {
                    t1 += Conj(Cl.IPow(m.Ph[j])) * x1[m.Row[j], j];
                    for (int k = 0; k < 32; k++)
                    {
                        if (!a0d[j, m.Row[k]].IsZero && !y[k, j].IsZero) t2 += a0d[j, m.Row[k]] * Cl.IPow(m.Ph[k]) * y[k, j];
                        if (!z[j, k].IsZero && !gphi[m.Row[k], j].IsZero) t3 += z[j, k] * Conj(Cl.IPow(m.Ph[k])) * gphi[m.Row[k], j];
                    }
                }
                full[i] = t1 + t2 + t3; third[i] = t3;
            }
            var pg = new Gi[1024]; pg[1 << axis] = Gi.One;
            var m10 = Cl.PairBlock(pg);
            long[] Re(Gi[] v, int bideg = -1) => v.Select((c, i) => bideg < 0 || BitOperations.PopCount((uint)(Rf.Masks5[i] & 63)) == bideg ? c.Re : 0L).ToArray();
            long[] Im(Gi[] v, int bideg = -1) => v.Select((c, i) => bideg < 0 || BitOperations.PopCount((uint)(Rf.Masks5[i] & 63)) == bideg ? c.Im : 0L).ToArray();
            var sRe = Analyse(Re(full), m10); var sIm = Analyse(Im(full), m10);
            reReal &= sRe.AllReal && sRe.UpNonZero;
            imImag &= sIm.AllImaginary && sIm.UpNonZero;
            // Im-sourced ratios = (+/- i) x Re-sourced ratios, same factor for every pair
            var fac = new HashSet<string>();
            for (int i = 0; i < 8; i++)
            {
                var a = sRe.Ratios[i]; var b = sIm.Ratios[i];
                if (a.re.IsZero && a.im.IsZero) { rotated &= b.re.IsZero && b.im.IsZero; continue; }
                if (a.re.IsZero) { rotated = false; continue; }
                fac.Add((b.im / a.re).ToString());
            }
            rotated &= fac.Count == 1;
            upOnly &= !sRe.DownNonZero;
            m3 &= sRe.MinusThree && sIm.MinusThree;
            var proj = new Dictionary<string, object>();
            foreach (int p in new[] { 2, 4 })
            {
                var pr = Analyse(Re(third, p), m10); var pi = Analyse(Im(third, p), m10);
                projReal &= pr.AllReal; projImag &= pi.AllImaginary;
                projBoth &= pr.UpNonZero && pr.DownNonZero && pi.UpNonZero && pi.DownNonZero;
                m3 &= pr.MinusThree && pi.MinusThree;
                proj[$"B{p}"] = new { realPartSource = pr.Text, imaginaryPartSource = pi.Text };
            }
            cases[$"phi = e{axis}"] = new
            {
                so10InvariantRealPart = sRe.Text, so10InvariantImaginaryPart = sIm.Text,
                imaginaryOverRealFactorTimesI = fac.ToArray(),
                kInvariantThirdFactorProjected = proj,
            };
        }
        log.Facts["sourceRealPartReal"] = reReal;
        log.Facts["sourceImaginaryPartImaginary"] = imImag;
        log.Tables["inducedFiveFormDoubletPhase"] = new
        {
            invariant = "z(w, phi) = tr over S+ of A(w)^dag A(w) A(w)^dag gamma(phi): a complex so(10)-invariant; Re z and Im z are two independent REAL quartic invariants (Im z contains the internal volume element). K-invariant variants: third factor projected on B2 or B4",
            entries = "pairing of the sourced five-form direction (first derivative at (v0, phi)) relative to the one-form's pairing at the same phi, for the eight sector entries",
            cases,
            reading = "a source term mu1 Re z + mu2 Im z induces a five-form doublet whose pairing relative to the one-form's is proportional to (mu1 + i s mu2) with a fixed sign s: REAL for the orientation-even invariant, IMAGINARY for the orientation-odd one, of arbitrary phase for a general real combination. The reflection symmetry allows exactly one of the two (the one matching the relative reflection type of the two form fields), and then the induced sector matrices are relatively real: no spontaneous phase at this order",
            evidence = "computed (exact Gaussian integers)",
        };
        log.Check("induced-doublet-phase-follows-the-orientation-type-of-the-source", reReal && imImag && rotated && projReal && projImag && projBoth && m3,
            $"first derivative of the two real quartic invariants Re z, Im z at (v0, phi), phi = e8 and e9: Re z sources a five-form doublet whose pairing ratio to the one-form's is real in every entry ({reReal}); Im z sources one whose ratio is purely imaginary ({imImag}), equal to a fixed (+/- i) multiple of the former ({rotated}); lepton/quark = -3 throughout ({m3}); the so(10)-invariant sources only the up-type entries ({upOnly}; as phase643), the K-invariant projected variants source both types, again real for the real part ({projReal}) and imaginary for the imaginary part ({projImag}; both types present: {projBoth})");

        // ---- (c') reflection type of the two invariants: z(r w, r phi) = conj z(w, phi) for an internal reflection r
        bool conjUnderReflection = true, imNonZero = true;
        {
            Gi Z(long[] w, long[] phi)
            {
                var wg = new Gi[1024]; var pg2 = new Gi[1024];
                for (int i = 0; i < 252; i++) wg[Rf.Masks5[i]] = new Gi(w[i], 0);
                for (int a = 0; a < 10; a++) pg2[1 << a] = new Gi(phi[a], 0);
                var am = Cl.Dense(wg); var ad = Dag(am);
                var prod = Mul(Mul(Mul(ad, am), ad), Cl.Dense(pg2));
                Gi tr = Gi.Zero;
                foreach (int j in Cl.Plus) tr += prod[j, j];
                return tr;
            }
            var rng = new Phase647.Rng(648);
            for (int trial = 0; trial < 3; trial++)
            {
                var w = new long[252]; var phi = new long[10];
                for (int k = 0; k < 14; k++) w[(int)((rng.Rational().N * 37 + 1000 + 53 * k * (trial + 1)) % 252)] = (long)rng.Rational().N;
                for (int a = 0; a < 10; a++) phi[a] = (long)rng.Rational().N;
                var z0 = Z(w, phi);
                imNonZero &= z0.Im != 0 && z0.Re != 0;
                foreach (int n in new[] { 0, 8 })
                {
                    var wr = w.Select((c, i) => ((Rf.Masks5[i] >> n) & 1) == 1 ? -c : c).ToArray();
                    var pr = phi.Select((c, a) => a == n ? -c : c).ToArray();
                    conjUnderReflection &= Z(wr, pr) == Conj(z0);
                }
            }
        }
        log.Check("quartic-source-invariants-have-opposite-reflection-type", conjUnderReflection && imNonZero,
            $"at 3 integer points (w, phi) with both Re z and Im z nonzero ({imNonZero}): reflecting one internal direction (e0 or e8) in both arguments sends z to its complex conjugate ({conjUnderReflection}). Re z is reflection-even and Im z reflection-odd when both form fields transform as tensors; if the two form fields have reflection types eps1, eps5 the allowed source is Re z for eps1 eps5 = +1 and Im z for eps1 eps5 = -1. In the first case H and F are relatively real and the induced ratio is real; in the second F is i times real relative to H and the induced ratio is imaginary: in both the induced sector matrices are relatively real");

        // ---- (d) the two-one-form stable point of phase643: the relative orientation is a free parameter of the potential
        Fr p8 = Study.Phi1[8], p9 = Study.Phi1[9], q8 = Study.Phi2[8], q9 = Study.Phi2[9];
        // Phi = phi1 + i phi2 = c_d z4 + c_u zbar4 with c_d = (Phi8 - i Phi9)/2, c_u = (Phi8 + i Phi9)/2
        (Fr re, Fr im) cu = ((p8 - q9) / (Fr)2, (q8 + p9) / (Fr)2), cd = ((p8 + q9) / (Fr)2, (q8 - p9) / (Fr)2);
        Fr imProd = cu.re * cd.im + cu.im * cd.re;
        Fr dot = p8 * q8 + p9 * q9, n1 = p8 * p8 + p9 * p9, n2 = q8 * q8 + q9 * q9;
        log.Tables["twoOneFormStablePoint"] = new
        {
            point = "phase643: phi1 = 2 e8, phi2 = e8 + e9, potential terms lam[(|phi1|^2 - a0)^2 + (|phi2|^2 - b0)^2 + 2 (phi1.phi2 - c0)^2]",
            amplitudeUpType = Cl.Str(cu), amplitudeDownType = Cl.Str(cd),
            imaginaryPartOfTheProduct = imProd.ToString(),
            cosineSquaredOfTheRelativeAngle = (dot * dot / (n1 * n2)).ToString(),
            reading = "the relative orientation of the two real one-forms is fixed by the free parameter c0 (cos^2 = c0^2 / (a0 b0)); it is neither 0 nor pi at the phase643 point and nothing in the family prefers 0 or pi. The Hessian there has no zero mode beyond the orbit (control above). In the coupling structure of phase643/647 this phase is arg(v_u v_d) and drops out of every flavour quantity. If the two one-forms have opposite reflection type (which is what 'a complex one-form with a single real H' means), phi1.phi2 is reflection-odd, so the reflection-symmetric member of the family is c0 = 0: perpendicular one-forms, real v_u and v_d (proved from the sum-of-squares form; the Hessian at c0 = 0 is not recomputed here: inferred)",
        };
        log.Check("two-one-form-relative-phase-is-a-free-potential-parameter", !imProd.IsZero && inertia == (260, 0, 12),
            $"phase643 stable point with two real one-forms: v_u = {Cl.Str(cu)}, v_d = {Cl.Str(cd)}, Im(v_u v_d) = {imProd} (nonzero), cos^2 of the relative angle = {dot * dot / (n1 * n2)}: a complex-phase minimum, with the phase set by the free parameter c0 and no flat direction (inertia {Lx.I3(inertia)}). This particular phase is invisible in the flavour quantities (see the S-real rows: it lies in the redundancy orbit)");
    }
}
