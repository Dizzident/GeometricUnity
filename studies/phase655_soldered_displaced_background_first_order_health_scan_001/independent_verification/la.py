"""exact linear algebra helpers (sympy DomainMatrix over QQ)"""
from fractions import Fraction as Fr
from sympy import QQ
from sympy.polys.matrices import DomainMatrix
import numpy as np

def DM(M):
    M = np.asarray(M, dtype=object)
    return DomainMatrix([[QQ(Fr(x).numerator, Fr(x).denominator) for x in r] for r in M.tolist()], M.shape, QQ)

def rank(M):
    M = np.asarray(M, dtype=object)
    if M.size == 0: return 0
    return DM(M).rank()

def det(M):
    d = DM(M).det()
    return Fr(int(d.numerator), int(d.denominator))

def nullspace(M):
    """rows = basis of right null space"""
    M = np.asarray(M, dtype=object)
    ns = DM(M).nullspace()
    L = ns.to_list()
    return np.array([[Fr(int(x.numerator), int(x.denominator)) for x in r] for r in L], dtype=object).reshape(len(L), M.shape[1])

def inv(M):
    L = DM(M).inv().to_list()
    return np.array([[Fr(int(x.numerator), int(x.denominator)) for x in r] for r in L], dtype=object)

def inertia(M):
    """(p,q,z) of a real symmetric rational matrix, exact congruence elimination"""
    M = [[Fr(x) for x in r] for r in np.asarray(M, dtype=object).tolist()]
    n = len(M); p = q = 0
    active = list(range(n))
    while active:
        piv = next((i for i in active if M[i][i] != 0), None)
        if piv is None:
            found = None
            for x in active:
                for y in active:
                    if x < y and M[x][y] != 0: found = (x, y); break
                if found: break
            if not found: break
            x, y = found
            for k in range(n): M[x][k] += M[y][k]
            for k in range(n): M[k][x] += M[k][y]
            piv = x
        d = M[piv][piv]
        if d > 0: p += 1
        else: q += 1
        active.remove(piv)
        col = [M[i][piv] for i in range(n)]
        for i in active:
            if col[i] == 0: continue
            f = col[i] / d
            for k in active: M[i][k] -= f * col[k]
    return (p, q, n - p - q)

def frmat(M):
    A = np.empty(np.asarray(M).shape, dtype=object)
    it = np.nditer(np.asarray(M, dtype=object), flags=['multi_index', 'refs_ok'])
    for x in it:
        A[it.multi_index] = Fr(x.item())
    return A
