# B3: the proposal family. Raw variables Phi=(lambda, chi, nu); 14D-selected mass covector m = mu1*kap*(1/4,-1/10,0).
from b3_lib import *
import random, sys
random.seed(664)
Mv=4; kap=1
def qr(lo=-3,hi=3,den=4):
    while True:
        x=R(random.randint(lo*den,hi*den),den)
        if x!=0: return x
def target(content_dict):   # required content: massive Dirac spin-3/2 (8 roots: 4 helicity blocks x 2) + 2 massless L Weyl (4 roots)
    c=content_dict
    return c['healthy'] and c['massive']==8 and c['massless']==4 and c['other']==0
def solution(wtau,wnu,shiftvec=None,Gextra=None):
    # new basis (sigma, tau, nu): standard massive vector-spinor on (psihat, sigma | psihat', lambda') + free tau, nu
    b_new=Matrix([R(1,2),0,0]); A_new=sp.diag(-R(3,8),wtau,wnu); m_new=Matrix([[R(3,4)*Mv,0,0]])
    w=Matrix([-3/sp.Integer(kap),0,0])
    if shiftvec is not None: w=w+shiftvec        # shiftvec in span{(4,10,0),(0,0,1)}
    G=Matrix.hstack(w,Matrix([4,10,0]),Matrix([0,0,1]))
    if Gextra is not None: G=G*Gextra            # Gextra acts on new basis (block: 1 + GL2 on (tau,nu))
    b,A,m=transform(G,b_new,A_new,m_new)
    return b,A,m
print("== T1 constructed solutions (raw variables lambda, chi, nu)")
b,A,m=solution(1,1)
print(" raw b_R =",list(b)," raw A_R =",A.tolist()," raw m =",list(m)," [14D form mu1*kap*(1/4,-1/10,0) with mu1=-M:",list(m)==[-Mv*kap*R(1,4),Mv*kap*R(1,10),0],"]")
S=build(-1,b,A,-1,R(1,2),-R(3,8),-Mv,m); c=content(S)
print(" content:",{x:c[x] for x in ('healthy','massive','massless','other','dim')}); 
for d in c['desc']: print("   ",d)
print(" TARGET MET:",target(c))
# kernel vectors of the massless roots: are they the tau direction (lambda:chi = 4:10) and nu ?
K=S.reduce()
for E0 in (3,-3):
    ns=K.subs({E:E0,k:3}).nullspace(); N=Matrix.hstack(*ns)
    lam=(S.tr(PR).extract(list(range(4)),S.keep)*N); chi=(S.ex(0,PL).extract(list(range(4)),S.keep)*N)
    hat=[(S.hat(mu,PR).extract(list(range(4)),S.keep)*N) for mu in range(4)]
    hatL=[(S.psi(mu,PL).extract(list(range(4)),S.keep)*N) for mu in range(4)]
    print(f" E={E0}: massless kernel dim {len(ns)}; 10*lambda-4*chi=0: {(10*lam-4*chi).applyfunc(sp.simplify)==zeros(4,len(ns))}; psihat^R=0: {all(h.applyfunc(sp.simplify)==zeros(4,len(ns)) for h in hat)}; psi^L=0: {all(h.applyfunc(sp.simplify)==zeros(4,len(ns)) for h in hatL)}")
ok=0;tot=0
for t in range(6):
    sh=qr()*Matrix([4,10,0])+qr()*Matrix([0,0,1])
    Ge=sp.diag(1,Matrix([[qr(),qr()],[qr(),qr()]]))
    if Ge.det()==0: continue
    b,A,m=solution(abs(qr()),abs(qr()),sh,Ge)
    assert list(m)==[-Mv*kap*R(1,4),Mv*kap*R(1,10),0]
    c=content(build(-1,b,A,-1,R(1,2),-R(3,8),-Mv,m)); tot+=1; ok+=bool(target(c))
print(f" random members of the constructed family (shifted complement, GL2 on massless pair): {ok}/{tot} meet target")
for kapv in (-1,R(7,3)):
    kap=kapv; b,A,m=solution(1,2); c=content(build(-1,b,A,-1,R(1,2),-R(3,8),-Mv,m)); print(f" other 14D relative mass normalisation kap={kapv}: m={list(m)} target met: {target(c)}")
kap=1
print("== T2 transversal perturbations of a solution (each should FAIL the target)")
b0,A0,m0=solution(1,2,qr()*Matrix([4,10,0])+qr()*Matrix([0,0,1]))
def run(tag,**kw):
    p=dict(aR=-1,bR=b0,AR=A0,aL=-1,bL=R(1,2),alL=-R(3,8),mu1=-Mv,m=m0); p.update(kw)
    c=content(build(**p)); print(f" {tag}: healthy={c['healthy']} regular={c['regular']} massive={c['massive']} massless={c['massless']} other={c['other']} target={target(c)}")
    if '-v' in sys.argv:
        for d in c['desc']: print("     ",d)
    return c
run("unperturbed")
Gi=Matrix.hstack(Matrix([-3,0,0]),Matrix([4,10,0]),Matrix([0,0,1])).inv().H
run("b: add coupling of tau to p.psihat^R",bR=b0+Gi*Matrix([0,R(1,3),0]))
run("b: add coupling of nu to p.psihat^R",bR=b0+Gi*Matrix([0,0,R(1,3)]))
run("A: sigma-sigma kinetic off the R hypersurface",AR=A0+Gi*sp.diag(R(1,5),0,0)*Gi.H)
run("L hypersurface off",alL=-R(3,8)+R(1,5))
run("hat mass rescaled (real mass tuning off)",mu1=-Mv*R(6,5))
run("trace mass phase off (m -> (1+i/3) m)  [breaks 14D relative phase only by a field phase? see note]",m=m0*(1+I/3))
run("kinetic sign of tau flipped",AR=A0-2*Gi*sp.diag(0,1,0)*Gi.H)
run("aR sign flipped",aR=1)
run("A: tau-sigma kinetic mixing added, sigma-sigma entry NOT compensated (first-run expectation 'still met' was WRONG: the invariant condition is on the Schur complement)",AR=A0+Gi*Matrix([[0,R(1,7),0],[R(1,7),0,0],[0,0,0]])*Gi.H)
An=(Gi.inv()*A0*Gi.H.inv()).applyfunc(sp.nsimplify)   # A in the (sigma,tau,nu) basis
mix=R(1,7); An2=An.copy(); An2[0,1]+=mix; An2[1,0]+=mix
AK=An2[1:,1:]; v=An2[0,1:]; An2[0,0]=-R(3,8)+(v*AK.inv()*v.H)[0,0]
run("A: tau-sigma mixing added AND sigma-sigma entry compensated (Schur complement = -3/8): expect target met",AR=Gi*An2*Gi.H)
print("== T3 generic members of the proposal family (random rational kinetic parameters, 14D mass form)")
nh=0;nt=0;N=12
for t in range(N):
    b=Matrix([qr()+I*qr(),qr()+I*qr(),qr()+I*qr()])
    Hm=Matrix(3,3,lambda i,j: qr()+ (I*qr() if i!=j else 0)); A=(Hm+Hm.H)/2
    c=content(build(-1,b,A,-1,qr(),qr(),-Mv,m0)); nh+=bool(c['healthy']); nt+=bool(target(c))
print(f" healthy {nh}/{N}; target met {nt}/{N}")
