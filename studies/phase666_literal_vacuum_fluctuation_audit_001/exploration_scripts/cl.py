"""x667 core: abstract Clifford algebra on 14 axes with diagonal Gram g_a (integers), relation
      Gamma_a Gamma_b + Gamma_b Gamma_a = 2 eps g_ab ,
monomial basis e_J = product of Gamma_a, a in J increasing (J = bitmask).  Everything is exact integer arithmetic.

Fluctuation space V = (R^14)^* (x) Cl, basis  theta_b (x) e_J  ("upper components": t = sum_b t^b theta_b,
theta_b = g_b theta^b, i.e. t_b = g_b t^b).  Index of (b,J) = b*16384 + J.

Operators (all "tilde" maps take UPPER components to LOWER components and are integral):
   (N t)_j      = sum_b Nt[j,b](t^b),   Nt[j,b](X)  = - sum_{a != j,b} g^{aa} {G_j G_a G_b , [G_a , X]}     (E3A(T0^t + t^T0), T0 = G_a e^a)
   (N' t)_j     = sum_b Npt[j,b](t^b),  Npt[j,b](X) = 24 eps [G_j G_b , X]                                 (<s,N't> = <T0, E3A(s^t+t^s)>)
   (sigma(p)t)_j= sum_{c,b} p^c St[c][j,b](t^b),  St[c][j,b](X) = - {G_j G_c G_b , X}                       (E3A(p ^ t))
Pairing: <s,t> = sum_j g^{jj} p(s_j,t_j),  p(X,Y) = - scal(XY).
Endomorphisms in the upper basis:  O_up = diag(g^{jj}) O_tilde  (integral when g = +-1).
"""
import numpy as np, scipy.sparse as sp
NAX = 14
NM = 1 << NAX
DIM = NAX * NM
JJ = np.arange(NM, dtype=np.int64)
POP = np.array([bin(x).count('1') for x in range(NM)], dtype=np.int64)


