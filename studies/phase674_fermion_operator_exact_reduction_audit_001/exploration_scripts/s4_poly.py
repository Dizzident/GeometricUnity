"""x675 s4: exact polynomials of the diagonal blocks (operator on values on the spin-j multiplicity spaces U_j, side-S rational model;
y is the formal coefficient of B, y^2 = xi on BOTH sides).
  Ind_j(s~)  = det(s~ A_nu + K~)            exponents at xi -> 0   (K~ = C + C_K - (al_nu/2) A_nu - (al_I/2) A_I + M_T, sig~ = 0)
  TP_j(y)    = det(y B + K~)                 'turning points' (reading F4)
usage: s4_poly.py <background> <kappa as p/q> [j list]      background in: control, chiral+ chiral- (eps_C from env EPSC, default +1), plain
"""
import sys, os, time, pickle
from fractions import Fraction as Fr
import numpy as np, sympy
from util import *

t0 = time.time()
bg = sys.argv[1]; kap = Fr(sys.argv[2]) if len(sys.argv) > 2 else Fr(1)
jl = [Fr(x) for x in sys.argv[3].split(',')] if len(sys.argv) > 3 else None
epsC = int(os.environ.get('EPSC', '1'))
d = pickle.load(open('blocks_S.pkl', 'rb')); blocks = d['blocks']
fm = pickle.load(open('forms.pkl', 'rb'))
shifts = set(tuple(f['shift'][3]) for f in fm['forms'] if 3 in f['shift'])
assert len(shifts) == 1, shifts
al_nu, al_I = list(shifts)[0]
print('background', bg, ' kappa =', kap, ' eps_C =', epsC, ' unitary shift al_nu =', al_nu, ' al_I =', al_I, ' (s~ = s + al_nu/2, sig~ = sig + al_I/2 = 0)')
mkey = {'control': None, 'chiral+': 'M4_s+1_e%+d' % epsC, 'chiral-': 'M4_s-1_e%+d' % epsC, 'plain': 'M4_plain_e%+d' % epsC}[bg]
res = {}
for j in sorted(blocks):
    if jl and j not in jl: continue
    b = blocks[j]; n = b['dim']
    A = b['A_nu']; Bm = b['B']
    Kt = b['K0'] - (al_nu / 2) * A - (al_I / 2) * b['A_I']
    if mkey: Kt = Kt + (Fr(1) / (4 * kap)) * b[mkey]
    # exponents at xi -> 0
    co, D, npr = det_poly(A, Kt)
    P = poly_from(co, 's')
    lead = co[-1]
    assert lead != 0
    R = even_reduce(P)
    print('\nj = %s (dim %d): Ind(s~) = det(s~ A_nu + K~): degree %d (leading coefficient = det A_nu != 0: N = %d exponents, no algebraic part); %d primes; even in s~: %s   [%.0f s]'
          % (j, n, P.degree(), P.degree(), npr, R is not None, time.time() - t0))
    out = {'ind': co, 'D': D}
    if R is not None:
        c = root_census(R)
        nz = c['deg'] - c['zero']
        print('   z~ = s~^2: degree %d; z~ = 0 multiplicity %d; DISTINCT real roots: %d negative (oscillatory pairs), %d positive (real pairs); squarefree degree %d => %d distinct non-real z~; sqf structure (degree,multiplicity): %s'
              % (c['deg'], c['zero'], c['neg'], c['pos'], c['sqfdeg'], c['sqfdeg'] - c['neg'] - c['pos'], c['sqf_list']))
        out['census'] = c
    else:
        sq = P.sqf_part()
        nre = sq.count_roots()
        # purely imaginary roots: gcd of even and odd parts
        co2 = P.all_coeffs()[::-1]
        s_ = P.gens[0]
        ev = sympy.Poly(sum(co2[i] * s_ ** i for i in range(0, len(co2), 2)), s_); od = sympy.Poly(sum(co2[i] * s_ ** i for i in range(1, len(co2), 2)), s_)
        g = sympy.gcd(ev, od)
        print('   NOT even. squarefree degree %d, distinct real roots %d; gcd(even part, odd part) has degree %d (roots closed under s -> -s)' % (sq.degree(), nre, g.degree()))
    # turning points
    co_y, D2, npr2 = det_poly(Bm, Kt)
    Py = poly_from(co_y, 'y')
    Ry = even_reduce(Py)
    print('   TP(y) = det(y B + K~): degree %d; even in y: %s' % (Py.degree(), Ry is not None))
    out['tp'] = co_y
    if Ry is not None and j > Fr(1, 2):
        print('   (exact root census of the turning polynomial skipped for this block: cost; polynomial saved)')
    if Ry is not None and j == Fr(1, 2):
        c = root_census(Ry)
        print('   xi = y^2: degree %d; xi = 0 multiplicity %d; DISTINCT real roots: %d with xi < 0 (side S), %d with xi > 0 (side T); squarefree degree %d; sqf structure %s'
              % (c['deg'], c['zero'], c['neg'], c['pos'], c['sqfdeg'], c['sqf_list']))
        out['tp_census'] = c
    if Ry is not None:
        # float values of the real positive roots (LABELLED FLOAT) from the eigenvalues of -B^-1 K~
        Af = np.array([[float(x) for x in r] for r in Bm]); Kf = np.array([[float(x) for x in r] for r in Kt])
        ev = np.linalg.eigvals(-np.linalg.solve(Af, Kf)); xi = ev ** 2
        re = sorted(set(round(float(x.real), 6) for x in xi if abs(x.imag) < 1e-7 * max(1, abs(x)) and x.real > 1e-9))
        ne = sorted(set(round(float(x.real), 6) for x in xi if abs(x.imag) < 1e-7 * max(1, abs(x)) and x.real < -1e-9))
        print('   [float] real xi > 0 turning values:', re[:40], '...' if len(re) > 40 else '')
        print('   [float] real xi < 0 turning values:', ne[:40], '...' if len(ne) > 40 else '')
        if mkey and bg.startswith('chiral'):
            print('   [float] xi * 4 kappa^2 / 3789 for xi > 0:', [round(x * 4 * float(kap) ** 2 / 3789, 5) for x in re][:40])
    res[j] = out
pickle.dump(res, open('poly_%s_k%s_e%+d.pkl' % (bg, str(kap).replace('/', 'o'), epsC), 'wb'))
print('time %.0f s' % (time.time() - t0))
