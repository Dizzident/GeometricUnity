#!/usr/bin/env python3
"""x680 a7: multi-start damped Newton on the FULL 216-dimensional system G = 0 (floating point; a search, NOT a proof of anything).
Question: are there zeros outside the stable subspace W?   usage: a7_multi216.py r_num r_den kappa nstarts"""
import sys, pickle, time, numpy as np
from fractions import Fraction as Fr
import g680
r = Fr(int(sys.argv[1]), int(sys.argv[2])); tg = g680.rtag(r); kap = float(sys.argv[3]); nst = int(sys.argv[4])
mb = g680.load_member(r); n = mb['n']; U, G, Gr = g680.systems(mb); S = G
a1 = pickle.load(open(g680.HERE + 'a1_%s.pkl' % tg, 'rb')); piv = a1['W']['G']; out_ = [i for i in range(n) if i not in piv]
rng = np.random.default_rng(216); sols = []; conv = 0; t0 = time.time()
for trial in range(nst):
    sc = 10 ** rng.uniform(-2, 0.5); T = rng.normal(size=n) * sc * rng.random(n); ok = False
    for it in range(80):
        Fv = S.F(T, kap); nf = np.abs(Fv).max()
        if nf < 1e-10 * (1 + 100 * np.abs(T).max() ** 2): ok = True; break
        try: dT = np.linalg.solve(S.J(T, kap), Fv)
        except Exception: break
        lam = 1.0
        while lam > 1e-4 and np.abs(S.F(T - lam * dT, kap)).max() > nf * (1 - 0.1 * lam): lam *= 0.5
        T = T - lam * dT
        if not np.isfinite(T).all() or np.abs(T).max() > 1e4: break
    if ok:
        conv += 1
        if all(np.abs(T - s).max() > 1e-6 for s in sols): sols.append(T.copy())
outside = [np.abs(T[out_]).max() for T in sols]
print('x680 a7 r = %s kappa = %g: %d starts on the full 216, converged %d, distinct zeros %d ; of these with a component outside W (max |T_outside| > 1e-8): %d ; |T_outside| max over zeros: %s ; smallest singular value of the 216 Jacobian over the zeros: %.2e  (%.0fs) [float only; a search, not a proof]' % (
    r, kap, nst, conv, len(sols), sum(1 for x in outside if x > 1e-8), ' '.join('%.1e' % x for x in sorted(outside)[-5:]), min([np.linalg.svd(S.J(T, kap), compute_uv=False)[-1] for T in sols] or [float('nan')]), time.time() - t0), flush=True)
pickle.dump(sols, open(g680.HERE + 'multi216_%s_%g.pkl' % (tg, kap), 'wb'))
