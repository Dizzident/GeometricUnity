#!/usr/bin/env python3
"""x686 s2: direct symbolic second variation of  S = int sqrt|g| (al Ric^2 + be R^2 + ga R + de)
on a constant-curvature background, compared with the hand-derived operators.  [exact symbolic identities]

Background chart: gbar = (1/(k z^2)) diag(sz, 1, 1, sw) in coordinates (z, x1, x2, w); K = -sz*k,
Riem = K (g g - g g), R = 12 K.  Criticality imposed: de = -6 ga K  (ga R + 2 de = 0).
 TT family     : h = eps F(z,w) (dx1 dx2 + dx2 dx1), F ARBITRARY  (checked transverse and traceless below).
 conformal fam.: g = gbar (1 + eps psi(z,w)), psi ARBITRARY.
The second-order Lagrangian is formed from the definition of curvature (no field equations used), then its
Euler-Lagrange expression in F (resp. psi) is compared with
 TT  : sqrt|gbar| gbar^11 gbar^22 [ (box - 2K)( ga_eff + 2 cw (box - 4K) ) h ]_12 ,
       cw = al/2, c2 = be + al/3, ga_eff = ga + 24 c2 K,   box = covariant tensor Laplacian
 conf: -3 sqrt|gbar| (ga - 6 c2 box)(box + 4K) psi .
Usage: s2_fluct.py sz sw   (each +1 or -1)
"""
import sys, sympy as sp
sz = int(sys.argv[1]); sw = int(sys.argv[2])
import os
MUT = int(os.environ.get('X686_MUT', '0'))   # negative controls: 1 wrong Weyl coefficient, 2 wrong second factor, 3 wrong c2
z, x1, x2, w, eps = sp.symbols('z x1 x2 w eps')
k = sp.symbols('k', positive=True)
al, be, ga = sp.symbols('alpha beta gamma')
X = [z, x1, x2, w]
K = -sz * k
de = -6 * ga * K
c2 = be + al / 3; cw = al / 2
if MUT == 1: cw = al
if MUT == 3: c2 = be + al / 4
ga_eff = ga + 24 * c2 * K
SHIFT = 3 if MUT == 2 else 4

def trunc(e, n=2):
    e = sp.expand(e)
    return sum(e.coeff(eps, i) * eps**i for i in range(n + 1))

def curvature(g, gi, n=2):
    T = (lambda e: trunc(e, n))
    Gam = [[[T(sum(gi[a, d] * (sp.diff(g[d, b], X[c]) + sp.diff(g[d, c], X[b]) - sp.diff(g[b, c], X[d]))
                   for d in range(4)) / 2) for c in range(4)] for b in range(4)] for a in range(4)]
    def Riem(a, b, c, d):   # R^a_{b c d}
        return T(sp.diff(Gam[a][d][b], X[c]) - sp.diff(Gam[a][c][b], X[d])
                 + sum(Gam[a][c][f] * Gam[f][d][b] - Gam[a][d][f] * Gam[f][c][b] for f in range(4)))
    Ric = sp.zeros(4, 4)
    for b in range(4):
        for d in range(b, 4):
            Ric[b, d] = T(sum(Riem(a, b, a, d) for a in range(4))); Ric[d, b] = Ric[b, d]
    Rs = T(sum(gi[a, b] * Ric[a, b] for a in range(4) for b in range(4)))
    RicUp = (gi * Ric).applyfunc(T)
    Ric2 = T(sum(RicUp[a, b] * RicUp[b, a] for a in range(4) for b in range(4)))
    return Gam, Ric, Rs, Ric2

def EL(L2, f):
    """Euler-Lagrange expression of a Lagrangian with up to second derivatives of f(z,w)."""
    names = {}
    ders = [(0, 0), (1, 0), (0, 1), (2, 0), (1, 1), (0, 2)]
    sub = {}
    for (i, j) in sorted(ders, key=lambda t: -(t[0] + t[1])):
        s = sp.Symbol(f'f_{i}{j}'); names[(i, j)] = s
        d = f
        if i: d = sp.diff(d, z, i)
        if j: d = sp.diff(d, w, j)
        sub[d] = s
    Ls = L2
    for (i, j) in sorted(ders, key=lambda t: -(t[0] + t[1])):
        d = f
        if i: d = sp.diff(d, z, i)
        if j: d = sp.diff(d, w, j)
        Ls = Ls.subs(d, names[(i, j)])
    assert not Ls.has(sp.Derivative), 'higher derivatives left'
    out = 0
    for (i, j) in ders:
        # explicit back-substitution
        e = sp.diff(Ls, names[(i, j)])
        for q in ders:
            d = f
            if q[0]: d = sp.diff(d, z, q[0])
            if q[1]: d = sp.diff(d, w, q[1])
            e = e.subs(names[q], d)
        if i: e = sp.diff(e, z, i)
        if j: e = sp.diff(e, w, j)
        out += (-1)**(i + j) * e
    return sp.expand(out)

a0 = 1 / (k * z**2)
gb = sp.diag(sz * a0, a0, a0, sw * a0)
gbi = gb.inv()
sqrtgb = a0**2            # |det|^(1/2)

