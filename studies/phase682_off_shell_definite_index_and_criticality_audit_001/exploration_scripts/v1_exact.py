#!/usr/bin/env python3
"""x682: EXACT rational verification of off-shell definite-index points. T (float) is converted exactly to rationals (every double is a rational),
kappa likewise; K0 assembled exactly from the inherited rational tables (lib681.Member.K0x), exact inertias (Bareiss leading minors) of K0_b and of
its compression to the exact rational kernel of (PA)_b. A returned inertia with zero count 0 proves non-singularity. Also 50-digit eigenvalue margins.
usage: v1_exact.py tag pickle [entries per key]"""
import sys, pickle, numpy as np, mpmath as mp
from fractions import Fraction as Fr
import lib682, lib681
tag, pk = sys.argv[1], sys.argv[2]; ne = int(sys.argv[3]) if len(sys.argv) > 3 else 1
if tag == '3_1':
    # exact member r = 3 as the affine combination M0 + (3/2)(M2 - M0) of the inherited exact tables (the family is affine in r: g680.build_member)
    m0 = pickle.load(open(lib681.X680 + 'member_0_1.pkl', 'rb')); m2 = pickle.load(open(lib681.X680 + 'member_2_1.pkl', 'rb')); t = Fr(3, 2); n = m0['n']
    mb = dict(m0); mb['c'] = [a + t * (b_ - a) for a, b_ in zip(m0['c'], m2['c'])]
    mb['D'] = [[a + t * (b_ - a) for a, b_ in zip(r0, r2)] for r0, r2 in zip(m0['D'], m2['D'])]; mb['AI'] = [[a + t * (b_ - a) for a, b_ in zip(r0, r2)] for r0, r2 in zip(m0['AI'], m2['AI'])]
    N = []
    for q0, q2 in zip(m0['N'], m2['N']):
        d = {}
        for ab in set(q0) | set(q2):
            v = q0.get(ab, Fr(0)) + t * (q2.get(ab, Fr(0)) - q0.get(ab, Fr(0)))
            if v != 0: d[ab] = v
        N.append(d)
    mb['N'] = N; M = lib681.Member(mb=mb)
else: M = lib681.Member(tag)
res = pickle.load(open(pk, 'rb')); piv = lib682.piv
out = {}
for (b, sg), lst in sorted(res.items()):
    for e in lst[:ne]:
        if e is None or min(e[2]) != 0: continue
        T, kap = e[0], e[1]
        Tx = [Fr(0)] * M.n
        for a, p in enumerate(piv): Tx[p] = Fr(float(T[a]))
        kx = Fr(float(kap)); K0, PA = M.K0x(Tx, kx); ix = [i for i in range(M.n) if M.blk[i] == b]
        an = lib681.block_analysis(K0, PA, ix, want_z=False)
        mp.mp.dps = 50
        Kb = mp.matrix([[mp.mpf(K0[i][j].numerator) / K0[i][j].denominator for j in ix] for i in ix]); ev = mp.eigsy(Kb, eigvals_only=True)
        print('block %d push %+d kappa %.17g: EXACT inertia K0 %s, kernel compression %s (kernel dim %d), index %s ; 50-digit eig K0_b: min|.| %s max|.| %s  [float said %s]' % (
            b, sg, kap, an['inK'], an['inZ'], an['n'] - an['rankA'], an.get('index'), mp.nstr(min(abs(x) for x in ev), 6), mp.nstr(max(abs(x) for x in ev), 6), e[2])); sys.stdout.flush()
        out[(b, sg)] = dict(T=T, kap=kap, an=an)
pickle.dump(out, open(pk.replace('.pkl', '_exact.pkl'), 'wb'))
