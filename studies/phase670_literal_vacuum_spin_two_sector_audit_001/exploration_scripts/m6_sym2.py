#!/usr/bin/env python3
"""x671 M6: the smallest closed sector containing l = 2 with a finite-dimensional polarisation space:
   F = Sym^2(W), W = ker k (contravariant transverse polarisations), F|so(3) = D_0 + D_2, side T.
   M in Hom_so(3)(F, V)  <->  (u, v) = (M(delta), M(z)) in U_0 + U_2,  z = diag(1,1,-2), delta = identity.
   Extra term of the operator (predictions A2/A5):  - (2/3)(A_I - A_nu) - X_0 ,
       (X_0 M)(f) = sum_{a in S01',S02',S12',D0',D1'} sigma(theta^a) M(e_a f + f e_a^t)     (scaled frame e_a = S_ij/2, D_k/2)
   M(y) for traceless y is obtained from v by the so(3) action:  M(F(K) y) = rho(K) M(y).
Exact integer forms per sector; exact checks: images lie in U_0 resp. U_2 (operator level); X_0 antisymmetric for
<M,M'> = G(u,u')/3 + (5/6) G(v,v').
usage: m6_sym2.py eps"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp, sympy as sy
import cl, geo, build
from cl import NAX, NM, DIM
t0 = time.time(); eps = int(sys.argv[1]); side = 'T'; out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
O = build.Ops(side, eps, need_all_S=True); G = O.G; g = O.g
d0 = pickle.load(open('basis_T_l0.pkl', 'rb')); d2 = pickle.load(open('basis_T_l2.pkl', 'rb'))
T0 = d0['T'].tocsc(); T2 = d2['T'].tocsc()
Kint = [geo.int_scaled(A) for A in G.K]; assert [D for A, D in Kint][0] == 1 and Kint[1][1] == 1 and Kint[3][1] == 1
rK = {'01': geo.rho_sparse(Kint[0][0]).tocsr(), '02': geo.rho_sparse(Kint[1][0]).tocsr(), '12': geo.rho_sparse(Kint[3][0]).tocsr()}
# check that rho(K_ij) acts on the axes e_0,e_1,e_2 as the matrix E_ij - E_ji (convention check for F)
def E(i, j):
    M = sy.zeros(3, 3); M[i, j] = 1; return M
K3 = {'01': E(0, 1) - E(1, 0), '02': E(0, 2) - E(2, 0), '12': E(1, 2) - E(2, 1)}
for nm, k in (('01', 0), ('02', 1), ('12', 3)):
    A = G.K[k]
    assert all(Fr(A[c][b]) == Fr(int(K3[nm][c, b])) for c in range(3) for b in range(3)), 'convention'
P('=== x671 M6 F = Sym^2(W), side T, eps %+d ; convention check ad(K_ij) on e_0..e_2 = E_ij - E_ji: ok' % eps)
Fk = lambda K, y: K * y + y * K.T
z = sy.diag(1, 1, -2); delta = sy.eye(3)
words = [(), ('02',), ('12',), ('12', '02'), ('01', '12', '02')]          # applied right to left
def Fw(wd, y):
    for nm in reversed(wd): y = Fk(K3[nm], y)
    return y
vec = lambda y: sy.Matrix([y[0, 0], y[1, 1], y[2, 2], y[0, 1], y[0, 2], y[1, 2]])
Ymat = sy.Matrix.hstack(*[vec(Fw(wd, z)) for wd in words])
assert Ymat.rank() == 5
def coeffs(y):
    """y traceless symmetric -> c with y = sum_j c_j F(w_j) z"""
    sol = sy.linsolve((Ymat, vec(y)), *sy.symbols('c0:5')); (c,) = sol; return [Fr(int(sy.Rational(x).p), int(sy.Rational(x).q)) for x in c]
def rho_w(wd, Tm):
    Y = Tm
    for nm in reversed(wd): Y = rK[nm] @ Y
    return Y
RW = [rho_w(wd, T2).tocsc() for wd in words]                              # rho(w_j) T2
def Mv(y):
    """sparse (DIM x n2) integer matrix and denominator d:  M(y) = (.)/d applied to the U_2 coordinates"""
    c = coeffs(y); d = 1
    for x in c: d = d * x.denominator // math.gcd(d, x.denominator)
    Y = None
    for x, R in zip(c, RW):
        if x != 0: Y = R * int(x * d) if Y is None else Y + R * int(x * d)
    return Y.tocsc(), d
half = sy.Rational(1, 2)
axes = {4: half * (E(0, 1) + E(1, 0)), 5: half * (E(0, 2) + E(2, 0)), 7: half * (E(1, 2) + E(2, 1)), 10: half * sy.diag(1, -1, 0), 11: half * sy.diag(1, 1, -2)}
for a in axes: assert G.names[a][0] in 'SD'
P('axes (scaled frame):', {a: ''.join(str(x) for x in G.names[a]) for a in axes}, ' Gram', {a: g[a] for a in axes})
# operator-level images (for closure checks) and forms.  common scale: everything multiplied by LC
Gi60 = sp.diags(np.repeat(np.array([60 // x for x in g], dtype=np.int64), NM), dtype=np.int64, format='csr')
allK = [geo.rho_sparse(A).tocsr() for A, D in Kint[:2]] + [geo.rho_sparse(Kint[3][0]).tocsr()]
Cas = sum((k @ k for k in allK[1:]), allK[0] @ allK[0]); Cas6 = (Cas + 6 * sp.identity(DIM, dtype=np.int64, format='csr')).tocsr()
# (X_0 M)(delta) = 2 sum_a sigma(theta^a) M(e_a)          [U_0 <- U_2]
# (X_0 M)(z)     = sum_a sigma(theta^a) [ c_a u + M(y_a) ],  e_a z + z e_a = c_a delta + y_a      [U_2 <- U_0, U_2 <- U_2]
parts02 = []; parts22 = []; parts20 = []
for a, ea in axes.items():
    Y, d = Mv(ea); parts02.append((a, Y, Fr(2, d * g[a])))
    w_ = ea * z + z * ea; ca = sy.Rational(w_.trace(), 3); ya = w_ - ca * delta
    if ca != 0: parts20.append((a, Fr(int(ca.p), int(ca.q)) / g[a]))
    if not ya.is_zero_matrix:
        Y, d = Mv(ya); parts22.append((a, Y, Fr(1, d * g[a])))
P('trace parts c_a (e_a z + z e_a = c_a delta + y_a):', {a: str(f * g[a]) for a, f in parts20})
def lcd(fs):
    d = 1
    for f in fs: d = d * f.denominator // math.gcd(d, f.denominator)
    return d
L02 = lcd([f for _, _, f in parts02]); L22 = lcd([f for _, _, f in parts22]); L20 = lcd([f for _, f in parts20])
op02 = sum(((O.St[a] @ Y) * int(f * L02) for a, Y, f in parts02[1:]), (O.St[parts02[0][0]] @ parts02[0][1]) * int(parts02[0][2] * L02))
op22 = sum(((O.St[a] @ Y) * int(f * L22) for a, Y, f in parts22[1:]), (O.St[parts22[0][0]] @ parts22[0][1]) * int(parts22[0][2] * L22))
op20 = sum(((O.St[a] @ T0) * int(f * L20) for a, f in parts20[1:]), (O.St[parts20[0][0]] @ T0) * int(parts20[0][1] * L20))
u02 = (Gi60 @ op02).tocsc(); u22 = (Gi60 @ op22).tocsc(); u20 = (Gi60 @ op20).tocsc()
c1 = all((k @ u02).count_nonzero() == 0 for k in allK)
c2 = (allK[0] @ u22).count_nonzero() == 0 and (Cas6 @ u22).count_nonzero() == 0
c3 = (allK[0] @ u20).count_nonzero() == 0 and (Cas6 @ u20).count_nonzero() == 0
P('closure (exact, operator level): (X_0 M)(delta) is so(3)-invariant: %s ; the two parts of (X_0 M)(z) are K_01-invariant with Casimir -6: %s, %s   (%.0fs)' % (c1, c2, c3, time.time() - t0))
lab = lambda d: (np.array([0 if x % 4 in (1, 2) else 1 for x in d['deg']]) * 2 + np.array([bin(x & 7).count('1') & 1 for x in d['w']]))
s0 = lab(d0); s2 = lab(d2)
for s_ in range(4):
    i0 = np.nonzero(s0 == s_)[0]; i2 = np.nonzero(s2 == s_)[0]
    T0s = T0[:, i0].tocsc(); T2s = T2[:, i2].tocsc(); T0t = T0s.T.tocsr(); T2t = T2s.T.tocsr()
    X02 = None
    for a, Y, f in parts02:
        t = build.smul(build.safe_form(T0t, O.Dp, O.St[a], Y[:, i2].tocsc()), int(f * L02)); X02 = t if X02 is None else X02 + t
    X22 = None
    for a, Y, f in parts22:
        t = build.smul(build.safe_form(T2t, O.Dp, O.St[a], Y[:, i2].tocsc()), int(f * L22)); X22 = t if X22 is None else X22 + t
    X20 = None
    for a, f in parts20:
        t = build.smul(build.safe_form(T2t, O.Dp, O.St[a], T0s), int(f * L20)); X20 = t if X20 is None else X20 + t
    # antisymmetry in the weighted form: (1/3) X02/L02 = -(5/6) (X20/L20)^t  ;  X22 antisymmetric
    lhs = X02.astype(object) * (2 * L20); rhs = -(X20.T.astype(object)) * (5 * L02)
    a1 = bool((lhs == rhs).all()); a2 = bool((X22 == -X22.T).all())
    # leakage out of the sector (computed against all of U_0 / U_2 would need the full forms; operator-level sector preservation follows from the labels)
    P('--- sector %d (%s,P%s): dims U_0 %d, U_2 %d ; nonzero entries X02 %d, X20 %d, X22 %d ; weighted antisymmetry (1/3)X02 = -(5/6)X20^t: %s ; X22 antisymmetric: %s  (%.0fs)' % (
        s_, 'kp'[s_ // 2], '+-'[s_ % 2], len(i0), len(i2), np.count_nonzero(X02), np.count_nonzero(X20), np.count_nonzero(X22), a1, a2, time.time() - t0))
    np.savez_compressed('sym2_T_eps%d_sec%d.npz' % (eps, s_), X02=X02, X20=X20, X22=X22, L=np.array([L02, L20, L22], dtype=np.int64))
open('out_m6_sym2_eps%d.txt' % eps, 'w').write('\n'.join(out) + '\n')
