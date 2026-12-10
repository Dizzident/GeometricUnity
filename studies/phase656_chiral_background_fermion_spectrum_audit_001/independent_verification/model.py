# Analogue: Cl(3,3) = Cl(1,3) (x) Cl(2,0); tangent idx 0..3 (g=+,-,-,-), internal idx 4,5 (g=+,+)
import numpy as np, itertools, random
from fractions import Fraction
from sympy import Matrix, QQ
from sympy.polys.matrices import DomainMatrix
from cliff import cl, prod
P,M=cl(3)
G=[P[0],M[0],M[1],M[2],P[1],P[2]]      # lower-index Gamma_a
g=[1,-1,-1,-1,1,1]
Gu=[g[a]*G[a] for a in range(6)]       # upper
I8=np.eye(8,dtype=np.int64)
for a in range(6):
    for b in range(6):
        assert ((G[a]@G[b]+G[b]@G[a])==2*(g[a] if a==b else 0)*I8).all()
Om=prod(G); assert (Om@Om==I8).all()
g5=G[0]@G[1]@G[2]@G[3]; Gi=G[4]@G[5]
assert (g5@g5==-I8).all() and (Gi@Gi==-I8).all()
C0=prod(M)            # symmetric invariant form
Ca=C0@Om              # antisymmetric invariant form
assert (C0.T==C0).all() and (Ca.T==-Ca).all()
# generators (x2 to stay integer): Sig2[a][b] = Gamma_a Gamma_b  (= 2 Sigma_ab)
def Sig2(a,b): return G[a]@G[b]
def V2(a,b):
    v=np.zeros((6,6),dtype=np.int64)
    # (V_ab)_c^d = g_ca delta_b^d - g_cb delta_a^d ; times 2
    v[a,b]+=2*g[a]; v[b,a]-=2*g[b]
    return v
def L2(a,b):   # 2x generator on Psi=(nu, zeta_0..zeta_5), 56 dim
    L=np.zeros((56,56),dtype=np.int64)
    L[:8,:8]=Sig2(a,b)
    L[8:,8:]=np.kron(V2(a,b),I8)+np.kron(np.eye(6,dtype=np.int64),Sig2(a,b))
    return L
# covariance check of gamma-trace map zeta -> Gamma^c zeta_c
for a in range(6):
    for b in range(a):
        tr=np.hstack([Gu[c] for c in range(6)])   # 8 x 48
        assert (Sig2(a,b)@tr == tr@L2(a,b)[8:,8:]).all()
LOR=[(a,b) for a in range(4) for b in range(a)]
RES=[L2(a,b) for (a,b) in LOR]+[L2(4,5)]
MIX=[L2(a,i) for a in range(4) for i in (4,5)]
Jz2=L2(1,2); Q2=L2(4,5)
# parity grading P = Omega * (-1)^(form degree): half A = P=+1? (nu with Omega=+1, zeta with Omega=-1)
Pg=np.zeros((56,56),dtype=np.int64); Pg[:8,:8]=Om; Pg[8:,8:]=-np.kron(np.eye(6,dtype=np.int64),Om)

def T0(s,extra=None):
    """T_a (lower index), a=0..5 : gamma_a (1+s Omega) [* extra]; zero on internal a"""
    X=I8+s*Om
    if extra is not None: X=extra@X
    return [G[a]@X if a<4 else np.zeros((8,8),dtype=np.int64) for a in range(6)]

def words(T, Cm):
    """all bilinear words left^T Cm W right linear in T; returns list of (name, 56x56 matrix (not antisymmetrised))"""
    Tu=[g[a]*T[a] for a in range(6)]
    out=[]
    def blk(): return np.zeros((56,56),dtype=np.int64)
    # nu-nu
    for nm,W in (("nn:G^aT_a",sum(Gu[a]@T[a] for a in range(6))),("nn:T_aG^a",sum(T[a]@Gu[a] for a in range(6)))):
        B=blk(); B[:8,:8]=Cm@W; out.append((nm,B))
    # nu-zeta: nu^T C W^c zeta_c  (W^c upper index c, zeta_c lower)
    nz=[("nz:T^c",[Tu[c] for c in range(6)])]
    for order in itertools.permutations(['a','c','T']):
        Wc=[]
        for c in range(6):
            acc=np.zeros((8,8),dtype=np.int64)
            for a in range(6):
                m=I8
                for o in order: m=m@({'a':Gu[a],'c':Gu[c],'T':T[a]}[o])
                acc=acc+m
            Wc.append(acc)
        nz.append(("nz:"+"".join(order),Wc))
    for nm,Wc in nz:
        B=blk()
        for c in range(6): B[:8,8+8*c:16+8*c]=Cm@Wc[c]
        out.append((nm,B))
        B2=blk()                        # zeta-nu word: zeta_c^T C W^c nu
        for c in range(6): B2[8+8*c:16+8*c,:8]=Cm@Wc[c]
        out.append(("zn"+nm[2:],B2))
    # zeta-zeta: zeta_b^T C W^{bc} zeta_c
    GT=sum(Gu[a]@T[a] for a in range(6)); TG=sum(T[a]@Gu[a] for a in range(6))
    zz=[]
    zz.append(("zz:g^bc G.T",lambda b,c:(g[b] if b==c else 0)*GT))
    zz.append(("zz:g^bc T.G",lambda b,c:(g[b] if b==c else 0)*TG))
    zz.append(("zz:T^b G^c",lambda b,c:Tu[b]@Gu[c])); zz.append(("zz:G^c T^b",lambda b,c:Gu[c]@Tu[b]))
    zz.append(("zz:G^b T^c",lambda b,c:Gu[b]@Tu[c])); zz.append(("zz:T^c G^b",lambda b,c:Tu[c]@Gu[b]))
    for order in itertools.permutations(['a','b','c']):
        for pos in range(4):
            def f(b,c,order=order,pos=pos):
                acc=np.zeros((8,8),dtype=np.int64)
                for a in range(6):
                    seq=[{'a':Gu[a],'b':Gu[b],'c':Gu[c]}[o] for o in order]
                    seq.insert(pos,T[a])
                    acc=acc+prod(seq)
                return acc
            zz.append(("zz:%s@%d"%("".join(order),pos),f))
    for nm,f in zz:
        B=blk()
        for b in range(6):
            for c in range(6): B[8+8*b:16+8*b,8+8*c:16+8*c]=Cm@f(b,c)
        out.append((nm,B))
    return out

