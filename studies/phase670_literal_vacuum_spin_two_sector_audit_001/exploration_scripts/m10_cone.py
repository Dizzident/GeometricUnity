#!/usr/bin/env python3
"""x668 S6: behaviour at the irregular singular point (om -> infinity): the top-degree part of
      chi(s~, om) = det( s~ A_nu + i om B + K0 ),  K0 = C_s + x0 (H - c G),
along rays (s~, om) = Lam (a, b):  chi = c(a,b) Lam^N + lower,   c(a,b) = det(S'_JJ) det(Z'^t K0' Z')  (real form, mod p;
S' = a A_nu' + b B', J = pivot set, Z' = kernel basis with unit free part).
Test of prediction P7 (undeformed cone):   c(a,b) / c(1,0) == (a^2 - 2 eta_33 b^2)^(N/2)   (eta_33 = +1 side T, -1 side S).
Also reported: det of the compression of K0 to ker A_nu (the om-independent leading coefficient l) is non-zero (index 1).
All statements mod the primes P1 = 2^31-1 and P2 = 2147483629 (labelled).
usage: s6_cone.py side eps x0"""
import sys, time, math
from fractions import Fraction as Fr
import numpy as np
import geo, seclib, sl
from geo import P1, P2
t0 = time.time()
side = sys.argv[1]; eps = int(sys.argv[2]); x0 = Fr(sys.argv[3]); rho = x0 * x0; l = int(sys.argv[4]); sec_ = int(sys.argv[5]); primes = (P1, P2) if len(sys.argv) > 6 else (P1,)
eta3 = 1 if side == 'T' else -1
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x671 M10 (diagonal block D_l) top-degree part of det P along rays; side %s eps %+d x0 = %s rho = %s' % (side, eps, x0, rho))
dirs = [(1, 0), (3, 5), (1, 1), (0, 1), (7, -2)]
for s_ in (sec_,):
    S = sl.Sec2(side, eps, l, s_); c = S.cval(rho); n = S.n
    t = S.t3; sg = np.where(t == 0, 1, -1).astype(np.int64)
    line = []
    for p in primes:
        K0 = S.pencil_modp(p, 0, 0, 0, seclib.frac_mod(x0, p), seclib.frac_mod(c, p))
        Kp = (K0 * sg[:, None]) % p
        vals = {}
        for (a, b_) in dirs:
            F0 = (S.An % p) * (a % p * pow(S.Ad, p - 2, p) % p) % p
            Sp = seclib.real_form(S, F0, b_ % p * pow(S.Bd, p - 2, p) % p, p)
            Zm, piv = geo.nullspace_modp(Sp, p)
            N = len(piv)
            dS = geo.det_modp(Sp[np.ix_(piv, piv)], p)
            Kz = geo.mm_modp(geo.mm_modp(Zm, Kp, p), Zm.T.copy(), p)
            dK = geo.det_modp(Kz, p)
            vals[(a, b_)] = (N, dS * dK % p, dK)
        N0, c10, dK10 = vals[(1, 0)]
        ok = []
        for (a, b_) in dirs[1:]:
            N, cab, dK = vals[(a, b_)]
            pred = c10 * pow((a * a - 2 * eta3 * b_ * b_) % p, N0 // 2, p) % p
            ok.append((N == N0) and (cab == pred) and cab != 0)
        line.append((N0, dK10 != 0, ok))
    P('sector %s (dim %d): N = %d ; det of K0 on ker A_nu nonzero (mod P1, P2): %s ; c(a,b)/c(1,0) == (a^2 - %d b^2)^(N/2) for %s : P1 %s, P2 %s' % (
        S.name, n, line[0][0], [x[1] for x in line], 2 * eta3, dirs[1:], line[0][2], line[-1][2] if len(line) > 1 else 'not run'))
P('done %.1fs' % (time.time() - t0))
open('out_m10_cone_%s_eps%d_l%d_sec%d.txt' % (side, eps, l, sec_), 'w').write('\n'.join(out) + '\n')
