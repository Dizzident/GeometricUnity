"""x676 a1: scalar control.  -box on Y for modes e^{ik.b} |det g|^a F(xi), xi = g^-1(k,k).  Exact (sympy rationals / symbols).
Part 1: second derivation of the four structure constants by the coordinate Laplace-Beltrami operator on the fibre
        (10 coordinates g_ab, a<=b), fibre metric G_F = tr(g^-1 dg g^-1 dg) - lam (tr g^-1 dg)^2, weight w = |det g|^{1/2} * fibre volume.
Part 2: reduced ODE for general lam, unitary shift, symbol, exponents, turning values in several normalisations, thresholds.
Part 3: closed-form solutions (Bessel) verified as an operator identity."""
import sympy as sp, itertools, random, time
t0 = time.time()
lam = sp.Symbol('lam')
n = 4
pairs = [(a, b) for a in range(n) for b in range(a, n)]
gs = {p: sp.Symbol('g%d%d' % p) for p in pairs}
g = sp.Matrix(n, n, lambda a, b: gs[(min(a, b), max(a, b))])
detg = g.det()
gi = g.adjugate() / detg
k = sp.Matrix([1, 2, -1, 3])                       # a fixed rational covector (k itself drops out; checked with a second k below)

def Emat(p):
    a, b = p
    M = sp.zeros(n, n); M[a, b] = 1; M[b, a] = 1
    return M

def metric_at(pt):
    G0 = g.subs(pt); Gi0 = G0.inv()
    Gm = sp.zeros(10, 10)
    for i, p in enumerate(pairs):
        for j, q in enumerate(pairs):
            X = Gi0 * Emat(p); Yq = Gi0 * Emat(q)
            Gm[i, j] = (X * Yq).trace() - lam * X.trace() * Yq.trace()
    return G0, Gi0, Gm

# closed-form inverse metric: <df,df'> = tr(g p g p') - mu tr(gp) tr(gp'), p = symmetric derivative matrix, mu = lam/(4 lam - 1)
mu = lam / (4 * lam - 1)
def pmat(f):
    P = sp.zeros(n, n)
    for (a, b) in pairs:
        d = sp.diff(f, gs[(a, b)])
        if a == b: P[a, a] = d
        else: P[a, b] = d / 2; P[b, a] = d / 2
    return P
def Ginv_entry(p, q):
    """inverse metric component between coordinates g_p and g_q, as a function of g"""
    P = sp.zeros(n, n); Q = sp.zeros(n, n)
    a, b = p
    if a == b: P[a, a] = 1
    else: P[a, b] = sp.Rational(1, 2); P[b, a] = sp.Rational(1, 2)
    a, b = q
    if a == b: Q[a, a] = 1
    else: Q[a, b] = sp.Rational(1, 2); Q[b, a] = sp.Rational(1, 2)
    return (g * P * g * Q).trace() - mu * (g * P).trace() * (g * Q).trace()
GI = sp.Matrix(10, 10, lambda i, j: Ginv_entry(pairs[i], pairs[j]))

random.seed(676)
def rand_lorentz():
    while True:
        A = sp.Matrix(n, n, lambda i, j: sp.Rational(random.randint(-3, 3), random.randint(1, 3)))
        if A.det() != 0: break
    G0 = A * sp.diag(1, -1, -1, -1) * A.T
    return {gs[(a, b)]: G0[a, b] for (a, b) in pairs}
pts = [rand_lorentz() for _ in range(3)]
print('PART 1')
cst = None
for pt in pts:
    G0, Gi0, Gm = metric_at(pt)
    prod = (Gm * GI.subs(pt)).applyfunc(sp.cancel)
    assert prod == sp.eye(10), 'closed-form inverse metric fails'
    dG = sp.factor(Gm.det() * G0.det() ** 5)
    cst = dG if cst is None else cst
    assert sp.cancel(dG - cst) == 0
print('closed-form dual metric G^-1 = tr(g p g p\') - mu tr(gp) tr(gp\'), mu = lam/(4 lam-1): G*G^-1 = 1 at 3 random rational Lorentzian points, lam symbolic: True')
print('det G_F * (det g)^5 = %s at all 3 points (so fibre volume = |det g|^{-5/2}; total weight w = |det g|^{-2})' % cst)
w = detg ** (-2)
coords = [gs[p] for p in pairs]
def grad(f): return sp.Matrix([sp.diff(f, c) for c in coords])
def boxF(f):
    """fibre part of box on Y: (1/w) d_i ( w G^{ij} d_j f )  (includes the mean-curvature term from |det g|^{1/2})"""
    v = GI * grad(f)
    return sum(sp.diff(w * v[i], coords[i]) for i in range(10)) / w
