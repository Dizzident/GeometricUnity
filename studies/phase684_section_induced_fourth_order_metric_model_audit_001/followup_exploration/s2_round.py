# s2: fixed Y over a constant-curvature gamma_0 (curvature K0).  Sections g = s gamma_0 (horizontal, 10-dim symmetry).
# INPUT [records, phase678 STUDY section 0 item 3, "proved" there; spot-checked in s2b]: at the fibre point with
# eigenvalues d_i relative to gamma_0, x_i = 1/d_i, mixed Ricci eigenvalues of Y:
#   horizontal i: W/(4L) + 3 K0 x_i - L K0^2 sum_{j!=i}(x_i-x_j)^2 ; fibre (i<j): -5/(4L) + L K0^2 (x_i-x_j)^2 ;
#   three traceless diagonal: -5/(4L) ; trace: W/(4L).   W = 1/(4 lam - 1).
# Functional F2 = int sqrt|det s^*G| D(s(x)),  D = |G_Y|^2 (or R_Y, or 1).  To second order in h = g - gbar, eps = gbar^-1 h:
#   density/sqrt(gamma_0) = Vbar + (1/2)[cT tr(epshat^2) + cS (tr eps)^2] + Vbar (L/2) gbar^ab [tr(D_a eps D_b eps) - lam D_a tr eps D_b tr eps]
#   => (box_gbar - mT2) epshat = 0,  (box_gbar - mS2) tr eps = 0,  mT2 = cT/(Vbar L), mS2 = cS/(Vbar L (1/4 - lam))
import sympy as sp
L, lam, K0, s = sp.symbols('L lam K0 s', real=True)
e = sp.symbols('e1:5', real=True)
half = sp.Rational(1,2)
def blocks(lv):
    W = 1/(4*lv - 1)
    x = [1/(s*(1+ei)) for ei in e]
    hor = [W/(4*L) + 3*K0*x[i] - L*K0**2*sum((x[i]-x[j])**2 for j in range(4) if j != i) for i in range(4)]
    fib = [-sp.Rational(5,4)/L + L*K0**2*(x[i]-x[j])**2 for i in range(4) for j in range(i+1,4)]
    rest = [-sp.Rational(5,4)/L]*3 + [W/(4*L)]
    return hor + fib + rest
def analyse(name, lv, kind):
    ric = blocks(lv)
    R = sum(ric)
    if kind == 'G2': D = sum(r**2 for r in ric) + sp.Rational(5,2)*R**2      # sum (r - R/2)^2 over 14
    elif kind == 'R': D = R
    else: D = sp.Integer(1)
    V = s**2*sp.sqrt(sp.prod([1+ei for ei in e]))*D
    z = {ei: 0 for ei in e}
    V0 = sp.simplify(V.subs(z))
    crit = sp.solve(sp.Eq(sp.diff(V0, s), 0), s)
    crit = [c for c in crit if c != 0]
    print('==', name, ' lam =', lv, ' Vbar(s) =', sp.factor(V0))
    if not crit: print('   no critical s (density monotone)'); return
    for sc in crit:
        g1 = sp.simplify(sp.diff(V, e[0]).subs(z).subs(s, sc))
        Hd = sp.simplify(sp.diff(V, e[0], 2).subs(z).subs(s, sc)); Ho = sp.simplify(sp.diff(V, e[0], e[1]).subs(z).subs(s, sc))
        # V2 = (1/2)[Hd sum e^2 + Ho sum_{i!=j} e_i e_j] = (1/2)[cT (sum e^2 - (sum e)^2/4) + cS (sum e)^2]
        cT = sp.simplify(Hd - Ho); cS = sp.simplify(Ho + cT/4)
        Vb = sp.simplify(V0.subs(s, sc))
        mT2 = sp.simplify(cT/(Vb*L)); mS2 = sp.simplify(cS/(Vb*L*(sp.Rational(1,4) - lv)))
        Kb = sp.simplify(K0/sc)                       # curvature of the critical section gbar = s* gamma_0
        print('   s* =', sc, ' Kbar L =', sp.factor(Kb*L), ' first-order term:', g1)
        print('   Vbar =', sp.factor(Vb), ' cT =', sp.factor(cT), ' cS =', sp.factor(cS))
        print('   mT2 L =', sp.factor(mT2*L), '  mS2 L =', sp.factor(mS2*L), '  mT2/Kbar =', sp.factor(mT2/Kb), '  mS2/Kbar =', sp.factor(mS2/Kb), ' mS2/mT2 =', sp.factor(mS2/mT2))
        print('   kinetic prefactor traceless ~ Vbar L:', sp.factor(Vb*L), ' ; trace ~ Vbar L (1/4-lam):', sp.factor(Vb*L*(sp.Rational(1,4)-lv)))
        if lv == half:
            print('   [hand] component squares on a constant-curvature section: TT (box-2K-m2): m2 =', sp.factor((mT2-2*Kb)*L), '/L ; vector and longitudinal scalar: (mT2 - 8 Kbar) L =', sp.factor((mT2-8*Kb)*L))
for lv in (half, lam):
    analyse('F1 area only', lv, '1')
    analyse('F2 with R_Y', lv, 'R')
    analyse('F2 with |G_Y|^2', lv, 'G2')
