#!/usr/bin/env python3
"""VERIFIER 682 item 4(a): from the study's best near-critical definite iterate (r = 0, block p,P-, kappa ~ -2.832):
 full Newton in T at fixed kappa ; Newton flow (damped, small steps: G(T(s)) = e^-s G(T0)) ; least-norm Newton in (T,kappa) and (T,kappa,r).
 Index of the named block monitored along every straight segment (fine sampling)."""
import sys
sys.dont_write_bytecode = True
from fractions import Fraction as Fr
import numpy as np
import lib682f, lib682v as L
F = lib682f.Fast(); d = L.load_points(); NM = 'p,P-'
cand = [p for p in d['nearCritical'] if p['member'] == '0' and p['block'] == NM and abs(p['kappaFloat'] + 2.832) < 1e-2]
p = cand[0]; T0 = np.array(p['TFloat']); k0 = p['kappaFloat']; r0 = 0.0
def state(T, kap, r):
    a = F.index(NM, T, kap, r); return a['index'], a['inK'], a['inZ'], a['mK'], a['mZ']
G0 = F.G(T0, k0, r0)
print('iterate: %s ; kappa %.10f ; max|G_k| %.6f (study 0.04662; stored float %.6f) ; scaled residual sqrt(sum |P_kk| G_k^2) %.6f ; |T|_2 %.4f |T|max %.4f' % (p['kind'], k0, np.abs(G0).max(), p['explorationMaxAbsG'], np.linalg.norm(F.gs * G0), np.linalg.norm(T0), np.abs(T0).max()))
print('all blocks at the iterate:', F.fmt(T0, k0, r0))
a0 = F.index(NM, T0, k0, r0)
print('equilibrated eigenvalues nearest zero, K_b: %s ; kernel compression: %s' % (np.array2string(np.sort(np.abs(a0['eK']))[:4], precision=5), np.array2string(np.sort(np.abs(a0['eZ']))[:4], precision=5)))
print('   signed: K_b largest negative %.5f smallest positive %.5f ; kernel largest negative %.5f smallest positive %.5f' % (a0['eK'][a0['eK'] < 0].max(), a0['eK'][a0['eK'] > 0].min(), a0['eZ'][a0['eZ'] < 0].max() if (a0['eZ'] < 0).any() else np.nan, a0['eZ'][a0['eZ'] > 0].min() if (a0['eZ'] > 0).any() else np.nan))
def segment(xa, xb, nsamp=400):
    """first change of (inK, inZ) along the segment; returns (fraction, description) or None"""
    prev = state(xa[:59], xa[59], xa[60]); ev = []
    for q in range(1, nsamp + 1):
        x = xa + (xb - xa) * q / nsamp; s = state(x[:59], x[59], x[60])
        if s[1] != prev[1] or s[2] != prev[2]:
            ev.append((q / nsamp, 'K_b inertia %s->%s' % (prev[1], s[1]) if s[1] != prev[1] else '', 'kernel inertia %s->%s' % (prev[2], s[2]) if s[2] != prev[2] else '', 'index %s->%s' % (prev[0], s[0])))
        prev = s
    return ev
def run(mode, damp=None, maxit=60):
    print('--- %s%s' % (mode, '' if damp is None else ' (step fraction %g)' % damp))
    x = np.concatenate([T0, [k0, r0]]); lost = False; path = 0.0
    for it in range(maxit):
        T, kap, r = x[:59], x[59], x[60]; G = F.G(T, kap, r); J = F.J(T, kap, r)
        if mode == 'T': dx = np.concatenate([-np.linalg.solve(J, G), [0, 0]])
        elif mode == 'Tk':
            Jx = np.hstack([J, T[:, None]]); dx = np.concatenate([-np.linalg.lstsq(Jx, G, rcond=None)[0], [0]])
        else:
            Jx = np.hstack([J, T[:, None], F.Gr(T)[:, None]]); dx = -np.linalg.lstsq(Jx, G, rcond=None)[0]
        if damp: dx = dx * damp
        xn = x + dx; ev = segment(x, xn, 200 if damp else 2000)
        for e in ev:
            if not lost or not damp:
                print('   step %d at fraction %.4f (path length in T so far %.5f + %.5f): %s %s ; %s' % (it, e[0], path, e[0] * np.linalg.norm(dx[:59]), e[1], e[2], e[3]))
            lost = True
        path += np.linalg.norm(dx[:59]); x = xn; res = np.abs(F.G(x[:59], x[59], x[60])).max(); s = state(x[:59], x[59], x[60])
        if (not damp) or it % 25 == 0: print('   it %d: max|G_k| %.3e |dT|_2 %.3e kappa %.6f r %.6f index %s K%s Z%s' % (it, res, np.linalg.norm(dx[:59]), x[59], x[60], s[0], s[1], s[2]))
        if res < 1e-13: break
        if res > 1e6: print('   diverged'); break
    T, kap, r = x[:59], x[59], x[60]
    print('   END: max|G_k| %.3e ; kappa %.8f r %.8f ; |T - T0|_2 = %.5f, max %.5f (|T0|_2 %.4f) ; total path %.5f' % (np.abs(F.G(T, kap, r)).max(), kap, r, np.linalg.norm(T - T0), np.abs(T - T0).max(), np.linalg.norm(T0), path))
    print('   END blocks:', F.fmt(T, kap, r))
    return x
xa = run('T'); np.save(L.HERE + 'zero_newton_T.npy', xa)
run('T', damp=0.01, maxit=2500)
xb = run('Tk'); np.save(L.HERE + 'zero_newton_Tk.npy', xb)
run('Tk', damp=0.01, maxit=2500)
xc = run('Tkr'); np.save(L.HERE + 'zero_newton_Tkr.npy', xc)
run('Tkr', damp=0.01, maxit=2500)
