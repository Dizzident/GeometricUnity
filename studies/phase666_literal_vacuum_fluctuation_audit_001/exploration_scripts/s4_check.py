#!/usr/bin/env python3
"""x667 S4 independent checks of the curved-space operator C = sum_m sigma(theta^m) rho(Lambda(e_m)) (exact):
 (1) E3A(F_B)_j = -eps (15/2) Gamma_j in this frame (background equation coefficient), F_ab = (1/(4 eps)) R_cdab G^c G^d.
 (2) for an so(1,3)-invariant Clifford field eps0 (here Gamma_I', and G_0 G_1 G_2 G_3):
        D (d_B (f eps0)) = f * E3A([F_B, eps0])          (d_B d_B = curvature)
     i.e. with tau_a = d tau (x) eps0, tau_b = nabla eps0:   A tau_a = 0,  C tau_a + A tau_b = 0,  C tau_b = E3A(rho(R) eps0).
     The last identity is quadratic in Lambda on the left and uses the curvature R on the right: it fixes the normalisation of C.
usage: s4_check.py eps"""
import sys, math
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import cl, geom, ref
from cl import NAX, NM, DIM
eps = int(sys.argv[1]) if len(sys.argv) > 1 else 1
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
G = geom.Geom(); g = G.g
P('=== x667 S4 checks, eps=%+d, Gram %s' % (eps, g))
R = ref.RefCl(g, eps)
sc = G.scale
def Rmat(a, b):
    M = G.R[a, b]
    return [[Fr(M[c, d]) * sc[a] * sc[b] * sc[d] / sc[c] for d in range(14)] for c in range(14)]
# (1) F_B and E3A(F_B)
F = {}
for a in range(14):
    for b in range(a + 1, 14):
        Rm = Rmat(a, b); acc = {}
        for c in range(14):
            for d in range(14):
                if c != d and Rm[c][d] != 0:
                    term = R.mul(R.gam(c), R.gam(d))
                    acc = R.add(acc, {k: v * Rm[c][d] / g[d] / (4 * eps) for k, v in term.items()})
        F[(a, b)] = acc
O = R.E3A(F)
ratios = set()
for j in range(14):
    assert set(O[j].keys()) <= {1 << j}, 'not proportional to Gamma_j'
    ratios.add(O[j].get(1 << j, Fr(0)))
P('(1) E3A(F_B)_j = alpha_B Gamma_j with alpha_B in', ratios, ' ; expected -eps*15/2 =', Fr(-15 * eps, 2))
# covariance: [F_ab, Gamma_c] = Gamma_d R^d_c
okc = True
for (a, b) in [(0, 1), (0, 4), (4, 7), (2, 13), (10, 12)]:
    Rm = Rmat(a, b)
    for c in range(14):
        lhs = R.comm(F[(a, b)], R.gam(c)); rhs = {}
        for d in range(14):
            if Rm[d][c] != 0: rhs[1 << d] = Rm[d][c]
        if lhs != rhs: okc = False
P('    [F_ab, Gamma_c] = Gamma_d R(e_a,e_b)^d_c on sample pairs:', okc)
# (2) curvature identity through the fast machinery
C = cl.Cl(g, eps)
St = {c: C.S_tilde(c) for c in (0, 1, 2, 3, 13)}
Xint = [geom.Geom.int_scaled(G.Lam[m]) for m in range(4)]
rhoX = [geom.rho_sparse(Xint[m][0]) for m in range(4)]
def clifford_rho(A, X):
    """derivation action of the so(g) matrix A (A[d][c] = A^d_c) on a Clifford element X (dict): [s(A), X]"""
    outv = {}
    for J, v in X.items():
        for c in range(14):
            if not (J >> c) & 1: continue
            for d in range(14):
                if (J >> d) & 1 or A[d][c] == 0: continue
                lo, hi = min(c, d), max(c, d)
                between = ((1 << hi) - 1) & ~((1 << (lo + 1)) - 1)
                sgn = -1 if bin(J & between).count('1') & 1 else 1
                K = J ^ (1 << c) ^ (1 << d)
                outv[K] = outv.get(K, 0) + sgn * A[d][c] * v
    return {k: v for k, v in outv.items() if v != 0}
def lower_from_sparse(y, scale):
    """y: dense lower-component vector (int) -> list of 14 dicts with Fractions / scale"""
    T = [dict() for _ in range(14)]
    for idx in np.nonzero(y)[0]:
        b, J = divmod(int(idx), NM); T[b][J] = Fr(int(y[idx])) / scale
    return T
for name, eps0 in (('Gamma_I\'', {1 << 13: Fr(1)}), ('G_0 G_1 G_2 G_3', {0b1111: Fr(1)}), ('G_I\' G_0 G_1 G_2 G_3', {0b1111 | (1 << 13): Fr(1)})):
    # invariance of eps0 under so(1,3)
    assert all(not clifford_rho(G.K[k], eps0) for k in range(6))
    # tau_b = nabla eps0 : lower comps (tau_b)_m = [s(Lambda_m), eps0], m = 0..3 ; upper comps t^m = (tau_b)_m / g_m
    tb_low = [clifford_rho(G.Lam[m], eps0) if m < 4 else {} for m in range(14)]
    # RHS: E3A(omega), omega_ab = rho(R(e_a,e_b)) eps0
    om = {(a, b): clifford_rho(Rmat(a, b), eps0) for a in range(14) for b in range(a + 1, 14)}
    rhs = R.E3A(om)
    # LHS via fast machinery: common denominator for the upper components of tau_b
    den = 1
    for m in range(14):
        for v in tb_low[m].values(): den = den * (v / g[m]).denominator // math.gcd(den, (v / g[m]).denominator)
    vec = np.zeros(DIM, dtype=np.int64)
    for m in range(14):
        for J, v in tb_low[m].items(): vec[m * NM + J] = int(v / g[m] * den)
    acc = [dict() for _ in range(14)]
    for m in range(4):
        y = St[m] @ (rhoX[m] @ vec)                      # lower comps, scaled by den * D_m ; needs factor 1/g_m
        part = lower_from_sparse(y, den * Xint[m][1] * g[m])
        for j in range(14): acc[j] = R.add(acc[j], part[j])
    ok3 = all(acc[j] == rhs[j] for j in range(14))
    nz = sum(len(x) for x in rhs)
    # middle identity: C tau_a + A tau_b = 0, tau_a = d tau (x) eps0 = theta^{I'} (x) eps0 (lower comp 13), upper comp = eps0/g_I
    den2 = 1
    for v in eps0.values(): den2 = den2 * (v / g[13]).denominator // math.gcd(den2, (v / g[13]).denominator)
    va = np.zeros(DIM, dtype=np.int64)
    for J, v in eps0.items(): va[13 * NM + J] = int(v / g[13] * den2)
    Ata = St[13] @ va
    Cta = [dict() for _ in range(14)]
    for m in range(4):
        part = lower_from_sparse(St[m] @ (rhoX[m] @ va), den2 * Xint[m][1] * g[m])
        for j in range(14): Cta[j] = R.add(Cta[j], part[j])
    Atb = lower_from_sparse(St[13] @ vec, den * g[13])
    ok2 = all(R.add(Cta[j], Atb[j]) == {} for j in range(14))
    P('(2) eps0 = %-22s: A tau_a = 0: %s ; C tau_a + A tau_b = 0: %s ; C tau_b = E3A(rho(R) eps0): %s  (nonzero components on the right: %d)' % (name, not Ata.any(), ok2, ok3, nz))
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s4_check_eps%d.txt' % eps, 'w').write('\n'.join(out) + '\n')
