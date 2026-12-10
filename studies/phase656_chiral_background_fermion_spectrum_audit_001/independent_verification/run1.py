from model import *
print("== algebra of background (iv) ==")
for s in (1,-1):
    T=T0(s)
    print("s",s,"G^aT_a==4(1+sOm):",(sum(Gu[a]@T[a] for a in range(6))==4*(I8+s*Om)).all(),
      "T_aG^a==4(1-sOm):",(sum(T[a]@Gu[a] for a in range(6))==4*(I8-s*Om)).all(),
      "T_aT_b=0:",all((T[a]@T[b]==0).all() for a in range(6) for b in range(6)),
      "commutes with internal gen:",all((Sig2(4,5)@T[a]==T[a]@Sig2(4,5)).all() for a in range(6)))
print("== claim 1: cross-half test on every word, both invariant forms, both s ==")
for s in (1,-1):
  for nmC,Cm in (("C_sym",C0),("C_antisym",Ca)):
    ws=words(T0(s),Cm)
    cross=[ (Pg.T@B@Pg==-B).all() for _,B in ws]; within=[(Pg.T@B@Pg==B).all() and B.any() for _,B in ws]
    nz=[B.any() for _,B in ws]
    A=[asym(B) for _,B in ws]
    inv=all((L.T@a+a@L==0).all() for a in A for L in RES)
    mixinv=all((L.T@a+a@L==0).all() for a in A for L in MIX)
    print(s,nmC,"words",len(ws),"nonzero",sum(nz),"all cross-half:",all(cross),"any within-half:",any(within),
          "rank(not sym)",span_rank([B for _,B in ws]),"rank(antisym)",span_rank(A),"residual-invariant:",inv,"mixed-invariant:",mixinv)
print("== complete space of residual-invariant antisymmetric mass forms ==")
# solve L^T A + A L = 0 for RES, A antisym, 56x56
import sympy
N=56
idx=[(i,j) for i in range(N) for j in range(i)]
col={ij:k for k,ij in enumerate(idx)}
def invariant_forms(gens,sym=-1):
    rows=[]
    from scipy.sparse import lil_matrix
    import numpy as np
    eqs=[]
    for L in gens:
        E=lil_matrix((N*N,len(idx)))
        Lt=L.T
        for (i,j),k in col.items():
            # A = e_ij + sym*e_ji ; (L^T A + A L)[r,c] = Lt[r,i] d(c,j) + sym Lt[r,j] d(c,i) + d(r,i) L[j,c] + sym d(r,j) L[i,c]
            for r in np.nonzero(Lt[:,i])[0]: E[r*N+j,k]+=Lt[r,i]
            for r in np.nonzero(Lt[:,j])[0]: E[r*N+i,k]+=sym*Lt[r,j]
            for c in np.nonzero(L[j,:])[0]: E[i*N+c,k]+=L[j,c]
            for c in np.nonzero(L[i,:])[0]: E[j*N+c,k]+=sym*L[i,c]
        eqs.append(E)
    from scipy.sparse import vstack
    E=vstack(eqs).toarray()
    u,sv,vt=np.linalg.svd(E,full_matrices=True)
    r=(sv>1e-8).sum()
    return vt[r:],sv
ns,sv=invariant_forms(RES)
print("dim of residual-invariant antisym mass forms:",ns.shape[0])
import pickle; pickle.dump(ns,open("invforms.pkl","wb"))
# are they all cross-half?
def tomat(v):
    A=np.zeros((N,N))
    for (i,j),k in col.items(): A[i,j]=v[k]; A[j,i]=-v[k]
    return A
mats=[tomat(v) for v in ns]
print("all invariant forms cross-half:",all(np.abs(Pg.T@A@Pg+A).max()<1e-8 for A in mats), " any with within-half component:",any(np.abs(Pg.T@A@Pg+A).max()>1e-8 for A in mats))
# split into cross and within parts
cr=[ (A-Pg.T@A@Pg)/2 for A in mats]; wi=[(A+Pg.T@A@Pg)/2 for A in mats]
print("rank cross part:",np.linalg.matrix_rank(np.array([a.flatten() for a in cr]),tol=1e-8),"rank within part:",np.linalg.matrix_rank(np.array([a.flatten() for a in wi]),tol=1e-8))
ns2,_=invariant_forms(RES[:-1])
mats2=[tomat(v) for v in ns2]
wi2=[(A+Pg.T@A@Pg)/2 for A in mats2]; cr2=[(A-Pg.T@A@Pg)/2 for A in mats2]
print("Lorentz-only invariant antisym forms:",ns2.shape[0]," cross rank",np.linalg.matrix_rank(np.array([a.flatten() for a in cr2]),tol=1e-8)," within rank",np.linalg.matrix_rank(np.array([a.flatten() for a in wi2]),tol=1e-8))
pickle.dump(ns2,open("invforms_lor.pkl","wb"))
