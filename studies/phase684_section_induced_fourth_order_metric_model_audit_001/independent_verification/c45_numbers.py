#!/usr/bin/env python3
"""C4/C5 [exact]. Inputs: C1 block structure (verified in c1_total_space.py) and the C3 formulas
(verified in c3_second_variation.py). L set to 1 (everything scales as 1/L)."""
import sympy as sp
lam=sp.Symbol('lam'); W=1/(4*lam-1)
al=1; be=sp.Rational(5,2)
ga=sp.together(W/2+5*(5*W-45)/4)                    # coefficient of R  (times 1/L)
de=sp.together((5*W**2+225)/16+sp.Rational(5,2)*((5*W-45)/4)**2)   # constant (times 1/L^2)
cw=sp.Rational(al,2); c2=be+sp.Rational(al,3)
K=sp.factor(-de/(6*ga)); gaeff=sp.factor(ga+24*c2*K)
M2=sp.factor(2*K-gaeff/(2*cw)); m0=sp.factor(ga/(6*c2))
print('gamma L =',sp.factor(ga),' delta L^2 =',sp.factor(de))
print('K L =',K); print('M^2 L =',M2); print('m0^2 L =',m0); print('gamma_eff L =',gaeff)
cK=5*(235*lam**2-130*lam+18)/(12*(4*lam-1)*(25*lam-7))
cM=-(1675*lam**2-850*lam+108)/(2*(4*lam-1)*(25*lam-7))
cm=-9*(25*lam-7)/(17*(4*lam-1))
print('C5 claims: K',sp.simplify(K-cK)==0,' M2',sp.simplify(M2-cM)==0,' m0',sp.simplify(m0-cm)==0)
h=sp.Rational(1,2)
print('lam=1/2: K L',K.subs(lam,h),' M2 L',M2.subs(lam,h),' m0^2 L',m0.subs(lam,h),' ratio',(m0/M2).subs(lam,h),
      ' gamma_eff L',gaeff.subs(lam,h),' gamma_eff-4cwK',(gaeff-4*cw*K).subs(lam,h))
wTT=sp.factor(gaeff-4*cw*K)   # massless spin-two weight ~ this (= -2 cw M^2); scalar weight ~ gaeff
print('massless spin-two weight factor (gaeff-4cwK) L =',wTT,'  check = -2cw M2:',sp.simplify(wTT+2*cw*M2)==0)
print('discriminants: 235l^2-130l+18:',sp.discriminant(235*lam**2-130*lam+18,lam),' 1675l^2-850l+108:',sp.discriminant(1675*lam**2-850*lam+108,lam))
print('discriminant of gamma_eff numerator 3100l^2-1600l+207:',sp.discriminant(3100*lam**2-1600*lam+207,lam),' (all three negative: K, M^2, gamma_eff never vanish for real lam)')
print('\nsign table for L>0 (as formal quantities of the metric g that appears as +g(dx,dx); L<0 flips K, M^2, m0^2, gaeff, wTT together)')
print(' lam      K L        M^2 L      m0^2 L     gaeff L    wTT L   | M2/K  (window 0<M2/K<2 matters only if K>0 Lorentzian)')
for l in ['-1','0','1/5','6/25','0.251','0.2542','0.26','0.2532','4/15','0.275','0.279','0.2805','2/7','0.3','1/2','1','5']:
    l=sp.Rational(l); v=[e.subs(lam,l) for e in (K,M2,m0,gaeff,wTT)]
    print(' %-7s'%l,' '.join('%+10.4f'%float(x) for x in v),' | %+8.4f'%float(v[1]/v[0]))
