"""Nonlinear multiplier structure for projected members: the full action is LINEAR in the charge +1 part T_+ .
Check: symmetrised cubic form Phi(a;b,c)=<a,O([b,c])> vanishes whenever two arguments have charge +1, and
whenever exactly one has charge +1 unless the other two have charge -1; kinetic/curvature terms contain no T_+."""
import random, numpy as np
from fractions import Fraction as Fr
from model import *
from t3_mechanism import projectors, kron, HALF
from t4_scan import proj_member, rnd
import la
rng = random.Random(77)
for sigma in (1, -1):
    m = proj_member(rng, sigma); M = Member(m, Fr(1))
    Q, PR = projectors(sigma)
    P64 = {q: kron(4, PR[q]) for q in PR}
    def Phi(a, b, c): return a @ M.Wm @ np.einsum('qij,i,j->q', Br, b, c)
    def V3(a, b, c): return Phi(a, b, c) + Phi(b, a, c) + Phi(c, a, b)     # symmetric trilinear (x3 of polar form)
    rv = lambda: np.array([rnd(rng) for _ in range(64)], dtype=object)
    tab = {}
    for qs in [(1, 1, 1), (1, 1, 0), (1, 1, -1), (1, 0, 0), (1, 0, -1), (1, -1, -1), (0, 0, 0), (0, 0, -1), (0, -1, -1), (-1, -1, -1)]:
        nz = False
        for _ in range(3):
            v = [P64[q] @ rv() for q in qs]
            nz |= V3(*v) != 0
        tab[qs] = nz
    print(f'sigma={sigma}: nonzero charge triples of the cubic term:', [k for k, v in tab.items() if v])
    # kinetic <S,O(dT)>: pairs
    kin = {}
    for q1 in PR:
        for q2 in PR:
            kin[(q1, q2)] = any((P64[q1].T @ M.A[mu] @ P64[q2] != 0).any() for mu in range(4))
    print('   kinetic nonzero charge pairs:', [k for k, v in kin.items() if v])
    # total-derivative claim: <T0, O(xi ^ t)> = 0 for all t, xi (so <T0,O(d t)> vanishes identically on flat X)
    T0 = M.T0(1, -sigma)
    D = D_ = None
    from model import D as DD
    print('   <T0,O(xi^t)> == 0 for all xi,t:', all(((T0 @ M.Wm @ la.frmat(DD['Wd'][mu])) == 0).all() for mu in range(4)))
# dimensions
import itertools
rows = [np.concatenate([(Kin[k][mu] - Kin[k][mu].T).flatten() for mu in range(4)] + [(la.frmat(W[k]) @ CV[mn]).flatten() for mn in CV]) for k in range(NOPS)]
print('effective dimension (kinetic antisym + h coupling) of the 20-op family in Cl(1,3):', la.rank(np.array(rows, dtype=object)))
for sigma in (1, -1):
    pr = [np.array(rows[k], dtype=object) + sigma * np.array(rows[partner(k)], dtype=object) for k in HALF]
    print(f'   projected subspace sigma={sigma}: operator-span rank', la.rank(np.array([(la.frmat(W[k]) + sigma * la.frmat(W[partner(k)])).flatten() for k in HALF], dtype=object)), ' effective rank', la.rank(np.array(pr, dtype=object)))
