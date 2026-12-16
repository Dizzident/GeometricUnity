import numpy as np, sys
from core import *
np.set_printoptions(linewidth=220,precision=6,suppress=True)
for lam,L in [(0.5,1.0),(0.5,2.5),(1/3,1.0),(0.3,1.0),(0.7,1.3)]:
    g=Geo(lam,L); Ric=g.ricci(); assert np.allclose(Ric,Ric.T)
    ev=np.diag(Ric)*g.eta; assert np.allclose(Ric,np.diag(np.diag(Ric)))
    R=sum(ev); W=1/(4*lam-1)
    print(f"lam={lam:.4f} L={L}: eta={g.eta.astype(int)}  Ric/G: base {ev[:4]*L} roots {ev[4:10]*L} cartan {ev[10:13]*L} time {ev[13]*L}  R*L={R*L:.6f}")
    print("    expected W/4, -5/4, W/4 =",W/4,-1.25,W/4,"; Einstein/G * L:",(ev[0]-R/2)*L,(ev[4]-R/2)*L,(ev[13]-R/2)*L)
    print("    rho (lower index; frame comps 10..13):",g.rho[10:], " others zero:",np.allclose(g.rho[:10],0),
          " |rho_S|^2 - rho_t^2 =",sum(g.rho[10:13]**2)-g.rho[13]**2, " expected (10lam-3)/(2(4lam-1))/L =",(10*lam-3)/(2*(4*lam-1))/L)
    # unimodularity / trace of ad
    trad=np.array([sum(g.c[a,b,b] for b in range(14)) for a in range(14)]); print("    tr ad:",trad[10:], "(others zero:",np.allclose(trad[:10],0),")")
    # derived algebra / Killing-type facts
    # second fundamental form of the R^4 leaves: <nabla_a e_b, e_k>, a,b base
    K=g.Gam[:4,:4,:]; print("    second fund. form of base leaves along time: ",np.diag(K[:,:,13]), " mean curvature vector comps (cartan,time):",[np.trace(K[:,:,k]) for k in range(10,14)])
    # is fibre (legs 4..13) totally geodesic? <nabla_v w, base>=0
    print("    fibre totally geodesic:",np.allclose(g.Gam[4:,4:,:4],0), "; time x Cartan flat & totally geodesic:",np.allclose(g.Gam[10:,10:,:10],0), np.allclose(g.c[10:,10:,:],0))
    print("    time field geodesic (nabla_t e_t = 0):",np.allclose(g.Gam[13,13,:],0)," ; nabla_A e_t (expansion tensor) diag:",np.round([g.Gam[a,13,a]*g.eta[a] for a in range(14)],6))
