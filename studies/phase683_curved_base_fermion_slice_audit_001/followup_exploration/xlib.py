# x685 library. INHERITS vlib.py (Geo, Op: frame, Koszul map, gammas, symbol, rho, link) from the phase683 verifier, unchanged, imported read-only.
import sys, os, numpy as np, scipy.linalg as sla
sys.path.insert(0,'/home/josh/Documents/GitHub/GeometricUnity/studies/phase683_curved_base_fermion_slice_audit_001/independent_verification')
from vlib import *
HERE=os.path.dirname(os.path.abspath(__file__))
RHO=np.array([3,1,-1,-3])/2.0     # half sum of positive roots, N = upper triangular
OFF=[(0,1),(0,2),(0,3),(1,2),(1,3),(2,3)]; COFF=1/(2*np.sqrt(2))
def build(cs, epsC=+1, og=+1):
    fn=f"{HERE}/ops_cs{cs}.npz"
    geo=Geo(og); op=Op(geo,cs,epsC); n=14
    if os.path.exists(fn):
        z=np.load(fn); return geo,op,dict(z)
    S=np.array([op.symbol(a) for a in range(n)])
    C=sum(S[a]@op.rho(geo.Lam[a]) for a in range(n))
    tH=np.array([1]*4+[0]*9+[0.]); t9=np.array([0]*4+[1]*9+[0.]); tT=np.array([0]*13+[1.])
    M0=21/4*op.link(tH)+21/4*op.link(tT)+15/4*op.link(t9)
    rh=np.array([op.rho(a) for a in geo.adh])
    d=dict(S=S[4:],C=C,M0=M0,rh=rh)   # S[k] = symbol of leg 4+k
    np.savez(fn,**d); return geo,op,d
def Xfib(geo,a): return geo.E[a][:4,:4]
def lam_of(geo,lam,a): return float(0) + np.dot(lam,np.diag(Xfib(geo,a)))
def dmat(geo,ops,lam,eps):
    """d(lambda): plane wave a^lambda rho(k)^-1 v  ->  D of it = same wave with d(lambda) v. lam = 4 complex numbers (lambda(diag t) = sum lam_i t_i)."""
    S=ops['S']; d=ops['C']+eps*ops['M0']
    for k in range(6): d=d+COFF*(S[k]@ops['rh'][k])
    for a in (10,11,12,13): d=d+lam_of(geo,lam,a)*S[a-4]
    return d
def shape_part(geo,ops,lamshape):
    S=ops['S']; d=np.zeros_like(ops['C'])
    for k in range(6): d=d+COFF*(S[k]@ops['rh'][k])
    for a in (10,11,12): d=d+lam_of(geo,lamshape,a)*S[a-4]
    return d
# exponent convention: E_13 = -(1/2) d/dtau ; A ~ e^{x_A tau} <-> lambda(I/4) = -x_A/2 ; Phi = e^{tau} A, x = x_A + 1.
def exps_full(geo,ops,lamshape,eps,proj=None):
    """all exponents x (of Phi) for given traceless lambda: (N + shape) v = (x_A/2) S_13 v."""
    Nm=ops['C']+eps*ops['M0']+shape_part(geo,ops,lamshape); S13=ops['S'][9]
    if proj is not None:
        out=[]
        for P in proj:
            A=P.conj().T@Nm@P; B=P.conj().T@S13@P
            out.append(2*np.linalg.eigvals(np.linalg.solve(B,A))+1)
        return out
    return 2*np.linalg.eigvals(np.linalg.solve(S13,Nm))+1
def rho_group(geo,op,kmat):
    """rho(k) for k in SO(4) near enough to 1 for a real log; returns function applying rho(k) to a 1920-vector."""
    w4=sla.logm(kmat).real
    H=np.zeros((5,5)); H[:4,:4]=w4
    w=np.array([geo.comp(br(H,geo.E[b])) for b in range(14)]).T
    Sg=sla.expm(op.spin(w)); Vv=sla.expm(-w.T)
    def app(v):
        z=v[:1792].reshape(14,128); nu=v[1792:]
        z2=Vv@(z@Sg.T)
        return np.concatenate([z2.ravel(), Sg@nu])
    return app
def iwasawa(g):
    R,Q=sla.rq(g); s=np.sign(np.diag(R)); R=R*s[None,:]; Q=s[:,None]*Q
    a=np.diag(R).copy(); return R/a[None,:], a, Q     # g = n diag(a) k
def mblocks(geo,op):
    """joint eigenspaces of two commuting lifts of diagonal sign matrices (they commute with d(lambda))."""
    Ps=[]
    def lift(idx):
        H=np.zeros((5,5)); i,j=OFF[idx]; H[i,j]=np.pi; H[j,i]=-np.pi
        w=np.array([geo.comp(br(H,geo.E[b])) for b in range(14)]).T
        Sg=sla.expm(op.spin(w)); Vv=sla.expm(-w.T)
        R=np.zeros((1920,1920),dtype=complex); R[:1792,:1792]=np.kron(Vv,Sg); R[1792:,1792:]=Sg; return R
    m1=lift(0); m2=lift(5)
    assert np.allclose(m1@m2,m2@m1) and np.allclose(m1@m1,-np.eye(1920))
    T=(m1+np.sqrt(2)*m2)/1j
    T=(T+T.conj().T)/2 if np.allclose(T,T.conj().T,atol=1e-9) else T
    ew,ev=np.linalg.eig(T) if not np.allclose(T,T.conj().T) else np.linalg.eigh(T)
    keys=sorted(set(np.round(ew.real,6)))
    for kk in keys:
        P=ev[:,np.abs(ew.real-kk)<1e-5]; Q,_=np.linalg.qr(P); Ps.append(Q)
    return Ps,(m1,m2)
