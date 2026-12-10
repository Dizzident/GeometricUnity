from model import *
import numpy as np
from collections import Counter
J=L2(1,2)/2.; K=L2(0,3)/2.; Q=L2(4,5)/2.; Pm=Pg.astype(float)
rng=np.random.default_rng(1)
Mx=0.37*J+0.61*K*1j+0.83*Q+0.11j*Pm      # J,Q antihermitian-ish (imag eig), K real eig
w,v=np.linalg.eig(Mx)
vi=np.linalg.inv(v)
def ev(A): return np.diag(vi@A@v)
j=np.round((ev(J)/1j).real*2).astype(int); k=np.round(ev(K).real*2).astype(int); q=np.round((ev(Q)/1j).real*2).astype(int); p=np.round(ev(Pm).real).astype(int)
cnt=Counter(zip(p,q,j,k))
for half in (1,-1):
    print("half P=%+d  (A={nu Om=+1, zeta Om=-1} if +)"%half)
    for qq in sorted(set(q)):
        N=lambda jj,kk: cnt.get((half,qq,jj,kk),0)
        n1h=N(3,1); nh1=N(3,-1)          # (1,1/2) and (1/2,1) [labels conventional]
        a=N(1,1)-nh1; b=N(1,-1)-n1h
        print("   q=%+d/2 : (1/2,0) x%d   (0,1/2) x%d   (1,1/2) x%d   (1/2,1) x%d"%(qq,a,b,n1h,nh1))
