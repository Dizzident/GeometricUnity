"""x679 jet.py: exact Ricci tensor of the tautological metric on Y = Met(X^4), X of constant curvature K,
at the point (x=0, g = s*eta), from the exact 2-jet of the metric there.
  g_tot = g(dx,dx) + L*G_lam(Dg,Dg),  G_lam(h,k)=tr(g^-1 h g^-1 k) - lam tr(g^-1 h) tr(g^-1 k),
  (Dg)_{mn} = dg_{mn} - (Gam^r_{sm} g_{rn} + Gam^r_{sn} g_{mr}) dx^s,  Gam = Levi-Civita of the FIXED metric gimel.
Charts (both exact to the order needed: Gam is odd in x, so 1-jet of Gam = 2-jet):
  chart 1 (conformally flat): Gam^r_{sm} = -(K/2)(d^r_s x_m + d^r_m x_s - eta_{sm} x^r)
  chart 2 (embedding coords): Gam^r_{sm} = K x^r eta_{sm}
Coordinates: x^0..x^3, y_{ij} (i<=j), g = s*eta + y.
Works over any sympy domain (QQ or a fraction field)."""
import itertools, sys, time
import numpy as np
from sympy import QQ, symbols
from sympy.polys.rings import ring

n=4
pairs=[(i,j) for i in range(n) for j in range(i,n)]
N=n+len(pairs)

def build(dom,s,K,L,lam,eta,chart,extra=None):
    names=['x%d'%i for i in range(n)]+['y%d%d'%p for p in pairs]
    Rg,*gens=ring(names,dom)
    X=gens[:n]; Yv=gens[n:]
    def trunc(p,d=2):
        return Rg.from_dict({m:c for m,c in p.items() if sum(m)<=d})
    def mul(a,b,d=2): return trunc(a*b,d)
    one=Rg(1); zero=Rg(0)
    def mmul(A,B):
        return [[trunc(sum((A[i][k]*B[k][j] for k in range(n)),zero)) for j in range(n)] for i in range(n)]
    y=[[zero]*n for _ in range(n)]
    for (i,j),v in zip(pairs,Yv): y[i][j]=v; y[j][i]=v
    dg=list(s) if isinstance(s,(list,tuple)) else [s*eta[i] for i in range(n)]
    g=[[ (dg[i] if i==j else 0)*one + y[i][j] for j in range(n)] for i in range(n)]
    ei=[[ (one*(dom(1)/dg[i]) if i==j else zero) for j in range(n)] for i in range(n)]  # g0^-1
    a=mmul(ei,y)                      # (s eta)^-1 y
    a2=mmul(a,a)
    # g^-1 = (1 - a + a^2) (s eta)^-1
    ginv=mmul([[ (one if i==j else zero)-a[i][j]+a2[i][j] for j in range(n)] for i in range(n)],ei)
    xl=[eta[m]*X[m] for m in range(n)]
    def Gam(r,sg,m):
        if chart==1:
            t=zero
            if r==sg: t=t+xl[m]
            if r==m: t=t+xl[sg]
            if sg==m: t=t-eta[sg]*X[r]
            return t*(-K/2)
        else:
            return X[r]*(K*eta[sg]) if sg==m else zero
    # M_A = g^-1 (Dg)_A as n x n matrices of truncated polynomials
    M=[]
    for sg in range(n):
        G=[[Gam(r,sg,m) for m in range(n)] for r in range(n)]     # G[r][m]
        Gg=[[trunc(sum((G[r][m]*g[r][nn] for r in range(n)),zero)) for nn in range(n)] for m in range(n)]
        D=[[-(Gg[m][nn]+Gg[nn][m]) for nn in range(n)] for m in range(n)]
        M.append(mmul(ginv,D))
    for (i,j) in pairs:
        E=[[zero]*n for _ in range(n)]
        E[i][j]=one; E[j][i]=one
        M.append(mmul(ginv,E))
    def tr(A): return sum((A[i][i] for i in range(n)),zero)
    def trprod(A,B): return trunc(sum((A[i][k]*B[k][i] for i in range(n) for k in range(n)),zero))
    trM=[tr(m_) for m_ in M]
    gt=[[None]*N for _ in range(N)]
    for A in range(N):
        for B in range(A,N):
            v=(trprod(M[A],M[B])-lam*mul(trM[A],trM[B]))*L
            if A<n and B<n: v=v+g[A][B]
            gt[A][B]=v; gt[B][A]=v
    return dict(Rg=Rg,gens=gens,gt=gt,g=g,ginv=ginv,trunc=trunc,X=X,Yv=Yv,dom=dom)

def jets(Rg,gens,p):
    """value, gradient, hessian of polynomial p at 0 (domain elements)"""
    dom=Rg.domain
    v=dom.zero; g1=[dom.zero]*N; g2=[[dom.zero]*N for _ in range(N)]
    for m,c in p.items():
        d=sum(m)
        if d==0: v=c
        elif d==1: g1[m.index(1)]=c
        elif d==2:
            idx=[i for i,e in enumerate(m) if e>0]
            if len(idx)==1: g2[idx[0]][idx[0]]=2*c
            else: g2[idx[0]][idx[1]]=c; g2[idx[1]][idx[0]]=c
    return v,g1,g2

