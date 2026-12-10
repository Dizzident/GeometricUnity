#!/usr/bin/env python3
"""x667 S2: principal symbol sigma(p) t = E3A(p ^ t) in signature (8,6) (or 68/77): antisymmetry in the pairing,
rank, kernel, gauge part, by causal type of p; decomposition by stabiliser type; second-order symbol form (theory II).
usage: s2.py [sig] [eps]"""
import sys, time, random, math
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import cl, ref, blocks, types13
from cl import NAX, NM, DIM, POP
t0 = time.time()
sigarg = sys.argv[1] if len(sys.argv) > 1 else '86'
eps = int(sys.argv[2]) if len(sys.argv) > 2 else 1
sig = {'86': cl.sig86(), '68': [-x for x in cl.sig86()], '77': [1] * 7 + [-1] * 7}[sigarg]
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x667 S2  signature', sigarg, 'signs', sig, 'eps', eps)
C = cl.Cl(sig, eps); Ginv = C.ginv_diag()
cpos = sig.index(1); cneg = sig.index(-1)
Sc = {c: (Ginv @ C.S_tilde(c)).tocsr() for c in (cpos, cneg)}
P('axes used: positive-norm axis', cpos, ', negative-norm axis', cneg, ' (%.1fs)' % (time.time() - t0))
Gs = {f: C.G_up(f).astype(np.int64) for f in ('u', 'gl')}
# control: reference implementation
R = ref.RefCl(sig, eps); random.seed(5); okref = True
for trial in range(3):
    tv = {}
    while len(tv) < 5: tv[random.randrange(NAX) * NM + random.randrange(NM)] = random.randint(1, 3)
    x = np.zeros(DIM, dtype=np.int64)
    for k, v in tv.items(): x[k] = v
    for c in (cpos, cneg):
        p_low = [Fr(0)] * NAX; p_low[c] = Fr(sig[c])       # p = theta_c = g_c theta^c
        refv = R.to_up(R.E3A(R.pwedge(p_low, R.from_up(tv.items()))))
        y = Sc[c] @ x; fast = {int(k): Fr(int(y[k])) for k in np.nonzero(y)[0]}
        if refv != fast: okref = False
P('control: fast sigma(theta_c) == reference E3A(p^t) on random sparse t:', okref)
for c in (cpos, cneg):
    for f in ('u', 'gl'):
        A = sp.diags(Gs[f], dtype=np.int64, format='csr') @ Sc[c]
        P('  G sigma(theta_%d) antisymmetric, real form %s:' % (c, f), (A + A.T).count_nonzero() == 0)
vdeg = cl.vdeg()
def parity_change(M):
    Mc = M.tocoo(); return set(((vdeg[Mc.row] - vdeg[Mc.col])).tolist())
P('  Clifford degree changes of sigma:', sorted(parity_change(Sc[cpos])))

def analyse(label, pvec):
    """pvec: dict axis -> upper component"""
    axes = sorted(pvec)
    S = sum(pvec[c] * Sc[c] for c in axes)
    S = sp.csr_matrix(S)
    groups = blocks.groups_for_axes(axes)
    A, idx = blocks.block_array(S, groups)
    n = A.shape[1]
    P(''); P('--- %s : p^2 = %s ; %d blocks of size %d' % (label, sum(sig[c] * pvec[c] ** 2 for c in axes), len(groups), n))
    # float cross-check: rank of every block
    fr = np.linalg.matrix_rank(A.astype(float), tol=1e-8)
    P('  [float cross-check] sum over all blocks of numerical rank:', int(fr.sum()))
    # exact: one representative per type, multiplicity = number of blocks of that type
    types = {}
    for gi, (K0, classes) in enumerate(groups): types.setdefault(blocks.type_of(K0, sig, axes), []).append(gi)
    tot_rank = 0; inert = {f: [0, 0, 0] for f in Gs}; okfloat = True
    for ty, gl_ in sorted(types.items()):
        gi = gl_[0]; Ab = A[gi]
        r = cl.rank_q(Ab.tolist()); tot_rank += r * len(gl_)
        if not all(fr[g] == r for g in gl_): okfloat = False
        for f in Gs:
            Gb = Gs[f][idx[gi]]
            Q = (Ab.T * Gb) @ Ab        # S^T G S  (integers)
            i3 = cl.inertia_q(Q.tolist())
            for t in range(3): inert[f][t] += i3[t] * len(gl_)
    P('  EXACT rank of sigma(p) over Q (sum over %d block types x multiplicity): %d  of %d' % (len(types), tot_rank, DIM))
    P('  float ranks of all blocks agree with the exact representative of their type:', okfloat)
    # gauge directions p (x) e_J in the kernel
    rows = []; cols = []; data = []
    for c in axes:
        rows.append(c * NM + np.arange(NM)); cols.append(np.arange(NM)); data.append(np.full(NM, pvec[c], dtype=np.int64))
    Pg = sp.csr_matrix((np.concatenate(data), (np.concatenate(rows), np.concatenate(cols))), shape=(DIM, NM), dtype=np.int64)
    Z = sp.csr_matrix(S @ Pg); Z.eliminate_zeros()
    P('  sigma(p)(p (x) e_J) = 0 for all 16384 J:', Z.nnz == 0, ' => gauge part of kernel 16384; kernel total %d; kernel beyond gauge %d' % (DIM - tot_rank, DIM - tot_rank - NM))
    # i_p sigma(p) = 0  (gauge-perpendicular output): rows contracted with p vanish
    # contraction i_p t = sum_c p^c t_c ; lower comps t_c = g_c t^c
    Z2 = sp.csr_matrix((Pg.T @ sp.diags(np.repeat(np.array(sig, dtype=np.int64), NM), dtype=np.int64)) @ S); Z2.eliminate_zeros()
    P('  i_p sigma(p) t = 0 for all t:', Z2.nnz == 0)
    for f in Gs:
        P('  second-order symbol form sigma^T G sigma (theory II, |Upsilon|^2), real form %s: inertia (n+,n-,n0) = %s' % (f, tuple(inert[f])))
    return A, idx, groups, types

