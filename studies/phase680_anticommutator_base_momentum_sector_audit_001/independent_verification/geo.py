"""x668 geometry: Y = Aff(4)/O(eta) at the Einstein point lambda = 1/5, L = 1, h = 1, for a GENERAL diagonal eta
(x666/hom.py generalised).  aff(4) as 5x5 matrices [[M,b],[0,0]].
Basis of m (14):  e_0..e_3 ; S_01,S_02,S_03,S_12,S_13,S_23 ; D_0,D_1,D_2 ; I      (unscaled, as in x666/hom.py)
      S_ij = E_ij + eta_i eta_j E_ji (i<j),  D_0 = diag(1,-1,0,0), D_1 = diag(1,1,-2,0), D_2 = diag(1,1,1,-3), I = 1
Basis of h (6):   K_ij = E_ij - eta_i eta_j E_ji (i<j), order 01,02,03,12,13,23.
Scaled basis used everywhere below:  e'_a = sc_a e_a,  sc = [1]*4 + [1/2]*6 + [1/2]*3 + [5/4]
   => integer Gram  g = [eta_0..eta_3, 2 eta_i eta_j (6), 2, 6, 12, 5].
Axis 3 is the distinguished axis (ray p = om theta^3): geometry 'T' eta = (-,-,-,+), geometry 'S' eta = (+,-,-,-).
Conventions (as x666/x667): Lambda(X)Y = (1/2)[X,Y]_m + U(X,Y); nabla_X = X^L + rho(Lambda(X)) on equivariant functions;
   R(X,Y) = [Lambda(X),Lambda(Y)] - Lambda([X,Y]_m) - ad([X,Y]_h).
   rho(A)(theta_b (x) X) = theta_b (x) [s(A),X] + sum_c A^c_b theta_c (x) X,  [s(A),Gamma_c] = Gamma_d A^d_c.
"""
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp, math
from cl import NAX, NM, DIM, POP, JJ

ETA = {'T': [-1, -1, -1, 1], 'S': [1, -1, -1, -1]}
SC = [Fr(1)] * 4 + [Fr(1, 2)] * 6 + [Fr(1, 2), Fr(1, 2), Fr(1, 4)] + [Fr(1, 4)]   # VERIFIER: D_2 rescaled so Gram = (..,2,6,3,-1) (phase671 frame)
LAM = Fr(1, 2)
n = 4


def mat5(M=None, b=None):
    A = [[Fr(0)] * 5 for _ in range(5)]
    if M is not None:
        for i in range(4):
            for j in range(4): A[i][j] = Fr(M[i][j])
    if b is not None:
        for i in range(4): A[i][4] = Fr(b[i])
    return A


DIAGS = [[1, -1, 0, 0], [1, 1, -2, 0], [1, 1, 1, -3], [1, 1, 1, 1]]


def basis(eta):
    names = []; B = []
    for i in range(4):
        b = [0] * 4; b[i] = 1; B.append(mat5(b=b)); names.append(('e', i))
    for i in range(4):
        for j in range(i + 1, 4):
            M = [[0] * 4 for _ in range(4)]; M[i][j] = 1; M[j][i] = eta[i] * eta[j]; B.append(mat5(M=M)); names.append(('S', i, j))
    for k, d in enumerate(DIAGS):
        M = [[0] * 4 for _ in range(4)]
        for i in range(4): M[i][i] = d[i]
        B.append(mat5(M=M)); names.append(('D', k) if k < 3 else ('I',))
    for i in range(4):
        for j in range(i + 1, 4):
            M = [[0] * 4 for _ in range(4)]; M[i][j] = 1; M[j][i] = -eta[i] * eta[j]; B.append(mat5(M=M)); names.append(('K', i, j))
    return B, names


def mm5(A, B):
    return [[sum(A[i][k] * B[k][j] for k in range(5)) for j in range(5)] for i in range(5)]


