from vs4d import *
def build(aR,bR,AR,aL,bL,alL,mu1,m,nextra=2,traceL=True):
    """fields Psi_mu ; extras L Weyl. Phi=(lambda=gamma.psi^R, extra0, extra1,...).
    R kinetic: aR psihat^R-bar pslash psihat^R + sum_I (bR_I Phi_I-bar p.psihat^R + h.c.) + A_IJ Phi_I-bar pslash Phi_J
    L kinetic: aL, bL (lambda'-bar p.psihat^L + h.c.), alL lambda'-bar pslash lambda'   [lambda'=gamma.psi^L, R-type]
    mass: mu1 psihat^L-bar psihat^R + sum_I m_I lambda'-bar Phi_I + h.c.
    traceL=False: psi^L constrained gamma-traceless (lambda' absent)."""
    S=Sys(nextra); n=nextra+1
    Phi=[S.tr(PR)]+[S.ex(i,PL) for i in range(nextra)]
    S.vv(aR,PR,PR,pslash)
    for i in range(n):
        if bR[i]!=0: S.add(bR[i],Phi[i],eye(4),S.div(PR))
        for j in range(i,n):
            if AR[i,j]==0: continue
            if i==j: S.add_real(AR[i,i],Phi[i],pslash,Phi[i])
            else: S.add(AR[i,j],Phi[i],pslash,Phi[j])
    S.vv(aL,PL,PL,pslash)
    if traceL:
        lp=S.tr(PL)
        if bL!=0: S.add(bL,lp,eye(4),S.div(PL))
        if alL!=0: S.add_real(alL,lp,pslash,lp)
        for i in range(n):
            if m[i]!=0: S.add(m[i],lp,eye(4),Phi[i])
    S.vv(mu1,PL,PR,eye(4))
    return S
def content(S,kval=3):
    B=S.blocks(); out={}; healthy=True; regular=True
    massive=0; massless=0; other=0; desc=[]
    for h,Km in B.items():
        r=analyse(Km,kval); healthy&=r['healthy']; regular&=r['regular']
        desc.append((str(h),Km.shape[0],r['deg'],[(a,str(m2),mu,kd,sg) for a,m2,mu,kd,sg in r['roots']]))
        for a,m2,mu,kd,sg in r['roots']:
            if m2 is None: other+=mu
            elif m2==0: massless+=mu
            else: massive+=mu
    return dict(healthy=healthy,regular=regular,massive=massive,massless=massless,other=other,desc=desc,dim=S.dimtot)
def transform(G,b_new,A_new,m_new):
    """Phi_raw = G Phi_new  => b_raw = G^-dagger b_new, A_raw = G^-dagger A_new G^-1, m_raw = m_new G^-1"""
    Gi=G.inv()
    return (Gi.H*b_new), (Gi.H*A_new*Gi), (m_new*Gi)
