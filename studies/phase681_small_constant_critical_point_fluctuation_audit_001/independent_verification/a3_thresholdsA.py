#!/usr/bin/env python3
"""VERIFIER 681 item 3, route A (float): zero-displacement largest real root per dilation block from the matrix-representation P and P D
(E3A part + r * Top^ part), members r = 0, 1/2, 2, 3; and entrywise check of the r = 1/2 and r = 2 tables against route A."""
import numpy as np, lib681
L = np.load('/tmp/claude-1000/s/072839315055/scratchpad/chk/681/routeA_lin.npz'); M0 = lib681.Member('0_1')
for tag, r in (('1_2', 0.5), ('2_1', 2.0)):
    M = lib681.Member(tag); PD = L['PD0'] + r * L['PDO']
    print('member r = %s: tables P D vs route A (E3A + r Top^): max dev %.2e (max entry %.2e) ; P c: %.2e' % (r, np.abs(M.Pf @ M.Df - PD).max(), np.abs(PD).max(), np.abs(M.Pf @ M.cf - L['Pc0'] - r * L['PcO']).max()))
for r in (0.0, 0.5, 2.0, 3.0):
    PD = L['PD0'] + r * L['PDO']; R = (PD + PD.T) / 2; out = []
    for b in (1, 0, 2, 3):
        ix = [i for i in range(216) if M0.blk[i] == b]; ev = np.linalg.eigvals(-np.linalg.solve(L['Pg'][np.ix_(ix, ix)], R[np.ix_(ix, ix)]))
        re = ev[np.abs(ev.imag) < 1e-6 * (1 + np.abs(ev))].real; out.append('%.5f' % re.max())
    print('route A, r = %s: largest real root per block (p,P-),(p,P+),(k,P+),(k,P-):' % r, out)
