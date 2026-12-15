#!/usr/bin/env python3
"""VERIFIER 681 item 2 (route B, high precision): for chosen stored guesses: Newton in mpmath (70 digits) with exact rational tables,
dyadic rounding to 160 bits, EXACT K0 and P A_I at that rational point, exact inertia (Bareiss minors after integer congruence),
exact kernel of P A_I, exact inertia of the compression, index; z = sig~^2 at 50 digits; comparison with the study's table.
usage: b3_hp.py kappa idx [idx ...]"""
import sys, json, time, numpy as np, mpmath as mp
from fractions import Fraction as Fr
import lib681
t0 = time.time()
M = lib681.Member('0_1'); d = json.load(open(lib681.G679)); piv = d['wIndexG']
J = json.load(open(lib681.REPO + 'phase681_small_constant_critical_point_fluctuation_audit_001/output/small_constant_critical_point_fluctuation_audit.json'))['tables']['criticalPoints']
name = {1: 'p,P-', 0: 'p,P+', 2: 'k,P+', 3: 'k,P-'}
ks = sys.argv[1]; kap = Fr(ks); kj = str(int(float(ks)))
for a in sys.argv[2:]:
    n_ = int(a); z = d['multiStartZeros'][ks][n_]
    Tm, last, res = lib681.newton_mp(M, piv, z, kap, dps=70)
    Tq = lib681.to_dyadic(Tm, 160)
    T216 = [Fr(0)] * M.n
    for i, p in enumerate(piv): T216[p] = Tq[i]
    rx = max(abs(x) for x in M.Fx(T216, kap))
    # action density exact at the rational point
    PT = [sum(M.P[i][j] * T216[j] for j in range(M.n) if M.P[i][j] != 0 and T216[j] != 0) for i in range(M.n)]
    DT = [sum(M.D[i][j] * T216[j] for j in range(M.n) if T216[j] != 0) for i in range(M.n)]
    QT = [sum(co * T216[a_] * T216[b_] for (a_, b_), co in M.Q[k].items() if T216[a_] != 0 and T216[b_] != 0) for k in range(M.n)]
    I = sum(PT[i] * (M.c[i] + DT[i] / 2 + QT[i] / 3 * 1 + kap * T216[i] / 2) for i in range(M.n))
    # NOTE: cubic term of the action is (1/3) <T, O(T^T)>, gradient N/3 = Q here (Q = N/3), so c3/3 = <T, Q(T,T)> ... /1 ; Euler: <T,N(T)> = 3 c3 => c3/3 = <T,N/3(T)>/3 = <T,Q>/3 ... see print
    If = float(I)
    cands = [c for c in J if c['r'] == '0' and c['kappa'] == kj and abs(float(c['actionDensityAtCentre']) - If) < 1e-9 * (1 + abs(If))]
    c = cands[0] if len(cands) == 1 else None
    print('=== r = 0 kappa = %s stored guess #%d : Newton last |dT| %.1e, mp residual %.1e ; EXACT residual of the 216-system at the 160-bit rational point %.2e ; action density %.15f ; study entry %s (its value %s)' % (
        ks, n_, float(last), float(res), float(rx), If, c['point'] if c else None, c['actionDensityAtCentre'] if c else None))
    K0, PA = M.K0x(T216, kap)
    tn = tp = tr = 0
    for b in (1, 0, 2, 3):
        ix = [i for i in range(M.n) if M.blk[i] == b]
        r_ = lib681.block_analysis(K0, PA, ix)
        jb = [x for x in c['blocks'] if x['block'] == name[b]][0] if c else None
        same = jb and list(r_['inK'][:2]) == jb['inertiaK0'] and list(r_['inZ'][:2]) == jb['inertiaOnKernel'] and list(r_['index']) == jb['index']
        samez = jb and (r_['zneg'], r_['zpos'], r_['znonreal']) == (jb['negativeZ'], jb['positiveZ'], jb['nonRealZ'])
        tn += r_['zneg']; tp += r_['zpos']; tr += r_['znonreal']
        print('  block %s n %d rank A %d : EXACT inertia K0 %s, on kernel %s, index %s (mp inertia of S: %s) ; z: neg %d pos %d nonreal %d (pair gap %.1e) ; min |eig K0| %.3e || study: K0 %s ker %s index %s z (%d,%d,%d) || inertia/index agree: %s ; z counts agree: %s' % (
            name[b], r_['n'], r_['rankA'], r_['inK'], r_['inZ'], r_['index'], r_['inS_mp'], r_['zneg'], r_['zpos'], r_['znonreal'], r_['pairgap'], r_['minabs_eigK'],
            jb and jb['inertiaK0'], jb and jb['inertiaOnKernel'], jb and jb['index'], jb['negativeZ'] if jb else -1, jb['positiveZ'] if jb else -1, jb['nonRealZ'] if jb else -1, same, samez))
    print('  totals z: negative %d positive %d non-real %d of %d  (%.0fs)' % (tn, tp, tr, tn + tp + tr, time.time() - t0)); sys.stdout.flush()
