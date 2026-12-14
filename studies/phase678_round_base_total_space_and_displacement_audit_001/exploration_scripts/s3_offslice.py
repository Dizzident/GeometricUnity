"""x679 s3: OFF the conformal slice (Euclidean base, K = 1/r^2): fibre point g0 = diag(d_i) in a round-orthonormal frame.
Is there now a term quadratic in K (the O'Neill-type tensor of the distribution no longer vanishes)?"""
import time,sys
from sympy import QQ, symbols, factor, simplify, together, Poly, degree
import jet
t0=time.time()
N=14
eta=[1,1,1,1]
# (a) symbolic one-parameter family diag(1,1,1,q)
dom=QQ.frac_field(*symbols('K L lam q'))
K,L,lam,q=dom.gens
Ks,Ls,lams,qs=symbols('K L lam q')
res={}
for chart in (1,2):
    B=jet.build(dom,[dom(1),dom(1),dom(1),q],K,L,lam,eta,chart)
    cv=jet.curvature(B)
    Rs=sum(cv['RicUp'][A,A] for A in range(N))
    res[chart]=(Rs,[cv['RicUp'][i,i] for i in range(4)],cv)
    print('chart',chart,'done %.0fs'%(time.time()-t0));sys.stdout.flush()
print('charts agree on scalar curvature and horizontal Ricci diagonal:',res[1][0]==res[2][0] and res[1][1]==res[2][1])
Rs,hd,cv=res[1]
Rx=dom.to_sympy(Rs)
P=Poly(together(Rx*Ls).as_numer_denom()[0],Ks)
print('g0=diag(1,1,1,q): scalar curvature R =',factor(Rx))
print('  as polynomial in K: degree',P.degree())
for k_,c in enumerate(Poly(simplify(Rx),Ks).all_coeffs()[::-1]) if False else []: pass
c0=simplify(Rx.subs(Ks,0)); c1=simplify(Rx.diff(Ks).subs(Ks,0)); c2=simplify(Rx.diff(Ks,2)/2)
print('  K^0 coeff:',factor(c0)); print('  K^1 coeff:',factor(c1)); print('  K^2 coeff:',factor(c2))
print('  remainder:',simplify(Rx-c0-c1*Ks-c2*Ks**2))
print('  horizontal Ric^i_i (i=0,3):',factor(dom.to_sympy(hd[0])),' ; ',factor(dom.to_sympy(hd[3])))
offH=[(i,j) for i in range(4) for j in range(4) if i!=j and cv['RicUp'][i,j]!=0]
mix=sum(1 for i in range(4) for A in range(4,N) if cv['RicUp'][i,A]!=0)
print('  nonzero off-diagonal horizontal entries:',offH,'; nonzero mixed (H,V) entries of Ric^A_B:',mix)
# (b) one generic rational point
dom2=QQ.frac_field(*symbols('K L lam'))
K,L,lam=dom2.gens
B=jet.build(dom2,[dom2(1),dom2(2),dom2(3),dom2(5)],K,L,lam,eta,1)
cv=jet.curvature(B)
Rs=dom2.to_sympy(sum(cv['RicUp'][A,A] for A in range(N)))
print('g0=diag(1,2,3,5): R =',factor(Rs))
print('  K^2 coeff:',factor(simplify(Rs.diff(Ks,2)/2)),' K^1 coeff:',factor(simplify(Rs.diff(Ks).subs(Ks,0))),' K^0:',factor(simplify(Rs.subs(Ks,0))))
print('  mixed (H,V) nonzero entries:',sum(1 for i in range(4) for A in range(4,N) if cv['RicUp'][i,A]!=0))
