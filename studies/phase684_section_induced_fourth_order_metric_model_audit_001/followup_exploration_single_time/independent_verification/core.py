"""verify688 core: Y = R^n x| B (B lower triangular) with left-invariant metric.
Frame order: X_0..X_{n-1} (base), E0 (scale-time, eta=-1), V_r (traceless diagonal, n-1), N_ij (i>j).
Orthonormal: X_i = e_i (translation), E0 = -H*Id (=d/dt), V_r = diag(v_r)/(2 l), N_ij = e_ij/(sqrt2 l); L = l^2.
"""
import sympy as sp
from itertools import combinations

def traceless_basis(n):
    if n == 4:
        h = sp.Rational(1, 2)
        return [[h, h, -h, -h], [h, -h, h, -h], [h, -h, -h, h]]
    vs = []
    for r in range(1, n):
        v = [sp.Integer(1)] * r + [-sp.Integer(r)] + [0] * (n - r - 1)
        nn = sp.sqrt(r + r * r)
        vs.append([x / nn for x in v])
    return vs

class Model:
    def __init__(self, n, l, H):
        self.n, self.l, self.H = n, l, H
        self.vs = traceless_basis(n)
        labels, mats = [], []
        def mk(M=None, v=None):
            A = sp.zeros(n + 1, n + 1)
            if M is not None: A[:n, :n] = M
            if v is not None:
                for i in range(n): A[i, n] = v[i]
            return A
        for i in range(n):
            labels.append(('X', i)); mats.append(mk(v=[1 if j == i else 0 for j in range(n)]))
        labels.append(('T',)); mats.append(mk(M=-H * sp.eye(n)))
        for r, v in enumerate(self.vs):
            labels.append(('V', r)); mats.append(mk(M=sp.diag(*v) / (2 * l)))
        self.npairs = [(i, j) for i in range(n) for j in range(i)]
        for (i, j) in self.npairs:
            M = sp.zeros(n, n); M[i, j] = 1
            labels.append(('N', i, j)); mats.append(mk(M=M / (sp.sqrt(2) * l)))
        self.labels, self.mats = labels, mats
        self.dim = d = len(labels)
        self.eta = [(-1 if lab[0] == 'T' else 1) for lab in labels]
        self.idx = {lab: k for k, lab in enumerate(labels)}
        # structure constants c[a][b][c] : [E_a,E_b] = c_ab^c E_c
        c = [[[sp.Integer(0)] * d for _ in range(d)] for _ in range(d)]
        for a in range(d):
            for b in range(a + 1, d):
                C = mats[a] * mats[b] - mats[b] * mats[a]
                co = self.expand(C)
                for k in range(d):
                    c[a][b][k] = co[k]; c[b][a][k] = -co[k]
        self.c = c
        low = lambda a, b, k: c[a][b][k] * self.eta[k]
        # Gam[k][a][b] = <nabla_a E_b, E_k>
        self.Gam = [[[sp.simplify((low(a, b, k) - low(b, k, a) + low(k, a, b)) / 2) for b in range(d)]
                     for a in range(d)] for k in range(d)]
        self.div = [sum(self.eta[b] * self.Gam[b][b][a] for b in range(d)) for a in range(d)]

    def expand(self, C):
        n, l, H = self.n, self.l, self.H
        co = [sp.Integer(0)] * self.dim
        for i in range(n): co[self.idx[('X', i)]] = C[i, n]
        dg = [C[i, i] for i in range(n)]
        assert all(sp.simplify(x) == 0 for x in dg), "derived algebra should have no diagonal part"
        for (i, j) in self.npairs: co[self.idx[('N', i, j)]] = sp.simplify(C[i, j] * sp.sqrt(2) * l)
        for i in range(n):
            for j in range(i + 1, n): assert C[i, j] == 0
        return co

    def GamUp(self, k, a, b):  # Gamma^k_{ab}
        return self.eta[k] * self.Gam[k][a][b]

    def ricci(self):
        d = self.dim; G = self.GamUp; c = self.c
        Ric = sp.zeros(d, d)
        for cc in range(d):
            for b in range(d):
                s = 0
                for a in range(d):
                    for e in range(d):
                        s += G(e, b, cc) * G(a, a, e) - G(e, a, cc) * G(a, b, e) - c[a][b][e] * G(a, e, cc)
                Ric[cc, b] = sp.simplify(s)
        return Ric  # Ric_{cb}, frame components (lower)

    def covector_conn(self):  # (G_a)[b][c] : (nabla_a A)_b = E_a A_b + (G_a A)_b,  G_a[b][c] = -Gamma^c_{ab}
        d = self.dim
        return [sp.Matrix(d, d, lambda b, cc: -self.GamUp(cc, a, b)) for a in range(d)]

# ---------------- Clifford algebra, g_a g_b + g_b g_a = 2 eta_ab ----------------
class Cl:
    def __init__(self, eta): self.eta = eta
    def blade_mul(self, A, B):
        s = 1; a = A
        t = a >> 1
        cnt = 0
        while t:
            cnt += bin(t & B).count('1'); t >>= 1
        if cnt & 1: s = -s
        common = A & B; k = 0
        while common:
            if common & 1: s *= self.eta[k]
            common >>= 1; k += 1
        return s, A ^ B
    def mul(self, x, y):
        out = {}
        for A, ca in x.items():
            for B, cb in y.items():
                s, Cb = self.blade_mul(A, B)
                out[Cb] = out.get(Cb, 0) + s * ca * cb
        return self.clean(out)
    def add(self, x, y, f=1):
        out = dict(x)
        for B, cb in y.items(): out[B] = out.get(B, 0) + f * cb
        return self.clean(out)
    def scal(self, x, f): return self.clean({A: f * ca for A, ca in x.items()})
    def clean(self, x):
        o = {}
        for A, ca in x.items():
            ca = sp.simplify(sp.expand(ca))
            if ca != 0: o[A] = ca
        return o
    def gen(self, a): return {1 << a: sp.Integer(1)}       # g_a (lower index)
    def genup(self, a): return {1 << a: sp.Integer(self.eta[a])}  # gamma^a
    def dagger(self, x):
        # Hermitian conjugate in a rep with spatial g_a Hermitian, timelike anti-Hermitian
        o = {}
        for A, ca in x.items():
            bits = [k for k in range(len(self.eta)) if A >> k & 1]
            m = len(bits); s = (-1) ** (m * (m - 1) // 2)
            for k in bits:
                if self.eta[k] < 0: s = -s
            o[A] = s * sp.conjugate(ca)
        return self.clean(o)
