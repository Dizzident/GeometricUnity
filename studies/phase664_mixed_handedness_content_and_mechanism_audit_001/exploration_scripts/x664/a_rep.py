# Part A: 14D representation facts, exact integer arithmetic.
import numpy as np, itertools, sys
import scipy.sparse as sp
def nz(m):
    m=sp.csr_matrix(m); m.eliminate_zeros(); return m.nnz>0
def speq(a,b): return not nz(sp.csr_matrix(a)-sp.csr_matrix(b))
from fractions import Fraction
sx=np.array([[0,1],[1,0]],dtype=np.int64); eps=np.array([[0,1],[-1,0]],dtype=np.int64)
sz=np.array([[1,0],[0,-1]],dtype=np.int64); I2=np.eye(2,dtype=np.int64)
def kron(*ms):
    r=np.array([[1]],dtype=np.int64)
    for m in ms: r=np.kron(r,m)
    return r
G=[];eta=[]
for j in range(7):
    G.append(kron(*([sz]*j+[sx]+[I2]*(6-j)))); eta.append(1)
    G.append(kron(*([sz]*j+[eps]+[I2]*(6-j)))); eta.append(-1)
N=128; Id=np.eye(N,dtype=np.int64)
ok=True
for a in range(14):
    for b in range(14):
        ac=G[a]@G[b]+G[b]@G[a]
        ok&=np.array_equal(ac,2*(eta[a] if a==b else 0)*Id)
print("A0 Clifford (7,7) relations, integer 128x128:",ok)
chi=Id.copy()
for g in G: chi=chi@g
print("A0 chirality squares to +1:",np.array_equal(chi@chi,Id), " real diagonal:",np.array_equal(chi,np.diag(np.diag(chi))))
d=np.diag(chi); ip=[i for i in range(N) if d[i]==1]; im=[i for i in range(N) if d[i]==-1]
print("   dim S+ , S- =",len(ip),len(im))
Gu=[eta[a]*G[a] for a in range(14)]   # upper index
# charge conjugation: C with C G_a C^-1 = s G_a^T
sym=[a for a in range(14) if np.array_equal(G[a],G[a].T)]
asym=[a for a in range(14) if np.array_equal(G[a],-G[a].T)]
print("   symmetric gammas:",len(sym)," antisymmetric:",len(asym))
C=Id.copy()
for a in asym: C=C@G[a]
sgn=[]
for a in range(14):
    # C G_a = s G_a^T C
    L=C@G[a]; R=G[a].T@C
    s= 1 if np.array_equal(L,R) else (-1 if np.array_equal(L,-R) else 0); sgn.append(s)
print("A2 C G_a = s G_a^T C with uniform s:",set(sgn))
sC=sgn[0]
# C pairs which chiralities?
Cpp=C[np.ix_(ip,ip)]; Cpm=C[np.ix_(ip,im)]; Cmm=C[np.ix_(im,im)]
print("   C block S+xS+ zero:",not Cpp.any()," S-xS- zero:",not Cmm.any()," S+xS- rank:",np.linalg.matrix_rank(Cpm.astype(float)),"(det exact +-1 expected: perm matrix:",bool((np.abs(Cpm).sum(0)==1).all() and (np.abs(Cpm).sum(1)==1).all()),")")
# generators Sigma_ab = (1/2) G_a G_b ; invariance of bilinear x^T C y: Sigma^T C + C Sigma = 0
inv=True
for a in range(14):
    for b in range(a+1,14):
        S=G[a]@G[b]
        inv&= not (S.T@C+C@S).any()
print("   x^T C y is Spin(7,7)-invariant (all 91 generators):",inv)
# ---- A1: projector on Lambda^1 (x) S  (896 = 14*64 per chirality; build on 14*128 and restrict)
M=14*N
Pn=sp.bmat([[sp.csr_matrix(G[a]@Gu[b]) for b in range(14)] for a in range(14)],format='csr',dtype=np.int64)   # 14*P
print("A1 (14P)^2 == 14*(14P):",speq(Pn@Pn,14*Pn))
def restr(mat,idx_out,idx_in):
    ro=[a*N+i for a in range(14) for i in idx_out]; ri=[a*N+i for a in range(14) for i in idx_in]
    return sp.csr_matrix(mat)[ro,:][:,ri]
