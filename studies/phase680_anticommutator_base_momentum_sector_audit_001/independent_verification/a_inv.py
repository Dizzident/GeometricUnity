#!/usr/bin/env python3
"""x668 S1: exact basis of V^{stab}, stab = Lie algebra of the stabiliser of the ray p = om theta^3
   (side T: so(3); side S: so(1,2); both act on the axes 0,1,2), V = m^* (x) Cl(m) (229376 dims), scaled integer frame.
Method (as x667/s4_inv.py, finer blocks): split V by (form piece, multi-degree of the Clifford monomial over the six
stab-isotypic pieces of m, Z2^4 index-parity class); candidate classes: parities of the indices 0,1,2 all equal.
In each block: common kernel of rho(K_01), rho(K_12) mod p, rational reconstruction, EXACT verification with
rho(K_01), rho(K_02), rho(K_12) (int64).  Independent count: weight formula N(0) - N(1).
Also: V^{so(1,3)} inside V^{stab} (kernel of rho(K_03), rho(K_13), rho(K_23)), exactly verified.
usage: s1_inv.py side"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import cl, geo
from cl import NAX, NM, DIM, POP, JJ
t0 = time.time()
side = sys.argv[1]
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
G = geo.Geom(side); g = G.g
P('=== x668 S1 invariants, side %s, eta %s, Gram %s' % (side, G.eta, g))
Kint = [geo.int_scaled(A) for A in G.K]
rhoK = [geo.rho_sparse(A) for A, D in Kint]
P('isotropy generators:', [''.join(str(x) for x in nm) for nm in G.Knames], ' rho(K) nnz', [m.nnz for m in rhoK], '(%.1fs)' % (time.time() - t0))
# representation property on a random vector (K01, K12 -> K02)
rng = np.random.default_rng(3)
x = rng.integers(-3, 4, DIM).astype(np.int64)
Cm = G.comm(G.K[0], G.K[3]); Ci, Cd = geo.int_scaled(Cm); rc = geo.rho_sparse(Ci)
lhs = rhoK[0] @ (rhoK[3] @ x) - rhoK[3] @ (rhoK[0] @ x)
P('control: [rho(K01),rho(K12)] = rho([K01,K12]) on a random vector:', np.array_equal(lhs * Cd, (rc @ x) * Kint[0][1] * Kint[3][1]))
# ---- labels
piece = np.array(G.piece)
wJ = np.zeros(NM, dtype=np.int64); pd = np.zeros((6, NM), dtype=np.int64)
for a in range(NAX):
    bit = (JJ >> a) & 1
    wJ ^= bit * G.w[a]
    pd[piece[a]] += bit
key_J = np.zeros(NM, dtype=np.int64)
for q in range(6): key_J = key_J * 6 + pd[q]
w = np.concatenate([wJ ^ G.w[b] for b in range(NAX)])
key = np.concatenate([(key_J * 6 + piece[b]) for b in range(NAX)]) * 16 + w
vdeg = cl.vdeg()
b012 = w & 7
allowed = (b012 == 0) | (b012 == 7)
cand = np.nonzero(allowed)[0]
order = cand[np.argsort(key[cand], kind='stable')]
ks = key[order]; bounds = np.nonzero(np.diff(ks))[0] + 1
blocks_ = np.split(order, bounds)
P('candidate subspace: dim %d ; blocks: %d ; largest block: %d' % (len(cand), len(blocks_), max(len(b) for b in blocks_)))
gens = [rhoK[0].tocsc(), rhoK[3].tocsc()]          # K_01, K_12
ver = [rhoK[0].tocsr(), rhoK[1].tocsr(), rhoK[3].tocsr()]
inv_cols = []; inv_rows = []; inv_data = []; ninv = 0; ub = 0; fails = 0
lab_deg = []; lab_w = []
tb = time.time()
for bi, cols in enumerate(blocks_):
    mats = []
    for Kc in gens:
        sub = Kc[:, cols].tocoo()
        if sub.nnz == 0: continue
        ur, inv = np.unique(sub.row, return_inverse=True)
        Dm = np.zeros((len(ur), len(cols)), dtype=np.int64)
        np.add.at(Dm, (inv, sub.col), sub.data)
        mats.append(Dm)
    if mats:
        basis, piv = geo.nullspace_modp(np.vstack(mats))
    else:
        basis = np.eye(len(cols), dtype=np.int64)
    ub += basis.shape[0]
    for v in basis:
        fr = [geo.ratrec(int(z)) for z in v]
        if any(z is None for z in fr): fails += 1; continue
        d = 1
        for z in fr: d = d * z.denominator // math.gcd(d, z.denominator)
        vi = np.array([int(z * d) for z in fr], dtype=np.int64)
        gcd_ = 0
        for z in vi: gcd_ = math.gcd(gcd_, int(z))
        vi //= gcd_
        full = np.zeros(DIM, dtype=np.int64); full[cols] = vi
        if any((m @ full).any() for m in ver): fails += 1; continue
        nz = np.nonzero(vi)[0]
        inv_rows.append(cols[nz]); inv_cols.append(np.full(len(nz), ninv)); inv_data.append(vi[nz]); ninv += 1
        lab_deg.append(int(vdeg[cols[0]])); lab_w.append(int(w[cols[0]]))
P('blocks processed (%.1fs). kernel dimension mod p (upper bound): %d ; exactly verified invariant vectors: %d ; failures: %d' % (time.time() - tb, ub, ninv, fails))
T = sp.csc_matrix((np.concatenate(inv_data), (np.concatenate(inv_rows), np.concatenate(inv_cols))), shape=(DIM, ninv), dtype=np.int64)
P('max |entry| of the invariant basis:', int(np.abs(T.data).max()), ' ; nnz', T.nnz)
lab_deg = np.array(lab_deg); lab_w = np.array(lab_w)
# ---- weight formula
def lam_weights(wts):
    cur = {(0, 0): 1}
    for wv in wts:
        new = dict(cur)
        for (k_, a), mlt in cur.items():
            kk = (k_ + 1, a + wv); new[kk] = new.get(kk, 0) + mlt
        cur = new
    return cur
w3 = [1, 0, -1, 0, 2, 1, 0, -1, -2, 1, 0, -1, 0, 0]
lam = lam_weights(w3); res = {}
for (k_, a), mlt in lam.items():
    for wv in w3:
        wt = a + wv
        if wt == 0: res[k_] = res.get(k_, 0) + mlt
        if wt == 1: res[k_] = res.get(k_, 0) - mlt
wf = [res.get(k_, 0) for k_ in range(15)]
mine = [int(np.count_nonzero(lab_deg == k_)) for k_ in range(15)]
P('dim V^stab by Clifford degree, linear algebra:', mine, ' total', sum(mine))
P('dim V^stab by Clifford degree, weight formula:', wf, ' total', sum(wf), ' agree:', mine == wf)
kp = np.array([0 if dd % 4 in (1, 2) else 1 for dd in lab_deg])
bb = (lab_w & 7 == 7).astype(int); t3 = (lab_w >> 3) & 1
P('classes present (bits of indices 0,1,2,3):', sorted(set(lab_w.tolist())))
P('sector dimensions  (part k/p, class b) : total [index-3 parity even, odd] ; by Clifford parity (even, odd):')
for kk in (0, 1):
    for b_ in (0, 1):
        sel = (kp == kk) & (bb == b_)
        P('   part %s, b=%d : %4d  [%d, %d] ; (%d, %d) ; by degree %s' % ('kp'[kk], b_, sel.sum(), (sel & (t3 == 0)).sum(), (sel & (t3 == 1)).sum(),
          (sel & (lab_deg % 2 == 0)).sum(), (sel & (lab_deg % 2 == 1)).sum(), [int((sel & (lab_deg == d_)).sum()) for d_ in range(15)]))
# ---- V^{so(1,3)} inside V^stab : kernel of rho(K_03), rho(K_13), rho(K_23) on span(T)
rows_ = []
for k_ in (2, 4, 5):
    Y = (rhoK[k_] @ T).tocoo()
    ur, inv = np.unique(Y.row, return_inverse=True)
    Yd = np.zeros((len(ur), ninv), dtype=np.int64)
    np.add.at(Yd, (inv, Y.col), Y.data)
    # compress rows by random combination is not exact; keep rows but reduce by rank: use the first generator fully, others verified
    rows_.append(Yd)
    if k_ == 2:
        P('rho(K_03) T: %d nonzero rows, max |entry| %d' % (len(ur), int(np.abs(Yd).max())))
        break
# kernel of the first generator only (large row count): do it block-wise over (kp, class, degree) since K_03 preserves degree and flips bits 0,3
basis13 = []
Y = (rhoK[2] @ T).tocsc()
for d_ in range(15):
    for cls_ in sorted(set(lab_w.tolist())):
        colsel = np.nonzero((lab_deg == d_) & (lab_w == cls_))[0]
        if len(colsel) == 0: continue
        sub = Y[:, colsel].tocoo()
        if sub.nnz == 0:
            for c_ in colsel:
                v = np.zeros(ninv, dtype=np.int64); v[c_] = 1; basis13.append(v)
            continue
        ur, inv = np.unique(sub.row, return_inverse=True)
        Dm = np.zeros((len(ur), len(colsel)), dtype=np.int64)
        np.add.at(Dm, (inv, sub.col), sub.data % geo.P1)
        bs, piv = geo.nullspace_modp(Dm)
        for v in bs:
            fr = [geo.ratrec(int(z)) for z in v]
            if any(z is None for z in fr): fails += 1; continue
            dd = 1
            for z in fr: dd = dd * z.denominator // math.gcd(dd, z.denominator)
            vi = np.zeros(ninv, dtype=np.int64); vi[colsel] = [int(z * dd) for z in fr]
            basis13.append(vi)
C13 = []
allK = [m.tocsr() for m in rhoK]
for vi in basis13:
    full = T @ vi
    if all(not (m @ full).any() for m in allK): C13.append(vi)
P('V^{so(1,3)} inside V^stab: kernel of rho(K_03) (mod p, blockwise): %d ; exactly verified under all six generators: %d  (x667: 216)' % (len(basis13), len(C13)))
# NOTE: kernel of K_03 alone inside V^stab may be larger than V^{so(1,3)}; the verified ones are a subset. Complete it:
if len(C13) != 216:
    # full common kernel inside the K_03-kernel span
    Bm = np.array(basis13, dtype=np.int64).T                 # ninv x r
    stack = []
    for k_ in (4, 5):
        Yk = (rhoK[k_] @ (T @ sp.csc_matrix(Bm))).tocoo()
        ur, inv = np.unique(Yk.row, return_inverse=True)
        Dm = np.zeros((len(ur), Bm.shape[1]), dtype=np.int64)
        np.add.at(Dm, (inv, Yk.col), Yk.data % geo.P1)
        Dm %= geo.P1
        # reduce rows: keep an rref to bound size
        Rr, pv = geo.rref_modp(Dm); stack.append(Rr)
    bs, piv = geo.nullspace_modp(np.vstack(stack))
    C13 = []
    for v in bs:
        fr = [geo.ratrec(int(z)) for z in v]
        if any(z is None for z in fr): fails += 1; continue
        dd = 1
        for z in fr: dd = dd * z.denominator // math.gcd(dd, z.denominator)
        co = np.array([int(z * dd) for z in fr], dtype=object)
        vi = Bm.astype(object).dot(co)
        gcd_ = 0
        for z in vi: gcd_ = math.gcd(gcd_, int(z))
        vi = np.array([int(z) // gcd_ for z in vi], dtype=np.int64)
        full = T @ vi
        if all(not (m @ full).any() for m in allK): C13.append(vi)
    P('   completed: common kernel dimension %d, exactly verified %d' % (bs.shape[0], len(C13)))
C13 = np.array(C13, dtype=np.int64).T if C13 else np.zeros((ninv, 0), dtype=np.int64)
d13 = []
for j in range(C13.shape[1]):
    ds = set(lab_deg[np.nonzero(C13[:, j])[0]].tolist()); d13.append(ds.pop() if len(ds) == 1 else -1)
P('dim V^{so(1,3)} by Clifford degree:', [d13.count(d_) for d_ in range(15)], ' (x667: [1, 3, 3, 7, 20, 31, 30, 26, 30, 31, 20, 7, 3, 3, 1]) ; mixed-degree vectors:', d13.count(-1))
pickle.dump(dict(T=T, deg=lab_deg, w=lab_w, C13=C13, g=g, side=side), open('/tmp/claude-1000/s/072839315055/scratchpad/chk/680/inv_%s.pkl' % side, 'wb'))
open('/tmp/claude-1000/s/072839315055/scratchpad/chk/680/out_s1_inv_%s.txt' % side, 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
