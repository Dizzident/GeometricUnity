#!/usr/bin/env python3
"""x682 A/B: description of the definite set around the off-shell definite points found by a1. FLOAT.
per point: kappa, equilibrated norm |x|, kappa-interval through the point on which the block stays definite, survival under random relative perturbations,
max|G| there, damped-Newton distance to the nearest zero found at that kappa and the index at that zero.   usage: a2_region.py r pickle"""
import sys, pickle, numpy as np, lib682
r = float(sys.argv[1]); F = lib682.Fam(r); res = pickle.load(open(sys.argv[2], 'rb')); sc = F.B[2]['sc']; rng = np.random.default_rng(3)
def isdef(b, T, k):
    (ip, im), e1, e2 = F.index(b, T, k); return min(ip, im) == 0 and min(e1, e2) > 1e-10
for (b, sg), lst in sorted(res.items()):
    pts = [e for e in lst if e is not None and min(e[2]) == 0]
    print('block %d push %+d: definite points stored %d of %d' % (b, sg, len(pts), len(lst)))
    for e in pts[:4]:
        T, k = e[0], e[1]; x = T / sc; nx = np.linalg.norm(x)
        lo = hi = 0.0
        for d in np.geomspace(1e-4, 1e3, 141):
            if isdef(b, T, k + d): hi = d
            else: break
        for d in np.geomspace(1e-4, 1e3, 141):
            if isdef(b, T, k - d): lo = d
            else: break
        surv = []
        for eps in (0.01, 0.03, 0.1, 0.3):
            surv.append(np.mean([isdef(b, sc * (x + eps * nx * (lambda v: v / np.linalg.norm(v))(rng.normal(size=59))), k) for _ in range(40)]))
        tsc = [t for t in np.geomspace(0.1, 10, 41) if isdef(b, t * T, k)]
        Gv = np.abs(F.G(T, k)).max(); Tn = T.copy(); ok = False
        for j in range(100):
            Gn = F.G(Tn, k); nf = np.abs(Gn).max()
            if nf < 1e-11 * (1 + 100 * np.abs(Tn).max() ** 2): ok = True; break
            dT = np.linalg.solve(F.J(Tn, k), Gn); l_ = 1.0
            while l_ > 1e-4 and np.abs(F.G(Tn - l_ * dT, k)).max() > nf * (1 - 0.1 * l_): l_ *= 0.5
            Tn = Tn - l_ * dT
            if not np.isfinite(Tn).all() or np.abs(Tn).max() > 1e4: break
        print('   kappa %8.4f |x| %7.3f index %s: definite for kappa in [k-%.3g, k+%.3g]; scaling t*T definite for t in [%.2f, %.2f]; survival at relative perturbation 1%%/3%%/10%%/30%%: %s; max|G| %.3g; Newton: %s moved %.3g -> index at zero %s' % (
            k, nx, e[2], lo, hi, min(tsc), max(tsc), ' '.join('%.2f' % s for s in surv), Gv, ok, np.linalg.norm((Tn - T) / sc), [F.index(bb, Tn, k)[0] for bb in range(4)] if ok else None))
