import numpy as np, itertools, math
from functools import reduce
from collections import Counter

I2 = np.eye(2, dtype=np.int64)
SX = np.array([[0, 1], [1, 0]], dtype=np.int64)
SZ = np.array([[1, 0], [0, -1]], dtype=np.int64)
EP = np.array([[0, 1], [-1, 0]], dtype=np.int64)


def build(n=7):
    P, N = [], []
    dim = 1
    for k in range(n):
        P = [np.kron(g, SZ) for g in P]
        N = [np.kron(g, SZ) for g in N]
        P.append(np.kron(np.eye(dim, dtype=np.int64), SX))
        N.append(np.kron(np.eye(dim, dtype=np.int64), EP))
        dim *= 2
    return P, N


P, N = build()
G = P + N                      # indices 0..6 square +1, 7..13 square -1
ETA = [1] * 7 + [-1] * 7
BASE = [6, 11, 12, 13]         # time P6, space N4 N5 N6
FIB = [0, 1, 2, 3, 4, 5, 7, 8, 9, 10]   # P0..P5, N0..N3 : (6,4)
mm = lambda *a: reduce(np.matmul, a)
OMEGA = mm(*G)
C = mm(*P)
J = mm(*[G[i] for i in FIB])   # fibre volume element
V4 = mm(*[G[i] for i in BASE])
E = np.eye(128, dtype=np.int64)
om = np.diag(OMEGA)
IDXP = np.where(om == om[0])[0]  # provisional; scripts choose the name
IDXM = np.where(om != om[0])[0]

# Cartan (each squares to +1)
Hc = [P[k] @ N[k] for k in range(4)] + [1j * (P[4] @ P[5]), 1j * (N[4] @ N[5]), P[6] @ N[6]]


def chain(idx):
    return [G[a] @ G[b] for a, b in zip(idx[:-1], idx[1:])]


def all_biv(idx):
    return [G[a] @ G[b] for a, b in itertools.combinations(idx, 2)]


PRIME = 1000003


def rank_modp(M, p=PRIME):
    M = np.array(M, dtype=np.int64) % p
    r = 0
    rows, cols = M.shape
    for c in range(cols):
        if r == rows:
            break
        nz = np.nonzero(M[r:, c])[0]
        if len(nz) == 0:
            continue
        piv = r + nz[0]
        if piv != r:
            M[[r, piv]] = M[[piv, r]]
        inv = pow(int(M[r, c]), p - 2, p)
        M[r] = (M[r] * inv) % p
        f = M[:, c].copy()
        f[r] = 0
        sel = np.nonzero(f)[0]
        if len(sel):
            M[sel] = (M[sel] - np.outer(f[sel], M[r])) % p
        r += 1
    return r


def inv_space(gens, diags, n, kind):
    """Solutions X (n x n real) of  g^T X + X g = 0 (kind='form')  or  g X - X g = 0 (kind='comm')
    for all g in gens+diag gens.  diags: list of diagonal vectors (diag generators) used to
    restrict the support exactly.  Returns (num_unknowns, nullity_upper_bound_modp, null basis float)."""
    mask = np.ones((n, n), dtype=bool)
    for d in diags:
        if kind == 'form':
            mask &= (d[:, None] + d[None, :] == 0)
        else:
            mask &= (d[:, None] == d[None, :])
    ii, jj = np.nonzero(mask)
    m = len(ii)
    Gram = np.zeros((m, m), dtype=np.int64)
    for g in gens:
        # column for unknown (i,j): g^T E_ij + E_ij g  (form)   or  g E_ij - E_ij g (comm)
        A = np.zeros((m, n, n), dtype=np.int64)
        ar = np.arange(m)
        if kind == 'form':
            # (g^T E_ij)[r,c] = g[i,r] delta_{c j} ; (E_ij g)[r,c] = delta_{r i} g[j,c]
            A[ar, :, jj] += g[ii, :]
            A[ar, ii, :] += g[jj, :]
        else:
            # (g E_ij)[r,c] = g[r,i] delta_{cj} ; (E_ij g)[r,c] = delta_{ri} g[j,c]
            A[ar, :, jj] += g[:, ii].T
            A[ar, ii, :] -= g[jj, :]
        A = A.reshape(m, n * n)
        Gram += A @ A.T
    r = rank_modp(Gram)
    w, v = np.linalg.eigh(Gram.astype(float))
    nullf = int((w < 1e-6 * max(1, w.max())).sum())
    basis = []
    for k in range(nullf):
        X = np.zeros((n, n))
        X[ii, jj] = v[:, k]
        basis.append(X)
    return m, m - r, nullf, basis


# ---------- weights ----------
def spinor_weights(idx):
    """weights (doubled: entries +-1) of the coordinate subspace idx, with multiplicity, via projector traces"""
    out = Counter()
    sub = np.ix_(idx, idx)
    Hs = [h[sub] for h in Hc]
    n = len(idx)
    for s in itertools.product([1, -1], repeat=7):
        Pm = np.eye(n, dtype=complex)
        for sk, h in zip(s, Hs):
            Pm = Pm @ (np.eye(n) + sk * h) / 2
        t = np.trace(Pm)
        assert abs(t.imag) < 1e-9 and abs(t.real - round(t.real)) < 1e-9
        if round(t.real):
            out[s] = int(round(t.real))
    return out


def perm_sign(p):
    s = 1
    p = list(p)
    for i in range(len(p)):
        while p[i] != i:
            j = p[i]
            p[i], p[j] = p[j], p[i]
            s = -s
    return s


def weylD(n):
    els = []
    for p in itertools.permutations(range(n)):
        sg = perm_sign(p)
        for signs in itertools.product([1, -1], repeat=n):
            if signs.count(-1) % 2:
                continue
            els.append((sg, p, signs))
    return els


def rhoD(n):
    return tuple(2 * (n - 1 - i) for i in range(n))  # doubled


def wrho_list(n):
    r = rhoD(n)
    return [(sg, tuple(signs[i] * r[p[i]] for i in range(n))) for sg, p, signs in weylD(n)]


def mult(X, lam, blocks):
    """multiplicity of irrep with highest weight lam (doubled ints, concatenated over blocks) in the
    weight multiset X.  blocks = list of (start, n) D_n factors.  Racah/Klimyk alternating sum."""
    lists = []
    for st, n in blocks:
        r = rhoD(n)
        lists.append([(sg, tuple(r[i] - wr[i] for i in range(n))) for sg, wr in wrho_list(n)])
    tot = 0
    for combo in itertools.product(*lists):
        sg = 1
        mu = list(lam)
        for (st, n), (s, sh) in zip(blocks, combo):
            sg *= s
            for i in range(n):
                mu[st + i] += sh[i]
        tot += sg * X.get(tuple(mu), 0)
    return tot


def dimD(lam):
    n = len(lam)
    r = rhoD(n)
    l = [a + b for a, b in zip(lam, r)]
    num = den = 1
    for i in range(n):
        for j in range(i + 1, n):
            num *= (l[i] - l[j]) * (l[i] + l[j])
            den *= (r[i] - r[j]) * (r[i] + r[j])
    assert num % den == 0
    return num // den


def tensor(X, Y):
    out = Counter()
    for a, ma in X.items():
        for b, mb in Y.items():
            out[tuple(x + y for x, y in zip(a, b))] += ma * mb
    return out


def vec_weights(slots):
    out = Counter()
    for k in slots:
        for s in (2, -2):
            w = [0] * 7
            w[k] = s
            out[tuple(w)] += 1
    return out
