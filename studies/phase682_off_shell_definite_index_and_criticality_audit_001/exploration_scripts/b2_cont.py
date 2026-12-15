#!/usr/bin/env python3
"""x682 B (on-shell directed search): pseudo-arclength continuation in kappa of zeros of G on the stable subspace, member r fixed. FLOAT.
Starts: critical points stored by the verifier's search (inherited pickles, r = 0) or by this directory's own Newton search (other r).
Along each branch (both directions) the four block indices are evaluated at every accepted point (route 1); recorded: the smallest minority count
per block, the kappa where it occurs, and any definite block. Equilibrated coordinates x = T/sc, residual G/sc.
usage: b2_cont.py r startpickle first count kmax maxsteps outtag"""
import sys, pickle, time, numpy as np, lib682
r = float(sys.argv[1]); pk = sys.argv[2]; first = int(sys.argv[3]); cnt = int(sys.argv[4]); kmax = float(sys.argv[5]); maxsteps = int(sys.argv[6]); tag = sys.argv[7]
F = lib682.Fam(r); sc = F.B[2]['sc']; m = 59
c = F.cW / sc; D = F.DW * sc[None, :] / sc[:, None]; Q = np.einsum('kij,i,j->kij', F.QW, sc, sc) / sc[:, None, None]
def G(y): x = y[:m]; return c + D @ x + (Q @ x) @ x + y[m] * x
def Jy(y):
    x = y[:m]; J = np.empty((m, m + 1)); J[:, :m] = D + 2 * (Q @ x) + y[m] * np.eye(m); J[:, m] = x; return J
def tangent(y, prev=None):
    J = Jy(y); u, s, vt = np.linalg.svd(J); t = vt[-1]
    if prev is not None and t @ prev < 0: t = -t
    return t, s[-1]
def idx(y): return [F.index(b, sc * y[:m], y[m]) for b in range(4)]
rows = pickle.load(open(pk, 'rb')); kap0 = float(sys.argv[8]) if len(sys.argv) > 8 else None
out = []; t0 = time.time(); glob_min = [99] * 4; ndefpts = 0
for n_, row in enumerate(rows[first:first + cnt]):
    T0 = row['T']; k0 = row.get('kap', kap0); y0 = np.concatenate([T0 / sc, [k0]])
    rec = dict(start=first + n_, kap0=k0, minmin=[99] * 4, at=[None] * 4, definite=[], steps=0, krange=[k0, k0], end=[])
    for direction in (+1, -1):
        y = y0.copy(); t, _ = tangent(y); t = t * direction * np.sign(t[m] if t[m] != 0 else 1.0); h = 0.02; st = 0
        while st < maxsteps:
            yp = y + h * t; ok = False
            for itn in range(8):                       # corrector: Newton on [G ; t.(y - yp)] = 0
                A = np.vstack([Jy(yp), t[None]]); rhs = np.concatenate([G(yp), [t @ (yp - y) - h]])
                try: dy = np.linalg.solve(A, rhs)
                except np.linalg.LinAlgError: break
                yp = yp - dy
                if np.linalg.norm(dy) < 1e-11 * (1 + np.linalg.norm(yp)): ok = True; break
            if not ok or itn > 5:
                h *= 0.5
                if h < 1e-7: rec['end'].append('step underflow'); break
                continue
            tn, smin = tangent(yp, t)
            if tn @ t < 0.9 and h > 1e-5: h *= 0.5; continue
            y, t = yp, tn; st += 1
            if itn <= 2: h = min(h * 1.5, 0.04 * (1 + 0.2 * abs(y[m])))
            I = idx(y)
            for b in range(4):
                mn = min(I[b][0])
                if min(I[b][1], I[b][2]) < 1e-10: continue
                if mn < rec['minmin'][b]: rec['minmin'][b] = mn; rec['at'][b] = (float(y[m]), I[b][0], float(np.linalg.norm(y[:m])))
                if mn == 0: rec['definite'].append((b, y.copy(), I[b][0], I[b][1], I[b][2])); ndefpts += 1
            rec['krange'] = [min(rec['krange'][0], y[m]), max(rec['krange'][1], y[m])]
            if abs(y[m]) > kmax: rec['end'].append('kappa limit'); break
            if np.linalg.norm(y[:m]) > 1e4: rec['end'].append('norm limit'); break
        else: rec['end'].append('step limit')
        rec['steps'] += st
    out.append(rec); glob_min = [min(a, b_) for a, b_ in zip(glob_min, rec['minmin'])]
    if n_ % 10 == 9 or n_ == cnt - 1 or rec['definite']:
        print('branch %d (kappa0 %g): steps %d kappa range [%.3g, %.3g] ends %s min minority per block %s at kappa %s ; definite hits %d || running min %s, definite points so far %d (%.0fs)' % (
            first + n_, k0, rec['steps'], rec['krange'][0], rec['krange'][1], rec['end'], rec['minmin'], ['%.3g' % a[0] if a else None for a in rec['at']], len(rec['definite']), glob_min, ndefpts, time.time() - t0)); sys.stdout.flush()
pickle.dump(out, open(lib682.HERE + 'b2_r%g_%s.pkl' % (r, tag), 'wb'))
print('DONE r %g: branches %d ; smallest minority count per block along all branches %s ; branches with a definite block: %d' % (r, len(out), glob_min, sum(1 for o in out if o['definite'])))
