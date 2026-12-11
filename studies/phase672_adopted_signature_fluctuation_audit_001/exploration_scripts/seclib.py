"""x668 sector library: exact matrices of one closed sector (side, eps, part k/p, class b) of the reduced ray-gauge operator,
and exact tools (inertia certificate, modular pencils).
Forms (bilinear, G-lowered) of a sector, all exact:
   G                               symmetric (int)
   H   = (2 BN + BNp)/3  (theory I)  or BN (theory II)          symmetric
   A   = BAnu / nuD      (sigma(nu), nu = d log om)             antisymmetric
   AI  = BAI / trD       (sigma(tr))                            antisymmetric
   B   = BB / bD         (sigma(theta^3))                       antisymmetric
   Cs  = BCs / BCsden    (symmetrised C + C_K)                  symmetric
Unitary variables: s~ = s + al_nu/2, sig~ = sig + al_I/2.  Pencil (endomorphism level, forms shown):
   P(s~, sig~, om) = s~ A + sig~ AI + i om B + Cs + x0 (H - c G),      c = 312 - eps 15/(2 rho), rho = x0^2 (L = 1).
Clifford-parity grading: G, H even; A, AI, B, Cs odd. Congruent rational form used for inertia (x0 > 0):
   Khat(rho) = [[M_ee, Cs_eo],[Cs_oe, rho M_oo]],  M = H - c G     (= diag(1,x0) x0^-1 ... congruent to K0 = Cs + x0 M).
"""
import math, pickle
from fractions import Fraction as Fr
import numpy as np

DIR = '/tmp/claude-1000/s/072839315055/scratchpad/x673/'
_cache = {}


def load(side, eps):
    key = (side, eps)
    if key not in _cache:
        _cache[key] = pickle.load(open(DIR + 'ops_%s_eps%d.pkl' % (side, eps), 'rb'))
    return _cache[key]


