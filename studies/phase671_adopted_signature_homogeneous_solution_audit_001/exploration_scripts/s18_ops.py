#!/usr/bin/env python3
"""x672: other operator members at one lambda:  E3C (T = 0 ?),  (1 +- Omega^) E3A.   usage: s18_ops.py tag"""
import sys, pickle, time
from fractions import Fraction as Fr
import numpy as np
from scipy.optimize import least_squares
import core, poly
tag = sys.argv[1] if len(sys.argv) > 1 else '1_2'
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
lam = Fr(int(tag.split('_')[0]), int(tag.split('_')[1]))
G = core.Geom(lam); cl = core.Cl(G)
vol2 = cl.mul(cl.volume(), cl.volume()); P('lambda', lam, ': Omega^2 =', vol2)
w2 = vol2[0]
import math
rt = Fr(math.isqrt(w2.numerator), math.isqrt(w2.denominator)) if w2 > 0 else None
assert rt is not None and rt * rt == w2, 'Omega^2 not a positive rational square'
P('   normalised Omega^ = Omega / %s, Omega^^2 = 1' % rt)
A = poly.Sys(tag, 'E3A'); n = A.n
# E3C
C = poly.Sys(tag, 'E3C')
P('E3C member: constant term E3C(F_B) coordinates all zero (exact):', all(x == 0 for x in C.c), ' => T = 0 solves  n_E E3C(F_B + d_B T + T^T) + kappa T = 0 for every kappa [proved at this lambda]')
P('   (E3C linear part at T=0: M nnz %d; so T=0 has Jacobian M + kappa: corank at kappa=0: %d)' % (sum(1 for r in C.M for x in r if x != 0), n - np.linalg.matrix_rank(C.Mf, 1e-9)))
ev = np.linalg.eigvals(C.Mf); P('   real eigenvalues of M_E3C (kappa values where T=0 is degenerate, -eig):', sorted(set(np.round(-ev[np.abs(ev.imag) < 1e-9].real, 6)))[:12])
O = poly.Sys(tag, 'OmE3A')
P('Omega E3A: constant term nonzero coords:', [(k, str(O.c[k] / rt), int(O.deg[k]), int(O.leg[k])) for k in range(n) if O.c[k] != 0])
class Comb:
    pass
def combo(s):
    X = Comb(); X.n = n
    X.c = [A.c[k] + s * O.c[k] / rt for k in range(n)]
    X.M = [[A.M[k][i] + s * O.M[k][i] / rt for i in range(n)] for k in range(n)]
    X.Qx = []
    for k in range(n):
        d = dict(A.Qx[k])
        for kk, v in O.Qx[k].items(): d[kk] = d.get(kk, Fr(0)) + s * v / rt
        X.Qx.append({kk: v for kk, v in d.items() if v != 0})
    sf = float(s) / float(rt); X.cf = A.cf + sf * O.cf; X.Mf = A.Mf + sf * O.Mf; X.Qf = A.Qf + sf * O.Qf
    return X
def minimal(X):
    Wb = X.cf.reshape(1, n) / np.linalg.norm(X.cf)
    while True:
        r = len(Wb)
        Am = np.vstack([Wb, (X.Mf @ Wb.T).T, np.einsum('kil,ai,bl->abk', X.Qf, Wb, Wb, optimize=True).reshape(-1, n)])
        u, s_, vt = np.linalg.svd(Am, full_matrices=False); rk = int((s_ > 1e-9 * s_[0]).sum())
        if rk == r: return Wb
        Wb = vt[:rk]
