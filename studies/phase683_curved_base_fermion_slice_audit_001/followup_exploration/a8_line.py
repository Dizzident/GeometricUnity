import sys; from xlib import *
cs=-1; eps=0.0079707599
geo,op,ops=build(cs); z=np.load(f"{HERE}/mblocks_cs{cs}.npz"); Ps=[z[k] for k in z.files]
nu0=np.array([1,0,0,-1.0]); out=[]
for t in np.concatenate([np.linspace(0.3,0.9,25)]):
    x=np.concatenate(exps_full(geo,ops,RHO+1j*t*nu0,eps,Ps)); re=np.sort(x.real[x.real>1e-9])
    big=re[re>0.03]; out.append((t,re.max(),len(big),big.min() if len(big) else 0,(re<=0.03).sum()))
    print(f"t={t:.3f} max Re={re.max():.5f}  count(Re>0.03)={len(big)} smallest of those={big.min() if len(big) else 0:.5f}  count(0<Re<=0.03)={(re<=0.03).sum()}",flush=True)
