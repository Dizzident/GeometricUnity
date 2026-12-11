# Own Cl(7,7): real 128x128 integer matrices, {g_a,g_b} = 2*cs*eta_ab.  cs=+1 default.
import numpy as np
ETA=np.array([1,-1,-1,-1,-1,-1,-1,1,1,1,1,1,1,-1])   # frame e0..e3,S01,S02,S03,S12,S13,S23,D0,D1,D2,I (orthonormalised)
H5=[0,1,2,3,13]; F9=[4,5,6,7,8,9,10,11,12]
X=np.array([[0,1],[1,0]]); Z=np.array([[1,0],[0,-1]]); J=np.array([[0,1],[-1,0]]); I2=np.eye(2,dtype=int)
def kron(*ms):
    r=np.array([[1]])
    for m in ms: r=np.kron(r,m)
    return r
def gens(cs=1, eta=ETA):
    # 7 commuting-slot pairs: slot k gives a square +1 (X) and a square -1 (J) generator
    pos=[kron(*([Z]*k+[X]+[I2]*(6-k))) for k in range(7)]
    neg=[kron(*([Z]*k+[J]+[I2]*(6-k))) for k in range(7)]
    g=[]; ip=0; ineg=0
    for a in range(14):
        if cs*eta[a]>0: g.append(pos[ip].astype(np.int64)); ip+=1
        else: g.append(neg[ineg].astype(np.int64)); ineg+=1
    for a in range(14):
        for b in range(14):
            ac=g[a]@g[b]+g[b]@g[a]
            assert (ac==(2*cs*eta[a] if a==b else 0)*np.eye(128,dtype=np.int64)).all()
    Om=np.eye(128,dtype=np.int64)
    for a in range(14): Om=Om@g[a]
    return g,Om
def build(g, Xs, nuZ, eta=ETA, cnorm=1, cs=1):
    """15x15 block operator: E_j = cnorm * sum_{a!=j,b; b!=j} g_j g^a g^b X_a zeta_b + X_j nu ; E_nu = sum_b nuZ_b zeta_b.
    g^a = (cs*eta_a) g_a (inverse of g_a).  Xs: list of 14 128x128 (lower-index components)."""
    n=128; A=np.zeros((15*n,15*n),dtype=np.int64)
    up=[cs*eta[a]*g[a] for a in range(14)]
    for j in range(14):
        for b in range(14):
            if b==j: continue
            acc=np.zeros((n,n),dtype=np.int64)
            for a in range(14):
                if a==j or a==b: continue
                acc+=g[j]@up[a]@up[b]@Xs[a]
            A[j*n:(j+1)*n, b*n:(b+1)*n]=cnorm*acc
        A[j*n:(j+1)*n,14*n:]=Xs[j]
        A[14*n:,j*n:(j+1)*n]=nuZ[j]
    return A
def sigma(g,P,eta=ETA,cnorm=1,cs=1):
    Id=np.eye(128,dtype=np.int64)
    return build(g,[int(P[a])*Id for a in range(14)],[int(eta[a]*P[a])*Id for a in range(14)],eta,cnorm,cs)
def Mop(g,T,epsC,eta=ETA,cnorm=1,cs=1):
    return build(g,T,[-epsC*int(eta[a])*T[a] for a in range(14)],eta,cnorm,cs)
def T_chiral(g,Om,tau,s):
    Id=np.eye(128,dtype=np.int64)
    return [int(tau[a])*(Id+s*Om)@g[a] for a in range(14)]
def T_plain(g,tau):
    return [int(tau[a])*g[a] for a in range(14)]
TAU=np.array([21,21,21,21,15,15,15,15,15,15,15,15,15,21])
