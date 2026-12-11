"""FLOAT exploration only (labelled): spectrum of N = sigma^-1 Mhat for several readings / momenta. Enters no verdict."""
import numpy as np, lib, sys
from lib import *
lib.selfcheck()
Cp = find_C(1); Cm = find_C(-1)
print('C+ found', Cp is not None, ' C- found', Cm is not None)
for nm, C in (('C+', Cp), ('C-', Cm)):
    if C is None: continue
    print(nm, 'adj(Om) = -Om:', np.array_equal(cadj(OM, C), -OM), ' adj(gamma_a)=', set(int((cadj(G[a], C) * G[a]).sum() // (128 * ETA[a])) for a in range(14)))
def spec(T, Tadj, p, label, parts=(1, 1, 1)):
    S = sigma(p).astype(float)
    ZZ, ZN, NZb = mass_blocks(T, Tadj)
    M = (parts[0] * ZZ + parts[1] * ZN + parts[2] * NZb).astype(float)
    N = np.linalg.solve(S, M)
    ev = np.linalg.eigvals(N)
    pp = sum(ETA[a] * p[a] * p[a] for a in range(14))
    big = ev[np.abs(ev) > 1e-3 * max(1, np.abs(ev).max())]
    sq = np.round((big ** 2) * pp, 3)
    vals, cnt = np.unique(sq, return_counts=True)
    print('%-40s p.p=%4d rank M %4d  #|n|>tol: %4d  max|n| %.4g  n^2*p.p (value: mult): %s' % (label, pp, np.linalg.matrix_rank(M), big.size, np.abs(ev).max(), dict(zip(vals.tolist()[:12], cnt.tolist()[:12]))))
    return ev
ps = {'e0(5,+)': [1] + [0] * 13, 'e1(5,-)': [0, 1] + [0] * 12, 'S12(9,+)': [0] * 7 + [1] + [0] * 6, 'S01(9,-)': [0] * 4 + [1] + [0] * 9,
      'mix e0+2*S12': [1] + [0] * 6 + [2] + [0] * 6, 'mix 2e1+S12+3D0': [0, 2] + [0] * 5 + [1, 0, 0, 3, 0, 0, 0]}
for s in (1,):
    T = T_chiral(s)
    for epsC in (1, -1):
        Tadj = [epsC * t for t in T]
        for nm, p in ps.items():
            spec(T, Tadj, p, 'chiral s=%+d epsC=%+d %s' % (s, epsC, nm))
    Tt = [t.T.copy() for t in T]
    spec(T, Tt, ps['e0(5,+)'], 'chiral s=+1 R-T transpose e0')
    spec(T, Tt, ps['mix e0+2*S12'], 'chiral s=+1 R-T transpose mix')
    spec(T, T, ps['mix e0+2*S12'], 'chiral, ZZ only', (1, 0, 0))
    spec(T, T, ps['mix e0+2*S12'], 'chiral, ZZ+NZ only', (1, 0, 1))
    spec(T, T, ps['mix e0+2*S12'], 'chiral, ZN only', (0, 1, 0))
    spec(T, T, ps['mix e0+2*S12'], 'chiral, ZN+NZ', (0, 1, 1))
    spec(T, T, ps['mix e0+2*S12'], 'chiral, ZN+ZZ', (1, 1, 0))
T = T_plain()
for epsC in (1, -1):
    for nm, p in ps.items():
        spec(T, [epsC * t for t in T], p, 'plain two-way epsC=%+d %s' % (epsC, nm))
