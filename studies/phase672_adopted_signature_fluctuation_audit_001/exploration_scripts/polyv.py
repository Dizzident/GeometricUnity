"""x668: exact vector-valued polynomial functions of the frame momentum p = kA (and optionally of the frame components of a
polarisation vector e = A^-1 eps), with Gaussian-rational coefficients, and the left-invariant first-order operators
acting on them.  A function is a PV: {exponent tuple: int64 array of shape (2, dim)} (real, imaginary) with ONE global
positive denominator.  Variables: p_0..p_3 (exponents 0..3) and e^0..e^3 (exponents 4..7).
   e_m^L  -> i p_m
   S^L    -> (pS)_a d/dp_a - (S e)^a d/de^a          (S a 4x4 matrix of gl(4); p row vector, e column vector)
   nabla_m = e_m^L + rho(Lambda(e_m)),   nabla_S = S^L   (Lambda(S) = 0)
"""
import math
from fractions import Fraction as Fr
import numpy as np

NV = 8


class PV:
    def __init__(self, dim, data=None, den=1):
        self.dim = dim; self.data = data if data is not None else {}; self.den = int(den)

    def copy(self):
        return PV(self.dim, {k: v.copy() for k, v in self.data.items()}, self.den)

    def clean(self):
        self.data = {k: v for k, v in self.data.items() if v.any()}
        return self

    def is_zero(self):
        return not any(v.any() for v in self.data.values())

    def scale_int(self, f):
        return PV(self.dim, {k: v * int(f) for k, v in self.data.items()}, self.den)

    def scale(self, q):
        q = Fr(q)
        return PV(self.dim, {k: v * q.numerator for k, v in self.data.items()}, self.den * q.denominator)

    def add(self, other, sign=1):
        l = self.den * other.den // math.gcd(self.den, other.den)
        fa = l // self.den; fb = sign * (l // other.den)
        out = {k: v * fa for k, v in self.data.items()}
        for k, v in other.data.items():
            if k in out: out[k] = out[k] + v * fb
            else: out[k] = v * fb
        return PV(self.dim, out, l).clean()

    def mul_i(self):
        return PV(self.dim, {k: np.stack([-v[1], v[0]]) for k, v in self.data.items()}, self.den)

    def mul_var(self, j):
        out = {}
        for k, v in self.data.items():
            kk = list(k); kk[j] += 1; out[tuple(kk)] = v
        return PV(self.dim, out, self.den)

    def apply(self, M, D=1, dim_out=None):
        """sparse integer matrix M / D"""
        out = {k: np.stack([M @ v[0], M @ v[1]]) for k, v in self.data.items()}
        return PV(dim_out if dim_out is not None else M.shape[0], out, self.den * int(D)).clean()

    def deriv_S(self, S):
        """(pS)_a d/dp_a - (S e)^a d/de^a  for a 4x4 rational matrix S (S[a][b] = S^a_b)."""
        D = 1
        for r in S:
            for x in r: D = D * Fr(x).denominator // math.gcd(D, Fr(x).denominator)
        Si = [[int(Fr(x) * D) for x in r] for r in S]
        out = {}
        def acc(k, arr):
            if k in out: out[k] = out[k] + arr
            else: out[k] = arr
        for k, v in self.data.items():
            for a in range(4):
                if k[a] > 0:            # d/dp_a
                    for b in range(4):  # (pS)_a = p_b S^b_a
                        if Si[b][a] != 0:
                            kk = list(k); kk[a] -= 1; kk[b] += 1
                            acc(tuple(kk), v * (Si[b][a] * k[a]))
                if k[4 + a] > 0:        # d/de^a, coefficient -(S e)^a = -S^a_b e^b
                    for b in range(4):
                        if Si[a][b] != 0:
                            kk = list(k); kk[4 + a] -= 1; kk[4 + b] += 1
                            acc(tuple(kk), v * (-Si[a][b] * k[4 + a]))
        return PV(self.dim, out, self.den * D).clean()

    def equals(self, other):
        return self.add(other, -1).is_zero()

    def restrict_ray(self):
        """set p_0 = p_1 = p_2 = 0 (and require no e-dependence): returns {power of p_3: (array, den)}"""
        out = {}
        for k, v in self.data.items():
            assert all(x == 0 for x in k[4:])
            if k[0] == k[1] == k[2] == 0: out[k[3]] = v
        return out, self.den


