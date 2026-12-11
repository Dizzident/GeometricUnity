"""x675 s11: [mod p, two primes containing sqrt(2)] rank of the principal pencil on the cone, lambda A_nu + B at lambda = +-2 sqrt2,
on the diagonal blocks; and of its square-type nilpotency: kernel dimension versus the multiplicity n_j/2 of the root of det = c (s^2/8 - y^2)^(n_j/2)."""
import pickle, sys
from fractions import Fraction as Fr
import numpy as np, sympy
from util import *
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x673')
from geo import rank_modp
blocks = pickle.load(open('blocks_S.pkl', 'rb'))['blocks']
for p in (2147483647, 2147483497):
    r2 = int(sympy.sqrt_mod(2, p)); assert r2 * r2 % p == 2
    for j in sorted(blocks):
        b = blocks[j]; n = b['dim']
        D, (Ai, Bi) = int_scale(b['A_nu'], b['B'])
        Am = modmat(Ai, p); Bm = modmat(Bi, p)
        out = []
        for sgn in (1, -1):
            L = (sgn * 2 * r2 * Am + Bm) % p
            rk = rank_modp(L, p)
            Ainv, _ = inv_mod(Am, p)
            Nn = matmul_mod(Ainv, L, p)              # A^-1 (lambda A + B): nilpotent part on the generalised kernel
            rk2 = rank_modp(matmul_mod(Nn, Nn, p), p); rk3 = rank_modp(matmul_mod(matmul_mod(Nn, Nn, p), Nn, p), p)
            out.append((n - rk, n - rk2, n - rk3))
        print('p = %d, j = %s (n = %d, multiplicity n/2 = %d): dim ker (lambda A_nu + B), dim ker of its square and cube (in the A_nu^-1 normalisation), lambda = +2sqrt2: %s ; -2sqrt2: %s'
              % (p, j, n, n // 2, out[0], out[1]))
