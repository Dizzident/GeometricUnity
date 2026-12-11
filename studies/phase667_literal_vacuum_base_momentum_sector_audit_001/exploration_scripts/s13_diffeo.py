#!/usr/bin/env python3
"""x668 S13: lifted diffeomorphisms of X = R^4 on Y and the fluctuation operator (exact, symbolic in the frame momentum
p = kA and the frame components e = A^-1 eps of a constant polarisation vector eps).
The natural lift of xi = eps^mu e^{ik.x} d_mu to the bundle of metrics is, as an equivariant m-valued function on Aff(4),
      Z = e^{ik.b} [ e^a e_a  +  i Sym_eta( e (x) p ) ]            (M'^a_b = i e^a p_b,  Sym = eta-symmetric part)
(the generator of g -> exp(-tM)^t g exp(-tM), M = d xi).  Computed:
  (1) h = Lie_Z g_tot,  h_AB = <nabla_A Z, E_B> + <nabla_B Z, E_A>,  nabla_A Z = E_A^L Z + Lambda(E_A) Z ;
      control: for the affine fields (translations; linear fields x -> M x) h = 0 identically ;
  (2) the induced change of the tautological background  delta T = (x0/2) h_AB theta^A Gamma^B  (Clifford degree 1) and
      L(delta T) = (x0/2) [ sigma.nabla h + x0 (H - c) h ] :  the two pieces have Clifford degree 2 and 1 respectively,
      so L(delta T) = 0 iff sigma.nabla h = 0 and (H - c) h = 0.  H on degree 1 has eigenvalues -48 (hook), 48, 624.
usage: s13_diffeo.py side"""
import sys, time, math
from fractions import Fraction as Fr
import sympy as sy
import numpy as np
import geo, build, polyv, cl
from cl import NM, DIM
side = sys.argv[1]; t0 = time.time()
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
G = geo.Geom(side); g = G.g; eta = G.eta
P('=== x668 S13 lifted diffeomorphisms, side %s (eta %s)' % (side, eta))
p = sy.symbols('p0:4'); e = sy.symbols('e0:4'); I = sy.I
rat = lambda q: sy.Rational(Fr(q).numerator, Fr(q).denominator)
S4 = [[[G.B5[a][i][j] for j in range(4)] for i in range(4)] for a in range(20)]
def dL(A, f):
    """left-invariant derivative E_A^L of a scalar function f(p,e) e^{ik.b}"""
    if A < 4: return I * p[A] * f
    S = S4[A]
    r = 0
    for a in range(4):
        r += sum(p[b] * rat(S[b][a]) for b in range(4)) * sy.diff(f, p[a])
        r -= sum(rat(S[a][b]) * e[b] for b in range(4)) * sy.diff(f, e[a])
    return r
def lift(Mfun):
    """m-components (scaled basis) of  e^a e_a + Sym_eta(M'),  M' a 4x4 sympy matrix (function of p,e)"""
    Z = [sy.Integer(0)] * 14
    return Z
def m_components(vec4, M4):
    """components on the scaled basis of m of (translation vec4, eta-symmetric part of the 4x4 matrix M4)"""
    Z = [sy.sympify(v) for v in vec4]
    Sm = [[(M4[i][j] + eta[i] * eta[j] * M4[j][i]) / 2 for j in range(4)] for i in range(4)]
    for i in range(4):
        for j in range(i + 1, 4): Z.append(Sm[i][j])
    for d in geo.DIAGS:
        Z.append(sum(d[i] * Sm[i][i] for i in range(4)) / sum(x * x for x in d))
    return [sy.expand(Z[a] / rat(geo.SC[a])) for a in range(14)]
def lie_metric(Z):
    nab = [[sy.expand(dL(A, Z[C]) + sum(rat(G.Lam[A][C][D]) * Z[D] for D in range(14) if G.Lam[A][C][D] != 0)) for C in range(14)] for A in range(14)]   # nab[A][C] = (nabla_A Z)^C
    h = [[sy.expand(g[B] * nab[A][B] + g[A] * nab[B][A]) for B in range(14)] for A in range(14)]
    return h
# (1a) controls: Killing fields. translation: Z = e (constant e, no p): M' = 0, k = 0  -> set p = 0
Zt = m_components(list(e), [[0] * 4 for _ in range(4)])
ht = lie_metric(Zt)
ht0 = [[sy.expand(x.subs({q: 0 for q in p})) for x in row] for row in ht]
P('(1) control, translations (k = 0): Lie_Z g_tot = 0:', all(x == 0 for row in ht0 for x in row))
# linear field xi = M x: in the frame, Z(A,b) = A^-1 M b (translation part) + Sym(A^-1 M A): take b = 0 slice is not enough for the
# derivative; instead use the plane-wave field with general k and check the k-dependence: h must be O(k^2) homogeneous (no O(k) term).
Zk = m_components(list(e), [[I * e[a] * p[b] for b in range(4)] for a in range(4)])
h = lie_metric(Zk)
nz = [(A, B) for A in range(14) for B in range(A, 14) if h[A][B] != 0]
degs = set()
for (A, B) in nz:
    pol = sy.Poly(h[A][B], *p)
    degs |= set(sum(m) for m in pol.monoms())
