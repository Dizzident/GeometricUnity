#!/usr/bin/env python3
"""x680 a2: critical points of the action (G = 0) [or zeros of Upsilon / G_red for comparison] on the stable subspace W.
 1 restricted exact system on W, consistency with the 216-system (exact)
 2 certified large-kappa box (majorant; exact)                3 exact perturbative series, comparison Upsilon vs G
 4 float pseudo-arclength continuation from the box downward (folds)   5 certified chain with junction checks, tie to the box
 6 multi-start Newton on W and on the full 216 at several kappa; exact point certificates of what is found
usage: a2_crit.py r_num r_den sysname [quick]"""
import sys, time, pickle, random
from fractions import Fraction as Fr
import numpy as np
import g680, cert680
r = Fr(int(sys.argv[1]), int(sys.argv[2])); tg = g680.rtag(r); sname = sys.argv[3]; quick = len(sys.argv) > 4
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
t0 = time.time()
mb = g680.load_member(r); n = mb['n']; deg = mb['deg']
U, G, Gr = g680.systems(mb)
S = {'G': G, 'Upsilon': U, 'G_red': Gr}[sname]
a1 = pickle.load(open(g680.HERE + 'a1_%s.pkl' % tg, 'rb')); piv = a1['W'][sname]
W = g680.restrict(S, piv); m = W.m
P('=== x680 a2  r = %s  system %s : stable subspace W dim %d' % (r, sname, m))
random.seed(1); okc = True
for trial in range(3):
    y = [Fr(random.randint(-9, 9), random.randint(1, 7)) for _ in range(m)]; kap = Fr(random.randint(-5, 5), 3)
    Tf = [Fr(0)] * n
    for a, p in enumerate(piv): Tf[p] = y[a]
    full = S.Fx(Tf, kap); red = W.Fx(y, kap)
    okc &= [full[p] for p in piv] == red and all(full[i] == 0 for i in range(n) if i not in piv)
P('1 restricted W-system == full 216-system on W, components outside W vanish (3 random rational points, exact):', okc); assert okc
# ---- 2 box
def box(name, Sx, full=False):
    mm = Sx.m; c, M, Qd = Sx.c, Sx.M, Sx.Q
    ca = np.abs(Sx.cf) + (1e-12 if full else 0.0); Ma = np.abs(Sx.Mf)
    Qa = np.zeros((mm, mm, mm))
    for k in range(mm):
        for (a, b), v in Qd[k].items(): Qa[k, a, b] += abs(float(v))
    def fix(kap, it=20000):
        w = np.zeros(mm)
        for i in range(it):
            wn = (ca + Ma @ w + np.einsum('kab,a,b->k', Qa, w, w)) / kap
            if not np.isfinite(wn).all() or wn.max() > 1e6: return None
            if np.abs(wn - w).max() < 1e-15 * (1 + wn.max()): return wn
            w = wn
        return None
    lo, hi = 1.0, 1e5
    while hi / lo > 1.0005:
        mid = (lo * hi) ** 0.5
        if fix(mid) is None: lo = mid
        else: hi = mid
    kmaj = hi
    for fac in (1.01, 1.02, 1.05, 1.1, 1.2, 1.5, 2, 3):
        kst = Fr(int(np.ceil(kmaj * fac * 8)), 8)
        wf = fix(float(kst) / (1 + 0.3 * (fac - 1)))
        if wf is None: continue
        w = [Fr(float(x)) * (1 + Fr(1, 2 ** 30)) for x in wf]
        if min(w) <= 0: continue
        ok1 = ok2 = True
        wfl = np.array([float(x) for x in w])
        A = Ma + np.einsum('kab,b->ka', Qa, wfl) + np.einsum('kab,a->kb', Qa, wfl)
        try: vf = np.linalg.solve(0.999 * float(kst) * np.eye(mm) - A, np.ones(mm))
        except Exception: vf = -np.ones(mm)
        if vf.min() <= 0: ok2 = False; v = None
        else: v = [Fr(float(x)) for x in vf / vf.max()]
        for k in range(mm):
            lin = sum(abs(M[k][i]) * w[i] for i in range(mm) if M[k][i] != 0)
            qd = sum(abs(v_) * w[a] * w[b] for (a, b), v_ in Qd[k].items())
            if abs(c[k]) + lin + qd > kst * w[k]: ok1 = False
            if v is not None:
                lv = sum(abs(M[k][i]) * v[i] for i in range(mm) if M[k][i] != 0) + sum(abs(v_) * (w[a] * v[b] + w[b] * v[a]) for (a, b), v_ in Qd[k].items())
                if not (lv < kst * v[k]): ok2 = False
        P('2 %s: majorant threshold (float) %.4f ; trial kappa* = %s (%.4f): self-map (exact) %s, contraction (exact, weighted) %s ; box max w = %.5f' % (name, kmaj, kst, float(kst), ok1, ok2, float(max(w))))
        if ok1 and ok2: return kst, w
    return None, None
