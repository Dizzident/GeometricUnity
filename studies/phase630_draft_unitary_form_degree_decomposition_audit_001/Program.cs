// Phase630: exact audit of the 2021 draft's eqs 3.26-3.27 (form-degree
// decomposition of so(64,64) and u(64,64) inside the Clifford algebra of
// signature (7,7)) and of one published objection about identifying the
// adjoint representation with the exterior algebra without complexifying.
// See STUDY.md. Integer / Gaussian-unit arithmetic only.

using System.Numerics;
using System.Text.Json;
using Phase630;

var checks = new List<Check>();
void Add(string id, bool passed, string detail) =>
    checks.Add(new Check { CheckId = id, Passed = passed, Detail = detail });

// ---------------------------------------------------------------------------
// Known-answer controls (identical code path), then the target and the two
// definite 14-dimensional cases needed for the objection's own setting.
// ---------------------------------------------------------------------------
var specs = new (int P, int Q, string Algebra, string Minus, string Plus, string Role)[]
{
    (1, 1, "R(2)", "sp(2,R)", "so(1,1)", "control"),
    (2, 2, "R(4)", "sp(4,R)", "sp(4,R)", "control"),
    (3, 3, "R(8)", "so(4,4)", "sp(8,R)", "control"),
    (2, 0, "R(2)", "sp(2,R)", "so(2,0)", "control"),
    (0, 2, "H(1)", "sp(1,0)", "so*(2)", "control"),
    (0, 6, "R(8)", "so(8,0)", "sp(8,R)", "control"),
    (6, 0, "H(4)", "so*(8)", "sp(4,0)", "control"),
    (7, 7, "R(128)", "so(64,64)", "sp(128,R)", "target"),
    (0, 14, "R(128)", "so(128,0)", "sp(128,R)", "definite-comparison"),
    (14, 0, "H(64)", "so*(128)", "sp(64,0)", "definite-comparison"),
};

var cases = new List<CaseResult>();
CliffordCase? target = null;
CaseResult? t = null;
foreach (var s in specs)
{
    var c = new CliffordCase(s.P, s.Q, checks);
    var r = c.Run(s.Algebra, s.Minus, s.Plus);
    cases.Add(r);
    if (s.Role == "target")
    {
        target = c;
        t = r;
    }
}

if (target is null || t is null)
{
    throw new InvalidOperationException("target case missing");
}

CaseResult Case(int p, int q) => cases.Single(c => c.P == p && c.Q == q);

// ---------------------------------------------------------------------------
// Draft transcription. Eq 3.26 lists degrees; eq 3.27 lists degrees with or
// without a factor i. Index ranges are read off the typeset upper limits
// 3, 3, 3, 2 (reading R1). Reading R2 (all upper limits 3) differs only by
// the empty degree 15 and is recorded for completeness.
// ---------------------------------------------------------------------------
const int n = 14;
static long Binom(int nn, int k)
{
    BigInteger v = 1;
    for (var j = 1; j <= k; j++)
    {
        v = v * (nn - k + j) / j;
    }

    return (long)v;
}

var draft326Even = new[] { 2, 6, 10, 14 };
var draft326Odd = new[] { 1, 5, 9, 13 };
var draft326 = draft326Even.Concat(draft326Odd).ToHashSet();
var draft327 = new Dictionary<int, string>();
var draft327Overlap = false;
void Put(int k, string phase)
{
    if (k > n)
    {
        return;
    }

    draft327Overlap |= !draft327.TryAdd(k, phase);
}

for (var i = 0; i <= 3; i++)
{
    Put((4 * i) + 2, "1");
    Put(4 * i, "i");
    Put((4 * i) + 1, "1");
}

for (var i = 0; i <= 2; i++)
{
    Put((4 * i) + 3, "i");
}

