# Explicit Fock-space construction (own), exact integers. Count highest-weight vectors of so(4)+so(n) in
# S+ and V (x) S-, and identify the gamma-trace embeddings. Modes 0..r-1 internal, r, r+1 Lorentz.
import numpy as np, sys
from fractions import Fraction as Fr
from collections import Counter
def build(m):
    N=1<<m
    cr=[]
    for k in range(m):
        A=np.zeros((N,N),dtype=np.int64)
        for s in range(N):
            if not (s>>k)&1:
                sign=(-1)**bin(s&((1<<k)-1)).count("1")
                A[s|(1<<k),s]=sign
        cr.append(A)
    an=[A.T.copy() for A in cr]
    for j in range(m):
        for k in range(m):
            assert (cr[j]@an[k]+an[k]@cr[j]==(np.eye(N,dtype=np.int64) if j==k else 0)).all()
            assert (cr[j]@cr[k]+cr[k]@cr[j]==0).all()
    return cr,an
def rank(M):
    M=[[Fr(int(x)) for x in row] for row in M]
    r=0; rows=len(M); cols=len(M[0]) if rows else 0
    for c in range(cols):
        p=next((i for i in range(r,rows) if M[i][c]!=0),None)
        if p is None: continue
        M[r],M[p]=M[p],M[r]
        for i in range(r+1,rows):
            if M[i][c]!=0:
                f=M[i][c]/M[r][c]
                M[i]=[a-f*b for a,b in zip(M[i],M[r])]
        r+=1
    return r
def run(n):
    r=n//2; m=r+2; N=1<<m
    cr,an=build(m)
    c=cr+an                                   # vector basis: index k -> a_k^+ (weight +e_k), m+k -> a_k^- (weight -e_k)
    vw=[tuple(2*(i==k) for i in range(m)) for k in range(m)]+[tuple(-2*(i==k) for i in range(m)) for k in range(m)]
    sw=[tuple(1 if (s>>k)&1 else -1 for k in range(m)) for s in range(N)]
    def ad(X):
        A=np.zeros((2*m,2*m),dtype=np.int64)
        for mu in range(2*m):
            C=X@c[mu]-c[mu]@X; R=C.copy()
            for nu in range(2*m):
                t=int((c[nu]*C).sum()); assert t%(N//2)==0
                A[nu,mu]=t//(N//2); R-=A[nu,mu]*c[nu]
            assert not R.any()
        return A
    def simple(lo,hi):   # simple raising operators of so(2(hi-lo)) on modes lo..hi-1
        ops=[cr[j]@an[j+1] for j in range(lo,hi-1)]
        if hi-lo>=2: ops.append(cr[hi-2]@cr[hi-1])
        return ops
    sub=simple(0,r)+simple(r,m); full=simple(0,m)
    Sm=[s for s in range(N) if sum(1 for x in sw[s] if x<0)%2==1]
    Sp=[s for s in range(N) if sum(1 for x in sw[s] if x<0)%2==0]
    basis=[(mu,s) for mu in range(2*m) for s in Sm]; idx={b:i for i,b in enumerate(basis)}
    I2=np.eye(2*m,dtype=np.int64)
    def onT(X):
        A=ad(X); T=np.zeros((len(basis),len(basis)),dtype=np.int64)
        Xs=X[np.ix_(Sm,Sm)]
        return np.kron(A,np.eye(len(Sm),dtype=np.int64))+np.kron(I2,Xs)
    def hwv(ops,wts,dim):
        byw={}
        for i,w in enumerate(wts): byw.setdefault(w,[]).append(i)
        res=Counter()
        for w,cols in byw.items():
            M=np.vstack([O[:,cols] for O in ops]) if ops else np.zeros((1,len(cols)),dtype=np.int64)
            M=M[np.abs(M).sum(axis=1)>0]
            nul=len(cols)-(rank(M.tolist()) if len(M) else 0)
            if nul: res[w]=nul
        return res
    tw=[tuple(a+b for a,b in zip(vw[mu],sw[s])) for mu,s in basis]
    subT=[onT(X) for X in sub]; fullT=[onT(X) for X in full]
    # representation check: [E_i, F_i] acts as coroot on T
    for X,XT in zip(sub,subT):
        FT=onT(X.T.copy()); H=XT@FT-FT@XT
        assert (H==np.diag(np.diag(H))).all()
    def lab(w):
        l=w[r:]; return (str(Fr(l[0]+l[1],4)),str(Fr(l[0]-l[1],4))), tuple(str(Fr(x,2)) for x in w[:r])
    print(f"=== n={n} (D={n+4}); V(x)S- dim {len(basis)}")
    print(" S+ under subalgebra:", {lab(w):k for w,k in hwv([X[np.ix_(Sp,Sp)] for X in sub],[sw[s] for s in Sp],0).items()})
    h=hwv(subT,tw,0)
    for w,k in sorted(h.items(),key=lambda t:(-t[0][r],t[0])): print("   ",k,"x",lab(w))
    hf=hwv(fullT,tw,0)
    print(" under FULL so(D): hw vectors:", {tuple(str(Fr(x,2)) for x in w):k for w,k in hf.items()})
    # gamma-trace embeddings T (tangent), N (normal): chi in S+ -> sum over index pairs. Check they are subalgebra-equivariant
    # zeta = sum_mu e_mu (x) zeta^mu ; embedding chi -> sum_mu c_mu (x) c_mu^dual chi, dual of a_k^+ is a_k^-.
    def emb(modes):
        E=np.zeros((len(basis),len(Sp)),dtype=np.int64)
        for k in modes:
            for mu,du in ((k,m+k),(m+k,k)):
                G=c[du][np.ix_(Sm,Sp)]
                for a,s in enumerate(Sm): E[idx[(mu,s)],:]+=G[a,:]
        return E
    T=emb(range(r,m)); Nn=emb(range(0,r)) if r else None
    def equiv(E,ops):
        return all(((onT(X)@E)==(E@X[np.ix_(Sp,Sp)])).all() and ((onT(X.T.copy())@E)==(E@X.T[np.ix_(Sp,Sp)])).all() for X in ops)
    mixed=[cr[0]@an[r]] if r else []
    print("  T equivariant under sub:",equiv(T,sub)," under mixed generator:",equiv(T,mixed) if r else None, " rank",rank(T.tolist()))
    if r:
        print("  N equivariant under sub:",equiv(Nn,sub)," under mixed:",equiv(Nn,mixed)," rank",rank(Nn.tolist()))
        print("  T+N equivariant under full:",equiv(T+Nn,full), "; rank[T|N] =",rank(np.hstack([T,Nn]).tolist()))
        # gamma-trace map: zeta -> sum_mu c_mu zeta^mu  (S- -> S+)
        Tr=np.zeros((len(Sp),len(basis)),dtype=np.int64)
        for (mu,s),i in idx.items(): Tr[:,i]+=c[mu][np.ix_(Sp,[s])][:,0]
        a=Tr@T; b=Tr@Nn
        print("  gammatrace o T = ",set(np.diag(a).tolist()),"x1:",(a==np.diag(np.diag(a))).all(),"; gammatrace o N =",set(np.diag(b).tolist()),(b==np.diag(np.diag(b))).all())
for n in [int(x) for x in sys.argv[1:]]: run(n)
