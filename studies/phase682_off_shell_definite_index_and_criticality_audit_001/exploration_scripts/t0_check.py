import numpy as np, lib682, pickle, glob
B = lib682.base()
# affine-in-r check against the stored member 1/2
for nm in 'cDQA':
    x = B[nm + '0'] + 0.25 * (B[nm + '2'] - B[nm + '0']); print(nm, 'member 1/2 vs affine interpolation of 0 and 2: max dev %.2e (scale %.2e)' % (np.abs(x - B[nm + 'h']).max(), np.abs(x).max()))
for r in (0, 0.5, 2, 3):
    F = lib682.Fam(r); print('r', r, 'asym Theta %.1e, sym PA %.1e' % (F.asymTh, F.asymPA), 'sizes', [b['n'] for b in F.B], 'rank', [b['rk'] for b in F.B], 'svd gap', [('%.1e' % b['sgap'][0], '%.1e' % b['sgap'][1]) for b in F.B])
    T0 = np.zeros(59)
    for kap in (100., 5., 0., -100.):
        print('   T=0 kappa', kap, [F.index(b, T0, kap)[0] for b in range(4)], [F.index2(b, T0, kap)[0] for b in range(4)])
# stored critical points from verifier's search: reproduce the index
F = lib682.Fam(0)
for f in sorted(glob.glob('/tmp/claude-1000/s/072839315055/scratchpad/chk/681/search_0_1_1.0_1.pkl')):
    rows = pickle.load(open(f, 'rb')); bad = 0
    for r_ in rows:
        for b in range(4):
            if F.index(b, r_['T'], 1.0)[0] != tuple(r_['idx'][b]) or F.index2(b, r_['T'], 1.0)[0] != tuple(r_['idx'][b]): bad += 1
    print(f.split('/')[-1], len(rows), 'points; blocks disagreeing with stored index:', bad, '; max |G| %.1e' % max(np.abs(F.G(r_['T'], 1.0)).max() for r_ in rows))
