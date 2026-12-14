"""x678 s3: frozen symbol of the fermion operator with identity leg at F = 0 = T, 1920 components, exact.
   E_j  = g_j^{ab} p_a zeta_b + k1 zeta_j + k2 p_j nu
   E_nu = p^b zeta_b + c nu
Momentum on coordinate axes => signed-permutation gammas give a block-diagonal matrix (connected components of the
zero pattern); each block determinant is computed as an exact polynomial in (x, k1, k2, c) (single-axis momentum)
or as an exact integer (two-axis momenta, spot checks)."""
import numpy as np, sympy as sp, sys, time
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from gam import gammas
m = 7; n = 14; N = 128
G, eta, Om = gammas(m)
Gu = [eta[a] * G[a] for a in range(n)]
DIM = n * N + N
x, y, k1, k2, c, s = sp.symbols('x y k1 k2 c s')

def entries(pdict):
    """pdict: axis -> symbol or number (lower components p_a). returns dict (row,col) -> sympy expr"""
    ent = {}
    def add(r, cidx, v):
        ent[(r, cidx)] = ent.get((r, cidx), 0) + v
    for j in range(n):
        for b in range(n):
            if j == b: continue
            for a, pa in pdict.items():
                if a in (j, b): continue
                T = G[j] @ Gu[a] @ Gu[b]
                rr, cc = np.nonzero(T)
                for r_, c_ in zip(rr, cc):
                    add(j * N + r_, b * N + c_, int(T[r_, c_]) * pa)
        for al in range(N):
            add(j * N + al, j * N + al, k1)
    for a, pa in pdict.items():
        for al in range(N):
            add(a * N + al, n * N + al, k2 * pa)                 # k2 p_j nu
            add(n * N + al, a * N + al, eta[a] * pa)             # p^b zeta_b
    for al in range(N):
        add(n * N + al, n * N + al, c)
    return ent

def comps(ent):
    rows = [r for (r, cc) in ent]; cols = [cc for (r, cc) in ent]
    A = coo_matrix((np.ones(len(rows)), (rows, cols)), shape=(DIM, DIM))
    nc, lab = connected_components(A, directed=False)
    return nc, lab

def block_mats(ent, lab, nc):
    idx = [[] for _ in range(nc)]
    for i, l in enumerate(lab): idx[l].append(i)
    pos = {}
    for l in range(nc):
        for k, i in enumerate(idx[l]): pos[i] = (l, k)
    mats = [sp.zeros(len(idx[l]), len(idx[l])) for l in range(nc)]
    for (r, cc), v in ent.items():
        l, a = pos[r]; l2, b = pos[cc]
        assert l == l2
        mats[l][a, b] = v
    return mats

pred_orig = lambda S: k1**128 * (k2 * S - k1 * c)**128 * (S - k1**2)**768 * (144 * S - k1**2)**64   # as predicted before the run (wrong)
pred = lambda S: (k2 * S - k1 * c)**128 * (S - k1**2)**768 * (144 * S - k1**2)**64          # corrected before run 2
from sympy.polys.matrices import DomainMatrix

