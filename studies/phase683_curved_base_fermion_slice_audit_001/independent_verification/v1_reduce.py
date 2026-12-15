# Item 1: derive the reduced system for the lowest so(5) harmonic from the written definitions.
import numpy as np, sys, scipy.linalg as sla
from vlib import *
def run(cs, epsC, og, tag, harmonic='4'):
    geo=Geo(og); op=Op(geo,cs,epsC); n=14; eta=geo.eta
    print("==== cs",cs,"epsC",epsC,"og",og,"eta",eta.astype(int))
    Lam=geo.Lam
    # sanity: Lam antisymmetric wrt eta, torsion-free
    for a in range(n):
        low=np.diag(geo.G0)@Lam[a]; assert np.allclose(low,-low.T)
    tors=max(abs(Lam[a][:,b]-Lam[b][:,a]-geo.c[a,b]).max() for a in range(n) for b in range(n)); print("torsion defect",tors)
    # flat (K=0) Ricci via homogeneous formula  R(a,b)=[Lam_a,Lam_b]-Lam_{[a,b]_m}-ad([a,b]_h)
    E=geo.E
    def adhmat(H): return np.array([geo.comp(br(H,E[b])) for b in range(n)]).T
    Ric=np.zeros((n,n))
    for a in range(n):
        for b in range(n):
            Rab=Lam[a]@Lam[b]-Lam[b]@Lam[a]-sum(geo.c[a,b,k]*Lam[k] for k in range(n))-adhmat(hproj(br(E[a],E[b])))
            # Ric(b,d)=sum_a (R(a,b) E_d)^a
            for d in range(n): Ric[b,d]+=Rab[a,d]
    print("flat Ric/g0 diag:",np.round(np.diag(Ric)/geo.G0,6), "offdiag max",abs(Ric-np.diag(np.diag(Ric))).max())
    # spin covariance check
    w=Lam[0]+0.3*Lam[5]+0.7*Lam[13]; S=op.spin(w)
    err=max(abs(S@op.g[d]-op.g[d]@S-sum(op.g[c]*w[c,d] for c in range(n))).max() for d in range(n)); print("spin covariance err",err)
    rh=[op.rho(a) for a in geo.adh]
    # homomorphism check rho([h,h'])
    hm=0
    for x in range(6):
        for y in range(6):
            Hc=br(geo.h[x],geo.h[y]); wc=adhmat(Hc)
            hm=max(hm,abs(rh[x]@rh[y]-rh[y]@rh[x]-op.rho(wc)).max())
    print("rho homomorphism err",hm)
    Ssym=[op.symbol(a) for a in range(n)]
    C=sum(Ssym[a]@op.rho(Lam[a]) for a in range(n))
    C5=sum(Ssym[a]@op.rho(Lam[a]) for a in [0,1,2,3,13])
    tH=np.array([1]*4+[0]*9+[0.]); t9=np.array([0]*4+[1]*9+[0.]); tT=np.array([0]*13+[1.])
    MH=op.link(tH); M9=op.link(t9); MT=op.link(tT)
    M0=21/4*MH+21/4*MT+15/4*M9; M1=3*MH+6*MT+6*M9
    SI=Ssym[13]
    print("equivariance: [rho(h),C]",max(abs(r@C-C@r).max() for r in rh)," M0",max(abs(r@M0-M0@r).max() for r in rh)," SI",max(abs(r@SI-SI@r).max() for r in rh))
    # so(5)
    G5,L5=so5_spinor()
    ph=[L5[(i,j)] for (i,j) in geo.hidx]; pe=[L5[(i,4)] for i in range(4)]
    # check [e_i,e_j]=-L_ij and [L_ij,e_k]
    assert np.allclose(pe[0]@pe[1]-pe[1]@pe[0], -L5[(0,1)])
    assert np.allclose(L5[(0,1)]@pe[1]-pe[1]@L5[(0,1)], pe[0])   # h_01 e_1 = e_0
    if harmonic=='4':
        pih=ph; pie=pe; dpi=4
    else:
        # 16 = kernel of gamma-trace in 5 (x) 4
        vec={}
        for a in range(5):
            for b in range(5):
                if a!=b:
                    M=np.zeros((5,5)); M[a,b]=1; M[b,a]=-1; vec[(a,b)]=M
        big=lambda a,b: np.kron(vec[(a,b)],np.eye(4))+np.kron(np.eye(5),L5[(a,b)])
        Gtr=np.hstack([G5[a] for a in range(5)])  # 4 x 20 : sum_a Gamma_a psi_a
        ns=sla.null_space(Gtr)   # 20x16
        proj=lambda X: ns.conj().T@X@ns
        pih=[proj(big(i,j)) for (i,j) in geo.hidx]; pie=[proj(big(i,4)) for i in range(4)]; dpi=16
        assert np.allclose(pie[0]@pie[1]-pie[1]@pie[0], -proj(big(0,1)))
    # isotypic subspace via Casimirs
    JL=[0.5*(rh[0]+rh[5]),0.5*(rh[1]-rh[4]),0.5*(rh[2]+rh[3])]
    JR=[0.5*(rh[0]-rh[5]),0.5*(rh[1]+rh[4]),0.5*(rh[2]-rh[3])]
    CL=-sum(J@J for J in JL); CR=-sum(J@J for J in JR)
    print("antihermitian rho(h)?",max(abs(r+r.conj().T).max() for r in rh))
    wv,U=np.linalg.eigh((CL+np.pi*CR+ (CL+np.pi*CR).conj().T)/2)
    cl=np.real(np.einsum('ij,ij->j',U.conj(),CL@U)); cr=np.real(np.einsum('ij,ij->j',U.conj(),CR@U))
    types={}
    for x,y in zip(np.round(cl,6),np.round(cr,6)): types[(x,y)]=types.get((x,y),0)+1
    print("H-types (cL,cR):dim",dict(sorted(types.items())))
    # which types occur in pi
    pJL=[0.5*(pih[0]+pih[5]),0.5*(pih[1]-pih[4]),0.5*(pih[2]+pih[3])]
    pJR=[0.5*(pih[0]-pih[5]),0.5*(pih[1]+pih[4]),0.5*(pih[2]-pih[3])]
    pcl=np.linalg.eigvals(-sum(J@J for J in pJL)+np.pi*(-sum(J@J for J in pJR))).real
    want=set(np.round(pcl,5))
    sel=[k for k in range(1920) if round(cl[k]+np.pi*cr[k],5) in want]
    Wb=U[:,sel]; d=Wb.shape[1]; print("isotypic dim",d)
    rW=[Wb.conj().T@r@Wb for r in rh]
    # unknown a (d x dpi): rW a - a pi = 0
    rows=[]
    for r,p in zip(rW,pih):
        rows.append(np.kron(r,np.eye(dpi))-np.kron(np.eye(d),p.T))
    Q=sum(R.conj().T@R for R in rows); ew,ev=np.linalg.eigh((Q+Q.conj().T)/2)
    print("smallest eigenvalues of the invariance Casimir around the gap:",np.round(ew[:3],12),"...",np.round(ew[(ew<1e-8).sum()-1:(ew<1e-8).sum()+2],8))
    ns=ev[:,ew<1e-8]; nd=ns.shape[1]; print("dim Hom_H(pi,V) =",nd)
    As=[Wb@ns[:,k].reshape(d,dpi) for k in range(nd)]
    print("intertwine residual",max(abs(r@A-A@p).max() for A in As for r,p in zip(rh,pih)))
    Bm=np.array([A.ravel() for A in As]).T
    def red(f):
        out=np.zeros((nd,nd),dtype=complex); res=0
        for l,A in enumerate(As):
            Y=f(A).ravel(); co,*_=np.linalg.lstsq(Bm,Y,rcond=None); out[:,l]=co; res=max(res,abs(Bm@co-Y).max())
        return out,res
    rSI,e1=red(lambda A:SI@A); rC,e2=red(lambda A:C@A); rC5,e2b=red(lambda A:C5@A)
    rM0,e3=red(lambda A:M0@A); rM1,e4=red(lambda A:M1@A)
    rMH,_=red(lambda A:MH@A); rM9,_=red(lambda A:M9@A); rMT,_=red(lambda A:MT@A)
    rB,e5=red(lambda A:sum(Ssym[i]@A@pie[i] for i in range(4)))
    print("closure residuals",e1,e2,e2b,e3,e4,e5)
    print("C(14 legs) vs C(5 slice legs) on reduced space: diff",abs(rC-rC5).max())
    print("cond SI",np.linalg.cond(rSI))
    X=2*np.linalg.inv(rSI)
    # also reduced nine-leg symbols composed with candidate first-jet maps (for item 4c)
    extra={}
    # J_alpha = gamma_alpha gamma_trace rotation generator acting on spinor index only ; and on full V via rho of the (alpha,trace) rotation/boost
    def rotgen(a,b):
        w=np.zeros((14,14)); w[a,b]=1.0; w[b,a]=-eta[a]*eta[b]*1.0  # w^a_b ; lowered antisym
        return w
    J1=sum(Ssym[a]@op.rho(rotgen(a,13)) for a in range(4,13))
    extra['J_rot_tr'],e6=red(lambda A:J1@A)
    # J_alpha = spin part only gamma_alpha gamma_13
    J2=sum(Ssym[a]@np.kron(np.eye(15),op.g[a]@op.g[13]) for a in range(4,13))
    extra['J_spin_tr'],e7=red(lambda A:J2@A)
    # J via horizontal: sum_alpha S_alpha * sum_i rho(rot(i, X_alpha e_i)) : rho of the so(13,1) element ad-like  (alpha acting on horizontals as symmetric matrix -> not antisym) skip
    print("extra closure",e6,e7)
    np.savez(f"red_{tag}.npz", K=X@rC+np.eye(nd), M0=X@rM0, M1=X@rM1, B=-X@rB, MH=X@rMH, M9=X@rM9, MT=X@rMT, SI=rSI, C=rC,
             J_rot_tr=X@extra['J_rot_tr'], J_spin_tr=X@extra['J_spin_tr'])
    K=X@rC+np.eye(nd)
    print("eig(K=2SI^-1 C+1):",np.round(np.sort_complex(np.linalg.eigvals(K)),5))
    print("eig(2SI^-1 M0):",np.round(np.sort_complex(np.linalg.eigvals(X@rM0)),4))
    print("eig(2SI^-1 M1):",np.round(np.sort_complex(np.linalg.eigvals(X@rM1)),4))
    print("eig(B)^2:",np.round(np.sort_complex(np.linalg.eigvals(X@rB@X@rB)),4))
if __name__=="__main__":
    cs=int(sys.argv[1]); epsC=int(sys.argv[2]); og=int(sys.argv[3]); h=sys.argv[4] if len(sys.argv)>4 else '4'
    run(cs,epsC,og,f"cs{cs}_e{epsC}_og{og}_h{h}",h)
