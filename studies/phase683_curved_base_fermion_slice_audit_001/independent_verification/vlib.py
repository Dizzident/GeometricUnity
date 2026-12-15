# Verifier's own construction for phase683 (written from the STUDY.md definitions, not from the study's code).
import numpy as np, itertools
np.set_printoptions(linewidth=200, precision=6, suppress=True)

def m_basis():
    """14 elements of aff(4) as 5x5 matrices: 4 horizontal, 9 traceless symmetric (g-norm +1), trace (norm -1)."""
    B=[]
    for i in range(4):
        M=np.zeros((5,5)); M[i,4]=1; B.append(M)
    def emb(X):
        M=np.zeros((5,5)); M[:4,:4]=X; return M
    for i in range(4):
        for j in range(i+1,4):
            X=np.zeros((4,4)); X[i,j]=X[j,i]=1/(2*np.sqrt(2)); B.append(emb(X))
    B.append(emb(np.diag([1,-1,0,0])/(2*np.sqrt(2))))
    B.append(emb(np.diag([1,1,-2,0])/(2*np.sqrt(6))))
    B.append(emb(np.diag([1,1,1,-3])/(2*np.sqrt(12))))
    B.append(emb(np.eye(4)/4))
    return B

def gform(A,B):
    X=A[:4,:4]; Y=B[:4,:4]
    Xs=(X+X.T)/2; Ys=(Y+Y.T)/2
    return A[:4,4]@B[:4,4] + 4*(np.trace(Xs@Ys)-0.5*np.trace(Xs)*np.trace(Ys))

def mproj(A):
    M=np.zeros((5,5)); X=A[:4,:4]; M[:4,:4]=(X+X.T)/2; M[:4,4]=A[:4,4]; return M
def hproj(A):
    M=np.zeros((5,5)); X=A[:4,:4]; M[:4,:4]=(X-X.T)/2; return M
def br(A,B): return A@B-B@A

class Geo:
    def __init__(self, og=+1):
        """og = overall sign of the total metric (og=-1: metric -g)."""
        self.E=m_basis(); E=self.E; n=14
        self.eta=og*np.array([gform(E[a],E[a]) for a in range(n)])
        G=np.array([[gform(E[a],E[b]) for b in range(n)] for a in range(n)])
        assert np.allclose(G,np.diag(np.diag(G)))
        self.G0=np.diag(G).copy()   # +1 x13, -1 (independent of og)
        def comp(A):  # components of m-part in basis E
            return np.array([gform(A,E[c])/self.G0[c] for c in range(n)])
        self.comp=comp
        c=np.zeros((n,n,n))  # [E_a,E_b]_m = c[a,b,k] E_k
        for a in range(n):
            for b in range(n):
                c[a,b]=comp(mproj(br(E[a],E[b])))
        self.c=c
        # Koszul, lowered with G0 (overall sign cancels in Lam^c_b)
        Lam=np.zeros((n,n,n))  # Lam[a][c,b] : nabla_a E_b = Lam[a][c,b] E_c
        for a in range(n):
            for b in range(n):
                for d in range(n):
                    v=0.5*(c[a,b,d]*self.G0[d]-c[a,d,b]*self.G0[b]-c[b,d,a]*self.G0[a])
                    Lam[a][d,b]=v/self.G0[d]
        self.Lam=Lam
        # isotropy so(4)
        self.h=[]; self.hidx=[]
        for i in range(4):
            for j in range(i+1,4):
                M=np.zeros((5,5)); M[i,j]=1; M[j,i]=-1; self.h.append(M); self.hidx.append((i,j))
        self.adh=[np.array([comp(br(H,E[b])) for b in range(n)]).T for H in self.h]  # [c,b]

def gammas(eta, cs):
    """gamma_a gamma_b + gamma_b gamma_a = 2 cs eta_ab, 128x128 complex."""
    sx=np.array([[0,1],[1,0]],dtype=complex); sy=np.array([[0,-1j],[1j,0]]); sz=np.diag([1.0+0j,-1]); I2=np.eye(2)
    Gs=[]
    for k in range(7):
        for s in (sx,sy):
            M=np.array([[1.0+0j]])
            for q in range(7):
                M=np.kron(M, sz if q<k else (s if q==k else I2))
            Gs.append(M)
    g=[]
    for a in range(14):
        v=cs*eta[a]
        g.append(Gs[a]*(1 if v>0 else 1j))
    return g

class Op:
    def __init__(self, geo, cs=+1, epsC=+1, legs=None):
        self.geo=geo; self.cs=cs; self.epsC=epsC
        eta=geo.eta; n=14
        self.g=gammas(eta,cs); g=self.g
        for a in range(n):
            for b in range(n):
                ac=g[a]@g[b]+g[b]@g[a]
                assert np.allclose(ac, 2*cs*eta[a]*np.eye(128)*(a==b))
        self.gu=[cs*eta[a]*g[a] for a in range(n)]      # gamma^a of phase673
        self.gr=[eta[a]*g[a] for a in range(n)]         # pure index raise
        self.I=np.eye(128)
    def spin(self, w):
        """w[c,b] = w^c_b, antisymmetric after lowering. [spin(w), gamma_d] = gamma_c w^c_d."""
        eta=self.geo.eta; S=np.zeros((128,128),dtype=complex)
        for c in range(14):
            for b in range(14):
                if c!=b and abs(w[c,b])>1e-14:
                    S+= (self.cs/4.0)*eta[c]*w[c,b]*(self.gr[c]@self.gr[b])
        return S
    def rho(self, w):
        S=self.spin(w); R=np.zeros((1920,1920),dtype=complex)
        for b in range(14):
            R[b*128:(b+1)*128, b*128:(b+1)*128]+=S
            for c in range(14):
                if abs(w[c,b])>1e-14:
                    R[b*128:(b+1)*128, c*128:(c+1)*128]+= -w[c,b]*self.I
        R[1792:,1792:]=S
        return R
    def tri(self,j,a,b):
        return self.g[j]@self.gu[a]@self.gu[b]
    def symbol(self,a):
        S=np.zeros((1920,1920),dtype=complex); eta=self.geo.eta
        for j in range(14):
            if j==a: continue
            for b in range(14):
                if b==a or b==j: continue
                S[j*128:(j+1)*128, b*128:(b+1)*128]=self.tri(j,a,b)
        S[a*128:(a+1)*128,1792:]=self.I
        S[1792:,a*128:(a+1)*128]=eta[a]*self.I
        return S
    def link(self,t):
        M=np.zeros((1920,1920),dtype=complex); eta=self.geo.eta
        for j in range(14):
            for b in range(14):
                if b==j: continue
                acc=np.zeros((128,128),dtype=complex)
                for a in range(14):
                    if a==j or a==b or t[a]==0: continue
                    acc+=t[a]*self.tri(j,a,b)@self.g[a]
                M[j*128:(j+1)*128, b*128:(b+1)*128]=acc
            M[j*128:(j+1)*128,1792:]=t[j]*self.g[j]
            M[1792:,j*128:(j+1)*128]=-self.epsC*eta[j]*t[j]*self.g[j]
        return M

def so5_spinor():
    sx=np.array([[0,1],[1,0]],dtype=complex); sy=np.array([[0,-1j],[1j,0]]); sz=np.diag([1.0+0j,-1]); I2=np.eye(2)
    G=[np.kron(sx,I2),np.kron(sy,I2),np.kron(sz,sx),np.kron(sz,sy),np.kron(sz,sz)]
    L={}
    for a in range(5):
        for b in range(5):
            if a!=b: L[(a,b)]=0.5*G[a]@G[b]
    return G,L
