#!/usr/bin/env python3
"""VERIFIER 682 item 4(b), own method: Levenberg-damped GAUSS-NEWTON with an exact ACTIVE-SET treatment of the linearised chamber
constraints (sorted eigenvalues of K_b and of its kernel compression nearest zero, two on each side, margin delta, equilibrated units).
 subproblem: min_d 1/2 |w (G + J d)|^2 + mu/2 |D d|^2   s.t.  c_i + grad c_i . d >= delta    (enumeration of active sets, KKT solve)
 then backtracking so that the TRUE constraints hold and the objective decreases. Stops at a constrained stationary point (no descent).
usage: v4e_gn.py which vary_r(0/1) weight(plain|weighted) [delta] [maxit]"""
import sys, itertools
sys.dont_write_bytecode = True
from fractions import Fraction as Fr
import numpy as np
import lib682f, lib682v as L
F = lib682f.Fast(); d = L.load_points()
which = sys.argv[1]; vary_r = bool(int(sys.argv[2])); wt = sys.argv[3]; delta = float(sys.argv[4]) if len(sys.argv) > 4 else 1e-6; maxit = int(sys.argv[5]) if len(sys.argv) > 5 else 3000
if which == 'best': p = [p for p in d['nearCritical'] if p['member'] == '0' and p['block'] == 'p,P-' and abs(p['kappaFloat'] + 2.832) < 1e-2][0]
elif which.startswith('off'): p = d['offShell'][int(which[3:])]
else: p = d['nearCritical'][int(which)]
NM = p['block']; r0 = float(Fr(p['member'])); T0 = np.array(p['TFloat']); k0 = p['kappaFloat']; m = 59
w = F.gs if wt == 'weighted' else np.ones(m)
a0 = F.index(NM, T0, k0, r0); nK = a0['inK'][1]; nZ = a0['inZ'][1]; NS = 2
def unp(x): return x[:m], x[m], (x[m + 1] if vary_r else r0)
def cons(x, grad=True):
    T, kap, r = unp(x); a = F.index(NM, T, kap, r); eK, vK, eZ, vZ = a['eK'], a['vK'], a['eZ'], a['vZ']; items = []
    for j in range(NS):
        if nK - 1 - j >= 0: items.append((-1, 'K', nK - 1 - j))
        if nK + j < len(eK): items.append((+1, 'K', nK + j))
        if nZ - 1 - j >= 0: items.append((-1, 'Z', nZ - 1 - j))
        if nZ + j < len(eZ): items.append((+1, 'Z', nZ + j))
    c = np.array([s * (eK[i] if q == 'K' else eZ[i]) for s, q, i in items])
    if not grad: return c, None, items
    dT, dk = F.dK(NM, r); Jc = np.zeros((len(items), len(x)))
    for q_, (s, q, i) in enumerate(items):
        v = vK[:, i] if q == 'K' else vZ[:, i]
        Jc[q_, :m] = s * np.einsum('i,aij,j->a', v, dT, v); Jc[q_, m] = s * (v @ dk @ v)
    if vary_r:
        h = 1e-6; xp = x.copy(); xp[m + 1] += h; xm = x.copy(); xm[m + 1] -= h
        Jc[:, m + 1] = (cons(xp, False)[0] - cons(xm, False)[0]) / (2 * h)
    return c, Jc, items
def res(x): T, kap, r = unp(x); return w * F.G(T, kap, r)
def jac(x):
    T, kap, r = unp(x); cols = [F.J(T, kap, r), T[:, None]] + ([F.Gr(T)[:, None]] if vary_r else [])
    return w[:, None] * np.hstack(cols)
def qp(g, Jm, c, Jc, mu):
    """min 1/2|g + Jm d|^2 + mu/2|d|^2 s.t. c + Jc d >= delta ; active-set enumeration (smallest sets first)"""
    n = Jm.shape[1]; H = Jm.T @ Jm + mu * np.eye(n); rhs = -Jm.T @ g; nc = len(c); best = None
    Hi = np.linalg.inv(H); d0 = Hi @ rhs
    if (c + Jc @ d0 >= delta - 1e-12).all(): return d0, np.zeros(nc), ()
    viol = [i for i in range(nc) if c[i] + Jc[i] @ d0 < delta + 0.3 * abs(c[i])] or list(range(nc))
    cand = sorted(set(viol) | set(np.argsort(c)[:4].tolist()))
    for k in range(1, min(len(cand), 5) + 1):
        for S in itertools.combinations(cand, k):
            A = Jc[list(S)]; M = A @ Hi @ A.T
            try: lam = np.linalg.solve(M, (delta - c[list(S)]) - A @ d0)
            except np.linalg.LinAlgError: continue
            if (lam < -1e-12).any(): continue
            dd = d0 + Hi @ A.T @ lam
            if (c + Jc @ dd >= delta - 1e-9).all():
                val = 0.5 * np.sum((g + Jm @ dd) ** 2) + 0.5 * mu * dd @ dd
                if best is None or val < best[0]: best = (val, dd, lam, S)
        if best is not None: break
    if best is None: return None, None, None
    lam = np.zeros(nc); lam[list(best[3])] = best[2]; return best[1], lam, best[3]
