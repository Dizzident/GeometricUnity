"""x675 core: exact geometry of Y = Aff(4)/O(1,3) at lambda = 1/2 in ONE rational orthonormal frame, integer Cl(7,7) gammas,
the fermionic operator of phase673 ("eq. 9.18 read literally") with the Levi-Civita connection, and the ray-gauge operators.
Frame order (slots k = 0..6, each slot = (+ vector, - vector)):
  0: e0, e1     1: u1', v1' from (s12, s02)    2: u2', v2' from (s13, s03)    3: u3', v3' from (d0, s01)
  4: f1, e2     5: f2, e3                      6: f3, I/4
  s_ij = S_ij/2, d_k = D_k/2;  u' = (3u+v)/4, v' = (u+3v)/4;  f1 = d1/3 + d2/6, f2 = s23/2 - d1/6 + d2/6, f3 = s23/2 + d1/6 - d2/6.
All matrices on V_F = zeta (14 x 128, LOWER form index, block b) + nu (128): index = b*128 + alpha, nu = 14*128 + alpha.
Rational matrices are stored as (integer numpy int64 array, denominator)."""
import sys, math
from fractions import Fraction as Fr
import numpy as np
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x666')
import hom

LAMBDA = Fr(1, 2)
NS = 128; NV = 15 * NS
ETA4 = [1, -1, -1, -1]
ETAF = [1, -1] * 7
FIVE = [0, 1, 9, 11, 13]            # e0, e1, e2, e3, I
NINE = [a for a in range(14) if a not in FIVE]


def frame():
    eta, B, names, Nm, diags = hom.basis(4)
    idx = {nm: i for i, nm in enumerate(names)}
    def vec(d):
        v = [Fr(0)] * 14
        for nm, c in d.items(): v[idx[nm]] += Fr(c)
        return v
    h = Fr(1, 2)
    s = lambda i, j: {('S', i, j): h}
    d0 = {('D', 0): h}; d1 = {('D', 1): h}; d2 = {('D', 2): h}
    def comb(*terms):
        out = {}
        for c, d in terms:
            for k, v in d.items(): out[k] = out.get(k, 0) + Fr(c) * v
        return out
    def pair(u, v): return comb((Fr(3, 4), u), (Fr(1, 4), v)), comb((Fr(1, 4), u), (Fr(3, 4), v))
    u1, v1 = pair(s(1, 2), s(0, 2)); u2, v2 = pair(s(1, 3), s(0, 3)); u3, v3 = pair(d0, s(0, 1))
    x = s(2, 3)
    f1 = comb((Fr(1, 3), d1), (Fr(1, 6), d2)); f2 = comb((h, x), (Fr(-1, 6), d1), (Fr(1, 6), d2)); f3 = comb((h, x), (Fr(1, 6), d1), (Fr(-1, 6), d2))
    e = lambda i: {('e', i): 1}
    fr = [e(0), e(1), u1, v1, u2, v2, u3, v3, f1, e(2), f2, e(3), f3, {('I',): Fr(1, 4)}]
    M = [vec(d) for d in fr]             # M[a][b]: f_a = sum_b M[a][b] B_b  (standard basis of m)
    return eta, B, names, diags, M