def coords(A, eta):
    c = [A[i][4] for i in range(4)]
    S = [[(A[i][j] + eta[i] * eta[j] * A[j][i]) / 2 for j in range(4)] for i in range(4)]
    K = [[(A[i][j] - eta[i] * eta[j] * A[j][i]) / 2 for j in range(4)] for i in range(4)]
    for i in range(4):
        for j in range(i + 1, 4): c.append(S[i][j])
    for d in DIAGS:
        c.append(sum(Fr(d[i]) * S[i][i] for i in range(4)) / sum(x * x for x in d))
    for i in range(4):
        for j in range(i + 1, 4): c.append(K[i][j])
    return c


class Geom:
    def __init__(self, side):
        self.side = side; eta = ETA[side]; self.eta = eta
        B, names = basis(eta)
        # scaled basis
        sc = SC + [Fr(1)] * 6
        Bs = [[[x * sc[a] for x in row] for row in B[a]] for a in range(20)]
        self.B5 = Bs; self.names = names
        # structure constants C[a][b][c] : [B_a,B_b] = sum_c C_abc B_c  (scaled basis)
        Cst = np.empty((20, 20, 20), dtype=object)
        for a in range(20):
            for b in range(20):
                AB = mm5(Bs[a], Bs[b]); BA = mm5(Bs[b], Bs[a])
                D = [[AB[i][j] - BA[i][j] for j in range(5)] for i in range(5)]
                c = coords(D, eta)
                for k in range(20): Cst[a, b, k] = c[k] / sc[k]
        self.C = Cst
        # Gram (unscaled): e: eta ; S: 4*2 eta_i eta_j ; D: 4 sum d^2 ; I: 4 (4 - lam 16)
        g0 = []
        for nm in names[:14]:
            if nm[0] == 'e': g0.append(Fr(eta[nm[1]]))
            elif nm[0] == 'S': g0.append(Fr(8 * eta[nm[1]] * eta[nm[2]]))
            elif nm[0] == 'D': g0.append(Fr(4 * sum(x * x for x in DIAGS[nm[1]])))
            else: g0.append(4 * (4 - LAM * 16))
        g = [g0[a] * SC[a] ** 2 for a in range(14)]
        assert all(x.denominator == 1 for x in g)
        self.g = [int(x) for x in g]
        gg = self.g
        half = Fr(1, 2)
        Lam = [[[Fr(0)] * 14 for _ in range(14)] for _ in range(14)]     # Lam[a][c][b] = (Lambda(e_a) e_b)^c
        for a in range(14):
            for b in range(14):
                for c in range(14):
                    Lam[a][c][b] = half * Cst[a, b, c] + half * (Cst[c, a, b] * gg[b] + Cst[c, b, a] * gg[a]) / gg[c]
        self.Lam = Lam
        self.K = [[[Cst[k, b, c] for b in range(14)] for c in range(14)] for k in range(14, 20)]   # K[k][c][b] = ([K_k, e_b])^c
        self.Knames = names[14:]
        for A in self.K + self.Lam:
            for c in range(14):
                for b in range(14):
                    assert gg[c] * A[c][b] + gg[b] * A[b][c] == 0
        # index content of each axis (which of the indices 0..3 it carries), for parity classes
        self.w = []
        for nm in names[:14]:
            if nm[0] == 'e': self.w.append(1 << nm[1])
            elif nm[0] == 'S': self.w.append((1 << nm[1]) | (1 << nm[2]))
            else: self.w.append(0)
        # so(stab)-isotypic piece of each axis: 0: e_0..2 (vector), 1: e_3, 2: quintet (S01,S02,S12,D0,D1), 3: S_i3 (vector), 4: D2, 5: I
        self.piece = [0, 0, 0, 1, 2, 2, 3, 2, 3, 3, 2, 2, 4, 5]
        # covectors (components on the scaled basis): nu(S) = S^3_3 ; tr(S)
        self.nu = [Bs[a][3][3] for a in range(14)]
        self.tr = [sum(Bs[a][i][i] for i in range(4)) for a in range(14)]
        self._R = None

    def comm(self, A, B):
        return [[sum(A[i][k] * B[k][j] - B[i][k] * A[k][j] for k in range(14)) for j in range(14)] for i in range(14)]

    def Rmat(self, a, b):
        """curvature operator R(e_a,e_b) on m (matrix [c][d])."""
        M = self.comm(self.Lam[a], self.Lam[b])
        for c in range(14):
            f = self.C[a, b, c]
            if f != 0: M = [[M[i][j] - f * self.Lam[c][i][j] for j in range(14)] for i in range(14)]
        for k in range(14, 20):
            f = self.C[a, b, k]
            if f != 0: M = [[M[i][j] - f * self.K[k - 14][i][j] for j in range(14)] for i in range(14)]
        return M

    def ricci(self):
        Ric = [[Fr(0)] * 14 for _ in range(14)]
        for a in range(14):
            for b in range(14):
                R = self.Rmat(a, b)
                for c in range(14): Ric[b][c] += R[a][c]
        return Ric


