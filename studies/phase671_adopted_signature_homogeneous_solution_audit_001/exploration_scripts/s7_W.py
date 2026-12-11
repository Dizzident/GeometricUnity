"""exact minimal Upsilon-stable subspace W containing c = E3A(F_B); exact Gram of the pairing; save reduced exact system."""
import sys, pickle, time
from fractions import Fraction as Fr
import numpy as np
import poly, core, tables
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x666'); import hom
tag = sys.argv[1] if len(sys.argv) > 1 else '1_2'
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
S = poly.Sys(tag); n = S.n; t0 = time.time()
def Qpair(u, v):
    """symmetric bilinear Q(u,v) exact, u,v dict index->Fraction"""
    res = {}
    for k in range(n):
        acc = Fr(0)
        for (i, l), co in S.Qx[k].items():
            a = u.get(i); b = v.get(l)
            if a is not None and b is not None: acc += co * a * b * (2 if i == l else 1)
            if i != l:
                a = u.get(l); b = v.get(i)
                if a is not None and b is not None: acc += co * a * b
        if acc != 0: res[k] = acc / 2
    return res
def Mapply(u):
    res = {}
    for k in range(n):
        acc = sum((S.M[k][i] * a for i, a in u.items() if S.M[k][i] != 0), Fr(0))
        if acc != 0: res[k] = acc
    return res
def dense(u): return [u.get(i, Fr(0)) for i in range(n)]
E = hom.Echelon(); vecs = []
def add(u):
    if u and E.add(dense(u)): vecs.append(u); return True
    return False
add({k: S.c[k] for k in range(n) if S.c[k] != 0})
done_lin = 0; done_pairs = set()
while True:
    grew = False
    m = len(vecs)
    for a in range(done_lin, m):
        grew |= add(Mapply(vecs[a]))
    done_lin = m
    for a in range(m):
        for b in range(a, m):
            if (a, b) in done_pairs: continue
            done_pairs.add((a, b))
            grew |= add(Qpair(vecs[a], vecs[b]))
    if len(vecs) == m and not grew: break
    P('  growing: dim', len(vecs), '(%.0fs)' % (time.time() - t0))
dimW = E.dim()
P('EXACT minimal Upsilon-stable subspace W containing c: dim', dimW)
piv = list(E.piv); order = np.argsort(piv); piv = [piv[i] for i in order]; rows = [E.rows[i] for i in order]
supp = sorted(set(i for r in rows for i, x in enumerate(r) if x != 0))
P('support (coordinates):', len(supp), ' pivots:', piv)
nonpiv = [i for i in supp if i not in piv]
P('non-pivot support coordinates (each a fixed linear combination of pivots on W):', nonpiv, [(int(S.deg[i]), int(S.leg[i])) for i in nonpiv])
from collections import Counter
P('pivot coordinates by (degree, leg):', sorted(Counter((int(S.deg[i]), int(S.leg[i])) for i in piv).items()))
P('by degree:', sorted(Counter(int(S.deg[i]) for i in piv).items()), ' P classes of support:', Counter(int(S.Ppar[i]) for i in supp), ' k-part of support:', Counter(int(S.kpart[i]) for i in supp))
# reduced exact system in y (coordinates on pivots): T = sum_p y_p rows[p]
m = dimW
Wrows = [{i: x for i, x in enumerate(r) if x != 0} for r in rows]
cW = [S.c[p] for p in piv]
MW = [[Fr(0)] * m for _ in range(m)]
for b in range(m):
    im = Mapply(Wrows[b])
    for a, p in enumerate(piv): MW[a][b] = im.get(p, Fr(0))
QW = [dict() for _ in range(m)]
for a in range(m):
    for b in range(a, m):
        im = Qpair(Wrows[a], Wrows[b])
        for kk, p in enumerate(piv):
            v = im.get(p)
            if v is not None: QW[kk][(a, b)] = v * (1 if a == b else 2)
P('reduced system on W: %d equations/unknowns; nnz: c %d, M %d, Q %d  (%.0fs)' % (m, sum(1 for x in cW if x), sum(1 for r in MW for x in r if x), sum(len(q) for q in QW), time.time() - t0))
# consistency: reduced system == full system on W at random rational points (exact)
import random
random.seed(3); okc = True
for trial in range(3):
    y = [Fr(random.randint(-9, 9), random.randint(1, 7)) for _ in range(m)]; kap = Fr(random.randint(-5, 5), 3)
    Tfull = [Fr(0)] * n
    for a in range(m):
        for i, x in Wrows[a].items(): Tfull[i] += y[a] * x
    full = S.Fx(Tfull, kap)
    red = [cW[k] + kap * y[k] + sum(MW[k][i] * y[i] for i in range(m)) + sum(co * y[a] * y[b] for (a, b), co in QW[k].items()) for k in range(m)]
    if [full[p] for p in piv] != red or any(full[i] != 0 for i in range(n) if i not in piv): okc = False
P('reduced W-system == full 216-system restricted to W (3 random rational points, exact; all components outside W vanish):', okc)
assert okc
pickle.dump(dict(piv=piv, rows=rows, cW=cW, MW=MW, QW=QW), open('Wsys_%s.pkl' % tag, 'wb'))
open('out_s7_W_%s.txt' % tag, 'w').write('\n'.join(out) + '\n')
