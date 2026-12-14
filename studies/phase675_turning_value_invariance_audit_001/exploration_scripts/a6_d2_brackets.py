"""x676 a6: brackets (exact Sturm counts at rationals) for the D2 points (changes of the root type of P_j(., xi)) on a block, by bisection
between grid points where the census differs.  usage: a6_d2_brackets.py <pickle>"""
import sys, pickle, sympy as sp
from fractions import Fraction as Fr
d = pickle.load(open(sys.argv[1], 'rb')); R = d['R']; z, X = R.gens
def census(xv):
    p = sp.Poly(R.as_expr().subs(X, xv), z, domain='QQ'); p = sp.Poly(p.clear_denoms()[1], z)
    q = p.sqf_part()
    neg = q.count_roots(-sp.oo, 0); pos = q.count_roots(0, sp.oo) - q.count_roots(0, 0)
    return neg - 0, pos, q.degree() - q.count_roots()
grid = [sp.Rational(a) for a in ('1/1000', '1/50', '1/32', '1/20', '1/10', '1/8', '3/20', '1/5', '1/4', '2/7', '3/10', '2/5', '1/2', '3/5', '7/10', '4/5', '9/10', '1', '2', '4', '100')]
cs = [census(x) for x in grid]
print('j =', d['j'], ' census (distinct z<0, distinct z>0, distinct non-real z) on the grid:')
for x, c in zip(grid, cs): print('   xi = %6s : %s' % (x, c))
for i in range(len(grid) - 1):
    if cs[i] != cs[i + 1]:
        lo, hi, cl, ch = grid[i], grid[i + 1], cs[i], cs[i + 1]
        for _ in range(14):
            mid = (lo + hi) / 2; cm = census(mid)
            if cm == cl: lo = mid
            elif cm == ch: hi = mid
            else:
                print('   (intermediate census %s at %s: more than one change in this cell; bracketing the first)' % (cm, mid)); hi, ch = mid, cm
        print('   D2 change %s -> %s in (%s, %s) ~ %.6f' % (cl, ch, lo, hi, float((lo + hi) / 2)))
