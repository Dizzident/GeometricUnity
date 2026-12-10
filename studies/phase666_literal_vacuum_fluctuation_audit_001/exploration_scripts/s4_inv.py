#!/usr/bin/env python3
"""x667 S4 step 1: exact bases of the invariant spaces
      V^{so(1,3)}  (Aff(4)-invariant tensor-spinor one-forms at the base point: the homogeneous sector), and
      V^{so(2,3)}  (parallel = G-invariant fluctuations, G = SL(5,R) locally),
V = m^* (x) Cl(m) (229376 dims), in the rational adapted frame of geom.py (integer Gram).
Method: split V by (form-index type, tri-degree of the Clifford monomial over R^4 + Sym0 + trace, Z2^4 index parity);
in each block the common kernel of rho(K_01), rho(K_12), rho(K_23) is found mod p, lifted by rational reconstruction and
VERIFIED exactly (all six generators, integer arithmetic).  Upper bound on the dimension: rank mod p; lower bound: the
verified independent vectors; independent count: Weyl/Kostant weight formula.
"""
import sys, time, math, itertools, pickle
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import cl, geom
from cl import NAX, NM, DIM, POP, JJ
t0 = time.time()
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
G = geom.Geom()
P('=== x667 S4 invariants.  Gram:', G.g, ' signature (%d,%d)' % (sum(1 for x in G.g if x > 0), sum(1 for x in G.g if x < 0)))
P('axes:', G.names)
Kint = [geom.Geom.int_scaled(A) for A in G.K]
Xint = [geom.Geom.int_scaled(G.Lam[m]) for m in range(14)]
P('Lambda(e_a) nonzero for a in:', [a for a in range(14) if any(x != 0 for r in G.Lam[a] for x in r)], ' (expected: the four translations only)')
rhoK = [geom.rho_sparse(A) for A, D in Kint]
P('rho(K_ij) built: nnz', [m.nnz for m in rhoK], '(%.1fs)' % (time.time() - t0))
# sanity: representation property on a random vector  [rho(A),rho(B)] = rho([A,B])
rng = np.random.default_rng(1)
x = rng.integers(-3, 4, DIM).astype(np.int64)
def comm_mat(A, B):
    return [[sum(A[i][k] * B[k][j] - B[i][k] * A[k][j] for k in range(14)) for j in range(14)] for i in range(14)]
