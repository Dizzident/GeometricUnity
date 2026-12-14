"""x678 abstract Clifford algebra helpers (exact, Gaussian rationals).
e_I e_J = sgn(I,J) e_{I^J};  g_a g_b + g_b g_a = 2 eta_ab.
Operators on matrix-valued two-forms: O(F)_j = sum_{a<b} sum coef * e_I F_ab e_J ; key (j,a,b,I,J).
"""
from fractions import Fraction as Fr


class GQ:
    __slots__ = ("re", "im")

    def __init__(self, re=0, im=0):
        self.re = Fr(re); self.im = Fr(im)

    def __add__(s, o):
        o = _g(o); return GQ(s.re + o.re, s.im + o.im)
    __radd__ = __add__

    def __sub__(s, o):
        o = _g(o); return GQ(s.re - o.re, s.im - o.im)

    def __rsub__(s, o):
        return _g(o) - s

    def __neg__(s):
        return GQ(-s.re, -s.im)

    def __mul__(s, o):
        o = _g(o); return GQ(s.re * o.re - s.im * o.im, s.re * o.im + s.im * o.re)
    __rmul__ = __mul__

    def inv(s):
        d = s.re * s.re + s.im * s.im
        return GQ(s.re / d, -s.im / d)

    def __truediv__(s, o):
        return s * _g(o).inv()

    def conj(s):
        return GQ(s.re, -s.im)

    def iszero(s):
        return s.re == 0 and s.im == 0

    def __eq__(s, o):
        o = _g(o); return s.re == o.re and s.im == o.im

    def __hash__(s):
        return hash((s.re, s.im))

    def __repr__(s):
        if s.im == 0: return str(s.re)
        if s.re == 0: return "%si" % s.im
        return "(%s%+si)" % (s.re, s.im)


def _g(o):
    return o if isinstance(o, GQ) else GQ(o)


I1 = GQ(0, 1)
ONE = GQ(1)


class Alg:
    def __init__(self, eta):
        self.eta = list(eta); self.n = len(eta)
        self.full = (1 << self.n) - 1
        self._pc = {}

    def sgn(self, I, J):
        s = 1
        # count pairs (i in I, j in J, i > j)
        t = I >> 1
        c = 0
        while t:
            c += bin(t & J).count("1"); t >>= 1
        if c & 1: s = -s
        k = I & J; a = 0
        while k:
            if k & 1: s *= self.eta[a]
            k >>= 1; a += 1
        return s

    def mul(self, X, Y):
        out = {}
        for I, x in X.items():
            for J, y in Y.items():
                K = I ^ J
                v = x * y * self.sgn(I, J)
                if K in out: out[K] = out[K] + v
                else: out[K] = v
        return {k: v for k, v in out.items() if not _g(v).iszero()}

    def mono(self, idx, coef=1):
        """product g_{i1} g_{i2} ... in the given order -> dict"""
        X = {0: GQ(coef)}
        for a in idx:
            X = self.mul(X, {1 << a: ONE})
        return X

    def up(self, a):  # g^a = eta^{aa} g_a
        return {1 << a: GQ(self.eta[a])}

    def Om(self):
        return {self.full: ONE}


def vadd(u, v, c=1):
    c = _g(c)
    for k, x in v.items():
        y = u.get(k)
        y = x * c if y is None else y + x * c
        if y.iszero(): u.pop(k, None)
        else: u[k] = y
    return u


def vscale(v, c):
    c = _g(c)
    return {k: x * c for k, x in v.items() if not (x * c).iszero()}


def op_term(alg, j, a, b, U, W, coef=1, out=None):
    """add coef * U F_ab W to component j (a != b; antisymmetry F_ba = -F_ab handled)"""
    if out is None: out = {}
    if a == b: return out
    s = 1
    if a > b: a, b = b, a; s = -1
    for I, x in U.items():
        for J, y in W.items():
            k = (j, a, b, I, J)
            v = x * y * coef * s
            cur = out.get(k)
            cur = v if cur is None else cur + v
            if _g(cur).iszero(): out.pop(k, None)
            else: out[k] = _g(cur)
    return out


def reduce_set(vecs, keyfilter=None):
    """Gaussian elimination over Q(i). vecs: list of dict. Returns (rank, relations) where relations are
    lists of coefficients c_k with sum c_k vecs[k] = 0 on the filtered keys (basis of the left null space)."""
    piv = {}   # pivot key -> (vec restricted, tag)
    rels = []
    for idx, v in enumerate(vecs):
        w = {k: x for k, x in v.items() if (keyfilter is None or keyfilter(k))}
        tag = {idx: ONE}
        while w:
            k0 = min(w.keys())
            if k0 in piv:
                pv, pt = piv[k0]
                f = w[k0] / pv[k0]
                vadd(w, pv, -f); vadd(tag, pt, -f)
            else:
                piv[k0] = (w, tag)
                break
        else:
            rels.append(tag)
    return len(piv), rels
