#!/usr/bin/env python3
"""x673 S2: the chirally projected member on the full fluctuation space V (229376), exact integer identities + ranks mod two primes.
usage: s2_chiral_full.py s   (s = +1 / -1)"""
import sys, time
import numpy as np, scipy.sparse as sp
import full
from full import n, N, DIM, Q, FULL
s = int(sys.argv[1]) if len(sys.argv) > 1 else 1
out = []
def P(*a):
    st = ' '.join(str(z) for z in a); print(st); out.append(st); sys.stdout.flush()
t0 = time.time()
P('=== x673 S2 chiral member (1 %s Om^) E3A on V, orthonormal (7,7) frame; primes %d %d' % ('+' if s > 0 else '-', full.P1, full.P2))
P('Om^2 = %d ; Om anticommutes with gamma_a: %s' % (int(full.cl.sign(FULL, FULL)), all(int(full.cl.sign(FULL, 1 << a)) == -int(full.cl.sign(1 << a, FULL)) for a in range(n))))
Pp, P0, Pmn = full.charge_projectors()
if s < 0: Pp, Pmn = Pmn, Pp          # "plus" := the charge of the operator
z = lambda M: M.nnz == 0 or not M.data.any()
P('projectors: Pi_+ + Pi_0 + Pi_- = 1: %s ; ranks (traces/2): %d %d %d' % (z(Pp + P0 + Pmn - 2 * sp.identity(DIM, dtype=np.int64)), Pp.diagonal().sum() // 2, P0.diagonal().sum() // 2, Pmn.diagonal().sum() // 2))
pre = full.Pm(s)
import os, scipy.sparse
fa = 'A4_%s.npz' % ('p' if s > 0 else 'm')
if os.path.exists(fa): A4 = scipy.sparse.load_npz(fa).tocsr()
else:
    A4 = full.alg(s); A4.eliminate_zeros(); scipy.sparse.save_npz(fa, A4)
P('A4 = 4 kappa x O(T^. + .^T): nnz %d (%.0fs)' % (A4.nnz, time.time() - t0))
P('  A = Pi_+ A Pi_- (charge -1 -> +1 only): A Pi_+ = 0: %s ; A Pi_0 = 0: %s ; Pi_- A = 0: %s ; Pi_0 A = 0: %s ; A^2 = 0: %s' % (z(A4 @ Pp), z(A4 @ P0), z(Pmn @ A4), z(P0 @ A4), z(A4 @ A4)))
Gd = full.gram_gl(); Gs = sp.diags(Gd, dtype=np.int64, format='csr')
GA = (Gs @ A4).tocsr()
P('  gl pairing: G A symmetric: %s ; antisymmetric: %s' % (z(GA - GA.T), z(GA + GA.T)))
dirs = [('e0 horizontal, u=+1', {0: 1}), ('e1 horizontal, u=-1', {1: 1}), ('I trace axis, u=-1', {13: 1}), ('S01 traceless fibre, u=-1', {4: 1}), ('S12 traceless fibre, u=+1', {7: 1}),
        ('e0+2 S12 mixed, u=+5', {0: 1, 7: 2}), ('2 e1 + S12 mixed, u=-3', {1: 2, 7: 1}), ('null e0+e1 (inside the 5)', {0: 1, 1: 1}), ('null S01+S12 (inside the 9)', {4: 1, 7: 1}),
        ('null e0+S01 (mixed)', {0: 1, 4: 1}), ('null e1+S12 (mixed)', {1: 1, 7: 1})]
if len(sys.argv) > 2: dirs = dirs[:int(sys.argv[2])]
for name, pd in dirs:
    p = [pd.get(a, 0) for a in range(n)]
    u = sum(Q[a] * p[a] ** 2 for a in range(n))
    S = full.symbol(p, -1, -1, pre)
    first = (name == dirs[0][0])
    if first:
        P('--- structure of sigma(p) at p = %s: sigma Pi_+ = 0: %s ; Pi_- sigma = 0: %s ; Pi_0 sigma Pi_0 = 0: %s ; Pi_+ sigma Pi_- = 0: %s ; sigma^3 = 0: %s' % (
            name, z(S @ Pp), z(Pmn @ S), z(P0 @ S @ P0), z(Pp @ S @ Pmn), z(S @ S @ S)))
        GS = (Gs @ S).tocsr(); P('    gl pairing: G sigma antisymmetric: %s ; symmetric: %s' % (z(GS + GS.T), z(GS - GS.T)))
        P('    A sigma = 0: %s ; sigma A = 0: %s  => (sigma + A)^2 = sigma^2' % (z(A4 @ S), z(S @ A4)))
    S2 = (S @ S).tocsr(); S2.eliminate_zeros()
    Sm = (S @ Pmn).tocsr(); S0 = (S @ P0).tocsr(); NA = (S + A4).tocsr()
    pat = [S, A4, Sm, S0, S2]
    comps = full.sym9.components(pat); shp = full.shapes_of(comps)
    r_s = full.total_rank(comps, S); r_m = full.total_rank(comps, Sm); r_0 = full.total_rank(comps, S0)
    r_2 = full.total_rank(comps, S2); r_N = full.total_rank(comps, NA)
    r1 = r_N[0]; r2 = r_2[0]
    P('--- p = %s (g(p,p) = %d): blocks %s' % (name, u, shp))
    P('    rank sigma = %s ; on V_- (-> V_0): %s ; on V_0 (-> V_+): %s ; rank sigma^2 (V_- -> V_+): %s ; rank(sigma + A) = %s   [mod p1, p2]  (%.0fs)' % (r_s, r_m, r_0, r_2, r_N, time.time() - t0))
    P('    kernel of sigma: %d = V_+ 57344 + in V_0 %d (gauge 8192) + in V_- %d (gauge 4096) ; beyond gauge %d' % (DIM - r_s[0], 114688 - r_0[0], 57344 - r_m[0], DIM - r_s[0] - 16384))
    P('    Jordan type of the frozen nilpotent N(p) = i sigma(p) + A (N^3 = 0): blocks of size 3: %d, size 2: %d, size 1: %d ; nilpotency index %d' % (r2, r1 - 2 * r2, DIM - 2 * r1 + r2, 3 if r2 else 2))
    if first:
        rA = full.total_rank(comps, A4)
        P('    rank A = %s (direction independent); Jordan type of the algebraic part M = kappa + A: %d blocks of size 2, %d of size 1; ker M = 0 for kappa != 0 (M = kappa(1 + A/kappa), A^2 = 0)' % (rA, rA[0], DIM - 2 * rA[0]))
P('done %.0fs' % (time.time() - t0))
open('out_s2_chiral_%s.txt' % ('p' if s > 0 else 'm'), 'w').write('\n'.join(out) + '\n')
