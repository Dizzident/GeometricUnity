"""x674 s4: FLOAT ONLY (labelled cross-check, enters no verdict): the E3A small-displacement root at kappa = 100 (x672 W-system,
Newton to 1e-15) inserted in the frozen fermionic operator; spectrum of N = sigma^-1 M_T, in the variable
z = n^2 (p.p) (4 kappa)^2 so that it is directly comparable with the exact leading-order ('plain link') numbers."""
import sys, numpy as np, lib
from lib import *
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
kap = 100.0
T = list(np.load('e3a_root_k100.npz')['T'])
Cp = find_C(1).astype(float); Cm = find_C(-1).astype(float)
OMf = OM.astype(float)
lead = [TAU[a] / (4 * kap) * G[a].astype(float) for a in range(14)]
# decomposition of the root: degree-1 coefficients t_a (T_a = t_a gamma_a + rest)
t1 = [np.trace(T[a] @ G[a].astype(float)) / (128 * ETA[a]) for a in range(14)]
P('degree-one part of the root at kappa=100: 4*kappa*t_a =', [float('%.6g' % (4 * kap * x)) for x in t1], ' (leading order: 21 on the 5, 15 on the 9)')
rest = [T[a] - t1[a] * G[a].astype(float) for a in range(14)]
ev_part = [(r + OMf @ r @ OMf) / 2 for r in rest]; odd_part = [(r - OMf @ r @ OMf) / 2 for r in rest]
P('Frobenius norms: degree-one part %.6g ; rest even (chirality preserving, degrees 2,6,10) %.6g ; rest odd (degrees 5,9) %.3g' % (
    np.sqrt(sum(128 * x * x for x in t1)), np.sqrt(sum((e ** 2).sum() for e in ev_part)), np.sqrt(sum((o ** 2).sum() for o in odd_part))))
def spec(Tl, C, p, label):
    Ta = [C.T @ t.T @ C for t in Tl]
    ZZ, ZN, NZb = mass_blocks([np.asarray(t, dtype=float) for t in Tl], Ta)
    S = sigma(p).astype(float)
    N = np.linalg.solve(S, ZZ + ZN + NZb)
    ev = np.linalg.eigvals(N)
    pp = sum(ETA[a] * p[a] * p[a] for a in range(14))
    z = ev ** 2 * pp * (4 * kap) ** 2
    zr = np.sort_complex(np.round(z, 0))
    vals, cnt = np.unique(zr, return_counts=True)
    P('%-34s p.p=%3d  min|n|*4kappa %.4g  #distinct rounded z: %d ; clusters (z: mult) with mult>=32: %s' % (label, pp, np.abs(ev).min() * 4 * kap, len(vals),
      {complex(v) if abs(v.imag) > 0.5 else float(v.real): int(c) for v, c in zip(vals, cnt) if c >= 32}))
    P('      z range: real part [%.1f, %.1f], max |imag| %.1f, number with |imag z| > 1: %d, number with real z < 0: %d' % (z.real.min(), z.real.max(), np.abs(z.imag).max(), int((np.abs(z.imag) > 1).sum()), int((z.real < 0).sum())))
moms = {'e0': [1] + [0] * 13, 'S12': [0] * 7 + [1] + [0] * 6, 'e0+2 S12': [1] + [0] * 6 + [2] + [0] * 6}
for nm, p in moms.items():
    for cn, C in (('C+', Cp), ('C-', Cm)):
        spec(lead, C, p, 'leading plain link %s %s' % (cn, nm))
        spec(T, C, p, 'TRUE root kappa=100 %s %s' % (cn, nm))
        spec([t1[a] * G[a].astype(float) for a in range(14)], C, p, 'root, degree-one part only %s %s' % (cn, nm))
open('out_s4_e3a_float.txt', 'w').write('\n'.join(out) + '\n')
