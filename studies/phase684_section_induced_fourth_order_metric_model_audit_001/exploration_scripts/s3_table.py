#!/usr/bin/env python3
"""x686 s3: exact rational table of critical points and linearised spectra for every variant.
PLUS FRAME: base metric Euclidean (++++) or (-+++); L signed.  The repo's convention, base (+,-,-,-) with
L > 0 (total (7,7)), is the plus frame with L -> -L (s1 + the identity G(-g; L) = -G(g; -L)).
Lagrangian  cw Weyl^2 + c2 R^2 + ga R + de   (cw = al/2, c2 = be + al/3 after removing the Euler density).
Formulas used (verified as symbolic identities by s2_fluct.py, plus hand partial fractions):
  K = -de/(6 ga)                       constant-curvature critical point, Ric = 3K g
  scalar:   (box - m0^2) dR = 0,       m0^2 = ga/(6 c2)
  spin two: (box - 2K)(box - 2K - M^2) h = 0,   M^2 = 2K - ga_eff/(2 cw),  ga_eff = ga + 24 c2 K
  weights:  massless Z0 = ga_eff - 4 cw K = -2 cw M^2 ; massive Z2 = -Z0 ; scalar sign = sign(ga_eff)
"""
from fractions import Fraction as Fr
import sympy as sp

def spectrum(al, be, g1, d, tag, gaL=True):
    """ga = g1/L, de = d/L^2 ; prints everything in units of 1/L (plus frame, L > 0) and of K."""
    al, be, g1, d = map(Fr, (al, be, g1, d))
    cw = al / 2; c2 = be + al / 3
    print(f'--- {tag}')
    print(f'    Lagrangian: {al} Ric^2 + {be} R^2 + ({g1}/L) R + {d}/L^2   <=>  {cw} Weyl^2 + {c2} R^2 + ... (Euler density dropped)')
    if g1 == 0:
        print('    no R term: no constant-curvature critical point unless d = 0'); return None
    K = -d / (6 * g1)
    if K == 0:
        print('    K = 0 (flat critical point)');
    m0 = g1 / (6 * c2) if c2 != 0 else None
    geff = g1 + 24 * c2 * K
    out = dict(KL=K, RL=12 * K, m0L=m0, geffL=geff)
    s = f'    K L = {K}  (R L = {12*K}, L/rho^2 = {abs(K)});  ga_eff L = {geff}'
    if cw != 0:
        M2 = 2 * K - geff / (2 * cw); Z0 = geff - 4 * cw * K
        out.update(M2L=M2, Z0=Z0)
        s += f';  M^2 L = {M2}'
        if K != 0: s += f'  (M^2/K = {M2/K})'
    if m0 is not None:
        s += f';  m0^2 L = {m0}'
        if K != 0: s += f'  (m0^2/K = {m0/K})'
    print(s)
    sg = lambda v: '+' if v > 0 else ('-' if v < 0 else '0')
    if not gaL:
        print('    (here ga = 1 without a factor 1/L: one mode only, its weight is the overall sign of the action; K L as printed)'); return out
    for Lsign, name in ((1, 'plus frame L>0 [Euclidean (13,1) / base (-+++)]'),
                        (-1, 'plus frame L<0 [= repo convention base (+---), L>0, total (7,7)]')):
        line = f'    {name}: sign K = {sg(K*Lsign)}'
        if cw != 0:
            line += f'; sign M^2 = {sg(out["M2L"]*Lsign)}; weights: massless {sg(out["Z0"]*Lsign)}, massive spin-two {sg(-out["Z0"]*Lsign)}'
        else:
            line += f'; weights: massless {sg(geff*Lsign)}, no massive spin-two mode'
        if m0 is not None:
            line += f', scalar {sg(geff*Lsign)}; sign m0^2 = {sg(m0*Lsign)}'
        else:
            line += ', no scalar mode'
        print(line)
    return out

def ab(lam):
    lam = Fr(lam); W = 1 / (4 * lam - 1); C = (5 * W - 45) / 4
    return W / 4 - C / 2, -Fr(5, 4) - C / 2, C

def GY2(lam, wt=1, w9=1):
    a, b, C = ab(lam)
    return 1, Fr(wt + 9 * w9, 4), -(2 * a + wt * a + 9 * w9 * b), 4 * a * a + wt * a * a + 9 * w9 * b * b

