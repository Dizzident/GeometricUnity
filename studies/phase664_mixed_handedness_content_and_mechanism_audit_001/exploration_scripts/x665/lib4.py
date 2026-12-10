# x665 4D helpers on top of x664's exploratory library (read-only import).
import sys; sys.path.insert(0,'/tmp/claude-1000/s/072839315055/scratchpad/x664')
from vs4d import *
import itertools
def asym3(m,n,r):
    tot=zeros(4)
    for perm,sg in (((m,n,r),1),((n,r,m),1),((r,m,n),1),((n,m,r),-1),((m,r,n),-1),((r,n,m),-1)):
        tot+=sg*g[perm[0]]*g[perm[1]]*g[perm[2]]
    return tot/6
pl=[eta[m,m]*pup[m] for m in range(4)]
M3={(m,r):sum((pl[n]*asym3(m,n,r) for n in range(4)),zeros(4)) for m in range(4) for r in range(4)}   # gamma^{m n r} p_n
M2=[sum((pl[n]*(g[m]*g[n]-g[n]*g[m])/2 for n in range(4)),zeros(4)) for m in range(4)]               # gamma^{m n} p_n
def rs14(S,c,P,X):
    """c * 14D Rarita-Schwinger word reduced to base momentum, 16-sector:
       psibar_m g^{mnr} p_n psi_r + (psibar_m g^{mn} p_n X + h.c.) + (9/10) Xbar pslash X ; X = internal Gamma-trace (None: absent)."""
    W=zeros(S.n)
    for m in range(4):
        for r in range(4):
            W+=S.psi(m,P).H*g[0]*M3[(m,r)]*S.psi(r,P)
    assert (W-W.H).applyfunc(sp.expand)==zeros(S.n); S.K+=c*W
    if X is not None:
        for m in range(4): S.add(c,S.psi(m,P),M2[m],X)
        S.add_real(c*R(9,10),X,pslash,X)
def w1(S,c,P,X):
    """c * [zeta_a pslash zeta^a] reduced: raw psibar_m pslash psi^m  - (1/10) Xbar pslash X"""
    S.vv(c,P,P,pslash,hat=False)
    if X is not None: S.add_real(-c*R(1,10),X,pslash,X)
def pdot(S,P): return S.div(P,hat=False)
def content(S,kval=3):
    B=S.blocks(); healthy=True; regular=True; massive=massless=other=0; desc=[]
    for h,Km in B.items():
        r=analyse(Km,kval); healthy&=r['healthy']; regular&=r['regular']
        desc.append((str(h),Km.shape[0],r['deg'],[(a,str(m2),mu,kd,sg) for a,m2,mu,kd,sg in r['roots']]))
        for a,m2,mu,kd,sg in r['roots']:
            if m2 is None: other+=mu
            elif m2==0: massless+=mu
            else: massive+=mu
    return dict(healthy=healthy,regular=regular,massive=massive,massless=massless,other=other,desc=desc,dim=S.dimtot)
def show(tag,S,kval=3,verbose=True):
    c=content(S,kval)
    print(f" {tag}: regular={c['regular']} healthy={c['healthy']} massive={c['massive']} massless={c['massless']} other={c['other']} comps={c['dim']}")
    if verbose:
        for d in c['desc']: print("      hel",d[0],"dim",d[1],"deg",d[2],"roots",d[3])
    return c
def gauge_rank(S,kval=3,Eval=7):
    """generic rank deficiency of the full reduced pencil at a generic off-shell point"""
    K=S.reduce().subs({E:Eval,k:kval}); return K.shape[0]-K.rank()