class Cl:
    def __init__(self, gram, eps=1):
        self.g = [int(x) for x in gram]
        assert len(self.g) == NAX and all(x != 0 for x in self.g)
        self.eps = int(eps)
        self.sL = []; self.sR = []; self.has = []
        for a in range(NAX):
            low = JJ & ((1 << a) - 1); high = JJ >> (a + 1)
            self.sL.append((1 - 2 * (POP[low] & 1)).astype(np.int64))
            self.sR.append((1 - 2 * (POP[high] & 1)).astype(np.int64))
            self.has.append(((JJ >> a) & 1).astype(bool))
        # scal(e_J^2) and pairing norms
        k = POP
        s = np.where((k * (k - 1) // 2) % 2 == 0, 1, -1).astype(object)
        for a in range(NAX):
            s = np.where(self.has[a], s * (self.eps * self.g[a]), s)
        self.sq = s                       # e_J e_J = sq[J] * 1   (python ints, object array)
        self.pnorm_gl = -s                # p(e_J,e_J) for the real Clifford algebra (gl-type real form)
        ph = np.where((k % 4 == 0) | (k % 4 == 3), -1, 1).astype(object)
        self.pnorm_u = -s * ph            # u-type real form: degrees 0,3 mod 4 multiplied by i
        self.deg = POP

    # monomial operators: (mask, coeff array):  e_J -> cf[J] e_{J^mask}
    def L(self, a, unit=False):
        f = self.eps * (1 if unit else self.g[a])
        return (1 << a, self.sL[a] * np.where(self.has[a], f, 1))

    def R(self, a, unit=False):
        f = self.eps * (1 if unit else self.g[a])
        return (1 << a, self.sR[a] * np.where(self.has[a], f, 1))

    @staticmethod
    def comp(*ops):
        """comp(o_n,...,o_1): apply o_1 first."""
        m = 0; cf = np.ones(NM, dtype=np.int64)
        for (m1, c1) in reversed(ops):
            # current map: e_J -> cf[J] e_{J^m}; then apply o: e_K -> c1[K] e_{K^m1}
            cf = cf * c1[JJ ^ m]
            m ^= m1
        return (m, cf)

    def Nt(self, j, b):
        assert j != b
        acc = np.zeros(NM, dtype=np.int64); m = (1 << j) ^ (1 << b)
        Lj = self.L(j); Lb = self.L(b); Rj = self.R(j); Rb = self.R(b)
        for a in range(NAX):
            if a == j or a == b: continue
            La = self.L(a, True); Ra = self.R(a, True)
            for (o3, sgn) in ((La, 1), (Ra, -1)):          # [G_a, X] = L_a X - R_a X
                m1, c1 = self.comp(Lj, La, Lb, o3); assert m1 == m
                m2, c2 = self.comp(Rb, Ra, Rj, o3); assert m2 == m
                acc -= sgn * (c1 + c2)
        return (m, acc)

    def Npt(self, j, b):
        assert j != b
        m1, c1 = self.comp(self.L(j), self.L(b)); m2, c2 = self.comp(self.R(b), self.R(j))
        return (m1, 24 * self.eps * (c1 - c2))

    def St(self, c, j, b):
        assert len({c, j, b}) == 3
        m1, c1 = self.comp(self.L(j), self.L(c), self.L(b)); m2, c2 = self.comp(self.R(b), self.R(c), self.R(j))
        return (m1, -(c1 + c2))

    # ---- assembly of full sparse matrices (tilde maps: rows = lower index (j,J'), cols = upper index (b,J))
    def assemble(self, fn, pairs):
        rows = []; cols = []; data = []
        for (j, b) in pairs:
            m, cf = fn(j, b)
            nz = np.nonzero(cf)[0]
            rows.append(j * NM + (nz ^ m)); cols.append(b * NM + nz); data.append(cf[nz])
        return sp.csr_matrix((np.concatenate(data), (np.concatenate(rows), np.concatenate(cols))), shape=(DIM, DIM), dtype=np.int64)

    def N_tilde(self):
        return self.assemble(self.Nt, [(j, b) for j in range(NAX) for b in range(NAX) if j != b])

    def Np_tilde(self):
        return self.assemble(self.Npt, [(j, b) for j in range(NAX) for b in range(NAX) if j != b])

    def S_tilde(self, c):
        return self.assemble(lambda j, b: self.St(c, j, b), [(j, b) for j in range(NAX) for b in range(NAX) if len({j, b, c}) == 3])

    def ginv_diag(self):
        """diag(g^{jj}) on V (only valid as integers when g = +-1)."""
        assert all(abs(x) == 1 for x in self.g)
        d = np.repeat(np.array(self.g, dtype=np.int64), NM)
        return sp.diags(d, dtype=np.int64, format='csr')

    def G_up(self, form='u'):
        """Gram of the pairing in the upper basis theta_b (x) e_J: g_b * p(e_J,e_J)."""
        pn = self.pnorm_u if form == 'u' else self.pnorm_gl
        return np.concatenate([self.g[b] * pn for b in range(NAX)])   # object array of python ints

    def T0_up(self):
        """T0 = Gamma_a e^a: t_a = Gamma_a, t^a = g^{aa} Gamma_a (requires g = +-1)."""
        assert all(abs(x) == 1 for x in self.g)
        v = np.zeros(DIM, dtype=np.int64)
        for a in range(NAX): v[a * NM + (1 << a)] = self.g[a]
        return v

    # ---- intertwiners  Lambda -> V (upper components), requires g=+-1 for integrality of Wd
    def Wd(self):
        """e_J -> sum_j theta^j (x) (e_j ^ e_J):  t^j = g^{jj} G_j e_J for j not in J."""
        rows = []; cols = []; data = []
        for j in range(NAX):
            sel = np.nonzero(~self.has[j])[0]
            rows.append(j * NM + (sel | (1 << j))); cols.append(sel); data.append(self.g[j] * self.sL[j][sel])
        return sp.csr_matrix((np.concatenate(data), (np.concatenate(rows), np.concatenate(cols))), shape=(DIM, NM), dtype=np.int64)

    def Cd(self):
        """e_J -> sum_j theta^j (x) (i_j e_J):  t^j = g^{jj} G_j e_J = eps * sL e_{J\\j} for j in J."""
        rows = []; cols = []; data = []
        for j in range(NAX):
            sel = np.nonzero(self.has[j])[0]
            rows.append(j * NM + (sel ^ (1 << j))); cols.append(sel); data.append(self.eps * self.sL[j][sel])
        return sp.csr_matrix((np.concatenate(data), (np.concatenate(rows), np.concatenate(cols))), shape=(DIM, NM), dtype=np.int64)


def sig86():
    """orthonormal signature used by x666/phase665 at lambda=1/5, L>0: frame signs of (e0..e3, S01,S02,S03,S12,S13,S23, D0,D1,D2, I)."""
    return [1, -1, -1, -1, -1, -1, -1, 1, 1, 1, 1, 1, 1, 1]


def vdeg():
    """Clifford degree of each basis vector of V."""
    return np.tile(POP, NAX)


def vpar():
    """multi-parity K = J xor {b} of each basis vector of V."""
    return np.concatenate([JJ ^ (1 << b) for b in range(NAX)])


# ---------------- exact small linear algebra over Q
from fractions import Fraction as Fr


def frmat(M):
    return [[Fr(int(x)) if not isinstance(x, Fr) else x for x in r] for r in M]


def rank_q(M):
    A = frmat(M); nr = len(A); nc = len(A[0]) if nr else 0; r = 0
    for c in range(nc):
        p = next((i for i in range(r, nr) if A[i][c] != 0), None)
        if p is None: continue
        A[r], A[p] = A[p], A[r]
        pv = A[r][c]
        for i in range(r + 1, nr):
            if A[i][c] != 0:
                f = A[i][c] / pv
                Ai = A[i]; Ar = A[r]
                for t in range(c, nc):
                    if Ar[t] != 0: Ai[t] -= f * Ar[t]
        r += 1
        if r == nr: break
    return r


def nullspace_q(M):
    """basis of {x : M x = 0} over Q (list of lists of Fractions)."""
    A = frmat(M); nr = len(A); nc = len(A[0]) if nr else 0; r = 0; piv = []
    for c in range(nc):
        p = next((i for i in range(r, nr) if A[i][c] != 0), None)
        if p is None: continue
        A[r], A[p] = A[p], A[r]
        pv = A[r][c]; A[r] = [x / pv for x in A[r]]
        for i in range(nr):
            if i != r and A[i][c] != 0:
                f = A[i][c]; Ar = A[r]; Ai = A[i]
                for t in range(nc):
                    if Ar[t] != 0: Ai[t] -= f * Ar[t]
        piv.append(c); r += 1
        if r == nr: break
    free = [c for c in range(nc) if c not in piv]
    basis = []
    for f in free:
        v = [Fr(0)] * nc; v[f] = Fr(1)
        for i, c in enumerate(piv): v[c] = -A[i][f]
        basis.append(v)
    return basis


def inertia_q(M):
    """inertia (pos,neg,zero) of a symmetric rational matrix, exact congruence diagonalisation."""
    n = len(M); A = frmat(M); pos = neg = zero = 0
    idx = list(range(n))
    while idx:
        p = next((i for i in idx if A[i][i] != 0), None)
        if p is None:
            pq = next(((i, j) for i in idx for j in idx if i < j and A[i][j] != 0), None)
            if pq is None: zero += len(idx); break
            i, j = pq
            for t in range(n): A[i][t] += A[j][t]
            for t in range(n): A[t][i] += A[t][j]
            continue
        d = A[p][p]
        if d > 0: pos += 1
        else: neg += 1
        idx.remove(p)
        for i in idx:
            f = A[i][p] / d
            if f != 0:
                for t in range(n): A[i][t] -= f * A[p][t]
                for t in range(n): A[t][i] -= f * A[t][p]
    return pos, neg, zero
