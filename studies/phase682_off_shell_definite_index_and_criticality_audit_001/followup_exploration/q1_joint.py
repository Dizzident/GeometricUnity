#!/usr/bin/env python3
"""x683 Q1: directed search for JOINT definiteness. FLOAT. loss = sum over blocks in the subset of a1_search's per-block loss (lib683.block_loss).
Sign convention in problem strings: one char per block in lib order 0 (p,P+), 1 (p,P-), 2 (k,P+), 3 (k,P-): '+' target index (N,0), '-' target (0,N), '.' not in subset.
usage: q1_joint.py rmode nb steps seed problem [problem ...]     rmode: free | <value>"""
import sys, os, pickle, time, numpy as np, torch
torch.set_num_threads(int(os.environ.get('NT', '1')))
import lib683
rmode = sys.argv[1]; nb_ = int(sys.argv[2]); steps = int(sys.argv[3]); seed = int(sys.argv[4]); probs = sys.argv[5:]
FR = lib683.FamR(); rng = np.random.default_rng(seed); torch.manual_seed(seed)
nrm_b = [np.sqrt(((FR.blk[b]['Th0']) ** 2).sum((1, 2))) for b in range(4)]
out = {}
for prob in probs:
    t0 = time.time(); S = [(b, +1 if ch == '-' else -1) for b, ch in enumerate(prob) if ch != '.']       # (block, a1 push sign): '-' target (0,N) = push +1
    nrm = np.exp(np.mean([np.log(nrm_b[b] + 1e-300) for b, _ in S], 0)); nrmt = torch.tensor(nrm)
    sc = 10 ** rng.uniform(-1.5, 2.0, size=(nb_, 1)); tau = torch.tensor(rng.normal(size=(nb_, 59)) * sc * (rng.random((nb_, 59)) < rng.choice([0.2, 0.5, 1.0], size=(nb_, 1))), requires_grad=True)
    kap = torch.tensor(rng.normal(size=nb_) * 10 ** rng.uniform(-1, 2.0, size=nb_), requires_grad=True); params = [tau, kap]
    if rmode == 'free': rr = torch.tensor(rng.uniform(-3.5, 3.5, size=nb_), requires_grad=True); params.append(rr)
    else: rr = torch.full((nb_,), float(rmode))
    if os.environ.get('WARM'):
        import glob
        pts = [e for f in sorted(glob.glob(lib683.HERE + os.environ['WARM'])) for e in pickle.load(open(f, 'rb')).get(prob, []) if e is not None]
        pts = [e for e in pts if rmode == 'free' or abs(e['r'] - float(rmode)) < 1e-12]; pts.sort(key=lambda e: e['wrong'])
        with torch.no_grad():
            for i in range(min(nb_ * 3 // 4, 8 * len(pts)) if pts else 0):
                e = pts[i % len(pts)]; pert = 0.0 if i < len(pts) else 0.03
                tau[i] = torch.tensor(e['T'] * nrm) * (1 + pert * torch.randn(59)); kap[i] = e['kap'] * (1 + pert * float(torch.randn(())))
                if rmode == 'free': rr[i] = e['r'] + pert * float(torch.randn(()))
        print('   warm start from %d stored points (best stored %s)' % (len(pts), pts[0]['wrong'] if pts else None))
    opt = torch.optim.Adam(params, lr=0.03 if not os.environ.get('WARM') else 0.01)
    best = np.full(nb_, 999); bestx = [None] * nb_
    def wrong(tn, kn, rn):
        res = []
        for i in range(nb_):
            I = FR.indices(tn[i] / nrm, kn[i], rn[i]); w = sum((I[b][0][0] if sg == +1 else I[b][0][1]) for b, sg in S); ok = min(min(x[1], x[2]) for x in I) > 1e-9
            res.append((w, [x[0] for x in I], ok, min(min(x[1], x[2]) for x in I)))
        return res
    for it in range(steps):
        opt.zero_grad(); T = tau / nrmt
        delta = 0.3 if it < steps // 3 else (0.1 if it < 2 * steps // 3 else 0.03); temp = delta / 3
        loss = 0
        for b, sg in S: loss = loss + lib683.block_loss(FR.lam(b, T, kap, rr), sg, delta, temp)
        if not torch.isfinite(loss).all(): loss = torch.nan_to_num(loss, nan=0.0, posinf=0.0, neginf=0.0)
        loss.sum().backward()
        for p in params: p.grad.nan_to_num_(0.0)
        opt.step()
        if it % 50 == 49 or it == steps - 1:
            tn = tau.detach().numpy(); kn = kap.detach().numpy(); rn = rr.detach().numpy(); cur = np.full(nb_, 999)
            for i, (w, I, ok, mg) in enumerate(wrong(tn, kn, rn)):
                cur[i] = w
                if w < best[i] and ok: best[i] = w; bestx[i] = dict(T=tn[i] / nrm, kap=float(kn[i]), r=float(rn[i]), idx=I, wrong=w, margin=mg)
            if it % 500 == 499 and it < steps - 600:
                ln = loss.detach().numpy(); order = np.lexsort((ln, cur)); q = nb_ // 4
                with torch.no_grad():
                    for j in range(q):
                        src = order[j]; dst = order[nb_ - 1 - j]
                        tau[dst] = tau[src] * (1 + 0.05 * torch.randn(59)) + 0.02 * tau[src].abs().mean() * torch.randn(59)
                        kap[dst] = kap[src] * (1 + 0.05 * torch.randn(())) + 0.02 * torch.randn(())
                        if rmode == 'free': rr[dst] = rr[src] + 0.02 * torch.randn(())
                        best[dst] = best[src]; bestx[dst] = bestx[src]
                opt = torch.optim.Adam(params, lr=0.03 if it < steps // 2 else 0.01)
    i0 = int(np.argmin(best)); hist = sorted({int(k): int((best == k).sum()) for k in set(best)}.items())[:6]
    bx = bestx[i0]
    print('PROB %s r %s [%s]: smallest total wrong-sign count %d  hist %s  best: indices (p,P+) %s (p,P-) %s (k,P+) %s (k,P-) %s  kappa %.4g r %.4g |T|max %.3g margin %.2e (%.0fs)' % (
        prob, rmode, ' '.join('%s%s' % (lib683.NM[b], '(0,N)' if sg == 1 else '(N,0)') for b, sg in S), best[i0], hist, *bx['idx'], bx['kap'], bx['r'], np.abs(bx['T']).max(), bx['margin'], time.time() - t0)); sys.stdout.flush()
    out[prob] = [bestx[i] for i in np.argsort(best)[:6]]
    pickle.dump(out, open(lib683.HERE + 'q1%s_%s_s%d_%s.pkl' % (os.environ.get('TAG', ''), rmode, seed, '_'.join(probs).replace('.', 'o').replace('+', 'P').replace('-', 'M')[:60]), 'wb'))
