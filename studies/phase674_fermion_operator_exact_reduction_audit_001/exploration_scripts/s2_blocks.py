"""x675 s2: side S (ray axis 3, stabiliser so(1,2) on axes 0,1,2).  Boost K_01 is diagonal after a rational light-cone change of
the form index.  Weight spaces, highest-weight (multiplicity) spaces U_j, exact restriction of all operators, exact closure tests.
Also: invariant bilinear forms (10-dimensional candidate family), unitary shift, symmetry type of M_T.  Saves blocks_S.pkl."""
import sys, time, pickle, random, math
from fractions import Fraction as Fr
import numpy as np
from core import *
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x673')
from geo import det_modp, rank_modp, rref_modp, P1, P2, P3

t0 = time.time()
geo = Geom(); sp = Spin(1)
op = Ops(geo, sp, 3)
k01 = geo.kidx(0, 1); k02 = geo.kidx(0, 2); k12 = geo.kidx(1, 2)
A = geo.K[k01]
# form-index part N[c][b] = -A[b][c]
Wb = np.zeros((14, 14), dtype=np.int64); wform = []
for k in range(7):
    u, v = 2 * k, 2 * k + 1
    w = A[u][v]
    assert A[v][u] == w and all(A[u][c] == 0 for c in range(14) if c != v) and all(A[v][c] == 0 for c in range(14) if c != u)
    if w != 0:
        Wb[u, u] = 1; Wb[v, u] = 1; wform.append(-w)       # column u: (1,1)  eigenvalue -w
        Wb[u, v] = 1; Wb[v, v] = -1; wform.append(w)       # column v: (1,-1) eigenvalue +w
    else:
        Wb[u, u] = 1; Wb[v, v] = 1; wform += [Fr(0), Fr(0)]
Nf = np.array([[-A[b][c] for b in range(14)] for c in range(14)], dtype=object)
assert all((Nf.dot(Wb[:, c].astype(object)) == wform[c] * Wb[:, c].astype(object)).all() for c in range(14))
print('boost K_01: form-index weights', [str(x) for x in wform])
s4, den = sp.s4(A)
assert np.array_equal(s4, np.diag(np.diag(s4)))
sdiag = [Fr(int(s4[i, i]), den) for i in range(NS)]
print('spinor weights of the boost (value: count):', {str(w): sdiag.count(w) for w in sorted(set(sdiag))})
wt = [wform[c] + sdiag[al] for c in range(14) for al in range(NS)] + list(sdiag)
I128 = np.eye(NS, dtype=np.int64)
T = np.zeros((NV, NV), dtype=np.int64); T2 = np.zeros((NV, NV), dtype=np.int64)
Wi2 = np.rint(2 * np.linalg.inv(Wb)).astype(np.int64); assert np.array_equal(Wi2 @ Wb, 2 * np.eye(14, dtype=np.int64))
T[:14 * NS, :14 * NS] = np.kron(Wb, I128); T[14 * NS:, 14 * NS:] = I128
T2[:14 * NS, :14 * NS] = np.kron(Wi2, I128); T2[14 * NS:, 14 * NS:] = 2 * I128
def tr_(X): return rnorm((imul(imul(T2, X[0]), T), 2 * X[1]))
J = tr_(rho(sp, A))
Jd = np.diag(J[0]); assert np.array_equal(J[0], np.diag(Jd)) and all(Fr(int(Jd[i]), J[1]) == wt[i] for i in range(NV))
print('rho(K_01) is diagonal in the adapted basis with the stated weights: True')
wts = sorted(set(wt))
dimW = {w: wt.count(w) for w in wts}
print('weight multiplicities on V_F:', {str(w): dimW[w] for w in wts})
# characters: multiplicity of spin j = dim W_j - dim W_{j+1}, separately for nu and zeta
for nm, rng in (('nu', range(14 * NS, NV)), ('zeta', range(14 * NS)), ('all', range(NV))):
    cnt = {}
    for i in rng: cnt[wt[i]] = cnt.get(wt[i], 0) + 1
    js = sorted(w for w in cnt if w > 0)
    mult = {str(j): cnt[j] - cnt.get(j + 1, 0) for j in js}
    print('  spin multiplicities in %s:' % nm, mult, ' check sum (2j+1) m_j =', sum((2 * j + 1) * (cnt[j] - cnt.get(j + 1, 0)) for j in js))
