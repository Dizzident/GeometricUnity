# s3: integrability of delta zeta_a = (D_a + S_a) eps for E^j = gamma^{jab}(D_a + S_a) zeta_b on the homogeneous Y (L = 1), float.
#   C^j(S) = gamma^{jab}( Rspin_ab/2 + nabla_a S_b + S_a S_b )  must vanish as fourteen 128x128 matrices.
# S ranges over isotropy-invariant terms of Clifford degree 1, 2 (and 3 with 'deg3'), with and without the chirality element.
# usage: python3 s3_integr.py lam [deg3]
import sys, itertools, numpy as np
from scipy.optimize import least_squares
from lib import *
lam=float(sys.argv[1]); deg3='deg3' in sys.argv; n=14
geo=Geo(lam,1.0); eta=geo.eta; g=gammas(eta,1); gr=[eta[a]*g[a] for a in range(n)]; Om=spin_conn(geo,g); c=geo.c; Lam=geo.Lam
print(f"lam={lam} signature (+,-)=({int((eta>0).sum())},{int((eta<0).sum())})")
for R in geo.iso: assert np.allclose(R.T@np.diag(eta)+np.diag(eta)@R,0,atol=1e-12)
Ric=geo.ricci(); assert np.allclose(Ric,np.diag(np.diag(Ric)),atol=1e-12); ev=np.diag(Ric)*eta; Rs=ev.sum(); Gd=ev-Rs/2
print(" Ricci/G on legs (4|9|1):",np.round(ev[[0,4,13]],12)," Einstein tensor/G:",np.round(Gd[[0,4,13]],12))
Rsp=[[Om[a]@Om[b]-Om[b]@Om[a]-sum(c[a,b,k]*Om[k] for k in range(n)) for b in range(n)] for a in range(n)]
def contract(X):
    """C^j = sum_{a,b,j distinct} gr[j] gr[a] gr[b] X[a][b]"""
    U=[[gr[b]@X[a][b] for b in range(n)] for a in range(n)]
    V=[[gr[a]@U[a][b] if a!=b else None for b in range(n)] for a in range(n)]
    Y=sum(V[a][b] for a in range(n) for b in range(n) if a!=b)
    out=[]
    for j in range(n):
        Yj=Y-sum(V[j][b] for b in range(n) if b!=j)-sum(V[a][j] for a in range(n) if a!=j)
        out.append(gr[j]@Yj)
    return np.array(out)
C0=contract([[0.5*Rsp[a][b] for b in range(n)] for a in range(n)])
# compare with the Einstein tensor
tgt=np.array([Gd[j]*g[j] for j in range(n)])      # G^j_c gamma^c = Gd_j * gr[j]*eta... lower/upper: G^j_c gamma^c = Gd[j]*eta[j]*g[j]*eta[j]
tgt=np.array([Gd[j]*gr[j] for j in range(n)])
k0=np.vdot(tgt,C0)/np.vdot(tgt,tgt); print(" C^j(S=0) = k0 * G^j_c gamma^c with k0 =",np.round(k0,12)," residual",abs(C0-k0*tgt).max())
# flat left-invariant spinor connection S = -Omega
def lin(S):
    return contract([[Om[a]@S[b]-S[b]@Om[a]-sum(Lam[a][d,b]*S[d] for d in range(n) if Lam[a][d,b]!=0) for b in range(n)] for a in range(n)])
def quad(S,Sp): return contract([[S[a]@Sp[b] for b in range(n)] for a in range(n)])
Sflat=[-Om[a] for a in range(n)]
print(" X6a: S = -Omega (flat left-invariant spinor connection): |C| =",abs(C0+lin(Sflat)+quad(Sflat,Sflat)).max())
# invariant tensors K_{a; b1<..<bk} under the isotropy so(4): lower-index action
def invariants(k):
    combos=list(itertools.combinations(range(n),k)); idx={cb:i for i,cb in enumerate(combos)}; N=n*len(combos)
    rows=[]
    for R in geo.iso:
        M=np.zeros((N,N))
        for a in range(n):
            for ci,cb in enumerate(combos):
                col=a*len(combos)+ci     # basis tensor e^a (x) e^{cb}; action on lower-index components: (dK)_{..a..} = -K_{..d..} R^d_a
                # contribution of K[a',cb'] to (dK)[a,cb]
                for d in range(n):
                    if R[d,a]!=0: M[col,d*len(combos)+ci]-=R[d,a]
                for pos in range(k):
                    for d in range(n):
                        if R[d,cb[pos]]==0: continue
                        new=list(cb); new[pos]=d
                        if len(set(new))<k: continue
                        srt=tuple(sorted(new)); perm=np.argsort(new); sgn=np.linalg.det(np.eye(k)[perm])
                        M[col,a*len(combos)+idx[srt]]-=R[d,cb[pos]]*sgn
        rows.append(M)
    A=np.vstack(rows); Gm=A.T@A; w,v=np.linalg.eigh(Gm); ns=v[:,w<1e-9]
    out=[]
    for q in range(ns.shape[1]):
        K=ns[:,q].reshape(n,len(combos)); S=[]
        for a in range(n):
            M=np.zeros((128,128),dtype=complex)
            for ci,cb in enumerate(combos):
                if abs(K[a,ci])>1e-12:
                    P_=np.eye(128,dtype=complex)
                    for b in cb: P_=P_@gr[b]
                    M+=K[a,ci]*P_
            S.append(M)
        out.append(S)
    return out
