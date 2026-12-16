"""verify689 core [float unless stated].  Frame from core688.Model (re-checked in v0_frame.py).
Vector-spinor operator (O z)^j = gamma^{jab} (D_a + S_a) z_b on waves E_a f = kappa_a f:
   D_a z_b = (kappa_a + Sig_a) z_b - Gamma^c_{ab} z_c ,  Sig_a = (1/4) w_{a bc} gamma^b gamma^c ,  S_a = t_a gamma_a (lower, no sum).
Clifford: g_a g_b + g_b g_a = 2 eta_ab, eta = (+ x13, - on T).  beta = g_T (lower).
"""
import os, pickle, numpy as np, sympy as sp
from fractions import Fraction
HERE = os.path.dirname(os.path.abspath(__file__))

def load_frame(Hfrac):
    """Hfrac: Fraction.  L = 1.  Returns dict of exact data: Gam[k][a][b] as (p,q) Fractions meaning p + q*sqrt2."""
    fn = os.path.join(HERE, f"frame_H{Hfrac.numerator}_{Hfrac.denominator}.pkl")
    if os.path.exists(fn):
        return pickle.load(open(fn, 'rb'))
    from core688 import Model
    m = Model(4, sp.Integer(1), sp.Rational(Hfrac.numerator, Hfrac.denominator)); d = m.dim
    r2 = sp.sqrt(2)
    def split(e):
        e = sp.nsimplify(e); e2 = e.subs(r2, -r2)
        p = sp.nsimplify(sp.simplify((e + e2) / 2)); q = sp.nsimplify(sp.simplify((e - e2) / (2 * r2)))
        assert p.is_Rational and q.is_Rational, (e, p, q)
        return (Fraction(int(p.p), int(p.q)), Fraction(int(q.p), int(q.q)))
    fr = dict(d=d, labels=m.labels, eta=m.eta, H=Hfrac,
              Gam=[[[split(m.Gam[k][a][b]) for b in range(d)] for a in range(d)] for k in range(d)],
              c=[[[split(m.c[a][b][k]) for k in range(d)] for b in range(d)] for a in range(d)],
              mats=[[[split(M[i, j]) for j in range(5)] for i in range(5)] for M in m.mats],
              vs=[[Fraction(int(x.p), int(x.q)) for x in v] for v in m.vs])
    pickle.dump(fr, open(fn, 'wb'))
    return fr

R2 = np.sqrt(2.0)
def fl(pq): return float(pq[0]) + float(pq[1]) * R2

