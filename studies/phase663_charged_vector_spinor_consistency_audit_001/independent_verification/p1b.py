import sympy as sp, random, itertools
from sympy import Matrix, I, Rational as R, zeros, eye
from p1 import *
random.seed(662663)
def rr(lo=-3,hi=3,den=3):
    return R(random.randint(lo*den,hi*den),den)
def rc(): return rr()+I*rr()
def randherm(m):
    A = zeros(m)
    for i in range(m):
        A[i,i]=rr()
        for j in range(i+1,m):
            A[i,j]=rc(); A[j,i]=sp.conjugate(A[i,j])
    return A
def hyp(a,b,A):
    b = Matrix(b)
    return sp.simplify(2*a*A.det() - 3*(b.H*A.adjugate()*b)[0,0]) if A.shape[0]>1 else sp.simplify(2*a*A[0,0]-3*abs(b[0])**2)
def show(tag,n,a,b,A,verbose=True):
    h,N32,N12,out = analyse(n,a,b,A)
    print(tag, "| a=%s b=%s A=%s | hyp=%s | healthy=%s N3/2=%d N1/2=%d"%(a,list(b),A.tolist(),hyp(a,b,A),h,N32,N12))
    if verbose:
        for hh,r in out.items():
            print("      h=%5s size=%d absent=%d gauge=%d gdeg=%s divisor=%s phys=%s Tfull=%s %s"%(hh,r['size'],r['absent'],r['gauge'],r.get('gauge_deg'),r.get('divisor'),r.get('phys'),r.get('Tinertia_full'),r.get('why')))
    return h,N32,N12,out

print("=== n=0: symbolic helicity-1/2 block")
al,aa = sp.symbols('alpha a', real=True)
bl = blocks(0, aa, [1], Matrix([[al]]))
for h,Kb in bl.items():
    print(" h=",h," det =", sp.factor(Kb.det()), " det T =", sp.factor(Kb.diff(Es).det()))
print("=== n=0 line scans (b=1)")
for a in (1,-1,2):
  for alpha in (R(3,2)/a, 0, 1, -1, 5, -5, R(3,2)/a+R(1,100), R(3,2)/a-R(1,100)):
    show("n0",0,a,[1],Matrix([[alpha]]),verbose=(alpha in (R(3,2)/a,0)))
print("=== n=0 special loci")
show("b=0,a!=0",0,1,[0],Matrix([[1]]))
show("a=0,b!=0",0,0,[1],Matrix([[1]]))
show("a=0,b!=0,al=0",0,0,[1],Matrix([[0]]))
show("a=0,b=0",0,0,[0],Matrix([[1]]))
show("complex b on hyp",0,2,[1+2*I],Matrix([[R(15,4)]]))
