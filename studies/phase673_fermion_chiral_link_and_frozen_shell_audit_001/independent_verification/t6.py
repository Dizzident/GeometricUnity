import numpy as np
from cl import *
cs=-1
g,Om=gens(cs); Id=np.eye(128,dtype=np.int64)
print("cs=-1: Om^2 = +1:",(Om@Om==Id).all()," -1:",(Om@Om==-Id).all())
rng=np.random.default_rng(3)
up=[ETA[a]*g[a] for a in range(14)]     # index raised with the metric
h=rng.integers(-3,4,(14,14)); h=h+h.T; k=rng.integers(-3,4,(14,14)); k=k+k.T
R=np.einsum('ac,bd->abcd',h,k)+np.einsum('bd,ac->abcd',h,k)-np.einsum('ad,bc->abcd',h,k)-np.einsum('bc,ad->abcd',h,k)
Ric=np.einsum('a,adab->bd',ETA,R); scal=int((ETA*np.diag(Ric)).sum())
res=set()
for j in range(14):
    e=np.zeros((128,128),dtype=np.int64)
    for a in range(14):
        for b in range(a+1,14):
            if a==j or b==j: continue
            F4=np.zeros((128,128),dtype=np.int64)
            for c in range(14):
                for d in range(14):
                    if c!=d and R[c,d,a,b]: F4+=int(R[c,d,a,b])*(up[c]@up[d])
            F4=F4*cs    # 1/(4 eps)
            G3=g[j]@up[a]@up[b]
            e-=G3@F4+F4@G3
    rhs=np.zeros((128,128),dtype=np.int64)
    for kk in range(14):
        Gjk=2*int(Ric[j,kk])-(scal if j==kk else 0)*int(ETA[j])
        rhs+=2*Gjk*ETA[kk]*g[kk]
    res.add("+G" if (e==rhs).all() else ("-G" if (e==-rhs).all() else "other"))
print("cs=-1: E3A(F)_j = (sign) (Ric-R/2 g)_j^k Gamma_k with sign set:",res)