class Sec:
    def __init__(self, side, eps, s_, theory='I'):
        d = load(side, eps); b = d['blocks'][s_]
        self.side, self.eps, self.s, self.theory = side, eps, s_, theory
        self.name = '%s eps=%+d part %s b=%d' % (side, eps, 'kp'[s_ // 2], s_ % 2)
        self.deg, self.w, self.t3, self.par, self.sg = b['deg'], b['w'], b['t3'], b['par'], b['sg']
        self.n = len(self.deg)
        self.E = np.nonzero(self.par == 0)[0]; self.O = np.nonzero(self.par == 1)[0]
        self.G = b['Gi']
        if theory == 'I': self.Hn = 2 * b['BN'] + b['BNp']; self.Hd = 3
        else: self.Hn = b['BN'].copy(); self.Hd = 1
        self.An = b['BAnu']; self.Ad = d['nuD']
        self.AIn = b['BAI']; self.AId = d['trD']
        self.Bn = b['BB']; self.Bd = d['bD']
        self.Csn = b['BCs']; self.Csd = Fr(d['BCsden'])
        self.al_nu, self.al_I = d['al_nu'], d['al_I']
        self.C13 = b['C13']

    def cval(self, rho):
        return Fr(312) - self.eps * Fr(15, 2) / Fr(rho)

    # ---- integer matrix proportional (positive factor) to Khat(rho), ordering: even indices then odd
    def Khat_int(self, rho, c_override=None):
        rho = Fr(rho); c = self.cval(rho) if c_override is None else Fr(c_override); E, O = self.E, self.O
        # M = Hn/Hd - c G ; common positive factor F: F*M_ee, F*Cs, F*rho*M_oo integers
        F = 1
        for q in (Fr(1, self.Hd), c, rho / self.Hd, rho * c, 1 / self.Csd):
            F = F * q.denominator // math.gcd(F, q.denominator)
        F = Fr(F)
        def mk(ix, mult):
            # mult * (Hn/Hd - c G) * F
            a = F * mult / self.Hd; b_ = F * mult * c
            assert a.denominator == 1 and b_.denominator == 1
            return self.Hn[np.ix_(ix, ix)].astype(object) * int(a) - self.G[np.ix_(ix, ix)].astype(object) * int(b_)
        Mee = mk(E, Fr(1)); Moo = mk(O, rho)
        fc = F / self.Csd; assert fc.denominator == 1
        Ceo = self.Csn[np.ix_(E, O)].astype(object) * int(fc)
        ne, no = len(E), len(O)
        K = np.zeros((ne + no, ne + no), dtype=object)
        K[:ne, :ne] = Mee; K[ne:, ne:] = Moo; K[:ne, ne:] = Ceo; K[ne:, :ne] = Ceo.T
        self.lastF = F
        return K

    def Khat_mu_real(self, rho, mu):
        """real symmetric 2n x 2n embedding of the Hermitian form Khat(rho) + i mu A_I (unitary det-momentum mu), integer.
        inertia = 2 x inertia of the Hermitian form."""
        K = self.Khat_int(rho); F = self.lastF; mu = Fr(mu)
        E, O = self.E, self.O; ne = len(E); n = self.n
        f = F * mu / self.AId
        d = f.denominator
        AI = np.zeros((n, n), dtype=object)
        Aeo = self.AIn[np.ix_(E, O)].astype(object) * int(f * d)
        AI[:ne, ne:] = Aeo; AI[ne:, :ne] = -Aeo.T
        R = np.zeros((2 * n, 2 * n), dtype=object)
        R[:n, :n] = K * d; R[n:, n:] = K * d; R[:n, n:] = -AI; R[n:, :n] = AI
        return R

    # ---- pencil mod p:  s~ A + sig~ AI + iom B + Cs + x0 (H - c G), x0 and i given as residues
    def pencil_modp(self, p, st, sgt, iom, x0, c):
        """all scalars are residues mod p (python ints). returns int64 matrix mod p."""
        inv = lambda v: pow(int(v) % p, p - 2, p)
        M = np.zeros((self.n, self.n), dtype=np.int64)
        def addm(X, f):
            nonlocal M
            f %= p
            if f: M = (M + (X % p) * f) % p
        addm(self.An, st * inv(self.Ad)); addm(self.AIn, sgt * inv(self.AId)); addm(self.Bn, iom * inv(self.Bd))
        addm(self.Csn, self.Csd.denominator * inv(self.Csd.numerator))
        addm(self.Hn, x0 * inv(self.Hd)); addm(self.G, -x0 * c)
        return M


def real_form(S, F0, Bcoef_om, p):
    """real form of the complex pencil F0 + i om B (conjugation by D = diag(1 on index-3-even, i on index-3-odd), bilinear):
    F'_ij = F0_ij (both even), -F0_ij (both odd), -om B_ij (mixed).  det F' = (-1)^(n_odd) det(F0 + i om B).
    F0: int64 matrix mod p of the om-independent part; Bcoef_om: residue of om / Bd."""
    t = S.t3
    sgn = np.where(t[:, None] == t[None, :], np.where(t[:, None] == 0, 1, -1), 0).astype(np.int64)
    mixed = (t[:, None] != t[None, :])
    F = (F0 * sgn) % p
    F = (F - mixed * ((S.Bn % p) * (Bcoef_om % p) % p)) % p
    return F


def frac_mod(q, p):
    q = Fr(q); return (q.numerator % p) * pow(q.denominator % p, p - 2, p) % p


# ---------------- exact inertia certificate
def exact_matmul(Xl, Yl, bits=20):
    """Xl, Yl: limb lists (float64 arrays, exact small integers).  returns the exact product as an object array."""
    res = None
    for a, Xa in enumerate(Xl):
        for b_, Yb in enumerate(Yl):
            Pm = Xa @ Yb
            assert np.abs(Pm).max() < 2.0 ** 53
            term = Pm.astype(np.int64).astype(object) << (bits * (a + b_)) if (a + b_) else Pm.astype(np.int64).astype(object)
            res = term if res is None else res + term
    return res


def to_limbs(X, bits=20):
    """exact limb decomposition of an integer (object) array; returns list of float64 arrays (last one signed)."""
    X = np.array(X, dtype=object)
    mx = max(abs(int(X.max())), abs(int(X.min())), 1)
    nl = (mx.bit_length() + 1) // bits + 1
    mask = (1 << bits) - 1
    out = []; cur = X
    for i in range(nl - 1):
        out.append(np.array(cur & mask, dtype=np.float64)); cur = cur >> bits
    top = np.array(cur, dtype=np.float64)
    assert np.abs(top).max() < 2.0 ** bits + 1
    out.append(top)
    return out


def inertia_cert(K, tbits=40, want_T=False):
    """EXACT inertia of the symmetric integer matrix K (object or int array), when K is non-singular:
    float eigenvectors -> integer matrix T (columns individually scaled by powers of two) -> exact Z = T^t K T ->
    scaled strict diagonal dominance  |Z_ii| x_i > sum_{j != i} |Z_ij| x_j  (x_i = 2^-s_i), checked in integers.
    Then T is non-singular and inertia(K) = signs of diag(Z) (Sylvester + Gershgorin applied to X^-1 Z X).
    returns (pos, neg, ok, margin) ; ok False means: no certificate (K may be singular or ill-conditioned)."""
    K = np.array(K, dtype=object); n = K.shape[0]
    Kf = K.astype(np.float64)
    dg = np.abs(np.diag(Kf)); dg[dg == 0] = 1.0
    e = -np.round(np.log2(np.sqrt(dg))).astype(int)
    dsc = np.ldexp(1.0, e)
    Kp = Kf * dsc[:, None] * dsc[None, :]
    lam, U = np.linalg.eigh((Kp + Kp.T) / 2)
    if np.abs(lam).min() == 0: return 0, 0, False, 0.0
    Tf = (dsc[:, None] * U) / np.sqrt(np.abs(lam))[None, :]
    cm = np.abs(Tf).max(axis=0)
    s = (tbits - np.ceil(np.log2(cm))).astype(int)
    Ti = np.rint(np.ldexp(Tf, s[None, :] * np.ones((n, 1), dtype=int)))
    Tobj = np.array([[int(v) for v in row] for row in Ti], dtype=object)
    Kl = to_limbs(K); Tl = to_limbs(Tobj)
    Y = exact_matmul(Kl, Tl)
    Yl = to_limbs(Y)
    Tlt = [t.T.copy() for t in Tl]
    Z = exact_matmul(Tlt, Yl)
    S = int(s.max())
    sh = np.array([S - int(v) for v in s], dtype=object)
    W = np.abs(Z)
    for j in range(n):
        if sh[j]: W[:, j] = W[:, j] << int(sh[j])
    dW = np.array([W[i, i] for i in range(n)], dtype=object)
    off = W.sum(axis=1) - dW
    ok = bool(all(dW[i] > off[i] for i in range(n)))
    margin = min(float(Fr(int(dW[i] - off[i]), int(dW[i]))) if dW[i] != 0 else -1.0 for i in range(n))
    pos = sum(1 for i in range(n) if Z[i, i] > 0); neg = sum(1 for i in range(n) if Z[i, i] < 0)
    if want_T: return pos, neg, ok, margin, Tobj, Z
    return pos, neg, ok, margin


# ---------------- small exact helpers copied from x667/s4lib.py
def det_frac(M):
    nn = len(M); D = Fr(1); A = []
    for row in M:
        l = 1
        for x in row: l = l * Fr(x).denominator // math.gcd(l, Fr(x).denominator)
        A.append([int(Fr(x) * l) for x in row]); D *= l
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
