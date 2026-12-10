#!/usr/bin/env python3
"""x667 S3 part C: independent check of the shell table and the tuned-coupling / null-cone analysis, with the
56-dimensional multi-parity blocks along the line p(u) = ((u+1)/2) theta_0 + ((u-1)/2) theta_1, g(p,p) = u
(u>0, u=0 (null, p != 0) and u<0 on one footing; the pencil is linear in u).   Exact (Bareiss over Z).
   P(u) = M + sigma~(p(u)),  M = Hess1 - c (theory I) or N1 - c (theory II),  units n_E = x0 = 1.
For each u0: kernel dimension d1 = dim ker P(u0); d2 = dim ker [[P(u0),0],[P',P(u0)]]: d2 - d1 = number of root vectors of
order >= 2 (Jordan chains of length >= 2 plus generic-kernel directions).
usage: s3c.py eps theory mode    mode in {generic, tuned}"""
import sys, time, math
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp, sympy as sy
import cl, blocks
from cl import NAX, NM, DIM, POP
t0 = time.time()
eps = int(sys.argv[1]) if len(sys.argv) > 1 else 1
theory = sys.argv[2] if len(sys.argv) > 2 else 'I'
mode = sys.argv[3] if len(sys.argv) > 3 else 'generic'
sig = cl.sig86()
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x667 S3c  signature (8,6) eps=%+d theory %s mode %s' % (eps, theory, mode))
C = cl.Cl(sig, eps); Ginv = C.ginv_diag()
N1 = (Ginv @ C.N_tilde()).tocsr(); N1p = (Ginv @ C.Np_tilde()).tocsr()
H3 = (2 * N1 + N1p) if theory == 'I' else 3 * N1          # 3 * (M + c)
ax = (sig.index(1), sig.index(-1))
vdeg = cl.vdeg(); par = vdeg % 2
def tilde(S):
    Sc = S.tocoo(); sgn = np.where((par[Sc.row] == 0) & (par[Sc.col] == 1), -1, 1)
    return sp.csr_matrix((Sc.data * sgn, (Sc.row, Sc.col)), shape=S.shape, dtype=np.int64)
