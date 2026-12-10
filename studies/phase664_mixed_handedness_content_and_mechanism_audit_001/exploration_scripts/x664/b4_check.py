# B4: 14D-gamma-traceless constrained vector-like sector on its own (fields psihat^R, sigma | psihat^L, lambda'), + second-k covariance check
from b3_lib import *
def rep(tag,S,kv,nm=0):
    c=content(S,kv); print(f" {tag} (k={kv}): healthy={c['healthy']} massive roots={c['massive']} massless roots={c['massless']} other={c['other']} field comps={c['dim']}")
    for d in c['desc']: print("     hel",d[0],"dim",d[1],"roots",d[3])
print("== B4 constrained sector: standard point a=-1,b=1,alpha=-3/2 both chiralities, mu=-4, m=12")
rep("std",build(-1,Matrix([1]),Matrix([[-R(3,2)]]),-1,1,-R(3,2),-4,Matrix([[12]]),nextra=0),3)
rep("std",build(-1,Matrix([1]),Matrix([[-R(3,2)]]),-1,1,-R(3,2),-12,Matrix([[36]]),nextra=0),5)
print("== B4 asymmetric member (alpha_L=-3/2, alpha_R=5/6, m: 8 aL aR mu^2+12 mu x+2 x^2=0 -> mu=4,x=4)")
aR=-(12*4*4+2*16)/sp.Integer(8*16)/(-R(3,2)); print("   alpha_R =",aR)
rep("asym",build(-1,Matrix([1]),Matrix([[aR]]),-1,1,-R(3,2),4,Matrix([[4]]),nextra=0),3)
print("== B3 solution with b2 != 0 at a second momentum (aL=-3/2,b2=1,mu=12,m=6 -> alpha_R=29/48), k=5")
rep("b2=1",build(-1,Matrix([1,1]),sp.diag(R(29,48),1),-1,1,-R(3,2),12,Matrix([[6,0]]),nextra=1),5)
