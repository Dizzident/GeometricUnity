#!/usr/bin/env python3
"""x671 M7: the would-be spin-two mode v_TT = sum_{a,b<3} z_ab theta^a (x) Gamma^b (z = diag(1,1,-2)) in the diagonal block D_2,
sector (k,P+), side T.  Exact rational arithmetic (sympy).
 - where it sits (Clifford degree 1, H-eigenvalue, index-3 class), what the first-order part D = s~ A_nu + i om B + C_s maps it to;
 - leading order in 1/c elimination of Clifford degree 2:   rho (H - cG)_11 - sum_mu Q_mu(s~, om)/(mu - c),
   Q_mu = D_12 R_mu D_21,  R_mu = (projector on the H-eigenspace mu in degree 2) G_22^-1 ;
   Q_mu = -s~^2 [A R A^t] + om^2 [B R B^t] + [C R C^t] + s~ [A R C^t - C R A^t] + i om [B R C^t - C R B^t] - i s~ om [A R B^t + B R A^t].
usage: m7_tt.py eps"""
import sys, pickle
import numpy as np, sympy as sy
from fractions import Fraction as Fr
import sl, cl
eps = int(sys.argv[1]); out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
S = sl.Sec2('T', eps, 2, 0)
dat = pickle.load(open('basis_T_l2.pkl', 'rb')); T = dat['T'].tocsc()
I1 = np.nonzero(S.deg == 1)[0]; I2 = np.nonzero(S.deg == 2)[0]; I5 = np.nonzero(S.deg == 5)[0]
P('=== x671 M7 v_TT, eps %+d ; sector (k,P+) of U_2: degree-1 dim %d (index-3 even %d, odd %d), degree-2 dim %d, degree-5 dim %d' % (eps, len(I1), (S.t3[I1] == 0).sum(), (S.t3[I1] == 1).sum(), len(I2), len(I5)))
# v_TT in V (upper components): index a*NM + (1<<b), value z_ab (spatial g_a = -1: theta^a (x) Gamma^b = theta_a (x) Gamma_b)
t = np.zeros(cl.DIM, dtype=np.int64)
for a, z in ((0, 1), (1, 1), (2, -2)): t[a * cl.NM + (1 << a)] = z
T1 = T[:, S.ix[I1]].toarray()
rows = np.nonzero(np.abs(T1).sum(axis=1) + np.abs(t))[0]
ns = cl.nullspace_q([[int(x) for x in T1[r]] + [-int(t[r])] for r in rows])
assert len(ns) == 1 and ns[0][-1] != 0
cTT = [x / ns[0][-1] for x in ns[0][:-1]]
P('v_TT is in U_2 (exact): coefficients on the 11 degree-one basis vectors:', [str(x) for x in cTT])
R = lambda M, d=1: sy.Matrix(M.shape[0], M.shape[1], lambda i, j: sy.Rational(int(M[i, j]), 1)) / d
csd = sy.Rational(S.Csd.numerator, S.Csd.denominator)
G11 = R(S.G[np.ix_(I1, I1)]); H11 = R(S.Hn[np.ix_(I1, I1)], 3); G22 = R(S.G[np.ix_(I2, I2)]); H22 = R(S.Hn[np.ix_(I2, I2)], 3)
A12 = R(S.An[np.ix_(I1, I2)], S.Ad); B12 = R(S.Bn[np.ix_(I1, I2)], S.Bd); C12 = R(S.Csn[np.ix_(I1, I2)]) / csd
for nm, X in (('A_nu', S.An), ('B', S.Bn), ('C_s', S.Csn)):
    others = [d for d in sorted(set(S.deg.tolist())) if d != 2 and np.any(X[np.ix_(I1, np.nonzero(S.deg == d)[0])])]
    assert not others, others
P('first-order part couples degree 1 only to degree 2 (exact). degree 2 couples to degrees:', sorted({int(d) for d in set(S.deg.tolist()) if np.any(S.Csn[np.ix_(I2, np.nonzero(S.deg == d)[0])]) or np.any(S.An[np.ix_(I2, np.nonzero(S.deg == d)[0])])}))
E1 = G11.inv() * H11; E2 = G22.inv() * H22
ev1 = E1.eigenvals(); ev2 = E2.eigenvals()
P('H on degree 1 (k,P+): eigenvalues', {str(k): v for k, v in ev1.items()}, ' ; on degree 2:', {str(k): v for k, v in ev2.items()})
c = sy.Matrix(cTT_ := [sy.Rational(x.numerator, x.denominator) for x in cTT])
P('H v_TT = -48 v_TT:', (E1 * c + 48 * c).is_zero_matrix, ' ; index-3 class of v_TT:', sorted({int(S.t3[I1[i]]) for i in range(len(I1)) if cTT[i] != 0}))
gTT = (c.T * G11 * c)[0]
P('G(v_TT, v_TT) =', gTT)
# images of v_TT under A_nu, B, C_s (degree-2 components, form level -> endomorphism by G22^-1): are they zero / in which H-eigenspace
mus = sorted(ev2.keys())
Pm = {}
for mu in mus:
    X = sy.eye(len(I2))
    for nu in mus:
        if nu != mu: X = X * (E2 - nu * sy.eye(len(I2))) / (mu - nu)
    Pm[mu] = X
