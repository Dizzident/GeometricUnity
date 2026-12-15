#!/usr/bin/env python3
"""x682 A: directed search (no criticality) for small minority count of the index. FLOAT.
For member r, block b, target sign sg: Adam on (tau, kappa), T_m = tau_m / |Theta_m|_F, loss = sum_i softplus((sg*sin(2 atan(lam_i/s)) + delta)/temp),
lam_i eigenvalues of the Schur complement of K0 w.r.t. Z = ker(PA_b) in an orthonormal frame (Y,Z). Counts are recomputed by route 1 of lib682.
usage: a1_search.py r nbatch steps seed [kapmode]   kapmode: free | fix:<value>"""
import sys, pickle, time, numpy as np, torch
import lib682
import os; torch.set_num_threads(int(os.environ.get("NT", "1"))); torch.set_default_dtype(torch.float64)
r = float(sys.argv[1]); nb_ = int(sys.argv[2]); steps = int(sys.argv[3]); seed = int(sys.argv[4]); kapmode = sys.argv[5] if len(sys.argv) > 5 else 'free'
F = lib682.Fam(r); rng = np.random.default_rng(seed); torch.manual_seed(seed)
res = {}; EVO = int(os.environ.get('EVO', '0'))
blocks = [int(c_) for c_ in sys.argv[6]] if len(sys.argv) > 6 else range(4)
for b in blocks:
    B = F.B[b]; nrm = np.sqrt((B['Th'] ** 2).sum((1, 2))); nrm[nrm == 0] = 1.0
    U = np.concatenate([B['Y'], B['Z']], 1); N = B['rk']
    Rt = torch.tensor(U.T @ B['R'] @ U); Pt = torch.tensor(U.T @ B['P'] @ U); Tht = torch.tensor(np.einsum('ia,mij,jb->mab', U, B['Th'] / nrm[:, None, None], U))
    for sg in (+1, -1):
        t0 = time.time()
        sc = 10 ** rng.uniform(-1.5, 2.5, size=(nb_, 1)); tau = torch.tensor(rng.normal(size=(nb_, 59)) * sc * (rng.random((nb_, 59)) < rng.choice([0.2, 0.5, 1.0], size=(nb_, 1))), requires_grad=True)
        if kapmode == 'free': kap = torch.tensor(rng.normal(size=nb_) * 10 ** rng.uniform(-1, 2.5, size=nb_), requires_grad=True); params = [tau, kap]
        else: kap = torch.full((nb_,), float(kapmode.split(':')[1])); params = [tau]
        opt = torch.optim.Adam(params, lr=0.03)
        best = np.full(nb_, 99); bestx = [None] * nb_
        def counts(tau_, kap_):
            out = []
            for i in range(nb_):
                T = tau_[i] / nrm; (ip, im), e1, e2 = F.index(b, T, kap_[i]); out.append((min(ip, im), ip, im, e1, e2))
            return out
        for it in range(steps):
            opt.zero_grad()
            K = Rt[None] + kap[:, None, None] * Pt[None] + torch.einsum('bm,mij->bij', tau, Tht)
            Kyy = K[:, :N, :N]; Kyz = K[:, :N, N:]; Kzz = K[:, N:, N:]
            S = Kyy - Kyz @ torch.linalg.solve(Kzz, Kyz.transpose(1, 2)); S = (S + S.transpose(1, 2)) / 2
            lam = torch.linalg.eigvalsh(S); s = lam.detach().abs().median(1, keepdim=True).values + 1e-30
            x = lam / s; v = sg * 2 * x / (1 + x * x)            # sg=+1: push eigenvalues negative
            delta = 0.3 if it < steps // 3 else (0.1 if it < 2 * steps // 3 else 0.03); temp = delta / 3 if EVO else (0.3 if it < steps // 2 else 0.1)
            if not EVO: delta = 0.3
            loss = (torch.nn.functional.softplus((v + delta) / temp) * temp).sum(1)
            if not torch.isfinite(loss).all(): loss = torch.nan_to_num(loss, nan=0.0, posinf=0.0, neginf=0.0)
            loss.sum().backward()
            for p in params: p.grad.nan_to_num_(0.0)
            opt.step()
            if it % 25 == 24 or it == steps - 1:
                tn = tau.detach().numpy(); kn = kap.detach().numpy(); cur = np.full(nb_, 99)
                for i, (mn, ip, im, e1, e2) in enumerate(counts(tn, kn)):
                    cur[i] = mn
                    if mn < best[i] and e1 > 1e-9 and e2 > 1e-9: best[i] = mn; bestx[i] = (tn[i] / nrm, float(kn[i]), (ip, im), e1, e2)
                if EVO and it % 500 == 499 and it < steps - 600:
                    # selection: the worse half (by current count, then loss) is replaced by perturbed copies of the better half; Adam restarted
                    ln = loss.detach().numpy(); order = np.lexsort((ln, cur)); half = nb_ // 4
                    with torch.no_grad():
                        for j in range(half):
                            src = order[j]; dst = order[nb_ - 1 - j]
                            tau[dst] = tau[src] * (1 + 0.05 * torch.randn(59)) + 0.02 * tau[src].abs().mean() * torch.randn(59)
                            if kapmode == 'free': kap[dst] = kap[src] * (1 + 0.05 * torch.randn(())) + 0.02 * torch.randn(())
                            best[dst] = best[src]; bestx[dst] = bestx[src]
                    opt = torch.optim.Adam(params, lr=0.03 if it < steps // 2 else 0.01)
        i0 = int(np.argmin(best)); hist = sorted({int(k): int((best == k).sum()) for k in set(best)}.items())
        print('r %g block %d (n %d, N %d) push %+d: best minority %d  hist %s  best: index %s kappa %.4g |T|max %.3g min|eigK| %.2e min|eigKZ| %.2e  (%.0fs)' % (
            r, b, B['n'], N, sg, best[i0], hist, bestx[i0][2], bestx[i0][1], np.abs(bestx[i0][0]).max(), bestx[i0][3], bestx[i0][4], time.time() - t0)); sys.stdout.flush()
        res[(b, sg)] = [bestx[i] for i in np.argsort(best)[:8]]
pickle.dump(res, open(lib682.HERE + 'a1%s_r%g_%s_s%d%s.pkl' % ('evo' if EVO else '', r, kapmode.replace(':', ''), seed, ('_b' + sys.argv[6]) if len(sys.argv) > 6 else ''), 'wb'))
