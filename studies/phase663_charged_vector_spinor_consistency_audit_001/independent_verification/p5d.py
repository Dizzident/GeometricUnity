import sympy as sp
from sympy import Rational as R
from p5 import build, E
from p5b import analyse
s=-1; k=R(3,4); p=[E,0,0,k]
for c1v,yv in ((1,1),(R(1,2),1),(-1,2)):
    mu=-3*R(c1v)**2/(2*yv); w=3*R(c1v)**2/(2*yv**2); M=-3*R(c1v)**3/yv**2
    analyse(build(p,s,c1v,0,True,w,mu,M),"GAUGE LOCUS c1=%s w=%s mu=%s M=%s"%(c1v,w,mu,M),True)
    analyse(build([E,0,0,0],s,c1v,0,True,w,mu,M),"   same, rest frame",True)
    analyse(build(p,s,0,0,True,w,0,0),"   kinetic part only (massless member)",True)
    # detune: mixing off the locus
    analyse(build(p,s,c1v,0,True,w,mu*R(1,2),M),"   detuned mixing mu/2",True)
    analyse(build(p,s,c1v,0,True,w,mu,M*R(1,2)),"   detuned M/2",True)
# interpolation attempts between hard-mass+spectator (mu=0) and gauge locus: scan mu at c2=0,w=1,c1=1 for several M
print("== c2=0, c1=1, w=1: scan in (mu, M): which points are healthy?")
import itertools
for mu in (0,R(1,2),1,R(3,2)):
    for M in (0,R(1,2),-2,2):
        ok,tot=analyse(build(p,s,1,0,True,1,mu,M),"mu=%s M=%s"%(mu,M),True)
