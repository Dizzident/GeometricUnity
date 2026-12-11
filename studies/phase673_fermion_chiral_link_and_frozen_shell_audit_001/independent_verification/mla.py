# modular linear algebra, numpy int64, prime p < 2^31
import numpy as np
def det_mod(A,p):
    A=A.copy()%p; n=A.shape[0]; d=1
    for k in range(n):
        col=A[k:,k]; nz=np.nonzero(col)[0]
        if len(nz)==0: return 0
        i=k+nz[0]
        if i!=k: A[[k,i]]=A[[i,k]]; d=-d
        piv=int(A[k,k]); d=d*piv%p
        inv=pow(piv,p-2,p)
        f=A[k+1:,k]*inv%p
        nzr=np.nonzero(f)[0]
        if len(nzr):
            rowk=A[k,k+1:]
            nzc=np.nonzero(rowk)[0]
            if len(nzc):
                sub=A[np.ix_(k+1+nzr,k+1+nzc)]
                sub-=np.outer(f[nzr],rowk[nzc])%p
                sub%=p
                A[np.ix_(k+1+nzr,k+1+nzc)]=sub
    return d%p
def solve_mod(A,B,p):
    """return A^-1 B mod p (A square invertible) else None; also rank info"""
    n=A.shape[0]; W=np.concatenate([A%p,B%p],axis=1)
    for k in range(n):
        nz=np.nonzero(W[k:,k])[0]
        if len(nz)==0: return None
        i=k+nz[0]
        if i!=k: W[[k,i]]=W[[i,k]]
        inv=pow(int(W[k,k]),p-2,p)
        W[k]=W[k]*inv%p
        f=W[:,k].copy(); f[k]=0
        nzr=np.nonzero(f)[0]
        if len(nzr):
            rowk=W[k]; nzc=np.nonzero(rowk)[0]
            sub=W[np.ix_(nzr,nzc)]
            sub-=np.outer(f[nzr],rowk[nzc])%p
            sub%=p
            W[np.ix_(nzr,nzc)]=sub
    return W[:,n:]
def rank_mod(A,p):
    A=A.copy()%p; n,m=A.shape; r=0
    for c in range(m):
        if r==n: break
        nz=np.nonzero(A[r:,c])[0]
        if len(nz)==0: continue
        i=r+nz[0]
        if i!=r: A[[r,i]]=A[[i,r]]
        inv=pow(int(A[r,c]),p-2,p)
        A[r]=A[r]*inv%p
        f=A[:,c].copy(); f[r]=0
        nzr=np.nonzero(f)[0]
        if len(nzr):
            rowk=A[r]; nzc=np.nonzero(rowk)[0]
            sub=A[np.ix_(nzr,nzc)]
            sub-=np.outer(f[nzr],rowk[nzc])%p; sub%=p
            A[np.ix_(nzr,nzc)]=sub
        r+=1
    return r
def hessenberg(A,p):
    A=A.copy()%p; n=A.shape[0]
    for k in range(n-2):
        nz=np.nonzero(A[k+1:,k])[0]
        if len(nz)==0: continue
        i=k+1+nz[0]
        if i!=k+1:
            A[[k+1,i]]=A[[i,k+1]]; A[:,[k+1,i]]=A[:,[i,k+1]]
        inv=pow(int(A[k+1,k]),p-2,p)
        f=A[k+2:,k]*inv%p
        nzr=np.nonzero(f)[0]
        if len(nzr)==0: continue
        fr=f[nzr]; rows=k+2+nzr
        A[rows]=(A[rows]-np.outer(fr,A[k+1])%p)%p
        A[:,k+1]=(A[:,k+1]+((A[:,rows]*fr)%p).sum(axis=1))%p
    return A
def charpoly_hess(H,p):
    """char poly det(x - H) mod p; coefficients low->high"""
    n=H.shape[0]
    P=np.zeros((n+1,n+1),dtype=np.int64); P[0,0]=1
    for k in range(n):
        # p_{k+1} = (x-h_kk) p_k - sum_{j<k} h_{j,k} prod_{i=j+1..k} h_{i,i-1} p_j
        new=np.zeros(n+1,dtype=np.int64)
        new[1:]=P[k,:-1]
        new=(new-int(H[k,k])*P[k])%p
        if k>0:
            c=np.zeros(k,dtype=np.int64); prod=1
            for j in range(k-1,-1,-1):
                prod=prod*int(H[j+1,j])%p
                if prod==0: break
                c[j]=int(H[j,k])*prod%p
            lo=c&0xFFFF; hi=c>>16
            Pk=P[:k,:k+1]
            s=(lo@Pk)%p + ((hi@Pk)%p)*65536
            new[:k+1]=(new[:k+1]-s)%p
        P[k+1]=new
    return P[n]
def charpoly_mod(A,p): return charpoly_hess(hessenberg(A,p),p)
# polynomial helpers mod p (lists low->high, python ints)
def ptrim(a):
    a=list(a)
    while a and a[-1]==0: a.pop()
    return a
def pmul(a,b,p):
    if not a or not b: return []
    r=np.zeros(len(a)+len(b)-1,dtype=object)
    for i,x in enumerate(a):
        if x: r[i:i+len(b)]+=x*np.array(b,dtype=object)
    return ptrim([int(v)%p for v in r])
def pdivmod(a,b,p):
    a=[int(x)%p for x in a]; b=ptrim([int(x)%p for x in b]); inv=pow(b[-1],p-2,p); q=[0]*max(0,len(a)-len(b)+1)
    a=ptrim(a)
    while len(a)>=len(b):
        c=a[-1]*inv%p; d=len(a)-len(b); q[d]=c
        for i,x in enumerate(b): a[d+i]=(a[d+i]-c*x)%p
        a=ptrim(a)
    return ptrim(q),a
def pgcd(a,b,p):
    a=ptrim([x%p for x in a]); b=ptrim([x%p for x in b])
    while b:
        _,r=pdivmod(a,b,p); a,b=b,r
    inv=pow(a[-1],p-2,p); return [x*inv%p for x in a]
def pderiv(a,p): return ptrim([(i*a[i])%p for i in range(1,len(a))])
def ppow(a,e,p):
    r=[1]
    for _ in range(e): r=pmul(r,a,p)
    return r
