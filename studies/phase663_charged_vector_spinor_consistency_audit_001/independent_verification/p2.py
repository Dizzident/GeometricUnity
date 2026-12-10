"""(d),(e),(g): own conventions. numpy with exact-ish entries (multiples of 1/2, 1/3), ranks by SVD with wide gaps."""
import numpy as np, itertools, sympy as sp
np.set_printoptions(linewidth=200, precision=4, suppress=True)
rng = np.random.default_rng(663)

# ---------- (d) Lorentz part, exact sympy
from sympy import Matrix, I, Rational as R, zeros, eye
s0 = eye(2); s1 = Matrix([[0,1],[1,0]]); s2 = Matrix([[0,-I],[I,0]]); s3 = Matrix([[1,0],[0,-1]])
def blk(a,b,c,d): return Matrix(sp.BlockMatrix([[a,b],[c,d]]))
Z2 = zeros(2)
g = [blk(Z2,s0,s0,Z2)] + [blk(Z2,s,-s,Z2) for s in (s1,s2,s3)]
eta = sp.diag(1,-1,-1,-1)
gl = [eta[m,m]*g[m] for m in range(4)]
g5 = I*g[0]*g[1]*g[2]*g[3]
from sympy.combinatorics import Permutation
def g3(m,n,r):
    if len({m,n,r})<3: return zeros(4)
    tot = zeros(4); idx=[m,n,r]
    for perm in itertools.permutations(range(3)):
        tot += Permutation(list(perm)).signature()*g[idx[perm[0]]]*g[idx[perm[1]]]*g[idx[perm[2]]]
    return tot/6
def eps4(*ix):
    if len(set(ix))<4: return 0
    return Permutation(list(ix)).signature()      # eps^{0123}=+1
ok=True; cs=set()
for m,n,r in itertools.product(range(4),repeat=3):
    rhs = zeros(4)
    for s in range(4): rhs += eps4(m,n,r,s)*gl[s]*g5
    lhs = g3(m,n,r)
    if lhs!=zeros(4):
        # find c
        q = [(lhs[i,j]/rhs[i,j]) for i in range(4) for j in range(4) if rhs[i,j]!=0]
        cs |= set(sp.simplify(x) for x in q)
        ok &= (lhs - q[0]*rhs).applyfunc(sp.simplify)==zeros(4)
print("(d) gamma^{mu nu rho} = c eps^{mu nu rho sigma} gamma_sigma gamma5, c in", cs, "all triples ok:", ok)

import random
random.seed(5)
def grat(): return R(random.randint(-4,4),random.randint(1,3)) + I*R(random.randint(-4,4),random.randint(1,3))
def antiherm(d):
    X = Matrix(d,d,lambda i,j: grat()); return X - X.H
d=3
for trial in range(3):
    M = [antiherm(d) for _ in range(4)]         # stand-ins for D_mu (lower index), anti-Hermitian
    kron = sp.kronecker_product
    # K^{mu rho} = i gamma0 gamma^{mu nu rho} (x) M_nu  : L = psi^dag_mu K^{mu rho} psi_rho
    K = [[sum((kron(I*g[0]*g3(m,n,r), M[n]) for n in range(4)), zeros(4*d)) for r in range(4)] for m in range(4)]
    # Hermiticity of the form (uses M anti-Hermitian): (K^{mu rho})^dag = K^{rho mu}
    herm = all((K[m][r].H - K[r][m]).applyfunc(sp.expand)==zeros(4*d) for m in range(4) for r in range(4))
    # variation: sum_rho K^{mu rho} (1 (x) M_rho) eps  vs  (i/2) gamma0 gamma^{mu nu rho} (x) [M_nu,M_rho] eps  vs dual-F form
    good=True; good2=True
    Fm = [[M[n]*M[r]-M[r]*M[n] for r in range(4)] for n in range(4)]   # F_{nu rho} lower
    for m in range(4):
        lhs = sum((K[m][r]*kron(eye(4),M[r]) for r in range(4)), zeros(4*d))
        rhs = sum((kron(I/2*g[0]*g3(m,n,r), Fm[n][r]) for n in range(4) for r in range(4)), zeros(4*d))
        good &= (lhs-rhs).applyfunc(sp.expand)==zeros(4*d)
        # dual form: (i/2) gamma^{mu nu rho}F_{nu rho} = (i/2)*c*eps^{mu nu rho s} gamma_s g5 F_{nu rho} = i*c* Ft^{mu s} gamma_s g5,  Ft^{mu s} = 1/2 eps^{mu s nu rho}F_{nu rho}
        rhs2 = zeros(4*d)
        for s in range(4):
            Ft = sum((R(1,2)*eps4(m,s,n,r)*Fm[n][r] for n in range(4) for r in range(4)), zeros(d))
            rhs2 += kron(g[0]*gl[s]*g5, Ft)
        c = list(cs)[0]
        good2 &= (rhs - (I*c)*rhs2).applyfunc(sp.expand)==zeros(4*d)
    print("   trial %d: form Hermitian %s; K(M eps) = (i/2) g0 gamma^{mnr}[M_n,M_r] eps: %s; = (i c) g0 Ft^{mu s} gamma_s g5 eps with i*c = %s: %s"%(trial,herm,good,I*c,good2))
