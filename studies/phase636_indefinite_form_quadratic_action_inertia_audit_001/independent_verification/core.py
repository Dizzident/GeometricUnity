"""Independent reconstruction for phase636 check. Own code, from STUDY.md definitions only."""
from fractions import Fraction
import numpy as np
import scipy.sparse as sp


# ---------- exact inertia (Fraction congruence diagonalisation) ----------
def inertia_exact(A):
    n = len(A)
    A = [[Fraction(int(x)) if not isinstance(x, Fraction) else x for x in row] for row in A]
    for i in range(n):
        for j in range(n):
            assert A[i][j] == A[j][i], "not symmetric"
    active = list(range(n))
    pos = neg = 0
    while active:
        piv = None
        for i in active:
            if A[i][i] != 0:
                piv = i
                break
        if piv is None:
            found = None
            for ii, i in enumerate(active):
                for j in active[ii + 1:]:
                    if A[i][j] != 0:
                        found = (i, j)
                        break
                if found:
                    break
            if not found:
                break
            i, j = found
            # congruence: e_i -> e_i + e_j
            for k in range(n):
                A[i][k] += A[j][k]
            for k in range(n):
                A[k][i] += A[k][j]
            piv = i
        d = A[piv][piv]
        assert d != 0
        if d > 0:
            pos += 1
        else:
            neg += 1
        prow = A[piv][:]
        for k in active:
            if k == piv:
                continue
            f = A[k][piv] / d
            if f != 0:
                rk = A[k]
                for m in active:
                    rk[m] -= f * prow[m]
        for k in active:
            A[k][piv] = Fraction(0)
            A[piv][k] = Fraction(0)
        active.remove(piv)
    return (pos, neg, n - pos - neg)


def nullspace_exact(A):
    """Rational nullspace basis (as integer-free Fraction columns) of a matrix (list of rows)."""
    m = len(A)
    n = len(A[0]) if m else 0
    R = [[Fraction(int(x)) if not isinstance(x, Fraction) else x for x in row] for row in A]
    pivcols = []
    r = 0
    for c in range(n):
        p = None
        for i in range(r, m):
            if R[i][c] != 0:
                p = i
                break
        if p is None:
            continue
        R[r], R[p] = R[p], R[r]
        inv = 1 / R[r][c]
        R[r] = [x * inv for x in R[r]]
        for i in range(m):
            if i != r and R[i][c] != 0:
                f = R[i][c]
                R[i] = [x - f * y for x, y in zip(R[i], R[r])]
        pivcols.append(c)
        r += 1
        if r == m:
            break
    free = [c for c in range(n) if c not in pivcols]
    basis = []
    for fcol in free:
        v = [Fraction(0)] * n
        v[fcol] = Fraction(1)
        for i, pc in enumerate(pivcols):
            v[pc] = -R[i][fcol]
        basis.append(v)
    return basis  # list of vectors


def restrict(Rm, K):
    """K^T Rm K, exact; K list of vectors."""
    n = len(Rm)
    RK = [[sum(Rm[i][j] * v[j] for j in range(n) if v[j] != 0) for i in range(n)] for v in K]
    return [[sum(u[i] * RK[b][i] for i in range(n) if u[i] != 0) for b in range(len(K))] for u in K]


def residue_exact(Mfun, xi0, nvec):
    """Mfun(xi)-> dense integer matrix (list of lists). Returns inertia of M(xi0), inertia of R on ker M(xi0), kernel basis, R."""
    M0 = Mfun(xi0)
    Mn = Mfun(nvec)
    Ms = Mfun([a + b for a, b in zip(xi0, nvec)])
    n = len(M0)
    Rm = [[Ms[i][j] - M0[i][j] - Mn[i][j] for j in range(n)] for i in range(n)]
    K = nullspace_exact(M0)
    RK = restrict(Rm, K)
    return inertia_exact(M0), inertia_exact(RK), K, Rm


