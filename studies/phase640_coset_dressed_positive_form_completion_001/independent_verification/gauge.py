import sys, itertools, random
from lin import *
random.seed(640)
def algebra(p,q):
    n=p+q; eta=F(np.diag([1]*p+[-1]*q)); basis=[]; kind=[]
    for i in range(n):
        for j in range(i+1,n):
            X=F(np.zeros((n,n),dtype=int))
            if (i<p)==(j<p): X[i,j]=Fr(1); X[j,i]=Fr(-1); kind.append('k')   # rotation
            else: X[i,j]=Fr(1); X[j,i]=Fr(1); kind.append('p')               # boost
            assert not (X.T.dot(eta)+eta.dot(X)).any()
            basis.append(X)
    return n,eta,basis,kind
def tr(A): return sum(A[i,i] for i in range(len(A)))
def br(A,B): return A.dot(B)-B.dot(A)
def gram(basis,f): return np.array([[f(X,Y) for Y in basis] for X in basis],dtype=object)
def cayley(X):
    n=len(X); return inv(eye(n)-X).dot(eye(n)+X)
def randalg(basis,kind,only=None,den=7):
    X=0*basis[0]
    for b,k in zip(basis,kind):
        if only is None or k==only: X=X+Fr(random.randint(-3,3),den)*b
    return X

