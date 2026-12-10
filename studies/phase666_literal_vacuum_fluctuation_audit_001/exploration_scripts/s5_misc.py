#!/usr/bin/env python3
"""x667 miscellaneous exact items:
 (a) theory II, second-order form |Lambda t|^2: Lambda^+ G Lambda = G Lambda^2 (Lambda is G-self-adjoint), so every shell of the
     first-order operator is a double root with a Jordan chain of length 2: checked on the reduced hook / form blocks.
 (b) size of the next computation: dimension of V^{so(3)} and V^{so(1,2)} (stabiliser of a point and of a non-null
     X-momentum: the generic Mackey sector of the affine group), by the weight formula.
 (c) flat-limit (c = 312) numbers and the E3A symbol coefficients.
"""
import sys, re, math
from fractions import Fraction as Fr
import sympy as sy
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
cs, us = sy.symbols('c u')
# ---------- (a)
P('(a) theory II second-order: reduced blocks E(u) with G E symmetric; P2 = G E^2')
k = 1; nu1, nu2 = -48, -4                      # hook pair k=1 of N1
s_ = sy.Symbol('s')
E = sy.Matrix([[nu1 - cs, -2 * s_], [2 * s_, nu2 - cs]])       # positive-norm axis, eps=+1 real form: u = s^2 ... det = (nu1-c)(nu2-c)+4u
d = sy.factor(E.det().subs(s_ ** 2, us)); P('   hook k=1: det E =', d)
u0 = sy.solve(d, us)[0]
for cval in (100, 250):
    Ev = E.subs(cs, cval); s0 = sy.sqrt(u0.subs(cs, cval)) if u0.subs(cs, cval) > 0 else None
    # use the negative-norm axis form if u0<0: E = [[m1, 2s],[2s... ]] same determinant with u=-s^2: emulate by complex s
    s0 = sy.sqrt(u0.subs(cs, cval))
    E0 = Ev.subs(s_, s0)
    E2 = (E0 * E0).applyfunc(sy.simplify)
    P('   c=%d: shell u0 = %s ; rank E(u0) = %d ; rank E(u0)^2 = %d ; det(E^2) vanishes to order 2 in u ; trace E(u0) = %s  => one Jordan chain of length 2 for P2 = G E^2 (kernel 1, root multiplicity 2): %s'
      % (cval, u0.subs(cs, cval), E0.rank(), E2.rank(), sy.simplify(E0.trace()), E0.rank() == 1 and E2.rank() == 1))
# ---------- (b)
def lam_weights(wts):
    cur = {(0, 0): 1}
    for wv in wts:
        new = dict(cur)
        for (k_, a), mlt in cur.items():
            kk = (k_ + 1, a + wv); new[kk] = new.get(kk, 0) + mlt
        cur = new
    return cur
w3 = [0, 1, 0, -1, 1, 0, -1, 2, 1, 0, -1, -2, 0, 0]        # so(3) weights of m: e_0; e_i; S_0i; 5 of S_ij; trace of S_ij; I
lam = lam_weights(w3); res = {}
for (k_, a), mlt in lam.items():
    for wv in w3:
        wt = a + wv
        if wt == 0: res[k_] = res.get(k_, 0) + mlt
        if wt == 1: res[k_] = res.get(k_, 0) - mlt
dims = [res.get(k_, 0) for k_ in range(15)]
P('(b) dim V^{so(3)} by Clifford degree (weight formula N(0) - N(1)):', dims, ' total', sum(dims))
P('    (same complexified count for the stabiliser so(1,2) of a spacelike X-momentum). Compare dim V^{so(1,3)} = 216, dim V^{so(2,3)} = 8.')
lam0 = {}
for (k_, a), mlt in lam.items():
    if a == 0: lam0[k_] = lam0.get(k_, 0) + mlt
    if a == 1: lam0[k_] = lam0.get(k_, 0) - mlt
P('    dim (Lambda^k m)^{so(3)}:', [lam0.get(k_, 0) for k_ in range(15)], ' total', sum(lam0.values()))
# ---------- (c)
for eps in (1,):
    txt = open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s3b_eps%d.txt' % eps).read()
    for th, part in (('I', txt.split('THEORY II')[0]), ('II', txt.split('THEORY II')[1])):
        tab = part.split('SHELL TABLE')[1].split('ALGEBRAIC DIRECTIONS')[0].strip().split('\n')[2:]
        P('(c) theory %s, flat limit c = 312 (exact for the flat displaced vacuum): shell values u/x0^2 (eps=+1; opposite sign for eps=-1), multiplicity, T0->0 coefficient' % th)
        vals = []
        for line in tab:
            parts = [x.strip() for x in line.split('|')]
            if len(parts) < 4: continue
            f = sy.sympify(parts[3]); v = f.subs(cs, 312); lim = sy.limit(f / cs ** 2, cs, sy.oo)
            vals.append((parts[0].split(' [')[0], parts[1], int(parts[2]), v, lim))
            P('     %-14s %s x%-6d  f(312) = %-22s = %-12.6g   kappa-dominated limit (x0 -> 0): u = %s (kappa/n_E)^2 [eps=+1], opposite sign for eps=-1' % (vals[-1][0], parts[1], int(parts[2]), v, float(v), lim))
        h = [v for v in vals if v[0].startswith('hook')]
        P('     hook-shell ratios f_k(312)/f_1(312):', ', '.join(str(sy.nsimplify(x[3] / h[0][3])) for x in h))
        P('     states with f(312) > 0: %d ; < 0: %d' % (sum(x[2] for x in vals if x[3] > 0), sum(x[2] for x in vals if x[3] < 0)))
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s5_misc.txt', 'w').write('\n'.join(out) + '\n')
