"""(e),(g): explicit 16 of so(10) (compact form) and subalgebras. Invariant bilinears depend only on the
complexified algebra, so the compact form gives the same counts as the (6,4) real form."""
import numpy as np, itertools
rng = np.random.default_rng(1)
sx=np.array([[0,1],[1,0]],dtype=complex); sy=np.array([[0,-1j],[1j,0]]); sz=np.diag([1,-1]).astype(complex); s0=np.eye(2,dtype=complex)
def kr(*ms):
    out=ms[0]
    for m in ms[1:]: out=np.kron(out,m)
    return out
Gam=[]
for k in range(5):
    Gam.append(kr(*([sz]*k+[sx]+[s0]*(4-k))))
    Gam.append(kr(*([sz]*k+[sy]+[s0]*(4-k))))
for a in range(10):
    for b in range(10):
        assert np.allclose(Gam[a]@Gam[b]+Gam[b]@Gam[a], 2*(a==b)*np.eye(32))
chi = kr(sz,sz,sz,sz,sz)
w,v = np.linalg.eigh(chi); P16 = v[:,w>0]      # 32x16
assert P16.shape==(32,16)
def Sig(a,b): return 0.5*Gam[a]@Gam[b]          # a!=b ; anti-Hermitian
def S16(a,b): return P16.conj().T@Sig(a,b)@P16
def E(a,b):
    M=np.zeros((10,10)); M[a,b]=1; M[b,a]=-1; return M
pairs=list(itertools.combinations(range(10),2))
def spin_of(M10):
    """antisymmetric 10x10 real matrix -> 16x16 generator (homomorphism: E(a,b) -> Sigma_ab up to consistent sign)"""
    out=np.zeros((16,16),dtype=complex)
    for a,b in pairs: out += M10[a,b]*S16(a,b)
    return out
# verify homomorphism so(10)_vector -> spin rep (find sign)
A=rng.normal(size=(10,10)); A=A-A.T; B=rng.normal(size=(10,10)); B=B-B.T
c1=spin_of(A@B-B@A); c2=spin_of(A)@spin_of(B)-spin_of(B)@spin_of(A)
sgn = 1 if np.allclose(c1,c2) else (-1 if np.allclose(c1,-c2) else None)
print("homomorphism sign:", sgn)
if sgn==-1:
    _old=spin_of
    def spin_of(M10): return -_old(M10)
    assert np.allclose(spin_of(A@B-B@A), spin_of(A)@spin_of(B)-spin_of(B)@spin_of(A))

def span_dim(mats):
    return np.linalg.matrix_rank(np.array([m.ravel() for m in mats]),tol=1e-9)
def lie_closure_dim(mats):
    cur=list(mats)
    while True:
        d=span_dim(cur)
        new=cur+[a@b-b@a for a in cur for b in cur]
        # reduce to a basis
        arr=np.array([m.ravel() for m in new]); u,s,vh=np.linalg.svd(arr,full_matrices=False)
        r=int(np.sum(s>1e-9)); cur=[vh[i].reshape(mats[0].shape) for i in range(r)]
        if r==d: return d

# ---- vector-rep definitions of subalgebras
so6=[E(a,b) for a,b in itertools.combinations(range(6),2)]
so4=[E(a,b) for a,b in itertools.combinations(range(6,10),2)]
i7,i8,i9,i10=6,7,8,9
suL=[E(i8,i9)+E(i7,i10), E(i9,i7)+E(i8,i10), E(i7,i8)+E(i9,i10)]
suR=[E(i8,i9)-E(i7,i10), E(i9,i7)-E(i8,i10), E(i7,i8)-E(i9,i10)]
Jc=E(0,1)+E(2,3)+E(4,5)                               # u(1) of u(3) in so(6): B-L direction
def comm(a,b): return a@b-b@a
# u(3) = commutant of Jc in so(6); su(3) = part orthogonal to Jc
arr=np.array([comm(x,Jc).ravel() for x in so6]); u,s,vh=np.linalg.svd(arr.T)   # coefficients c with sum c_i [x_i,Jc]=0
null=vh[np.sum(s>1e-9):]
u3=[sum(c[i]*so6[i] for i in range(15)) for c in null]
su3=[]
for x in u3:
    x2 = x - np.trace(x.T@Jc)/np.trace(Jc.T@Jc)*Jc
    su3.append(x2)
