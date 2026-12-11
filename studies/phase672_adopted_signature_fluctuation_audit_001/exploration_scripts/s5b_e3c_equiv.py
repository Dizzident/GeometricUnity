#!/usr/bin/env python3
"""x673 S5b: commutator member E3C at T = 0 on the full V (orthonormal (7,7)): exact conjugation to the anticommutator symbol, forms, ranks."""
import numpy as np, scipy.sparse as sp, time, sys
import full
from full import n, N, DIM, Q
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
z = lambda M: M.nnz == 0 or not M.data.any()
RO = full.right_omega(); I = sp.identity(DIM, dtype=np.int64, format='csr')
Gd = full.gram_gl(); Gs = sp.diags(Gd, format='csr'); par = np.tile(full.PAR, n); Gt = sp.diags(Gd * (1 - 2 * par), format='csr')
P('=== x673 S5b  E3C vs E3A on V ; U t := t Om^ ; U^2 = 1:', z(RO @ RO - I), '; U^T G U = -(-1)^deg G ... check: U^T G_gl U == G_gl x (-1)^deg:', z(RO.T @ Gs @ RO - Gt), ' == -G_gl x (-1)^deg:', z(RO.T @ Gs @ RO + Gt))
for name, pd in (('e0', {0: 1}), ('S12', {7: 1}), ('e0+2 S12', {0: 1, 7: 2}), ('null e0+e1', {0: 1, 1: 1}), ('null e0+S01', {0: 1, 4: 1})):
    p = [pd.get(a, 0) for a in range(n)]
    SC = full.symbol(p, 1, -1, [(1, 0)]); SA = full.symbol(p, -1, -1, [(1, 0)])
    comps = full.sym9.components([SC, SA])
    P('p = %-12s: sigma_C U = -U sigma_A exactly: %s ; G_gl sigma_A antisym: %s ; G_gl(-1)^deg sigma_C antisym: %s ; G_gl sigma_C symmetric: %s ; rank sigma_C = %s, rank sigma_A = %s [mod p1,p2]' % (
        name, z(SC @ RO + RO @ SA), z(Gs @ SA + (Gs @ SA).T), z(Gt @ SC + (Gt @ SC).T), z(Gs @ SC - (Gs @ SC).T), full.total_rank(comps, SC), full.total_rank(comps, SA)))
P('=> kappa + E3C d_B = U (kappa - E3A d_B) U^-1 (d_B commutes with right multiplication by the parallel Om^): the commutator member at T = 0 is')
P('   the anticommutator symbol with a SCALAR algebraic term; it is formally self-adjoint for the twisted pairing <s, alpha(t)> (alpha = grade involution), not for <s,t>.')
open('out_s5b_e3c_equiv.txt', 'w').write('\n'.join(out) + '\n')
