# One-forms on Y(13,1): Hodge-de Rham Laplacian on N-invariant waves (contains the Maxwell branches plus the scalar branch twice).
import numpy as np, sys, scipy.linalg as sla
from core import *
np.set_printoptions(linewidth=220,precision=7,suppress=True)
def hodge(geo,mu):
    n=14; eta=geo.eta; Lam=geo.Lam
    D=[mu[a]*np.eye(n)-Lam[a].T for a in range(n)]          # nabla_a on covector components
    box=sum(eta[a]*(D[a]@D[a]-sum(geo.Gam[a,a,d]*eta[d]*D[d] for d in range(n))) for a in range(n))
    Ric=geo.ricci()      # Ric[b,d] lower; (Ric a)_b = Ric[b,d] eta_d a_d
    return box-Ric@np.diag(eta)       # (nabla^2 - Ric) a = 0  <=> (d delta + delta d) a = 0
def branches(geo,nu):
    rho=geo.rho; n=14
    def P(x):
        mu=np.zeros(n,complex); mu[10:13]=-rho[10:13]+1j*np.array(nu); mu[13]=-rho[13]+x; return hodge(geo,mu)
    P0=P(0); Pp=P(1); Pm=P(-1); P2=(Pp+Pm)/2-P0; P1=(Pp-Pm)/2
    A=np.block([[np.zeros((n,n)),np.eye(n)],[-P0,-P1]]); B=np.block([[np.eye(n),np.zeros((n,n))],[np.zeros((n,n)),P2]])
    x,V=sla.eig(A,B); return x,V[:n]
for lam,L in [(0.5,1.0),(0.4,1.0),(0.75,1.0)]:
    geo=Geo(lam,L); print(f"\n== lam={lam} L={L}; scalar edge (10lam-3)/(2(4lam-1)) = {(10*lam-3)/(2*(4*lam-1)):.6f}; spinor edge 0.3125; 1/N={1/(4*L*(4*lam-1)):.6f}")
    for nu in [[0,0,0],[0.7,0,0],[0,0.7,0],[0.3,-0.5,0.2],[2,1,-3],[20,7,-11]]:
        x,V=branches(geo,nu); n2=sum(t*t for t in nu)
        m2=-(x**2)-n2      # omega^2 - |nu|^2 with x = i omega
        order=np.argsort(m2.real); 
        print(f"  nu={nu}: max|Re x|={abs(x.real).max():.2e};  omega^2-|nu|^2 (28 roots, +-pairs):",np.round(np.sort(m2.real)[::2],6), " max |Im(m2)|:",f"{abs(m2.imag).max():.1e}")
        if nu==[0.3,-0.5,0.2] or nu==[0,0,0]:
            for j in order[::2]:
                v=V[:,j]; w=abs(v)**2; w/=w.sum()
                print(f"      m2={m2[j].real:9.6f}  weight base {w[:4].sum():.3f} roots {w[4:10].sum():.3f} cartan {w[10:13].sum():.3f} time {w[13]:.3f}")