arr=np.array([m.ravel() for m in su3]); u,s,vh=np.linalg.svd(arr,full_matrices=False); su3=[vh[i].reshape(10,10) for i in range(int(np.sum(s>1e-9)))]
print("dims: u(3)",len(u3)," su(3)",len(su3), " closure su3:", lie_closure_dim(su3))
T3L=suL[2]; T3R=suR[2]
# normalisations from the 16: eigenvalues
def evals(M10): return np.round(np.sort((np.linalg.eigvals(spin_of(M10))/1j).real),4)
print("eig(T3L)/i on 16:", sorted(set(evals(T3L))), " eig(T3R):", sorted(set(evals(T3R))), " eig(Jc):", sorted(set(evals(Jc))))
# T3 eigenvalues should be +-1/2 (and 0): rescale
def norm_to(M10,target):
    m=max(abs(evals(M10))); return M10*(target/m)
T3L=norm_to(T3L,0.5); T3R=norm_to(T3R,0.5)
BL=norm_to(Jc,1.0)            # eigenvalues +-1 (singlets), +-1/3 (triplets)
print("eig(B-L)/i on 16:", sorted(set(evals(BL))))
algebras={}
algebras["so(10)"]=[E(a,b) for a,b in pairs]
algebras["so(6)+so(4)"]=so6+so4
algebras["su(3)+su(2)+su(2)+u(1)"]=su3+suL+suR+[BL]
algebras["su(3)+su(2)+u(1)+u(1)"]=su3+suL+[T3R,BL]
for sg in (+1,-1):
    Y=T3R+sg*BL/2
    algebras["su(3)+su(2)+u(1)_Y [Y=T3R%+d(B-L)/2]"%sg]=su3+suL+[Y]
    algebras["su(3)+u(1)_Q [Q=T3L+Y, sign %+d]"%sg]=su3+[T3L+Y]
    algebras["su(3)+u(1)_Q' [Q=-T3L+Y, sign %+d]"%sg]=su3+[-T3L+Y]
algebras["so(6)+so(3) (stabiliser of e10 in so(6)+so(4))"]=so6+[E(a,b) for a,b in itertools.combinations(range(6,9),2)]
algebras["so(5)+so(4) (stabiliser of e6)"]=[E(a,b) for a,b in itertools.combinations(range(5),2)]+so4
algebras["so(9) (stabiliser of e10 in so(10))"]=[E(a,b) for a,b in itertools.combinations(range(9),2)]
algebras["su(5)"]=None
# su(5): commutant of J5 = sum E(2k,2k+1) in so(10), traceless part
J5=sum(E(2*k,2*k+1) for k in range(5))
full=[E(a,b) for a,b in pairs]
arr=np.array([comm(x,J5).ravel() for x in full]); u,s,vh=np.linalg.svd(arr.T); null=vh[np.sum(s>1e-9):]
u5=[sum(c[i]*full[i] for i in range(45)) for c in null]
su5=[x-np.trace(x.T@J5)/np.trace(J5.T@J5)*J5 for x in u5]
arr=np.array([m.ravel() for m in su5]); u,s,vh=np.linalg.svd(arr,full_matrices=False); su5=[vh[i].reshape(10,10) for i in range(int(np.sum(s>1e-9)))]
algebras["su(5)"]=su5

