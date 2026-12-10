from model import *
import numpy as np, scipy.linalg as sl, time
B=-(C0@g5)
def residue(S,A,p=(1,0,0,1)):
    Sp=sum(p[m]*S[m] for m in range(4)).astype(float)
    Mh=Sp-1j*np.array(A,dtype=float)          # Hermitian; H = i M
    w,v=np.linalg.eigh(Mh); ker=v[:,np.abs(w)<1e-9]
    R=ker.conj().T@S[0].astype(float)@ker
    e=np.linalg.eigvalsh(R); return ((e>1e-9).sum(),(np.abs(e)<=1e-9).sum(),(e<-1e-9).sum())
Z=np.zeros((56,56),dtype=np.int64)
for rs in (1,-1):
    S=kinetic(B,rs)
    assert all((s.T==s).all() for s in S)
    # residual invariance of kinetic: L^T S^mu + S^mu L = -(V)^mu_nu S^nu  -> check rotation J12 and Q leave S^0,S^3 invariant
    ok=all((L.T@S[m]+S[m]@L==0).all() for L in (Jz2,Q2) for m in (0,3))
    t=time.time(); r=massless(S,Z); 
    print("rs_sign",rs,"Jz,Q invariance of S^0,S^3:",ok,"null ker",r['null'],"gauge ker",r['gauge'],"sumcheck",r['sumcheck'],"residue(+,0,-)",residue(S,Z),"t=%.1fs"%(time.time()-t))
    print("   massless (h2,q2):n",dict(sorted(r['table'].items())))
    print("   index",index(r['table']))
