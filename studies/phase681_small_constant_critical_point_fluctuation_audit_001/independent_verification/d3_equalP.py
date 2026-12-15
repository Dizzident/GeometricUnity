#!/usr/bin/env python3
"""VERIFIER 681: the zeros at r = 0, kappa = 5 of my search whose K0 inertia equals the pairing's on all four blocks (float): exact recheck
(mp Newton, 160-bit rational point, exact inertias), plus float lambda_max(T) per block."""
import glob, pickle, json, numpy as np
from fractions import Fraction as Fr
import lib681
M = lib681.Member('0_1'); d = json.load(open(lib681.G679)); piv = d['wIndexG']; kap = Fr(5)
rows = []
for fn in sorted(glob.glob('/tmp/claude-1000/s/072839315055/scratchpad/chk/681/search_0_1_5.0_*.pkl')): rows += pickle.load(open(fn, 'rb'))
PinE = {}
for b in range(4):
    ix = [i for i in range(M.n) if M.blk[i] == b]; PinE[b] = lib681.inertia_exact([[M.P[i][j] for j in ix] for i in ix])[:2]
print('exact pairing inertia per block', {lib681.BLK[b]: PinE[b] for b in range(4)})
for r_ in [r_ for r_ in rows if r_['difP'] == 0]:
    Tm, last, res = lib681.newton_mp(M, piv, r_['T'], kap, dps=70); Tq = lib681.to_dyadic(Tm, 160)
    T216 = [Fr(0)] * M.n
    for i, p in enumerate(piv): T216[p] = Tq[i]
    K0, PA = M.K0x(T216, kap); out = []; lm = []
    Tf = np.array([float(x) for x in T216]); K0f, _ = M.K0f(Tf, 5.0)
    for b in range(4):
        ix = [i for i in range(M.n) if M.blk[i] == b]; ba = lib681.block_analysis(K0, PA, ix, want_z=False); out.append((ba['inK'][:2] == PinE[b], ba['index']))
        Pb = M.Pf[np.ix_(ix, ix)]; ev = np.linalg.eigvals(-np.linalg.solve(Pb, K0f[np.ix_(ix, ix)] - 5.0 * Pb)); re = ev[np.abs(ev.imag) < 1e-7 * (1 + np.abs(ev))].real; lm.append(round(float(re.max()), 3))
    print('I %.8f norm %.4f: exact K0 inertia equals pairing per block (with index): %s ; float lambda_max(T) per block: %s' % (r_['I'], r_['norm'], out, lm))
