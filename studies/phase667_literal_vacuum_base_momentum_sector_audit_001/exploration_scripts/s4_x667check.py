#!/usr/bin/env python3
"""x668 S4: validation of the reduced operator against x667's homogeneous sector (k -> 0, no xi-dependence).
Inside V^stab (3904) sits V^{so(1,3)} (216); on it C_K = 0 and the two-parameter pencil at s = 0 is
      sig A_I + C + x0 (H - c G),     A_I = 5 x (x667's A = sigma(d tau)),
so with s_x667 = 5 sig the pencil must be x667's.  Compared: (i) B_C - B_C^t = -5 A (x667's alpha = -5);
(ii) the exact characteristic polynomial in z = s~^2 of every block, against x667/s4lib (its own pickles, its own basis,
its own frame scaling and axis order) at rho = 1/100 and 1/4: equality of the monic polynomials.
Both geometries T and S of this run must reproduce the same x667 polynomials (the sector does not know the ray).
usage: s4_x667check.py eps"""
import sys, time, math
from fractions import Fraction as Fr
import numpy as np, sympy as sy
import seclib
sys.path.append('/tmp/claude-1000/s/072839315055/scratchpad/x667')
import s4lib
t0 = time.time()
eps = int(sys.argv[1])
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
zs = s4lib.zs
X = s4lib.Sector(eps, 'I')
P('=== x668 S4 check against x667 homogeneous sector, eps %+d ; x667 blocks: %s' % (eps, {k: len(v) for k, v in sorted(X.blocks.items())}))
def monic(Q):
    return sy.Poly(Q.as_expr() / Q.LC(), zs)
allok = True
for side in ('T', 'S'):
    for s_ in range(4):
        S = seclib.Sec(side, eps, s_, 'I')
        C = S.C13.astype(object); m = C.shape[1]
        if m == 0: continue
        G13 = C.T.dot(S.G.astype(object)).dot(C)
        H13 = C.T.dot(S.Hn.astype(object)).dot(C)            # / Hd
        A13 = C.T.dot(S.AIn.astype(object)).dot(C)           # A_I / trD ; x667 A = A_I/5
        d = seclib.load(side, eps); b = d['blocks'][s_]
        BC13 = C.T.dot(b['BC'].astype(object)).dot(C)        # / BCden
        BCK13 = C.T.dot(b['BCK'].astype(object)).dot(C)
        deg13 = np.array([S.deg[np.nonzero(C[:, j])[0][0]] for j in range(m)]); w13 = np.array([S.w[np.nonzero(C[:, j])[0][0]] for j in range(m)])
        par = deg13 % 2
        ok_i = all(Fr(int(BC13[i, j] - BC13[j, i]), d['BCden']) == -5 * Fr(int(A13[i, j]), 5 * S.AId) for i in range(m) for j in range(m))
        cls = set(w13.tolist()); assert len(cls) == 1; cls = cls.pop()
        key = (cls, s_ // 2)
        E = [i for i in range(m) if par[i] == 0]; O = [i for i in range(m) if par[i] == 1]
        res = []
        for rho in (Fr(1, 100), Fr(1, 4)):
            c = S.cval(rho)
            def mat(sv):
                ne = len(E); nn = m
                M = [[Fr(0)] * nn for _ in range(nn)]
                for a, i in enumerate(E):
                    for bq, j in enumerate(E): M[a][bq] = Fr(int(H13[i, j]), S.Hd) - c * int(G13[i, j])
                for a, i in enumerate(O):
                    for bq, j in enumerate(O): M[ne + a][ne + bq] = rho * (Fr(int(H13[i, j]), S.Hd) - c * int(G13[i, j]))
                for a, i in enumerate(E):
                    for bq, j in enumerate(O):
                        aij = Fr(int(A13[i, j]), 5 * S.AId)
                        cs = Fr(int(BC13[i, j]), d['BCden']) + Fr(5, 2) * aij
                        cs2 = Fr(int(BC13[j, i]), d['BCden']) - Fr(5, 2) * aij
                        M[a][ne + bq] = sv * aij + cs; M[ne + bq][a] = -sv * aij + cs2
                return M
            dmax = min(len(E), len(O)) + 2
            xs = [Fr(sv * sv) for sv in range(dmax + 1)]; ys = [seclib.det_frac(mat(sv)) for sv in range(dmax + 1)]
            co = seclib.newton_interp(xs, ys)
            Q = sy.Poly(sum(sy.Rational(c_.numerator, c_.denominator) * zs ** k_ for k_, c_ in enumerate(co)), zs)
            Qx = X.charpoly(X.blocks[key], rho, X.cval(rho), True)
            res.append((rho, Q.degree(), Qx.degree(), monic(Q) == monic(Qx)))
        okb = ok_i and (not BCK13.any()) and all(r[3] for r in res) and m == len(X.blocks[key])
        allok &= okb
        P('side %s sector (part %s, b=%d): V^{so(1,3)} part dim %d (x667 block %s: %d) ; B_C - B_C^t = -5 A: %s ; C_K = 0: %s ; char. polynomial in z = s~^2 equal to x667 (monic): %s' % (
            side, 'kp'[s_ // 2], s_ % 2, m, key, len(X.blocks[key]), ok_i, not BCK13.any(), ['rho=%s: deg %d/%d %s' % r for r in res]))
P('ALL x667 COMPARISONS PASS:', allok, '(%.1fs)' % (time.time() - t0))
open('/tmp/claude-1000/s/072839315055/scratchpad/x668/out_s4_x667check_eps%d.txt' % eps, 'w').write('\n'.join(out) + '\n')
