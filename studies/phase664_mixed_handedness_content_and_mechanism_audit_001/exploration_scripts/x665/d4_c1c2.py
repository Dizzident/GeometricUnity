from lib4 import *
import time
c2,c4,n1,n2,n3,mu,bL,alL=sp.symbols('c2 c4 n1 n2 n3 mu bL alL',real=True)
def mass832(S,mu1,kap,chi):
    lam=S.tr(PR); lp=S.tr(PL)
    S.vv(mu1,PL,PR,eye(4)); S.add(mu1*kap*R(1,4),lp,eye(4),lam); S.add(-mu1*kap*R(1,10),lp,eye(4),chi)
def M1(c2,c4,n1,n2,n3,mu,kap,c1=-1):
    S=Sys(2); chi=S.ex(0,PL); nu=S.ex(1,PL); lam=S.tr(PR); tau=lam+chi; lp=S.tr(PL)
    w1(S,c1,PR,chi)
    if c2!=0: S.add(c2,tau,eye(4),pdot(S,PR))
    if c4!=0: S.add_real(c4,tau,pslash,tau)
    S.add_real(n1,nu,pslash,nu)
    if n2!=0: S.add(n2,nu,eye(4),pdot(S,PR))
    if n3!=0: S.add(n3,nu,pslash,tau)
    w1(S,-1,PL,-lp)                      # unique shift-invariant 14D word on traceless zeta+ (chi' = -lambda')
    mass832(S,mu,kap,chi); return S
def M2(n1,n2,mu,kap,Lkin,cR=-1):
    S=Sys(2); chi=S.ex(0,PL); nu=S.ex(1,PL); lam=S.tr(PR); tau=lam+chi; lp=S.tr(PL)
    rs14(S,cR,PR,chi)
    S.add_real(n1,nu,pslash,nu)
    if n2!=0: S.add(n2,nu,eye(4),pdot(S,PR)); S.add(-n2,nu,pslash,tau)     # gauge-invariant word nu (p.zeta - pslash Gamma.zeta)
    if Lkin=='14D': w1(S,-1,PL,-lp)
    else:
        aL_,bL_,alL_=Lkin; S.vv(aL_,PL,PL,pslash); S.add(bL_,lp,eye(4),S.div(PL)); S.add_real(alL_,lp,pslash,lp)
    mass832(S,mu,kap,chi); return S
def dets(tag,S):
    t=time.time(); B=S.blocks()
    for h in (R(3,2),R(1,2)):
        Km=B[h]; dd=sp.factor(gauss_det(Km)); 
        print(f" {tag} hel {h}: dim {Km.shape[0]} absent {getattr(S,'absent',0)}; det = {dd}   [{time.time()-t:.0f}s]")
    return B
if __name__=="__main__":
    for kap in (1,-1):
        print(f"== C1(ii): 14D-covariant family with trace-shift on zeta+ ; kap={kap}; nu decoupled (n1=1,n2=n3=0)")
        dets("M1",M1(c2,c4,1,0,0,mu,kap))
    for kap in (1,-1):
        print(f"== C2: zeta- kinetic = reduced 14D Rarita-Schwinger (first-order Stueckelberg requirement), zeta+ traceless with general 4D kinetic (-1,bL,alL); kap={kap}")
        dets("M2 n2=0",M2(1,0,mu,kap,(-1,bL,alL)))
    print("== C2 with the gauge-invariant nu coupling switched on (n2 symbolic), kap=1")
    dets("M2 n2",M2(1,n2,mu,1,(-1,bL,alL)))