var fm = t.FormMinus;
var fp = t.FormPlus;
var table = new List<Dictionary<string, object>>();
var mismatch326 = new List<int>();
var mismatch327 = new List<int>();
var mismatch327Alt = new List<int>();
var uncovered327 = new List<int>();
long dim326 = 0, dim327 = 0, dimSoComputed = 0, dimSpComputed = 0;
for (var k = 0; k <= n; k++)
{
    var b = Binom(n, k);
    var inSo = fm.AdjointSignByDegree[k] == -1;
    var inSp = fp.AdjointSignByDegree[k] == -1;
    var draftIn = draft326.Contains(k);
    var has327 = draft327.TryGetValue(k, out var draftPhase);
    if (draftIn)
    {
        dim326 += b;
    }

    if (inSo)
    {
        dimSoComputed += b;
    }

    if (inSp)
    {
        dimSpComputed += b;
    }

    if (has327)
    {
        dim327 += b;
    }
    else
    {
        uncovered327.Add(k);
    }

    if (draftIn != inSo)
    {
        mismatch326.Add(k);
    }

    if (!has327 || draftPhase != fm.UnitaryPhaseByDegree[k])
    {
        mismatch327.Add(k);
    }

    if (!has327 || draftPhase != fp.UnitaryPhaseByDegree[k])
    {
        mismatch327Alt.Add(k);
    }

    table.Add(new Dictionary<string, object>
    {
        ["degree"] = k,
        ["bladeCount"] = b,
        ["adjointSignCliffordConjugation"] = fm.AdjointSignByDegree[k],
        ["adjointSignReversalOnly"] = fp.AdjointSignByDegree[k],
        ["computedInSo6464"] = inSo,
        ["draftEq326InSo6464"] = draftIn,
        ["eq326Match"] = draftIn == inSo,
        ["computedInSp128R"] = inSp,
        ["computedU6464Factor"] = fm.UnitaryPhaseByDegree[k],
        ["draftEq327Factor"] = has327 ? draftPhase! : "absent",
        ["eq327Match"] = has327 && draftPhase == fm.UnitaryPhaseByDegree[k],
        ["alternativeReversalOnlyU6464Factor"] = fp.UnitaryPhaseByDegree[k],
        ["eq327MatchUnderReversalOnlyReading"] = has327 && draftPhase == fp.UnitaryPhaseByDegree[k],
    });
}

var evenDim = draft326Even.Sum(k => Binom(n, k));
var oddDim = draft326Odd.Sum(k => Binom(n, k));

Add("draft:eq-3.18-real-matrix-algebra",
    t.RealAlgebra == "R(128)" && t.RepresentationIsLiterallyReal && t.BladeCount == 16384,
    "the 16384 blades of the explicit real 128x128 representation of signature (7,7) are linearly independent (two independent exact arguments), so the real Clifford algebra is all of R(128); draft eq 3.18 holds");
Add("draft:eq-3.26-degree-pattern", mismatch326.Count == 0,
    mismatch326.Count == 0
        ? "computed so(64,64) (real blades skew for the symmetric invariant form) = degrees 1,2,5,6,9,10,13,14 = draft's list; all 15 degrees agree"
        : $"degrees where draft eq 3.26 disagrees with computation: [{string.Join(",", mismatch326)}]");
Add("draft:eq-3.26-dimension", dim326 == 8128 && dimSoComputed == 8128 && fm.RealLieAlgebra == "so(64,64)" && fm.SignaturePlus == 64 && fm.SignatureMinus == 64,
    $"draft degrees sum to {dim326}; computed {dimSoComputed}; dim so(64,64) = 8128; invariant symmetric form has signature ({fm.SignaturePlus},{fm.SignatureMinus})");
Add("draft:eq-3.26-underbrace-dimensions", evenDim == 4096 && oddDim == 4032,
    $"even part (degrees 2,6,10,14) has dim {evenDim} = 64^2 (draft: S_L tensor S_L^*); odd part (1,5,9,13) has dim {oddDim} = 2*C(64,2) (draft: Lambda^2 S_L + Lambda^2 S_R); dimension agreement only");
Add("draft:eq-3.27-coverage", !draft327Overlap && uncovered327.Count == 0 && dim327 == 16384,
    $"the four sums with upper limits 3,3,3,2 cover each degree 0..14 exactly once; total {dim327} = 128^2 = dim u(64,64)");
