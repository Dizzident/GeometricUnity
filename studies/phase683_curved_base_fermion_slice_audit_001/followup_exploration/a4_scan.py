# (1) every scaling weight admits solutions (pencil in a shape parameter); (2) symmetry x -> -conj(x); (3) eps-scan, recorded sign; (4) 2D filling of the tempered exponent set.
import sys; from xlib import *
cs=int(sys.argv[1]); mode=sys.argv[2]
geo,op,ops=build(cs); z=np.load(f"{HERE}/mblocks_cs{cs}.npz"); Ps=[z[k] for k in z.files]; S=ops['S']; S13=S[9]
def tr(nu): nu=np.array(nu,float); return nu-nu.mean()
def allx(nu,eps): return np.concatenate(exps_full(geo,ops,RHO+1j*np.asarray(nu),eps,Ps))
def clusters(x,tol=1e-5):
    u,c=np.unique(np.round(x/tol)*tol,return_counts=True); return u,c
rng=np.random.default_rng(11)
if mode=="w":
    eps=0.0079707599; N=ops['C']+eps*ops['M0']
    nu1=tr(rng.normal(size=4)); nu0=tr([1,0.3,-0.4,-0.9])
    P=1j*sum(np.dot(nu0,np.diag(Xfib(geo,a)))*S[a-4] for a in (10,11,12)); print("cond of the shape-direction symbol P:",np.linalg.cond(P))
    xt=-3*eps+1j*np.sqrt(3-(102*eps)**2)
    for name,x in [("truncated decaying exponent",xt),("truncated growing exponent 105 eps",105*eps),("x=0",0),("random",0.37-1.21j),("random",-2.2+0.4j),("random",5.1+3.3j)]:
        A=N+shape_part(geo,ops,RHO+1j*nu1)-((x-1)/2)*S13
        mu,vec=np.linalg.eig(-np.linalg.solve(P,A))
        j=np.argmin(abs(mu.imag)); 
        # verify one solution: d(lambda) v = 0 with lambda = rho + i(nu1+mu nu0) - ((x-1)/2)*(1,1,1,1)... lambda(I/4) = -x_A/2
        k=np.argmin(abs(mu)); lam=RHO+1j*(nu1+mu[k]*nu0)-((x-1)/2)*np.ones(4)
        r=np.linalg.norm(dmat(geo,ops,lam,eps)@vec[:,k])/np.linalg.norm(vec[:,k])
        print(f"  target x={x:.6f} ({name}): {len(mu)} finite shape parameters mu (max|mu|={abs(mu).max():.2f}); closest to real: Im mu={mu[j].imag:.2e}; residual |d(lam)v|/|v| of one solution: {r:.1e}",flush=True)
if mode=="sym":
    for eps in [0.0,0.002,0.0079707599]:
        nu=tr(rng.normal(size=4)); x=allx(nu,eps); y=-x.conj()
        d=np.abs(x[:,None]-y[None,:]).min(axis=1); d2=np.abs(x[:,None]-x.conj()[None,:]).min(axis=1); d3=np.abs(x[:,None]+x[None,:]).min(axis=1)
        print(f"eps={eps}: max distance of an exponent to the set -conj(spectrum): {d.max():.2e}; to conj(spectrum): {d2.max():.2e}; to -spectrum: {d3.max():.2e}",flush=True)
if mode=="epsscan":
    print("recorded/other sign cs=",cs,": max Re x and count off-axis over tempered samples, as a function of eps")
    nus=[np.zeros(4)]+[tr(rng.normal(size=4))*r for r in (0.05,0.2,0.5,1.0,3.0)]
    for eps in [0,0.0005,0.001,0.002,0.003,0.004,0.0043,0.0044,0.0045,0.005,0.006,0.008,0.010,0.013,0.0148,0.02]:
        row=[]
        for nu in nus:
            x=allx(nu,eps); row.append((x.real.max(),int((x.real>1e-6).sum())))
        print(f"  eps={eps:7.4f} 1/eps={1/eps if eps else float('inf'):8.2f} :"," ".join(f"{a:8.5f}({b:4d})" for a,b in row),flush=True)
if mode=="fill":
    eps=float(sys.argv[3]); ns=int(sys.argv[4]); allr=[]; maxre=[]; nneg=[]
    for i in range(ns):
        r=10**rng.uniform(-2,1); nu=tr(rng.normal(size=4)); nu*=r/np.linalg.norm(nu)
        x=allx(nu,eps); allr.append(x); maxre.append((r,x.real.max(),int((x.real<-1e-6).sum()),np.sort(x.real[x.real>1e-6])[:1]))
    X=np.concatenate(allr); np.save(f"{HERE}/fill_cs{cs}_eps{eps}.npy",X)
    print(f"cs={cs} eps={eps}: {ns} tempered samples, {len(X)} exponents; Re x range [{X.real.min():.4f},{X.real.max():.4f}], Im x range [{X.imag.min():.3f},{X.imag.max():.3f}]")
    off=X[abs(X.real)>1e-6]; print("  fraction off the imaginary axis:",len(off)/len(X))
    if len(off):
        h,e=np.histogram(abs(off.real),bins=[1e-6,1e-5,1e-4,1e-3,3e-3,1e-2,3e-2,0.1,0.2,0.3,0.4,0.5,0.6,0.7,0.8,0.9,1.0,1.5]); print("  histogram of |Re x| (off-axis):",list(zip(np.round(e[:-1],6),h)))
        H,xe,ye=np.histogram2d(off.real,off.imag,bins=[np.linspace(-1,1,41),np.linspace(-4,4,41)]); print("  occupied cells of a 40x40 grid on [-1,1]x[-4,4] in the x-plane:",int((H>0).sum()),"of 1600")
    print("  n_decaying(nu) over samples: min",min(m[2] for m in maxre),"max",max(m[2] for m in maxre), "distinct values:",sorted(set(m[2] for m in maxre))[:40])
    # the exponents at nu=0
    x0=allx(np.zeros(4),eps); u,c=clusters(x0); print("  nu=0 distinct exponents (mult):",", ".join(f"{complex(a):.5f}({b})" for a,b in zip(u,c)))