x = np.concatenate([T0, [k0]] + ([[r0]] if vary_r else [])); x00 = x.copy()
c, _, items = cons(x, False)
print('start %s: member %s block %s chamber nK %d nZ %d index %s ; vary r %s ; weight %s ; delta %g ; max|G| %.5f |G|_2 %.5f weighted %.5f ; constraints %s' % (
    which, p['member'], NM, nK, nZ, a0['index'], vary_r, wt, delta, np.abs(F.G(*unp(x))).max(), np.linalg.norm(F.G(*unp(x))), np.linalg.norm(F.gs * F.G(*unp(x))), np.array2string(c, precision=5)))
if c.min() < delta: delta = 0.5 * c.min(); print('  (delta reduced to %g)' % delta)
mu = 1e-2 * np.linalg.norm(jac(x)) ** 2 / len(x); stall = 0; hist = []
for it in range(maxit):
    g = res(x); Jm = jac(x); c, Jc, items = cons(x); f = 0.5 * g @ g
    dd, lam, S = qp(g, Jm, c, Jc, mu)
    if dd is None: mu *= 10; stall += 1; 
    else:
        pred = f - 0.5 * np.sum((g + Jm @ dd) ** 2); ok = False; t = 1.0
        for bt in range(12):
            xn = x + t * dd; cn = cons(xn, False)[0]; fn = 0.5 * np.sum(res(xn) ** 2)
            if cn.min() >= 0.5 * delta and fn < f: ok = True; break
            t *= 0.5
        if ok:
            rel = (f - fn) / f; x = xn; mu = max(mu * (0.3 if t == 1.0 else 1.0), 1e-14); stall = stall + 1 if rel < 1e-7 else 0
        else: mu *= 10; stall += 1
    if it % 100 == 0 or stall >= 25 or it == maxit - 1:
        T, kap, r = unp(x); a = F.index(NM, T, kap, r); cc = cons(x, False)[0]
        print('  it %4d: max|G| %.6f |G|_2 %.6f weighted %.6f ; kappa %.5f r %.5f ; index %s K%s Z%s ; min constraint %.2e ; mu %.1e ; active %s ; |x - x0| %.4f' % (
            it, np.abs(F.G(T, kap, r)).max(), np.linalg.norm(F.G(T, kap, r)), np.linalg.norm(F.gs * F.G(T, kap, r)), kap, r, a['index'], a['inK'], a['inZ'], cc.min(), mu, [items[i] for i in (S or ())], np.linalg.norm(x - x00)))
        sys.stdout.flush()
    if stall >= 25: break
    if np.abs(F.G(*unp(x))).max() < 1e-11: print('*** ZERO OF G REACHED INSIDE THE CHAMBER ***'); break
# stationarity certificate: projected gradient with exact multipliers (NNLS) on the nearly-active constraints
import scipy.optimize as so
g = res(x); Jm = jac(x); c, Jc, items = cons(x); grad = Jm.T @ g; act = [i for i in range(len(c)) if c[i] <= 20 * delta + 1e-9]
if act:
    lam, rn = so.nnls(Jc[act].T, grad); print('END KKT: |grad f| %.3e ; residual of grad f = sum lam_i grad c_i (lam >= 0) over %d nearly-active constraints %s: %.3e (relative %.2e) ; multipliers %s' % (np.linalg.norm(grad), len(act), [items[i] for i in act], rn, rn / np.linalg.norm(grad), np.array2string(lam, precision=3)))
else: print('END: no active constraint ; |grad f| %.3e (an unconstrained stationary point of |G|^2 if small)' % np.linalg.norm(grad))
T, kap, r = unp(x); print('END blocks:', F.fmt(T, kap, r))
sv = np.linalg.svd(jac(x), compute_uv=False); print('END singular values of the (weighted) Jacobian: largest %.3e smallest three %s' % (sv[0], np.array2string(sv[-3:], precision=3)))
dxn = -np.linalg.lstsq(np.hstack([F.J(T, kap, r), T[:, None]]), F.G(T, kap, r), rcond=None)[0]; print('END least-norm Newton correction in (T,kappa): |dT|_2 %.5f (|T|_2 %.4f)' % (np.linalg.norm(dxn[:m]), np.linalg.norm(T)))
np.save(L.HERE + 'gn_end_%s_%d_%s.npy' % (which, int(vary_r), wt), np.concatenate([T, [kap, r]]))