def lapF(f):
    wF = detg ** sp.Rational(-5, 2) if False else detg ** (-3) * detg ** sp.Rational(1, 2)
    return None
def ip(f, h): return (grad(f).T * GI * grad(h))[0, 0]
kv = k
xi = (kv.T * gi * kv)[0, 0]
u = sp.log(-detg)
res = {}
for nm, expr in (('|dxi|^2/xi^2', ip(xi, xi) / xi ** 2), ('<du,dxi>/xi', ip(u, xi) / xi), ('|du|^2', ip(u, u)),
                 ('boxF(xi)/xi', boxF(xi) / xi), ('boxF(u)', boxF(u))):
    vals = [sp.factor(sp.cancel(expr.subs(pt))) for pt in pts]
    assert all(sp.cancel(v - vals[0]) == 0 for v in vals), (nm, vals)
    res[nm] = vals[0]
    print('  %-14s = %s      (same at the 3 points)   at lam=1/2: %s, at lam=1/5: %s' % (nm, vals[0], vals[0].subs(lam, sp.Rational(1, 2)), vals[0].subs(lam, sp.Rational(1, 5))))
# hand values
hand = {'|dxi|^2/xi^2': 1 - mu, '<du,dxi>/xi': 4 * mu - 1, '|du|^2': 4 - 16 * mu,
        'boxF(xi)/xi': (sp.Rational(5, 2) - mu) + sp.Rational(1, 2) * (4 * mu - 1), 'boxF(u)': sp.Rational(1, 2) * (4 - 16 * mu)}
for nm in res: assert sp.cancel(res[nm] - hand[nm]) == 0, nm
print('all five agree with the hand derivation (geodesic second derivatives): True')
# independence of k: second covector
k2 = sp.Matrix([0, 1, 5, -2]); xi2 = (k2.T * gi * k2)[0, 0]
v = sp.cancel((boxF(xi2) / xi2).subs(pts[0])); assert sp.cancel(v - res['boxF(xi)/xi']) == 0
print('k drops out (second covector, same constant): True   [%.0f s]' % (time.time() - t0))

print('\nPART 2  reduced equation, general lam (h = L = 1; xi stands for xi*L/h)')
s, sg, X, a_, m2 = sp.symbols('s sig xi a m2')
c1 = res['|dxi|^2/xi^2']; c2 = res['<du,dxi>/xi']; c3 = res['|du|^2']; c4 = res['boxF(xi)/xi']; c5 = res['boxF(u)']
# box(e^{a u} F(xi)) with F = xi^(s/2), a = sig/2, horizontal part -xi:  symbol
symb = c1 * (s / 2) * (s / 2 - 1) + c4 * (s / 2) + 2 * (sg / 2) * c2 * (s / 2) + (sg / 2) ** 2 * c3 + (sg / 2) * c5 - X
symb = sp.expand(sp.cancel(symb))
print('symbol of box on |det g|^(sig/2) xi^(s/2) e^{ik.b}:  box = [ %s ] * mode' % sp.collect(sp.factor(symb), X))
# shift removing the linear terms
da, db = sp.symbols('da db')
st, sgt = sp.symbols('st sgt')
shifted = sp.expand(symb.subs({s: st - da, sg: sgt - db}))
sol = sp.solve([sp.diff(shifted, st).subs({st: 0, sgt: 0}), sp.diff(shifted, sgt).subs({st: 0, sgt: 0})], [da, db], dict=True)[0]
sh = sp.factor(sp.cancel(shifted.subs(sol)))
print('unitary (half-density) shift: s~ = s + (%s), sig~ = sig + (%s)' % (sp.factor(sol[da]), sp.factor(sol[db])))
Q = sp.collect(sp.expand(sp.cancel(shifted.subs(sol))), [st, sgt, X])
print('shifted symbol: ', sp.factor(sp.cancel(shifted.subs(sol) + X)), ' - xi')
const = sp.factor(sp.cancel(shifted.subs(sol).subs({st: 0, sgt: 0, X: 0})))
print('constant term (st = sgt = 0, xi = 0):', const)
for L0 in (sp.Rational(1, 2), sp.Rational(1, 5)):
    e = sp.expand(sp.cancel(shifted.subs(sol)).subs(lam, L0))
    print('  lam = %s:  shifted symbol = %s' % (L0, e))
    z0 = sp.solve(e.subs({sgt: 0, X: 0}), st)
    print('     exponents at xi -> 0 (sig~=0): s~ = %s;  D0 turning value (s~ = sig~ = 0): xi0 = %s;  lambda^2 at infinity = %s'
          % (z0, sp.solve(e.subs({sgt: 0, st: 0}), X), sp.solve(sp.Poly(e, st, sgt, X).as_expr().subs({sgt: 0, X: -1}).coeff(st, 2) * sp.Symbol('l2') - 1, sp.Symbol('l2'))))
    tau, rho = sp.symbols('tau rho', real=True)
    cur = sp.solve(e.subs({st: sp.I * rho, sgt: sp.I * tau}), X)[0]
    print('     frozen relation on the unitary axes s~ = i rho, sig~ = i tau:  xi = %s' % sp.expand(cur))
    hs = sp.expand(symb.subs({s: 0, X: 0, lam: L0}))          # k = 0: s = 0 (NOT s~ = 0), no xi
    hom_thr = sp.expand(-hs.subs(sg, -sp.Rational(1, 2) + sp.I * tau))
    assert sp.expand(sp.diff(hs, sg).subs(sg, -sp.Rational(1, 2))) == 0
    print('     homogeneous sector (k = 0, functions of det g only; half-density shift there is sig + 1/2): -box = %s  => edge %s' % (hom_thr, hom_thr.subs(tau, 0)))
