#!/usr/bin/env python3
"""C3 check [exact, symbolic]. Second variation of S = int sqrt|g| (al Ric^2 + be R^2 + ga R + de)
derived directly from the Lagrangian density on explicit perturbations of an explicit constant-curvature
metric; no literature field equations used.
Background: g = sg dt^2 + e^{2Ht}(s1 dx^2 + s2 dy^2 + s3 dz^2); Ric = 3K g with K = -sg H^2 (checked).
Tensor perturbation: + 2 eps e^{2Ht} f(t) cos(k z) dx dy.   Conformal perturbation: g -> exp(2 eps phi(t,z)) g.
box := g^{ab} nabla_a nabla_b for the signature in use."""
import sys, sympy as sp
t,x,y,z,eps,H=sp.symbols('t x y z epsilon H',real=True)
k=sp.symbols('k',positive=True)
al,be,ga=sp.symbols('alpha beta gamma')
X=[t,x,y,z]

def curv(g):
    gi=g.inv()
    Gam=[[[sum(gi[a,d]*(sp.diff(g[d,b],X[c])+sp.diff(g[d,c],X[b])-sp.diff(g[b,c],X[d])) for d in range(4))/2
           for c in range(4)] for b in range(4)] for a in range(4)]
    Ric=sp.zeros(4,4)
    for b in range(4):
        for d in range(b,4):
            e=0
            for a in range(4):
                e+=sp.diff(Gam[a][b][d],X[a])-sp.diff(Gam[a][b][a],X[d])
                for c in range(4):
                    e+=Gam[a][a][c]*Gam[c][b][d]-Gam[a][d][c]*Gam[c][b][a]
            Ric[b,d]=Ric[d,b]=e
    return gi,Gam,Ric

def density(g,de,sgn_det):
    gi,Gam,Ric=curv(g)
    M=gi*Ric
    R=M.trace(); Ric2=(M*M).trace()
    vol=sp.exp(3*H*t)*sp.sqrt(sp.simplify(sgn_det*g.det()*sp.exp(-6*H*t)))
    return vol,al*Ric2+be*R**2+ga*R+de

def order2(expr):
    return sp.diff(expr,eps,2).subs(eps,0)/2

