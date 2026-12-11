#!/usr/bin/env python3
"""x671 M8: interval PROOF (x668/s12 concavity chain, eps = -1, side T) that K0 of the diagonal block D_l is definite on
(0, target] in one sector, or bisection bracket of the first loss of definiteness (mode 'bisect lo hi').
Chain: K0 definite at rho_i and [K0 with c lowered by 360 (rho_j - rho_i)/rho_j] definite at rho_j  ==> definite on [rho_i, rho_j]
(uses G = sE, E > 0 [exact, M3] and E(H+48) >= 0 [M8a]).  Every step = exact inertia certificates on both index-3 blocks.
usage: m8_chain.py l sector chain target | m8_chain.py l sector bisect lo hi nsteps"""
import sys, time
from fractions import Fraction as Fr
import numpy as np
import seclib, sl
t0 = time.time(); l = int(sys.argv[1]); s_ = int(sys.argv[2]); mode = sys.argv[3]
S = sl.Sec2('T', -1, l, s_); order = np.concatenate([S.E, S.O]); t3o = S.t3[order]; blocks = [np.nonzero(t3o == t)[0] for t in (0, 1)]
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
def inertia(rho, c=None):
    K = S.Khat_int(rho, c); res = []
    for ix in blocks:
        r = seclib.inertia_cert(K[np.ix_(ix, ix)]); res.append(r)
    ok = all(r[2] for r in res); pos = sum(r[0] for r in res); neg = sum(r[1] for r in res)
    return ok, pos, neg, res
if mode == 'chain':
    target = Fr(sys.argv[4]); theta = Fr(2, 5)
    P('=== x671 M8 interval proof, %s, target rho = %s (%.10f)' % (S.name, target, float(target)))
    cur = Fr(0); steps = 0; fails = 0; sign = None; step = target / 4
    while True:
        gap = target - cur
        if gap <= 0: break
        done = False
        for attempt in range(30):
            nxt = min(target, Fr(cur + min(step, max(theta * gap, target / 10 ** 6))).limit_denominator(10 ** 10))
            if nxt <= cur: nxt = target
            c2 = S.cval(nxt) - 360 * (nxt - cur) / nxt
            ok, pos, neg, res = inertia(nxt, c2)
            if ok and (pos == 0 or neg == 0):
                sg_ = 1 if neg == 0 else -1; assert sign is None or sign == sg_
                sign = sg_; step = (nxt - cur) * Fr(8, 5); cur = nxt; steps += 1; done = True; break
            fails += 1; step = min(step, gap) / 2
        if not done: P('   chain stuck at rho = %.12f' % float(cur)); break
        P('   step %d: definite on (0, %s = %.10f]  (%.0fs)' % (steps, cur, float(cur), time.time() - t0))
    P('PROVED: K0 (diagonal block D_%d) is %s definite on %s for all 0 < rho <= %s = %.10f  (%d certified steps, %d rejected, %.0fs)' % (l, 'positive' if sign == 1 else 'negative', S.name, cur, float(cur), steps, fails, time.time() - t0))
    tag = 'chain'
else:
    lo = Fr(sys.argv[4]); hi = Fr(sys.argv[5]); nst = int(sys.argv[6])
    P('=== x671 M8 bisection for the first loss of definiteness, %s' % S.name)
    for k in range(nst):
        mid = ((lo + hi) / 2).limit_denominator(10 ** 9)
        ok, pos, neg, res = inertia(mid)
        d = ok and (pos == 0 or neg == 0)
        P('   rho = %-22s %.12f : (%d,%d)%s  blocks %s' % (mid, float(mid), pos, neg, '' if ok else ' NO-CERT', [(r[0], r[1]) for r in res]))
        if not ok: break
        if d: lo = mid
        else: hi = mid
    P('bracket (sampled; certificates at the end points): definite at rho = %.12f, not definite at rho = %.12f  (%.0fs)' % (float(lo), float(hi), time.time() - t0))
    tag = 'bisect'
open('out_m8_%s_l%d_sec%d.txt' % (tag, l, s_), 'w').write('\n'.join(out) + '\n')
