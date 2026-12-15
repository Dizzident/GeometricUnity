import sys; from xlib import *
cs=1; geo,op,ops=build(cs); z=np.load(f"{HERE}/mblocks_cs{cs}.npz"); Ps=[z[k] for k in z.files]
f=lambda eps,nu=np.zeros(4): np.concatenate(exps_full(geo,ops,RHO+1j*nu,eps,Ps)).real.max()
lo,hi=0.005,0.006
for i in range(22):
    m=(lo+hi)/2
    if f(m)>1e-5: lo=m
    else: hi=m
print("recorded sign: threshold of the constant at nu=0 where the last off-axis tempered exponent reaches the axis: eps_th in [%.7f,%.7f], 1/eps_th ~ %.3f"%(lo,hi,2/(lo+hi)))
e1=lo-2e-4
print("Re max^2 at eps_th-2e-4, -4e-4:",f(e1)**2,f(lo-4e-4)**2," (linear in eps^2 or eps? ratio)",f(lo-4e-4)**2/f(e1)**2)
rng=np.random.default_rng(5)
for epsv in [lo+1e-4, lo+5e-4]:
    mx=0
    for r in [0.02,0.05,0.1,0.2,0.3,0.5,0.8]:
        for t in range(4):
            nu=rng.normal(size=4); nu-=nu.mean(); nu*=r/np.linalg.norm(nu); mx=max(mx,f(epsv,nu))
    print(f"just above threshold eps={epsv:.6f}: max Re x over 28 small-nu samples: {mx:.2e}")
x=np.concatenate(exps_full(geo,ops,RHO,0.0,Ps)); print("eps=0, nu=0 off-axis exponents:",np.unique(np.round(x[abs(x.real)>1e-6],6),return_counts=True))
