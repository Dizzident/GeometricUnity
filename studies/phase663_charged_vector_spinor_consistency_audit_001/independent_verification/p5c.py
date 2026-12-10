import sympy as sp, sys
from sympy import Matrix, I, Rational as R, zeros, eye
from p5 import build, E, eta, gl, g
from p5b import analyse
s=-1
c1,c2,w,mu_,M,x,x2,y,y2=sp.symbols('c1 c2 w mu M x x2 y y2')
pp=sp.symbols('p0:4',real=True)
K=build(list(pp),s,c1,c2,True,w,mu_,M)
ppl=[eta[m,m]*pp[m] for m in range(4)]
pslash=sum((g[m]*ppl[m] for m in range(4)),zeros(4))
eqs=[]
for comp in range(4):
    eps=zeros(4,1); eps[comp]=1; d=zeros(20,1)
    for m in range(4): d[4*m:4*m+4,0]=ppl[m]*eps+x*gl[m]*eps+x2*gl[m]*pslash*eps
    d[16:20,0]=y*eps+y2*pslash*eps
    for e_ in (K*d): eqs+=sp.Poly(sp.expand(e_),*pp).coeffs()
eqs=[e for e in set(sp.factor(e) for e in eqs) if e!=0]
print(len(eqs),"equations:"); 
for e in eqs: print("   ",e)
sols=sp.solve(eqs,[c2,mu_,M,x,x2,y,y2,w],dict=True)
print("solutions (solving for c2,mu,M,x,x2,y,y2,w; c1 free):")
for so in sols: print("   ",so)
sys.stdout.flush()
k=R(3,4); p_mov=[E,0,0,k]
for so in sols:
    if so.get(y,1)==0 and so.get(y2,1)==0: continue
    for c1v in (1,R(1,2),-1):
        free=[sy for sy in (c2,mu_,M,w) if sy not in so]
        num={kk:sp.simplify(v.subs({c1:c1v}).subs({f:1 for f in free})) for kk,v in so.items()}
        for f in free: num[f]=1
        if not all(sp.im(v)==0 for v in num.values()): print("   complex branch at c1=%s: %s"%(c1v,num)); continue
        vals=[num.get(c2,0),num.get(w,0),num.get(mu_,0),num.get(M,0)]
        if not all(v.is_rational for v in vals): 
            print("   irrational branch at c1=%s: %s"%(c1v,num)); continue
        analyse(build(p_mov,s,c1v,vals[0],True,vals[1],vals[2],vals[3]),"gauge locus c1=%s c2=%s w=%s mu=%s M=%s"%(c1v,vals[0],vals[1],vals[2],vals[3]),True)
        analyse(build(p_mov,s,0,0,True,vals[1],0,0),"   its massless limit (kinetic part only)",True)