# rank on right-handed eps for a constant abelian F (random real antisymmetric), eps in a charge-1 rep
Fn = rng.normal(size=(4,4)); Fn = Fn-Fn.T
gn = [np.array(x.tolist(),dtype=complex) for x in g]
def g3n(m,n,r):
    return np.array(g3(m,n,r).tolist(),dtype=complex)
G3 = {(m,n,r):g3n(m,n,r) for m,n,r in itertools.product(range(4),repeat=3)}
X = np.vstack([sum(G3[(m,n,r)]*Fn[n,r] for n in range(4) for r in range(4)) for m in range(4)])   # 16 x 4
PR = np.diag([0,0,1,1.]); PL = np.diag([1,1,0,0.])
print("   rank of eps -> gamma^{mu nu rho}F_{nu rho} eps on RH eps:", np.linalg.matrix_rank(X@PR[:,2:]), "of 2; on LH:", np.linalg.matrix_rank(X@PL[:,:2]))
# Fe-only / Fb-only / (anti)self-dual checks
for name,F in (("pure electric",np.array([[0,1,0,0],[-1,0,0,0],[0,0,0,0],[0,0,0,0.]])),("pure magnetic",np.array([[0,0,0,0],[0,0,1,0],[0,-1,0,0],[0,0,0,0.]]))):
    X = np.vstack([sum(G3[(m,n,r)]*F[n,r] for n in range(4) for r in range(4)) for m in range(4)])
    print("   %s constant F: rank on RH eps ="%name, np.linalg.matrix_rank(X@PR[:,2:]))
# complex (anti)self-dual F: does the obstruction vanish for one duality class?
def dual(F):
    Fu = np.diag([1,-1,-1,-1.])@F@np.diag([1,-1,-1,-1.])   # raise
    out = np.zeros((4,4),dtype=complex)
    for m,n,r,s in itertools.permutations(range(4)):
        out[m,n] += 0.5*eps4(m,n,r,s)*Fu[r,s]   # lower-index dual via eps_{mnrs} = -eps^{mnrs}
    return -out
F0 = rng.normal(size=(4,4)); F0=F0-F0.T
for sgn in (1,-1):
    Fc = F0 + sgn*1j*dual(F0)
    X = np.vstack([sum(G3[(m,n,r)]*Fc[n,r] for n in range(4) for r in range(4)) for m in range(4)])
    print("   complex F with F = %+di *F : rank RH eps %d, LH eps %d"%(sgn,np.linalg.matrix_rank(X@PR[:,2:],tol=1e-9),np.linalg.matrix_rank(X@PL[:,:2],tol=1e-9)))

# Lorentz: sesquilinear Pauli words between two RH vector-spinors: count invariants in conj(V) x V x F numerically
def lorentz_gens():
    out=[]
    for a,b in itertools.combinations(range(4),2):
        S = 0.25*(gn[a]@gn[b]-gn[b]@gn[a])
        J = np.zeros((4,4)); e=np.diag([1.,-1,-1,-1])
        J[a,b] += e[a,a]; J[b,a] -= e[b,b]      # on contravariant vectors
        out.append((S,J))
    return out
