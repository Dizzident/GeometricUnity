"""x676 a2: fermion control (T = 0) blocks of x675 (blocks_S.pkl, read-only).  Exact bivariate pencil polynomial
   P_j(s~, xi) = det(s~ A_nu + y B + K~),  y^2 = xi, sig~ = 0, K~ = K0 - 2 A_nu + A_I  (x675 shift al_nu = 4, al_I = -2)
by interpolation in y (exact univariate determinants from x675 util.det_poly, proved coefficient bound).
Then: D0 turning polynomial TP = P_j(0, xi); D2 test (root-type counts of P_j(., xi) in z = s~^2 on both sides of every real root of TP);
divisibility by 'shifted Bessel' factors.   usage: a2_blocks.py <j as p/q>"""
import sys, pickle, time
from fractions import Fraction as Fr
import numpy as np, sympy as sp
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x675')
from util import det_poly

t0 = time.time()
j = Fr(sys.argv[1])
d = pickle.load(open(sys.argv[2] if len(sys.argv) > 2 else '/tmp/claude-1000/s/072839315055/scratchpad/x675/blocks_S.pkl', 'rb'))
b = d['blocks'][j]; n = b['dim']
A = b['A_nu']; B = b['B']; Kt = b['K0'] - 2 * A + b['A_I']
def detp(y):
    co, D, npr = det_poly(A, Kt + Fr(y) * B)
    return [Fr(c, D ** n) for c in co]
# evenness in y at one point, and in s
c1 = detp(1); cm = detp(-1)
assert c1 == cm, 'not even in y'
print('j = %s (dim %d): det(s~ A_nu + y B + K~) is even in y at the test point y = +-1: True' % (j, n))
even_s = all(c1[i] == 0 for i in range(1, n + 1, 2))
print('even in s~ at y = 1:', even_s)
npts = n // 2 + 1
ys = list(range(npts)); vals = [detp(y) if y != 1 else c1 for y in ys]
chk_y = npts + 1; chk = detp(chk_y)
print('determinants at y = 0..%d computed   [%.0f s]' % (npts - 1, time.time() - t0))
# Newton interpolation in X = y^2 for each s-coefficient
xs = [Fr(y * y) for y in ys]
coef = [[v[i] for v in vals] for i in range(n + 1)]       # coef[i][pt]
X = sp.Symbol('X'); z = sp.Symbol('z'); s = sp.Symbol('s')
def newton(fv):
    dd = list(fv); m = len(dd)
    for k in range(1, m):
        for i in range(m - 1, k - 1, -1):
            dd[i] = (dd[i] - dd[i - 1]) / (xs[i] - xs[i - k])
    # expand to monomial coefficients
    poly = [Fr(0)]
    for k in range(m - 1, -1, -1):
        # poly = poly*(X - xs[k]) + dd[k]
        new = [Fr(0)] * (len(poly) + 1)
        for i, c in enumerate(poly):
            new[i + 1] += c; new[i] -= c * xs[k]
        new[0] += dd[k]
        poly = new
    while len(poly) > 1 and poly[-1] == 0: poly.pop()
    return poly
PX = [newton(coef[i]) for i in range(n + 1)]              # PX[i] = coefficients in X of the s^i coefficient
# verify at the extra point
for i in range(n + 1):
    v = sum(c * Fr(chk_y * chk_y) ** k for k, c in enumerate(PX[i]))
    assert v == chk[i], ('interpolation check fails', i)
print('interpolation verified at the extra point y = %d (so the y-degree bound %d holds and the polynomial is exact): True   [%.0f s]' % (chk_y, n, time.time() - t0))
pickle.dump({'j': j, 'n': n, 'PX': PX}, open('P2_j%s.pkl' % str(j).replace('/', 'o'), 'wb'))
if not all(len(PX[i]) == 1 and PX[i][0] == 0 for i in range(1, n + 1, 2)):
    print('NOT even in s~ as a bivariate polynomial; stopping the z-analysis'); sys.exit(0)
# integer bivariate polynomial R(z, X)
den = 1
for i in range(0, n + 1, 2):
    for c in PX[i]: den = den * c.denominator // sp.igcd(den, c.denominator)
