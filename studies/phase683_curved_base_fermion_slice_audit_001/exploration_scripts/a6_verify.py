# robustness of the zeros: other tolerances / end points / start points; and profiles of the solutions.  FLOAT.
import numpy as np
from scipy.optimize import brentq
from scipy.integrate import solve_ivp
import a5_zeros as z5
zs = np.load("zeros_lowest.npy")
print("zero positions under changed numerical settings (rtol, tau_plus):")
for k, e in enumerate(zs[:8]):
    alt = []
    for (rt, tp) in [(1e-10, 60.0), (1e-12, 90.0), (1e-9, 45.0)]:
        f = lambda x: z5.delta(x, rtol=rt, tp=tp)
        alt.append(brentq(f, e*(1-2e-4), e*(1+2e-4), xtol=1e-16, rtol=1e-13))
    print(f"  k={k+1}: {e:.12f}  alt: " + "  ".join(f"{a:.12f}" for a in alt) + f"   spread {max(alt+[e])-min(alt+[e]):.1e}")
print("oscillator estimate for the large-u pair: (lB+2)^2-type condition eps = 16/(480 n) = 1/(30 n); observed 1/eps_k - 60 k:", np.round(1/zs - 60*np.arange(1, len(zs)+1), 5))
# profiles: weight |Phi|^2 dtau  (Phi = e^tau A, so this is |A|^2 e^{2 tau} dtau)
print("profiles at the zeros: quantiles of |Phi|^2 dtau in u = e^{-tau} (5%, 25%, 50%, 75%, 95%), and peak position")
for k, e in enumerate(zs[:5]):
    d, sol, tm = z5.delta(e, ret_sol=True, tp=400.0)
    tt = np.linspace(tm, 400.0, 400001)
    Y = sol.sol(tt); w = (Y**2).sum(axis=0)
    cw = np.cumsum(w); cw /= cw[-1]
    q = [np.exp(-tt[np.searchsorted(cw, p)]) for p in (0.05, 0.25, 0.5, 0.75, 0.95)]
    print(f"  k={k+1} eps={e:.6f}: u-quantiles {['%.3g' % x for x in q]}  peak at u = {np.exp(-tt[np.argmax(w)]):.4g};  fraction of weight with u in [0.5, 1.2]: {cw[np.searchsorted(tt, -np.log(0.5))]-cw[np.searchsorted(tt, -np.log(1.2))]:.4f};  growing remainder check |Phi(400)|^2/max = {w[-1]/w.max():.1e}")
# favourable block for |eps| > eps_c: system(-eps) has 2 decaying at -inf, 2 decaying at +inf -> always a solution
print("favourable block (system with eps < 0), |eps| > eps_c: the solution decaying at both ends; profile")
r3 = np.sqrt(3.0)
for e in [0.0175, 0.02, 0.03, 0.05, 0.1, 0.3, 1.0]:
    eps = -e
    tp = 30.0/(3*e) if e < 0.05 else 12.0
    Mp = z5.N1(60.0, eps)
    w_, V = np.linalg.eig(Mp)
    dec = [i for i in range(3) if w_[i].real < 0]
    assert len(dec) == 2, w_
    # integrate both decaying-at-+inf solutions backwards to tm, and require no growing-towards--inf component
    umax = max(40.0/(120*e), 4.0*(2/(120*e))**2, 30.0); tm = -np.log(umax)
    f = lambda t, y: (z5.N1(t, eps) @ y.reshape(3, 2)).reshape(-1)
    sol = solve_ivp(f, (tp, tm), V[:, dec].real.reshape(-1), method="DOP853", rtol=1e-12, atol=1e-300, dense_output=True)
    Ym = sol.y[:, -1].reshape(3, 2)
    Mm = z5.N1(tm, eps); wl, Vl = np.linalg.eig(Mm.T)
    j = np.argmin(wl.real)     # mode growing towards -inf
    c = Vl[:, j].real @ Ym
    comb = np.array([c[1], -c[0]]); comb /= np.linalg.norm(comb)
    tt = np.linspace(tm, tp, 200001)
    Y = sol.sol(tt).reshape(3, 2, -1); y = np.einsum('ijk,j->ik', Y, comb); w = (y**2).sum(axis=0)
    cw = np.cumsum(w); cw /= cw[-1]
    q = [np.exp(-tt[np.searchsorted(cw, p)]) for p in (0.95, 0.75, 0.5, 0.25, 0.05)]
    comp = (y**2)[:, np.argmax(w)]/w.max()
    print(f"  eps=-{e}: decay exponents at +inf {np.round(sorted(w_.real),4)};  u-quantiles (5..95%) {['%.3g' % x for x in q]}  peak at u = {np.exp(-tt[np.argmax(w)]):.4g}; components at peak (psi1,phi2,psi3)^2 = {np.round(comp,3)}")
