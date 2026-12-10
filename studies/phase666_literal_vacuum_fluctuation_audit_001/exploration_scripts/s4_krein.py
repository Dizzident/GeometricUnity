#!/usr/bin/env python3
"""x667 S4: residue (Krein) signs of the oscillatory roots of the EXACT homogeneous-sector pencil.
For s~ = i w (w real) the form  H(w) = B_Cs + x0 B_M + i w B_A  is Hermitian.  At each root w_j = sqrt(-z~_j) one
eigenvalue of H crosses zero; the direction of the crossing (as w increases) is the sign of the residue form.
Exact: inertia of H at rational w between consecutive roots (Schur complement on the even block + real embedding,
congruence diagonalisation over Q).  x0 must be rational (rho a rational square).
usage: s4_krein.py eps theory x0"""
import sys, time, math
from fractions import Fraction as Fr
import sympy as sy
import s4lib, cl
t0 = time.time()
eps = int(sys.argv[1]); theory = sys.argv[2]; x0 = Fr(sys.argv[3]); rho = x0 * x0
S = s4lib.Sector(eps, theory); cval = S.cval(rho)
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x667 S4 Krein signs: eps=%+d theory %s x0=%s rho=%s c=%s' % (eps, theory, x0, rho, cval))

def mat_inv(M):
    n = len(M); A = [list(map(Fr, r)) + [Fr(int(i == j)) for j in range(n)] for i, r in enumerate(M)]
    for c in range(n):
        p = next(i for i in range(c, n) if A[i][c] != 0)
        A[c], A[p] = A[p], A[c]
        pv = A[c][c]; A[c] = [x / pv for x in A[c]]
        for i in range(n):
            if i != c and A[i][c] != 0:
                f = A[i][c]; A[i] = [x - f * y for x, y in zip(A[i], A[c])]
    return [r[n:] for r in A]
def mm(A, B): return [[sum(a * b for a, b in zip(r, c) if a != 0 and b != 0) for c in zip(*B)] for r in A]
def tr(A): return [list(r) for r in zip(*A)]

tot_up = tot_dn = 0; tot_roots = 0
for key in sorted(S.blocks):
    idx = S.blocks[key]; par = S.par
    E = [i for i in idx if par[i] == 0]; O = [i for i in idx if par[i] == 1]
    Mee = [[Fr(S.BH[i, j] - cval * S.Gi[i, j]) * x0 for j in E] for i in E]
    Moo = [[Fr(S.BH[i, j] - cval * S.Gi[i, j]) * x0 for j in O] for i in O]
    Ceo = [[Fr(S.BCs[i, j]) for j in O] for i in E]; Aeo = [[Fr(S.BA[i, j]) for j in O] for i in E]
    Coe = tr(Ceo); Aoe = [[-x for x in r] for r in tr(Aeo)]
    Minv = mat_inv(Mee)
    X0 = mm(mm(Coe, Minv), Ceo); X2 = mm(mm(Aoe, Minv), Aeo)
    X1a = mm(mm(Coe, Minv), Aeo); X1b = mm(mm(Aoe, Minv), Ceo)
    no = len(O)
    X1 = [[X1a[i][j] + X1b[i][j] for j in range(no)] for i in range(no)]
    assert all(X1[i][j] == -X1[j][i] for i in range(no) for j in range(no)) and all(X0[i][j] == X0[j][i] and X2[i][j] == X2[j][i] for i in range(no) for j in range(no))
    ine_e = cl.inertia_q(Mee)
    def inertia_H(w):
        w = Fr(w)
        Re = [[Moo[i][j] - X0[i][j] + w * w * X2[i][j] for j in range(no)] for i in range(no)]
        Im = [[-w * X1[i][j] for j in range(no)] for i in range(no)]
        big = [Re[i] + [-x for x in Im[i]] for i in range(no)] + [Im[i] + Re[i] for i in range(no)]
        p, q, z = cl.inertia_q(big)
        assert p % 2 == 0 and q % 2 == 0 and z % 2 == 0
        return (ine_e[0] + p // 2, ine_e[1] + q // 2, ine_e[2] + z // 2)
    Q = S.charpoly(idx, rho, cval, True)
    # isolating intervals of the negative real roots of Q(z)
    ivs = []
    for fac, mult in sy.factor_list(Q.as_expr(), s4lib.zs)[1]:
        pf = sy.Poly(fac, s4lib.zs)
        for (a, b), m_ in pf.intervals(eps=sy.Rational(1, 10 ** 12)):
            if b < 0 or (a < 0 and b == 0 and pf.eval(0) != 0): ivs.append((Fr(int(a.p), int(a.q)), Fr(int(b.p), int(b.q)), mult * m_))
            elif a < 0 < b: raise SystemExit('interval straddles 0; refine')
    ys = sorted((-b, -a, m_) for (a, b, m_) in ivs)       # y = -z in [lo, hi]
    for (l1, h1, _), (l2, h2, _) in zip(ys[:-1], ys[1:]): assert h1 < l2, 'intervals overlap; refine'
    seps = [Fr(0)]
    for (l1, h1, _), (l2, h2, _) in zip(ys[:-1], ys[1:]):
        tgt = (h1 + l2) / 2; k_ = 10
        while True:
            w = Fr(math.sqrt(float(tgt))).limit_denominator(k_)
            if h1 < w * w < l2: break
            k_ *= 10
        seps.append(w)
    if ys: seps.append(Fr(math.isqrt(int(ys[-1][1]) + 1) + 2))
    ins = [inertia_H(w) for w in seps]
    up = dn = 0; detail = []
    for j, (lo, hi, mlt) in enumerate(ys):
        d_ = ins[j + 1][0] - ins[j][0]; zc = ins[j + 1][2] + ins[j][2]
        assert zc == 0 and abs(d_) <= mlt and (mlt - abs(d_)) % 2 == 0
        up += (mlt + d_) // 2; dn += (mlt - d_) // 2
        detail.append('%.6g:%+d' % (-float(lo + hi) / 2, d_))
    nroots = sum(m_ for _, _, m_ in ys)
    P('block (PT class %d, %s): dims even %d odd %d ; inertia of H at w=0: %s ; at w=inf: %s ; oscillatory roots: %d ; residue signs (+,-) = (%d, %d)' %
      (key[0], 'k' if key[1] == 0 else 'p', len(E), no, ins[0], ins[-1], nroots, up, dn))
    P('     z~_j : jump of n+ ->  ' + '  '.join(detail))
    tot_up += up; tot_dn += dn; tot_roots += nroots
P('TOTAL oscillatory roots %d : residue signs (+,-) = (%d, %d)' % (tot_roots, tot_up, tot_dn))
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s4_krein_eps%d_%s_x0_%s.txt' % (eps, theory, str(x0).replace('/', 'o')), 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