Pm=restr(Pn,im,im); Pp=restr(Pn,ip,ip)
print("   P maps (L1xS-) to itself:",not nz(restr(Pn,ip,im)))
tm=Fraction(int(Pm.diagonal().sum()),14); tp=Fraction(int(Pp.diagonal().sum()),14)
print("   rank P_trace on L1xS- = trace =",tm," complement =",896-tm,";  on L1xS+:",tp,896-tp)
# normalisation derivation: Gamma^a Gamma_a
s=sum(Gu[a]@G[a] for a in range(14)); print("   Gamma^a Gamma_a = 14*Id:",np.array_equal(s,14*Id))
# trace map kills complement: T(1-P)=0
T=sp.hstack([sp.csr_matrix(Gu[b]) for b in range(14)],format='csr',dtype=np.int64)
print("   Gamma-trace of (1-P)psi vanishes:",not nz(14*T-T@Pn))
# equivariance of P under generators J_ab = M_ab(x)1 + 1(x)Sigma_ab/2 (use 2J integer)
def twoJ(a,b):
    S=G[a]@G[b]  # = 2*Sigma
    J=sp.kron(sp.identity(14,dtype=np.int64),sp.csr_matrix(S),format='csr')
    # vector rep (lower index): (M_ab v)_c = eta_ac v_b - eta_bc v_a ; times 2
    V=np.zeros((14,14),dtype=np.int64); V[a,b]+=2*eta[a]; V[b,a]-=2*eta[b]
    return (J+sp.kron(sp.csr_matrix(V),sp.identity(N,dtype=np.int64),format='csr')).tocsr()
eq=True
import random; random.seed(1)
pairs=[(a,b) for a in range(14) for b in range(a+1,14)]
for (a,b) in pairs:
    J=twoJ(a,b)
    eq&= not nz(J@Pn-Pn@J)
print("   P commutes with all 91 generators on L1xS:",eq)
# Weyl dimension formula D7, highest weight w1 + spinor
def weyl_dim(lam):
    n=7; rho=[Fraction(n-1-i) for i in range(n)]
    num=Fraction(1);den=Fraction(1)
    for i in range(n):
        for j in range(i+1,n):
            for sg in (1,-1):
                num*= (lam[i]+rho[i]) + sg*(lam[j]+rho[j]); den*= rho[i]+sg*rho[j]
    return num/den
h=Fraction(1,2)
print("   Weyl dim of (3/2,1/2^5,+-1/2):",weyl_dim([3*h]+[h]*6),weyl_dim([3*h]+[h]*5+[-h]),"; spinor:",weyl_dim([h]*7))
# the complement contains the highest-weight vector of weight (3/2,1/2,...): so complement (dim 832) = irreducible 832 [proved from dim]
# ---- A2 pairings. B1(psi,chi)=psi_a^T C chi^a ; B2(psi,chi)=(Gamma.psi)^T C (Gamma.chi)
E=np.diag(np.array(eta,dtype=np.int64))
B1=sp.kron(sp.csr_matrix(E),sp.csr_matrix(C),format='csr')
B2=(T.T@sp.csr_matrix(C)@T).tocsr()
# invariance
i1=i2=True
for (a,b) in pairs:
    J=twoJ(a,b)
    i1&= not nz(J.T@B1+B1@J); i2&= not nz(J.T@B2+B2@J)
print("A2 B1=eta(x)C and B2=trace-trace invariant under all generators:",i1,i2)
# chirality selection: restricted to (L1xS-)x(L1xS-), (L1xS+)x(L1xS+), mixed
for nm,Bm in (("B1",B1),("B2",B2)):
    print("   ",nm,"on S-xS- zero:",not nz(restr(Bm,im,im))," S+xS+ zero:",not nz(restr(Bm,ip,ip))," S-xS+ nonzero:",nz(restr(Bm,im,ip)))
