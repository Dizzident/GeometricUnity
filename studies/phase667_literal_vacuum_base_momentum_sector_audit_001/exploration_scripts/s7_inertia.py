#!/usr/bin/env python3
"""x668 S7: EXACT inertia of the zero-frequency form of the exponent pencil at xi -> 0, per closed sector:
      K0 = C_s + x0 (H - c G)   (unitary point s~ = 0, sig~ = 0),  congruent rational form Khat(rho) = [[M_ee, C_s],[C_s^t, rho M_oo]].
Method: exact congruence Z = T^t Khat T with an integer T built from floating eigenvectors, then scaled strict diagonal
dominance checked in integers (Sylvester + Gershgorin; see seclib.inertia_cert).  Also: inertia of M_ee and of M_oo
separately, and of the compression of Khat to ker A_nu (index-1 condition; uses the exact kernel of s5_struct).
If K0 is definite on a sector then ALL N = rank A_nu exponents are oscillatory (s~ = i w, w real), semisimple, and
sign(w * flux) is constant  [proof: v^+ K0 v = w * (v^+ (-i G A) v)].
usage: s7_inertia.py side eps theory [rho,rho,...]"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np
import seclib
t0 = time.time()
side = sys.argv[1]; eps = int(sys.argv[2]); theory = sys.argv[3]
rhos = [Fr(x) for x in (sys.argv[4].split(',') if len(sys.argv) > 4 else ['1/400', '1/100', '1/64', '1/55', '1/52', '1/50', '1/48', '1/40', '1/30', '1/10', '1/4', '1', '4'])]
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x668 S7 exact inertia of K0 (zero-frequency form at the unitary point), side %s eps %+d theory %s' % (side, eps, theory))
st = pickle.load(open(seclib.DIR + 'struct_%s_eps%d.pkl' % (side, eps), 'rb'))
secs = [seclib.Sec(side, eps, s_, theory) for s_ in range(4)]
P('sectors:', ['%s: dim %d (even %d, odd %d), N=%d' % (S.name.split('part ')[1], S.n, len(S.E), len(S.O), st[S.s]['N']) for S in secs])
P('columns per sector: inertia(Khat) [certificate margin] | inertia(M_ee) , inertia(rho M_oo) | inertia of Khat on ker A_nu')
def fmt(r):
    return '(%d,%d)%s' % (r[0], r[1], '' if r[2] else '?!')
for rho in rhos:
    c = secs[0].cval(rho)
    P('rho = %-6s c = %-9s' % (rho, c))
    for S in secs:
        K = S.Khat_int(rho); ne = len(S.E)
        r = seclib.inertia_cert(K)
        re_ = seclib.inertia_cert(K[:ne, :ne]); ro_ = seclib.inertia_cert(K[ne:, ne:])
        Ze, Zo = st[S.s]['Ze'], st[S.s]['Zo']
        Kz = np.zeros((Ze.shape[1] + Zo.shape[1],) * 2, dtype=object)
        a = Ze.shape[1]
        Kz[:a, :a] = Ze.T.dot(K[:ne, :ne]).dot(Ze); Kz[a:, a:] = Zo.T.dot(K[ne:, ne:]).dot(Zo)
        X = Ze.T.dot(K[:ne, ne:]).dot(Zo); Kz[:a, a:] = X; Kz[a:, :a] = X.T
        rz = seclib.inertia_cert(Kz)
        definite = r[2] and (r[0] == 0 or r[1] == 0)
        P('    %-10s Khat %s [%.2e] %s | M_ee %s, rho M_oo %s | on ker A_nu %s' % (S.name.split('part ')[1], fmt(r), r[3], 'DEFINITE' if definite else '        ', fmt(re_), fmt(ro_), fmt(rz)))
    P('    (%.0fs)' % (time.time() - t0))
open(seclib.DIR + 'out_s7_inertia_%s_eps%d_%s.txt' % (side, eps, theory), 'w').write('\n'.join(out) + '\n')