St = [tilde((Ginv @ C.S_tilde(a)).tocsr()) for a in ax]
groups = blocks.groups_for_axes(list(ax))
BH, idx = blocks.block_array(H3, groups); B0, _ = blocks.block_array(St[0], groups); B1, _ = blocks.block_array(St[1], groups)
types = {}
for gi, (K0, classes) in enumerate(groups): types.setdefault(blocks.type_of(K0, sig, list(ax)), []).append(gi)
P('blocks: %d of size %d, %d types (%.1fs)' % (len(groups), BH.shape[1], len(types), time.time() - t0))
G = C.G_up('u').astype(np.int64)
# symmetry check of the real pencil on one block
gi = types[sorted(types)[len(types) // 2]][0]
Gb = G[idx[gi]]
assert np.array_equal((Gb[:, None] * BH[gi]), (Gb[:, None] * BH[gi]).T) and np.array_equal(Gb[:, None] * B0[gi], (Gb[:, None] * B0[gi]).T) and np.array_equal(Gb[:, None] * B1[gi], (Gb[:, None] * B1[gi]).T)
P('G * (real pencil) is symmetric on a sample block: True')

def rank_bareiss(A):
    A = np.array(A, dtype=object); rows, cols = A.shape; r = 0; prev = 1
    for c in range(cols):
        piv = None
        for i in range(r, rows):
            if A[i, c] != 0: piv = i; break
        if piv is None: continue
        if piv != r: A[[r, piv]] = A[[piv, r]]
        p = A[r, c]
        if r + 1 < rows:
            sub = A[r + 1:, c].copy()
            A[r + 1:, c:] = (A[r + 1:, c:] * p - np.outer(sub, A[r, c:])) // prev
        prev = p; r += 1
        if r == rows: break
    return r

def pencil(gi, cval):
    """integer matrices (P0, P1) with P(u) proportional to P0 + u P1:  6 den * [ (H3/3 - c) + ((u+1)/2) S0 + ((u-1)/2) S1 ]"""
    cval = Fr(cval); den = cval.denominator; n = BH.shape[1]
    Mi = 2 * den * BH[gi].astype(object) - 6 * cval.numerator * np.eye(n, dtype=object)
    P0 = Mi + 3 * den * (B0[gi].astype(object) - B1[gi].astype(object))
    P1 = 3 * den * (B0[gi].astype(object) + B1[gi].astype(object))
    return P0, P1

def analyse(cval, u0, orders=2):
    """returns [d1, d2, ...] summed over all blocks (dims of Toeplitz kernels at u0)"""
    u0 = Fr(u0); tot = [0] * orders
    for ty, gl_ in types.items():
        P0, P1 = pencil(gl_[0], cval); n = P0.shape[0]
        Pu = P0 * u0.denominator + P1 * u0.numerator; Pd = P1 * u0.denominator
        for j in range(1, orders + 1):
            T = np.zeros((j * n, j * n), dtype=object)
            for a in range(j):
                T[a * n:(a + 1) * n, a * n:(a + 1) * n] = Pu
                if a + 1 < j: T[(a + 1) * n:(a + 2) * n, a * n:(a + 1) * n] = Pd
            tot[j - 1] += (j * n - rank_bareiss(T)) * len(gl_)
    return tot

cs = sy.Symbol('c')
# shell table from s3b's closed forms (recomputed there); here the closed forms are re-entered through s3b's output file
import re
tabfile = '/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s3b_eps%d.txt' % eps
txt = open(tabfile).read().split('THEORY II')[0 if theory == 'I' else 1]
tab = txt.split('SHELL TABLE')[1].split('ALGEBRAIC DIRECTIONS')[0].strip().split('\n')[2:]
shells = []
for line in tab:
    parts = [x.strip() for x in line.split('|')]
    if len(parts) < 4: continue
    shells.append((parts[0], parts[1], int(parts[2]), sy.sympify(parts[3])))
alg = []
for line in txt.split('ALGEBRAIC DIRECTIONS')[1].split('SIGN CHART')[0].strip().split('\n')[1:]:
    mobj = re.match(r'\s*mu = (\S+)\s*: excess kernel dimension per non-null p =\s*(\d+)', line)
    if mobj: alg.append((sy.Rational(mobj.group(1)), int(mobj.group(2))))
P('read %d shells and %d algebraic eigenvalues from %s' % (len(shells), len(alg), tabfile))

if mode == 'generic':
    for cval in ([Fr(100), Fr(312), Fr(-1000)] if eps == 1 else [Fr(700), Fr(312), Fr(400)]):
        P(''); P('--- c = %s : check of every shell against the 56-block computation (exact)' % cval)
        vals = {}
        for (nm, sub, mult, f) in shells:
            v = f.subs(cs, sy.Rational(cval.numerator, cval.denominator))
            vals.setdefault(Fr(int(v.p), int(v.q)), []).append((nm, sub, mult))
        okall = True; totstates = 0
        for u0 in sorted(vals):
            exp = sum(x[2] for x in vals[u0]); d = analyse(cval, u0, 2)
            ok = (d[0] == exp and d[1] == exp); okall &= ok; totstates += d[0]
            P('   u0 = %-22s (%+.6g): kernel dim %6d (expected %6d: %s) ; order-2 root vectors %6d  => Jordan chains of length>=2: %d   %s' %
              (u0, float(u0), d[0], exp, '+'.join(x[0].split(' [')[0].replace('hook ', 'H:').replace('form ', 'F:') for x in vals[u0]), d[1], d[1] - d[0], 'OK' if ok else 'MISMATCH'))
        dn = analyse(cval, Fr(0), 1)[0]
        dg1 = analyse(cval, Fr(7, 3), 1)[0]; dg2 = analyse(cval, Fr(-5, 7), 1)[0]
        P('   kernel at the null cone u=0 (p != 0): %d ; at generic u = 7/3: %d ; at generic u = -5/7: %d ; total states on shells: %d ; all shells OK: %s' % (dn, dg1, dg2, totstates, okall))
else:
    P(''); P('TUNED COUPLINGS: for each special c: generic kernel (two generic u of each sign), kernel at the null cone, Toeplitz dims at u=0')
    special = set()
    for (nm, sub, mult, f) in shells:
        num, den = sy.fraction(sy.together(f))
        for poly in (num, den):
            if sy.Poly(poly, cs).degree() > 0:
                for r in sy.Poly(poly, cs).real_roots(): special.add(sy.nsimplify(r))
    for mu, _ in alg: special.add(mu)
    for cv in sorted(special):
        cval = Fr(int(cv.p), int(cv.q))
        phys = (cv < 312) if eps == 1 else (cv > 312)
        g1 = analyse(cval, Fr(7, 3), 1)[0]; g2 = analyse(cval, Fr(-5, 7), 1)[0]
        d = analyse(cval, Fr(0), 3)
        which = [nm.split(' [')[0] for (nm, sub, mult, f) in shells if sy.fraction(sy.together(f))[0].subs(cs, cv) == 0 and sy.fraction(sy.together(f))[1].subs(cs, cv) != 0]
        gone = [nm.split(' [')[0] for (nm, sub, mult, f) in shells if sy.fraction(sy.together(f))[1].subs(cs, cv) == 0]
        P('  c = %-7s %s: generic kernel (u>0) %6d, (u<0) %6d ; null cone: d1 %6d, d2-d1 %6d, d3-d2 %6d ; massless shells: %s ; shells removed (pole): %s' %
          (cv, '[physical range]' if phys else '[outside range]', g1, g2, d[0], d[1] - d[0], d[2] - d[1], which or '-', gone or '-'))
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s3c_eps%d_%s_%s.txt' % (eps, theory, mode), 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
