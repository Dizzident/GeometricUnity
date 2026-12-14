"""x676 a5: scalar control at lam = 1/2, sig~ = 0 (sig = -1): exact statements about the solution regular on the cone xi = 0.
   phi = e^{ik.b} |det g|^{-1/2} F(xi),  box phi = 0  <=>  recurrence from the symbol m(m+2)/2 c_m = c_{m-1}:
   F_reg(xi) = sum_m (2 xi)^m / (m! (m+2)!)   (entire in xi;  = (2 xi)^{-1} I_2(sqrt(8 xi)) for xi>0, (2|xi|)^{-1} J_2(sqrt(8|xi|)) for xi<0).
Exact rational enclosures by alternating-series bounds (terms decrease in modulus once m(m+2) > 2|xi|)."""
from fractions import Fraction as Fr
from math import factorial
import sympy as sp
# recurrence check against the symbol of a1 (lam = 1/2):  symbol(s, sig) = s^2/8 + s sig/2 - sig^2 + s - sig - xi
s, sg = sp.symbols('s sg')
symb = s ** 2 / 8 + s * sg / 2 - sg ** 2 + s - sg
m = sp.Symbol('m')
print('symbol at s = 2m, sig = -1:', sp.factor(symb.subs({s: 2 * m, sg: -1})), ' => c_m m(m+2)/2 = c_{m-1};  c_m = 2^m * 2/(m!(m+2)!) up to normalisation')
def encl(xi, deriv=0, M=60):
    """rational enclosure (lo, hi) of F_reg^{(deriv)}(xi)/2^deriv-normalised series sum_m (2xi)^m/(m!(m+2+deriv)!)*..., xi rational"""
    xi = Fr(xi)
    def term(mm):
        # d^deriv/dxi^deriv of (2xi)^mm/(mm!(mm+2)!)
        if mm < deriv: return Fr(0)
        c = Fr(2 ** mm, factorial(mm) * factorial(mm + 2))
        f = 1
        for i in range(deriv): f *= (mm - i)
        return c * f * xi ** (mm - deriv)
    S = sum(term(mm) for mm in range(M))
    t = abs(term(M)); r = abs(term(M + 1)) / t if t else 0
    assert r < Fr(1, 2)
    return S - 2 * t, S + 2 * t          # geometric tail bound
for xv in ('-1/2', '-15/32', '-1/4', '-1', '-2', '-3', '-329/100', '-330/100', '-4', '1/32', '1/2', '2'):
    lo, hi = encl(xv); lo1, hi1 = encl(xv, 1); lo2, hi2 = encl(xv, 2)
    sgn = lambda a, b: '+' if a > 0 else ('-' if b < 0 else '?')
    print('  xi = %8s :  F_reg in [%.12f, %.12f] (%s)   F_reg\' sign %s   F_reg\'\' sign %s' % (xv, float(lo), float(hi), sgn(lo, hi), sgn(lo1, hi1), sgn(lo2, hi2)))
print('=> F_reg is positive, increasing and convex on a neighbourhood of the D0/D2 value xi = -1/2 (and of -15/32); its first zero lies in (-3.30, -3.29)')
print('   (xi = -j_{2,1}^2/8); nothing happens to the solution at the turning value. For xi > 0 it grows like exp(sqrt(8 xi)).')
# what the turning value IS: H(t) = om^2 F (half-density frame), t = log om, xi = -om^2:  H_tt = (4 + 8 xi) H  => inflection of H(t) at xi = -1/2
print('In the half-density frame H = xi F_reg, t = log om: H_tt = (4 + 8 xi) H exactly, so xi = -1/2 is the inflection point of the graph of H against log om;')
print('in the frame u = z^(1/2) H against z = sqrt(8|xi|): u_zz = ((15/4)/z^2 - 1) u, inflection at xi = -15/32. Two inflection points of two graphs of ONE solution.')
