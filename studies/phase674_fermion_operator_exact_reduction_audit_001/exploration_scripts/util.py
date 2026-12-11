"""x675 util: exact integer characteristic-type polynomials det(s A + K) of rational matrices via modular arithmetic with a PROVED
coefficient bound (Cauchy bound on the unit circle through row sums), CRT; helpers."""
import math, sys
from fractions import Fraction as Fr
import numpy as np, sympy

def lcm(a, b): return a * b // math.gcd(a, b)

def int_scale(*mats):
    """common denominator D of several Fraction object matrices; returns D and python-int object matrices D*X"""
    D = 1
    for X in mats:
        for x in X.ravel():
            if x != 0: D = lcm(D, Fr(x).denominator)
    out = []
    for X in mats:
        Y = np.empty(X.shape, dtype=object)
        for i in range(X.shape[0]):
            for j in range(X.shape[1]): Y[i, j] = int(Fr(X[i, j]) * D)
        out.append(Y)
    return D, out

def modmat(Y, p): return np.array([[int(x) % p for x in row] for row in Y], dtype=np.int64)

def inv_mod(A, p):
    A = np.array(A, dtype=np.int64) % p
    n = A.shape[0]
    M = np.concatenate([A, np.eye(n, dtype=np.int64)], axis=1)
    det = 1
    for c in range(n):
        nz = np.nonzero(M[c:, c])[0]
        if nz.size == 0: return None, 0
        i = c + nz[0]
        if i != c: M[[c, i]] = M[[i, c]]; det = (-det) % p
        piv = int(M[c, c]); det = det * piv % p
        inv = pow(piv, p - 2, p)
        M[c] = (M[c] * inv) % p
        rows = np.nonzero(M[:, c])[0]
        rows = rows[rows != c]
        if rows.size:
            f = M[rows, c].copy()
            M[rows] = (M[rows] - (f[:, None] * M[c][None, :]) % p) % p
    return M[:, n:], det

def matmul_mod(A, B, p):
    A = np.asarray(A, dtype=np.int64) % p; B = np.asarray(B, dtype=np.int64) % p
    n = A.shape[1]
    assert n * (2 ** 16) * (2 ** 16) < 2 ** 53
    Al = (A & 0xFFFF).astype(np.float64); Ah = (A >> 16).astype(np.float64)
    Bl = (B & 0xFFFF).astype(np.float64); Bh = (B >> 16).astype(np.float64)
    ll = (Al @ Bl).astype(np.int64) % p
    lh = ((Al @ Bh).astype(np.int64) % p + (Ah @ Bl).astype(np.int64) % p) % p
    hh = (Ah @ Bh).astype(np.int64) % p
    return (ll + (lh * (2 ** 16 % p)) % p + (hh * (2 ** 32 % p)) % p) % p

def charpoly_mod(A, p):
    """det(x - A) mod p via Hessenberg; coefficients c[0..n], c[n] = 1  (routine of x674/lib.py)"""
    H = np.array(A, dtype=np.int64) % p
    n = H.shape[0]
    for k in range(n - 2):
        nz = np.nonzero(H[k + 1:, k])[0]
        if nz.size == 0: continue
        i = k + 1 + nz[0]
        if i != k + 1:
            H[[k + 1, i]] = H[[i, k + 1]]
            H[:, [k + 1, i]] = H[:, [i, k + 1]]
        inv = pow(int(H[k + 1, k]), p - 2, p)
        rows = k + 2 + np.nonzero(H[k + 2:, k])[0]
        if rows.size == 0: continue
        f = (H[rows, k] * inv) % p
        H[rows] = (H[rows] - (f[:, None] * H[k + 1][None, :]) % p) % p
        add = ((H[:, rows] * f[None, :]) % p).sum(axis=1) % p
        H[:, k + 1] = (H[:, k + 1] + add) % p
    polys = np.zeros((n + 1, n + 1), dtype=np.int64)
    polys[0, 0] = 1
    for k in range(n):
        new = np.zeros(n + 1, dtype=np.int64)
        new[1:] = polys[k, :-1]
        new = (new - (int(H[k, k]) * polys[k]) % p) % p
        t = 1
        coefs = np.zeros(k, dtype=np.int64)
        for i in range(k - 1, -1, -1):
            t = (t * int(H[i + 1, i])) % p
            if t == 0: break
            coefs[i] = (int(H[i, k]) * t) % p
        if k > 0:
            nzc = np.nonzero(coefs)[0]
            if nzc.size:
                sub = ((polys[nzc] * coefs[nzc][:, None]) % p).sum(axis=0) % p
                new = (new - sub) % p
        polys[k + 1] = new
    return [int(x) for x in polys[n]]