basis=[]; names=[]
for k in (1,2)+((3,) if deg3 else ()):
    inv=invariants(k); print(f" invariant terms of Clifford degree {k}: {len(inv)}")
    for q,S in enumerate(inv): basis.append(S); names.append(f"deg{k}#{q}")
Omg=np.eye(128,dtype=complex)
for a in range(n): Omg=Omg@g[a]
nb=len(basis)
for q in range(nb): basis.append([S@Omg for S in basis[q]]); names.append(names[q]+"*chir")
# isotropy covariance of the degree-1 block: check eigen-structure
nb=len(basis); print(" parameters:",nb)
terms=[C0.ravel()]+[lin(S).ravel() for S in basis]
pairs=[(i,j) for i in range(nb) for j in range(i,nb)]
for (i,j) in pairs:
    q=quad(basis[i],basis[j]); 
    if i!=j: q=q+quad(basis[j],basis[i])
    terms.append(q.ravel())
T=np.array(terms); Gm=T.conj()@T.T; w,v=np.linalg.eigh(Gm); keep=w>1e-10*w.max(); Rm=(np.sqrt(w[keep])[:,None]*v[:,keep].conj().T)   # |C|^2 = |Rm m|^2
print(" independent components of C over the family:",int(keep.sum()))
def mono(p): return np.concatenate([[1],p,[p[i]*p[j] for (i,j) in pairs]])
# The complexified chiral rotation eps -> exp(theta chir) eps acts on the odd part of S and rescales the two chiral halves of C in
# opposite directions, so |C| alone has runaway minimising sequences that are not solutions.  Gauge-fix it: balance residual.
nh=nb//2; odd=[q for q in range(nh) if names[q].startswith('deg1') or names[q].startswith('deg3')]
rr=1.0 if abs((Omg@Omg)[0,0]-1)<1e-9 else 1j
def res(xr):
    p=xr[:nb]+1j*xr[nb:]; r=Rm@mono(p)
    bal=sum(abs(p[q]+rr*p[q+nh])**2-abs(p[q]-rr*p[q+nh])**2 for q in odd)
    return np.concatenate([r.real,r.imag,[bal]])
rng=np.random.default_rng(3); best=[]; 
norm0=np.linalg.norm(Rm@mono(np.zeros(nb)))
for trial in range(int(sys.argv[3]) if len(sys.argv)>3 and sys.argv[3].isdigit() else 60):
    x0=rng.normal(size=2*nb)*rng.choice([0.1,0.5,2.0])
    so=least_squares(res,x0,method='lm' if Rm.shape[0]*2>=2*nb else 'trf',xtol=1e-14,ftol=1e-14,gtol=1e-14,max_nfev=4000)
    best.append((np.sqrt(2*so.cost),so.x))
best.sort(key=lambda t:t[0])
print(f" |C| at S=0: {norm0:.6f};  smallest |C| over {len(best)} random starts (complex parameters): {[float(f'{b[0]:.3e}') for b in best[:8]]}")
np.save(f"best_lam{lam}{'_deg3' if deg3 else ''}.npy",np.array([b[1] for b in best[:10]]))
for val,x in best[:3]:
    p=x[:nb]+1j*x[nb:]; print("   best |C| =",f"{val:.3e}","|p| =",np.round(np.linalg.norm(p),3),{names[i]:complex(np.round(p[i],4)) for i in range(nb) if abs(p[i])>1e-4})
if best[0][0]<1e-8*norm0:
    seen=[]
    for val,x in best:
        if val>1e-8*norm0: break
        p=x[:nb]+1j*x[nb:]
        if any(np.allclose(p,q,atol=1e-6) for q in seen): continue
        seen.append(p)
    print(" distinct solutions found:",len(seen))
    for p in seen[:3]:
        print("   ",{names[i]:complex(np.round(p[i],8)) for i in range(nb) if abs(p[i])>1e-7})
        # effective degree-1 coefficients on legs
        S=[sum(p[i]*basis[i][a] for i in range(nb)) for a in range(n)]
        t=np.array([np.trace(S[a]@g[a])/128/eta[a] for a in (0,4,13)]); O2=(Omg@Omg)[0,0]
        tc=np.array([np.trace(g[a]@S[a]@Omg)/128/eta[a]/O2 for a in (0,4,13)])     # S_a = g_a (t + tc Omg) + ...
        print("      S_a = gamma_a (c + c' chir) on legs (4|9|1): c =",np.round(t,6)," c' =",np.round(tc,6)," chir^2 =",np.round(O2,3)," c^2 - chir^2 c'^2 =",np.round(t**2-O2*tc**2,9))
