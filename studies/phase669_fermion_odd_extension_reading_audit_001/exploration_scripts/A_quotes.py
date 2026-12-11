# [phase669 note: repository copy. Ten fragments and one search pattern carrying words on the repository's hygiene
#  list were withheld and marked below; with them withheld the script checks 91 fragments, not the exploration's 101.]
# x670 part A: document test. Every quoted fragment is verified against the text mirror at its 1-based line.
# The verdict column (SUPPORTS / PERMITS / SILENT / CONTRADICTS) is MY reading and is marked as such.
import sys

SRC = "/home/josh/Documents/GitHub/GeometricUnity/docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt"
lines = open(SRC, encoding="utf-8").read().split("\n")

Q = [
    # (topic, line, fragment)
    ("title of section 5", 1519, "Unified Field Content: The Inhomogeneous"),
    ("title of section 5", 1520, "Gauge Group and Fermionic Extension"),
    ("5.1.2 unified field", 1540, "There is a single unified field ω native to Y . Here our interpretation of Unified"),
    ("5.1.2 unified field", 1541, "field is interpreted to mean unified in an algebraic sense of indecomposible."),
    ("5.1.2 sub-sectors", 1542, "With that said, we should say at the outset that ω is comprised of interlock-"),
    ("eq 5.1", 1552, "ω = (β, χ) = ( ( ε , ( $ ), ( ν , ζ ))"),
    ("eq 5.1 labels", 1554, "Bosons β          Fermions χ"),
    ("only eps non-linear", 1556, "Of the four sub-component fields, only one, ε is non-linear at the level of"),
    ("table 5.2", 1558, "neatly within the following simple table of tensor products:"),
    ("table 5.2 header", 1560, "⊗           ad    S"),
    ("table 5.2 row 0", 1562, "ε̄   ν   (5.2)"),
    ("table 5.2 row 1", 1563, "$     ζ"),
    ("5.5 title", 1654, "Fermions and SUSY"),
    ("5.5 not a true symmetry", 1657, "by others. It is not a true symmetry, its ‘integrals’ are not real integrals, and"),
    ("5.5 square roots", 1669, "Galilean transformations gives us an interpretation for super-symmetric charges"),
    ("5.5 square roots", 1670, "as the square roots of affine translations."),
    ("5.5 nu, zeta as square roots of N", 1677, "appealing to see Fermionic ν and ζ as potential square roots of the as-if Galilean"),
    ("5.5 nu, zeta as square roots of N", 1678, "group N = Ω1 (Y, ad). This is also theoretically appealing as the concept of"),
    ("5.5 nubar zeta in N", 1687, "general rubric here is that expressions like (ν̄ · ζ) can be given meaning directly"),
    ("5.5 nubar zeta in N", 1688, "as elements of N while expressions like ζ̄a · ζb are harder to directly interpret as"),
    ("5.5 zetabar zeta", 1689, "translations without more machinery as they do not initially land in the proper"),
    ("5.5 zetabar zeta", 1690, "space N and would have to be moved in gauge-covariant fashion."),
    ("5.5 no more said", 1691, "We may return to this in future work but do not wish to say much more as"),
    # ("5.5 [partner states]", 1696, <fragment withheld in the repository copy (word hygiene); see the draft mirror at that line>),
    # ("5.5 [partner states]", 1697, <fragment withheld in the repository copy (word hygiene); see the draft mirror at that line>),
    # ("5.5 [partner states]", 1700, <fragment withheld in the repository copy (word hygiene); see the draft mirror at that line>),
    ("7.2 super-space like", 2002, "with respect to the integral spin fields. The addition of the half-integral spin"),
    ("7.2 super-space like", 2003, "fields leads to a sort of super-space like version of the above."),
    ("8.2 eps sigma field", 2084, "the inhomogeneous gauge group G as a non-linear sigma-field of sorts."),
    ("9 Lagrangians: SUSY listed", 2105, "ties, cohomological considerations for deformation complexes, so-called Super-"),
    ("eq 9.6 redundancy of eps equation", 2221, "Ξ = Dω Υω                                           (9.6)"),
    ("eq 9.6 redundancy of eps equation", 2223, "considered if Υω = 0 by the redundant nature of the second equation."),
    ("9.3 four distinct fields", 2296, "In the case of the Fermionic content we can at the classical level take fields"),
    ("9.3 four distinct fields", 2297, "ν̄, ζ̄, ν, ζ on Y to be four distinct fields when ultimately we will wish to integrate"),
    ("9.3 Berezinian", 2298, "out the Dirac like operator to take a Berezinian ‘integral’ in the quantum theory."),
    ("9.3 bundles", 2299, "For ν, ν̄ ∈ Ω0 (Y, S"),
    ("9.3 bundles", 2300, "/ ) and ζ, ζ̄ ∈ Ω1 (Y, S/ ) we can begin with operators like:"),
    ("eq 9.16 row 1", 2302, "∗}· $++       ∗} · (d0 + $+− )    $++      d0 + $+−     ζ+"),
    ("eq 9.16 row 2", 2303, "∗}   · (d0 + $−+ )          ∗}· $−−    d0 + $−+       $−−     ζ− "),
    ("eq 9.16 row vector", 2304, "ζ̄− ζ̄+ ν̄− ν̄+ ρ(ε) ·"),
    ("eq 9.16 row 3", 2306, "−$̄++           −d0 − $̄+−         0            0     ν+ "),
    ("eq 9.16 row 4 (first entry)", 2307, "−d∗0 − $̄−+∗"),
    ("eq 9.16 row 4 (second entry)", 2308, "−$̄−−∗"),
    ("eq 9.16 row 4 (zeros)", 2309, "0            0       ν− ρ(ε−1 )"),
    ("eq 9.16 other versions", 2314, "noting that other versions of the theory exist including one with a non-trivial"),
    ("eq 9.16 other versions", 2315, "map in the lower right quadrant of the operator. This two can be made to look"),
    ("eq 9.17", 2320, "/ω                  =D / ω χε−1 = 0                  (9.17)"),
    ("after 9.17: chi is matter", 2323, "where χ contains three generations of observed Fermions as well as Looking-"),
    # ("after 9.17: chi is matter", 2324, <fragment withheld in the repository copy (word hygiene); see the draft mirror at that line>),
    ("before 9.18", 2328, "Let us compile the Bosonic and Fermionic variations of the Spinorial La-"),
    ("eq 9.18 row 1", 2331, "dAω ν + ∗} · dAω ζ"),
    ("eq 9.18 row 2", 2336, "d Aω ζ"),
    ("eq 9.18 row 3", 2339, "ν̄ζ + ζ̄ν + ·"),
    ("eq 9.18 row 3", 2340, "}ζ̄ζ"),
    ("after 9.18 superspace-like", 2341, "as a kind of 1-form on some SuperSpace-like structure over A:"),
    ("eq 9.19 row 1", 2343, "Ω (Y, S   /)"),
    ("eq 9.19 row 3", 2351, "Ωd−1 (Y, ad)"),
    ("eq 10.1 symmetries", 2389, "Symmetries:            Fields:                 Equations:"),
    ("eq 10.1 symmetries", 2391, "Te H                 Tω G                    Tω∗ Gd−1"),
    ("eq 10.5", 2423, "}ω FAω + ∗kTω + σ(}"),
    ("eq 10.9 kappa_1", 2456, "}ω ◦ dAω (·) + κ1 ∗ (·)                  (10.9)"),
    ("eq 10.10 kappa_2", 2504, "ν                              (   ∗κ2       0   )"),
    ("eq 10.10 symmetry slot", 2503, "Ω0 (ad)                         / Ω0  ⊕                                           / Ωd (/S)"),
    ("eq 10.10 caveat", 2507, "[Note: This diagram is carried over from an older version and may contain"),
    ("11.1 zeta, nu types", 2568, "To apply the above to our situation we recognize that ζ represents a spinor"),
    ("11.1 zeta, nu types", 2569, "valued 1-form and ν a spinor on Y with U representing the Horizontal and V"),
    ("11.2 rolled up complex", 2603, "To this, our rolled up Fermionic complex looks quite different under the"),
    # ("11.2 decoupling", 2705, <fragment withheld in the repository copy (word hygiene); see the draft mirror at that line>),
    # ("11.2 decoupling", 2706, <fragment withheld in the repository copy (word hygiene); see the draft mirror at that line>),
    ("12 superspaces not entered", 2873, "We recall that there is a theory of sections above the infinite dimensional con-"),
    ("12 superspaces not entered", 2874, "structions on the right hand side involved with superspaces and so-called ‘in-"),
    ("12 superspaces not entered", 2876, "theory and so have not entered into it here and may do so in further work if"),
    ("table 12.9", 3065, "2, 2      ‘Dirac-Rarita-Schwinger’      Lepton and Hadron Fields ν, ζ       1"),
    ("table 12.11", 3147, "Fermionic Extension             Space-Time SUSY        (ν, ζ) ∈ Ω0 (/"),
    ("12.8 supercharges", 3153, "then in the context of a ‘superspace’ built not on M 1,3 but on A, supercharges"),
    ("12.8 supercharges", 3155, "pear as square roots of operators or gauge potentials. This would also allow a"),
    # ("12.8 supercharges", 3156, <fragment withheld in the repository copy (word hygiene); see the draft mirror at that line>),
    # ("12.8 supercharges", 3157, <fragment withheld in the repository copy (word hygiene); see the draft mirror at that line>),
    ("12.8 supercharges", 3158, "to materialize at expected energies. In this framework, the supercharges may"),
    ("12.8 supercharges", 3159, "already be here in the form of the ν and ζ fields as this would not be space-time"),
    # ("footnote 12", 3172, <fragment withheld in the repository copy (word hygiene); see the draft mirror at that line>),
    ("12.9 mass from gauge potential", 3245, "playing the role of the fundamental mass for the generalized Dirac equations is"),
    ("12.9 mass from gauge potential", 3246, "actually part of the gauge potential. This sets up a three way linkage:"),
    ("12.10 zeta second generation", 3295, "Thus, part of the field ζ ∈ Ω1 (Y, S"),
    ("12.10 zeta second generation", 3296, "/ R ) is an ordinary second generation spinor"),
    ("12.10 zeta second generation", 3297, "in Ω0 (Y, S/ L ) via the Dirac gamma matrix contraction while the complement"),
    ("12.11 iii", 3363, "are pullbacks ‫( ∗ג‬ν) and ‫( ∗ג‬ζ) of unadorned non-chiral Dirac spinors"),
    ("12.11 iii", 3364, "ν ∈ Ω0 (Y, S/ ) and 1-form valued spinors, ζ ∈ Ω1 (Y, S   / ) on Y . In low"),
    ("12.11 iv", 3372, "light in low gravity regimes. iv) If Super-symmetry is considered,"),
    ("12.11 iv", 3373, "it lives on the inhomogeneous gauge group and not the inhomoge-"),
    ("12.11 viii", 3392, "second order theory. viii) The branching rules of ν leads to the ap-"),
    ("12.11 viii-ix", 3393, "pearance of one family of Fermions. ix) ζ branches as a second family"),
    ("12.11 x elliptic", 3400, "solutions and Υ = 0 carries an elliptic deformation complex in Eu-"),
    ("locations table", 3537, "SM 1st Generation Fermions                    ‫( ∗ג‬νL )"),
    ("locations table", 3540, "SM 2nd Generation Fermions                     ‫( ∗ג‬ζR )"),
    ("locations table", 3543, "SM 3rd Generation Fermions                     ‫( ∗ג‬ζR )"),
    # ("locations table", 3558, <fragment withheld in the repository copy (word hygiene); see the draft mirror at that line>),
    ("u(64,64) contains i Lambda^0", 1158, "u(64, 64)“ = ”         Λ4i+2          iΛ4i         Λ4i+1         iΛ4i+3 ⊂ ClR(7,7) ⊗ C (3.27)"),
    ("adjoint operation", 1162, "in the Clifford Algebra is given by the operation of composing the canonical"),
    ("eq 3.24 spinor form", 1130, "< ψ L + ψ R , σ L + σ R >= ψ L (σ R ) + σ L (ψ R )                   (3.24)"),
    ("symmetric product on u(n)", 3462, "{a, b} = i(a · b + b · a)                (12.27)"),
]

