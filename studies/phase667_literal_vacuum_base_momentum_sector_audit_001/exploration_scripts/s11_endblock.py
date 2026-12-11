#!/usr/bin/env python3
"""x668 S11: exact end-of-chain invariant blocks of the zero-frequency operator K0 = C_s + x0 (H - c) and the exact
polynomial whose root is the definiteness threshold.
The Clifford-degree chain of a sector is d_1 - d_2 - d_3 - ... ; C_s couples neighbours only, H preserves the degree.
   U = V_{d_1} (+) W,   W = { v in V_{d_2} : (C_s v)_{d_3} = 0 }
is K0-invariant for every rho iff  (C_s V_{d_1})_{d_2} in W  and  H W in W  (checked exactly, operator level).
Then det(Khat|_U)(rho) divides det Khat(rho); it is computed exactly (interpolation over Q) and factored.
usage: s11_endblock.py side eps theory sector end(lo|hi) [max_dim]"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np, sympy as sy
import cl, seclib
t0 = time.time()
side = sys.argv[1]; eps = int(sys.argv[2]); theory = sys.argv[3]; s_ = int(sys.argv[4]); end = sys.argv[5]
maxdim = int(sys.argv[6]) if len(sys.argv) > 6 else 120
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
S = seclib.Sec(side, eps, s_, theory)
degs = sorted(set(S.deg.tolist()))
ch = degs if end == 'lo' else degs[::-1]
d1, d2, d3 = ch[0], ch[1], ch[2]
I1 = np.nonzero(S.deg == d1)[0]; I2 = np.nonzero(S.deg == d2)[0]; I3 = np.nonzero(S.deg == d3)[0]
P('=== x668 S11 end block, sector %s theory %s, %s end: degrees d1=%d (dim %d), d2=%d (dim %d), d3=%d (dim %d)' % (S.name, theory, end, d1, len(I1), d2, len(I2), d3, len(I3)))
fr = lambda M: [[Fr(int(x)) for x in row] for row in M]
C32 = fr(S.Csn[np.ix_(I3, I2)])
W = cl.nullspace_q(C32)                         # basis of W (vectors in V_{d2}), Fractions
P('W = kernel of the (d3 <- d2) block of C_s: dim %d of %d' % (len(W), len(I2)))
G22 = fr(S.G[np.ix_(I2, I2)]); H22 = fr(S.Hn[np.ix_(I2, I2)]); C21 = fr(S.Csn[np.ix_(I2, I1)])
def solve(Mat, RHS):
    """X with Mat X = RHS (Mat square invertible), Fractions"""
    n = len(Mat); m = len(RHS[0]) if RHS else 0
    A = [list(Mat[i]) + list(RHS[i]) for i in range(n)]
    for c in range(n):
        p = next(i for i in range(c, n) if A[i][c] != 0)
        A[c], A[p] = A[p], A[c]
        pv = A[c][c]; A[c] = [x / pv for x in A[c]]
        for i in range(n):
            if i != c and A[i][c] != 0:
                f = A[i][c]; Ac = A[c]; A[i] = [x - f * y if y != 0 else x for x, y in zip(A[i], Ac)]
    return [row[n:] for row in A]
def mm(A, B): return [[sum((a * b for a, b in zip(r, c) if a != 0 and b != 0), Fr(0)) for c in zip(*B)] for r in A]
Wc = [list(r) for r in zip(*W)] if W else [[] for _ in I2]                       # |I2| x dimW
# operator-level images in V_{d2}:  G22^-1 C21 (columns: V_{d1})  and  G22^-1 H22 W
X1 = solve(G22, C21); X2 = solve(G22, mm(H22, Wc)) if W else []
leak1 = mm(C32, X1); leak2 = mm(C32, X2) if W else []
inv1 = all(x == 0 for r in leak1 for x in r); inv2 = all(x == 0 for r in leak2 for x in r)
P('invariance: (C_s V_d1)_d2 inside W: %s ; H W inside W: %s  => U = V_d1 (+) W is K0-invariant for all rho: %s ; dim U = %d' % (inv1, inv2, inv1 and inv2, len(I1) + len(W)))
if not (inv1 and inv2) or len(I1) + len(W) > maxdim:
    P('stopping (not invariant or too large)'); open(seclib.DIR + 'out_s11_endblock_%s_eps%d_%s_sec%d_%s.txt' % (side, eps, theory, s_, end), 'w').write('\n'.join(out) + '\n'); sys.exit()
# restricted forms on U:  basis  e_i (i in I1), W_j
nU = len(I1) + len(W); n1 = len(I1)
G11 = fr(S.G[np.ix_(I1, I1)]); H11 = fr(S.Hn[np.ix_(I1, I1)])
GW = mm(mm(W, G22), Wc); HW = mm(mm(W, H22), Wc); CW1 = mm(W, C21)                 # W^t G W, W^t H W, W^t C21
par1 = d1 % 2
r_ = sy.Symbol('rho')
def Kmat(rho):
    c = S.cval(rho)
    M = [[Fr(0)] * nU for _ in range(nU)]
    f1 = rho if par1 == 1 else Fr(1); f2 = rho if par1 == 0 else Fr(1)          # odd block carries rho
    for i in range(n1):
        for j in range(n1): M[i][j] = f1 * (H11[i][j] / S.Hd - c * G11[i][j])
    for i in range(len(W)):
        for j in range(len(W)): M[n1 + i][n1 + j] = f2 * (HW[i][j] / S.Hd - c * GW[i][j])
        for j in range(n1):
            v = CW1[i][j] / S.Csd; M[n1 + i][j] = v; M[j][n1 + i] = v
    return M
# det(rho) : multiply the even block rows by rho to clear 1/rho ; polynomial degree <= nU
ne_U = n1 if par1 == 0 else len(W)
xs = []; ys = []
for k in range(1, nU + 3):
    rho = Fr(k, 101)
    xs.append(rho); ys.append(seclib.det_frac(Kmat(rho)) * rho ** ne_U)
co = seclib.newton_interp(xs, ys)
pol = sy.Poly(sum(sy.Rational(c_.numerator, c_.denominator) * r_ ** k_ for k_, c_ in enumerate(co)), r_)
fl = sy.factor_list(pol.as_expr(), r_)
P('rho^%d det(Khat|_U) : degree %d ; irreducible factors (degree x multiplicity): %s' % (ne_U, pol.degree(), [(sy.Poly(f, r_).degree(), m) for f, m in fl[1]]))
allpos = []
for f, m in fl[1]:
    pf = sy.Poly(f, r_)
    z0 = 1 if pf.eval(0) == 0 else 0
    npos = pf.count_roots(0, sy.oo) - z0
    ivs = [(a, b) for (a, b), mult in pf.intervals()] if npos else []
    pos = sorted([(a, b) for (a, b) in ivs if b > 0 and not (a == 0 and b == 0)], key=lambda t: t[0])
    desc = str(f) if pf.degree() <= 6 else 'degree-%d factor' % pf.degree()
    P('   factor %s (x%d): %d positive real roots, in %s' % (desc, m, npos, ['[%.6g, %.6g]' % (float(a), float(b)) for a, b in pos[:8]]))
    for (a, b) in pos:
        a2, b2 = pf.refine_root(a, b, eps=sy.Rational(1, 10 ** 15)) if a != b else (a, b)
        allpos.append((a2, b2, pf, m))
allpos.sort(key=lambda t: float(t[0]))
if allpos:
    P('all positive roots of det(Khat|_U): ' + ', '.join('%.12g (deg %d)' % (float(t[0]), t[2].degree()) for t in allpos[:12]))
    a, b, pf, m = allpos[0]
    lo_, hi_ = pf.refine_root(a, b, eps=sy.Rational(1, 10 ** 40))
    P('smallest positive root of det(Khat|_U): rho in [%s, %s]  (factor of degree %d, multiplicity %d)' % (sy.N(lo_, 36), sy.N(hi_, 36), pf.degree(), m))
    P('   its minimal polynomial (primitive, integer coefficients): %s' % pf.as_expr())
    pickle.dump(dict(poly=str(pf.as_expr()), lo=str(lo_), hi=str(hi_), dimU=nU), open(seclib.DIR + 'endblock_%s_eps%d_%s_sec%d_%s.pkl' % (side, eps, theory, s_, end), 'wb'))
P('done %.1fs' % (time.time() - t0))
open(seclib.DIR + 'out_s11_endblock_%s_eps%d_%s_sec%d_%s.txt' % (side, eps, theory, s_, end), 'w').write('\n'.join(out) + '\n')
