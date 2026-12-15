# Items: E1 (invariants), E2 (symbol), verification of d(lambda) by finite differences on the actual operator, M-blocks.
import sys; from xlib import *
cs=int(sys.argv[1]); eps=0.0079707599
geo,op,ops=build(cs); S=ops['S']; rh=ops['rh']; n=14
print("cs",cs,"eta",geo.eta.astype(int))
# equivariance of d-ingredients
N=ops['C']+eps*ops['M0']
print("[rho(h),C+eps M0] max",max(abs(r@N-N@r).max() for r in rh))
# H-types of V
JL=[0.5*(rh[0]+rh[5]),0.5*(rh[1]-rh[4]),0.5*(rh[2]+rh[3])]; JR=[0.5*(rh[0]-rh[5]),0.5*(rh[1]+rh[4]),0.5*(rh[2]-rh[3])]
CL=-sum(J@J for J in JL); CR=-sum(J@J for J in JR)
print("rho(h) antihermitian:",max(abs(r+r.conj().T).max() for r in rh))
T=CL+np.pi*CR; wv,U=np.linalg.eigh((T+T.conj().T)/2)
cl=np.real(np.einsum('ij,ij->j',U.conj(),CL@U)); cr=np.real(np.einsum('ij,ij->j',U.conj(),CR@U))
types={}
for x,y in zip(np.round(cl,6),np.round(cr,6)): types[(x,y)]=types.get((x,y),0)+1
def jj(c): return (-1+np.sqrt(1+4*c))/2
print("H-types (jL,jR): total dim ->", {(round(jj(a),3),round(jj(b),3)):v for (a,b),v in sorted(types.items())})
print("smallest Casimir sum (0 would mean an invariant vector):",(cl+cr).min())
# symbol
print("cond S_13 (trace leg):",np.linalg.cond(S[9]))
rng=np.random.default_rng(1)
for t in range(3):
    xi=rng.normal(size=9); Sx=sum(xi[k]*S[k] for k in range(9)); print("cond S(xi), random traceless xi:",np.linalg.cond(Sx))
xi=np.zeros(10); xi[0]=1; xi[9]=1; sv=np.linalg.svd(xi[0]*S[0]+xi[9]*S[9],compute_uv=False); print("null covector (leg4+leg13): #sv<1e-9:",(sv<1e-9).sum())
# finite-difference verification of d(lambda) at a random group point
lam=RHO*1.0+1j*np.array([0.3,-0.7,0.9,-0.5])+0.37*np.ones(4)+0.11j
v=rng.normal(size=1920)+1j*rng.normal(size=1920)
g0=np.eye(4)+0.35*rng.normal(size=(4,4)); assert np.linalg.det(g0)>0
n0,a0,k0=iwasawa(g0)
def F(g):
    nn,a,k=iwasawa(g); dk=k@k0.T      # k = dk k0 ; rho(k)^-1 v = rho(k0)^-1 rho(dk)^-1 v ; we return rho(k0) F
    return np.prod(a.astype(complex)**lam)*rho_group(geo,op,dk.T)(v)
# rho(k0) F(g) : to compare D F we need frame at g0: E_a F(g0) = d/dt F(g0 exp(t X_a)); rho(k0) is a constant matrix, D commutes? NO: so undo it properly:
# write F(g) = rho(k0)^-1 G(g), G(g) = a^lam rho(dk)^-1 v.  (D F)(g0) = sum S_a rho(k0)^-1 dG + N rho(k0)^-1 G.  Claim: = a0^lam rho(k0)^-1 d(lam) v.
# Multiply by rho(k0): sum_a [rho(k0) S_a rho(k0)^-1] dG_a + N G = a0^lam d(lam) v  (N commutes with rho).  rho(k0) S_a rho(k0)^-1 = sum_b Ad(k0)_{ba} S_b.
def Ead(a):
    X=Xfib(geo,a); Y=k0@X@k0.T; M=np.zeros((5,5)); M[:4,:4]=Y; return geo.comp(M)[4:]   # components of Ad(k0)X_a on legs 4..13
h=1e-3; lhs=N@F(g0)
for a in range(4,14):
    X=Xfib(geo,a)
    d1=(F(g0@sla.expm(h*X))-F(g0@sla.expm(-h*X)))/(2*h); d2=(F(g0@sla.expm(2*h*X))-F(g0@sla.expm(-2*h*X)))/(4*h)
    dG=(4*d1-d2)/3
    co=Ead(a); lhs=lhs+sum(co[b]*S[b] for b in range(10))@dG
rhs=np.prod(a0.astype(complex)**lam)*(dmat(geo,ops,lam,eps)@v)
print("FD check of d(lambda) at random g0: |lhs-rhs|/|rhs| =",np.linalg.norm(lhs-rhs)/np.linalg.norm(rhs), " (|N F|/|rhs| =",np.linalg.norm(N@F(g0))/np.linalg.norm(rhs),")")
# check the covariance identity used: rho(k) S_a rho(k)^-1 = sum_b Ad(k)_{ba} S_b, infinitesimally
err=0
for x in range(6):
    for a in range(4,14):
        cm=rh[x]@S[a-4]-S[a-4]@rh[x]; H=geo.h[x]; co=geo.comp(br(H,geo.E[a]))
        err=max(err,abs(cm-sum(co[b]*S[b-4] for b in range(4,14))).max())
print("symbol covariance [rho(h),S_a]=S_{[h,a]} err",err)
# M blocks
Ps,(m1,m2)=mblocks(geo,op); print("M-block dims",[P.shape[1] for P in Ps])
d=dmat(geo,ops,lam,eps); print("[d(lam),m1],[d(lam),m2] max:",abs(d@m1-m1@d).max(),abs(d@m2-m2@d).max())
np.savez(f"{HERE}/mblocks_cs{cs}.npz",*Ps)
