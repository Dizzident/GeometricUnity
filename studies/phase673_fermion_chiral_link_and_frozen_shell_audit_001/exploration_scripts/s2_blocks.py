"""x674 s2: EXACT characteristic polynomial of N = sigma(p)^-1 Mhat through a block decomposition under commuting
involutions of the stabiliser (pi-rotations/double reflections in planes (a,b), a,b not in the support of p), each block's
characteristic polynomial by CRT over 31-bit primes with an a priori coefficient bound, factorisation over Z by sympy.
usage: s2_blocks.py case   (case in: chiral, plainC+, plainC-)"""
import sys, time, itertools, numpy as np, sympy
from fractions import Fraction as Fr
import lib, exact
from lib import *
from exact import *
case = sys.argv[1]
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
t0 = time.time()
Cp = find_C(1); Cm = find_C(-1)
def Mhat(case):
    if case == 'chiral': T = T_chiral(1); Ta = [cadj(t, Cp) for t in T]
    elif case == 'chiralm': T = T_chiral(-1); Ta = [cadj(t, Cm) for t in T]
    elif case in ('printed', 'endo'):
        T = T_chiral(1); Ta = [cadj(t, Cp) for t in T]
        ZZ, ZN, NZb = mass_blocks(T, Ta)
        if case == 'endo': return ZZ + ZN + NZb
        T2 = T_chiral(-1); ZZ2, ZN2, NZb2 = mass_blocks(T2, [cadj(t, Cp) for t in T2])
        return ZZ + ZN2 + NZb          # emulation of the printed block pattern: all three T-blocks map the same kinetic half to the other
    elif case == 'plainC+': T = T_plain(); Ta = [cadj(t, Cp) for t in T]
    elif case == 'plainC-': T = T_plain(); Ta = [cadj(t, Cm) for t in T]
    ZZ, ZN, NZb = mass_blocks(T, Ta); return ZZ + ZN + NZb
M = Mhat(case)
def refl(axes):
    """double reflection in the listed axes: form signs and spinor matrix, as (perm, sign) on V and as dense matrix"""
    Sp = I128.copy()
    for a in axes: Sp = Sp @ G[a]
    U = np.zeros((NV, NV), dtype=np.int64)
    for j in range(14):
        U[j * NS:(j + 1) * NS, j * NS:(j + 1) * NS] = (-1 if j in axes else 1) * Sp
    U[NU, NU] = Sp
    return U
def as_perm(U):
    r, c = np.nonzero(U.T)          # column c -> row: U e_c = sg e_r
    perm = np.zeros(NV, dtype=np.int64); sg = np.zeros(NV, dtype=np.int64)
    cols, rows = np.nonzero(U.T)
    assert len(cols) == NV
    perm[cols] = rows; sg[cols] = U[rows, cols]
    return perm, sg