print('=== V1: pull-back of |G_Y|^2, natural contraction G_AB G^AB (= sum of squared mixed eigenvalues), lam = 1/2')
a, b, C = ab(Fr(1, 2)); print(f'    a = {a}, b = {b}, C = {C}')
r = spectrum(*GY2(Fr(1, 2)), 'V1')
assert r['KL'] == Fr(235, 264) and r['M2L'] == Fr(-37, 4) and r['m0L'] == Fr(-99, 34)

print('\n=== V1-lam: the same for other fibre parameters')
for lam in (0, Fr(1, 5), Fr(13, 50), Fr(4, 15), Fr(27, 100), Fr(7, 25), Fr(2, 7), Fr(1, 3), 1, 2):
    spectrum(*GY2(lam), f'lam = {lam}')

print('\n=== closed forms in lam and the sign theorem')
lam = sp.symbols('lam')
W = 1 / (4 * lam - 1); C = (5 * W - 45) / 4; A = W / 4 - C / 2; B = -sp.Rational(5, 4) - C / 2
g1 = sp.factor(-(3 * A + 9 * B)); d = sp.factor(5 * A**2 + 9 * B**2)
K = sp.factor(-d / (6 * g1)); geff = sp.factor(g1 + 68 * K); M2 = sp.factor(2 * K - geff); m0 = sp.factor(g1 * sp.Rational(1, 17))
print('    ga L =', g1, ';  de L^2 =', d)
print('    K L =', K, ';  M^2 L =', M2, ';  m0^2 L =', m0, ';  ga_eff L =', geff)
print('    M^2/m0^2 =', sp.factor(M2 / m0), ';  M^2/K =', sp.factor(M2 / K), ';  m0^2/K =', sp.factor(m0 / K))
aa, bb = sp.symbols('a b')
q1 = sp.expand((3 * aa + 9 * bb)**2 - 11 * (5 * aa**2 + 9 * bb**2))
q2 = sp.expand((3 * aa + 9 * bb)**2 - sp.Rational(34, 3) * (5 * aa**2 + 9 * bb**2))
for nm, q in (('ga^2 - 11 de  (numerator of M^2 * ga)', q1), ('ga^2 - (34/3) de  (numerator of ga_eff * ga)', q2)):
    P = sp.Poly(q, aa, bb); ca, cab, cb = P.coeff_monomial(aa**2), P.coeff_monomial(aa * bb), P.coeff_monomial(bb**2)
    print(f'    {nm} = {q}: discriminant {cab**2 - 4*ca*cb} < 0 and leading coeff {ca} < 0 => negative definite in (a,b)')
print('    hence for EVERY lam: sign(M^2) = sign(m0^2) = sign(ga) = -sign(K), and sign(ga_eff) = sign(Z0) = sign(K).')

print('\n=== V2: leg-weighted norms (horizontal weight 1, trace-leg weight wt, nine-leg weight w9), lam = 1/2')
spectrum(*GY2(Fr(1, 2), -1, 1), 'V2a: trace leg entered with a minus sign (wt = -1)')
spectrum(*GY2(Fr(1, 2), 1, -1), 'V2b: nine traceless legs with a minus sign (w9 = -1)')
spectrum(*GY2(Fr(1, 2), -1, -1), 'V2c: all vertical legs with a minus sign')
spectrum(*GY2(Fr(1, 2), 0, 0), 'V2d: horizontal legs only (|G_H|^2); a perfect square vanishing on its critical point')

print('\n=== V3: pull-back of R_Y alone: R_4 + C/L, lam = 1/2')
spectrum(0, 0, 1, C.subs(lam, sp.Rational(1, 2)), 'V3', gaL=False)
print('    general lam: K L = -C/6 =', sp.factor(-C / 6), ' (second-order equations, Ric = -(C/(2L)) g; only the massless mode)')

print('\n=== V4: pull-back of the leading-order equation G_Y = 0 instead of an action (lam = 1/2)')
a, b, C = ab(Fr(1, 2))
print(f'    horizontal legs: G_4 + ({a}/L) g = 0  => Ric = ({a}/L) g, R L = {4*a}, K L = {a/3}; second order, only the massless mode')
print(f'    trace leg: {a}/L - R/2 = 0 => R L = {2*a};  nine legs: {b}/L - R/2 = 0 => R L = {2*b}')
print('    the three conditions are incompatible for every lam (R L = 4a, 2a, 2b; 5a - 3b = 15 excludes a = b = 0): NO section solves all legs.')
