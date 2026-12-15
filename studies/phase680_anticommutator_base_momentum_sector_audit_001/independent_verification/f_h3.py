#!/usr/bin/env python3
"""VERIFIER f_h3: columns of the second variation of c3 on V^stab at a dyadic point T~ of the stable class.
usage: f_h3.py side bgtag|random bits lo hi   -> h3_<side>_<bgtag>_<lo>.npz"""
import sys, time, numpy as np
import hess, vlib
side, tag, bits, lo, hi = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]), int(sys.argv[5])
t0 = time.time(); cx = hess.Ctx(side); n = cx.n
C13 = cx.C13.astype(np.float64); n216 = C13.shape[1]
if tag.startswith('random'):
    deg13 = np.array([int(cx.deg[np.nonzero(cx.C13[:, j])[0][0]]) for j in range(n216)]); w13 = np.array([int(cx.w[np.nonzero(cx.C13[:, j])[0][0]]) for j in range(n216)])
    stab = np.nonzero(np.isin(deg13 % 4, (1, 2)) & (w13 == 0))[0]
    rng = np.random.default_rng(680); xi = rng.integers(-3, 4, len(stab)); xi[xi == 0] = 1; bits = 0
else:
    b = np.load(vlib.W + 'bg_%s.npz' % tag); stab = b['stab']; xi = np.rint(b['x'] * 2.0 ** bits).astype(np.int64)
co = np.zeros(n216); co[stab] = xi / 2.0 ** bits
T = cx.combo_dense(C13 @ co); pT = cx.prep_T(T)
sec = vlib.load(side)['sec']; order = np.argsort(sec, kind='stable')
cols = order[lo:hi]
out = [np.zeros((n, len(cols))) for _ in range(4)]
for q, j in enumerate(cols):
    r4 = cx.col(pT, cx.basis_dense(int(j)))
    for k in range(4): out[k][:, q] = r4[k]
    if q % 200 == 0: print(q, '%.0fs' % (time.time() - t0)); sys.stdout.flush()
np.savez(vlib.W + 'h3_%s_%s_%d.npz' % (side, tag, lo), cols=cols, FX0=out[0], FXO=out[1], FY0=out[2], FYO=out[3], xi=xi, bits=bits, stab=stab)
print('done %.0fs' % (time.time() - t0))
