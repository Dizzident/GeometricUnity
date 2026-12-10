import numpy as np, itertools
from explicit import build
m=7; cr,an=build(m); N=128
e=[cr[k]+an[k] for k in range(m)]; f=[cr[k]-an[k] for k in range(m)]
assert all((x@x==np.eye(N)).all() for x in e) and all((x@x==-np.eye(N)).all() for x in f)
lor=[e[6],f[4],f[5],f[6]]; nor=e[:6]+f[:4]
gens=[a@b for S in (lor,nor) for a,b in itertools.combinations(S,2)]
print("generators",len(gens))
Sp=[s for s in range(N) if bin(s).count("1")%2==1]  # 7 modes: even # of unoccupied <=> odd # occupied
G=[g[np.ix_(Sp,Sp)].astype(float) for g in gens]
assert all(not g[np.ix_(Sp,[s for s in range(N) if s not in Sp])].any() for g in gens)
rng=np.random.default_rng(1)
A=sum(rng.integers(-3,4)*g for g in G); B=sum(rng.integers(-3,4)*g for g in G)
I=np.eye(64)
M=np.vstack([np.kron(I,X)-np.kron(X.T,I) for X in (A,B)])
s=np.linalg.svd(M,compute_uv=False)
print("commutant dim of so(1,3)+so(6,4) on real S+ (64):",int((s<1e-8).sum())+max(0,4096-len(s)), " next sv",sorted(s)[:4])
# full so(7,7)
allg=e+f; G2=[(a@b)[np.ix_(Sp,Sp)].astype(float) for a,b in itertools.combinations(allg,2)]
A=sum(rng.integers(-3,4)*g for g in G2); B=sum(rng.integers(-3,4)*g for g in G2)
s=np.linalg.svd(np.vstack([np.kron(I,X)-np.kron(X.T,I) for X in (A,B)]),compute_uv=False)
print("commutant dim of so(7,7) on real S+:",int((s<1e-8).sum()))
# J: 4D chirality gamma5 = product of lor (squares to -1), commutes with all gens, preserves S+?
g5=lor[0]@lor[1]@lor[2]@lor[3]; print("g5^2 = -1:",(g5@g5==-np.eye(N)).all(), " commutes:",all((g5@g==g@g5).all() for g in gens))