SumT2 = sum(t * t for t in TAU)
def Wq(p): return sum((SumT2 - TAU[a] ** 2) * ETA[a] * p[a] * p[a] for a in range(14))
x = sympy.Symbol('x')
def charpoly_exact(B):
    n = B.shape[0]
    R = int(np.abs(B).astype(object).sum(axis=1).max())
    need = 2 * (1 + R) ** n + 1
    prod = 1; res = [0] * (n + 1); k = 0
    while prod <= need:
        while k >= len(exact.PRIMES): exact.PRIMES.append(int(sympy.prevprime(exact.PRIMES[-1])))
        pr = exact.PRIMES[k]; k += 1
        cf = lib.charpoly_mod(B % pr, pr)
        # CRT
        inv = pow(prod % pr, pr - 2, pr)
        res = [r + prod * (((c - r) % pr) * inv % pr) for r, c in zip(res, cf)]
        prod *= pr
    res = [r - prod if r > prod // 2 else r for r in res]
    return res, k
def run(pname, p):
    pp = sum(ETA[a] * p[a] * p[a] for a in range(14))
    if case == 'endo' and pname == 'none':
        S = np.eye(NV, dtype=np.int64); D = 1; Nh = M.copy(); pp = 1
    else:
        S = sigma(p); X, D = symbol_inverse(S, pp)
        Nh = exact_small_matmul(X, M)
    free_plus = [a for a in range(14) if p[a] == 0 and ETA[a] == 1]; free_minus = [a for a in range(14) if p[a] == 0 and ETA[a] == -1]
    planes = list(zip(free_plus, free_minus))
    Us = [refl(pl) for pl in planes]
    I = np.eye(NV, dtype=np.int64)
    for U in Us:
        assert np.array_equal(exact_small_matmul(U, U), I)
        assert np.array_equal(exact_small_matmul(U, S), exact_small_matmul(S, U)), 'U does not commute with sigma'
        assert np.array_equal(exact_small_matmul(U, M), exact_small_matmul(M, U)), 'U does not commute with Mhat'
    for U1, U2 in itertools.combinations(Us, 2): assert np.array_equal(exact_small_matmul(U1, U2), exact_small_matmul(U2, U1))
    perms = [as_perm(U) for U in Us]; r = len(Us)
    P('--- case %s, p = %s: p.p = %d, D = %d, %d commuting involutions (planes %s), all commute with sigma and Mhat exactly' % (case, pname, pp, D, r, planes))
    # group elements as (perm, sign)
    elems = []
    for bits in itertools.product((0, 1), repeat=r):
        perm = np.arange(NV); sg = np.ones(NV, dtype=np.int64)
        for k, b in enumerate(bits):
            if b:
                pk, sk = perms[k]
                sg = sg * sk[perm]; perm = pk[perm]
        elems.append((bits, perm, sg))
    total = {}; dimsum = 0; nprimes_max = 0
    for chi in itertools.product((1, -1), repeat=r):
        V = np.zeros((NV, NV), dtype=np.int64)       # column i = projector applied to e_i
        idx = np.arange(NV)
        for bits, perm, sg in elems:
            ch = 1
            for k, b in enumerate(bits):
                if b: ch *= chi[k]
            np.add.at(V, (perm, idx), ch * sg)
        # representatives: nonzero columns with distinct support (min index)
        reps = {}
        for i in range(NV):
            col = V[:, i]
            nz = np.nonzero(col)[0]
            if nz.size == 0: continue
            if nz[0] not in reps: reps[int(nz[0])] = i
        rows = sorted(reps); cols = [reps[rr] for rr in rows]
        Vb = V[:, cols]; n = len(cols)
        if n == 0: continue
        NV_ = exact_small_matmul(Nh, Vb)
        piv = np.array([Vb[rr, c] for c, rr in enumerate(rows)], dtype=np.int64)
        Bnum = NV_[rows, :]
        assert not (Bnum % piv[:, None]).any()
        B = Bnum // piv[:, None]
        assert np.array_equal(exact_small_matmul(Vb, B), NV_), 'block not invariant'
        dimsum += n
        cf, npr = charpoly_exact(B); nprimes_max = max(nprimes_max, npr)
        poly = sympy.Poly(cf[::-1], x, domain='ZZ')
        _, facs = poly.factor_list()
        for f, mlt in facs:
            total[f.as_expr()] = total.get(f.as_expr(), 0) + mlt
    assert dimsum == NV, dimsum
    P('  blocks add up to %d ; EXACT characteristic polynomial of Nh = D*N (max %d primes per block, a priori bound), irreducible factors over Z with multiplicities:' % (dimsum, nprimes_max))
    deg = 0
    for f, mlt in sorted(total.items(), key=lambda t: (sympy.degree(t[0], x), str(t[0]))):
        d = sympy.degree(f, x); deg += d * mlt
        # rewrite in n: x = D n ; report z := n^2 p.p = x^2 pp / D^2 if polynomial in x^2
        note = ''
        pf = sympy.Poly(f, x)
        if all(m[0] % 2 == 0 for m in pf.monoms()) and d >= 2:
            z = sympy.Symbol('z')
            g = sympy.Poly(sum(c * (z * Fr(D * D, pp)) ** (m[0] // 2) for m, c in zip(pf.monoms(), pf.coeffs())), z)
            g = g.monic()
            rts = sympy.Poly(g, z).nroots(n=12) if g.degree() <= 8 else []
            note = '   <=> in z = n^2 (p.p):  %s = 0 ; roots z ~ %s' % (g.as_expr(), [complex(rr) if abs(sympy.im(rr)) > 1e-9 else float(sympy.re(rr)) for rr in rts])
        P('    (%s)^%d%s' % (f, mlt, note))
    P('  total degree %d ; 4 W(p)/(p.p) = %s ; (%.0fs)' % (deg, Fr(4 * Wq(p), pp), time.time() - t0))
moms = {'none': [0] * 14, 'e0': [1] + [0] * 13, 'e1': [0, 1] + [0] * 12, 'S12': [0] * 7 + [1] + [0] * 6, 'S01': [0] * 4 + [1] + [0] * 9, 'e0+2 S12': [1] + [0] * 6 + [2] + [0] * 6, '2e1+S12+3D0': [0, 2] + [0] * 5 + [1, 0, 0, 3, 0, 0, 0]}
sel = sys.argv[2:] or [k for k in moms if k != 'none']
for nm in sel: run(nm, moms[nm])
open('out_s2_blocks_%s.txt' % case, 'a').write('\n'.join(out) + '\n')