def asym(B): return B-B.T      # (x2) antisymmetrised form for real Grassmann fields

def rank(Mx):
    return DomainMatrix.from_Matrix(Matrix(Mx)).convert_to(QQ).rank()

def span_rank(mats):
    return np.linalg.matrix_rank(np.array([m.flatten() for m in mats],dtype=float)) if False else rank(np.array([m.flatten() for m in mats]))

# ---------- kinetic forms ----------
def g3(m,n,r):   # gamma^{mu nu rho} antisymmetrised product, upper indices
    if len({m,n,r})<3: return np.zeros((8,8),dtype=np.int64)
    return Gu[m]@Gu[n]@Gu[r]
def kinetic(B, rs_sign, int_sign=1):
    """S^mu, mu=0..3 : nu^T B g^mu d_mu nu + rs_sign * zeta_m^T B g^{m n r} d_n zeta_r + int_sign* zeta_i^T B g^mu d_mu zeta_i"""
    S=[]
    for mu in range(4):
        K=np.zeros((56,56),dtype=np.int64)
        K[:8,:8]=B@Gu[mu]
        for m in range(4):
            for r in range(4):
                K[8+8*m:16+8*m,8+8*r:16+8*r]=rs_sign*B@g3(m,mu,r)
        for i in (4,5):
            K[8+8*i:16+8*i,8+8*i:16+8*i]=int_sign*B@Gu[mu]
        S.append(K)
    return S

def big(Mre,Mim=None):
    n=Mre.shape[0]; Z=np.zeros((n,n),dtype=object)
    if Mim is None: Mim=Z
    return np.block([[Mre,-Mim],[Mim,Mre]])
Jc=np.block([[np.zeros((56,56),dtype=np.int64),-np.eye(56,dtype=np.int64)],[np.eye(56,dtype=np.int64),np.zeros((56,56),dtype=np.int64)]])
HS=[1,-1,3,-3]; QS=[1,-1,3,-3,5,-5]
def Hbig(S,A,p):
    Sp=sum(p[m]*S[m] for m in range(4))
    return big(np.array(A,dtype=object),np.array(Sp,dtype=object))
def kernel_table(S,A,p,charges=True):
    Hb=Hbig(S,A,p)
    tot=112-rank(Hb)
    tab={}
    if tot==0: return 0,tab
    for h in HS:
        if charges:
            for q in QS:
                st=np.vstack([Hb,big(Jz2)-h*Jc,big(Q2)-q*Jc])
                d=112-rank(st)
                if d: tab[(h,q)]=d//2
        else:
            st=np.vstack([Hb,big(Jz2)-h*Jc]); d=112-rank(st)
            if d: tab[h]=d//2
    return tot//2,tab
def massless(S,A,charges=True,pn=(1,0,0,1),pg=(Fraction(1,3),0,0,1)):
    tn,tabn=kernel_table(S,A,pn,charges); tg,tabg=kernel_table(S,A,pg,charges)
    keys=set(tabn)|set(tabg)
    net={k:tabn.get(k,0)-tabg.get(k,0) for k in keys}
    net={k:v for k,v in net.items() if v}
    return dict(null=tn,gauge=tg,table=net,sumcheck=(sum(tabn.values())==tn and sum(tabg.values())==tg))
def index(tab):
    """net index per charge and |h|: n(+h,q)-n(-h,q)"""
    out={}
    for (h,q),v in tab.items():
        if h>0: out[(h,q)]=v-tab.get((-h,q),0)
        elif (-h,q) not in tab: out[(-h,q)]=-v
    return {k:v for k,v in out.items() if v}
