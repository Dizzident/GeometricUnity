#!/usr/bin/env python3
"""x668 S10: the two sides are one ODE.  Side T (xi = +om^2, stabiliser so(3)) and side S (xi = -om^2, so(1,2)) were built
from two independent geometries (different eta, different Gram signs, different invariant bases).  Claim (complexified
Lorentz rotation): det P_T(s~, sig~, om -> i om) = const x det P_S(s~, sig~, om) as polynomials, sector by sector.
Test mod two primes at random rational points: the ratio must be the same at all points.
usage: s10_TS.py eps"""
import sys, time
from fractions import Fraction as Fr
import numpy as np
import geo, seclib
from geo import P1, P2
eps = int(sys.argv[1]); t0 = time.time()
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x668 S10 analytic continuation T <-> S, eps %+d' % eps)
pts = [(Fr(3, 7), Fr(2, 5), Fr(5, 3)), (Fr(-11, 4), Fr(1, 3), Fr(7, 2)), (Fr(2), Fr(0), Fr(1, 9)), (Fr(1, 6), Fr(-3), Fr(4)), (Fr(5), Fr(7, 3), Fr(0))]
for x0 in (Fr(1, 10), Fr(2)):
    rho = x0 * x0
    for s_ in range(4):
        ST = seclib.Sec('T', eps, s_, 'I'); SS = seclib.Sec('S', eps, s_, 'I'); c = ST.cval(rho)
        res = []
        for p in (P1, P2):
            ratios = []
            for (st, sgt, om) in pts:
                f = lambda q: seclib.frac_mod(q, p)
                FT = ST.pencil_modp(p, f(st), f(sgt), (-f(om)) % p, f(x0), f(c))          # i om B with om -> i om :  -om B (real)
                F0 = SS.pencil_modp(p, f(st), f(sgt), 0, f(x0), f(c))
                FS = seclib.real_form(SS, F0, f(om) * pow(SS.Bd, p - 2, p) % p, p)
                dT = geo.det_modp(FT, p); dS = geo.det_modp(FS, p)
                ratios.append(dT * pow(dS, p - 2, p) % p if dS else None)
            res.append(len(set(ratios)) == 1 and ratios[0] not in (None, 0))
        P('x0 = %-4s sector (part %s, b=%d), dims T %d / S %d: det P_T(om -> i om) / det P_S constant over %d random rational points: mod P1 %s, mod P2 %s' % (
            x0, 'kp'[s_ // 2], s_ % 2, ST.n, SS.n, len(pts), res[0], res[1]))
P('done %.0fs' % (time.time() - t0))
open(seclib.DIR + 'out_s10_TS_eps%d.txt' % eps, 'w').write('\n'.join(out) + '\n')