for axis, sgn_name in ((0, "+"), (7, "-")):
    t0 = time.time()
    ent = entries({axis: x})
    nc, lab = comps(ent)
    mats = block_mats(ent, lab, nc)
    sizes = sorted(set(M.shape[0] for M in mats))
    print("momentum x e_%d (p.p = %sx^2): %d blocks, sizes %s" % (axis, sgn_name, nc, sizes))
    dets = {}
    for M in mats:
        dM = DomainMatrix.from_Matrix(M)
        d = sp.factor(dM.domain.to_sympy(dM.det())) if M.shape[0] > 1 else sp.factor(M[0, 0])
        dets[d] = dets.get(d, 0) + 1
    S = eta[axis] * x**2
    def table(dd):
        tab = {}; const = sp.Integer(1)
        for d, mult in dd.items():
            cst, fl = sp.factor_list(d)
            const *= cst**mult
            for f, e in fl: tab[f] = tab.get(f, 0) + e * mult
        return const, tab
    const, tab = table(dets)
    for d, mult in dets.items():
        print("   block determinant (x%d):" % mult, d)
    print("   total determinant = (%s) *" % const, " * ".join("(%s)^%d" % (f, e) for f, e in tab.items()), " ; total degree check:",
          sum(sp.Poly(f, x, k1, k2, c).total_degree() * e for f, e in tab.items()))
    # corrected expectation in terms of s = eta x^2
    exp_tab = {}
    for f, e in ((k2 * S - k1 * c, 128), (S - k1**2, 768), (144 * S - k1**2, 64)):
        cst, fl = sp.factor_list(sp.expand(f))
        for g_, e2 in fl: exp_tab[g_] = exp_tab.get(g_, 0) + e * e2
    def norm(t):
        out = {}
        for f, e in t.items():
            f = sp.Poly(f, x, k1, k2, c)
            if f.LC() < 0: f = -f
            out[f.as_expr()] = out.get(f.as_expr(), 0) + e
        return out
    print("   equals +-const * (k2 s - k1 c)^128 (s - k1^2)^768 (144 s - k1^2)^64 with s = %sx^2 (corrected formula):" % sgn_name, norm(tab) == norm(exp_tab))
    print("   ORIGINAL prediction P10 (extra factor k1^128): ", "holds" if norm(tab).get(k1, 0) == 128 else "FAILS (no factor k1 at all: exponent %d)" % norm(tab).get(k1, 0))
    print("   [%.0fs]" % (time.time() - t0))
    sys.stdout.flush()
    if axis == 0:
        cp = sp.symbols("cp")
        for nm, sub in (("eq 9.18 literal: k1=0,k2=1,c=0", {k1: 0, k2: 1, c: 0}), ("9.18 + lower-right identity only: k1=0,k2=1", {k1: 0, k2: 1}),
                        ("Oxford/10.9 with first-order cancellation k2=-k1/c' (c' = cp), identity-leg adjoint coefficient c", {k2: -k1 / cp}),
                        ("no identity leg: c=0", {c: 0})):
            dd = {}
            for d, mult in dets.items():
                d2 = sp.factor(sp.together(d.subs(sub)))
                dd[d2] = dd.get(d2, 0) + mult
            print("     %s :  " % nm + "  *  ".join("[%s]^%d" % (d2, mu) for d2, mu in dd.items()))
        sys.stdout.flush()

# two-axis spot checks with integer values
import random
random.seed(5)
def intdet_total(pd, vals):
    ent = entries(pd)
    ent = {k: sp.Integer(sp.sympify(v).subs(vals)) for k, v in ent.items()}
    ent = {k: v for k, v in ent.items() if v != 0}
    nc, lab = comps(ent)
    mats = block_mats(ent, lab, nc)
    tot = 1
    for M in mats:
        tot *= int(sp.Matrix(M).det(method='bareiss'))
    return tot, nc, sorted(set(M.shape[0] for M in mats))
for (pd, vals, S) in (({0: 3, 7: 2}, {k1: 5, k2: -2, c: 7}, 9 - 4), ({0: 2, 1: 1}, {k1: 3, k2: 4, c: -5}, 5),
                      ({0: 1, 7: 1}, {k1: 2, k2: 3, c: 5}, 0), ({8: 2, 9: 3}, {k1: 1, k2: -1, c: 1}, -13)):
    t0 = time.time()
    tot, nc, sizes = intdet_total(pd, vals)
    pr = int(pred(sp.Integer(S)).subs(vals)); pro = int(pred_orig(sp.Integer(S)).subs(vals))
    print("two-axis spot check p=%s, (k1,k2,c)=%s, p.p=%d: %d blocks sizes %s ; |det| == |predicted| : %s ; |det| == |original prediction|: %s ; sign ratio %s [%.0fs]" %
          (pd, [vals[k1], vals[k2], vals[c]], S, nc, sizes, abs(tot) == abs(pr), abs(tot) == abs(pro), (1 if tot * pr > 0 else (-1 if tot * pr < 0 else 0)), time.time() - t0))
    sys.stdout.flush()
print("done")
