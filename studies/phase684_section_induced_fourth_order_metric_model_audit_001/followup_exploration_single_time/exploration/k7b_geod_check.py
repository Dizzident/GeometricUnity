# validation of the completeness diagnostic: (i) velocity inside the 3-dim totally geodesic slice (t, one Cartan direction, e_1):
# hand claim = R x hyperbolic plane = complete.  (ii) same plus a small generic perturbation.  (iii) conserved norm check.
import numpy as np
from core import *
from scipy.integrate import solve_ivp
geo=Geo(0.5,1.0); eta=geo.eta; Gu=np.einsum('abd,d->abd',geo.Gam,eta)
f=lambda s,v: -np.einsum('abd,a,b->d',Gu,v,v)
def go(v0,smax=200,label=""):
    e2=lambda s,v: np.linalg.norm(v)-1e10
    e2.terminal=True
    sol=solve_ivp(f,[0,smax],v0,rtol=1e-11,atol=1e-13,events=e2,method='DOP853',dense_output=True)
    v=sol.y[:,-1]; n0=(v0**2*eta).sum(); n1=(v**2*eta).sum()
    print(f"{label}: stopped at s={sol.t[-1]:.6f} status={sol.status} |v|_end={np.linalg.norm(v):.3e}  norm drift rel. to |v|^2: {abs(n1-n0)/max(1,np.linalg.norm(v)**2):.1e}")
    if sol.status==1:
        # 1/|v| against s near the end: linear to zero = finite-time blow-up
        ss=sol.t[-1]-np.array([1e-1,1e-2,1e-3,1e-4]); ss=ss[ss>0]
        print("     |v| * (s_end - s) at s_end - s = 1e-1..1e-4:",[f"{np.linalg.norm(sol.sol(s))*(sol.t[-1]-s):.4f}" for s in ss])
        vv=sol.sol(sol.t[-1]-1e-3); w=vv**2; print("     velocity weights near the end: base %.3f roots %.3f cartan %.3f time %.3f"%(w[:4].sum()/w.sum(),w[4:10].sum()/w.sum(),w[10:13].sum()/w.sum(),w[13]/w.sum()))
v=np.zeros(14); v[0]=0.5; v[13]=-1; go(v,label="(i) e_1 + past time, in the 3-dim slice")
v=np.zeros(14); v[0]=0.5; v[13]=+1; go(v,label="(i') e_1 + future time")
rng=np.random.default_rng(5)
v=np.zeros(14); v[0]=0.5; v[13]=-1; v[:13]+=1e-3*rng.normal(size=13); go(v,label="(ii) perturbed by 1e-3")
v=np.zeros(14); v[13]=-1; v[4:13]=0.3*rng.normal(size=9); go(v,label="(iii) no base velocity (fibre R x S, complete by product structure)")
v=np.zeros(14); v[13]=-1; v[0]=0.3; v[1]=0.2; go(v,label="(iv) two base components, past")
v=np.zeros(14); v[13]=-1; v[0]=0.3; v[4]=0.2; go(v,label="(v) e_1 + root vector E_01, past")
