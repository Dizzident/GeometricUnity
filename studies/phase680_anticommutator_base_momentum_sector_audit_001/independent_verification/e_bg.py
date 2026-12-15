#!/usr/bin/env python3
"""VERIFIER e_bg: background data and perturbative critical point of the action for member r at kappa, on one side.
G(T) = c + D T + N(T)/3 + kappa T,  c = O_r(F_B), D = O_r d_B on invariant fields, N = pairing-gradient of c3 = <T,O_r(T^T)>.
Float64 (matrix representation); Newton on the stable class (k part, index class 0) of the 216 so(1,3)-invariants;
then the residual is evaluated ON THE FULL SPACE V as a field.   usage: e_bg.py side r_num r_den kappa [start_file]"""
import sys, time, pickle
from fractions import Fraction as Fr
import numpy as np
import geo, hess, vlib
side = sys.argv[1]; r = Fr(int(sys.argv[2]), int(sys.argv[3])); kappa = float(sys.argv[4])
rT = float(vlib.rT_of(side, r)); t0 = time.time()
def P(*a):
    print(' '.join(str(z) for z in a)); sys.stdout.flush()
cx = hess.Ctx(side); R = cx.R; g = cx.g; Gm = geo.Geom(side)
P('=== background side %s r = %s (rT = %s) kappa = %s' % (side, r, rT, kappa))
def spin(A):
    """s(A) = 1/4 sum A^d_c G_d G^c ; [s(A), G_e] = G_d A^d_e"""
    S = np.zeros((128, 128))
    for d_ in range(14):
        for c_ in range(14):
            if A[d_][c_] != 0: S += 0.25 * float(A[d_][c_]) * (R.G[d_] @ R.Gup[c_])
    return S
# check of the spin map
A = Gm.Lam[0]; sA = spin(A)
chk = max(np.abs(sA @ R.G[e] - R.G[e] @ sA - sum(float(A[d_][e]) * R.G[d_] for d_ in range(14))).max() for e in range(14))
P('spin map [s(A),G_e] = G_d A^d_e: max dev', chk)
# curvature and source
F = np.zeros((14, 14, 128, 128))
for a in range(14):
    for b in range(a + 1, 14):
        Fab = spin(Gm.Rmat(a, b)); F[a, b] = Fab; F[b, a] = -Fab
X0, XO = cx.O_of_W(F.copy()); c0 = 0.5 * X0; cO = 0.5 * XO
coef = [np.trace(c0[j] @ R.G[j]) / 128 / g[j] for j in range(14)]
pure = max(np.abs(c0[j] - coef[j] * R.G[j]).max() for j in range(14))
P('E3A(F_B)_j = coefficient x G_j, coefficients:', [round(float(x), 10) for x in coef], ' deviation from pure G_j:', pure)
P('Top^-part of the source equals Top^ E3A(F_B): max dev', max(np.abs(cO[j] - R.Omh @ c0[j]).max() for j in range(14)))
c = c0 + rT * cO
# covariant derivative of an invariant field and D
sL = [spin(Gm.Lam[a]) for a in range(14)]
LamF = np.array([[[float(Gm.Lam[a][c_][b]) for b in range(14)] for c_ in range(14)] for a in range(14)])     # [a][c][b]
def nabla(t):
    Wd = np.zeros((14, 14, 128, 128))
    for a in range(14):
        Wd[a] = sL[a] @ t - t @ sL[a] - np.einsum('cb,cik->bik', LamF[a], t)
    return Wd
def Dop(t):
    X0, XO = cx.O_of_W(nabla(t)); return X0 + rT * XO
def Nop(T):
    """N(T) = O(T^T) + Y_T(T)"""
    X0, XO = cx.O_of_W(R.wedge_sym(T, T)); P0, PO = R.P_of_T(T)
    return 0.5 * (X0 + rT * XO) + R.Y_of(P0, T) + rT * R.Y_of(PO, T)
