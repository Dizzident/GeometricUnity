#!/usr/bin/env python3
"""x667 S4: exact threshold of definiteness of K = B_Cs + x0 B_M on the O(1,3)-invariant homogeneous blocks (eps=-1):
det of [[rho M_ee, rho C_eo],[C_oe, rho M_oo]] as an exact polynomial in rho (interpolation), factored over Q."""
import sys
from fractions import Fraction as Fr
import sympy as sy
import s4lib
eps = -1
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
r = sy.Symbol('rho')
for theory in ('I',):
    S = s4lib.Sector(eps, theory)
    for key in sorted(S.blocks):
        if key[0] != 15: continue
        idx = S.blocks[key]; n = len(idx)
        xs = []; ys = []
        for k in range(1, n + 3):
            rho = Fr(k, 97)
            M, ne = S.matrix(idx, rho, S.cval(rho), 0, True)
            for a in range(ne): M[a] = [x * rho for x in M[a]]
            xs.append(rho); ys.append(s4lib.det_frac(M))
        co = s4lib.newton_interp(xs, ys)
        pol = sy.Poly(sum(sy.Rational(c_.numerator, c_.denominator) * r ** k_ for k_, c_ in enumerate(co)), r)
        fl = sy.factor_list(pol.as_expr(), r)
        P('theory %s block (PT class 15, %s): det as polynomial in rho: degree %d ; irreducible factors (degree x multiplicity): %s' % (theory, 'k' if key[1] == 0 else 'p', pol.degree(), [(sy.Poly(f, r).degree(), m) for f, m in fl[1]]))
        for f, m in fl[1]:
            pf = sy.Poly(f, r)
            roots = [float(sy.N(x, 15)) for x in pf.real_roots()] if pf.degree() > 0 else []
            pos = sorted(x for x in roots if x > 0)
            if pf.degree() <= 4: P('     factor %s (x%d): positive real roots %s' % (f, m, pos))
            else: P('     factor of degree %d (x%d): smallest positive real roots %s' % (pf.degree(), m, pos[:4]))
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s4_threshold_class15.txt', 'w').write('\n'.join(out) + '\n')
