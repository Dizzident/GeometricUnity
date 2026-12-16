# s5: the chiral-half invariance.  S_a = gamma_a (u P+ + v_a P-), u v_ab = -(1/2) Schouten_ab = -(1/24)(Ric_ab - R g_ab/26).
#  delta zeta_b = (D_b + S_b) eps with eps of ONE chirality.  Checks on the homogeneous Y (float, exact waves on the abelian quotient):
#  (1) C^j P+ = 0 for every lam (no curvature condition); C^j P- != 0 unless Einstein
#  (2) the full operator on waves e^{mu} (legs 10..13) annihilates the gauge vector
#  (3) number of propagating components = degree in mu_t of det(pencil)
#  (4) Lorentz-invariant Hermitian forms compatible with the symbol; compatibility with the algebraic term
# usage: python3 s5_chiral.py lam
import sys, numpy as np
from lib import *
lam=float(sys.argv[1]); n=14; u=1.0
geo=Geo(lam,1.0); eta=geo.eta; g=gammas(eta,1); gr=[eta[a]*g[a] for a in range(n)]; Om=spin_conn(geo,g); c=geo.c; Lam=geo.Lam; I=np.eye(128)
Omg=np.eye(128,dtype=complex)
for a in range(n): Omg=Omg@g[a]
O2=(Omg@Omg)[0,0]; ch=Omg if abs(O2-1)<1e-9 else -1j*Omg; Pp=(I+ch)/2; Pm=(I-ch)/2
Ric=geo.ricci(); ev=np.diag(Ric)*eta; Rs=ev.sum(); sch=(ev-Rs/26)/12; v=-0.5*sch/u
print(f"lam={lam} signature ({int((eta>0).sum())},{int((eta<0).sum())}); Schouten/G on legs (4|9|1): {np.round(sch[[0,4,13]],10)}")
S=[g[a]@(u*Pp+v[a]*Pm) for a in range(n)]
def tri(j,a,b): return gr[j]@gr[a]@gr[b]
Rsp=[[Om[a]@Om[b]-Om[b]@Om[a]-sum(c[a,b,k]*Om[k] for k in range(n)) for b in range(n)] for a in range(n)]
def Cj(S):
    out=[]
    for j in range(n):
        acc=np.zeros((128,128),dtype=complex)
        for a in range(n):
            for b in range(n):
                if len({j,a,b})<3: continue
                X=0.5*Rsp[a][b]+Om[a]@S[b]-S[b]@Om[a]-sum(Lam[a][d,b]*S[d] for d in range(n) if Lam[a][d,b]!=0)+S[a]@S[b]
                acc+=tri(j,a,b)@X
        out.append(acc)
    return np.array(out)
C=Cj(S); print(" (1) |C P+| =",f"{abs(C@Pp).max():.2e}"," |C P-| =",f"{abs(C@Pm).max():.2e}","  (|C| at S=0:",f"{abs(Cj([0*I]*n)).max():.3f})")
# full operator on waves
def oper(mu,S):
    D=[(mu[a]*I+Om[a]+S[a]) for a in range(n)]
    M=np.zeros((1792,1792),dtype=complex)
    for j in range(n):
        for b in range(n):
            acc=np.zeros((128,128),dtype=complex)
            for a in range(n):
                if len({j,a,b})==3: acc+=tri(j,a,b)@D[a]
                for bp in range(n):
                    if Lam[a][b,bp]!=0 and len({j,a,bp})==3: acc-=Lam[a][b,bp]*tri(j,a,bp)
            M[j*128:(j+1)*128,b*128:(b+1)*128]=acc
    return M
def symb(a):
    M=np.zeros((1792,1792),dtype=complex)
    for j in range(n):
        for b in range(n):
            if len({j,a,b})==3: M[j*128:(j+1)*128,b*128:(b+1)*128]=tri(j,a,b)
    return M
rng=np.random.default_rng(5); mu=np.zeros(n,dtype=complex); mu[10:]=rng.normal(size=4)+1j*rng.normal(size=4)
M0=oper(mu,S); V=np.vstack([(mu[b]*I+Om[b]+S[b]) for b in range(n)])
out=M0@V; print(" (2) operator on the gauge vector: |.. P+| =",f"{abs(out@Pp).max():.2e}"," |.. P-| =",f"{abs(out@Pm).max():.2e}")
At=symb(13)
def degree(S,label):
    M0=oper(mu,S); ds=[]
    for R in (1e3,1e4,1e5):
        ds.append(np.linalg.slogdet(M0+R*np.exp(0.7j)*At)[1])
    d1=(ds[1]-ds[0])/np.log(10); d2=(ds[2]-ds[1])/np.log(10)
    print(f" (3) {label}: degree of det in mu_t = {d2:.4f} (previous decade {d1:.4f});  rank of time symbol = {np.linalg.matrix_rank(At)}")
