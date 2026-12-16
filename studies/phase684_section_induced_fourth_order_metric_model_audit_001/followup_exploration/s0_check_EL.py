# s0: independent check of core.EL_over_Lag against sympy's Euler operator on a reduced Lagrangian (diagonal g(t), 2 funcs)
import sympy as sp
from core import *
t,x,y,z = X = sp.symbols('t x y z', positive=True)
u = sp.Function('u')(t); v = sp.Function('v')(t)
g = sp.diag(sp.exp(u), sp.exp(v), sp.exp(v), sp.exp(v))
E, gam = EL_over_Lag(g, X)
Lag = sp.sqrt(sp.simplify(gam.det()))
from sympy.calculus.euler import euler_equations
eqs = euler_equations(Lag, [u, v], [t])
# chain rule: dS = E^{pq} dg_pq Lag ; dg_tt = e^u du ; dg_ii = e^v dv (three of them)
Eu = sp.simplify(E[0,0]*sp.exp(u)*Lag - eqs[0].lhs)
Ev = sp.simplify(3*E[1,1]*sp.exp(v)*Lag - eqs[1].lhs)
print('reduced-Lagrangian check (must be 0, 0):', Eu, Ev)
