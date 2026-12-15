#!/usr/bin/env python3
"""phase682 porting script (written while porting, NOT part of the x682 exploration): builds input_points_from_exploration.json
for the recorded C# program from the exploration's pickles. Run once; the C# program reads only the JSON.

Every double is written as the exact rational it is ("numerator/denominator", denominator a power of two), next to a decimal
rendering for the reader. Nothing is computed here that enters a verdict: the JSON carries points and the exploration's
own (float or rational) results at them as STORED EXPLORATION DATA, to be compared by the exact program.

Three groups:
  offShell      the 15 off-shell points of the exploration's *_exact.pkl files (T, kappa, member, block, push sign, the
                exploration's rational inertias and index).
  nearCritical  from the penalty-descent pickles b1_*.pkl: per pickle the 'keep' entry with the smallest max|G_k| (definite
                block in float) and the feasible-descent ('fin') entry with the smallest scaled residual; from the constrained
                least-squares pickles sqp_*.pkl: the entry with the smallest scaled residual and the one with the smallest
                max|G_k|.
  onShell       continuation points. The exploration's b2 pickles keep only per-branch summaries (smallest minority count
                per block, the constant where it occurs), not the points. The points are REGENERATED here by re-running the
                exploration's continuation code (function branch() below is b2_cont.py's loop, unchanged in its arithmetic,
                with the accepted points kept) on chosen branches; the re-run is accepted only if it reproduces the stored
                summary of the branch (steps, smallest minority counts, the constants where they occur) exactly.
usage: make_input_from_exploration.py <exploration directory> <verifier search directory> <output json>"""
import sys, json, pickle, glob, os
from fractions import Fraction as Fr
import numpy as np
X = sys.argv[1].rstrip('/') + '/'; CHK = sys.argv[2].rstrip('/') + '/'; OUT = sys.argv[3]
sys.path.insert(0, X)
import lib682

NAME = {0: 'p,P+', 1: 'p,P-', 2: 'k,P+', 3: 'k,P-'}            # exploration block number -> block name used by phase681
def rat(v): f = Fr(float(v)); return '%d/%d' % (f.numerator, f.denominator)
def point(T, kap): return dict(kappa=rat(kap), kappaFloat=float(kap), T=[rat(t) for t in T], TFloat=[float(t) for t in T])
RNAME = {'0': '0', '0.5': '1/2', '2': '2', '3': '3'}

doc = dict(note='points of the x682 exploration (scratch, float search) for exact re-evaluation; all listed results are STORED EXPLORATION DATA, not results of the recorded program',
           stableCoordinates=[int(p) for p in lib682.piv], blockNames=NAME, generatedBy='exploration_scripts/make_input_from_exploration.py')

# ---------------------------------------------------------------- off-shell points
off = []
for f in sorted(glob.glob(X + '*_exact.pkl')):
    base = os.path.basename(f); rtag = base.split('_r')[1].split('_')[0]
    for (b, sg), v in sorted(pickle.load(open(f, 'rb')).items()):
        e = point(v['T'], v['kap']); an = v['an']
        e.update(member=RNAME[rtag], blockExploration=int(b), block=NAME[b], push=int(sg), source=base,
                 explorationInertiaK0=list(an['inK']), explorationInertiaOnKernel=list(an['inZ']), explorationIndex=list(an['index']))
        off.append(e)
doc['offShell'] = off

# ---------------------------------------------------------------- near-critical iterates with a definite block (float search)
near = []
def add_near(src, kind, rtag, b, sg, T, kap, maxG, scaled, index):
    e = point(T, kap)
    e.update(member=RNAME[rtag], blockExploration=int(b), block=NAME[b], push=int(sg), source=src, kind=kind,
             explorationMaxAbsG=float(maxG), explorationScaledResidual=float(scaled), explorationIndex=[int(index[0]), int(index[1])])
    near.append(e)
