#!/usr/bin/env python3
"""VERIFIER 681 items 3/4 (float, route-B tables): lambda_max(T) per block at two small-constant points; inertia of kappa' P + R(T) just below and
above lambda_max; grade involution at kappa = 0."""
import sys, json, numpy as np
import lib681
from lib681 import BLK
M = lib681.Member('0_1'); d = json.load(open(lib681.G679)); piv = d['wIndexG']; cW, DW, QW = M.restrict(piv)
def point(ks, idx):
    T, ok = lib681.newton_float(cW, DW, QW, np.array(d['multiStartZeros'][ks][idx], float), float(ks)); T216 = np.zeros(M.n); T216[piv] = T; return T216
def inert(A):
    e = np.linalg.eigvalsh((A + A.T) / 2); return int((e > 0).sum()), int((e < 0).sum())
for ks, idx in (('1.0', 5), ('5.0', 26), ('5.0', 25)):
    kap = float(ks); T216 = point(ks, idx); K0, _ = M.K0f(T216, kap)
    print('--- r = 0 kappa %s stored #%d' % (ks, idx))
    for b in (1, 0, 2, 3):
        ix = [i for i in range(M.n) if M.blk[i] == b]; Pb = M.Pf[np.ix_(ix, ix)]; Rb = K0[np.ix_(ix, ix)] - kap * Pb
        ev = np.linalg.eigvals(-np.linalg.solve(Pb, Rb)); re = ev[np.abs(ev.imag) < 1e-7 * (1 + np.abs(ev))].real
        lm = re.max()
        print('  block %s: largest real root of det(lam P + R(T)) = %.4f (real roots %d of %d; spectral radius %.2f) ; inertia of K0 %s, pairing %s ; inertia of kappa\' P + R at kappa\' = 0.999 lam_max: %s, at 1.001 lam_max: %s, at 10 lam_max: %s ; kappa > lam_max: %s' % (
            BLK[b], lm, len(re), len(ev), np.abs(ev).max(), inert(K0[np.ix_(ix, ix)]), inert(Pb), inert(0.999 * lm * Pb + Rb), inert(1.001 * lm * Pb + Rb), inert(10 * lm * Pb + Rb), kap > lm))
# grade involution at kappa = 0
al = np.array([(-1) ** M.deg[i] for i in range(M.n)], float)
T216 = point('0.0', 0); Ta = al * T216
F = lambda T: M.cf + M.Df @ T + np.einsum('kil,i,l->k', M.Qf, T, T)
def act(T):
    PT = M.Pf @ T; return PT @ M.cf + 0.5 * PT @ (M.Df @ T) + PT @ np.einsum('kil,i,l->k', M.Qf, T, T) / 3
print('grade involution at kappa = 0, stored #0: |F(T)| %.1e ; |F(alpha T)| %.1e ; max |alpha T - T| %.3f ; action %.10f -> %.10f' % (np.abs(F(T216)).max(), np.abs(F(Ta)).max(), np.abs(Ta - T216).max(), act(T216), act(Ta)))
f1 = lib681.float_index(M, T216, 0.0); f2 = lib681.float_index(M, Ta, 0.0)
print('   index per block at T: %s ; at alpha T: %s' % ([f1[b][2] for b in range(4)], [f2[b][2] for b in range(4)]))
J = json.load(open(lib681.REPO + 'phase681_small_constant_critical_point_fluctuation_audit_001/output/small_constant_critical_point_fluctuation_audit.json'))['tables']['criticalPoints']
c0 = [c for c in J if c['r'] == '0' and c['kappa'] == '0']
n_im = 0
for ix_, z in enumerate(d['multiStartZeros']['0.0']):
    T = point('0.0', ix_); a = act(al * T)
    if any(abs(float(c['actionDensityAtCentre']) - a) < 1e-8 * (1 + abs(a)) for c in c0): n_im += 1
print('   mirror images alpha T of the 22 stored kappa = 0 zeros that are themselves in the study list of 36 (by action density): %d' % n_im)