def lcd(M):
    d = 1
    for r in M:
        for x in r: d = d * Fr(x).denominator // math.gcd(d, Fr(x).denominator)
    return d


def int_scaled(A):
    D = lcd(A)
    return [[int(Fr(x) * D) for x in r] for r in A], D


def rho_sparse(Aint):
    """sparse int64 matrix of rho(A) on V (upper basis); Aint[c][b] integers (copied from x667/geom.py)."""
    rows = []; cols = []; data = []
    for b in range(NAX):
        for c in range(NAX):
            if Aint[c][b] != 0:
                rows.append(c * NM + JJ); cols.append(b * NM + JJ); data.append(np.full(NM, Aint[c][b], dtype=np.int64))
    for c in range(NAX):
        for d in range(NAX):
            if c == d or Aint[d][c] == 0: continue
            lo, hi = min(c, d), max(c, d)
            between = ((1 << hi) - 1) & ~((1 << (lo + 1)) - 1)
            sel = np.nonzero(((JJ >> c) & 1 == 1) & ((JJ >> d) & 1 == 0))[0]
            sgn = 1 - 2 * (POP[sel & between] & 1)
            tgt = sel ^ (1 << c) ^ (1 << d)
            val = (Aint[d][c] * sgn).astype(np.int64)
            for b in range(NAX):
                rows.append(b * NM + tgt); cols.append(b * NM + sel); data.append(val)
    if not data: return sp.csr_matrix((DIM, DIM), dtype=np.int64)
    M = sp.coo_matrix((np.concatenate(data), (np.concatenate(rows), np.concatenate(cols))), shape=(DIM, DIM), dtype=np.int64)
    return M.tocsr()


def cl_rho_sparse(Aint):
    """derivation action of A on the Clifford algebra alone: NM x NM sparse int64  (e_J -> [s(A), e_J])."""
    rows = []; cols = []; data = []
    for c in range(NAX):
        for d in range(NAX):
            if c == d or Aint[d][c] == 0: continue
            lo, hi = min(c, d), max(c, d)
            between = ((1 << hi) - 1) & ~((1 << (lo + 1)) - 1)
            sel = np.nonzero(((JJ >> c) & 1 == 1) & ((JJ >> d) & 1 == 0))[0]
            sgn = 1 - 2 * (POP[sel & between] & 1)
            rows.append(sel ^ (1 << c) ^ (1 << d)); cols.append(sel); data.append((Aint[d][c] * sgn).astype(np.int64))
    if not data: return sp.csr_matrix((NM, NM), dtype=np.int64)
    return sp.coo_matrix((np.concatenate(data), (np.concatenate(rows), np.concatenate(cols))), shape=(NM, NM), dtype=np.int64).tocsr()


# ---------------- modular linear algebra (numpy int64, p < 2^31)
P1 = 2147483647          # 2^31 - 1   (= 7 mod 8: sqrt(2) exists, sqrt(-1) does not)
P2 = 2147483629          # prime, = 5 mod 8 : sqrt(-1) exists
P3 = 2147483497          # prime, = 1 mod 8 : sqrt(-1) and sqrt(2) exist   (primality checked with sympy)


