#!/usr/bin/env python3
"""x673 S4: lifted base diffeomorphisms on the chiral background, lambda = 1/2, exact symbolic (sympy) in frame momentum p = kA and
polarisation e = A^-1 eps.  Z = e^{ik.b}[e^a e_a + i Sym_eta(e (x) p)] (x668/s13).  h = Lie_Z g_tot; Pi = projector on the traceless fibre W;
E = -(21/4) g + (3/2) g Pi  (E3A(F_B)_A = E_AB Gamma^B);  delta T_A = -(1/kappa)(1 +- Om^)[ (Lie_Z E)_AB - (1/2) E_A^C h_CB ] Gamma^B  (reading R6)."""
import sys, time
from fractions import Fraction as Fr
import sympy as sy
import geo
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
side = 'S'; G = geo.Geom(side); g = G.g; eta = G.eta
P('=== x673 S4 lifted diffeomorphisms, lambda 1/2, eta %s, Gram %s' % (eta, g))
p = sy.symbols('p0:4'); e = sy.symbols('e0:4'); I = sy.I
rat = lambda q: sy.Rational(Fr(q).numerator, Fr(q).denominator)
S4 = [[[G.B5[a][i][j] for j in range(4)] for i in range(4)] for a in range(20)]
def dL(A, f):
    if A < 4: return I * p[A] * f
    S = S4[A]; r = 0
    for a in range(4):
        r += sum(p[b] * rat(S[b][a]) for b in range(4)) * sy.diff(f, p[a])
        r -= sum(rat(S[a][b]) * e[b] for b in range(4)) * sy.diff(f, e[a])
    return r
def m_components(vec4, M4):
    Z = [sy.sympify(v) for v in vec4]
    Sm = [[(M4[i][j] + eta[i] * eta[j] * M4[j][i]) / 2 for j in range(4)] for i in range(4)]
    for i in range(4):
        for j in range(i + 1, 4): Z.append(Sm[i][j])
    for d in geo.DIAGS:
        Z.append(sum(d[i] * Sm[i][i] for i in range(4)) / sum(x * x for x in d))
    return [sy.expand(Z[a] / rat(geo.SC[a])) for a in range(14)]
Lam = [[[rat(G.Lam[A][C][D]) for D in range(14)] for C in range(14)] for A in range(14)]
def nabla(Z):
    return [[sy.expand(dL(A, Z[C]) + sum(Lam[A][C][D] * Z[D] for D in range(14))) for C in range(14)] for A in range(14)]     # nab[A][C] = (nabla_A Z)^C
Zt = m_components(list(e), [[0] * 4 for _ in range(4)])
nt = nabla(Zt); ht = [[sy.expand((g[B] * nt[A][B] + g[A] * nt[B][A]).subs({q: 0 for q in p})) for B in range(14)] for A in range(14)]
P('control, translations (k = 0): Lie_Z g_tot = 0:', all(x == 0 for r in ht for x in r))
Z = m_components(list(e), [[I * e[a] * p[b] for b in range(4)] for a in range(4)])
nab = nabla(Z)
h = [[sy.expand(g[B] * nab[A][B] + g[A] * nab[B][A]) for B in range(14)] for A in range(14)]
nz = [(A, B) for A in range(14) for B in range(A, 14) if h[A][B] != 0]
typ = lambda A: 'h' if A < 4 else ('t' if A == 13 else 'f')
kinds = {}
for (A, B) in nz: kinds[typ(A) + typ(B)] = kinds.get(typ(A) + typ(B), 0) + 1
degs = sorted(set(sum(m) for (A, B) in nz for m in sy.Poly(h[A][B], *p).monoms()))
P('h = Lie_Z g_tot: %d nonzero components (A<=B), blocks (h=horizontal, f=traceless fibre, t=trace) %s ; degrees in p: %s ; trace g^AB h_AB = %s' % (len(nz), kinds, degs, sy.factor(sy.expand(sum(h[A][A] / g[A] for A in range(14))))))
names = [''.join(str(x) for x in nm) for nm in G.names[:14]]
W = list(range(4, 13))
Pi = sy.diag(*[1 if a in W else 0 for a in range(14)])
nabM = sy.Matrix(14, 14, lambda C, A: nab[A][C])          # (nabla Z)^C_A
LamZ = sy.zeros(14, 14)
for A in range(14):
    if Z[A] != 0: LamZ += Z[A] * sy.Matrix(14, 14, lambda C, D: Lam[A][C][D])
