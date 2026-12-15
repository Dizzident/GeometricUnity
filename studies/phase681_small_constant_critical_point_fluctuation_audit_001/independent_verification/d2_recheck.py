#!/usr/bin/env python3
"""VERIFIER 681 item 4: merge the search pickles of one (member, kappa); global dedupe; summary; high-precision recheck (mp Newton 70 digits,
exact inertias at a 160-bit rational point) of the zeros nearest to a definite index.   usage: d2_recheck.py rtag kappa nrecheck"""
import sys, glob, pickle, json, numpy as np
from fractions import Fraction as Fr
import lib681
tag, ks, nre = sys.argv[1], sys.argv[2], int(sys.argv[3]); kap = Fr(ks)
rows = []
for fn in sorted(glob.glob('/tmp/claude-1000/s/072839315055/scratchpad/chk/681/search_%s_%s_*.pkl' % (tag, ks))):
    for r_ in pickle.load(open(fn, 'rb')):
        if all(np.abs(r_['T'] - q['T']).max() > 1e-6 for q in rows): rows.append(r_)
new = [r_ for r_ in rows if not r_['known']]
hist = {}
for r_ in rows: hist[r_['minority']] = hist.get(r_['minority'], 0) + 1
print('member %s kappa %s: distinct zeros over all seeds %d ; of these in the study list %d (study list members re-found: %d distinct labels) ; NEW %d' % (tag, ks, len(rows), len(rows) - len(new), len(set(k for r_ in rows for k in r_['known'])), len(new)))
print('  blocks with a definite index: %d of %d ; histogram of min over blocks of min(index+,index-): %s' % (sum(1 for r_ in rows for b in range(4) if min(r_['idx'][b]) == 0), 4 * len(rows), sorted(hist.items())))
print('  zeros with K0 inertia equal to the pairing on all four blocks: %d ; smallest |eig| of K0 / kernel compression: %.2e ; smallest singular value of the W-Jacobian %.2e' % (sum(1 for r_ in rows if r_['difP'] == 0), min(r_['mineig'] for r_ in rows), min(r_['smin'] for r_ in rows)))
perblock = {b: min(min(r_['idx'][b]) for r_ in rows) for b in range(4)}
print('  smallest minority count per block:', {lib681.BLK[b]: perblock[b] for b in range(4)})
M = lib681.Member(tag); d = json.load(open(lib681.G679)); piv = d['wIndexG']
for r_ in sorted(rows, key=lambda r_: (r_['minority'], r_['mineig']))[:nre]:
    Tm, last, res = lib681.newton_mp(M, piv, r_['T'], kap, dps=70); Tq = lib681.to_dyadic(Tm, 160)
    T216 = [Fr(0)] * M.n
    for i, p in enumerate(piv): T216[p] = Tq[i]
    rx = max(abs(x) for x in M.Fx(T216, kap)); K0, PA = M.K0x(T216, kap); out = []
    for b in range(4):
        ix = [i for i in range(M.n) if M.blk[i] == b]; ba = lib681.block_analysis(K0, PA, ix, want_z=False); out.append((lib681.BLK[b], ba['inK'][:2], ba['inZ'][:2], ba['index']))
    print('  recheck: I %.10f norm %.4f known %s : exact residual at the 160-bit point %.1e ; float index %s ; EXACT (block, inertia K0, on kernel, index): %s ; agree %s' % (
        r_['I'], r_['norm'], r_['known'], float(rx), [r_['idx'][b] for b in range(4)], out, all(tuple(out[b][3]) == tuple(r_['idx'][b]) for b in range(4)))); sys.stdout.flush()
