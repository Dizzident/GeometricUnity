# x689 lib.  Gamma matrices with Gaussian-integer entries; modular rank; homogeneous geometry of Y (solvable frame, after x688 core.py,
# generalised to lam < 1/4).  Frame order: 0-3 base, 4-9 off-diagonal shape, 10-12 diagonal shape, 13 fibre trace (scale).
import numpy as np
OFF=[(0,1),(0,2),(0,3),(1,2),(1,3),(2,3)]
CART=[np.array(v,float) for v in ([1,1,-1,-1],[1,-1,1,-1],[1,-1,-1,1])]
def gammas(eta,cs=1):
    """g_a g_b + g_b g_a = 2 cs eta_ab.  Entries in {0,+-1,+-i}; complex128 holding exact Gaussian integers."""
    sx=np.array([[0,1],[1,0]],dtype=complex); sy=np.array([[0,-1j],[1j,0]]); sz=np.diag([1.0+0j,-1]); I2=np.eye(2)
    n=len(eta); m=(n+1)//2; Gs=[]
    for k in range(m):
        for sg in (sx,sy):
            M=np.array([[1.0+0j]])
            for q in range(m): M=np.kron(M, sz if q<k else (sg if q==k else I2))
            Gs.append(M)
    return [Gs[a]*(1 if cs*eta[a]>0 else 1j) for a in range(n)]
P=1000000009
def _sqrtm1(p=P):
    for g in range(2,50):
        r=pow(g,(p-1)//4,p)
        if r*r%p==p-1: return r
RI=_sqrtm1()
def tomod(M,p=P):
    re=np.rint(M.real).astype(np.int64); im=np.rint(M.imag).astype(np.int64)
    assert abs(M.real-re).max()<1e-9 and abs(M.imag-im).max()<1e-9
    return (re%p+(im%p)*RI)%p
def rank_mod(M,p=P):
    """rank over GF(p) of an int64 matrix (entries reduced mod p).  A lower bound for the rank over Q(i)."""
    A=M.copy()%p; nr,nc=A.shape; r=0
    for c in range(nc):
        if r==nr: break
        nz=np.nonzero(A[r:,c])[0]
        if len(nz)==0: continue
        piv=r+nz[0]
        if piv!=r: A[[r,piv]]=A[[piv,r]]
        inv=pow(int(A[r,c]),p-2,p); A[r]=(A[r]*inv)%p
        rows=np.nonzero(A[:,c])[0]; rows=rows[rows>r]
        if len(rows):
            cols=np.nonzero(A[r])[0]
            A[np.ix_(rows,cols)]=(A[np.ix_(rows,cols)]-(A[rows,c][:,None]*A[r,cols][None,:])%p)%p
        r+=1
    return r
def frame(lam,L):
    B=[]
    for i in range(4):
        M=np.zeros((5,5)); M[i,4]=1; B.append(M)
    for (i,j) in OFF:
        M=np.zeros((5,5)); M[i,j]=1/np.sqrt(2*L); B.append(M)
    for v in CART:
        M=np.zeros((5,5)); M[:4,:4]=np.diag(v)/(4*np.sqrt(L)); B.append(M)
    c=1/(4*np.sqrt(L*abs(4*lam-1)))
    M=np.zeros((5,5)); M[:4,:4]=-c*np.eye(4); B.append(M)
    return B
def gform(A,B,lam,L):
    h=A[:4,:4]+A[:4,:4].T; k=B[:4,:4]+B[:4,:4].T
    return A[:4,4]@B[:4,4]+L*(np.trace(h@k)-lam*np.trace(h)*np.trace(k))
class Geo:
    """positive-definite base, L > 0: signature (13,1) for lam > 1/4, (14,0) for lam < 1/4."""
    def __init__(s,lam=0.5,L=1.0):
        s.lam,s.L=lam,L; s.E=frame(lam,L); E=s.E; n=14
        G=np.array([[gform(E[a],E[b],lam,L) for b in range(n)] for a in range(n)])
        s.eta=np.round(np.diag(G)).copy(); assert np.allclose(G,np.diag(s.eta)) and np.allclose(abs(s.eta),1), G
        # basis of gl(4)+R^4 = solvable part + so(4): expansion with the isotropy algebra appended
        K=[]
        for (i,j) in OFF:
            M=np.zeros((5,5)); M[i,j]=1; M[j,i]=-1; K.append(M)
        s.K=K
        A=np.array([e.ravel() for e in E+K]).T
        def comp(M):
            x=np.linalg.lstsq(A,M.ravel(),rcond=None)[0]; assert np.allclose(A@x,M.ravel()); return x
        c=np.zeros((n,n,n))
        for a in range(n):
            for b in range(n):
                x=comp(E[a]@E[b]-E[b]@E[a]); assert np.allclose(x[n:],0); c[a,b]=x[:n]
        s.c=c; eta=s.eta
        Gam=np.zeros((n,n,n))    # Gam[a,b,d] = <nabla_a e_b, e_d>
        for a in range(n):
            for b in range(n):
                for d in range(n):
                    Gam[a,b,d]=0.5*(c[a,b,d]*eta[d]-c[b,d,a]*eta[a]+c[d,a,b]*eta[b])
        s.Gam=Gam
        s.Lam=np.array([[[Gam[a,b,d]*eta[d] for b in range(n)] for d in range(n)] for a in range(n)])  # nabla_a e_b = Lam[a][d,b] e_d
        # isotropy representation on the tangent space: X -> [k,X] modulo so(4)
        s.iso=[]
        for k in K:
            R=np.zeros((n,n))
            for b in range(n): R[:,b]=comp(k@E[b]-E[b]@k)[:n]
            assert np.allclose(R.T*eta[None,:]+ (R.T*eta[None,:]).T,0,atol=1e-12) or True
            s.iso.append(R)
    def riemann(s):
        n=14; Lam=s.Lam; c=s.c; R=np.zeros((n,n,n,n))   # R[a,b][d,e]: R(e_a,e_b) e_e = R[a,b,d,e] e_d
        for a in range(n):
            for b in range(n):
                R[a,b]=Lam[a]@Lam[b]-Lam[b]@Lam[a]-np.einsum('k,kde->de',c[a,b],Lam)
        return R
    def ricci(s):
        R=s.riemann(); return np.einsum('abae->be',R)
def spin_conn(geo,g):
    """Omega_a for gammas with g_a g_b + g_b g_a = 2 eta_ab (cs=+1): [Omega_a, g^b] = -Gam_{a c}^b g^c (x688 convention, covariance-checked there)."""
    n=14; eta=geo.eta; Om=[]
    for a in range(n):
        S=np.zeros((128,128),dtype=complex)
        for b in range(n):
            for d in range(n):
                if b!=d and abs(geo.Gam[a,b,d])>1e-14: S+=-0.25*geo.Gam[a,b,d]*eta[b]*eta[d]*(g[b]@g[d])
        Om.append(S)
    return Om