def analyze(p,q,full=True):
    print(f"\n===== so({p},{q}) =====")
    n,eta,basis,kind=algebra(p,q); d=len(basis)
    nk=kind.count('k'); npn=kind.count('p'); print("dim",d,"compact",nk,"noncompact",npn)
    Kill=lambda X,Y:(n-2)*tr(X.dot(Y))         # Killing form of so(n) family
    theta=lambda X: eta.dot(X).dot(eta)        # Cartan involution (= -X^T)
    for X in basis: assert not (theta(X)+X.T).any()
    Bth=lambda X,Y:-Kill(X,theta(Y))
    GB=gram(basis,Kill); GT=gram(basis,Bth)
    # check Killing = trace of ad ad explicitly (independent of the (n-2) formula)
    if d<=45:
        coords=lambda Z:[ (Z[i,j]) for i in range(n) for j in range(i+1,n)]
        ad=[np.array([coords(br(X,Y)) for Y in basis],dtype=object).T for X in basis]
        ok=all(tr(ad[a].dot(ad[b]))==GB[a,b] for a in range(d) for b in range(a,d))
        print("Killing form = tr(ad ad) matches (n-2)tr(XY):",ok)
    print("inertia Killing B:",inertia(GB),"  inertia B_theta:",inertia(GT))
    # invariance of B_theta under each basis generator
    inv_gens=[k for Z,k in zip(basis,kind) if all(Bth(br(Z,X),Y)+Bth(X,br(Z,Y))==0 for X in basis for Y in basis)]
    print("generators preserving B_theta:",len(inv_gens),"all compact:",set(inv_gens)<={'k'})
    # stabiliser dimension exactly: rank of Z -> (Z.B_theta)
    rows=[[int(Bth(br(Z,X),Y)+Bth(X,br(Z,Y))) for X in basis for Y in basis] for Z in basis]
    print("rank of Z->Z.B_theta (non-stabiliser dim):",rank_mod(np.array(rows).T,d))
    # dressed form at rational group elements
    gs=[cayley(randalg(basis,kind)),cayley(randalg(basis,kind,'p')),cayley(randalg(basis,kind,'p',5))]
    gs.append(gs[0].dot(gs[1])); gs.append(gs[2].dot(gs[0]).dot(gs[1]))
    okall=True; inerts=[]
    for g in gs:
        assert not (g.T.dot(eta).dot(g)-eta).any()      # g in O(p,q)
        gi=inv(g); sig=g.dot(eta).dot(gi)
        Mv=eta.dot(sig)
        ok1=not (Mv-gi.T.dot(gi)).any()
        Mad=lambda X,Y:-(n-2)*tr(X.dot(sig).dot(Y).dot(sig))
        Ad=lambda h,X:h.dot(X).dot(inv(h))
        Gm=gram(basis,Mad)
        ok2=all(Mad(X,Y)==Bth(Ad(gi,X),Ad(gi,Y)) for X in basis[:6] for Y in basis)
        # covariance under a further non-compact h: M_{hg}(Ad_h X,Ad_h Y)=M_g(X,Y)
        h=gs[1]; sig2=h.dot(sig).dot(inv(h))
        ok3=all(-(n-2)*tr(Ad(h,X).dot(sig2).dot(Ad(h,Y)).dot(sig2))==Mad(X,Y) for X in basis[:5] for Y in basis)
        # NOT invariant: frozen form at moved argument differs
        ok4=any(Bth(Ad(h,X),Ad(h,Y))!=Bth(X,Y) for X in basis for Y in basis[:5]) if npn else True
        inerts.append((inertia(Mv),inertia(Gm))); okall&=ok1 and ok2 and ok3 and ok4
    print("dressed-form identities at",len(gs),"rational group elements all hold:",okall)
    print("inertias (vector, adjoint) at each:",inerts)
    # K-invariant symmetric forms on adjoint
    if full:
        pairs=[(a,b) for a in range(d) for b in range(a,d)]
        idx={pr:i for i,pr in enumerate(pairs)}
        cmat=[np.array([coords(br(Z,Y)) for Y in basis],dtype=object).T for Z,k in zip(basis,kind) if k=='k']
        rows=[]
        for C in cmat:   # C^T S + S C = 0
            Ci=np.array(C,dtype=np.int64)
            for a in range(d):
                for b in range(a,d):
                    row=np.zeros(len(pairs),dtype=np.int64)
                    for c in np.nonzero(Ci[:,a])[0]: row[idx[(min(c,b),max(c,b))]]+=Ci[c,a]
                    for c in np.nonzero(Ci[:,b])[0]: row[idx[(min(a,c),max(a,c))]]+=Ci[c,b]
                    if row.any(): rows.append(row)
        rows=np.unique(np.array(rows),axis=0) if rows else np.zeros((1,len(pairs)),dtype=np.int64)
        print("dim of K-invariant symmetric forms on adjoint (mod-p nullity, upper bound):",len(pairs)-rank_mod(rows,len(pairs)))
    # ---------- quadratic Lagrangian ----------
    # L2 = -1/4 Kab f^a_mn f^b^mn + (f2/2) Gab (A^a_m + d_m pi^a)(A^b^m + d^m pi^b),  metric (+,-,-,-)
    # Kab = dressed gauge form at base point (normalised: tr(X Y^T)/2), Gab = tr(X_a X_b)/2 on p
    Kg=gram(basis,lambda X,Y:tr(X.dot(Y.T))/2)
    pidx=[a for a in range(d) if kind[a]=='p']
    Gp=np.array([[ (tr(basis[a].dot(basis[b]))/2 if kind[a]=='p' and kind[b]=='p' else Fr(0)) for b in range(d)] for a in range(d)],dtype=object)
    # derive the sigma-model mass term from tr(M^-1 DM M^-1 DM) at M=1: DM=-(A^T+A)
    for a in range(d):
        for b in range(d):
            DMa=-(basis[a].T+basis[a]); DMb=-(basis[b].T+basis[b])
            assert tr(DMa.dot(DMb))/8==Gp[a,b]
    print("inertia gauge kinetic K:",inertia(Kg)," inertia mass form G (on all):",inertia(Gp),
          " symmetric-space metric = Killing|p sign:",inertia(np.array([[GB[a,b] for b in pidx] for a in pidx],dtype=object)) if pidx else None)
    return dict(n=n,basis=basis,kind=kind,K=Kg,G=Gp,pidx=pidx,d=d)

