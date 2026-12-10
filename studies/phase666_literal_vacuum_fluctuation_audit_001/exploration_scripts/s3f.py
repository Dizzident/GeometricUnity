#!/usr/bin/env python3
"""x667 S3 part F: independent check of the residue inertias of s3b by inertia jumps of the Hermitian frozen pencil
G*(M + sigma~(p(u))) (56-blocks, line p(u), u-form) across shells.  eps, c given.  Exact (Fractions)."""
import sys, time
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import cl, blocks
from cl import NAX, NM, DIM
eps = int(sys.argv[1]); cval = Fr(sys.argv[2]); us = [Fr(x) for x in sys.argv[3].split(',')]
sig = cl.sig86(); C = cl.Cl(sig, eps); Ginv = C.ginv_diag()
N1 = (Ginv @ C.N_tilde()).tocsr(); N1p = (Ginv @ C.Np_tilde()).tocsr(); H3 = 2 * N1 + N1p
ax = (sig.index(1), sig.index(-1)); vdeg = cl.vdeg(); par = vdeg % 2
def tilde(S):
    Sc = S.tocoo(); sgn = np.where((par[Sc.row] == 0) & (par[Sc.col] == 1), -1, 1)
    return sp.csr_matrix((Sc.data * sgn, (Sc.row, Sc.col)), shape=S.shape, dtype=np.int64)
St = [tilde((Ginv @ C.S_tilde(a)).tocsr()) for a in ax]
groups = blocks.groups_for_axes(list(ax))
BH, idx = blocks.block_array(H3, groups); B0, _ = blocks.block_array(St[0], groups); B1, _ = blocks.block_array(St[1], groups)
types = {}
for gi, (K0, classes) in enumerate(groups): types.setdefault(blocks.type_of(K0, sig, list(ax)), []).append(gi)
G = C.G_up('u').astype(np.int64)
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x667 S3f eps=%+d c=%s : total inertia of the Hermitian frozen pencil at the given u (u-form)' % (eps, cval))
prev = None
for u in us:
    tot = [0, 0, 0]
    for ty, gl_ in types.items():
        gi = gl_[0]; n = BH.shape[1]; Gb = G[idx[gi]]
        M = [[int(Gb[i]) * (Fr(int(BH[gi][i][j]), 3) - (cval if i == j else 0) + (u + 1) / 2 * int(B0[gi][i][j]) + (u - 1) / 2 * int(B1[gi][i][j])) for j in range(n)] for i in range(n)]
        assert all(M[i][j] == M[j][i] for i in range(n) for j in range(i))
        ine = cl.inertia_q(M)
        for t in range(3): tot[t] += ine[t] * len(gl_)
    P('   u = %-8s : inertia %s %s' % (u, tuple(tot), ('  jump of n+ from previous: %+d' % (tot[0] - prev)) if prev is not None else ''))
    prev = tot[0]
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s3f_eps%d_c%s.txt' % (eps, str(cval).replace('/', 'o')), 'w').write('\n'.join(out) + '\n')
