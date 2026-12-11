# x670 - Clifford algebra Cl(m,m), real integer matrices, exact arithmetic.
# Convention C0: {G_a,G_b} = 2 g_ab, g = diag(+1 (m times), -1 (m times)).
import itertools
import numpy as np


def gammas(m):
    """Return (G, sig): G list of n=2m real int64 matrices of size 2^m, sig list of +-1.
    Ordering: m generators of square +1 first, then m of square -1."""
    s1 = np.array([[0, 1], [1, 0]], dtype=np.int64)
    e2 = np.array([[0, 1], [-1, 0]], dtype=np.int64)   # square -1
    s3 = np.array([[1, 0], [0, -1]], dtype=np.int64)
    I2 = np.eye(2, dtype=np.int64)
    pos, neg = [], []
    for k in range(m):
        for mat, bucket in ((s1, pos), (e2, neg)):
            f = [s3] * k + [mat] + [I2] * (m - k - 1)
            M = f[0]
            for x in f[1:]:
                M = np.kron(M, x)
            bucket.append(M)
    G = pos + neg
    sig = [1] * m + [-1] * m
    return G, sig


def check_clifford(G, sig):
    n = len(G)
    N = G[0].shape[0]
    I = np.eye(N, dtype=np.int64)
    for a in range(n):
        for b in range(n):
            ac = G[a] @ G[b] + G[b] @ G[a]
            want = (2 * sig[a] * I) if a == b else 0 * I
            if not np.array_equal(ac, want):
                return False
    return True


def mono(G, idx):
    """Product of generators in the given order."""
    N = G[0].shape[0]
    M = np.eye(N, dtype=np.int64)
    for a in idx:
        M = M @ G[a]
    return M


def gamma3(G, j, a, b):
    """Antisymmetrised G_jab (lower indices): zero unless j,a,b distinct."""
    if j == a or j == b or a == b:
        return None
    return G[j] @ G[a] @ G[b]


def all_monomials(G):
    """dict: sorted tuple -> matrix, for all subsets (use only for small m)."""
    n = len(G)
    out = {}
    for k in range(n + 1):
        for I in itertools.combinations(range(n), k):
            out[I] = mono(G, I)
    return out


def volume(G):
    return mono(G, range(len(G)))


def find_C(G, sign):
    """Find a monomial C with C G_a = sign * G_a^T C for all a (sign = +1 or -1).
    Returns (C, subset)."""
    n = len(G)
    # G_a^T = +G_a for symmetric generators, -G_a for antisymmetric ones.
    sym = [np.array_equal(g, g.T) for g in G]
    asym_idx = [a for a in range(n) if not sym[a]]
    sym_idx = [a for a in range(n) if sym[a]]
    for cand in (asym_idx, sym_idx):
        C = mono(G, cand)
        ok = all(np.array_equal(C @ G[a], sign * (G[a].T @ C)) for a in range(n))
        if ok:
            return C, tuple(cand)
    return None, None


def lcg(seed):
    """Deterministic generator of small integers (no dependence on numpy's RNG version)."""
    state = [seed & 0xFFFFFFFF]

    def nxt(lo, hi):
        state[0] = (1103515245 * state[0] + 12345) & 0x7FFFFFFF
        return lo + (state[0] >> 8) % (hi - lo + 1)
    return nxt
