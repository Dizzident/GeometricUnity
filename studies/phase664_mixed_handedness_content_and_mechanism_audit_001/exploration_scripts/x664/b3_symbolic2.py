# T5 (redo after removing absent combinations) and the degenerate strata of the normal form; B4; independent residue check.
from b3_lib import *
aR_,aL_,b2,mu,x,y=sp.symbols('alpha_R alpha_L b2 mu x y',real=True)
def show(tag,S,h=R(1,2)):
    B=S.blocks(); Km=B[h]; dd=sp.expand(gauss_det(Km)); P=sp.Poly(dd,E) if dd!=0 else None
    print(f" {tag}: block dim {Km.shape[0]}, absent removed {getattr(S,'absent',0)}, det degree in E = {P.degree() if P else 'SINGULAR'}\n    det = {sp.factor(dd)}")
    return Km
print("== T5 minimal field set (no chi, no chi'): psi^R with base trace lambda=tau kept and NO mass partner; psi^L gamma-traceless; mass mu on hat-hat; nu decoupled")
for b1 in (1,0):
    S=build(-1,Matrix([b1]),Matrix([[aR_]]),-1,0,0,mu,Matrix([[0]]),nextra=0,traceL=False); Km=show(f"b_lambda={b1}",S)
print("   members: health at sample points (b_lambda=1)")
for av in (-R(3,2),-1,R(1,2),2,-3):
    S=build(-1,Matrix([1]),Matrix([[av]]),-1,0,0,4,Matrix([[0]]),nextra=0,traceL=False); c=content(S)
    print(f"    alpha_R={av}: healthy={c['healthy']} regular={c['regular']} massive={c['massive']} massless={c['massless']} other={c['other']}; hel1/2:",[d[3] for d in c['desc'] if d[0]=='1/2'])
S=build(-1,Matrix([0]),Matrix([[1]]),-1,0,0,4,Matrix([[0]]),nextra=0,traceL=False); c=content(S)
print(f"    b_lambda=0, alpha=1: healthy={c['healthy']} massive={c['massive']} massless={c['massless']} other={c['other']}; hel1/2:",[d[3] for d in c['desc'] if d[0]=='1/2'])
print("== T5b minimal set, lambda' kept, no mass term for either trace")
S=build(-1,Matrix([1]),Matrix([[aR_]]),-1,1,aL_,mu,Matrix([[0]]),nextra=0,traceL=True); show("b=bL=1",S)
print("== T5c minimal set, lambda' kept and paired with lambda (general Dirac vector-spinor = B4 family): masses mu, x+iy")
S=build(-1,Matrix([1]),Matrix([[aR_]]),-1,1,aL_,mu,Matrix([[x+I*y]]),nextra=0); show("b=bL=1",S)
print("== T4 strata of the normal form with one massless candidate Phi2")
for (bR,bL,a2,tag) in ((0,1,1,"b_R=0"),(1,0,1,"b_L=0"),(0,0,1,"b_R=b_L=0"),(1,1,0,"alpha2=0 (Phi2 has no kinetic term)"),(1,1,-1,"alpha2=-1")):
    S=build(-1,Matrix([bR,b2]),sp.diag(aR_,a2),-1,bL,aL_,mu,Matrix([[x+I*y,0]]),nextra=1); show(tag,S)
print("== independent residue check (inverse of the pencil) at an asymmetric solution with b2 != 0:  aL=-3/2, b2=1, mu=4, m=2, k=3")
b2v=1; muv=4; xv=2; yv=0
aRv=(24*muv*xv+(4+6*b2v**2)*(xv**2+yv**2))/sp.Integer(24*muv**2)
S=build(-1,Matrix([1,b2v]),sp.diag(aRv,1),-1,1,-R(3,2),muv,Matrix([[xv+I*yv,0]]),nextra=1)
print("   alpha_R =",aRv)
for h,Km in S.blocks().items():
    Kk=Km.subs(k,3); n=Kk.shape[0]
    dd=sp.factor(gauss_det(Kk)); inv=(Kk.adjugate()/Kk.det(method='berkowitz')).applyfunc(sp.cancel)
    roots=sp.roots(sp.Poly(sp.numer(sp.together(dd)),E))
    out=[]
    for E0 in roots:
        Res=((E-E0)*inv).applyfunc(sp.cancel).subs(E,E0)
        Res=(Res+Res.H)/2; ev=[sp.nsimplify(e) for e in Res.eigenvals(multiple=True)] if n<=3 else None
        rk=Res.rank(); tr=sp.simplify(Res.trace())
        # PSD rank-1 <=> rank 1 and trace>0
        out.append((E0,rk,'PSD' if (rk==roots[E0] and tr>0 and all(sp.re(sp.simplify(Res[i,i]))>=0 for i in range(n))) else 'NOT PSD'))
    print(f"   hel {h}: det={dd}; residues (root, rank, sign): {out}")
# kernel of the massless mode at that solution: which fields does it involve?
K=S.reduce()
ns=K.subs({E:-3,k:3}).nullspace()+K.subs({E:3,k:3}).nullspace(); N=Matrix.hstack(*ns)
ext=lambda X: (X.subs({E:3,k:3}).extract(list(range(4)),S.keep)*N).applyfunc(sp.simplify)
print("   massless kernel dim",len(ns),"; psihat^R nonzero on it:",any(ext(S.hat(m_,PR))!=zeros(4,len(ns)) for m_ in range(4)),"; Phi1(lambda) nonzero:",ext(S.tr(PR))!=zeros(4,len(ns)),"; Phi2 nonzero:",ext(S.ex(0,PL))!=zeros(4,len(ns)),"; psi^L nonzero:",any(ext(S.psi(m_,PL))!=zeros(4,len(ns)) for m_ in range(4)))
