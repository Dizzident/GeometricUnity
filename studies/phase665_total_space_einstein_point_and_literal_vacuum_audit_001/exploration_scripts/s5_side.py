#!/usr/bin/env python3
"""x666 side check (exploratory): at non-Einstein lambda, can T_a = x_a^b Gamma_b with x an Aff(4)-invariant
symmetric tensor (x = x_e P_e + x_0 P_0 + x_I P_I: horizontal, traceless-vertical, trace) have d_B T = 0 or at least
E3A(d_B T) = 0 ?   E3A(d_B T)_j = -(2 y^{ab}_b Gamma_ja + y^{ab}_j Gamma_ab), y_abc = (nabla_a x)_bc - (nabla_b x)_ac,
so E3A(d_B T)=0  <=>  x is a Codazzi tensor.  nabla_Z x = [Lambda(Z), x]."""
import sys
from fractions import Fraction as Fr
import numpy as np, hom
out=[]
def P(*a):
    s=' '.join(str(z) for z in a);print(s);out.append(s)
for lam in (Fr(1,5),Fr(1,2),Fr(0),Fr(13,50),Fr(1)):
    d=hom.nomizu(4,lam,Fr(1),Fr(1));N=d['Nm'];g=d['g'];names=d['names'][:N];Lam=d['Lam']
    blocks={'e':[i for i,n in enumerate(names) if n[0]=='e'],'0':[i for i,n in enumerate(names) if n[0] in 'SD'],'I':[i for i,n in enumerate(names) if n[0]=='I']}
    E=hom.Echelon();cols=[]
    vecs=[]
    for k,idx in blocks.items():
        X=np.zeros((N,N),dtype=object)
        for i in range(N):
            for j in range(N):X[i,j]=Fr(1) if (i==j and i in idx) else Fr(0)
        # Codazzi defect: C[a,b,j] = g_j*( [Lam_a,X][j,b] - [Lam_b,X][j,a] )
        D=[Lam[a].dot(X)-X.dot(Lam[a]) for a in range(N)]
        v=[g[j]*(D[a][j,b]-D[b][j,a]) for a in range(N) for b in range(a+1,N) for j in range(N)]
        vecs.append(v)
        nab=sum(1 for a in range(N) for i in range(N) for j in range(N) if D[a][i,j]!=0)
        P('lam=%s block %s: nonzero comps of nabla P = %d ; nonzero Codazzi defect comps = %d'%(lam,k,nab,sum(1 for t in v if t!=0)))
    Ech=hom.Echelon();r=sum(1 for v in vecs if Ech.add(v))
    P('   rank of Codazzi-defect map on (x_e,x_0,x_I): %d  => Codazzi invariant tensors: %d-dim (identity always)'%(r,3-r))
open('/tmp/claude-1000/s/072839315055/scratchpad/x666/out_s5_side.txt','w').write('\n'.join(out)+'\n')