assert all(w.denominator == 2 for w in wts), 'only half-odd weights expected'
print('all weights half-odd (no integer spin, in particular no stabiliser-invariant vector): True')

# raising operator
C = geo.C
ad = [[C[14 + k01, 14 + a, 14 + b] for a in (k02, k12)] for b in (k02, k12)]     # ad(K01) on span(K02,K12): [b][a]
print('ad(K_01) on (K_02,K_12):', ad)
# eigenvector with eigenvalue +1: E = x K02 + y K12
x, y = Fr(1), None
# rows: b=K02: ad[0][0] x + ad[0][1] y = x ; b=K12: ad[1][0] x + ad[1][1] y = y
y = (x - ad[0][0] * x) / ad[0][1]
assert ad[1][0] * x + ad[1][1] * y == y
Ep = [[x * geo.K[k02][c][b] + y * geo.K[k12][c][b] for b in range(14)] for c in range(14)]
Em = [[x * geo.K[k02][c][b] - y * geo.K[k12][c][b] for b in range(14)] for c in range(14)]
EP = tr_(rho(sp, Ep)); EM = tr_(rho(sp, Em))
idx = {w: [i for i in range(NV) if wt[i] == w] for w in wts}
# E+ raises the weight by one
nzr, nzc = np.nonzero(EP[0])
assert all(wt[r_] == wt[c_] + 1 for r_, c_ in zip(nzr, nzc)), 'E+ does not raise by one'
nzr, nzc = np.nonzero(EM[0])
assert all(wt[r_] == wt[c_] - 1 for r_, c_ in zip(nzr, nzc))
print('E+ = K_02 %+s K_12 raises the boost weight by one, E- lowers: True' % y)

def crt2(a1, p1, a2, p2):
    return (a1 + p1 * ((a2 - a1) * pow(p1, -1, p2) % p2)) % (p1 * p2)

