"""Quadratic pencil around the NON-ZERO flat background T0 = c1*theta + c2*Omega*theta (frame components),
all 64 T-components + h.  L2 = 1/2 x^dagger P x,
 P_TT = kappa*G + beta*Hess3(T0) + i xi.A ;  P_Th = E ;  P_hh = (c1_eff/2) * Q_EH   where  g(T0,O(F)) sqrt(g) = -(c1_eff/2) sqrt(g) R
(c1_eff*K*(-6) = K*ell(c)).  See derivation notes in report."""
import sys
from pencil import *
from t2 import analyse, rot_generator, to_sym, polydet
import sympy

def EHcoef(A, a, b):
    eta = A.eta
    def Qat(xi):
        Q = [[Fr(0)] * 10 for _ in range(10)]
        for l in range(10):
            h = hbasis(l)
            def Riem(m, n, c, d):
                return -Fr(1, 2) * (xi[n] * xi[c] * h[m][d] + xi[m] * xi[d] * h[n][c] - xi[m] * xi[c] * h[n][d] - xi[n] * xi[d] * h[m][c])
            Ric = [[sum(eta[c] * Riem(c, m, c, n) for c in range(4)) for n in range(4)] for m in range(4)]
            Rs = sum(eta[m] * Ric[m][m] for m in range(4))
            Ein = [[Ric[m][n] - Fr(1, 2) * Rs * (eta[m] if m == n else 0) for n in range(4)] for m in range(4)]
            for k in range(10):
                hk = hbasis(k)
                Q[k][l] = sum(hk[m][n] * eta[m] * eta[n] * Ein[m][n] for m in range(4) for n in range(4))
        return Q
    vals = {w0: Qat([a[i] + w0 * b[i] for i in range(4)]) for w0 in (Fr(0), Fr(1), Fr(-1))}
    P0 = vals[Fr(0)]
    P1 = [[(vals[Fr(1)][i][k] - vals[Fr(-1)][i][k]) / 2 for k in range(10)] for i in range(10)]
    P2 = [[(vals[Fr(1)][i][k] + vals[Fr(-1)][i][k]) / 2 - P0[i][k] for k in range(10)] for i in range(10)]
    return [P0, P1, P2]

def background_pencil(A, op, c1, c2, kappa, beta, a, b, drop_hh=False, hh_scale=Fr(1)):
    Om = A.omega()
    B = build(A, op, range(5), kappa)
    labels, forms = one_form_basis(A, range(5))
    nt = B['nt']
    T0 = [add(scal(A.gam(j), c1), scal(A.mul(Om, A.gam(j)), c2)) for j in range(N)]
    coords(A, T0, labels)
    FK = [[scal(A.mul(A.gam(x), A.gam(y)), Fr(1, 2)) if x != y else {} for y in range(N)] for x in range(N)]
    ell = g1(A, T0, op(FK))          # coefficient of K
    c1eff = -ell / 6
    # gradient check at flat: kappa g(b,T0) + beta/3 (...) = 0
    OT0T0 = op(bracket11(A, T0, T0))
    OT0b = [op(bracket11(A, T0, f)) for f in forms]
    grad = []
    for i, f in enumerate(forms):
        val = kappa * g1(A, f, T0) + beta / 3 * (g1(A, f, OT0T0) + 2 * g1(A, T0, OT0b[i]))
        grad.append(val)
    V = kappa / 2 * g1(A, T0, T0) + beta / 3 * g1(A, T0, OT0T0)
    print('   background check: max |T-gradient| =', max(abs(x) for x in grad), ' potential V(T0) =', V, ' EH coefficient: L contains (%s)*sqrt(g) R' % (-c1eff / 2))
    Hess = [[Fr(0)] * nt for _ in range(nt)]
    for i in range(nt):
        for k in range(i, nt):
            v = beta * Fr(2, 3) * (g1(A, T0, op(bracket11(A, forms[i], forms[k]))) + g1(A, forms[i], OT0b[k]) + g1(A, forms[k], OT0b[i]))
            Hess[i][k] = Hess[k][i] = v
    P = pencil_coeffs(B, a, b)
    odd = [A.grade[m] % 2 == 1 for (j, m) in labels]
    for i in range(nt):
        for k in range(nt):
            if Hess[i][k] != 0:
                assert odd[i] == odd[k]
                P[0][i][k] += Hess[i][k]
    if not drop_hh:
        Q = EHcoef(A, a, b)
        for o in range(3):
            for i in range(10):
                for k in range(10):
                    P[o][nt + i][nt + k] += hh_scale * c1eff / 2 * Q[o][i][k]
    return P, B, labels

if __name__ == '__main__':
    a = [Fr(1), Fr(0), Fr(0), Fr(1)]
    b = [Fr(1, 4), Fr(0), Fr(0), Fr(-1, 4)]
    kappa = Fr(1); beta = Fr(1)
    for s in (1, -1):
        A = Alg(s)
        op = lambda F: op_E3(A, F, 'A')
        for sign in (1, -1):
            c1 = -kappa / (8 * beta); c2 = sign * c1
            print('\n##### s=%d  E3A  background T0 = c1*theta + c2*Omega theta, c1=%s c2=%s (kappa=1, beta=1)' % (s, c1, c2))
            P, B, labels = background_pencil(A, op, c1, c2, kappa, beta, a, b)
            L = rot_generator(A, labels, True, s)
            analyse(P, B['nt'], L, 'E3A chiral background', a, do_shells=False)
            import pickle
            pickle.dump(P, open('P_bg_s%d_sign%d.pkl' % (s, sign), 'wb'))
