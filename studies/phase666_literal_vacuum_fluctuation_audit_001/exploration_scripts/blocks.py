"""x667 helpers: multi-parity block extraction and exact reduction to invariant subspaces."""
import numpy as np, scipy.sparse as sp, itertools
from fractions import Fraction as Fr
import cl
from cl import NAX, NM, DIM, POP


def class_idx(K):
    return [b * NM + (K ^ (1 << b)) for b in range(NAX)]


def groups_for_axes(axes):
    """blocks = orbits of the parity classes under xor with the given axes. returns list of (baseK, [classes])"""
    amask = 0
    for a in axes: amask |= 1 << a
    shifts = []
    for r in range(len(axes) + 1):
        for comb in itertools.combinations(axes, r):
            m = 0
            for a in comb: m |= 1 << a
            shifts.append(m)
    res = []
    for K in range(NM):
        if K & amask: continue
        res.append((K, [K ^ s for s in shifts]))
    return res


def block_array(S, groups, check=True):
    """S: sparse (DIM x DIM) int64.  returns (A, idx): A[g] dense block of group g, idx[g] the basis indices."""
    n = NAX * len(groups[0][1])
    idx = np.empty((len(groups), n), dtype=np.int64)
    for g, (K0, classes) in enumerate(groups):
        idx[g] = np.concatenate([class_idx(K) for K in classes])
    order = idx.reshape(-1)
    inv = np.full(DIM, -1, dtype=np.int64); inv[order] = np.arange(len(order))
    Sc = sp.coo_matrix(S); Sc.sum_duplicates()
    r = inv[Sc.row]; c = inv[Sc.col]
    assert np.all(r >= 0) and np.all(c >= 0)
    if check: assert np.all(r // n == c // n), 'not block diagonal'
    A = np.zeros((len(groups), n, n), dtype=np.int64)
    np.add.at(A, (r // n, r % n, c % n), Sc.data)
    return A, idx


def type_of(K, sig, axes):
    pos = sum(1 for a in range(NAX) if (K >> a) & 1 and sig[a] > 0 and a not in axes)
    neg = sum(1 for a in range(NAX) if (K >> a) & 1 and sig[a] < 0 and a not in axes)
    return (pos, neg)


def solve_in_span(Vm, Y):
    """Vm: list of r independent column vectors (each a list of Fractions, length n); Y: a vector.
    returns coefficients x with sum x_i V_i = Y, or None if Y is not in the span (exact)."""
    n = len(Y); r = len(Vm)
    # augmented system
    A = [[Vm[i][t] for i in range(r)] + [Y[t]] for t in range(n)]
    row = 0; piv = []
    for c in range(r):
        p = next((i for i in range(row, n) if A[i][c] != 0), None)
        if p is None: return None
        A[row], A[p] = A[p], A[row]
        pv = A[row][c]; A[row] = [x / pv for x in A[row]]
        for i in range(n):
            if i != row and A[i][c] != 0:
                f = A[i][c]; A[i] = [x - f * y for x, y in zip(A[i], A[row])]
        piv.append(c); row += 1
    for i in range(row, n):
        if A[i][r] != 0: return None
    return [A[i][r] for i in range(r)]


def restrict(Mb, Vm):
    """Mb: n x n matrix (list of lists / array); Vm: list of r column vectors spanning an invariant subspace.
    returns r x r matrix X (Fractions) with Mb Vm = Vm X, or None if not invariant."""
    n = len(Vm[0]); r = len(Vm)
    X = [[Fr(0)] * r for _ in range(r)]
    for i in range(r):
        y = [sum(Fr(int(Mb[t][s])) * Vm[i][s] for s in range(n) if Vm[i][s] != 0) for t in range(n)]
        x = solve_in_span(Vm, y)
        if x is None: return None
        for j in range(r): X[j][i] = x[j]
    return X