A_ = G.K[0]; B_ = G.K[3]; Cm = comm_mat(A_, B_)
Ci, Cd = geom.Geom.int_scaled(Cm); rc = geom.rho_sparse(Ci)
lhs = rhoK[0] @ (rhoK[3] @ x) - rhoK[3] @ (rhoK[0] @ x)       # scaled by D0*D3
rhs = rc @ x
P('control: [rho(K01),rho(K12)] = rho([K01,K12]) on a random integer vector:', np.array_equal(lhs * Cd, rhs * Kint[0][1] * Kint[3][1]))
# T0 invariant: T0 upper comps t^a = Gamma_a / g_a ; scale by lcm
lc = 1
for v in G.g: lc = lc * abs(v) // math.gcd(lc, abs(v))
T0 = np.zeros(DIM, dtype=np.int64)
for a in range(14): T0[a * NM + (1 << a)] = lc // G.g[a]
P('control: rho(K) T0 = 0 for the six so(1,3) generators:', all(not (m @ T0).any() for m in rhoK))
rhoX = {m: geom.rho_sparse(Xint[m][0]) for m in range(4)}
P('control: rho(Lambda(e_m)) T0 = 0 (T0 parallel):', all(not (rhoX[m] @ T0).any() for m in range(4)))
# ---------------- blocks
f, da, db, dc, w = geom.basis_labels(G)
ws = (w >> 1) & 7; w0 = w & 1
allowed = (ws == 0) | (ws == 7)
key = (((f * 5 + da) * 10 + db) * 2 + dc) * 16 + w
cand = np.nonzero(allowed)[0]
order = cand[np.argsort(key[cand], kind='stable')]
ks = key[order]; bounds = np.nonzero(np.diff(ks))[0] + 1
blocks_ = np.split(order, bounds)
P('candidate subspace (classes with spatial index parities all equal): dim %d ; blocks: %d ; largest block: %d' % (len(cand), len(blocks_), max(len(b) for b in blocks_)))
gens = [rhoK[0].tocsc(), rhoK[3].tocsc(), rhoK[5].tocsc()]      # K_01, K_12, K_23
allg = [m.tocsr() for m in rhoK]
inv_cols = []; inv_rows = []; inv_data = []; ninv = 0; ub = 0; fails = 0
bydeg = {}
tb = time.time()
for bi, cols in enumerate(blocks_):
    mats = []
    for Kc in gens:
        sub = Kc[:, cols].tocoo()
        if sub.nnz == 0: continue
        ur, inv = np.unique(sub.row, return_inverse=True)
        D = np.zeros((len(ur), len(cols)), dtype=np.int64)
        np.add.at(D, (inv, sub.col), sub.data)
        mats.append(D)
    if mats:
        A = np.vstack(mats)
        basis, piv = geom.nullspace_modp(A)
    else:
        basis = np.eye(len(cols), dtype=np.int64); piv = []
    ub += basis.shape[0]
    for v in basis:
        fr = [geom.ratrec(int(z)) for z in v]
        if any(z is None for z in fr): fails += 1; continue
        d = 1
        for z in fr: d = d * z.denominator // math.gcd(d, z.denominator)
        vi = np.array([int(z * d) for z in fr], dtype=np.int64)
        full = np.zeros(DIM, dtype=np.int64); full[cols] = vi
        if any((m @ full).any() for m in allg): fails += 1; continue
        nz = np.nonzero(vi)[0]
        inv_rows.append(cols[nz]); inv_cols.append(np.full(len(nz), ninv)); inv_data.append(vi[nz]); ninv += 1
        kdeg = int(da[cols[0]] + db[cols[0]] + dc[cols[0]])
        cls = (int(w0[cols[0]]), int(ws[cols[0]] & 1))
        bydeg.setdefault((kdeg, cls), 0); bydeg[(kdeg, cls)] += 1
P('blocks processed (%.1fs). kernel dimension mod p (upper bound): %d ; exactly verified invariant vectors: %d ; reconstruction/verification failures: %d' % (time.time() - tb, ub, ninv, fails))
T = sp.csc_matrix((np.concatenate(inv_data), (np.concatenate(inv_rows), np.concatenate(inv_cols))), shape=(DIM, ninv), dtype=np.int64)
P('max |entry| of the invariant basis:', int(np.abs(T.data).max()), ' ; nnz', T.nnz)
# ---------------- independent count: weights of so(1,3)_C = sl2 x sl2
def lam_weights(wts):
    """multiset of weights of Lambda^k(m): dict (k, weight) -> multiplicity"""
    cur = {(0, (0, 0)): 1}
    for wv in wts:
        new = dict(cur)
        for (k, (a, b)), mlt in cur.items():
            kk = (k + 1, (a + wv[0], b + wv[1])); new[kk] = new.get(kk, 0) + mlt
        cur = new
    return cur
w13 = [(1, 0), (-1, 0), (0, 1), (0, -1), (2, 0), (-2, 0), (0, 2), (0, -2), (1, 1), (1, -1), (-1, 1), (-1, -1), (0, 0), (0, 0)]
def count_inv(wts, terms):
    lam = lam_weights(wts); res = {}
    for (k, (a, b)), mlt in lam.items():
        for wv in wts:
            wt = (a + wv[0], b + wv[1])
            for (tw, sg) in terms:
                if wt == tw: res[k] = res.get(k, 0) + sg * mlt
    return [res.get(k, 0) for k in range(15)]
