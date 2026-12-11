"""float: for every multi-start solution in W, follow it by natural-parameter Newton continuation up and down in kappa until it fails (fold);
record the kappa-interval of each monotone segment.  Purpose: choose segments for certified continuation."""
import sys, glob, pickle, numpy as np
import wsys
tag = sys.argv[1]
S = wsys.WS(tag); m = S.m
def newton(T, kap):
    for _ in range(12):
        r = S.F(T, kap)
        if np.abs(r).max() < 1e-12 * (1 + np.abs(T).max() ** 2 + abs(kap) * np.abs(T).max()): return T, True
        try: T = T - np.linalg.solve(S.J(T, kap), r)
        except np.linalg.LinAlgError: return T, False
        if not np.isfinite(T).all() or np.abs(T).max() > 1e6: return T, False
    return T, False
def follow(T, kap, direction, kmax=400.0, kmin=-5.0):
    h = 0.02 * direction * max(1.0, abs(kap) * 0.2); path = [(kap, T.copy())]
    Tprev = None; kprev = None
    while kmin <= kap <= kmax:
        kn = kap + h
        Tg = T if Tprev is None else T + (T - Tprev) * (kn - kap) / (kap - kprev)
        Tn, ok = newton(Tg, kn)
        if ok and np.abs(Tn - T).max() > 0.5 * (1 + np.abs(T).max()) * min(1.0, 50 * abs(h)) + 0.3 * np.abs(T).max(): ok = False   # jumped
        if not ok:
            h *= 0.5
            if abs(h) < 1e-7: break
            continue
        Tprev, kprev = T, kap; T, kap = Tn, kn; path.append((kap, T.copy()))
        h = direction * min(abs(h) * 1.3, 0.02 * max(1.0, abs(kap)))
    return path
segs = []
for fn in sorted(glob.glob('wmulti_%s_*.pkl' % tag)):
    d = pickle.load(open(fn, 'rb'))
    for kap, sols in d.items():
        for T, sv in sols:
            T, ok = newton(T, kap)
            if not ok: continue
            up = follow(T, kap, +1); dn = follow(T, kap, -1)
            path = dn[::-1] + up[1:]
            lo, hi = path[0][0], path[-1][0]
            # duplicate check: same segment if at overlapping kappa the solutions coincide
            dup = False
            for (lo2, hi2, p2) in segs:
                if lo2 - 1e-3 <= kap <= hi2 + 1e-3:
                    j = int(np.argmin([abs(k_ - kap) for k_, _ in p2]))
                    Tc, okc = newton(p2[j][1], kap)
                    if okc and np.abs(Tc - T).max() < 1e-6: dup = True; break
            if not dup:
                segs.append((lo, hi, path))
                print('segment from kappa0=%g |T0|=%.4f : kappa in [%.5f, %.5f]  (%d pts)  |T| at ends %.4f, %.4f' % (kap, np.linalg.norm(T), lo, hi, len(path), np.linalg.norm(path[0][1]), np.linalg.norm(path[-1][1])), flush=True)
pickle.dump(segs, open('segments_%s.pkl' % tag, 'wb'))
print('distinct segments:', len(segs))
