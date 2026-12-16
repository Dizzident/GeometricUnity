"""K1 submanifold checks [exact] and K6 geodesic completeness probe [float].
Geodesics of a left-invariant metric: frame velocity u^a obeys du^c/dtau = -Gamma^c_{ab} u^a u^b ; dt/dtau = u^T.
"""
import numpy as np, sympy as sp
from scipy.integrate import solve_ivp
from core import Model
l, H = sp.symbols('l H', positive=True)
m = Model(4, l, H); d = m.dim
fib = [a for a in range(d) if m.labels[a][0] != 'X']; base = [a for a in range(d) if m.labels[a][0] == 'X']
diag = [a for a in range(d) if m.labels[a][0] in 'TV']
print("[exact] fibre totally geodesic (Gamma^X_{fib,fib}=0):", all(m.Gam[k][a][b] == 0 for k in base for a in fib for b in fib))
print("[exact] diagonal flat: Gamma^c_{ab}=0 for a,b in {T,V}, all c:", all(m.Gam[k][a][b] == 0 for k in range(d) for a in diag for b in diag),
      "; abelian:", all(m.c[a][b][k] == 0 for a in diag for b in diag for k in range(d)))
t = m.idx[('T',)]
print("[exact] nabla E_T restricted to fibre legs = 0 (ultrastatic product R_t x S):", all(m.Gam[k][a][t] == 0 for k in range(d) for a in fib))
print("[exact] nabla_{X_i} E_T = ", {str(m.Gam[k][a][t]) for a in base for k in base if a == k}, " (expansion of base legs)")
def probe(lam, seeds=range(6), null=False, Tmax=400.0):
    Hv = np.sqrt(1 / (16 * (4 * lam - 1)))
    Gm = np.array([[[float(m.Gam[k][a][b].subs({l: 1, H: Hv})) * m.eta[k] for b in range(d)] for a in range(d)] for k in range(d)])
    out = []
    for s in seeds:
        rng = np.random.default_rng(100 + s)
        u = rng.normal(size=d); u[t] = 0
        sp2 = u @ u
        u[t] = np.sqrt(sp2 + (0 if null else 1.0))          # future-directed
        if null: u = u / u[t]
        def rhs(tau, y):
            v = y[:d]
            return np.concatenate([np.einsum('cab,a,b->c', Gm, v, v), [-v[t]]])   # integrate BACKWARD: d/ds = -d/dtau
        def blow(tau, y): return abs(y[t]) - 1e9
        blow.terminal = True
        sol = solve_ivp(rhs, [0, Tmax], np.concatenate([u, [0.0]]), rtol=1e-10, atol=1e-12, events=blow, method='DOP853')
        v = sol.y[:d, -1]; norm = -v[t]**2 + sum(v[a]**2 for a in range(d) if a != t)
        out.append((sol.t[-1], sol.y[d, -1], v[t], norm, sol.status))
    return out
for lam in (0.5, 0.4, 0.34, 0.32, 0.30, 0.27):
    for null in (False, True):
        r = probe(lam, null=null)
        print(f"lam={lam} {'null    ' if null else 'timelike'} backward: ",
              "; ".join(f"s_end={a:8.3f} t_end={b:9.2f} u^T={c:9.3g}{' BLOWUP' if st==1 else ''}" for a, b, c, nn, st in r))
