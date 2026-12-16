# Plain spinor (128) on Y in (13,1): N-invariant waves e^{mu(log a)}; frequencies at tempered shape parameter nu.
import numpy as np, sys
from core import *
np.set_printoptions(linewidth=220,precision=8,suppress=True)
def setup(lam,L):
    geo=Geo(lam,L); g=gammas(geo.eta); eta=geo.eta; gu=[eta[a]*g[a] for a in range(14)]
    Om=spin_conn(geo,g)
    # covariance check
    err=0
    for a in range(14):
        for b in range(14):
            lhs=Om[a]@gu[b]-gu[b]@Om[a]; rhs=-sum(geo.Gam[a,c,b]*eta[b]*gu[c] for c in range(14)); err=max(err,abs(lhs-rhs).max())
    C=sum(gu[a]@Om[a] for a in range(14))
    T=C-sum(geo.rho[a]*gu[a] for a in range(14))     # D = Gamma^A (mu_A + rho_A) + T on waves
    return geo,g,gu,Om,C,T,err
def freqs(geo,gu,T,nu):
    """omega: (mu_t+rho_t) = i omega, proper-time frequency; nu = 3 comps along orthonormal Cartan legs 10..12."""
    H=gu[13]@(1j*sum(nu[k]*gu[10+k] for k in range(3))+T)
    return H
if __name__=="__main__":
  for lam,L in [(0.5,1.0),(0.5,3.0),(0.4,1.0),(0.7,1.0),(1.0,1.0)]:
    geo,g,gu,Om,C,T,err=setup(lam,L)
    print(f"\n== lam={lam} L={L}  spin-connection covariance defect {err:.1e}")
    # Lichnerowicz check on waves: D^2 = Box_spinor - R/4 ; check D(mu)^2 against (nabla^A nabla_A - R/4) symbol
    rng=np.random.default_rng(1); mu=np.zeros(14,complex); mu[10:]=rng.normal(size=4)+1j*rng.normal(size=4)
    eta=geo.eta
    nab=[mu[a]*np.eye(128)+Om[a] for a in range(14)]
    box=sum(eta[a]*(nab[a]@nab[a]-sum(geo.Gam[a,a,d]*eta[d]*nab[d] for d in range(14))) for a in range(14))
    D=sum(gu[a]@nab[a] for a in range(14)); R=np.trace(geo.ricci()@np.diag(eta))
    print("   Lichnerowicz defect |D^2 - (Box - R/4)|:",abs(D@D-(box-R/4*np.eye(128))).max(), " R*L=",R*L)
    H0=freqs(geo,gu,T,[0,0,0]); print("   H anti-Hermitian:",abs(H0+H0.conj().T).max())
    for nu in [[0,0,0],[0.3,0,0],[0,0.3,0],[0,0,0.3],[1,0,0],[0.5,-0.2,0.7],[2,1,-1],[10,3,-4]]:
        w=np.linalg.eigvalsh(-1j*freqs(geo,gu,T,nu)); u,cnt=np.unique(np.round(w**2*L,7),return_counts=True)
        n2=sum(x*x for x in nu)
        print(f"   nu={nu}: omega^2 L values (mult): {list(zip(u.tolist(),cnt.tolist()))[:10]}{' ...' if len(u)>10 else ''}   |nu|^2 L={n2*L:.6f}  min omega^2 L - |nu|^2 L = {u.min()-n2*L:.7f}")
