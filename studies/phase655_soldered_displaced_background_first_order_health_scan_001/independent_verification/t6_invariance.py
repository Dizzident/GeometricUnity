"""O^dagger T0 (algebra-valued bivector Psi^{ab}) is invariant under the soldered Lorentz group => <T0,O(d_B t)> sqrt g is a
total derivative for every metric (no h-t cross term from it). Also T0 invariant (delta t = 0 under diffeos/Lorentz)."""
import random, numpy as np
from fractions import Fraction as Fr
from model import *
from t4_scan import proj_member, rnd
import la
rng = random.Random(5)
def ad_alg(X):
    A = np.zeros((16, 16), dtype=object)
    for I in masks:
        c = coords(2 * brC(X, Fb[I]))
        for J in masks: A[J, I] = Fr(c[J], 2)
    return A
def vec_gen(c, d):      # (L v)_a = sum_b L[a,b] v_b, acting on lower-index components
    L = np.zeros((4, 4), dtype=object); L[...] = Fr(0)
    L[c, d] += eta[c]*0 + 1 * eta[d] * 0   # placeholder
    return L
ok_all = True
for (c, d) in pairs:
    adm = ad_alg(0.5 * g[c] @ g[d])               # [1/2 gamma_c gamma_d, gamma_a] = eta_da gamma_c - eta_ca gamma_d
    # induced action on components v_a of v = v^a... choose L so that theta_a = gamma_a is invariant: (L gamma)_a + ad(gamma_a) = 0
    L = np.zeros((4, 4), dtype=object); L[...] = Fr(0)
    # ad: gamma_a -> eta_da gamma_c - eta_ca gamma_d ; need (L theta)_a = -(that) = sum_b L[a,b] gamma_b
    L[d, c] += -eta[d]; L[c, d] += eta[c]
    G64 = np.zeros((64, 64), dtype=object); G64[...] = Fr(0)
    for a in range(4):
        G64[a*16:(a+1)*16, a*16:(a+1)*16] += adm
        for b in range(4):
            if L[a, b] != 0:
                for J in masks: G64[a*16+J, b*16+J] += L[a, b]
    G96 = np.zeros((96, 96), dtype=object); G96[...] = Fr(0)
    pidx = {p: i for i, p in enumerate(pairs)}
    for i, (a, b) in enumerate(pairs):
        G96[i*16:(i+1)*16, i*16:(i+1)*16] += adm
        for e in range(4):
            # (L F)_{ab} = L[a,e] F_{eb} + L[b,e] F_{ae}
            for (coef, x, y) in ((L[a, e], e, b), (L[b, e], a, e)):
                if coef == 0 or x == y: continue
                sgn = 1 if x < y else -1; j = pidx[(min(x, y), max(x, y))]
                for J in masks: G96[i*16+J, j*16+J] += coef * sgn
    th_inv = ((G64 @ la.frmat(THETA)) == 0).all() and ((G64 @ la.frmat(OTHETA)) == 0).all()
    # equivariance of every base operator: <G64 S, O F> + <S, O G96 F> = 0  i.e. G64^T W + W G96 = 0
    eq = all(((G64.T @ la.frmat(W[k]) + la.frmat(W[k]) @ G96) == 0).all() for k in range(NOPS))
    psi = all((((la.frmat(THETA) @ la.frmat(W[k])) @ G96) == 0).all() and (((la.frmat(OTHETA) @ la.frmat(W[k])) @ G96) == 0).all() for k in range(NOPS))
    print((c, d), 'theta, Omega.theta invariant:', th_inv, '; all 20 base ops equivariant:', eq, '; O^dagger theta, O^dagger Omega.theta invariant:', psi)
    ok_all &= th_inv and eq and psi
print('ALL:', ok_all)
