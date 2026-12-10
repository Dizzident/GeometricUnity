#!/usr/bin/env python3
"""x666 item 4/5: draft-literal vacuum at the Einstein point lam=1/5 (L=1, h=1; signature (8,6)).
Real Kronecker-product gamma matrices of Cl(8,6) = M(128,R):  Gamma_a Gamma_b + Gamma_b Gamma_a = 2 eps g_ab, eps=+1,
orthonormal frame e^_a = e_a/sqrt|g_a| of the Nomizu basis of hom.py.
All matrices are integer-valued float64 arrays (exactness asserted: integrality + magnitude < 2^50); the irrational
frame normalisations are handled by splitting the orthonormal-frame curvature into square classes:
   R^ = sum_k sqrt(k) R^(k),  R^(k) rational,   and every operation applied to F_B is linear.
Definitions:
   F_ab       = (1/4) R_{cdab} Gamma^c Gamma^d          (R_{cdab} = <R(e_a,e_b)e_d, e_c>; so [F_ab,Gamma_c] = Gamma_d R^d_{c ab})
   (T^T)_ab   = [T_a,T_b]                               (so F_{B+T} = F_B + d_B T + T^T)
   E3A(w)_j   = - sum_{a<b} { Gamma_jab , w^ab }        (phase632: bracket_A(i gamma_jab, F^ab), A(X,Y)=i(XY+YX))
   pairing    p(X,Y) = -tr(XY)/128 ,  <T,S> = sum_j sigma_j p(T_j,S_j)
"""
import sys,time,math,itertools,random
from fractions import Fraction as Fr
import numpy as np
import hom
out=[]
def P(*a):
    s=' '.join(str(z) for z in a);print(s);out.append(s);sys.stdout.flush()
t0=time.time()
def chk(M):
    assert np.abs(M).max()<2.0**50, 'magnitude'
    return M
