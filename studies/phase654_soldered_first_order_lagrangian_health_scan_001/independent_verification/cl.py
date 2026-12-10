"""Independent verifier library: Clifford algebra Cl(eta) with Gaussian-rational coefficients,
algebra-valued forms on R^4, operator family (4D analogue), pairing."""
from fractions import Fraction as Fr
import itertools

N = 4

class Alg:
    def __init__(self, s=1):
        self.s = s
        self.eta = [s, -s, -s, -s]
        self.nb = 1 << N
        # multiplication table of blades
        self.tab = {}
        for a in range(self.nb):
            for b in range(self.nb):
                self.tab[(a, b)] = self._bm(a, b)
        self.grade = [bin(m).count('1') for m in range(self.nb)]

    def _bm(self, a, b):
        # sign from reordering: count pairs (i in a, j in b) with i>j
        sgn = 1
        for i in range(N):
            if a >> i & 1:
                # number of bits of b below i
                cnt = bin(b & ((1 << i) - 1)).count('1')
                if cnt & 1:
                    sgn = -sgn
        common = a & b
        for i in range(N):
            if common >> i & 1:
                sgn *= self.eta[i]
        return sgn, a ^ b

    # elements: dict mask -> complex pair (re, im) of Fractions
    def mul(self, X, Y):
        out = {}
        for a, (xr, xi) in X.items():
            for b, (yr, yi) in Y.items():
                sg, m = self.tab[(a, b)]
                r = (xr * yr - xi * yi) * sg
                i = (xr * yi + xi * yr) * sg
                if m in out:
                    o = out[m]
                    out[m] = (o[0] + r, o[1] + i)
                else:
                    out[m] = (r, i)
        return clean(out)

    def gam(self, a):
        return {1 << a: (Fr(1), Fr(0))}

    def gamup(self, a):
        return {1 << a: (Fr(self.eta[a]), Fr(0))}

    def blade(self, idx):
        """antisymmetrised product gamma_{i j k...} (zero if repeated)."""
        if len(set(idx)) < len(idx):
            return {}
        X = {0: (Fr(1), Fr(0))}
        for i in idx:
            X = self.mul(X, self.gam(i))
        return X

    def tr(self, X):
        """normalised trace (Tr/4): scalar part, complex pair"""
        return X.get(0, (Fr(0), Fr(0)))

    def pr(self, X, Y):
        """pairing -Re Tr(XY)/4"""
        return -self.tr(self.mul(X, Y))[0]

    def phase(self, g):
        return (Fr(1), Fr(0)) if g % 4 in (1, 2) else (Fr(0), Fr(1))

    def f(self, m):
        return {m: self.phase(self.grade[m])}

    def omega(self):
        """Omega analogue with Omega^2=+1 : i*gamma_0123 if gamma5^2=-1"""
        g5 = self.blade([0, 1, 2, 3])
        sq = self.mul(g5, g5)[0][0]
        if sq == 1:
            return g5
        return scal(g5, (Fr(0), Fr(1)))

def clean(X):
    return {m: c for m, c in X.items() if c[0] != 0 or c[1] != 0}

def add(X, Y, cy=(Fr(1), Fr(0))):
    out = dict(X)
    for m, (yr, yi) in Y.items():
        r = yr * cy[0] - yi * cy[1]
        i = yr * cy[1] + yi * cy[0]
        if m in out:
            o = out[m]
            out[m] = (o[0] + r, o[1] + i)
        else:
            out[m] = (r, i)
    return clean(out)

def scal(X, c):
    if not isinstance(c, tuple):
        c = (Fr(c), Fr(0))
    return clean({m: (xr * c[0] - xi * c[1], xr * c[1] + xi * c[0]) for m, (xr, xi) in X.items()})

I_ = (Fr(0), Fr(1))

def brC(A, X, Y):
    return add(A.mul(X, Y), A.mul(Y, X), (Fr(-1), Fr(0)))

def brA(A, X, Y):
    return scal(add(A.mul(X, Y), A.mul(Y, X)), I_)

# ---------- forms ----------
# one-form: list of 4 elements. two-form: 4x4 list antisymmetric (components F_ab).

def up2(A, F):
    return [[scal(F[a][b], A.eta[a] * A.eta[b]) for b in range(N)] for a in range(N)]

def wedge_dx(mu, T):
    """(dx^mu ^ T)_{ab} = delta_mu,a T_b - delta_mu,b T_a"""
    F = [[{} for _ in range(N)] for _ in range(N)]
    for b in range(N):
        if b != mu:
            F[mu][b] = add(F[mu][b], T[b])
            F[b][mu] = add(F[b][mu], T[b], (Fr(-1), Fr(0)))
    return F

