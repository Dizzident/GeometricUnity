# First-normal-jet system at the slice point (flat base, zero momentum), second jets dropped; plus check of the prolonged equation on exact plane waves.
import sys; from xlib import *
cs=int(sys.argv[1])
geo,op,ops=build(cs); S=ops['S']; rh=ops['rh']; S13=S[9]
X=[Xfib(geo,a) for a in range(4,14)]           # index 0..8 traceless legs, 9 = trace
def rho_so4(M):  # M antisymmetric 4x4 -> rho
    return sum(M[i,j]*rh[k] for k,(i,j) in enumerate(OFF))
def iw(Y):  # Lie algebra Iwasawa: Y = N + A + K ; returns diag(A), K
    L=np.tril(Y,-1); K=L-L.T; return np.diag(Y).copy(), K
def Lam(Y,lam):
    a,K=iw(Y); return np.dot(lam,a)*np.eye(1920)-rho_so4(K)
comm=lambda A,B:A@B-B@A
Q=[-0.5*sum(S[a]@rho_so4(comm(X[b],X[a])) for a in range(9)) for b in range(9)]
ad9=[g[4:13,4:13] for g in geo.adh]
# ---- (i) verify the prolonged equation with the TRUE second jet on an exact plane-wave solution
eps=0.0079707599; N=ops['C']+eps*ops['M0']
rng=np.random.default_rng(3); nu=rng.normal(size=4); nu-=nu.mean(); lamS=RHO+1j*nu
xs,vecs=np.linalg.eig(np.linalg.solve(S13,N+shape_part(geo,ops,lamS)))
j=np.argmax(xs.real); xA2=xs[j]; v=vecs[:,j]            # (N+shape) v = xA2 S13 v ; lambda(I/4) = -xA2  => lam_c = -xA2 on each entry
lam=lamS-xA2*np.ones(4)
d=dmat(geo,ops,lam,eps); print("plane wave: |d(lam) v| =",np.linalg.norm(d@v), " exponent x =",2*xA2+1)
L=[Lam(X[a],lam) for a in range(10)]
print("value equation residual:",np.linalg.norm(sum(S[a]@(L[a]@v) for a in range(10))+N@v),flush=True)
def E2(b,a):   # E_b E_a F at identity for the plane wave
    _,Kb=iw(X[b]); return L[b]@(L[a]@v)+Lam(comm(Kb,X[a]),lam)@v
asym=max(np.linalg.norm(E2(b,a)-E2(a,b)+rho_so4(comm(X[b],X[a]))@v) for a in range(9) for b in range(9))
print("commutator check  E_bE_a-E_aE_b = -rho([X_b,X_a]) on the wave: max residual",asym,flush=True)
res=0; drop=0; src=0
for b in range(9):
    J2=[0.5*(E2(b,a)+E2(a,b)) for a in range(9)]
    r=sum(S[a]@J2[a] for a in range(9))+Q[b]@v+S13@(L[9]@(L[b]@v))+N@(L[b]@v)
    res=max(res,np.linalg.norm(r)); drop=max(drop,np.linalg.norm(sum(S[a]@J2[a] for a in range(9)))); src=max(src,np.linalg.norm(Q[b]@v))
print("prolonged equation residual with true second jet:",res," | size of the second-jet term that the truncation drops:",drop," | curvature source |Q_b v|:",src, " | |N J_b| scale:",np.linalg.norm(N@(L[0]@v)),flush=True)
# ---- (ii) isotypic reduction of the first-jet system
JL=[0.5*(rh[0]+rh[5]),0.5*(rh[1]-rh[4]),0.5*(rh[2]+rh[3])]; JR=[0.5*(rh[0]-rh[5]),0.5*(rh[1]+rh[4]),0.5*(rh[2]-rh[3])]
aL=[0.5*(ad9[0]+ad9[5]),0.5*(ad9[1]-ad9[4]),0.5*(ad9[2]+ad9[3])]; aR=[0.5*(ad9[0]-ad9[5]),0.5*(ad9[1]+ad9[4]),0.5*(ad9[2]-ad9[3])]
CLv=-sum(J@J for J in JL); CRv=-sum(J@J for J in JR)
T0=CLv+np.pi*CRv; wv,U=np.linalg.eigh((T0+T0.conj().T)/2)
cl=np.real(np.einsum('ij,ij->j',U.conj(),CLv@U)); cr=np.real(np.einsum('ij,ij->j',U.conj(),CRv@U))
def act(Jv,a9,y):   # y: (10,1920,k) ; (h.y)_0 = rho y_0 ; (h.y)_b = rho y_b - sum_c ad[c,b] y_c
    out=Jv@y
    out[1:]-=np.tensordot(a9.T,y[1:],axes=(1,0))
    return out
