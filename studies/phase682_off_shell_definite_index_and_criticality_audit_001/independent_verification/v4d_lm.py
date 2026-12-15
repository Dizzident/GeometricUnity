#!/usr/bin/env python3
"""VERIFIER 682 item 4(c): nearest zero of G found from the best definite iterate by robust solvers (Levenberg-Marquardt / trust-region
least squares on the pairing-weighted residual), at fixed kappa, with kappa free, with kappa and r free; then Newton polish; distance, index."""
import sys
sys.dont_write_bytecode = True
import numpy as np, scipy.optimize as so
import lib682f, lib682v as L
F = lib682f.Fast(); d = L.load_points(); NM = 'p,P-'
p = [p for p in d['nearCritical'] if p['member'] == '0' and p['block'] == NM and abs(p['kappaFloat'] + 2.832) < 1e-2][0]
T0 = np.array(p['TFloat']); k0 = p['kappaFloat']
print('stored scaled residual of the exploration: %s ; mine sqrt(sum|P_kk|G_k^2) = %.6f ; at T = 0 (same kappa irrelevant): %.4f' % (p.get('explorationScaledResidual'), np.linalg.norm(F.gs * F.G(T0, k0, 0.0)), np.linalg.norm(F.gs * F.G(np.zeros(59), 0, 0))))
out = {}
for mode in ('T', 'Tk', 'Tkr'):
    for wt in ('weighted', 'plain'):
        w = F.gs if wt == 'weighted' else np.ones(59)
        def unp(x): return x[:59], (x[59] if mode != 'T' else k0), (x[60] if mode == 'Tkr' else 0.0)
        def fun(x): T, k, r = unp(x); return w * F.G(T, k, r)
        def jac(x):
            T, k, r = unp(x); cols = [F.J(T, k, r)]
            if mode != 'T': cols.append(T[:, None])
            if mode == 'Tkr': cols.append(F.Gr(T)[:, None])
            return w[:, None] * np.hstack(cols)
        x0 = np.concatenate([T0] + ([[k0]] if mode != 'T' else []) + ([[0.0]] if mode == 'Tkr' else []))
        res = so.least_squares(fun, x0, jac=jac, method='trf', xtol=1e-15, ftol=1e-15, gtol=1e-15, max_nfev=3000)
        T, k, r = unp(res.x); Tn, ok = F.newton(T.copy(), k, r)
        rs = np.abs(F.G(Tn, k, r)).max() if ok else np.abs(F.G(T, k, r)).max()
        if not ok: Tn = T
        print('%-3s %-8s: least-squares cost %.3e nfev %d ; Newton polish converged %s ; max|G| %.2e ; kappa %.6f r %.6f ; |T - T0|_2 %.5f (max %.5f ; |T0|_2 %.4f) ; pairing-weighted distance sqrt(sum |P_kk| dT_k^2) %.4f (|T0| weighted %.4f)' % (
            mode, wt, res.cost, res.nfev, ok, rs, k, r, np.linalg.norm(Tn - T0), np.abs(Tn - T0).max(), np.linalg.norm(T0), np.linalg.norm(F.gs * (Tn - T0)), np.linalg.norm(F.gs * T0)))
        if ok and rs < 1e-10:
            print('     blocks at the zero:', F.fmt(Tn, k, r)); np.save(L.HERE + 'zero_lm_%s_%s.npy' % (mode, wt), np.concatenate([Tn, [k, r]]))
        sys.stdout.flush()
