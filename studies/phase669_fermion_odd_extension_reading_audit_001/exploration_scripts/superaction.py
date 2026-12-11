# x670 part C engine: literal super-extension of the first-order action, quadratic fermion terms.
# Exact arithmetic over Q with an explicit (truncated) Grassmann algebra. Conventions C0-C5 of
# predictions_before_run.txt.
from fractions import Fraction as Fr
import numpy as np
from cl import gammas, lcg
from grass import GE, SM, Reg, strace, trace, ZERO


class Setup:
    def __init__(self, m):
        self.m = m
        self.n = 2 * m
        self.N = 2 ** m
        self.G, self.sig = gammas(m)
        n, N = self.n, self.N
        self.g3 = {}
        for j in range(n):
            for a in range(n):
                for b in range(a + 1, n):
                    if j != a and j != b:
                        self.g3[(j, a, b)] = self.G[j] @ self.G[a] @ self.G[b]
        self.reg = Reg()
        self.z = [[self.reg.new("z_%d_%d" % (J, al), +1) for al in range(N)] for J in range(n)]
        self.zb = [[self.reg.new("zb_%d_%d" % (J, al), -1) for al in range(N)] for J in range(n)]
        self.nu = [self.reg.new("nu_%d" % al, +1) for al in range(N)]
        self.nub = [self.reg.new("nub_%d" % al, -1) for al in range(N)]
        self.eta = [self.reg.new("eta_%d" % al, +1) for al in range(N)]
        self.etab = [self.reg.new("etab_%d" % al, -1) for al in range(N)]
        # weight-0 dummy generators: products of two of them serve as independent dual numbers
        need = n * (N * N + 1)
        Pn = 2
        while Pn * (Pn - 1) // 2 < need:
            Pn += 1
        self.dummy = [self.reg.new("dum_%d" % k, 0) for k in range(Pn)]
        self.W = self.reg.weights

    def bos_gradient_nonzero(self, T, t, u, nE, kappa):
        """number of non-zero components of the gradient of the bosonic action with respect to all entries of
        T_J (N x N) and t_J, obtained in one evaluation with independent nilpotent even infinitesimals."""
        n, N = self.n, self.N
        Pi = self.Pi(T, t, with_fermions=False)
        pairs = []
        for a in range(len(self.dummy)):
            for b in range(a + 1, len(self.dummy)):
                pairs.append((self.dummy[a], self.dummy[b]))
        k = 0
        for J in range(n):
            for i in range(N + 1):
                for kk in range(N + 1):
                    if (i == N) != (kk == N):
                        continue
                    a, b = pairs[k]
                    k += 1
                    Pi[J].a[i][kk] = Pi[J].a[i][kk] + GE.gen(a) * GE.gen(b)
        S = self.action(Pi, u, nE=nE, kappa=kappa)
        return len(S.c2), k

    # ---- supermatrix builders -------------------------------------------------
    def Pi(self, T, t, with_fermions=True, bar=True):
        """list over J of supermatrices [[T_J, zeta_J],[zetabar_J, t_J]]"""
        n, N = self.n, self.N
        out = []
        for J in range(n):
            M = SM(N + 1)
            for i in range(N):
                for k in range(N):
                    if T[J][i][k] != 0:
                        M.a[i][k] = GE(Fr(T[J][i][k]))
            if t[J] != 0:
                M.a[N][N] = GE(Fr(t[J]))
            if with_fermions:
                for i in range(N):
                    M.a[i][N] = GE.gen(self.z[J][i])
                    if bar:
                        M.a[N][i] = GE.gen(self.zb[J][i])
            out.append(M)
        return out

    def Nmat(self):
        N = self.N
        M = SM(N + 1)
        for i in range(N):
            M.a[i][N] = GE.gen(self.nu[i])
            M.a[N][i] = GE.gen(self.nub[i])
        return M

    def dress(self, Pi, u):
        """That_J = e^N Pi_J e^-N - (d_J e^N) e^-N, truncated at degree 2 (momentum model)."""
        Nm = self.Nmat()
        out = []
        for J in range(self.n):
            c1 = Nm.comm(Pi[J])
            c2 = Nm.comm(c1).scale(Fr(1, 2))
            dN = Nm.deriv(Fr(u[J]), self.W)
            c3 = Nm.comm(dN).scale(Fr(1, 2))
            out.append(Pi[J] + c1 + c2 - dN - c3)
        return out

    # ---- the action ----------------------------------------------------------------
    def left_num(self, Gm, X):
        """numeric Ghat = diag(Gm, 0) times supermatrix X"""
        N = self.N
        R = SM(N + 1)
        for i in range(N):
            for k in range(N):
                c = int(Gm[i, k])
                if c != 0:
                    for j in range(N + 1):
                        x = X.a[k][j]
                        if not x.is_zero():
                            R.a[i][j] = R.a[i][j] + (x if c == 1 else x.scale(c))
        return R

    def right_num(self, X, Gm):
        N = self.N
        R = SM(N + 1)
        for k in range(N):
            for j in range(N):
                c = int(Gm[k, j])
                if c != 0:
                    for i in range(N + 1):
                        x = X.a[i][k]
                        if not x.is_zero():
                            R.a[i][j] = R.a[i][j] + (x if c == 1 else x.scale(c))
        return R

    def pairing_diag(self, A, B, pairing):
        """-(1/N) str(A B) or -(1/N) tr(A B), computing only the diagonal of the product"""
        N = self.N
        acc = GE()
        for i in range(N + 1):
            rowacc = GE()
            for k in range(N + 1):
                x = A.a[i][k]
                if x.is_zero():
                    continue
                y = B.a[k][i]
                if y.is_zero():
                    continue
                rowacc = rowacc + x * y
            if i == N and pairing == "str":
                acc = acc - rowacc
            else:
                acc = acc + rowacc
        return acc.scale(Fr(-1, N))

    def action(self, TT, u, nE=1, kappa=0, cL=1, cR=1, c3=Fr(1, 3), pairing="str", parts=False):
        """I = <TT, nE O(1/2 dTT + c3 TT^TT)> + kappa/2 <TT,TT>, O(W)_J = -sum_{a<b} (cL Ghat W + cR W Ghat).
        Returns a Grassmann element (degree <= 2)."""
        n, N = self.n, self.N
        sig = self.sig
        dT = {}
        WW = {}
        for a in range(n):
            for b in range(a + 1, n):
                d = TT[b].deriv(Fr(u[a]), self.W) - TT[a].deriv(Fr(u[b]), self.W)
                dT[(a, b)] = d
                WW[(a, b)] = TT[a].comm(TT[b])
        kin = GE()
        cub = GE()
        for J in range(n):
            for a in range(n):
                for b in range(a + 1, n):
                    if J == a or J == b:
                        continue
                    Gm = self.g3[(J, a, b)]
                    s = sig[J] * sig[a] * sig[b]
                    for (src, which) in ((dT[(a, b)], "k"), (WW[(a, b)], "c")):
                        if src.is_zero():
                            continue
                        X = None
                        if cL != 0:
                            X = self.left_num(Gm, src).scale(cL)
                        if cR != 0:
                            Y = self.right_num(src, Gm).scale(cR)
                            X = Y if X is None else X + Y
                        val = self.pairing_diag(TT[J], X, pairing).scale(-s)
                        if which == "k":
                            kin = kin + val
                        else:
                            cub = cub + val
        mass = GE()
        for J in range(n):
            mass = mass + self.pairing_diag(TT[J], TT[J], pairing).scale(sig[J])
        kin = kin.scale(Fr(nE) * Fr(1, 2))
        cub = cub.scale(Fr(nE) * Fr(c3))
        mass = mass.scale(Fr(kappa) * Fr(1, 2))
        if parts:
            return kin, cub, mass
        return kin + cub + mass

    # ---- extraction of bilinear forms ---------------------------------------------------
    def bilinear(self, S, rows, cols):
        """matrix K with S = sum theta_row K theta_col (row generator on the left)."""
        K = [[ZERO for _ in cols] for _ in rows]
        cidx = {c: k for k, c in enumerate(cols)}
        ridx = {r: k for k, r in enumerate(rows)}
        used = set()
        for (i, j), v in S.c2.items():
            if i in ridx and j in cidx:
                K[ridx[i]][cidx[j]] += v
                used.add((i, j))
            elif j in ridx and i in cidx:
                K[ridx[j]][cidx[i]] -= v
                used.add((i, j))
        return K, used

    def flat(self, lst):
        return [x for row in lst for x in row]