class Geom:
    def __init__(self):
        eta, B, names, diags, M = frame()
        self.B = B; self.names = names; self.M = M
        n = 4
        # 5x5 matrices of the frame (14) + h basis (6)
        F = []
        for a in range(14):
            A = [[sum(M[a][b] * B[b][i][j] for b in range(14)) for j in range(5)] for i in range(5)]
            F.append(A)
        F += B[14:]
        self.F = F
        g0 = hom.gram(4, names[:14], diags, LAMBDA, Fr(1), Fr(1), Fr(1))
        # Gram in the frame
        G = [[sum(M[a][c] * g0[c] * M[b][c] for c in range(14)) for b in range(14)] for a in range(14)]
        for a in range(14):
            for b in range(14): assert G[a][b] == (ETAF[a] if a == b else 0), (a, b, G[a][b])
        # inverse of M (exact, sympy)
        import sympy as sp
        Ms = sp.Matrix(14, 14, lambda a, b: sp.Rational(M[a][b].numerator, M[a][b].denominator))
        Mi = Ms.inv()
        Minv = [[Fr(int(Mi[a, b].p), int(Mi[a, b].q)) for b in range(14)] for a in range(14)]
        def coords(A):
            c = hom.coords(A, 4, eta, diags)       # standard coords (20)
            cm = [sum(c[b] * Minv[b][a] for b in range(14)) for a in range(14)]
            return cm + c[14:]
        C = np.empty((20, 20, 20), dtype=object)
        for a in range(20):
            for b in range(20):
                AB = hom.mm(F[a], F[b]); BA = hom.mm(F[b], F[a])
                D = [[AB[i][j] - BA[i][j] for j in range(5)] for i in range(5)]
                c = coords(D)
                # verify the decomposition
                R = [[sum(c[k] * F[k][i][j] for k in range(20)) for j in range(5)] for i in range(5)]
                assert R == D
                for k in range(20): C[a, b, k] = c[k]
        self.C = C
        g = ETAF
        half = Fr(1, 2)
        Lam = [[[half * C[a, b, c] + half * (C[c, a, b] * g[b] + C[c, b, a] * g[a]) / g[c] for b in range(14)] for c in range(14)] for a in range(14)]
        self.Lam = Lam                       # Lam[a][c][b] = (Lambda(f_a) f_b)^c
        self.K = [[[C[k, b, c] for b in range(14)] for c in range(14)] for k in range(14, 20)]
        self.Knames = names[14:]             # ('K',i,j)
        for A in self.K + self.Lam:
            for c in range(14):
                for b in range(14): assert g[c] * A[c][b] + g[b] * A[b][c] == 0
        for a in range(14):
            for b in range(14):
                for c in range(14): assert Lam[a][c][b] - Lam[b][c][a] == C[a, b, c]
        for k in range(14, 20):
            for b in range(14):
                for c in range(14, 20): assert C[k, b, c] == 0

    def kidx(self, i, j):
        i, j = min(i, j), max(i, j)
        return self.Knames.index(('K', i, j))

    def Rmat(self, a, b):
        L = self.Lam; C = self.C
        M = [[sum(L[a][i][k] * L[b][k][j] - L[b][i][k] * L[a][k][j] for k in range(14)) for j in range(14)] for i in range(14)]
        for c in range(14):
            f = C[a, b, c]
            if f != 0: M = [[M[i][j] - f * L[c][i][j] for j in range(14)] for i in range(14)]
        for k in range(6):
            f = C[a, b, 14 + k]
            if f != 0: M = [[M[i][j] - f * self.K[k][i][j] for j in range(14)] for i in range(14)]
        return M

    def ricci(self):
        Ric = [[Fr(0)] * 14 for _ in range(14)]
        for a in range(14):
            for b in range(14):
                R = self.Rmat(a, b)
                for c in range(14): Ric[b][c] += R[a][c]
        return Ric


# ------------------------------------------------------------------ Clifford
def gammas(cs=1):
    s1 = np.array([[0, 1], [1, 0]], dtype=np.int64); e2 = np.array([[0, 1], [-1, 0]], dtype=np.int64)
    s3 = np.array([[1, 0], [0, -1]], dtype=np.int64); I2 = np.eye(2, dtype=np.int64)
    G = []
    for k in range(7):
        for mat in ((s1, e2) if cs == 1 else (e2, s1)):
            f = [s3] * k + [mat] + [I2] * (7 - k - 1)
            Mx = f[0]
            for x in f[1:]: Mx = np.kron(Mx, x)
            G.append(Mx)
    return G


class Spin:
    def __init__(self, cs=1):
        self.cs = cs
        self.G = gammas(cs)
        G = self.G
        self.I = np.eye(NS, dtype=np.int64)
        for a in range(14):
            for b in range(14):
                ac = G[a] @ G[b] + G[b] @ G[a]
                assert np.array_equal(ac, (2 * cs * ETAF[a] if a == b else 0) * self.I)
        self.Gup = [cs * ETAF[a] * G[a] for a in range(14)]      # gamma^a = inverse of gamma_a
        Om = self.I.copy()
        for a in range(14): Om = Om @ G[a]
        self.Om = Om
        assert np.array_equal(Om @ Om, self.I)
        for a in range(14): assert np.array_equal(Om @ G[a], -G[a] @ Om)
        self.GG = [[G[c] @ self.Gup[d] for d in range(14)] for c in range(14)]

    def s4(self, A):
        """4 * s(A) for A[c][d] = A^c_d (Fractions or ints); s(A) = (1/4) sum A^c_d gamma_c gamma^d.  returns (int array, den)"""
        den = 1
        for r in A:
            for x in r: den = den * Fr(x).denominator // math.gcd(den, Fr(x).denominator)
        out = np.zeros((NS, NS), dtype=np.int64)
        for c in range(14):
            for d in range(14):
                if c != d and A[c][d] != 0: out += int(Fr(A[c][d]) * den) * self.GG[c][d]
        return out, 4 * den

    def find_C(self, sign):
        G = self.G
        sym = [np.array_equal(g, g.T) for g in G]
        for cand in ([a for a in range(14) if not sym[a]], [a for a in range(14) if sym[a]]):
            Cm = self.I.copy()
            for a in cand: Cm = Cm @ G[a]
            if all(np.array_equal(Cm @ G[a], sign * (G[a].T @ Cm)) for a in range(14)): return Cm
        return None


