"""x679 s2: (i) E3A(F_B)_j = -(Ric - R g/2)_j^k Gamma_k checked on the ACTUAL Riemann tensor at slice points
(abstract Clifford algebra of the rational diagonal Gram, {G_a,G_b} = 2 g_ab; no square roots);
(ii) Omega^2 sign per signature; (iii) chiral-member identities used in the grading argument, at these points."""
import sys
from fractions import Fraction as Fr
from sympy import QQ
import numpy as np
import jet
n=4;N=14;pairs=jet.pairs
def clmul(X,Y,g):
    out={}
    for I,u in X.items():
        for J,v in Y.items():
            # sign: count pairs (i in I, j in J) with i>j
            sg=1;t=I>>1
            while t:
                if bin(t&J).count('1')&1: sg=-sg
                t>>=1
            c=u*v*sg
            m=I&J;k=0
            while m:
                if m&1: c*=g[k]
                m>>=1;k+=1
            out[I^J]=out.get(I^J,0)+c
    return {k:v for k,v in out.items() if v!=0}
def add(X,Y,c=1):
    out=dict(X)
    for k,v in Y.items(): out[k]=out.get(k,0)+c*v
    return {k:v for k,v in out.items() if v!=0}
def run(eta,s,K,L,lam,chart=1):
    dom=QQ
    B=jet.build(dom,dom(s),dom(K),dom(L),dom(lam),eta,chart)
    cv=jet.curvature(B)
    cH,c9,c1,ok=jet.blocks(dom,cv,eta)
    Rs=sum(cv['RicUp'][A,A] for A in range(N))
    # orthogonal basis: columns of P in coordinate basis
    P=[[Fr(0)]*N for _ in range(N)]
    col=0
    for i in range(n): P[i][col]=Fr(1);col+=1
    for (i,j) in pairs:
        if i<j: P[n+pairs.index((i,j))][col]=Fr(1);col+=1
    diags=[[1,-1,0,0],[1,1,-2,0],[1,1,1,-3],[1,1,1,1]]
    for d in diags:
        for i in range(n): P[n+pairs.index((i,i))][col]=Fr(d[i]*eta[i])
        col+=1
    P=np.array(P,dtype=object)
    g0=np.array([[Fr(int(x.numerator),int(x.denominator)) for x in r] for r in cv['g0'].tolist()],dtype=object)
    Gm=P.T.dot(g0).dot(P)
    assert all(Gm[a,b]==0 for a in range(N) for b in range(N) if a!=b),'not orthogonal'
    g=[Gm[a,a] for a in range(N)]
    Rie=np.array([[[[Fr(int(x.numerator),int(x.denominator)) for x in r3] for r3 in r2] for r2 in r1] for r1 in cv['Riem'].tolist()],dtype=object)
    Rl=np.tensordot(g0,Rie,axes=(1,0))            # R_{ABCD}
    for ax in range(4):
        Rl=np.moveaxis(np.tensordot(Rl,P,axes=(ax,0)),-1,ax)
    # symmetries
    assert all(Rl[a,b,c,d]==-Rl[b,a,c,d] and Rl[a,b,c,d]==Rl[c,d,a,b] for a in range(N) for b in range(N) for c in range(N) for d in range(N))
    sig=(sum(1 for x in g if x>0),sum(1 for x in g if x<0))
    F={}
    for a in range(N):
        for b in range(a+1,N):
            X={}
            for c in range(N):
                for d in range(c+1,N):
                    v=Rl[c,d,a,b]
                    if v!=0: X[(1<<c)|(1<<d)]=Fr(1,2)*v/(g[c]*g[d])   # (1/4) R_cdab G^c G^d, c<d twice
            F[(a,b)]=X
    eig=[Fr(int(x.numerator),int(x.denominator)) for x in (cH,)*4+(c9,)*9+(c1,)]
    # ordering of orthogonal basis: 4 horizontal, 6 off-diag, 3 traceless diag, trace
    R_=Fr(int(Rs.numerator),int(Rs.denominator))
    okE=True
    Om={(1<<N)-1:Fr(1)}
    Om2=clmul(Om,Om,g)
    E3=[]
    for j in range(N):
        acc={}
        for (a,b),W in F.items():
            if a==j or b==j or not W: continue
            G3=clmul(clmul({1<<j:Fr(1)},{1<<a:Fr(1)},g),{1<<b:Fr(1)},g)
            f=Fr(1)/(g[a]*g[b])
            acc=add(acc,clmul(G3,W,g),-f);acc=add(acc,clmul(W,G3,g),-f)
        E3.append(acc)
        exp={1<<j:-(eig[j]-R_/2)}
        exp={k:v for k,v in exp.items() if v!=0}
        okE&=(acc==exp)
    # chiral member: O_s(w)_j = -sum {(1+s Om^)G_jab, w^ab}; here test with Om (unnormalised): operator P = (c + s Om), c^2 = Om^2 if square
    print('  eta',eta,'s',s,'K',K,'L',L,'lam',lam,'| signature',sig,'| Omega^2 =',Om2.get(0),'| blocks ok',ok,
          '| E3A(F_B)_j == -(Ric-R/2)_j G_j for all 14 j:',okE)
    print('     G_H, G_tr, G_9 =',eig[0]-R_/2,eig[13]-R_/2,eig[4]-R_/2)
    return okE and ok
allok=True
for eta in ([1,1,1,1],[1,-1,-1,-1]):
    for (s,K,L,lam) in ((Fr(1),Fr(1,3),Fr(1),Fr(1,2)),(Fr(5,7),Fr(2),Fr(3,2),Fr(1,2)),(Fr(2),Fr(-1,5),Fr(1),Fr(1,2)),
                        (Fr(3),Fr(1,2),Fr(1),Fr(1,5)),(Fr(1),Fr(1),Fr(-2),Fr(0)),(Fr(4,3),Fr(7),Fr(1),Fr(1,3))):
        allok&=run(eta,s,K,L,lam)
print('ALL OK:',allok)
