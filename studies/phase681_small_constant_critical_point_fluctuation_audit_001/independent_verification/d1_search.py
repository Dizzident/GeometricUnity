#!/usr/bin/env python3
"""VERIFIER 681 item 4: additional multi-start damped Newton on the stable subspace W (59 coordinates), float64, route-B tables.
For every distinct zero: float block inertias, kernel compression, index; flags: new w.r.t. the study's list (matched by action density and norm).
A SEARCH, not a classification.   usage: d1_search.py rtag kappa seed nstarts"""
import sys, json, pickle, time, numpy as np
import lib681
tag, ks, seed, nst = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]); kap = float(ks)
M = lib681.Member(tag); d = json.load(open(lib681.G679)); piv = d['wIndexG']; m = len(piv)
cW, DW, QW = M.restrict(piv)
# stability of W for this member (float check): components outside W vanish at a random T in W
rng = np.random.default_rng(1000 + seed)
T216 = np.zeros(M.n); T216[piv] = rng.normal(size=m)
Fv = M.cf + M.Df @ T216 + np.einsum('kil,i,l->k', M.Qf, T216, T216) + kap * T216
out = np.setdiff1d(np.arange(M.n), piv); print('W stable for this member (max |F| outside W at a random T in W): %.2e' % np.abs(Fv[out]).max())
def F(T): return cW + DW @ T + np.einsum('kil,i,l->k', QW, T, T) + kap * T
def Jm(T): return DW + 2 * np.einsum('kil,l->ki', QW, T) + kap * np.eye(m)
sols = []; conv = 0; t0 = time.time()
for trial in range(nst):
    mode = trial % 3
    if mode == 0: sc = 10 ** rng.uniform(-2, 0.7); T = rng.normal(size=m) * sc * rng.random(m)          # phase679's distribution
    elif mode == 1: sc = 10 ** rng.uniform(-1, 0.5); T = rng.normal(size=m) * sc                           # isotropic
    else: sc = 10 ** rng.uniform(-1, 0.6); T = rng.normal(size=m) * sc * (rng.random(m) < 0.3)             # sparse
    ok = False
    for it in range(120):
        Fv = F(T); nf = np.abs(Fv).max()
        if nf < 1e-11 * (1 + np.abs(T).max() ** 2 * 100): ok = True; break
        try: dT = np.linalg.solve(Jm(T), Fv)
        except Exception: break
        lam_ = 1.0
        while lam_ > 1e-4 and np.abs(F(T - lam_ * dT)).max() > nf * (1 - 0.1 * lam_): lam_ *= 0.5
        T = T - lam_ * dT
        if not np.isfinite(T).all() or np.abs(T).max() > 1e4: break
    if ok:
        T, ok2 = lib681.newton_float(cW, DW, QW, T, kap, it=8)
        if not ok2: continue
        conv += 1
        if all(np.abs(T - s).max() > 1e-6 for s in sols): sols.append(T.copy())
print('r tag %s kappa %s seed %d: %d starts, converged %d, distinct zeros %d (%.0fs)' % (tag, ks, seed, nst, conv, len(sols), time.time() - t0)); sys.stdout.flush()
J = json.load(open(lib681.REPO + 'phase681_small_constant_critical_point_fluctuation_audit_001/output/small_constant_critical_point_fluctuation_audit.json'))['tables']['criticalPoints']
rj = {'0_1': '0', '1_2': '1/2', '2_1': '2'}[tag]; cand = [c for c in J if c['r'] == rj and c['kappa'] == str(int(kap))]
rows = []
Pin = {}
for b in range(4):
    ix = [i for i in range(M.n) if M.blk[i] == b]; e = np.linalg.eigvalsh(M.Pf[np.ix_(ix, ix)]); Pin[b] = (int((e > 0).sum()), int((e < 0).sum()))
for T in sols:
    T216 = np.zeros(M.n); T216[piv] = T; PT = M.Pf @ T216
    I = PT @ M.cf + 0.5 * PT @ (M.Df @ T216) + PT @ np.einsum('kil,i,l->k', M.Qf, T216, T216) / 3 + 0.5 * kap * PT @ T216
    known = [c['point'] for c in cand if abs(float(c['actionDensityAtCentre']) - I) < 1e-8 * (1 + abs(I)) and abs(c['coordinateNorm'] - np.linalg.norm(T)) < 1e-5]
    fi = lib681.float_index(M, T216, kap)
    sv = np.linalg.svd(Jm(T), compute_uv=False)
    rows.append(dict(T=T, I=I, norm=np.linalg.norm(T), known=known, idx={b: fi[b][2] for b in range(4)}, inK={b: fi[b][0] for b in range(4)}, mineig=min(min(fi[b][3], fi[b][4]) for b in range(4)), smin=sv[-1],
                     minority=min(min(fi[b][2]) for b in range(4)), difP=sum(fi[b][0] != Pin[b] for b in range(4))))
pickle.dump(rows, open('/tmp/claude-1000/s/072839315055/scratchpad/chk/681/search_%s_%s_%d.pkl' % (tag, ks, seed), 'wb'))
new = [r_ for r_ in rows if not r_['known']]
print('zeros already in the study list: %d ; NEW: %d ; definite blocks among all zeros: %d ; minority count histogram (min over blocks of min(index+,index-)): %s' % (
    len(rows) - len(new), len(new), sum(1 for r_ in rows for b in range(4) if min(r_['idx'][b]) == 0), sorted({k: sum(1 for r_ in rows if r_['minority'] == k) for k in set(r_['minority'] for r_ in rows)}.items())))
print('zeros with K0 inertia equal to the pairing on all four blocks: %d ; smallest |eig| (K0 or kernel compression) over zeros: %.2e ; smallest singular value of the W-Jacobian: %.2e ; norm range %.3f - %.3f' % (
    sum(1 for r_ in rows if r_['difP'] == 0), min(r_['mineig'] for r_ in rows) if rows else float('nan'), min(r_['smin'] for r_ in rows) if rows else float('nan'), min(r_['norm'] for r_ in rows) if rows else 0, max(r_['norm'] for r_ in rows) if rows else 0))
for r_ in sorted(rows, key=lambda r_: r_['minority'])[:5]:
    print('   nearest to definite: I %.10f norm %.4f known %s index per block (p,P+),(p,P-),(k,P+),(k,P-): %s mineig %.2e' % (r_['I'], r_['norm'], r_['known'], [r_['idx'][b] for b in range(4)], r_['mineig']))
