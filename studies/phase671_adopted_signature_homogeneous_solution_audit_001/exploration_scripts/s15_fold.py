"""float: pseudo-arclength continuation of the perturbative branch inside W from kappa = 9 downward; first folds."""
import sys, pickle, numpy as np, wsys
S = wsys.WS('1_2'); m = S.m
segs = pickle.load(open('segments_1_2.pkl', 'rb'))
for (lo, hi, p) in segs:
    if hi > 400 and np.linalg.norm(p[-1][1]) < 0.05: path = p
j = int(np.argmin([abs(k_ - 9.0) for k_, _ in path])); kap, T = path[j]
for _ in range(10): T = T - np.linalg.solve(S.J(T, kap), S.F(T, kap))
def tangent(T, kap, prev=None):
    A = np.hstack([S.J(T, kap), T[:, None]]); t = np.linalg.svd(A)[2][-1]
    if prev is not None and t @ prev < 0: t = -t
    return t
z = np.append(T, kap); t = tangent(T, kap)
if t[-1] > 0: t = -t
h = 0.02; folds = []; out = []
for step in range(6000):
    zp = z + h * t; zc = zp.copy(); ok = False
    for it in range(12):
        r = np.append(S.F(zc[:-1], zc[-1]), t @ (zc - zp))
        if np.abs(r).max() < 1e-13: ok = True; break
        A = np.vstack([np.hstack([S.J(zc[:-1], zc[-1]), zc[:-1, None]]), t[None, :]])
        zc = zc - np.linalg.solve(A, r)
    tn = tangent(zc[:-1], zc[-1], t) if ok else None
    if not ok or it > 5 or tn @ t < 0.9:
        h *= 0.5
        if h < 1e-10: break
        continue
    if tn[-1] * t[-1] < 0:
        folds.append((zc[-1], np.linalg.norm(zc[:-1]))); out.append('fold %d at kappa = %.8f, |T| = %.5f' % (len(folds), zc[-1], np.linalg.norm(zc[:-1])))
    z, t = zc, tn; h = min(h * 1.2, 0.02)
    if len(folds) >= 6 or zc[-1] > 12 or zc[-1] < -1: break
out.append('stopped at kappa = %.5f |T| = %.4f after %d steps; smin(J_W) there %.2e' % (z[-1], np.linalg.norm(z[:-1]), step, np.linalg.svd(S.J(z[:-1], z[-1]), compute_uv=False)[-1]))
print('\n'.join(out)); open('out_s15_fold.txt', 'w').write('\n'.join(out) + '\n')
