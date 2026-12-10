import sympy as sp
from sympy import Matrix, I, eye, zeros, symbols, exp, diff, simplify, sqrt
from sympy.physics.quantum import TensorProduct as TP
sx=Matrix([[0,1],[1,0]]); sy=Matrix([[0,-I],[I,0]]); sz=Matrix([[1,0],[0,-1]]); one=eye(2)
y0,y1=symbols('y0 y1',real=True); w0,w1=symbols('w0 w1',positive=True)
# signature (1,1): s0=+1 (space), s1=-1 (time)
s=[1,-1]
def gens(t):
    # 4 anticommuting generators: gamma_k^2=s_k, Gamma_k^2=t_k
    base=[TP(sx,one),TP(sy,one),TP(sz,sx),TP(sz,sy)]   # all square +1, anticommute
    f=lambda M,sgn: M if sgn==1 else I*M
    g=[f(base[0],s[0]),f(base[2],s[1])]; Gm=[f(base[1],t[0]),f(base[3],t[1])]
    allg=g+Gm
    for a in range(4):
        for b in range(a+1,4): assert allg[a]*allg[b]+allg[b]*allg[a]==zeros(4,4)
    return g,Gm
def Dop(g,Gm,psi,c):
    return g[0]*diff(psi,y0)+g[1]*diff(psi,y1)+c[0]*y0*Gm[0]*psi+c[1]*y1*Gm[1]*psi
for name,t in [("uniform",[-1,-1]),("matched",[-1,1]),("reversed",[1,-1])]:
    g,Gm=gens(t)
    Sig=[g[k]*Gm[k] for k in range(2)]
    print(name,"Sigma_k^2:",[ (Sig[k]**2)[0,0] for k in range(2)], "Sigma commute:",Sig[0]*Sig[1]==Sig[1]*Sig[0])
    # product zero modes: psi = exp(-(1/2) sum c_k s_k y_k^2 Sigma_k) u ; exact matrix exponential
    c=[w0,w1]
    U=sp.simplify(sp.exp(-sp.Rational(1,2)*(c[0]*s[0]*y0**2*Sig[0]+c[1]*s[1]*y1**2*Sig[1])))
    res=sp.simplify(Dop(g,Gm,U,c))
    print("   general product solution D(exp(..)u)=0 for all u:",res==zeros(4,4))
    # joint eigenvectors of Sigma -> scalar factors
    P,Dg=(Sig[0]+2*Sig[1]).diagonalize()
    for i in range(4):
        u=P[:,i]; e0=sp.simplify((Sig[0]*u)[sp.Matrix(u).tolist().index(next(r for r in u.tolist() if r[0]!=0))]/next(r[0] for r in u.tolist() if r[0]!=0))
        e1=sp.simplify((Sig[1]*u)[sp.Matrix(u).tolist().index(next(r for r in u.tolist() if r[0]!=0))]/next(r[0] for r in u.tolist() if r[0]!=0))
        print("   eps=",(e0,e1)," factor: exp(",sp.simplify(-sp.Rational(1,2)*(c[0]*s[0]*y0**2*e0+c[1]*s[1]*y1**2*e1)),")")
# matched: level structure
g,Gm=gens([-1,1]); Sig=[g[k]*Gm[k] for k in range(2)]
chi=sp.simplify(Sig[0]*Sig[1])   # chirality (product of all four generators up to phase); squares to 1
assert chi**2==eye(4)
c=[w0,w1]
def D(psi): return sp.simplify(Dop(g,Gm,psi,c))
# ground mode
P,_=(Sig[0]+2*Sig[1]).diagonalize()
vecs={}
for i in range(4):
    u=P[:,i]; j=[k for k in range(4) if u[k]!=0][0]
    vecs[(sp.simplify((Sig[0]*u)[j]/u[j]),sp.simplify((Sig[1]*u)[j]/u[j]))]=u
G0=exp(-w0*y0**2/2-w1*y1**2/2)
# ground: need eps'_k = s_k eps_k = +1 -> eps0=+1, eps1=-1
ug=vecs[(1,-1)]
print("ground Gaussian zero mode:",D(G0*ug)==zeros(4,1)," chirality:",(chi*ug)[[k for k in range(4) if ug[k]!=0][0]]/ug[[k for k in range(4) if ug[k]!=0][0]])
# level space (N0,N1): spanned by R0^{n0}R1^{n1} G0 * u(eps) with N_k=n_k+(1-eps'_k)/2
def phi(n0,n1):
    f=G0
    for _ in range(n0): f=diff(f,y0)-w0*y0*f
    for _ in range(n1): f=diff(f,y1)-w1*y1*f
    return sp.expand(f)
def level(N0,N1):
    out=[]
    for e0p in (1,-1):
        for e1p in (1,-1):
            n0=N0-(1-e0p)//2; n1=N1-(1-e1p)//2
            if n0<0 or n1<0: continue
            out.append((phi(n0,n1), vecs[(e0p*s[0],e1p*s[1])], e0p*e1p))
    return out
def kernel_on_level(N0,N1,subs):
    L=level(N0,N1); n=len(L)
    # ansatz sum a_i f_i u_i ; solve D=0
    a=sp.symbols('a0:%d'%n)
    psi=sum((a[i]*L[i][0]*L[i][1] for i in range(n)),zeros(4,1))
    r=Dop(g,Gm,psi,c).subs(subs)
    eqs=[]
    for comp in r:
        pol=sp.Poly(sp.simplify(comp/G0.subs(subs)),y0,y1)
        eqs+=pol.coeffs()
    sol=sp.linsolve(eqs,a)
    A=sp.Matrix([[sp.diff(e,ai) for ai in a] for e in eqs])
    ker=A.nullspace()
    # chirality split
    chis=[L[i][2]*(-1) for i in range(n)]  # relative sign only
    plus=[i for i in range(n) if L[i][2]==1]; minus=[i for i in range(n) if L[i][2]==-1]
    kp=A[:,plus].nullspace() if plus else []; km=A[:,minus].nullspace() if minus else []
    return n,len(ker),len(kp),len(km)
for subs,label in [({w0:1,w1:1},"equal slopes 1:1"),({w0:2,w1:3},"slopes 2:3"),({w0:1,w1:sqrt(2)},"slopes 1:sqrt2")]:
    print(label)
    tot=0
    for N0 in range(0,5):
        for N1 in range(0,5):
            n,k,kp,km=kernel_on_level(N0,N1,subs)
            if k: print("   level",(N0,N1),"dim",n,"kernel",k,"by sign of eps0'eps1':",kp,km); tot+=k
    print("   total kernel on levels N<=4:",tot)
