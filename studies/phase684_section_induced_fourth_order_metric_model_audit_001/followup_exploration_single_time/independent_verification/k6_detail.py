"""K6 detail [float]: (a) validate integrator on the diagonal one-direction family (hand result: complete iff lam>=1/3);
(b) asymptotic growth exponent g = d ln u^T / d|t| of generic backward geodesics (finite affine length iff g>0)."""
import numpy as np, sympy as sp
from scipy.integrate import solve_ivp
from core import Model
l, H = sp.symbols('l H', positive=True)
m = Model(4, l, H); d = m.dim; t = m.idx[('T',)]
def run(lam, u0, Tmax=3000.0, cap=1e12):
    Hv = np.sqrt(1 / (16 * (4 * lam - 1)))
    Gm = np.array([[[float(m.Gam[k][a][b].subs({l: 1, H: Hv})) * m.eta[k] for b in range(d)] for a in range(d)] for k in range(d)])
    def rhs(tau, y):
        v = y[:d]; return np.concatenate([np.einsum('cab,a,b->c', Gm, v, v), [-v[t]]])
    def blow(tau, y): return abs(y[t]) - cap
    blow.terminal = True
    return solve_ivp(rhs, [0, Tmax], np.concatenate([u0, [0.0]]), rtol=1e-11, atol=1e-13, events=blow, method='DOP853', dense_output=False), Hv
print("(a) diagonal family: velocity only in X_0, T, V legs (stays in flat x one base direction)")
for lam in (0.5, 0.36, 0.30):
    u = np.zeros(d); u[m.idx[('X', 0)]] = 0.8
    for r in range(3): u[m.idx[('V', r)]] = [0.3, -0.5, 0.2][r]
    u[t] = np.sqrt(1 + u @ u)
    sol, Hv = run(lam, u)
    print(f"  lam={lam}: status={'BLOWUP' if sol.status==1 else 'reached s=3000'} s_end={sol.t[-1]:.3f} t_end={sol.y[d,-1]:.2f} u^T_end={sol.y[t,-1]:.4g}")
print("(b) generic: growth exponent")
for lam in (0.5, 0.4, 0.34, 1.0, 3.0):
    rng = np.random.default_rng(7); u = rng.normal(size=d); u[t] = 0; u[t] = np.sqrt(1 + u @ u)
    sol, Hv = run(lam, u)
    y = sol.y; i1 = np.searchsorted(y[t], 1e6); i2 = len(sol.t) - 1
    g = (np.log(y[t, i2]) - np.log(y[t, i1])) / (-(y[d, i2] - y[d, i1]))
    v = y[:d, -1] / y[t, -1]
    byleg = {}
    for a in range(d): byleg[m.labels[a][0]] = byleg.get(m.labels[a][0], 0) + v[a]**2
    print(f"  lam={lam}: H={Hv:.4f} status={sol.status} s_end={sol.t[-1]:.3f} t_end={y[d,-1]:.1f}  g={g:.5f}  g/H={g/Hv:.4f}  |v|^2 by leg:",
          {k: round(float(x), 5) for k, x in byleg.items()})
