#!/usr/bin/env python3
"""x671 M11 [FLOAT exploration only]: dimension of the smallest subspace invariant under BOTH C_s and H (hence under K0 for every rho)
that contains the direction in which K0 first loses definiteness; sector given, rho near the bracket. If small, an exact threshold
polynomial would be available.  usage: m11_krylov.py l sector rho"""
import sys, numpy as np, scipy.linalg as sla
from fractions import Fraction as Fr
import sl
l = int(sys.argv[1]); s_ = int(sys.argv[2]); rho = float(Fr(sys.argv[3]))
S = sl.Sec2('T', -1, l, s_); sg = int(S.sg[0]); E = sg * S.G.astype(float)
L = np.linalg.cholesky(E); Li = sla.solve_triangular(L, np.eye(S.n), lower=True)
H = Li @ (S.Hn / 3.0) @ Li.T * sg; C = Li @ (S.Csn / float(S.Csd)) @ Li.T * sg
x0 = rho ** 0.5; c = 312 + 7.5 / rho
K = C + x0 * (H - c * np.eye(S.n))
w, U = np.linalg.eigh(K); i = np.argmin(np.abs(w)); v = U[:, i]
print('sector %s rho=%.9f: eigenvalue nearest zero %.3e (next %.3e) ; degrees present in the eigenvector: %s' % (S.name, rho, w[i], np.sort(np.abs(w))[1], sorted({int(d) for d, x in zip(S.deg, np.abs(Li.T @ v)) if x > 1e-9})))
Q = v[:, None] / np.linalg.norm(v); dims = [1]
for it in range(60):
    Y = np.hstack([H @ Q, C @ Q]); Y -= Q @ (Q.T @ Y); Y -= Q @ (Q.T @ Y)
    Uq, s, _ = np.linalg.svd(Y, full_matrices=False); r = int((s > 1e-7 * max(1.0, s[0])).sum())
    if r == 0: break
    Q = np.hstack([Q, Uq[:, :r]]); dims.append(Q.shape[1])
    if Q.shape[1] > 900: break
print('   growth of the generated subspace:', dims, ' final dim', Q.shape[1], 'of', S.n)
