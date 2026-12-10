# Sign-sum rule [recalled, standard for Hermitian pencils K=A E+B with real semisimple roots]: (#positive-type roots)-(#negative-type) = signature(A).
# Health therefore REQUIRES A = dK/dE positive semidefinite with rank = number of roots, in each helicity block and each chirality sector.
from d4_c1c2 import *
def inertia(Mx):
    # Hermitian => real-rooted characteristic polynomial => Descartes' rule of signs is exact (with multiplicity)
    lam=sp.Symbol('lambda'); cp=sp.Poly(Mx.charpoly(lam).as_expr(),lam,domain='QQ'); co=cp.all_coeffs()
    z=0
    while co and co[-1]==0: co.pop(); z+=1
    nzc=[c for c in co if c!=0]; pos=sum(1 for a,b in zip(nzc,nzc[1:]) if a*b<0)
    return (pos,len(co)-1-pos,z)
def Ablock(S,h=R(1,2)):
    Km=S.blocks()[h]; return Km.diff(E)
def sector(buildf):
    S=Sys(2); buildf(S); return S
aL,bL,alL=sp.symbols('aL bL alL',real=True)
print("== L sector alone (traceless zeta+: psihat', lambda'), hel 1/2, E-coefficient matrix A_L")
def Lsec(S,a,b,al):
    lp=S.tr(PL); S.vv(a,PL,PL,pslash); S.add(b,lp,eye(4),S.div(PL)); S.add_real(al,lp,pslash,lp)
S=Sys(0); Lsec(S,-1,bL,alL); A=Ablock(S); print("  A_L =",A.applyfunc(sp.factor)," det =",sp.factor(A.det()),"  charpoly:",sp.factor(A.charpoly().as_expr()))
for nm,(b,al) in (("14D shift-invariant word (b=-1/2, alpha=9/40)",(-R(1,2),R(9,40))),("gauge-type (b=1/2, alpha=-3/8)",(R(1,2),-R(3,8))),("tuned alL=bL/2+1/24, bL=-1/2",(-R(1,2),-R(5,24)))):
    S=Sys(0); Lsec(S,-1,b,al); print(f"  {nm}: inertia (+,-,0) of A_L = {inertia(Ablock(S))}")
print("== R sector alone, 14D-covariant family (c1=-1,c2,c4 ; nu: n1,n2,n3): inertia of A_R on a grid; health needs no negative eigenvalue")
c2,c4,n2,n3=sp.symbols('c2 c4 n2 n3',real=True)
def Rsec(S,c2,c4,n1,n2,n3):
    chi=S.ex(0,PL); nu=S.ex(1,PL); lam=S.tr(PR); tau=lam+chi
    w1(S,-1,PR,chi)
    if c2!=0: S.add(c2,tau,eye(4),pdot(S,PR))
    if c4!=0: S.add_real(c4,tau,pslash,tau)
    if n1!=0: S.add_real(n1,nu,pslash,nu)
    if n2!=0: S.add(n2,nu,eye(4),pdot(S,PR))
    if n3!=0: S.add(n3,nu,pslash,tau)
S=Sys(2); Rsec(S,c2,c4,0,0,0); A=Ablock(S); print("  A_R (no nu) dim",A.shape," det =",sp.factor(A.det()))
cp=sp.Poly(A.charpoly().as_expr(),sp.Symbol('lambda')); print("  charpoly coefficients:",[sp.factor(c) for c in cp.all_coeffs()])
neg=0;tot=0;good=[]
import itertools
vals=[-3,-1,-R(1,2),-R(1,12),0,R(1,7),R(1,2),1,3]
for c2v,c4v in itertools.product(vals,vals):
    S=Sys(2); Rsec(S,c2v,c4v,0,0,0); i=inertia(Ablock(S)); tot+=1
    if i[1]==0: good.append((c2v,c4v,i))
print(f"  grid {tot} points; points with NO negative eigenvalue of A_R: {good}")