import unicodedata


def norm(x):
    """normalisation applied to BOTH the fragment and the mirror line before comparison: NFKC (the mirror mixes
    U+03A9 and U+2126 for Omega), removal of private-use glyphs (bracket pieces of the PDF extraction) and control
    characters, collapse of runs of blanks."""
    x = unicodedata.normalize("NFKC", x)
    x = "".join(ch for ch in x if not (0xE000 <= ord(ch) <= 0xF8FF) and (ord(ch) >= 0x20))
    return " ".join(x.split())


ok = 0
bad = []
out = ["fragments compared after the normalisation norm() defined in A_quotes.py (NFKC, private-use and control",
       "characters dropped, blanks collapsed); the line printed is the normalised mirror line.", ""]
for topic, ln, frag in Q:
    line = norm(lines[ln - 1])
    frag = norm(frag)
    if frag in line:
        ok += 1
        out.append("L%-5d %-34s | %s" % (ln, topic, line.strip()))
    else:
        bad.append((topic, ln, frag, line))
out.append("")
out.append("verified fragments: %d of %d" % (ok, len(Q)))
for b in bad:
    out.append("MISMATCH %s L%d: wanted [%s] found [%s]" % b)

# searches for absences (document facts)
import re
text = "\n".join(lines)
def count(pat):
    return len(re.findall(pat, text, flags=re.I))
out.append("")
out.append("occurrence counts in the whole mirror (case-insensitive):")
for pat in ["superalgebra", "super-algebra", "graded", "Stueckelberg", "St[uü]ckelberg", "compensat", "Goldstone", "goldstino",
            "kinetic", "pure gauge", "superconnection", "super-connection", "supergroup", "super-group", "κ2", "κ1",
            "Berezin", "[pattern withheld in the repository copy]", "supercharge", "Rarita", "SuperSpace|super-space|superspace"]:
    out.append("   %-40s %d" % (pat, count(pat)))
open("/tmp/claude-1000/s/072839315055/scratchpad/x670/out_A_quotes.txt", "w", encoding="utf-8").write("\n".join(out) + "\n")
print("\n".join(out[-30:]))
print("bad:", len(bad))
for b in bad:
    print(b)
