#!/usr/bin/env python3
"""x683 Q2: descent of a smooth index loss ALONG the two-parameter solution manifold {G(T; kappa, r) = 0}. FLOAT.
y = (x, kappa, r), T = sc x. Tangent plane = null space of dG/dy (59 x 61). Step = -h * (projected gradient, normalised), corrector = Gauss-Newton
(minimum-norm) to max|G| < 1e-12 (equilibrated residual; unscaled residual also recorded). Armijo acceptance on the loss; three annealing stages.
Blocks in lib order 0 (p,P+), 1 (p,P-), 2 (k,P+), 3 (k,P-); target sign '+' = index (N,0), '-' = (0,N).
usage: q2_descent.py startsfile first count stride tag [maxsteps]"""
import sys, os, pickle, time, numpy as np, torch
torch.set_num_threads(1)
import lib683
FR = lib683.FamR(); sct = torch.tensor(FR.sc)
starts = pickle.load(open(sys.argv[1], 'rb')); first = int(sys.argv[2]); cnt = int(sys.argv[3]); stride = int(sys.argv[4]); tag = sys.argv[5]; maxsteps = int(sys.argv[6]) if len(sys.argv) > 6 else 400
STAGES = ((0.3, 0.1), (0.1, 0.033), (0.03, 0.01))
def loss_grad(y, b, sg, delta, temp):
    yt = torch.tensor(y, requires_grad=True); lam = FR.lam(b, (yt[:59] * sct)[None], yt[59:60], yt[60:61])
    L = lib683.block_loss(lam, sg, delta, temp)[0]; L.backward(); g = yt.grad.numpy().copy()
    return float(L), np.nan_to_num(g)
def loss_only(y, b, sg, delta, temp):
    with torch.no_grad():
        yt = torch.tensor(y); return float(lib683.block_loss(FR.lam(b, (yt[:59] * sct)[None], yt[59:60], yt[60:61]), sg, delta, temp)[0])
def correct(y):
    for it in range(12):
        g = FR.G(y)
        if np.abs(g).max() < 1e-12: return y, True
        dy = np.linalg.lstsq(FR.Jy(y), g, rcond=None)[0]; y = y - dy
        if not np.isfinite(y).all() or np.abs(dy).max() > 1e3: return y, False
    return y, np.abs(FR.G(y)).max() < 1e-10
def wrongcount(y, b, sg):
    (ip, im), e1, e2 = FR.index(b, FR.sc * y[:59], y[59], y[60]); return (ip if sg == +1 else im), (ip, im), min(e1, e2)
out = []; t0 = time.time()
for si in range(first, min(len(starts), first + cnt * stride), stride):
    st = starts[si]; y0 = np.concatenate([st['T'] / FR.sc, [st['kap'], st['r']]]); y0, ok = correct(y0)
    if not ok: print('start %d: corrector failed' % si); continue
    I0 = [x[0] for x in FR.indices(FR.sc * y0[:59], y0[59], y0[60])]
    for b in range(4):
        for sgc in '+-':
            sg = +1 if sgc == '-' else -1; y = y0.copy(); w, I, mg = wrongcount(y, b, sg)
            rec = dict(start=si, src=st.get('src'), b=b, sign=sgc, y0=y0.copy(), w0=w, best=w, besty=y.copy(), bestI=I, bestmargin=mg, steps=0, end=None, allmin=[min(i) for i in I0])
            for (delta, temp) in STAGES:
                h = 0.02; end = None
                L, g = loss_grad(y, b, sg, delta, temp)
                while rec['steps'] < maxsteps * (1 + STAGES.index((delta, temp))):
                    J = FR.Jy(y); u, s, vt = np.linalg.svd(J); Nt = vt[59:]
                    if s[58] < 1e-9 * s[0]: end = 'singular point of the solution set (fold-like)'; break
                    pg = Nt.T @ (Nt @ g); npg = np.linalg.norm(pg)
                    if npg < 1e-9 * (1 + np.linalg.norm(g)): end = 'stationary (projected gradient zero)'; break
                    d = -pg / npg; acc = False
                    while h > 1e-9:
                        yn, ok = correct(y + h * d)
                        if ok and np.linalg.norm(yn - y) < 3 * h:
                            Ln = loss_only(yn, b, sg, delta, temp)
                            if np.isfinite(Ln) and Ln < L - 1e-4 * h * npg: acc = True; break
                        h *= 0.5
                    if not acc: end = 'local minimum of the smooth loss (step underflow)'; break
                    y = yn; rec['steps'] += 1; h = min(h * 1.6, 0.05 * (1 + np.linalg.norm(y) * 0.1)); L, g = loss_grad(y, b, sg, delta, temp)
                    w, I, mg = wrongcount(y, b, sg)
                    if mg > 1e-9 and w < rec['best']: rec['best'] = w; rec['besty'] = y.copy(); rec['bestI'] = I; rec['bestmargin'] = mg; rec['bestsmin'] = s[58] / s[0]
                    if rec['steps'] % 10 == 0:
                        for bb, x in enumerate(FR.indices(FR.sc * y[:59], y[59], y[60])):
                            if min(x[1], x[2]) > 1e-9: rec['allmin'][bb] = min(rec['allmin'][bb], min(x[0]))
                    if np.abs(y[:59]).max() > 1e3 or abs(y[59]) > 300 or abs(y[60]) > 30: end = 'run-off (|x|max %.3g kappa %.3g r %.3g)' % (np.abs(y[:59]).max(), y[59], y[60]); break
                else: end = 'step limit'
                if end and end.startswith('run-off'): break
            rec['end'] = end; rec['yend'] = y.copy(); rec['resid_end'] = float(np.abs(FR.G(y)).max()); rec['resid_unscaled'] = float(np.abs(FR.G(y) * FR.sc).max()); out.append(rec)
            print('start %d (%s; kappa %.3g r %.3g) block %s target %s: wrong-sign count %d -> best %d at kappa %.4g r %.4g |x|max %.3g index %s margin %.1e ; steps %d end: %s (end kappa %.3g r %.3g) [%.0fs]%s' % (
                si, st.get('src'), y0[59], y0[60], lib683.NM[b], sgc, rec['w0'], rec['best'], rec['besty'][59], rec['besty'][60], np.abs(rec['besty'][:59]).max(), rec['bestI'], rec['bestmargin'], rec['steps'], end, y[59], y[60], time.time() - t0,
                '  *** DEFINITE ON-SHELL ***' if rec['best'] == 0 else '')); sys.stdout.flush()
    pickle.dump(out, open(lib683.HERE + 'q2_%s.pkl' % tag, 'wb'))
