"""other lambda: exact W-system, certified tail, multi-start in W (float), exact pointwise certificates.  usage: s20_lam.py tag"""
import sys, pickle, numpy as np, time
from fractions import Fraction as Fr
import wsys, pointcert
tag = sys.argv[1]
S = wsys.WS(tag); m = S.m
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
d = pickle.load(open('wmulti_%s_7.pkl' % tag, 'rb'))
for kap in sorted(d):
    sols = d[kap]; ncert = 0; info = []
    for T, sv in sols:
        for _ in range(4): T = T - np.linalg.solve(S.J(T, kap), S.F(T, kap))
        ok, rho, delta0, K2 = pointcert.certify_point(S, T, Fr(kap).limit_denominator(1000))
        ncert += bool(ok); info.append('%.4f%s' % (np.linalg.norm(T), '*' if ok else '?'))
    P('lambda %s kappa = %g: distinct float solutions in W: %d ; exactly certified (Newton-Kantorovich, rational arithmetic): %d ; |T| (* = certified): %s' % (tag, kap, len(sols), ncert, ' '.join(info)))
open('out_s20_lam_%s.txt' % tag, 'w').write('\n'.join(out) + '\n')
