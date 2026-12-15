"""x683 Q2 baseline: the TRIVIAL sheet T ~ -c/kappa of zeros of G, followed downward in kappa by natural continuation (Newton at fixed kappa, r) from kappa = 1000
until Newton fails (first fold in kappa). FLOAT. indices of all blocks at each point. lib order (p,P+),(p,P-),(k,P+),(k,P-)."""
import numpy as np, lib683, lib681, sys, pickle
FR = lib683.FamR(); res = {}
def newton(y):
    for it in range(30):
        g = FR.G(y)
        if np.abs(g).max() < 1e-13: return y, True
        try: dx = np.linalg.solve(FR.Jy(y)[:, :59], g)
        except np.linalg.LinAlgError: return y, False
        y = y.copy(); y[:59] -= dx
        if np.abs(dx).max() > 5: return y, False
    return y, np.abs(FR.G(y)).max() < 1e-11
for r in [0, 0.25, 0.5, 0.75, 0.9, 0.97, -0.5, -0.9, 1.03, 1.1, 1.5, 2, 3, 5, -2]:
    kap = 1000.0; y = np.concatenate([-(FR.c0 + r * FR.dc) / kap, [kap, r]]); y, ok = newton(y); assert ok
    mins = [99] * 4; at = [None] * 4; hist = []; f = 0.97; last = None
    while kap > 1e-3:
        yn = y.copy(); yn[59] = kap * f; yn, ok = newton(yn)
        if not ok or np.abs(yn[:59] - y[:59]).max() > 0.5 * (1 + np.abs(y[:59]).max()):
            f = 1 - (1 - f) / 2
            if 1 - f < 1e-7: break
            continue
        y = yn; kap = y[59]; I = FR.indices(FR.sc * y[:59], kap, r); key = tuple(x[0] for x in I)
        if key != last: hist.append((round(kap, 4), key)); last = key
        for b in range(4):
            if min(I[b][1], I[b][2]) > 1e-9 and min(I[b][0]) < mins[b]: mins[b] = min(I[b][0]); at[b] = (kap, I[b][0])
    s = np.linalg.svd(FR.Jy(y)[:, :59], compute_uv=False)
    print('r %g: trivial sheet followed from kappa 1000 down to %.5g (smin/smax of dG/dT there %.1e, |x|max %.3g); smallest minority per block %s at kappa %s' % (r, kap, s[-1] / s[0], np.abs(y[:59]).max(), mins, ['%.3g' % a[0] for a in at]))
    for h in hist: print('      kappa <= %-9g indices %s' % h)
    res[r] = (hist, mins, at, y)
pickle.dump(res, open(lib683.HERE + 'q2_trivial.pkl', 'wb'))
