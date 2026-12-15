#!/usr/bin/env python3
"""VERIFIER 681 item 3 (route A, float): family relation at further values of r (not sampled by the study): compare power sums
tr(N_r^(2k)) with (1 - r^2)^k tr(N_0^(2k)) per block, k = 1..6, and odd power sums with 0."""
import numpy as np, lib681
L = np.load('/tmp/claude-1000/s/072839315055/scratchpad/chk/681/routeA_lin.npz'); Pg = L['Pg']; M0 = lib681.Member('0_1')
for r in (1 / 3, 0.9, 1.0, 1.5, 5.0, -2.0):
    worst = 0.0; worst_odd = 0.0
    for b in range(4):
        ix = [i for i in range(216) if M0.blk[i] == b]; Pb = Pg[np.ix_(ix, ix)]
        def N(rr):
            PD = (L['PD0'] + rr * L['PDO'])[np.ix_(ix, ix)]; return np.linalg.solve(Pb, (PD + PD.T) / 2)
        N0 = N(0.0); Nr = N(r); X0 = np.eye(len(ix)); Xr = np.eye(len(ix))
        for k in range(1, 13):
            X0 = X0 @ N0; Xr = Xr @ Nr
            if k % 2 == 0:
                ref = np.trace(np.abs(X0)); worst = max(worst, abs(np.trace(Xr) - (1 - r * r) ** (k // 2) * np.trace(X0)) / max(ref * max(1, abs(1 - r * r)) ** (k // 2), 1e-300))
            else: worst_odd = max(worst_odd, abs(np.trace(Xr)) / np.trace(np.abs(Xr)))
    print('r = %.4f: max relative deviation of tr N_r^(2k) from (1-r^2)^k tr N_0^(2k), k <= 6, all blocks: %.2e ; odd power sums relative: %.2e' % (r, worst, worst_odd))
