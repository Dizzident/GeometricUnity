#!/usr/bin/env python3
"""x682 B: minimise the criticality residual inside the definite-index region of one block. FLOAT, penalty method.
variables x (59, equilibrated: T = sc*x, sc the block-2 equilibration; the stable subspace IS block 2) and kappa.
phase 1 (n1 steps): index loss only. phase 2: index loss + w(it) * |g|^2/g0^2, g = sc * P_WW G(T,kappa) (scaled residual), w ramps geometrically.
Tracked: among iterates with a DEFINITE index on block b (route 1 counts), the smallest max|G_k| (raw) and smallest |g|.
usage: b1_crit.py r block sign nbatch n1 n2 seed"""
import sys, pickle, time, numpy as np, torch
import lib682
import os; torch.set_num_threads(int(os.environ.get("NT", "1"))); torch.set_default_dtype(torch.float64)
r = float(sys.argv[1]); b = int(sys.argv[2]); sg = int(sys.argv[3]); nb_ = int(sys.argv[4]); n1 = int(sys.argv[5]); n2 = int(sys.argv[6]); seed = int(sys.argv[7])
F = lib682.Fam(r); rng = np.random.default_rng(seed); torch.manual_seed(seed)
sc = F.B[2]['sc']; assert (F.B[2]['ix'] == F.piv).all()
B = F.B[b]; U = np.concatenate([B['Y'], B['Z']], 1); N = B['rk']
Rt = torch.tensor(U.T @ B['R'] @ U); Pt = torch.tensor(U.T @ B['P'] @ U); Tht = torch.tensor(np.einsum('ia,mij,jb->mab', U, B['Th'] * sc[:, None, None], U))
PW = F.P[np.ix_(F.piv, F.piv)]
c_ = torch.tensor(sc * (PW @ F.cW)); D_ = torch.tensor(sc[:, None] * (PW @ F.DW) * sc[None, :]); Q_ = torch.tensor(np.einsum('k,kl,lij,i,j->kij', sc, PW, F.QW, sc, sc)); Pp = torch.tensor(sc[:, None] * PW * sc[None, :])
g0 = float(np.linalg.norm(sc * (PW @ F.cW)))
x = torch.tensor(rng.normal(size=(nb_, 59)) * 10 ** rng.uniform(-1.5, 1.0, size=(nb_, 1)), requires_grad=True)
kap = torch.tensor(rng.normal(size=nb_) * 10 ** rng.uniform(-1, 1.5, size=nb_), requires_grad=True)
opt = torch.optim.Adam([x, kap], lr=0.02)
bestG = np.full(nb_, np.inf); bestx = [None] * nb_; ndef = 0; t0 = time.time()
def gfun(x, kap): return c_[None] + x @ D_.T + torch.einsum('kij,bi,bj->bk', Q_, x, x) + kap[:, None] * (x @ Pp.T)
for it in range(n1 + n2):
    opt.zero_grad()
    K = Rt[None] + kap[:, None, None] * Pt[None] + torch.einsum('bm,mij->bij', x, Tht)
    Kyy = K[:, :N, :N]; Kyz = K[:, :N, N:]; Kzz = K[:, N:, N:]
    S = Kyy - Kyz @ torch.linalg.solve(Kzz, Kyz.transpose(1, 2)); S = (S + S.transpose(1, 2)) / 2
    lam = torch.linalg.eigvalsh(S); s = lam.detach().abs().median(1, keepdim=True).values + 1e-30
    xx = lam / s; v = sg * 2 * xx / (1 + xx * xx)
    Lidx = (torch.nn.functional.softplus((v + 0.3) / 0.1) * 0.1).sum(1)
    g = gfun(x, kap); phi = (g * g).sum(1) / g0 ** 2
    w = 0.0 if it < n1 else 1e-3 * (1e7) ** ((it - n1) / max(1, n2 - 1))
    loss = Lidx + w * torch.log1p(phi) if it >= n1 else Lidx
    loss = torch.nan_to_num(loss, nan=0.0, posinf=0.0, neginf=0.0)
    loss.sum().backward(); x.grad.nan_to_num_(0.0); kap.grad.nan_to_num_(0.0); opt.step()
    if it >= n1 and (it % 10 == 9 or it == n1 + n2 - 1):
        xn = x.detach().numpy(); kn = kap.detach().numpy(); nd = 0
        for i in range(nb_):
            T = sc * xn[i]; (ip, im), e1, e2 = F.index(b, T, kn[i])
            if min(ip, im) == 0 and e1 > 1e-9 and e2 > 1e-9:
                nd += 1; G = F.G(T, kn[i]); mg = np.abs(G).max()
                if mg < bestG[i]: bestG[i] = mg; bestx[i] = (T.copy(), float(kn[i]), (ip, im), mg, float(np.linalg.norm(sc * (PW @ G))) / g0, e1, e2)
        ndef = max(ndef, nd)
        if it % 500 == 499 or it == n1 + n2 - 1:
            print('  it %d w %.2e: definite now %d/%d ; median phi^.5 %.3e ; best max|G| among definite so far %.3e' % (it, w, nd, nb_, float(phi.detach().median().sqrt()), bestG.min())); sys.stdout.flush()
