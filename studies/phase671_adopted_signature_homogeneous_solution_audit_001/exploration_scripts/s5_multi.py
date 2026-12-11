import sys, numpy as np, pickle, time
from scipy.optimize import least_squares
import poly
tag = sys.argv[1]; kap = float(sys.argv[2]); nst = int(sys.argv[3]); sub = sys.argv[4] if len(sys.argv) > 4 else 'full'; seed = int(sys.argv[5]) if len(sys.argv) > 5 else 0
S = poly.Sys(tag); n = S.n
mask = {'full': np.ones(n, bool), 'k': S.kpart == 1, 'P': S.Ppar == 0, 'kP': (S.kpart == 1) & (S.Ppar == 0)}[sub]
idx = np.nonzero(mask)[0]; m = len(idx)
c = S.cf[idx]; M = S.Mf[np.ix_(idx, idx)]; Q = S.Qf[np.ix_(idx, idx, idx)]
F = lambda T: c + M @ T + np.einsum('kil,i,l->k', Q, T, T, optimize=True) + kap * T
J = lambda T: M + 2 * np.einsum('kil,l->ki', Q, T) + kap * np.eye(m)
rng = np.random.default_rng(seed)
sols = []; t0 = time.time(); nconv = 0; resmin = []
for s in range(nst):
    sc = 10 ** rng.uniform(-2, 0.7)
    T0 = rng.normal(size=m) * sc * (rng.random(m) < rng.choice([0.2, 0.5, 1.0]))
    r = least_squares(F, T0, jac=J, method='lm', xtol=1e-15, ftol=1e-15, gtol=1e-15, max_nfev=400)
    T = r.x
    for _ in range(8):
        try: T = T - np.linalg.lstsq(J(T), F(T), rcond=1e-12)[0]
        except Exception: break
    res = np.abs(F(T)).max(); resmin.append(res)
    if res < 1e-10 and np.isfinite(T).all():
        nconv += 1
        sv = np.linalg.svd(J(T), compute_uv=False)
        new = True
        for (T2, _, _) in sols:
            if np.abs(T2 - T).max() < 1e-6 * (1 + np.abs(T).max()): new = False; break
        if new: sols.append((T, sv, res))
print('lambda %s kappa %g subspace %s (dim %d): starts %d, converged %d, distinct %d  (%.0fs); median final residual %.2e' % (tag, kap, sub, m, nst, nconv, len(sols), time.time() - t0, np.median(resmin)))
for T, sv, res in sorted(sols, key=lambda x: np.linalg.norm(x[0]))[:40]:
    print('  |T| %10.5f  max %9.5f  res %.1e  nnz %3d  J: smin %.2e, #sv<1e-8: %d' % (np.linalg.norm(T), np.abs(T).max(), res, int((np.abs(T) > 1e-9).sum()), sv[-1], int((sv < 1e-8 * sv[0]).sum())))
pickle.dump(dict(sols=[(idx, T, sv) for T, sv, res in sols], kap=kap), open('multi_%s_%s_%g_%d.pkl' % (tag, sub, kap, seed), 'wb'))