kW, wW = box('W-system (%d), box of positive width in every coordinate' % m, W, True)
kF, wF = (None, None) if quick else box('full system (216)', S, True)
# ---- 3 exact perturbative series on W for Upsilon and G (same W coordinates: use the union support)
if sname == 'G':
    UW = g680.restrict(U, piv)     # Upsilon restricted to the coordinates of W_G (W_U is a subset; W_G is Upsilon-stable? check)
    Tf = [Fr(0)] * n
    okU = True
    for trial in range(2):
        y = [Fr(random.randint(-9, 9), random.randint(1, 7)) for _ in range(m)]
        Tf = [Fr(0)] * n
        for a, p in enumerate(piv): Tf[p] = y[a]
        full = U.Fx(Tf, Fr(1)); okU &= all(full[i] == 0 for i in range(n) if i not in piv)
    P('3 the G-stable subspace is also Upsilon-stable (2 random rational points, exact):', okU)
    def series(Sx, order):
        a = [None, [-x for x in Sx.c]]
        for nn in range(1, order):
            nxt = [Fr(0)] * m
            an = a[nn]
            for k in range(m): nxt[k] -= sum(Sx.M[k][i] * an[i] for i in range(m) if Sx.M[k][i] != 0 and an[i] != 0)
            for i in range(1, nn):
                j = nn - i
                q = Sx.Qx(a[i], a[j])
                for k in range(m): nxt[k] -= q[k]
            a.append(nxt)
        return a
    order = 7
    aU = series(UW, order); aG = series(W, order)
    for nn in range(1, order + 1):
        diff = [aG[nn][k] - aU[nn][k] for k in range(m)]
        nz = [(piv[k], deg[piv[k]], str(diff[k])) for k in range(m) if diff[k] != 0]
        P('   series T = sum a_n kappa^-n: order %d: a_n(G) == a_n(Upsilon): %s ; non-zero coords of a_n(G): %d (degrees %s)%s' % (
            nn, not nz, sum(1 for x in aG[nn] if x != 0), sorted(set(deg[piv[k]] for k in range(m) if aG[nn][k] != 0)), '' if not nz else ' ; first differences (coord, degree, value): %s' % nz[:4]))
    pickle.dump(dict(aU=aU, aG=aG, piv=piv), open(g680.HERE + 'series_%s.pkl' % tg, 'wb'))
# ---- 4 float continuation (pseudo-arclength) from kappa = kstart downward
C = cert680.Certifier(W)
def arclength(T, kap, dirk, steps=6000, ds0=0.05, kmin=-5.0, kmax=400.0):
    """returns path [(kappa, T, detsign)] ; tangent continuation in (T,kappa)"""
    x = np.concatenate([T, [kap]]); path = []
    def Fx(x): return W.F(x[:m], x[m])
    def Jx(x): return np.hstack([W.J(x[:m], x[m]), x[:m, None]])
    def tangent(x, prev):
        J = Jx(x); u, s_, vt = np.linalg.svd(J); t = vt[-1]
        if prev is not None and t @ prev < 0: t = -t
        return t
    t = tangent(x, None)
    if t[m] * dirk < 0: t = -t
    ds = ds0; folds = []; retr = []
    for it in range(steps):
        xp = x + ds * t; ok = False
        for _ in range(12):
            Fv = np.concatenate([Fx(xp), [t @ (xp - x) - ds]])
            Jv = np.vstack([Jx(xp), t])
            try: dx = np.linalg.solve(Jv, Fv)
            except Exception: break
            xp = xp - dx
            if np.abs(dx).max() < 1e-12 * (1 + np.abs(xp).max()): ok = True; break
        if not ok or not np.isfinite(xp).all():
            ds *= 0.5
            if ds < 1e-8: break
            continue
        tn = tangent(xp, t)
        if tn[m] * t[m] < 0: folds.append((0.5 * (x[m] + xp[m]), 0.5 * (np.linalg.norm(x[:m]) + np.linalg.norm(xp[:m]))))
        x = xp; t = tn
        if len(path) > 40 and it % 5 == 0:
            arr = np.array([np.concatenate([p[1], [p[0]]]) for p in path[:-30]])
            dmin = np.abs(arr - x[None, :]).max(axis=1).min()
            if dmin < 0.2 * ds: retr.append((x[m], np.linalg.norm(x[:m]))); break
        path.append((x[m], x[:m].copy(), float(np.sign(np.linalg.slogdet(W.J(x[:m], x[m]))[0]))))
        ds = min(ds * 1.3, 0.25 * (1 + 0.05 * abs(x[m])))
        if x[m] < kmin or x[m] > kmax or np.linalg.norm(x[:m]) > 50: break
    return path, folds, retr
kstart = max(120.0, float(kW) + 10 if kW is not None else 120.0)
Tp, okp = C.newton(-W.cf / kstart, kstart)
P('4 perturbative root at kappa = %g (float Newton from -c/kappa): converged %s, |T| = %.6f, max |T + c/kappa| = %.2e' % (kstart, okp, np.linalg.norm(Tp), np.abs(Tp + W.cf / kstart).max()))
path, folds, retr = arclength(Tp, kstart, -1)
ks = np.array([p[0] for p in path] or [kstart])
if not path: path = [(kstart, Tp, 0.0)]
P('   pseudo-arclength run downward: %d points, kappa range visited [%.4f, %.4f], final kappa %.4f, final |T| %.4f ; turning points in kappa (float, kappa, |T|): %s' % (
    len(path), ks.min(), ks.max(), ks[-1], np.linalg.norm(path[-1][1]), ['(%.5f, %.4f)' % f for f in folds[:40]]))
