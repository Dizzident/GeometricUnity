#!/usr/bin/env python3
"""phase681 side check (FLOATING POINT illustration of the argument F1; takes part in no verdict; run once).
Random pencils s A + K, A antisymmetric of rank N with kernel Z, K symmetric, built so that the Schur complement S of
Z^t K Z has a prescribed inertia. Printed: the number of exponents that are purely imaginary, and the signs of
w x flux = -v^+ S v over the eigenvectors. Definite S: all imaginary, one sign. Mixed S: never both."""
import numpy as np
rng = np.random.default_rng(681)
def trial(n, kz, pos):
    N = n - kz
    B = rng.normal(size=(N, N)); Ap = B - B.T
    d = np.array([1.0] * pos + [-1.0] * (N - pos)); Q = rng.normal(size=(N, N)); S = Q @ np.diag(d * rng.uniform(0.5, 2, N)) @ Q.T
    Kzz = rng.normal(size=(kz, kz)); Kzz = Kzz + Kzz.T; Kzy = rng.normal(size=(kz, N))
    K = np.block([[Kzz, Kzy], [Kzy.T, S + Kzy.T @ np.linalg.solve(Kzz, Kzy)]]); A = np.zeros((n, n)); A[kz:, kz:] = Ap
    G = rng.normal(size=(n, n)); A = G.T @ A @ G; K = G.T @ K @ G        # hide the block form
    w, v = np.linalg.eig(np.linalg.solve(K, A)); keep = np.abs(w) > 1e-9; s = -1.0 / w[keep]; v = v[:, keep]
    imag = int(np.sum(np.abs(s.real) < 1e-8 * np.abs(s)))
    signs = set(int(np.sign((np.conj(v[:, i]) @ K @ v[:, i]).real)) for i in range(len(s)) if abs(s[i].real) < 1e-8 * abs(s[i]))
    return len(s), imag, sorted(signs)
for (n, kz, pos) in [(12, 4, 8), (12, 4, 0), (12, 4, 4), (12, 4, 7), (20, 6, 14), (20, 6, 9)]:
    print('n = %d, kernel %d, index (%d,%d): exponents, purely imaginary, signs of v^+ K v on them:' % (n, kz, pos, n - kz - pos), trial(n, kz, pos))