def case(sg,s,label):
    s1,s2,s3=s
    a=sp.exp(H*t)
    g0=sp.diag(sg,s1*a**2,s2*a**2,s3*a**2)
    gi0,Gam0,Ric0=curv(g0)
    K=-sg*H**2
    assert sp.simplify(Ric0-3*K*g0)==sp.zeros(4,4)
    de=-6*ga*K
    sgn=sg*s1*s2*s3
    print('==',label,'sg',sg,'s',s,' K = -sg H^2 =',K)
    # ---------- tensor
    f=sp.Function('f')(t)
    h=sp.zeros(4,4); h[1,2]=h[2,1]=a**2*f*sp.cos(k*z)
    # check TT and box h - 2K h = a^2 box_scalar(f cos)
    def cov_d(T):  # T_{ab} -> nabla_c T_ab as [c][a][b]
        return [[[sp.diff(T[a_,b_],X[c])-sum(Gam0[d][c][a_]*T[d,b_]+Gam0[d][c][b_]*T[a_,d] for d in range(4))
                  for b_ in range(4)] for a_ in range(4)] for c in range(4)]
    D=cov_d(h)
    div=[sp.simplify(sum(gi0[c,a_]*D[c][a_][b_] for c in range(4) for a_ in range(4))) for b_ in range(4)]
    assert div==[0,0,0,0] and sp.simplify((gi0*h).trace())==0
    # second covariant derivative contracted
    def box_h():
        out=sp.zeros(4,4)
        for a_ in range(4):
            for b_ in range(4):
                e=0
                for c in range(4):
                    for d in range(4):
                        if gi0[c,d]==0: continue
                        e+=gi0[c,d]*(sp.diff(D[d][a_][b_],X[c])-sum(Gam0[m][c][d]*D[m][a_][b_]+Gam0[m][c][a_]*D[d][m][b_]+Gam0[m][c][b_]*D[d][a_][m] for m in range(4)))
                out[a_,b_]=sp.simplify(e)
        return out
    def box_s(u): return sum(gi0[c,c]*(sp.diff(u,X[c],2)-sum(Gam0[m][c][c]*sp.diff(u,X[m]) for m in range(4))) for c in range(4))
    bh=box_h()
    u=f*sp.cos(k*z)
    target=sp.zeros(4,4); target[1,2]=target[2,1]=a**2*box_s(u)
    assert sp.simplify(bh-2*K*h-target)==sp.zeros(4,4)
    print('   [exact] h TT; (box h - 2K h)_xy = a^2 box_scalar(f cos kz), other components 0')
    vol,Lg=density(g0+eps*h,de,sgn)
    L2=order2(vol*Lg)
    L2=sp.simplify(sp.integrate(sp.expand(L2),(z,0,2*sp.pi/k))*k/(2*sp.pi))
    f1,f2=sp.diff(f,t),sp.diff(f,t,2)
    F0,F1,F2=sp.symbols('F0 F1 F2')
    L2s=L2.subs(f2,F2).subs(f1,F1).subs(f,F0)
    back=lambda e:e.subs({F0:f,F1:f1,F2:f2})
    EL=back(sp.diff(L2s,F0))-sp.diff(back(sp.diff(L2s,F1)),t)+sp.diff(back(sp.diff(L2s,F2)),t,2)
    EL=sp.simplify(EL)
    # target: c * a^3 * B(B - M2) f, B = scalar box on the mode
    B=lambda w: sg*(sp.diff(w,t,2)+3*H*sp.diff(w,t))-s3*k**2*w/a**2
    assert sp.simplify(box_s(u)-B(f)*sp.cos(k*z))==0
    c,M2=sp.symbols('c M2')
    res=sp.expand(sp.simplify((EL-c*a**3*B(B(f)-M2*f))/a**3))
    # solve c from f'''' coefficient, M2 from f'' coefficient
    csol=sp.solve(res.coeff(sp.diff(f,t,4)),c)[0]
    res2=sp.expand(res.subs(c,csol))
    M2sol=sp.solve(sp.simplify(res2.coeff(sp.diff(f,t,2))),M2)[0]
    rem=sp.simplify(res2.subs(M2,M2sol))
    cw=al/2; c2=be+al/3; gaeff=ga+24*c2*K
    print('   EL_f = c a^3 B(B - M^2) f  remainder:',rem)
    print('   c =',sp.factor(csol),'   c/(cw*sgn-normalised) =',sp.simplify(csol/cw))
    print('   M^2 =',sp.factor(M2sol),'  claim 2K - gaeff/(2cw):',sp.simplify(M2sol-(2*K-gaeff/(2*cw)))==0)
    print('   massless-factor coefficient -c M^2 =',sp.factor(sp.simplify(-csol*M2sol)),
          ' ; equals (c/(2cw))*(gaeff-4cwK):',sp.simplify(-csol*M2sol-(csol/(2*cw))*(gaeff-4*cw*K))==0)
    # pure Einstein reference: al=be=0
    ELe=sp.simplify(EL.subs({al:0,be:0}))
    cE=sp.simplify(ELe/(a**3*B(f)))
    print('   Einstein-only (al=be=0): EL_f = cE a^3 B f, cE =',cE,' -> ratio (-c M^2)/cE * ga =',sp.factor(sp.simplify(-csol*M2sol/cE*ga)))
    # ---------- conformal
    ph=sp.Function('phi')(t,z)
    vol,Lg=density(sp.exp(2*eps*ph)*g0,de,sgn)
    L2=sp.expand(sp.simplify(order2(vol*Lg)))
    L1=sp.simplify(sp.diff(vol*Lg,eps).subs(eps,0))
    # Euler-Lagrange in (t,z), up to second derivatives
    ders={(0,0):ph,(1,0):sp.diff(ph,t),(0,1):sp.diff(ph,z),(2,0):sp.diff(ph,t,2),(1,1):sp.diff(ph,t,z),(0,2):sp.diff(ph,z,2)}
    syms={kk:sp.Symbol('P%d%d'%kk) for kk in ders}
    L2s=L2
    for kk in [(2,0),(1,1),(0,2),(1,0),(0,1),(0,0)]: L2s=L2s.subs(ders[kk],syms[kk])
    assert not L2s.has(sp.Derivative), 'higher derivatives present'
    bk=lambda e:e.subs({syms[kk]:ders[kk] for kk in ders})
    EL=0
    for (i,j),sy in syms.items():
        term=bk(sp.diff(L2s,sy))
        if i: term=sp.diff(term,t,i)
        if j: term=sp.diff(term,z,j)
        EL+=(-1)**(i+j)*term
    EL=sp.simplify(EL)
    Bs=lambda w: sg*(sp.diff(w,t,2)+3*H*sp.diff(w,t))+s3*sp.diff(w,z,2)/a**2
    N=sp.Symbol('N')
    tgt=N*a**3*(Bs(Bs(ph))*6*c2+(24*c2*K-ga)*Bs(ph)-4*K*ga*ph)   # N a^3 (box+4K)(6 c2 box - ga) phi
    res=sp.expand(sp.simplify((EL-tgt)/a**3))
    Nsol=sp.solve(res.coeff(sp.diff(ph,t,4)),N)[0]
    rem=sp.simplify(res.subs(N,Nsol))
    print('   conformal: EL_phi = N a^3 (box+4K)(6 c2 box - ga) phi, N =',Nsol,' remainder:',rem)
    ELe=sp.simplify(EL.subs({al:0,be:0}))
    print('   conformal Einstein-only: EL/(a^3 (box+4K) phi) =',sp.simplify(ELe/(a**3*(Bs(ph)+4*K*ph))))
    sys.stdout.flush()

if __name__=="__main__":
    cases={'A':(-1,(1,1,1),'mostly-plus, t timelike (K>0)'),
           'B':(1,(-1,1,1),'mostly-plus, sliced along a spacelike coordinate (K<0); polarisation x(time),y'),
           'B2':(1,(1,1,-1),'mostly-plus, spacelike slicing (K<0); wave depends on time z'),
           'C':(1,(1,1,1),'Euclidean (K<0 chart)'),
           'D':(1,(-1,-1,-1),'mostly-minus, t timelike (K<0 in the sense Ric = 3K g)'),
           'E':(-1,(1,-1,-1),'mostly-minus, spacelike slicing (K>0 in the sense Ric = 3K g)')}
    for key in (sys.argv[1:] or cases):
        case(*cases[key])
