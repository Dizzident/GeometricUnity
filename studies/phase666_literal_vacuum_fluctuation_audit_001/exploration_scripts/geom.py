"""x667 geometry at the Einstein point lambda = 1/5 (L = 1, h = 1), from x666's hom.py (Nomizu formulas for Aff(4)/O(1,3)).
Basis of m: e_0..e_3 (translations), S_01,S_02,S_03,S_12,S_13,S_23, D_0,D_1,D_2, I'  with I' = (5/4) I, so that the
Gram matrix is integral:  g = [1,-1,-1,-1, -8,-8,-8, 8,8,8, 8,24,48, 5].
Provides integer-scaled matrices (A^c_b, row c, column b) of
   the six so(1,3) generators K_ij acting on m,
   the four tangent-normal connection matrices X_m = Lambda(e_m) (nabla_{e_m} tau = Lambda(e_m).tau on invariant tensors),
and the sparse action rho(A) on V = m^* (x) Cl(m) in the upper basis theta_b (x) e_J of cl.py:
   rho(A)(theta_b (x) X) = theta_b (x) [s(A),X] + sum_c A^c_b theta_c (x) X ,   [s(A),Gamma_c] = Gamma_d A^d_c.
"""
import sys
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x666')
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp, math
import hom
from cl import NAX, NM, DIM, POP, JJ


def lcd(M):
    d = 1
    for r in M:
        for x in r: d = d * x.denominator // math.gcd(d, x.denominator)
    return d


class Geom:
    def __init__(self, lam=Fr(1, 5), L=Fr(1)):
        d = hom.nomizu(4, lam, L, Fr(1))
        self.names = d['names'][:14]
        sc = [Fr(1)] * 13 + [Fr(5, 4)]
        g = [d['g'][a] * sc[a] ** 2 for a in range(14)]
        assert all(x.denominator == 1 for x in g)
        self.g = [int(x) for x in g]
        conj = lambda A: [[Fr(A[c, b]) * sc[b] / sc[c] for b in range(14)] for c in range(14)]
        self.Lam = [[[x * sc[a] for x in row] for row in conj(d['Lam'][a])] for a in range(14)]   # Lambda(e'_a)
        self.K = [conj(d['adh'][k]) for k in range(6)]
        self.Knames = [nm for nm in d['names'][14:]]
        self.R = d['R']; self.scale = sc
        # Z2^4 index-parity of each axis and so(1,3)-type of each axis
        self.w = []; self.ftype = []
        for nm in self.names:
            if nm[0] == 'e': self.w.append(1 << nm[1]); self.ftype.append(0)
            elif nm[0] == 'S': self.w.append((1 << nm[1]) | (1 << nm[2])); self.ftype.append(1)
            else: self.w.append(0); self.ftype.append(1 if nm[0] == 'D' else 2)
        # checks: antisymmetry w.r.t. g
        for A in self.K + self.Lam:
            for c in range(14):
                for b in range(14):
                    assert self.g[c] * A[c][b] + self.g[b] * A[b][c] == 0

    @staticmethod
    def int_scaled(A):
        D = lcd(A)
        return [[int(x * D) for x in r] for r in A], D


def rho_sparse(Aint):
    """sparse int64 matrix of rho(A) on V (upper basis); Aint[c][b] integers."""
    rows = []; cols = []; data = []
    # form part: theta_b -> sum_c A^c_b theta_c
    for b in range(NAX):
        for c in range(NAX):
            if Aint[c][b] != 0:
                rows.append(c * NM + JJ); cols.append(b * NM + JJ); data.append(np.full(NM, Aint[c][b], dtype=np.int64))
    # Clifford part: e_J -> sum_{c in J, d not in J} A^d_c * sign * e_{J - c + d}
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
    M = sp.coo_matrix((np.concatenate(data), (np.concatenate(rows), np.concatenate(cols))), shape=(DIM, DIM), dtype=np.int64)
    return M.tocsr()


def basis_labels(G):
    """per basis vector of V: form-index type f (0: R^4, 1: Sym0, 2: trace), tri-degree (a,b,c) of the Clifford monomial, Z2^4 class w."""
    wJ = np.zeros(NM, dtype=np.int64); dega = np.zeros(NM, dtype=np.int64); degb = np.zeros(NM, dtype=np.int64); degc = np.zeros(NM, dtype=np.int64)
    for a in range(NAX):
        bit = (JJ >> a) & 1
        wJ ^= bit * G.w[a]
        if a < 4: dega += bit
        elif a < 13: degb += bit
        else: degc += bit
    f = np.concatenate([np.full(NM, G.ftype[b] if b != 13 else 2, dtype=np.int64) for b in range(NAX)])
    # finer: ftype: 0 for e, 1 for S and D, 2 for I
    w = np.concatenate([wJ ^ G.w[b] for b in range(NAX)])
    return f, np.tile(dega, NAX), np.tile(degb, NAX), np.tile(degc, NAX), w


# ---------------- modular linear algebra + rational reconstruction
PRIME = 2147483647


def rref_modp(A, p=PRIME):
    A = np.array(A, dtype=np.int64) % p; m, n = A.shape; r = 0; piv = []
    for c in range(n):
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


def nullspace_modp(A, p=PRIME):
    n = A.shape[1]
    Rm, piv = rref_modp(A, p)
    free = [c for c in range(n) if c not in set(piv)]
    basis = np.zeros((len(free), n), dtype=np.int64)
    for i, f in enumerate(free):
        basis[i, f] = 1
        if piv: basis[i, piv] = (-Rm[:, f]) % p
    return basis, piv


def ratrec(a, p=PRIME):
    """rational reconstruction: n/d = a mod p with |n|, d <= sqrt(p/2); returns Fraction or None"""
    a %= p
    if a == 0: return Fr(0)
    B = math.isqrt(p // 2)
    r0, r1 = p, a; s0, s1 = 0, 1
    while r1 > B:
        q = r0 // r1
        r0, r1 = r1, r0 - q * r1
        s0, s1 = s1, s0 - q * s1
    if s1 == 0 or abs(s1) > B: return None
    if s1 < 0: r1, s1 = -r1, -s1
    if math.gcd(r1, s1) != 1: return None
    return Fr(r1, s1)