LPi = (LamZ * Pi - Pi * LamZ - nabM * Pi + Pi * nabM).applyfunc(sy.expand)
hsharp = sy.Matrix(14, 14, lambda C, A: h[A][C] / g[C])   # h^C_A
claim = (LPi - Pi * hsharp * (sy.eye(14) - Pi)).applyfunc(sy.expand)
P('Lie_Z Pi = Pi h^sharp (1 - Pi) exactly (W is preserved by the lifted flow, its orthogonal complement is not):', claim == sy.zeros(14, 14), '; Lie_Z Pi != 0:', LPi != sy.zeros(14, 14))
gM = sy.diag(*g); hM = sy.Matrix(14, 14, lambda A, B: h[A][B])
E = -sy.Rational(21, 4) * gM + sy.Rational(3, 2) * gM * Pi
LE = (-sy.Rational(21, 4) * hM + sy.Rational(3, 2) * (hM * Pi + gM * LPi)).applyfunc(sy.expand)          # (Lie_Z E)_AB , E(X,Y) = ... g(X, Pi Y)
Emix = E * gM.inv()                                        # E_A^C
dE = (LE - sy.Rational(1, 2) * Emix * hM).applyfunc(sy.expand)    # coefficient of -(1/kappa)(1 +- Om^) theta^A Gamma^B (lower B)
nzd = [(A, B) for A in range(14) for B in range(14) if dE[A, B] != 0]
kd = {}
for (A, B) in nzd: kd[typ(A) + typ(B)] = kd.get(typ(A) + typ(B), 0) + 1
P('delta T = -(1/kappa)(1 +- Om^) dE_AB theta^A Gamma^B: %d nonzero dE_AB, blocks (form leg, Clifford leg): %s ; symmetric: %s' % (len(nzd), kd, dE == dE.T))
for (A, B) in nzd[:6]: P('    dE[%s,%s] = %s   (h = %s)' % (names[A], names[B], sy.factor(dE[A, B]), sy.factor(h[A][B])))
ratio = sorted(set(str(sy.nsimplify(sy.simplify(dE[A, B] / h[A][B]))) for (A, B) in nzd if h[A][B] != 0))
P('    dE_AB / h_AB takes the values %s by block: %s' % (ratio, {typ(A) + typ(B): str(sy.simplify(dE[A, B] / h[A][B])) for (A, B) in nzd if h[A][B] != 0}))
sub = {p[0]: 0, p[1]: 0, p[2]: 0}
P('    on the ray p = om theta^3: dE = %s' % {(names[A], names[B]): str(sy.factor(dE[A, B].subs(sub))) for (A, B) in nzd if dE[A, B].subs(sub) != 0})
# transverse-traceless helicity-two polarisation is not a diffeo; diffeo delta T vanishes iff ?
van = sy.solve([dE[A, B] for (A, B) in nzd], list(e), dict=True)
P('    delta T = 0 for all p only if e in %s  (non-affine fields always give delta T != 0)' % van)
P('RESULT: delta T has charge +-1 (same as T), so L(delta T) = kappa delta T + N delta T = kappa delta T = -(1 +- Om^) dE_AB theta^A Gamma^B != 0 [N kills charge +1: S2].')
open('out_s4_diffeo.txt', 'w').write('\n'.join(out) + '\n')
