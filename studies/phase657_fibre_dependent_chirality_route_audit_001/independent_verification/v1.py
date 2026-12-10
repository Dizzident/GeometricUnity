import sympy as sp, itertools
from sympy import Matrix, Rational as R, symbols, eye, zeros
lam=symbols('lam')
eta=sp.diag(1,-1,-1,-1)
def E(i,j):
    m=zeros(4,4); m[i,j]=1; return m
basis=[E(i,j) for i in range(4) for j in range(4)]
def vec(M): return [M[i,j] for i in range(4) for j in range(4)]
def sig(X): return -eta*X.T*eta      # h = fixed
def th(X): return -X.T
def eig(sA,sB):
    # common eigenspace: sigma=sA, theta=sB
    rows=[]
    for B in basis:
        rows.append(vec(sig(B)-sA*B)+vec(th(B)-sB*B))
    M=Matrix(rows).T   # 32 x 16 : columns = images of basis
    ns=M.nullspace()
    return [Matrix(4,4,list(v)) for v in ns]
kh=eig(1,1); kq=eig(-1,1); ph=eig(1,-1); pq=eig(-1,-1)
print("dims k∩h,k∩q,p∩h,p∩q:",len(kh),len(kq),len(ph),len(pq))
q=kq+pq
def G(X,Y): return (X*Y).trace()-lam*X.trace()*Y.trace()
# check G is the pullback of tr(g^-1 h g^-1 k)-lam tr tr with h=X eta+eta X^T at g=eta (factor 4)
for X in q:
    for Y in q:
        h=X*eta+eta*X.T; k=Y*eta+eta*Y.T
        lhs=(eta*h*eta*k).trace()-lam*(eta*h).trace()*(eta*k).trace()
        assert sp.simplify(lhs-4*G(X,Y))==0
Gm=Matrix(10,10,lambda i,j:G(q[i],q[j]))
print("G on k∩q:",Matrix(3,3,lambda i,j:G(kq[i],kq[j])))
Gp=Matrix(7,7,lambda i,j:G(pq[i],pq[j]))
print("cross block zero:",all(G(a,b)==0 for a in kq for b in pq))
print("det G on p∩q:",sp.factor(Gp.det()))
for l in [0,R(1,5),R(1,4),R(1,2),2]:
    ev=Gm.subs(lam,l).eigenvals()
    pos=sum(m for e,m in ev.items() if e>0); neg=sum(m for e,m in ev.items() if e<0); z=sum(m for e,m in ev.items() if e==0)
    print("lam",l,"inertia (+,-,0)",pos,neg,z)
# traceless p∩q positive; trace direction
I4=eye(4); print("G(I,I)=",sp.factor(G(I4,I4)))
# isotropy boost on q: ad(B) with B boost in p∩h
B=E(0,1)+E(1,0)
assert sig(B)==B
def coords(X,bas):
    M=Matrix([vec(b) for b in bas]).T
    return M.solve_least_squares(Matrix(vec(X))) if False else (M.T*M).inv()*M.T*Matrix(vec(X))
adB=Matrix.hstack(*[coords(B*X-X*B,q) for X in q])
t=symbols('t'); print("charpoly ad(boost)|q:",sp.factor(adB.charpoly(t).as_expr()))
Rr=E(1,2)-E(2,1)
adR=Matrix.hstack(*[coords(Rr*X-X*Rr,q) for X in q])
print("charpoly ad(rotation)|q:",sp.factor(adR.charpoly(t).as_expr()))
# ad(B) skew wrt G ?
Gn=Gm.subs(lam,1)
print("boost G-skew:", (adB.T*Gn+Gn*adB)==zeros(10,10))
# orientation characters of O(1,3) elements on q (Ad action X->A X A^-1)
def detAd(A,bas):
    M=Matrix.hstack(*[coords(A*X*A.inv(),bas) for X in bas]); return M.det()
for name,A in [("P=diag(1,-1,-1,-1)",eta),("refl diag(1,1,1,-1)",sp.diag(1,1,1,-1)),("T=diag(-1,1,1,1)",sp.diag(-1,1,1,1)),("diag(-1,-1,1,1)",sp.diag(-1,-1,1,1)),("-I",-eye(4))]:
    print(name,"det A",A.det(),"det on k∩q",detAd(A,kq),"det on p∩q",detAd(A,pq),"det on q",detAd(A,q))
# inversion g->g^-1 at g=eta: h -> -eta h eta ; X=(h eta)/2 -> -eta X eta
Minv=Matrix.hstack(*[coords(-eta*X*eta,q) for X in q]); print("g->g^-1 differential det on q:",Minv.det(), "isometry:", (Minv.T*Gm*Minv-Gm).applyfunc(sp.simplify)==zeros(10,10))
# det of Sym^2(A) for general A = det(A)^5
a=sp.symbols('a0:16'); A=Matrix(4,4,a)
sym=[(i,j) for i in range(4) for j in range(i,4)]
def symact(A):
    cols=[]
    for (i,j) in sym:
        S=zeros(4,4); S[i,j]=1; S[j,i]=1
        T=A.T*S*A
        cols.append([T[k,l] for (k,l) in sym])
    return Matrix(cols).T
import random
random.seed(1)
for _ in range(4):
    An=Matrix(4,4,[random.randint(-3,3) for _ in range(16)])
    if An.det()!=0: print("det A",An.det(),"det Sym2(A)",symact(An).det(),"= det^5:",symact(An).det()==An.det()**5)
# ranks: k∩q abelian plane?
br=[kq[i]*kq[j]-kq[j]*kq[i] for i,j in [(0,1),(0,2),(1,2)]]
print("rank of brackets in k∩q:",Matrix([vec(b) for b in br]).rank())
# centraliser in q of generic traceless diagonal
D=sp.diag(1,2,5,-8)
rows=Matrix.hstack(*[Matrix(vec(D*X-X*D)) for X in q]); print("centraliser of diag(1,2,5,-8) in q dim:",10-rows.rank(),"(incl. identity)")
# generic semisimple element of q with compact part: X = a*K + diag; centraliser dimension
import random
for trial in range(3):
    X=sum((random.randint(-5,5)*b for b in q),zeros(4,4))
    cp=X.charpoly(t).as_expr(); sqf=sp.Poly(cp,t).sqf_list()
    rows=Matrix.hstack(*[Matrix(vec(X*Y-Y*X)) for Y in q])
    print("random q element: charpoly squarefree:",all(m==1 for _,m in sqf[1]),"centraliser in q dim",10-rows.rank(), "disc sign / #real roots:",len(sp.Poly(cp,t).real_roots()))