def invert(dom,G):
    from sympy.polys.matrices import DomainMatrix
    Dm=DomainMatrix([[dom.convert(x) for x in row] for row in G],(N,N),dom)
    return Dm.inv().to_list()

def curvature(B,full=False):
    Rg=B['Rg'];gens=B['gens'];dom=B['dom'];gt=B['gt']
    g0=np.empty((N,N),dtype=object);d1=np.empty((N,N,N),dtype=object);d2=np.empty((N,N,N,N),dtype=object)
    for A in range(N):
        for Bq in range(N):
            v,a,b=jets(Rg,gens,gt[A][Bq])
            g0[A,Bq]=v
            for C in range(N):
                d1[A,Bq,C]=a[C]
                for D in range(N): d2[A,Bq,C,D]=b[C][D]
    gi=np.array(invert(dom,g0.tolist()),dtype=object)
    half=dom(1)/2
    # Gl[D,B,C] = Gamma_{D,BC};  dGl[D,B,C,E] = d_E Gamma_{D,BC}
    Gl=(d1.transpose(0,2,1)+d1-d1.transpose(2,0,1))*half          # d_B g_DC + d_C g_DB - d_D g_BC
    # careful with index placement: d1[A,B,C] = d_C g_AB
    Gl=np.empty((N,N,N),dtype=object);dGl=np.empty((N,N,N,N),dtype=object)
    for D in range(N):
        for Bq in range(N):
            for C in range(N):
                Gl[D,Bq,C]=half*(d1[D,C,Bq]+d1[D,Bq,C]-d1[Bq,C,D])
                for E in range(N):
                    dGl[D,Bq,C,E]=half*(d2[D,C,Bq,E]+d2[D,Bq,C,E]-d2[Bq,C,D,E])
    Gu=np.tensordot(gi,Gl,axes=(1,0))                              # Gu[A,B,C]=Gamma^A_BC
    # d_E Gamma^A_BC = gi[A,D] dGl[D,B,C,E] - gi[A,P] d1[P,Q,E] Gu[Q,B,C]
    dgi_G=np.tensordot(gi,d1,axes=(1,0))                           # [A,Q,E] = gi[A,P] d_E g_PQ
    dGu=np.tensordot(gi,dGl,axes=(1,0))                            # [A,B,C,E]
    corr=np.einsum('aqe,qbc->abce',dgi_G,Gu) if False else None
    corr=np.empty((N,N,N,N),dtype=object)
    for A in range(N):
        for E in range(N):
            vec=dgi_G[A,:,E]
            corr[A,:,:,E]=np.tensordot(vec,Gu,axes=(0,0))
    dGu=dGu-corr
    # Riem^A_{BCD} = d_C Gam^A_DB - d_D Gam^A_CB + Gam^A_CE Gam^E_DB - Gam^A_DE Gam^E_CB
    GG=np.tensordot(Gu,Gu,axes=(2,0))                              # [A,C,D,B] = Gam^A_CE Gam^E_DB
    Riem=np.empty((N,N,N,N),dtype=object)
    for A in range(N):
        for Bq in range(N):
            for C in range(N):
                for D in range(N):
                    Riem[A,Bq,C,D]=dGu[A,D,Bq,C]-dGu[A,C,Bq,D]+GG[A,C,D,Bq]-GG[A,D,C,Bq]
    Ric=np.empty((N,N),dtype=object)
    for Bq in range(N):
        for D in range(N):
            Ric[Bq,D]=sum(Riem[A,Bq,A,D] for A in range(N))
    RicUp=gi.dot(Ric)
    return dict(g0=g0,gi=gi,Ric=Ric,RicUp=RicUp,Riem=Riem,Gu=Gu,dGu=dGu)

def blocks(dom,cv,eta):
    """decompose Ric^A_B; returns (cH, c9, c1, ok)"""
    R=cv['RicUp'];z=dom.zero
    ok=True
    cH=R[0,0]
    for A in range(n):
        for Bq in range(N):
            if A==Bq: ok&=(R[A,Bq]==cH)
            else: ok&=(R[A,Bq]==z and R[Bq,A]==z)
    # vertical: endomorphism on symmetric y (coords y_ij, i<=j). trace vector: y = eta (ie y_ii = eta_i)
    V=R[n:,n:]
    # off-diagonal direction y_01: should be eigenvector with c9
    c9=V[pairs.index((0,1)),pairs.index((0,1))]
    tv=[dom(eta[i]) if i==j else z for (i,j) in pairs]
    Vt=[sum((V[a,b]*tv[b] for b in range(len(pairs))),z) for a in range(len(pairs))]
    k=pairs.index((0,0))
    c1=Vt[k]/tv[k]
    ok&=all(Vt[a]==c1*tv[a] for a in range(len(pairs)))
    # traceless vectors
    for (i,j) in pairs:
        v=[z]*len(pairs)
        if i!=j: v[pairs.index((i,j))]=dom.one
        else:
            if i==0: continue
            v[pairs.index((0,0))]=dom(eta[0]); v[pairs.index((i,i))]=-dom(eta[i])
        Vv=[sum((V[a,b]*v[b] for b in range(len(pairs))),z) for a in range(len(pairs))]
        ok&=all(Vv[a]==c9*v[a] for a in range(len(pairs)))
    return cH,c9,c1,ok