P('   retrace detected (the run came back onto its own earlier points; stopped there):', retr)
pickle.dump(dict(path=path, folds=folds), open(g680.HERE + 'path_%s_%s.pkl' % (tg, sname), 'wb'))
# ---- 5 certified chain from the box boundary downward along the perturbative curve, to just above the first fold
if kW is not None:
    kfold = folds[0][0] if folds and folds[0][0] > 0 else 0.0
    ktop = float(kW) + 0.5
    Tt, _ = C.newton(-W.cf / ktop, ktop)
    klow = kfold + (0.004 if folds else 0.0)
    if quick: klow = max(klow, 20.0)
    certs, status, end = cert680.chain(C, Tt, ktop, klow, log=P)
    P('5 certified chain X (perturbative curve), from kappa = %.4f downward: %d interval certificates, every junction verified (same zero), covered [%s, %.4f] ~ [%.6f, %.4f] ; status %s ; det sign constant %s ; |T| at the low end %.5f' % (
        ktop, len(certs), end, ktop, float(end), ktop, status, len(set(c_['detsign'] for c_ in certs)) == 1, certs[-1]['nT'] if certs else float('nan')))
    # tie to the box: point certificate at kappa = kW inside the box
    pc = C.certify(Fr(kW), -W.cf / float(kW), point=True, wts=wW)
    # the certified small ball lies inside the uniqueness box => the certified zero IS the box's unique zero (the perturbative root)
    inbox = pc is not None and all(abs(Fr(int(a), 2 ** cert680.PT)) + pc['rho'] * Fr(int(wi_), 2 ** cert680.PW) <= wb for a, wi_, wb in zip(pc['t'], pc['wi'], wW))
    tie = pc is not None and certs and (cert680.same_zero(pc, certs[0], Fr(kW)) or cert680.same_zero(certs[0], pc, Fr(kW)))
    P('   point certificate at kappa* = %s: obtained %s ; its small ball lies inside the uniqueness box (so the certified zero is the box zero): %s ; it is the zero of the first chain certificate (junction check): %s' % (kW, pc is not None, inbox, tie))
    pickle.dump(dict(certs=[{k: v for k, v in c_.items() if k != 'Tf'} for c_ in certs], status=status, end=end, kW=kW, wW=wW, kF=kF), open(g680.HERE + 'chain_%s_%s.pkl' % (tg, sname), 'wb'))
# ---- 6 multi-start
def distinct(sols, T, tol=1e-6):
    return all(np.abs(T - s).max() > tol for s in sols)
rng = np.random.default_rng(680)
found = {}
kaplist = [100.0, 20.0, 5.0, 1.0, 0.0] if not quick else [100.0, 20.0]
nst = 400 if not quick else 60
for kap in kaplist:
    sols = []; conv = 0
    for trial in range(nst):
        sc = 10 ** rng.uniform(-2, 0.7)
        T = rng.normal(size=m) * sc * rng.random(m)
        ok = False
        for it in range(80):
            Fv = W.F(T, kap); nf = np.abs(Fv).max()
            if nf < 1e-11 * (1 + np.abs(T).max() ** 2 * 100): ok = True; break
            try: dT = np.linalg.solve(W.J(T, kap), Fv)
            except Exception: break
            lam_ = 1.0
            while lam_ > 1e-4 and np.abs(W.F(T - lam_ * dT, kap)).max() > nf * (1 - 0.1 * lam_): lam_ *= 0.5
            T = T - lam_ * dT
            if not np.isfinite(T).all() or np.abs(T).max() > 1e4: break
        if ok:
            conv += 1
            if distinct(sols, T): sols.append(T.copy())
    sols.sort(key=lambda T: np.linalg.norm(T))
    certd = []
    for T in sols:
        pc = C.certify(Fr(kap).limit_denominator(1 << 20), T, point=True) if abs(np.linalg.det(W.J(T, kap))) > 0 else None
        certd.append(pc is not None)
    found[kap] = [(T, c_) for T, c_ in zip(sols, certd)]
    P('6 multi-start on W (%d starts, damped Newton) at kappa = %g: converged %d, distinct zeros %d ; norms %s ; exact point certificate (isolated zero in W): %s' % (
        nst, kap, conv, len(sols), ' '.join('%.4f' % np.linalg.norm(T) for T in sols[:14]), ''.join('Y' if c_ else 'n' for c_ in certd[:40])))
pickle.dump(dict(found=found, piv=piv), open(g680.HERE + 'multi_%s_%s.pkl' % (tg, sname), 'wb'))
open(g680.HERE + 'out_a2_crit_%s_%s.txt' % (tg, sname), 'w').write('\n'.join(out) + '\n')
P('done %.0fs' % (time.time() - t0))
