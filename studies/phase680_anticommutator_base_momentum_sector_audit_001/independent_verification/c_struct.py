#!/usr/bin/env python3
"""VERIFIER c_struct: T-independent structure for members r: closure, symmetry, shifts, N = rank A_nu, kernels, compressions,
float inertia of G, of G on ker A_nu(r) and of C_s-control K0 = C_s + kappa G.   usage: c_struct.py side"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np
import vlib
from vlib import member, SECN
side = sys.argv[1]; t0 = time.time()
def P(*a):
    print(' '.join(str(z) for z in a)); sys.stdout.flush()
d = vlib.load(side); sec = d['sec']; par = d['par']; t3 = d['t3']; Gi = d['Gi'].astype(object); n = len(sec)
P('=== side', side, 'dims', [int((sec == s).sum()) for s in range(4)])
def off(M, lab): return int(np.count_nonzero((M != 0) & (lab[:, None] != lab[None, :])))
def on(M, lab): return int(np.count_nonzero((M != 0) & (lab[:, None] == lab[None, :])))
P('G symmetric', bool((Gi == Gi.T).all()), 'couples sectors:', off(Gi, sec), 'couples parities:', off(Gi, par))
store = {}
for r in [Fr(0), Fr(1, 2), Fr(-1, 2), Fr(2), Fr(-2)]:
    F = {nm: member(d, nm, r, side) for nm in ('A', 'AI', 'B', 'C', 'CK')}
    A, dA = F['A']; AI, dAI = F['AI']; B, dB = F['B']; Cm, dC = F['C']; CK, dCK = F['CK']
    P('--- r =', r, ' (rT = %s)' % vlib.rT_of(side, r))
    P('  antisymmetric A_nu, A_I, B:', bool((A == -A.T).all()), bool((AI == -AI.T).all()), bool((B == -B.T).all()),
      '; entries coupling different sectors: ', {nm: off(F[nm][0], sec) for nm in F},
      '; entries preserving Clifford parity:', {nm: on(F[nm][0], par) for nm in F}, '; B preserving index-3 parity:', on(B, t3))
    # shifts: (C+CK) - (C+CK)^t = al_nu A_nu + al_I A_I
    L = dC * dCK // math.gcd(dC, dCK)
    Ct = Cm * (L // dC) + CK * (L // dCK)          # (C + C_K) * L
    X = Ct - Ct.T
    # test al_nu = 4, al_I = -2 on all entries:  X/L = 4 A/dA - 2 AI/dAI
    lhs = X * (dA * dAI); rhs = A * (4 * L * dAI) - AI * (2 * L * dA)
    ok = bool((lhs == rhs).all())
    P('  (C+C_K) - (C+C_K)^t = 4 A_nu - 2 A_I on all %d entries: %s' % (n * n, ok))
    # C_s = C + C_K - 2 A_nu + A_I  (common den Ls)
    Ls = L * dA * dAI
    Cs = Ct * (dA * dAI) - A * (2 * L * dAI) + AI * (L * dA)
    P('  C_s symmetric:', bool((Cs == Cs.T).all()), ' couples sectors:', off(Cs, sec))
    store[r] = dict(A=A, dA=dA, AI=AI, dAI=dAI, B=B, dB=dB, Cs=Cs, dCs=Ls)
    Ntot = 0; ktot = 0
    for s in range(4):
        ix = np.nonzero(sec == s)[0]; ns = len(ix)
        As = A[np.ix_(ix, ix)]
        kz = vlib.exact_kernel(As)
        if kz is None: P('   sector', SECN[s], 'KERNEL RECONSTRUCTION FAILED'); continue
        Z, rk = kz
        r2 = vlib.rank_obj(As, vlib.P2)
        exact = (Z.shape[1] + rk == ns) and r2 == rk
        Bz = Z.T.dot(B[np.ix_(ix, ix)]).dot(Z); AIz = Z.T.dot(AI[np.ix_(ix, ix)]).dot(Z); Cz = Z.T.dot(Cs[np.ix_(ix, ix)]).dot(Z)
        Gs = Gi[np.ix_(ix, ix)]; Gz = Z.T.dot(Gs).dot(Z)
        fG = vlib.inertia_float(Gs); fGz = vlib.inertia_float(Gz)
        P('   %s dim %d: rank A_nu = %d (mod P1, P2 equal: %s; verified integer kernel dim %d; EXACT: %s) ; compressions to ker: B=0 %s, A_I=0 %s, C_s=0 %s ; rank G_zz mod p %d/%d' % (
            SECN[s], ns, rk, r2 == rk, Z.shape[1], exact, not Bz.any(), not AIz.any(), not Cz.any(), vlib.rank_obj(Gz), Z.shape[1]))
        P('        [float] inertia G %s (min|ev| %.2e) ; G on ker A_nu %s (min|ev| %.2e) ; difference (%d,%d)' % (fG[:2], fG[2], fGz[:2], fGz[2], fG[0] - fGz[0], fG[1] - fGz[1]))
        store[r][s] = dict(ix=ix, Z=Z, rk=rk)
        Ntot += rk; ktot += Z.shape[1]
    P('  N total = %d ; kernel total = %d ; (%.0fs)' % (Ntot, ktot, time.time() - t0))
pickle.dump(store, open(vlib.W + 'struct_%s.pkl' % side, 'wb'))
P('done %.0fs' % (time.time() - t0))