def const(dim, arr_re, key=None, den=1):
    key = key if key is not None else (0,) * NV
    return PV(dim, {key: np.stack([np.array(arr_re, dtype=np.int64), np.zeros(dim, dtype=np.int64)])}, den)


class Calc:
    """operators for a geometry/eps: needs build.Ops with all S_tilde."""
    def __init__(self, O):
        import geo
        from cl import NM, DIM
        self.O = O; self.G = O.G; self.g = O.g; self.NM = NM; self.DIM = DIM
        self.lamV = O.Lam                                                  # rho(Lambda_m) on V
        self.lamC = []
        for m in range(4):
            Ai, D = geo.int_scaled(self.G.Lam[m]); self.lamC.append((geo.cl_rho_sparse(Ai), D))
        self.S4 = [[[self.G.B5[a][i][j] for j in range(4)] for i in range(4)] for a in range(20)]   # 4x4 blocks of the scaled basis
        self.lcm_g = 1
        for v in self.g: self.lcm_g = self.lcm_g * abs(v) // math.gcd(self.lcm_g, abs(v))

    def nabla(self, A, F, kind):
        """nabla_{e'_A} F ; kind 'V' or 'C' (Clifford-valued)"""
        if A < 4:
            M, D = (self.lamV if kind == 'V' else self.lamC)[A]
            return F.mul_var(A).mul_i().add(F.apply(M, D))
        return F.deriv_S(self.S4[A])

    def dB(self, eps0):
        """Clifford-valued PV -> V-valued PV (UPPER components  t^A = g^AA nabla_A eps0)."""
        NM, DIM = self.NM, self.DIM
        acc = PV(DIM)
        for A in range(14):
            na = self.nabla(A, eps0, 'C')
            f = self.lcm_g // self.g[A]
            emb = {}
            for k, v in na.data.items():
                arr = np.zeros((2, DIM), dtype=np.int64); arr[:, A * NM:(A + 1) * NM] = v * f
                emb[k] = arr
            acc = acc.add(PV(DIM, emb, na.den * self.lcm_g))
        return acc

    def sigma_nabla(self, t):
        """sum_A sigma(theta^A) nabla_A t : V-valued (upper comps) -> LOWER components."""
        acc = PV(self.DIM)
        for A in range(14):
            na = self.nabla(A, t, 'V')
            f = self.lcm_g // self.g[A]
            acc = acc.add(na.apply(self.O.St[A] * f, self.lcm_g))
        return acc

    def E3A_curv(self, eps0):
        """sum_{a<b} sigma(theta^a)(theta^b (x) rho(R(e_a,e_b)) eps0)  : LOWER components."""
        import geo
        NM, DIM = self.NM, self.DIM
        acc = PV(DIM)
        for a in range(14):
            for b in range(a + 1, 14):
                R = self.G.Rmat(a, b)
                if all(x == 0 for r in R for x in r): continue
                Ri, D = geo.int_scaled(R)
                w = eps0.apply(geo.cl_rho_sparse(Ri), D)
                if w.is_zero(): continue
                # theta^a ^ (theta^b (x) w) - theta^b ^ (theta^a (x) w)  : E3A of the 2-form with component w_ab (a<b)
                for (x, y, sg) in ((a, b, 1),):
                    emb = {}
                    for k, v in w.data.items():
                        arr = np.zeros((2, DIM), dtype=np.int64); arr[:, y * NM:(y + 1) * NM] = v * (self.lcm_g // self.g[y])
                        emb[k] = arr
                    tv = PV(DIM, emb, w.den * self.lcm_g)
                    acc = acc.add(tv.apply(self.O.St[x] * (self.lcm_g // self.g[x]), self.lcm_g), sg)
        return acc
