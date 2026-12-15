# Next harmonic, irregular end: hierarchical (degenerate perturbation) exponents.  Phi' = (K + eps(M0 - u M1) + sqrt(u) B) Phi, u -> infinity.
import numpy as np
from v8_h16 import blocks
np.set_printoptions(linewidth=220, precision=4, suppress=True)
def groups(w,tol):
    order=np.argsort(w.real+1e-3*w.imag); gs=[]
    for k in order:
        for g in gs:
            if abs(w[g[0]]-w[k])<tol: g.append(k); break
        else: gs.append([k])
    return gs
def restrict(A,Vr):
    return np.linalg.pinv(Vr)@A@Vr
def hier(ops,tols,lvl=0,pref=""):
    # ops: list of operators in decreasing dominance, all restricted to current subspace
    A=ops[0]; w,V=np.linalg.eig(A); out=[]
    for g in groups(w,tols[lvl]):
        lam=w[g].mean()
        if len(ops)==1 or len(g)==0: out.append((pref+f"{np.round(lam,4)}",len(g))); continue
        Vg=V[:,g]
        # restrict the remaining operators using the spectral projector of A onto this group
        Winv=np.linalg.inv(V)[g,:]
        sub=[Winv@O@Vg for O in ops[1:]]
        out+=hier(sub,tols,lvl+1,pref+f"{np.round(lam,3)} | ")
    return out
for tag in ["cs1_e1_og1_h16","cs-1_e1_og1_h16","cs1_e1_og1_h4","cs-1_e1_og1_h4"]:
    d=np.load(f"red_{tag}.npz"); K,M0,M1,B=d['K'],d['M0'],d['M1'],d['B']
    cd,gr=blocks([K,M0,M1,B]); Vg=gr[0]; r=lambda A:restrict(A,Vg)
    k,m0,m1,b=r(K),r(M0),r(M1),r(B)
    eps=0.008
    print("=====",tag,"block dim",Vg.shape[1],"(first block)")
    res=hier([-m1, b, k+eps*m0],[1e-5,1e-5,1e-6])
    pos=neg=zero=0
    for name,mult in res:
        # classify by first nonzero real part down the hierarchy
        parts=[complex(x) for x in name.split(" | ")]
        rp=[p.real for p in parts]
        s=next((x for x in rp if abs(x)>1e-6),0.0)
        pos+=mult*(s>0); neg+=mult*(s<0); zero+=mult*(s==0)
        print("   -eps*u*M1 | sqrt(u)*B | K+eps M0 :",name,"  mult",mult)
    print("  sign of leading real part: >0 (Phi grows with decreasing tau at that order => see note)",pos," <0:",neg," all zero:",zero)