Add("draft:eq-3.27-factor-pattern", mismatch327.Count == 0,
    mismatch327.Count == 0
        ? "computed u(64,64) for the Hermitian form whose adjoint is 'canonical automorphism composed with reversal' = real degrees 1,2 mod 4 plus i times degrees 0,3 mod 4 = draft eq 3.27; all 15 degrees agree"
        : $"degrees where draft eq 3.27 disagrees with computation: [{string.Join(",", mismatch327)}]");
Add("draft:eq-3.27-alternative-reading-recorded", mismatch327Alt.SequenceEqual(new[] { 1, 3, 5, 7, 9, 11, 13 }),
    $"if 'adjoint' were read as reversal alone, the unitary algebra is the other u(64,64) (real degrees 2,3 mod 4); draft eq 3.27 would then be wrong at degrees [{string.Join(",", mismatch327Alt)}]; the draft's own words select the first reading");

// Draft eqs 3.21-3.22: closure of Lambda^2 and of the even part, via the pairwise table.
bool ClosedSet(Func<int, bool> member)
{
    var blades = target.Blade;
    for (var i = 0; i < blades.Length; i++)
    {
        if (!member(BitOperations.PopCount((uint)i)))
        {
            continue;
        }

        for (var j = 0; j < blades.Length; j++)
        {
            if (!member(BitOperations.PopCount((uint)j)))
            {
                continue;
            }

            var anti = (BitOperations.PopCount((uint)(target.Comm[i] & j)) & 1) != 0;
            if (anti && !member(BitOperations.PopCount((uint)(i ^ j))))
            {
                return false;
            }
        }
    }

    return true;
}

Add("draft:eq-3.21-bivectors", ClosedSet(k => k == 2) && Binom(n, 2) == 91,
    "degree-2 blades close under the commutator; 91 = dim so(7,7)");
Add("draft:eq-3.22-even-part", ClosedSet(k => (k & 3) == 2) && evenDim == 4096,
    "degrees 2,6,10,14 close under the commutator; 4096 = dim gl(64,R); they are the even elements of both so(64,64) and sp(128,R)");
Add("draft:eq-3.26-closed", ClosedSet(k => draft326.Contains(k)),
    "the draft's eq 3.26 degree set closes under the commutator");
Add("control:non-algebra-degree-set", !ClosedSet(k => k == 1 || k == 3),
    "negative control: degrees {1,3} do not close under the commutator");

// Chirality halves are null for the symmetric form: H_minus is an odd blade.
Add("draft:eq-3.24-weyl-halves-null", (fm.BladeDegree & 1) == 1 && (fp.BladeDegree & 1) == 1 && fm.RealBilinearSymmetry == "symmetric" && fp.RealBilinearSymmetry == "antisymmetric",
    $"both invariant bilinear forms are odd blades (degrees {fm.BladeDegree}, {fp.BladeDegree}) so they pair opposite chiralities and each Weyl half is null; exactly one (up to scale) is symmetric, matching the draft's split metric 3.24");

// u(64,64) versus the real algebra: trace-form signatures.
var pReal = t.ClosedPhasePatterns.Single(p => p.ImaginaryDegreeClassesMod4 == "{}");
var pU = t.ClosedPhasePatterns.Single(p => p.ImaginaryDegreeClassesMod4 == "{0,3}");
var pUAlt = t.ClosedPhasePatterns.Single(p => p.ImaginaryDegreeClassesMod4 == "{0,1}");
var pTw = t.ClosedPhasePatterns.Single(p => p.ImaginaryDegreeClassesMod4 == "{1,3}");
Add("target:u6464-not-inside-real-algebra",
    pReal.TracelessTraceFormPositive == 8255 && pReal.TracelessTraceFormNegative == 8128
    && pU.TracelessTraceFormPositive == 8192 && pU.TracelessTraceFormNegative == 8191
    && pUAlt.TracelessTraceFormPositive == 8192 && pUAlt.TracelessTraceFormNegative == 8191,
    $"tr(XY) on traceless parts: real algebra (+{pReal.TracelessTraceFormPositive},-{pReal.TracelessTraceFormNegative}) = sl(128,R); draft's algebra (+{pU.TracelessTraceFormPositive},-{pU.TracelessTraceFormNegative}) = su(64,64); a 16384-dim real subalgebra of R(128) is R(128) itself, whose derived algebra has a different Killing signature, so u(64,64) is not a subalgebra of the real Clifford algebra; it lives only in the complexification");
