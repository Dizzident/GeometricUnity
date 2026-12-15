# x684 library: total space of metrics over a constant-curvature base, frame of Nomizu type,
# Levi-Civita connection on the conformal slice, fermionic operator "eq. 9.18 read literally"
# (definition as in studies/phase673 STUDY.md section 2).  Own code; nothing imported from the repo.
# No measured value is used anywhere.
import numpy as np

PAIRS = [(0, 1), (0, 2), (0, 3), (1, 2), (1, 3), (2, 3)]


class Geo:
    """eta4: base signs; sL: sign of L (|L| = 1); lam: fibre parameter.
    Frame: 0..3 horizontal, 4..9 off-diagonal fibre (pairs), 10..12 traceless diagonal, 13 trace."""

    def __init__(self, eta4=(1, -1, -1, -1), sL=1, lam=0.5):
        self.eta4 = np.array(eta4, float)
        self.sL = sL
        self.lam = lam
        e = self.eta4
        X = []
        sg = list(e)
        # fibre norm: <X,Y> = 4 L (tr XY - lam trX trY) for X in p = {eta X symmetric}
        for (i, j) in PAIRS:
            M = np.zeros((4, 4))
            M[i, j] = 1.0
            M[j, i] = e[i] * e[j]
            n2 = 4 * sL * (np.trace(M @ M))
            X.append(M / np.sqrt(abs(n2)))
            sg.append(np.sign(n2))
        for pat in [(1, -1, 0, 0), (1, 1, -2, 0), (1, 1, 1, -3)]:
            M = np.diag(np.array(pat, float))
            n2 = 4 * sL * np.trace(M @ M)
            X.append(M / np.sqrt(abs(n2)))
            sg.append(np.sign(n2))
        M = np.eye(4)
        n2 = 4 * sL * (4 - lam * 16)
        X.append(M / np.sqrt(abs(n2)))
        sg.append(np.sign(n2))
        self.X = X                    # 10 matrices, frame legs 4..13
        self.eta = np.array(sg)       # 14 signs
        self.cI = X[-1][0, 0]         # e_I = cI * identity  (delta g = -2 cI g, so e_I = -2 cI d/dtau)
        self._build()

    def ip_p(self, A, B):
        return 4 * self.sL * (np.trace(A @ B) - self.lam * np.trace(A) * np.trace(B))

    def p_comp(self, M):
        """components of a matrix in p along the fibre frame (legs 4..13)"""
        return np.array([self.eta[4 + n] * self.ip_p(M, self.X[n]) for n in range(10)])

    def k_action(self, Z):
        """14x14 matrix z^c_d of Z in so(eta4) acting on m = R^4 + p (vector components)"""
        z = np.zeros((14, 14))
        z[:4, :4] = Z
        for n in range(10):
            z[4:, 4 + n] = self.p_comp(Z @ self.X[n] - self.X[n] @ Z)
        return z

    def _build(self):
        eta = self.eta
        C = np.zeros((14, 14, 14))   # C[a,b,c] = <[a,b]_m, c>
        for n in range(10):
            Xn = self.X[n]
            for i in range(4):
                for k in range(4):
                    v = Xn[k, i] * self.eta4[k]
                    C[4 + n, i, k] += v
                    C[i, 4 + n, k] -= v
        self.C = C
        om = 0.5 * (C - np.transpose(C, (2, 0, 1)) + np.transpose(C, (1, 2, 0)))  # om[a,b,c] = <nabla_a b, c>
        self.om = om
        self.Lam = np.array([[[eta[c] * om[a, b, c] for b in range(14)] for c in range(14)] for a in range(14)])  # Lam[a][c,b]

    def bracket_k(self, a, b, Ks=0.0):
        """k-part of [a,b] as a 14x14 action matrix; Ks = K/s on the slice"""
        if a >= 4 and b >= 4:
            Z = self.X[a - 4] @ self.X[b - 4] - self.X[b - 4] @ self.X[a - 4]
            return self.k_action(Z)
        if a < 4 and b < 4 and a != b:
            Z = np.zeros((4, 4))
            # Z_ij e_k = -K (eta_jk e_i - eta_ik e_j)
            Z[a, b] = -Ks * self.eta4[b]
            Z[b, a] = +Ks * self.eta4[a]
            return self.k_action(Z)
        return np.zeros((14, 14))

    def riemann(self, Ks=0.0):
        """R[a,b] = 14x14 matrix (R(a,b) c)^d"""
        Lam = self.Lam
        R = np.zeros((14, 14, 14, 14))
        for a in range(14):
            for b in range(14):
                M = Lam[a] @ Lam[b] - Lam[b] @ Lam[a]
                # [a,b]_m components
                for c in range(14):
                    coef = self.eta[c] * self.C[a, b, c]
                    if coef != 0:
                        M = M - coef * Lam[c]
                M = M - self.bracket_k(a, b, Ks)
                R[a, b] = M.T   # R[a,b,c,d] = (R(a,b)c)^d
        return R

    def ricci(self, Ks=0.0):
        R = self.riemann(Ks)
        # Ric(b,c) = sum_a (R(a,b)c)^a
        return np.einsum('abca->bc', R)  # sum_a (R(a,b)c)^a


def gammas(sq):
    """14 complex 128x128 matrices, pairwise anticommuting, gamma_a^2 = sq[a]"""
    sx = np.array([[0, 1], [1, 0]], complex)
    sy = np.array([[0, -1j], [1j, 0]], complex)
    sz = np.array([[1, 0], [0, -1]], complex)
    I2 = np.eye(2, dtype=complex)

    def kl(ms):
        out = np.array([[1.0 + 0j]])
        for m in ms:
            out = np.kron(out, m)
        return out
    g = []
    for k in range(7):
        g.append(kl([sz] * k + [sx] + [I2] * (6 - k)))
        g.append(kl([sz] * k + [sy] + [I2] * (6 - k)))
    return [g[a] if sq[a] > 0 else 1j * g[a] for a in range(14)]


