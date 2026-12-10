#!/usr/bin/env python3
"""x666 item 2/3 (symbolic part): Ricci of Aff(n)/O(1,n-1) with symbolic lam, L, h. n=2 (cross-check
against the coordinate computation of s1_n2.py) and n=4."""
import sys,time
from fractions import Fraction as Fr
import sympy as sp
from sympy import QQ
import hom
lam,L,h=sp.symbols('lam L h')
K=QQ.frac_field(lam,L,h)
conv=lambda q:K.from_sympy(sp.Rational(q.numerator,q.denominator))
out=[]
def P(*a):
    s=' '.join(str(z) for z in a);print(s);out.append(s);sys.stdout.flush()
for n in (2,3,4):
    t0=time.time()
    d=hom.nomizu(n,K.from_sympy(lam),K.from_sympy(L),K.from_sympy(h),conv)
    Nm=d['Nm'];g=d['g'];Ric=d['Ric'];names=d['names']
    P('==== n =',n,' dim m =',Nm,' (%.1fs)'%(time.time()-t0))
    # metric compatibility of Lambda and R; first Bianchi
    ok=all(hom.is_so(d['Lam'][a],g) for a in range(Nm));P('Lambda(X) in so(m,<,>):',ok)
    ok=all(hom.is_so(d['R'][a,b],g) for a in range(Nm) for b in range(Nm));P('R(X,Y) in so:',ok)
    ok=True
    for a in range(Nm):
        for b in range(Nm):
            for c in range(Nm):
                for e in range(Nm):
                    if d['R'][a,b][e,c]+d['R'][b,c][e,a]+d['R'][c,a][e,b]!=0:ok=False
    P('first Bianchi:',ok)
    offd=[(names[a],names[b],Ric[a,b]) for a in range(Nm) for b in range(Nm) if a!=b and Ric[a,b]!=0]
    P('off-diagonal Ricci entries (in the orthogonal basis):',offd)
    ratios={}
    for a in range(Nm):
        r=sp.factor(K.to_sympy(Ric[a,a]/g[a]))
        ratios.setdefault(names[a][0],set()).add(r)
    for k,v in ratios.items():P('  Ric/g on block',k,':',v)
    Rs=sp.factor(K.to_sympy(sum(Ric[a,a]/g[a] for a in range(Nm))))
    P('scalar curvature:',Rs)
    c=lam/(1-n*lam)
    C652=sp.Rational(n*(n-1),4)*(sp.Rational(1,2)-c)-sp.Rational(n*(n-1)*(n+2),8)-(sp.Rational(n*(n+1),2)+c*n)/2
    P('phase652 formula C(lam) (general n) =',sp.factor(C652),'; [R - C/L] at h=1:',sp.cancel(Rs.subs(h,1)-C652/L))
    if n==4:
        P('phase652 printed n=4 form -(25-90lam)/(2(1-4lam)); difference:',sp.cancel(C652+(25-90*lam)/(2*(1-4*lam))))
    rH=list(ratios['e'])[0];rS=list(ratios['S'])[0];rI=list(ratios['I'])[0]
    eqs=[sp.numer(sp.together(rH-rS)),sp.numer(sp.together(rI-rS))]
    P('Einstein conditions: numer(rH-rS) =',sp.factor(eqs[0]),' ; numer(rI-rS) =',sp.factor(eqs[1]))
    P('  rH - rS =',sp.factor(rH-rS),' ; rI - rS =',sp.factor(rI-rS))
    P('  solve:',sp.solve(eqs,[lam,L,h],dict=True))
    P('  Einstein constant at lam=1/(n+1):',[sp.factor(r.subs(lam,sp.Rational(1,n+1))) for r in (rH,rS,rI)])
open('/tmp/claude-1000/s/072839315055/scratchpad/x666/out_s2_sym.txt','w').write('\n'.join(out)+'\n')
