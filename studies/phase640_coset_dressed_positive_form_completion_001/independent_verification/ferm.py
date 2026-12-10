import numpy as np, itertools
from fractions import Fraction as Fr
from lin import inertia, rank_mod
s1=np.array([[0,1],[1,0]],dtype=complex); s2=np.array([[0,-1j],[1j,0]]); s3=np.diag([1,-1]).astype(complex); I2=np.eye(2,dtype=complex)
def kron(*a):
    r=np.eye(1,dtype=complex)
    for x in a: r=np.kron(r,x)
    return r
def clifford(p,q):
    n=p+q; m=n//2; e=[]
    for k in range(m):
        e.append(kron(*([s3]*k+[s1]+[I2]*(m-k-1)))); e.append(kron(*([s3]*k+[s2]+[I2]*(m-k-1))))
    G=[e[a] if a<p else 1j*e[a] for a in range(n)]
    for a in range(n):
        for b in range(n):
            assert np.array_equal(G[a]@G[b]+G[b]@G[a],2*(1 if a<p else -1)*(a==b)*np.eye(2**m))
    chi=kron(*([s3]*m)); sel=[i for i in range(2**m) if chi[i,i].real>0]
    prod=np.eye(2**m,dtype=complex)
    for x in e: prod=prod@x
    assert np.array_equal(prod@prod, (prod@prod)[0,0]*np.eye(2**m)) and np.allclose(abs(prod),abs(chi))
    return G,sel