LG = lorentz_gens()
def count_inv(reps):
    """reps: list of lists of generator matrices (one per Lorentz generator) ; counts invariants in tensor product"""
    dims=[r[0].shape[0] for r in reps]; D=int(np.prod(dims)); rows=[]
    for k in range(6):
        tot=np.zeros((D,D),dtype=complex)
        for i,r in enumerate(reps):
            mats=[np.eye(dd) for dd in dims]; mats[i]=r[k]
            t=mats[0]
            for mm in mats[1:]: t=np.kron(t,mm)
            tot+=t
        rows.append(tot)
    sv=np.linalg.svd(np.vstack(rows),compute_uv=False)
    return int(np.sum(sv<1e-9))
SR=[S[2:,2:] for S,J in LG]; SL=[S[:2,:2] for S,J in LG]; V=[J for S,J in LG]
SRc=[x.conj() for x in SR]; SLc=[x.conj() for x in SL]
def tp(A,B): return [np.kron(a,np.eye(b.shape[0]))+np.kron(np.eye(a.shape[0]),b) for a,b in zip(A,B)]
VS_R = tp(V,SR); VS_Rc=[x.conj() for x in VS_R]; VS_L=tp(V,SL); VS_Lc=[x.conj() for x in VS_L]
F2 = [ (np.kron(J,np.eye(4))+np.kron(np.eye(4),J)) for J in V]   # all rank-2 tensors (includes F: antisym part)
# antisymmetric part projector
P = np.zeros((16,6));
for i,(a,b) in enumerate(itertools.combinations(range(4),2)):
    P[a*4+b,i]=1/np.sqrt(2); P[b*4+a,i]=-1/np.sqrt(2)
Fa = [P.T@x@P for x in F2]
print("(e) Lorentz invariants, zeroth order in derivatives, linear in F:")
print("    conj(psi_R) x psi_R x F (Dirac-type Pauli between same handedness):", count_inv([VS_Rc,VS_R,Fa]))
print("    psi_R x psi_R x F (Majorana-type Pauli):", count_inv([VS_R,VS_R,Fa]))
print("    conj(psi_L) x psi_R x F (Dirac-type with opposite-handed partner):", count_inv([VS_Lc,VS_R,Fa]))
print("    conj(psi_R) x eps_R x F (obstruction type):", count_inv([VS_Rc,SR,Fa]), "; psi_R x chi_R x F :", count_inv([VS_R,SR,Fa]), "; psi_R x chi_L x F:", count_inv([VS_R,SL,Fa]),"; conj(psi_R) x chi_L x F:", count_inv([VS_Rc,SL,Fa]))
print("(g) Lorentz mass bilinears: psi_R x psi_R:", count_inv([VS_R,VS_R]), "; conj(psi_R) x psi_R:", count_inv([VS_Rc,VS_R]), "; psi_R x chi_R:", count_inv([VS_R,SR]), "; psi_R x chi_L:", count_inv([VS_R,SL]))
# symmetry of the psi_R psi_R mass bilinears
rows=[]
for k in range(6):
    Gk=VS_R[k]; rows.append(np.kron(Gk,np.eye(8))+np.kron(np.eye(8),Gk))
u,s,vh=np.linalg.svd(np.vstack(rows)); ns=vh[np.sum(s>1e-9):].conj()
for v in ns:
    Bm=v.reshape(8,8)
ns_m=[v.reshape(8,8) for v in ns]
symdim=np.linalg.matrix_rank(np.array([ (m+m.T).ravel() for m in ns_m]),tol=1e-9); asymdim=np.linalg.matrix_rank(np.array([ (m-m.T).ravel() for m in ns_m]),tol=1e-9)
print("    psi_R x psi_R Lorentz bilinears: symmetric-part dim %d, antisymmetric-part dim %d  => Grassmann fields need SYMMETRIC internal matrix: %s"%(symdim,asymdim,symdim==0 and asymdim==2))
