#!/usr/bin/env python3
"""x671 M8a: EXACT check that on U_l (side T/S) the spectrum of H = (2N+N')/3 lies in phase666's table, degree by degree, using
only components that exist; hence spec(H) >= -48 on U_l.  Operator level on V: prod_mu (60*3*H_up - 180 mu) T_d = 0.
usage: m8a_hspec.py side eps l"""
import sys, pickle
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import cl, build
from cl import NM, DIM
side = sys.argv[1]; eps = int(sys.argv[2]); l = int(sys.argv[3])
O = build.Ops(side, eps, verbose=False); g = O.g
dat = pickle.load(open('basis_%s_l%d.pkl' % (side, l), 'rb')); T = dat['T'].tocsc(); deg = dat['deg']
Gi60 = sp.diags(np.repeat(np.array([60 // x for x in g], dtype=np.int64), NM), dtype=np.int64, format='csr')
H180 = (Gi60 @ (2 * O.Nt + O.Npt)).tocsr()             # 180 H_up
def table(k):
    v = {}
    if 1 <= k <= 13: v['hook'] = Fr(2 * (-24 + 4 * (-1) ** k * (7 - k)) - 48, 3)
    if k <= 13: v['up'] = Fr(2 * (4 * k * (k - 1) if k % 2 == 0 else 4 * k * (13 - k)) + 48 * k, 3)
    if k >= 1: v['down'] = Fr(2 * (4 * (k - 1) * (14 - k) if k % 2 == 0 else 4 * (13 - k) * (14 - k)) + 48 * (14 - k), 3)
    return v
ok = True; mn = None; lines = []
for k in range(15):
    cols = np.nonzero(deg == k)[0]
    if len(cols) == 0: continue
    Y = T[:, cols]; vals = sorted(set(table(k).values()))
    for mu in vals:
        m180 = 180 * mu; assert m180.denominator == 1
        Y = (H180 @ Y - Y * int(m180)).tocsc(); Y.eliminate_zeros()
        assert abs(Y).max() < 2 ** 55 if Y.nnz else True
    z = Y.nnz == 0; ok = ok and z; mn = min(vals) if mn is None else min(mn, min(vals))
    lines.append(' degree %2d (dim %4d): allowed values %s : product vanishes: %s' % (k, len(cols), [str(v) for v in vals], z))
s = '=== x671 M8a side %s eps %+d l=%d: spec(H) on U_l inside the table (existing components only): %s ; least table value %s\n' % (side, eps, l, ok, mn) + '\n'.join(lines)
print(s); open('out_m8a_hspec_%s_eps%d_l%d.txt' % (side, eps, l), 'w').write(s + '\n')
