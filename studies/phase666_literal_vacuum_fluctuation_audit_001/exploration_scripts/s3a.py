#!/usr/bin/env python3
"""x667 S3 part A: the frozen pencil  E(p) = i sigma(p) + M,  M = n_E x0 (Hess1 - c)  [theory I]  or n_E x0 (N1 - c) [theory II],
reduced exactly to stabiliser types for p = s * theta_c (non-null), symbolic in (c, s).  Units n_E = x0 = 1, i.e. p is
measured in units of x0 and u := g(p,p)/x0^2.   Real form of the pencil: odd Clifford degrees multiplied by i:
   E_real = M + sigma~ ,  sigma~_{rc} = -sigma_{rc} (row even, col odd), +sigma_{rc} (row odd, col even).
usage: s3a.py [sig] [eps]"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp, sympy as sy
import cl, blocks, types13
from cl import NAX, NM, DIM, POP
t0 = time.time()
sigarg = sys.argv[1] if len(sys.argv) > 1 else '86'
eps = int(sys.argv[2]) if len(sys.argv) > 2 else 1
sig = {'86': cl.sig86(), '68': [-x for x in cl.sig86()], '77': [1] * 7 + [-1] * 7}[sigarg]
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x667 S3a  signature', sigarg, 'eps', eps)
C = cl.Cl(sig, eps); Ginv = C.ginv_diag()
N1 = (Ginv @ C.N_tilde()).tocsr(); N1p = (Ginv @ C.Np_tilde()).tocsr()
G = C.G_up('u').astype(np.int64)
cs, ss, us = sy.symbols('c s u')
def tosym(X): return sy.Matrix([[sy.Rational(x.numerator, x.denominator) for x in r] for r in X])
store = {}
for c_ax in (sig.index(1), sig.index(-1)):
    sc = sig[c_ax]
    S = (Ginv @ C.S_tilde(c_ax)).tocsr()
    groups = blocks.groups_for_axes([c_ax])
    AS, idx = blocks.block_array(S, groups); AN, _ = blocks.block_array(N1, groups); ANp, _ = blocks.block_array(N1p, groups)
    types = {}
    for gi, (K0, classes) in enumerate(groups): types.setdefault(blocks.type_of(K0, sig, [c_ax]), []).append(gi)
    P(''); P('##### p = s * theta_%d  (g(p,p) = %+d s^2) ; %d block types' % (c_ax, sc, len(types)))
    formred = {}; hookred = {}; consistent = True
    for ty, gl_ in sorted(types.items()):
        gi = gl_[0]; K0 = groups[gi][0]; m = bin(K0).count('1'); idxrow = idx[gi]
        fv = types13.form_vectors(C, K0, c_ax)
        Vm = [types13.to_local(v, idxrow) for (_, _, v) in fv]
        labs = tuple((lab, d) for (lab, d, _) in fv)
        XS = blocks.restrict(AS[gi].tolist(), Vm); XN = blocks.restrict(AN[gi].tolist(), Vm); XNp = blocks.restrict(ANp[gi].tolist(), Vm)
        Gb = G[idxrow]
        Gred = [[sum(Vm[i][t] * int(Gb[t]) * Vm[j][t] for t in range(len(idxrow))) for j in range(len(Vm))] for i in range(len(Vm))]
        # normalise the weight sign: G_irrep(e_K) = sign so that Gred is type independent up to this sign
        key = (labs, tuple(map(tuple, XS)), tuple(map(tuple, XN)), tuple(map(tuple, XNp)))
        gkey = tuple(map(tuple, Gred))
        if m in formred:
            if formred[m][0] != key: consistent = False
            if formred[m][1] != gkey and formred[m][1] != tuple(tuple(-x for x in r) for r in gkey): consistent = False
        else: formred[m] = (key, gkey)
        for (k, h, hp) in types13.hook_pairs(C, K0, c_ax, G):
            Vh = [types13.to_local(h, idxrow), types13.to_local(hp, idxrow)]
            XhS = blocks.restrict(AS[gi].tolist(), Vh); XhN = blocks.restrict(AN[gi].tolist(), Vh); XhNp = blocks.restrict(ANp[gi].tolist(), Vh)
            hk = (tuple(map(tuple, XhS)), tuple(map(tuple, XhN)), tuple(map(tuple, XhNp)))
            if k in hookred and hookred[k] != hk: consistent = False
            hookred[k] = hk
    P('reduced matrices are identical for all block types with the same m (form type) / same k (hook type):', consistent)
    store[c_ax] = (formred, hookred)
    for theory in ('I', 'II'):
        P(''); P('--- theory %s, axis %d' % (theory, c_ax))
        P(' hook pairs (basis h [degree k, no p], G_p h [degree k+1]):  k | M-eigenvalues (mu_k, mu_{k+1}) | det E_real | shell u')
        for k in sorted(hookred):
            XhS, XhN, XhNp = [tosym(x) for x in hookred[k]]
            Mh = (2 * XhN + XhNp) / 3 if theory == 'I' else XhN
            par = [k % 2, (k + 1) % 2]
            St = sy.Matrix(2, 2, lambda r, cc: (-XhS[r, cc] if (par[r] == 0 and par[cc] == 1) else XhS[r, cc]))
            E = Mh - cs * sy.eye(2) + ss * St
            d = sy.factor(sy.expand(E.det()).subs(ss ** 2, us * sc))
            sol = sy.solve(sy.Eq(d, 0), us) if d.has(us) else []
            P('   k=%2d | (%s, %s) | %s | %s' % (k, Mh[0, 0], Mh[1, 1], d, [sy.factor(x) for x in sol] if sol else 'no shell (algebraic)'))
        P(' form types L^m(W): m | degrees of basis | det E_real(u,c) factored')
        for m in sorted(formred):
            (labs, XS, XN, XNp), gkey = formred[m]
            XS, XN, XNp = tosym(XS), tosym(XN), tosym(XNp)
            Mf = (2 * XN + XNp) / 3 if theory == 'I' else XN
            par = [d % 2 for (_, d) in labs]; n = len(labs)
            St = sy.Matrix(n, n, lambda r, cc: (-XS[r, cc] if (par[r] == 0 and par[cc] == 1) else XS[r, cc]))
            E = Mf - cs * sy.eye(n) + ss * St
            d = sy.expand(E.det()); assert sy.Poly(d, ss).is_zero or all(mon[0] % 2 == 0 for mon in sy.Poly(d, ss).monoms())
            d = sy.factor(d.subs(ss, sy.sqrt(us * sc)))
            P('   m=%2d | %s | %s' % (m, ' '.join('%s:%d' % l for l in labs), d))
            store[(theory, c_ax, 'form', m)] = (labs, Mf, St, gkey, d)
            store[(theory, c_ax, 'eigsM', m)] = sorted(Mf.eigenvals().items(), key=lambda kv: kv[0])
        P(' M-eigenvalues inside the form blocks (mu values; subtract c):')
        for m in sorted(formred):
            P('   m=%2d : %s' % (m, ', '.join('%s (x%d)' % (a, b) for a, b in store[(theory, c_ax, 'eigsM', m)])))
pickle.dump(store, open('/tmp/claude-1000/s/072839315055/scratchpad/x667/s3a_store_sig%s_eps%d.pkl' % (sigarg, eps), 'wb'))
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s3a_sig%s_eps%d.txt' % (sigarg, eps), 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
