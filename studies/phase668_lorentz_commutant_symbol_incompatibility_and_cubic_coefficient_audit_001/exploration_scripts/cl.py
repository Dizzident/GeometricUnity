"""x669 common Clifford helpers (own code). Monomials e_J = product of gamma_j, j in J increasing; J as bitmask.
gamma_a^2 = q_a (any nonzero rational; +-1 for orthonormal)."""
import numpy as np

def popcount(x):
    x = np.asarray(x, dtype=np.int64)
    c = np.zeros_like(x)
    y = x.copy()
    while np.any(y):
        c += y & 1
        y >>= 1
    return c

class Cl:
    def __init__(self, q):
        self.q = list(q)
        self.n = len(q)
        self.N = 1 << self.n
        self.full = self.N - 1
        self.unit = all(abs(x) == 1 for x in q)

    def sign(self, I, J):
        """e_I e_J = sign(I,J) e_{I^J}; vectorised over int arrays (broadcast). Returns int64 array (may be non +-1 if q not unit)."""
        I = np.asarray(I, dtype=np.int64); J = np.asarray(J, dtype=np.int64)
        I, J = np.broadcast_arrays(I, J)
        inv = np.zeros(I.shape, dtype=np.int64)
        s = np.ones(I.shape, dtype=np.int64)
        for i in range(self.n):
            bi = (I >> i) & 1
            below = J & ((1 << i) - 1)
            inv += bi * popcount(below)
            both = bi & ((J >> i) & 1)
            if self.q[i] != 1:
                s = np.where(both == 1, s * self.q[i], s)
        return s * (1 - 2 * (inv & 1))

def perm_sign3(j, a, b):
    """sign of the permutation sorting (j,a,b) (distinct)."""
    s = 1
    if j > a: s = -s
    if j > b: s = -s
    if a > b: s = -s
    return s
