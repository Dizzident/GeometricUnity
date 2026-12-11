"""FLOAT (labelled): reconstruct the E3A small-displacement root at kappa = 100 from the x672 W-system and invariant basis,
as 14 real 128x128 matrices T(e^_a) in the orthonormal frame of lib.py.  Saves e3a_root_k100.npz."""
import sys, pickle, math, numpy as np
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x672')
import wsys, lib
from lib import *
kap = float(sys.argv[1]) if len(sys.argv) > 1 else 100.0
S = wsys.WS('1_2'); m = S.m
y = -S.cf / kap
for it in range(50):
    r = S.F(y, kap); dy = np.linalg.solve(S.J(y, kap), -r); y = y + dy
    if np.abs(dy).max() < 1e-15: break
print('Newton iterations', it, ' residual', np.abs(S.F(y, kap)).max(), ' |y|max', np.abs(y).max(), ' |y + c/kappa|max', np.abs(y + S.cf / kap).max())
d = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x672/inv_1_2.pkl', 'rb'))
vecs = d['vecs']; meta = d['meta']; g = d['g']
print('gram', g)
piv = S.piv
print('W coords: degree of pivots', sorted(set(meta[k]['deg'] for k in piv)))
up = np.zeros(14 * 16384)
for yy, k in zip(y, piv): up += yy * vecs[k]
up = up.reshape(14, 16384)
sq = [math.sqrt(abs(x)) for x in g]
eta = [1 if x > 0 else -1 for x in g]
assert eta == lib.ETA
Gf = [x.astype(float) for x in G]
cache = {}
def mono(J):
    if J not in cache:
        M = np.eye(128); f = 1.0
        for a in range(14):
            if (J >> a) & 1: M = M @ Gf[a]; f *= sq[a]
        cache[J] = f * M
    return cache[J]
T = []
bydeg = {}
for b in range(14):
    M = np.zeros((128, 128))
    for J in np.nonzero(up[b])[0]:
        co = eta[b] * sq[b] * up[b, J]
        M += co * mono(int(J))
        dg = bin(int(J)).count('1'); bydeg[dg] = max(bydeg.get(dg, 0), abs(co) * np.prod([sq[a] for a in range(14) if (J >> a) & 1]))
    T.append(M)
print('max |coefficient| (orthonormal normalisation) by Clifford degree:', {k: float('%.4g' % v) for k, v in sorted(bydeg.items())})
# compare with leading term (tau_a/(4 kappa)) gamma_a
lead = [TAU[a] / (4 * kap) * Gf[a] for a in range(14)]
print('max |T - lead| =', max(np.abs(T[a] - lead[a]).max() for a in range(14)), ' max|lead| =', max(np.abs(l).max() for l in lead))
OMf = OM.astype(float)
def blocks(X):
    Pp = (np.eye(128) + OMf) / 2; Pm = (np.eye(128) - OMf) / 2
    return {k: float('%.4g' % np.linalg.norm(A @ X @ B)) for k, (A, B) in {'++': (Pp, Pp), '+-': (Pp, Pm), '-+': (Pm, Pp), '--': (Pm, Pm)}.items()}
tot = {'++': 0, '+-': 0, '-+': 0, '--': 0}
for a in range(14):
    bl = blocks(T[a])
    for k in tot: tot[k] = math.hypot(tot[k], bl[k])
print('Frobenius norms of chirality blocks P_x T P_y (to,from), all legs:', {k: float('%.6g' % v) for k, v in tot.items()})
np.savez('e3a_root_k%g.npz' % kap, T=np.array(T), y=y)