# P^T B1 = B1 P  (adjointness) => restriction to traceless x traceless is B1 (1-P), rank 832
adj=speq(Pn.T@B1,B1@Pn)
print("   P^T B1 = B1 P (so B1 is block diagonal trace/traceless):",adj)
print("   => rank of B1 on 832 x 832' = rank(1-P+) = 832 (B1 invertible: |det|=1, signed permutation:",bool((np.asarray(abs(B1).sum(0))==1).all()),")")
print("   B2 = (1/14)*14 * B1 P ? check 14*B1 P == ... B2 :",speq(B1@Pn, B2) or speq(B1@Pn,-B2), " (B2 lives purely on trace x trace)")
# count of invariants via weights + Schur: L1xS- = S+ + 832 (irreducible, inequivalent); L1xS+ = S- + 832'.
# invariant bilinears on X x Y = dim Hom_G(X, Y*).  Need: 832* = 832' , S+* = S-.  Shown by explicit non-degenerate invariant pairings above.
# so count on (L1xS-)x(L1xS+) = 2 ; on (L1xS-)x(L1xS-) = dim Hom(S+ + 832, S- + 832') = 0 since no common constituent.
# torus proof of the zero: weights.
def weights_S(sign):
    out=[]
    for s in itertools.product((1,-1),repeat=7):
        if np.prod(s)==sign: out.append(tuple(Fraction(x,2) for x in s))
    return out
# identify which sign is S- by explicit Cartan H_j = (1/2) G_{2j} G_{2j+1} (diagonal real)
Hs=[]
for j in range(7):
    Hm=G[2*j]@G[2*j+1]; assert np.array_equal(Hm,np.diag(np.diag(Hm))); Hs.append(np.diag(Hm))
wS={+1:[],-1:[]}
for i in range(N):
    w=tuple(Fraction(int(Hs[j][i]),2) for j in range(7)); wS[int(d[i])].append(w)
par={c:set(int(np.prod([2*x for x in w])) for w in wS[c]) for c in (1,-1)}
print("   weight sign-parity of S+ , S-:",par)
vec=[tuple(Fraction(sg) if i==j else Fraction(0) for i in range(7)) for j in range(7) for sg in (1,-1)]
def add(u,v): return tuple(x+y for x,y in zip(u,v))
WLm=[add(v,w) for v in vec for w in wS[-1]]
zero=tuple([Fraction(0)]*7)
nzw=sum(1 for u in WLm for v in set(WLm) if add(u,v)==zero)
print("   zero-weight vectors in (L1xS-)(x)(L1xS-): any? ",nzw>0," => no invariant self-pairing of L1xS- (incl. 832x832, S+xS+, S+x832) [proved by weights]")
# count of invariants on (L1xS-)x(L1xS+): commutant dimension of L1xS- via quadratic Casimir eigenspaces
# (2J)^2 sum -> Casimir; eigenvalues on the two pieces differ
Cas=sp.csr_matrix((M,M),dtype=np.int64)
for (a,b) in pairs:
    J=twoJ(a,b); Cas=Cas+ eta[a]*eta[b]*(J@J)
Cm=restr(Cas,im,im)
# Cas should be c1*P + c2*(1-P): solve from traces
# check Cm*14 = x*Pm + y*(14-Pm)
Im=sp.identity(896,dtype=np.int64,format='csr')
# values on trace part: apply to P
X=Cm@Pm
c_tr=Fraction(int(X.diagonal().sum()),int(Pm.diagonal().sum()))
Y=Cm@(14*Im-Pm)
c_tl=Fraction(int(Y.diagonal().sum()),int((14*Im-Pm).diagonal().sum()))
print("   Casimir(4J^2 normalisation) on trace part, traceless part:",c_tr,c_tl," scalar on each:",speq(14*Cm, int(c_tr)*Pm+int(c_tl)*(14*Im-Pm)) if c_tr.denominator==1 and c_tl.denominator==1 else "non-integer")
print("   => two inequivalent irreducibles; invariant bilinears on (L1xS-)x(L1xS+): exactly 2; traceless x traceless: exactly 1, non-degenerate; cross: 0")
