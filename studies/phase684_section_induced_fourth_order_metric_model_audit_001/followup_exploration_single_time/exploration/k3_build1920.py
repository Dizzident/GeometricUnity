# The recorded 1920-component system (Phases 673/674/683 conventions, algebra taken from the phase683 verifier's vlib.Op, read-only)
# on OUR solvable frame of Y(13,1).  Builds and caches: time symbol, Cartan symbols, C, link M0, and the invariant Hermitian form.
import sys, os, numpy as np
sys.path.insert(0,'/home/josh/Documents/GitHub/GeometricUnity/studies/phase683_curved_base_fermion_slice_audit_001/independent_verification')
import vlib
from core import Geo, gammas, spin_conn
HERE=os.path.dirname(os.path.abspath(__file__))
def build(cs=+1,epsC=+1,lam=0.5,L=1.0):
    fn=f"{HERE}/ops1920_cs{cs}_e{epsC}_lam{lam}.npz"
    geo=Geo(lam,L); geo.eta=np.round(geo.eta)
    if os.path.exists(fn): return geo,dict(np.load(fn))
    op=vlib.Op(geo,cs,epsC); n=14
    if cs==1:
        Om=spin_conn(geo,gammas(geo.eta)); print("own spin connection vs vlib.spin:",max(abs(Om[a]-op.spin(geo.Lam[a])).max() for a in range(n)))
    C=np.zeros((1920,1920),complex); S={}
    for a in range(n):
        Sa=op.symbol(a); C+=Sa@op.rho(geo.Lam[a])
        S[a]=Sa
    t=np.zeros(14); 
    M0=np.zeros((1920,1920),complex)
    Ric=geo.ricci(); ev=np.diag(Ric)*geo.eta; R=ev.sum(); G=ev-R/2      # Einstein eigenvalues per leg (21/4,15/4 at lam=1/2, L=1)
    M0=op.link(G)
    # invariant Hermitian form: ansatz in blocks, beta = gamma_time-type
    g=op.g; gu=op.gu; eta=geo.eta
    beta=g[13]
    def Bmat(k):
        B=np.zeros((1920,1920),complex)
        if k==0:
            for a in range(n): B[a*128:(a+1)*128,a*128:(a+1)*128]=eta[a]*beta
        if k==1:
            for a in range(n):
                for b in range(n): B[a*128:(a+1)*128,b*128:(b+1)*128]=beta@gu[a]@gu[b]
        if k==2:
            for a in range(n): B[a*128:(a+1)*128,1792:]=beta@gu[a]
        if k==3:
            for a in range(n): B[1792:,a*128:(a+1)*128]=beta@gu[a]
        if k==4: B[1792:,1792:]=beta
        return B
    basis=[]
    for k in range(5):
        Bk=Bmat(k); basis+= [Bk,1j*Bk]
    # constraint: B S_a + (B S_a)^dagger * s = 0 for all a, s=-1 (Hermitian) ; solve real nullspace
    out={}
    for sgn,name in [(-1,'herm')]:
        Rs=[]
        for Bk in basis:
            Rs.append(np.concatenate([(Bk@S[a]+sgn*(Bk@S[a]).conj().T).ravel() for a in (0,5,11,13)]))
        Rs=np.array(Rs); Gm=(Rs.conj()@Rs.T).real
        w,v=np.linalg.eigh(Gm); print("Gram eigenvalues for form ansatz:",np.round(w,8))
        null=v[:,w<1e-8*max(1,w.max())]; print("null dim:",null.shape[1]); print(np.round(null.T,6))
        forms=[sum(c*Bk for c,Bk in zip(null[:,j],basis)) for j in range(null.shape[1])]
        for j,F in enumerate(forms): out[f"B{j}"]=F
    d=dict(St=S[13],S10=S[10],S11=S[11],S12=S[12],C=C,M0=M0,**out)
    np.savez(fn,**d); return geo,d
if __name__=="__main__":
    for cs in (+1,-1):
        geo,d=build(cs)
        print("cs",cs,"keys",list(d.keys()),"cond S_t:",np.linalg.cond(d['St']))
