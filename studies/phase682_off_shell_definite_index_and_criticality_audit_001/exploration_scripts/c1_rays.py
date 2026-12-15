#!/usr/bin/env python3
"""x682 C: index of each block as a function of kappa along rays T = t*T0. FLOAT (route 1; route 2 cross-check flagged).
usage: c1_rays.py r"""
import sys, pickle, glob, numpy as np, lib682
r = float(sys.argv[1]); F = lib682.Fam(r); rng = np.random.default_rng(7)
kaps = [-1000, -100, -30, -12, -8, -5, -3, -2, -1, -0.5, -0.1, 0.1, 0.5, 1, 2, 3, 5, 8, 12, 30, 100, 1000]
rays = {}
sc = F.B[2]['sc']
rays['random direction, equilibrated unit norm'] = (lambda v: sc * v / np.linalg.norm(v))(rng.normal(size=59))
try:
    rows = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/chk/681/search_0_1_1.0_1.pkl', 'rb'))
    if r == 0: rays['a critical point of r=0 at kappa=1 (verifier search, first stored), |x|=%.3g' % np.linalg.norm(rows[0]['T'] / sc)] = rows[0]['T']
except Exception as e: print(e)
for f in sorted(glob.glob(lib682.HERE + 'a1_r%g_free_s2.pkl' % r)):
    res = pickle.load(open(f, 'rb'))
    for (b, sg), lst in sorted(res.items()):
        if lst[0] is not None and min(lst[0][2]) == 0 and sg == 1: rays['definite point of block %d (found at kappa=%.4g), |x|=%.3g' % (b, lst[0][1], np.linalg.norm(lst[0][0] / sc))] = lst[0][0]
for nm, T0 in rays.items():
    print('\nRAY: T0 = %s ; member r = %g ; entries: index (+,-) per block 0..3 ; * = route 1 and route 2 disagree or near-singular' % (nm, r))
    for t in (0.0, 0.3, 1.0, 3.0, 10.0):
        print('  t = %g' % t)
        for kap in kaps:
            cells = []
            for b in range(4):
                (i1, e1, e2) = F.index(b, t * T0, kap); i2 = F.index2(b, t * T0, kap)[0]
                cells.append('%2d,%2d%s' % (i1[0], i1[1], ' ' if i1 == i2 and min(e1, e2) > 1e-9 else '*'))
            print('     kappa %7g : %s   minority %s' % (kap, '  '.join(cells), [min(int(c[:2]), int(c[3:5])) for c in cells]))