def bracket11(A, S, T):
    """[S,T] for algebra-valued one-forms: [S,T]_{ab} = [S_a,T_b] - [S_b,T_a]"""
    return [[add(brC(A, S[a], T[b]), brC(A, S[b], T[a]), (Fr(-1), Fr(0))) for b in range(N)] for a in range(N)]

# ---------- operators ----------
def op_E3(A, F, kind='A', P=None):
    """E3A / E3C direct: O(F)_j = bracket_kind(i gamma_jab, F^ab) summed over all a,b, times 1/4 (my calibration)."""
    Fu = up2(A, F)
    out = []
    br = brA if kind == 'A' else brC
    for j in range(N):
        acc = {}
        for a in range(N):
            for b in range(N):
                if a == b or a == j or b == j or not Fu[a][b]:
                    continue
                g3 = scal(A.blade([j, a, b]), I_)
                if P is not None:
                    g3 = A.mul(P, g3)
                acc = add(acc, br(A, g3, Fu[a][b]))
        out.append(scal(acc, Fr(1, 4)))
    return out

def op_first(A, F, P, kind):
    """first[P G; kind](F)_j = bracket(P gamma_b, F_j^b)"""
    br = brA if kind == 'A' else brC
    out = []
    for j in range(N):
        acc = {}
        for b in range(N):
            if F[j][b]:
                acc = add(acc, br(A, A.mul(P, A.gamup(b)), F[j][b]))
        out.append(acc)
    return out

def op_second(A, F, P, k2, Q, k3):
    """second[P G,k2; Q Gamma2,k3](F)_j = bracket_k2(P gamma_j, sum_{a<b} bracket_k3(Q gamma_a gamma_b, F^ab))"""
    br2 = brA if k2 == 'A' else brC
    br3 = brA if k3 == 'A' else brC
    Fu = up2(A, F)
    s = {}
    for a in range(N):
        for b in range(a + 1, N):
            if Fu[a][b]:
                s = add(s, br3(A, A.mul(Q, A.blade([a, b])), Fu[a][b]))
    return [br2(A, A.mul(P, A.gam(j)), s) for j in range(N)]

def g1(A, S, T):
    """pairing of algebra-valued one-forms: eta^{jj} * (-Re Tr/4)"""
    tot = Fr(0)
    for j in range(N):
        if S[j] and T[j]:
            tot += A.eta[j] * A.pr(S[j], T[j])
    return tot

def one_form_basis(A, grades):
    """list of (j, mask) and corresponding one-forms dx^j (x) f_mask"""
    labels = [(j, m) for m in range(A.nb) if A.grade[m] in grades for j in range(N)]
    forms = []
    for (j, m) in labels:
        T = [{} for _ in range(N)]
        T[j] = A.f(m)
        forms.append(T)
    return labels, forms

def riem_lin(A, hs, xi):
    """Fourier symbol (d -> i xi) of linearised Riemann, for symmetric h: R_{mnrs} = -1/2 (xi_n xi_r h_ms + xi_m xi_s h_nr - xi_m xi_r h_ns - xi_n xi_s h_mr)
    returns algebra-valued two-form F_{mn} = 1/4 R_{mn cd} gamma^c gamma^d"""
    F = [[{} for _ in range(N)] for _ in range(N)]
    for m in range(N):
        for n in range(N):
            if m == n:
                continue
            acc = {}
            for c in range(N):
                for d in range(N):
                    if c == d:
                        continue
                    R = -Fr(1, 2) * (xi[n] * xi[c] * hs[m][d] + xi[m] * xi[d] * hs[n][c] - xi[m] * xi[c] * hs[n][d] - xi[n] * xi[d] * hs[m][c])
                    if R != 0:
                        acc = add(acc, scal(A.mul(A.gamup(c), A.gamup(d)), R * Fr(1, 4)))
            F[m][n] = acc
    return F

def is_real(X):
    return all(c[1] == 0 for c in X.values())

def coords(A, T, labels):
    """real coordinates of a one-form in the f-basis (asserts reality)"""
    out = []
    for (j, m) in labels:
        c = T[j].get(m, (Fr(0), Fr(0)))
        ph = A.phase(A.grade[m])
        # c = x * ph  -> x = c / ph
        if ph[1] == 0:
            x = c
        else:
            x = (c[1], -c[0])
        assert x[1] == 0, ('non-real coefficient', j, m, c)
        out.append(x[0])
    return out
