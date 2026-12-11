#!/usr/bin/env python3
"""x673 S9: the EXACT k = 0 dilation sector (216 dims): modes t = |det A|^sig x (Aff(4)-invariant one-form), lambda = 1/2.
  P(sig) = sig A_I + D + A_T + kappa.   Members: E3C at T = 0 ; E3A at the small-displacement root (kappa = 100; rational centre of a float Newton solution).
Unitary shift: G (D) - (G D)^t = al G A_I, sig~ = sig + al/2;  det(sig~ GA_I + K0), K0 = sym part + kappa G, is a polynomial in z = sig~^2.
Exact: polynomial by integer Bareiss determinants at integer nodes + Lagrange interpolation; Sturm counts (sympy) of real / negative roots.
oscillatory exponent <=> z real negative."""
import sys, pickle, time, math
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x672')
from fractions import Fraction as Fr
import numpy as np, sympy as sy
import poly
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
t0 = time.time()
d = pickle.load(open('inv216_extra.pkl', 'rb')); AI = d['AI']; Gp = d['Gp']; deg = d['deg']; n = len(deg)
def mm(A, B):
    nz = [[(j, B[k][j]) for j in range(n) if B[k][j] != 0] for k in range(n)]
    C = [[Fr(0)] * n for _ in range(n)]
    for i in range(n):
        for k in range(n):
            a = A[i][k]
            if a != 0:
                for j, b in nz[k]: C[i][j] += a * b
    return C
