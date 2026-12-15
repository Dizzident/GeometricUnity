#!/usr/bin/env python3
"""x683: EXACT rational verification of joint-definite points. INHERITED: lib681.Member/K0x/block_analysis (verifier), exact tables member_0_1, member_2_1 (x680);
the affine-in-r exact member (as x682/v1_exact.py builds r = 3). The point (T, kappa, r) is first rounded to dyadic rationals with BITS fractional bits (T in units of sc),
the float index is re-checked at the rounded point, then all four blocks are analysed exactly: inertia of K0_b and of its compression to the exact kernel of (PA)_b by
fraction-free elimination; an inertia with zero count 0 proves non-singularity.
usage: v_exact.py pickle [max points per problem] [bits]"""
import sys, pickle, time, numpy as np
from fractions import Fraction as Fr
import lib683, lib681
pk = sys.argv[1]; ne = int(sys.argv[2]) if len(sys.argv) > 2 else 1; BITS = int(sys.argv[3]) if len(sys.argv) > 3 else 24
m0 = pickle.load(open(lib681.X680 + 'member_0_1.pkl', 'rb')); m2 = pickle.load(open(lib681.X680 + 'member_2_1.pkl', 'rb'))
def member(rx):
    t = rx / 2; mb = dict(m0)
    mb['c'] = [a + t * (b_ - a) for a, b_ in zip(m0['c'], m2['c'])]
    mb['D'] = [[a + t * (b_ - a) for a, b_ in zip(r0, r2)] for r0, r2 in zip(m0['D'], m2['D'])]; mb['AI'] = [[a + t * (b_ - a) for a, b_ in zip(r0, r2)] for r0, r2 in zip(m0['AI'], m2['AI'])]
    N = []
    for q0, q2 in zip(m0['N'], m2['N']):
        d = {}
        for ab in set(q0) | set(q2):
            v = q0.get(ab, Fr(0)) + t * (q2.get(ab, Fr(0)) - q0.get(ab, Fr(0)))
            if v != 0: d[ab] = v
        N.append(d)
    mb['N'] = N; return lib681.Member(mb=mb)
if pk == 'selftest':
    Mh = lib681.Member('1_2'); Ma = member(Fr(1, 2)); print('exact affine member at r=1/2 equals stored member 1_2: c %s D %s AI %s N %s P %s' % (Ma.c == Mh.c, Ma.D == Mh.D, Ma.AI == Mh.AI, Ma.mb['N'] == Mh.mb['N'], Ma.P == Mh.P)); sys.exit()
FR = lib683.FamR(); res = pickle.load(open(pk, 'rb')); piv = [int(p) for p in FR.piv]; out = {}; cache = {}
def dy(x): return Fr(int(round(float(x) * 2 ** BITS)), 2 ** BITS)
for prob, lst in res.items():
    done = 0
    for e in lst:
        if e is None or e['wrong'] != 0 or done >= ne: continue
        t0 = time.time(); kx = dy(e['kap']); rx = dy(e['r']); Tx59 = [dy(v) for v in e['T']]
        Tf = np.array([float(v) for v in Tx59]); If = [x[0] for x in FR.indices(Tf, float(kx), float(rx))]
        if rx not in cache: cache[rx] = member(rx)
        M = cache[rx]; Tx = [Fr(0)] * M.n
        for a, p in enumerate(piv): Tx[p] = Tx59[a]
        K0, PA = M.K0x(Tx, kx); G = M.Fx(Tx, kx); gmax = max(abs(float(g)) for g in G); ans = []
        for b in range(4):
            ix = [i for i in range(M.n) if M.blk[i] == b]; an = lib681.block_analysis(K0, PA, ix, want_z=False); ans.append(an)
        idx = [an.get('index') for an in ans]; sub = [b for b, ch in enumerate(prob) if ch != '.']
        ok = all(idx[b] is not None and min(idx[b]) == 0 and ((idx[b][1] == 0) == (prob[b] == '+')) for b in sub)
        print('PROB %s kappa %s r %s (dyadic, %d bits): EXACT ' % (prob, float(kx), float(rx), BITS) + ' ; '.join('%s K0 %s kernel %s index %s' % (lib683.NM[b], ans[b]['inK'], ans[b]['inZ'], idx[b]) for b in range(4)) +
              ' | float at rounded point %s | exact max|G_k| %.3f | JOINT DEFINITE AS CLAIMED: %s (%.0fs)' % (If, gmax, ok, time.time() - t0)); sys.stdout.flush()
        out.setdefault(prob, []).append(dict(T=Tx59, kap=kx, r=rx, ans=ans, ok=ok, gmax=gmax)); done += 1
pickle.dump(out, open(pk.replace('.pkl', '_exact.pkl'), 'wb'))
