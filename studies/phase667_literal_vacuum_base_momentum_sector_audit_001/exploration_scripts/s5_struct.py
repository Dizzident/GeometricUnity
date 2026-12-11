#!/usr/bin/env python3
"""x668 S5: structure of the differential-algebraic system in each closed sector (exact / mod two primes, labelled).
 (a) N = rank A_nu (number of exponents; dynamical dimension), rank B, rank of a generic combination;
 (b) exact kernel of A_nu (rational reconstruction, verified in integers) and the compressions of B and of C_s to it:
     B_zz = 0  <=>  the coefficient of the highest power of s in det P(s,om) does not depend on om  (no finite singular point);
 (c) same with the roles of A_nu and B exchanged (kernel of B), and at random mixed directions (mod p, real form);
 (d) K1: rank of the full pencil at random rational points (mod two primes).
usage: s5_struct.py side eps"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np
import geo, seclib
from geo import P1, P2, P3
t0 = time.time()
side = sys.argv[1]; eps = int(sys.argv[2])
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x668 S5 structure, side %s eps %+d' % (side, eps))
PR = P1 * P2
def crt2(a1, a2):
    # combine residues mod P1, P2
    inv = pow(P1, P2 - 2, P2)
    return (a1 + P1 * (((a2 - a1) * inv) % P2)) % PR
def ratrec_big(a, m):
    a %= m
    if a == 0: return Fr(0)
    Bd = math.isqrt(m // 2)
    r0, r1 = m, a; s0, s1 = 0, 1
    while r1 > Bd:
        q = r0 // r1
        r0, r1 = r1, r0 - q * r1
        s0, s1 = s1, s0 - q * s1
    if s1 == 0 or abs(s1) > Bd: return None
    if s1 < 0: r1, s1 = -r1, -s1
    if math.gcd(r1, s1) != 1: return None
    return Fr(r1, s1)
def exact_kernel(M):
    """exact right kernel of the integer matrix M: list of primitive integer vectors (object arrays), verified. None if reconstruction fails."""
    b1, piv1 = geo.nullspace_modp(M, P1); b2, piv2 = geo.nullspace_modp(M, P2)
    if piv1 != piv2 or b1.shape != b2.shape: return None, 'pivot mismatch'
    vecs = []
    Mo = M.astype(object)
    for v1, v2 in zip(b1, b2):
        fr = []
        for x1, x2 in zip(v1, v2):
            q = geo.ratrec(int(x1), P1) if x1 == x2 or (x1 - P1 == x2 - P2) else None
            if q is None or (q.numerator % P2) * pow(q.denominator, P2 - 2, P2) % P2 != int(x2):
                q = ratrec_big(crt2(int(x1), int(x2)), PR)
            if q is None: return None, 'reconstruction failed'
            fr.append(q)
        d = 1
        for z in fr: d = d * z.denominator // math.gcd(d, z.denominator)
        vi = np.array([int(z * d) for z in fr], dtype=object)
        if any(x != 0 for x in Mo.dot(vi)): return None, 'verification failed'
        vecs.append(vi)
    return vecs, 'ok'
store = {}
for s_ in range(4):
    S = seclib.Sec(side, eps, s_, 'I'); E, O = S.E, S.O; ne, no = len(E), len(O)
    Aeo = S.An[np.ix_(E, O)]; Beo = S.Bn[np.ix_(E, O)]; Ceo = S.Csn[np.ix_(E, O)]
    rA = [geo.rank_modp(Aeo, p) for p in (P1, P2)]; rB = [geo.rank_modp(Beo, p) for p in (P1, P2)]
    rmix = []
    for (a, b_) in ((3, 5), (7, -2)):
        # real form of a A + i b B restricted: use full matrix
        F0 = (S.An % P1) * (a * pow(S.Ad, P1 - 2, P1) % P1) % P1
        rmix.append(geo.rank_modp(seclib.real_form(S, F0, b_ % P1, P1), P1))
    P('--- sector %s : dim %d (even %d, odd %d)' % (S.name, S.n, ne, no))
    P('    (a) rank A_nu = 2 x %s (mod P1, P2) -> N = %d ; rank B = 2 x %s ; rank(a A_nu + i b B) at two rational directions (mod P1): %s' % (rA, 2 * rA[0], rB, rmix))
    N = 2 * rA[0]
    # (b) exact kernel of A
    Zo, st1 = exact_kernel(Aeo); Ze, st2 = exact_kernel(Aeo.T.copy())
    if Zo is None or Ze is None:
        P('    (b) exact kernel of A_nu: FAILED (%s / %s)' % (st1, st2)); store[s_] = dict(N=N); continue
    Zo_ = np.array(Zo, dtype=object).T if Zo else np.zeros((no, 0), dtype=object); Ze_ = np.array(Ze, dtype=object).T if Ze else np.zeros((ne, 0), dtype=object)
    mx = max([abs(int(x)) for x in Zo_.flat] + [abs(int(x)) for x in Ze_.flat] + [0])
    Bzz = Ze_.T.dot(Beo.astype(object)).dot(Zo_); Czz = Ze_.T.dot(Ceo.astype(object)).dot(Zo_)
    P('    (b) ker A_nu: exact, verified: dims even %d + odd %d = %d = n - N: %s ; max |entry| %d' % (Ze_.shape[1], Zo_.shape[1], Ze_.shape[1] + Zo_.shape[1], Ze_.shape[1] + Zo_.shape[1] == S.n - N, mx))
    P('        compression of B  to ker A_nu vanishes identically: %s   (nonzero entries %d)' % (not Bzz.any(), int(np.count_nonzero(Bzz))))
    P('        compression of C_s to ker A_nu vanishes identically: %s   (nonzero entries %d of %d)' % (not Czz.any(), int(np.count_nonzero(Czz)), Czz.size))
    # (c) kernel of B
    Yo, st3 = exact_kernel(Beo); Ye, st4 = exact_kernel(Beo.T.copy())
    if Yo is not None and Ye is not None:
        Yo_ = np.array(Yo, dtype=object).T if Yo else np.zeros((no, 0), dtype=object); Ye_ = np.array(Ye, dtype=object).T if Ye else np.zeros((ne, 0), dtype=object)
        Azz = Ye_.T.dot(Aeo.astype(object)).dot(Yo_); Czz2 = Ye_.T.dot(Ceo.astype(object)).dot(Yo_)
        P('    (c) ker B: exact dims even %d + odd %d ; compression of A_nu vanishes: %s ; of C_s vanishes: %s (nonzero %d of %d)' % (Ye_.shape[1], Yo_.shape[1], not Azz.any(), not Czz2.any(), int(np.count_nonzero(Czz2)), Czz2.size))
    else:
        P('    (c) ker B: exact reconstruction failed (%s / %s)' % (st3, st4))
    # mixed directions, mod P1, real form: kernel of S' = a A' + b B', compression of C_s'
    res = []
    for (a, b_) in ((3, 5), (7, -2), (1, 1)):
        F0 = (S.An % P1) * (a * pow(S.Ad, P1 - 2, P1) % P1) % P1
        Sp = seclib.real_form(S, F0, b_ % P1, P1)
        Zm, piv = geo.nullspace_modp(Sp, P1)                     # rows = kernel vectors
        t = S.t3; sg = np.where(t == 0, 1, -1).astype(np.int64)
        Cp = ((S.Csn % P1) * sg[:, None]) % P1                    # C_s' = diag(sign) C_s (C_s preserves the index-3 parity)
        Czm = geo.mm_modp(geo.mm_modp(Zm, Cp, P1), Zm.T.copy(), P1)
        res.append(((a, b_), Zm.shape[0], int(np.count_nonzero(Czm))))
    P('        mixed directions a A_nu + i b B (mod P1): (direction, kernel dim, nonzero entries of the compression of C_s): %s' % res)
    # (d) K1
    ranks = []
    for (st, sgt, om, x0) in ((Fr(3, 7), Fr(2, 5), Fr(5, 3), Fr(1, 10)), (Fr(-11, 4), Fr(1, 3), Fr(7, 2), Fr(2))):
        rr = []
        for p in (P1, P2):
            rho = x0 * x0; c = S.cval(rho)
            F0 = S.pencil_modp(p, seclib.frac_mod(st, p), seclib.frac_mod(sgt, p), 0, seclib.frac_mod(x0, p), seclib.frac_mod(c, p))
            F = seclib.real_form(S, F0, seclib.frac_mod(om, p) * pow(S.Bd, p - 2, p) % p, p)
            rr.append(geo.rank_modp(F, p))
        ranks.append(((str(st), str(sgt), str(om), str(x0)), rr))
    P('    (d) K1: rank of the full pencil P(s~, sig~, om; x0) at rational points (mod P1, P2), dim %d: %s -> generic kernel %d' % (S.n, ranks, S.n - max(max(r[1]) for r in ranks)))
    store[s_] = dict(N=N, Ze=Ze_, Zo=Zo_)
    P('    (%.1fs)' % (time.time() - t0))
pickle.dump(store, open('/tmp/claude-1000/s/072839315055/scratchpad/x668/struct_%s_eps%d.pkl' % (side, eps), 'wb'))
P('N total = %d of %d' % (sum(v['N'] for v in store.values()), sum(seclib.Sec(side, eps, s_).n for s_ in range(4))))
open('/tmp/claude-1000/s/072839315055/scratchpad/x668/out_s5_struct_%s_eps%d.txt' % (side, eps), 'w').write('\n'.join(out) + '\n')