def Gfield(T): return c + Dop(T) + Nop(T) / 3.0 + kappa * T
# invariants: the 216 and the stable class
C13 = cx.C13; n216 = C13.shape[1]
deg13 = np.array([int(cx.deg[np.nonzero(C13[:, j])[0][0]]) for j in range(n216)]); w13 = np.array([int(cx.w[np.nonzero(C13[:, j])[0][0]]) for j in range(n216)])
kcl = np.isin(deg13 % 4, (1, 2)); stab = np.nonzero(kcl & (w13 == 0))[0]
P('216 invariants by class (k,w=0),(k,w=15),(p,w=0),(p,w=15):', [int((kcl & (w13 == 0)).sum()), int((kcl & (w13 == 15)).sum()), int((~kcl & (w13 == 0)).sum()), int((~kcl & (w13 == 15)).sum())])
C13f = C13.astype(np.float64)
bd = [cx.combo_dense(C13f[:, j]) for j in range(n216)]
def pair216(X): return C13f.T @ cx.pair_all(X)
Pg = np.array([pair216(bd[j]) for j in range(n216)]).T                       # Gram of the pairing on the 216
P('pairing Gram on the 216: symmetric dev', np.abs(Pg - Pg.T).max(), ' couples stable class to the rest:', np.abs(Pg[np.ix_(stab, np.setdiff1d(np.arange(n216), stab))]).max())
PD = np.array([pair216(Dop(bd[j])) for j in range(n216)]).T                   # <b_i, D b_m>
Pc = pair216(c)
P('source pairs with the complement of the stable class: max', np.abs(Pc[np.setdiff1d(np.arange(n216), stab)]).max(), ' (%.0fs)' % (time.time() - t0))
ns = len(stab); Ps = Pg[np.ix_(stab, stab)]
def field(x):
    co = np.zeros(n216); co[stab] = x; return cx.combo_dense(C13f @ co)
def H3s(T):
    """D^2 c3(T) on the stable class (ns x ns), three placements"""
    pT = cx.prep_T(T); FX = np.zeros((n216, ns)); FY = np.zeros((n216, ns))
    for m_, j in enumerate(stab):
        a0, a1, y0, y1 = cx.col(pT, bd[j])
        FX[:, m_] = C13f.T @ (a0 + rT * a1); FY[:, m_] = C13f.T @ (y0 + rT * y1)
    return FX, FY
x = np.linalg.solve(Ps, -Pc[stab] / kappa)
if len(sys.argv) > 5:
    x = np.load(sys.argv[5])
for it in range(12):
    T = field(x); FX, FY = H3s(T)
    H = FX[stab] + FX[stab].T + FY[stab]
    res = Pc[stab] + PD[np.ix_(stab, stab)] @ x + H @ x / 6.0 + kappa * Ps @ x
    J = PD[np.ix_(stab, stab)] + H / 3.0 + kappa * Ps
    dx = np.linalg.solve(J, -res); x = x + dx
    P('  Newton %d: |res| %.3e  |dx| %.3e  (H3 symmetric dev %.1e)  (%.0fs)' % (it, np.abs(res).max(), np.abs(dx).max(), np.abs(H - H.T).max(), time.time() - t0))
    if np.abs(dx).max() < 1e-14: break
T = field(x)
Gf = Gfield(T)
P('FULL-SPACE residual of the field equation at the point: max |entry of G(T)| over all 14 x 128 x 128 matrix entries = %.3e  (scale: max|c| %.3e, max|kappa T| %.3e)' % (np.abs(Gf).max(), np.abs(c).max(), kappa * np.abs(T).max()))
P('  pairing of G(T) with all 3904 stabiliser invariants: max %.3e' % np.abs(cx.pair_all(Gf)).max())
act = R.pair(T, c) + 0.5 * R.pair(T, Dop(T)) + R.c3(T, rT) / 3.0 + 0.5 * kappa * R.pair(T, T)
P('on-shell action density I(T*) = %.12f   ;  <T,T> = %.12f ; <T,c> = %.12f ; c3 = %.12e' % (act, R.pair(T, T), R.pair(T, c), R.c3(T, rT)))
P('  leading term check: 2115/(16 kappa) = %.12f' % (2115 / 16 / kappa))
ev = np.linalg.eigvals(np.linalg.solve(Ps, J))
P('  Hessian on the stable class: min |eigenvalue| %.4f' % np.abs(ev).min())
tag = '%s_r%s_%s_k%g' % (side, r.numerator, r.denominator, kappa)
np.savez(vlib.W + 'bg_%s.npz' % tag, x=x, stab=stab, kappa=kappa, rT=rT, act=act)
P('saved', tag, ' (%.0fs)' % (time.time() - t0))