for f in sorted(glob.glob(X + 'b1_r*.pkl')):
    base = os.path.basename(f); parts = base[:-4].split('_'); rtag = parts[1][1:]; b = int(parts[2][1:]); sg = int(parts[3])
    d = pickle.load(open(f, 'rb'))
    if not isinstance(d, dict) or not d['keep']: continue
    k = d['keep'][0]                                              # (T, kappa, (ip, im), max|G|, scaled, e1, e2), sorted by max|G|
    add_near(base, 'penalty descent: iterate with the smallest max|G_k| while the block is definite', rtag, b, sg, k[0], k[1], k[3], k[4], k[2])
    F = lib682.Fam(float(rtag))
    if d['fin']:
        fn = d['fin'][0]                                          # (T, kappa, max|G|, |G/sc|, start |G/sc|, accepted), sorted by |G/sc|
        add_near(base, 'feasible descent from the penalty iterates: end point with the smallest scaled residual', rtag, b, sg, fn[0], fn[1], fn[2], fn[3], F.index(b, fn[0], fn[1])[0])
for f in sorted(glob.glob(X + 'sqp_r*.pkl')):
    base = os.path.basename(f); parts = base[:-4].split('_'); rtag = parts[1][1:]; b = int(parts[2][1:]); sg = int(parts[3])
    d = pickle.load(open(f, 'rb'))
    if not d: continue
    o = d[0]; add_near(base, 'constrained least squares: end point with the smallest scaled residual', rtag, b, sg, o['T'], o['kap'], o['maxG'], o['res'], o['index'])
    o2 = min(d, key=lambda o_: o_['maxG'])
    if o2 is not o: add_near(base, 'constrained least squares: end point with the smallest max|G_k|', rtag, b, sg, o2['T'], o2['kap'], o2['maxG'], o2['res'], o2['index'])
doc['nearCritical'] = near

# ---------------------------------------------------------------- on-shell continuation points (regenerated, see the docstring)
F = lib682.Fam(0.0); sc = F.B[2]['sc']; m = 59
c = F.cW / sc; D = F.DW * sc[None, :] / sc[:, None]; Q = np.einsum('kij,i,j->kij', F.QW, sc, sc) / sc[:, None, None]
def G(y): x = y[:m]; return c + D @ x + (Q @ x) @ x + y[m] * x
def Jy(y):
    x = y[:m]; J = np.empty((m, m + 1)); J[:, :m] = D + 2 * (Q @ x) + y[m] * np.eye(m); J[:, m] = x; return J
def tangent(y, prev=None):
    J = Jy(y); u, s, vt = np.linalg.svd(J); t = vt[-1]
    if prev is not None and t @ prev < 0: t = -t
    return t, s[-1]
def idx(y): return [F.index(b, sc * y[:m], y[m]) for b in range(4)]
def branch(T0, k0, kmax, maxsteps):
    y0 = np.concatenate([T0 / sc, [k0]]); rec = dict(minmin=[99] * 4, at=[None] * 4, steps=0, pts=[])
    for direction in (+1, -1):
        y = y0.copy(); t, _ = tangent(y); t = t * direction * np.sign(t[m] if t[m] != 0 else 1.0); h = 0.02; st = 0
        while st < maxsteps:
            yp = y + h * t; ok = False
            for itn in range(8):
                A = np.vstack([Jy(yp), t[None]]); rhs = np.concatenate([G(yp), [t @ (yp - y) - h]])
                try: dy = np.linalg.solve(A, rhs)
                except np.linalg.LinAlgError: break
                yp = yp - dy
                if np.linalg.norm(dy) < 1e-11 * (1 + np.linalg.norm(yp)): ok = True; break
            if not ok or itn > 5:
                h *= 0.5
                if h < 1e-7: break
                continue
            tn, smin = tangent(yp, t)
            if tn @ t < 0.9 and h > 1e-5: h *= 0.5; continue
            y, t = yp, tn; st += 1
            if itn <= 2: h = min(h * 1.5, 0.04 * (1 + 0.2 * abs(y[m])))
            I = idx(y); mins = [None] * 4
            for b in range(4):
                mn = min(I[b][0])
                if min(I[b][1], I[b][2]) < 1e-10: continue
                mins[b] = mn
                if mn < rec['minmin'][b]: rec['minmin'][b] = mn; rec['at'][b] = (float(y[m]), I[b][0], len(rec['pts']))
            rec['pts'].append((y.copy(), [I[b][0] for b in range(4)], direction, st))
            if abs(y[m]) > kmax: break
            if np.linalg.norm(y[:m]) > 1e4: break
        rec['steps'] += st
    return rec

