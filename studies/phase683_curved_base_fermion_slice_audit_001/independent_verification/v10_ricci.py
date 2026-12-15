# Slice Ricci from the bracket formula with the constant-curvature base bracket [B_i,B_j] = -u (E_ij - E_ji)* (isotropy part).
import numpy as np
from vlib import *
geo=Geo(+1); n=14; E=geo.E; Lam=geo.Lam
def adhmat(H): return np.array([geo.comp(br(H,E[b])) for b in range(n)]).T
for u in [0.0,1.0,0.37,-0.8]:
    Ric=np.zeros((n,n)); bianchi=0
    Rop={}
    for a in range(n):
        for b in range(n):
            hpart=hproj(br(E[a],E[b]))
            if a<4 and b<4 and a!=b:
                M=np.zeros((5,5)); M[a,b]=1; M[b,a]=-1; hpart=hpart-u*M
            Rop[(a,b)]=Lam[a]@Lam[b]-Lam[b]@Lam[a]-sum(geo.c[a,b,k]*Lam[k] for k in range(n))-adhmat(hpart)
            for d in range(n): Ric[b,d]+=Rop[(a,b)][a,d]
    for a in range(n):
        for b in range(n):
            for c in range(n):
                bianchi=max(bianchi,abs(Rop[(a,b)][:,c]+Rop[(b,c)][:,a]+Rop[(c,a)][:,b]).max())
    dg=np.diag(Ric)/geo.G0
    print(f"u={u}: Ric/g horizontal {dg[0]:.4f} (expect {0.25+3*u:.4f}), nine {dg[4]:.4f}, trace {dg[13]:.4f}; offdiag {abs(Ric-np.diag(np.diag(Ric))).max():.1e}; Ric symmetric defect {abs(Ric-Ric.T).max():.1e}; first-Bianchi defect of the bracket formula {bianchi:.3f}")