_primes = []
def primes(k):
    global _primes
    if not _primes: _primes = [2147483647]
    while len(_primes) < k: _primes.append(int(sympy.prevprime(_primes[-1])))
    return _primes[:k]

def det_poly(A, K):
    """exact integer polynomial q(s) = det(s A_int + K_int), (A_int, K_int) = D (A, K), for Fraction object matrices A (invertible), K.
    returns (list of python ints c[0..n], D, number of primes used).  Proof of exactness: |c_k| <= prod_i (|A_i|_1 + |K_i|_1) (Cauchy)."""
    n = A.shape[0]
    D, (Ai, Ki) = int_scale(A, K)
    bits = 0.0
    for i in range(n):
        rs = sum(abs(int(x)) for x in Ai[i]) + sum(abs(int(x)) for x in Ki[i])
        bits += math.log2(max(rs, 1))
    need = bits + 2
    acc = None; mod = 1; used = 0; k = 0
    while math.log2(mod) < need + 1:
        k += 1; p = primes(k)[-1]
        Am = modmat(Ai, p); Km = modmat(Ki, p)
        Ainv, detA = inv_mod(Am, p)
        if Ainv is None: continue
        M = (-matmul_mod(Ainv, Km, p)) % p
        cp = charpoly_mod(M, p)
        q = [c * detA % p for c in cp]
        if acc is None: acc = q; mod = p
        else:
            invm = pow(mod, -1, p)
            acc = [a + mod * ((b - a) * invm % p) for a, b in zip(acc, q)]
            mod *= p
        used += 1
    half = mod // 2
    coef = [a - mod if a > half else a for a in acc]
    return coef, D, used

def poly_from(coef, var='s'):
    x = sympy.Symbol(var)
    return sympy.Poly(coef[::-1], x, domain='ZZ')

def even_reduce(P):
    """if P(s) is even return Poly R(z) with P(s) = R(s^2), else None"""
    co = P.all_coeffs()[::-1]
    if any(co[i] != 0 for i in range(1, len(co), 2)): return None
    z = sympy.Symbol('z')
    return sympy.Poly(co[::2][::-1], z, domain='ZZ')

def root_census(R):
    """exact counts for a polynomial in z: (zero multiplicity, #distinct negative, #distinct positive, #distinct real, degree, squarefree degree)"""
    z = R.gens[0]
    co = R.all_coeffs()[::-1]
    mz = 0
    while co[mz] == 0: mz += 1
    R1 = sympy.Poly(co[mz:][::-1], z, domain='ZZ')
    sq = R1.sqf_part() if R1.degree() > 0 else R1
    if sq.degree() <= 0: return dict(zero=mz, neg=0, pos=0, deg=R.degree(), sqfdeg=0, sqf_list=[])
    neg = sq.count_roots(None, 0); pos = sq.count_roots(0, None)
    sl = [(f.degree(), m) for f, m in R1.sqf_list()[1]]
    return dict(zero=mz, neg=neg, pos=pos, deg=R.degree(), sqfdeg=sq.degree(), sqf_list=sl)
