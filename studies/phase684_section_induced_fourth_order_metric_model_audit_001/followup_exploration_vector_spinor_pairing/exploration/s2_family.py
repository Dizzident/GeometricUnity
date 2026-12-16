# s2: natural symbol family on (zeta_j, nu), cs=+1, Pslash = gamma^a P_a:
#   E_j  = a1 Pslash zeta_j + a2 gamma_j P.zeta + a3 P_j gamma.zeta + a4 gamma_j Pslash gamma.zeta + b1 P_j nu + b2 gamma_j Pslash nu
#   E_nu = c1 P.zeta + c2 Pslash gamma.zeta + d Pslash nu
# gauge direction zeta_j = P_j eps + x gamma_j Pslash eps, nu = y Pslash eps.  Hand conditions (D = 14):
#   a1(1+2x) + a3(1+xD) + b1 y = 0 ;  -a1 x + a2(1+x) + a4(1+xD) + b2 y = 0 ;  c1(1+x) + c2(1+xD) + d y = 0.
# Exact integer check of the conditions, and of the rank (1920-128 on the locus, 1920 off it).  Recorded member:
#   a = (1,-1,-1,1), b = (1,0), c = (1,0), d = 0.
import numpy as np
from lib import *
D=14
def sym(eta,Pv,a,b,c,d):
    g=gammas(eta,1); gr=[eta[i]*g[i] for i in range(D)]; I=np.eye(128)
    Ps=sum(Pv[i]*gr[i] for i in range(D)); Pup=eta*Pv
    S=np.zeros((1920,1920),dtype=complex)
    for j in range(D):
        for k in range(D):
            blk=a[1]*g[j]*Pup[k]+a[2]*Pv[j]*gr[k]+a[3]*g[j]@Ps@gr[k]
            if j==k: blk=blk+a[0]*Ps
            S[j*128:(j+1)*128,k*128:(k+1)*128]=blk
        S[j*128:(j+1)*128,1792:]=b[0]*Pv[j]*I+b[1]*g[j]@Ps
        S[1792:,j*128:(j+1)*128]=c[0]*Pup[j]*I+c[1]*Ps@gr[j]
    S[1792:,1792:]=d*Ps
    return S,g,Ps
def gauge(eta,Pv,g,Ps,x,y):
    V=np.zeros((1920,128),dtype=complex)
    for j in range(D): V[j*128:(j+1)*128]=Pv[j]*np.eye(128)+x*g[j]@Ps
    V[1792:]=y*Ps; return V
rng=np.random.default_rng(2)
for name,eta in (('(13,1)',np.array([1]*13+[-1])),('(7,7)',np.array([1,-1,-1,-1,-1,-1,-1,1,1,1,1,1,1,-1]))):
    Pv=rng.integers(-3,4,size=D)
    # recorded member reproduces s1's matrix?
    S,g,Ps=sym(eta,Pv,(1,-1,-1,1),(1,0),(1,0),0)
    from s1_symbol import build
    S1,_=build(eta,1,Pv); print(name,"recorded member in this parametrisation equals the Phase673 symbol:",abs(S-S1).max()==0)
    for trial in range(3):
        x=int(rng.integers(-2,3)); y=1
        a1,a2,a3,a4,c1,c2=[int(v) for v in rng.integers(-3,4,size=6)]
        b1=-(a1*(1+2*x)+a3*(1+x*D)); b2=a1*x-a2*(1+x)-a4*(1+x*D); d=-(c1*(1+x)+c2*(1+x*D))
        S,g,Ps=sym(eta,Pv,(a1,a2,a3,a4),(b1,b2),(c1,c2),d); V=gauge(eta,Pv,g,Ps,x,y)
        res=abs(S@V).max(); r=rank_mod(tomod(S)) if trial==0 else None
        S,g,Ps=sym(eta,Pv,(a1,a2,a3,a4),(b1,b2+1,),(c1,c2),d); roff=rank_mod(tomod(S)) if trial==0 else None
        print(f"  x={x} y={y} a={(a1,a2,a3,a4)} b={(b1,b2)} c={(c1,c2)} d={d}: |S V|={res:.0f} rank on locus={r} rank with b2+1={roff}")
print("recorded member: conditions give y = 12x, 12x = 0, then c1 = 1 != 0: no gauge direction of this type (and s1: symbol invertible).")