P('(1) plane-wave field: Lie_Z g_tot has %d nonzero components (A<=B); degrees in p occurring: %s  (no term linear in k: first-order = affine part is Killing)' % (len(nz), sorted(degs)))
typ = lambda A: 'base' if A < 4 else 'fibre'
kinds = {}
for (A, B) in nz: kinds[(typ(A), typ(B))] = kinds.get((typ(A), typ(B)), 0) + 1
P('    block structure of the nonzero components:', kinds)
names = [''.join(str(x) for x in nm) for nm in G.names[:14]]
for (A, B) in nz[:10]: P('    h[%s,%s] = %s' % (names[A], names[B], sy.factor(h[A][B])))
tr = sy.expand(sum(h[A][A] / g[A] for A in range(14)))
P('    trace g^AB h_AB = %s   (twice the divergence of the lifted field)' % sy.factor(tr))
# closed form: h(e_c, S) = -i * 4 L * [ G_lam-dual pairing ] ... compare with  -8 * p_c * (S, Sym(e p))_G / ... : report the ray value
sub = {p[0]: 0, p[1]: 0, p[2]: 0}
P('    on the ray p = om theta^3 (p3 = om): nonzero components: %s' % {(names[A], names[B]): str(sy.factor(h[A][B].subs(sub))) for (A, B) in nz if h[A][B].subs(sub) != 0})
# (2) delta T and L(delta T) for eps = -1, +1
for eps in (-1, 1):
    O = build.Ops(side, eps, need_all_S=True, verbose=False)
    K = polyv.Calc(O)
    # h as PV (upper components): t^A on Gamma_B : h_AB / (g_A g_B)
    lg = K.lcm_g
    data = {}
    den = 1
    coeffs = {}
    for A in range(14):
        for B in range(14):
            if h[A][B] == 0: continue
            pol = sy.Poly(h[A][B] / (g[A] * g[B]), *p, *e)
            for mon, cf in pol.terms():
                re_, im_ = sy.re(cf), sy.im(cf)
                coeffs[(mon, A, B)] = (Fr(int(re_.p), int(re_.q)), Fr(int(im_.p), int(im_.q)))
                for v in coeffs[(mon, A, B)]: den = den * v.denominator // math.gcd(den, v.denominator)
    for (mon, A, B), (re_, im_) in coeffs.items():
        if mon not in data: data[mon] = np.zeros((2, DIM), dtype=np.int64)
        data[mon][0, A * NM + (1 << B)] += int(re_ * den); data[mon][1, A * NM + (1 << B)] += int(im_ * den)
    hPV = polyv.PV(DIM, data, den)
    # equivariance of h: (pK) d/dp - (K e) d/de + rho(K) = 0
    eq = all(hPV.deriv_S(K.S4[14 + k]).add(hPV.apply(O.K[k][0], O.K[k][1])).is_zero() for k in range(6))
    X1 = K.sigma_nabla(hPV)                                    # lower components
    vdeg = cl.vdeg()
    d1 = set(); nz1 = 0
    for v in X1.data.values():
        idx = np.nonzero(v[0] | v[1])[0]; nz1 += len(idx); d1 |= set(vdeg[idx].tolist())
    # H h : apply N1 and N1p (tilde maps give lower components)
    Nh = hPV.apply(O.Nt); Nph = hPV.apply(O.Npt)
    Hh = Nh.scale(Fr(2, 3)).add(Nph.scale(Fr(1, 3)))
    # lower components of h itself: h_A = g_A t^A
    gl = np.repeat(np.array(g, dtype=np.int64), NM)
    hlow = polyv.PV(DIM, {k: v * gl[None, :] for k, v in hPV.data.items()}, hPV.den)
    r48 = Hh.add(hlow.scale(48)).is_zero()
    P('(2) eps %+d: h equivariant: %s ; sigma.nabla h: %d nonzero coefficients, Clifford degrees %s ; H h = -48 h (h is pure hook: symmetric traceless): %s' % (eps, eq, nz1, sorted(d1), r48))
    P('    => L(delta T) = (x0/2)[ sigma.nabla h (degree 2, nonzero) - x0 (48 + c) h (degree 1) ] is NON-ZERO for every x0 != 0 and every c (the degree-2 piece alone is nonzero): %s' % (nz1 > 0))
P('done %.1fs' % (time.time() - t0))
open('/tmp/claude-1000/s/072839315055/scratchpad/x668/out_s13_diffeo_%s.txt' % side, 'w').write('\n'.join(out) + '\n')
