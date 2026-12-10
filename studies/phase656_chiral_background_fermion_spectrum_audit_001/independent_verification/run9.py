from model import *
import numpy as np
from run6 import word
B=-(C0@g5)
J=Jz2.astype(float); Q=Q2.astype(float)
def sector_basis(h,q):
    # joint eigenspace J v = i h v, Q v = i q v (twice-values)
    Mx=np.vstack([J-1j*h*np.eye(56),Q-1j*q*np.eye(56)])
    u,s,vt=np.linalg.svd(Mx); return vt[(s<1e-9).sum()*0+ (len(s)-(s<1e-9).sum()):].conj().T
def mult(S,A,h,q):
    V=sector_basis(h,q)
    res=[]
    for d in (1e-2,1e-3):
        M=(1+d)*S[0]+S[3]-1j*A
        # S0 is invariant under Jz,Q so sector maps to itself with the same basis (S symmetric, gens antisym wrt...) use least squares projection
        Ms=np.linalg.lstsq(V,M@V,rcond=None)[0]
        res.append(np.sort(np.linalg.svd(Ms,compute_uv=False)))
    k=0; alg=0; ker=0; g=0
    for a,b in zip(*res):
        if a<1e-10: g+=1; continue
        o=int(round(np.log10(a/b)))
        if o>=1: alg+=o; ker+=1
    return g,ker,alg
for lab,kap,al,be in (("free",1,0,0),("T^c-type word (alpha,beta)=(1,0)",1,1,0),("off locus (1,2)",1,1,2),("on locus (1,1)",1,1,1)):
    S=[s.astype(float) for s in kinetic(B,-1,kap)]; A=word(al,be,1).astype(float)
    print(lab)
    for q in (1,-1):
        print("   q=%+d/2:"%q," ".join("h=%+d/2 (gauge,kernel,alg.mult)=%s"%(h,mult(S,A,h,q)) for h in (1,-1)))
