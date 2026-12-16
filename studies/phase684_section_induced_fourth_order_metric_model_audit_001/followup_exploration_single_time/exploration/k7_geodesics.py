# Geodesic completeness, sampled [float]: Euler-Arnold flow of frame velocities v^C' = -Gam_{AB}^C v^A v^B on the solvable group.
# A finite-time blow-up of v = incomplete.  Exponential growth of v in the affine parameter is NOT incompleteness.
# Diagnostic: integrate to |v| = 1e6 and 1e12; finite-time blow-up <=> the affine time between the two thresholds is tiny
# compared with the time to the first (growth rate ~ |v|); exponential growth <=> comparable times per decade.
import numpy as np, sys
from core import *
from scipy.integrate import solve_ivp
def run(lam,ntr=25,seed=0,smax=3000.0):
    geo=Geo(lam,1.0); eta=geo.eta; Gu=np.einsum('abd,d->abd',geo.Gam,eta); rng=np.random.default_rng(seed)
    def f(s,v): return -np.einsum('abd,a,b->d',Gu,v,v)
    out={}
    for kind in ('timelike','null','spacelike'):
        for sgn in (+1,-1):
            cnt={'bounded/slow':0,'exponential':0,'finite-time':0}; rates=[]
            for tr in range(ntr):
                w=rng.normal(size=13); w/=np.linalg.norm(w)
                a={'timelike':rng.uniform(0.05,0.98),'null':1.0,'spacelike':rng.uniform(1.05,4)}[kind]
                v0=np.concatenate([a*w,[sgn*1.0]])
                e1=lambda s,v: np.linalg.norm(v)-1e6
                e2=lambda s,v: np.linalg.norm(v)-1e12
                e2.terminal=True
                sol=solve_ivp(f,[0,smax],v0,rtol=1e-9,atol=1e-12,events=[e1,e2],method='DOP853')
                if len(sol.t_events[1])==0: cnt['bounded/slow']+=1; continue
                s1=sol.t_events[0][0]; s2=sol.t_events[1][0]
                # exponential: s2-s1 ~ 6 decades/rate ; finite-time: s2-s1 ~ 1e-6
                if (s2-s1)<1e-3*max(s1,1e-9) or (s2-s1)<1e-4: cnt['finite-time']+=1
                else: cnt['exponential']+=1; rates.append(6*np.log(10)/(s2-s1))
            out[(kind,'future' if sgn>0 else 'past')]=(cnt,(min(rates),max(rates)) if rates else None)
    return out
for lam in [0.5,1.0,0.4,1/3,0.3,0.27]:
    print(f"lam={lam:.4f}")
    for k,(cnt,r) in run(lam).items(): print("   ",k,cnt," exponential growth rates of |v| per unit affine parameter (min,max):",None if r is None else np.round(r,4),flush=True)