degree([0*I]*n,"S = 0 (non-invariant unless Einstein tensor = 0)")
def degree_fixed(S):
    # slice gamma.zeta_- = 0 : domain basis W (1792 x 1728); codomain compressed by a random 1728 x 1792 matrix
    Tm=np.hstack([Pm@gr[b] for b in range(n)])            # 128 x 1792, rank 64
    uu,ss,vh=np.linalg.svd(Tm); W=vh[64:].conj().T; assert ss[63]>1e-8 and ss[64]<1e-8
    U=rng.normal(size=(1728,1792))+1j*rng.normal(size=(1728,1792))
    M0=oper(mu,S); ds=[np.linalg.slogdet(U@(M0+R*np.exp(0.7j)*At)@W)[1] for R in (1e3,1e4,1e5)]
    print(f" (3) chiral-half invariant member on the slice gamma.zeta_- = 0 (1728 unknowns): degree = {(ds[2]-ds[1])/np.log(10):.4f} (previous decade {(ds[1]-ds[0])/np.log(10):.4f})")
degree_fixed(S)
cu=0.3; degree([cu*g[a] for a in range(n)],"uniform S = c gamma_a, c = 0.3 (generic mass-type term)")
if abs(sch[0]-sch[4])<1e-12:
    cc=np.sqrt(complex(-0.5*sch[0])); degree([cc*g[a] for a in range(n)],f"Einstein point, S = c gamma_a, c^2 = -Schouten/2 = {(-0.5*sch[0]):.6f}")
# (4) forms
tl=[a for a in range(n) if eta[a]<0]
if len(tl)==1:
    t=tl[0]; forms=[]; names=[]
    for bn,beta in (('beta',g[t]),('beta*chir',g[t]@ch)):
        F=np.zeros((1792,1792),dtype=complex)
        for a in range(n): F[a*128:(a+1)*128,a*128:(a+1)*128]=beta
        forms.append(F); names.append(bn+' x delta')
        F=np.zeros((1792,1792),dtype=complex)
        for a in range(n):
            for b in range(n): F[a*128:(a+1)*128,b*128:(b+1)*128]=beta@gr[a]@g[b]
        forms.append(F); names.append(bn+' x gamma gamma')
    basis=[]; bn=[]
    for F,nm in zip(forms,names): basis+=[F,1j*F]; bn+=[nm,'i '+nm]
    Ss=[symb(a) for a in (0,4,10,13)]
    Mm=np.zeros((1792,1792),dtype=complex)     # the algebraic term gamma^{jab} S_a alone
    def massterm(S):
        M=np.zeros((1792,1792),dtype=complex)
        for j in range(n):
            for b in range(n):
                M[j*128:(j+1)*128,b*128:(b+1)*128]=sum(tri(j,a,b)@S[a] for a in range(n) if len({j,a,b})==3)
        return M
    def fam(extra,sgns):
        rows=[]
        for F in basis:
            r=[(F@A-(F@A).conj().T).ravel()[::97] for A in Ss]
            for X,sg in zip(extra,sgns): r.append((F@X+sg*(F@X).conj().T).ravel()[::97])
            r=np.concatenate(r); rows.append(np.concatenate([r.real,r.imag]))
        Rw=np.array(rows); w,vv=np.linalg.eigh(Rw@Rw.T); return vv[:,w<1e-9*max(w.max(),1)]
    ns=fam([],[]); print(" (4) Lorentz-invariant Hermitian forms compatible with the symbol: dimension",ns.shape[1])
    for label,Sx in (("chiral-half member",S),("uniform c gamma_a, c real",[0.3*g[a] for a in range(n)]),("uniform c gamma_a, c imaginary",[0.3j*g[a] for a in range(n)])):
        Mx=massterm(Sx)
        for sg in (+1,-1):
            k=fam([Mx],[sg]).shape[1]
            print(f"     also compatible with the algebraic term of the {label} (sign {sg:+d}): dimension {k}")
