# (a) Is any member of the 4-dim family of conserved invariant Hermitian forms (no link) definite on a slice?
#     lambda_min(sum c_i Q_i) is concave in c: maximise it over the unit ball (convex problem).  [float]
# (b) With the link and epsC = -1 (the only case with a conserved form in the block ansatz): exponents and Krein signs.
import sys, numpy as np, scipy.linalg as sla, scipy.optimize as so
sys.path.insert(0,'/home/josh/Documents/GitHub/GeometricUnity/studies/phase683_curved_base_fermion_slice_audit_001/independent_verification')
import vlib
from core import Geo
np.set_printoptions(linewidth=200,precision=6,suppress=True)
cs=int(sys.argv[1]); epsC=-1
geo=Geo(0.5,1.0); geo.eta=np.round(geo.eta); op=vlib.Op(geo,cs,epsC); n=14; eta=geo.eta; g=op.g; gu=op.gu
Sall=[op.symbol(a) for a in range(n)]; St=Sall[13]
C=sum(Sall[a]@op.rho(geo.Lam[a]) for a in range(n))
Ric=geo.ricci(); ev=np.diag(Ric)*eta; G=ev-ev.sum()/2; M0=op.link(G)
N0=C-sum(geo.rho[a]*Sall[a] for a in (10,11,12,13))
Om=np.eye(128,dtype=complex)
for a in range(n): Om=Om@g[a]
def blocks(beta):
    out=[]
    B=np.zeros((1920,1920),complex)
    for a in range(n): B[a*128:(a+1)*128,a*128:(a+1)*128]=eta[a]*beta
    out.append(B)
    B=np.zeros((1920,1920),complex)
    for a in range(n):
        for b in range(n): B[a*128:(a+1)*128,b*128:(b+1)*128]=beta@gu[a]@gu[b]
    out.append(B)
    B=np.zeros((1920,1920),complex)
    for a in range(n): B[a*128:(a+1)*128,1792:]=beta@gu[a]
    out.append(B)
    B=np.zeros((1920,1920),complex)
    for a in range(n): B[1792:,a*128:(a+1)*128]=beta@gu[a]
    out.append(B)
    B=np.zeros((1920,1920),complex); B[1792:,1792:]=beta; out.append(B)
    return out
basis=[]
for beta in (g[13],g[13]@Om):
    for Bk in blocks(beta): basis+=[Bk,1j*Bk]
rng0=np.random.default_rng(11); NP=24
U=rng0.normal(size=(1920,NP))+1j*rng0.normal(size=(1920,NP)); Vv=rng0.normal(size=(1920,NP))+1j*rng0.normal(size=(1920,NP))
def probe(Bk,Mx,sgn):
    X=Bk@(Mx@Vv); Y=Bk@(Mx@U); return (np.einsum('ij,ij->j',U.conj(),X)+sgn*np.einsum('ij,ij->j',Y.conj(),Vv))
def family(link):
    R=[]
    for Bk in basis:
        v=[probe(Bk,Sa,-1) for Sa in (Sall[0],Sall[5],Sall[10],Sall[11],Sall[12],Sall[13])]+[probe(Bk,N0,+1)]
        if link: v.append(probe(Bk,M0,+1))
        R.append(np.concatenate(v))
    R=np.array(R); w,v=np.linalg.eigh((R.conj()@R.T).real); nl=v[:,w<1e-9*w.max()]
    return [sum(c*Bk for c,Bk in zip(nl[:,j],basis)) for j in range(nl.shape[1])]
F0=family(False); Qs=[(F@St+(F@St).conj().T)/2 for F in F0]; Qs=[Q/np.linalg.norm(Q,2) for Q in Qs]
print(f"cs={cs}: family without link: {len(Qs)} forms"); np.save(f"Qs_cs{cs}.npy",np.array(Qs))
if len(sys.argv)>2: sys.exit()
# reduce to multiplicity spaces: Q_i = q6_i (x) 1_64 (+) q2_i (x) 1_768 (Spin(13) acts on the slice legs)
rr=np.random.default_rng(1); cg=rr.normal(size=len(Qs)); ch=rr.normal(size=len(Qs))
Qg=sum(c*Q for c,Q in zip(cg,Qs)); Qh=sum(c*Q for c,Q in zip(ch,Qs))
ew,evec=np.linalg.eigh(Qg); u,idx,cnt=np.unique(np.round(ew,7),return_index=True,return_counts=True)
print("   generic member: distinct eigenvalues and multiplicities:",list(zip(u.tolist(),cnt.tolist())))
def reduce(mult):
    """list of blocks; each block = list of small matrices (one per form). Components found by connectivity under Qh."""
    grp=[(i,c) for i,c in zip(idx,cnt) if c==mult]; P=[evec[:,i:i+c] for i,c in grp]
    todo=list(range(len(P))); blocks_=[]
    while todo:
        j0=todo.pop(0); e=[P[j0][:,0]]
        for j in list(todo):
            w=P[j]@(P[j].conj().T@(Qh@e[0]))
            if np.linalg.norm(w)>1e-8: e.append(w/np.linalg.norm(w)); todo.remove(j)
        E=np.array(e).T
        leak=max(np.linalg.norm(Q@E-E@(E.conj().T@(Q@E))) for Q in Qs); assert leak<1e-9, leak
        blocks_.append([E.conj().T@Q@E for Q in Qs])
    return blocks_
