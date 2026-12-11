# x670 part E3 supplement: more (a,b) samples for the Lorentzian analogue (exact, sympy).
import sys
import sympy as sp
import E_consequences as E
E.OUT.clear()
E.P("x670 E3 supplement: Cl(3,1), L = -psibar_J [G^{JAB} d_A + a G^{JB} + b g^{JB}] psi_B, rest frame; Gram = v^dagger (dQ/dE) v")
res = {}
for (a, b) in ((-1, 2), (2, 1), (5, -3), (-144, 2808), (7, 0), (0, -5), (3, 3)):
    res[(a, b)] = E.lorentzian_health(sp.Integer(a), sp.Integer(b), "sample:")
opp = 0
tot = 0
for (a, b), summ in res.items():
    signs = set()
    for r, mult, txt in summ:
        if "(+0, -" in txt:
            signs.add("-")
        elif ", -0," in txt:
            signs.add("+")
        else:
            signs.add("mixed:" + txt)
    if b != 0:
        tot += 1
        if signs == {"+", "-"}:
            opp += 1
    E.P("   (a,b) = (%d,%d): set of Gram signs over all shells: %s" % (a, b, sorted(signs)))
E.P("samples with b != 0 showing BOTH signs (one shell of each sign): %d of %d" % (opp, tot))
open("/tmp/claude-1000/s/072839315055/scratchpad/x670/out_E3_more.txt", "w").write("\n".join(E.OUT) + "\n")
