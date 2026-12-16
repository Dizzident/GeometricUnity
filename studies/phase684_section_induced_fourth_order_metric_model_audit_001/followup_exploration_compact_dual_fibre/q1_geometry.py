# Q1: geometry of F=U(4)/O(4) and M=SU(4)/SO(4). L=1 throughout.
import sympy as sp, numpy as np, itertools
n=4
lam=sp.symbols('lam')
def Eij(i,j):
    m=sp.zeros(n,n); m[i,j]=1; return m
# orthogonal basis of Sym(4): 9 traceless + identity
H=[Eij(i,j)+Eij(j,i) for i in range(n) for j in range(i+1,n)]
H+= [sp.diag(1,-1,0,0), sp.diag(1,1,-2,0), sp.diag(1,1,1,-3)]
I4=sp.eye(n)
form=lambda a,b: (a*b).trace()-lam*a.trace()*b.trace()
print("[exact] norms of traceless basis:",[form(h,h) for h in H])
print("[exact] norm of identity direction:",sp.factor(form(I4,I4)))
print("[exact] cross terms identity/traceless:",[form(h,I4) for h in H])
for v in [0,sp.Rational(1,8),sp.Rational(1,4),sp.Rational(1,2),1]:
    print("   lam=",v," identity norm=",form(I4,I4).subs(lam,v))
print("[exact] central orbit S=exp(i theta)1, theta in [0,2pi): length = 2 pi sqrt(L*|4(1-4lam)|) = 4 pi sqrt(L|1-4lam|)")
print("        transverse period (theta ~ theta+pi/2, since i*S0 is again det-1 symmetric unitary): pi sqrt(L|1-4lam|)")
# Z_4 check: i*1 is symmetric unitary of det 1
print("[exact] det(i*1)=",(sp.I*I4).det())
# orientability: reflection D=diag(-1,1,1,1) on Sym(4) and on traceless part
D=sp.diag(-1,1,1,1)
allb=H+[I4]
def coords(m):  # coordinates in orthogonal basis (lam=0 form)
    return [ (m*b).trace()/ (b*b).trace() for b in allb]
A=sp.Matrix([coords(D*b*D) for b in allb])
print("[exact] det of Ad(diag(-1,1,1,1)) on Sym(4):",A.det()," -> F=U(4)/O(4) is non-orientable")
# Ricci of M with metric <A,B>=-4 tr(AB) on p = i*Sym0(4):  R(X,Y)Z=-[[X,Y],Z]
P=[sp.I*h/2 for h in H]   # A = i h/2, <A,A> = tr h^2
ip=lambda a,b: -4*(a*b).trace()
N=[ip(p,p) for p in P]
br=lambda a,b: a*b-b*a
ric=sp.zeros(9,9)
for y in range(9):
    for z in range(9):
        s=0
        for a in range(9):
            R=-br(br(P[a],P[y]),P[z])
            s+= ip(R,P[a])/N[a]
        ric[y,z]=sp.simplify(s)
g=sp.Matrix(9,9,lambda i,j: ip(P[i],P[j]))
print("[exact] Ric == 1*g on SU(4)/SO(4):", sp.simplify(ric-g)==sp.zeros(9,9), "; scalar curvature =", sum(ric[i,i]/N[i] for i in range(9)))
# spin: loop exp(t*J12) in SO(4) acting on traceless Sym: rotation weights
J=Eij(0,1)-Eij(1,0)
adJ=sp.Matrix([coords(J*b-b*J)[:9] for b in H]).T
ev=adJ.eigenvals()
print("[exact] eigenvalues of ad(J12) on Sym0(4):",ev)
pos=sorted([sp.im(k) for k,m in ev.items() for _ in range(m) if sp.im(k)>0])
print("   positive rotation weights:",pos," sum mod 2 =",sum(pos)%2," -> isotropy lifts to Spin(9): M is spin")
print("   general n: weights 2,1^(n-2): sum = n mod 2 -> SU(n)/SO(n) spin iff n even [hand]")
# [float] explicit spin module: Casimir of k on S, and SO(4) torus weights of S
s1=np.array([[0,1],[1,0]],complex); s2=np.array([[0,-1j],[1j,0]]); s3=np.diag([1.,-1]).astype(complex); e=np.eye(2)
def kron(*a):
    r=np.eye(1)
    for x in a: r=np.kron(r,x)
    return r
gam=[]
for k in range(4):
    pre=[s3]*k; post=[e]*(3-k)
    gam.append(kron(*pre,s1,*post)); gam.append(kron(*pre,s2,*post))
gam.append(kron(s3,s3,s3,s3))
Pn=[np.array(p.tolist(),complex)/np.sqrt(float(Ni)) for p,Ni in zip(P,N)]
ipn=lambda a,b: (-4*np.trace(a@b)).real
def spin(Z):
    S=np.zeros((16,16),complex)
    for a in range(9):
        c=Z@Pn[a]-Pn[a]@Z
        for b in range(9):
            S+= 0.25*ipn(c,Pn[b])*gam[a]@gam[b]
    return S
Ks=[]
for i in range(4):
    for j in range(i+1,4):
        Z=np.zeros((4,4),complex); Z[i,j]=1; Z[j,i]=-1; Ks.append(Z/(2*np.sqrt(2)))
Cas=-sum(spin(Z)@spin(Z) for Z in Ks)
print("[float] Casimir of so(4) on spin module (expect 9/8 * identity = scal/8):",np.allclose(Cas,9/8*np.eye(16)), np.round(np.linalg.eigvalsh((Cas+Cas.conj().T)/2),10)[[0,-1]])
Z12=np.zeros((4,4),complex); Z12[0,1]=1; Z12[1,0]=-1
Z34=np.zeros((4,4),complex); Z34[2,3]=1; Z34[3,2]=-1
w,v=np.linalg.eig(spin(Z12)); 
A1=spin(Z12); A2=spin(Z34)
# simultaneous diagonalisation
w,v=np.linalg.eig(A1+np.pi*A2)
pairs=sorted([(round((np.linalg.inv(v)@A1@v)[i,i].imag,6),round((np.linalg.inv(v)@A2@v)[i,i].imag,6)) for i in range(16)])
print("[float] torus weights (a,b) of spin module:",pairs)
