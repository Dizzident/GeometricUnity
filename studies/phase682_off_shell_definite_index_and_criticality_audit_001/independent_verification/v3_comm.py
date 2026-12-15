#!/usr/bin/env python3
"""VERIFIER 682 item 3: are the four blocks the finest closed decomposition at OFF-SHELL points?  (float)
(i) form version: {X : K X = X^t K, A X = X^t A} (a closed splitting of the pencil s A + K gives a non-scalar projection in it);
(ii) operator version (as verifier 681): commutant of P_b^-1 K_b and P_b^-1 A_b.   usage: v3_comm.py pointindex ..."""
import sys
sys.dont_write_bytecode = True
from fractions import Fraction as Fr
import numpy as np, scipy.linalg as sla
import lib682f, lib682v as L
F = lib682f.Fast(); d = L.load_points()
for pi in [int(a) for a in sys.argv[1:]]:
    p = d['offShell'][pi]; r = float(Fr(p['member'])); kap = p['kappaFloat']; T = np.array(p['TFloat'])
    for nm in ('p,P-', 'p,P+', 'k,P+', 'k,P-'):
        b = F.B[nm]; K = F.K(nm, T, kap, r); A = b['A0'] + r * b['AO']; n = K.shape[0]; I = np.eye(n)
        K = K / np.abs(K).max(); A = A / np.abs(A).max()
        # vec row-major: (K X)_ij -> kron(K, I) ; (X^t K)_ij = sum_k X_ki K_kj -> permuted kron
        Pm = np.zeros((n * n, n * n)); idx = np.arange(n * n).reshape(n, n); Pm[idx.ravel(), idx.T.ravel()] = 1      # vec(X^t) = Pm vec(X)
        rows = []
        for M in (K, A):
            rows.append(np.kron(M, I) - np.kron(I, M.T) @ Pm)
        s1 = sla.svdvals(np.vstack(rows))
        H0 = np.linalg.solve(b['P'], K); A2 = np.linalg.solve(b['P'], A); H0 /= np.abs(H0).max(); A2 /= np.abs(A2).max()
        s2 = sla.svdvals(np.vstack([np.kron(I, X.T) - np.kron(X, I) for X in (H0, A2)]))
        print('point %d (r=%s, named %s) block %-4s n %d: FORM commutant dim %d (smallest sv %s) ; OPERATOR commutant dim %d (smallest sv %s)' % (
            pi, p['member'], p['block'], nm, n, int((s1 < 1e-9 * s1[0]).sum()), ' '.join('%.1e' % x for x in s1[-3:]), int((s2 < 1e-9 * s2[0]).sum()), ' '.join('%.1e' % x for x in s2[-3:])))
        sys.stdout.flush()
