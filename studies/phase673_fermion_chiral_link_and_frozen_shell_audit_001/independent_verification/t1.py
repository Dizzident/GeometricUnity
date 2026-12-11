import numpy as np, time, sys
from cl import *
from mla import *
p=2147483629
g,Om=gens()
Id=np.eye(128,dtype=np.int64)
assert (Om@Om==Id).all(); assert all((Om@g[a]==-g[a]@Om).all() for a in range(14))
print("Omega^2=1, anticommutes: ok; trace Om",np.trace(Om))
# E3A identity on random Kulkarni-Nomizu curvature tensors (orthonormal frame, integer)
rng=np.random.default_rng(1)
up=[ETA[a]*g[a] for a in range(14)]
for trial in range(2):
    h=rng.integers(-3,4,(14,14)); h=h+h.T; k=rng.integers(-3,4,(14,14)); k=k+k.T
    R=np.einsum('ac,bd->abcd',h,k)+np.einsum('bd,ac->abcd',h,k)-np.einsum('ad,bc->abcd',h,k)-np.einsum('bc,ad->abcd',h,k)  # R_abcd lower
    # F_ab = 1/4 R_cdab g^c g^d  -> store 4F
    F4={}
    for a in range(14):
        for b in range(a+1,14):
            acc=np.zeros((128,128),dtype=np.int64)
            for c in range(14):
                for d in range(14):
                    if c!=d and R[c,d,a,b]: acc+=int(R[c,d,a,b])*(up[c]@up[d])
            F4[(a,b)]=acc
    Ric=np.einsum('a,adab->bd',ETA,R); scal=int((ETA*np.diag(Ric)).sum())
    ok=True
    for j in range(14):
        e=np.zeros((128,128),dtype=np.int64)
        for a in range(14):
            for b in range(a+1,14):
                if a==j or b==j: continue
                G3=g[j]@up[a]@up[b]
                e-= G3@F4[(a,b)]+F4[(a,b)]@G3
        # claim: E3A_j = -(Ric - R/2 g)_j^k g_k ; 4*E3A = e
        rhs=np.zeros((128,128),dtype=np.int64)
        for kk in range(14):
            Gjk=2*int(Ric[j,kk])-(scal if j==kk else 0)*int(ETA[j])   # 2*(Ric_jk - R/2 eta_jk)
            rhs-= 2*Gjk*ETA[kk]*g[kk]   # 4 * ( -G_jk g^k )
        ok&= (e==rhs).all()
    print("E3A(F)_j == -(Ric-R/2 g)_jk gamma^k on random KN curvature:",ok)
# sigma invertibility & timing
P=np.array([3,1,-2,5,1,0,2,-1,4,1,1,-3,2,1])
t=time.time(); S=sigma(g,P); print("build",time.time()-t)
t=time.time(); d=det_mod(S,p); print("det sigma mod p",d,"time",time.time()-t)
pp=int((ETA*P*P).sum()); print("P.P",pp, "det/(P.P)^960 mod p", d*pow(pow(pp,960,p),p-2,p)%p)
P2=np.array([1,2,0,0,0,0,0,3,0,0,0,0,1,1]); pp2=int((ETA*P2*P2).sum())
d2=det_mod(sigma(g,P2),p); print("P.P",pp2,"det/(P.P)^960", d2*pow(pow(pp2,960,p),p-2,p)%p if pp2 else d2)
Pn=np.array([1,1,0,0,0,0,0,0,0,0,0,0,0,0]); print("null P: det",det_mod(sigma(g,Pn),p))
