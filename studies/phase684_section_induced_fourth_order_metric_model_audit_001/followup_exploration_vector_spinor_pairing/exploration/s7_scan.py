# s6: vector-spinor ALONE (nu dropped: an assumption of ours) on the homogeneous Y in (13,1): E^j = gamma^{jab}(D_a + S_a) zeta_b.
# Exact waves on the abelian quotient (legs 10..13), tempered: mu = -rho + i nu, mu_t = -rho_t + x  (conventions of x688).
# For each member: conserved Lorentz-invariant form F (F A^a Hermitian, F N0 anti-Hermitian), number of propagating components
# (finite eigenvalues x of the pencil A^t x + K), how many x are off the imaginary axis, signature of Q = F A^t on the propagating space.
# s7 = s6 with members from the command line and small/zero shape momentum.  usage: python3 s7_scan.py lam c:0.3 tau:0.05 ...
import sys, numpy as np, scipy.linalg as sla
from lib import *
lam=float(sys.argv[1]); n=14
geo=Geo(lam,1.0); eta=geo.eta; assert eta[13]==-1; g=gammas(eta,1); gr=[eta[a]*g[a] for a in range(n)]; Om=spin_conn(geo,g); Lam=geo.Lam; I=np.eye(128)
Ric=geo.ricci(); ev=np.diag(Ric)*eta; Gd=ev-ev.sum()/2
rho=np.array([-0.5*sum(eta[a]*geo.Gam[a,a,b] for a in range(n)) for b in range(n)])
print(f"lam={lam}; rho on legs 10..13: {np.round(rho[10:],6)}; Einstein tensor/G (4|9|1): {Gd[[0,4,13]]}")
def tri(j,a,b): return gr[j]@gr[a]@gr[b]
def symb(a):
    M=np.zeros((1792,1792),dtype=complex)
    for j in range(n):
        for b in range(n):
            if len({j,a,b})==3: M[j*128:(j+1)*128,b*128:(b+1)*128]=tri(j,a,b)
    return M
A=[symb(a) for a in range(n)]
def zeroth(S):
    M=np.zeros((1792,1792),dtype=complex)
    for j in range(n):
        for b in range(n):
            acc=np.zeros((128,128),dtype=complex)
            for a in range(n):
                if len({j,a,b})==3: acc+=tri(j,a,b)@(Om[a]+S[a])
                for bp in range(n):
                    if Lam[a][b,bp]!=0 and len({j,a,bp})==3: acc-=Lam[a][b,bp]*tri(j,a,bp)
            M[j*128:(j+1)*128,b*128:(b+1)*128]=acc
    return M
beta=g[13]
F1=np.kron(np.eye(n),beta); F2=np.zeros((1792,1792),dtype=complex)
for a in range(n):
    for b in range(n): F2[a*128:(a+1)*128,b*128:(b+1)*128]=beta@gr[a]@g[b]
basis=[F1,1j*F1,F2,1j*F2]
def forms(N0):
    rows=[]
    for F in basis:
        r=[(F@A[a]-(F@A[a]).conj().T).ravel()[::89] for a in (0,4,10,13)]+[(F@N0+(F@N0).conj().T).ravel()[::89]]
        r=np.concatenate(r); rows.append(np.concatenate([r.real,r.imag]))
    Rw=np.array(rows); w,vv=np.linalg.eigh(Rw@Rw.T); return vv[:,w<1e-9*w.max()]
def sig(e,tol=1e-8):
    s=abs(e).max(); return int((e>tol*s).sum()),int((e<-tol*s).sum()),int((abs(e)<=tol*s).sum())
members=[]
for spec in sys.argv[2:]:
    kind,val=spec.split(':'); val=complex(val); val=val.real if val.imag==0 else val
    if kind=='c': members.append((f"S = c gamma_a, c = {val}",[val*g[a] for a in range(n)]))
    if kind=='tau': members.append((f"S_a = tau G_a gamma_a (recorded leading link form), tau = {val}",[val*Gd[a]*g[a] for a in range(n)]))
rng=np.random.default_rng(6)
nus=[np.array([0.02,0.01,-0.03]),np.array([0.0,0.0,0.0]),np.array([0.6,0.2,-0.9])]
for label,S in members:
    N0=zeroth(S)-sum(rho[a]*A[a] for a in range(10,14))
    ns=forms(N0)
    print(f"\n{label}: conserved forms in the 2-parameter Lorentz-invariant family: {ns.shape[1]}",flush=True)
    if ns.shape[1]==0: continue
    F=sum(cf*B for cf,B in zip(ns[:,0],basis)); Q=F@A[13]; assert abs(Q-Q.conj().T).max()<1e-9
    print("   form coefficients (F1, iF1, F2, iF2):",np.round(ns[:,0],4)," signature of Q on all components:",sig(np.linalg.eigvalsh(Q)))
    for nu in nus:
        K=N0+1j*sum(nu[i]*A[10+i] for i in range(3))
        w,vr=sla.eig(-K,A[13])
        fin=np.isfinite(w)&(abs(w)<1e6); x=w[fin]; V=vr[:,fin]
        V=V/np.linalg.norm(V,axis=0)
        # orthonormal basis of the propagating space
        uu,ss,_=np.linalg.svd(V,full_matrices=False); r=int((ss>1e-8*ss[0]).sum()); Bq=uu[:,:r]
        e=np.linalg.eigvalsh(Bq.conj().T@Q@Bq)
        off=int((abs(x.real)>1e-6*(1+abs(x))).sum())
        print(f"   nu={nu}: finite x: {fin.sum()}, span {r}; off the imaginary axis: {off} (max |Re x| = {abs(x.real).max():.4f}); signature of Q on the propagating space (+,-,0): {sig(e)}",flush=True)
