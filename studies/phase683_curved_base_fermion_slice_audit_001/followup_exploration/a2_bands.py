# Tempered plane-wave exponents x_j(nu) of Phi = e^tau A  (lambda_shape = rho + i nu), and the "jets dropped" reference.
import sys; from xlib import *
cs=int(sys.argv[1])
geo,op,ops=build(cs); z=np.load(f"{HERE}/mblocks_cs{cs}.npz"); Ps=[z[k] for k in z.files]
S13=ops['S'][9]
def match(a,b,tol=1e-7):
    b=list(b); c=0
    bb=np.array(b)
    used=np.zeros(len(bb),bool)
    for x in a:
        d=np.abs(bb-x); d[used]=9; j=d.argmin()
        if d[j]<tol: used[j]=True; c+=1
    return c
def tr(nu): nu=np.array(nu,float); return nu-nu.mean()
rng=np.random.default_rng(7)
for eps in [0.0, 0.0079707599, 0.0148398281]:
    print(f"\n===== cs={cs} eps={eps}")
    # reference: shape part dropped entirely (the slice truncation at u=0, on all of V)
    x0=2*np.linalg.eigvals(np.linalg.solve(S13,ops['C']+eps*ops['M0']))+1
    u,cnt=np.unique(np.round(x0,7),return_counts=True)
    print("truncated (all of V) distinct exponents of Phi, multiplicity:"); 
    for a,b in zip(u,cnt): print("   ",a,b)
    print("  check vs formula: 105eps=",105*eps," -3eps+-sqrt((102eps)^2-3)=",-3*eps+np.sqrt(complex((102*eps)**2-3)))
    # Weyl-invariance check of the tempered convention
    nu=tr(rng.normal(size=4)); nuw=nu[[2,0,3,1]]
    xa=np.concatenate(exps_full(geo,ops,RHO+1j*nu,eps,Ps)); xb=np.concatenate(exps_full(geo,ops,RHO+1j*nuw,eps,Ps))
    print("Weyl check: #common exponents at nu and permuted nu (of 1920):",match(xa,xb,1e-6), "; with WRONG shift (lambda=i nu):",
          match(np.concatenate(exps_full(geo,ops,1j*nu,eps,Ps)),np.concatenate(exps_full(geo,ops,1j*nuw,eps,Ps)),1e-6))
    print("flatness: #exponents common to two unrelated nu:",match(xa,np.concatenate(exps_full(geo,ops,RHO+1j*tr(rng.normal(size=4)),eps,Ps)),1e-6),
          " ; common with truncated set:",match(xa,x0,1e-6))
    # lines nu = t*nu0
    for nu0 in [tr([1,0,0,-1]),tr([1,-1,1,-1]),tr([3,1,-1,-3]),tr(rng.normal(size=4))]:
        print("  line nu0 =",np.round(nu0,3))
        for t in [0,0.01,0.03,0.1,0.3,1,3,10]:
            xs=np.concatenate(exps_full(geo,ops,RHO+1j*t*nu0,eps,Ps)); re=xs.real
            print(f"    t={t:5.2f}  Re x: min {re.min():9.4f} max {re.max():9.4f}  n(Re<-1e-6)={int((re<-1e-6).sum())} n(|Re|<1e-6)={int((abs(re)<1e-6).sum())} n(Re>1e-6)={int((re>1e-6).sum())}  smallest |Re x|>1e-6: {np.sort(abs(re[abs(re)>1e-6]))[:3]}", flush=True)
    np.save(f"{HERE}/xs_cs{cs}_eps{eps}.npy",xs)
