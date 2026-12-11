#!/usr/bin/env python3
"""x668 S14: sign structure on side S (xi < 0) and the unitary det-momentum mu (exact inertia certificates).
 (a) side S, eps = -1: at om -> 0 the exponent pencil s~ A + K0 commutes with the index-3 parity t3 (only B flips it).
     Exact inertia of Khat on the two t3-classes of every sector, and rank of A_nu on each class (mod two primes):
     if Khat is definite with opposite signs on the two classes, the exponents of class t3=0 are all oscillatory with one
     Krein sign and those of class t3=1 all oscillatory with the other: both signs occur inside every closed sector.
 (b) side T, eps = -1: exact inertia of the Hermitian form Khat(rho) + i mu A_I at mu != 0 (real 2n x 2n embedding).
usage: s14_Sside.py part  (part = a or b) [rho list] [mu list]"""
import sys, time
from fractions import Fraction as Fr
import numpy as np
import geo, seclib
from geo import P1, P2
t0 = time.time()
part = sys.argv[1]
rhos = [Fr(x) for x in (sys.argv[2].split(',') if len(sys.argv) > 2 else ['1/400', '1/100', '1/64'])]
mus = [Fr(x) for x in (sys.argv[3].split(',') if len(sys.argv) > 3 else ['1', '5'])]
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
if part == 'a':
    P('=== x668 S14(a) side S, eps -1, theory I: t3-classes of each sector')
    for s_ in range(4):
        S = seclib.Sec('S', -1, s_, 'I'); E, O = S.E, S.O
        order = np.concatenate([E, O]); t3o = S.t3[order]
        # rank of A on each t3 class
        rk = []
        for t in (0, 1):
            ix = np.nonzero(S.t3 == t)[0]
            rk.append([geo.rank_modp(S.An[np.ix_(ix, ix)], p) for p in (P1, P2)])
        P('sector %s: dims of the classes t3=0 / t3=1: %d / %d ; G is +E on t3=0 and -E on t3=1 ; rank A_nu on the classes (mod P1, P2): %s / %s' % (
            S.name, int((S.t3 == 0).sum()), int((S.t3 == 1).sum()), rk[0], rk[1]))
        for rho in rhos:
            K = S.Khat_int(rho)
            res = []
            for t in (0, 1):
                ix = np.nonzero(t3o == t)[0]
                r = seclib.inertia_cert(K[np.ix_(ix, ix)])
                res.append('(%d,%d)%s' % (r[0], r[1], '' if r[2] else '?!'))
            cross = bool(K[np.ix_(np.nonzero(t3o == 0)[0], np.nonzero(t3o == 1)[0])].any())
            P('    rho = %-6s Khat couples the two classes: %s ; inertia on t3=0: %s , on t3=1: %s' % (rho, cross, res[0], res[1]))
        P('    (%.0fs)' % (time.time() - t0))
else:
    P('=== x668 S14(b) side T, eps -1, theory I: Hermitian form Khat(rho) + i mu A_I')
    for rho in rhos:
        for mu in mus:
            line = []
            for s_ in range(4):
                S = seclib.Sec('T', -1, s_, 'I')
                r = seclib.inertia_cert(S.Khat_mu_real(rho, mu))
                assert r[0] % 2 == 0 and r[1] % 2 == 0
                line.append('%s: (%d,%d)%s%s' % (S.name.split('part ')[1], r[0] // 2, r[1] // 2, '' if r[2] else '?!', ' DEFINITE' if r[2] and (r[0] == 0 or r[1] == 0) else ''))
            P('rho = %-6s mu = %-4s : %s   (%.0fs)' % (rho, mu, ' | '.join(line), time.time() - t0))
open(seclib.DIR + 'out_s14_%s.txt' % part, 'w').write('\n'.join(out) + '\n')