def rand_background(su, seed, dense=True, lo=-2, hi=2):
    rnd = lcg(seed)
    n, N = su.n, su.N
    T = [[[Fr(rnd(lo, hi)) for _ in range(N)] for _ in range(N)] for _ in range(n)]
    t = [Fr(rnd(lo, hi)) for _ in range(n)]
    u = [Fr(rnd(1, 4)) * (1 if rnd(0, 1) else -1) for _ in range(n)]
    return T, t, u


def zero_background(su, seed):
    rnd = lcg(seed)
    n, N = su.n, su.N
    T = [[[ZERO for _ in range(N)] for _ in range(N)] for _ in range(n)]
    t = [ZERO for _ in range(n)]
    u = [Fr(rnd(1, 4)) * (1 if rnd(0, 1) else -1) for _ in range(n)]
    return T, t, u


def gamma_background(su, x0, seed):
    """T_J = x0 G_J (lower index), t = 0."""
    rnd = lcg(seed)
    n, N = su.n, su.N
    T = [[[Fr(x0) * int(su.G[J][i, k]) for k in range(N)] for i in range(N)] for J in range(n)]
    t = [ZERO for _ in range(n)]
    u = [Fr(rnd(1, 4)) * (1 if rnd(0, 1) else -1) for _ in range(n)]
    return T, t, u


