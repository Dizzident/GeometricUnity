"""x679 s4: Laplace-Beltrami operator of g_tot at fibre points over the pole of S^4 (chart 2 = embedding coordinates,
round metric gimel = delta + K x x^T + O(x^4)), applied to test functions psi = Y(x) * phi(x,g), exact 2-jets.
Compared with the hand reduction
   Lap(Y phi) = phi * f^{ab} nabla_a nabla_b Y  +  (Y/L) * [Lap_F phi + <grad log sqrt(det f), grad phi>]     (phi invariant)
Also: conjectured closed form of the scalar curvature off the slice."""
import sys
from fractions import Fraction as Fr
from sympy import QQ, symbols, simplify, factor
import jet
N=14;n=4;pairs=jet.pairs
dom=QQ.frac_field(*symbols('K L lam'))
K,L,lam=dom.gens
Ks,Ls,lams=symbols('K L lam')
w=1-4*lam
def lap(B,cv,psi):
    v,g1,g2=jet.jets(B['Rg'],B['gens'],psi)
    gi=cv['gi'];Gu=cv['Gu']
    t=dom.zero
    for A in range(N):
        for Bq in range(N):
            if gi[A,Bq]==0: continue
            t+=gi[A,Bq]*(g2[A][Bq]-sum(Gu[C,A,Bq]*g1[C] for C in range(N)))
    return t,v
def det4(M,trunc,zero):
    import itertools
    tot=zero
    for p in itertools.permutations(range(4)):
        sg=1
        for i in range(4):
            for j in range(i+1,4):
                if p[i]>p[j]: sg=-sg
        t=M[0][p[0]]
        for i in range(1,4): t=trunc(t*M[i][p[i]])
        tot=tot+sg*t
    return tot
allok=True
for d in ([2,2,2,2],[Fr(3,5)]*4,[1,2,3,5],[2,1,7,Fr(1,3)]):
    dd=[dom(Fr(x).numerator)/dom(Fr(x).denominator) for x in d]
    B=jet.build(dom,dd,K,L,lam,[1,1,1,1],2)
    cv=jet.curvature(B)
    Rg=B['Rg'];X=B['X'];trunc=B['trunc'];g=B['g'];one=Rg(1);zero=Rg(0)
    x2=sum((xx*xx for xx in X),zero)
    detg=det4(g,trunc,zero)
    D=trunc(detg*(one-K*x2))                       # det g / det gimel
    trg=trunc(sum((g[i][i] for i in range(4)),zero)-K*sum((X[i]*X[j]*g[i][j] for i in range(4) for j in range(4)),zero))  # tr(gimel^-1 g)
    Y5=one-K*x2/2                                   # sqrt(K)*X^5 : ell = 1 harmonic, value 1 at the pole
    Y1=X[1]                                         # ell = 1 harmonic vanishing at the pole
    Y2=X[0]*X[0]-X[1]*X[1]                          # ell = 2 harmonic vanishing at the pole
    trinv=sum((1/x for x in dd),dom.zero)
    D0=dd[0]*dd[1]*dd[2]*dd[3]
    conf=all(x==dd[0] for x in dd)
    print('fibre point diag',d,' conformal:',conf)
    # scalar curvature formula
    Rs=sum(cv['RicUp'][A,A] for A in range(N))
    C=-5*(18*lam-5)/(2*(4*lam-1))
    conj=C/L+3*K*trinv-L*K*K*(4*sum((1/(x*x) for x in dd),dom.zero)-trinv*trinv)
    ok=(Rs==conj);allok&=ok
    print('   R == C/L + 3K tr(f^-1) - L K^2 (4 tr f^-2 - (tr f^-1)^2):',ok)
    tests=[]
    # phi = D^p
    for p in (1,2):
        phi=D if p==1 else trunc(D*D)
        fib=dom(4*p*p+2*p)/w*D0**p/L
        tests.append(('1 * D^%d'%p,phi,fib))
        tests.append(('Y5 * D^%d'%p,trunc(Y5*phi),fib-K*trinv*D0**p))
        tests.append(('x1 * D^%d'%p,trunc(Y1*phi),dom.zero))
    if conf:
        s=dd[0]
        tests.append(('1 * tr(gimel^-1 g)',trg,s*(9+3/w)/L))
        tests.append(('Y5 * tr(gimel^-1 g)',trunc(Y5*trg),s*(9+3/w)/L-K*trinv*4*s))
    for nm,psi,exp in tests:
        val,v0=lap(B,cv,psi)
        ok=(val==exp);allok&=ok
        print('   Lap(%s) = %s   expected %s   %s'%(nm,factor(dom.to_sympy(val)),factor(dom.to_sympy(exp)),ok))
    val,v0=lap(B,cv,trunc(Y2*D))
    exp=2*(1/dd[0]-1/dd[1])*D0
    print('   ell=2: Lap((x0^2-x1^2) D) at the pole =',factor(dom.to_sympy(val)),' expected 2(1/d0-1/d1) D0 =',factor(dom.to_sympy(exp)),val==exp,
          '; the function itself vanishes there:',v0==0)
    allok&=(val==exp)
print('ALL OK:',allok)