Add("target:grade-twisted-real-form",
    pTw.TracelessTraceFormPositive == pReal.TracelessTraceFormPositive && pTw.TracelessTraceFormNegative == pReal.TracelessTraceFormNegative,
    $"the fourth closed pattern (i on odd degrees) has trace-form signature (+{pTw.TracelessTraceFormPositive},-{pTw.TracelessTraceFormNegative}), the same as gl(128,R)");

// Objection: exact equivariant real-linear bijection in all three 14-dimensional signatures.
bool Bijection(CaseResult c) =>
    c.FormMinus.ExteriorToUnitaryEquivariantUnderBivectors && c.FormMinus.ExteriorToUnitaryEquivariantUnderVectorTwistedConjugation
    && c.FormPlus.ExteriorToUnitaryEquivariantUnderBivectors && c.FormPlus.ExteriorToUnitaryEquivariantUnderVectorTwistedConjugation
    && c.FormMinus.UnitaryRealPhaseBladeCount + c.FormMinus.UnitaryImaginaryPhaseBladeCount == c.BladeCount
    && c.FormPlus.UnitaryRealPhaseBladeCount + c.FormPlus.UnitaryImaginaryPhaseBladeCount == c.BladeCount;

var c014 = Case(0, 14);
var c140 = Case(14, 0);
Add("objection:real-equivariant-bijection-7-7", Bijection(t),
    "e_I (as a k-form) -> phase(k) e_I is a real-linear bijection from the real exterior algebra of R^(7,7) (dim 16384) onto u(64,64) (dim 16384), exactly equivariant for so(7,7) and for vector conjugations; no complexification of the exterior algebra is used");
Add("objection:real-equivariant-bijection-definite", Bijection(c014) && Bijection(c140)
    && c014.FormMinus.UnitaryLieAlgebra == "u(128,0)" && c140.FormPlus.UnitaryLieAlgebra == "u(128,0)",
    "the same map is an exact equivariant real-linear bijection from the real exterior algebra of R^14 onto u(128) in both definite sign conventions (0,14) and (14,0)");
var d014 = c014.ClosedPhasePatterns.Single(p => p.Identification.Contains("u(128,0)"));
var d014Real = c014.ClosedPhasePatterns.Single(p => p.ImaginaryDegreeClassesMod4 == "{}");
Add("objection:not-a-lie-algebra-isomorphism",
    d014.TracelessTraceFormPositive == 0 && d014.TracelessTraceFormNegative == 16383
    && d014Real.TracelessTraceFormPositive == 8255,
    $"what does fail in every signature: the bijection is not a Lie-algebra (or associative-algebra) map onto the real Clifford algebra. Definite case: su(128) trace form (+{d014.TracelessTraceFormPositive},-{d014.TracelessTraceFormNegative}) versus sl(128,R) (+{d014Real.TracelessTraceFormPositive},-{d014Real.TracelessTraceFormNegative}); split case: see target:u6464-not-inside-real-algebra");
Add("objection:real-clifford-algebra-identification",
    c014.RealAlgebra == "R(128)" && c140.RealAlgebra == "H(64)" && t.RealAlgebra == "R(128)",
    "the objection's parenthesis 'real Clifford algebra in dimension 14 is the 128x128 real matrices' holds for signatures (7,7) and (0,14) and fails for (14,0), where it is H(64)");