for nm, X in (('A_nu', A12), ('B', B12), ('C_s', C12)):
    img = G22.inv() * (X.T * c) * (-1 if nm != 'C_s' else 1)            # (X v)_2 as endomorphism image (antisymmetric forms: X_21 = -X_12^t)
    P('   %s v_TT : nonzero %s ; components by H-eigenvalue (G-norm^2 / G_TT): %s' % (nm, not img.is_zero_matrix, {str(mu): str(((Pm[mu] * img).T * G22 * (Pm[mu] * img))[0] / gTT) for mu in mus}))
# basis change of degree one: first vector v_TT, rest: G-orthogonal complement basis (kept as original basis minus projection)
terms = {}
for mu in mus:
    Rm = Pm[mu] * G22.inv()
    assert (Rm - Rm.T).is_zero_matrix
    terms[mu] = dict(ss=A12 * Rm * A12.T, oo=B12 * Rm * B12.T, cc=C12 * Rm * C12.T, s=A12 * Rm * C12.T - C12 * Rm * A12.T, o=B12 * Rm * C12.T - C12 * Rm * B12.T, so=A12 * Rm * B12.T + B12 * Rm * A12.T)
P('leading-order elimination of degree 2 (exact matrices 11 x 11); entries on v_TT, divided by G(v_TT,v_TT):')
P('   effective equation on degree one:  [ rho (H - cG)_11 - sum_mu Q_mu/(mu - c) ] h = 0 ,')
P('   Q_mu = -s~^2 [ss] + om^2 [oo] + [cc] + s~ [s] + i om [o] - i s~ om [so]')
tot = {}
for mu in mus:
    d = {k: sy.nsimplify((c.T * M * c)[0] / gTT) for k, M in terms[mu].items()}
    # coupling of v_TT to the G-orthogonal complement in degree one: row vector M c minus its v_TT part
    offd = {}
    for k, M in terms[mu].items():
        r = M * c; r = r - G11 * c * ((c.T * r)[0] / gTT)
        offd[k] = int(sum(1 for x in r if x != 0))
    P('   mu = %-6s : <TT|ss|TT> = %s, <TT|oo|TT> = %s, <TT|cc|TT> = %s, <TT|s|TT> = %s, <TT|o|TT> = %s, <TT|so|TT> = %s ; nonzero couplings of v_TT to other degree-one components: %s' % (mu, d['ss'], d['oo'], d['cc'], d['s'], d['o'], d['so'], offd))
    tot[mu] = d
cs, rho, s, xi = sy.symbols('c rho s xi')
eq = rho * (-48 - cs) - sum((-s ** 2 * tot[mu]['ss'] + xi * tot[mu]['oo'] + tot[mu]['cc']) / (mu - cs) for mu in mus)
P('diagonal (v_TT,v_TT) element of the leading-order effective operator / G_TT  (xi = om^2 on side T):')
P('   ', sy.simplify(eq))
num = sy.together(eq).as_numer_denom()[0]
P('    numerator, as polynomial in xi and s~^2:', sy.Poly(sy.expand(num), xi, s).as_expr())
P('    frozen hook-1 shell for comparison: u = -eps rho (c+48)(c+56/3)/4 with u = xi - s~^2/2 (g^-1(nu,nu) = 1/2), eps = %+d' % eps)
if all(tot[mu]['oo'] == 0 and tot[mu]['ss'] == 0 for mu in mus if mu != sy.Rational(-56, 3)):
    a = tot[sy.Rational(-56, 3)]
    P('    only mu = -56/3 carries the second-order part: oo = %s, ss = %s (ratio ss/oo = %s ; frozen shell formula corresponds to oo = -4 eps = %d, ratio 1/2)' % (a['oo'], a['ss'], a['ss'] / a['oo'] if a["oo"] != 0 else "n/a", -4 * eps))
open('out_m7_tt_eps%d.txt' % eps, 'w').write('\n'.join(out) + '\n')
