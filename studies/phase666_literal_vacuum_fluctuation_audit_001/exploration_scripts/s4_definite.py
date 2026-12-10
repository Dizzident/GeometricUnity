#!/usr/bin/env python3
"""x667 S4: definiteness of the zero-frequency form  K = B_Cs + x0 B_M  of the exact homogeneous pencil, per block, as a
function of rho (exact inertia of the congruent rational form [[M_ee, C_eo],[C_oe, rho M_oo]]), and of the invariant form G.
If G restricted to a block is definite and K is definite, then ALL roots are real, oscillatory... (see text): the pencil
i w A + K with K definite has only real w, all with the same residue sign.
usage: s4_definite.py eps theory"""
import sys, time
from fractions import Fraction as Fr
import s4lib, cl
t0 = time.time()
eps = int(sys.argv[1]); theory = sys.argv[2] if len(sys.argv) > 2 else 'I'
S = s4lib.Sector(eps, theory)
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x667 S4 definiteness: eps=%+d theory %s' % (eps, theory))
for key in sorted(S.blocks):
    idx = S.blocks[key]
    Gb = [[Fr(S.Gi[i, j]) for j in idx] for i in idx]
    P('block (PT class %d, %s): dim %d ; inertia of the invariant form G: %s' % (key[0], 'k' if key[1] == 0 else 'p', len(idx), cl.inertia_q(Gb)))
def inertia_K(key, rho):
    M, ne = S.matrix(S.blocks[key], rho, S.cval(rho), 0, True)
    return cl.inertia_q(M)
grid = ['1/1000', '1/200', '1/100', '1/64', '1/55', '1/52', '1/50', '1/48', '1/45', '1/42', '1/40', '1/30', '1/20', '1/10', '1/4', '1', '4', '100']
P('inertia of K per block on a grid of rho:')
for g in grid:
    rho = Fr(g)
    P('   rho = %-7s c = %-9s : %s' % (g, S.cval(rho), '  '.join('%s%s:%s' % (k[0], 'k' if k[1] == 0 else 'p', inertia_K(k, rho)) for k in sorted(S.blocks))))
# thresholds by bisection (only meaningful where K is definite for small rho)
P('largest rho with K definite on the block (bisection to 1e-9, exact inertia at rational rho):')
for key in sorted(S.blocks):
    n = len(S.blocks[key])
    lo = Fr(1, 1000); hi = Fr(1, 10)
    il = inertia_K(key, lo); ih = inertia_K(key, hi)
    if not (max(il[0], il[1]) == n): P('   block %s: not definite at rho=1/1000: %s' % (key, il)); continue
    if max(ih[0], ih[1]) == n: P('   block %s: still definite at rho = 1/10' % (key,)); continue
    while hi - lo > Fr(1, 10 ** 9):
        mid = (lo + hi) / 2; im = inertia_K(key, mid)
        if max(im[0], im[1]) == n: lo = mid
        else: hi = mid
    P('   block (PT class %d, %s): K definite (%s) for rho < %.9f ... ; c there = %.6f' % (key[0], 'k' if key[1] == 0 else 'p', 'negative' if il[1] == n else 'positive', float(lo), float(S.cval(lo))))
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s4_definite_eps%d_%s.txt' % (eps, theory), 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
