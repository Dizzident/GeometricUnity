# EXACT proof of the spinor mass shell on Y(13,1), all lam > 1/4 and all L > 0:
#   with D = Gamma^A(mu_A + rho_A) + T on N-invariant waves,  T = T0 + s T1,  s = 1/sqrt(4lam-1), L = 1 (L restored by homogeneity),
#   claim:  (Gamma^t T)^2 = -5/16,  Gamma^t Gamma^k Gamma^t T + Gamma^t T Gamma^t Gamma^k = 0 (k Cartan)  =>  x^2 = -(|nu|^2 + 5/16).
# Arithmetic: sympy numbers in Q(sqrt2, i)[s]; matrices are sparse dicts.
import sympy as sp, itertools, sys
from sympy import Rational as Q, sqrt, I
s=sp.Symbol('s',positive=True)   # s = 1/sqrt(4 lam - 1)
OFF=[(0,1),(0,2),(0,3),(1,2),(1,3),(2,3)]
def E5(): return sp.zeros(5,5)
B=[]
for i in range(4):
    M=E5(); M[i,4]=1; B.append(M)
for (i,j) in OFF:
    M=E5(); M[i,j]=1/sqrt(2); B.append(M)
for v in ([1,1,-1,-1],[1,-1,1,-1],[1,-1,-1,1]):
    M=E5()
    for i in range(4): M[i,i]=Q(v[i],4)
    B.append(M)
M=E5()
for i in range(4): M[i,i]=-s/4
B.append(M)
n=14; eta=[1]*13+[-1]
# metric check with symbolic lam = (1/s^2+1)/4
lam=(1/s**2+1)/4
def gf(A,Bm):
    h=A[:4,:4]+A[:4,:4].T; k=Bm[:4,:4]+Bm[:4,:4].T
    return (A[:4,4].T*Bm[:4,4])[0,0]+(h*k).trace()-lam*h.trace()*k.trace()
Gm=sp.Matrix(n,n,lambda a,b: sp.simplify(gf(B[a],B[b])))
assert Gm==sp.diag(*eta), Gm
print("frame orthonormal for all lam (s symbolic): OK")
# structure constants by solving in the basis
cols=sp.Matrix([list(b) for b in B]).T
def comp(Mx):
    v=sp.Matrix(list(Mx)); sol=[0]*n
    # basis matrices have disjoint supports except the 4 diagonal ones
    for a in range(4): sol[a]=Mx[a,4]
    for k,(i,j) in enumerate(OFF): sol[4+k]=Mx[i,j]*sqrt(2)
    d=[Mx[i,i] for i in range(4)]
    for k,vv in enumerate(([1,1,-1,-1],[1,-1,1,-1],[1,-1,-1,1])): sol[10+k]=sum(vv[i]*d[i] for i in range(4))
    sol[13]=-sum(d)/s
    assert sp.simplify(cols*sp.Matrix(sol)-v)==sp.zeros(25,1)
    return [sp.nsimplify(sp.simplify(x)) for x in sol]
c=[[comp(B[a]*B[b]-B[b]*B[a]) for b in range(n)] for a in range(n)]
Gam=[[[sp.simplify(Q(1,2)*(c[a][b][d]*eta[d]-c[b][d][a]*eta[a]+c[d][a][b]*eta[b])) for d in range(n)] for b in range(n)] for a in range(n)]
rho=[sp.simplify(-Q(1,2)*sum(eta[a]*Gam[a][a][b] for a in range(n))) for b in range(n)]
print("rho (legs 10..13):",rho[10:], " others zero:",all(r==0 for r in rho[:10]))
print("scalar: |rho_S|^2 - rho_t^2 =",sp.simplify(sum(r**2 for r in rho[10:13])-rho[13]**2)," (= 5/4 - s^2/4, s^2 = 1/(4lam-1))")
# Clifford algebra as signed/phase monomials: basis element = sorted tuple of indices; Gamma_a^2 = eta_a
def mul_mono(A,Bt):
    sign=1; lst=list(A)
    for b in Bt:
        # move b into place
        pos=len(lst)
        while pos>0 and lst[pos-1]>b: pos-=1; sign=-sign
        if pos>0 and lst[pos-1]==b:
            sign*=eta[b]; lst.pop(pos-1)
        else: lst.insert(pos,b)
    return tuple(lst),sign
def mul(X,Y):
    out={}
    for A,x in X.items():
        for Bt,y in Y.items():
            m,sg=mul_mono(A,Bt); out[m]=out.get(m,0)+sg*x*y
    return {k:sp.expand(v) for k,v in out.items() if sp.expand(v)!=0}
def add(X,Y,f=1):
    out=dict(X)
    for k,v in Y.items(): out[k]=sp.expand(out.get(k,0)+f*v)
    return {k:v for k,v in out.items() if v!=0}
def gam_up(a): return {(a,):eta[a]}
# T = Gamma^A Omega_A - rho_A Gamma^A,  Omega_A = -(1/4) Gam_{A B D} Gamma^B Gamma^D
T={}
for a in range(n):
    for b in range(n):
        for d in range(n):
            if b!=d and Gam[a][b][d]!=0:
                t=mul(mul(gam_up(a),gam_up(b)),gam_up(d)); T=add(T,{k:-Q(1,4)*Gam[a][b][d]*v for k,v in t.items()})
for a in range(n):
    if rho[a]!=0: T=add(T,gam_up(a),-rho[a])
print("T: number of Clifford monomials:",len(T)," degrees:",sorted(set(len(k) for k in T)))
print("  degree-1 part (should vanish after the rho shift):",{k:v for k,v in T.items() if len(k)==1})
Gt=gam_up(13); GtT=mul(Gt,T); sq=mul(GtT,GtT)
print("(Gamma^t T)^2 =",sq)
ok=True
for k in (10,11,12):
    Gk=gam_up(k); X=add(mul(mul(mul(Gt,Gk),Gt),T),mul(mul(GtT,Gt),Gk)); print(f" anticommutator term, Cartan leg {k}:",X); ok=ok and X=={}
print("RESULT: x^2 = -(|nu|^2 + m2), m2 =", sp.simplify(-sq.get((),0)), " exact, independent of s (hence of lam):", ok and set(sq.keys())<= {()} and sp.simplify(sq.get((),0)).free_symbols==set())