order = np.argsort(bestG); keep = [bestx[i] for i in order[:20] if bestx[i] is not None]
print('r %g block %d push %+d: starts %d, ever-definite-in-phase-2 %d ; smallest max|G| with a definite index: %s ; (reference: max|G| at T=0 is %.3e) (%.0fs)' % (
    r, b, sg, nb_, int(np.isfinite(bestG).sum()), ['%.3e' % k[3] for k in keep[:5]], np.abs(F.cW).max(), time.time() - t0))
for k in keep[:3]:
    # Newton from the best definite iterate at fixed kappa: where does it go, and what is the index there?
    T = k[0].copy(); ok = False
    for j in range(80):
        Gv = F.G(T, k[1]); nf = np.abs(Gv).max()
        if nf < 1e-11 * (1 + 100 * np.abs(T).max() ** 2): ok = True; break
        dT = np.linalg.solve(F.J(T, k[1]), Gv); lam_ = 1.0
        while lam_ > 1e-4 and np.abs(F.G(T - lam_ * dT, k[1])).max() > nf * (1 - 0.1 * lam_): lam_ *= 0.5
        T = T - lam_ * dT
        if not np.isfinite(T).all() or np.abs(T).max() > 1e4: break
    dist = np.linalg.norm((T - k[0]) / sc)
    print('   definite iterate: kappa %.5g max|G| %.3e scaled %.3e index %s min|eig| %.1e/%.1e -> damped Newton at fixed kappa: converged %s, moved %.3g (equilibrated norm; |x| %.3g), index at the zero %s' % (
        k[1], k[3], k[4], k[2], k[5], k[6], ok, dist, np.linalg.norm(k[0] / sc), [F.index(bb, T, k[1])[0] for bb in range(4)] if ok else None))
# stage 3: feasible descent. Levenberg-Marquardt steps on Geq = G/sc in (x, kappa), every trial step must keep block b definite (route 1) and
# reduce |Geq|; when no step is accepted, a few steps of "slide": the LM direction projected off the gradient of the weakest eigenvalue margin.
def isdef(T, k):
    (ip, im), e1, e2 = F.index(b, T, k); return min(ip, im) == 0 and min(e1, e2) > 1e-10
def Geq(xv, k): return F.G(sc * xv, k) / sc
def Jeq(xv, k):
    J = np.empty((59, 60)); J[:, :59] = F.J(sc * xv, k) * sc[None, :] / sc[:, None]; J[:, 59] = xv; return J
fin = []
for k_ in keep[:12]:
    xv = k_[0] / sc; kp = k_[1]; mu = 1e-2; g_ = Geq(xv, kp); n0 = np.linalg.norm(g_); acc = 0
    for it in range(400):
        J = Jeq(xv, kp); dy = -np.linalg.solve(J.T @ J + mu * np.eye(60), J.T @ g_); done = False
        for l_ in (1.0, 0.5, 0.25, 0.1, 0.03, 0.01, 0.003, 0.001):
            xn = xv + l_ * dy[:59]; kn = kp + l_ * dy[59]; gn = Geq(xn, kn)
            if np.linalg.norm(gn) < np.linalg.norm(g_) and isdef(sc * xn, kn): xv, kp, g_ = xn, kn, gn; done = True; acc += 1; break
        if done: mu = max(mu * 0.5, 1e-8) if l_ == 1.0 else mu
        else:
            mu *= 10
            if mu > 1e8: break
    fin.append((sc * xv, kp, np.abs(F.G(sc * xv, kp)).max(), np.linalg.norm(g_), n0, acc))
fin.sort(key=lambda f_: f_[3])
print('   stage 3 (feasible LM, block stays definite): |G/sc| start -> end, max|G_k| end, kappa, accepted steps:')
for f_ in fin[:6]: print('      %.4e -> %.4e   max|G| %.4e  kappa %.5g  steps %d  index now %s' % (f_[4], f_[3], f_[2], f_[1], f_[5], F.index(b, f_[0], f_[1])[0]))
print('RESULT r %g block %d push %+d: smallest |G/sc| with definite block %.4e (max|G_k| %.4e); reference |G/sc| at T=0: %.4e' % (r, b, sg, fin[0][3] if fin else float('nan'), fin[0][2] if fin else float('nan'), np.linalg.norm(F.cW / sc)))
pickle.dump(dict(keep=keep, fin=fin), open(lib682.HERE + 'b1_r%g_b%d_%+d_s%d.pkl' % (r, b, sg, seed), 'wb'))
