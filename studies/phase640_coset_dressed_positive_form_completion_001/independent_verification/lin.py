from fractions import Fraction as Fr
import numpy as np
def F(M): 
    M=np.array(M,dtype=object); 
    return np.vectorize(lambda x: Fr(x),otypes=[object])(M)
def eye(n): return F(np.eye(n,dtype=int))
def inv(M):
    n=len(M); A=[list(M[i])+[Fr(int(i==j)) for j in range(n)] for i in range(n)]
    for c in range(n):
        p=next(r for r in range(c,n) if A[r][c]!=0); A[c],A[p]=A[p],A[c]
        d=A[c][c]; A[c]=[x/d for x in A[c]]
        for r in range(n):
            if r!=c and A[r][c]!=0:
                f=A[r][c]; A[r]=[x-f*y for x,y in zip(A[r],A[c])]
    return np.array([row[n:] for row in A],dtype=object)
def nullspace(M):
    M=[list(r) for r in M]; m=len(M); n=len(M[0]); piv=[]; r=0
    for c in range(n):
        p=next((i for i in range(r,m) if M[i][c]!=0),None)
        if p is None: continue
        M[r],M[p]=M[p],M[r]; d=M[r][c]; M[r]=[x/d for x in M[r]]
        for i in range(m):
            if i!=r and M[i][c]!=0:
                f=M[i][c]; M[i]=[x-f*y for x,y in zip(M[i],M[r])]
        piv.append(c); r+=1
        if r==m: break
    free=[c for c in range(n) if c not in piv]; N=[]
    for fc in free:
        v=[Fr(0)]*n; v[fc]=Fr(1)
        for i,pc in enumerate(piv): v[pc]=-M[i][fc]
        N.append(v)
    return np.array(N,dtype=object).T.reshape(n,len(free))
def inertia(S):
    """exact inertia (pos,neg,zero) of symmetric rational matrix by congruence"""
    A=[list(r) for r in S]; n=len(A); pos=neg=0; act=list(range(n))
    while act:
        p=next((i for i in act if A[i][i]!=0),None)
        if p is None:
            # look for off-diagonal nonzero
            pr=next(((i,j) for i in act for j in act if i<j and A[i][j]!=0),None)
            if pr is None: break
            i,j=pr  # row/col i += row/col j
            for k in range(n): A[i][k]+=A[j][k]
            for k in range(n): A[k][i]+=A[k][j]
            continue
        d=A[p][p]
        if d>0: pos+=1
        else: neg+=1
        act.remove(p)
        for i in act:
            if A[i][p]!=0:
                f=A[i][p]/d
                for k in act: A[i][k]-=f*A[p][k]
        for i in act: A[i][p]=Fr(0); A[p][i]=Fr(0)
    return (pos,neg,len(act))
def rank_mod(rows,ncols,p=2147483629):
    """rank mod p of integer matrix given as numpy int64 array"""
    M=np.array(rows,dtype=np.int64)%p; r=0; m=M.shape[0]
    for c in range(ncols):
        nz=np.nonzero(M[r:,c])[0]
        if len(nz)==0: continue
        i=r+nz[0]; M[[r,i]]=M[[i,r]]
        M[r]=(M[r]*pow(int(M[r,c]),p-2,p))%p
        idx=np.nonzero(M[:,c])[0]; idx=idx[idx!=r]
        if len(idx): M[idx]=(M[idx]-np.outer(M[idx,c],M[r])%p)%p
        r+=1
        if r==m: break
    return r
