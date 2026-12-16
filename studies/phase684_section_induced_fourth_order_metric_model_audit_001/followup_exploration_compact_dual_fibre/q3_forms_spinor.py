# Q3: one-forms on F (and M), spinors on M=SU(4)/SO(4).
from fractions import Fraction as Fr
from collections import defaultdict, Counter
from lib import *
# ---------- Laurent helpers
def mul(p,q):
    r=Counter()
    for a,c in p.items():
        for b,d in q.items():
            r[tuple(x+y for x,y in zip(a,b))]+=c*d
    return r
def ct(p): return p.get(tuple([0]*len(next(iter(p)))),0) if p else 0
# SO(4) torus: eigenvalues z1,1/z1,z2,1/z2 ; O(4)^- : 1,-1,z,1/z
def chi_so(lam):
    r=Counter()
    for w,m in weights(lam).items(): r[(w[0]-w[1],w[2]-w[3])]+=m
    return r
def chi_om(lam):
    r=Counter()
    for w,m in weights(lam).items(): r[(w[2]-w[3],)]+=m*(-1)**(w[1]%2)
    return r
D=mul({(0,0):1,(-1,-1):-1},{(0,0):1,(-1,1):-1}); Dbar={tuple(-x for x in k):v for k,v in D.items()}
WSO=mul(D,Dbar)             # /4
WOM={(0,):2,(2,):-1,(-2,):-1} # /2
def inv_so(ch): 
    v=ct(mul(ch,WSO)); assert v%4==0; return v//4
def inv_om(ch):
    v=ct(mul(ch,WOM)); assert v%2==0; return v//2
def hom_O4(l1,l2):
    a=inv_so(mul(chi_so(l1),chi_so(l2))); b=inv_om(mul(chi_om(l1),chi_om(l2)))
    assert (a+b)%2==0; return (a+b)//2
def hom_SO4(l1,l2): return inv_so(mul(chi_so(l1),chi_so(l2)))
SYM2=(2,0,0,0); TRIV=(0,0,0,0)
print("sanity [exact]: Hom_O4(Sym2,Sym2)=",hom_O4(SYM2,SYM2)," (=2: trivial + traceless);  Hom_O4(triv,Sym2)=",hom_O4(TRIV,SYM2))
# Pieri count
def pieri_count(lam):
    c=0; n=4
    for i in range(n):
        for j in range(i,n):
            nu=list(lam); nu[i]+=1; nu[j]+=1
            ok=all(nu[k]>=nu[k+1] for k in range(n-1)) and all(nu[k+1]<=lam[k] for k in range(n-1))
            if ok and all(v%2==0 for v in nu): c+=1
    return c
# compare the two methods on a box
bad=0; cnt=0
tab={}
for lam in dominant(4,-3,4):
    if lam[0]-lam[3]>5: continue
    a=hom_O4(lam,SYM2); b=pieri_count(lam); cnt+=1
    tab[lam]=a
    if a!=b: bad+=1; print("MISMATCH",lam,a,b)
print(f"one-form multiplicity: character integral over both components of O(4) vs Pieri rule: {cnt} irreps compared, mismatches={bad} [exact]")
# also spherical check
bad=sum(1 for lam in tab if hom_O4(lam,TRIV)!=(1 if all(v%2==0 for v in lam) else 0))
print("Cartan-Helgason check (O(4)-invariants exist iff all entries even, multiplicity one): mismatches=",bad," [exact]")
print("\nIdentity used: on a locally symmetric space G/K with metric from an Ad-invariant form on Lie(G), the Hodge Laplacian on")
print("  sections of G x_K Lambda^k p* equals the Casimir of G for that form; so on the V_lambda-isotypic part it is E(lambda). [hand]")
def oneform_table(lamp,maxn=12,B=4):
    xx=xof(lamp); d=defaultdict(list)
    for lam in dominant(4,-B,B):
        m=pieri_count(lam)
        if m: d[E(lam,xx)].append((lam,m,1 if all(v%2==0 for v in lam) else 0))
    return d
for lamp in [Fr(0),Fr(1,8)]:
    d=oneform_table(lamp)
    print(f"\none-forms on F, lam={lamp}: E L, total mult, (lambda, mult of one-forms, of which exact-type i.e. also a scalar mode) [exact]")
    for Ev in sorted(d)[:10]:
        print("   E L=",Ev," mult=",sum(dimU(l)*m for l,m,s in d[Ev])," :",d[Ev])
print("\none-forms on F, zero charge (lam-independent) [exact]")
d=defaultdict(list)
for lam in dominant(4,-6,6):
    if sum(lam)==0:
        m=pieri_count(lam)
        if m: d[E(lam,Fr(0))].append((lam,m,1 if all(v%2==0 for v in lam) else 0))
for Ev in sorted(d)[:8]:
    print("   E L=",Ev," mult=",sum(dimU(l)*m for l,m,s in d[Ev])," :",d[Ev])
print("  -> E=0 is the harmonic one-form d(theta) (b_1=1); E L=2 is the adjoint of SU(4): Killing one-forms, 2 = 2 x Einstein constant.")
# ---------- spinors on M
pw=[(2,0),(1,1),(1,-1),(0,2)]
S=Counter()
import itertools
for sg in itertools.product([1,-1],repeat=4):
    a=sum(s*w[0] for s,w in zip(sg,pw)); b=sum(s*w[1] for s,w in zip(sg,pw))
    assert a%2==0 and b%2==0
    S[(a//2,b//2)]+=1
def su2xsu2(j1,j2):
    r=Counter()
    for a in range(int(2*j1)+1):
        for b in range(int(2*j2)+1):
            m1=-j1+a; m2=-j2+b; r[(int(m1+m2),int(m1-m2))]+=1
    return r
ref=su2xsu2(Fr(3,2),Fr(1,2))+su2xsu2(Fr(1,2),Fr(3,2))
print("\nspin module character == (3/2,1/2)+(1/2,3/2):",S==ref," dim",sum(S.values())," [exact]; matches the explicit Clifford weights in q1 log [float]")
print("spinor spectrum on M=SU(4)/SO(4): D^2 L = Casimir(lambda) + 9/8  (Parthasarathy; scal/8 = 9/8, K-Casimir on spin module = 9/8 checked in q1)")
d=defaultdict(list)
for lam in dominant(4,0,6):
    if lam[3]!=0: continue
    m=inv_so(mul(chi_so(lam),S))
    if m: d[E_su(lam)+Fr(9,8)].append((lam,m))
for v in sorted(d)[:10]:
    print("   D^2 L=",v," total mult=",sum(dimU(l)*m for l,m in d[v])," :",d[v])
print("  Friedrich bound 9*scal/32 = 81/32 ;  lowest found:",min(d))
lows=sorted(d)[:6]
print("  ratios of D^2 to the lowest:",[v/lows[0] for v in lows])
