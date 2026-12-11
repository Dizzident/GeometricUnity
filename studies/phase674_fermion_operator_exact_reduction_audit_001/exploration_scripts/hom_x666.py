"""x666: Y = Aff(n)/O(1,n-1) as a reductive homogeneous space; Nomizu / Koszul formulas, exact.
aff(n) realised as (n+1)x(n+1) matrices [[M,b],[0,0]].  Base point (x=0, g=eta), eta=diag(+1,-1,..,-1).
m = R^n (translations) (+) {eta-symmetric M};  h = so(eta).
Invariant metric on m:  <b,b'> = h*eta(b,b'),  <S,S'> = 4L( tr(SS') - lam trS trS' )
(S generates g -> exp(-tS)^T eta exp(-tS), so g^-1 dg = -2S and G_lam(dg,dg) = 4(trS^2 - lam (trS)^2)).
Conventions:  Lambda(X)Y = (1/2)[X,Y]_m + U(X,Y),  <U(X,Y),Z> = (1/2)(<[Z,X]_m,Y> + <X,[Z,Y]_m>)
              Lambda(X) = (nabla X^*)_o  (X^* the Killing field of X);  nabla_X T = Lambda(X).T on invariant tensors
              R(X,Y) = [Lambda(X),Lambda(Y)] - Lambda([X,Y]_m) - ad([X,Y]_h)|_m
              Ric(Y,Z) = tr( X -> R(X,Y)Z ).
"""
from fractions import Fraction as Fr
import numpy as np, itertools

def basis(n):
    eta=[1]+[-1]*(n-1)
    def mat(M=None,b=None):
        A=[[Fr(0)]*(n+1) for _ in range(n+1)]
        if M is not None:
            for i in range(n):
                for j in range(n): A[i][j]=Fr(M[i][j])
        if b is not None:
            for i in range(n): A[i][n]=Fr(b[i])
        return A
    names=[];B=[]
    for i in range(n):
        b=[0]*n;b[i]=1;B.append(mat(b=b));names.append(('e',i))
    for i in range(n):
        for j in range(i+1,n):
            M=[[0]*n for _ in range(n)];M[i][j]=1;M[j][i]=eta[i]*eta[j];B.append(mat(M=M));names.append(('S',i,j))
    diags=[]
    for k in range(1,n):
        d=[1]*k+[-k]+[0]*(n-k-1);diags.append(d)
    diags.append([1]*n)
    for k,d in enumerate(diags):
        M=[[0]*n for _ in range(n)]
        for i in range(n):M[i][i]=d[i]
        B.append(mat(M=M));names.append(('D',k) if k<n-1 else ('I',))
    Nm=len(B)
    for i in range(n):
        for j in range(i+1,n):
            M=[[0]*n for _ in range(n)];M[i][j]=1;M[j][i]=-eta[i]*eta[j];B.append(mat(M=M));names.append(('K',i,j))
    return eta,B,names,Nm,diags

def mm(A,B):
    n=len(A);return [[sum(A[i][k]*B[k][j] for k in range(n)) for j in range(n)] for i in range(n)]

def coords(A,n,eta,diags):
    """coordinates of an aff(n) matrix in the basis above"""
    c=[]
    for i in range(n):c.append(A[i][n])
    S=[[(A[i][j]+eta[i]*eta[j]*A[j][i])/2 for j in range(n)] for i in range(n)]
    K=[[(A[i][j]-eta[i]*eta[j]*A[j][i])/2 for j in range(n)] for i in range(n)]
    for i in range(n):
        for j in range(i+1,n):c.append(S[i][j])
    for d in diags:
        c.append(sum(Fr(d[i])*S[i][i] for i in range(n))/sum(x*x for x in d))
    for i in range(n):
        for j in range(i+1,n):c.append(K[i][j])
    return c

def structure(n):
    eta,B,names,Nm,diags=basis(n)
    Ng=len(B)
    C=np.empty((Ng,Ng,Ng),dtype=object)
    for a in range(Ng):
        for b in range(Ng):
            AB=mm(B[a],B[b]);BA=mm(B[b],B[a])
            D=[[AB[i][j]-BA[i][j] for j in range(n+1)] for i in range(n+1)]
            c=coords(D,n,eta,diags)
            # verify decomposition
            for k in range(Ng):C[a,b,k]=c[k]
    return eta,B,names,Nm,diags,C

def gram(n,names,diags,lam,L,h,one):
    eta=[1]+[-1]*(n-1)
    g=[]
    for nm in names:
        if nm[0]=='e': g.append(h*eta[nm[1]])
        elif nm[0]=='S': g.append(4*L*(2*eta[nm[1]]*eta[nm[2]])*one)
        elif nm[0]=='D': g.append(4*L*sum(x*x for x in diags[nm[1]])*one)
        elif nm[0]=='I': g.append(4*L*(n-lam*n*n))
    return g

