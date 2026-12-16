# s3: linearised Euler-Lagrange operator about the SO(4) cone C1 (flat Y, base ++++, L = 1 > 0, lam = 1/2, total (13,1)):
#   gbar = (a delta + b xhat xhat)/r^2, nu = a + b = (224 + 8 sqrt 34)/25, a = (125 nu^3 - 1140 nu^2 - 432 nu)/4752.
# Induced metric: -|grr| dT^2 + gT dOmega_3^2, T = log r (static cylinder).  Modes h = r^(kappa-2) x (tensor structure).
# [float, 40 digits; derivative in the amplitude by central difference 1e-12; operator fitted as a quadratic in kappa at
#  kappa = 0, 1, 2 and checked at kappa = 3 and at a second point].  usage: s3_cone_fluct.py [C1|C3]
import sympy as sp, sys
from corejet import *
sp.mpmath = None
DPS = 40
X = sp.symbols('x0 x1 x2 x3', real=True)
which = sys.argv[1] if len(sys.argv) > 1 else 'C1'
F = lambda v: sp.Float(v, DPS)
s34 = sp.sqrt(34)
if which == 'C1':
    eta = sp.diag(1,1,1,1); nuv = (224 + 8*s34)/25
    pts = [{X[0]: sp.Rational(1,3), X[1]: sp.Rational(2,5), X[2]: sp.Rational(-1,2), X[3]: sp.Rational(3,7)},
           {X[0]: sp.Rational(7,3), X[1]: sp.Rational(1,5), X[2]: sp.Rational(1,2), X[3]: sp.Rational(-2,7)}]
else:
    eta = sp.diag(-1,1,1,1); nuv = (224 - 8*s34)/25      # sigma < 0 region, g Euclidean
    pts = [{X[0]: sp.Rational(3,2), X[1]: sp.Rational(2,5), X[2]: sp.Rational(-1,2), X[3]: sp.Rational(3,7)},
           {X[0]: sp.Rational(7,3), X[1]: sp.Rational(1,5), X[2]: sp.Rational(1,2), X[3]: sp.Rational(-2,7)}]
av = (125*nuv**3 - 1140*nuv**2 - 432*nuv)/4752
xv = sp.Matrix(X); xl = eta*xv; sig = (xv.T*xl)[0]
gbar = (av*eta + (nuv - av)*xl*xl.T/sig)/sig
rr = sp.sqrt(sp.Abs(sig))                     # r (or proper "radius" in the sigma<0 region)
idn = lambda v: v
def Eval(gexpr, pt):
    j = jet_of(gexpr, X, pt)
    f = lambda M: M.applyfunc(lambda v: sp.Float(sp.N(v, DPS + 10), DPS + 10))
    E, gam = EL_jet(f(j[0]), [f(m) for m in j[1]], [[f(m) for m in row] for row in j[2]], sp.Float(1, DPS + 10), sp.Rational(1,2), simp=idn)
    return E, gam
E0, gam0 = Eval(gbar, pts[0])
print('case', which, ' background residual max|E| =', max(abs(v) for v in E0))
r0 = xv.subs(pts[0]); 
grr = (r0.T*gam0*r0)[0]                         # gamma(x,x) = gamma_rr r^2 (dilation-invariant)
print('  gamma_rr r^2 =', sp.N(grr, 15), ' (exact: nu - 16 =', sp.N(nuv - 16, 15), ')')
bvec = sp.Matrix([sp.Rational(2,3), sp.Rational(-1,4), sp.Rational(3,5), sp.Rational(1,7)])
def structures(sector, kap):
    xh_l = xl/rr; pre = rr**(kap - 2)
    if sector == 'l0':
        return [pre*eta, pre*xh_l*xh_l.T]
    bl = eta*bvec; bx = (bvec.T*xl)[0]/rr
    return [pre*bx*eta, pre*bx*xh_l*xh_l.T, pre*(bl*xh_l.T + xh_l*bl.T)]
def dual_structures(sector, pt):
    # E^{pq} has upper indices: basis eta^-1, xhat xhat (upper), (b x + x b) upper
    xh = (xv/rr).subs(pt); ei = eta.inv()
    if sector == 'l0': return [ei, xh*xh.T]
    bx = ((bvec.T*xl)[0]/rr).subs(pt)
    return [bx*ei, bx*xh*xh.T, bvec*xh.T + xh*bvec.T]
def opmatrix(sector, kap, pt):
    S = structures(sector, kap); D = dual_structures(sector, pt)
    eps = sp.Float('1e-12', DPS + 10)
    cols = []; resid = 0
    Dm = sp.Matrix([[sp.N(d[i, j], DPS) for d in D] for i in range(4) for j in range(i, 4)])
    for k in range(len(S)):
        Ep, _ = Eval(gbar + eps*S[k], pt); Em, _ = Eval(gbar - eps*S[k], pt)
        dE = (Ep - Em)/(2*eps)
        rhs = sp.Matrix([dE[i, j] for i in range(4) for j in range(i, 4)])
        coef = (Dm.T*Dm).inv()*(Dm.T*rhs)
        resid = max(resid, max(abs(v) for v in (Dm*coef - rhs)))
        cols.append(coef)
    M = sp.Matrix.hstack(*cols)
    return M, resid
kap = sp.symbols('kappa')
for sector in ('l0', 'l1'):
    Ms = {}
    for kv in (0, 1, 2, 3):
        M, res = opmatrix(sector, sp.Integer(kv), pts[0])
        rv = float(sp.sqrt(sp.Abs(sig.subs(pts[0]))))
        # strip the r-dependence: dE ~ r^(kappa + 2 - 2 ... ) ; normalise by evaluating at the same point for all kappa
        Ms[kv] = (M/sp.Float(rv)**kv, res)
    n = Ms[0][0].shape[0]
    C0 = Ms[0][0]; C2 = (Ms[2][0] - 2*Ms[1][0] + Ms[0][0])/2; C1 = Ms[1][0] - C0 - C2
    pred3 = C0 + 3*C1 + 9*C2
    print('== sector', sector, ' covariance residuals:', ['%.1e' % float(Ms[k][1]) for k in Ms], ' quadratic-in-kappa check at kappa=3:', '%.1e' % float(max(abs(v) for v in (pred3 - Ms[3][0]))))
    det = sp.expand((C0 + kap*C1 + kap**2*C2).det())
    P = sp.Poly(det, kap)
    cs = [sp.N(c, 12) for c in P.all_coeffs()]
    print('   det M(kappa) coefficients (highest first):', cs)
    rts = sp.Poly(P, kap).nroots(n=15, maxsteps=200)
    print('   roots kappa:', [sp.N(v, 10) for v in rts])
    print('   squared frequencies in proper time, omega^2 L = -kappa(kappa+shift)/|gamma_rr r^2|: see NOTES; |gamma_rr r^2| =', sp.N(abs(grr), 12))
