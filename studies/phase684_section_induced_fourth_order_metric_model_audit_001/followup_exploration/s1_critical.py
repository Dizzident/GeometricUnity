# s1: critical sections of the induced volume in flat Y among homogeneous (group-orbit) families.  Exact (sympy).
import sympy as sp
from core import *
t,x,y,z = X = sp.symbols('t x y z', positive=True)
n,c,w,p,a,b = sp.symbols('n c w p a b', real=True)
half = sp.Rational(1,2)
def rep(name, g, unknowns, lv=lam):
    E, gam = EL_over_Lag(g, X, L, lv)
    eqs = sorted({sp.factor(sp.numer(sp.together(e))) for e in E if sp.simplify(e) != 0}, key=str)
    print('==', name, ' lam =', lv)
    print('  induced metric diag:', [sp.factor(gam[i,i]) for i in range(4)], ' offdiag zero:', all(gam[i,j]==0 for i in range(4) for j in range(4) if i!=j))
    print('  EL numerators:', eqs)
    try:
        sol = sp.solve(eqs, unknowns, dict=True)
    except Exception as ex:
        sol = 'solve failed %s' % ex
    print('  solutions:', sol)
    return E, gam, sol
# (0) constant section: E/Lag = g^-1/2, never zero
E, gam, _ = rep('constant section g = diag(n,c,c,c)', sp.diag(n,c,c,c), [n,c])
# mean-curvature norm: H = -grad_fibre log sqrt|g|; |H|^2 = L Gfib(v,v), v = g/(2L(1-4lam))
print('  |H|^2 = ', sp.simplify(L*(1/(2*L*(1-4*lam)))**2*4*(1-4*lam)), ' -> lam=1/2:', sp.simplify(1/(L*(1-4*half))))
# (1) dilation family: g = n dt^2/t^2 + c t^(2w) dx^2   (t -> mu t, x -> mu^-w x)
for lv in (half, lam):
    rep('power family g = diag(n/t^2, c t^2w x3)', sp.diag(n/t**2, c*t**(2*w), c*t**(2*w), c*t**(2*w)), [n, w], lv)
# (2) translation family: g = n dt^2 + c e^(2pt) dx^2
for lv in (half, lam):
    rep('exponential family g = diag(n, c e^2pt x3)', sp.diag(n, c*sp.exp(2*p*t), c*sp.exp(2*p*t), c*sp.exp(2*p*t)), [n, p], lv)