def bilinear_invariants(gens16):
    rows=[np.kron(G.T,np.eye(16))+np.kron(np.eye(16),G.T) for G in gens16]   # G^T X + X G = 0 on vec(X) (row-major): (G^T (x) 1 + 1 (x) G^T) vec(X)
    Mx=np.vstack(rows); u,s,vh=np.linalg.svd(Mx)
    ns=[v.conj().reshape(16,16) for v in vh[np.sum(s>1e-8):]]
    for X in ns:
        for G in gens16: assert np.allclose(G.T@X+X@G,0,atol=1e-7)
    sym=[X+X.T for X in ns]; asym=[X-X.T for X in ns]
    ds=span_dim(sym) if ns else 0; da=span_dim(asym) if ns else 0
    # max rank of symmetric invariant
    mr=0
    if ds:
        arr=np.array([m.ravel() for m in sym]); u,s,vh=np.linalg.svd(arr,full_matrices=False); basis=[vh[i].reshape(16,16) for i in range(ds)]
        for t in range(20):
            c=rng.normal(size=ds)+1j*rng.normal(size=ds)
            mr=max(mr,np.linalg.matrix_rank(sum(ci*b for ci,b in zip(c,basis)),tol=1e-8))
    return len(ns),ds,da,mr
def sesq_invariants(gens16):
    rows=[np.kron(G.conj().T,np.eye(16))+np.kron(np.eye(16),G.T) for G in gens16]  # G^dag X + X G = 0
    s=np.linalg.svd(np.vstack(rows),compute_uv=False); return int(np.sum(s<1e-8))
print("\n(g) invariant bilinears on the 16:  algebra | dim | total | sym | antisym | max rank sym | #sesquilinear (=number of irreducible summands if mult-free)")
for name,gens in algebras.items():
    g16=[spin_of(x) for x in gens]
    dimalg=lie_closure_dim(gens) if len(gens)<=45 else None
    print("  %-48s | span %2d closure %2d | %2d | %2d | %2d | %2d | %2d"%((name,span_dim(gens),dimalg)+bilinear_invariants(g16)+(sesq_invariants(g16),)))
# charges at the colour-and-charge level
Y=T3R+BL/2; Q=T3L+Y
qs=np.round((np.linalg.eigvals(spin_of(Q))/1j).real,4); ys=np.round((np.linalg.eigvals(spin_of(Y))/1j).real,4)
from collections import Counter
print("  Q spectrum on 16:", sorted(Counter(qs).items())); print("  Y spectrum on 16:", sorted(Counter(ys).items()))

# ---------- (e) trilinear / content counts via equivariant maps
def hom_dim(gensA, gensB):
    """dim of {X: X A_k = B_k X for all k}"""
    da=gensA[0].shape[0]; db=gensB[0].shape[0]
    rows=[np.kron(np.eye(db),A.T)-np.kron(B,np.eye(da)) for A,B in zip(gensA,gensB)]
    s=np.linalg.svd(np.vstack(rows),compute_uv=False); return int(np.sum(s<1e-8))
def tens(A,B): return [np.kron(a,np.eye(b.shape[0]))+np.kron(np.eye(a.shape[0]),b) for a,b in zip(A,B)]
def adjoint_rep(gens):
    # structure constants on a basis of the span (vector rep matrices)
    arr=np.array([m.ravel() for m in gens]);
    out=[]
    for x in gens:
        ad=np.zeros((len(gens),len(gens)))
        for j,y in enumerate(gens):
            c=comm(x,y).ravel(); coef,res,rk,sv=np.linalg.lstsq(arr.T,c,rcond=None); ad[:,j]=coef
        out.append(ad)
    return out
