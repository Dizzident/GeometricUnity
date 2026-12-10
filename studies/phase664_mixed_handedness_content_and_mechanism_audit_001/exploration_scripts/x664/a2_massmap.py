# B2 map: the 14D-invariant pairing B1 on (zeta-, zeta+ with Gamma.zeta+=0) in base/internal variables. Exact integers.
import numpy as np, random
exec(open('a_rep.py').read().split("N=128; Id")[0]); N=128; Id=np.eye(N,dtype=np.int64)
random.seed(3)
Gu=[eta[a]*G[a] for a in range(14)]
asym=[a for a in range(14) if np.array_equal(G[a],-G[a].T)]
C=Id.copy()
for a in asym: C=C@G[a]
base=[0,1,3,5]      # signature (+,-,-,-) -> one time, three space ; internal = rest: 6 plus, 4 minus
inte=[a for a in range(14) if a not in base]
print("base signature:",[eta[a] for a in base]," internal (+,-) counts:",sum(eta[a]==1 for a in inte),sum(eta[a]==-1 for a in inte))
def rv(): return np.array([random.randint(-3,3) for _ in range(N)],dtype=object)
def B(z,zp): return sum(eta[a]*(z[a]@(C.astype(object)@zp[a])) for a in range(14))
Go=[g.astype(object) for g in G]; Guo=[g.astype(object) for g in Gu]
z=[rv() for a in range(14)]; zp=[rv() for a in range(14)]
tr=lambda x,idx: sum(Guo[a]@x[a] for a in idx)
lam=tr(z,base); chi=tr(z,inte); lamp=tr(zp,base); chip=tr(zp,inte)
Co=C.astype(object)
# decomposition: B = hat-hat(base) + rho-rho(internal) + s*( lam^T C lam'/4 + chi^T C chi'/10 )
from fractions import Fraction as F
hat=lambda x,idx,t,n: {a:(x[a]*n-Go[a]@t) for a in idx}   # n*x_a - Gamma_a t   (n=4 or 10) -> n*hat
hb=hat(z,base,lam,4); hbp=hat(zp,base,lamp,4); hi=hat(z,inte,chi,10); hip=hat(zp,inte,chip,10)
hh=sum(eta[a]*(hb[a]@(Co@hbp[a])) for a in base); rr=sum(eta[a]*(hi[a]@(Co@hip[a])) for a in inte)
lhs=B(z,zp)
for s in (1,-1):
    rhs=F(hh,16)+F(rr,100)+s*(F(lam@(Co@lamp),4)+F(chi@(Co@chip),10))
    print(f" B1 = hat.hat' + rho.rho' + ({s})*(lam C lam'/4 + chi C chi'/10):",lhs==rhs)
# embedding of the 14D trace part: zeta_a = Gamma_a eps -> lam = 4 eps, chi = 10 eps
e=rv(); ze=[Go[a]@e for a in range(14)]
print(" trace embedding Gamma_a eps: base trace = 4 eps:",(tr(ze,base)==4*e).all()," internal trace = 10 eps:",(tr(ze,inte)==10*e).all())
# impose Gamma.zeta+ = 0 :  zp -> 14 zp_a - Gamma_a (Gamma.zp)
t=tr(zp,range(14)); zt=[14*zp[a]-Go[a]@t for a in range(14)]
print(" B1(Gamma_a eps , traceless zeta+) = 0:",B(ze,zt)==0)
lamp=tr(zt,base); chip=tr(zt,inte); print(" on traceless zeta+: lambda' + chi' = 0:",((lamp+chip)==0).all())
hbp=hat(zt,base,lamp,4); hip=hat(zt,inte,chip,10)
hh=sum(eta[a]*(hb[a]@(Co@hbp[a])) for a in base); rr=sum(eta[a]*(hi[a]@(Co@hip[a])) for a in inte)
s=-1
print(" B1(zeta-, traceless zeta+) = hat.hat' + rho.rho' - (lam/4 - chi/10)^T C lam' :",B(z,zt)==F(hh,16)+F(rr,100)+s*(F(lam@(Co@lamp),4)-F(chi@(Co@lamp),10)))
