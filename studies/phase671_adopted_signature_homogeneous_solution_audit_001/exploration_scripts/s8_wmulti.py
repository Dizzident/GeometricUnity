import sys, numpy as np, pickle, time
from scipy.optimize import least_squares
import wsys
tag = sys.argv[1]; nst = int(sys.argv[2]); seed = int(sys.argv[3]); kaps = [float(x) for x in sys.argv[4:]]
S = wsys.WS(tag); m = S.m
rng = np.random.default_rng(seed)
res_all = {}
for kap in kaps:
    F = lambda T: S.F(T, kap); J = lambda T: S.J(T, kap)
    sols = []; t0 = time.time(); nconv = 0
    for s in range(nst):
        sc = 10 ** rng.uniform(-2.5, 1.0)
        T0 = rng.normal(size=m) * sc * (rng.random(m) < rng.choice([0.15, 0.5, 1.0]))
        r = least_squares(F, T0, jac=J, method='lm', xtol=1e-15, ftol=1e-15, gtol=1e-15, max_nfev=300)
        T = r.x
        if np.abs(F(T)).max() > 1e-4: continue
        for _ in range(6):
            try: T = T - np.linalg.lstsq(J(T), F(T), rcond=1e-13)[0]
            except Exception: break
        res = np.abs(F(T)).max()
        if res < 1e-10 * (1 + np.abs(T).max() ** 2) and np.isfinite(T).all():
            nconv += 1
            if not any(np.abs(T2 - T).max() < 1e-6 * (1 + np.abs(T).max()) for T2, _ in sols):
                sols.append((T, np.linalg.svd(J(T), compute_uv=False)))
    sols.sort(key=lambda x: np.linalg.norm(x[0]))
    print('kappa %8.3f: starts %d converged %d distinct %d (%.0fs) |T|: %s ; smin(J): %s' % (kap, nst, nconv, len(sols), time.time() - t0,
          ' '.join('%.4f' % np.linalg.norm(T) for T, _ in sols[:14]), ' '.join('%.1e' % sv[-1] for _, sv in sols[:14])), flush=True)
    res_all[kap] = sols
pickle.dump(res_all, open('wmulti_%s_%d.pkl' % (tag, seed), 'wb'))
