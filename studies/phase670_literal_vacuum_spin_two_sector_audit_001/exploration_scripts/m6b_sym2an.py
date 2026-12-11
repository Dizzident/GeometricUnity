#!/usr/bin/env python3
"""x671 M6b: analysis of the closed non-unitary sector F = Sym^2(W) on U_0 + U_2, one (part, P) sector, side T.
   weighted form 6<M,M'> = 2 G(u,u') + 5 G(v,v');  pencil  s~ A_nu + sig~ A_I + i om B + C_s + x0 (H - cG) - X_0,
   s~ = s + 2 + 2/3, sig~ = sig - 1 - 2/3  (trace generator absorbed).
 (a) compression of X_0 to ker A_nu (exact)  -> with M4: leading coefficient of det in s~ independent of om: no finite singular point;
 (b) I1: rank of the pencil at rational points mod P1, P2;
 (c) FLOAT CROSS-CHECK ONLY: exponents at xi -> 0 (generalised eigenvalues of (K0 - X_0) v = -s~ A_nu v) and, for comparison, with X_0 = 0.
usage: m6b_sym2an.py eps sector rho [nofloat]"""
import sys, time
from fractions import Fraction as Fr
import numpy as np
import geo, seclib, sl
from geo import P1, P2
t0 = time.time(); eps = int(sys.argv[1]); s_ = int(sys.argv[2]); rho = Fr(sys.argv[3]); out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
S0 = sl.Sec2('T', eps, 0, s_); S2 = sl.Sec2('T', eps, 2, s_); d = np.load('sym2_T_eps%d_sec%d.npz' % (eps, s_))
X02, X20, X22 = d['X02'], d['X20'], d['X22']; L02, L20, L22 = [int(x) for x in d['L']]
n0, n2 = S0.n, S2.n; n = n0 + n2
P('=== x671 M6b F = Sym^2(W), sector (%s,P%s), eps %+d : dim %d + %d = %d' % ('kp'[s_ // 2], '+-'[s_ % 2], eps, n0, n2, n))
# parity gradings of X_0
t3 = np.concatenate([S0.t3, S2.t3]); par = np.concatenate([S0.par, S2.par])
chk = lambda M, la, lb: int(np.count_nonzero((M != 0) & (la[:, None] == lb[None, :])))
P('X_0 flips the Clifford parity (entries preserving it: %d) and preserves the index-3 parity (entries flipping it: %d)' % (
    chk(X02, S0.par, S2.par) + chk(X20, S2.par, S0.par) + chk(X22, S2.par, S2.par),
    sum(int(np.count_nonzero((M != 0) & (la[:, None] != lb[None, :]))) for M, la, lb in ((X02, S0.t3, S2.t3), (X20, S2.t3, S0.t3), (X22, S2.t3, S2.t3)))))
# (a) compression to ker A_nu
if eps == -1:
    k0 = np.load('kerA_T_eps-1_l0_sec%d.npz' % s_); k2 = np.load('kerA_T_eps-1_l2_sec%d.npz' % s_)
    def full(S, k):
        Z = np.zeros((S.n, k['Ze'].shape[1] + k['Zo'].shape[1]), dtype=np.int64)
        Z[S.E, :k['Ze'].shape[1]] = k['Ze']; Z[S.O, k['Ze'].shape[1]:] = k['Zo']; return Z
    Z0 = full(S0, k0); Z2 = full(S2, k2)
    assert not (S0.An @ Z0).any() and not (S2.An @ Z2).any()
    def comp(Zl, X, Zr):
        b = ((np.abs(Zl.T).astype(np.float64) @ np.abs(X).astype(np.float64)) @ np.abs(Zr).astype(np.float64)).max(); assert b < 2.0 ** 62
        return (Zl.T @ X) @ Zr
    c02 = comp(Z0, X02, Z2); c20 = comp(Z2, X20, Z0); c22 = comp(Z2, X22, Z2)
    P('(a) ker A_nu on U_0 + U_2: dim %d + %d ; compression of X_0 to it vanishes identically (exact): blocks 02: %s, 20: %s, 22: %s' % (Z0.shape[1], Z2.shape[1], not c02.any(), not c20.any(), not c22.any()))
    P('    with M4 (compressions of B, C_s, A_I vanish; (H - cG) non-degenerate on ker A_nu): index 1, leading coefficient independent of om -> NO finite singular point ; N = %d + %d = %d' % (n0 - Z0.shape[1], n2 - Z2.shape[1], n - Z0.shape[1] - Z2.shape[1]))
# (b) regularity
class Dummy: pass
Dm = Dummy(); Dm.t3 = t3
assert S0.Bd == S2.Bd
Bn = np.zeros((n, n), dtype=np.int64); Bn[:n0, :n0] = 2 * S0.Bn; Bn[n0:, n0:] = 5 * S2.Bn; Dm.Bn = Bn
ranks = []
for (st, sgt, om, x0), primes in (((Fr(3, 7), Fr(2, 5), Fr(5, 3), Fr(1, 10)), (P1, P2)),):
    rr = []
    for p in primes:
        c = S0.cval(x0 * x0); fm = lambda q: seclib.frac_mod(q, p)
        F0 = np.zeros((n, n), dtype=np.int64)
        F0[:n0, :n0] = (2 * S0.pencil_modp(p, fm(st), fm(sgt), 0, fm(x0), fm(c))) % p
        F0[n0:, n0:] = (5 * S2.pencil_modp(p, fm(st), fm(sgt), 0, fm(x0), fm(c))) % p
        F0[:n0, n0:] = (-(X02 % p) * fm(Fr(2, L02))) % p; F0[n0:, :n0] = (-(X20 % p) * fm(Fr(5, L20))) % p
        F0[n0:, n0:] = (F0[n0:, n0:] - (X22 % p) * fm(Fr(5, L22))) % p
        F = seclib.real_form(Dm, F0, fm(om) * pow(S0.Bd, p - 2, p) % p, p)
        rr.append(geo.rank_modp(F, p))
    ranks.append(((str(st), str(sgt), str(om), str(x0)), rr))
P('(b) I1: rank of the full pencil at a rational point (mod P1, P2), dim %d: %s -> generic kernel %d  (%.0fs)' % (n, ranks, n - max(max(r[1]) for r in ranks), time.time() - t0))
del Bn, Dm
if len(sys.argv) > 4:
    open('out_m6b_sym2_eps%d_sec%d.txt' % (eps, s_), 'w').write('\n'.join(out) + '\n'); sys.exit()
# (c) float cross-check
import scipy.linalg as sla
x0 = float(rho) ** 0.5; c = float(S0.cval(rho))
def blk(S, w):
    K = w * (S.Csn / float(S.Csd) + x0 * (S.Hn / 3.0 - c * S.G)); A = w * S.An / float(S.Ad); return K, A
K0a, A0 = blk(S0, 2.0); K2a, A2 = blk(S2, 5.0)
K = np.zeros((n, n)); A = np.zeros((n, n)); K[:n0, :n0] = K0a; K[n0:, n0:] = K2a; A[:n0, :n0] = A0; A[n0:, n0:] = A2
X = np.zeros((n, n)); X[:n0, n0:] = 2.0 * X02 / L02; X[n0:, :n0] = 5.0 * X20 / L20; X[n0:, n0:] = 5.0 * X22 / L22
def expo(Kmat, lab):
    al, be = sla.eig(Kmat, -A, right=False, homogeneous_eigvals=True)
    fin = np.abs(be) > 1e-9 * np.abs(al).max()
    s = al[fin] / be[fin]
    big = np.abs(s) > 1e7; s = s[~big]
    re = np.abs(s.real); tol = 1e-6 * (1 + np.abs(s))
    P('(c) [FLOAT cross-check, rho = %s] %s: finite exponents %d ; with |Re s~| < 1e-6(1+|s~|): %d ; max |Re s~| = %.6g ; median |Re s~| = %.4g ; |Im s~| range [%.4g, %.4g] ; purely real (|Im| < 1e-6): %d  (%.0fs)' % (
        rho, lab, len(s), int((re < tol).sum()), re.max() if len(s) else 0, np.median(re) if len(s) else 0, np.abs(s.imag).min(), np.abs(s.imag).max(), int((np.abs(s.imag) < 1e-6 * (1 + np.abs(s))).sum()), time.time() - t0))
    return s
sd = expo(K, 'diagonal blocks only (X_0 = 0)'); sx = expo(K - X, 'F = Sym^2(W) (with X_0)')
h, e = np.histogram(sx.real, bins=[-1e9, -3, -2, -1, -0.5, -0.1, -1e-6, 1e-6, 0.1, 0.5, 1, 2, 3, 1e9])
P('    histogram of Re s~ (F sector), bin edges %s : %s' % ([-3, -2, -1, -0.5, -0.1, -1e-6, 1e-6, 0.1, 0.5, 1, 2, 3], h.tolist()))
P('    sum of Re s~ over all exponents: %.6f ; mean %.6f' % (sx.real.sum(), sx.real.mean()))
np.save('expo_sym2_eps%d_sec%d.npy' % (eps, s_), sx)
open('out_m6b_sym2_eps%d_sec%d.txt' % (eps, s_), 'w').write('\n'.join(out) + '\n')
