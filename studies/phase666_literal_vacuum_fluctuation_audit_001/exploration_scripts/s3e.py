#!/usr/bin/env python3
"""x667 S3 part E: at TUNED couplings (generic couplings have no Jordan chains and no kernel at all on the null cone),
classify the null-cone root vectors of order >= 2 of the frozen pencil P(u) = P0 + u P1 along p(u), p(0) null, p(0) != 0:
   K1 = ker P0 ;  leaders L = { t0 in K1 : P1 t0 in Im P0 }  (first vectors of chains of length >= 2, including the
   directions that are in the kernel for every u);
   how many leaders are annihilated by the principal symbol sigma(p(0)) (constraint / multiplier type),
   how many are of the pure-gradient form p (x) eps.
Exact (Fractions), 48 block types of size 56, signature (8,6).   usage: s3e.py eps theory"""
import sys, time
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import cl, blocks
from cl import NAX, NM, DIM, POP
t0 = time.time()
eps = int(sys.argv[1]) if len(sys.argv) > 1 else 1
theory = sys.argv[2] if len(sys.argv) > 2 else 'I'
clist = [Fr(x) for x in (sys.argv[3].split(',') if len(sys.argv) > 3 else ['-48', '-56/3', '-16', '0', '16', '112/3', '48', '208', '224', '100'])]
sig = cl.sig86()
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x667 S3e  eps=%+d theory %s : null-cone chain leaders at tuned couplings' % (eps, theory))
C = cl.Cl(sig, eps); Ginv = C.ginv_diag()
N1 = (Ginv @ C.N_tilde()).tocsr(); N1p = (Ginv @ C.Np_tilde()).tocsr()
H3 = (2 * N1 + N1p) if theory == 'I' else 3 * N1
ax = (sig.index(1), sig.index(-1))
vdeg = cl.vdeg(); par = vdeg % 2
def tilde(S):
    Sc = S.tocoo(); sgn = np.where((par[Sc.row] == 0) & (par[Sc.col] == 1), -1, 1)
    return sp.csr_matrix((Sc.data * sgn, (Sc.row, Sc.col)), shape=S.shape, dtype=np.int64)
Sraw = [(Ginv @ C.S_tilde(a)).tocsr() for a in ax]
St = [tilde(S) for S in Sraw]
groups = blocks.groups_for_axes(list(ax))
BH, idx = blocks.block_array(H3, groups); B0, _ = blocks.block_array(St[0], groups); B1, _ = blocks.block_array(St[1], groups)
R0, _ = blocks.block_array(Sraw[0], groups); R1, _ = blocks.block_array(Sraw[1], groups)
types = {}
for gi, (K0, classes) in enumerate(groups): types.setdefault(blocks.type_of(K0, sig, list(ax)), []).append(gi)
def matmul(A, B): return [[sum(a * b for a, b in zip(r, c) if a != 0 and b != 0) for c in zip(*B)] for r in A]
for cval in clist:
    tot = dict(K1=0, L=0, Lsig=0, Lgrad=0, gen=0)
    for ty, gl_ in types.items():
        gi = gl_[0]; n = BH.shape[1]; mult = len(gl_)
        M = [[Fr(int(BH[gi][i][j]), 3) - (cval if i == j else 0) for j in range(n)] for i in range(n)]
        s0 = [[Fr(int(B0[gi][i][j])) for j in range(n)] for i in range(n)]; s1 = [[Fr(int(B1[gi][i][j])) for j in range(n)] for i in range(n)]
        P0 = [[M[i][j] + (s0[i][j] - s1[i][j]) / 2 for j in range(n)] for i in range(n)]
        P1 = [[(s0[i][j] + s1[i][j]) / 2 for j in range(n)] for i in range(n)]
        K1 = cl.nullspace_q(P0)
        if not K1: continue
        Wl = cl.nullspace_q([list(r) for r in zip(*P0)])
        K1c = [list(r) for r in zip(*K1)]                       # n x k
        T_ = matmul(matmul(Wl, P1), K1c) if Wl else []
        coef = cl.nullspace_q(T_) if T_ else [[Fr(int(i == j)) for j in range(len(K1))] for i in range(len(K1))]
        Lv = [[sum(cf[k] * K1[k][i] for k in range(len(K1))) for i in range(n)] for cf in coef]
        # generic kernel: rank deficiency at a generic u
        ug = Fr(7, 3)
        gen = n - cl.rank_q([[P0[i][j] + ug * P1[i][j] for j in range(n)] for i in range(n)])
        tot['K1'] += len(K1) * mult; tot['L'] += len(Lv) * mult; tot['gen'] += gen * mult
        if Lv:
            # principal symbol at the null covector p(0) = (theta_0 - theta_1)/2 (raw sigma, not tilde)
            sg = [[(Fr(int(R0[gi][i][j])) - Fr(int(R1[gi][i][j]))) / 2 for j in range(n)] for i in range(n)]
            img = matmul(sg, [list(r) for r in zip(*Lv)])
            rsig = cl.rank_q(img) if img and img[0] else 0
            tot['Lsig'] += (len(Lv) - rsig) * mult
            # pure-gradient directions p (x) e_J inside the block: basis vectors (b=ax0, J) - (b=ax1, J) pairs (upper comps p^0 = 1/2, p^1 = -1/2)
            idxrow = idx[gi]; pos = {int(g_): i for i, g_ in enumerate(idxrow)}
            grads = []
            for i, g_ in enumerate(idxrow):
                b, J = divmod(int(g_), NM)
                if b == ax[0]:
                    j2 = pos.get(ax[1] * NM + J)
                    if j2 is not None:
                        v = [Fr(0)] * n; v[i] = Fr(1); v[j2] = Fr(-1); grads.append(v)
            # dim(L ∩ span(grads)) = dim L + dim grads - rank(L ∪ grads)
            r_all = cl.rank_q(Lv + grads) if grads else len(Lv)
            tot['Lgrad'] += (len(Lv) + len(grads) - r_all) * mult
    P('  c = %-7s: null-cone kernel %6d ; kernel at generic u %6d ; chain leaders (order>=2) %6d ; of which annihilated by sigma(p) %6d ; of which pure gradients p(x)eps %6d' %
      (cval, tot['K1'], tot['gen'], tot['L'], tot['Lsig'], tot['Lgrad']))
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s3e_eps%d_%s.txt' % (eps, theory), 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
