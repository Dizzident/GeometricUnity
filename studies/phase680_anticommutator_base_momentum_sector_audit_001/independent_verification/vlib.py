"""VERIFIER shared helpers: load forms, assemble for member r, exact kernels, modular ranks, exact inertia (own method)."""
import math, pickle, sys
from fractions import Fraction as Fr
import numpy as np
import geo
from geo import P1, P2
W = '/tmp/claude-1000/s/072839315055/scratchpad/chk/680/'
SECN = ['(k,0)', '(k,1)', '(p,0)', '(p,1)']

def load(side):
    d = pickle.load(open(W + 'ops_%s.pkl' % side, 'rb'))
    deg = d['deg']; w = d['w']
    kp = np.array([0 if x % 4 in (1, 2) else 1 for x in deg]); bb = ((w & 7) == 7).astype(int)
    d['sec'] = kp * 2 + bb; d['t3'] = (w >> 3) & 1; d['par'] = deg % 2
    return d

def rT_of(side, r):
    """coefficient of Top/48 of this frame for the member r (reference Omega = side-S top monomial; transported to -Top on side T)."""
    return Fr(r) if side == 'S' else -Fr(r)

def member(d, name, r, side):
    """integer object matrix M and positive integer den with form = M/den, for member r."""
    rT = rT_of(side, r)
    p0, p1 = d[0], d[1]
    dn = {'A': 'dA', 'AI': 'dAI', 'B': 'dB', 'C': 'dC', 'CK': 'dCK'}[name]
    d0 = p0[dn]; d1 = p1[dn] * d['rt']
    den = d0 * d1 // math.gcd(d0, d1) * rT.denominator
    M = p0[name].astype(object) * (den // d0) + p1[name].astype(object) * int(rT * den / d1)
    assert Fr(int(rT * den / d1)) == rT * den / d1
    return M, den

def reduce_content(M):
    g_ = 0
    for x in M.ravel():
        if x: g_ = math.gcd(g_, int(x))
        if g_ == 1: break
    return g_

def to_mod(M, p):
    return np.array(M % p, dtype=np.int64)

def rank_obj(M, p=P1):
    if M.size == 0: return 0
    return geo.rank_modp(to_mod(np.array(M, dtype=object), p), p)

PR = P1 * P2
def crt2(a1, a2):
    inv = pow(P1, P2 - 2, P2)
    return (a1 + P1 * (((a2 - a1) * inv) % P2)) % PR
def ratrec_big(a, m):
    a %= m
    if a == 0: return Fr(0)
    Bd = math.isqrt(m // 2); r0, r1 = m, a; s0, s1 = 0, 1
    while r1 > Bd:
        q = r0 // r1; r0, r1 = r1, r0 - q * r1; s0, s1 = s1, s0 - q * s1
    if s1 == 0 or abs(s1) > Bd: return None
    if s1 < 0: r1, s1 = -r1, -s1
    if math.gcd(r1, s1) != 1: return None
    return Fr(r1, s1)

def exact_kernel(M):
    """integer kernel basis (columns) of the integer object matrix M, verified exactly; None if reconstruction fails."""
    Mo = np.array(M, dtype=object)
    b1, piv1 = geo.nullspace_modp(to_mod(Mo, P1), P1); b2, piv2 = geo.nullspace_modp(to_mod(Mo, P2), P2)
    if piv1 != piv2 or b1.shape != b2.shape: return None
    vecs = []
    for v1, v2 in zip(b1, b2):
        fr = []
        for x1, x2 in zip(v1, v2):
            q = ratrec_big(crt2(int(x1), int(x2)), PR)
            if q is None: return None
            fr.append(q)
        dd = 1
        for z in fr: dd = dd * z.denominator // math.gcd(dd, z.denominator)
        vi = np.array([int(z * dd) for z in fr], dtype=object)
        if any(x != 0 for x in Mo.dot(vi)): return None
        vecs.append(vi)
    Z = np.array(vecs, dtype=object).T if vecs else np.zeros((Mo.shape[1], 0), dtype=object)
    return Z, len(piv1)

# ---------------- OWN exact inertia: Jacobi rule on leading principal minors, minors computed multimodularly.
def primes_below(start, count):
    import sympy
    ps = []; p = start
    while len(ps) < count:
        p = sympy.prevprime(p); ps.append(p)
    return ps

def minors_modp(K, p):
    """leading principal minors mod p of int64 residue matrix (no pivoting). returns array of n minors or None if a zero pivot."""
    A = K.copy(); n = A.shape[0]; out = np.empty(n, dtype=np.int64); det = 1
    for c in range(n):
        piv = int(A[c, c])
        if piv == 0: return None
        det = det * piv % p; out[c] = det
        if c + 1 < n:
            inv = pow(piv, p - 2, p)
            f = (A[c + 1:, c] * inv) % p
            nz = np.nonzero(f)[0]
            if len(nz):
                A[c + 1 + nz, c + 1:] = (A[c + 1 + nz, c + 1:] - (f[nz][:, None] * A[c, c + 1:][None, :]) % p) % p
    return out

def inertia_jacobi(K, log=None, seed=1):
    """EXACT inertia (pos, neg) of a nonsingular symmetric integer matrix K (object array) by Jacobi's rule:
    after a random symmetric permutation, all leading principal minors d_1..d_n are computed exactly (CRT over enough
    31-bit primes to exceed twice the Hadamard bound); if none vanishes, neg = number of sign changes in 1, d_1, .., d_n."""
    K = np.array(K, dtype=object); n = K.shape[0]
    assert all(K[i, j] == K[j, i] for i in range(n) for j in range(i))
    rng = np.random.default_rng(seed); perm = rng.permutation(n); K = K[np.ix_(perm, perm)]
    # Hadamard bound on every leading minor: prod of row 2-norms (rows of the full matrix dominate rows of submatrices)
    logs = sorted([0.5 * math.log2(sum(int(x) * int(x) for x in row) or 1) for row in K], reverse=True)
    hb = sum(l for l in logs if l > 0) + 2
    npr = int(hb / 30.99) + 2
    ps = primes_below(2 ** 31 - 1, npr)
    if log: log('   jacobi: n %d, Hadamard bound %.0f bits, %d primes' % (n, hb, npr))
    res = []
    for p in ps:
        Kp = np.array(K % p, dtype=np.int64)
        m = minors_modp(Kp, p)
        if m is None: return None
        res.append(m)
    # CRT per minor (incremental, Garner-free: python ints)
    Mprod = 1
    for p in ps: Mprod *= p
    signs = []
    cof = [(Mprod // p) * pow(Mprod // p, p - 2, p) for p in ps]
    for k in range(n):
        x = sum(int(res[i][k]) * cof[i] for i in range(len(ps))) % Mprod
        if x > Mprod // 2: x -= Mprod
        if x == 0: return None
        signs.append(1 if x > 0 else -1)
    neg = 0; prev = 1
    for s in signs:
        if s != prev: neg += 1
        prev = s
    return n - neg, neg

def inertia_float(K):
    Kf = np.array(K, dtype=np.float64)
    d = 1.0 / np.sqrt(np.maximum(np.abs(np.diag(Kf)), 1e-300)); Ks = Kf * d[:, None] * d[None, :]
    ev = np.linalg.eigvalsh((Ks + Ks.T) / 2)
    return int((ev > 0).sum()), int((ev < 0).sum()), float(np.abs(ev).min()), float(np.abs(ev).max())


# ---------------- faster variant of the OWN method: blocked elimination in float64 with primes < 2^23 (all products and
# block sums stay below 2^52, hence exact)
def minors_modp_blocked(Kres, p, nb=48):
    A = Kres.copy(); n = A.shape[0]; fp = float(p)
    piv = np.empty(n)
    for k0 in range(0, n, nb):
        k1 = min(k0 + nb, n)
        for c in range(k0, k1):
            pv = int(A[c, c])
            if pv == 0: return None
            piv[c] = pv
            if c + 1 < n:
                inv = float(pow(pv, p - 2, p))
                l = np.mod(A[c + 1:, c] * inv, fp); A[c + 1:, c] = l
                if c + 1 < k1:
                    A[c + 1:, c + 1:k1] = np.mod(A[c + 1:, c + 1:k1] - np.outer(l, A[c, c + 1:k1]), fp)
        if k1 < n:
            for c in range(k0, k1 - 1):
                A[c + 1:k1, k1:] = np.mod(A[c + 1:k1, k1:] - np.outer(A[c + 1:k1, c], A[c, k1:]), fp)
            A[k1:, k1:] = np.mod(A[k1:, k1:] - A[k1:, k0:k1] @ A[k0:k1, k1:], fp)
    out = np.empty(n, dtype=np.int64); det = 1
    for c in range(n):
        det = det * int(piv[c]) % p; out[c] = det
    return out

def inertia_jacobi_fast(K, log=None, seed=1):
    """as inertia_jacobi, with 23-bit primes and the blocked float64 elimination (exact)."""
    K = np.array(K, dtype=object); n = K.shape[0]
    assert (K == K.T).all()
    rng = np.random.default_rng(seed); perm = rng.permutation(n); K = K[np.ix_(perm, perm)]
    logs = [0.5 * math.log2(sum(int(x) * int(x) for x in row) or 1) for row in K]
    hb = sum(l for l in logs if l > 0) + 2
    npr = int(hb / 22.9) + 2
    ps = primes_below(2 ** 23, npr)
    lg = sum(math.log2(p) for p in ps); assert lg > hb + 1
    if log: log('   jacobi: n %d, Hadamard bound %.0f bits, %d primes below 2^23 (product %.0f bits)' % (n, hb, npr, lg))
    res = []
    for p in ps:
        m = minors_modp_blocked(np.array(K % p, dtype=np.float64), p)
        if m is None: return None
        res.append(m)
    Mprod = 1
    for p in ps: Mprod *= p
    cof = [(Mprod // p) * pow(Mprod // p, p - 2, p) for p in ps]
    signs = []
    for k in range(n):
        x = sum(int(res[i][k]) * cof[i] for i in range(len(ps))) % Mprod
        if x > Mprod // 2: x -= Mprod
        if x == 0: return None
        signs.append(1 if x > 0 else -1)
    neg = 0; prev = 1
    for s in signs:
        if s != prev: neg += 1
        prev = s
    return n - neg, neg