B64=reduce(64); B768=reduce(768); BL=[(64,b) for b in B64]+[(768,b) for b in B768]
print('   blocks (multiplicity, size):',[(m,b[0].shape[0]) for m,b in BL])
def spec(c): return [(m,np.linalg.eigvalsh(sum(ci*q for ci,q in zip(c,b)))) for m,b in BL]
ctest=rr.normal(size=len(Qs)); full=np.linalg.eigvalsh(sum(c*Q for c,Q in zip(ctest,Qs)))
red=np.sort(np.concatenate([np.repeat(w,m) for m,w in spec(ctest)]))
print("   reduction check (full spectrum vs block spectra with multiplicities), max defect:",abs(full-red).max())
def lmin(c):
    c=np.asarray(c)/max(np.linalg.norm(c),1e-300); return min(w[0] for m,w in spec(c))
best=(-9,None)
for st in range(200):
    c0=np.random.default_rng(st).normal(size=len(Qs))
    r=so.minimize(lambda c:-lmin(c),c0,method='Nelder-Mead',options=dict(xatol=1e-11,fatol=1e-14,maxiter=6000))
    if -r.fun>best[0]: best=(-r.fun,r.x/np.linalg.norm(r.x))
c=best[1]
print(f"   max over the unit sphere of lambda_min = {best[0]:.3e} at c = {np.round(c,5)}; block spectra there:",[(m,np.round(w,5).tolist()) for m,w in spec(c)])
print("   => a definite member exists:",best[0]>1e-7)
mn=1920; arg=None
for t in range(100000):
    c=rr.normal(size=len(Qs)); neg=sum(m*int((w<0).sum()) for m,w in spec(c))
    if min(neg,1920-neg)<mn: mn=min(neg,1920-neg); arg=c
print("   fewest minority-sign components over 100000 random members:",mn," e.g. block spectra:",[(m,np.round(w/np.linalg.norm(arg),5).tolist()) for m,w in spec(arg)])
# per-block obstruction: for each block, is it definite somewhere, and can two blocks be made definite of the same sign together?
import itertools
for (i,(m1,b1)),(j,(m2,b2)) in itertools.combinations(enumerate(BL),2):
    def lm(c,s2):
        c=np.asarray(c)/max(np.linalg.norm(c),1e-300)
        return min(np.linalg.eigvalsh(sum(ci*q for ci,q in zip(c,b1)))[0], (s2*np.linalg.eigvalsh(sum(ci*q for ci,q in zip(c,b2))))[[0,-1]].min())
    bb=max(-so.minimize(lambda c:-lm(c,+1),np.random.default_rng(st).normal(size=len(Qs)),method='Nelder-Mead',options=dict(xatol=1e-10,fatol=1e-13,maxiter=4000)).fun for st in range(30))
    print(f"   blocks {i}({m1}x{b1[0].shape[0]}) and {j}({m2}x{b2[0].shape[0]}) simultaneously positive: max lambda_min = {bb:.3e}")
# (b)
F1=family(True); print(f"\ncs={cs} epsC=-1: family with link: {len(F1)} form(s)")
if F1:
    B=F1[0]; Q=B@St; Q=(Q+Q.conj().T)/2; Sti=np.linalg.inv(St); rho=geo.rho
    ew=np.linalg.eigvalsh(Q); print("   density signature (+,-):",int((ew>1e-9).sum()),int((ew<-1e-9).sum()))
    def K(nu,eps): return -Sti@(sum((-rho[10+k]+1j*nu[k])*Sall[10+k] for k in range(3))-rho[13]*St+C+eps*M0)
    for eps in [0.0,0.002,0.01,0.05,0.2]:
        for nu in [np.zeros(3),np.array([0.1,0,0]),np.array([0.5,-0.2,0.7]),np.array([3.,1,-2])]:
            Km=K(nu,eps); cd=abs(Q@Km+Km.conj().T@Q).max()
            x,V=np.linalg.eig(Km); re=x.real; on=abs(re)<1e-6
            kr=np.real(np.einsum('ij,ij->j',V.conj(),Q@V))
            print(f"   eps={eps} nu={nu}: conservation defect {cd:.1e}; on axis {on.sum()}, off axis {(~on).sum()} (max Re x {re.max():.5f}); on-axis sign of norm: +{(kr[on]>0).sum()} -{(kr[on]<0).sum()}; min |Im x| on axis {abs(x.imag[on]).min():.5f}",flush=True)
