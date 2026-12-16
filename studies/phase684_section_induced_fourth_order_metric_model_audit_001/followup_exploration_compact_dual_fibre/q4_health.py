# Q4: health at lam<1/4 versus the adopted lam=1/2 (scalar tower on F). m^2 L = E L.
from fractions import Fraction as Fr
from collections import defaultdict
from lib import *
def Emu(mu,lamp): return E(tuple(2*m for m in mu),xof(lamp))
print("lam<1/4: E L = sum mu_i^2 + (3mu1+mu2-mu3-3mu4)/2 + x (sum mu)^2 with x>=0, so E>=0, =0 only for mu=0 [hand]; box check:")
for lamp in [Fr(0),Fr(1,8),Fr(6,25)]:
    mn=min((Emu(mu,lamp),mu) for mu in dominant(4,-5,5) if any(mu))
    print("   lam=",lamp," min nonzero E L in box:",mn)
print("\nadopted lam=1/2 (x=-1/2): E L = sum mu_i^2 - (sum mu)^2/2 + (3mu1+mu2-mu3-3mu4)/2  [exact]")
h=Fr(1,2)
for B in [2,4,6,8,10,12]:
    neg=0;zero=0;mn=None;tot=0
    for mu in dominant(4,-B,B):
        e=Emu(mu,h); tot+=1
        if e<0: neg+=1
        if e==0: zero+=1
        if mn is None or e<mn[0]: mn=(e,mu)
    print(f"   box |mu_i|<={B}: irreps={tot}, with m^2<0: {neg}, with m^2=0: {zero}, most negative E L: {mn}")
print("   -> number of m^2<0 modes and of m^2=0 modes grows without bound with the box; min E L -> -infinity.")
print("   pure circle modes det(S)^k: mu=(k,k,k,k):",[ (k,Emu((k,k,k,k),h)) for k in range(0,5)],"= -4k^2")
print("   shift mu -> mu+k(1,1,1,1) changes E L by -4k^2 - 2k*sum(mu) [hand], e.g. mu=(1,0,0,-1):",[Emu((1+k,k,k,k-1),h) for k in range(0,5)])
zs=[mu for mu in dominant(4,-6,6) if Emu(mu,h)==0]
print("   m^2=0 modes in box 6:",zs[:40], "... count",len(zs))
ng=sorted([(Emu(mu,h),mu,dimU(tuple(2*m for m in mu))) for mu in dominant(4,-2,2) if Emu(mu,h)<0])
print("   m^2<0 modes with |mu_i|<=2: (E L, mu, dim):",ng)
print("   smallest |charge| with m^2<0:",min((abs(sum(mu)),Emu(mu,h),mu) for mu in dominant(4,-6,6) if Emu(mu,h)<0))
# which charges can be negative: for fixed charge q, min over SU(4) type
print("   by charge q=sum mu (box 8): min E L and whether any m^2<0")
by=defaultdict(list)
for mu in dominant(4,-8,8): by[sum(mu)].append(Emu(mu,h))
for q in range(0,9): print("     q=",q," min E L=",min(by[q])," #neg=",sum(1 for e in by[q] if e<0))
print("\nzero-charge truncation: E L = sum mu_i^2 + (3mu1+mu2-mu3-3mu4)/2 >= 0, lam drops out; first values 5, 8, 11, ... (q2 log)")
# family check: lam at which mu=(1^(n-1),0) is massless: 3/(n+2)
import sympy as sp
l=sp.symbols('lam')
for n in [2,3,4,5,6]:
    lamw=tuple([2]*(n-1)+[0])
    expr=sp.Rational(CU(lamw),4)+sp.Rational(sum(lamw)**2,4)*l/(1-n*l)
    print(f"   n={n}: adjugate-type mode lambda={lamw} has E=0 at lam=",sp.solve(expr,l), "(=3/(n+2))")
