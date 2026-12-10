# T4b: exact health scan on the determinantal locus {c=0, d=0} of the reduced normal form, incl. b2 != 0 and alpha_R != alpha_L.
#  det(hel 1/2) = 4 (E+k)(E^2-k^2-mu^2) * Q,  Q = c u^2 - d u + 16 mu^2 |m|^2, u=E^2-k^2
#  c = (2 aL+3)(2 aR+3+3 aR b2^2),  d = 16 aL aR mu^2 + 24 mu x + (4+6 b2^2)(x^2+y^2)
from b3_lib import *
import random
random.seed(11)
def q(lo,hi,den=3):
    while True:
        v=R(random.randint(lo*den,hi*den),den)
        if v!=0: return v
def run(aR,aL,b2,mu,x,y,alpha2=1,tag=""):
    S=build(-1,Matrix([1,b2]),sp.diag(aR,alpha2),-1,1,aL,mu,Matrix([[x+I*y,0]]),nextra=1)
    c=content(S)
    tgt=c['healthy'] and c['massive']==8 and c['massless']==2 and c['other']==0
    print(f" {tag} aR={aR} aL={aL} b2={b2} mu={mu} m={x}+{y}i : healthy={c['healthy']} massive={c['massive']} massless={c['massless']} other={c['other']} TARGET={tgt}")
    if not tgt:
        for d in c['desc']:
            if d[0] in ('1/2',): print("      hel 1/2 roots:",d[3])
    return tgt
print("== standard point"); run(-R(3,2),-R(3,2),0,-4,12,0,tag="std")
print("== branch 1: aL=-3/2, aR solved from d=0")
n1=t1=0
for t in range(10):
    b2=0 if t<4 else q(-2,2); mu=q(-3,3); x=q(-6,6); y=0 if t%2==0 else q(-3,3)
    aR=(24*mu*x+(4+6*b2**2)*(x**2+y**2))/(24*mu**2)
    t1+=run(aR,-R(3,2),b2,mu,x,y,tag="br1"); n1+=1
print("== branch 2: aR=-3/(2+3 b2^2), aL solved from d=0")
n2=t2=0
for t in range(10):
    b2=0 if t<4 else q(-2,2); mu=q(-3,3); x=q(-6,6); y=0 if t%2==0 else q(-3,3)
    aR=-R(3)/(2+3*b2**2); aL=-(24*mu*x+(4+6*b2**2)*(x**2+y**2))/(16*aR*mu**2)
    t2+=run(aR,aL,b2,mu,x,y,tag="br2"); n2+=1
print(f"SUMMARY branch1 target {t1}/{n1}; branch2 target {t2}/{n2}")
