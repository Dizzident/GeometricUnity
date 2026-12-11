"""certified large-kappa tail (exact rational check of a majorant box):  find rational w > 0 and kappa* with
     |c| + |M| w + |Q|(w,w) <= kappa* w   (componentwise)      [N(T) = -(c + M T + Q(T,T))/kappa maps the box |T_i|<=w_i into itself]
     |M| w + 2 |Q|(w,w)     <  kappa* w   (componentwise)      [N is a contraction in the w-weighted max norm on the box]
Then for EVERY real kappa with |kappa| >= kappa* there is exactly one solution in the box (Banach); it is the perturbative root."""
import sys, numpy as np, pickle
from fractions import Fraction as Fr
import poly, wsys
tag = sys.argv[1] if len(sys.argv) > 1 else '1_2'
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
def run(name, c, M, Qd, m, full=False):
    ca = np.abs(np.array([float(x) for x in c])) + (1e-12 if full else 0.0); Ma = np.abs(np.array([[float(x) for x in r] for r in M]))
    Qa = np.zeros((m, m, m))
    for k in range(m):
        for (a, b), v in Qd[k].items(): Qa[k, a, b] += abs(float(v))
    def fix(kap, it=20000):
        w = np.zeros(m)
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
        if min(w) <= 0: P(name, 'zero weight; skipping'); continue
        ok1 = ok2 = True
        # contraction weight v: (|M| + 2|Q|(w,.)) v < kst v
        wfl = np.array([float(x) for x in w])
        A = Ma + np.einsum('kab,b->ka', Qa, wfl) + np.einsum('kab,a->kb', Qa, wfl)
        try:
            vf = np.linalg.solve(0.999 * float(kst) * np.eye(m) - A, np.ones(m))
        except Exception: vf = -np.ones(m)
        if vf.min() <= 0: ok2 = False; v = None
        else: v = [Fr(float(x)) for x in vf / vf.max()]
        for k in range(m):
            lin = sum(abs(M[k][i]) * w[i] for i in range(m) if M[k][i] != 0)
            qd = sum(abs(v_) * w[a] * w[b] for (a, b), v_ in Qd[k].items())
            if abs(c[k]) + lin + qd > kst * w[k]: ok1 = False
            if v is not None:
                lv = sum(abs(M[k][i]) * v[i] for i in range(m) if M[k][i] != 0) + sum(abs(v_) * (w[a] * v[b] + w[b] * v[a]) for (a, b), v_ in Qd[k].items())
                if not (lv < kst * v[k]): ok2 = False
        P('%s: majorant threshold (float) %.4f ; trial kappa* = %s (%.4f): self-map check (exact) %s, contraction check (exact, weighted norm v) %s ; box max w = %.5f' % (name, kmaj, kst, float(kst), ok1, ok2, float(max(w))))
        if ok1 and ok2: return kst, w
    return None, None
S = wsys.WS(tag)
k1, w1 = run('W-system (55)', S.c, S.M, S.Q, S.m)
F = poly.Sys(tag)
k2, w2 = run('full system (216), box with positive width in all 216 coordinates', F.c, F.M, F.Qx, F.n, True)
pickle.dump(dict(kW=k1, wW=w1, kF=k2, wF=w2), open('tail_%s.pkl' % tag, 'wb'))
open('out_s10_tail_%s.txt' % tag, 'w').write('\n'.join(out) + '\n')
