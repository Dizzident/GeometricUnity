"""x675 s3b: within the 4-dimensional family of invariant forms with G sigma antisymmetric, the subspace for which G M_T is
symmetric (pencil of Hermitian type) or antisymmetric, for each background M_T.  Exact integers."""
import pickle, random, numpy as np, sympy
from core import *
fm = pickle.load(open('forms.pkl', 'rb'))
Gs = [f['G'] for f in fm['forms']]
sp = Spin(1)
random.seed(3)
bgs = [('chiral s=%+d eps_C=%+d' % (s, e), Mop(sp, T_chiral4(sp, s), e)) for s in (1, -1) for e in (1, -1)] + [('plain eps_C=%+d' % e, Mop(sp, T_plain4(sp), e)) for e in (1, -1)]
for nm, M in bgs:
    GM = [imul(G, M) for G in Gs]
    for want, lab in ((1, 'symmetric (Hermitian-type pencil)'), (-1, 'antisymmetric')):
        D = [X - want * X.T for X in GM]
        mask = np.zeros(D[0].shape, dtype=bool)
        for X in D: mask |= (X != 0)
        pos = np.argwhere(mask)
        if len(pos) == 0:
            print(nm, ':', lab, ': all 4 forms'); continue
        rows = [[int(X[i, j]) for X in D] for i, j in (pos[t] for t in random.sample(range(len(pos)), min(600, len(pos))))]
        ns = sympy.Matrix(rows).nullspace()
        good = []
        for v in ns:
            v = v * sympy.ilcm(*[x.q for x in v]); x = [int(t) for t in v]
            assert not sum(x[k] * D[k] for k in range(len(Gs))).any()
            G = sum(x[k] * Gs[k] for k in range(len(Gs)))
            nd = abs(np.linalg.slogdet(G.astype(float))[0]) == 1
            good.append((x, nd))
        print(nm, ':', lab, ': subspace dimension', len(good), [('x=%s' % x, 'nondegenerate[float]=%s' % nd) for x, nd in good])
