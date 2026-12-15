import sys; from xlib import *
cs=-1; eps=0.0079707599
geo,op,ops=build(cs); z=np.load(f"{HERE}/mblocks_cs{cs}.npz"); Ps=[z[k] for k in z.files]; S=ops['S']; rh=ops['rh']; S13=S[9]
N=ops['C']+eps*ops['M0']
tr=lambda nu:(np.array(nu,float)-np.mean(nu))
# (i) large-nu trend of the decay rates (other sign)
for nu0 in [tr([1,0,0,-1]),tr([1,-1,1,-1])]:
    for t in [10,30,100,300]:
        x=np.concatenate(exps_full(geo,ops,RHO+1j*t*nu0,eps,Ps)); re=x.real
        pos=np.sort(re[re>1e-9]); print(f"nu0={nu0} t={t}: max Re x={re.max():.3e}  max/eps={re.max()/eps:.4f}  median positive Re={np.median(pos):.2e}  count Re>1e-9: {len(pos)}  (t*max Re={t*re.max():.4f})",flush=True)
# (ii) curvature source on the value space of the lowest type: smallest singular value of F -> (Q_b F)_b
X=[Xfib(geo,a) for a in range(4,14)]
rho_so4=lambda M: sum(M[i,j]*rh[k] for k,(i,j) in enumerate(OFF)); comm=lambda A,B:A@B-B@A
Q=[-0.5*sum(S[a]@rho_so4(comm(X[b],X[a])) for a in range(9)) for b in range(9)]
JL=[0.5*(rh[0]+rh[5]),0.5*(rh[1]-rh[4]),0.5*(rh[2]+rh[3])]; JR=[0.5*(rh[0]-rh[5]),0.5*(rh[1]+rh[4]),0.5*(rh[2]-rh[3])]
CLv=-sum(J@J for J in JL); CRv=-sum(J@J for J in JR); T0=CLv+np.pi*CRv; wv,U=np.linalg.eigh((T0+T0.conj().T)/2)
val=np.where(abs(wv-0.75)<1e-6)[0].tolist()+np.where(abs(wv-0.75*np.pi)<1e-6)[0].tolist(); Uv=U[:,val]; print("value space dim",Uv.shape[1])
Qs=np.vstack([q@Uv for q in Q]); sv=np.linalg.svd(Qs,compute_uv=False); print("singular values of the stacked curvature source F->(Q_b F) on the 24-dim value space: min %.4f max %.4f"%(sv.min(),sv.max()))
# can a symmetric second jet absorb it?  sum_a S_a J2_ab = -Q_b F : per b this needs -Q_b F in the range of [S_0..S_8] (always, S_a invertible) -> yes; record only.
# (iii) relative size of the dropped term on exact tempered solutions: |sum_9 S_a J_a| / |N F|
rng=np.random.default_rng(2)
for r in [0.1,1.0,5.0]:
    nu=tr(rng.normal(size=4)); nu*=r/np.linalg.norm(nu); sh=shape_part(geo,ops,RHO+1j*nu)
    xs,vec=np.linalg.eig(np.linalg.solve(S13,N+sh)); rat=np.linalg.norm(sh@vec,axis=0)/np.linalg.norm(N@vec,axis=0)
    print(f"|nu|={r}: ratio |dropped normal-derivative term|/|N F| over the 1920 tempered solutions: min {rat.min():.3f} median {np.median(rat):.3f} max {rat.max():.3f}")
