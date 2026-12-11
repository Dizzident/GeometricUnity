#!/usr/bin/env python3
"""x671 M5: EXACT inertia (integer congruence certificate of x668/seclib.inertia_cert) of the zero-frequency form of the
diagonal block D_l:  K0 = C_s + x0 (H - cG), via the congruent Khat(rho) = [[M_ee, C_s],[C_s^t, rho M_oo]], M = H - cG,
separately on the two index-3 classes (K0 does not couple them).  mode 'K': Khat blocks ; mode 'M': M_ee and rho M_oo.
usage: m5_inertia.py side eps l sector mode rho,rho,..."""
import sys, time
from fractions import Fraction as Fr
import numpy as np
import seclib, sl
t0 = time.time(); side = sys.argv[1]; eps = int(sys.argv[2]); l = int(sys.argv[3]); s_ = int(sys.argv[4]); mode = sys.argv[5]
rhos = [Fr(x) for x in sys.argv[6].split(',')]
tag = sys.argv[7] if len(sys.argv) > 7 else ''
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
S = sl.Sec2(side, eps, l, s_); ne = len(S.E)
order = np.concatenate([S.E, S.O]); t3o = S.t3[order]
P('=== x671 M5 exact inertia, %s, mode %s ; dim %d' % (S.name, mode, S.n))
fmt = lambda r: '(%d,%d)%s[%.1e]' % (r[0], r[1], '' if r[2] else '?!NO-CERT', r[3])
for rho in rhos:
    K = S.Khat_int(rho); res = []
    if mode == 'K':
        tot = [0, 0]; ok = True
        for t in (0, 1):
            ix = np.nonzero(t3o == t)[0]; r = seclib.inertia_cert(K[np.ix_(ix, ix)]); res.append('index-3 %s: %s' % ('even' if t == 0 else 'odd', fmt(r)))
            tot[0] += r[0]; tot[1] += r[1]; ok = ok and r[2]
        P('rho = %-8s c = %-10s Khat total (%d,%d)%s %s | %s  (%.0fs)' % (rho, S.cval(rho), tot[0], tot[1], '' if ok else '?!', 'DEFINITE' if ok and 0 in tot else 'indefinite' if ok else '', ' ; '.join(res), time.time() - t0))
    else:
        re_ = seclib.inertia_cert(K[:ne, :ne]); ro_ = seclib.inertia_cert(K[ne:, ne:])
        opp = re_[2] and ro_[2] and ((re_[1] == 0 and ro_[0] == 0) or (re_[0] == 0 and ro_[1] == 0))
        P('rho = %-8s c = %-10s M_ee %s ; rho M_oo %s ; opposite-definite: %s  (%.0fs)' % (rho, S.cval(rho), fmt(re_), fmt(ro_), opp, time.time() - t0))
open('out_m5_inertia_%s_eps%d_l%d_sec%d_%s%s.txt' % (side, eps, l, s_, mode, tag), 'w').write('\n'.join(out) + '\n')
