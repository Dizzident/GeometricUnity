"""x679 s5: displacement of the chirally projected member on the conformal slice; zeros; limits (exact, sympy)."""
from sympy import symbols, Rational, solve, simplify, factor, limit, oo, together
lam,L,rho2,nE,kap=symbols('lam L rho2 n_E kappa')   # rho2 = s r^2 = squared radius of the fibre point itself
a=3*(15*lam-4)/(2*(4*lam-1)); b=5*(7*lam-2)/(2*(4*lam-1))
G={'H':a/L-3/rho2,'tr':a/L-6/rho2,'9':b/L-6/rho2}
print('a(lam) =',a,'  b(lam) =',b,'   [flat-base Einstein eigenvalues are a/L (4+1 legs), b/L (9 legs)]')
for k,v in G.items():
    z=solve(v,rho2)[0]
    print('G_%s = %s ; zero at rho^2 = s r^2 = %s ; rho2->oo limit: %s'%(k,together(v),factor(z),limit(v,rho2,oo)))
print('G_H - G_tr =',simplify(G['H']-G['tr']),' (never zero: no common zero of all three)')
print('G_tr - G_9 =',factor(simplify(G['tr']-G['9'])),' (zero iff lam = 1/5: there G_tr and G_9 vanish together at rho^2 = 4L/5)')
for l0 in (Rational(1,2),Rational(0),Rational(1,5),Rational(1,3),Rational(1)):
    zs={k:solve(v.subs(lam,l0),rho2)[0] for k,v in G.items()}
    print(' lam =',l0,': a =',a.subs(lam,l0),' b =',b.subs(lam,l0),' zeros rho^2/L:',{k:z/L for k,z in zs.items()})
    for k,z in zs.items():
        print('     at zero of G_%s: residual (G_H,G_tr,G_9)*L ='%k,[simplify(v.subs(lam,l0).subs(rho2,z)*L) for v in G.values()])
print('T_j = (n_E/kappa) (1 + s Omega^) G_block(j) Gamma_j ; with |kappa| = 1/sqrt(L): T_j sqrt(L)/n_E = +-(1+s Omega^)(a - 3u, a - 6u, b - 6u) Gamma_j, u = L/rho^2')
print('sign ranges: a > 0 iff lam < 1/4 or lam > 4/15 ; b > 0 iff lam < 1/4 or lam > 2/7')
