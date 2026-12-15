#!/usr/bin/env python3
"""VERIFIER 681 item 1 (sector reading): are the four dilation blocks INDECOMPOSABLE under the reduced operator at a critical point?
A closed sub-sector with a closed complement gives a projection commuting with both H0 = P_b^-1 K0_b and A_b = (A_I)_b = P_b^-1 (P A_I)_b.
Test: dimension of the commutant {C : C H0 = H0 C, C A = A C} (float SVD; 1 = scalars only = indecomposable).
usage: e2_commutant.py kappa idx"""
import sys, json, numpy as np, scipy.linalg as sla
import lib681
from lib681 import BLK
M = lib681.Member('0_1'); d = json.load(open(lib681.G679)); piv = d['wIndexG']; cW, DW, QW = M.restrict(piv)
ks = sys.argv[1]; idx = int(sys.argv[2]); kap = float(ks)
T, ok = lib681.newton_float(cW, DW, QW, np.array(d['multiStartZeros'][ks][idx], float), kap); T216 = np.zeros(M.n); T216[piv] = T
K0, _ = M.K0f(T216, kap)
for b in (1, 0, 2, 3):
    ix = [i for i in range(M.n) if M.blk[i] == b]; n = len(ix); Pb = M.Pf[np.ix_(ix, ix)]
    H0 = np.linalg.solve(Pb, K0[np.ix_(ix, ix)]); A = np.linalg.solve(Pb, M.PAf[np.ix_(ix, ix)])
    H0 /= np.abs(H0).max(); A /= np.abs(A).max()
    I = np.eye(n)
    # vec(C X - X C) with row-major vec: (I kron X^T - X kron I) ... use numpy kron with C flattened row-major: (C X)_ij = sum_k C_ik X_kj -> kron(I, X^T); (X C)_ij -> kron(X, I)
    L = np.vstack([np.kron(I, X.T) - np.kron(X, I) for X in (H0, A)])
    s = sla.svdvals(L)
    print('kappa %s #%d block %s n %d: smallest singular values of the commutant system: %s ; commutant dimension (below 1e-9 of the largest): %d' % (ks, idx, BLK[b], n, ' '.join('%.2e' % x for x in s[-4:]), int((s < 1e-9 * s[0]).sum()))); sys.stdout.flush()