print("\n(e) invariant counts")
for name in ("so(10)","so(6)+so(4)"):
    gens=algebras[name]
    # generating subset is enough but keep all (sizes OK except trilinear with adjoint: use Hom(adj, V x V) with all gens -> too big; use subset)
    sub = gens if name!="so(10)" else [E(a,a+1) for a in range(9)]
    if name=="so(6)+so(4)": sub=[E(a,a+1) for a in range(5)]+[E(6,7),E(7,8),E(8,9)]
    assert lie_closure_dim(sub)==len(gens)
    g16=[spin_of(x) for x in sub]; g16b=[x.conj() for x in g16]; g10=[x.astype(complex) for x in sub]
    ideals = {"so(10)":[gens]} if name=="so(10)" else {"x":[so6,suL,suR]}
    ideals = list(ideals.values())[0]
    def casimir(idl, rep):   # rep: function vector-matrix -> rep matrix ; orthonormalise wrt trace form in vector rep
        arr=np.array([m.ravel() for m in idl]); u_,s_,vh_=np.linalg.svd(arr,full_matrices=False)
        basis=[vh_[k].reshape(10,10) for k in range(len(idl))]      # orthonormal wrt tr(x^T y)
        return -sum(rep(b)@rep(b) for b in basis)
    def r16(x): return spin_of(x)
    def r16b(x): return spin_of(x).conj()
    def rtp(ra,rb): return lambda x: np.kron(ra(x),np.eye(16))+np.kron(np.eye(16),rb(x))
    def trip_count(rep):
        Cs=[casimir(idl,rep) for idl in ideals]
        # adjoint casimir value of each ideal, in the same normalisation: act on the ideal itself
        cadj=[]
        for idl in ideals:
            arr=np.array([m.ravel() for m in idl]); u_,s_,vh_=np.linalg.svd(arr,full_matrices=False)
            basis=[vh_[k].reshape(10,10) for k in range(len(idl))]
            y=basis[0]; cy=-sum(comm(b,comm(b,y)) for b in basis); cadj.append(float(np.trace(cy.T@y)))
        mix=sum((1+0.37*k)*C for k,C in enumerate(Cs)); w_,v_=np.linalg.eigh((mix+mix.conj().T)/2)
        vals=[np.real(np.einsum('ij,ij->j',v_.conj(),C@v_)) for C in Cs]
        out=[]
        for k,idl in enumerate(ideals):
            sel=np.ones(len(w_),bool)
            for l in range(len(ideals)):
                sel &= np.abs(vals[l]-(cadj[k] if l==k else 0.0))<1e-6
            out.append((int(sel.sum()),len(idl)))
        spectrum=sorted(__import__('collections').Counter(tuple(np.round([v[i] for v in vals],4)) for i in range(len(w_))).items())
        return out,spectrum,cadj
    o1,sp1,cadj=trip_count(rtp(r16,r16)); o2,sp2,_=trip_count(rtp(r16b,r16))
    print("     adjoint Casimir values per ideal:",np.round(cadj,4))
    print("     16 x 16   : joint Casimir spectrum (values: multiplicity):",sp1)
    print("     16bar x 16: joint Casimir spectrum:",sp2)
    n_maj=sum(c//d for c,d in o1); n_min=sum(c//d for c,d in o2)
    assert all(c%d==0 for c,d in o1+o2)
    triv=[np.zeros((1,1),dtype=complex) for _ in sub]
    print("  [%s]"%name)
    print("     inv(16 x 16)            =", hom_dim(triv,tens(g16,g16)))
    print("     inv(16bar x 16)         =", hom_dim(triv,tens(g16b,g16)))
    print("     inv(16 x 16 x adj)      =", n_maj, "  (Majorana-type Pauli; by Casimir eigenspaces)")
    print("     inv(16bar x 16 x adj)   =", n_min, "  (minimal coupling / delta A ~ epsbar T psi; by Casimir eigenspaces)")
    print("     inv(16 x 16 x 10)       =", hom_dim(g10,tens(g16,g16)), "  (10-type order parameter)")
    W=tens(g10,g16b)   # 10 x 16bar : internal type of the fibre-index spin-1/2 field (left-handed)
    print("     Hom(16 , 10x16bar)      =", hom_dim(g16,W), "  (left-handed 16-type pieces in the fibre-index field)")
    print("     Hom(16bar, 10x16bar)    =", hom_dim(g16b,W), "  (left-handed 16bar-type pieces = compensator of the parameter's type)")
    print("     Hom(16bar,16)           =", hom_dim(g16b,g16), "  (is a left-handed 16 usable as left-handed 16bar?)")
