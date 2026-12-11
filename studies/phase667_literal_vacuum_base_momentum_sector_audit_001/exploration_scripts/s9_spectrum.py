#!/usr/bin/env python3
"""x668 S9 (FLOATING POINT, labelled cross-check / illustration; no verdict rests on it alone):
exponents at the regular singular point xi = 0 and local exponents along the ray.
   exponents: roots s~ of det(s~ A + K0) = 0  <=>  1/s~ = eigenvalue of -K0^-1 A   (N = rank A non-zero eigenvalues)
   local exponents at om: roots of det(s~ A + i om B + K0) (side T: Hermitian structure; side S: same forms)
Classification (relative tolerance 1e-6): oscillatory (s~ imaginary), real, complex.
Krein sign of an oscillatory exponent s~ = i w: sign( w * v^+ (i G A) v ).
Turning points: values of xi = +-om^2 where the number of oscillatory local exponents changes (WKB picture);
compared with the frozen hook shells u_k = rho (c - h_k)(c - h_k+1)/4 of x667 (theory I values of h_k).
usage: s9_spectrum.py side eps theory rho [grid]"""
import sys, time, math
from fractions import Fraction as Fr
import numpy as np, scipy.linalg as sla
import seclib
t0 = time.time()
side = sys.argv[1]; eps = int(sys.argv[2]); theory = sys.argv[3]; rho = Fr(sys.argv[4]); grid = int(sys.argv[5]) if len(sys.argv) > 5 else 0
x0 = math.sqrt(float(rho))
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x668 S9 FLOAT spectrum, side %s eps %+d theory %s rho = %s (x0 = %.6f)' % (side, eps, theory, rho, x0))
hI = {1: -48, 2: Fr(-56, 3), 3: Fr(-128, 3), 4: -24, 5: Fr(-112, 3), 6: Fr(-88, 3), 7: -32, 8: Fr(-104, 3), 9: Fr(-80, 3), 10: -40, 11: Fr(-64, 3), 12: Fr(-136, 3), 13: -16}
def classify(sv, tol=1e-6):
    a = np.abs(sv)
    osc = np.abs(sv.real) < tol * a; rea = np.abs(sv.imag) < tol * a
    return int(osc.sum()), int(rea.sum()), int((~osc & ~rea).sum())
tot = [0, 0, 0]
for s_ in range(4):
    S = seclib.Sec(side, eps, s_, theory); c = float(S.cval(rho)); n = S.n
    G = S.G.astype(float); H = S.Hn.astype(float) / S.Hd; A = S.An.astype(float) / S.Ad; B = S.Bn.astype(float) / S.Bd; Cs = S.Csn.astype(float) / float(S.Csd)
    K0 = Cs + x0 * (H - c * G)
    d = 1.0 / np.sqrt(np.abs(np.diag(K0)))
    K0s = K0 * d[:, None] * d[None, :]; As = A * d[:, None] * d[None, :]; Bs = B * d[:, None] * d[None, :]
    th, V = sla.eig(-np.linalg.solve(K0s, As))
    N = int(np.linalg.matrix_rank(As, tol=1e-9 * np.abs(As).max() * n))
    idx = np.argsort(-np.abs(th))[:N]
    sv = 1.0 / th[idx]; Vv = V[:, idx]
    no, nr, nc = classify(sv)
    tot[0] += no; tot[1] += nr; tot[2] += nc
    # Krein signs for oscillatory ones
    w = sv.imag
    flux = np.real(np.einsum('ij,ij->j', Vv.conj(), (1j * As) @ Vv))
    oscm = np.abs(sv.real) < 1e-6 * np.abs(sv)
    ks = np.sign(w[oscm] * flux[oscm])
    wabs = np.sort(np.abs(w[oscm]))
    P('sector %-22s dim %4d  N = %d : oscillatory %d, real %d, complex %d ; Krein signs sign(w x flux): (+ %d, - %d) ; |w| range [%.4f, %.4f]' % (
        S.name, n, N, no, nr, nc, int((ks > 0).sum()), int((ks < 0).sum()), wabs[0] if len(wabs) else float('nan'), wabs[-1] if len(wabs) else float('nan')))
    if nr: P('      real exponents s~ : %s' % np.array2string(np.sort(sv[np.abs(sv.imag) < 1e-6 * np.abs(sv)].real), precision=4, max_line_width=200))
    if nc: P('      complex exponents s~ : %s' % np.array2string(sv[(~oscm) & ~(np.abs(sv.imag) < 1e-6 * np.abs(sv))][:12], precision=3, max_line_width=220))
    if len(wabs):
        # lowest ten |w| (each +-) and the top cluster against the frozen hook shell
        lw = wabs[::2][:8]
        P('      lowest |w|: %s' % np.array2string(lw, precision=4, max_line_width=200))
        P('      w^2/2 quantiles (compare frozen shells u_j): min %.2f  10%% %.2f  50%% %.2f  90%% %.2f  max %.2f' % tuple(np.quantile(wabs ** 2 / 2, [0, 0.1, 0.5, 0.9, 1.0])))
    if grid:
        # local exponents along the ray
        omax2 = None
        if eps == -1:
            u1 = float(rho) * (c + 48) * (c + 56 / 3) / 4; omax2 = 1.6 * u1
        else: omax2 = 4.0 * float(rho) * (c - 624) ** 2 / 4 + 50
        xs = np.linspace(0.0, omax2, grid + 1)
        cnt = []
        for xi in xs:
            om = math.sqrt(xi)
            F = K0s + 1j * om * Bs
            th2 = sla.eigvals(-np.linalg.solve(F, As.astype(complex)))
            s2 = 1.0 / th2[np.argsort(-np.abs(th2))[:N]]
            cnt.append(classify(s2))
        P('      local exponents along the ray, |xi| = om^2 from 0 to %.1f : (#oscillatory, #real, #complex) at %d grid points:' % (omax2, grid + 1))
        P('        ' + ' '.join('%d/%d/%d' % c_ for c_ in cnt))
        # turning values: where the oscillatory count changes
        ch = [(0.5 * (xs[i] + xs[i + 1]), cnt[i][0], cnt[i + 1][0]) for i in range(grid) if cnt[i][0] != cnt[i + 1][0]]
        P('        changes of the oscillatory count near |xi| = ' + ', '.join('%.1f (%d->%d)' % t_ for t_ in ch[:40]))
    P('      (%.0fs)' % (time.time() - t0))
P('TOTAL: oscillatory %d, real %d, complex %d  (N total 2136)' % tuple(tot))
if eps == -1:
    c = float(seclib.Sec(side, eps, 0, theory).cval(rho))
    P('frozen hook shells (theory I h_k), u_k = rho (c-h_k)(c-h_k+1)/4, k = 1,3,..,11: ' + ', '.join('%.1f' % (float(rho) * (c - float(hI[k])) * (c - float(hI[k + 1])) / 4) for k in (1, 3, 5, 7, 9, 11)))
open(seclib.DIR + 'out_s9_spectrum_%s_eps%d_%s_rho%s%s.txt' % (side, eps, theory, str(rho).replace('/', 'o'), '_grid' if grid else ''), 'w').write('\n'.join(out) + '\n')
