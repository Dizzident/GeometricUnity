#!/usr/bin/env python3
"""VERIFIER 681 item 2 (route B, float survey): all stored phase679 guesses for r = 0 at kappa in argv: float Newton, action density,
<T,T>, float block inertias and index."""
import sys, json, numpy as np
import lib681
from lib681 import BLK
M = lib681.Member('0_1'); d = json.load(open(lib681.G679)); piv = d['wIndexG']
cW, DW, QW = M.restrict(piv)
print('al =', M.al, ' block sizes', {BLK[b]: M.blk.count(b) for b in range(4)})
Pin = {}
for b in range(4):
    ix = [i for i in range(M.n) if M.blk[i] == b]; e = np.linalg.eigvalsh(M.Pf[np.ix_(ix, ix)]); Pin[b] = (int((e > 0).sum()), int((e < 0).sum()))
print('pairing inertia per block', {BLK[b]: Pin[b] for b in range(4)}, ' rank PA per block', {BLK[b]: int(np.linalg.matrix_rank(M.PAf[np.ix_([i for i in range(M.n) if M.blk[i] == b], [i for i in range(M.n) if M.blk[i] == b])])) for b in range(4)})
for ks in sys.argv[1:]:
    kap = float(ks); zs = d['multiStartZeros'][ks]
    for n_, z in enumerate(zs):
        T0 = np.array(z if not isinstance(z, dict) else z['T'], float)
        T, ok = lib681.newton_float(cW, DW, QW, T0.copy(), kap)
        T216 = np.zeros(M.n); T216[piv] = T
        PT = M.Pf @ T216
        I = PT @ M.cf + 0.5 * PT @ (M.Df @ T216) + PT @ np.einsum('kil,i,l->k', M.Qf, T216, T216) / 3 * 1.0 + 0.5 * kap * PT @ T216
        fi = lib681.float_index(M, T216, kap)
        print('k=%s #%02d ok %s shift %.1e |T| %.5f I %.12f <T,T> %.8f | ' % (ks, n_, ok, np.abs(T - T0).max(), np.linalg.norm(T), I, PT @ T216) +
              ' '.join('%s K%s Z%s idx%s%s' % (BLK[b], fi[b][0], fi[b][1], fi[b][2], '' if fi[b][0] != Pin[b] else '=P') for b in (1, 0, 2, 3)) + ' mineig %.2e' % min(fi[b][3] for b in range(4)))
