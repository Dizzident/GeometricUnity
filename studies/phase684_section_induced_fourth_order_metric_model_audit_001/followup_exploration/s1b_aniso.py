# s1b: anisotropic homogeneous families and cone families.  Exact (sympy).
import sympy as sp
from core import *
t,x,y,z = X = sp.symbols('t x y z', positive=True)
n,c1,c2,c3,w1,w2,w3,a,b = sp.symbols('n c1 c2 c3 w1 w2 w3 a b', real=True)
half = sp.Rational(1,2)
for lv in (half, lam):
    g = sp.diag(n/t**2, c1*t**(2*w1), c2*t**(2*w2), c3*t**(2*w3))
    E, gam = EL_over_Lag(g, X, L, lv)
    eqs = [sp.factor(sp.numer(sp.together(E[i,i]))) for i in range(4)]
    print('== anisotropic power family, lam =', lv)
    print('  gamma_tt t^2 =', sp.factor(gam[0,0]*t**2))
    for e in eqs: print('  EL:', e)
    sol = sp.solve([e/t**2 if e.has(t) else e for e in eqs], [n,w1,w2,w3], dict=True)
    print('  solutions:', sol)
    for s in sol:
        print('   gamma_tt t^2 on solution:', sp.simplify((gam[0,0]*t**2).subs(s)), ' sum w =', sp.simplify((w1+w2+w3).subs(s)), ' sum w^2 =', sp.simplify((w1**2+w2**2+w3**2).subs(s)))