def casW(Js,As,y): return -sum(act(J,a,act(J,a,y)) for J,a in zip(Js,As))
def Tapply(y,eps,keepsource=True,keepjet=True):
    N=ops['C']+eps*ops['M0']; out=N@y
    if keepjet:
        for a in range(9): out[0]+=S[a]@y[1+a]
    if keepsource:
        for b in range(9): out[1+b]+=Q[b]@y[0]
    return out
def Sapply(y): return S13@y
for (jl,jr) in [(0.5,0.0),(0.0,0.5)]:
    val=np.where((abs(cl-jl*(jl+1))<1e-6)&(abs(cr-jr*(jr+1))<1e-6))[0]
    jets=np.where(((abs(cl-0.75)<1e-6)|(abs(cl-3.75)<1e-6))&(abs(cr-2)<1e-6))[0] if jl==0.5 else np.where(((abs(cr-0.75)<1e-6)|(abs(cr-3.75)<1e-6))&(abs(cl-2)<1e-6))[0]
    nc=len(val)+9*len(jets); B=np.zeros((10,1920,nc),dtype=complex)
    B[0,:,:len(val)]=U[:,val]
    for b in range(9): B[1+b,:,len(val)+b*len(jets):len(val)+(b+1)*len(jets)]=U[:,jets]
    Bf=B.reshape(19200,nc)
    G=Bf.conj().T@(casW(JL,aL,B)+np.pi*casW(JR,aR,B)).reshape(19200,nc); G=(G+G.conj().T)/2
    ew,ev=np.linalg.eigh(G); tgt=jl*(jl+1)+np.pi*jr*(jr+1); sel=abs(ew-tgt)<1e-7
    Y=(Bf@ev[:,sel]).reshape(10,1920,-1); k=Y.shape[2]; Yf=Y.reshape(19200,k)
    print(f"\n=== cs={cs} left type ({jl},{jr}): candidates {nc}, isotypic dim {k} (multiplicity {k//2}); of which value part 12")
    for eps in [0.0,0.0079707599,0.0148398281]:
        for tag,ks,kj in [("jets dropped (truncated model)",False,False),("first-jet system, second jets dropped",True,True),("jets kept, curvature source dropped (control)",False,True)]:
            TY=Tapply(Y,eps,ks,kj).reshape(19200,k); SY=Sapply(Y).reshape(19200,k)
            Tr=Yf.conj().T@TY; Sr=Yf.conj().T@SY
            cres=max(np.linalg.norm(TY-Yf@Tr),np.linalg.norm(SY-Yf@Sr))
            x=2*np.linalg.eigvals(np.linalg.solve(Sr,Tr))+1
            u,c=np.unique(np.round(x,6),return_counts=True)
            print(f"  eps={eps} {tag}: closure residual {cres:.1e}; n(Re<-1e-7)={int((x.real<-1e-7).sum())} n(|Re|<1e-7)={int((abs(x.real)<1e-7).sum())} n(Re>1e-7)={int((x.real>1e-7).sum())}")
            print("     distinct exponents x of Phi (mult):",", ".join(f"{complex(a):.5f}({b})" for a,b in zip(u,c)))
        # is J=0 invariant? size of the source on the value space
    v12=Y[:, :, :]; 
    srcn=max(np.linalg.norm(Q[b]@U[:,val]) for b in range(9)); print("  curvature source on the value space: max_b ||Q_b restricted to the type|| =",srcn)