def nomizu(n,lam,L,h,conv=lambda q:q):
    """returns dict; number type determined by lam,L,h; conv converts Fractions to that type"""
    eta,B,names,Nm,diags,C=structure(n)
    one=conv(Fr(1))
    g=gram(n,names,diags,lam,L,h,one)
    Cc=np.empty(C.shape,dtype=object)
    for idx in np.ndindex(C.shape):Cc[idx]=conv(C[idx])
    half=conv(Fr(1,2))
    Lam=np.empty((Nm,Nm,Nm),dtype=object)  # Lam[a][c,b] = (Lambda(e_a) e_b)^c
    for a in range(Nm):
        for b in range(Nm):
            for c in range(Nm):
                Lam[a,c,b]=half*Cc[a,b,c]+half*(Cc[c,a,b]*g[b]+Cc[c,b,a]*g[a])/g[c]
    adh=np.empty((len(B)-Nm,Nm,Nm),dtype=object)  # ad(k)|_m
    for k in range(Nm,len(B)):
        for b in range(Nm):
            for c in range(Nm):adh[k-Nm,c,b]=Cc[k,b,c]
    R=np.empty((Nm,Nm,Nm,Nm),dtype=object)  # R[a,b] = matrix R(e_a,e_b)^c_d
    for a in range(Nm):
        for b in range(Nm):
            M=Lam[a].dot(Lam[b])-Lam[b].dot(Lam[a])
            for c in range(Nm):
                if Cc[a,b,c]!=0:M=M-Lam[c]*Cc[a,b,c]
            for k in range(Nm,len(B)):
                if Cc[a,b,k]!=0:M=M-adh[k-Nm]*Cc[a,b,k]
            R[a,b]=M
    Ric=np.empty((Nm,Nm),dtype=object)
    for b in range(Nm):
        for c in range(Nm):
            Ric[b,c]=sum(R[a,b][a,c] for a in range(Nm))
    return dict(n=n,eta=eta,names=names,Nm=Nm,g=g,Lam=Lam,R=R,Ric=Ric,adh=adh,C=Cc,diags=diags)

# ---------- exact linear algebra helpers (Fractions)
class Echelon:
    def __init__(self):self.rows=[];self.piv=[]
    def reduce(self,v):
        v=list(v)
        for r,p in zip(self.rows,self.piv):
            if v[p]!=0:
                f=v[p]
                v=[x-f*y if y!=0 else x for x,y in zip(v,r)]
        return v
    def add(self,v):
        v=self.reduce(v)
        for p,x in enumerate(v):
            if x!=0:
                v=[y/x for y in v]
                # back-reduce existing rows
                for i,r in enumerate(self.rows):
                    if r[p]!=0:
                        f=r[p];self.rows[i]=[a-f*b for a,b in zip(r,v)]
                self.rows.append(v);self.piv.append(p);return True
        return False
    def dim(self):return len(self.rows)

def so_vec(A,g):
    N=len(g);return [g[i]*A[i,j] for i in range(N) for j in range(i+1,N)]

def is_so(A,g):
    N=len(g)
    return all(g[i]*A[i,j]+g[j]*A[j,i]==0 for i in range(N) for j in range(N))

def lie_closure(gens,g,close_with=None,maxdim=10**9):
    """span of gens closed under bracket with 'close_with' (default: gens themselves)."""
    E=Echelon();elems=[];queue=[]
    for A in gens:
        if E.add(so_vec(A,g)):elems.append(A);queue.append(A)
    cw=gens if close_with is None else close_with
    while queue and E.dim()<maxdim:
        A=queue.pop(0)
        for Bm in cw:
            Cm=Bm.dot(A)-A.dot(Bm)
            if E.add(so_vec(Cm,g)):elems.append(Cm);queue.append(Cm)
    return E,elems

def inertia(M):
    """inertia (pos,neg,zero) of a symmetric rational matrix by exact congruence diagonalisation"""
    n=len(M);A=[[Fr(x) for x in r] for r in M];pos=neg=zero=0
    used=[False]*n
    k=0
    idx=list(range(n))
    while idx:
        # find nonzero diagonal
        p=next((i for i in idx if A[i][i]!=0),None)
        if p is None:
            pq=next(((i,j) for i in idx for j in idx if i<j and A[i][j]!=0),None)
            if pq is None:zero+=len(idx);break
            i,j=pq
            # add row/col j to i
            for t in range(n):A[i][t]+=A[j][t]
            for t in range(n):A[t][i]+=A[t][j]
            continue
        d=A[p][p]
        if d>0:pos+=1
        else:neg+=1
        idx.remove(p)
        for i in idx:
            f=A[i][p]/d
            if f!=0:
                for t in range(n):A[i][t]-=f*A[p][t]
                for t in range(n):A[t][i]-=f*A[t][p]
    return pos,neg,zero
