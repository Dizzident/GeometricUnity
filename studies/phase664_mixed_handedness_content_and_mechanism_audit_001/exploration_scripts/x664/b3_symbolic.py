# T4/T5: symbolic determinants of the helicity-1/2 blocks in reduced normal forms.
from b3_lib import *
import sys
aR_,aL_,b2,mu,x,y=sp.symbols('alpha_R alpha_L b2 mu x y',real=True)
def show(tag,S,h=R(1,2)):
    B=S.blocks(); Km=B[h]; d=sp.factor(gauss_det(Km)); 
    P=sp.Poly(sp.expand(gauss_det(Km)),E)
    print(f" {tag}: block dim {Km.shape[0]}, det degree in E = {P.degree()}\n    det = {d}")
    return Km,P
print("== T5 minimal field set (no chi): psi^R (trace lambda kept, no mass partner), psi^L gamma-traceless, mass mu on hat-hat")
for b1 in (1,0):
    S=build(-1,Matrix([b1]),Matrix([[aR_]]),-1,0,0,mu,Matrix([[0]]),nextra=0,traceL=False)
    Km,P=show(f"b_lambda={b1}",S)
    print("    hel 3/2 det:",sp.factor(gauss_det(S.blocks()[R(3,2)])))
print("== T5b minimal set, lambda' kept but with no mass term at all for traces")
S=build(-1,Matrix([1]),Matrix([[aR_]]),-1,1,aL_,mu,Matrix([[0]]),nextra=0,traceL=True); show("b=bL=1",S)
print("== T4 reduced normal form with chi: Phi=(Phi1 massive-partnered, Phi2 massless candidate), b=(1,b2), A=diag(alpha_R,1), L:(bL=1,alpha_L), masses mu (hat-hat), x+iy (lambda'-bar Phi1)")
S=build(-1,Matrix([1,b2]),sp.diag(aR_,1),-1,1,aL_,mu,Matrix([[x+I*y,0]]),nextra=1)
Km,P=show("general",S)
cs=P.all_coeffs()
print("    coefficients of E^n (n descending), factored:")
for i,c in enumerate(cs): print("      E^%d:"%(P.degree()-i),sp.factor(c))
sp.srepr
import pickle; pickle.dump((Km,P.as_expr()),open('t4.pkl','wb'))
