# independent residue check: Res(E0) = adj K(E0) / det'(E0) must be Hermitian PSD of rank = multiplicity (asymmetric solution, b2 != 0)
from b3_lib import *
b2v=1; muv=4; xv=2
aRv=(24*muv*xv+(4+6*b2v**2)*(xv**2))/sp.Integer(24*muv**2); print("solution: aL=-3/2, b2=1, mu=4, m=2, alpha_R =",aRv,", k=3")
S=build(-1,Matrix([1,b2v]),sp.diag(aRv,1),-1,1,-R(3,2),muv,Matrix([[xv,0]]),nextra=1)
for h,Km in S.blocks().items():
    Kk=Km.subs(k,3); n=Kk.shape[0]
    from sympy.polys.polyfuncs import interpolate
    pts=list(range(-4,n-3)); det=sp.Poly(interpolate([(p,sp.re(sp.expand(Kk.subs(E,p).det(method='bareiss')))) for p in pts],E),E)
    out=[]
    for E0,mult in sp.roots(det).items():
        adj=Kk.subs(E,E0).adjugate(); Res=(adj/det.diff(E).eval(E0)).applyfunc(sp.nsimplify)
        herm=(Res-Res.H).applyfunc(sp.simplify)==zeros(n); rk=Res.rank(); tr=sp.re(Res.trace())
        # rank-1 Hermitian with positive trace <=> PSD rank 1
        out.append((E0,'herm' if herm else 'NOT herm','rank',rk,'trace>0' if tr>0 else 'trace<=0'))
    print(" hel",h,"det =",sp.factor(det.as_expr()),"residues:",out)
K=S.reduce()
for E0 in (-3,3):
    ns=K.subs({E:E0,k:3}).nullspace(); N=Matrix.hstack(*ns)
    ext=lambda X: (X.subs({E:E0,k:3}).extract(list(range(4)),S.keep)*N).applyfunc(sp.simplify)
    Z=zeros(4,len(ns))
    print(f" massless kernel at E={E0}: dim {len(ns)}; psihat^R nonzero: {any(ext(S.hat(m_,PR))!=Z for m_ in range(4))}; Phi1 (mass-partnered) nonzero: {ext(S.tr(PR))!=Z}; Phi2 nonzero: {ext(S.ex(0,PL))!=Z}; psi^L nonzero: {any(ext(S.psi(m_,PL))!=Z for m_ in range(4))}; p.psihat^R nonzero: {ext(S.div(PR))!=Z}")
