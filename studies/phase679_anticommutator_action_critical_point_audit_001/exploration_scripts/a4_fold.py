#!/usr/bin/env python3
"""x680 a4: what happens at the low end of the certified perturbative chain (float diagnosis, labelled), small-step arclength."""
import sys, pickle, numpy as np
from fractions import Fraction as Fr
import g680, cert680
r = Fr(int(sys.argv[1]), int(sys.argv[2])); tg = g680.rtag(r); sname = sys.argv[3]
mb = g680.load_member(r); U, G, Gr = g680.systems(mb); S = {'G': G, 'Upsilon': U}[sname]
a1 = pickle.load(open(g680.HERE + 'a1_%s.pkl' % tg, 'rb')); piv = a1['W'][sname]; W = g680.restrict(S, piv); m = W.m; C = cert680.Certifier(W)
ch = pickle.load(open(g680.HERE + 'chain_%s_%s.pkl' % (tg, sname), 'rb')); c_ = ch['certs'][-1]
T = np.array([float(Fr(int(a), 2 ** cert680.PT)) for a in c_['t']]); kap = float(c_['k0'])
T, ok = C.newton(T, kap)
x = np.concatenate([T, [kap]])
def Jx(x): return np.hstack([W.J(x[:m], x[m]), x[:m, None]])
def tang(x, prev):
    u, s, vt = np.linalg.svd(Jx(x)); t = vt[-1]
    if prev is not None and t @ prev < 0: t = -t
    return t, s[-1], s[-2]
t, s1, s2 = tang(x, None)
if t[m] > 0: t = -t
ds = float(sys.argv[4]) if len(sys.argv) > 4 else 2e-3
print('start kappa %.9f |T| %.6f' % (kap, np.linalg.norm(T)))
last = None; folds = []
for it in range(int(sys.argv[5]) if len(sys.argv) > 5 else 3000):
    xp = x + ds * t
    for _ in range(20):
        Fv = np.concatenate([W.F(xp[:m], xp[m]), [t @ (xp - x) - ds]]); Jv = np.vstack([Jx(xp), t]); dx = np.linalg.solve(Jv, Fv); xp = xp - dx
        if np.abs(dx).max() < 1e-13: break
    tn, s1, s2 = tang(xp, t)
    sv = np.linalg.svd(W.J(xp[:m], xp[m]), compute_uv=False)
    if tn[m] * t[m] < 0: folds.append((0.5 * (x[m] + xp[m]), np.linalg.norm(xp[:m]))); print('   TURN at kappa ~ %.8f |T| %.6f (step %d)' % (folds[-1][0], folds[-1][1], it))
    if it % 100 == 0: print('step %5d kappa %.8f |T| %.6f  dkappa/ds %.4f  smin(J) %.3e  second smallest sv of [J|T] %.3e  angle(t,tn) %.2e' % (it, xp[m], np.linalg.norm(xp[:m]), tn[m], sv[-1], s2, np.arccos(min(1, abs(t @ tn)))))
    x = xp; t = tn
    if x[m] > kap + 3 or x[m] < 0: break
    if it % 100 == 0 and len(sys.argv) > 6: print("      smallest sv of [J|T]: %.3e" % s1)
print('turning points:', folds)
pickle.dump(dict(folds=folds, xend=x), open(g680.HERE + 'fold_%s_%s.pkl' % (tg, sname), 'wb'))
