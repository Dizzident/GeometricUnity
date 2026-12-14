#!/usr/bin/env python3
"""x680 a5: existence for small kappa: certified chains (junction-checked) started at multi-start zeros, until the union of their kappa-ranges
together with chain X and the box covers [-1/1024, kappa*].  usage: a5_cover.py r_num r_den sysname outtag kap:idx [kap:idx ...]   (seeds = multi-start zeros; each gives one certified curve)"""
import sys, time, pickle
from fractions import Fraction as Fr
import numpy as np
import g680, cert680
r = Fr(int(sys.argv[1]), int(sys.argv[2])); tg = g680.rtag(r); sname = sys.argv[3]
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
t0 = time.time()
mb = g680.load_member(r); U, G, Gr = g680.systems(mb); S = {'G': G, 'Upsilon': U, 'G_red': Gr}[sname]
a1 = pickle.load(open(g680.HERE + 'a1_%s.pkl' % tg, 'rb')); piv = a1['W'][sname]; W = g680.restrict(S, piv); C = cert680.Certifier(W)
ch = pickle.load(open(g680.HERE + 'chain_%s_%s.pkl' % (tg, sname), 'rb')); xlow = ch['end']; kW = ch['kW']
mu = pickle.load(open(g680.HERE + 'multi_%s_%s.pkl' % (tg, sname), 'rb'))['found']
P('=== x680 a5 cover, r = %s, system %s: chain X covers [%.6f, %s] and the box [%s, oo); need [-1/1024, %.6f]' % (r, sname, float(xlow), kW, kW, float(xlow)))
target_lo = Fr(-1, 1024); target_hi = xlow + Fr(1, 1024)
cover = []     # (lo, hi, label)
def covered():
    pts = sorted(cover); cur = target_lo
    for lo, hi, _ in pts:
        if lo <= cur: cur = max(cur, hi)
    return cur
outtag = sys.argv[4]
for seed in sys.argv[5:]:
    kap = float(seed.split(':')[0]); idx = int(seed.split(':')[1])
    T, okc = mu[kap][idx]
    if not okc: continue
    up, st_u, end_u = cert680.chain(C, T, kap, float(target_hi) + 0.5, maxiv=2500)
    dn, st_d, end_d = cert680.chain(C, T, kap, float(target_lo) - 0.001, maxiv=2500)
    lo = end_d if dn else Fr(kap).limit_denominator(1 << 20); hi = end_u if up else Fr(kap).limit_denominator(1 << 20)
    cover.append((lo, hi, 'start kappa=%g #%d |T|=%.4f' % (kap, idx, np.linalg.norm(T))))
    P('   chain from the zero #%d at kappa = %g (|T| = %.4f): one certified curve on [%.6f, %.6f] (%d + %d intervals; up: %s ; down: %s) ; contiguous cover from -1/1024 now reaches %.6f  (%.0fs)' % (
        idx, kap, np.linalg.norm(T), float(lo), float(hi), len(dn), len(up), st_u, st_d, float(covered()), time.time() - t0))
    pickle.dump(cover, open(g680.HERE + 'cover_%s_%s_%s.pkl' % (tg, sname, outtag), 'wb'))
ok = covered() >= target_hi
P('RESULT: union of %d certified curves covers [-1/1024, %.6f] contiguously: %s (reached %.6f)  => with chain X, the box and the grade involution: a real zero of %s in W for EVERY real kappa: %s' % (
    len(cover), float(target_hi), ok, float(covered()), sname, ok))
pickle.dump(cover, open(g680.HERE + 'cover_%s_%s_%s.pkl' % (tg, sname, outtag), 'wb'))
open(g680.HERE + 'out_a5_cover_%s_%s_%s.txt' % (tg, sname, outtag), 'w').write('\n'.join(out) + '\n')