# ---- background checks
Gam0, Ric0, R0, Ric20 = curvature(gb, gbi, 0)
assert sp.simplify(R0 - 12 * K) == 0 and all(sp.simplify(Ric0[i, j] - 3 * K * gb[i, j]) == 0 for i in range(4) for j in range(4))
print(f'case sz={sz} sw={sw}: background Ric = 3K g with K = {K}  [exact]')

def cov_d(Tn, rank):
    """covariant derivative of a (0,rank) tensor given as dict index-tuple -> expr; new index LAST."""
    import itertools
    out = {}
    for idx in itertools.product(range(4), repeat=rank):
        for c in range(4):
            e = sp.diff(Tn[idx], X[c])
            for pos in range(rank):
                for f in range(4):
                    if Gam0[f][c][idx[pos]] != 0:
                        j = list(idx); j[pos] = f
                        e -= Gam0[f][c][idx[pos]] * Tn[tuple(j)]
            out[idx + (c,)] = sp.expand(e)
    return out

def box(Tn, rank):
    import itertools
    d1 = cov_d(Tn, rank); d2 = cov_d(d1, rank + 1)
    return {idx: sp.expand(sum(gbi[c, c] * d2[idx + (c, c)] for c in range(4)))
            for idx in itertools.product(range(4), repeat=rank)}

# ---- TT family
F = sp.Function('F')(z, w)
h = {(i, j): sp.Integer(0) for i in range(4) for j in range(4)}
h[(1, 2)] = F; h[(2, 1)] = F
dh = cov_d(h, 2)
div = [sp.simplify(sum(gbi[c, c] * dh[(c, b, c)] for c in range(4))) for b in range(4)]
print('  TT family: trace = 0, divergence =', div, '[exact]')
assert all(d == 0 for d in div)
g = gb.copy(); g[1, 2] = eps * F; g[2, 1] = eps * F
gi = gbi.copy()
gi[1, 1] = (1 / a0) * (1 + eps**2 * F**2 / a0**2); gi[2, 2] = gi[1, 1]
gi[1, 2] = -eps * F / a0**2; gi[2, 1] = gi[1, 2]
assert all(trunc(e) == (1 if i == j else 0) for i, row in enumerate((g * gi).tolist()) for j, e in enumerate(row))
sq = sqrtgb * (1 - eps**2 * F**2 / (2 * a0**2))
assert trunc(sq**2 - (a0**4 - a0**2 * eps**2 * F**2)) == 0
_, Ric, Rs, Ric2 = curvature(g, gi)
Lag = trunc(sq * (al * Ric2 + be * Rs**2 + ga * Rs + de))
print('  O(eps) part of the Lagrangian density is a total derivative: EL of it =',
      sp.simplify(EL(Lag.coeff(eps, 1), F)), '[exact]')
el = EL(Lag.coeff(eps, 2), F)
def opA(T): b = box(T, 2); return {i: sp.expand(b[i] - 2 * K * T[i]) for i in T}
def opB(T): b = box(T, 2); return {i: sp.expand(ga_eff * T[i] + 2 * cw * (b[i] - SHIFT * K * T[i])) for i in T}
P = opA(opB(h))
others = [sp.simplify(P[i]) for i in P if i not in ((1, 2), (2, 1))]
pred = sp.expand(sqrtgb * gbi[1, 1] * gbi[2, 2] * P[(1, 2)])
diff = sp.simplify(el - pred)
print('  TT: EL(second-order Lagrangian) - predicted factorised operator =', diff, '[exact, F arbitrary]')
print('  TT: other components of the predicted operator all zero:', all(o == 0 for o in others))
print('  TT el has', len(sp.Add.make_args(el)), 'terms; 4th derivative present:', el.has(sp.Derivative(F, (z, 4))))
if not MUT: assert diff == 0

# ---- conformal family
psi = sp.Function('psi')(z, w)
g = gb * (1 + eps * psi)
gi = gbi * (1 - eps * psi + eps**2 * psi**2)
sq = sqrtgb * (1 + 2 * eps * psi + eps**2 * psi**2)
_, Ric, Rs, Ric2 = curvature(g, gi)
Lag = trunc(sq * (al * Ric2 + be * Rs**2 + ga * Rs + de))
print('  conformal: EL of the O(eps) part =', sp.simplify(EL(Lag.coeff(eps, 1), psi)), '[exact; criticality]')
el = EL(Lag.coeff(eps, 2), psi)
s0 = {(): psi}
b1 = box(s0, 0)[()]
u = sp.expand(b1 + 4 * K * psi)
b2 = box({(): u}, 0)[()]
pred = sp.expand(-3 * sqrtgb * (ga * u - 6 * c2 * b2))
diff = sp.simplify(el - pred)
print('  conformal: EL - [ -3 sqrt|g| (ga - 6 c2 box)(box + 4K) psi ] =', diff, '[exact, psi arbitrary]')
if not MUT: assert diff == 0
print('  OK' if not MUT else '  (negative control run)')