def gammas(eta):
    d = len(eta)
    s0 = np.eye(2); sx = np.array([[0, 1], [1, 0]], complex); sy = np.array([[0, -1j], [1j, 0]]); sz = np.diag([1, -1]).astype(complex)
    def kron(*a):
        o = np.eye(1)
        for x in a: o = np.kron(o, x)
        return o
    gl = []
    for j in range(d // 2):
        for p in (sx, sy):
            gl.append(kron(*([sz] * j + [p] + [s0] * (d // 2 - j - 1))))
    glow = [gl[a] * (1j if eta[a] < 0 else 1) for a in range(d)]
    gup = [glow[a] * eta[a] for a in range(d)]
    return glow, gup

class Sys:
    def __init__(self, Hfrac, clifford_sign=+1):
        fr = load_frame(Hfrac); self.fr = fr
        d = self.d = fr['d']; self.eta = np.array(fr['eta']); self.labels = fr['labels']
        self.T = self.labels.index(('T',)); self.sp = [a for a in range(d) if a != self.T]
        self.Gam = np.array([[[fl(fr['Gam'][k][a][b]) for b in range(d)] for a in range(d)] for k in range(d)])
        self.c = np.array([[[fl(fr['c'][a][b][k]) for k in range(d)] for b in range(d)] for a in range(d)])
        self.GamUp = self.Gam * self.eta[:, None, None]          # Gamma^k_{ab}
        self.div = np.array([sum(self.eta[b] * self.Gam[b][b][a] for b in range(d)) for a in range(d)])
        self.glow, self.gup = gammas(self.eta)
        n = self.ns = 128
        self.Sig = []
        for a in range(d):
            S = np.zeros((n, n), complex)
            for b in range(d):
                for cc in range(d):
                    if self.Gam[b][a][cc] != 0: S += self.Gam[b][a][cc] / 4 * self.gup[b] @ self.gup[cc]
            self.Sig.append(S)
        self.G2 = [[self.gup[a] @ self.gup[b] for b in range(d)] for a in range(d)]
        self.beta = self.glow[self.T]
        Gm = np.eye(n, dtype=complex)
        for a in range(d): Gm = Gm @ self.glow[a]
        ph = (Gm @ Gm)[0, 0]; self.chir = Gm / np.sqrt(ph)        # chirality, squares to 1
        self._build()
    def g3(self, j, a, b): return self.gup[j] @ self.G2[a][b]
    def _build(self):
        d, n = self.d, self.ns; N = d * n
        self.Mconn = np.zeros((N, N), complex)
        self.Aa = [np.zeros((N, N), complex) if False else None for _ in range(d)]
        self.blocksA = {}   # (a) -> list of (j,b,mat)
        self.blocksT = {}
        for a in range(d):
            la, lt = [], []
            for j in range(d):
                for b in range(d):
                    if len({j, a, b}) < 3: continue
                    G3 = self.g3(j, a, b)
                    la.append((j, b, G3)); lt.append((j, b, G3 @ self.glow[a]))
                    self.Mconn[j*n:(j+1)*n, b*n:(b+1)*n] += G3 @ self.Sig[a]
                    for cc in range(d):
                        g = self.GamUp[cc][a][b]
                        if g != 0: self.Mconn[j*n:(j+1)*n, cc*n:(cc+1)*n] -= g * G3
            self.blocksA[a] = la; self.blocksT[a] = lt
    def lin(self, blocks, coef):
        d, n = self.d, self.ns; M = np.zeros((d * n, d * n), complex)
        for a in range(d):
            if coef[a] == 0: continue
            for (j, b, G) in blocks[a]: M[j*n:(j+1)*n, b*n:(b+1)*n] += coef[a] * G
        return M
    def M(self, kappa, t):
        return self.Mconn + self.lin(self.blocksA, kappa) + self.lin(self.blocksT, t)
    def A(self):
        e = np.zeros(self.d); e[self.T] = 1; return self.lin(self.blocksA, e)
    def kappa_min(self, kV, s=0.0):
        """minimal series: kappa_V = i k - div/2 (k real 3-vector), kappa_T = s, others 0."""
        k = np.zeros(self.d, complex); k[self.T] = s
        Vs = [a for a in range(self.d) if self.labels[a][0] == 'V']
        for r, a in enumerate(Vs): k[a] = 1j * kV[r] - self.div[a] / 2
        return k
    def idx(self, legs):
        n = self.ns; return np.concatenate([np.arange(a*n, (a+1)*n) for a in legs])
    def parts(self, B):
        iT = self.idx([self.T]); iS = self.idx(self.sp)
        A = self.A()
        return dict(Ap=A[np.ix_(iS, iS)], Bp=B[np.ix_(iS, iS)], C=B[np.ix_(iT, iS)], N=B[np.ix_(iS, iT)], BTT=B[np.ix_(iT, iT)],
                    A_T_row=A[iT, :], A_T_col=A[:, iT])
    def einstein(self):
        """mixed Einstein eigenvalues from the spinor curvature (see v0_frame.py). returns diag array"""
        d = self.d; Ric = np.zeros((d, d))
        # R(a,b) on spinors = [Sig_a,Sig_b] - c_ab^e Sig_e = (1/4) R_{cd ab} g^c g^d ; Ricci from gamma^b R(a,b) = -(1/2) Ric_{ac} gamma^c (convention: Dirac^2 = nabla^2 - R/4)
        for a in range(d):
            X = np.zeros((128, 128), complex)
            for b in range(d):
                Rab = self.Sig[a] @ self.Sig[b] - self.Sig[b] @ self.Sig[a] - sum(self.c[a][b][e] * self.Sig[e] for e in range(d))
                X += self.gup[b] @ Rab
            for cc in range(d):
                Ric[a, cc] = (-2 * np.trace(self.glow[cc] @ X) / 128).real   # lower-index Ric_{ac}
        return Ric

def leg_t(sysm, kind, val, Gh=None, Gf=None):
    t = np.zeros(sysm.d, complex)
    for a in range(sysm.d):
        if kind == 'uniform': t[a] = val
        else: t[a] = val * (Gh if sysm.labels[a][0] in ('X', 'T') else Gf)
    return t
