"""x667 S4 shared code: exact characteristic polynomials of the homogeneous-sector pencils."""
import math, pickle
from fractions import Fraction as Fr
import numpy as np, sympy as sy

zs = sy.Symbol('z')


def det_frac(M):
    nn = len(M); D = Fr(1); A = []
    for row in M:
        l = 1
        for x in row: l = l * x.denominator // math.gcd(l, x.denominator)
        A.append([int(x * l) for x in row]); D *= l
    sign = 1; prev = 1
    for k in range(nn - 1):
        if A[k][k] == 0:
            sw = next((i for i in range(k + 1, nn) if A[i][k] != 0), None)
            if sw is None: return Fr(0)
            A[k], A[sw] = A[sw], A[k]; sign = -sign
        pk = A[k][k]; Ak = A[k]
        for i in range(k + 1, nn):
            Ai = A[i]; aik = Ai[k]
            if aik == 0:
                for j in range(k + 1, nn): Ai[j] = (Ai[j] * pk) // prev
            else:
                for j in range(k + 1, nn): Ai[j] = (Ai[j] * pk - aik * Ak[j]) // prev
            Ai[k] = 0
        prev = pk
    return Fr(sign * A[nn - 1][nn - 1]) / D


def newton_interp(xs, ys):
    m = len(xs); c = list(ys)
    for j in range(1, m):
        for i in range(m - 1, j - 1, -1):
            c[i] = (c[i] - c[i - 1]) / (xs[i] - xs[i - j])
    poly = [Fr(0)]
    for i in range(m - 1, -1, -1):
        new = [Fr(0)] * (len(poly) + 1)
        for k_, v in enumerate(poly):
            new[k_ + 1] += v; new[k_] -= v * xs[i]
        new[0] += c[i]; poly = new
    while len(poly) > 1 and poly[-1] == 0: poly.pop()
    return poly


class Sector:
    def __init__(self, eps, theory='I'):
        d = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x667/s4_ops_eps%d.pkl' % eps, 'rb'))
        self.eps = eps; self.theory = theory
        self.Gi, self.BN, self.BNp, self.BA, self.BCs = d['Gi'], d['BN'], d['BNp'], d['BA'], d['BCs']
        self.alpha, self.gI, self.deg, self.cls = d['alpha'], d['gI'], d['deg'], d['cls']
        self.C23 = d['C23']; self.mus23 = d['mus23']
        self.n = len(self.deg)
        self.BH = (2 * self.BN + self.BNp) * Fr(1, 3) if theory == 'I' else self.BN * Fr(1)
        self.kp = np.array([0 if dd % 4 in (1, 2) else 1 for dd in self.deg]); self.par = self.deg % 2
        self.lab = [(int(self.cls[i]), int(self.kp[i])) for i in range(self.n)]
        self.blocks = {}
        for i in range(self.n): self.blocks.setdefault(self.lab[i], []).append(i)

    def cval(self, rho):
        return Fr(312) - self.eps * Fr(15, 2) / rho

    def matrix(self, idx, rho, cval, sv, exact=True):
        """rational matrix of the rescaled pencil [[M_ee, K_eo],[K_oe, rho M_oo]] at s~ = sv; order: even then odd"""
        par = self.par; E = [i for i in idx if par[i] == 0]; O = [i for i in idx if par[i] == 1]
        ne = len(E); nn = len(idx); BH, Gi, BA, BCs = self.BH, self.Gi, self.BA, self.BCs
        M = [[Fr(0)] * nn for _ in range(nn)]
        for a, i in enumerate(E):
            for b, j in enumerate(E): M[a][b] = Fr(BH[i, j] - cval * Gi[i, j])
        for a, i in enumerate(O):
            for b, j in enumerate(O): M[ne + a][ne + b] = Fr(rho * (BH[i, j] - cval * Gi[i, j]))
        for a, i in enumerate(E):
            for b, j in enumerate(O):
                M[a][ne + b] = Fr(sv * BA[i, j] + (BCs[i, j] if exact else 0))
                M[ne + b][a] = Fr(sv * BA[j, i] + (BCs[j, i] if exact else 0))
        return M, ne

    def charpoly(self, idx, rho, cval, exact=True):
        par = self.par; ne = sum(1 for i in idx if par[i] == 0); nn = len(idx)
        dmax = min(ne, nn - ne) + 2
        xs = []; ys = []
        for sv in range(0, dmax + 1):
            M, _ = self.matrix(idx, rho, cval, sv, exact)
            xs.append(Fr(sv * sv)); ys.append(det_frac(M))
        co = newton_interp(xs, ys)
        return sy.Poly(sum(sy.Rational(c_.numerator, c_.denominator) * zs ** k_ for k_, c_ in enumerate(co)), zs)


def root_counts(Q):
    """exact counts (with multiplicity) of roots of Q(z): (negative real, positive real, zero, non-real), max multiplicity, list of factors"""
    if Q.is_zero: return None
    fl = sy.factor_list(Q.as_expr(), zs)
    neg = pos = zero = cplx = 0; maxm = 1; facs = []
    for fac, mult in fl[1]:
        pf = sy.Poly(fac, zs); maxm = max(maxm, mult)
        z0 = 1 if pf.eval(0) == 0 else 0
        nneg = pf.count_roots(-sy.oo, 0) - z0; npos = pf.count_roots(0, sy.oo) - z0
        nc = pf.degree() - nneg - npos - z0
        neg += mult * nneg; pos += mult * npos; zero += mult * z0; cplx += mult * nc
        facs.append((pf, mult, nneg, npos, nc))
    return dict(deg=Q.degree(), neg=neg, pos=pos, zero=zero, cplx=cplx, maxmult=maxm, facs=facs)


def complex_roots(pf):
    import mpmath
    mpmath.mp.dps = 60
    try:
        allr = mpmath.polyroots([mpmath.mpf(int(c_.p)) / mpmath.mpf(int(c_.q)) for c_ in pf.all_coeffs()], maxsteps=4000, extraprec=2000)
        return [complex(r) for r in allr if abs(r.imag) > mpmath.mpf(10) ** (-30) * (1 + abs(r.real))]
    except Exception:
        return None
