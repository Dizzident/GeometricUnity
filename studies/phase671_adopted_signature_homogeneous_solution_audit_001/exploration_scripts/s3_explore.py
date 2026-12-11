import sys, numpy as np, pickle
from fractions import Fraction as Fr
import poly
tag = sys.argv[1] if len(sys.argv) > 1 else '1_2'
S = poly.Sys(tag); n = S.n
print('constant c = E3A(F_B): nonzero coords', [(k, str(S.c[k]), S.meta[k]['deg'], S.meta[k]['leg'], S.meta[k]['pivval']) for k in range(n) if S.c[k] != 0])
print('linear part M: nnz', sum(1 for r in S.M for x in r if x != 0))
# minimal invariant subspace containing c
def minimal(seed):
    W = np.array(seed, float).reshape(-1, n)
    W = np.linalg.svd(W, full_matrices=False)[2][:np.linalg.matrix_rank(W, 1e-9)]
    while True:
        new = [W]
        new.append((S.Mf @ W.T).T)
        r = len(W)
        pr = np.einsum('kil,ai,bl->abk', S.Qf, W, W, optimize=True).reshape(-1, n)
        new.append(pr)
        A = np.vstack(new)
        u, s, vt = np.linalg.svd(A, full_matrices=False)
        rk = int((s > 1e-9 * s[0]).sum())
        if rk == r: return W
        W = vt[:rk]
W = minimal([S.cf])
print('minimal Upsilon-stable subspace containing c: dim', len(W))
supp = np.nonzero(np.abs(W).max(axis=0) > 1e-9)[0]
print(' support size', len(supp))
from collections import Counter
print(' support by (deg, leg):', sorted(Counter((int(S.deg[i]), int(S.leg[i])) for i in supp).items()))
print(' support P-parities:', Counter(int(S.Ppar[i]) for i in supp), ' k-part:', Counter(int(S.kpart[i]) for i in supp))
pickle.dump(dict(W=W, supp=supp), open('W_%s.pkl' % tag, 'wb'))
# degree-one
d1 = [k for k in range(n) if S.deg[k] == 1]
print('degree-one invariants:', [(k, S.meta[k]['leg'], S.meta[k]['pivval'], S.meta[k]['pivot'] // 16384) for k in d1])
# is each P / k class stable?
for name, mask in (('k', S.kpart == 1), ('P-even', S.Ppar == 0), ('k & P-even', (S.kpart == 1) & (S.Ppar == 0)), ('odd degree', S.deg % 2 == 1)):
    idx = np.nonzero(mask)[0]; oth = np.nonzero(~mask)[0]
    leak = max(np.abs(S.cf[oth]).max(), np.abs(S.Mf[np.ix_(oth, idx)]).max(), np.abs(S.Qf[np.ix_(oth, idx, idx)]).max())
    print(' subspace %-12s dim %3d  stable: %s' % (name, len(idx), leak == 0))
