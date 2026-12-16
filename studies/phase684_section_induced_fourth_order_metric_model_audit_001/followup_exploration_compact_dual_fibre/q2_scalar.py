# Q2: scalar spectrum on F=U(4)/O(4). E*L = C_U(2mu)/4 + (sum 2mu)^2/4 * x, x=lam/(1-4lam).
from fractions import Fraction as Fr
from collections import defaultdict
import sympy as sp
from lib import *
n=4
# ---- (a) direct symbolic check of normalisation: highest-weight functions prod_k minor_k(S)^(mu_k-mu_{k+1})
lam,t=sp.symbols('lam t')
def Eij(i,j):
    m=sp.zeros(n,n); m[i,j]=1; return m
H=[Eij(i,j)+Eij(j,i) for i in range(n) for j in range(i+1,n)]+[sp.diag(1,-1,0,0),sp.diag(1,1,-2,0),sp.diag(1,1,1,-3),sp.eye(n)]
norm=lambda h:(h*h).trace()-lam*h.trace()**2
# an exact unitary: product of exact Givens rotations with phases
def giv(i,j,c,s,ph):
    m=sp.eye(n); m[i,i]=c; m[j,j]=c; m[i,j]=-s*sp.conjugate(ph); m[j,i]=s*ph; return m
R=sp.Rational
U=giv(0,1,R(3,5),R(4,5),(3+4*sp.I)/5)*giv(1,2,R(5,13),R(12,13),sp.I)*giv(2,3,R(8,17),R(15,17),(4-3*sp.I)/5)*giv(0,3,R(4,5),R(3,5),(5+12*sp.I)/13)*giv(0,2,R(12,13),R(5,13),1)*sp.diag((3+4*sp.I)/5,1,sp.I,(8-15*sp.I)/17)
assert sp.simplify(U*U.H-sp.eye(n))==sp.zeros(n,n)
def lap_over_f(mu):
    """-Laplacian(f)/f at S=U U^T for f=prod minors^(a_k), exact, symbolic lam."""
    a=[mu[k]-mu[k+1] for k in range(3)]+[mu[3]]
    tot=0
    for h in H:
        St=U*(sp.eye(n)+sp.I*t*h-t**2*h*h/2)*U.T
        d1=0; d2=0
        for k in range(4):
            if a[k]==0: continue
            mk=sp.expand(St[:k+1,:k+1].det())
            m0=mk.subs(t,0); m1=sp.diff(mk,t).subs(t,0); m2=sp.diff(mk,t,2).subs(t,0)
            d1+=a[k]*m1/m0; d2+=a[k]*(m2/m0-(m1/m0)**2)
        tot+= (d1**2+d2)/norm(h)
    return sp.simplify(-tot)
print("(a) direct check of E formula on explicit eigenfunctions (principal-minor products), symbolic lam [exact]")
x=lam/(1-4*lam)
for mu in [(1,0,0,0),(1,1,0,0),(1,1,1,0),(1,1,1,1),(2,0,0,0),(2,1,0,0),(1,0,0,-1),(1,1,-1,-1),(2,1,0,-1)]:
    l2=tuple(2*m for m in mu)
    formula=sp.Rational(CU(l2),4)+sp.Rational(sum(l2)**2,4)*x
    direct=lap_over_f(mu)
    print("  mu=",mu," direct=",sp.factor(direct)," formula-direct=",sp.simplify(formula-direct))
print("  (mu=(1,0,0,0) is the function S_11 = (U U^T)_11, i.e. tr(U U^T A) with A=E_11: E L = 5/2 + lam/(1-4lam))")

# ---- (b) spectrum lists
B=7
mus=[m for m in dominant(4,-B,B)]
def table(lamp,maxn=12):
    xx=xof(lamp)
    d=defaultdict(list)
    for mu in mus:
        l2=tuple(2*m for m in mu)
        d[E(l2,xx)].append(mu)
    return d
for lamp in [Fr(0),Fr(1,8)]:
    d=table(lamp)
    print(f"\n(b) lam={lamp}: lowest distinct eigenvalues E*L, total multiplicity, contributing mu  [exact]; complete below {B*B} since E*L>=sum mu_i^2 here")
    for Ev in sorted(d)[:13]:
        print("   E L=",Ev," mult=",sum(dimU(tuple(2*m for m in mu)) for mu in d[Ev])," mu:",d[Ev])
# zero charge sector (lam-independent)
print("\n(c) zero-charge sector of F (sum mu=0), lam-independent [exact]")
z=defaultdict(list)
for mu in mus:
    if sum(mu)==0: z[E(tuple(2*m for m in mu),Fr(0))].append(mu)
vals=sorted(z)[:14]
for Ev in vals:
    print("   E L=",Ev," mult=",sum(dimU(tuple(2*m for m in mu)) for mu in z[Ev])," mu:",z[Ev], " ratio to first nonzero:", (Ev/vals[1] if Ev else 0))
# M=SU(4)/SO(4) alone: spherical reps lambda with all differences even, lambda_4=0
print("\n(d) SU(4)/SO(4) alone (circle dropped): E L = Casimir, spherical = all Dynkin labels even [exact]")
m=defaultdict(list)
for l in dominant(4,0,12):
    if l[3]==0 and all(v%2==0 for v in l):
        m[E_su(l)].append(l)
vals=sorted(m)[:14]
for Ev in vals:
    print("   E L=",Ev," mult=",sum(dimU(l) for l in m[Ev])," lambda:",m[Ev]," Z4-invariant (descends to zero charge on F):",[sum(l)%8==0 for l in m[Ev]], " ratio to first nonzero:", (Ev/vals[1] if Ev else 0))
