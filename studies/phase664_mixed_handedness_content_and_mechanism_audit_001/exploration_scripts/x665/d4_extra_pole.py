# Sign of the extra massive pole in the 14D-covariant shift family (nu decoupled): q(E)=det'(E)*tr adj K(E) at the root of A u = B mu^2.
from d4_c1c2 import *
import time
c2s,c4s=sp.symbols('c2 c4',real=True); t=time.time()
S=Sys(1); chi=S.ex(0,PL); lam=S.tr(PR); tau=lam+chi; lp=S.tr(PL)      # nu dropped (decoupled, positive)
w1(S,-1,PR,chi); S.add(c2s,tau,eye(4),pdot(S,PR)); S.add_real(c4s,tau,pslash,tau); w1(S,-1,PL,-lp); mass832(S,4,1,chi)
Km=S.blocks()[R(1,2)].subs(k,3); n=Km.shape[0]; print("block dim",n)
det=sp.factor(gauss_det(Km)); print("det =",det)
tradj=sp.expand(sum(Km.minor_submatrix(i,i).det(method='berkowitz') for i in range(n))); tradj=sp.expand(sp.re(tradj)) if tradj.has(I) else tradj
print("tr adj computed",time.time()-t)
A=39*c2s**2-6*c2s+36*c4s+3; B=7*c2s+49*c4s+3
f=sp.Poly(A*(E**2-9)-16*B,E)
q=sp.Poly(sp.expand(sp.diff(sp.expand(det),E)*tradj),E)
rem=sp.rem(q,f); print("q mod (A(E^2-k^2)-B mu^2) =",sp.factor(rem.as_expr()))
print("A =",A,"; B =",B,"; massless tau Gram = B/25 ; extra pole real & non-tachyonic iff B/A >= 0")
