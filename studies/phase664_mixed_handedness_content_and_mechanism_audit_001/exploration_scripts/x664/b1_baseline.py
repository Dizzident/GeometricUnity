# B1: control. Standard massive vector-spinor (Dirac), own pencil analysis.
from vs4d import *
import itertools
M=sp.symbols('M',positive=True)
def g3(m,n,r):
    # antisymmetrised gamma^{mnr}
    tot=zeros(4)
    for perm,sgn in ((( 0,1,2),1),((1,2,0),1),((2,0,1),1),((0,2,1),-1),((2,1,0),-1),((1,0,2),-1)):
        idx=[(m,n,r)[i] for i in perm]; tot+=sgn*g[idx[0]]*g[idx[1]]*g[idx[2]]
    return tot/6
def baseline(Mv,shift=0,sign=-1):
    S=Sys(0); Id=eye(4)
    pl=[eta[m,m]*pup[m] for m in range(4)]
    def f(mu):  # field with redefinition psi_mu -> psi_mu + shift*gamma_mu gamma.psi
        return S.psi(mu,Id)+shift*gl[mu]*S.tr(Id)
    for m in range(4):
        for r in range(4):
            Mid=sum((g3(m,n,r)*pl[n] for n in range(4)),zeros(4))
            W=f(m).H*g[0]*Mid*f(r); S.K+=sign*W
            Mm=(g[m]*g[r]-g[r]*g[m])/2
            S.K+= -sign*Mv*(f(m).H*g[0]*Mm*f(r))
    S.K=S.K.applyfunc(sp.expand)
    assert (S.K-S.K.H).applyfunc(sp.expand)==zeros(16)
    return S
print("== B1 baseline: L = -psibar_mu gamma^{mu nu rho} p_nu psi_rho + M psibar_mu gamma^{mu nu} psi_nu  (sign fixed by H4 on helicity 3/2)")
for shift in (0,R(1,3),-R(2,5)):
    S=baseline(4,shift); B=S.blocks()
    for h,Km in B.items():
        r=analyse(Km,3)
        print(f" shift={shift} hel={h} dim={Km.shape[0]} degE={r['deg']} roots={[(a,str(m2),mu,kd,sg) for a,m2,mu,kd,sg in r['roots']]} healthy={r['healthy']}")
        # on-shell constraints
        for E0 in (5,-5):
            ns=Km.subs({k:3,E:E0}).nullspace()
# symbolic determinant (M,k symbolic)
S=baseline(M); B=S.blocks()
for h,Km in B.items():
    print(" symbolic det hel",h,":",sp.factor(gauss_det(Km)))
# on-shell: gamma-trace and divergence vanish on every root vector (full 16-dim kernel at E=+-5,k=3,M=4)
S=baseline(4); K=S.K
for E0 in (5,-5):
    Kn=K.subs({E:E0,k:3}); ns=Kn.nullspace(); N=Matrix.hstack(*ns)
    tr=S.tr(eye(4)); dv=S.div(eye(4),hat=False).subs({E:E0,k:3})
    print(f" E={E0}: kernel dim={len(ns)} (expect 4 = helicities +-3/2,+-1/2); gamma.psi=0: {(tr*N).applyfunc(sp.simplify)==zeros(4,len(ns))}; p.psi=0: {(dv*N).applyfunc(sp.simplify)==zeros(4,len(ns))}")
# wrong overall sign control
S=baseline(4,0,sign=+1); r=analyse(S.blocks()[R(3,2)],3); print(" control (flipped overall sign): hel 3/2 healthy =",r['healthy'],[x[4] for x in r['roots']])
# massless limit: gauge direction
S=baseline(0); K=S.K
pl=[eta[m,m]*pup[m] for m in range(4)]
ok=True
for s in range(4):
    v=zeros(16,1)
    for m in range(4): v[4*m+s]=pl[m]
    ok&=(K*v).applyfunc(sp.expand)==zeros(16,1)
print(" M=0: K(p)(p_mu eps)=0 for all eps:",ok, "; and at M=4:", end=' ')
S=baseline(4); K=S.K; v=zeros(16,1)
for m in range(4): v[4*m]=pl[m]
print((K*v).applyfunc(sp.expand)==zeros(16,1),"(expected False)")
# free Weyl calibration
S=Sys(1); S.add_real(1,S.ex(0,PL),pslash,S.ex(0,PL)); B=S.blocks()
for h,Km in B.items(): print(" Weyl calibration (+phibar pslash phi, L): hel",h,analyse(Km,3)['roots'])
# chirally split form in hat/trace variables reproduces the baseline? find (a,b,alpha,mu1,mu2)
a,b,al,m1,m2=sp.symbols('a b al m1 m2',real=True)
S2=Sys(0)
for P in (PR,PL):
    S2.vv(a,P,P,pslash)                                  # a psihatbar pslash psihat
    S2.add(b,S2.tr(P),eye(4),S2.div(P))                  # b lambdabar p.psihat + h.c.
    S2.add_real(al,S2.tr(P),pslash,S2.tr(P))             # al lambdabar pslash lambda
S2.vv(m1,PL,PR,eye(4))                                   # m1 psihatbar^L psihat^R + h.c.
S2.add(m2,S2.tr(PL),eye(4),S2.tr(PR))                    # m2 (gamma.psi^L)bar (gamma.psi^R) + h.c.
S=baseline(M)
D=(S2.K-S.K).applyfunc(sp.expand)
eqs=set()
for e in D:
    if e!=0:
        for c in sp.Poly(e,E,k).coeffs(): eqs.add(c)
sol=sp.solve(list(eqs),[a,b,al,m1,m2],dict=True)
print(" baseline in hat/trace words: (a,b,alpha,mu_hat,mu_trace) =",sol)
