"""x675 s10: reading I5 on the diagonal blocks: is N = -A_nu^-1 K~ semisimple?  Test R_sqf(N^2) = 0 with R_sqf the squarefree part of
the exact exponent polynomial in z~ (requires evenness).  Nonzero mod p => NOT semisimple [proved]; zero mod two primes => semisimple [mod two primes].
usage: s10_semisimple.py <poly pkl> <background> <kappa>"""
import sys, os, pickle, sympy
from fractions import Fraction as Fr
import numpy as np
from util import *
d = pickle.load(open(sys.argv[1], 'rb')); bg = sys.argv[2]; kap = Fr(sys.argv[3]); epsC = int(os.environ.get('EPSC', '1'))
blocks = pickle.load(open('blocks_S.pkl', 'rb'))['blocks']
al_nu, al_I = Fr(4), Fr(-2)
mkey = {'control': None, 'chiral+': 'M4_s+1_e%+d' % epsC, 'chiral-': 'M4_s-1_e%+d' % epsC, 'plain': 'M4_plain_e%+d' % epsC}[bg]
for j in sorted(d):
    b = blocks[j]; A = b['A_nu']; n = b['dim']
    Kt = b['K0'] - (al_nu / 2) * A - (al_I / 2) * b['A_I']
    if mkey: Kt = Kt + (Fr(1) / (4 * kap)) * b[mkey]
    R = even_reduce(poly_from(d[j]['ind'], 's'))
    if R is None: print('j', j, 'not even: skipped'); continue
    sq = R.sqf_part(); co = [int(c) for c in sq.all_coeffs()]
    Dx, (Ai, Ki) = int_scale(A, Kt)
    res = []
    for p in (2147483647, 2147483629):
        Ainv, detA = inv_mod(modmat(Ai, p), p)
        N = (-matmul_mod(Ainv, modmat(Ki, p), p)) % p
        N2 = matmul_mod(N, N, p)
        acc = np.zeros((n, n), dtype=np.int64)
        for c in co:
            acc = (matmul_mod(acc, N2, p) + (c % p) * np.eye(n, dtype=np.int64)) % p
        res.append(not acc.any())
    print('%s kappa %s j = %s: R_sqf(N^2) = 0 mod p for the two primes: %s  => %s' % (bg, kap, j, res, 'semisimple [mod two primes]' if all(res) else 'NOT semisimple [proved]: Jordan blocks, logarithmic solutions at xi -> 0'))
