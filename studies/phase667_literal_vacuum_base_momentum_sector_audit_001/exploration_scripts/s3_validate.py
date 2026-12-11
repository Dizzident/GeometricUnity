#!/usr/bin/env python3
"""x668 S3: exact validation of the reduced first-order operator on modes e^{ik.x} Psi(kA) (Gaussian-rational polynomial
identities in the frame momentum p; all 229376 components).
 (A) equivariance of the test fields:  (pK).d/dp eps0 + [s(K), eps0] = 0 for the six isotropy generators;
 (B) d_B d_B = F_B :   sum_A sigma(theta^A) nabla_A (d_B eps0)  ==  E3A( rho(R) eps0 )
     with nabla_m = i p_m + rho(Lambda_m), nabla_S = (pS).d/dp : this fixes the relative normalisation of the base-momentum
     term, the fibre-derivative term and the connection term (the mixed commutators [S^L, e_m^L] = (S e_m)^L enter);
 (C) ray gauge: for the covariant field Psi = d_B eps0, the general operator restricted to p = om theta^3 equals
        A_nu om d/dom + i om B + C + kap * C_K   on the ray function, with kap = +1/2  (and fails for kap = -1/2, 0, 1);
     also Psi(om theta^3) is annihilated by rho(K_01), rho(K_02), rho(K_12).
usage: s3_validate.py side eps"""
import sys, time, math
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import cl, geo, build, polyv
from cl import NAX, NM, DIM
from polyv import PV
t0 = time.time()
side = sys.argv[1]; eps = int(sys.argv[2])
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
O = build.Ops(side, eps, need_all_S=True)
G = O.G; g = O.g; eta = G.eta
K = polyv.Calc(O)
P('=== x668 S3 validation, side %s eps %+d' % (side, eps))
def key(*n):
    k = [0] * 8
    for i, x in enumerate(n): k[i] = x
    return tuple(k)
def cl_poly(terms, den=1):
    """terms: list of (exponents(4), monomial mask J, integer coeff)"""
    data = {}
    for ex, J, cf in terms:
        k = key(*ex)
        if k not in data: data[k] = np.zeros((2, NM), dtype=np.int64)
        data[k][0, J] += cf
    return PV(NM, data, den)
# eps1 = p-slash = sum_a p_a eta^aa Gamma_a
e1 = cl_poly([(tuple(1 if i == a else 0 for i in range(4)), 1 << a, eta[a]) for a in range(4)])
# eps2 = p-slash Gamma_I'
e2 = cl_poly([(tuple(1 if i == a else 0 for i in range(4)), (1 << a) | (1 << 13), eta[a]) for a in range(4)])
# eps3 = Gamma(N_p), N_p = eta^-1 p^t p  (eta-symmetric matrix N^a_b = eta^aa p_a p_b), expanded on the scaled basis of Sym
terms = []; den3 = 1
cc = {}
for a in range(4):
    for b in range(4):
        Nm = [[Fr(0)] * 5 for _ in range(5)]; Nm[a][b] = Fr(eta[a])
        co = geo.coords(Nm, eta)          # coords() takes the eta-symmetric part itself (axes 4..13); the so-part cancels in the sum
        ex = [0] * 4; ex[a] += 1; ex[b] += 1
        for ax in range(4, 14):
            v = co[ax] / geo.SC[ax]
            if v != 0: cc[(tuple(ex), ax)] = cc.get((tuple(ex), ax), Fr(0)) + v
for v in cc.values(): den3 = den3 * v.denominator // math.gcd(den3, v.denominator)
e3 = cl_poly([(ex, 1 << ax, int(v * den3)) for (ex, ax), v in cc.items() if v != 0], den3)
# eps4 = xi * p-slash, xi = sum eta^aa p_a^2
t4 = []
for a in range(4):
    for b in range(4):
        ex = [0] * 4; ex[a] += 1; ex[b] += 2
        t4.append((tuple(ex), 1 << a, eta[a] * eta[b]))
e4 = cl_poly(t4)
tests = [('p-slash', e1), ('p-slash Gamma_I', e2), ('Gamma(p.p)', e3), ('xi p-slash', e4)]
Kc = [geo.cl_rho_sparse(geo.int_scaled(G.K[k])[0]) for k in range(6)]
Kd = [geo.int_scaled(G.K[k])[1] for k in range(6)]
allok = True
store = {}
for name, e0 in tests:
    eq = all(e0.deriv_S(K.S4[14 + k]).add(e0.apply(Kc[k], Kd[k])).is_zero() for k in range(6))
    t = K.dB(e0)
    lhs = K.sigma_nabla(t)
    rhs = K.E3A_curv(e0)
    okB = lhs.equals(rhs)
    nzl = sum(int(np.count_nonzero(v)) for v in lhs.data.values()); nzt = sum(int(np.count_nonzero(v)) for v in t.data.values())
    P('(A,B) eps0 = %-16s equivariant: %s ; d_B eps0 has %d nonzero coefficients ; sigma.nabla(d_B eps0) == E3A(rho(R) eps0): %s  (%d nonzero coefficients on each side)' % (name, eq, nzt, okB, nzl))
    allok &= eq and okB
    store[name] = (t, lhs)
# (C) ray gauge
nuS, nuD = O.sigma_tilde(G.nu)
th3 = [Fr(0)] * 14; th3[3] = Fr(1)
BS, BD = O.sigma_tilde(th3)
rhoK = O.K
for name, e0 in tests:
    t, lhs = store[name]
    ray, den = t.restrict_ray()
    # stabiliser invariance of the ray function
    inv = all(not (rhoK[k][0] @ v[c]).any() for k in (0, 1, 3) for v in ray.values() for c in (0, 1))
    genray, gden = lhs.restrict_ray()
    res = {}
    for kap in (Fr(1, 2), Fr(-1, 2), Fr(0), Fr(1)):
        acc = PV(DIM)
        for n3, v in ray.items():
            F = PV(DIM, {key(0, 0, 0, n3): v}, den)
            # A_nu om d/dom
            if n3 > 0: acc = acc.add(F.apply(nuS, nuD).scale_int(n3))
            # i om B
            acc = acc.add(F.mul_var(3).mul_i().apply(BS, BD))
            # C
            for m in range(4):
                M, D = O.Lam[m]
                acc = acc.add(F.apply(M, D).apply(O.St[m] * (K.lcm_g // g[m]), K.lcm_g))
            # kap C_K, C_K = sum_i sigma(theta^{S_i3}) rho(K_i3)
            if kap != 0:
                for (ax, kk) in ((6, 2), (8, 4), (9, 5)):
                    M, D = rhoK[kk]
                    acc = acc.add(F.apply(M, D).apply(O.St[ax] * (K.lcm_g // g[ax]), K.lcm_g).scale(kap))
        gen = PV(DIM, {key(0, 0, 0, n3): v for n3, v in genray.items()}, gden)
        res[kap] = acc.equals(gen)
    P('(C) Psi = d_B(%-16s): ray function stab-invariant: %s ; general operator on the ray == ray-gauge operator with kap = 1/2: %s ; with kap = -1/2, 0, 1: %s' %
      (name, inv, res[Fr(1, 2)], [res[Fr(-1, 2)], res[Fr(0)], res[Fr(1)]]))
    allok &= inv and res[Fr(1, 2)]
P('ALL VALIDATIONS PASS:', allok, ' (%.1fs)' % (time.time() - t0))
open('/tmp/claude-1000/s/072839315055/scratchpad/x668/out_s3_validate_%s_eps%d.txt' % (side, eps), 'w').write('\n'.join(out) + '\n')
