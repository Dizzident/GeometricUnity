#!/usr/bin/env python3
"""x668 S12: PROOF that K0 is definite on a whole interval (0, rho_end] (eps = -1, side T), not only at sample points.
With G = s E on the sector (E positive definite, s = +-1), x = x0, rho = x^2:
     -s x K0(x) = (15/2) E - s x C_s - x^2 E (H_op + 48) + 360 x^2 E ,     E (H_op + 48) >= 0   (spec H_op in [-48, 624]).
On [x_i, x_j] :  -s x K0 >= R(x) := (15/2) E - s x C_s - x^2 E(H_op+48) + 360 x_i^2 E, which is concave in x (Loewner order),
R(x_i) = -s x_i K0(x_i) > 0, and R(x_j) = -s x_j K0(x_j) - 360 (rho_j - rho_i) E.  Hence:
     K0 definite at rho_i  and  [K0 with c replaced by c - 360 (rho_j - rho_i)/rho_j] definite (same sign) at rho_j
     ==>  K0 definite on the whole interval [rho_i, rho_j].
Each step is one EXACT inertia certificate. The chain starts at rho_0 = 0 (R(0) = (15/2) E > 0).
(The bound spec(H_op) >= -48 for theory I and II is x667's table S1: least eigenvalue -48 on the hook H_1.)
usage: s12_proofchain.py theory sector rho_target [theta]"""
import sys, time
from fractions import Fraction as Fr
import seclib
t0 = time.time()
theory = sys.argv[1]; s_ = int(sys.argv[2]); target = Fr(sys.argv[3]); theta = Fr(sys.argv[4]) if len(sys.argv) > 4 else Fr(2, 5)
S = seclib.Sec('T', -1, s_, theory)
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x668 S12 interval proof of definiteness, sector %s theory %s, target rho = %s (%.12f)' % (S.name, theory, target, float(target)))
def definite(rho, c):
    r = seclib.inertia_cert(S.Khat_int(rho, c))
    return r[2] and (r[0] == 0 or r[1] == 0), r
cur = Fr(0); steps = 0; fails = 0; sign = None; step = target / 4
while True:
    gap = target - cur
    if cur > 0 and gap <= target * Fr(1, 10 ** 8): break
    done = False
    for attempt in range(40):
        nxt = Fr(cur + min(step, theta * gap)).limit_denominator(10 ** 14)
        if nxt <= cur: nxt = cur + min(step, theta * gap)
        c2 = S.cval(nxt) - 360 * (nxt - cur) / nxt
        ok, r = definite(nxt, c2)
        if ok:
            sg_ = 1 if r[1] == 0 else -1
            assert sign is None or sign == sg_
            sign = sg_; step = (nxt - cur) * Fr(8, 5); cur = nxt; steps += 1; done = True; break
        fails += 1; step = min(step, theta * gap) / 2
    if not done:
        P('   chain stuck at rho = %.12f (gap %.3e)' % (float(cur), float(gap))); break
    if steps % 5 == 0: P('   step %d: definite on (0, %.12f]  (%.0fs)' % (steps, float(cur), time.time() - t0))
P('PROVED: K0 is %s definite on the whole interval 0 < rho <= %s = %.12f  (%d certified steps, %d rejected trial steps, %.0fs)' % (
    'positive' if sign == 1 else 'negative', cur, float(cur), steps, fails, time.time() - t0))
open(seclib.DIR + 'out_s12_proofchain_%s_sec%d.txt' % (theory, s_), 'w').write('\n'.join(out) + '\n')