def tail(X, name):
    ca = np.abs(X.cf) + 1e-12; Ma = np.abs(X.Mf); Qa = np.zeros((n, n, n))
    for k in range(n):
        for (a, b), v in X.Qx[k].items(): Qa[k, a, b] += abs(float(v))
    def fix(kap):
        w = np.zeros(n)
        for i in range(20000):
            wn = (ca + Ma @ w + np.einsum('kab,a,b->k', Qa, w, w)) / kap
            if not np.isfinite(wn).all() or wn.max() > 1e6: return None
            if np.abs(wn - w).max() < 1e-15 * (1 + wn.max()): return wn
            w = wn
        return None
    lo, hi = 1.0, 1e6
    while hi / lo > 1.0005:
        mid = (lo * hi) ** 0.5
        if fix(mid) is None: lo = mid
        else: hi = mid
    for fac in (1.01, 1.05, 1.2):
        kst = Fr(int(np.ceil(hi * fac * 8)), 8); wf = fix(float(kst) / (1 + 0.3 * (fac - 1)))
        if wf is None: continue
        w = [Fr(float(x)) * (1 + Fr(1, 2 ** 30)) for x in wf]
        ok = True
        for k in range(n):
            lin = sum(abs(X.M[k][i]) * w[i] for i in range(n) if X.M[k][i] != 0); qd = sum(abs(v) * w[a] * w[b] for (a, b), v in X.Qx[k].items())
            if abs(X.c[k]) + 1e-12 + lin + qd > kst * w[k]: ok = False
        P('   %s: exact self-map (Brouwer) check of the box at kappa* = %s (%.3f): %s  => a real solution exists for every |kappa| >= kappa* [certified if True]' % (name, kst, float(kst), ok))
        if ok: return
for s, name in ((1, '(1 + Omega^) E3A'), (-1, '(1 - Omega^) E3A')):
    X = combo(Fr(s))
    P('%s: constant term (1 %s Omega^) E3A(F_B): nonzero coords %s  => T = 0 is NOT a solution' % (name, '+' if s > 0 else '-', [(k, str(X.c[k]), int(A.deg[k]), int(A.leg[k])) for k in range(n) if X.c[k] != 0]))
    Wb = minimal(X); m = len(Wb)
    P('   minimal stable subspace containing the constant (float rank): dim %d ; coordinate subspace: %s ; degrees %s' % (m, int((np.abs(Wb).max(axis=0) > 1e-9).sum()) == m, sorted(set(int(A.deg[i]) for i in np.nonzero(np.abs(Wb).max(axis=0) > 1e-9)[0]))))
    tail(X, name)
    cr = Wb @ X.cf; Mr = Wb @ X.Mf @ Wb.T; Qr = np.einsum('ak,kil,bi,cl->abc', Wb, X.Qf, Wb, Wb, optimize=True)
    rng = np.random.default_rng(5)
    for kap in (0.0, 5.0, 50.0):
        F = lambda T: cr + Mr @ T + np.einsum('kil,i,l->k', Qr, T, T) + kap * T
        J = lambda T: Mr + 2 * np.einsum('kil,l->ki', Qr, T) + kap * np.eye(m)
        sols = []; nst = 150
        for it in range(nst):
            T0 = rng.normal(size=m) * 10 ** rng.uniform(-2.5, 1) * (rng.random(m) < rng.choice([0.15, 0.5, 1.0]))
            r = least_squares(F, T0, jac=J, method='lm', xtol=1e-15, ftol=1e-15, gtol=1e-15, max_nfev=300); T = r.x
            if np.abs(F(T)).max() > 1e-4: continue
            for _ in range(6): T = T - np.linalg.lstsq(J(T), F(T), rcond=1e-13)[0]
            Tfull = Wb.T @ T
            resid = np.abs(X.cf + X.Mf @ Tfull + np.einsum('kil,i,l->k', X.Qf, Tfull, Tfull, optimize=True) + kap * Tfull).max()
            if resid < 1e-10 * (1 + np.abs(T).max() ** 2) and not any(np.abs(T2 - T).max() < 1e-6 * (1 + np.abs(T).max()) for T2 in sols): sols.append(T)
        P('   kappa = %g: multi-start in the minimal subspace (%d starts): distinct real solutions found %d (full-system float residual < 1e-10; NOT certified); |T| = %s' % (kap, nst, len(sols), ' '.join('%.4f' % np.linalg.norm(T) for T in sorted(sols, key=np.linalg.norm)[:8])))
open('out_s18_ops_%s.txt' % tag, 'w').write('\n'.join(out) + '\n')