def rref_modp(A, p=P1, want_rows=True):
    A = np.array(A, dtype=np.int64) % p; m, nn = A.shape; r = 0; piv = []
    for c in range(nn):
        if r == m: break
        nzr = np.nonzero(A[r:, c])[0]
        if len(nzr) == 0: continue
        pr = r + int(nzr[0])
        if pr != r: A[[r, pr]] = A[[pr, r]]
        inv = pow(int(A[r, c]), p - 2, p)
        A[r] = (A[r] * inv) % p
        f = A[:, c].copy(); f[r] = 0
        nz = np.nonzero(f)[0]
        if len(nz):
            A[nz] = (A[nz] - (f[nz][:, None] * A[r][None, :]) % p) % p
        piv.append(c); r += 1
    return A[:r], piv


def rank_modp(A, p=P1):
    """rank by forward elimination only (faster than rref)."""
    A = np.array(A, dtype=np.int64) % p; m, nn = A.shape; r = 0
    for c in range(nn):
        if r == m: break
        nzr = np.nonzero(A[r:, c])[0]
        if len(nzr) == 0: continue
        pr = r + int(nzr[0])
        if pr != r: A[[r, pr]] = A[[pr, r]]
        inv = pow(int(A[r, c]), p - 2, p)
        f = (A[r + 1:, c] * inv) % p
        nz = np.nonzero(f)[0]
        if len(nz):
            A[r + 1 + nz, c:] = (A[r + 1 + nz, c:] - (f[nz][:, None] * A[r, c:][None, :]) % p) % p
        r += 1
    return r


def det_modp(A, p=P1):
    A = np.array(A, dtype=np.int64) % p; nn = A.shape[0]; det = 1
    for c in range(nn):
        nzr = np.nonzero(A[c:, c])[0]
        if len(nzr) == 0: return 0
        pr = c + int(nzr[0])
        if pr != c: A[[c, pr]] = A[[pr, c]]; det = (-det) % p
        piv = int(A[c, c]); det = (det * piv) % p
        inv = pow(piv, p - 2, p)
        f = (A[c + 1:, c] * inv) % p
        nz = np.nonzero(f)[0]
        if len(nz):
            A[c + 1 + nz, c + 1:] = (A[c + 1 + nz, c + 1:] - (f[nz][:, None] * A[c, c + 1:][None, :]) % p) % p
    return det


def nullspace_modp(A, p=P1):
    nn = A.shape[1]
    Rm, piv = rref_modp(A, p)
    ps = set(piv); free = [c for c in range(nn) if c not in ps]
    basis_ = np.zeros((len(free), nn), dtype=np.int64)
    for i, f in enumerate(free):
        basis_[i, f] = 1
        if piv: basis_[i, piv] = (-Rm[:, f]) % p
    return basis_, piv


def ratrec(a, p=P1):
    a %= p
    if a == 0: return Fr(0)
    Bd = math.isqrt(p // 2)
    r0, r1 = p, a; s0, s1 = 0, 1
    while r1 > Bd:
        q = r0 // r1
        r0, r1 = r1, r0 - q * r1
        s0, s1 = s1, s0 - q * s1
    if s1 == 0 or abs(s1) > Bd: return None
    if s1 < 0: r1, s1 = -r1, -s1
    if math.gcd(r1, s1) != 1: return None
    return Fr(r1, s1)


def mm_modp(A, B, p=P1):
    """overflow-safe modular matrix product (A, B int64 residues in [0,p), p < 2^31): split A into 16-bit halves."""
    A = np.asarray(A, dtype=np.int64) % p; B = np.asarray(B, dtype=np.int64) % p
    assert A.shape[1] < (1 << 15)
    lo = (A & 0xFFFF) @ B          # < 2^16 * 2^31 * 2^15 = 2^62
    hi = (A >> 16) @ B             # < 2^15 * 2^31 * 2^15 = 2^61
    return ((hi % p) * 65536 + lo % p) % p
