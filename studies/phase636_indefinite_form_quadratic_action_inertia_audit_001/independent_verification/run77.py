import numpy as np, scipy.sparse as sp, time, sys
from scipy.sparse.csgraph import connected_components
from core import *
t0=time.time()
sig=[1]*7+[-1]*7
cl=Cliff(sig); n,N=cl.n,cl.N
print("B signs",(int((cl.B>0).sum()),int((cl.B<0).sum())))
# only components a=0 and a=7 needed (xi in span(e0,e7))
def comps_for(avals):
    full={}
    import core
    for a in avals:
        rows,cols,vals=[],[],[]
        for b in range(n):
            if b==a: continue
            for j in range(n):
                if j in (a,b): continue
                ts,tm=cl.triple(j,a,b)
                K=cl.J^tm
                comb=-(cl.sign_left(tm)+cl.sign_right(tm))
                c=ts*sig[a]*sig[b]*comb*cl.phase/cl.phase[K]
                assert np.all(np.abs(c.imag)<1e-12)
                cr=np.rint(c.real).astype(np.int64); nz=cr!=0
                rows.append((j*N+K)[nz]); cols.append((b*N+cl.J)[nz]); vals.append(cr[nz])
        full[a]=sp.csr_matrix((np.concatenate(vals),(np.concatenate(rows),np.concatenate(cols))),shape=(n*N,n*N),dtype=np.int64)
    return full
C=comps_for([0,7])
g=Gdiag(cl); Gd=sp.diags(g)
D=n*N
def Mof(x0,x7):
    S=C[0]*x0+C[7]*x7
    return (S.T@Gd@S).tocsr(), S
Mt,St=Mof(1,0); Ms,Ss=Mof(0,1); M0,S0=Mof(1,1)
print("built",time.time()-t0, "nnz",Mt.nnz,Ms.nnz,M0.nnz)
# structural checks: gauge dirs in ker sigma; gauge-perp; G-antisym
for (x0,x7,S) in ((1,0,St),(0,1,Ss),(1,1,S0)):
    # gauge: xi (x) f_J
    V=sp.lil_matrix((D,N),dtype=np.int64)
    rows=np.concatenate([0*N+cl.J,7*N+cl.J]); cols=np.concatenate([cl.J,cl.J]); vals=np.concatenate([np.full(N,x0),np.full(N,x7)])
    V=sp.csr_matrix((vals,(rows,cols)),shape=(D,N))
    r1=abs(S@V).sum()
    Cx=sp.csr_matrix((np.concatenate([np.full(N,sig[0]*x0),np.full(N,sig[7]*x7)]),(np.concatenate([cl.J,cl.J]),rows)),shape=(N,D))
    r2=abs(Cx@S).sum()
    GS=Gd@S; r3=abs(GS+GS.T).sum()
    print(f"xi=({x0},{x7}): |sigma.gauge|={r1} |xi.S|={r2} |G sigma + (G sigma)^T|={r3}")
R=(M0-Mt+Ms).tocsr()   # xi0=e0+e7, n=e7: R = M(xi0+n)-M(xi0)-M(n) = 2 Ms + X, X=M0-Mt-Ms
R2=(M0+Mt-Ms).tocsr()  # n=e0
pat=(abs(Mt)+abs(Ms)+abs(M0)).tocsr()
nc,lab=connected_components(pat,directed=False)
sizes=np.bincount(lab)
print("components",nc,"size histogram",dict(zip(*np.unique(sizes,return_counts=True))))
order=np.argsort(lab,kind="stable"); starts=np.concatenate([[0],np.cumsum(sizes)])
P=2147483629
def rank_modp(A):
    A=A.astype(np.int64)%P; r=0; m,k=A.shape
    for c in range(k):
        piv=np.nonzero(A[r:,c])[0]
        if len(piv)==0: continue
        p=piv[0]+r
        if p!=r: A[[r,p]]=A[[p,r]]
        inv=pow(int(A[r,c]),P-2,P)
        A[r]=(A[r]*inv)%P
        f=A[:,c].copy(); f[r]=0
        nzr=np.nonzero(f)[0]
        if len(nzr): A[nzr]=(A[nzr]-(f[nzr,None]*A[r][None,:])%P)%P
        r+=1
        if r==m: break
    return r
tot={k:np.zeros(3,dtype=np.int64) for k in ("Mt","Ms","M0","R","rankS_t","rankS_0")}
mingap=1e9; maxzero=0; rankmis=0
Mt_c=Mt.tocsc(); 
cache={}
tol=1e-7
def inert(w):
    global mingap,maxzero
    z=np.abs(w)<tol
    if z.any(): maxzero=max(maxzero,np.abs(w[z]).max())
    if (~z).any(): mingap=min(mingap,np.abs(w[~z]).min())
    return np.array([(w>tol).sum(),(w<-tol).sum(),z.sum()])
for c in range(nc):
    idx=order[starts[c]:starts[c+1]]
    if len(idx)==1:
        for nm,M in (("Mt",Mt),("Ms",Ms),("M0",M0)):
            tot[nm]+=inert(np.array([float(M[idx[0],idx[0]])]))
        v=M0[idx[0],idx[0]]
        if v==0: tot["R"]+=inert(np.array([float(R[idx[0],idx[0]])]))
        continue
    sub=lambda M: M[idx][:,idx].toarray()
    At,As,A0,AR=sub(Mt),sub(Ms),sub(M0),sub(R)
    key=(At.tobytes(),A0.tobytes(),AR.tobytes(),As.tobytes())
    if key in cache:
        res=cache[key]
    else:
        res={}
        for nm,A in (("Mt",At),("Ms",As),("M0",A0)):
            w=np.linalg.eigvalsh(A.astype(float)); res[nm]=inert(w)
            rk=rank_modp(A)
            if rk!=res[nm][0]+res[nm][1]: rankmis+=1
        w,V=np.linalg.eigh(A0.astype(float))
        K=V[:,np.abs(w)<tol]
        RK=K.T@AR.astype(float)@K
        res["R"]=inert(np.linalg.eigvalsh((RK+RK.T)/2)) if K.shape[1] else np.zeros(3,dtype=np.int64)
        cache[key]=res
    for nm in ("Mt","Ms","M0","R"): tot[nm]+=res[nm]
print("distinct blocks",len(cache),"time",time.time()-t0)
print("M(e0) xi^2>0 inertia",tuple(tot["Mt"]))
print("M(e7) xi^2<0 inertia",tuple(tot["Ms"]))
print("M(e0+e7) null inertia",tuple(tot["M0"]))
print("residue on ker M(null) inertia",tuple(tot["R"]))
r=tot["R"][:2]
print("n=e7, t>0 is the xi^2<0 (e7) side: H' = M(e7)-M(null)-R =",tuple(int(x) for x in tot["Ms"][:2]-tot["M0"][:2]-r),"; H = M(e0)-M(null)-swap(R) =",tuple(int(x) for x in tot["Mt"][:2]-tot["M0"][:2]-r[::-1]))
print("float diagnostics: min |nonzero eig|",mingap,"max |zero eig|",maxzero,"mod-p rank mismatches",rankmis)
