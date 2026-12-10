import os, pickle, numpy as np, itertools
from fractions import Fraction as Fr
from lib import *
import la

CACHE = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'cache.pkl')

def precompute():
    W = build_ops(); Wd = build_wedge(); Br = build_bracket()
    Kin = [[W[k] @ Wd[mu] for mu in range(4)] for k in range(NOPS)]
    BT = {n: np.einsum('qij,j->qi', Br, T0) for n, T0 in (('th', THETA), ('oth', OTHETA))}
    Hq = []
    for k in range(NOPS):
        d = {}
        for n, T0 in (('th', THETA), ('oth', OTHETA)):
            lam = W[k].T @ T0
            S = np.einsum('q,qij->ij', lam, Br)
            X = W[k] @ BT[n]
            d[n] = 2 * S + 2 * (X + X.T)       # = 3 * Hessian of V at unit background
        Hq.append(d)
    # curvature symbol matrices
    def cvat(xi):
        M = np.zeros((NF, 10), dtype=object)
        for k in range(10): M[:, k] = curv_vec(riem_lin(hmat(k), xi))
        return M
    CV = {}
    unit = lambda m: [Fr(int(i == m)) for i in range(4)]
    for m in range(4): CV[(m, m)] = cvat(unit(m))
    for m in range(4):
        for n in range(m + 1, 4):
            x = [Fr(int(i == m or i == n)) for i in range(4)]
            CV[(m, n)] = cvat(x) - CV[(m, m)] - CV[(n, n)]
    # Einstein block E: (sqrt g R)_2 = 1/2 h^T E h,  E_kl = - h^(k)_{mu nu} G^{mu nu}[h^(l)]
    def Eat(xi):
        M = np.zeros((10, 10), dtype=object)
        for l in range(10):
            R = riem_lin(hmat(l), xi)
            Ric = ricci(R); Rs = scalar_curv(R)
            Gup = np.array([[eta[a] * eta[b] * (Ric[a, b] - Fr(1, 2) * (eta[a] if a == b else 0) * Rs) for b in range(4)] for a in range(4)], dtype=object)
            for k in range(10):
                M[k, l] = -sum(hmat(k)[a, b] * Gup[a, b] for a in range(4) for b in range(4))
        return M
    EE = {}
    for m in range(4): EE[(m, m)] = Eat(unit(m))
    for m in range(4):
        for n in range(m + 1, 4):
            x = [Fr(int(i == m or i == n)) for i in range(4)]
            EE[(m, n)] = Eat(x) - EE[(m, m)] - EE[(n, n)]
    # scalar-curvature symbol rows: Rs(h) coefficient of xi_m xi_n
    def Rsat(xi): return np.array([scalar_curv(riem_lin(hmat(k), xi)) for k in range(10)], dtype=object)
    RS = {}
    for m in range(4): RS[(m, m)] = Rsat(unit(m))
    for m in range(4):
        for n in range(m + 1, 4):
            x = [Fr(int(i == m or i == n)) for i in range(4)]
            RS[(m, n)] = Rsat(x) - RS[(m, m)] - RS[(n, n)]
    FK = curv_vec(const_curv_R(1))
    D = dict(W=W, Wd=Wd, Br=Br, Kin=Kin, BT=BT, Hq=Hq, CV=CV, EE=EE, RS=RS, FK=FK)
    pickle.dump(D, open(CACHE, 'wb'))
    return D

def load():
    if os.path.exists(CACHE): return pickle.load(open(CACHE, 'rb'))
    return precompute()

D = load()
W = D['W']; Br = D['Br']; Kin = D['Kin']; Hq = D['Hq']; CV = D['CV']; EE = D['EE']; RS = D['RS']; FK = D['FK']
ODD = np.array([grade[J] % 2 == 1 for a in range(4) for J in masks])

def quad(Dc, xi):
    return sum(Dc[(m, n)] * (xi[m] * xi[n]) for (m, n) in Dc)

# per-operator Einstein-type coefficients: <theta, O_k(F)> = a_k R, <Omega theta, O_k(F)> = b_k R  (from K=1: R = 12)
a_k = [Fr(int(THETA @ W[k] @ FK), 12) if True else 0 for k in range(NOPS)]
b_k = [Fr(int(OTHETA @ W[k] @ FK), 12) for k in range(NOPS)]

def comb(mats, m):
    out = None
    for k in range(NOPS):
        if m[k] == 0: continue
        t = la.frmat(mats[k]) * m[k] if not isinstance(mats[k], np.ndarray) or mats[k].dtype != object else mats[k] * m[k]
        out = t if out is None else out + t
    if out is None:
        out = la.frmat(np.zeros_like(mats[0]))
    return out

class Member:
    def __init__(self, m, kappa=Fr(1)):
        self.m = [Fr(x) for x in m]; self.kappa = Fr(kappa)
        self.Wm = comb(W, self.m)
        self.A = [comb([Kin[k][mu] - Kin[k][mu].T for k in range(NOPS)], self.m) / 2 for mu in range(4)]
        self.Hth = comb([Hq[k]['th'] for k in range(NOPS)], self.m) / 3
        self.Hoth = comb([Hq[k]['oth'] for k in range(NOPS)], self.m) / 3
        self.a = sum(self.m[k] * a_k[k] for k in range(NOPS)); self.b = sum(self.m[k] * b_k[k] for k in range(NOPS))

    def T0(self, x, y): return la.frmat(THETA) * Fr(x) + la.frmat(OTHETA) * Fr(y)

    def potential(self, T0):
        return Fr(1, 3) * (T0 @ self.Wm @ np.einsum('qij,i,j->q', Br, T0, T0))

    def gradient(self, T0, K=0):
        """dI/dT at (constant-curvature K, T0), all 64 components (d_B T0 = 0 for a frame-constant invariant T0)"""
        BT0 = np.einsum('qij,j->qi', Br, T0)
        gr = Fr(1, 3) * (self.Wm @ (BT0 @ T0)) + Fr(2, 3) * (BT0.T @ (self.Wm.T @ T0)) + self.kappa * (G1 * T0)
        if K != 0: gr = gr + Fr(K) * (self.Wm @ FK)
        return gr

    def norm(self, T0): return sum(G1[i] * T0[i] * T0[i] for i in range(NT))

    def tblock(self, xi, x, y):
        M = np.diag(la.frmat(G1) * self.kappa) + self.Hth * Fr(x) + self.Hoth * Fr(y)
        A = sum(self.A[mu] * xi[mu] for mu in range(4))
        P = M.copy()
        nz = np.argwhere(A != 0)
        for i, k in nz:
            assert ODD[i] != ODD[k], 'kinetic term couples equal parity'
            P[i, k] += A[i, k] if ODD[i] else -A[i, k]
        return P

    def coupling(self, xi):
        C = self.Wm @ quad(CV, xi)
        assert all(C[i, k] == 0 for i in range(NT) if not ODD[i] for k in range(10))
        return C

    def pencil(self, xi, x, y, AE=None):
        if AE is None: AE = self.a * Fr(x) + self.b * Fr(y)
        P = np.zeros((74, 74), dtype=object); P[...] = Fr(0)
        P[:64, :64] = self.tblock(xi, x, y)
        C = self.coupling(xi)
        P[:64, 64:] = C; P[64:, :64] = C.T
        P[64:, 64:] = quad(EE, xi) * AE
        assert (P == P.T).all()
        return P

def line(u):
    u = Fr(u)
    return [(u + 1) / 2, Fr(0), Fr(0), (u - 1) / 2]

def xi_sq(xi): return sum(eta[a] * xi[a] * xi[a] for a in range(4))
