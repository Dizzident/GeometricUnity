#!/usr/bin/env python3
"""x668 S8: threshold of definiteness of K0 on a sector by bisection with EXACT inertia at rational rho.
usage: s8_threshold.py side eps theory sector lo hi digits"""
import sys, time
from fractions import Fraction as Fr
import seclib
t0 = time.time()
side = sys.argv[1]; eps = int(sys.argv[2]); theory = sys.argv[3]; s_ = int(sys.argv[4]); lo = Fr(sys.argv[5]); hi = Fr(sys.argv[6]); digits = int(sys.argv[7])
S = seclib.Sec(side, eps, s_, theory)
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
def state(rho):
    r = seclib.inertia_cert(S.Khat_int(rho))
    return r
rl = state(lo); rh = state(hi)
P('=== x668 S8 threshold, sector %s theory %s: inertia at rho=%s: %s ; at rho=%s: %s' % (S.name, theory, lo, rl[:3], hi, rh[:3]))
assert rl[2] and rh[2] and (rl[0] == 0 or rl[1] == 0) and not (rh[0] == 0 or rh[1] == 0)
tol = Fr(1, 10 ** digits); nstep = 0
while hi - lo > tol:
    mid = (lo + hi) / 2
    # keep denominators short: round mid to a dyadic with enough bits
    r = state(mid); nstep += 1
    if not r[2]:
        P('   no certificate at rho = %s (margin %.2e): stopping' % (float(mid), r[3])); break
    if r[0] == 0 or r[1] == 0: lo = mid
    else: hi = mid
P('   definite for rho <= %s , not definite at rho = %s' % (lo, hi))
P('   threshold in [%.*f, %.*f]  (%d exact inertia evaluations, %.0fs) ; c there = %.6f' % (digits + 2, float(lo), digits + 2, float(hi), nstep, time.time() - t0, float(S.cval(lo))))
import mpmath
mpmath.mp.dps = digits + 10
P('   lo = %s' % mpmath.nstr(mpmath.mpf(lo.numerator) / lo.denominator, digits + 5)); P('   hi = %s' % mpmath.nstr(mpmath.mpf(hi.numerator) / hi.denominator, digits + 5))
open(seclib.DIR + 'out_s8_threshold_%s_eps%d_%s_sec%d.txt' % (side, eps, theory, s_), 'w').write('\n'.join(out) + '\n')
