# profiles of the tau-normalisable solutions of the real 3x3 slice system (cs = -1, lowest harmonic).  FLOAT.
import numpy as np
from scipy.integrate import solve_ivp
import a5_zeros as z5
zs = np.load("zeros_lowest.npy")
def quant(tt, w, tail=0.0):
    cw = np.concatenate([[0], np.cumsum(0.5*(w[1:]+w[:-1])*np.diff(tt))]); tot = cw[-1] + tail
    qs = []
    for p in (0.05, 0.25, 0.5, 0.75, 0.95):
        i = np.searchsorted(cw/tot, p)
        qs.append(np.exp(-tt[i]) if i < len(tt) else 0.0)
    return qs, cw/tot
print("A. solutions at the discrete values eps_k (|eps| < eps_c): weight |A|^2 e^{2 tau} dtau; u = L/rho^2 = e^{-tau}")
for k, e in enumerate(zs[:6]):
    tm_ = 9.0
    d, sol, tm = z5.delta(e, ret_sol=True, tp=tm_)
    tt = np.linspace(tm, tm_, 200001); Y = sol.sol(tt); w = (Y**2).sum(axis=0)
    tail = w[-1]/(6*e)      # decaying pair ~ e^{-3 eps tau}
    qs, cw = quant(tt, w, tail)
    i1, i2 = np.searchsorted(tt, -np.log(1.2)), np.searchsorted(tt, -np.log(0.5))
    print(f"  k={k+1} eps={e:.6f}: u-quantiles 5/25/50/75/95% = {['%.3g' % x for x in qs]} (0 means inside the tail u < {np.exp(-tm_):.1e}); peak of the density at u = {np.exp(-tt[np.argmax(w)]):.4g}; weight in 0.5 < u < 1.2: {cw[i2]-cw[i1]:.4f}; weight in the tail: {tail/(tail+np.trapezoid(w, tt)):.3f}; tail decay length in tau = 1/(6 eps) = {1/(6*e):.1f}")
print("B. favourable block (system(-eps)), eps > eps_c: unique solution decaying at both ends, y = (n_P x n_Q) exp(int tr N1)")
for e in [0.0175, 0.02, 0.03, 0.05, 0.1, 0.3, 1.0]:
    umax = max(40.0/(120*e), 4.0*(2/(120*e))**2, 3.0); tm = -np.log(umax); tp = min(60.0, 250.0/(105*e))
    f = lambda t, y: z5.N1(t, +e) @ y         # adjoint of system(-e)
    w_, V = np.linalg.eig(z5.N1(tm, e)); i = np.argmax(w_.real); nP0 = V[:, i].real
    sP = solve_ivp(f, (tm, tp), nP0, method="DOP853", rtol=1e-11, atol=1e-300, dense_output=True)
    w_, V = np.linalg.eig(z5.N1(tp, e)); neg = [i for i in range(3) if w_[i].real < 0]; assert len(neg) == 1, w_
    sQ = solve_ivp(f, (tp, tm), V[:, neg[0]].real, method="DOP853", rtol=1e-11, atol=1e-300, dense_output=True)
    tt = np.linspace(tm, tp, 100001)
    nP, nQ = sP.sol(tt), sQ.sol(tt)
    # normalise logs to avoid overflow
    lP = np.log(np.linalg.norm(nP, axis=0)); lQ = np.log(np.linalg.norm(nQ, axis=0))
    cr = np.cross((nP/np.exp(lP)).T, (nQ/np.exp(lQ)).T).T
    logamp = lP + lQ + (-e)*(99*tt + 132*np.exp(-tt))     # tr N1 for system(-e)
    logw = 2*logamp + np.log((cr**2).sum(axis=0)); logw -= logw.max()
    w = np.exp(logw)
    qs, cw = quant(tt, w)
    ip = np.argmax(w); comp = cr[:, ip]**2/(cr[:, ip]**2).sum()
    # residual check of the ODE for y on a coarse stencil
    y = cr*np.exp(logamp - logamp[ip]); h = tt[1]-tt[0]
    j = ip; dy = (y[:, j+1]-y[:, j-1])/(2*h); res = np.linalg.norm(dy - z5.N1(tt[j], -e) @ y[:, j])/np.linalg.norm(y[:, j])
    wl = np.linalg.eigvals(z5.N1(60.0, -e)).real
    i1, i2 = np.searchsorted(tt, -np.log(1.2)), np.searchsorted(tt, -np.log(0.5)); frac = cw[i2]-cw[i1]
    print(f"  eps={e}: exponents at +inf {np.round(sorted(wl),4)}; u-quantiles 5/25/50/75/95% = {['%.3g' % x for x in qs]}; peak at u = {np.exp(-tt[ip]):.4g}; (psi1,phi2,psi3)^2 at peak = {np.round(comp,3)}; ODE residual at peak {res:.1e}; weight in 0.5 < u < 1.2: {frac:.3f}")
print("   reference: zeros of mu_H, mu_tr, mu_9 at u = 0.75, 0.825, 0.875")
