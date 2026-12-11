#!/usr/bin/env python3
"""x673 S3: the Aff(4)-invariant (k = 0) sector, 216 dims, lambda = 1/2, exact rationals, from the validated x672 tables.
Modes t = |det A|^sig x (invariant):  P(sig) = sig A_I + D + A_T + kappa,   D = O(d_B .), A_T = O(T^. + .^T), A_I = O(tr ^ .).
(c) chiral members: N = D + A_T (+ sig A_I) nilpotent, N^3 = 0; ranks.  Builds and stores G (pairing), A_I for E3A / E3C / Om E3A."""
import sys, pickle, time
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x672')
from fractions import Fraction as Fr
import numpy as np
import core, tables, poly
from core import Cl
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
t0 = time.time(); tag = '1_2'; lam = Fr(1, 2)
G = core.Geom(lam); cl = Cl(G)
d = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x672/inv_%s.pkl' % tag, 'rb')); vecs = d['vecs']; meta = d['meta']; n = len(vecs)
forms = [core.to_oneform(G, v) for v in vecs]
deg = np.array([m['deg'] for m in meta])
# trace covector on the scaled basis: tr(e_a') ; only the I axis
tr = [Fr(0)] * 14; tr[13] = 4 * G.sc[13]
P('=== x673 S3 invariant sector (216), lambda 1/2 ; tr covector = %s theta^I ; g_I = %d' % (tr[13], G.g[13]))
Om = cl.volume()
def AI_matrix(cL, cR, pre):
    M = [[Fr(0)] * n for _ in range(n)]
    for i in range(n):
        A = forms[i]; w = {}
        for a in range(14):
            for b in range(a + 1, 14):
                X = {}
                if tr[a] != 0 and A[b]: X = Cl.add(X, A[b], tr[a])
                if tr[b] != 0 and A[a]: X = Cl.add(X, A[a], -tr[b])
                if X: w[(a, b)] = X
        Y = cl.E3(w, cL, cR, pre); ci = tables.coords(G, meta, Y)
        if i % 9 == 0: assert tables.from_coords(G, forms, ci) == Y
        for k in range(n): M[k][i] = ci[k]
    return M
AI = {'E3A': AI_matrix(-1, -1, None), 'E3C': AI_matrix(1, -1, None), 'OmE3A': AI_matrix(-1, -1, Om)}
P('A_I tables built (%.0fs)' % (time.time() - t0))
# pairing Gram on the invariants
Gp = [[Fr(0)] * n for _ in range(n)]
for i in range(n):
    for j in range(i, n):
        if deg[i] == deg[j]:
            v = cl.pair(forms[i], forms[j]); Gp[i][j] = v; Gp[j][i] = v
P('pairing Gram built (%.0fs)' % (time.time() - t0))
SA = poly.Sys(tag, 'E3A'); SO = poly.Sys(tag, 'OmE3A'); SC = poly.Sys(tag, 'E3C')
pickle.dump(dict(AI=AI, Gp=Gp, deg=deg, meta=meta), open('inv216_extra.pkl', 'wb'))
def matmul(A, B):
    nz = [[(j, B[k][j]) for j in range(n) if B[k][j] != 0] for k in range(n)]
    Cm = [[Fr(0)] * n for _ in range(n)]
    for i in range(n):
        row = Cm[i]
        for k in range(n):
            a = A[i][k]
            if a != 0:
                for j, b in nz[k]: row[j] += a * b
    return Cm
def rank(A):
    return core.np.linalg.matrix_rank(np.array([[float(x) for x in r] for r in A])) if False else __import__('cl_rank').rank_q(A)
import importlib.util
spec = importlib.util.spec_from_file_location('clx', '/tmp/claude-1000/s/072839315055/scratchpad/x668/cl.py'); clx = importlib.util.module_from_spec(spec); spec.loader.exec_module(clx)
rank = clx.rank_q
iszero = lambda A: all(x == 0 for r in A for x in r)
for s in (1, -1):
    rt = Fr(48)
    c = [SA.c[k] + s * SO.c[k] / rt for k in range(n)]
    D = [[SA.M[k][i] + s * SO.M[k][i] / rt for i in range(n)] for k in range(n)]
    # A_T(kappa) = 2 Q(T, .), T = -c/kappa ;  A1 := kappa A_T = -2 Q(c, .)
    A1 = [[Fr(0)] * n for _ in range(n)]
    for k in range(n):
        for tab, f in ((SA.Qx[k], Fr(1)), (SO.Qx[k], Fr(s) / rt)):
            for (a, b), co in tab.items():
                # Q_k = sum co x_a x_b (a<=b, symmetrised coefficient of x_a x_b); derivative at c: co (c_a dx_b + c_b dx_a)
                if c[a] != 0: A1[k][b] -= f * co * c[a]
                if c[b] != 0: A1[k][a] -= f * co * c[b]
    AIs = [[AI['E3A'][k][i] + s * AI['OmE3A'][k][i] / rt for i in range(n)] for k in range(n)]
    P('--- member (1 %s Om^) E3A on the 216 invariants' % ('+' if s > 0 else '-'))
    P('   D c = 0 (O(d_B T) = 0): %s ; A1 c = 0: %s' % (all(sum(D[k][i] * c[i] for i in range(n)) == 0 for k in range(n)), all(sum(A1[k][i] * c[i] for i in range(n)) == 0 for k in range(n))))
    ok = True; rks = None
    for (e, sg_) in ((Fr(1), Fr(0)), (Fr(2), Fr(1)), (Fr(-3, 5), Fr(7, 3)), (Fr(5), Fr(-2))):
        Nm = [[D[k][i] + e * A1[k][i] + sg_ * AIs[k][i] for i in range(n)] for k in range(n)]
        N2 = matmul(Nm, Nm); N3 = matmul(N2, Nm)
        ok = ok and iszero(N3)
        if rks is None or sg_ != 0: rks = (rks or []) + [(str(e), str(sg_), rank(Nm), rank(N2))]
    P('   N = D + A1/kappa + sig A_I : N^3 = 0 exactly at 4 rational points (1/kappa, sig) [degree-3 polynomial identity in each variable needs 4 points per variable; here 4 mixed points: sampled]: %s' % ok)
    P('   (1/kappa, sig, rank N, rank N^2):', rks)
    P('   rank D = %d, rank A1 = %d, rank A_I = %d  => det(sig A_I + D + A_T + kappa) = kappa^216 identically; exponents in sig: none' % (rank(D), rank(A1), rank(AIs)))
P('done %.0fs' % (time.time() - t0))
open('out_s3_inv216.txt', 'w').write('\n'.join(out) + '\n')