// Exact witness: the adjoint action of the unitary group does not preserve form degree.
var witnessOk = false;
var witnessDetail = "no witness found";
for (var tm = 0; tm < target.Blade.Length && !witnessOk; tm++)
{
    if (BitOperations.PopCount((uint)tm) != 3)
    {
        continue;
    }

    var eT = target.Blade[tm];
    if (Mono.Ratio(Mono.Mul(eT, eT), target.Blade[0]) != 0)
    {
        continue;
    }

    for (var g = 0; g < n; g++)
    {
        if ((tm & (1 << g)) != 0)
        {
            continue;
        }

        var eg = target.Blade[1 << g];
        // g = (1 + i e_T)/sqrt2 = exp(i pi/4 e_T) with i e_T in u(64,64);
        // g e_g g^-1 = (1/2)(1 + i e_T) e_g (1 - i e_T) = i e_T e_g when e_T e_g e_T = -e_g.
        var sandwich = Mono.Mul(Mono.Mul(eT, eg), eT);
        var prod = Mono.Mul(eT, eg);
        var targetMask = tm | (1 << g);
        if (Mono.Ratio(sandwich, eg) == 2 && Mono.Ratio(prod, target.Blade[targetMask]) is 0 or 2
            && fm.UnitaryPhaseByDegree[3] == "i" && fm.UnitaryPhaseByDegree[1] == "1" && fm.UnitaryPhaseByDegree[4] == "i")
        {
            witnessOk = true;
            witnessDetail = $"T = mask {tm} (degree 3, e_T^2 = +1, i e_T in u(64,64)); U = exp(i pi/4 e_T) is in U(64,64) and U e_{g} U^-1 = i e_T e_{g}, a degree-4 generator: the full unitary adjoint action moves the degree-1 image into the degree-4 image, so the identification with forms is equivariant for the spin group only";
            break;
        }
    }
}

Add("objection:unitary-adjoint-does-not-preserve-degree", witnessOk, witnessDetail);

// ---------------------------------------------------------------------------
// Verdicts.
// ---------------------------------------------------------------------------
var internalOk = checks.Where(c => !c.CheckId.StartsWith("draft:eq-3.26-degree", StringComparison.Ordinal)
        && !c.CheckId.StartsWith("draft:eq-3.27-factor", StringComparison.Ordinal)
        && !c.CheckId.StartsWith("draft:eq-3.27-coverage", StringComparison.Ordinal)
        && !c.CheckId.StartsWith("draft:eq-3.26-dimension", StringComparison.Ordinal))
    .All(c => c.Passed);
var draftConfirmed = mismatch326.Count == 0 && mismatch327.Count == 0 && dim326 == 8128 && dim327 == 16384 && !draft327Overlap;
var bijectionExists = Bijection(t);
var terminalStatus = !internalOk
    ? "internal-check-failed"
    : (draftConfirmed ? "draft-eq-3.26-3.27-confirmed-all-degrees" : "draft-eq-3.26-3.27-mismatch-recorded")
      + (bijectionExists
          ? "-real-spin-equivariant-identification-with-exterior-algebra-exists"
          : "-real-spin-equivariant-identification-not-established");

var objection = new Dictionary<string, object>
{
    ["source"] = "published response, section 3.1 (definite signature, gauge group U(128))",
    ["statementA"] = "fibers of the adjoint bundle and of the real exterior algebra both have real dimension 2^14",
    ["statementAVerdict"] = "true in every 14-dimensional signature (computed: 16384 phase-adjusted blades form a real basis)",
    ["statementB"] = "after complexifying both sides they are isomorphic (both are the complex 128x128 endomorphisms)",
    ["statementBVerdict"] = "true (computed: blades are a complex basis of the 128x128 complex matrices)",
    ["statementC"] = "without complexification the adjoint bundle is in general not isomorphic to the real exterior algebra bundle",
    ["statementCVerdict"] = "fails as a statement about real vector bundles associated to the spin frame bundle: an explicit real-linear, spin-equivariant bijection exists in (7,7), (0,14) and (14,0) (computed exactly; proof in STUDY.md). The draft's bundle is induced from the spin frame bundle (eq 3.32), so this is the relevant sense for identifying sections of ad with real differential forms",
    ["statementD"] = "reason given: there is no natural vector space isomorphism between u(128) and the real Clifford algebra in dimension 14, which is the 128x128 real matrices",
    ["statementDVerdict"] = "fails as literally worded: X -> (anti-self-adjoint part of X) + i (self-adjoint part of X) is a basis-free real-linear bijection from the real Clifford algebra onto the unitary Lie algebra, equivariant for the whole Pin group. It holds only under stronger readings: no isomorphism of Lie algebras or associative algebras (computed Killing signatures differ), and no identification equivariant for the full unitary adjoint action that preserves form degree (exact witness)",
    ["statementE"] = "therefore the operator of the draft's section 8 cannot be defined without complexification",
    ["statementEVerdict"] = "not settled here. This audit removes the stated premise (non-isomorphism) but does not test whether any particular contraction used to build that operator maps the real form u(64,64) to itself. That is a separate computation",
    ["signatureDependence"] = "none for statements A-D: the equivariant real bijection and the failure of Lie-algebra isomorphism occur identically in split and definite signature. Only the name of the unitary algebra changes: u(64,64) in (7,7), u(128) in the definite cases",
};