g4=[Fr(1),Fr(-1),Fr(-1),Fr(-1)]
def Q(xi,K,G,pidx,f2,unitary=False,akp=None):
    """quadratic form on (A^a_m [d*4], pi^a [np]); xi lower-index covector. A_m lower index."""
    d=len(K); npn=len(pidx); N=4*d+(0 if unitary else npn)
    xu=[g4[m]*xi[m] for m in range(4)]; x2=sum(xi[m]*xu[m] for m in range(4))
    M=[[Fr(0)]*N for _ in range(N)]
    for a in range(d):
        for b in range(d):
            if K[a,b]==0 and G[a,b]==0: continue
            for m in range(4):
                for nn in range(4):
                    v=K[a,b]*(-x2*(g4[m] if m==nn else 0)+xu[m]*xu[nn])+f2*G[a,b]*(g4[m] if m==nn else 0)
                    M[4*a+m][4*b+nn]=v
    if not unitary:
        for i,a in enumerate(pidx):
            for j,b in enumerate(pidx):
                M[4*d+i][4*d+j]=f2*x2*G[a,b]
            for b in range(d):
                for m in range(4):
                    # cross term: f2 G (A_m)(d^m pi): in Fourier space mixes with i xi; use real rep pi->i pi convention => f2 xi^m G
                    M[4*d+i][4*b+m]=f2*xu[m]*G[a,b]; M[4*b+m][4*d+i]=f2*xu[m]*G[a,b]
    return np.array(M,dtype=object)
def shell(xi,S,f2,unitary=False):
    K,G,pidx=S['K'],S['G'],S['pidx']
    Q0=Q(xi,K,G,pidx,f2,unitary); N=nullspace(Q0)
    up=[xi[0]+1]+list(xi[1:]); dn=[xi[0]-1]+list(xi[1:])
    dQ=(Q(up,K,G,pidx,f2,unitary)-Q(dn,K,G,pidx,f2,unitary))/2
    if N.shape[1]==0: return 0,(0,0,0)
    R=N.T.dot(dQ).dot(N)
    return N.shape[1],inertia(R)
def spectrum(S,f2=Fr(16)):
    d=S['d']; npn=len(S['pidx'])
    nulls=[[1,0,0,1],[5,3,4,0],[3,2,-1,2]]
    mass=[[4,0,0,0],[5,3,0,0],[5,0,0,-3],[6,2,-4,0]] # xi^2=16
    off=[[3,1,0,0],[1,2,0,0],[0,4,0,0],[7,1,1,1]]
    for name,ug in (("covariant (with coset scalars)",False),("unitary gauge",True)):
        print(" --",name,"total components",4*d+(0 if ug else npn))
        for xi in nulls: print("   null",xi,"kernel dim, residue inertia(pos,neg,zero):",*shell([Fr(x) for x in xi],S,f2,ug))
        for xi in mass: print("   xi^2=f2",xi,":",*shell([Fr(x) for x in xi],S,f2,ug))
        for xi in off: print("   off-shell",xi,"(xi^2=%d)"%(xi[0]**2-sum(x*x for x in xi[1:])),":",*shell([Fr(x) for x in xi],S,f2,ug))
if __name__=="__main__":
    for (p,q) in [(2,1),(3,1),(4,0),(2,2)]:
        S=analyze(p,q); spectrum(S)
    S=analyze(6,4); spectrum(S)
    print("\n-- sign variants so(6,4): f2<0")
    for xi in ([4,0,0,0],[1,0,0,1],[0,4,0,0],[3,5,0,0]): print("  f2=-16",xi,*shell([Fr(x) for x in xi],S,Fr(-16)))
    print("-- undressed (K -> Killing-type invariant form, sign (+ on k, - on p)), no coset term")
    S2=dict(S); Kun=S['K'].copy()
    for a in S['pidx']: Kun[a,a]=-Kun[a,a]
    S2['K']=Kun
    for xi in ([1,0,0,1],): print("  f2=0",xi,*shell([Fr(x) for x in xi],S2,Fr(0),True))
    print("-- p-coefficient negative but coset term kept f2>0")
    for xi in ([4,0,0,0],[1,0,0,1],[0,4,0,0],[3,5,0,0]): print("  ",xi,*shell([Fr(x) for x in xi],S2,Fr(16)))
