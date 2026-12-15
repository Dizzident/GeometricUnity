#!/usr/bin/env python3
"""VERIFIER 682 item 4(b): minimise f = 1/2 sum |P_kk| G_k^2 over x = (T, kappa[, r]) subject to the block staying in its chamber
(sorted-eigenvalue constraints with margin delta, equilibrated units), by SLSQP (active-set SQP; not a penalty method), from a stored
definite iterate; margin sequence delta -> 0; KKT multipliers by NNLS at the end point.
usage: v4b_sqp.py which vary_r(0/1) [maxiter]     which = index into nearCritical (or 'best')"""
import sys
sys.dont_write_bytecode = True
from fractions import Fraction as Fr
import numpy as np, scipy.optimize as so
import lib682f, lib682v as L, lib682c as C
F = lib682f.Fast(); d = L.load_points()
which = sys.argv[1]; vary_r = bool(int(sys.argv[2])); maxiter = int(sys.argv[3]) if len(sys.argv) > 3 else 400
if which == 'best':
    p = [p for p in d['nearCritical'] if p['member'] == '0' and p['block'] == 'p,P-' and abs(p['kappaFloat'] + 2.832) < 1e-2][0]
elif which.startswith('off'): p = d['offShell'][int(which[3:])]
else: p = d['nearCritical'][int(which)]
NM = p['block']; r0 = float(Fr(p['member'])); T0 = np.array(p['TFloat']); k0 = p['kappaFloat']
a0 = F.index(NM, T0, k0, r0)
ch = C.Chamber(F, NM, a0['inK'][1], a0['inZ'][1], vary_r=vary_r); ch.r_fixed = r0
x = np.concatenate([T0, [k0]] + ([[r0]] if vary_r else []))
print('start: nearCritical/offShell %s, member %s block %s kappa %.6f index %s inertia K %s kernel %s ; max|G| %.5f scaled %.5f ; vary r: %s' % (which, p['member'], NM, k0, a0['index'], a0['inK'], a0['inZ'], np.abs(ch.Gx(x)).max(), np.sqrt(2 * ch.f(x)), vary_r))
c, _, items = ch.cons(x, grad=False); print('   chamber constraints (signed eigenvalues, >0 inside):', np.array2string(c, precision=6), items)
x_start = x.copy()
for delta in (min(1e-3, 0.5 * c.min()), 1e-4, 1e-5, 1e-6, 1e-8):
    if delta > c.min(): delta = 0.5 * c.min()
    cons = [dict(type='ineq', fun=lambda z, dl=delta: ch.cons(z, grad=False)[0] - dl, jac=lambda z: ch.cons(z)[1])]
    for rep in range(6):
        res = so.minimize(ch.f, x, jac=ch.df, constraints=cons, method='SLSQP', options=dict(maxiter=maxiter, ftol=1e-15))
        inside, cc = ch.in_chamber(res.x)
        moved = np.linalg.norm(res.x - x)
        if inside and ch.f(res.x) <= ch.f(x): x = res.x
        if res.status == 0 or moved < 1e-10 or not inside: break
    T, kap, r = ch.unpack(x); a = F.index(NM, T, kap, r); rr, lam, act = C.kkt(ch, x, delta)
    print('delta %.1e: SLSQP status %d (%s) it %d ; max|G_k| %.6f scaled %.6f ; kappa %.6f r %.6f ; index %s K%s Z%s ; constraints %s ; KKT rel. residual %.2e multipliers %s active %s ; |grad f| %.3e ; |x-x0| %.4f' % (
        delta, res.status, res.message[:40], res.nit, np.abs(ch.Gx(x)).max(), np.sqrt(2 * ch.f(x)), kap, r, a['index'], a['inK'], a['inZ'], np.array2string(cc, precision=7), rr, np.array2string(np.array(lam), precision=4), act, np.linalg.norm(ch.df(x)), np.linalg.norm(x - x_start)))
    sys.stdout.flush()
np.save(L.HERE + 'sqp_end_%s_%d.npy' % (which, int(vary_r)), np.concatenate([x, [] if vary_r else [r0]]))
print('all blocks at end:', F.fmt(*ch.unpack(x)))
# (c) Newton from the end point at fixed (kappa, r): nearest zero found, distance, index
T, kap, r = ch.unpack(x); Tz, ok = F.newton(T.copy(), kap, r, it=100)
print('(c) Newton in T at fixed kappa, r from the constrained end point: converged %s, max|G| %.2e ; distance |Tz - T|_2 %.5f max %.5f (|T|_2 %.4f) ; relative %.4f' % (ok, np.abs(F.G(Tz, kap, r)).max(), np.linalg.norm(Tz - T), np.abs(Tz - T).max(), np.linalg.norm(T), np.linalg.norm(Tz - T) / np.linalg.norm(T)))
print('    blocks at that zero:', F.fmt(Tz, kap, r))
Jx = ch.Jx(x); dx = -np.linalg.lstsq(Jx, ch.Gx(x), rcond=None)[0]
print('    least-norm Newton correction at the end point: |dx|_2 %.5f (T part %.5f)' % (np.linalg.norm(dx), np.linalg.norm(dx[:59])))