var notes = new[]
{
    "Proof (not only computation): the H-adjoint is an antilinear anti-involution of the complex Clifford algebra preserving the real span of blades and each form degree; every real blade is an eigenvector with eigenvalue +-1; so u(H) = (real anti-self-adjoint blades) + i (real self-adjoint blades). Multiplication by i commutes with the adjoint action of spin, and the blade basis identifies degree-k Clifford elements with k-forms equivariantly (Chevalley map). Hence the map is a real equivariant bijection.",
    "Inference (not computed): the invariant Hermitian forms are the real span of H_minus and H_plus; all nonzero members have signature (64,64) and are conjugate to H_minus by the chiral phase rotation exp(i theta omega / 2), which commutes with spin. For forms strictly between the two endpoints the unitary algebra is not a sum of pure degree pieces (odd degree k mixes with 14-k).",
    "Draft wording slip (inference): eq 3.26 is followed by 'the non-compact real group Spin(64,64) inside Cl_R(7,7)'. The group inside R(128) with Lie algebra so(64,64) is the identity component of O(64,64); Spin(64,64) is its double cover and has no faithful 128-dimensional representation.",
    "The underbrace identifications in eq 3.26 are checked by dimension only (4096 and 4032).",
    "No physical claim is made or implied; this is algebra about the draft's own statements.",
};

var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };
var passed = checks.Count(c => c.Passed);
var full = new Dictionary<string, object>
{
    ["schemaVersion"] = 1,
    ["phase"] = 630,
    ["phaseId"] = "phase630-draft-unitary-form-degree-decomposition-audit",
    ["terminalStatus"] = terminalStatus,
    ["arithmetic"] = "exact: monomial matrices with entries in {0, +-1, +-i}; integer mask and phase-exponent arithmetic only",
    ["draftEq326"] = new Dictionary<string, object>
    {
        ["draftDegrees"] = draft326.OrderBy(k => k).ToArray(),
        ["computedDegrees"] = Enumerable.Range(0, n + 1).Where(k => fm.AdjointSignByDegree[k] == -1).ToArray(),
        ["mismatchDegrees"] = mismatch326.ToArray(),
        ["draftDimension"] = dim326,
        ["computedDimension"] = dimSoComputed,
        ["expectedDimension"] = 8128,
        ["invariantFormSignature"] = new[] { fm.SignaturePlus, fm.SignatureMinus },
        ["verdict"] = mismatch326.Count == 0 ? "correct-at-every-degree" : "mismatch",
    },
    ["draftEq327"] = new Dictionary<string, object>
    {
        ["readingR1"] = "four direct sums with upper limits 3,3,3,2 as typeset; adjoint = canonical automorphism composed with reversal (the draft's words)",
        ["readingR1MismatchDegrees"] = mismatch327.ToArray(),
        ["readingR1Verdict"] = mismatch327.Count == 0 ? "correct-at-every-degree" : "mismatch",
        ["readingR2"] = "same sums, adjoint read as reversal alone (other invariant Hermitian form, also signature (64,64))",
        ["readingR2MismatchDegrees"] = mismatch327Alt.ToArray(),
        ["readingR2Verdict"] = "draft pattern wrong at every odd degree under this reading; reading not supported by the draft's wording",
        ["readingR3"] = "fourth sum upper limit 3 instead of 2: adds only degree 15, which is empty; identical to R1",
        ["draftDimension"] = dim327,
        ["expectedDimension"] = 16384,
        ["hermitianForm"] = $"H = {fm.UnitFactor} * blade of degree {fm.BladeDegree} (product of the seven negative generators), signature ({fm.SignaturePlus},{fm.SignatureMinus})",
    },
    ["perDegreeTable"] = table,
    ["naturalRealLieAlgebras"] = new Dictionary<string, object>
    {
        ["allRealBlades"] = "gl(128,R), dim 16384",
        ["skewForSymmetricForm"] = $"{fm.RealLieAlgebra}, dim {fm.RealSkewBladeCount}, degrees 1,2 mod 4",
        ["skewForAntisymmetricForm"] = $"{fp.RealLieAlgebra}, dim {fp.RealSkewBladeCount}, degrees 2,3 mod 4",
        ["evenPartOfEither"] = $"gl(64,R), dim {evenDim}, degrees 2 mod 4",
        ["bivectors"] = "so(7,7), dim 91",
        ["unitary"] = "u(64,64) is not a subalgebra of R(128); it is a real form of the complexified algebra, realized as anti-Hermitian elements for either invariant Hermitian form (two distinct copies, both containing so(7,7))",
    },
    ["objection"] = objection,
    ["cases"] = cases,
    ["notes"] = notes,
    ["checks"] = checks,
    ["checkCount"] = checks.Count,
    ["passedCheckCount"] = passed,
    ["promotedPhysicalMassClaimCount"] = 0,
};

