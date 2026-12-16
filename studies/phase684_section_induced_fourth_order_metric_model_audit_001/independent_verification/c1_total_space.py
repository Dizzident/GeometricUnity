#!/usr/bin/env python3
"""C1/C2 check [exact, sampled at random rational jets]. Own jet code; nothing reused.
Y coords: x^0..3, y_ij (i<=j) -> 14. Fibre point g = gamma(0)+y. Section gamma(x) generic cubic.
G = g dx dx + L[tr(g^-1 th g^-1 th) - lam (tr g^-1 th)^2], th_ij = dy_ij - (Gam^k_mi g_kj + Gam^k_mj g_ik)dx^m,
Gam = Christoffel of section gamma(x), used on the whole fibre."""
import sys, random, itertools
from fractions import Fraction as F
import numpy as np

class J:  # 2-jet in n variables: c + v.z + z.M.z (M symmetric)
    __slots__=("c","v","M")
    def __init__(s,c,v,M): s.c=c; s.v=v; s.M=M
    @staticmethod
    def const(c,n): return J(F(c),np.array([F(0)]*n,dtype=object),np.array([[F(0)]*n]*n,dtype=object))
    @staticmethod
    def var(i,n):
        j=J.const(0,n); j.v[i]=F(1); return j
    def __add__(s,o):
        if not isinstance(o,J): return J(s.c+o,s.v.copy(),s.M.copy())
        return J(s.c+o.c,s.v+o.v,s.M+o.M)
    __radd__=__add__
    def __neg__(s): return J(-s.c,-s.v,-s.M)
    def __sub__(s,o): return s+(-o)
    def __rsub__(s,o): return (-s)+o
    def __mul__(s,o):
        if not isinstance(o,J): return J(s.c*o,s.v*o,s.M*o)
        op=np.outer(s.v,o.v)
        return J(s.c*o.c, s.c*o.v+o.c*s.v, s.c*o.M+o.c*s.M+(op+op.T)/F(2))
    __rmul__=__mul__

def jmat_inv(A0inv, A, n):
    """inverse of jet matrix A (list of lists of J) given inverse of constant part, to 2nd order"""
    k=len(A)
    D=[[A[i][j]-J.const(A[i][j].c,n) for j in range(k)] for i in range(k)]
    C=[[J.const(A0inv[i][j],n) for j in range(k)] for i in range(k)]
    mm=lambda X,Y:[[sum((X[i][l]*Y[l][j] for l in range(k)),J.const(0,n)) for j in range(k)] for i in range(k)]
    CD=mm(C,D); CDC=mm(CD,C); CDCDC=mm(CD,CDC)
    return [[C[i][j]-CDC[i][j]+CDCDC[i][j] for j in range(k)] for i in range(k)]

def finv(A):
    import sympy as sp
    M=sp.Matrix([[sp.Rational(x.numerator,x.denominator) for x in r] for r in A]).inv()
    return [[F(int(M[i,j].p),int(M[i,j].q)) for j in range(M.cols)] for i in range(M.rows)]

def riemann_at_point(g0, dg, ddg):
    """g0[a,b], dg[a,b,c]=d_c g_ab, ddg[a,b,c,d]=d_c d_d g_ab -> R_abcd (lowered), Ricci, scalar.
    Convention: R^a_bcd = d_c Gam^a_db - ..., Ric_bd = R^a_bad (sphere has positive R)."""
    n=g0.shape[0]
    ginv=np.array(finv(g0.tolist()),dtype=object)
    G1=np.empty((n,n,n),dtype=object)  # Gam_{a,bc} lowered
    for a in range(n):
        for b in range(n):
            for c in range(n):
                G1[a,b,c]=(dg[a,b,c]+dg[a,c,b]-dg[b,c,a])/F(2)
    R=np.empty((n,n,n,n),dtype=object)
    GG=np.einsum('ebc,ef,fad->bcad',G1,ginv,G1)  # Gam_e,bc g^ef Gam_f,ad
    for a in range(n):
        for b in range(n):
            for c in range(n):
                for d in range(n):
                    R[a,b,c,d]=(ddg[a,d,b,c]+ddg[b,c,a,d]-ddg[a,c,b,d]-ddg[b,d,a,c])/F(2)+GG[b,c,a,d]-GG[b,d,a,c]
    Ric=np.einsum('ac,abcd->bd',ginv,R)
    Rs=np.einsum('bd,bd->',ginv,Ric)
    return R,Ric,Rs,ginv

