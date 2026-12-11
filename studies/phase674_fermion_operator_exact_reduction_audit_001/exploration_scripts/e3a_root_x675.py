"""FLOAT (labelled): the E3A (anticommutator-type) small-displacement root from the x672 W-system, by Newton CONTINUATION in kappa
from 100 downwards; saved as 14 real 128x128 matrices T(e^_a) in the orthonormal frame of x674/lib.py at the requested kappas.
Adapted from x674/e3a_root.py (same reconstruction).  Existence/uniqueness on the branch is certified in x672/phase671 for
kappa >= 603/8 (box) and along chain X down to 8.03125; the NUMBERS used here are float Newton iterates."""
import sys, pickle, math, numpy as np
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x672'); sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x674')
import wsys, lib
from lib import *
targets = [100.0, 603 / 8, 8224 / 1024]
S = wsys.WS('1_2')
d = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x672/inv_1_2.pkl', 'rb'))
vecs = d['vecs']; meta = d['meta']; g = d['g']; piv = S.piv
sq = [math.sqrt(abs(x)) for x in g]; eta = [1 if x > 0 else -1 for x in g]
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
def newton(y, kap):
    for it in range(60):
        r = S.F(y, kap); dy = np.linalg.solve(S.J(y, kap), -r); y = y + dy
        if np.abs(dy).max() < 1e-15: break
    return y, it, np.abs(S.F(y, kap)).max()
def save(y, kap, tag):
    up = np.zeros(14 * 16384)
    for yy, k in zip(y, piv): up += yy * vecs[k]
    up = up.reshape(14, 16384)
    T = []
    for b in range(14):
        M = np.zeros((128, 128))
        for J in np.nonzero(up[b])[0]: M += eta[b] * sq[b] * up[b, J] * mono(int(J))
        T.append(M)
    lead = [TAU[a] / (4 * kap) * Gf[a] for a in range(14)]
    t1 = [np.trace(T[a] @ Gf[a]) / (128 * ETA[a]) for a in range(14)]
    print('kappa = %.6f: saved; max|T - plain link| = %.4g, max|plain link| = %.4g; 4 kappa t_a (degree-one coefficients) =' % (kap, max(np.abs(T[a] - lead[a]).max() for a in range(14)), max(np.abs(l).max() for l in lead)),
          [float('%.5g' % (4 * kap * x)) for x in t1])
    np.savez('e3a_root_%s.npz' % tag, T=np.array(T), y=y, kappa=kap)
kap = 100.0
y, it, res = newton(-S.cf / kap, kap)
print('kappa 100: Newton its', it, 'residual', res)
save(y, kap, 'k100')
# continuation down to 603/8 and to 8.03125 in small steps
grid = list(np.linspace(100, 603 / 8, 26)[1:]) + list(np.geomspace(603 / 8, 8224 / 1024, 400)[1:])
worst = 0
for kap in grid:
    y, it, res = newton(y, kap); worst = max(worst, it)
    if abs(kap - 603 / 8) < 1e-12: save(y, kap, 'k603o8')
print('continuation: %d steps, max Newton iterations per step %d, final residual %.3g' % (len(grid), worst, res))
save(y, 8224 / 1024, 'k8p03125')
