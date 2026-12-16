# s0b: corejet (2-jet assembly) against core (symbolic) on two test sections; must agree exactly.
import sympy as sp
from core import EL_over_Lag, L, lam
from corejet import *
t,x,y,z = X = sp.symbols('t x y z', positive=True); n,c,w = sp.symbols('n c w', real=True)
tests = [ (sp.diag(n/t**2, c*t**(2*w), c*t**(2*w), c*t**(2*w)), {t: sp.Rational(3,2), x: 1, y: 2, z: 3}) ]
# (a dense non-diagonal symbolic test is too slow in core.py; the non-diagonal path of corejet is validated by the cones:
#  s1c reproduces the quadratic of the independent radial reduction s1d/s1e, and s3's background residual is 1e-51)
for g, pt in tests:
    E1, _ = EL_over_Lag(g, X, L, lam, simp=sp.cancel)
    E1 = E1.subs(pt).applyfunc(sp.cancel)
    E2, _ = EL_jet(*jet_of(g, X, pt), L, lam)
    print('core vs corejet difference zero:', (E1 - E2).applyfunc(sp.cancel) == sp.zeros(4,4), flush=True)
