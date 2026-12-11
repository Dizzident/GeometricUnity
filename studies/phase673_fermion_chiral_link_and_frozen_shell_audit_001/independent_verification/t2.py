import numpy as np, time, sys
from cl import *
from mla import *
p=2147483629
g,Om=gens()
rng=np.random.default_rng(7)
inv=lambda x: pow(int(x)%p,p-2,p)
c0=1233853551
def test(P,tau,s,epsC,m=1,label=""):
    S=sigma(g,P); M=Mop(g,T_chiral(g,Om,tau,s),epsC)
    d=det_mod(S+m*M,p)
    pp=int((ETA*P*P).sum()); st=int((tau*tau).sum())
    W=int(sum((st-int(tau[j])**2)*int(ETA[j])*int(P[j])**2 for j in range(14)))
    claim=pow(pp,832,p)*pow((pp*pp+4*m*m*W)%p,64,p)%p
    print(label,"s",s,"epsC",epsC,"m",m,"P.P",pp,"W",W,"det/claim mod p:",d*inv(claim)%p if claim else ("claim0,det=%d"%d), flush=True)
Ps={"h-timelike":[1,0,0,0]+[0]*10,"h-spacelike":[0,1,0,0]+[0]*10,"h-mixed":[3,1,-1,2]+[0]*9+[1],
    "trace leg":[0]*13+[1],"fibre":[0]*4+[1,0,2,0,1,3,0,0,1,0],"mixed1":[2,1,0,-1,1,0,2,1,0,1,3,0,0,1],"mixed2":[1,-2,3,1,0,4,1,-1,2,0,1,1,-3,2]}
for k,P in Ps.items():
    test(np.array(P),TAU,1,1,1,k)
test(np.array(Ps["mixed1"]),TAU,-1,1,1,"mixed1")
test(np.array(Ps["mixed1"]),TAU,1,-1,3,"mixed1")
test(np.array(Ps["mixed2"]),TAU,-1,-1,5,"mixed2")
# random P mod p-size integers (Schwartz-Zippel style) -- small ints to stay in int64 before reduction
for i in range(3):
    P=rng.integers(-1000,1000,14); test(P,TAU,1,1,int(rng.integers(1,1000)),"random%d"%i)
# null momenta
test(np.array([1,1]+[0]*12),TAU,1,1,1,"null-h")
test(np.array([1,0,0,0,0,0,0,1]+[0]*6),TAU,1,1,1,"null-mixed(e0+S12)")
test(np.array([5,3,0,0,4]+[0]*9),TAU,1,1,1,"null-mixed(5e0+3e1+4S01)")
# generic tau (all different): tests the general formula for W
tg=np.array([3,5,7,11,13,17,19,23,29,31,37,41,43,47])
test(np.array(Ps["mixed1"]),tg,1,1,1,"generic tau mixed1")
test(np.array(Ps["mixed2"]),tg,-1,-1,2,"generic tau mixed2")
test(rng.integers(-1000,1000,14),tg,1,1,7,"generic tau random")
