import numpy as np, time, sys, json
from cl import *
from mla import *
PR=[2147483629,2147483587,2147483579,2147483563,2147483549]
def charN(P,tau,epsC,kind,p,s=1,cs=1,cnorm=1,eta=ETA):
    g,Om=gens(cs,eta)
    S=sigma(g,P,eta,cnorm,cs)
    T=T_chiral(g,Om,tau,s) if kind=="chiral" else T_plain(g,tau)
    M=Mop(g,T,epsC,eta,cnorm,cs)
    N=solve_mod(S,M,p)
    return charpoly_mod(N,p)
def mult(cp,f,p):
    k=0; cp=ptrim([int(x) for x in cp])
    while True:
        q,r=pdivmod(cp,f,p)
        if r: return k,cp
        cp=q; k+=1
if __name__=="__main__":
    t=time.time()
    P=np.array([1]+[0]*13); p=PR[0]
    cp=charN(P,TAU,1,"plain",p); print("time",time.time()-t)
    pp=int((ETA*P*P).sum())
    k0,rest=mult(cp,[0,1],p); print("mult x:",k0)
    k1,rest=mult(rest,[(-198**2)%p,0,pp%p],p); k2,rest=mult(rest,[(-210**2)%p,0,pp%p],p)
    print("mult 198-shell",k1,"210-shell",k2,"rest degree",len(rest)-1)
    sq,_=pdivmod(rest,pgcd(rest,pderiv(rest,p),p),p); print("squarefree part degree",len(sq)-1, sq)
