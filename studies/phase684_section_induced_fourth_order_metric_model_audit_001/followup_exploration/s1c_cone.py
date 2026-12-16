# s1c: cone families g = (a eta + b xl xl/sigma)/sigma (xl = eta x, sigma = eta(x,x)) with the FULL Euler-Lagrange tensor
# (corejet, exact at rational points, a b symbolic, L = 1, lam = 1/2).  Confirms/overrides the hand radial reduction of s1d/s1e.
import sympy as sp, sys
from corejet import *
X = sp.symbols('x0 x1 x2 x3', real=True)
a, b, nu = sp.symbols('a b nu', real=True)
half = sp.Rational(1,2); R = sp.Rational
cases = [('eta=++++', sp.diag(1,1,1,1), {X[0]: R(1,3), X[1]: R(2,5), X[2]: R(-1,2), X[3]: R(3,7)}, 1),
         ('eta=-+++ sigma<0', sp.diag(-1,1,1,1), {X[0]: R(3,2), X[1]: R(2,5), X[2]: R(-1,2), X[3]: R(3,7)}, -1),
         ('eta=-+++ sigma>0', sp.diag(-1,1,1,1), {X[0]: R(1,3), X[1]: R(2,5), X[2]: R(-1,2), X[3]: R(6,7)}, 1)]
for name, eta, pt, esig in cases:
    xl = eta*sp.Matrix(X); sig = (sp.Matrix(X).T*xl)[0]
    g = (a*eta + b*xl*xl.T/sig)/sig
    E, gam = EL_jet(*jet_of(g, X, pt), sp.Integer(1), half)
    nums = sorted({sp.factor(sp.numer(sp.together(v))) for v in E if v != 0}, key=str)
    # radial coefficient: g(x,x) = (a + b) ; hand variables of s1d: nu = N r^2 with N = g(e_r,e_r)
    nums_nu = [sp.factor(v.subs(b, nu - a)) for v in nums]
    polys = set()
    for v in nums_nu:
        for f, m in sp.factor_list(v)[1]:
            if f.has(a) or f.has(nu): polys.add(f)
    print('==', name, ' sigma =', sig.subs(pt), ' distinct factors of the EL numerators (b = nu - a):')
    for f in sorted(polys, key=str): print('    ', f)
    import numpy as np
    G = sp.groebner([sp.expand(v) for v in polys], a, nu, order='lex')
    print('   Groebner basis (lex a > nu), factored:')
    for p in G.exprs: print('      ', sp.factor(p))
    last = G.exprs[-1]
    roots = set()
    for f, m in sp.factor_list(last)[1]:
        for rt in sp.real_roots(sp.Poly(f, nu)): roots.add(rt)
    for rt0 in sorted(roots, key=lambda v: sp.N(v)):
        if rt0 == 0: continue
        cands = set()
        for p in G.exprs[:-1]:
            q = sp.Poly(sp.expand(p.subs(nu, rt0)), a)
            if q.degree() < 1: continue
            for ar0 in sp.solve(q.as_expr(), a): cands.add(sp.N(ar0, 40))
        for ar in sorted(cands, key=lambda v: sp.re(v)):
            if abs(sp.im(ar)) > 1e-25 or abs(ar) < 1e-25: continue
            ar = sp.re(ar); rt = sp.N(rt0, 40)
            if not all(abs(sp.N(v.subs({a: ar, nu: rt}), 30)) < 1e-18*max(1, abs(ar))**6 for v in nums_nu): continue
            if True:
                gp = np.array(g.subs(pt).subs({a: ar, b: rt - ar}).evalf(20).tolist(), dtype=float)
                gm = np.array(gam.subs({a: ar, b: rt - ar}).evalf(20).tolist(), dtype=float)
                sg = lambda M: ''.join('+' if v > 0 else '-' for v in sorted(np.linalg.eigvalsh(M), reverse=True))
                print('   CRITICAL [float roots of exact polynomials]: a/L = %.8f  nu/L = %.8f (%s)  signature g: %s   induced: %s' % (ar, rt, rt0, sg(gp), sg(gm)))
    sys.stdout.flush()
