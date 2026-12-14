"""x679 s1: Ricci blocks on the conformal slice, symbolic in (s,K,L,lam); both charts; Euclidean and Lorentzian eta."""
import sys,time
from sympy import QQ, symbols, factor, simplify, Rational, together
import jet
t0=time.time()
dom=QQ.frac_field(*symbols('s K L lam'))
s,K,L,lam=dom.gens
S,KK,LL,LAM=symbols('s K L lam')
def ex(v): return factor(dom.to_sympy(v))
for label,eta in (('Euclidean base eta=(+,+,+,+)',[1,1,1,1]),('Lorentzian base eta=(+,-,-,-)',[1,-1,-1,-1])):
    res={}
    for chart in (1,2):
        B=jet.build(dom,s,K,L,lam,eta,chart)
        cv=jet.curvature(B)
        cH,c9,c1,ok=jet.blocks(dom,cv,eta)
        Rs=sum(cv['RicUp'][A,A] for A in range(jet.N))
        res[chart]=(cH,c9,c1,Rs)
        print('==',label,'chart',chart,' block-scalar on 4+1+9 with zero mixed blocks:',ok,' (%.0fs)'%(time.time()-t0))
        print('   Ric/g horizontal :',ex(cH))
        print('   Ric/g trace      :',ex(c1))
        print('   Ric/g traceless 9:',ex(c9))
        print('   scalar curvature :',ex(Rs))
        sys.stdout.flush()
    print('   charts agree:',res[1]==res[2])
    cH,c9,c1,Rs=res[1]
    flatH=1/(4*LL*(4*LAM-1)); flat9=-Rational(5,4)/LL
    C=-5*(18*LAM-5)/(2*(4*LAM-1))
    print('   cH - [1/(4L(4lam-1)) + 3K/s] =',simplify(dom.to_sympy(cH)-flatH-3*KK/S))
    print('   c1 - [1/(4L(4lam-1))]        =',simplify(dom.to_sympy(c1)-flatH))
    print('   c9 - [-5/(4L)]               =',simplify(dom.to_sympy(c9)-flat9))
    print('   R  - [12K/s + C(lam)/L]      =',simplify(dom.to_sympy(Rs)-12*KK/S-C/LL))
    print('   Einstein eigenvalues G = Ric/g - R/2:')
    for nm,c in (('H',cH),('trace',c1),('9',c9)):
        print('     G_%s ='%nm,together(simplify(dom.to_sympy(c-Rs/2))))
