#!/usr/bin/env python3
"""x668 S0: sanity of the two geometries (side T: eta=(-,-,-,+), side S: eta=(+,-,-,-)) in the scaled integer frame.
Exact (Fractions / int64). Checks: Gram, signature, Einstein constant, Lambda(S)=0, isotropy/so(g) antisymmetry,
T0 controls (N1 T0 = 624 T0, rho(K) T0 = 0, rho(Lambda) T0 = 0), norm of the radial covector nu."""
import sys, math, time
from fractions import Fraction as Fr
import numpy as np
import cl, geo, build
from cl import NAX, NM, DIM
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
for side in ('T', 'S'):
    G = geo.Geom(side); g = G.g
    P('=== side %s  eta = %s' % (side, G.eta))
    P('  axes:', [''.join(str(x) for x in nm) for nm in G.names[:14]])
    P('  Gram:', g, ' signature (%d,%d)' % (sum(1 for x in g if x > 0), sum(1 for x in g if x < 0)))
    Ric = G.ricci()
    ratios = set(Ric[a][a] / g[a] for a in range(14)); offd = all(Ric[a][b] == 0 for a in range(14) for b in range(14) if a != b)
    P('  Ricci diagonal:', offd, ' Ric/g =', ratios, ' (expected {-5/4})')
    P('  Lambda(e_a) nonzero for a in:', [a for a in range(14) if any(x != 0 for r in G.Lam[a] for x in r)])
    P('  nu =', [str(x) for x in G.nu], ' g^-1(nu,nu) =', sum(Fr(G.nu[a]) ** 2 / g[a] for a in range(14)), ' (expected 1/2)')
    P('  tr =', [str(x) for x in G.tr], ' g^-1(nu,tr) =', sum(Fr(G.nu[a]) * G.tr[a] / g[a] for a in range(14)), ' g^-1(tr,tr) =', sum(Fr(G.tr[a]) ** 2 / g[a] for a in range(14)))
    # torsion-free: Lambda(a) b - Lambda(b) a = [a,b]_m
    tf = all(G.Lam[a][c][b] - G.Lam[b][c][a] == G.C[a, b, c] for a in range(14) for b in range(14) for c in range(14))
    P('  torsion-free:', tf)
    # first Bianchi on a sample
    for eps in (-1, 1):
        O = build.Ops(side, eps, verbose=False)
        lc = 1
        for v in g: lc = lc * abs(v) // math.gcd(lc, abs(v))
        T0 = np.zeros(DIM, dtype=np.int64)
        for a in range(14): T0[a * NM + (1 << a)] = lc // g[a]
        exp = np.zeros(DIM, dtype=np.int64)
        for a in range(14): exp[a * NM + (1 << a)] = 624 * lc
        P('  eps=%+d: N1 T0 = 624 T0: %s ; N1p T0 = 624 T0: %s ; rho(K) T0 = 0: %s ; rho(Lambda_m) T0 = 0: %s' % (
            eps, np.array_equal(O.Nt @ T0, exp), np.array_equal(O.Npt @ T0, exp),
            all(not (M @ T0).any() for M, D in O.K), all(not (M @ T0).any() for M, D in O.Lam)))
        # sign of the u-form on monomials: product of Gram signs for eps=-1 ; times (-1)^deg for eps=+1
        sg = np.ones(NM, dtype=np.int64)
        for a in range(14):
            if g[a] < 0: sg = np.where(O.C.has[a], -sg, sg)
        pred = sg if eps == -1 else sg * (1 - 2 * (cl.POP & 1))
        P('  eps=%+d: sign(pnorm_u(e_J)) == prod of Gram signs%s on all 16384 monomials: %s' % (eps, '' if eps == -1 else ' x (-1)^deg', np.array_equal(np.sign(O.pn), pred)))
open('/tmp/claude-1000/s/072839315055/scratchpad/x668/out_s0_geom.txt', 'w').write('\n'.join(out) + '\n')
