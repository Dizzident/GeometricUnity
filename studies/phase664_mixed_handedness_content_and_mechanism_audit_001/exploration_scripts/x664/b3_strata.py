# T4c: exact health sampling on the determinantal solution locus of every stratum of the normal form.
from b3_lib import *
import random
random.seed(5)
aR_,aL_,b2,mu,x,y=sp.symbols('alpha_R alpha_L b2 mu x y',real=True)
def q(lo,hi,den=2):
    while True:
        v=R(random.randint(lo*den,hi*den),den)
        if v!=0: return v
for (bR,bL,a2,tag) in ((1,1,1,"generic"),(0,1,1,"b_R=0"),(1,0,1,"b_L=0"),(1,1,-1,"alpha2=-1"),(0,1,-1,"b_R=0,alpha2=-1"),(1,0,-1,"b_L=0,alpha2=-1")):
    S=build(-1,Matrix([bR,b2]),sp.diag(aR_,a2),-1,bL,aL_,mu,Matrix([[x+I*y,0]]),nextra=1)
    Km=S.blocks()[R(1,2)]; dd=gauss_det(Km)
    Q,rem=sp.div(sp.Poly(dd,E),sp.Poly(sp.expand((E+k)*(E**2-k**2-mu**2)),E)); assert rem.is_zero
    Qu=sp.Poly(sp.expand(Q.as_expr().subs(E,sp.sqrt(sp.Symbol('u',positive=True)+k**2))),sp.Symbol('u',positive=True))
    cc=[sp.factor(c) for c in Qu.all_coeffs()]
    print(f"== stratum {tag}: Q(u)= c u^2 - d u + e with u=E^2-k^2:\n     c = {cc[0]}\n    -d = {cc[1]}\n     e = {cc[2]}")
    nt=n=0
    for t in range(8):
        vals={b2:(0 if t<2 else q(-2,2)),mu:q(-3,3),x:q(-5,5),y:(0 if t%2 else q(-2,2))}
        sols=sp.solve([cc[0].subs(vals),cc[1].subs(vals)],[aR_,aL_],dict=True)
        for s in sols:
            if not all(v.is_Rational for v in s.values()) or len(s)<2: continue
            Sn=build(-1,Matrix([bR,vals[b2]]),sp.diag(s[aR_],a2),-1,bL,s[aL_],vals[mu],Matrix([[vals[x]+I*vals[y],0]]),nextra=1)
            c=content(Sn); tg=bool(c['healthy'] and c['massive']==8 and c['massless']==2 and c['other']==0); n+=1; nt+=tg
            if not tg: print("    FAIL at",s,vals,"healthy=",c['healthy'],[d[3] for d in c['desc'] if d[0]=='1/2'])
    print(f"    determinantal-locus sample points meeting the target: {nt}/{n}")
print("== T5 extra: minimal set, hyperbolic stratum (nu without own kinetic term, mixed with lambda)")
al=sp.Symbol('al',real=True)
S=build(-1,Matrix([1,0]),Matrix([[al,1],[1,0]]),-1,0,0,mu,Matrix([[0,0]]),nextra=1,traceL=False)
print("   det hel 1/2:",sp.factor(gauss_det(S.blocks()[R(1,2)])))
S=build(-1,Matrix([1,b2]),Matrix([[al,0],[0,1]]),-1,0,0,mu,Matrix([[0,0]]),nextra=1,traceL=False)
print("   (check: with nu having b_nu=b2 and kinetic 1, no redefinition used) det hel 1/2:",sp.factor(gauss_det(S.blocks()[R(1,2)])))
