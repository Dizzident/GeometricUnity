# Which first-jet exponents carry a value part? and where do the truncated value exponents go when the coupling is switched on continuously.
import sys; from xlib import *
cs=int(sys.argv[1]); eps=float(sys.argv[2])
geo,op,ops=build(cs); S=ops['S']; rh=ops['rh']; S13=S[9]
X=[Xfib(geo,a) for a in range(4,14)]
rho_so4=lambda M: sum(M[i,j]*rh[k] for k,(i,j) in enumerate(OFF))
comm=lambda A,B:A@B-B@A
Q=[-0.5*sum(S[a]@rho_so4(comm(X[b],X[a])) for a in range(9)) for b in range(9)]
ad9=[g[4:13,4:13] for g in geo.adh]
JL=[0.5*(rh[0]+rh[5]),0.5*(rh[1]-rh[4]),0.5*(rh[2]+rh[3])]; JR=[0.5*(rh[0]-rh[5]),0.5*(rh[1]+rh[4]),0.5*(rh[2]-rh[3])]
aL=[0.5*(ad9[0]+ad9[5]),0.5*(ad9[1]-ad9[4]),0.5*(ad9[2]+ad9[3])]; aR=[0.5*(ad9[0]-ad9[5]),0.5*(ad9[1]+ad9[4]),0.5*(ad9[2]-ad9[3])]
CLv=-sum(J@J for J in JL); CRv=-sum(J@J for J in JR)
T0=CLv+np.pi*CRv; wv,U=np.linalg.eigh((T0+T0.conj().T)/2)
cl=np.real(np.einsum('ij,ij->j',U.conj(),CLv@U)); cr=np.real(np.einsum('ij,ij->j',U.conj(),CRv@U))
def act(Jv,a9,y):
    out=Jv@y; out[1:]-=np.tensordot(a9.T,y[1:],axes=(1,0)); return out
casW=lambda Js,As,y: -sum(act(J,a,act(J,a,y)) for J,a in zip(Js,As))
val=np.where((abs(cl-0.75)<1e-6)&(abs(cr)<1e-6))[0]
jets=np.where(((abs(cl-0.75)<1e-6)|(abs(cl-3.75)<1e-6))&(abs(cr-2)<1e-6))[0]
nc=len(val)+9*len(jets); B=np.zeros((10,1920,nc),dtype=complex); B[0,:,:len(val)]=U[:,val]
for b in range(9): B[1+b,:,len(val)+b*len(jets):len(val)+(b+1)*len(jets)]=U[:,jets]
Bf=B.reshape(19200,nc); G=Bf.conj().T@(casW(JL,aL,B)+np.pi*casW(JR,aR,B)).reshape(19200,nc); G=(G+G.conj().T)/2
ew,ev=np.linalg.eigh(G); sel=abs(ew-0.75)<1e-7
Yf=Bf@ev[:,sel]; k=Yf.shape[1]
# orthonormal basis adapted to value/jet split
Yv=Yf.copy(); Yv[1920:]=0; uu,ss,_=np.linalg.svd(Yv,full_matrices=False); Vb=uu[:,ss>1e-8]          # value part (12)
Yj=Yf-Vb@(Vb.conj().T@Yf); uu,ss,_=np.linalg.svd(Yj,full_matrices=False); Jb=uu[:,ss>1e-8]
Yo=np.hstack([Vb,Jb]); nv=Vb.shape[1]; print("dims value/jet:",nv,Jb.shape[1],flush=True)
N=ops['C']+eps*ops['M0']
def Tapp(yf,cq,cj):
    y=yf.reshape(10,1920,-1); out=N@y
    for a in range(9): out[0]+=cj*(S[a]@y[1+a])
    for b in range(9): out[1+b]+=cq*(Q[b]@y[0])
    return out.reshape(19200,-1)
Sr=Yo.conj().T@(S13@Yo.reshape(10,1920,-1)).reshape(19200,-1)
def spec(c):
    Tr=Yo.conj().T@Tapp(Yo,c,c); x,vec=np.linalg.eig(np.linalg.solve(Sr,Tr)); return 2*x+1,vec
x,vec=spec(1.0)
frac=np.linalg.norm(vec[:nv],axis=0)**2/np.linalg.norm(vec,axis=0)**2
o=np.argsort(x.real)
print(f"cs={cs} eps={eps}: first-jet system, type (1/2,0): exponent, value-part weight fraction of its eigenvector")
for i in o: print(f"   {x[i]:.5f}   {frac[i]:.3e}")
# continuation in the coupling strength c (c=0: truncated value block + decoupled jets ; c=1: first-jet system); track the value-block eigenvalues
x0,v0=spec(0.0); f0=np.linalg.norm(v0[:nv],axis=0)**2/np.linalg.norm(v0,axis=0)**2
tr=[x0[i] for i in np.where(f0>0.5)[0]]; print("value-block exponents at c=0:",np.round(np.array(tr),5))
cur=np.array(tr)
for c in np.linspace(0,1,201)[1:]:
    xc,_=spec(c); new=[]
    for t in cur: new.append(xc[np.argmin(abs(xc-t))])
    cur=np.array(new)
    if abs(c*20-round(c*20))<1e-9 and round(c*20)%4==0: print(f"  c={c:.2f}:",np.round(cur,5),flush=True)