gen = sp.cancel(shifted.subs(sol))
xi0_lam = sp.factor(sp.solve(gen.subs({st: 0, sgt: 0}), X)[0])
print('general lam: D0 turning value of the scalar xi0(lam) = %s ;  homogeneous edge |du|^2/16 = %s ; coefficient of s~^2 = %s (lambda_inf^2 = its inverse)'
      % (xi0_lam, sp.factor(c3 / 16), sp.factor(sp.cancel(sp.Poly(sp.expand(gen), st).coeff_monomial(st ** 2)))))
print('ratio  xi0(lam) / homogeneous edge = %s' % sp.factor(sp.cancel(xi0_lam / (c3 / 16))))

print('\nPART 3  closed form at lam = 1/2, sig~ general.  f = e^{ik.b} |det g|^{sig/2} xi^{-1} om^{-2 sig~}-type prefactor * Z_nu(z)')
e = sp.expand(sp.cancel(shifted.subs(sol)).subs(lam, sp.Rational(1, 2)))
# e = st^2/8 + st*sgt*c - sgt^2 - 1/2 - xi ; complete the square in st
cst = sp.Poly(e, st)
A2 = cst.coeff_monomial(st ** 2); A1 = cst.coeff_monomial(st)
shift2 = sp.factor(A1 / (2 * A2))
rest = sp.factor(sp.expand(e - A2 * (st + shift2) ** 2 + X))
print('  shifted symbol = (%s) (s~ + (%s))^2 + (%s) - xi' % (A2, shift2, rest))
nu2 = sp.factor(-rest / A2)
print('  => with s^ = s~ + (%s) (multiplication by a power of om; a PHASE for imaginary sig~):  (om d/dom)^2 H = (%s + %s xi) H' % (shift2, nu2, 1 / A2))
print('  Bessel order^2 nu^2 = %s ; argument z^2 = %s |xi| ; J,Y for xi<0, I,K for xi>0' % (nu2, 1 / A2))
# operator identity: for H(om) = W(z), z = c*om, (om d/dom)^2 H - (nu^2 + eps c^2 om^2) H = z^2 W'' + z W' - (nu^2 + eps z^2) W
om, cc, nu_, eps = sp.symbols('om c nu eps'); W = sp.Function('W')
z = cc * om
H = W(z)
lhs = om * sp.diff(om * sp.diff(H, om), om) - (nu_ ** 2 + eps * cc ** 2 * om ** 2) * H
zz = sp.Symbol('zz')
target = (zz ** 2 * sp.diff(W(zz), zz, 2) + zz * sp.diff(W(zz), zz) - (nu_ ** 2 + eps * zz ** 2) * W(zz)).subs(zz, z).doit()
print('  operator identity with the (modified) Bessel operator: ', sp.simplify(lhs.doit() - target) == 0)
for lab, sgv in (('sig~ = 0', 0), ('sig~ = i tau', sp.I * sp.Symbol('tau', real=True))):
    n2 = sp.expand(nu2.subs(sgt, sgv))
    print('  %s: nu^2 = %s; D0 value in the HOMOGENEOUS gauge (s~=0): xi0 = %s; in the gauge s^ (s^=0): xi0 = %s; Liouville form in z (u\'\' = Q u): xi0 = %s'
          % (lab, n2, sp.expand(sp.solve(e.subs({st: 0, sgt: sgv}), X)[0]), sp.expand(-n2 * A2), sp.expand(-(n2 - sp.Rational(1, 4)) * A2)))
print('time %.0f s' % (time.time() - t0))