c13 = count_inv(w13, [((0, 0), 1), ((1, 1), -1), ((1, -1), -1), ((2, 0), 1)])
mine = [sum(v for (k, cls), v in bydeg.items() if k == kk) for kk in range(15)]
P('dim V^{so(1,3)} by Clifford degree, linear algebra :', mine, ' total', sum(mine))
P('dim V^{so(1,3)} by Clifford degree, weight formula :', c13, ' total', sum(c13), ' agree:', mine == c13)
P('by (T-parity w0, P-parity ws) class: ', {cls: sum(v for (k, c2), v in bydeg.items() if c2 == cls) for cls in [(0, 0), (1, 0), (0, 1), (1, 1)]})
# invariants of Lambda^* alone (for reference) and of so(2,3)
def count_lam(wts, terms):
    lam = lam_weights(wts); res = {}
    for (k, wt), mlt in lam.items():
        for (tw, sg) in terms:
            if wt == tw: res[k] = res.get(k, 0) + sg * mlt
    return [res.get(k, 0) for k in range(15)]
P('dim (Lambda^k m)^{so(1,3)} by degree, weight formula:', count_lam(w13, [((0, 0), 1), ((1, 1), -1), ((1, -1), -1), ((2, 0), 1)]))
w23 = [(2, 0), (-2, 0), (0, 2), (0, -2), (1, 1), (1, -1), (-1, 1), (-1, -1), (1, 0), (-1, 0), (0, 1), (0, -1), (0, 0), (0, 0)]
t23 = [((0, 0), 1), ((0, 1), -1), ((3, 0), -1), ((3, 1), 1), ((1, -1), -1), ((1, 2), 1), ((2, -1), 1), ((2, 2), -1)]
c23 = count_inv(w23, t23)
P('dim V^{so(2,3)} by Clifford degree, weight formula :', c23, ' total', sum(c23))
P('dim (Lambda^k m)^{so(2,3)} by degree, weight formula:', count_lam(w23, t23), ' (expected 1 in degrees 0,5,9,14)')
# ---------------- so(2,3): kernel of rho(X_0) on V^{so(1,3)}
Y = (rhoX[0] @ T).tocsc()        # DIM x ninv
ur = np.unique(Y.tocoo().row)
Yd = np.zeros((len(ur), ninv), dtype=np.int64)
Yc = Y.tocoo(); pos = {int(r): i for i, r in enumerate(ur)}
np.add.at(Yd, (np.array([pos[int(r)] for r in Yc.row]), Yc.col), Yc.data)
P('rho(X_0) T: %d nonzero rows, max |entry| %d' % (len(ur), int(np.abs(Yd).max()) if Yd.size else 0))
basis23, piv = geom.nullspace_modp(Yd)
vecs23 = []; f23 = 0
for v in basis23:
    fr = [geom.ratrec(int(z)) for z in v]
    if any(z is None for z in fr): f23 += 1; continue
    d = 1
    for z in fr: d = d * z.denominator // math.gcd(d, z.denominator)
    vi = np.array([int(z * d) for z in fr], dtype=np.int64)
    full = T @ vi
    if any((rhoX[m] @ full).any() for m in range(4)): f23 += 1; continue
    vecs23.append(vi)
P('dim V^{so(2,3)}: mod-p kernel of rho(X_0) on V^{so(1,3)}: %d ; exactly verified (all four X_m): %d ; failures %d ; weight formula %d' % (basis23.shape[0], len(vecs23), f23, sum(c23)))
C23 = np.array(vecs23, dtype=np.int64).T if vecs23 else np.zeros((ninv, 0), dtype=np.int64)
T23 = sp.csc_matrix(T @ sp.csc_matrix(C23))
vdeg = cl.vdeg()
d23 = [0] * 15
for j in range(T23.shape[1]):
    col = T23[:, j].tocoo(); ds = set(vdeg[col.row].tolist()); assert len(ds) == 1; d23[ds.pop()] += 1
P('dim V^{so(2,3)} by Clifford degree, linear algebra :', d23, ' agree with weight formula:', d23 == c23)
pickle.dump(dict(T=T, T23=T23, C23=C23, g=G.g, bydeg=bydeg), open('/tmp/claude-1000/s/072839315055/scratchpad/x667/s4_inv.pkl', 'wb'))
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s4_inv.txt', 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
