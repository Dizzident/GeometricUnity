#!/usr/bin/env python3
"""x682 B: constrained minimisation of the criticality residual with the block index kept definite. FLOAT. Successive linearly-constrained least squares:
   min_d |Geq + Jeq d|^2  s.t.  v_i(y) + grad v_i . d <= -delta for the 12 weakest eigenvalue margins,  |d|_inf <= Delta,
y = (x, kappa), x = T/sc, Geq = G/sc, v_i = sg * 2 l_i/(1 + l_i^2), l_i = Schur-complement eigenvalue / median |.| (v_i < 0 for all i <=> index definite
with the pushed sign, away from the two singular loci). A step is accepted only if route-1 counts confirm the block definite and |Geq| decreased.
Reported: final |Geq|, max|G_k|, the least-norm Newton correction |Jeq^+ Geq| (first-order distance to the zero curve), binding margins.
usage: b3_sqp.py r block sign b1pickle [nstart] [iters]"""
import sys, pickle, time, numpy as np, torch
from scipy.optimize import minimize
import lib682
torch.set_num_threads(1); torch.set_default_dtype(torch.float64)
r = float(sys.argv[1]); b = int(sys.argv[2]); sg = int(sys.argv[3]); src = pickle.load(open(sys.argv[4], 'rb')); nst = int(sys.argv[5]) if len(sys.argv) > 5 else 8; iters = int(sys.argv[6]) if len(sys.argv) > 6 else 150
F = lib682.Fam(r); sc = F.B[2]['sc']; B = F.B[b]; U = np.concatenate([B['Y'], B['Z']], 1); N = B['rk']; NV = 12
Rt = torch.tensor(U.T @ B['R'] @ U); Pt = torch.tensor(U.T @ B['P'] @ U); Tht = torch.tensor(np.einsum('ia,mij,jb->mab', U, B['Th'] * sc[:, None, None], U))
def vfun(y):
    K = Rt + y[59] * Pt + torch.einsum('m,mij->ij', y[:59], Tht)
    S = K[:N, :N] - K[:N, N:] @ torch.linalg.solve(K[N:, N:], K[:N, N:].T); lam = torch.linalg.eigvalsh((S + S.T) / 2)
    s = lam.detach().abs().median(); x = lam / s; v = sg * 2 * x / (1 + x * x)
    return torch.sort(v, descending=True).values[:NV]
def isdef(xv, k):
    (ip, im), e1, e2 = F.index(b, sc * xv, k); return min(ip, im) == 0 and min(e1, e2) > 1e-10
def Geq(xv, k): return F.G(sc * xv, k) / sc
def Jeq(xv, k):
    J = np.empty((59, 60)); J[:, :59] = F.J(sc * xv, k) * sc[None, :] / sc[:, None]; J[:, 59] = xv; return J
starts = src['keep'] if isinstance(src, dict) else src
out = []; t0 = time.time()
for n_, k_ in enumerate(starts[:nst]):
    y = np.concatenate([k_[0] / sc, [k_[1]]]); g = Geq(y[:59], y[59]); Delta = 0.05; delta = 0.02; n0 = np.linalg.norm(g); acc = 0
    for it in range(iters):
        yt = torch.tensor(y, requires_grad=True); v = vfun(yt).detach().numpy(); A = torch.autograd.functional.jacobian(vfun, torch.tensor(y)).numpy()
        J = Jeq(y[:59], y[59]); H = J.T @ J + 1e-10 * np.eye(60); q = J.T @ g
        cons = [{'type': 'ineq', 'fun': lambda d, A=A, v=v: -delta - v - A @ d, 'jac': lambda d, A=A: -A}]
        res = minimize(lambda d: 0.5 * d @ H @ d + q @ d, np.zeros(60), jac=lambda d: H @ d + q, bounds=[(-Delta, Delta)] * 60, constraints=cons, method='SLSQP', options=dict(maxiter=200, ftol=1e-14))
        d = res.x; yn = y + d; gn = Geq(yn[:59], yn[59])
        if np.linalg.norm(gn) < np.linalg.norm(g) * (1 - 1e-9) and isdef(yn[:59], yn[59]):
            y, g = yn, gn; acc += 1; Delta = min(Delta * 1.5, 0.5)
        else:
            Delta *= 0.4
            if Delta < 1e-7: break
        if np.linalg.norm(g) < 1e-11: break
    J = Jeq(y[:59], y[59]); dmin = np.linalg.lstsq(J, g, rcond=None)[0]
    v = vfun(torch.tensor(y)).numpy(); ind = F.index(b, sc * y[:59], y[59])
    rec = dict(T=sc * y[:59], kap=float(y[59]), res=float(np.linalg.norm(g)), res0=float(n0), maxG=float(np.abs(F.G(sc * y[:59], y[59])).max()), newton=float(np.linalg.norm(dmin)), xnorm=float(np.linalg.norm(y[:59])), index=ind[0], eig=(ind[1], ind[2]), vtop=v[:4], acc=acc, its=it + 1)
    out.append(rec)
    print('start %d: |Geq| %.3e -> %.3e ; max|G_k| %.3e ; kappa %.5g ; |x| %.3g ; least-norm Newton correction %.3e ; index %s (min|eig| %.1e / %.1e) ; weakest margins v %s ; accepted %d of %d (%.0fs)' % (
        n_, n0, rec['res'], rec['maxG'], rec['kap'], rec['xnorm'], rec['newton'], rec['index'], ind[1], ind[2], np.array2string(v[:4], precision=3), acc, it + 1, time.time() - t0)); sys.stdout.flush()
out.sort(key=lambda o: o['res'])
print('RESULT r %g block %d push %+d: smallest |Geq| with a definite block: %.4e (max|G_k| %.3e, Newton correction %.3e, kappa %.5g); reference |Geq| at T=0: %.3e' % (r, b, sg, out[0]['res'], out[0]['maxG'], out[0]['newton'], out[0]['kap'], np.linalg.norm(F.cW / sc)))
pickle.dump(out, open(lib682.HERE + 'sqp_r%g_b%d_%+d.pkl' % (r, b, sg), 'wb'))
