#!/usr/bin/env python3
"""x680 a8: exact assembly of the certified kappa-coverage for G = 0 on W (r = 0): box, chain X, and the curves of a5 (all exact Fractions)."""
import glob, pickle
from fractions import Fraction as Fr
import g680
ch = pickle.load(open(g680.HERE + 'chain_0_1_G.pkl', 'rb'))
iv = [(ch['end'], Fr(10 ** 9), 'chain X + box (|kappa| >= %s)' % ch['kW'])]
for fn in sorted(glob.glob(g680.HERE + 'cover_0_1_G_*.pkl')):
    for lo, hi, lab in pickle.load(open(fn, 'rb')): iv.append((lo, hi, lab))
iv.sort()
merged = []
for lo, hi, lab in iv:
    if merged and lo <= merged[-1][1]: merged[-1][1] = max(merged[-1][1], hi); merged[-1][2] += 1
    else: merged.append([lo, hi, 1])
print('x680 a8: certified existence of a critical point in W (r = 0) for every kappa in the union of %d curve ranges; merged (exact comparison of rational endpoints):' % len(iv))
for lo, hi, cnt in merged: print('   [%.6f, %s]  (%d curves)' % (float(lo), 'oo' if hi >= 10 ** 9 else '%.6f' % float(hi), cnt))
gaps = [(merged[i][1], merged[i + 1][0]) for i in range(len(merged) - 1)]
print('   gaps inside [0, oo) not covered by a certified curve:', ['(%.6f, %.6f)' % (float(a), float(b)) for a, b in gaps if b > 0] or 'none', '; covers kappa = 0:', any(lo <= 0 <= hi for lo, hi, _ in merged))
print('   with the grade involution the same holds for -kappa.')
open(g680.HERE + 'out_a8_assemble.txt', 'w').write('see log_a8.txt\n')
