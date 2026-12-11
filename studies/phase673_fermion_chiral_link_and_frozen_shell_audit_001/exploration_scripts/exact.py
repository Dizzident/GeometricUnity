"""exact helpers on top of lib: CRT-certified integer matrix chains, exact inverse of the symbol."""
import numpy as np, sympy
from fractions import Fraction as Fr
import lib
from lib import *

PRIMES = [lib.P1, lib.P2]
_p = lib.P2
while len(PRIMES) < 40:
    _p = int(sympy.prevprime(_p)); PRIMES.append(_p)


def inf_norm(A):
    """exact max absolute row sum as python int"""
    return int(np.abs(A).astype(object).sum(axis=1).max()) if A.dtype == object else int(np.abs(A.astype(np.float64)).sum(axis=1).max() * (1 + 1e-9)) + 1


def chain_mod(mats, p):
    X = np.asarray(mats[0], dtype=np.int64) % p
    for M in mats[1:]:
        X = lib.matmul_mod(X, M, p)
    return X


def chain_is_zero(terms, label=''):
    """terms: list of (integer coefficient, [list of int64 matrices]) ; tests sum_t coef * prod(mats) == 0 EXACTLY:
    a priori bound on the entries (product of infinity norms) and enough primes for CRT. returns (bool, nprimes)."""
    bound = 0
    for co, mats in terms:
        b = abs(int(co))
        for M in mats: b *= inf_norm(M)
        bound += b
    need = 2 * bound + 1
    prod = 1; used = 0
    for p in PRIMES:
        acc = np.zeros(mats[0].shape, dtype=np.int64)
        for co, ms in terms:
            acc = (acc + (int(co) % p) * chain_mod(ms, p)) % p
        used += 1
        if acc.any(): return False, used
        prod *= p
        if prod > need: return True, used
    raise RuntimeError('not enough primes for bound %d bits' % need.bit_length())


def exact_small_matmul(A, B):
    """exact int64 product through float64 BLAS, guarded: requires ||A||_inf * max|B| < 2^52."""
    assert inf_norm(A) * int(np.abs(B).max()) < 2 ** 52, 'bound too large for float product'
    return np.rint(A.astype(np.float64) @ B.astype(np.float64)).astype(np.int64)


def symbol_inverse(S, pp, cands=None):
    """returns (X, D) integer matrix X and integer D with S X = D * 1 exactly (verified)."""
    Si = lib.inv_mod(S, lib.P1)
    cands = cands or [abs(pp) ** e * f for e in (1, 2) for f in (1, 2, 3, 4, 6, 12, 24)]
    for D in sorted(set(cands)):
        X = (Si * (D % lib.P1)) % lib.P1
        X = np.where(X > lib.P1 // 2, X - lib.P1, X)
        if np.abs(X).max() > 10 ** 6: continue
        if np.array_equal(exact_small_matmul(S, X), D * np.eye(S.shape[0], dtype=np.int64)):
            return X, D
    raise RuntimeError('no small denominator found')
