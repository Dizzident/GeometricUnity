from model import *
import numpy as np
from run6 import word
B=-(C0@g5)
def sv(S,A,E):
    M=E*S[0].astype(float)+S[3].astype(float)-1j*A.astype(float)
    return np.sort(np.linalg.svd(M,compute_uv=False))
for lab,kap,al,be in (("on locus",1,1,1),("off locus",1,1,2),("free",1,0,0)):
    S=kinetic(B,-1,kap); A=word(al,be,1)
    out=[]
    for d in (1e-2,1e-3):
        s=sv(S,A,1+d); out.append(s[:26])
    ratio=np.log10(out[0][:26]/np.maximum(out[1][:26],1e-300))
    cls=[ 'G' if out[0][i]<1e-10 else str(int(round(ratio[i]))) for i in range(26)]
    print(lab,"scaling orders of 26 smallest singular values near E=1 (G=exact zero, 1=simple root, 2=double, 0=nonzero):","".join(cls))
