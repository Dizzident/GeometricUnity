"""x667 slow reference implementation (dict-based abstract Clifford algebra), used only for cross-checks of cl.py."""
from fractions import Fraction as Fr
NAX = 14


class RefCl:
    def __init__(self, g, eps=1):
        self.g = [Fr(x) for x in g]; self.eps = eps

    def bmul(self, A, B):
        """e_A e_B = c e_{A^B}"""
        s = 1; a = A >> 1
        while a:
            if bin(a & B).count('1') & 1: s = -s
            a >>= 1
        c = Fr(s)
        common = A & B; i = 0
        while common:
            if common & 1: c *= self.eps * self.g[i]
            common >>= 1; i += 1
        return c, A ^ B

    def mul(self, X, Y):
        out = {}
        for a, x in X.items():
            for b, y in Y.items():
                c, m = self.bmul(a, b)
                out[m] = out.get(m, 0) + c * x * y
        return {k: v for k, v in out.items() if v != 0}

    @staticmethod
    def add(X, Y, s=1):
        out = dict(X)
        for k, v in Y.items(): out[k] = out.get(k, 0) + s * v
        return {k: v for k, v in out.items() if v != 0}

    def comm(self, X, Y): return self.add(self.mul(X, Y), self.mul(Y, X), -1)
    def acomm(self, X, Y): return self.add(self.mul(X, Y), self.mul(Y, X), 1)
    def gam(self, a): return {1 << a: Fr(1)}

    def scal(self, X): return X.get(0, Fr(0))

    def E3A(self, w):
        """w: dict (a,b)->X, a<b, lower indices.  returns list of 14 elements (lower index j)."""
        res = []
        for j in range(NAX):
            acc = {}
            for (a, b), W in w.items():
                if a == j or b == j or not W: continue
                G3 = self.mul(self.gam(j), self.mul(self.gam(a), self.gam(b)))
                term = self.acomm(G3, W)
                f = -1 / (self.g[a] * self.g[b])
                acc = self.add(acc, {k: f * v for k, v in term.items()})
            res.append(acc)
        return res

    def wedge(self, T, S):
        """(T^S)_ab = [T_a,S_b], a<b"""
        return {(a, b): self.comm(T[a], S[b]) for a in range(NAX) for b in range(a + 1, NAX)}

    def sym_wedge(self, T, S):
        w1 = self.wedge(T, S); w2 = self.wedge(S, T)
        return {k: self.add(w1[k], w2[k]) for k in w1}

    def pwedge(self, p, t):
        """(p^t)_ab = p_a t_b - p_b t_a, p lower-index covector components"""
        out = {}
        for a in range(NAX):
            for b in range(a + 1, NAX):
                X = {}
                if p[a] != 0: X = self.add(X, {k: p[a] * v for k, v in t[b].items()})
                if p[b] != 0: X = self.add(X, {k: -p[b] * v for k, v in t[a].items()})
                out[(a, b)] = X
        return out

    def pair(self, T, S):
        return sum(-self.scal(self.mul(T[j], S[j])) / self.g[j] for j in range(NAX))

    def T0(self): return [self.gam(a) for a in range(NAX)]

    # conversions with the upper-basis vectors of cl.py (index b*16384+J, t^b = g^{bb} t_b)
    def from_up(self, vec_items):
        """vec_items: iterable of (index, value) -> list of 14 dicts of LOWER components"""
        T = [dict() for _ in range(NAX)]
        for idx, v in vec_items:
            b, J = divmod(int(idx), 1 << NAX)
            T[b][J] = T[b].get(J, 0) + self.g[b] * Fr(int(v))
        return T

    def to_up(self, T):
        out = {}
        for b in range(NAX):
            for J, v in T[b].items():
                if v != 0: out[b * (1 << NAX) + J] = v / self.g[b]
        return out