def ratrec_big(a, mod):
    a %= mod
    if a == 0: return Fr(0)
    Bd = math.isqrt(mod // 2)
    r0, r1 = mod, a; s0, s1 = 0, 1
    while r1 > Bd:
        q = r0 // r1
        r0, r1 = r1, r0 - q * r1; s0, s1 = s1, s0 - q * s1
    if s1 == 0 or abs(s1) > Bd: return None
    if s1 < 0: r1, s1 = -r1, -s1
    return Fr(r1, s1)

def nullspace_exact(Mx):
    """rational nullspace (rows) of an integer matrix, rref form with identity on the free columns; verified exactly."""
    nn = Mx.shape[1]
    res = []
    for p in (P1, P2, P3):
        Rm, piv = rref_modp(Mx, p)
        res.append((Rm, piv))
    assert res[0][1] == res[1][1] == res[2][1]
    piv = res[0][1]; ps = set(piv); free = [c for c in range(nn) if c not in ps]
    mod = P1 * P2 * P3
    N = np.zeros((len(free), nn), dtype=object)
    for i, f in enumerate(free):
        N[i, f] = Fr(1)
        for rr, pc in enumerate(piv):
            a = crt2(crt2(int(-res[0][0][rr, f]) % P1, P1, int(-res[1][0][rr, f]) % P2, P2), P1 * P2, int(-res[2][0][rr, f]) % P3, P3)
            q = ratrec_big(a, mod); assert q is not None
            N[i, pc] = q
    # integer scaling of every vector and exact verification
    Ni = np.zeros(N.shape, dtype=object); sc = []
    for i in range(len(free)):
        d = 1
        for x in N[i]:
            if x != 0: d = lcm(d, Fr(x).denominator)
        Ni[i] = [int(Fr(x) * d) for x in N[i]]; sc.append(d)
    chk = Mx.astype(object).dot(Ni.T)
    assert not chk.any(), 'nullspace verification failed'
    return Ni, free, sc, len(piv)

blocks = {}
names_ops = {'A_nu': op.A_nu, 'A_I': op.A_I, 'B': op.B, 'K0': op.K0}
for s in (1, -1):
    for epsC in (1, -1):
        names_ops['M4_s%+d_e%+d' % (s, epsC)] = (Mop(sp, T_chiral4(sp, s), epsC), 1)
for epsC in (1, -1):
    names_ops['M4_plain_e%+d' % epsC] = (Mop(sp, T_plain4(sp), epsC), 1)
opsT = {nm: tr_(X) for nm, X in names_ops.items()}
# every operator preserves the weight
for nm, X in opsT.items():
    nzr, nzc = np.nonzero(X[0])
    assert all(wt[r_] == wt[c_] for r_, c_ in zip(nzr, nzc)), nm
print('all operators preserve the boost weight: True   [%.0f s]' % (time.time() - t0))
jmax = max(wts)
for j in [w for w in wts if w > 0]:
    Ij = idx[j]
    if j + 1 in idx:
        Ej = EP[0][np.ix_(idx[j + 1], Ij)]
        Ni, free, sc, rk = nullspace_exact(Ej)
    else:
        Ni = np.eye(len(Ij), dtype=object); free = list(range(len(Ij))); sc = [1] * len(Ij); rk = 0
    mj = Ni.shape[0]
    blk = {'dim': mj, 'weightdim': len(Ij)}
    # nu content of the block: basis vectors are mixed; count nu-dimension via projection rank later (characters above suffice)
    for nm, X in opsT.items():
        Xj = X[0][np.ix_(Ij, Ij)].astype(object)
        ON = Xj.dot(Ni.T)                                   # columns: images of basis vectors
        Xr = np.empty((mj, mj), dtype=object)
        for a in range(mj):
            for b in range(mj): Xr[a, b] = Fr(int(ON[free[a], b]), sc[a] * X[1])
        # closure: X Ni^T = Ni^T Xr   (exact)
        lhs = ON
        rhs = Ni.T.dot(Xr) * X[1]
        assert (lhs == rhs).all(), ('closure fails', nm, j)
        blk[nm] = Xr
    # lowering chain: E-^(2j) on highest-weight vectors -> lowest-weight vectors (for the invariant form on the multiplicity space)
    blk['Ni'] = Ni; blk['idx'] = Ij
    blocks[j] = blk
    print('spin j = %s: weight space %d, rank E+ %d, multiplicity space U_j of dimension %d; all %d operators restrict exactly (closure verified)   [%.0f s]'
          % (j, len(Ij), rk, mj, len(opsT), time.time() - t0))
print('sum (2j+1) dim U_j =', sum((2 * j + 1) * b['dim'] for j, b in blocks.items()))
pickle.dump({'blocks': blocks, 'wt': wt, 'T': T, 'T2': T2, 'EM': EM, 'EP': EP}, open('blocks_S.pkl', 'wb'))

# full-space determinant check (mod p): det_V(s A_nu + y B + K0 + m M) = prod_j det_j(...)^(2j+1)
def fmod(q, p): q = Fr(q); return int(q.numerator) % p * pow(int(q.denominator) % p, p - 2, p) % p
def blockdet(j, coefs, p):
    mj = blocks[j]['dim']
    Mx = np.zeros((mj, mj), dtype=np.int64)
    for nm, c in coefs.items():
        Xr = blocks[j][nm]
        Mx = (Mx + fmod(c, p) * np.array([[fmod(x, p) for x in row] for row in Xr], dtype=np.int64)) % p
    return det_modp(Mx, p)
for coefs in ({'A_nu': Fr(3), 'B': Fr(5), 'K0': Fr(1)}, {'A_nu': Fr(2), 'A_I': Fr(7), 'B': Fr(3), 'K0': Fr(1), 'M4_s+1_e+1': Fr(1, 8)}):
    for p in (P1, P2):
        Mx = np.zeros((NV, NV), dtype=np.int64)
        for nm, c in coefs.items():
            X = names_ops[nm]
            Mx = (Mx + (fmod(Fr(c) / X[1], p) * (X[0] % p)) % p) % p
        dfull = det_modp(Mx, p)
        prod = 1
        for j in blocks: prod = prod * pow(blockdet(j, coefs, p), int(2 * j + 1), p) % p
        print('full 1920-dim determinant = prod_j det(U_j block)^(2j+1) at', {k: str(v) for k, v in coefs.items()}, 'mod', p, ':', dfull == prod, ' (nonzero: %s)' % (dfull != 0))
        assert dfull == prod
print('time %.0f s' % (time.time() - t0))