def isint(M):return np.array_equal(M,np.rint(M))
# ---------------- geometry
lam=Fr(1,5);L=Fr(1)
d=hom.nomizu(4,lam,L,Fr(1))
N=d['Nm'];g=d['g'];names=d['names'][:N]
sig=[1 if x>0 else -1 for x in g]
P('frame norms g_a:',[str(x) for x in g]);P('signs:',sig,' (pos,neg)=',(sig.count(1),sig.count(-1)))
def sqfree(q):
    """|q| = r^2 * m, m squarefree positive integer; returns (r,m)"""
    q=abs(q);n_=q.numerator*q.denominator;m=1;r=Fr(1,q.denominator)
    f=2
    while f*f<=n_:
        c=0
        while n_%f==0:n_//=f;c+=1
        r*=f**(c//2)
        if c%2:m*=f
        f+=1
    m*=n_
    return r,m
rs=[sqfree(x) for x in g]   # sqrt|g_a| = r_a sqrt(m_a)
P('sqrt|g_a| = r*sqrt(m):',[(str(r),m) for r,m in rs])
# orthonormal-frame curvature by square class:  Rhat[c,d,a,b] = sigma_c * (R[a,b]^c_d) * s_c/(s_d s_a s_b)... careful:
# R_{cdab} = g_c R[a,b][c,d];  Rhat_{cdab} = R_{cdab}/(s_a s_b s_c s_d)
classes={}
for a in range(N):
    for b in range(N):
        Rab=d['R'][a,b]
        for c in range(N):
            for e in range(N):
                v=g[c]*Rab[c,e]
                if v==0:continue
                rr=rs[a][0]*rs[b][0]*rs[c][0]*rs[e][0]
                mm_=rs[a][1]*rs[b][1]*rs[c][1]*rs[e][1]
                r2,k=sqfree(Fr(mm_))       # sqrt(mm_) = r2 sqrt(k)
                val=v/(rr*r2*k)*1          # v/(rr*sqrt(mm_)) = v/(rr*r2*sqrt(k)) = sqrt(k) * v/(rr*r2*k)
                classes.setdefault(k,{})[(c,e,a,b)]=val
P('square classes k appearing in orthonormal-frame Riemann components:',sorted((k,len(v)) for k,v in classes.items()))
# exact checks on the orthonormal Riemann (total): Ricci
# Ric^_{bd} = sum_a sigma_a Rhat_{a d a b}: per class
for k,comp in sorted(classes.items()):
    Ric={}
    for (c,e,a,b),v in comp.items():
        if c==a:Ric[(b,e)]=Ric.get((b,e),0)+sig[a]*v
    Ric={kk:v for kk,v in Ric.items() if v!=0}
    P('  class sqrt(%d): Ricci^ nonzero entries:'%k, {kk:str(v) for kk,v in Ric.items()} if len(Ric)<20 else len(Ric))
# ---------------- gamma matrices of Cl(8,6), real
s1=np.array([[0,1],[1,0]],float);s3=np.array([[1,0],[0,-1]],float);ep=np.array([[0,1],[-1,0]],float);I2=np.eye(2)
plus=[s1,s3];minus=[]
for _ in range(6):
    dim=plus[0].shape[0]
    plus=[np.kron(G,s3) for G in plus];minus=[np.kron(G,s3) for G in minus]
    plus.append(np.kron(np.eye(dim),s1));minus.append(np.kron(np.eye(dim),ep))
assert len(plus)==8 and len(minus)==6 and plus[0].shape==(128,128)
Gm=[None]*N;ip=im=0
for a in range(N):
    if sig[a]>0:Gm[a]=plus[ip];ip+=1
    else:Gm[a]=minus[im];im+=1
Id=np.eye(128)
ok=all(np.array_equal(Gm[a]@Gm[b]+Gm[b]@Gm[a],2*sig[a]*(a==b)*Id) for a in range(N) for b in range(N))
P('Clifford relations {Gamma_a,Gamma_b}=2 sigma_a delta_ab (eps=+1), 128x128 real:',ok)
Gu=[sig[a]*Gm[a] for a in range(N)]   # Gamma^a
G2={(a,b):Gm[a]@Gm[b] for a in range(N) for b in range(N) if a!=b}
def comm(A,B):return A@B-B@A
def acomm(A,B):return A@B+B@A
def E3A(w):
    """w: dict (a,b)->matrix for a<b (lower indices, antisymmetric). returns list of 14 matrices"""
    res=[]
    for j in range(N):
        acc=np.zeros((128,128))
        for (a,b),W in w.items():
            if a==j or b==j:continue
            G3=Gm[j]@G2[(a,b)]
            acc-=sig[a]*sig[b]*acomm(G3,W)
        res.append(chk(acc))
    return res
def wedge(T,S=None):
    S=T if S is None else S
    return {(a,b):chk(comm(T[a],S[b])) for a in range(N) for b in range(a+1,N)}
def pair(T,S):
    return sum(sig[j]*(-np.trace(T[j]@S[j])/128) for j in range(N))
def prop_to_gamma(Olist):
    """if O_j = alpha Gamma_j for all j return alpha (exact, from integer arrays) else None"""
    al=None
    for j in range(N):
        nzp=np.argwhere(Gm[j]!=0)[0]
        a_=Olist[j][tuple(nzp)]/Gm[j][tuple(nzp)]
        if not np.array_equal(Olist[j],a_*Gm[j]):return None
        if al is None:al=a_
        elif al!=a_:return None
    return al
# ---------------- covariance of gammas under spin lift  => d_B T = 0 and F normalisation
okc=True
for c_ in range(N):
    for e_ in range(c_+1,N):
        # A = unit generator with A_{ce}=1,A_{ec}=-1 (lower), A^d_c = sigma_d A_{dc}
        sA=0.25*(Gu[c_]@Gu[e_]-Gu[e_]@Gu[c_])
        for f in range(N):
            lhs=comm(sA,Gm[f])
            rhs=np.zeros((128,128))
            # Gamma_d A^d_f : A^d_f = sigma_d A_{df}; A_{ce}=1 -> d=c,f=e ; A_{ec}=-1 -> d=e,f=c
            if f==e_:rhs+=sig[c_]*Gm[c_]
            if f==c_:rhs-=sig[e_]*Gm[e_]
            if not np.array_equal(lhs,rhs):okc=False
P('[sigma(A),Gamma_c] = Gamma_d A^d_c for all 91 generators, sigma(A)=(1/4)A_de Gamma^d Gamma^e:',okc,
  ' => nabla Gamma = 0, hence d_B(x Gamma_a e^a) = 0 for constant x (torsion-free)')
# explicit: (nabla_Z T)_a = [sigma(Lambda(Z)),T_a] - T(Lambda(Z)e_a) per square class, via Nomizu Lambda
#   (covered by the identity above for every element of so(8,6); no separate run needed)
# ---------------- F_B per class
Fcls={}
for k,comp in classes.items():
    den=1
    for v in comp.values():den=den*v.denominator//math.gcd(den,v.denominator)
    den*=4
    F={(a,b):np.zeros((128,128)) for a in range(N) for b in range(a+1,N)}
    for (c,e,a,b),v in comp.items():
        if a<b and c!=e:
            F[(a,b)]+=float(v*den/4)*(Gu[c]@Gu[e])
    for M in F.values():chk(M);assert isint(M)
    Fcls[k]=(F,den)
P('F_B built; scaling denominators per class:',{k:v[1] for k,v in Fcls.items()},' (%.1fs)'%(time.time()-t0))
# rank of span{F_ab} (class decomposition makes this awkward; use total real numeric as labelled cross-check)
Ftot={ab:sum(math.sqrt(k)*Fcls[k][0][ab]/Fcls[k][1] for k in Fcls) for ab in Fcls[1][0]}
sv=np.linalg.svd(np.array([M.reshape(-1) for M in Ftot.values()]),compute_uv=False)
P('[float cross-check] rank of span{F_B(e_a,e_b)} =',int((sv>1e-9*sv[0]).sum()),'(so(2,3): 10; constant curvature would be 91)')
# ---------------- E3A(F_B)
alphaB=None
for k,(F,den) in sorted(Fcls.items()):
    O=E3A(F)
    assert all(isint(M) for M in O)
    if all(not M.any() for M in O):
        P('  E3A(F_B^(%d)) = 0 exactly'%k)
    else:
        al=prop_to_gamma(O)
        P('  E3A(F_B^(%d))_j = alpha*Gamma_j with alpha ='%k, None if al is None else Fr(int(al),den),' (proportional:',al is not None,')')
        if k==1 and al is not None:alphaB=Fr(int(al),den)
P('alpha_B (E3A(F_B)_j = alpha_B Gamma_j) =',alphaB,' ; predicted 6*Lambda_E = 6*(-5/4) = -15/2')
# control: E3A on random algebraic curvature tensors = -(Ric - R g/2).Gamma  (orthonormal frame, integer tensors)
random.seed(7)
def random_curv():
    # R = sum of h(.)h Kulkarni-Nomizu products of random symmetric integer matrices (lower indices, orthonormal frame)
    R=np.zeros((N,N,N,N))
    for _ in range(3):
        h1=np.array([[random.randint(-2,2) for _ in range(N)] for _ in range(N)],float);h1=h1+h1.T
        h2=np.array([[random.randint(-2,2) for _ in range(N)] for _ in range(N)],float);h2=h2+h2.T
        # (h1 KN h2)_{cdab} = h1_ca h2_db + h1_db h2_ca - h1_cb h2_da - h1_da h2_cb
        R+=np.einsum('ca,db->cdab',h1,h2)+np.einsum('db,ca->cdab',h1,h2)-np.einsum('cb,da->cdab',h1,h2)-np.einsum('da,cb->cdab',h1,h2)
    return R
for trial in range(2):
    R=random_curv()
    F={}
    for a in range(N):
        for b in range(a+1,N):
            M=np.zeros((128,128))
            for c in range(N):
                for e in range(N):
                    if c!=e and R[c,e,a,b]!=0:M+=R[c,e,a,b]*(Gu[c]@Gu[e])
            F[(a,b)]=M      # = 4 F_ab
    O=E3A(F)
    sg=np.array(sig,float)
    Ric=np.einsum('a,adab->bd',sg,R)   # Ric_bd = sum_a sigma_a R_{a d a b}
    Rs=float(np.einsum('b,bb->',sg,Ric))
    Gt=Ric-0.5*Rs*np.diag(sg)
    okE=all(np.array_equal(O[j],-4*sum(Gt[j,c]*Gu[c] for c in range(N))) for j in range(N))
    P('control (random algebraic curvature tensor %d): E3A(F)_j = -(Ric_jc - R g_jc/2) Gamma^c :'%trial,okE)
# ---------------- ansatz T = x Gamma_a e^a   (x=1)
T0=[Gm[a].copy() for a in range(N)]
W0=wedge(T0)
okW=all(np.array_equal(W0[(a,b)],2*G2[(a,b)]) for (a,b) in W0)
P('(T^T)_ab = 2 x^2 Gamma_a Gamma_b (a!=b):',okW,' => same as F of constant curvature K = 4 x^2 (eps=+1) since F_K = (K/2)Gamma_ab')
O2=E3A(W0);beta=prop_to_gamma(O2)
P('E3A(T^T)_j = beta x^2 Gamma_j, beta =',beta,' ; predicted 312')
# ---------------- honest derivative of the cubic term
def V3(T):
    return sum(sig[j]*np.trace(T[j]@O_j) for j,O_j in enumerate(E3A(wedge(T))))
def adjointM(T):
    """M_ab with sum_j sigma_j tr(T_j E3A(w)_j) = sum_{a<b} sigma_a sigma_b tr(M_ab w_ab)"""
    Mab={}
    for a in range(N):
        for b in range(a+1,N):
            acc=np.zeros((128,128))
            for j in range(N):
                if j==a or j==b:continue
                acc-=sig[j]*acomm(T[j],Gm[j]@G2[(a,b)])
            Mab[(a,b)]=acc
    return Mab
def grad3(T):
    """G3_a with dV3(T)[dT] = sum_a sigma_a tr(dT_a G3_a)"""
    O=E3A(wedge(T));Mab=adjointM(T)
    G3=[]
    for a in range(N):
        acc=O[a].copy()
        for b in range(N):
            if b==a:continue
            Mm=Mab[(a,b)] if a<b else -Mab[(b,a)]
            # d(w_ab)=[dT_a,T_b]+[T_a,dT_b]; sum_{a<b} s_a s_b tr(M_ab d w_ab) = sum_{a!=b} s_a s_b tr(dT_a [T_b,M_ab])
            acc+=sig[b]*comm(T[b],Mm)
        G3.append(chk(acc))
    return G3
def dV3_poly(T,dT):
    vals={}
    for t in (1,-1,2,-2):
        vals[t]=V3([T[a]+t*dT[a] for a in range(N)])
    c1=(8*(vals[1]-vals[-1])-(vals[2]-vals[-2]))/12
    c2=(16*(vals[1]+vals[-1])-(vals[2]+vals[-2])-30*V3(T))/24
    return c1,c2,vals
rng=np.random.default_rng(3)
def rand_dir(density=0.02):
    return [np.where(rng.random((128,128))<density,rng.integers(-1,2,(128,128)),0).astype(float) for _ in range(N)]
G3_0=grad3(T0)
ratio=prop_to_gamma(G3_0)
P('honest cubic gradient on the ansatz: G3_a = c*x^2*Gamma_a with c =',ratio,' ; 3*beta =',3*beta,
  ' => (1/3)G3 == E3A(T^T):',ratio==3*beta)
for trial in range(2):
    dT=rand_dir()
    c1,c2,_=dV3_poly(T0,dT)
    pred=sum(sig[a]*np.trace(dT[a]@G3_0[a]) for a in range(N))
    naive3=3*sum(sig[a]*np.trace(dT[a]@O2[a]) for a in range(N))
    P('  directional derivative of V3 at T0, random direction %d: polynomial fit ='%trial,c1,' gradient formula =',pred,' 3*naive =',naive3)
# control off the ansatz: Helmholtz (gradient == 3*naive) should fail at a generic T
Tr=[T0[a]+rand_dir(0.01)[a] for a in range(N)]
G3r=grad3(Tr);Or=E3A(wedge(Tr))
dT=rand_dir()
c1,_,_=dV3_poly(Tr,dT)
pred=sum(sig[a]*np.trace(dT[a]@G3r[a]) for a in range(N));naive3=3*sum(sig[a]*np.trace(dT[a]@Or[a]) for a in range(N))
P('  control at a generic T (off ansatz): polynomial fit =',c1,' gradient formula =',pred,' 3*naive =',naive3,' (Helmholtz holds there:',pred==naive3,')')
# derivative term: (1/2)<T,E3A(d_B dT)> -> adjoint M_ab(T0) must be parallel: M_ab proportional to Gamma_ab
M0=adjointM(T0)
mprop=set()
okM=True
for (a,b),Mm in M0.items():
    nzp=tuple(np.argwhere(G2[(a,b)]!=0)[0]);r=Mm[nzp]/G2[(a,b)][nzp]
    if not np.array_equal(Mm,r*G2[(a,b)]):okM=False
    mprop.add(r)
P('adjoint E3A^*(T0)_ab = m*x*Gamma_a Gamma_b with m in',mprop,' proportional:',okM,' => parallel, so the d_B term contributes nothing to the T-equation on the ansatz')
P('time %.1fs'%(time.time()-t0))
# ---------------- the quadratic
import sympy as sp
x,kap,Ls,nE=sp.symbols('x kappa L n_E',real=True)
aB=sp.Rational(alphaB.numerator,alphaB.denominator);bt=sp.Integer(int(beta))
eq=nE*(aB/Ls+bt*x**2)+kap*x
P('T-equation on the ansatz (both the honest derivative and the draft 9.7-9.9 form), eps=+1, O = n_E*E3A:')
P('   [ n_E*(%s/L + %s x^2) + kappa x ] Gamma_j = 0'%(aB,bt))
P('   roots:',sp.solve(eq,x));P('   discriminant:',sp.factor(sp.discriminant(eq,x)))
P('   eps=-1 (Gamma_a^2 = -1 on the 8 positive directions, i.e. T = i x Gamma in this representation), O normalised to -n_E*Einstein:')
P('   n_E*(%s/L - %s x^2) + kappa x = 0 ; discriminant: kappa^2 - %s n_E^2/L'%(aB,bt,-4*bt*aB))
# action density at the solution  (pairing p(Gamma_j,Gamma_j) = -sigma_j)
pG=[-np.trace(Gm[j]@Gm[j])/128 for j in range(N)]
P('p(Gamma_j,Gamma_j)*sigma_j =',set(pG[j]*sig[j] for j in range(N)))
dens=-14*x*(nE*aB/Ls+nE*bt*x**2/3+kap*x/2)
dens_on=sp.simplify(dens.subs(kap,-nE*(aB/Ls+bt*x**2)/x))
P('action density  <T,*(O(F_B)+T^T/3...)+kappa T/2> = -14 x (n_E alpha/L + n_E beta x^2/3 + kappa x/2) ; on-shell:',sp.factor(dens_on))
# ---------------- item 5: scalar mode and its degree-2 partner
# sector: dT_j = phi Gamma_j + w^a Gamma_j Gamma_a (a != j)  [w^a Gamma_ja]
def mode_phi():return [Gm[j].copy() for j in range(N)]
def mode_w(a):return [G2[(j,a)].copy() if j!=a else np.zeros((128,128)) for j in range(N)]
def xi_wedge(c,S):
    """(xi ^ S)_ab = xi_a S_b - xi_b S_a for xi = e^c (lower index)"""
    w={}
    for a in range(N):
        for b in range(a+1,N):
            if a==c:w[(a,b)]=S[b].copy()
            elif b==c:w[(a,b)]=-S[a]
    return w
res5={}
for c in (0,1):   # one positive, one negative direction (names: e0 timelike +, e1 spacelike -)
    for a_ in (0,1):
        A=mode_phi();Bw=mode_w(a_)
        s_pp=pair(A,E3A(xi_wedge(c,A)))
        s_pw=pair(A,E3A(xi_wedge(c,Bw)))
        s_wp=pair(Bw,E3A(xi_wedge(c,A)))
        s_ww=pair(Bw,E3A(xi_wedge(c,Bw)))
        res5[(c,a_)]=(s_pp,s_pw,s_wp,s_ww)
        P('  symbol pairing xi=e^%d, w along e_%d (sigma_c=%d): <phi,O(xi^phi)>=%s  <phi,O(xi^w)>=%s  <w,O(xi^phi)>=%s  <w,O(xi^w)>=%s'%(c,a_,sig[c],s_pp,s_pw,s_wp,s_ww))
# algebraic quadratic terms: second-order coefficient of V3 at T0=x0*Gamma (homogeneous cubic: c2 scales with x0), kappa term
A=mode_phi()
_,c2p,_=dV3_poly(T0,A)
P('  c2 of V3 along phi (x0=1):',c2p,' ; <phi,phi> =',pair(A,A))
for a_ in (0,1,4):
    Bw=mode_w(a_);_,c2w,_=dV3_poly(T0,Bw)
    P('  c2 of V3 along w=e_%d (sigma=%d):'%(a_,sig[a_]),c2w,' ; <w,w> =',pair(Bw,Bw))
# cross term phi-w in c2 (should vanish)
Bw=mode_w(0);_,c2s,_=dV3_poly(T0,[A[j]+Bw[j] for j in range(N)])
_,c2w0,_=dV3_poly(T0,Bw)
P('  c2 cross term phi-w:',c2s-c2p-c2w0)
open('/tmp/claude-1000/s/072839315055/scratchpad/x666/out_s4_cliff.txt','w').write('\n'.join(out)+'\n')
P('done %.1fs'%(time.time()-t0))
