"""x675 s7: exact kappa-structure of the chiral member on the diagonal blocks, and the formal exponents at infinity (float exploration).
A. X_j(s~; t) = det(s~ A_nu + K~ + t M^), t = m = 1/(4 kappa): exact integer polynomials at t = -1, 0, 1, .., r+2; evenness in t;
   exact interpolation in u = t^2; degrees and leading coefficients of the X_{j,k}; comparison with the frozen principal part
   det(A_nu) s^(n-2k) C(r,k) 131616^k  (131616 = 16 * 8226, 8226 = 3*4005 - 3789).
B. parity of the two-variable polynomial under s~ -> -s~ and y -> -y (mod p, random points).
C. [float] formal exponents at infinity: s~ = lambda y + rho, lambda = +-sqrt(8)."""
import sys, os, time, pickle, math, random
from fractions import Fraction as Fr
import numpy as np, sympy
from util import *

t0 = time.time()
d = pickle.load(open('blocks_S.pkl', 'rb')); blocks = d['blocks']
fm = pickle.load(open('forms.pkl', 'rb'))
al_nu, al_I = [f['shift'][3] for f in fm['forms'] if 3 in f['shift']][0]
jl = [Fr(x) for x in (sys.argv[1].split(',') if len(sys.argv) > 1 else ['1/2', '3/2', '5/2'])]
combos = [(1, 1), (-1, 1), (1, -1)]
rnu = {Fr(1, 2): 4, Fr(3, 2): 8, Fr(5, 2): 4, Fr(7, 2): 0, Fr(9, 2): 0}
for j in jl:
    b = blocks[j]; n = b['dim']; A = b['A_nu']; Bm = b['B']
    Kt = b['K0'] - (al_nu / 2) * A - (al_I / 2) * b['A_I']
    r = rnu[j]
    for (s, epsC) in (combos if j == Fr(1, 2) else combos[:1]):
        M4 = b['M4_s%+d_e%+d' % (s, epsC)]
        pts = list(range(-1, r + 3))
        pol = {}
        D0 = None
        for t in pts:
            # common scaling: use the same D for all t by scaling with M4's denominators too
            D, _ = int_scale(A, Kt, M4)
            co, Dx, npr = det_poly(A * Fr(1), Kt + Fr(t) * M4)
            # det_poly rescales by its own D (denominators of A, K): normalise to D^n det(...) with the common D
            f = Fr(D, Dx) ** n
            pol[t] = [Fr(c) * f for c in co]
        even_t = pol[1] == pol[-1]
        # interpolate in u = t^2 on t = 0..r+2 (r+3 points): degree <= r+2 allowed, expect exactly r
        us = [Fr(t * t) for t in range(0, r + 3)]
        V = sympy.Matrix([[sympy.Rational(int(u.numerator), int(u.denominator)) ** k for k in range(r + 3)] for u in us])
        Vinv = V.inv()
        coefk = []          # coefk[k][i] = coefficient of s^i in X_{j,k}
        for k in range(r + 3):
            row = []
            for i in range(n + 1):
                val = sum(Vinv[k, ti] * sympy.Rational(int(pol[ti][i].numerator), int(pol[ti][i].denominator)) for ti in range(r + 3))
                row.append(Fr(int(val.p), int(val.q)))
            coefk.append(row)
        degu = max(k for k in range(r + 3) if any(x != 0 for x in coefk[k]))
        print('\nj = %s, chiral s = %+d, eps_C = %+d: even in t = 1/(4 kappa): %s ; exact degree in t^2: %d (bound from the nu_{-s} content: %d)   [%.0f s]' % (j, s, epsC, even_t, degu, r, time.time() - t0))
        detA = coefk[0][n]
        okfro = True
        for k in range(degu + 1):
            dg = max(i for i in range(n + 1) if coefk[k][i] != 0)
            ev = all(coefk[k][i] == 0 for i in range(n + 1) if (i - n) % 2)
            lead = coefk[k][dg]
            pred = detA * math.comb(r, k) * 131616 ** k
            okfro &= (dg == n - 2 * k and lead == pred)
            # lowest non-vanishing power
            lo = min(i for i in range(n + 1) if coefk[k][i] != 0)
            print('   X_{j,%d}(s~): degree %d (= n - 2k: %s), even: %s, lowest power %d, leading coefficient / det A_nu = %s ; frozen principal part C(r,k) 131616^k = %d : %s'
                  % (k, dg, dg == n - 2 * k, ev, lo, lead / detA, math.comb(r, k) * 131616 ** k, lead == pred))
        print('   top-weight part of every X_{j,k} equals the frozen principal part [(s~^2 + 131616 t^2)^r s~^(n-2r) det A_nu]:', okfro)
        # exact factor test: does (s~^2 + c t^2) for any constant divide? test at t = 1: gcd of X(s;1) with X(s;2)(s -> 2 s)?  (a common root s0 at t=1 scaling to 2 s0 at t = 2)
        x = sympy.Symbol('s')
        P1_ = sympy.Poly([sympy.Rational(int(c.numerator), int(c.denominator)) for c in pol[1][::-1]], x)
        P2_ = sympy.Poly([sympy.Rational(int(c.numerator), int(c.denominator)) * 2 ** i for i, c in enumerate(pol[2])][::-1], x)     # X(2 s; t=2)
        gdeg = sympy.gcd(P1_, P2_).degree()
        P0_ = sympy.Poly([sympy.Rational(int(c.numerator), int(c.denominator)) for c in pol[0][::-1]], x)
        g01 = sympy.gcd(P0_, P1_).degree(); g12 = sympy.gcd(P1_, sympy.Poly([sympy.Rational(int(c.numerator), int(c.denominator)) for c in pol[2][::-1]], x)).degree()
        print('   exact tests: degree of gcd( X(s;t=1), X(2s;t=2) ) = %d  (exponents scaling exactly like 1/kappa: none iff 0 apart from s = 0 factors);' % gdeg,
              ' gcd(X(s;0), X(s;1)) degree %d, gcd(X(s;1), X(s;2)) degree %d  (kappa-independent exponents)' % (g01, g12), flush=True)
    # B parity mod p
    random.seed(7)
    p = 2147483629
    def fm_(q): q = Fr(q); return int(q.numerator) % p * pow(int(q.denominator) % p, p - 2, p) % p
    Am = np.array([[fm_(x) for x in r_] for r_ in A], dtype=np.int64); Bmm = np.array([[fm_(x) for x in r_] for r_ in Bm], dtype=np.int64)
    Km = np.array([[fm_(x) for x in r_] for r_ in (Kt + Fr(1, 3) * b['M4_s+1_e+1'])], dtype=np.int64); K0m = np.array([[fm_(x) for x in r_] for r_ in Kt], dtype=np.int64)
    sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x673')
    from geo import det_modp
    s0, y0 = random.randrange(2, p), random.randrange(2, p)
    for nm, KK in (('control', K0m), ('chiral+ t=1/3', Km)):
        v = {}
        for (a_, b_) in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
            v[(a_, b_)] = det_modp((a_ * s0 * Am + b_ * y0 * Bmm + KK) % p, p)
        print('   [mod p] %s: X(s,y) = X(s,-y): %s ; X(s,y) = X(-s,y): %s ; X(s,y) = X(-s,-y): %s' % (nm, v[(1, 1)] == v[(1, -1)], v[(1, 1)] == v[(-1, 1)], v[(1, 1)] == v[(-1, -1)]))
    # C float: exponents at infinity
    Af = np.array([[float(x) for x in r_] for r_ in A]); Bf = np.array([[float(x) for x in r_] for r_ in Bm]); Kf = np.array([[float(x) for x in r_] for r_ in Kt])
    for lam in (math.sqrt(8), -math.sqrt(8)):
        U, S, Vh = np.linalg.svd(lam * Af + Bf)
        nk = int((S < 1e-9 * S[0]).sum())
        Rk = Vh[n - nk:].conj().T; Lk = U[:, n - nk:]
        LA = Lk.T @ Af @ Rk
        cond = np.linalg.cond(LA) if nk else float('nan')
        line = '   [float] infinity, lambda = %+.5f: dim ker(lambda A_nu + B) = %d of %d; compression of A_nu to the kernels: condition %.3g' % (lam, nk, n, cond)
        if nk and cond < 1e10:
            rho0 = np.linalg.eigvals(-np.linalg.solve(LA, Lk.T @ Kf @ Rk))
            line += '\n        control: rho~ values (rounded, with multiplicity): %s' % str(sorted([(round(float(x.real), 5), round(float(x.imag), 5)) for x in rho0])[:60])
            for kap in (1.0, 0.25):
                Mf = np.array([[float(x) for x in r_] for r_ in b['M4_s+1_e+1']]) / (4 * kap)
                rho1 = np.linalg.eigvals(-np.linalg.solve(LA, Lk.T @ (Kf + Mf) @ Rk))
                line += '\n        chiral+ kappa=%g: rho~: %s' % (kap, str(sorted([(round(float(x.real), 5), round(float(x.imag), 5)) for x in rho1])[:60]))
                line += '\n            (frozen guess for the moved ones: imaginary shift +-9 sqrt2/kappa = %.5f)' % (9 * math.sqrt(2) / kap)
        print(line, flush=True)
print('time %.0f s' % (time.time() - t0))
