import numpy as np
from core import *
cl=Cliff([1,-1,-1,-1]); comps=symbol_components(cl,"E3A"); g=Gdiag(cl); G=np.diag(g).astype(float)
S=sigma_of(comps,[0,1,0,0]).toarray().astype(float); A=1j*S
for mu in (2.0,8**0.5,4.0):
    u,sv,vh=np.linalg.svd(A-mu*np.eye(64)); ns=vh[sv<1e-8].conj().T
    h=ns.conj().T@G@ns; ev=np.linalg.eigvalsh((h+h.conj().T)/2)
    print("mu",mu,"mult",ns.shape[1],"G inertia",(int((ev>1e-8).sum()),int((ev<-1e-8).sum()),int((abs(ev)<1e-8).sum())))
