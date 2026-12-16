# x688 core: Y = Aff(4)/O(4) as the solvable group R^4 x| (upper triangular), left-invariant metric, signature (13,1).
# Frame order: 0-3 translations, 4-9 root vectors E_ij (i<j), 10-12 traceless diagonal, 13 scale-time (future = growing scale).
import numpy as np, itertools
OFF=[(0,1),(0,2),(0,3),(1,2),(1,3),(2,3)]
CART=[np.array(v,float) for v in ([1,1,-1,-1],[1,-1,1,-1],[1,-1,-1,1])]
def frame(lam=0.5,L=1.0):
    B=[]
    for i in range(4):
        M=np.zeros((5,5)); M[i,4]=1; B.append(M)
    for (i,j) in OFF:
        M=np.zeros((5,5)); M[i,j]=1/np.sqrt(2*L); B.append(M)
    for v in CART:
        M=np.zeros((5,5)); M[:4,:4]=np.diag(v)/(4*np.sqrt(L)); B.append(M)
    c=1/(4*np.sqrt(L*(4*lam-1)))
    M=np.zeros((5,5)); M[:4,:4]=-c*np.eye(4); B.append(M)     # x -> e^{-cs}x, g -> e^{+2cs} g
    return B
def gform(A,B,lam,L):
    h=A[:4,:4]+A[:4,:4].T; k=B[:4,:4]+B[:4,:4].T
    return A[:4,4]@B[:4,4]+L*(np.trace(h@k)-lam*np.trace(h)*np.trace(k))
class Geo:
    def __init__(s,lam=0.5,L=1.0):
        s.lam,s.L=lam,L; s.E=frame(lam,L); E=s.E; n=14
        G=np.array([[gform(E[a],E[b],lam,L) for b in range(n)] for a in range(n)])
        s.eta=np.diag(G).copy(); assert np.allclose(G,np.diag(s.eta)) and np.allclose(abs(s.eta),1), G
        A=np.array([e.ravel() for e in E]).T
        def comp(M):
            x,res,_,_=np.linalg.lstsq(A,M.ravel(),rcond=None); assert np.allclose(A@x,M.ravel()); return x
        c=np.zeros((n,n,n))
        for a in range(n):
            for b in range(n): c[a,b]=comp(E[a]@E[b]-E[b]@E[a])
        s.c=c; eta=s.eta
        # Koszul: Gam[a,b,d] = <nabla_a e_b, e_d>
        Gam=np.zeros((n,n,n))
        for a in range(n):
            for b in range(n):
                for d in range(n):
                    Gam[a,b,d]=0.5*(c[a,b,d]*eta[d]-c[b,d,a]*eta[a]+c[d,a,b]*eta[b])
        s.Gam=Gam
        s.Lam=np.array([[[Gam[a,b,d]*eta[d] for b in range(n)] for d in range(n)] for a in range(n)])  # Lam[a][d,b]: nabla_a e_b = Lam[a][d,b] e_d
        s.rho=np.array([-0.5*sum(eta[a]*Gam[a,a,b] for a in range(n))*1.0 for b in range(n)])  # lower-index: Box on waves = eta(mu+rho)^2 - eta rho^2 with rho^b = eta_b * this
    def ricci(s):
        n=14; Lam=s.Lam; c=s.c
        Ric=np.zeros((n,n))
        # R(a,b)e_d = [Lam_a,Lam_b] e_d - c[a,b,k] Lam_k e_d ; Ric(b,d) = sum_a (R(a,b) e_d)^a
        for a in range(n):
            for b in range(n):
                R=Lam[a]@Lam[b]-Lam[b]@Lam[a]-sum(c[a,b,k]*Lam[k] for k in range(n))
                Ric[b,:]+=R[a,:]
        return Ric
def gammas(eta):
    """Gamma_A Gamma_B + Gamma_B Gamma_A = 2 eta_AB (lower index = our own convention), 128x128."""
    sx=np.array([[0,1],[1,0]],dtype=complex); sy=np.array([[0,-1j],[1j,0]]); sz=np.diag([1.0+0j,-1]); I2=np.eye(2)
    Gs=[]
    for k in range(7):
        for sg in (sx,sy):
            M=np.array([[1.0+0j]])
            for q in range(7): M=np.kron(M, sz if q<k else (sg if q==k else I2))
            Gs.append(M)
    return [Gs[a]*(1 if eta[a]>0 else 1j) for a in range(14)]
def spin_conn(geo,g):
    """Omega_A with [Omega_A, Gamma^B] = -Gam_{A C}^B Gamma^C  (Gamma^B = eta_B Gamma_B)."""
    n=14; eta=geo.eta; Om=[]
    for a in range(n):
        S=np.zeros((128,128),dtype=complex)
        for b in range(n):
            for d in range(n):
                if b!=d and abs(geo.Gam[a,b,d])>1e-14: S+=-0.25*geo.Gam[a,b,d]*eta[b]*eta[d]*(g[b]@g[d])
        Om.append(S)
    return Om