def bareiss_det(M):
    m = len(M)
    if m == 0: return Fr(1)
    l = 1
    for r in M:
        for x in r: l = l * x.denominator // math.gcd(l, x.denominator)
    A = [[int(x * l) for x in r] for r in M]; sign = 1; prev = 1
    for k in range(m - 1):
        if A[k][k] == 0:
            sw = next((i for i in range(k + 1, m) if A[i][k] != 0), None)
            if sw is None: return Fr(0)
            A[k], A[sw] = A[sw], A[k]; sign = -sign
        pk = A[k][k]; Ak = A[k]
        for i in range(k + 1, m):
            Ai = A[i]; aik = Ai[k]
            A[i] = [0] * (k + 1) + [(pk * Ai[j] - aik * Ak[j]) // prev for j in range(k + 1, m)]
        prev = pk
    return Fr(sign * A[m - 1][m - 1], l ** m)
def components(mats):
    par = list(range(n))
    def f(a):
        while par[a] != a: par[a] = par[par[a]]; a = par[a]
        return a
    for M in mats:
        for i in range(n):
            for j in range(n):
                if M[i][j] != 0: par[f(i)] = f(j)
    comp = {}
    for i in range(n): comp.setdefault(f(i), []).append(i)
    return sorted(comp.values(), key=lambda c: (len(c), c[0]))
import importlib.util
spec = importlib.util.spec_from_file_location('clx', '/tmp/claude-1000/s/072839315055/scratchpad/x668/cl.py'); clx = importlib.util.module_from_spec(spec); spec.loader.exec_module(clx)
zs = sy.symbols('z')
def analyse(name, Gm, D, AIm, kappas, extra=None):
    """extra(kappa) -> additional algebraic matrix (operator level) or None"""
    GA = mm(Gm, AIm); GD = mm(Gm, D)
    anti = all(GA[i][j] == -GA[j][i] for i in range(n) for j in range(n))
    al = None
    for i in range(n):
        for j in range(n):
            if GA[i][j] != 0: al = (GD[i][j] - GD[j][i]) / GA[i][j]; break
        if al is not None: break
    okal = all(GD[i][j] - GD[j][i] == al * GA[i][j] for i in range(n) for j in range(n))
    P('--- %s: G A_I antisymmetric: %s ; G D - (G D)^t = al G A_I with al = %s exactly: %s  => sig~ = sig + (%s)' % (name, anti, al, okal, al / 2))
    Ksym = [[GD[i][j] - al / 2 * GA[i][j] for j in range(n)] for i in range(n)]
    for kap in kappas:
        K0 = [[Ksym[i][j] + kap * Gm[i][j] for j in range(n)] for i in range(n)]
        if extra is not None:
            GX = extra(kap)
            assert all(GX[i][j] == GX[j][i] for i in range(n) for j in range(n))
            K0 = [[K0[i][j] + GX[i][j] for j in range(n)] for i in range(n)]
        comps = components([GA, K0])
        tot = [0, 0, 0, 0, 0, 0]; lines = []
        for c in comps:
            m = len(c)
            A_ = [[GA[i][j] for j in c] for i in c]; K_ = [[K0[i][j] for j in c] for i in c]
            rk = np.linalg.matrix_rank(np.array([[float(x) for x in r] for r in A_])) if m > 1 else (1 if A_[0][0] != 0 else 0)
            nodes = list(range(0, rk + 2))
            vals = [bareiss_det([[A_[i][j] * s + K_[i][j] for j in range(m)] for i in range(m)]) for s in nodes]
            pol = sy.interpolate([(s, sy.Rational(v.numerator, v.denominator)) for s, v in zip(nodes, vals)], zs)      # polynomial in sig~ (variable named z here)
            pp = sy.Poly(pol, zs)
            assert all(mon[0] % 2 == 0 for mon in pp.monoms()), 'not even in sig~'
            q = sy.Poly(sum(cf * zs ** (mon[0] // 2) for mon, cf in pp.terms()), zs)        # q(z), z = sig~^2
            dq = q.degree() if not q.is_zero else -1
            sf = sy.Poly(sy.gcd(q, q.diff(zs)), zs).degree() == 0 if dq > 0 else True
            nneg = q.count_roots(-sy.oo, 0) if dq > 0 else 0; nreal = q.count_roots(-sy.oo, sy.oo) if dq > 0 else 0
            nzero = 1 if (dq > 0 and q.eval(0) == 0) else 0
            tot[0] += max(dq, 0); tot[1] += nneg - nzero; tot[2] += nreal - nneg; tot[3] += max(dq, 0) - nreal
            inK = clx.inertia_q(K_)
            kerA = clx.nullspace_q(A_) if m > 1 else ([[Fr(1)]] if A_[0][0] == 0 else [])
            inZ = clx.inertia_q([[sum(u[i] * K_[i][j] * v[j] for i in range(m) for j in range(m) if u[i] != 0 and v[j] != 0) for v in kerA] for u in kerA]) if kerA else (0, 0, 0)
            kre = (inK[0] - inZ[0], inK[1] - inZ[1])
            tot[4] += kre[0]; tot[5] += kre[1]
            lines.append('      block dim %3d (degrees %s): deg_z q = %d (exponents %d); distinct real roots z<0: %d, z=0: %d, z>0: %d ; squarefree: %s ; inertia K0 %s, on ker A_I %s -> Krein index of the dynamical part (+,-) = %s%s' % (
                m, sorted(set(int(deg[i]) for i in c)), dq, 2 * max(dq, 0), nneg - nzero, nzero, nreal - nneg, sf, inK, inZ, kre, ('' if dq > 2 else ' ; q = %s' % sy.factor(q.as_expr()))))
        P('    kappa = %s: blocks %s ; total exponents %d ; z-roots: negative real (oscillatory) %d, positive real (real exponents) %d, non-real or repeated (remaining) %d ; Krein index summed (+,-) = (%d,%d)   [%.0fs]' % (
            kap, [len(c) for c in comps], 2 * tot[0], tot[1], tot[2], tot[3], tot[4], tot[5], time.time() - t0))
        for l in lines: P(l)
tag = '1_2'
SC = poly.Sys(tag, 'E3C'); SA = poly.Sys(tag, 'E3A')
P('=== x673 S9 dilation sector (216), lambda 1/2')
Gt = [[Gp[i][j] * (-1) ** int(deg[j]) for j in range(n)] for i in range(n)]
analyse('E3C at T = 0, twisted form G x (-1)^deg', Gt, SC.M, AI['E3C'], [Fr(1), Fr(5), Fr(100)])
# E3A small-displacement root at kappa = 100
kap = 100.0; T = -SA.cf / kap
for it in range(50):
    F = SA.F(T, kap); T = T - np.linalg.solve(SA.J(T, kap), F)
Tq = [Fr(float(x)).limit_denominator(10 ** 30) if abs(x) > 1e-18 else Fr(0) for x in T]
res = SA.Fx(Tq, Fr(100)); P('E3A root at kappa = 100 (float Newton, rationalised centre): |T|_max = %.6f, nonzero coords %d, exact residual at the centre max |Upsilon| = %.3e ; first-order value -c/kappa max dev %.3e' % (
    max(abs(float(x)) for x in Tq), sum(1 for x in Tq if x != 0), max(abs(float(x)) for x in res), max(abs(float(Tq[i]) + SA.cf[i] / 100) for i in range(n))))
def HessAlg(kap_):
    """action-first algebraic Hessian form (reading R5): (1/3)[G N1 + (G N1)^t + G N1'],  N1 = O(T^. + .^T) = 2Q(T,.),  <s,N1' t> = <T, 2Q(s,t)>"""
    N1 = [[Fr(0)] * n for _ in range(n)]
    GT = [sum(Gp[k][i] * Tq[i] for i in range(n) if Tq[i] != 0) for k in range(n)]
    Np = [[Fr(0)] * n for _ in range(n)]
    for k in range(n):
        for (a, b), co in SA.Qx[k].items():
            if Tq[a] != 0: N1[k][b] += co * Tq[a]
            if Tq[b] != 0: N1[k][a] += co * Tq[b]
            if GT[k] != 0:
                Np[a][b] += GT[k] * co; Np[b][a] += GT[k] * co
    GN = mm(Gp, N1)
    symN = all(GN[i][j] == GN[j][i] for i in range(n) for j in range(n))
    P('    equation-first algebraic part O(T^. + .^T): G N1 symmetric: %s  (if False the linearised EQUATION is not a symmetric operator: criteria not applicable to it; the action-first Hessian is used below)' % symN)
    return [[(GN[i][j] + GN[j][i] + Np[i][j]) / 3 for j in range(n)] for i in range(n)]
analyse('E3A at the small-displacement root (centre), gl form, ACTION-FIRST Hessian', Gp, SA.M, AI['E3A'], [Fr(100)], extra=HessAlg)
P('done %.0fs' % (time.time() - t0))
open('out_s9_dilation.txt', 'w').write('\n'.join(out) + '\n')
