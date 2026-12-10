import sympy as sp
from sympy import Matrix, I, Rational as R, zeros
from p1 import *
p = sp.symbols('p0:4', real=True)
pl = [eta[m,m]*p[m] for m in range(4)]
pslash = sum((g[m]*pl[m] for m in range(4)), zeros(4))
def gauge_test(n,a,b,A):
    K = Kmat(n,a,b,A,list(p))
    N = K.shape[0]
    c = sp.symbols('c'); w = sp.symbols('w1:%d'%(n+1))
    res=[]
    for comp in (2,3):               # right-handed eps
        eps = zeros(4,1); eps[comp]=1
        d = zeros(N,1)
        for mu in range(4):
            v = pl[mu]*eps + c*gl[mu]*pslash*eps      # delta psi_mu (lower index)
            assert v[0]==0 and v[1]==0
            d[2*mu]=v[2]; d[2*mu+1]=v[3]
        for i in range(n):
            v = w[i]*pslash*eps
            assert v[2]==0 and v[3]==0
            d[8+2*i]=v[0]; d[8+2*i+1]=v[1]
        res += list((K*d).applyfunc(sp.expand))
    eqs=[]
    for x in res: eqs += sp.Poly(x,*p).coeffs()
    return sp.solve(eqs,[c]+list(w),dict=True)
print("n=0 RS (a=-1,b=1/2... use a=-1,b=1,alpha=-3/2):", gauge_test(0,R(-1),[1],Matrix([[R(-3,2)]])))
print("n=0 off hyp:", gauge_test(0,R(-1),[1],Matrix([[R(-1)]])))
# n=1 strict member with cross coupling: build via G-transform
Gm = Matrix([[1+I,2],[R(1,2),1-I]]); D = sp.diag(-R(3,2),2)
A = (Gm.H*D*Gm).applyfunc(sp.expand); b = list(Gm.H*Matrix([1,0]))
print("n=1 on hyp, hyp value:", sp.expand(2*(-1)*A.det()-3*(Matrix(b).H*A.adjugate()*Matrix(b))[0,0]), gauge_test(1,R(-1),b,A))