def build(sp, Xs, nuZ, cnorm=1):
    """E_j = cnorm sum_{a,b distinct from j and each other} g_j g^a g^b X_a zeta_b + X_j nu ; E_nu = sum_b nuZ_b zeta_b."""
    n = NS; G = sp.G; up = sp.Gup
    dt = Xs[0].dtype
    A = np.zeros((NV, NV), dtype=dt)
    for j in range(14):
        for b in range(14):
            if b == j: continue
            acc = np.zeros((n, n), dtype=dt)
            for a in range(14):
                if a == j or a == b: continue
                acc = acc + (G[j] @ up[a] @ up[b]).astype(dt) @ Xs[a]
            A[j * n:(j + 1) * n, b * n:(b + 1) * n] = cnorm * acc
        A[j * n:(j + 1) * n, 14 * n:] = Xs[j]
        A[14 * n:, j * n:(j + 1) * n] = nuZ[j]
    return A


def sigma_unit(sp, a):
    Z = np.zeros((NS, NS), dtype=np.int64)
    Xs = [sp.I if b == a else Z for b in range(14)]
    nuZ = [ETAF[a] * sp.I if b == a else Z for b in range(14)]
    return build(sp, Xs, nuZ)


def Mop(sp, T, epsC):
    return build(sp, T, [(-epsC * ETAF[a]) * T[a] for a in range(14)])


def T_chiral4(sp, s):
    """4 kappa T_s(f_a) = tau_a (1 + s Om) gamma_a, tau = 21 on the five, 15 on the nine"""
    return [(21 if a in FIVE else 15) * ((sp.I + s * sp.Om) @ sp.G[a]) for a in range(14)]


def T_plain4(sp):
    return [(21 if a in FIVE else 15) * sp.G[a] for a in range(14)]


def rho(sp, A):
    """rho(A) on V_F for A[c][d] = A^c_d in so(eta): (rho zeta)_c = s(A) zeta_c - A^b_c zeta_b ; nu: s(A).  returns (int array, den)"""
    s4, den = sp.s4(A)
    den2 = 1
    for r in A:
        for x in r: den2 = den2 * Fr(x).denominator // math.gcd(den2, Fr(x).denominator)
    D = den * den2 // math.gcd(den, den2)
    out = np.zeros((NV, NV), dtype=np.int64)
    f = D // den
    for b in range(15): out[b * NS:(b + 1) * NS, b * NS:(b + 1) * NS] = f * s4
    I = np.eye(NS, dtype=np.int64)
    for c in range(14):
        for b in range(14):
            if A[b][c] != 0:
                out[c * NS:(c + 1) * NS, b * NS:(b + 1) * NS] += int(-Fr(A[b][c]) * D) * I
    return out, D


def lcm(a, b): return a * b // math.gcd(a, b)


def radd(*terms):
    """sum of (coef Fraction, (int array, den)) -> (int array, den)"""
    D = 1
    for c, (X, d) in terms: D = lcm(D, (Fr(c) / d).denominator)
    out = None
    for c, (X, d) in terms:
        f = Fr(c) / d * D
        assert f.denominator == 1
        t = X * int(f)
        out = t if out is None else out + t
    return out, D


def imul(A, B):
    """exact integer matrix product through float64 BLAS (asserted bound < 2^53)"""
    assert float(np.abs(A).max()) * float(np.abs(B).max()) * A.shape[1] < 2 ** 53
    return np.rint(A.astype(np.float64) @ B.astype(np.float64)).astype(np.int64)


def rmul(A, B):
    return imul(A[0], B[0]), A[1] * B[1]


def rnorm(A):
    X, d = A
    g = int(np.gcd.reduce(np.abs(X).ravel()))
    g = math.gcd(g, d) if g else d
    return X // g, d // g


class Ops:
    """all ray-gauge operators for ray axis r (0: side T, xi > 0; 3: side S, xi < 0)."""
    def __init__(self, geo, sp, r):
        self.geo = geo; self.sp = sp; self.r = r
        self.sig = [sigma_unit(sp, a) for a in range(14)]
        F = geo.F
        nu = [F[a][r][r] for a in range(14)]
        tr = [sum(F[a][i][i] for i in range(4)) for a in range(14)]
        self.nu = nu; self.tr = tr
        cov = lambda v: radd(*[(v[a], (self.sig[a], 1)) for a in range(14) if v[a] != 0])
        self.A_nu = cov(nu); self.A_I = cov(tr)
        fr_e = {0: 0, 1: 1, 2: 9, 3: 11}
        self.B = (self.sig[fr_e[r]], 1)
        # C
        terms = []
        for m in range(14):
            terms.append((1, rmul((self.sig[m], 1), rho(sp, geo.Lam[m]))))
        self.C = rnorm(radd(*terms))
        terms = []
        for i in range(4):
            if i == r: continue
            k = geo.kidx(i, r)
            Kri = F[14 + k][r][i]
            assert Kri != 0
            nui = [F[a][r][i] for a in range(14)]
            terms.append((-1 / Fr(Kri), rmul(cov(nui), rho(sp, geo.K[k]))))
        self.CK = rnorm(radd(*terms))
        self.K0 = rnorm(radd((1, self.C), (1, self.CK)))
        self.stab = [geo.kidx(i, j) for i in range(4) for j in range(i + 1, 4) if i != r and j != r]