# ---------- Clifford blade algebra, vectorised over all blades ----------
class Cliff:
    def __init__(self, sig):
        self.sig = list(sig)
        self.n = n = len(sig)
        self.N = N = 1 << n
        self.pc = np.array([bin(i).count("1") for i in range(N)], dtype=np.int64)
        self.negmask = sum(1 << i for i in range(n) if sig[i] < 0)
        self.posmask = sum(1 << i for i in range(n) if sig[i] > 0)
        self.J = np.arange(N, dtype=np.int64)
        ph = {0: 1j, 1: 1, 2: 1, 3: 1j}
        self.phase = np.array([ph[g % 4] for g in self.pc], dtype=complex)
        # B(f_J) = -Re Tr(f_J f_J)/dim = -phase^2 * e_J^2
        sq = self.sign_AB_arr_self()
        b = -(self.phase ** 2) * sq
        assert np.all(b.imag == 0)
        self.B = b.real.astype(np.int64)

    def sign_scalar(self, a, b):
        s = 0
        for i in range(self.n):
            if a >> i & 1:
                s += bin(b & ((1 << i) - 1)).count("1")
        s += bin(a & b & self.negmask).count("1")
        return -1 if s & 1 else 1

    def sign_AB_arr_self(self):
        return np.array([self.sign_scalar(int(j), int(j)) for j in self.J], dtype=np.int64)

    def sign_left(self, a):
        """sign of e_a * e_J for all J (array)."""
        J = self.J
        s = np.zeros(self.N, dtype=np.int64)
        for i in range(self.n):
            if a >> i & 1:
                s += self.pc[J & ((1 << i) - 1)]
        s += self.pc[J & a & self.negmask]
        return 1 - 2 * (s & 1)

    def sign_right(self, a):
        """sign of e_J * e_a for all J."""
        J = self.J
        s = np.zeros(self.N, dtype=np.int64)
        for j in range(self.n):
            if a >> j & 1:
                s += self.pc[J >> (j + 1)]
        s += self.pc[J & a & self.negmask]
        return 1 - 2 * (s & 1)

    def triple(self, j, a, b):
        """gamma_j gamma_a gamma_b for distinct j,a,b -> (sign, mask)."""
        m = 1 << j
        s = self.sign_scalar(m, 1 << a)
        m ^= 1 << a
        s *= self.sign_scalar(m, 1 << b)
        m ^= 1 << b
        return s, m


def symbol_components(cl, kind="E3A"):
    """Return list over a of sparse matrices sigma_a so that sigma(xi)=sum xi_a sigma_a.
    Field index (b, J) -> b*N + J : theta^b (x) f_J. Output same indexing.
    E3A: S_j = sum_{a,b} A(i gamma_jab, F^{ab}),  A(X,Y)=i(XY+YX), F_ab = xi_a al_b - xi_b al_a.
    """
    n, N = cl.n, cl.N
    comps = []
    for a in range(n):
        rows, cols, vals = [], [], []
        for b in range(n):
            if b == a:
                continue
            for j in range(n):
                if j == a or j == b:
                    continue
                ts, tm = cl.triple(j, a, b)
                K = cl.J ^ tm
                sL = cl.sign_left(tm)
                sR = cl.sign_right(tm)
                if kind == "E3A":
                    comb = -(sL + sR)          # i*i*(T F + F T)
                    c = ts * cl.sig[a] * cl.sig[b] * comb * cl.phase / cl.phase[K]
                elif kind == "E3C":
                    comb = 1j * (sL - sR)      # [i T, F]
                    c = ts * cl.sig[a] * cl.sig[b] * comb * cl.phase / cl.phase[K]
                else:
                    raise ValueError
                assert np.all(np.abs(c.imag) < 1e-12), "non-real coefficient: not in real form"
                cr = np.rint(c.real).astype(np.int64)
                nz = cr != 0
                rows.append((j * N + K)[nz])
                cols.append((b * N + cl.J)[nz])
                vals.append(cr[nz])
        rows = np.concatenate(rows)
        cols = np.concatenate(cols)
        vals = np.concatenate(vals)
        comps.append(sp.csr_matrix((vals, (rows, cols)), shape=(n * N, n * N), dtype=np.int64))
    return comps


def Gdiag(cl, adform=None, formmetric=None):
    ad = cl.B if adform is None else np.asarray(adform)
    fm = cl.sig if formmetric is None else formmetric
    return np.concatenate([fm[j] * ad for j in range(cl.n)]).astype(np.int64)


def sigma_of(comps, xi):
    S = None
    for a, x in enumerate(xi):
        if x:
            S = comps[a] * int(x) if S is None else S + comps[a] * int(x)
    return S


def M_of(comps, g, xi):
    S = sigma_of(comps, xi)
    return (S.T @ sp.diags(g) @ S).tocsr()


def dense_int(M):
    return [[int(x) for x in row] for row in M.toarray()]
