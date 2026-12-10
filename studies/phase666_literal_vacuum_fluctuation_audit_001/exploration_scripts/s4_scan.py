#!/usr/bin/env python3
"""x667 S4 scan: exact root classification of the homogeneous-sector characteristic polynomial Q(z~) over a grid of rho.
Counts are exact (Sturm sequences on the exact polynomial over Q); complex root values are labelled floats.
usage: s4_scan.py eps theory"""
import sys, time
from fractions import Fraction as Fr
import sympy as sy
import s4lib
t0 = time.time()
eps = int(sys.argv[1]); theory = sys.argv[2] if len(sys.argv) > 2 else 'I'
S = s4lib.Sector(eps, theory)
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
grid = ['1/1000', '1/400', '1/200', '1/100', '1/80', '1/64', '1/55', '1/50', '1/48', '3/140', '1/45', '2/85', '1/42', '1/40', '1/36', '1/30', '1/25', '1/20', '1/16', '1/12', '1/10', '1/8', '1/6', '1/5', '1/4', '3/10', '1/3', '2/5', '1/2', '3/5', '3/4', '1', '3/2', '2', '3', '4', '6', '9', '16', '25', '100', '400', '10000']
P('=== x667 S4 scan eps=%+d theory %s: homogeneous sector (216 dims, 4 blocks); exact pencil vs frozen' % (eps, theory))
P('columns: rho | c | exact: deg, #z~<0 (oscillatory, u_box > 5/4), #z~>0, #z~=0, #complex | frozen: deg, #u>0, #u<0 | complex roots z~ (float) [block]')
for g in grid:
    rho = Fr(g); cval = S.cval(rho)
    tot = [0, 0, 0, 0, 0]; totf = [0, 0, 0]; cx = []; sing = False; mm = 1
    for key in sorted(S.blocks):
        idx = S.blocks[key]
        Qe = S.charpoly(idx, rho, cval, True); Qf = S.charpoly(idx, rho, cval, False)
        re_ = s4lib.root_counts(Qe); rf = s4lib.root_counts(Qf)
        if re_ is None or rf is None: sing = True; continue
        tot[0] += re_['deg']; tot[1] += re_['neg']; tot[2] += re_['pos']; tot[3] += re_['zero']; tot[4] += re_['cplx']; mm = max(mm, re_['maxmult'])
        totf[0] += rf['deg']; totf[1] += rf['neg']; totf[2] += rf['pos']
        assert rf['cplx'] == 0
        if re_['cplx']:
            for (pf, mult, nneg, npos, nc) in re_['facs']:
                if nc:
                    rr = s4lib.complex_roots(pf)
                    cx.append(('%s%s' % ('O13' if key[0] == 0 else 'PT-odd', 'k' if key[1] == 0 else 'p'), [('%.6g%+.3gj' % (r.real, r.imag)) for r in (rr or []) if r.imag > 0]))
    P('%8s | %10s | %2d %2d %2d %d %2d | %2d %2d %2d | %s%s' % (g, cval, tot[0], tot[1], tot[2], tot[3], tot[4], totf[0], totf[1], totf[2], cx if cx else '-', '  SINGULAR BLOCK' if sing else ''))
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s4_scan_eps%d_%s.txt' % (eps, theory), 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
