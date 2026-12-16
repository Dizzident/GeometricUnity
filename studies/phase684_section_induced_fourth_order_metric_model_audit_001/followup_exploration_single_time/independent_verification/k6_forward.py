"""K6 [float]: forward (t increasing) integration, and the self-similar backward attractor Gamma^c(v,v) = -mu v^c."""
import numpy as np, sympy as sp
from scipy.integrate import solve_ivp
from core import Model
l, H = sp.symbols('l H', positive=True)
m = Model(4, l, H); d = m.dim; t = m.idx[('T',)]
for lam in (0.5, 0.3):
    Hv = np.sqrt(1 / (16 * (4 * lam - 1)))
    Gm = np.array([[[float(m.Gam[k][a][b].subs({l: 1, H: Hv})) * m.eta[k] for b in range(d)] for a in range(d)] for k in range(d)])
    for null in (False, True):
        mx = 0
        for s in range(6):
            rng = np.random.default_rng(100 + s); u = rng.normal(size=d); u[t] = 0
            u[t] = np.sqrt(u @ u + (0 if null else 1))
            sol = solve_ivp(lambda tau, y: np.concatenate([-np.einsum('cab,a,b->c', Gm, y[:d], y[:d]), [y[t]]]), [0, 2000.0],
                            np.concatenate([u, [0.0]]), rtol=1e-9, atol=1e-11, method='DOP853')
            mx = max(mx, np.abs(sol.y[:d]).max()); ok = sol.status == 0
        print(f"forward lam={lam} {'null' if null else 'timelike'}: reached affine 2000 for all 6 seeds: {ok}; max |u^a| along the way {mx:.3f}")
    # attractor
    rng = np.random.default_rng(7); u = rng.normal(size=d); u[t] = 0; u[t] = np.sqrt(1 + u @ u)
    def blow(tau, y): return abs(y[t]) - 1e13
    blow.terminal = True
    sol = solve_ivp(lambda tau, y: np.einsum('cab,a,b->c', Gm, y, y), [0, 100], u, rtol=1e-12, atol=1e-14, events=blow, method='DOP853')
    v = sol.y[:, -1] / sol.y[t, -1]
    acc = np.einsum('cab,a,b->c', Gm, v, v); mu = acc[t] / v[t]
    print(f"  backward attractor lam={lam}: residual |Gamma(v,v) - mu v| = {np.abs(acc - mu * v).max():.2e}, mu/H = {mu / Hv:.6f}, eta(v,v) = {-v[t]**2 + v @ v - v[t]**2:.2e}")
