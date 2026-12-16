# s1e: cone family, polynomial conditions from s1d (reduced radial Lagrangian), solved exactly; lam = 1/2 and general.
# unknowns: a (transverse coefficient), nu (radial coefficient g(x,x) sigma/ ...): g = (a eta + b x x/sigma)/sigma, nu = e a + b.
import sympy as sp
a, nu, L, lam = sp.symbols('a nu L lam', real=True)
half = sp.Rational(1,2)
for e in (1, -1):
    p1 = 2*L*a**2 - 2*L*nu**2 + a**2*nu
    p2 = (384*lam-96)*L**2*(a**2-nu**2) - 4*L*a**2*nu - e*4*L*a*nu**2 + 8*L*nu**3 + a**2*nu**2
    grr = nu + 16*L*(1-4*lam)                       # gamma_rr r^2
    gT = a + 2*L*(nu - e*a)**2/(a*nu)               # gamma_T r^2 (times eta_T)
    for lv in (half, sp.Rational(0), sp.Rational(1,3), sp.Rational(2)):
        q1, q2 = p1.subs({lam: lv, L: 1}), p2.subs({lam: lv, L: 1})
        res = sp.factor(sp.resultant(q1, q2, a))
        print('== e =', e, 'lam =', lv, ' resultant in nu (L=1):', res)
        for f, m in sp.factor_list(res)[1]:
            for rt in [r_ for r_ in sp.solve(f, nu) if r_.is_real]:
                if rt == 0: continue
                for ar in sp.solve(q1.subs(nu, rt), a):
                    if (not ar.is_real) or ar == 0 or abs(sp.N(q2.subs({nu: rt, a: ar}), 30)) > 1e-20 or sp.simplify(q2.subs({nu: rt, a: ar})) != 0: continue
                    G1 = sp.simplify(grr.subs({lam: lv, L: 1, nu: rt})); G2 = sp.simplify(gT.subs({L: 1, nu: rt, a: ar}))
                    print('   nu/L = %s (%.5f)  a/L = %s (%.5f)   gamma_rr r^2/L = %s (%.5f)  gamma_T r^2/L = %s (%.5f)' % (
                        rt, rt.evalf(), sp.nsimplify(ar), ar.evalf(), G1, G1.evalf(), G2, sp.N(G2)))