res_pos = analyse('positive-norm p = theta_%d' % cpos, {cpos: 1})
res_neg = analyse('negative-norm p = theta_%d' % cneg, {cneg: 1})
res_null = analyse('null p = theta_%d + theta_%d' % (cpos, cneg), {cpos: 1, cneg: 1})
res_null2 = analyse('null p = 2 theta_%d - 2 theta_%d (scale/sign control)' % (cpos, cneg), {cpos: 2, cneg: -2})

# --- stabiliser-type decomposition at non-null p
def by_type(label, c, res):
    A, idx, groups, types = res
    P(''); P('--- stabiliser-type decomposition, %s (W = p-perp, 13-dim; m = |K|)' % label)
    G = Gs['u']
    form_rank = {}; hook_rank = {}; hook_mat = {}
    ok_inv = True
    for ty, gl_ in sorted(types.items()):
        gi = gl_[0]; K0 = groups[gi][0]; m = bin(K0).count('1'); Ab = A[gi]; idxrow = idx[gi]
        fv = types13.form_vectors(C, K0, c)
        Vm = [types13.to_local(v, idxrow) for (_, _, v) in fv]
        X = blocks.restrict(Ab.tolist(), Vm)
        if X is None: ok_inv = False; continue
        rf = cl.rank_q(X)
        form_rank.setdefault(m, set()).add((len(fv), rf))
        for (k, h, hp) in types13.hook_pairs(C, K0, c, G):
            Vh = [types13.to_local(h, idxrow), types13.to_local(hp, idxrow)]
            Xh = blocks.restrict(Ab.tolist(), Vh)
            if Xh is None: ok_inv = False; continue
            hook_rank.setdefault(k, set()).add(cl.rank_q(Xh)); hook_mat.setdefault(k, set()).add(tuple(tuple(r) for r in Xh))
        rt = cl.rank_q(Ab.tolist())
        # consistency: total rank = form rank + sum of hook ranks x multiplicities within the block
        exp = rf
        for (k, h, hp) in types13.hook_pairs(C, K0, c, G):
            mult = (12 - m) if k == m + 1 else (m - 1)
            exp += mult * cl.rank_q(blocks.restrict(Ab.tolist(), [types13.to_local(h, idxrow), types13.to_local(hp, idxrow)]))
        if exp != rt: ok_inv = False
    P('  form-type and hook-type spans are invariant and account for the block rank in every block type:', ok_inv)
    tot_f = 0; tot_h = 0
    P('  form type L^m(W): m | dim of multiplicity space | rank of sigma on it | x C(13,m)')
    for m in sorted(form_rank):
        (nv, rf), = form_rank[m]; tot_f += rf * math.comb(13, m)
        P('    m=%2d | %d | %d | %d' % (m, nv, rf, rf * math.comb(13, m)))
    P('  hook type H_k(W) pairs (h of Clifford degree k without p, partner of degree k+1 with p): k | rank | 2x2 matrix in basis (h, G_p h) | dim H_k(13)')
    for k in sorted(hook_rank):
        (r,), = [tuple(hook_rank[k])]; dimh = 13 * math.comb(13, k) - math.comb(13, k + 1) - math.comb(13, k - 1)
        tot_h += r * dimh
        mats = hook_mat[k]
        P('    k=%2d | %d | %s | %d' % (k, r, [[str(x) for x in row] for row in list(mats)[0]] if len(mats) == 1 else 'VARIES %d' % len(mats), dimh))
    P('  total form-type rank %d ; total hook-type rank %d ; sum %d' % (tot_f, tot_h, tot_f + tot_h))
by_type('positive-norm p = theta_%d' % cpos, cpos, res_pos)
by_type('negative-norm p = theta_%d' % cneg, cneg, res_neg)
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s2_sig%s_eps%d.txt' % (sigarg, eps), 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
