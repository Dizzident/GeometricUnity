import numpy as np, sys
from cl import *
from mla import *
p=2147483629; inv=lambda x: pow(int(x)%p,p-2,p)
g,Om=gens(); n=128
c0=1233853551
def blocks(M):
    ZZ=M.copy(); ZZ[:,14*n:]=0; ZZ[14*n:,:]=0
    Zn=np.zeros_like(M); Zn[:14*n,14*n:]=M[:14*n,14*n:]
    nZ=np.zeros_like(M); nZ[14*n:,:14*n]=M[14*n:,:14*n]
    return ZZ,Zn,nZ
for name,P in [("e0",[1]+[0]*13),("mixed1",[2,1,0,-1,1,0,2,1,0,1,3,0,0,1]),("mixed2",[1,-2,3,1,0,4,1,-1,2,0,1,1,-3,2])]:
    P=np.array(P); pp=int((ETA*P*P).sum()); W=int(sum((4230-int(TAU[j])**2)*int(ETA[j])*int(P[j])**2 for j in range(14)))
    S=sigma(g,P)
    for s,eps in [(1,1),(1,-1)] if name!="mixed2" else [(-1,1)]:
        M=Mop(g,T_chiral(g,Om,TAU,s),eps); ZZ,Zn,nZ=blocks(M)
        nil=c0*pow(pp,960,p)%p; full=c0*pow(pp,832,p)*pow((pp*pp+4*W)%p,64,p)%p
        res={}
        for lab,B in [("ZZ",ZZ),("Znu",Zn),("nuZ",nZ),("ZZ+nuZ",ZZ+nZ),("Znu+nuZ",Zn+nZ),("ZZ+Znu",ZZ+Zn),("all",M)]:
            d=det_mod(S+B,p); res[lab]="no-shell" if d==nil else ("FULL-shell" if d==full else "OTHER")
        # printed-pattern emulation: Z-nu block taken from the opposite projector so that all three T-blocks map half II -> I'
        Mo=Mop(g,T_chiral(g,Om,TAU,-s),eps); _,Zn_o,_=blocks(Mo)
        d=det_mod(S+ZZ+nZ+Zn_o,p); res["printed-emulation(Znu from -s)"]="no-shell" if d==nil else ("FULL" if d==full else "OTHER")
        # alternative emulation: flip ZZ and nuZ instead
        ZZo,_,nZo=blocks(Mo)
        d=det_mod(S+ZZo+nZo+Zn,p); res["emulation2(ZZ,nuZ from -s)"]="no-shell" if d==nil else ("FULL" if d==full else "OTHER")
        print(name,"s",s,"eps",eps,res,flush=True)
        if name=="e0":
            print("  ranks mod p: ZZ",rank_mod(ZZ,p),"Znu",rank_mod(Zn,p),"nuZ",rank_mod(nZ,p),"M",rank_mod(M,p))
# chirality block pattern of sigma and M (s=+1)
Pp=[(np.eye(n,dtype=np.int64)+e*Om) for e in (1,-1)]   # 2*projectors
P=np.array([2,1,0,-1,1,0,2,1,0,1,3,0,0,1]); S=sigma(g,P); M=Mop(g,T_chiral(g,Om,TAU,1),1)
def big(e_z,e_n):
    B=np.zeros((15*n,15*n),dtype=np.int64)
    for j in range(14): B[j*n:(j+1)*n,j*n:(j+1)*n]=Pp[0 if e_z>0 else 1]
    B[14*n:,14*n:]=Pp[0 if e_n>0 else 1]; return B
I_in=big(1,-1); II_in=big(-1,1); I_out=big(-1,1); II_out=big(1,-1)   # in: I={z+,nu-}; out: I'={Ez-,Enu+}
print("sigma: II'<-I zero:",not (II_out@S@I_in).any()," I'<-II zero:",not (I_out@S@II_in).any())
ZZ,Zn,nZ=blocks(M)
for lab,B in [("ZZ",ZZ),("Znu",Zn),("nuZ",nZ)]:
    print(lab,{"I->I'":bool((I_out@B@I_in).any()),"I->II'":bool((II_out@B@I_in).any()),"II->I'":bool((I_out@B@II_in).any()),"II->II'":bool((II_out@B@II_in).any())})
# C5: endomorphism char poly
import mla
for s,eps,cn in [(1,1,1),(1,-1,1),(-1,1,1),(1,1,2)]:
    M=Mop(g,T_chiral(g,Om,TAU,s),eps,cnorm=cn)
    cp=[int(x) for x in charpoly_mod(M,p)]
    claim=[0]*1024+[1]
    claim=pmul(claim,ppow([(-396)%p,1],256,p),p); claim=pmul(claim,ppow([(-420)%p,1],512,p),p); claim=pmul(claim,ppow([(-2168640)%p,4944,1],64,p),p)
    k0,rest=0,ptrim(cp)
    def mult(cp,f):
        k=0
        while True:
            q,r=pdivmod(cp,f,p)
            if r: return k,cp
            cp=q; k+=1
    k0,rest=mult(rest,[0,1]); ka,rest=mult(rest,[(-396*cn)%p,1]); kb,rest=mult(rest,[(-420*cn)%p,1])
    sq,_=pdivmod(rest,pgcd(rest,pderiv(rest,p),p),p)
    sqs=[(x if x<p//2 else x-p) for x in sq]
    print("C5 s",s,"eps",eps,"cnorm",cn,"equals claim:",ptrim(cp)==claim,"| mult 0:",k0,"mult %d:"%(396*cn),ka,"mult %d:"%(420*cn),kb,"rest deg",len(rest)-1,"sqfree (low->high, symmetric lift mod p):",sqs,flush=True)
    if (s,eps,cn)==(1,1,1): print("   rank M",rank_mod(M,p),"rank M^2",rank_mod(M@M,p))