# ---------------------------------------------------------------- formula side (numpy object arrays of Fractions)
def fmat(M):
    return np.array([[Fr(x) for x in row] for row in M], dtype=object)


def K_formula(su, T, t, u, nE, kappa, c3=Fr(1, 3)):
    """predicted zetabar-zeta block: rows (J,alpha), cols (B,beta); lower-index generators.
    K = g^JJ g^BB { -(nE/N) sum_A g^AA [ u_A G_JAB + 2 c3 ( {T_A,G_JAB} - t_A G_JAB ) ] } + (kappa/N) g^JJ delta."""
    n, N = su.n, su.N
    sig = su.sig
    K = np.zeros((n * N, n * N), dtype=object)
    K[:, :] = ZERO
    Tm = [fmat(T[J]) for J in range(n)]
    for J in range(n):
        for B in range(n):
            if J == B:
                continue
            blk = np.zeros((N, N), dtype=object)
            blk[:, :] = ZERO
            for A in range(n):
                if A == J or A == B:
                    continue
                # G_JAB with a<b ordering: g3 stored for (j,a,b) a<b
                if A < B:
                    Gm = su.g3[(J, A, B)].astype(object)
                    sgn = 1
                else:
                    Gm = su.g3[(J, B, A)].astype(object)
                    sgn = -1
                Gm = Gm * Fr(sgn)
                term = Gm * Fr(u[A]) + (Tm[A].dot(Gm) + Gm.dot(Tm[A]) - Gm * Fr(t[A])) * (2 * Fr(c3))
                blk = blk + term * Fr(sig[A])
            K[J * N:(J + 1) * N, B * N:(B + 1) * N] = blk * (Fr(-nE, N) * sig[J] * sig[B])
    for J in range(n):
        for al in range(N):
            K[J * N + al, J * N + al] += Fr(kappa, N) * sig[J]
    return K


def D_formula(su, T, t, u):
    """d_A nu in the momentum model: (d_A nu)_B = u_B nu + T_B nu - t_B nu ; matrix (n N) x N."""
    n, N = su.n, su.N
    D = np.zeros((n * N, N), dtype=object)
    D[:, :] = ZERO
    for B in range(n):
        blk = fmat(T[B]) + np.eye(N, dtype=object) * (Fr(u[B]) - Fr(t[B]))
        D[B * N:(B + 1) * N, :] = blk
    return D


def Dbar_formula(su, T, t, u):
    """d_A nubar = d nubar - nubar T + t nubar -> -u_J nubar - nubar T_J + t_J nubar ; as matrix N x (n N):
    (d_A nubar)_J = nubar . Dbar[:, J-block]."""
    n, N = su.n, su.N
    D = np.zeros((N, n * N), dtype=object)
    D[:, :] = ZERO
    for J in range(n):
        blk = -fmat(T[J]) + np.eye(N, dtype=object) * (-Fr(u[J]) + Fr(t[J]))
        D[:, J * N:(J + 1) * N] = blk
    return D


def eqmat(A, B):
    A = np.array(A, dtype=object)
    B = np.array(B, dtype=object)
    return A.shape == B.shape and bool(np.all(A == B))
