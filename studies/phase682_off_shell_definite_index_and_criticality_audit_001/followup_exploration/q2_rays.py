#!/usr/bin/env python3
"""x683 Q2 (second method): MAPPING of the two-parameter solution sheet around each start. FLOAT. From each zero, NDIR tangent directions (equally spaced angles in an
orthonormal basis of the tangent plane, the basis metric being the equilibrated one on (x, kappa, r)); each ray is continued by predictor-corrector with the direction
transported (projected onto the new tangent plane and renormalised), all four block indices evaluated at every accepted point (route 1). Recorded per ray: smallest
minority count of every block with the point, end reason. Residual max|G| < 1e-12 (equilibrated) after each corrector.
usage: q2_rays.py startsfile first count stride tag [ndir] [maxsteps]"""
import sys, pickle, time, numpy as np, lib683
FR = lib683.FamR(); starts = pickle.load(open(sys.argv[1], 'rb')); first = int(sys.argv[2]); cnt = int(sys.argv[3]); stride = int(sys.argv[4]); tag = sys.argv[5]
NDIR = int(sys.argv[6]) if len(sys.argv) > 6 else 8; maxsteps = int(sys.argv[7]) if len(sys.argv) > 7 else 300
def correct(y):
    for it in range(10):
        g = FR.G(y)
        if np.abs(g).max() < 1e-12: return y, True, it
        dy = np.linalg.lstsq(FR.Jy(y), g, rcond=None)[0]; y = y - dy
        if not np.isfinite(y).all() or np.abs(dy).max() > 1e3: return y, False, it
    return y, False, 10
def tplane(y):
    u, s, vt = np.linalg.svd(FR.Jy(y)); return vt[59:], s[58] / s[0]
out = []; t0 = time.time(); gmin = [99] * 4; gat = [None] * 4; ends = {}
for si in range(first, min(len(starts), first + cnt * stride), stride):
    st = starts[si]; y0 = np.concatenate([st['T'] / FR.sc, [st['kap'], st['r']]]); y0, ok, _ = correct(y0)
    if not ok: print('start %d: corrector failed' % si); continue
    N0, s0 = tplane(y0); rec = dict(start=si, src=st['src'], y0=y0, mins=[99] * 4, at=[None] * 4, ends=[], npts=0, definite=[])
    for a in range(NDIR):
        th = 2 * np.pi * a / NDIR; d = np.cos(th) * N0[0] + np.sin(th) * N0[1]; y = y0.copy(); h = 0.05; steps = 0; end = 'step limit'
        while steps < maxsteps:
            yn, ok, its = correct(y + h * d)
            if not ok or np.linalg.norm(yn - y) > 2 * h:
                h *= 0.5
                if h < 1e-6: end = 'step underflow'; break
                continue
            Nn, sm = tplane(yn); dn = Nn.T @ (Nn @ d); nd = np.linalg.norm(dn)
            if nd < 0.5 and h > 1e-4: h *= 0.5; continue
            if nd < 1e-3: end = 'direction lost (fold of the sheet in this direction)'; break
            y = yn; d = dn / nd; steps += 1
            if its <= 2: h = min(h * 1.5, 0.05 * (1 + np.linalg.norm(y[59:]) + 0.2 * np.linalg.norm(y[:59])))
            I = FR.indices(FR.sc * y[:59], y[59], y[60])
            for b in range(4):
                if min(I[b][1], I[b][2]) < 1e-9: continue
                mn = min(I[b][0])
                if mn < rec['mins'][b]: rec['mins'][b] = mn; rec['at'][b] = (y.copy(), I[b][0], min(I[b][1], I[b][2]), sm)
                if mn == 0: rec['definite'].append((b, y.copy(), I[b][0]))
            if sm < 1e-9: end = 'singular point (smin/smax %.1e, r %.4f)' % (sm, y[60]); break
            if abs(abs(y[60]) - 1) < 2e-3: end = 'degenerate member |r| -> 1'; break
            if np.abs(y[:59]).max() > 1e3: end = 'run-off |x|'; break
            if abs(y[59]) > 300: end = 'run-off kappa'; break
            if abs(y[60]) > 30: end = 'run-off r'; break
        rec['ends'].append(end.split(' (')[0]); rec['npts'] += steps; ends[end.split(' (')[0]] = ends.get(end.split(' (')[0], 0) + 1
    for b in range(4):
        if rec['mins'][b] < gmin[b]: gmin[b] = rec['mins'][b]; gat[b] = (si, rec['at'][b])
    out.append(rec)
    print('start %d (%s kappa %.3g r %.3g): %d points on %d rays; smallest minority (p,P+) %d (p,P-) %d (k,P+) %d (k,P-) %d at (kappa,r) %s ; definite hits %d ; running min %s [%.0fs]%s' % (
        si, st['src'], y0[59], y0[60], rec['npts'], NDIR, *rec['mins'], ['(%.3g,%.3g)' % (a[0][59], a[0][60]) if a else None for a in rec['at']], len(rec['definite']), gmin, time.time() - t0, '  *** DEFINITE ON-SHELL ***' if rec['definite'] else '')); sys.stdout.flush()
    pickle.dump(dict(out=out, gmin=gmin, gat=gat, ends=ends), open(lib683.HERE + 'q2rays_%s.pkl' % tag, 'wb'))
print('DONE: starts %d ; smallest minority per block (p,P+) %d (p,P-) %d (k,P+) %d (k,P-) %d ; ray ends %s' % (len(out), *gmin, ends))
for b in range(4):
    if gat[b]: y = gat[b][1][0]; print('   %s: minority %d index %s at kappa %.6g r %.6g |x|max %.3g (start %d) margin %.1e' % (lib683.NM[b], gmin[b], gat[b][1][1], y[59], y[60], np.abs(y[:59]).max(), gat[b][0], gat[b][1][2]))
