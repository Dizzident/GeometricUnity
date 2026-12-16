# All invariant Hermitian forms (block ansatz, with and without the chirality element) for the recorded 1920 system in (13,1);
# conservation with/without the link; signature of the slice density Q = B S_t over the whole conserved family.
import sys, os, numpy as np
sys.path.insert(0,'/home/josh/Documents/GitHub/GeometricUnity/studies/phase683_curved_base_fermion_slice_audit_001/independent_verification')
import vlib
from core import Geo
np.set_printoptions(linewidth=200,precision=6,suppress=True)
cs=int(sys.argv[1]); epsC=int(sys.argv[2])
geo=Geo(0.5,1.0); geo.eta=np.round(geo.eta); op=vlib.Op(geo,cs,epsC); n=14; eta=geo.eta; g=op.g; gu=op.gu
S=[op.symbol(a) for a in (0,5,10,11,12,13)]; St=S[-1]
C=sum(op.symbol(a)@op.rho(geo.Lam[a]) for a in range(n))
Ric=geo.ricci(); ev=np.diag(Ric)*eta; G=ev-ev.sum()/2; M0=op.link(G)
N0=C-sum(geo.rho[a]*op.symbol(a) for a in (10,11,12,13))
Om=np.eye(128,dtype=complex)
for a in range(n): Om=Om@g[a]
print("chirality element squared:",np.round((Om@Om)[0,0],6))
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
    # entries u^dag (Bk Mx + sgn (Bk Mx)^dag) v on random probes
    X=Bk@(Mx@Vv); Y=Bk@(Mx@U)
    return (np.einsum('ij,ij->j',U.conj(),X)+sgn*np.einsum('ij,ij->j',Y.conj(),Vv))
CACHE={}
def cons(k,parts):
    Bk=basis[k]; v=[]
    if 'sym' in parts: v+=[probe(Bk,Sa,-1) for Sa in S]
    if 'zero' in parts: v.append(probe(Bk,N0,+1))
    if 'link' in parts: v.append(probe(Bk,M0,+1))
    return np.concatenate(v)
def nullsp(parts):
    R=np.array([cons(k,parts) for k in range(len(basis))]); Gm=(R.conj()@R.T).real
    w,v=np.linalg.eigh(Gm); return v[:,w<1e-9*w.max()],w
def sig(Q):
    ew=np.linalg.eigvalsh((Q+Q.conj().T)/2); s=abs(ew).max(); return int((ew>1e-9*s).sum()),int((ew<-1e-9*s).sum()),int((abs(ew)<=1e-9*s).sum())
for parts in (['sym'],['sym','zero'],['sym','zero','link']):
    nl,w=nullsp(parts); k=nl.shape[1]
    print(f"\ncs={cs} epsC={epsC} constraints {parts}: dimension of the family of forms = {k}")
    forms=[sum(c*Bk for c,Bk in zip(nl[:,j],basis)) for j in range(k)]
    for j,F in enumerate(forms):
        res=max([abs(F@Sa-(F@Sa).conj().T).max() for Sa in S]+([abs(F@N0+(F@N0).conj().T).max()] if 'zero' in parts else [])+([abs(F@M0+(F@M0).conj().T).max()] if 'link' in parts else [])); print('   full-matrix residual of form',j,':',f'{res:.1e}')
        print("   form",j,"coefficients (beta: zz-eta, zz-gg, z-nu, nu-z, nu-nu | beta*chir: same):",np.round((nl[0::2,j]+1j*nl[1::2,j]),4), " density signature (+,-,0):",sig(F@St))
    if k>=2:
        best=None; rng=np.random.default_rng(0); tally={}
        for trial in range(24 if k>2 else 0):
            c=rng.normal(size=k); s=sig(sum(ci*F for ci,F in zip(c,forms))@St); tally[s]=tally.get(s,0)+1
        if k==2:
            for th in np.linspace(0.01,np.pi+0.01,25)[:-1]:
                s=sig((np.cos(th)*forms[0]+np.sin(th)*forms[1])@St); tally[s]=tally.get(s,0)+1
        print("   signatures over the family (sampled):",tally)
    if parts==['sym','zero','link'] and k>=1: np.savez(f"forms_cs{cs}_e{epsC}.npz",*forms)
