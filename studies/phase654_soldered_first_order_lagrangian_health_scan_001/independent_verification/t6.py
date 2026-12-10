import sys, random
from pencil import *
from t2 import rot_generator, to_sym, polydet
from t4 import background_pencil
from t5 import detail
import sympy
from sympy import symbols, factor, gcd, Poly
w = symbols('w')

a = [Fr(1), Fr(0), Fr(0), Fr(1)]
b = [Fr(1, 4), Fr(0), Fr(0), Fr(-1, 4)]
one = {0: (Fr(1), Fr(0))}

def members(A):
    Om = A.omega()
    def chainE3(F, P):
        parts = [(Fr(1, 2), op_first(A, F, P, 'C')), (Fr(-1, 4), op_second(A, F, P, 'C', one, 'C')), (Fr(1, 4), op_second(A, F, P, 'A', one, 'A'))]
        out = [{} for _ in range(N)]
        for cf, o in parts:
            out = [add(x, scal(y, cf)) for x, y in zip(out, o)]
        return out
    return {
        'E3A': (lambda F: op_E3(A, F, 'A'), lambda k, be, sg: (-k / (8 * be), sg * (-k / (8 * be)))),
        'first[G,C]': (lambda F: op_first(A, F, one, 'C'), lambda k, be, sg: (k / (16 * be), sg * k / (16 * be))),
        'OmE3A': (lambda F: chainE3(F, Om), lambda k, be, sg: (sg * k / (8 * be), k / (8 * be))),
        '2E3A+OmE3A': (lambda F: [add(scal(x, 2), y) for x, y in zip(op_E3(A, F, 'A'), chainE3(F, Om))],
                       # alpha=2,b=1: solutions c1=c2=k/(8be(b-alpha)) ; c1=-c2=-k/(8be(alpha+b))
                       lambda k, be, sg: ((k / (8 * be * (1 - 2)),) * 2 if sg == 1 else (-k / (8 * be * 3), k / (8 * be * 3)))),
    }

def hess_fd_check(A, op, c1, c2, kappa, beta):
    """compare 1/2 t.Hess.t (as used) against exact cubic polynomial V(T0+t) second-order coefficient"""
    Om = A.omega()
    labels, forms = one_form_basis(A, range(5))
    T0 = [add(scal(A.gam(j), c1), scal(A.mul(Om, A.gam(j)), c2)) for j in range(N)]
    random.seed(3)
    t = [{} for _ in range(N)]
    for f in forms:
        cf = Fr(random.randint(-3, 3))
        t = [add(x, scal(y, cf)) for x, y in zip(t, f)]
    def V(T):
        return beta / 3 * g1(A, T, op(bracket11(A, T, T))) + kappa / 2 * g1(A, T, T)
    def Tat(e):
        return [add(x, scal(y, e)) for x, y in zip(T0, t)]
    # V(T0 + e t) cubic in e: coefficients from values at e=0,1,-1,2
    v0, v1, vm, v2 = V(Tat(Fr(0))), V(Tat(Fr(1))), V(Tat(Fr(-1))), V(Tat(Fr(2)))
    c2nd = (v1 + vm) / 2 - v0
    c1st_plus_3rd = (v1 - vm) / 2
    c3rd = (v2 - v0 - 4 * c2nd - 2 * c1st_plus_3rd) / 6
    c1st = c1st_plus_3rd - c3rd
    return v0, c1st, c2nd, t

if __name__ == '__main__':
    kappa = Fr(1)
    todo = sys.argv[1].split(';')
    betas = [Fr(1), Fr(1, 2)] if '--betas' in sys.argv else [Fr(1)]
    for s in (1, -1):
        A = Alg(s)
        mem = members(A)
        labels, forms = one_form_basis(A, range(5))
        L = rot_generator(A, labels, True, s)
        for name in todo:
            op, cf = mem[name]
            for beta in betas:
                for sg in (1, -1):
                    c1, c2 = cf(kappa, beta, sg)
                    print('\n##### s=%d member %s beta=%s background c1=%s c2=%s' % (s, name, beta, c1, c2))
                    P, B, labels = background_pencil(A, op, c1, c2, kappa, beta, a, b)
                    v0, c1st, c2nd, t = hess_fd_check(A, op, c1, c2, kappa, beta)
                    # 1/2 t (kappa G + beta Hess) t  from pencil P0 TT block at xi-independent part: rebuild
                    tv = coords(A, t, labels)
                    P_T0, _, _ = None, None, None
                    # xi-independent TT part = P(w) TT-block symmetric-under-parity part; kinetic part is parity-off-diagonal, mass part parity-diagonal
                    odd = [A.grade[m] % 2 == 1 for (j, m) in labels]
                    q = sum(tv[i] * P[0][i][k] * tv[k] for i in range(64) for k in range(64) if odd[i] == odd[k]) / 2
                    print('   Hessian check: V(T0)=%s, linear coeff=%s, quadratic coeff exact=%s vs pencil=%s  -> %s' % (v0, c1st, c2nd, q, c2nd == q))
                    detail(P, L, 64, labels, A, a)
                    if '--shells' in sys.argv:
                        n = len(P[0])
                        gk = n - rank(peval(P, Fr(7, 3)))
                        # choose index sets to delete so that the principal minor is generically nonsingular
                        polys = []
                        random.seed(11)
                        tries = 0
                        while len(polys) < 2 and tries < 400:
                            tries += 1
                            dl = random.sample(range(64, 74), 4) + random.sample(range(64), gk - 4)
                            keep = [i for i in range(n) if i not in dl]
                            M = peval(P, Fr(7, 3))
                            sub = [[M[i][k] for k in keep] for i in keep]
                            if rank(sub) < len(keep):
                                continue
                            polys.append(polydet(P, keep))
                        g = polys[0]
                        for p in polys[1:]:
                            g = gcd(g, p)
                        print('   reduced characteristic polynomial:', factor(g.as_expr()), flush=True)
                        for r, mult in sympy.roots(g, w, filter='Q').items():
                            if r != 0:
                                detail(P, L, 64, labels, A, a, w0=Fr(int(r.p), int(r.q)))
