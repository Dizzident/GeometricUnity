import sys, numpy as np, pickle
import poly
tag = sys.argv[1] if len(sys.argv) > 1 else '1_2'
S = poly.Sys(tag); n = S.n
def newton(T, kap, it=60, tol=1e-13):
    for _ in range(it):
        r = S.F(T, kap); nr = np.abs(r).max()
        if nr < tol * (1 + np.abs(T).max() * abs(kap)): return T, nr, True
        try: d = np.linalg.solve(S.J(T, kap), -r)
        except np.linalg.LinAlgError: return T, nr, False
        T = T + d
        if not np.isfinite(T).all() or np.abs(T).max() > 1e8: return T, np.inf, False
    r = S.F(T, kap)
    return T, np.abs(r).max(), np.abs(r).max() < 1e-9
# perturbative start
kap = 2000.0; T = -S.cf / kap
T, r, ok = newton(T, kap); print('start kappa=2000: converged', ok, 'res', r, ' |T|max', np.abs(T).max(), ' nnz(|T|>1e-12):', int((np.abs(T) > 1e-12).sum()))
# pseudo-arclength continuation in (T, kappa), going toward decreasing kappa
def tangent(T, kap, prev=None):
    A = np.hstack([S.J(T, kap), T[:, None]])        # dF/dT, dF/dkappa = T
    u, s, vt = np.linalg.svd(A)
    t = vt[-1]
    if prev is not None and t @ prev < 0: t = -t
    return t, s
z = np.append(T, kap); t, s = tangent(T, kap); 
if t[-1] > 0: t = -t
h = 20.0; log = []; folds = []
for step in range(4000):
    zp = z + h * t
    # corrector: solve F=0, t.(z - zp) = 0
    zc = zp.copy(); ok = False
    for it in range(25):
        Tc, kc = zc[:-1], zc[-1]
        r = np.append(S.F(Tc, kc), t @ (zc - zp))
        if np.abs(r).max() < 1e-12 * (1 + abs(kc) * np.abs(Tc).max()): ok = True; break
        A = np.vstack([np.hstack([S.J(Tc, kc), Tc[:, None]]), t[None, :]])
        try: zc = zc - np.linalg.solve(A, r)
        except np.linalg.LinAlgError: break
    if not ok or it > 8:
        h *= 0.5
        if h < 1e-9: print('step size collapse at kappa', z[-1]); break
        if not ok: continue
    tn, s = tangent(zc[:-1], zc[-1], t)
    if tn[-1] * t[-1] < 0: folds.append((zc[-1], np.linalg.norm(zc[:-1]))); print('FOLD near kappa = %.8f  |T|=%.5f' % (zc[-1], np.linalg.norm(zc[:-1])))
    z = zc; t = tn
    sv = np.linalg.svd(S.J(z[:-1], z[-1]), compute_uv=False)
    log.append((z[-1], np.linalg.norm(z[:-1]), np.abs(z[:-1]).max(), sv[-1], sv[-2], z[:-1].copy()))
    if it < 4: h = min(h * 1.5, 0.3 * (1 + abs(z[-1])) + 0.05 * np.linalg.norm(z[:-1]) * 10)
    if step % 25 == 0: print('step %4d kappa %12.6f |T| %10.5f max %9.5f  smin(J) %.3e %.3e  h %.3g' % (step, z[-1], log[-1][1], log[-1][2], sv[-1], sv[-2], h))
    if abs(z[-1]) > 3000 or np.linalg.norm(z[:-1]) > 1e4: print('left window: kappa', z[-1], '|T|', np.linalg.norm(z[:-1])); break
pickle.dump(dict(log=log, folds=folds), open('branch_%s.pkl' % tag, 'wb'))
print('folds:', folds)
