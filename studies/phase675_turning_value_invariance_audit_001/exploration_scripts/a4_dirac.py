"""x676 a4: plain spinor control. Dirac-type operator D = sum_a gamma^a (X_a + s(Lambda(f_a))) on the 128-dim spinors of Y
(x675 core geometry and Clifford conventions, read-only import), reduced on the ray p = om theta^r, r = 3 (rational side S model):
   P_D = s g(nu) + sig g(tr) + y gamma^{e_r} + C_D + C_K,   C_D = sum_m gamma^m s(Lambda_m),
   C_K = - sum_{i != r} g(nu_i) s(K_ir)/(K_ir)^r_i,   g(v) = sum_a v_a gamma^a.
Writes dirac_block.pkl in the block format of x675 (one 'block' of dimension 128 = all little-group spins together)."""
import sys, pickle, time
from fractions import Fraction as Fr
import numpy as np, sympy as sp
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x675')
from core import Geom, Spin, NS
from util import det_poly, poly_from, even_reduce
t0 = time.time()
geo = Geom(); spn = Spin(1); r = 3
F = geo.F
def fm(Xd):
    X, den = Xd
    out = np.empty(X.shape, dtype=object)
    for i in range(X.shape[0]):
        for j in range(X.shape[1]): out[i, j] = Fr(int(X[i, j]), den)
    return out
Gup = [fm((g, 1)) for g in spn.Gup]
def gcov(v):
    out = np.empty((NS, NS), dtype=object); out[:, :] = Fr(0)
    for a in range(14):
        if v[a] != 0: out = out + Fr(v[a]) * Gup[a]
    return out
def sA(A): return fm(spn.s4(A))
nu = [F[a][r][r] for a in range(14)]; tr = [sum(F[a][i][i] for i in range(4)) for a in range(14)]
A_nu = gcov(nu); A_I = gcov(tr)
fr_e = {0: 0, 1: 1, 2: 9, 3: 11}
B = Gup[fr_e[r]]
C = np.empty((NS, NS), dtype=object); C[:, :] = Fr(0)
for m in range(14): C = C + Gup[m].dot(sA(geo.Lam[m]))
CK = np.empty((NS, NS), dtype=object); CK[:, :] = Fr(0)
for i in range(4):
    if i == r: continue
    k = geo.kidx(i, r); Kri = F[14 + k][r][i]; assert Kri != 0
    nui = [F[a][r][i] for a in range(14)]
    CK = CK - (1 / Fr(Kri)) * gcov(nui).dot(sA(geo.K[k]))
K0 = C + CK
print('built  [%.0f s]' % (time.time() - t0))
# checks
stab = [geo.kidx(i, j) for i in range(4) for j in range(i + 1, 4) if i != r and j != r]
ok = True
for k in stab:
    S = sA(geo.K[k])
    for nm, Xm in (('A_nu', A_nu), ('A_I', A_I), ('B', B), ('K0', K0)):
        if (S.dot(Xm) - Xm.dot(S)).any(): ok = False; print('  does not commute with stabiliser:', nm, k)
print('A_nu, A_I, B, C_D + C_K commute with the stabiliser so(1,2) (spinor representation): ', ok)
I = np.empty((NS, NS), dtype=object); I[:, :] = Fr(0)
for i in range(NS): I[i, i] = Fr(1)
print('A_nu^2 =', (A_nu.dot(A_nu))[0, 0], '* 1:', not (A_nu.dot(A_nu) - (A_nu.dot(A_nu))[0, 0] * I).any(), ';  A_I^2 =', (A_I.dot(A_I))[0, 0], ';  B^2 =', B.dot(B)[0, 0],
      '; {A_nu, A_I} =', (A_nu.dot(A_I) + A_I.dot(A_nu))[0, 0], '; {A_nu,B} = 0:', not (A_nu.dot(B) + B.dot(A_nu)).any())
# shift: find (a, b) with K~ = K0 + a A_nu + b A_I making det(s A_nu + sig A_I + K~) even: use the Clifford structure:
# (C_D + C_K) should equal  a' A_nu + b' A_I + (part anticommuting suitably).  Solve by traces: tr(A_nu K0), tr(A_I K0).
def trc(Xm): return sum(Xm[i, i] for i in range(NS))
g11 = trc(A_nu.dot(A_nu)); g12 = trc(A_nu.dot(A_I)); g22 = trc(A_I.dot(A_I)); t1 = trc(A_nu.dot(K0)); t2 = trc(A_I.dot(K0))
a_, b_ = sp.symbols('a b')
sol = sp.solve([sp.Rational(g11.numerator, g11.denominator) * a_ + sp.Rational(g12.numerator, g12.denominator) * b_ - sp.Rational(t1.numerator, t1.denominator),
                sp.Rational(g12.numerator, g12.denominator) * a_ + sp.Rational(g22.numerator, g22.denominator) * b_ - sp.Rational(t2.numerator, t2.denominator)], [a_, b_])
al = Fr(int(sol[a_].p), int(sol[a_].q)); be = Fr(int(sol[b_].p), int(sol[b_].q))
print('Clifford-trace projection of C_D + C_K on span(A_nu, A_I): %s A_nu + %s A_I   => candidate shift s~ = s + (%s), sig~ = sig + (%s)' % (al, be, al, be))
Kt = K0 - al * A_nu - be * A_I
co, D, npr = det_poly(A_nu, Kt); P = poly_from(co, 's'); R = even_reduce(P)
print('det(s~ A_nu + K~) even in s~:', R is not None)
if R is not None:
    print('  exponents at xi -> 0 (sig~ = 0):  factors in z~ = s~^2:', [(str(f.as_expr()), m) for f, m in sp.factor_list(R)[1]])
co, D, npr = det_poly(B, Kt); Py = poly_from(co, 'y'); Ry = even_reduce(Py)
print('D0 polynomial det(y B + K~) even in y:', Ry is not None)
if Ry is not None:
    print('  factors in xi:', [(str(f.as_expr()), m) for f, m in sp.factor_list(Ry)[1]])
pickle.dump({'blocks': {Fr(0): {'dim': NS, 'A_nu': A_nu, 'A_I': A_I, 'B': B, 'K0': K0, 'shift': (al, be)}}}, open('dirac_block.pkl', 'wb'))
# small exact structure test
print('time %.0f s' % (time.time() - t0))