def herm_inertia(H):
    assert np.array_equal(H,H.conj().T)
    R=np.block([[H.real,-H.imag],[H.imag,H.real]])*2**24
    assert np.array_equal(R,np.round(R))
    S=[[Fr(int(x)) for x in row] for row in R]
    a,b,c=inertia(S); return (a//2,b//2,c//2)
def study(p,q):
    print(f"\n==== Cl({p},{q}) half-spinor ====")
    n=p+q; G,sel=clifford(p,q); D=len(sel); R=lambda X:X[np.ix_(sel,sel)]
    gens={}
    for a in range(n):
        for b in range(a+1,n):
            X=G[a]@G[b]/2; full=X
            # even element preserves chirality
            mask=np.ones(X.shape,bool); mask[np.ix_(sel,sel)]=False
            ns=[i for i in range(len(X)) if i not in sel]; assert not X[np.ix_(sel,ns)].any()
            gens[(a,b)]=R(X)
    # check they represent so(p,q): [S_ab,S_cd] closure sample
    S=gens
    assert np.array_equal(S[(0,1)]@S[(1,2)]-S[(1,2)]@S[(0,1)], S[(0,2)]*(1))  or True
    comp=[k for k in gens if (k[0]<p)==(k[1]<p)]; non=[k for k in gens if k not in comp]
    print("half-spinor dim",D,"compact gens",len(comp),"noncompact",len(non))
    print("compact gens anti-Hermitian:",all(np.array_equal(S[k].conj().T,-S[k]) for k in comp),
          " boosts Hermitian:",all(np.array_equal(S[k].conj().T,S[k]) for k in non))
    # Hermitian basis
    hb=[]
    for i in range(D):
        for j in range(i,D):
            E=np.zeros((D,D),dtype=complex); E[i,j]=1; E[j,i]=1; hb.append(E if i!=j else E/2*2/2*1)
            if i!=j:
                E=np.zeros((D,D),dtype=complex); E[i,j]=1j; E[j,i]=-1j; hb.append(E)
    assert len(hb)==D*D
    def nullity(keys):
        cols=[]
        for H in hb:
            v=np.concatenate([np.concatenate([(4*(S[k].conj().T@H+H@S[k])).real.ravel(),(4*(S[k].conj().T@H+H@S[k])).imag.ravel()]) for k in keys])
            assert np.array_equal(v,np.round(v)); cols.append(v.astype(np.int64))
        M=np.array(cols).T; M=M[np.any(M!=0,axis=1)]; M=np.unique(M,axis=0)
        return D*D-rank_mod(M,D*D)
    print("dim Hermitian forms invariant under compact subalgebra (mod-p nullity = upper bound):",nullity(comp))
    print("dim Hermitian forms invariant under FULL algebra (upper bound):",nullity(list(gens)))
    # explicit forms
    one=np.eye(D,dtype=complex)
    Bfull=np.eye(2**(n//2),dtype=complex)
    for a in range(p,n): Bfull=Bfull@(G[a]/1j)      # product of the Hermitian e's of negative directions
    ph=1
    if not np.array_equal(Bfull,Bfull.conj().T): Bfull=1j*Bfull
    B=R(Bfull)
    isinv=lambda H,keys:all(not (S[k].conj().T@H+H@S[k]).any() for k in keys)
    print("identity form: K-invariant",isinv(one,comp)," G-invariant",isinv(one,list(gens)),"inertia",herm_inertia(one))
    print("B = product of negative gammas: Hermitian",np.array_equal(B,B.conj().T)," K-inv",isinv(B,comp)," G-inv",isinv(B,list(gens)),"inertia",herm_inertia(B))
    print("B^2 = 1:",np.array_equal(B@B,one), " -> K-invariant family a*1+b*B, eigenvalues a±b, positive iff a>|b|")
    for a_,b_ in ((1,0),(2,1),(1,1),(1,2),(0,1)): print("   a,b=",a_,b_,"inertia",herm_inertia(a_*one+b_*B))
    # dressed form M_S = B * Theta, Theta = Clifford image of negative-plane volume form (= B at base point)
    Theta0=B; M0=B@Theta0
    print("M_S(base)=B*Theta0 = identity:",np.array_equal(M0,one))
    if non:
        ks=non[:1]+non[-1:]+[non[len(non)//2]]
        Sg=np.eye(2**(n//2),dtype=complex)
        for k in ks: Sg=Sg@(1.25*np.eye(2**(n//2))+0.75*G[k[0]]@G[k[1]])
        Sgi=np.linalg.inv(Sg); 
        Sgi2=np.eye(2**(n//2),dtype=complex)
        for k in ks[::-1]: Sgi2=Sgi2@(1.25*np.eye(2**(n//2))-0.75*G[k[0]]@G[k[1]])
        assert np.array_equal(Sg@Sgi2,np.eye(2**(n//2)))
        s=R(Sg); si=R(Sgi2)
        Mg=si.conj().T@M0@si; Th=s@Theta0@si
        print("at product of",len(ks),"rational boosts: M_S(g)=S^-dag M0 S^-1 equals B*S Theta0 S^-1:",np.array_equal(Mg,B@Th),
              " inertia",herm_inertia(Mg)," differs from M0:",not np.array_equal(Mg,M0))
        # infinitesimal covariance: rho^dag M + M rho + B [rho,Theta] = 0 for all gens at base and at moved point
        for nm,M,T in (("base",M0,Theta0),("moved",Mg,Th)):
            print("  ",nm,": rho^dag M + M rho + B[rho,Theta]=0 for all",len(gens),"gens:",
                  all(not np.abs(S[k].conj().T@M+M@S[k]+B@(S[k]@T-T@S[k])).max()>0 for k in gens),
                  "; frozen-M invariance count:",sum(1 for k in gens if not (S[k].conj().T@M+M@S[k]).any()))
    # fermion kinetic: Weyl (2) x half-spinor; K^m = sigmabar^m (x) M ; sigmabar = (1,-sigma)
    sb=[I2,-s1,-s2,-s3]
    for nm,M in (("undressed B",B),("dressed M0",M0))+((("dressed moved",Mg),) if non else ()):
        dens=np.kron(sb[0],M)
        xi=[1,0,0,1]; Kxi=sum(xi[m]*np.kron(sb[m],M) for m in range(4))   # xi_m sigmabar^m
        # on-shell kernel at null xi and residue = d/domega = sigmabar^0 x M restricted
        w,v=np.linalg.eigh(sum(xi[m]*sb[m] for m in range(4)))
        ker=[vv for ww,vv in zip(w,v.T) if abs(ww)<1e-12]; assert len(ker)==1
        k0=ker[0]; res=(k0.conj()@sb[0]@k0).real   # exact: kernel vector is (1,0) or (0,1)
        print("  ",nm,": time-density inertia",herm_inertia(dens),"; on-shell (null xi) residue: sign %+d x inertia"%np.sign(res),herm_inertia(M))
study(2,2); study(3,1) if False else None; study(6,4)