class Ferm:
    """operator on V = zeta (14 x 128) + nu (128)"""
    N = 128

    def __init__(self, geo, cs=1):
        self.geo = geo
        self.cs = cs
        eta = geo.eta
        self.eta = eta
        self.gam = gammas(cs * eta)
        self.gup = [cs * eta[a] * self.gam[a] for a in range(14)]
        Om = np.eye(128, dtype=complex)
        for a in range(14):
            Om = Om @ self.gam[a]
        sq = (Om @ Om)[0, 0]
        self.Omhat = Om / np.sqrt(sq)
        self._g3 = {}

    def g3(self, j, a, b):
        key = (j, a, b)
        if key not in self._g3:
            self._g3[key] = self.gam[j] @ self.gup[a] @ self.gup[b]
        return self._g3[key]

    def spin(self, z):
        """spin representative of a 14x14 generator z^c_d: (cs/4) z_cd gamma^c gamma^d, so that [S, gamma_e] = z^c_e gamma_c"""
        out = np.zeros((128, 128), complex)
        for c in range(14):
            for d in range(14):
                v = self.eta[c] * z[c, d]
                if abs(v) > 1e-15:
                    out += 0.25 * self.cs * v * (self.gup[c] @ self.gup[d])
        return out

    def rhoV(self, z):
        """representation on V: spin on the spinor index, dual vector on the form index"""
        N = self.N
        S = self.spin(z)
        out = np.zeros((15 * N, 15 * N), complex)
        for b in range(15):
            out[b * N:(b + 1) * N, b * N:(b + 1) * N] = S
        for c in range(14):
            for b in range(14):
                if abs(z[c, b]) > 1e-15:
                    # (rho zeta)_b = S zeta_b - z^c_b zeta_c
                    out[b * N:(b + 1) * N, c * N:(c + 1) * N] -= z[c, b] * np.eye(N)
        return out

    def assemble(self, legs, Nz=None, Nnu=None, T=None, epsC=1):
        """generic assembly.  For each leg a in legs:
           Nz[a]: None (identity = symbol in direction a) or a 14x14 form-index matrix F with spin part Sa:
                  pass tuple (Sa, F): (N_a zeta)_b = Sa zeta_b - sum_c F[c,b] zeta_c ; Nnu = Sa.
           T[a]: 128x128 zeroth-order matrix or None"""
        N = self.N
        D = 15 * N
        out = np.zeros((D, D), complex)
        eta = self.eta
        I = np.eye(N, dtype=complex)
        for a in legs:
            if Nz is None:
                Sa, F = I, None
            else:
                Sa, F = Nz[a]
            Ta = None if T is None else T[a]
            for j in range(14):
                for b in range(14):
                    if b == j or b == a or a == j:
                        continue
                    G = self.g3(j, a, b)
                    if Sa is not None:
                        out[j * N:(j + 1) * N, b * N:(b + 1) * N] += G @ Sa
                        if F is not None:
                            for c in range(14):
                                if abs(F[c, b]) > 1e-15:
                                    out[j * N:(j + 1) * N, c * N:(c + 1) * N] -= F[c, b] * G
                    if Ta is not None:
                        out[j * N:(j + 1) * N, b * N:(b + 1) * N] += G @ Ta
            # nu column in row a
            if Sa is not None:
                out[a * N:(a + 1) * N, 14 * N:] += Sa
            if Ta is not None:
                out[a * N:(a + 1) * N, 14 * N:] += Ta
            # nu row
            if Sa is not None:
                out[14 * N:, a * N:(a + 1) * N] += eta[a] * Sa
                if F is not None:
                    for c in range(14):
                        if abs(F[c, a]) > 1e-15:
                            out[14 * N:, c * N:(c + 1) * N] -= eta[a] * F[c, a] * I
            if Ta is not None:
                out[14 * N:, a * N:(a + 1) * N] += -epsC * eta[a] * Ta
        return out

    def symbol(self, a):
        return self.assemble([a])

    def connection(self, legs=range(14)):
        Lam = self.geo.Lam
        Nz = {a: (self.spin(Lam[a]), Lam[a]) for a in legs}
        return self.assemble(list(legs), Nz=Nz)

    def link(self, t, epsC=1, chiral=0):
        """plain link T_a = t_a gamma_a (chiral = 0) or t_a (1 + s Omhat) gamma_a (chiral = s)"""
        I = np.eye(128, dtype=complex)
        T = {}
        for a in range(14):
            Ta = t[a] * self.gam[a]
            if chiral:
                Ta = (I + chiral * self.Omhat) @ Ta
            T[a] = Ta
        return self.assemble(list(range(14)), Nz={a: (None, None) for a in range(14)}, T=T, epsC=epsC)


def leg_values(u, lam=0.5):
    """Einstein eigenvalues times L on the slice (phase678 item 2): (G_H, G_tr, G_9)"""
    a = 3 * (15 * lam - 4) / (2 * (4 * lam - 1))
    b = 5 * (7 * lam - 2) / (2 * (4 * lam - 1))
    return a - 3 * u, a - 6 * u, b - 6 * u


def tvec(GH, Gtr, G9):
    t = np.zeros(14)
    t[:4] = GH
    t[4:13] = G9
    t[13] = Gtr
    return t
