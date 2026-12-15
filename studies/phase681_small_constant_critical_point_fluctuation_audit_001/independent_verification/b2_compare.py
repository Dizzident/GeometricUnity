#!/usr/bin/env python3
"""VERIFIER 681 item 2: float (route B tables) block inertias / kernel inertias / index for ALL stored phase679 guesses (r = 0, kappa 5, 1, 0)
compared with the study's output table criticalPoints (origin phase679). Matching by action density."""
import sys, json, numpy as np
import lib681
M = lib681.Member('0_1'); d = json.load(open(lib681.G679)); piv = d['wIndexG']
cW, DW, QW = M.restrict(piv)
J = json.load(open(lib681.REPO + 'phase681_small_constant_critical_point_fluctuation_audit_001/output/small_constant_critical_point_fluctuation_audit.json'))['tables']['criticalPoints']
name = {1: 'p,P-', 0: 'p,P+', 2: 'k,P+', 3: 'k,P-'}
tot = 0; agree = 0; bad = []; nomatch = 0; weak = []
for ks, kj in (('5.0', '5'), ('1.0', '1'), ('0.0', '0')):
    kap = float(ks); cand = [c for c in J if c['r'] == '0' and c['kappa'] == kj]
    for n_, z in enumerate(d['multiStartZeros'][ks]):
        T, ok = lib681.newton_float(cW, DW, QW, np.array(z, float), kap)
        T216 = np.zeros(M.n); T216[piv] = T; PT = M.Pf @ T216
        I = PT @ M.cf + 0.5 * PT @ (M.Df @ T216) + PT @ np.einsum('kil,i,l->k', M.Qf, T216, T216) / 3 + 0.5 * kap * PT @ T216
        m = [c for c in cand if abs(float(c['actionDensityAtCentre']) - I) < 1e-8 * (1 + abs(I)) and abs(c['coordinateNorm'] - np.linalg.norm(T)) < 1e-5]
        if len(m) != 1: nomatch += 1; print('no unique match', ks, n_, I, len(m)); continue
        c = m[0]; fi = lib681.float_index(M, T216, kap)
        for b in range(4):
            jb = [x for x in c['blocks'] if x['block'] == name[b]][0]
            tot += 1
            same = (list(fi[b][0]) == jb['inertiaK0'] and list(fi[b][1]) == jb['inertiaOnKernel'] and list(fi[b][2]) == jb['index'] and fi[b][5] == jb['exponents'])
            agree += same
            if not same: bad.append((c['point'], name[b], fi[b][:3], jb['inertiaK0'], jb['inertiaOnKernel'], jb['index']))
            scale = np.abs(M.Pf[np.ix_([i for i in range(M.n) if M.blk[i] == b], [i for i in range(M.n) if M.blk[i] == b])]).max()
            if min(fi[b][3], fi[b][4]) < 1e-3: weak.append((c['point'], name[b], fi[b][3], fi[b][4]))
print('stored points matched to study entries; blocks compared %d, agreeing in (inertia K0, inertia on kernel, index, rank A) %d ; unmatched points %d' % (tot, agree, nomatch))
print('disagreements:', bad)
print('blocks with smallest |eigenvalue| < 1e-3 in float (inertia needs higher precision):', weak)