def run(seed, L, lam, sig, verbose=False):
    rnd=random.Random(seed)
    rq=lambda s=3: F(rnd.randint(-s,s),rnd.randint(1,4))
    # --- section 3-jet in 4 variables
    eta=np.diag([F(s) for s in sig])
    while True:
        P=[[rq() for _ in range(4)] for _ in range(4)]
        g0=np.array(P,dtype=object); g0=g0.T.dot(eta).dot(g0)   # congruence keeps signature
        import sympy as sp
        if sp.Matrix(g0.tolist()).det()!=0: break
    a1=np.empty((4,4,4),dtype=object); a2=np.empty((4,4,4,4),dtype=object); a3=np.empty((4,4,4,4,4),dtype=object)
    for i in range(4):
        for j in range(i,4):
            for k in range(4):
                a1[i,j,k]=a1[j,i,k]=rq()
                for l in range(k,4):
                    a2[i,j,k,l]=a2[j,i,k,l]=a2[i,j,l,k]=a2[j,i,l,k]=rq()
                    for m in range(l,4):
                        v=rq()
                        for p in set(itertools.permutations((k,l,m))):
                            a3[i,j,p[0],p[1],p[2]]=a3[j,i,p[0],p[1],p[2]]=v
    # gamma_ij(x) = g0 + a1 x + a2 xx/2 + a3 xxx/6 ; a's are the partial derivatives at 0
    n4=4
    def jet4(c,v,M): return J(c,np.array(v,dtype=object),np.array(M,dtype=object)/F(2))
    gam=[[jet4(g0[i,j],a1[i,j],a2[i,j]) for j in range(4)] for i in range(4)]
    dgam=[[[jet4(a1[i,j,k],a2[i,j,k],a3[i,j,k]) for k in range(4)] for j in range(4)] for i in range(4)]
    g0inv=finv(g0.tolist())
    gaminv=jmat_inv(g0inv,gam,n4)
    # Christoffel jets Gam^k_{mi}
    Gam=[[[None]*4 for _ in range(4)] for _ in range(4)]
    for k in range(4):
        for m in range(4):
            for i in range(4):
                s=J.const(0,n4)
                for l in range(4):
                    s=s+gaminv[k][l]*(dgam[l][m][i]+dgam[l][i][m]-dgam[m][i][l])
                Gam[k][m][i]=s*F(1,2)
    # --- 4D curvature of the section at 0 from its own 2-jet (independent route: direct formula)
    dg4=a1; ddg4=a2
    R4,Ric4,Rs4,_=riemann_at_point(g0,dg4,ddg4)
    # --- lift to 14 variables
    pairs=[(i,j) for i in range(4) for j in range(i,4)]; N=14
    def lift(j4):
        v=np.array([F(0)]*N,dtype=object); M=np.array([[F(0)]*N]*N,dtype=object)
        v[:4]=j4.v; M[:4,:4]=j4.M; return J(j4.c,v,M)
    GamL=[[[lift(Gam[k][m][i]) for i in range(4)] for m in range(4)] for k in range(4)]
    g=[[J.const(g0[i,j],N) for j in range(4)] for i in range(4)]
    for a,(i,j) in enumerate(pairs):
        g[i][j]=g[i][j]+J.var(4+a,N)
        if i!=j: g[j][i]=g[j][i]+J.var(4+a,N)
    ginv=jmat_inv(g0inv,g,N)
    # theta_ij = sum_A T[i][j][A] dz^A
    T=[[[J.const(0,N) for _ in range(N)] for _ in range(4)] for _ in range(4)]
    for a,(i,j) in enumerate(pairs):
        T[i][j][4+a]=J.const(1,N); T[j][i][4+a]=J.const(1,N)
    for i in range(4):
        for j in range(4):
            for m in range(4):
                s=J.const(0,N)
                for k in range(4):
                    s=s+GamL[k][m][i]*g[k][j]+GamL[k][m][j]*g[i][k]
                T[i][j][m]=-s
    # U^i_k = g^{ij} theta_jk  (matrix of one-forms)
    U=[[[sum((ginv[i][j]*T[j][k][A] for j in range(4)),J.const(0,N)) for A in range(N)] for k in range(4)] for i in range(4)]
    tr=[sum((U[i][i][A] for i in range(4)),J.const(0,N)) for A in range(N)]
    Gm=[[None]*N for _ in range(N)]
    for A in range(N):
        for B in range(A,N):
            s=J.const(0,N)
            for i in range(4):
                for k in range(4):
                    s=s+U[i][k][A]*U[k][i][B]
            s=(s-tr[A]*tr[B]*lam)*L
            if A<4 and B<4: s=s+g[A][B]
            Gm[A][B]=Gm[B][A]=s
    G0=np.array([[Gm[A][B].c for B in range(N)] for A in range(N)],dtype=object)
    dG=np.array([[list(Gm[A][B].v) for B in range(N)] for A in range(N)],dtype=object)
    ddG=np.array([[(Gm[A][B].M*F(2)).tolist() for B in range(N)] for A in range(N)],dtype=object)
    RY,RicY,RsY,Ginv=riemann_at_point(G0,dG,ddG)
    # horizontal frame e_m = d_m + N_{ij m} d_{y_ij}; vertical = d_y
    E=np.array([[F(0)]*N]*N,dtype=object)
    for m in range(4):
        E[m,m]=F(1)
        for a,(i,j) in enumerate(pairs): E[m,4+a]=-T[i][j][m].c
    for a in range(10): E[4+a,4+a]=F(1)
    RicF=E.dot(RicY).dot(E.T); GF=E.dot(G0).dot(E.T)
    W=F(1)/(4*lam-1)
    ok={}
    ok['frame HV metric block zero']=all(x==0 for x in GF[:4,4:].flatten())
    ok['frame HH metric = g0']=bool((GF[:4,:4]==g0).all())
    ok['Ric(H,H)=Ric4+W g/(4L)']=bool((RicF[:4,:4]==Ric4+W/(4*L)*g0).all())
    ok['Ric(H,V)=0']=all(x==0 for x in RicF[:4,4:].flatten())
    # vertical: Ric_VV = W/(4L) on trace leg, -5/(4L) on traceless: Ric_VV = -5/(4L) GV + (W+5)/(4L) * P_trace part
    GV=GF[4:,4:]; RV=RicF[4:,4:]
    tvec=np.array([g0[i,j] for (i,j) in pairs],dtype=object)   # trace direction h = g
    GVt=GV.dot(tvec); nt=tvec.dot(GVt)
    expect=-F(5)/(4*L)*GV+(W+5)/(4*L)*np.outer(GVt,GVt)/nt
    ok['Ric(V,V) eigen W/(4L) (trace), -5/(4L) (9 traceless)']=bool((RV==expect).all())
    ok['G(trace,trace) = -4L(4lam-1)']= nt==-4*L*(4*lam-1)
    ok['R_Y = R4+(5W-45)/(4L)']= RsY==Rs4+(5*W-45)/(4*L)
    # Einstein tensor norm
    Ein=RicY-RsY/2*G0
    nrm=np.einsum('ab,ac,bd,cd->',Ein,Ginv,Ginv,Ein)
    g0i=np.array(g0inv,dtype=object)
    Ric2=np.einsum('ab,ac,bd,cd->',Ric4,g0i,g0i,Ric4)
    gen=Ric2+W*Rs4/(2*L)+(5*W*W+225)/(16*L*L)+F(5,2)*(Rs4+(5*W-45)/(4*L))**2
    ok['|G_Y|^2 general-lam formula']= nrm==gen
    if lam==F(1,2):
        ok['|G_Y|^2 = Ric^2+5/2R^2-99/(2L)R+2115/(8L^2)']= nrm==Ric2+F(5,2)*Rs4**2-F(99,2)/L*Rs4+F(2115,8)/L**2
    # genericity diagnostics: Riem^2 and Weyl-ish nonzero, section not Einstein
    Riem2=np.einsum('abcd,ae,bf,cg,dh,efgh->',R4,g0i,g0i,g0i,g0i,R4)
    # fibre totally geodesic? second fundamental form of fibre: Gamma^H_{VV}
    # signature
    import sympy as sp
    ev=sp.Matrix(G0.tolist())
    if verbose: print('   R4=%s Ric2=%s Riem2=%s RY=%s'%(Rs4,Ric2,Riem2,RsY))
    return ok,(Rs4,Ric2,Riem2)

if __name__=="__main__":
    cases=[]
    for seed in range(1,7):
        for (L,lam) in [(F(1),F(1,2)),(F(-3,2),F(1,2)),(F(2,3),F(0)),(F(5,7),F(3,5)),(F(-1,3),F(4,15))]:
            for sig in [(1,1,1,1),(1,-1,-1,-1),(-1,1,1,1)]:
                cases.append((seed*100+len(cases),L,lam,sig))
    cases=cases[::4][:int(sys.argv[1]) if len(sys.argv)>1 else 12]
    allok=True; tally={}
    for (seed,L,lam,sig) in cases:
        ok,inv=run(seed,L,lam,sig)
        for k,v in ok.items():
            t=tally.setdefault(k,[0,0]); t[0]+=bool(v); t[1]+=1
        bad=[k for k,v in ok.items() if not v]
        print('seed',seed,'L',L,'lam',lam,'sig',sig,'R4',inv[0],'FAIL:' if bad else 'all ok',bad,flush=True)
    for k,t in tally.items(): print('%-60s %d/%d'%(k,t[0],t[1]))
