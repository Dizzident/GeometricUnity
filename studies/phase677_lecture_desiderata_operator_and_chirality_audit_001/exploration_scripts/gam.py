"""x678 real gamma matrices for split signature (m,m): signed permutation matrices, integer.
axes 0..m-1 square +1, axes m..2m-1 square -1.  g_a g_b + g_b g_a = 2 eta_ab."""
import numpy as np
from functools import reduce

def gammas(m):
    sx = np.array([[0, 1], [1, 0]], dtype=np.int64)
    ep = np.array([[0, 1], [-1, 0]], dtype=np.int64)
    sz = np.array([[1, 0], [0, -1]], dtype=np.int64)
    i2 = np.eye(2, dtype=np.int64)
    kron = lambda *a: reduce(np.kron, a)
    plus, minus = [], []
    for k in range(m):
        plus.append(kron(*([sz] * k + [sx] + [i2] * (m - k - 1))))
        minus.append(kron(*([sz] * k + [ep] + [i2] * (m - k - 1))))
    G = plus + minus
    eta = [1] * m + [-1] * m
    N = 2 ** m
    for a in range(2 * m):
        for b in range(2 * m):
            acc = G[a] @ G[b] + G[b] @ G[a]
            assert (acc == (2 * eta[a] if a == b else 0) * np.eye(N, dtype=np.int64)).all()
    Om = reduce(lambda x, y: x @ y, G)
    return G, eta, Om

def rank_mod(M, p):
    """rank of integer matrix modulo prime p (p < 2^31), numpy elimination."""
    A = np.array(M, dtype=np.int64) % p
    r = 0
    rows, cols = A.shape
    for c in range(cols):
        if r == rows: break
        nz = np.nonzero(A[r:, c])[0]
        if nz.size == 0: continue
        i = r + nz[0]
        if i != r: A[[r, i]] = A[[i, r]]
        inv = pow(int(A[r, c]), p - 2, p)
        A[r] = (A[r] * inv) % p
        f = A[:, c].copy(); f[r] = 0
        idx = np.nonzero(f)[0]
        if idx.size:
            A[idx] = (A[idx] - np.outer(f[idx], A[r]) % p) % p
        r += 1
    return r

def null_mod(M, p):
    """basis of right null space modulo p (rows), via RREF."""
    A = np.array(M, dtype=np.int64) % p
    rows, cols = A.shape
    piv = []; r = 0
    for c in range(cols):
        if r == rows: break
        nz = np.nonzero(A[r:, c])[0]
        if nz.size == 0: continue
        i = r + nz[0]
        if i != r: A[[r, i]] = A[[i, r]]
        inv = pow(int(A[r, c]), p - 2, p)
        A[r] = (A[r] * inv) % p
        f = A[:, c].copy(); f[r] = 0
        idx = np.nonzero(f)[0]
        if idx.size:
            A[idx] = (A[idx] - np.outer(f[idx], A[r]) % p) % p
        piv.append(c); r += 1
    free = [c for c in range(cols) if c not in piv]
    basis = []
    for fcol in free:
        v = np.zeros(cols, dtype=np.int64); v[fcol] = 1
        for k, c in enumerate(piv):
            v[c] = (-A[k, fcol]) % p
        basis.append(v)
    return basis, piv

P1 = 2147483629
P2 = 2147483587
