# x670 - exact Grassmann algebra truncated at degree 2, and supermatrices over it.
# Elements: (c0, c1, c2) with c0 Fraction, c1 {i: Fraction}, c2 {(i,j): Fraction, i<j}.
# Generators carry a weight (+1 unbarred ~ exp(u.x), -1 barred ~ exp(-u.x)) used by the
# momentum model C5: d_a acts on a monomial by u_a * (sum of weights).
from fractions import Fraction as Fr

ZERO = Fr(0)
# statistics switch for variant V2 only: [True] makes the degree-one generators COMMUTE.
COMMUTING = [False]


class Reg:
    """Registry of Grassmann generators."""

    def __init__(self):
        self.names = []
        self.weights = []
        self.index = {}

    def new(self, name, weight):
        i = len(self.names)
        self.names.append(name)
        self.weights.append(weight)
        self.index[name] = i
        return i


class GE:
    __slots__ = ("c0", "c1", "c2")

    def __init__(self, c0=ZERO, c1=None, c2=None):
        self.c0 = c0
        self.c1 = c1 if c1 is not None else {}
        self.c2 = c2 if c2 is not None else {}

    @staticmethod
    def num(x):
        return GE(Fr(x))

    @staticmethod
    def gen(i, coeff=1):
        return GE(ZERO, {i: Fr(coeff)})

    def is_zero(self):
        return self.c0 == 0 and not self.c1 and not self.c2

    def copy(self):
        return GE(self.c0, dict(self.c1), dict(self.c2))

    def __add__(self, o):
        r = self.copy()
        r.c0 += o.c0
        for k, v in o.c1.items():
            w = r.c1.get(k, ZERO) + v
            if w == 0:
                r.c1.pop(k, None)
            else:
                r.c1[k] = w
        for k, v in o.c2.items():
            w = r.c2.get(k, ZERO) + v
            if w == 0:
                r.c2.pop(k, None)
            else:
                r.c2[k] = w
        return r

    def __neg__(self):
        return GE(-self.c0, {k: -v for k, v in self.c1.items()}, {k: -v for k, v in self.c2.items()})

    def __sub__(self, o):
        return self + (-o)

    def scale(self, s):
        s = Fr(s)
        if s == 0:
            return GE()
        return GE(self.c0 * s, {k: v * s for k, v in self.c1.items()}, {k: v * s for k, v in self.c2.items()})

    def __mul__(self, o):
        # ordered product, truncated at degree 2
        r = GE(self.c0 * o.c0)
        if self.c0 != 0:
            for k, v in o.c1.items():
                r.c1[k] = self.c0 * v
            for k, v in o.c2.items():
                r.c2[k] = self.c0 * v
        if o.c0 != 0:
            for k, v in self.c1.items():
                w = r.c1.get(k, ZERO) + v * o.c0
                if w == 0:
                    r.c1.pop(k, None)
                else:
                    r.c1[k] = w
            for k, v in self.c2.items():
                w = r.c2.get(k, ZERO) + v * o.c0
                if w == 0:
                    r.c2.pop(k, None)
                else:
                    r.c2[k] = w
        if self.c1 and o.c1:
            comm = COMMUTING[0]
            for i, a in self.c1.items():
                for j, b in o.c1.items():
                    if i == j:
                        if not comm:
                            continue
                        key, val = (i, i), a * b
                    elif i < j:
                        key, val = (i, j), a * b
                    else:
                        key, val = (j, i), (a * b if comm else -a * b)
                    w = r.c2.get(key, ZERO) + val
                    if w == 0:
                        r.c2.pop(key, None)
                    else:
                        r.c2[key] = w
        return r

    def deriv(self, ua, weights):
        """momentum-model derivative: multiply each monomial by ua * (sum of weights)."""
        r = GE()
        for k, v in self.c1.items():
            w = weights[k] * ua
            if w != 0:
                r.c1[k] = v * w
        for (i, j), v in self.c2.items():
            w = (weights[i] + weights[j]) * ua
            if w != 0:
                r.c2[(i, j)] = v * w
        return r

    def __eq__(self, o):
        return (self - o).is_zero()


class SM:
    """Square matrix over the truncated Grassmann algebra (used for (N|1) supermatrices)."""

    def __init__(self, d, rows=None):
        self.d = d
        self.a = rows if rows is not None else [[GE() for _ in range(d)] for _ in range(d)]

    @staticmethod
    def from_numbers(M):
        d = len(M)
        return SM(d, [[GE(Fr(M[i][j])) for j in range(d)] for i in range(d)])

    def copy(self):
        return SM(self.d, [[x.copy() for x in row] for row in self.a])

    def __add__(self, o):
        return SM(self.d, [[self.a[i][j] + o.a[i][j] for j in range(self.d)] for i in range(self.d)])

    def __sub__(self, o):
        return SM(self.d, [[self.a[i][j] - o.a[i][j] for j in range(self.d)] for i in range(self.d)])

    def scale(self, s):
        return SM(self.d, [[x.scale(s) for x in row] for row in self.a])

    def __matmul__(self, o):
        d = self.d
        # precompute non-zero entries for speed
        res = [[GE() for _ in range(d)] for _ in range(d)]
        ocols = [[(k, o.a[k][j]) for k in range(d) if not o.a[k][j].is_zero()] for j in range(d)]
        for i in range(d):
            row = [(k, self.a[i][k]) for k in range(d) if not self.a[i][k].is_zero()]
            if not row:
                continue
            rd = dict(row)
            for j in range(d):
                acc = None
                for k, y in ocols[j]:
                    x = rd.get(k)
                    if x is None:
                        continue
                    t = x * y
                    acc = t if acc is None else acc + t
                if acc is not None:
                    res[i][j] = acc
        return SM(d, res)

    def comm(self, o):
        return (self @ o) - (o @ self)

    def acomm(self, o):
        return (self @ o) + (o @ self)

    def deriv(self, ua, weights):
        return SM(self.d, [[x.deriv(ua, weights) for x in row] for row in self.a])

    def tr_block(self, lo, hi):
        acc = GE()
        for i in range(lo, hi):
            acc = acc + self.a[i][i]
        return acc

    def is_zero(self):
        return all(x.is_zero() for row in self.a for x in row)


def strace(X, N):
    """supertrace for (N|1): tr of the upper-left N block minus the last diagonal entry."""
    return X.tr_block(0, N) - X.a[N][N]


def trace(X):
    return X.tr_block(0, X.d)