R = sp.Poly(sum(sp.Integer(int(c * den)) * z ** (i // 2) * X ** k for i in range(0, n + 1, 2) for k, c in enumerate(PX[i])), z, X, domain='ZZ')
print('R(z = s~^2, X = xi): degree %d in z, %d in X; total degree %d' % (R.degree(z), R.degree(X), R.total_degree()))
TP = sp.Poly(R.as_expr().subs(z, 0), X, domain='ZZ')
fl = sp.factor_list(TP)
print('D0 turning polynomial TP(X) = R(0, X): degree %d; factors (degree, multiplicity, real roots):' % TP.degree())
roots = []
for f, m in fl[1]:
    f = sp.Poly(f, X)
    iv = f.intervals() if f.degree() > 0 else []
    print('   deg %d  mult %d  %d real roots%s' % (f.degree(), m, len(iv), ('   factor: %s' % f.as_expr()) if f.degree() <= 2 else ''))
    for (lo, hi), mm in iv:
        # refine
        (lo, hi), = [f.refine_root(lo, hi, eps=sp.Rational(1, 10 ** 8))] if lo != hi else [(lo, hi)]
        roots.append((lo, hi, f, m))
roots.sort(key=lambda r: r[0])
def census(xv):
    """(distinct negative z, distinct positive z, multiplicity of z = 0, distinct nonreal z) of R(., xv)"""
    p = sp.Poly(R.as_expr().subs(X, xv), z, domain='QQ')
    p = sp.Poly(p.clear_denoms()[1], z)
    m0 = 0
    co = p.all_coeffs()[::-1]
    while co[m0] == 0: m0 += 1
    q = p.sqf_part()
    neg = q.count_roots(-sp.oo, 0) - (1 if m0 else 0)
    pos = q.count_roots(0, sp.oo) - (1 if m0 else 0)
    return neg, pos, m0, q.degree() - neg - pos - (1 if m0 else 0)
print('D2 test: (distinct z<0 [oscillatory pairs], distinct z>0 [real pairs], mult of z=0, distinct non-real z) of R(., xi):')
for lo, hi, f, m in roots:
    w = hi - lo
    dl = max(w, sp.Rational(1, 10 ** 7))
    a_, b_ = lo - dl, hi + dl
    ca = census(a_); cb = census(b_)
    mid = census(lo) if lo == hi else None
    print('   root xi0 in [%s, %s] ~ %.9f (factor degree %d, mult %d):  just below %s   just above %s   %s   => root type changes across xi0: %s'
          % (lo, hi, float(lo), f.degree(), m, ca, cb, ('AT xi0: %s' % (mid,)) if mid else '', ca[:2] != cb[:2]))
print('profile on a grid of xi:')
for xv in [sp.Rational(a) for a in ('-100', '-4', '-1', '-1/4', '-1/32', '-1/1000', '0', '1/1000', '1/50', '1/20', '1/8', '1/4', '2/7', '3/10', '1/2', '4/5', '17/20', '9/10', '1', '4', '100')]:
    print('   xi = %8s : %s' % (xv, census(xv)))
# shifted-Bessel factors  ((s-m)^2 - 8 xi)((s+m)^2 - 8 xi) = (z + m^2 - 8X)^2 - 4 m^2 z, and plain Bessel factors z - 8X - c
Rq = sp.Poly(R, z, X, domain='QQ')
print('exact divisibility by shifted-Bessel factors B_m = ((s~-m)^2 - 8 xi)((s~+m)^2 - 8 xi), i.e. local exponents s~ = +-m +- sqrt(8 xi):')
for mnum in (1, 3, 5, 7, 9):
    m_ = sp.Rational(mnum, 2)
    Bm = sp.Poly((z + m_ ** 2 - 8 * X) ** 2 - 4 * m_ ** 2 * z, z, X, domain='QQ')
    k = 0; cur = Rq
    while True:
        q_, r_ = sp.div(cur, Bm)
        if not r_.is_zero: break
        cur = q_; k += 1
    print('   m = %s : multiplicity %d' % (m_, k))
    Rq = cur
print('remaining cofactor: degree %d in z, %d in X' % (Rq.degree(z), Rq.degree(X)))
if Rq.degree(z) > 0 and Rq.degree(z) <= 30:
    fl2 = sp.factor_list(Rq)
    for f, m in fl2[1]:
        f = sp.Poly(f, z, X)
        print('   cofactor factor: degree (%d in z, %d in X), multiplicity %d%s' % (f.degree(z), f.degree(X), m, ('  : %s' % f.as_expr()) if f.total_degree() <= 4 else ''))
pickle.dump({'j': j, 'n': n, 'PX': PX, 'R': R, 'cof': Rq}, open('P2_j%s.pkl' % str(j).replace('/', 'o'), 'wb'))
print('time %.0f s' % (time.time() - t0))