# the branches on which the exploration saw the smallest minority count of some block (8, 8, 9, 11), from its b2 pickles
CHOSEN = [('k0a', 18), ('k0a', 2), ('k0a', 10), ('k5a', 16), ('k0a', 0)]
START = {'k0a': ('search_0_1_0.0_%d.pkl', 0.0), 'k5a': ('search_0_1_5.0_%d.pkl', 5.0)}
on = []; regen = []
for tag, bi in CHOSEN:
    stored = [o for o in pickle.load(open(X + 'b2_r0_%s.pkl' % tag, 'rb')) if o['start'] == bi][0]
    found = None
    for seedfile in (1, 2):                                       # the start file of a tag is not recorded in the logs: identified by reproduction
        rows = pickle.load(open(CHK + START[tag][0] % seedfile, 'rb'))
        if bi >= len(rows): continue
        rec = branch(rows[bi]['T'], START[tag][1], 25.0, 6000)
        same = rec['steps'] == stored['steps'] and rec['minmin'] == stored['minmin'] and all(a is not None and s is not None and a[0] == s[0] and tuple(a[1]) == tuple(s[1]) for a, s in zip(rec['at'], stored['at']))
        print('branch %s:%d start file %s: steps %d (stored %d), minmin %s (stored %s), reproduced %s' % (tag, bi, START[tag][0] % seedfile, rec['steps'], stored['steps'], rec['minmin'], stored['minmin'], same)); sys.stdout.flush()
        if same: found = (rec, START[tag][0] % seedfile); break
    regen.append(dict(branch='%s:%d' % (tag, bi), reproducedStoredSummary=found is not None, startFile=found[1] if found else None, steps=stored['steps'], storedSmallestMinorityPerBlock=stored['minmin']))
    if found is None: continue
    rec = found[0]; n = len(rec['pts'])
    pick = [(rec['at'][b][2], 'point of the smallest minority count of block %s on this branch' % NAME[b]) for b in range(4)]
    pick += [(int(round((j + 0.5) * n / 4)) , 'evenly spaced sample %d of 4' % (j + 1)) for j in range(4)]
    for pos, why in pick:
        y, I, direction, st = rec['pts'][pos]; T = sc * y[:m]; kap = float(y[m]); e = point(T, kap)
        e.update(member='0', branch='%s:%d' % (tag, bi), positionOnBranch=int(pos), pointsOnBranch=n, why=why,
                 floatMaxAbsG=float(np.abs(F.G(T, kap)).max()), floatIndexPerExplorationBlock=[[int(I[b][0]), int(I[b][1])] for b in range(4)])
        on.append(e)
doc['onShell'] = on; doc['onShellRegeneration'] = regen
doc['onShellExplorationSummary'] = dict(branches=106, member='0', smallestMinorityPerExplorationBlock=[8, 8, 9, 11], definiteHits=0,
    source='logs log_b2_r0_k0a/k1a/k1b/k5a/k5b.txt and pickles b2_r0_*.pkl of the exploration (float); 22 + 22 + 22 + 22 + 18 branches')
json.dump(doc, open(OUT, 'w'), indent=0)
print('written %s: %d off-shell, %d near-critical, %d on-shell points' % (OUT, len(off), len(near), len(on)))
