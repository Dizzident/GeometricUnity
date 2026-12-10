# kappa != 0 probe in the (1,3) analogue: full symbol L = kappa + i sigma(xi); H = L^dag G L.
import numpy as np, sympy as s
from core import *
for sig,lab in (([1,-1,-1,-1],"(1,3) true form"),):
    cl=Cliff(sig); comps=symbol_components(cl,"E3A"); g=Gdiag(cl)
    for nm,xi in (("timelike e0",[1,0,0,0]),("spacelike e1",[0,1,0,0]),("null e0+e1",[1,1,0,0])):
        S=sigma_of(comps,xi).toarray()
        cp=s.factor(s.Matrix(S.tolist()).charpoly().as_expr())
        print(lab,nm,"charpoly sigma =",cp)
        Sm=s.Matrix(S.tolist())
        # diagonalisable? compare rank(S), rank(S^2), and for each eigen factor
        print("   rank S, S^2, S^3:",Sm.rank(),(Sm**2).rank(),(Sm**3).rank())
        w,V=np.linalg.eig(S.astype(float))
        G=np.diag(g).astype(float)
        im=[(round(x.imag,6)) for x in w if abs(x.real)<1e-8 and abs(x.imag)>1e-8]
        re=[(round(x.real,6)) for x in w if abs(x.imag)<1e-8 and abs(x.real)>1e-8]
        cx=[x for x in w if abs(x.imag)>1e-8 and abs(x.real)>1e-8]
        print("   #imag eig",len(im),sorted(set(im)),"#real nonzero",len(re),sorted(set(re)),"#complex",len(cx))
        # sign of Hermitian G on eigenspaces of i*sigma with real nonzero eigenvalue mu (sigma eig = -i mu)
        A=1j*S
        for mu in sorted(set(round((1j*x).real,6) for x in w if abs(x.real)<1e-8 and abs(x.imag)>1e-8)):
            # eigenspace by nullspace of (A-mu)
            u,sv,vh=np.linalg.svd(A-mu*np.eye(len(S)))
            ns=vh[sv<1e-8].conj().T
            # generalized: nullspace of (A-mu)^2
            u2,sv2,vh2=np.linalg.svd((A-mu*np.eye(len(S)))@(A-mu*np.eye(len(S))))
            h=ns.conj().T@G@ns
            ev=np.linalg.eigvalsh((h+h.conj().T)/2)
            print(f"   mu={mu}: geom mult {ns.shape[1]}, alg(gen, order2) {int((sv2<1e-8).sum())}, G-inertia on eigenspace (+,-,0)=({int((ev>1e-8).sum())},{int((ev<-1e-8).sum())},{int((abs(ev)<=1e-8).sum())})")
    # same with positive ad form: sigma no longer G-skew, report only spectrum type
