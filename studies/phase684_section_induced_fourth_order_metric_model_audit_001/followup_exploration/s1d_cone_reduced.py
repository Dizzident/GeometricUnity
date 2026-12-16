# s1d: SO(4)- (or SO(3,1)-) invariant sections g = A(r) eta + B(r) xhat xhat via the reduced radial Lagrangian [hand reduction]
# at x = r e_r (eta_rr = e = +-1):  N := g(e_r,e_r) = e A + B ; transverse g = A eta_T
# gamma_rr = N + L[(N'/N)^2 + 3(A'/A)^2 - lam (N'/N + 3A'/A)^2],  gamma_T = (A + e_T-independent 2 L B^2/(r^2 A N)) eta_T
import sympy as sp
from sympy.calculus.euler import euler_equations
r = sp.symbols('r', positive=True); L, lam, a, nu = sp.symbols('L lam a nu', real=True)
A = sp.Function('A')(r); N = sp.Function('N')(r)
for e in (1, -1):
    B = N - e*A                      # N = e A + B
    grr = N + L*((N.diff(r)/N)**2 + 3*(A.diff(r)/A)**2 - lam*(N.diff(r)/N + 3*A.diff(r)/A)**2)
    gT = A + 2*L*B**2/(r**2*A*N)
    s1, s2 = sp.symbols('s1 s2')     # signs making the radicands positive: Lag = r^3 sqrt(s1 grr) (s2 gT)^(3/2)
    Lag = r**3*sp.sqrt(s1*grr)*(s2*gT)**sp.Rational(3,2)
    eqs = euler_equations(Lag, [A, N], [r])
    sub = {A: a/r**2, N: nu/r**2}
    out = []
    for q in eqs:
        v = q.lhs.subs({A.diff(r,2): sp.diff(a/r**2, r, 2), N.diff(r,2): sp.diff(nu/r**2, r, 2)}).subs({A.diff(r): sp.diff(a/r**2, r), N.diff(r): sp.diff(nu/r**2, r)}).subs(sub)
        v = sp.factor(sp.simplify(v.subs({s1: 1, s2: 1})))
        out.append(sp.factor(sp.numer(sp.together(v))))
    print('== e =', e, ' EL numerators (A, N):')
    for v in out: print('   ', v)
    red = []
    for v in out:
        for f, m in sp.factor_list(v)[1]:
            pass
    sol = sp.solve(out, [a, nu], dict=True)
    print('  solutions (a, nu = g(x,x)/sigma...):', sol)
    for s in sol:
        print('    gamma_rr r^2 =', sp.simplify((grr.subs({A.diff(r): sp.diff(a/r**2, r), N.diff(r): sp.diff(nu/r**2, r)}).subs(sub)*r**2).subs(s)),
              ' gamma_T r^2 =', sp.simplify((gT.subs(sub)*r**2).subs(s)))
