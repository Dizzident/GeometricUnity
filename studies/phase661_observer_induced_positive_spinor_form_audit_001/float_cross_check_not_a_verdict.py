# float sanity cross-check (NOT a verdict): invariant bilinears on S+ under the diagonal Lorentz algebra / diagonal so(3)
import numpy as np, itertools
n=7
I2=np.eye(2);Z=np.diag([1.,-1.]);sm=np.array([[0,1.],[0,0]])
def kron(l):
    r=np.eye(1)
    for x in l: r=np.kron(r,x)
    return r
a=[kron([Z]*i+[sm]+[I2]*(n-1-i)) for i in range(n)]
e=[x+x.T for x in a]; f=[x.T-x for x in a]
Gm=e+f   # index 0..6 e (sq +1), 7..13 f (sq -1)
eta=np.array([1]*7+[-1]*7)
lam=0.5
g4=np.diag([-1.,1,1,1])
def Gl(h,k): return np.trace(g4@h@g4@k)-lam*np.trace(g4@h)*np.trace(g4@k)
def E(a_,b_):
    m=np.zeros((4,4)); m[a_,b_]+=1; m[b_,a_]+=1; return m/(2 if a_==b_ else 1)
# adapted basis: P: e0..e4 quintet, e5 singlet w ; N: f0..f2 = u.e_i , f3 = g
quint=[E(1,2),E(1,3),E(2,3),np.diag([0,1.,-1,0]),np.diag([0,1.,1,-2])]
w=4*E(0,0)+g4
basis=quint+[w]+[E(0,1),E(0,2),E(0,3)]+[g4]
basis=[b/np.sqrt(abs(Gl(b,b))) for b in basis]
sg=np.array([np.sign(Gl(b,b)) for b in basis]); print('fibre signs',sg)
Gram=np.array([[Gl(x,y) for y in basis] for x in basis]); assert np.allclose(Gram,np.diag(sg))
fib=[0,1,2,3,4,5,7,8,9,10]   # gamma index of each basis element
def gen(a_,b_,boost):
    X=np.zeros((4,4)); X[a_,b_]=1; X[b_,a_]=1 if boost else -1; return X
def fibrep(X):
    D=np.zeros((10,10))
    for j,b in enumerate(basis):
        img=-(X.T@b+b@X)
        for i,c in enumerate(basis): D[i,j]=Gl(c,img)*sg[i]
    return D
def lift(D,idx,sig):
    # sigma = 1/4 sum (eta D)_{ab} Gamma^a Gamma^b
    S=np.zeros((128,128))
    for i,ai in enumerate(idx):
        for j,bj in enumerate(idx):
            S+=0.25*sig[i]*D[i,j]*(sig[i]*Gm[ai])@(sig[j]*Gm[bj])
    return S
bidx=[6,11,12,13]; bsig=np.array([1.,-1,-1,-1])
def vecrep(X):  # action on base orthonormal frame: g4 = diag(-1,1,1,1) vs Clifford (+,-,-,-): same so(1,3), metric sign flipped, matrices identical
    return X
gens=[]
for (a_,b_,bo) in [(1,2,False),(1,3,False),(2,3,False),(0,1,True),(0,2,True),(0,3,True)]:
    X=gen(a_,b_,bo)
    sb=lift(vecrep(X),bidx,bsig); sf=lift(fibrep(X),fib,sg)
    # check lifts act on gammas as the vector rep
    for c in range(4):
        lhs=sb@Gm[bidx[c]]-Gm[bidx[c]]@sb
        rhs=sum(vecrep(X)[d,c]*Gm[bidx[d]] for d in range(4))
        assert np.allclose(lhs,rhs) or np.allclose(lhs,-rhs)
    gens.append((sb,sf))
# sign consistency between base and fibre lifts: check commutator sign uniformly
def sgn(S,D,idx):
    c=0
    lhs=S@Gm[idx[c]]-Gm[idx[c]]@S; rhs=sum(D[d,c]*Gm[idx[d]] for d in range(len(idx)))
    for c in range(len(idx)):
        lhs=S@Gm[idx[c]]-Gm[idx[c]]@S; rhs=sum(D[d,c]*Gm[idx[d]] for d in range(len(idx)))
        if np.abs(rhs).max()>1e-9: return 1 if np.allclose(lhs,rhs) else (-1 if np.allclose(lhs,-rhs) else 0)
for k,(a_,b_,bo) in enumerate([(1,2,False),(1,3,False),(2,3,False),(0,1,True),(0,2,True),(0,3,True)]):
    X=gen(a_,b_,bo); print('lift signs',sgn(gens[k][0],X,bidx),sgn(gens[k][1],fibrep(X),fib))
par=np.array([bin(s).count('1')%2 for s in range(128)])
Om=np.eye(128)
for m in Gm: Om=Om@m
ev=np.where(np.diag(Om)<0)[0] if np.allclose(Om,np.diag(np.diag(Om))) else None
print('S+ dim',len(ev))
def count(gl):
    rows=[]
    for S in gl:
        s=S[np.ix_(ev,ev)]
        # s^T B + B s = 0
        rows.append(np.kron(s.T,np.eye(64))+np.kron(np.eye(64),s.T))  # vec row-major: (s^T B) -> kron(s^T, I); (B s) -> kron(I, s^T)
    Mm=sum(r.T@r for r in rows)
    wv,vv=np.linalg.eigh(Mm)
    print('  smallest nonzero eig',wv[wv>1e-8][:2])
    null=vv[:,wv<1e-8].T
    Bs=[v.reshape(64,64) for v in null]
    # symmetric / antisymmetric dims
    symd=np.linalg.matrix_rank(np.array([(b+b.T).ravel() for b in Bs]),tol=1e-8) if Bs else 0
    asd=np.linalg.matrix_rank(np.array([(b-b.T).ravel() for b in Bs]),tol=1e-8) if Bs else 0
    return len(Bs),symd,asd
diag=[sb+sf for sb,sf in gens]
print('diag so(3): total,sym,antisym',count(diag[:3]))
print('diag so(1,3): total,sym,antisym',count(diag))
print('so3 base + fibre separately (rot only, image):',count([g[0] for g in gens[:3]]+[g[1] for g in gens[:3]]))
