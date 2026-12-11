"""x675 s9: exact factorisation over Q of the exponent polynomials (in z~ = s~^2) and turning polynomials (in xi) from a poly_*.pkl"""
import sys, pickle, sympy
from fractions import Fraction as Fr
from util import poly_from, even_reduce
d = pickle.load(open(sys.argv[1], 'rb'))
for j in sorted(d):
    for key, var in (('ind', 's'), ('tp', 'y')):
        P = poly_from(d[j][key], var); R = even_reduce(P)
        if R is None:
            fl = sympy.factor_list(P.as_expr())
            print('j = %s %s (not even): factors (degree, multiplicity):' % (j, key), [(sympy.Poly(f, P.gens[0]).degree(), m) for f, m in fl[1]])
            for f, m in fl[1]:
                if sympy.Poly(f, P.gens[0]).degree() <= 2: print('      ', f, '^', m)
            continue
        fl = sympy.factor_list(R.as_expr())
        print('j = %s %s: factors in %s:' % (j, key, 'z~ = s~^2' if key == 'ind' else 'xi = y^2'))
        for f, m in fl[1]:
            fp = sympy.Poly(f, R.gens[0])
            if fp.degree() == 1:
                root = -fp.all_coeffs()[1] / fp.all_coeffs()[0]
                print('      root %s  multiplicity %d' % (root, m))
            else:
                nr = fp.count_roots(); nneg = fp.count_roots(None, 0)
                print('      irreducible degree %d, multiplicity %d: %d real roots (%d negative): %s' % (fp.degree(), m, nr, nneg, f if fp.degree() <= 4 else '[float] ' + str([sympy.N(r, 8) for r in fp.nroots(n=15, maxsteps=200)])))