var summary = new Dictionary<string, object>
{
    ["schemaVersion"] = 1,
    ["phase"] = 630,
    ["phaseId"] = "phase630-draft-unitary-form-degree-decomposition-audit",
    ["terminalStatus"] = terminalStatus,
    ["draftEq326Verdict"] = mismatch326.Count == 0 ? "correct-at-every-degree" : "mismatch",
    ["draftEq326MismatchDegrees"] = mismatch326.ToArray(),
    ["draftEq327Verdict"] = mismatch327.Count == 0 ? "correct-at-every-degree-under-the-draft's-stated-adjoint" : "mismatch",
    ["draftEq327MismatchDegrees"] = mismatch327.ToArray(),
    ["draftEq327AlternativeReadingMismatchDegrees"] = mismatch327Alt.ToArray(),
    ["realSpinEquivariantBijectionExteriorAlgebraToU6464"] = bijectionExists,
    ["realSpinEquivariantBijectionInDefiniteSignature"] = Bijection(c014) && Bijection(c140),
    ["u6464InsideRealCliffordAlgebra"] = false,
    ["objectionStatementCVerdict"] = objection["statementCVerdict"],
    ["objectionStatementEVerdict"] = objection["statementEVerdict"],
    ["perDegreeTable"] = table,
    ["controls"] = cases.Select(c => new Dictionary<string, object>
    {
        ["case"] = c.Label,
        ["realAlgebra"] = c.RealAlgebra,
        ["expectedRealAlgebra"] = c.ExpectedRealAlgebra,
        ["formMinus"] = $"{c.FormMinus.RealLieAlgebra} / {c.FormMinus.UnitaryLieAlgebra}",
        ["formPlus"] = $"{c.FormPlus.RealLieAlgebra} / {c.FormPlus.UnitaryLieAlgebra}",
    }).ToArray(),
    ["checks"] = checks,
    ["checkCount"] = checks.Count,
    ["passedCheckCount"] = passed,
    ["promotedPhysicalMassClaimCount"] = 0,
};

const string studyRel = "studies/phase630_draft_unitary_form_degree_decomposition_audit_001";
var outDir = Directory.Exists(studyRel)
    ? Path.Combine(studyRel, "output")
    : Path.Combine(Directory.GetCurrentDirectory(), "output");
Directory.CreateDirectory(outDir);
File.WriteAllText(Path.Combine(outDir, "draft_unitary_form_degree_decomposition_audit.json"), JsonSerializer.Serialize(full, options) + "\n");
File.WriteAllText(Path.Combine(outDir, "draft_unitary_form_degree_decomposition_audit_summary.json"), JsonSerializer.Serialize(summary, options) + "\n");

foreach (var c in checks.Where(c => !c.Passed))
{
    Console.WriteLine($"FAILED {c.CheckId}: {c.Detail}");
}

Console.WriteLine($"eq 3.26 mismatch degrees: [{string.Join(",", mismatch326)}]; eq 3.27 mismatch degrees: [{string.Join(",", mismatch327)}]");
Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {passed}/{checks.Count}");
return internalOk ? 0 : 1;
