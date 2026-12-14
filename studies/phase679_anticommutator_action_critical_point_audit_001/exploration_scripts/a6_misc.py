#!/usr/bin/env python3
"""x680 a6: (1) exact pattern proof of the grade involution for Upsilon, G, G_red; (2) G_red versus G; (3) AC versus EQ along the
perturbative curve (float, labelled) and the exact coefficient of the first difference; (4) on-shell action density along the curve."""
import sys, pickle, numpy as np
from fractions import Fraction as Fr
import g680, cert680
r = Fr(int(sys.argv[1]), int(sys.argv[2])); tg = g680.rtag(r)
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
mb = g680.load_member(r); n = mb['n']; deg = mb['deg']; U, G, Gr = g680.systems(mb)
P('=== x680 a6 r = %s' % r)
for S in (U, G, Gr):
    okc = all(S.c[k] == 0 or deg[k] % 2 == 1 for k in range(n))
    okM = all(S.M[k][i] == 0 or (deg[k] + deg[i]) % 2 == 1 for k in range(n) for i in range(n))
    okQ = all((deg[k] + deg[a] + deg[b]) % 2 == 1 for k in range(n) for (a, b) in S.Q[k])
    P('(1) %s: constant part only on odd Clifford degree: %s ; linear part flips the parity: %s ; quadratic part: deg k + deg a + deg b odd for every coefficient: %s  => F_kappa(alpha T) = -alpha F_(-kappa)(T) for all T, kappa [proved on the tables]' % (S.name, okc, okM, okQ))
P('    consequence: zeros at -kappa are the grade images of zeros at kappa; I_(-kappa)(alpha T) = -I_kappa(T) (P pairs equal degrees).')
AIc = [sum(mb['AI'][k][i] * mb['c'][i] for i in range(n) if mb['c'][i] != 0) for k in range(n)]
P('(2) G_red - G = -(al/2) A_I T = (1/2) A_I T ; A_I c non-zero components: %s  => the reduced functional\'s perturbative zero differs from the critical point at order kappa^-2 unless this vanishes' % [(k, deg[k], str(x)) for k, x in enumerate(AIc) if x != 0][:6])
a1 = pickle.load(open(g680.HERE + 'a1_%s.pkl' % tg, 'rb')); piv = a1['W']['G']
WG = g680.restrict(G, piv); WU = g680.restrict(U, piv); CG = cert680.Certifier(WG); CU = cert680.Certifier(WU)
Pf = np.array([[float(mb['P'][p][q]) for q in piv] for p in piv])
se = pickle.load(open(g680.HERE + 'series_%s.pkl' % tg, 'rb')) if r == 0 else None
if se is not None:
    d4 = [se['aG'][4][k] - se['aU'][4][k] for k in range(len(piv))]
    P('(3) exact: a_4(G) - a_4(Upsilon) = %s (coordinate, degree, value); a_1..a_3 coincide' % [(piv[k], deg[piv[k]], str(x)) for k, x in enumerate(d4) if x != 0])
TG = TU = None
for kap in (400.0, 200.0, 100.0, 50.0, 20.0, 12.0, 9.0, 8.1):
    TG, okg = CG.newton(-WG.cf / kap if TG is None else TG, kap); TU, oku = CU.newton(-WU.cf / kap if TU is None else TU, kap)
    PT = Pf @ TG; cub = np.einsum('kil,i,l->k', WU.Qf, TG, TG)
    I = PT @ (WU.cf + 0.5 * WU.Mf @ TG + cub / 3 + 0.5 * kap * TG)
    PTu = Pf @ TU; cubu = np.einsum('kil,i,l->k', WU.Qf, TU, TU); Iu = PTu @ (WU.cf + 0.5 * WU.Mf @ TU + cubu / 3 + 0.5 * kap * TU)
    P('    [float] kappa = %6.1f: perturbative AC |T| = %.6f, EQ |T| = %.6f ; max |T_AC - T_EQ| = %.4e ; x kappa^4 = %.4f ; I(T_AC) = %.8f, kappa I = %.5f ; I(T_EQ) = %.8f ; max |Upsilon(T_AC)| = %.3e' % (
        kap, np.linalg.norm(TG), np.linalg.norm(TU), np.abs(TG - TU).max(), np.abs(TG - TU).max() * kap ** 4, I, kap * I, Iu, np.abs(WU.F(TG, kap)).max()))
cc = sum(mb['c'][i] * mb['P'][i][j] * mb['c'][j] for i in range(n) if mb['c'][i] != 0 for j in range(n) if mb['P'][i][j] != 0)
P('(4) exact: <c,c> = %s ; leading on-shell density -<c,c>/(2 kappa) = %s / kappa' % (cc, -cc / 2))
open(g680.HERE + 'out_a6_misc_%s.txt' % tg, 'w').write('\n'.join(out) + '\n')
