# Item 4(d): next harmonic (16 of so(5)), 48-dim reduced system: block structure and end counts.
import numpy as np, scipy.linalg as sla
np.set_printoptions(linewidth=220, precision=4, suppress=True)
def blocks(mats):
    n=mats[0].shape[0]; rows=[np.kron(np.eye(n),a.T)-np.kron(a,np.eye(n)) for a in mats]
    Q=sum(R.conj().T@R for R in rows); ew,ev=np.linalg.eigh(Q); ns=ev[:,ew<1e-7*abs(ew).max()]
    rng=np.random.default_rng(7); X=(ns@(rng.normal(size=ns.shape[1])+1j*rng.normal(size=ns.shape[1]))).reshape(n,n)
    w,V=np.linalg.eig(X)
    # group eigenvalues
    order=np.argsort(w.real); groups=[]; 
    for k in order:
        for g in groups:
            if abs(w[g[0]]-w[k])<1e-6*abs(w).max(): g.append(k); break
        else: groups.append([k])
    return ns.shape[1],[V[:,g] for g in groups]
for tag,cs in [("cs-1_e1_og1_h16",-1),("cs1_e1_og1_h16",1)]:
    d=np.load(f"red_{tag}.npz"); K,M0,M1,B=d['K'],d['M0'],d['M1'],d['B']; n=K.shape[0]
    print("=====",tag,"dim",n)
    cd,gr=blocks([K,M0,M1,B]); print("commutant dim",cd,"; generic commutant element eigenspace dims",[g.shape[1] for g in gr])
    print("eig(M1):",np.unique(np.round(np.linalg.eigvals(M1),3),return_counts=True))
    print("eig(M0):",np.unique(np.round(np.linalg.eigvals(M0),3),return_counts=True))
    print("eig(B):",np.unique(np.round(np.linalg.eigvals(B),3),return_counts=True))
    for gi,Vg in enumerate(gr):
        P=np.linalg.pinv(Vg); r=lambda A:P@A@Vg
        k,m0,m1,b=r(K),r(M0),r(M1),r(B)
        for eps in [0.004,0.008,0.012]:
            reg=np.linalg.eigvals(k+eps*m0); nreg=(reg.real<-1e-9).sum(); nmarg=(abs(reg.real)<=1e-9).sum()
            cnt=[]
            for u in [1e4,1e6,1e8]:
                ev=np.linalg.eigvals(k+eps*(m0-u*m1)+np.sqrt(u)*b); cnt.append(((ev.real>1e-7).sum(),(abs(ev.real)<=1e-7).sum()))
            print(f" block {gi} dim {Vg.shape[1]} eps={eps}: regular end decaying {nreg} (marginal {nmarg}); irregular end decaying (adiabatic count at u=1e4,1e6,1e8; (decaying, marginal)) {cnt}")
        if gi==0: print("   regular-end exponents (eps=0.008):",np.round(np.sort_complex(np.linalg.eigvals(k+0.008*m0)),4))
